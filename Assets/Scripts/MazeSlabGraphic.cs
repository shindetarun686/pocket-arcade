using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Independently drawn Maze Paint board (125_AMAZE), measured from the
    // 2026-11-24 recording (UIReview/specs-20261124/125_AMAZE.md):
    // a recessed slab seen through a perspective camera. Row heights grow
    // towards the bottom and columns widen with them (a plane homography),
    // north-facing wall faces show as beige strips above floor tiles and the
    // inner faces of side walls show as taupe strips when they face the
    // camera. All values are 720-wide page units, y down from the page top.
    public sealed class MazeProjection
    {
        public readonly int Size;
        public readonly float Pitch, CenterX, CenterY, MidX, MidY;
        // Perspective growth per page px of depth (fitted: the recorded 7-row
        // board grows rows 71 -> 80 px and columns ~74.5 -> ~79 px).
        public const float Depth = 0f;   // flat (no perspective) in the paper mock-up
        public const float CameraX = 360;
        private readonly float _offsetY;

        public MazeProjection(int size, int minX, int maxX, int minY, int maxY, float pitch, float centerX, float centerY)
        {
            Size = size; Pitch = pitch; CenterX = centerX; CenterY = centerY;
            MidX = (minX + maxX + 1) * .5f; MidY = (minY + maxY + 1) * .5f;
            // Centre the projected tile area (not the unprojected one) on the
            // requested point, as measured (about 360, 820 on a 1612 page).
            _offsetY = 0;
            float top = Project(MidX, minY).y, bottom = Project(MidX, maxY + 1).y;
            _offsetY = centerY - (top + bottom) * .5f;
        }

        public float Scale(float gy)
        {
            float v = (gy - MidY) * Pitch;
            return 1f / (1f - Depth * v);
        }

        // Grid coordinates (cell c spans [c, c + 1]) to page coordinates.
        public Vector2 Project(float gx, float gy)
        {
            float u = (gx - MidX) * Pitch, v = (gy - MidY) * Pitch, w = 1f / (1f - Depth * v);
            return new Vector2(CenterX + u * w, CenterY + v * w + _offsetY);
        }

        public Vector2 CellCenter(int cell) { return Project(cell % Size + .5f, cell / Size + .5f); }
        public float ColumnPitch(float gy) { return Pitch * Scale(gy); }

        // A wall-top point above a floor point: north faces show about
        // 0.3 tile above the floor edge, side faces about 6 % of the
        // horizontal distance from the camera axis (scaled with the board).
        public Vector2 Raise(Vector2 floor, float gy)
        {
            float side = .06f * Pitch / 75f;
            return new Vector2(CameraX + (floor.x - CameraX) * (1 + side), floor.y - .3f * Pitch * Scale(gy));
        }
    }

    internal static class MazeMesh
    {
        public static Vector2 Local(RectTransform rect, Vector2 page)
        {
            var r = rect.rect; return new Vector2(r.xMin + page.x, r.yMax - page.y);
        }

        public static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int at = vh.currentVertCount;
            vh.AddVert(a, ca, Vector2.zero); vh.AddVert(b, cb, Vector2.zero); vh.AddVert(c, cc, Vector2.zero); vh.AddVert(d, cd, Vector2.zero);
            vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
        }

        public static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            Quad(vh, a, b, c, d, color, color, color, color);
        }

        public static Color Alpha(Color c, float a) { c.a *= a; return c; }

        // Rounded rectangle (local mesh coordinates, y up) filled with a vertical two-colour gradient.
        public static void RoundRect(VertexHelper vh, float left, float bottom, float right, float top, float radius, Color bottomColor, Color topColor)
        {
            float w = right - left, h = top - bottom;
            if (w <= 0 || h <= 0) return;
            radius = Mathf.Min(radius, Mathf.Min(w, h) * .5f);
            const int seg = 3;
            int at = vh.currentVertCount;
            vh.AddVert(new Vector2((left + right) * .5f, (bottom + top) * .5f), Color.Lerp(bottomColor, topColor, .5f), Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner == 0 || corner == 3 ? right - radius : left + radius;
                float cy = corner < 2 ? top - radius : bottom + radius;
                for (int i = 0; i <= seg; i++)
                {
                    float a = (corner * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                    var p = new Vector2(cx + Mathf.Cos(a) * radius, cy + Mathf.Sin(a) * radius);
                    vh.AddVert(p, Color.Lerp(bottomColor, topColor, (p.y - bottom) / h), Vector2.zero);
                }
            }
            int count = 4 * (seg + 1);
            for (int i = 0; i < count; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % count);
        }
    }

    // Paper mock-up board: a dark plum frame holding a flat grid of raised plum wall tiles and cream floor
    // tiles; painted floor cells get a crimson brush stroke that joins neighbouring painted cells.
    public sealed class MazeSlabGraphic : MaskableGraphic
    {
        public static Color Ground = Color.clear;
        public static readonly Color FrameOuter = new Color32(35, 26, 41, 255);
        public static readonly Color FrameInner = new Color32(45, 36, 52, 255);
        public static readonly Color WallTop = new Color32(100, 84, 112, 255);
        public static readonly Color WallBottom = new Color32(66, 52, 78, 255);
        public static readonly Color FloorTop = new Color32(249, 243, 230, 255);
        public static readonly Color FloorBottom = new Color32(234, 224, 203, 255);

        public MazeProjection Projection;
        public bool[] Floor, Painted;
        public Color Paint = new Color32(186, 69, 105, 255);
        public Color PaintGrout = new Color32(186, 69, 105, 255);
        public float GroutWidth = 4.5f;

        public void SetPainted(int cell, bool value)
        {
            if (Painted == null || cell < 0 || cell >= Painted.Length || Painted[cell] == value) return;
            Painted[cell] = value; SetVerticesDirty();
        }

        private bool IsFloor(int x, int y)
        {
            int n = Projection.Size;
            return x >= 0 && y >= 0 && x < n && y < n && Floor[y * n + x];
        }

        private bool IsPainted(int x, int y)
        {
            int n = Projection.Size;
            return Painted != null && x >= 0 && y >= 0 && x < n && y < n && Floor[y * n + x] && Painted[y * n + x];
        }

        private Vector2 P(float gx, float gy) { return MazeMesh.Local(rectTransform, Projection.Project(gx, gy)); }

        // Rounded box between two grid points, shifted down by dy mesh units.
        private void Box(VertexHelper vh, float gx0, float gy0, float gx1, float gy1, float radiusFraction, Color bottom, Color top, float alpha, float dy = 0)
        {
            Vector2 a = P(gx0, gy0), b = P(gx1, gy1);
            float l = Mathf.Min(a.x, b.x), r = Mathf.Max(a.x, b.x), lo = Mathf.Min(a.y, b.y), hi = Mathf.Max(a.y, b.y);
            MazeMesh.RoundRect(vh, l, lo - dy, r, hi - dy, radiusFraction * (r - l), MazeMesh.Alpha(bottom, alpha), MazeMesh.Alpha(top, alpha));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Projection == null || Floor == null) return;
            int n = Projection.Size; float alpha = color.a;
            int minX = n, maxX = -1, minY = n, maxY = -1;
            for (int i = 0; i < Floor.Length; i++) if (Floor[i])
            {
                minX = Mathf.Min(minX, i % n); maxX = Mathf.Max(maxX, i % n); minY = Mathf.Min(minY, i / n); maxY = Mathf.Max(maxY, i / n);
            }
            if (maxX < 0) return;
            int x0 = minX - 1, x1 = maxX + 1, y0 = minY - 1, y1 = maxY + 1;
            float pitch = Mathf.Max(1, Projection.Pitch);

            // Frame: dark outer edge, slightly lighter body, round the whole wall ring.
            Vector2 tl = P(x0, y0), br = P(x1 + 1, y1 + 1);
            float fl = Mathf.Min(tl.x, br.x), fr = Mathf.Max(tl.x, br.x), fb = Mathf.Min(tl.y, br.y), ft = Mathf.Max(tl.y, br.y);
            float pad = Mathf.Max(8, pitch * .14f);
            MazeMesh.RoundRect(vh, fl - pad, fb - pad, fr + pad, ft + pad, 26, MazeMesh.Alpha(FrameOuter, alpha), MazeMesh.Alpha(FrameOuter, alpha));
            MazeMesh.RoundRect(vh, fl - pad + 3, fb - pad + 3, fr + pad - 3, ft + pad - 3, 23, MazeMesh.Alpha(FrameInner, alpha), MazeMesh.Alpha(FrameInner, alpha));

            float inset = GroutWidth * .5f / pitch;
            Color lipWall = new Color(.08f, .05f, .1f, .55f), lipFloor = new Color(.08f, .05f, .1f, .3f), shine = new Color(1, 1, 1, .3f);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                bool floor = IsFloor(x, y);
                float lift = pitch * .05f;
                Box(vh, x + inset, y + inset, x + 1 - inset, y + 1 - inset, .14f, floor ? lipFloor : lipWall, floor ? lipFloor : lipWall, alpha, lift);
                if (floor) Box(vh, x + inset, y + inset, x + 1 - inset, y + 1 - inset, .14f, FloorBottom, FloorTop, alpha);
                else
                {
                    Box(vh, x + inset, y + inset, x + 1 - inset, y + 1 - inset, .14f, WallBottom, WallTop, alpha);
                    Box(vh, x + .2f, y + inset + .06f, x + .8f, y + inset + .1f, .5f, shine, shine, alpha);
                }
            }

            // Painted cells: a brush-stroke block per cell plus bridges to painted neighbours.
            for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
            {
                if (!IsPainted(x, y)) continue;
                int hash = unchecked((x * 73856093) ^ (y * 19349663)) & 7;
                float v = hash / 7f;
                Color top = Color.Lerp(Paint, Color.white, .08f + .08f * v), bottom = Color.Lerp(Paint, Color.black, .08f + .1f * (1 - v));
                Box(vh, x + .1f, y + .1f, x + .9f, y + .9f, .24f, bottom, top, alpha);
                if (IsPainted(x + 1, y)) Box(vh, x + .5f, y + .1f, x + 1.5f, y + .9f, 0, bottom, top, alpha);
                if (IsPainted(x, y + 1)) Box(vh, x + .1f, y + .5f, x + .9f, y + 1.5f, 0, bottom, top, alpha);
            }
        }
    }

    // Shaded white sphere lit from the front-left (core #E8E6E7, rims
    // #96969E / #848792) with a soft contact shadow to the lower right.
    public sealed class MazeBallGraphic : MaskableGraphic
    {
        public static Color Rim = new Color32(112, 24, 56, 255);
        public static Color Core = new Color32(176, 44, 88, 255);
        private static readonly Vector3 Light = new Vector3(-.5f, -.1f, .86f).normalized;

        private static Color Shade(float nx, float ny, float a)
        {
            float nz = Mathf.Sqrt(Mathf.Max(0, 1 - nx * nx - ny * ny));
            float lit = Mathf.Clamp01(.12f + .95f * Vector3.Dot(new Vector3(nx, ny, nz), Light));
            var c = Color.Lerp(Rim, Core, Mathf.Pow(lit, .75f));
            float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(new Vector3(nx, ny, nz), new Vector3(-.3f, .05f, .95f).normalized)), 30) * .6f;
            c = Color.Lerp(c, Color.white, spec); c.a = a; return c;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect; Vector2 c = r.center;
            float rx = r.width * .5f, ry = r.height * .5f, alpha = color.a;
            const int segments = 40, rings = 9;
            // Soft contact shadow (about 30 % darker over the paint).
            int at = vh.currentVertCount;
            Vector2 sc = c + new Vector2(rx * .16f, -ry * .2f);
            vh.AddVert(sc, new Color(.12f, 0, .1f, .34f * alpha), Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments;
                vh.AddVert(sc + new Vector2(Mathf.Cos(a) * rx * 1.08f, Mathf.Sin(a) * ry * .98f), new Color(.12f, 0, .1f, 0), Vector2.zero);
                if (i > 0) vh.AddTriangle(at, at + i, at + i + 1);
            }
            // Sphere: concentric rings with per-vertex lighting.
            at = vh.currentVertCount;
            vh.AddVert(c, Shade(0, 0, alpha), Vector2.zero);
            for (int ring = 1; ring <= rings; ring++)
            {
                float k = Mathf.Sin(ring / (float)rings * Mathf.PI * .5f);
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2 / segments, nx = Mathf.Cos(a) * k * .985f, ny = Mathf.Sin(a) * k * .985f;
                    vh.AddVert(c + new Vector2(Mathf.Cos(a) * rx * k, Mathf.Sin(a) * ry * k), Shade(nx, ny, alpha), Vector2.zero);
                }
            }
            for (int i = 0; i < segments; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % segments);
            for (int ring = 1; ring < rings; ring++)
            {
                int inner = at + 1 + (ring - 1) * segments, outer = inner + segments;
                for (int i = 0; i < segments; i++)
                {
                    int j = (i + 1) % segments;
                    vh.AddTriangle(inner + i, outer + i, outer + j); vh.AddTriangle(inner + i, outer + j, inner + j);
                }
            }
            // One-pixel feathered edge.
            int last = at + 1 + (rings - 1) * segments, feather = vh.currentVertCount;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments;
                var edge = Shade(Mathf.Cos(a) * .985f, Mathf.Sin(a) * .985f, 0);
                vh.AddVert(c + new Vector2(Mathf.Cos(a) * (rx + 1.2f), Mathf.Sin(a) * (ry + 1.2f)), edge, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % segments;
                vh.AddTriangle(last + i, feather + i, feather + j); vh.AddTriangle(last + i, feather + j, last + j);
            }
        }
    }

    // Tapered ribbon between two page points: the white comet trail behind
    // the rolling ball (zero width at the tail) and the hint line.
    public sealed class MazeRibbonGraphic : MaskableGraphic
    {
        public Vector2 Head, Tail;
        public float HeadWidth = 48, TailWidth, HeadAlpha = .55f, TailAlpha, Taper = .6f;

        public void Set(Vector2 head, Vector2 tail, float alphaScale)
        {
            Head = head; Tail = tail; var c = color; c.a = alphaScale; color = c; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 delta = Head - Tail;
            if (delta.sqrMagnitude < 1 || color.a <= .001f) return;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized;
            const int steps = 14;
            int at = vh.currentVertCount;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, shape = Mathf.Pow(t, Taper);
                float width = Mathf.Lerp(TailWidth, HeadWidth, shape) * .5f;
                Color tint = color; tint.a = color.a * Mathf.Lerp(TailAlpha, HeadAlpha, Mathf.Pow(t, 1.3f));
                Vector2 point = Vector2.Lerp(Tail, Head, t);
                vh.AddVert(MazeMesh.Local(rectTransform, point + normal * width), tint, Vector2.zero);
                vh.AddVert(MazeMesh.Local(rectTransform, point - normal * width), tint, Vector2.zero);
                if (i > 0) { int k = at + i * 2; vh.AddTriangle(k - 2, k, k + 1); vh.AddTriangle(k - 2, k + 1, k - 1); }
            }
        }
    }

    // Hollow square (board-complete ghost frames and rising squares). An
    // optional lighter band marks the visible top face of a raised frame.
    public sealed class MazeOutlineGraphic : MaskableGraphic
    {
        public float Stroke = 4;
        public float TopBand;
        public Color TopColor = new Color(1, 1, 1, .5f);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect; float s = Mathf.Min(Stroke, Mathf.Min(r.width, r.height) * .5f);
            Color c = color;
            MazeMesh.Quad(vh, new Vector2(r.xMin, r.yMax - s), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMax - s), c);
            MazeMesh.Quad(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMin + s), new Vector2(r.xMax, r.yMin + s), new Vector2(r.xMax, r.yMin), c);
            MazeMesh.Quad(vh, new Vector2(r.xMin, r.yMin + s), new Vector2(r.xMin, r.yMax - s), new Vector2(r.xMin + s, r.yMax - s), new Vector2(r.xMin + s, r.yMin + s), c);
            MazeMesh.Quad(vh, new Vector2(r.xMax - s, r.yMin + s), new Vector2(r.xMax - s, r.yMax - s), new Vector2(r.xMax, r.yMax - s), new Vector2(r.xMax, r.yMin + s), c);
            if (TopBand > 0)
            {
                // The band fades with the frame (frames start at about 35 % alpha).
                Color band = TopColor; band.a *= Mathf.Clamp01(color.a / .35f);
                float h = Mathf.Min(TopBand, r.height - s * 2);
                MazeMesh.Quad(vh, new Vector2(r.xMin + s, r.yMax - s - h), new Vector2(r.xMin + s, r.yMax - s), new Vector2(r.xMax - s, r.yMax - s), new Vector2(r.xMax - s, r.yMax - s - h), band);
            }
        }
    }
}
