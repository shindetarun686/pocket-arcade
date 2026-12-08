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
        public const float Depth = 1.2e-4f;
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
    }

    public sealed class MazeSlabGraphic : MaskableGraphic
    {
        public static Color Ground = new Color32(246, 241, 255, 255);
        public static readonly Color TileFar = new Color32(98, 76, 160, 255);
        public static readonly Color TileNear = new Color32(108, 85, 172, 255);
        public static readonly Color Grout = new Color32(33, 20, 72, 255);
        public static readonly Color NorthTop = new Color32(150, 120, 220, 255);
        public static readonly Color NorthBottom = new Color32(122, 94, 190, 255);
        public static readonly Color SideFace = new Color32(82, 60, 150, 255);

        public MazeProjection Projection;
        public bool[] Floor, Painted;
        public Color Paint = new Color32(254, 115, 222, 255);
        public Color PaintGrout = new Color32(253, 102, 217, 255);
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

        private Vector2 P(float gx, float gy) { return MazeMesh.Local(rectTransform, Projection.Project(gx, gy)); }
        private Vector2 R(float gx, float gy) { return MazeMesh.Local(rectTransform, Projection.Raise(Projection.Project(gx, gy), gy)); }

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

            // Barely visible ground plane (#FEFAE5 on #FEF9ED), a trapezoid
            // because it shares the board's perspective.
            MazeMesh.Quad(vh, P(minX - .9f, maxY + 2.1f), P(minX - .9f, minY - 1.25f), P(maxX + 1.9f, minY - 1.25f), P(maxX + 1.9f, maxY + 2.1f), MazeMesh.Alpha(Ground, alpha));

            // Wall faces visible to the camera: north faces above floor tiles,
            // and side faces whose wall lies away from the camera axis.
            Color side = MazeMesh.Alpha(SideFace, alpha), sideTop = MazeMesh.Alpha(Color.Lerp(SideFace, Color.white, .06f), alpha);
            for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
            {
                if (!IsFloor(x, y)) continue;
                if (!IsFloor(x - 1, y) && Projection.Project(x, y + .5f).x < MazeProjection.CameraX)
                {
                    Vector2 top = P(x, y), bottom = P(x, y + 1), topRaised = R(x, y), bottomRaised = R(x, y + 1);
                    MazeMesh.Quad(vh, bottom, top, topRaised, bottomRaised, side, side, sideTop, sideTop);
                    if (!(IsFloor(x, y + 1) && !IsFloor(x - 1, y + 1)))
                        MazeMesh.Quad(vh, bottom, bottomRaised, new Vector2(bottomRaised.x, bottom.y), new Vector2(bottomRaised.x, bottom.y), side);
                }
                if (!IsFloor(x + 1, y) && Projection.Project(x + 1, y + .5f).x > MazeProjection.CameraX)
                {
                    Vector2 top = P(x + 1, y), bottom = P(x + 1, y + 1), topRaised = R(x + 1, y), bottomRaised = R(x + 1, y + 1);
                    MazeMesh.Quad(vh, top, bottom, bottomRaised, topRaised, side, side, sideTop, sideTop);
                    if (!(IsFloor(x, y + 1) && !IsFloor(x + 1, y + 1)))
                        MazeMesh.Quad(vh, bottom, new Vector2(bottomRaised.x, bottom.y), bottomRaised, bottomRaised, side);
                }
            }
            for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
            {
                if (!IsFloor(x, y) || IsFloor(x, y - 1)) continue;
                Color top = MazeMesh.Alpha(NorthTop, alpha), bottom = MazeMesh.Alpha(NorthBottom, alpha);
                MazeMesh.Quad(vh, P(x, y), R(x, y), R(x + 1, y), P(x + 1, y), bottom, top, top, bottom);
            }

            // One continuous slab: every tile is a grout-coloured quad with
            // its face inset by half the 4-5 px grout line on each side.
            float inset = GroutWidth * .5f / Mathf.Max(1, Projection.Pitch);
            for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
            {
                int cell = y * n + x;
                if (!Floor[cell]) continue;
                bool painted = Painted != null && Painted[cell];
                Color grout = MazeMesh.Alpha(Grout, alpha);
                MazeMesh.Quad(vh, P(x, y + 1), P(x, y), P(x + 1, y), P(x + 1, y + 1), grout);
                float depthTop = Mathf.InverseLerp(minY, maxY + 1, y), depthBottom = Mathf.InverseLerp(minY, maxY + 1, y + 1);
                Color faceTop = painted ? Paint : Color.Lerp(TileFar, TileNear, depthTop);
                Color faceBottom = painted ? Paint : Color.Lerp(TileFar, TileNear, depthBottom);
                faceTop = MazeMesh.Alpha(faceTop, alpha); faceBottom = MazeMesh.Alpha(faceBottom, alpha);
                MazeMesh.Quad(vh, P(x + inset, y + 1 - inset), P(x + inset, y + inset), P(x + 1 - inset, y + inset), P(x + 1 - inset, y + 1 - inset),
                    faceBottom, faceTop, faceTop, faceBottom);
                // Gem face: a lit strip along the top edge and a darker lip along the bottom.
                Color shine = MazeMesh.Alpha(new Color(1, 1, 1, .28f), alpha), lip = MazeMesh.Alpha(new Color(0, 0, 0, .3f), alpha);
                MazeMesh.Quad(vh, P(x + inset, y + inset + .13f), P(x + inset, y + inset), P(x + 1 - inset, y + inset), P(x + 1 - inset, y + inset + .13f), shine);
                MazeMesh.Quad(vh, P(x + inset, y + 1 - inset), P(x + inset, y + 1 - inset - .14f), P(x + 1 - inset, y + 1 - inset - .14f), P(x + 1 - inset, y + 1 - inset), lip);
            }
        }
    }

    // Shaded white sphere lit from the front-left (core #E8E6E7, rims
    // #96969E / #848792) with a soft contact shadow to the lower right.
    public sealed class MazeBallGraphic : MaskableGraphic
    {
        private static readonly Color Rim = new Color32(176, 108, 0, 255);
        private static readonly Color Core = new Color32(255, 210, 61, 255);
        private static readonly Vector3 Light = new Vector3(-.5f, -.1f, .86f).normalized;

        private static Color Shade(float nx, float ny, float a)
        {
            float nz = Mathf.Sqrt(Mathf.Max(0, 1 - nx * nx - ny * ny));
            float lit = Mathf.Clamp01(.12f + .95f * Vector3.Dot(new Vector3(nx, ny, nz), Light));
            var c = Color.Lerp(Rim, Core, Mathf.Pow(lit, .75f));
            float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(new Vector3(nx, ny, nz), new Vector3(-.3f, .05f, .95f).normalized)), 18) * .25f;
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
