// Copyright (c) 2026 Jake Pine
// SPDX-License-Identifier: MIT
// This software is provided "as is", without warranty of any kind. Use at your own risk.

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

/// <summary>
/// Implements <see cref="ForwardToMemberAttribute"/>. When Odin processes a property's own attributes, this walks from
/// the property's parent up through its ancestors; any ancestor carrying a <c>[ForwardToMember]</c> whose member path
/// matches the property's path (relative to that ancestor) gets a freshly created attribute added to the property.
/// Fully independent of <c>ForwardingAttributeProcessor</c> / <c>[ReceivesForwardedAttributes]</c> and any other
/// attribute-forwarding system: it only reads <see cref="ForwardToMemberAttribute"/>.
/// </summary>
public sealed class ForwardToMemberAttributeProcessor : OdinAttributeProcessor<object>
{
    private static readonly Dictionary<Type, bool> AllowMultipleByType = new Dictionary<Type, bool>();
    private static readonly HashSet<string> WarnedMessages = new HashSet<string>();

    public override void ProcessSelfAttributes(InspectorProperty property, List<Attribute> attributes)
    {
        if (property == null || attributes == null)
        {
            return;
        }

        ValidateForwards(property, attributes);
        ApplyForwardsFromAncestors(property, attributes);
    }

    private static void ValidateForwards(InspectorProperty property, List<Attribute> attributes)
    {
        foreach (Attribute attribute in attributes)
        {
            ForwardToMemberAttribute forward = attribute as ForwardToMemberAttribute;
            if (forward == null)
            {
                continue;
            }

            if (forward.MemberPaths.Count == 0)
            {
                Warn($"[ForwardToMember] on '{property.Path}': at least one member path is required.");
            }

            if (forward.AttributeType == null || !typeof(Attribute).IsAssignableFrom(forward.AttributeType))
            {
                Warn($"[ForwardToMember] on '{property.Path}': '{forward.AttributeType}' is not an Attribute type.");
            }

            foreach (string[] path in forward.MemberPaths)
            {
                bool valid = true;
                foreach (string segment in path)
                {
                    if (string.IsNullOrEmpty(segment))
                    {
                        Warn($"[ForwardToMember] on '{property.Path}': '{forward.MemberNames}' contains an empty path segment.");
                        valid = false;
                        break;
                    }
                }
                if (valid && property.Info != null && property.Info.TypeOfValue != null)
                {
                    ValidatePath(property.Info.TypeOfValue, path, property.Path);
                }
            }
        }
    }

