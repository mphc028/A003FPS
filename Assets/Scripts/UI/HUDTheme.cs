using System;
using UnityEngine;

/// <summary>Colours, font and shape style of the HUD. Edit it on the GameHUD component.</summary>
[Serializable]
public class HUDTheme
{
    [Tooltip("Empty = Unity's built-in font. A condensed bold font (e.g. Oswald, Bebas, Teko) looks best.")]
    public Font font;
    [Tooltip("Slant of panels and bars in pixels (0 = square).")]
    public float skew = 14f;

    [Header("Base")]
    public Color text = new Color(0.96f, 0.95f, 0.91f, 1f);
    public Color textDim = new Color(0.78f, 0.79f, 0.78f, 0.8f);
    public Color panel = new Color(0.04f, 0.05f, 0.06f, 0.62f);
    public Color panelLight = new Color(1f, 1f, 1f, 0.08f);
    public Color shadow = new Color(0f, 0f, 0f, 0.65f);
    [Tooltip("Highlights: active slot, objective label, reload ring.")]
    public Color accent = new Color(1f, 0.69f, 0.18f, 1f);

    [Header("Health")]
    public Color healthHigh = new Color(0.42f, 0.9f, 0.42f, 1f);
    public Color healthMid = new Color(1f, 0.8f, 0.2f, 1f);
    public Color healthLow = new Color(1f, 0.26f, 0.2f, 1f);
    [Tooltip("Temporary health (painkillers) shown after the real health.")]
    public Color temporaryHealth = new Color(0.85f, 0.9f, 0.95f, 0.45f);
    [Tooltip("Health at or above this is 'high' (green).")]
    public float highThreshold = 40f;
    [Tooltip("Health at or above this is 'mid' (yellow); below is critical (red).")]
    public float midThreshold = 25f;

    [Header("Combat")]
    public Color danger = new Color(1f, 0.22f, 0.18f, 1f);
    public Color crosshair = new Color(1f, 1f, 1f, 0.9f);
    public Color hitMarker = Color.white;
    public Color killMarker = new Color(1f, 0.22f, 0.18f, 1f);
    public Color ally = new Color(0.55f, 0.85f, 1f, 1f);
    public Color enemy = new Color(1f, 0.38f, 0.32f, 1f);

    public Color HealthColor(float health)
    {
        if (health >= highThreshold) return healthHigh;
        if (health >= midThreshold) return healthMid;
        return healthLow;
    }

    public Font ResolveFont()
    {
        if (font != null) return font;
        if (builtinFont == null) builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return builtinFont;
    }

    private static Font builtinFont;

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGBA(c);
}
