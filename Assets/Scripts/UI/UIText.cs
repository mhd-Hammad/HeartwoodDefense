using System.Collections.Generic;
using TMPro;
using UnityEngine;

// UIText: Creates TextMeshPro labels and gives them the game's outline and drop shadow, the same way on every screen.
public static class UIText
{
    // The font asset is sampled at 72 pt with 12 px of padding, so the outline can reach this far per point of size.
    const float SpreadPerPoint = 12f / 72f;

    // One shared material per look (outline + shadow), so labels with the same style still batch together.
    static readonly Dictionary<string, Material> styles = new Dictionary<string, Material>();

    // A centred, non-wrapping label, like the old UI Text defaults used across the game.
    public static TextMeshProUGUI Add(GameObject go, TMP_FontAsset font, string text, float size, Color colour)
    {
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            label.font = font;
        }
        label.fontSize = size;
        label.color = colour;
        label.text = text;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    // Dark rim around the letters, about px canvas units thick.
    public static void Rim(GameObject go, Color colour, float px)
    {
        TMP_Text label = go.GetComponent<TMP_Text>();
        if (label != null)
        {
            Apply(label, colour, px, Current(label, "_UnderlayColor"), CurrentOffset(label));
        }
    }

    // Soft copy of the letters behind them, moved by offset canvas units (y negative = down).
    public static void Drop(GameObject go, Color colour, Vector2 offset)
    {
        TMP_Text label = go.GetComponent<TMP_Text>();
        if (label != null)
        {
            Material m = label.fontSharedMaterial;
            Color rim = m != null && m.HasProperty("_OutlineColor") ? m.GetColor("_OutlineColor") : Color.clear;
            float px = CurrentRimPx(label);
            Apply(label, rim, px, colour, offset);
        }
    }

    static void Apply(TMP_Text label, Color rimColour, float rimPx, Color shadowColour, Vector2 shadowOffset)
    {
        if (label.font == null)
        {
            return;
        }

        float spread = Mathf.Max(1f, label.fontSize * SpreadPerPoint);
        float width = Mathf.Clamp(2f * rimPx / spread, 0f, 0.95f);
        float offX = Mathf.Clamp(shadowOffset.x / spread, -1f, 1f);
        float offY = Mathf.Clamp(shadowOffset.y / spread, -1f, 1f);

        string key = label.font.name + "|" + rimColour + "|" + width.ToString("0.00") + "|" + shadowColour + "|" + offX.ToString("0.00") + "|" + offY.ToString("0.00");
        Material style;
        if (!styles.TryGetValue(key, out style) || style == null)
        {
            style = new Material(label.font.material);
            style.name = "UIText " + styles.Count;
            style.SetColor("_OutlineColor", rimColour);
            style.SetFloat("_OutlineWidth", width);
            style.SetFloat("_FaceDilate", width * 0.5f);
            style.SetColor("_UnderlayColor", shadowColour);
            style.SetFloat("_UnderlayOffsetX", offX);
            style.SetFloat("_UnderlayOffsetY", offY);
            style.SetFloat("_UnderlaySoftness", 0f);
            styles[key] = style;
        }

        label.fontSharedMaterial = style;
        label.SetRimData(rimPx, shadowOffset);
    }

    // The values last applied to a label, so a shadow added after a rim keeps the rim.
    static readonly Dictionary<TMP_Text, Vector3> applied = new Dictionary<TMP_Text, Vector3>();

    static void SetRimData(this TMP_Text label, float rimPx, Vector2 shadowOffset)
    {
        applied[label] = new Vector3(rimPx, shadowOffset.x, shadowOffset.y);
    }

    static float CurrentRimPx(TMP_Text label)
    {
        Vector3 v;
        return applied.TryGetValue(label, out v) ? v.x : 0f;
    }

    static Vector2 CurrentOffset(TMP_Text label)
    {
        Vector3 v;
        return applied.TryGetValue(label, out v) ? new Vector2(v.y, v.z) : Vector2.zero;
    }

    static Color Current(TMP_Text label, string property)
    {
        Material m = label.fontSharedMaterial;
        return m != null && m.HasProperty(property) ? m.GetColor(property) : Color.clear;
    }
}