    private static void ValidatePath(Type type, string[] path, string propertyPath)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (string segment in path)
        {
            Type current = type;
            FieldInfo field = null;
            PropertyInfo memberProperty = null;
            while (current != null && field == null && memberProperty == null)
            {
                field = current.GetField(segment, flags);
                if (field == null)
                {
                    memberProperty = current.GetProperty(segment, flags);
                }
                current = current.BaseType;
            }

            if (field == null && memberProperty == null)
            {
                Warn($"[ForwardToMember] on '{propertyPath}': member '{segment}' in '{string.Join(".", path)}' was not found on {type.Name}.");
                return;
            }
            type = field != null ? field.FieldType : memberProperty.PropertyType;
        }
    }

    /// <summary>
    /// Forwarding is applied here, per property instance, rather than in ProcessChildMemberAttributes: processed child
    /// member infos were observed to be shared between properties of the same type, so two Pose fields with different
    /// [ForwardToMember] attributes received the same forwarded attributes (and lost their own).
    /// </summary>
    private static void ApplyForwardsFromAncestors(InspectorProperty property, List<Attribute> attributes)
    {
        if (property.Parent == null || string.IsNullOrEmpty(property.Name))
        {
            return;
        }

        // Path of this property relative to the ancestor being inspected; grows by one name per step up the tree.
        List<string> relativePath = new List<string> { property.Name };
        HashSet<Type> forwardedSingleUseTypes = null;

        InspectorProperty ancestor = property.Parent;
        while (ancestor != null)
        {
            ApplyForwardsFromAncestor(ancestor, relativePath, attributes, ref forwardedSingleUseTypes);
            relativePath.Insert(0, ancestor.Name);
            ancestor = ancestor.Parent;
        }
    }

    private static void ApplyForwardsFromAncestor(InspectorProperty ancestor, List<string> relativePath, List<Attribute> attributes, ref HashSet<Type> forwardedSingleUseTypes)
    {
        if (ancestor.Attributes == null)
        {
            return;
        }

        foreach (Attribute candidate in ancestor.Attributes)
        {
            ForwardToMemberAttribute forward = candidate as ForwardToMemberAttribute;
            if (forward == null || !PathMatchesAny(forward, relativePath))
            {
                continue;
            }

            Attribute created = CreateForwardedAttribute(forward, ancestor);
            if (created == null)
            {
                continue;
            }

            // Nearest ancestor (then first declared) wins for attributes that do not allow multiples.
            Type createdType = created.GetType();
            if (!AllowsMultiple(createdType))
            {
                if (forwardedSingleUseTypes == null)
                {
                    forwardedSingleUseTypes = new HashSet<Type>();
                }
                if (!forwardedSingleUseTypes.Add(createdType))
                {
                    Warn($"[ForwardToMember] on '{ancestor.Path}': another {createdType.Name} was already forwarded to '{string.Join(".", relativePath)}'; the first was kept.");
                    continue;
                }
                if (attributes.Exists((Attribute existing) => existing.GetType() == createdType))
                {
                    Warn($"[ForwardToMember] on '{ancestor.Path}': {createdType.Name} already exists on '{string.Join(".", relativePath)}'; the existing attribute was kept.");
                    continue;
                }
            }

            attributes.Add(created);
        }
    }

    private static bool PathMatchesAny(ForwardToMemberAttribute forward, List<string> relativePath)
    {
        foreach (string[] path in forward.MemberPaths)
        {
            if (path.Length != relativePath.Count)
            {
                continue;
            }

            bool matches = true;
            for (int i = 0; i < path.Length; i++)
            {
                if (!string.Equals(path[i], relativePath[i], StringComparison.Ordinal))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return true;
            }
        }
        return false;
    }

    private static bool AllowsMultiple(Type attributeType)
    {
        bool allowsMultiple;
        if (!AllowMultipleByType.TryGetValue(attributeType, out allowsMultiple))
        {
            AttributeUsageAttribute usage = Attribute.GetCustomAttribute(attributeType, typeof(AttributeUsageAttribute), true) as AttributeUsageAttribute;
            allowsMultiple = usage != null && usage.AllowMultiple;
            AllowMultipleByType[attributeType] = allowsMultiple;
        }
        return allowsMultiple;
    }

    /// <summary>A new instance is created per child so Odin never receives a shared (and possibly mutated) attribute.</summary>
    private static Attribute CreateForwardedAttribute(ForwardToMemberAttribute forward, InspectorProperty ancestor)
    {
        Type attributeType = forward.AttributeType;
        if (attributeType == null || !typeof(Attribute).IsAssignableFrom(attributeType))
        {
            Warn($"[ForwardToMember] on '{ancestor.Path}': '{attributeType}' is not an Attribute type.");
            return null;
        }

        // HideInInspector removes the child from Odin's property tree, which breaks drawers that index their
        // children directly (Vector2/3/4, Quaternion, Color, Rect...) with IndexOutOfRangeException. Hide at draw
        // time instead so the child keeps its slot.
        if (attributeType == typeof(UnityEngine.HideInInspector))
        {
            return new HideIfAttribute("@true", false);
        }

        // ReadOnly is applied by Odin's property setup rather than by a drawer reading the processed attributes, so
        // it has no effect when added per instance. DisableIf is evaluated from the processed attributes and greys
        // the field out the same way.
        if (attributeType == typeof(ReadOnlyAttribute))
        {
            return new DisableIfAttribute("@true");
        }

        string failure;
        Attribute instance = TryConstruct(attributeType, forward.AttributeArguments, out failure);
        if (instance == null)
        {
            Warn($"[ForwardToMember] on '{ancestor.Path}': could not construct {attributeType.Name} from the given arguments. {failure}");
            return null;
        }

        return ApplyProperties(instance, forward, ancestor) ? instance : null;
    }

    /// <summary>
    /// Picks the public constructor that best fits <paramref name="arguments"/>. Missing trailing arguments are filled
    /// from optional parameter defaults, and numeric literals are widened/converted (e.g. <c>1</c> to <c>1f</c>).
    /// Exact type matches win over conversions; ties go to the constructor with fewer parameters.
    /// </summary>
    private static Attribute TryConstruct(Type attributeType, object[] arguments, out string failure)
    {
        failure = null;
        ConstructorInfo[] constructors = attributeType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);

        ConstructorInfo best = null;
        int bestScore = -1;
        int bestParameterCount = int.MaxValue;
        foreach (ConstructorInfo constructor in constructors)
        {
            int score = ScoreConstructor(constructor.GetParameters(), arguments);
            int parameterCount = constructor.GetParameters().Length;
            if (score > bestScore || (score == bestScore && score >= 0 && parameterCount < bestParameterCount))
            {
                best = constructor;
                bestScore = score;
                bestParameterCount = parameterCount;
            }
        }

        if (best == null || bestScore < 0)
        {
            failure = $"No constructor accepts ({DescribeArguments(arguments)}). Available: {DescribeConstructors(constructors)}.";
            return null;
        }

        ParameterInfo[] parameters = best.GetParameters();
        object[] finalArguments = new object[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            finalArguments[i] = i < arguments.Length
                ? ConvertValue(arguments[i], parameters[i].ParameterType)
                : GetDefaultValue(parameters[i]);
        }

        try
        {
            return best.Invoke(finalArguments) as Attribute;
        }
        catch (TargetInvocationException exception)
        {
            failure = (exception.InnerException ?? exception).Message;
            return null;
        }
    }

    /// <summary>Optional enum parameters report their default as the underlying integer; convert it back.</summary>
    private static object GetDefaultValue(ParameterInfo parameter)
    {
        object value = parameter.DefaultValue;
        Type type = parameter.ParameterType;
        if (value != null && type.IsEnum && !type.IsInstanceOfType(value))
        {
            return Enum.ToObject(type, value);
        }
        return value;
    }

    /// <summary>Returns -1 if the constructor cannot accept the arguments; otherwise higher means a closer match.</summary>
    private static int ScoreConstructor(ParameterInfo[] parameters, object[] arguments)
    {
        if (arguments.Length > parameters.Length)
        {
            return -1;
        }

        for (int i = arguments.Length; i < parameters.Length; i++)
        {
            if (!parameters[i].HasDefaultValue)
            {
                return -1;
            }
        }

        int score = 0;
        for (int i = 0; i < arguments.Length; i++)
        {
            Type parameterType = parameters[i].ParameterType;
            object argument = arguments[i];
            if (argument == null)
            {
                if (parameterType.IsValueType && Nullable.GetUnderlyingType(parameterType) == null)
                {
                    return -1;
                }
                score += 2;
            }
            else if (argument.GetType() == parameterType)
            {
                score += 3;
            }
            else if (parameterType.IsInstanceOfType(argument))
            {
                score += 2;
            }
            else if (IsNumeric(argument.GetType()) && IsNumeric(parameterType))
            {
                score += 1;
            }
            else
            {
                return -1;
            }
        }
        return score;
    }

    private static bool IsNumeric(Type type)
    {
        switch (Type.GetTypeCode(type))
        {
            case TypeCode.Byte:
            case TypeCode.SByte:
            case TypeCode.Int16:
            case TypeCode.UInt16:
            case TypeCode.Int32:
            case TypeCode.UInt32:
            case TypeCode.Int64:
            case TypeCode.UInt64:
            case TypeCode.Single:
            case TypeCode.Double:
            case TypeCode.Decimal:
                return !type.IsEnum;
            default:
                return false;
        }
    }

    private static string DescribeArguments(object[] arguments)
    {
        string[] names = new string[arguments.Length];
        for (int i = 0; i < arguments.Length; i++)
        {
            names[i] = arguments[i] == null ? "null" : arguments[i].GetType().Name;
        }
        return string.Join(", ", names);
    }

    private static string DescribeConstructors(ConstructorInfo[] constructors)
    {
        List<string> signatures = new List<string>();
        foreach (ConstructorInfo constructor in constructors)
        {
            List<string> parameterNames = new List<string>();
            foreach (ParameterInfo parameter in constructor.GetParameters())
            {
                parameterNames.Add(parameter.HasDefaultValue
                    ? $"{parameter.ParameterType.Name} {parameter.Name} = {parameter.DefaultValue ?? "null"}"
                    : $"{parameter.ParameterType.Name} {parameter.Name}");
            }
            signatures.Add("(" + string.Join(", ", parameterNames) + ")");
        }
        return string.Join(" | ", signatures);
    }

    private static bool ApplyProperties(Attribute instance, ForwardToMemberAttribute forward, InspectorProperty ancestor)
    {
        object[] pairs = forward.Properties;
        if (pairs == null || pairs.Length == 0)
        {
            return true;
        }

        if (pairs.Length % 2 != 0)
        {
            Warn($"[ForwardToMember] on '{ancestor.Path}': Properties must be name/value pairs.");
            return false;
        }

        for (int i = 0; i + 1 < pairs.Length; i += 2)
        {
            string name = pairs[i] as string;
            if (string.IsNullOrEmpty(name) || !TrySetMember(instance, name, pairs[i + 1]))
            {
                Warn($"[ForwardToMember] on '{ancestor.Path}': {instance.GetType().Name} has no settable member '{name}' accepting that value.");
                return false;
            }
        }
        return true;
    }

    private static bool TrySetMember(Attribute instance, string name, object value)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
        Type type = instance.GetType();

        try
        {
            PropertyInfo property = type.GetProperty(name, flags);
            if (property != null && property.GetSetMethod() != null && property.GetIndexParameters().Length == 0)
            {
                property.SetValue(instance, ConvertValue(value, property.PropertyType), null);
                return true;
            }

            FieldInfo field = type.GetField(name, flags);
            if (field != null && !field.IsInitOnly)
            {
                field.SetValue(instance, ConvertValue(value, field.FieldType));
                return true;
            }
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidCastException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
        catch (TargetInvocationException exception)
        {
            UnityEngine.Debug.LogException(exception.InnerException ?? exception);
            return false;
        }

        return false;
    }

    private static object ConvertValue(object value, Type targetType)
    {
        if (value == null)
        {
            if (targetType.IsValueType && Nullable.GetUnderlyingType(targetType) == null)
            {
                throw new ArgumentException("Null cannot be assigned to a value type.");
            }
            return null;
        }

        if (targetType.IsInstanceOfType(value))
        {
            return value;
        }

        // Attribute arguments are boxed constants (e.g. an int literal for a float property).
        return Convert.ChangeType(value, targetType);
    }

    private static void Warn(string message)
    {
        if (WarnedMessages.Add(message))
        {
            UnityEngine.Debug.LogWarning(message);
        }
    }
}
#endif
