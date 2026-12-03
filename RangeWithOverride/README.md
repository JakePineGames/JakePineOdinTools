# RangeWithOverride

A range slider for `float` and `int` fields or properties in Odin Inspector.
The slider stays within the given minimum and maximum, but the number field
on its right lets you enter values outside that range.

```csharp
[RangeWithOverride(0f, 1f)]
public float intensity;

[RangeWithOverride(1, 10)]
public int count;
```

`allowOverride` defaults to `true`. Set it to `false` to clamp both the slider
and number field like a normal range:

```csharp
[RangeWithOverride(0f, 1f, allowOverride: false)]
public float intensity;
```

Uses native Unity controls within Odin's normal attribute pipeline. Other
validation attributes, such as `MinValue` and `MaxValue`, still apply.

Requires Unity and Odin Inspector. Keep both the `Runtime` and `Editor`
folders; no other JakePineOdinTools modules are required.
