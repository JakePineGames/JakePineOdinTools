# ForwardToMembers

Forward one attribute to named members of a field or property. Requires Odin Inspector and both the `Runtime` and `Editor` folders.

Each `[ForwardToMember]` forwards **one** attribute to the named member or members:

```csharp
using Sirenix.OdinInspector;
using UnityEngine;

[ForwardToMember(typeof(HideInInspector), "x")]
[ForwardToMember(typeof(GUIColorAttribute), "y", "blue")]
[ForwardToMember(typeof(MaxValueAttribute), "z", 10)]
public Vector3 vector3;
```

<img src="https://github.com/user-attachments/assets/e3c2c924-f9a5-4e9f-8a71-309e58cd35c3" alt="image" width="461" />This requests that X be hidden, Y colored blue, and Z limited to 10. Arguments after the member name are passed to the forwarded attribute's constructor.

`HideInInspector` is a special case: removing a child from Odin's property tree can crash drawers that expect a fixed number of children. The processor instead forwards `HideIf("@true", false)` to keep the child in the tree.

### Using `nameof`

The same example can use `nameof` so member renames are reflected in the paths:

```csharp
[ForwardToMember(typeof(HideInInspector), nameof(Vector3.x))]
[ForwardToMember(typeof(GUIColorAttribute), nameof(Vector3.y), "blue")]
[ForwardToMember(typeof(MaxValueAttribute), nameof(Vector3.z), 10)]
public Vector3 named;
```

### Multiple members

Separate member names with commas to forward the same attribute to each one. Here X and Y are blue, while Z is red:

```csharp
[ForwardToMember(typeof(GUIColorAttribute), "x,y", "orange")]
[ForwardToMember(typeof(GUIColorAttribute), "z", "red")]
public Vector3 multipleMembers;
```

The first path argument can also be written as `"x, y"`.

<img src="https://github.com/user-attachments/assets/d4d54652-a8f6-4022-b6f5-7c2c9d1b76c2" alt="image" width="455" />\### Multiple atributes on a member

X has two attributes being applied to it, orange and min value:

```csharp
[ForwardToMember(typeof(GUIColorAttribute), "x", "orange")]
[ForwardToMember(typeof(MinValueAttribute), "x", 0)]
public Vector3 multipleAttributes;
```

<img src="https://github.com/user-attachments/assets/5d4914bd-2e67-49e6-91d5-d479da1df5f8" alt="image" width="454" />\### Nested members

Stack one `[ForwardToMember]` per attribute on the parent field. Unity's `Pose` struct has public `position` (`Vector3`) and `rotation` (`Quaternion`) fields, so a dotted path reaches into them:

```csharp
// Hide pose.position.y
[ForwardToMember(typeof(HideInInspector), "position.y")]
// Make pose.position.x and pose.position.z read-only (two paths in one string)
[ForwardToMember(typeof(ReadOnlyAttribute), "position.x, position.z")]
// Tint the whole rotation field
[ForwardToMember(typeof(GUIColorAttribute), "rotation", 0.6f, 0.8f, 1f, 1f)]
public Pose pose;
```

<img src="https://github.com/user-attachments/assets/12d3e655-8de8-4b52-b098-72d7fb655a9f" alt="image" width="467" />\### Constructor arguments and expressions

This example passes four color channels to `GUIColor`, disables Y when `lockY` is enabled and X is greater than 5, and sets a custom z label and width:

```csharp
public bool lockY;

[ForwardToMember(typeof(GUIColorAttribute), "x", 1f, 0.5f, 0.5f, 1f)]
[ForwardToMember(typeof(DisableIfAttribute), "y", "@$root.lockY && $root.conditional.x > 5f")]
[ForwardToMember(typeof(LabelTextAttribute), "z", "Depth")]
[ForwardToMember(typeof(LabelWidthAttribute), "z", 40)]
public Vector3 arguments;
```

