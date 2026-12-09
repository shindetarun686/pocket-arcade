using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Water Sort glass and liquid, measured from the original recording
    // (UIReview/specs-20261124/99_WATERSORT.md, section 2): 100 px lip, 82 px
    // body, 304 px tall with a radius-41 rounded end, 4 units of 61 px under a
    // 51 px headspace. Geometry is authored in those 100 x 304 design units
    // (y up from the outer bottom) and scaled to the rect. Independently drawn.
    // Layers are immutable bottom-first model snapshots; transfer is visual only.
    public sealed class ReferenceTubeGraphic : MaskableGraphic
    {
        public int[] Layers;
        public Color[] Palette;
        public bool Locked;

        public const float DesignWidth = 100, DesignHeight = 304;
        private const float WallLeft = 10.75f, WallRight = 89.25f, Middle = 50, BottomCenter = 41, Radius = 39.25f;
        private const float CavityTop = 280, FlareStart = 279, LipLine = 302.25f, Stroke = 3.5f;
        private const float FullLevel = 253, UnitHeight = 61, CupTop = 67;
        private const int MaxPoints = 96;

        private static readonly Color Outline = new Color32(246, 241, 232, 255);       // paper white
        private static readonly Color CupOutline = new Color32(232, 224, 210, 255);    // paper white
        private static readonly Color Dash = new Color32(226, 214, 192, 220);          // dashes on the wood
        private static readonly Color Glint = new Color32(236, 228, 214, 255);
        private static readonly Color ShadowTint = new Color32(31, 26, 42, 255);       // #1F1A2A

        private readonly Vector2[] _cavity = new Vector2[MaxPoints];
        private readonly Vector2[] _contour = new Vector2[MaxPoints];
        private readonly Vector2[] _workA = new Vector2[MaxPoints];
        private readonly Vector2[] _workB = new Vector2[MaxPoints];
        private readonly float[] _boundaries = new float[5];
        private int _cavityCount, _contourCount, _arcEnd, _wallTop, _lipEnd;
        private VertexHelper _mesh;
        private Rect _rect;
        private float _sx = 1, _sy = 1;
        private float _transfer, _tilt;
        private int _incoming = -1;

        public int FilledLayers
        {
            get
            {
                int count = 0;
                if (Layers != null) while (count < Layers.Length && count < 4 && Layers[count] >= 0) count++;
                return count;
            }
        }

        public float VisibleUnits { get { return Mathf.Clamp(FilledLayers + _transfer, 0, 4); } }

        // An animation may drain existing layers or add a fractional incoming layer.
        // No array is resized and the model snapshot is never edited.
        public void SetPresentation(float transferUnits, int incomingColor, float tiltDegrees)
        {
            _transfer = transferUnits; _incoming = incomingColor; _tilt = tiltDegrees;
            SetVerticesDirty();
        }

        public void ResetPresentation() { SetPresentation(0, -1, 0); }

        // Upright liquid surface height (design units) holding the given units.
        // Units are 61 px bands; the bottom band also fills the rounded end.
        public static float LevelY(float units)
        {
            units = Mathf.Clamp(units, 0, 4);
            if (units < 1) return Mathf.Lerp(BottomCenter - Radius, FullLevel - 3 * UnitHeight, units);
            return FullLevel - (4 - units) * UnitHeight;
        }

        // Rect-local centre point of the (upright) liquid surface.
        public Vector2 SurfaceLocal()
        {
            var r = rectTransform.rect;
            return new Vector2(r.xMin + Middle * r.width / DesignWidth, r.yMin + LevelY(VisibleUnits) * r.height / DesignHeight);
        }

        private Vector2 Point(Vector2 p) { return new Vector2(_rect.xMin + p.x * _sx, _rect.yMin + p.y * _sy); }

        private void Polygon(Vector2[] points, int count, Color tint)
        {
            if (count < 3) return;
            int start = _mesh.currentVertCount;
            tint *= color;
            for (int i = 0; i < count; i++) _mesh.AddVert(Point(points[i]), tint, Vector2.zero);
            for (int i = 1; i < count - 1; i++) _mesh.AddTriangle(start, start + i, start + i + 1);
        }

        private void Line(Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 pa = Point(a), pb = Point(b);
            Vector2 delta = pb - pa;
            if (delta.sqrMagnitude < .0001f) return;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized * width * .5f;
            int i = _mesh.currentVertCount;
            tint *= color;
            _mesh.AddVert(pa - normal, tint, Vector2.zero); _mesh.AddVert(pa + normal, tint, Vector2.zero);
            _mesh.AddVert(pb + normal, tint, Vector2.zero); _mesh.AddVert(pb - normal, tint, Vector2.zero);
            _mesh.AddTriangle(i, i + 1, i + 2); _mesh.AddTriangle(i, i + 2, i + 3);
        }

        private void Disc(Vector2 center, float radius, Color tint, int segments)
        {
            Vector2 c = Point(center);
            tint *= color;
            int start = _mesh.currentVertCount;
            _mesh.AddVert(c, tint, Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.PI * 2 * i / segments;
                _mesh.AddVert(c + new Vector2(Mathf.Cos(a) * radius * _sx, Mathf.Sin(a) * radius * _sy), tint, Vector2.zero);
                if (i > 0) _mesh.AddTriangle(start, start + i, start + i + 1);
            }
        }

        private void Geometry()
        {
            if (_cavityCount != 0) return;
            // Liquid cavity: rounded end, straight walls, cut below the flare.
            for (int i = 0; i <= 32; i++)
            {
                float angle = Mathf.PI + Mathf.PI * i / 32;
                _cavity[_cavityCount++] = new Vector2(Middle + Radius * Mathf.Cos(angle), BottomCenter + Radius * Mathf.Sin(angle));
            }
            _cavity[_cavityCount++] = new Vector2(WallRight, CavityTop);
            _cavity[_cavityCount++] = new Vector2(WallLeft, CavityTop);
            // Stroke centre line: bottom arc, right wall, flared lip, left wall.
            for (int i = 0; i <= 32; i++)
            {
                float angle = Mathf.PI + Mathf.PI * i / 32;
                _contour[_contourCount++] = new Vector2(Middle + Radius * Mathf.Cos(angle), BottomCenter + Radius * Mathf.Sin(angle));
            }
            _arcEnd = _contourCount - 1;
            _contour[_contourCount++] = new Vector2(WallRight, FlareStart);
            _wallTop = _contourCount - 1;
            _contour[_contourCount++] = new Vector2(90.5f, 286);
            _contour[_contourCount++] = new Vector2(93.5f, 292);
            _contour[_contourCount++] = new Vector2(97f, 296.5f);
            _contour[_contourCount++] = new Vector2(98.25f, 299.5f);
            _contour[_contourCount++] = new Vector2(97.5f, LipLine);
            _contour[_contourCount++] = new Vector2(2.5f, LipLine);
            _contour[_contourCount++] = new Vector2(1.75f, 299.5f);
            _contour[_contourCount++] = new Vector2(3f, 296.5f);
            _contour[_contourCount++] = new Vector2(6.5f, 292);
            _contour[_contourCount++] = new Vector2(9.5f, 286);
            _contour[_contourCount++] = new Vector2(WallLeft, FlareStart);
            _lipEnd = _contourCount - 1;
        }

        private static int Clip(Vector2[] input, int count, Vector2[] output, Vector2 normal, float boundary)
        {
            if (count == 0) return 0;
            int written = 0;
            Vector2 previous = input[count - 1];
            float previousDistance = Vector2.Dot(normal, previous) - boundary;
            for (int i = 0; i < count; i++)
            {
                Vector2 current = input[i];
                float distance = Vector2.Dot(normal, current) - boundary;
                bool inside = distance <= 0, previousInside = previousDistance <= 0;
                if (inside != previousInside && written < MaxPoints)
                    output[written++] = Vector2.LerpUnclamped(previous, current, previousDistance / (previousDistance - distance));
                if (inside && written < MaxPoints) output[written++] = current;
                previous = current; previousDistance = distance;
            }
            return written;
        }

        private static float Area(Vector2[] points, int count)
        {
            if (count < 3) return 0;
            float twiceArea = 0;
            Vector2 previous = points[count - 1];
            for (int i = 0; i < count; i++)
            {
                twiceArea += previous.x * points[i].y - points[i].x * previous.y;
                previous = points[i];
            }
            return Mathf.Abs(twiceArea) * .5f;
        }

        private float PlaneForArea(float wanted, Vector2 up, float low, float high)
        {
            if (wanted <= .000001f) return low;
            for (int i = 0; i < 18; i++)
            {
                float mid = (low + high) * .5f;
                int count = Clip(_cavity, _cavityCount, _workA, up, mid);
                if (Area(_workA, count) < wanted) low = mid; else high = mid;
            }
            return (low + high) * .5f;
        }

        private float UprightArea(float units)
        {
            int count = Clip(_cavity, _cavityCount, _workA, Vector2.up, LevelY(units));
            return Area(_workA, count);
        }

        // Soft drop shadow to the right of and below the glass (#1F1A2A).
        private void Shadow()
        {
            const int steps = 40;
            Vector2 shift = new Vector2(4, -3);
            int previous = -1;
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p, n;
                if (i <= 8)
                {
                    float y = Mathf.Lerp(FlareStart - 6, BottomCenter, i / 8f);
                    p = new Vector2(WallRight + Stroke * .5f, y); n = Vector2.right;
                }
                else
                {
                    float angle = -Mathf.PI * (i - 8) / (steps - 8);
                    n = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    p = new Vector2(Middle, BottomCenter) + n * (Radius + Stroke * .5f);
                }
                float weight = Mathf.Clamp01(.6f * n.x - .6f * n.y + .3f);
                if (i <= 8) weight *= Mathf.Clamp01((FlareStart - p.y) / 40f);
                Color inner = ShadowTint; inner.a = .85f * weight; inner *= color;
                Color outer = ShadowTint; outer.a = 0;
                int at = _mesh.currentVertCount;
                _mesh.AddVert(Point(p), inner, Vector2.zero);
                _mesh.AddVert(Point(p + n * 10 + shift), outer, Vector2.zero);
                if (previous >= 0) { _mesh.AddTriangle(previous, previous + 1, at + 1); _mesh.AddTriangle(previous, at + 1, at); }
                previous = at;
            }
        }

        private void Band(float left, float right, float top, Color tint)
        {
            int count = Clip(_cavity, _cavityCount, _workA, Vector2.right, right);
            count = Clip(_workA, count, _workB, Vector2.left, -left);
            if (top < CavityTop) { count = Clip(_workB, count, _workA, Vector2.up, top); Polygon(_workA, count, tint); }
            else Polygon(_workB, count, tint);
        }

        private void Dashed(Vector2[] points, int count, float dash, float gap, float width, Color tint)
        {
            float phase = 0;
            for (int i = 0; i < count - 1; i++)
            {
                Vector2 a = points[i], b = points[i + 1];
                float length = Vector2.Distance(a, b), at = 0;
                while (at < length)
                {
                    float cycle = phase % (dash + gap);
                    float step = cycle < dash ? Mathf.Min(dash - cycle, length - at) : Mathf.Min(dash + gap - cycle, length - at);
                    if (cycle < dash) Line(Vector2.Lerp(a, b, at / length), Vector2.Lerp(a, b, (at + step) / length), width, tint);
                    at += step; phase += step;
                    if (step <= .0001f) break;
                }
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); _mesh = vh;
            if (Layers == null || Palette == null || Palette.Length == 0) return;
            Geometry();
            _rect = rectTransform.rect;
            _sx = _rect.width / DesignWidth; _sy = _rect.height / DesignHeight;
            float stroke = Stroke * _sx;
            if (Locked)
            {
                // Locked slot: dashed upper glass, solid cup with a highlight.
                Band(12.3f, 29.5f, CupTop, new Color(1, 1, 1, .15f));
                int upper = 0;
                _workA[upper++] = new Vector2(WallLeft, CupTop);
                for (int i = _lipEnd; i >= _wallTop; i--) _workA[upper++] = _contour[i];
                _workA[upper++] = new Vector2(WallRight, CupTop);
                Dashed(_workA, upper, 12, 12, 4 * _sx, Dash);
                int cupEnd = _arcEnd;
                for (int i = 0; i < cupEnd; i++) Line(_contour[i], _contour[i + 1], stroke, CupOutline);
                for (int i = 0; i <= cupEnd; i++) Disc(_contour[i], Stroke * .5f, CupOutline, 8);
                Line(new Vector2(WallLeft, BottomCenter), new Vector2(WallLeft, CupTop), stroke, CupOutline);
                Line(new Vector2(WallRight, BottomCenter), new Vector2(WallRight, CupTop), stroke, CupOutline);
                Line(new Vector2(WallLeft, CupTop), new Vector2(WallRight, CupTop), stroke, CupOutline);
                Disc(new Vector2(WallLeft, CupTop), Stroke * .5f, CupOutline, 8);
                Disc(new Vector2(WallRight, CupTop), Stroke * .5f, CupOutline, 8);
                return;
            }

            Shadow();
            float radians = _tilt * Mathf.Deg2Rad;
            // The glass rotates, but liquid interfaces stay level with the page.
            Vector2 up = new Vector2(Mathf.Sin(radians) * _sx, Mathf.Cos(radians) * _sy);
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < _cavityCount; i++)
            {
                float projection = Vector2.Dot(up, _cavity[i]);
                low = Mathf.Min(low, projection); high = Mathf.Max(high, projection);
            }
            int filled = FilledLayers;
            float total = VisibleUnits;
            // Faint glass body so empty tubes read as glass on the board.
            Band(WallLeft, WallRight, CavityTop + 1, new Color(1, 1, 1, .07f));
            _boundaries[0] = low - .001f;
            for (int i = 1; i <= 4; i++)
                _boundaries[i] = PlaneForArea(UprightArea(Mathf.Min(i, total)), up, low, high);
            for (int layer = 0; layer < 4; layer++)
            {
                if (layer >= total) break;
                int index = layer < filled ? Layers[layer] : _incoming;
                if (index < 0) continue;
                int upperCount = Clip(_cavity, _cavityCount, _workA, up, _boundaries[layer + 1]);
                int regionCount = Clip(_workA, upperCount, _workB, -up, -_boundaries[layer]);
                Polygon(_workB, regionCount, Palette[index % Palette.Length]);
            }
            // Thin dark line between layers (upright glass only).
            if (Mathf.Abs(_tilt) < .01f)
                for (int i = 1; i < 4 && i < total; i++)
                {
                    float level = LevelY(i);
                    Line(new Vector2(WallLeft + 1, level), new Vector2(WallRight - 1, level), 3f * _sy, new Color(.16f, .1f, .13f, .85f));
                }
            // Reflections belong to the glass: a 17 px band at about 15% white
            // on the left (over liquid too) and a faint darker band on the right.
            Band(12.3f, 29.5f, CavityTop + 1, new Color(1, 1, 1, .15f));
            Band(78f, 87f, CavityTop + 1, new Color(0, 0, 0, .05f));
            for (int i = 0; i < _contourCount; i++) Line(_contour[i], _contour[(i + 1) % _contourCount], stroke, Outline);
            for (int i = 0; i < _contourCount; i++) Disc(_contour[i], Stroke * .5f, Outline, 8);
            // Lip glint: grey pill and a small dot just inside the rim.
            Line(new Vector2(28.5f, 291.5f), new Vector2(49.5f, 291.5f), 9 * _sy, Glint);
            Disc(new Vector2(28.5f, 291.5f), 4.5f, Glint, 10);
            Disc(new Vector2(49.5f, 291.5f), 4.5f, Glint, 10);
            Disc(new Vector2(13.5f, 291), 4f, Glint, 10);
        }
    }
}
