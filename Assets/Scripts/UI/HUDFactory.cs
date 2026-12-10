using UnityEngine;
using UnityEngine.UI;

/// <summary>Small helpers to build the HUD from code (no prefabs or sprites needed).</summary>
public static class HUDFactory
{
    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot,
                                     Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent != null ? parent.gameObject.layer : 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    /// <summary>A RectTransform that fills its parent.</summary>
    public static RectTransform Stretch(string name, Transform parent)
    {
        RectTransform rt = Rect(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static UIShape Box(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position,
                              Vector2 size, Color color, float skew = 0f, int segments = 1, float gap = 2f)
    {
        RectTransform rt = Rect(name, parent, anchor, pivot, position, size);
        var shape = rt.gameObject.AddComponent<UIShape>();
        shape.raycastTarget = false;
        shape.Kind = UIShape.ShapeKind.Box;
        shape.Skew = skew;
        shape.Segments = segments;
        shape.SegmentGap = gap;
        shape.color = color;
        return shape;
    }

    public static UIShape Ring(string name, Transform parent, Vector2 position, float diameter, float thickness,
                               Color color, float arc = 360f, int segments = 1, float gap = 0f)
    {
        var center = new Vector2(0.5f, 0.5f);
        RectTransform rt = Rect(name, parent, center, center, position, new Vector2(diameter, diameter));
        var shape = rt.gameObject.AddComponent<UIShape>();
        shape.raycastTarget = false;
        shape.Kind = UIShape.ShapeKind.Ring;
        shape.Thickness = thickness;
        shape.ArcDegrees = arc;
        shape.Segments = segments;
        shape.SegmentGap = gap;
        shape.color = color;
        return shape;
    }

    public static Image Solid(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position,
                              Vector2 size, Color color)
    {
        RectTransform rt = Rect(name, parent, anchor, pivot, position, size);
        var image = rt.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = color;
        return image;
    }

    public static Text Label(string name, Transform parent, HUDTheme theme, int size, Color color, TextAnchor alignment,
                            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 boxSize,
                            FontStyle style = FontStyle.Bold, bool shadow = true)
    {
        RectTransform rt = Rect(name, parent, anchor, pivot, position, boxSize);
        var text = rt.gameObject.AddComponent<Text>();
        text.raycastTarget = false;
        text.font = theme.ResolveFont();
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = string.Empty;
        if (shadow) AddShadow(text, theme.shadow, 2f);
        return text;
    }

    public static void AddShadow(Graphic graphic, Color color, float distance)
    {
        var s = graphic.gameObject.AddComponent<Shadow>();
        s.effectColor = color;
        s.effectDistance = new Vector2(distance, -distance);
    }

    public static void AddOutline(Graphic graphic, Color color, float distance)
    {
        var o = graphic.gameObject.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(distance, -distance);
    }

    /// <summary>Sets text only when it changed (avoids rebuilding the mesh every frame).</summary>
    public static void SetText(Text text, string value)
    {
        if (text != null && text.text != value) text.text = value;
    }

    public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    private static Texture2D vignette;

    /// <summary>White texture, transparent in the middle and opaque at the edges (tinted for damage / low health).</summary>
    public static Texture2D VignetteTexture()
    {
        if (vignette != null) return vignette;
        const int size = 256;
        vignette = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "HUD Vignette",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v) / 1.41421f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, d));
                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
            }
        }
        vignette.SetPixels32(pixels);
        vignette.Apply(false, true);
        return vignette;
    }
}
