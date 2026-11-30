using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EspejoRoto
{
    public enum GradientAxis
    {
        Vertical,
        Horizontal,
        Diagonal
    }

    /// <summary>
    /// Polígono con esquinas biseladas, relleno degradado y borde. Reemplaza clip-path y
    /// linear-gradient del CSS, nítido a cualquier resolución y utilizable como máscara.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ChamferGraphic : MaskableGraphic
    {
        [Header("Cortes de esquina (x = horizontal, y = vertical)")]
        public Vector2 cutTopLeft;
        public Vector2 cutTopRight;
        public Vector2 cutBottomRight;
        public Vector2 cutBottomLeft;

        [Header("Relleno")]
        public bool fill = true;
        public GradientAxis fillAxis = GradientAxis.Vertical;
        public Color fillStart = Color.white;
        public Color fillEnd = Color.white;

        [Header("Borde")]
        public float borderWidth;
        public GradientAxis borderAxis = GradientAxis.Diagonal;
        public Color borderStart = Color.white;
        public Color borderMiddle = Color.white;
        public Color borderEnd = Color.white;

        public void SetFill(Color start, Color end)
        {
            fillStart = start;
            fillEnd = end;
            SetVerticesDirty();
        }

        public void SetBorder(Color start, Color middle, Color end)
        {
            borderStart = start;
            borderMiddle = middle;
            borderEnd = end;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = GetPixelAdjustedRect();
            List<Vector2> outline = Outline(rect);
            if (outline.Count < 3) return;

            if (fill)
            {
                Vector2 center = Vector2.zero;
                foreach (Vector2 point in outline) center += point;
                center /= outline.Count;
                int first = helper.currentVertCount;
                Add(helper, center, FillColor(rect, center));
                foreach (Vector2 point in outline) Add(helper, point, FillColor(rect, point));
                for (int i = 0; i < outline.Count; i++)
                    helper.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % outline.Count);
            }

            if (borderWidth <= 0f) return;
            int count = outline.Count;
            int start = helper.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                Vector2 point = outline[i];
                Vector2 before = InwardNormal(outline[(i + count - 1) % count], point);
                Vector2 after = InwardNormal(point, outline[(i + 1) % count]);
                Vector2 miter = (before + after) / Mathf.Max(0.2f, 1f + Vector2.Dot(before, after));
                Color tone = BorderColor(rect, point);
                Add(helper, point, tone);
                Add(helper, point + miter * borderWidth, tone);
            }
            for (int i = 0; i < count; i++)
            {
                int a = start + i * 2;
                int b = start + (i + 1) % count * 2;
                helper.AddTriangle(a, b, b + 1);
                helper.AddTriangle(a, b + 1, a + 1);
            }
        }

        private static Vector2 InwardNormal(Vector2 from, Vector2 to)
        {
            Vector2 direction = (to - from).normalized;
            return new Vector2(direction.y, -direction.x);   // contorno en sentido horario
        }

        private List<Vector2> Outline(Rect r)
        {
            var points = new List<Vector2>(8);
            Push(points, new Vector2(r.xMin, r.yMax - cutTopLeft.y));
            Push(points, new Vector2(r.xMin + cutTopLeft.x, r.yMax));
            Push(points, new Vector2(r.xMax - cutTopRight.x, r.yMax));
            Push(points, new Vector2(r.xMax, r.yMax - Mathf.Min(cutTopRight.y, r.height)));
            Push(points, new Vector2(r.xMax, r.yMin + cutBottomRight.y));
            Push(points, new Vector2(r.xMax - cutBottomRight.x, r.yMin));
            Push(points, new Vector2(r.xMin + cutBottomLeft.x, r.yMin));
            Push(points, new Vector2(r.xMin, r.yMin + cutBottomLeft.y));
            if (points.Count > 1 && (points[0] - points[points.Count - 1]).sqrMagnitude < 0.01f)
                points.RemoveAt(points.Count - 1);
            return points;
        }

        private static void Push(List<Vector2> points, Vector2 point)
        {
            if (points.Count == 0 || (points[points.Count - 1] - point).sqrMagnitude >= 0.01f) points.Add(point);
        }

        private static float Position(Rect r, Vector2 p, GradientAxis axis)
        {
            float x = r.width > 0f ? (p.x - r.xMin) / r.width : 0f;
            float y = r.height > 0f ? (r.yMax - p.y) / r.height : 0f;
            switch (axis)
            {
                case GradientAxis.Horizontal: return x;
                case GradientAxis.Diagonal: return (x + y) * 0.5f;
                default: return y;
            }
        }

        private Color FillColor(Rect r, Vector2 p)
        {
            return Color.Lerp(fillStart, fillEnd, Position(r, p, fillAxis));
        }

        private Color BorderColor(Rect r, Vector2 p)
        {
            float t = Position(r, p, borderAxis);
            return t < 0.5f
                ? Color.Lerp(borderStart, borderMiddle, t * 2f)
                : Color.Lerp(borderMiddle, borderEnd, (t - 0.5f) * 2f);
        }

        private void Add(VertexHelper helper, Vector2 position, Color tone)
        {
            helper.AddVert(position, tone * color, Vector2.zero);
        }
    }
}
