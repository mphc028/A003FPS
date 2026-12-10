using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Procedural UI graphic (no sprites needed):
///   Box  - a slanted panel / bar, optionally split into segments and partially filled.
///   Ring - a circle or arc, optionally split into segments and partially filled.
/// Used by the HUD for panels, health and ammo bars, the reload ring and damage indicators.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UIShape : MaskableGraphic
{
    public enum ShapeKind { Box, Ring }

    [SerializeField] private ShapeKind kind = ShapeKind.Box;
    [Tooltip("0..1 portion that is drawn (left to right for boxes, along the arc for rings).")]
    [SerializeField, Range(0f, 1f)] private float fill = 1f;
    [SerializeField, Min(1)] private int segments = 1;
    [Tooltip("Pixels between box segments / degrees between ring segments.")]
    [SerializeField, Min(0f)] private float segmentGap = 2f;
    [Tooltip("Vertex colour multiplier at the bottom (vertical gradient). White = flat colour.")]
    [SerializeField] private Color bottomTint = Color.white;

    [Header("Box")]
    [Tooltip("Horizontal offset of the top edge in pixels. Positive leans right.")]
    [SerializeField] private float skew;
    [SerializeField] private bool fillFromRight;

    [Header("Ring")]
    [SerializeField, Min(0.5f)] private float thickness = 4f;
    [Tooltip("Total arc in degrees (360 = full circle).")]
    [SerializeField, Range(1f, 360f)] private float arcDegrees = 360f;
    [Tooltip("Where the arc starts, degrees counter-clockwise from the right (90 = top).")]
    [SerializeField] private float startAngle = 90f;
    [SerializeField] private bool clockwise = true;

    public ShapeKind Kind { get => kind; set { kind = value; SetVerticesDirty(); } }
    public float Fill { get => fill; set { value = Mathf.Clamp01(value); if (!Mathf.Approximately(fill, value)) { fill = value; SetVerticesDirty(); } } }
    public int Segments { get => segments; set { value = Mathf.Max(1, value); if (segments != value) { segments = value; SetVerticesDirty(); } } }
    public float SegmentGap { get => segmentGap; set { segmentGap = value; SetVerticesDirty(); } }
    public float Skew { get => skew; set { skew = value; SetVerticesDirty(); } }
    public bool FillFromRight { get => fillFromRight; set { fillFromRight = value; SetVerticesDirty(); } }
    public float Thickness { get => thickness; set { thickness = value; SetVerticesDirty(); } }
    public float ArcDegrees { get => arcDegrees; set { arcDegrees = Mathf.Clamp(value, 1f, 360f); SetVerticesDirty(); } }
    public float StartAngle { get => startAngle; set { startAngle = value; SetVerticesDirty(); } }
    public bool Clockwise { get => clockwise; set { clockwise = value; SetVerticesDirty(); } }
    public Color BottomTint { get => bottomTint; set { bottomTint = value; SetVerticesDirty(); } }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (fill <= 0f) return;
        Rect r = GetPixelAdjustedRect();
        if (kind == ShapeKind.Box) BuildBox(vh, r);
        else BuildRing(vh, r);
    }

    // ------------------------------------------------------------------ Box

    private void BuildBox(VertexHelper vh, Rect r)
    {
        float absSkew = Mathf.Min(Mathf.Abs(skew), r.width);
        float width = r.width - absSkew;
        float bottomOffset = skew < 0f ? absSkew : 0f;
        float topOffset = skew > 0f ? absSkew : 0f;
        float filled = width * fill;

        int count = Mathf.Max(1, segments);
        float gap = count > 1 ? segmentGap : 0f;
        float segmentWidth = (width - gap * (count - 1)) / count;
        if (segmentWidth <= 0f) { segmentWidth = width / count; gap = 0f; }

        for (int i = 0; i < count; i++)
        {
            float a = i * (segmentWidth + gap);
            float b = a + segmentWidth;
            if (fillFromRight)
            {
                float start = width - filled;
                a = Mathf.Max(a, start);
            }
            else
            {
                b = Mathf.Min(b, filled);
            }
            if (b - a <= 0.01f) continue;

            AddQuad(vh,
                    new Vector2(r.xMin + bottomOffset + a, r.yMin),
                    new Vector2(r.xMin + topOffset + a, r.yMax),
                    new Vector2(r.xMin + topOffset + b, r.yMax),
                    new Vector2(r.xMin + bottomOffset + b, r.yMin), r);
        }
    }

    // ------------------------------------------------------------------ Ring

    private void BuildRing(VertexHelper vh, Rect r)
    {
        Vector2 center = r.center;
        float outer = Mathf.Min(r.width, r.height) * 0.5f;
        float inner = Mathf.Max(0f, outer - thickness);
        float direction = clockwise ? -1f : 1f;

        int count = Mathf.Max(1, segments);
        bool fullCircle = arcDegrees >= 359.9f;
        float gap = count > 1 ? segmentGap : 0f;
        float gaps = fullCircle ? gap * count : gap * (count - 1);
        float segmentArc = (arcDegrees - gaps) / count;
        if (segmentArc <= 0f) { segmentArc = arcDegrees / count; gap = 0f; }

        float filledArc = arcDegrees * fill;
        for (int i = 0; i < count; i++)
        {
            float a = i * (segmentArc + gap);
            float b = Mathf.Min(a + segmentArc, filledArc);
            if (b - a <= 0.01f) continue;

            int steps = Mathf.Max(1, Mathf.CeilToInt((b - a) / 4f));
            for (int s = 0; s < steps; s++)
            {
                float t0 = startAngle + direction * Mathf.Lerp(a, b, s / (float)steps);
                float t1 = startAngle + direction * Mathf.Lerp(a, b, (s + 1) / (float)steps);
                Vector2 d0 = new Vector2(Mathf.Cos(t0 * Mathf.Deg2Rad), Mathf.Sin(t0 * Mathf.Deg2Rad));
                Vector2 d1 = new Vector2(Mathf.Cos(t1 * Mathf.Deg2Rad), Mathf.Sin(t1 * Mathf.Deg2Rad));
                AddQuad(vh, center + d0 * inner, center + d0 * outer, center + d1 * outer, center + d1 * inner, r);
            }
        }
    }

    // ------------------------------------------------------------------ Helpers

    private void AddQuad(VertexHelper vh, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Rect r)
    {
        int index = vh.currentVertCount;
        vh.AddVert(p0, Tint(p0, r), Vector2.zero);
        vh.AddVert(p1, Tint(p1, r), new Vector2(0f, 1f));
        vh.AddVert(p2, Tint(p2, r), Vector2.one);
        vh.AddVert(p3, Tint(p3, r), new Vector2(1f, 0f));
        vh.AddTriangle(index, index + 1, index + 2);
        vh.AddTriangle(index + 2, index + 3, index);
    }

    private Color32 Tint(Vector2 p, Rect r)
    {
        float t = r.height > 0f ? Mathf.Clamp01((p.y - r.yMin) / r.height) : 1f;
        return color * Color.Lerp(bottomTint, Color.white, t);
    }
}
