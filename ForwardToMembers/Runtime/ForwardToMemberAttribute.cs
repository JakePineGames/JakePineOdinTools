// Copyright (c) 2026 Jake Pine
// SPDX-License-Identifier: MIT
// This software is provided "as is", without warranty of any kind. Use at your own risk.

using System;
using System.Collections.Generic;

/// <summary>
/// Placed on a field or property (the "parent") to create an attribute and attach it to one or more of that
/// parent's members, addressed by name. Each <c>[ForwardToMember]</c> forwards exactly ONE attribute type to one or
/// more member names; stack several to forward different attributes or to different members.
/// <para>
/// The forwarded attribute is constructed from <see cref="AttributeArguments"/> (constructor arguments) and
/// <see cref="Properties"/> (optional named properties). Attributes without arguments, such as
/// <c>HideInInspector</c> or <c>ReadOnly</c>, need neither.
/// </para>
/// <para>
/// Member names are separated by commas, semicolons, or whitespace. Dotted names reach nested members, e.g.
/// <c>"child.grandchild.x"</c>.
/// </para>
/// </summary>
/// <example>
/// <code>
/// [ForwardToMember(typeof(HideInInspector), nameof(Vector3.y))]
/// public Vector3 offset;
///
/// [ForwardToMember(typeof(RangeAttribute), nameof(Vector3.x) + ", " + nameof(Vector3.z), 0f, 10f)]
/// public Vector3 limits;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true, Inherited = true)]
public sealed class ForwardToMemberAttribute : Attribute
{
    private static readonly char[] NameSeparators = { ',', ';', ' ', '\t', '\r', '\n' };

    /// <summary>The attribute type to create and forward.</summary>
    public Type AttributeType { get; }

    /// <summary>The member names exactly as written, e.g. <c>"x, z"</c> or <c>"child.grandchild.x"</c>.</summary>
    public string MemberNames { get; }

    /// <summary>Constructor arguments for the forwarded attribute. Empty when it needs none.</summary>
    public object[] AttributeArguments { get; }

    /// <summary>
    /// Optional named properties (or public fields) to set on the forwarded attribute after construction, written as
    /// alternating name/value pairs: <c>Properties = new object[] { "Message", "text", "Color", "red" }</c>.
    /// </summary>
    public object[] Properties { get; set; }

    /// <summary>
    /// <see cref="MemberNames"/> split into paths; each path is the chain of member names from the parent field down
    /// to the receiving member. <c>"child.grandchild.x"</c> becomes <c>{ "child", "grandchild", "x" }</c>.
    /// </summary>
    public IReadOnlyList<string[]> MemberPaths { get; }

    /// <param name="attributeType">The attribute type to forward, e.g. <c>typeof(HideInInspector)</c>.</param>
    /// <param name="memberNames">One or more member names separated by commas, semicolons, or whitespace.</param>
    /// <param name="attributeArguments">Optional constructor arguments for <paramref name="attributeType"/>.</param>
    public ForwardToMemberAttribute(Type attributeType, string memberNames, params object[] attributeArguments)
    {
        AttributeType = attributeType;
        MemberNames = memberNames ?? string.Empty;
        AttributeArguments = attributeArguments ?? Array.Empty<object>();
        MemberPaths = ParseMemberPaths(MemberNames);
    }

    private static List<string[]> ParseMemberPaths(string memberNames)
    {
        List<string[]> paths = new List<string[]>();
        string[] names = memberNames.Split(NameSeparators, StringSplitOptions.RemoveEmptyEntries);
        foreach (string name in names)
        {
            paths.Add(name.Split('.'));
        }
        return paths;
    }
}
