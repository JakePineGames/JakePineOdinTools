using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps Odin's normal attribute pipeline while drawing native slider and number controls.
/// </summary>
public sealed class RangeWithOverrideAttributeDrawer : OdinAttributeDrawer<RangeWithOverrideAttribute>
{
    public override bool CanDrawTypeFilter(System.Type type)
    {
        return type == typeof(float) || type == typeof(int);
    }

    protected override void DrawPropertyLayout(GUIContent label)
    {
        if (!Attribute.AllowOverride)
        {
            DrawClampedSlider(label);
            return;
        }

        SirenixEditorGUI.GetFeatureRichControlRect(label, out _, out _, out Rect valueRect);
        float fieldWidth = Mathf.Min(EditorGUIUtility.fieldWidth, Mathf.Max(0f, valueRect.width));
        Rect fieldRect = new Rect(valueRect.xMax - fieldWidth, valueRect.y, fieldWidth, valueRect.height);
        Rect sliderRect = new Rect(valueRect.x, valueRect.y,
            Mathf.Max(0f, valueRect.width - fieldWidth - 5f), valueRect.height);

        using (new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel))
        {
            if (Property.ValueEntry is IPropertyValueEntry<float> floatEntry)
            {
                if (DrawSlider(sliderRect, floatEntry.SmartValue, Attribute.Min, Attribute.Max, out float sliderValue))
                    floatEntry.SmartValue = sliderValue;

                EditorGUI.BeginChangeCheck();
                float fieldValue = EditorGUI.FloatField(fieldRect, floatEntry.SmartValue);
                if (EditorGUI.EndChangeCheck())
                    floatEntry.SmartValue = fieldValue;
            }
            else if (Property.ValueEntry is IPropertyValueEntry<int> intEntry)
            {
                if (DrawSlider(sliderRect, intEntry.SmartValue, (int)Attribute.Min, (int)Attribute.Max, out float sliderValue))
                    intEntry.SmartValue = Mathf.RoundToInt(sliderValue);

                EditorGUI.BeginChangeCheck();
                int fieldValue = EditorGUI.IntField(fieldRect, intEntry.SmartValue);
                if (EditorGUI.EndChangeCheck())
                    intEntry.SmartValue = fieldValue;
            }
        }
    }

    private static bool DrawSlider(Rect rect, float value, float min, float max, out float sliderValue)
    {
        EditorGUI.BeginChangeCheck();
        // Clamp only the displayed thumb; an override must survive repaints until the slider is edited.
        sliderValue = GUI.HorizontalSlider(rect, Mathf.Clamp(value, min, max), min, max);
        return EditorGUI.EndChangeCheck();
    }

    private void DrawClampedSlider(GUIContent label)
    {
        if (Property.ValueEntry is IPropertyValueEntry<float> floatEntry)
        {
            floatEntry.SmartValue = EditorGUILayout.Slider(label, floatEntry.SmartValue, Attribute.Min, Attribute.Max);
        }
        else if (Property.ValueEntry is IPropertyValueEntry<int> intEntry)
        {
            intEntry.SmartValue = EditorGUILayout.IntSlider(label, intEntry.SmartValue, (int)Attribute.Min, (int)Attribute.Max);
        }
        else
        {
            CallNextDrawer(label);
        }
    }
}
