using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Independently drawn uGUI geometry. Decorative only; never receives input.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GameplayGlyph : MaskableGraphic
    {
        public string Kind = "ring";
        public float Weight = 3;
        public float Spin = 15; // nut rotation in degrees
        private VertexHelper _mesh;
        private Vector2 P(float x, float y) { var r = rectTransform.rect; return new Vector2(r.xMin + x * r.width, r.yMin + y * r.height); }
        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int i = _mesh.currentVertCount;
            _mesh.AddVert(a, tint, Vector2.zero); _mesh.AddVert(b, tint, Vector2.zero);
            _mesh.AddVert(c, tint, Vector2.zero); _mesh.AddVert(d, tint, Vector2.zero);
            _mesh.AddTriangle(i, i + 1, i + 2); _mesh.AddTriangle(i, i + 2, i + 3);
        }
        private void Line(float x1, float y1, float x2, float y2, float thickness, Color tint)
        {
            var a = P(x1, y1); var b = P(x2, y2); var delta = b - a;
            var normal = new Vector2(-delta.y, delta.x).normalized * thickness * .5f;
            Quad(a - normal, a + normal, b + normal, b - normal, tint);
        }
        private void Disc(float x, float y, float radius, Color tint, int sides = 40)
        {
            var center = P(x, y); float size = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * radius;
            int start = _mesh.currentVertCount; _mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2 / sides; _mesh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size, tint, Vector2.zero); }
            for (int i = 1; i <= sides; i++) _mesh.AddTriangle(start, start + i, start + i + 1);
        }
        private void Ring(float cx, float cy, float radius, float thickness, Color tint)
        {
            var center = P(cx, cy); float size = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * radius;
            for (int i = 0; i < 56; i++)
            {
                float a = i * Mathf.PI * 2 / 56, b = (i + 1) * Mathf.PI * 2 / 56;
                var va = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var vb = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                Quad(center + va * size, center + va * (size - thickness), center + vb * (size - thickness), center + vb * size, tint);
            }
        }
        private void Tube(bool filled)
        {
            const int count = 26;
            var points = new Vector2[count + 4]; points[0] = P(.04f, .99f); points[1] = P(.96f, .99f); points[2] = P(.96f, .22f);
            for (int i = 0; i <= count; i++)
            {
                float angle = -i * Mathf.PI / count;
                points[i + 3] = P(.5f + .46f * Mathf.Cos(angle), .22f + .20f * Mathf.Sin(angle));
            }
            if (filled)
            {
                int start = _mesh.currentVertCount;
                _mesh.AddVert(P(.5f, .55f), color, Vector2.zero);
                for (int i = 0; i < points.Length; i++) _mesh.AddVert(points[i], color, Vector2.zero);
                for (int i = 0; i < points.Length; i++) _mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Length);
            }
            else
            {
                for (int i = 0; i < points.Length; i++)
                {
                    var a = points[i]; var b = points[(i + 1) % points.Length];
                    var d = b - a; var n = new Vector2(-d.y, d.x).normalized * 4.5f;
                    Quad(a - n, a + n, b + n, b - n, color);
                }
                Line(0, .99f, 1, .99f, 11, color);
                Line(.16f, .3f, .16f, .93f, 7, new Color(1, 1, 1, .22f));
                Line(.86f, .3f, .86f, .93f, 4, new Color(1, 1, 1, .10f));
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); _mesh = vh;
            if (Kind == "tube-fill" || Kind == "tube-glass") { Tube(Kind == "tube-fill"); return; }
            if (Kind == "ring") { Ring(.5f, .5f, .44f, Weight, color); return; }
            if (Kind == "undo" || Kind == "restart")
            {
                // Open circular arc with an arrow head; independently drawn icon.
                float start = Kind == "undo" ? 200 : 60, sweep = Kind == "undo" ? -250 : 290;
                Vector2 Arc(float degrees, float r) { float a = degrees * Mathf.Deg2Rad; return new Vector2(.5f + Mathf.Cos(a) * r, .5f + Mathf.Sin(a) * r); }
                for (int i = 0; i < 24; i++)
                {
                    var a = Arc(start + sweep * i / 24f, .32f); var b = Arc(start + sweep * (i + 1) / 24f, .32f);
                    Line(a.x, a.y, b.x, b.y, Weight, color);
                }
                var tip = Arc(start, .32f); var dir = (Arc(start + Mathf.Sign(sweep) * 8, .32f) - tip).normalized; var side = new Vector2(-dir.y, dir.x);
                var p1 = tip - dir * .02f + side * .16f; var p2 = tip - dir * .02f - side * .16f; var p3 = tip - dir * .2f;
                Quad(P(p1.x, p1.y), P(p3.x, p3.y), P(p2.x, p2.y), P(tip.x, tip.y), color);
                return;
            }
            if (Kind == "bulb")
            {
                Disc(.5f, .6f, .3f, color);
                Quad(P(.36f, .38f), P(.64f, .38f), P(.6f, .22f), P(.4f, .22f), color);
                Line(.38f, .14f, .62f, .14f, Weight, color);
                Disc(.42f, .68f, .07f, new Color(1, 1, 1, .55f)); return;
            }
            if (Kind == "check") { Line(.18f, .52f, .42f, .28f, Weight, color); Line(.4f, .28f, .84f, .74f, Weight, color); return; }
            if (Kind == "plus") { Line(.5f, .16f, .5f, .84f, Weight, color); Line(.16f, .5f, .84f, .5f, Weight, color); return; }
            if (Kind == "star")
            {
                var outer = new Vector2[10];
                for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5; float r = i % 2 == 0 ? .48f : .2f; outer[i] = P(.5f + Mathf.Cos(a) * r, .5f + Mathf.Sin(a) * r); }
                int s = vh.currentVertCount; vh.AddVert(P(.5f, .5f), color, Vector2.zero);
                foreach (var v in outer) vh.AddVert(v, color, Vector2.zero);
                for (int i = 0; i < 10; i++) vh.AddTriangle(s, s + 1 + i, s + 1 + (i + 1) % 10);
                return;
            }
            if (Kind == "lock")
            {
                Quad(P(.22f, .1f), P(.22f, .55f), P(.78f, .55f), P(.78f, .1f), color);
                Ring(.5f, .62f, .24f, Weight, color);
                Disc(.5f, .34f, .07f, new Color(0, 0, 0, .35f)); return;
            }
            if (Kind == "disc") { Disc(.5f, .5f, .43f, color); return; }
            if (Kind == "cross") { Line(.17f, .17f, .83f, .83f, Weight, color); Line(.17f, .83f, .83f, .17f, Weight, color); return; }
            if (Kind == "border")
            {
                Line(.01f, .01f, .99f, .01f, Weight, color); Line(.99f, .01f, .99f, .99f, Weight, color);
                Line(.99f, .99f, .01f, .99f, Weight, color); Line(.01f, .99f, .01f, .01f, Weight, color); return;
            }
            if (Kind == "chevron0")
            {
                // Recorded back control: a thick "<" with rounded ends. Measured
                // 2026-11-26 in 96 px circles (4_TRIS f375, 110_UNBLOCKME f90):
                // ink bbox 25 x 42 px centred in the circle, stroke ~10 px.
                // ReviewCircle draws this glyph in a 0.56-size box with
                // Weight = 0.065 x size, so the stroke is widened 1.6x here.
                float chevronStroke = Weight * 1.6f;
                Line(.63f, .21f, .35f, .5f, chevronStroke, color); Line(.35f, .5f, .63f, .79f, chevronStroke, color);
                float cap = chevronStroke * .5f / Mathf.Max(1f, Mathf.Min(rectTransform.rect.width, rectTransform.rect.height));
                Disc(.63f, .21f, cap, color, 16); Disc(.35f, .5f, cap, color, 16); Disc(.63f, .79f, cap, color, 16); return;
            }
            if (Kind.StartsWith("arrow"))
            {
                float angle = Kind == "arrow0" ? 180 : Kind == "arrow2" ? 90 : Kind == "arrow3" ? -90 : 0;
                var a = new[] { new Vector2(.19f, .5f), new Vector2(.8f, .5f), new Vector2(.57f, .75f), new Vector2(.8f, .5f), new Vector2(.57f, .25f) };
                for (int i = 0; i < a.Length; i++) a[i] = (Vector2)(Quaternion.Euler(0, 0, angle) * (a[i] - Vector2.one * .5f)) + Vector2.one * .5f;
                for (int i = 0; i < a.Length - 1; i++) Line(a[i].x, a[i].y, a[i + 1].x, a[i + 1].y, Weight, color); return;
            }
            if (Kind == "pet")
            {
                Disc(.5f, .46f, .32f, color);
                Quad(P(.18f, .55f), P(.18f, .92f), P(.43f, .7f), P(.43f, .55f), color);
                Quad(P(.57f, .55f), P(.57f, .7f), P(.82f, .92f), P(.82f, .55f), color);
                Disc(.37f, .5f, .045f, Color.white); Disc(.63f, .5f, .045f, Color.white); Disc(.5f, .36f, .04f, Color.white); return;
            }
            if (Kind == "flag")
            {
                Line(.3f, .15f, .3f, .85f, Weight, color); Line(.15f, .15f, .65f, .15f, Weight, color);
                Quad(P(.31f, .85f), P(.8f, .68f), P(.31f, .49f), P(.31f, .49f), color); return;
            }
            if (Kind == "mine")
            {
                Disc(.5f, .5f, .23f, color);
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Line(.5f, .5f, .5f + Mathf.Cos(a) * .39f, .5f + Mathf.Sin(a) * .39f, Weight, color); }
                Disc(.43f, .6f, .045f, Color.white); return;
            }
            if (Kind == "nut")
            {
                // A hexagonal prism seen from the side. `Spin` (degrees) turns it
                // about the bolt, so the visible faces sweep and change light.
                Color Shade(float k) { return new Color(Mathf.Clamp01(color.r * k), Mathf.Clamp01(color.g * k), Mathf.Clamp01(color.b * k), color.a); }
                for (int f = 0; f < 6; f++)
                {
                    float a1 = (Spin + f * 60) * Mathf.Deg2Rad, a2 = (Spin + (f + 1) * 60) * Mathf.Deg2Rad, mid = (a1 + a2) / 2;
                    if (Mathf.Sin(mid) <= 0) continue; // back faces are hidden
                    float x1 = .5f - .5f * Mathf.Cos(a1), x2 = .5f - .5f * Mathf.Cos(a2);
                    if (x2 < x1) { float t = x1; x1 = x2; x2 = t; }
                    float light = .62f + .48f * Mathf.Clamp01(Mathf.Sin(mid) * .7f + Mathf.Cos(mid - .9f) * .45f);
                    Quad(P(x1, .1f), P(x1, .9f), P(x2, .9f), P(x2, .1f), Shade(light));
                    // Thin edge highlight between faces.
                    Quad(P(x1, .1f), P(x1, .9f), P(Mathf.Min(x2, x1 + .018f), .9f), P(Mathf.Min(x2, x1 + .018f), .1f), new Color(1, 1, 1, .16f));
                }
                // Chamfered top rim and shadowed underside.
                Quad(P(.03f, .9f), P(.1f, 1), P(.9f, 1), P(.97f, .9f), Shade(1.22f));
                Quad(P(.03f, .1f), P(.97f, .1f), P(.9f, 0), P(.1f, 0), Shade(.48f));
                // Bolt thread through the centre.
                Quad(P(.44f, 0), P(.56f, 0), P(.56f, 1), P(.44f, 1), new Color32(150, 156, 170, 90));
            }
        }
    }

    // Turns a nut glyph for a while (unscrewing / screwing on).
    public sealed class NutSpinner : MonoBehaviour
    {
        public float Speed = 900, Duration = .4f;
        private float _time; private GameplayGlyph _glyph;
        private void Awake() { _glyph = GetComponent<GameplayGlyph>(); }
        private void Update()
        {
            if (_glyph == null) { Destroy(this); return; }
            _time += Time.unscaledDeltaTime;
            _glyph.Spin = (_glyph.Spin + Speed * Time.unscaledDeltaTime) % 360;
            _glyph.SetVerticesDirty();
            if (_time >= Duration) { _glyph.Spin = 15; _glyph.SetVerticesDirty(); Destroy(this); }
        }
        public static void Spin(Component nut, float duration, float speed = 900)
        {
            if (nut == null || UiMotion.Reduced) return;
            var glyph = nut.GetComponentInChildren<GameplayGlyph>(); if (glyph == null || glyph.Kind != "nut") return;
            var spinner = glyph.gameObject.AddComponent<NutSpinner>(); spinner.Duration = duration; spinner.Speed = speed;
        }
    }
}
