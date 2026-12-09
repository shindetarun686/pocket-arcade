using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // One Pointers line: rounded corners (radius half a cell), round tail and
    // an arrow head. Offset slides the visible window forward along the path
    // plus its exit line, so the pointer moves head-first like the recording.
    public sealed class PointerPathGraphic : MaskableGraphic
    {
        public enum Look { Normal, Mistake, Hint, Rainbow }
        public static Color Ink = new Color32(46, 27, 82, 255);
        public static readonly Color MistakeInk = new Color32(192, 57, 43, 255);
        public static readonly Color HintInk = new Color32(79, 134, 184, 255);
        // Per-line colour of the Normal look; transparent (default) uses Ink.
        public Color Body = Color.clear;

        public float Cell = 28.8f;
        public Look Style;
        public float Offset;
        public float HuePhase;
        // Board entry: fraction of the body shown, growing back from the head.
        public float Reveal = 1;
        private readonly List<Vector2> _samples = new List<Vector2>();
        private readonly List<float> _distance = new List<float>();
        private float _length;

        public float Length { get { return _length; } }
        public float TotalLength { get { return _distance.Count > 0 ? _distance[_distance.Count - 1] : 0; } }

        // points: grid centres tail..head, then one point beyond the board edge.
        public void SetPath(IList<Vector2> points, int bodyPoints)
        {
            _samples.Clear(); _distance.Clear();
            float r = Cell * .4f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 p = points[i];
                bool corner = i > 0 && i < points.Count - 1;
                if (corner)
                {
                    Vector2 a = (p - points[i - 1]).normalized, b = (points[i + 1] - p).normalized;
                    if (Vector2.Dot(a, b) < .99f)
                    {
                        // Quarter arc from p - a*r to p + b*r around the inner corner.
                        Vector2 start = p - a * r, end = p + b * r;
                        for (int k = 0; k <= 8; k++)
                        {
                            float t = k / 8f;
                            // Quadratic Bezier through the corner approximates the arc.
                            Vector2 q = (1 - t) * (1 - t) * start + 2 * (1 - t) * t * p + t * t * end;
                            Add(q);
                        }
                        if (i == bodyPoints - 1) _length = _distance[_distance.Count - 1] + r;
                        continue;
                    }
                }
                Add(p);
                if (i == bodyPoints - 1) _length = _distance[_distance.Count - 1];
            }
            SetVerticesDirty();
        }

        private void Add(Vector2 p)
        {
            if (_samples.Count == 0) { _samples.Add(p); _distance.Add(0); return; }
            Vector2 last = _samples[_samples.Count - 1];
            float step = Vector2.Distance(last, p);
            if (step < .01f) return;
            // Subdivide long straight runs so colour gradients stay smooth.
            int pieces = Mathf.Max(1, Mathf.CeilToInt(step / (Cell * .34f)));
            float baseDistance = _distance[_distance.Count - 1];
            for (int k = 1; k <= pieces; k++)
            {
                _samples.Add(Vector2.Lerp(last, p, k / (float)pieces));
                _distance.Add(baseDistance + step * k / pieces);
            }
        }

        public Vector2 PointAt(float distance, out Vector2 tangent)
        {
            tangent = Vector2.right;
            if (_samples.Count < 2) return _samples.Count > 0 ? _samples[0] : Vector2.zero;
            distance = Mathf.Clamp(distance, 0, TotalLength);
            int i = 1;
            while (i < _distance.Count - 1 && _distance[i] < distance) i++;
            float span = Mathf.Max(.0001f, _distance[i] - _distance[i - 1]);
            tangent = (_samples[i] - _samples[i - 1]).normalized;
            return Vector2.Lerp(_samples[i - 1], _samples[i], (distance - _distance[i - 1]) / span);
        }

        private Color Tint(float along)
        {
            switch (Style)
            {
                case Look.Mistake: return MistakeInk;
                case Look.Hint: return HintInk;
                case Look.Rainbow:
                    float hue = Mathf.Repeat(HuePhase + along / Mathf.Max(1, _length) * .8f, 1);
                    return Color.HSVToRGB(hue, .78f, .95f);
                default: return Body.a > 0 ? Body : Ink;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_samples.Count < 2 || _length <= 0) return;
            float width = Mathf.Max(3f, Cell * .22f), half = width * .5f;
            float arrowLength = Cell * .72f, arrowHalf = Cell * .4f;
            float from = Offset + _length * (1 - Mathf.Clamp01(Reveal)), tip = Offset + _length, strokeEnd = tip - arrowLength * .8f;
            if (from >= TotalLength) return;
            // Stroke between `from` and the base of the arrow head.
            int previousLeft = -1;
            Vector2 tangent;
            var points = new List<float> { from };
            for (int i = 0; i < _distance.Count; i++) if (_distance[i] > from && _distance[i] < strokeEnd) points.Add(_distance[i]);
            points.Add(Mathf.Max(from, strokeEnd));
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 p = PointAt(points[i], out tangent);
                Vector2 normal = new Vector2(-tangent.y, tangent.x) * half;
                Color c = Tint(points[i] - from);
                int at = vh.currentVertCount;
                vh.AddVert(p + normal, c, Vector2.zero); vh.AddVert(p - normal, c, Vector2.zero);
                if (previousLeft >= 0) { vh.AddTriangle(previousLeft, previousLeft + 1, at + 1); vh.AddTriangle(previousLeft, at + 1, at); }
                previousLeft = at;
            }
            // Round tail cap.
            Vector2 tail = PointAt(from, out tangent);
            Disc(vh, tail, half, Tint(0));
            // Arrow head (may already be past the edge while leaving).
            Vector2 head = PointAt(Mathf.Min(tip, TotalLength), out tangent);
            if (tip > TotalLength) head += tangent * (tip - TotalLength);
            Vector2 side = new Vector2(-tangent.y, tangent.x);
            Color headColor = Tint(_length);
            int h = vh.currentVertCount;
            vh.AddVert(head, headColor, Vector2.zero);
            vh.AddVert(head - tangent * arrowLength + side * arrowHalf, headColor, Vector2.zero);
            vh.AddVert(head - tangent * arrowLength - side * arrowHalf, headColor, Vector2.zero);
            vh.AddTriangle(h, h + 1, h + 2);
        }

        private static void Disc(VertexHelper vh, Vector2 center, float radius, Color c)
        {
            int at = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            for (int i = 0; i <= 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, c, Vector2.zero);
                if (i > 0) vh.AddTriangle(at, at + i, at + i + 1);
            }
        }
    }

    // Faint dot at every grid point of the Pointers board.
    public sealed class PointerDotsGraphic : MaskableGraphic
    {
        public int Columns, Rows;
        public float Cell;
        public Vector2 Origin;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float r = Mathf.Max(1.3f, Cell * .075f);
            for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Columns; x++)
            {
                Vector2 c = Origin + new Vector2((x + .5f) * Cell, -(y + .5f) * Cell);
                int at = vh.currentVertCount;
                vh.AddVert(c + new Vector2(-r, -r), color, Vector2.zero); vh.AddVert(c + new Vector2(-r, r), color, Vector2.zero);
                vh.AddVert(c + new Vector2(r, r), color, Vector2.zero); vh.AddVert(c + new Vector2(r, -r), color, Vector2.zero);
                vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
            }
        }
    }

    public sealed class PointerHeartGraphic : MaskableGraphic
    {
        // A heart tinted with LostTint is drawn as an outline (an empty slot).
        public static readonly Color LostTint = new Color32(214, 205, 190, 255);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect; var points = new List<Vector3>();
            NutsSymbols.Outline(NutsSymbols.Heart, points);
            Vector2 center = r.center + new Vector2(0, -r.height * .04f);
            float scale = Mathf.Min(r.width, r.height) * .5f;
            if (color == LostTint)
            {
                int ring = vh.currentVertCount;
                foreach (var p in points)
                {
                    Vector2 o = center + new Vector2(p.x, p.y) * scale, n = center + new Vector2(p.x, p.y) * scale * .78f;
                    vh.AddVert(o, color, Vector2.zero); vh.AddVert(n, color, Vector2.zero);
                }
                for (int i = 0; i < points.Count; i++)
                {
                    int a = ring + i * 2, b = ring + (i + 1) % points.Count * 2;
                    vh.AddTriangle(a, a + 1, b + 1); vh.AddTriangle(a, b + 1, b);
                }
                return;
            }
            int at = vh.currentVertCount;
            vh.AddVert(center + new Vector2(0, -.1f * scale), color, Vector2.zero);
            foreach (var p in points) vh.AddVert(center + new Vector2(p.x, p.y) * scale, color, Vector2.zero);
            for (int i = 0; i < points.Count; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % points.Count);
        }
    }

    // Reports taps on the board in its local coordinates.
    public sealed class PointerBoardInput : MonoBehaviour, IPointerClickHandler
    {
        public System.Action<Vector2> Tapped;
        public void OnPointerClick(PointerEventData eventData)
        {
            Vector2 local;
            if (Tapped != null && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, eventData.position, eventData.pressEventCamera, out local))
                Tapped(local);
        }
    }
}
