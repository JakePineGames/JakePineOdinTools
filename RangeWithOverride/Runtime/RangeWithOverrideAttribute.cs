using System;

/// <summary>
/// Draws a float or int slider with the given bounds. When overrides are allowed,
/// the adjacent number field can set values outside those bounds.
/// Other validation attributes can still constrain the value independently.
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class RangeWithOverrideAttribute : Attribute
{
    public float Min { get; }
    public float Max { get; }
    public bool AllowOverride { get; }

    public RangeWithOverrideAttribute(float min, float max, bool allowOverride = true)
    {
        Min = min;
        Max = max;
        AllowOverride = allowOverride;
    }
}