<img src="https://github.com/user-attachments/assets/692943a4-6361-4a2b-9f95-84b821ade590" alt="image" width="460" />**Expressions resolve in the context of the member receiving the attribute, not where** `[ForwardToMember]` **is written**.

Here, `$root` refers to the inspected root object, so the expressions can access its fields. It is not necessarily the object containing the annotated field when that field is nested. The visible result also depends on the drawer.

Constructor arguments follow the member names. Attributes with no constructor arguments need none. To set public writable properties or fields on the constructed attribute, supply alternating name/value pairs through `Properties`:

```csharp
[ForwardToMember(typeof(InfoBoxAttribute), "position", "Check the position",
    Properties = new object[] { "InfoMessageType", InfoMessageType.Warning })]
public Pose infoPose;
```

<img src="https://github.com/user-attachments/assets/d5e77f77-3cfe-4ef5-8914-72881e98aa3a" alt="image" width="469" />C# attribute arguments must be compile-time attribute-compatible values (such as constants, enums, `typeof`, and arrays of allowed values). They cannot be arbitrary runtime objects. Supply the constructor arguments expected by the target attribute.

### Accessing the context where `[ForwardToMember]` is written

Forwarded expressions run in the **receiving member's** context, so a plain `"@lockPose"` would look for `lockPose` on the `Pose`, not on the object where you wrote the attribute. To get back to the context where `[ForwardToMember]` is defined, walk up from `$property`. Both fields below disable their `position` when `lockPose` is ticked:

```csharp
using Sirenix.OdinInspector;
using UnityEngine;

public class DemoMono : MonoBehaviour
{
    public bool lockPose;

    // Option 1: get the DemoMono from ParentValues, cast it, then access lockPose.
    // $property.Parent is viaParentValues, and its ParentValues[0] is the DemoMono that declares it. Casting gives typed
    // access to its members.
    [ForwardToMember(typeof(DisableIfAttribute), "position",
        "@((DemoMono)$property.Parent.ParentValues[0]).lockPose")]
    public Pose viaParentValues;

    // Option 2: get the DemoMono by walking up the property tree, cast it, then access lockPose.
    // $property is the receiving member (viaPropertyTree.position). .Parent is viaPropertyTree, and .Parent again is the DemoMono
    // where [ForwardToMember] is written. Its ValueEntry.WeakSmartValue is the DemoMono instance, typed as object,
    // so it is cast to DemoMono before reading lockPose.
    [ForwardToMember(typeof(DisableIfAttribute), "position",
        "@((DemoMono)$property.Parent.Parent.ValueEntry.WeakSmartValue).lockPose")]
    public Pose viaPropertyTree;
}
```

## Important limitations

- Forwarding changes Odin's attributes for child **properties it resolves**. A drawer that draws a type as a single control without drawing its children may ignore forwarded attributes; the result depends on the drawer.
- Forwarding `HideInInspector` is converted to `HideIf("@true")`, and `ReadOnly` to `DisableIf("@true")`, because Odin applies both during property setup rather than from the forwarded attributes. Other attributes handled that way may have no effect, and attributes that remove properties from the tree may crash drawers that expect a fixed number of children.
- Paths describe fields or properties in the inspector tree. Collection indices, synthetic group nodes and methods are not supported. A member must be exposed and processed by Odin for the forwarded attribute to have an effect.
- The target attribute must be meaningful for the member's type and supported by its Odin drawer. Conditional attributes resolve expressions in the target member's context, not necessarily the annotated parent's context.
- The processor warns about invalid paths and attribute construction or property-setting failures in the Unity console. A reflected member may still be omitted by Odin or handled by a compound drawer.
- Existing attributes are not removed. If an attribute type disallows multiple instances and is already present on a target, it is retained and a warning is logged. When multiple forwarding directives target the same member with the same single-use attribute, the nearest ancestor wins; within that ancestor the first processed directive wins. Different processors may execute in different orders, so avoid forwarding the same single-use attribute through both systems.