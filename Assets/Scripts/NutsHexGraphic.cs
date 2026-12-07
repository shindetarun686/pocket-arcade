using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Independently modelled hex nut for Nuts and Bolts: a chamfered hexagonal
    // prism seen from about 15 degrees above with a flat face toward the
    // viewer, a threaded hole on top and an embossed symbol on the front face.
    // Proportions follow the user's gameplay recording; no original mesh.
    public sealed class NutsHexGraphic : MaskableGraphic
    {
        public const float Elevation = 15f;
        // Stack pitch and full drawn height as fractions of the nut width.
        public const float PitchRatio = .37f;
        public static float HeightRatio { get { return PitchRatio + Mathf.Sin(Elevation * Mathf.Deg2Rad); } }

        public float Angle;
        // Extra downward view angle; a lifted nut tips its threaded top
        // toward the viewer as in the recording.
        public float Tilt;
        public void SetTilt(float degrees) { if (!Mathf.Approximately(Tilt, degrees)) { Tilt = degrees; SetVerticesDirty(); } }
        public int Symbol = -1;
        private float _spinRemaining, _spinSpeed;
        private static readonly Vector3 LightDirection = new Vector3(-.45f, .85f, .5f).normalized;
        private readonly List<Vector3> _shape = new List<Vector3>();

        public void Spin(float seconds, float speed)
        {
            if (UiMotion.Reduced) return;
            _spinRemaining = seconds; _spinSpeed = speed;
        }

        private void Update()
        {
            if (_spinRemaining <= 0) return;
            float dt = Mathf.Min(_spinRemaining, Time.unscaledDeltaTime);
            _spinRemaining -= Time.unscaledDeltaTime;
            Angle = Mathf.Repeat(Angle + _spinSpeed * dt, 360);
            // Settle on a flat face toward the viewer when the spin ends.
            if (_spinRemaining <= 0) Angle = Mathf.Round(Angle / 60f) * 60f;
            SetVerticesDirty();
        }

        private float _sin, _cos, _radius, _side;
        private Vector2 _origin;

        private Vector2 Project(Vector3 p)
        {
            return new Vector2(_origin.x + p.x, _origin.y + p.y * _cos - p.z * _sin);
        }

        private static Color Shade(Color baseColor, float light, float whiten)
        {
            var c = new Color(Mathf.Min(1, baseColor.r * light), Mathf.Min(1, baseColor.g * light), Mathf.Min(1, baseColor.b * light), baseColor.a);
            return whiten > 0 ? Color.Lerp(c, new Color(1, 1, 1, baseColor.a), whiten) : c;
        }

        private float Lighting(Vector3 normal)
        {
            return .7f + .5f * Mathf.Max(0, Vector3.Dot(normal.normalized, LightDirection));
        }

        private void Quad(VertexHelper vh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color bottom, Color top)
        {
            int at = vh.currentVertCount;
            vh.AddVert(Project(a), bottom, Vector2.zero); vh.AddVert(Project(b), bottom, Vector2.zero);
            vh.AddVert(Project(c), top, Vector2.zero); vh.AddVert(Project(d), top, Vector2.zero);
            vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
        }

        private void Fan(VertexHelper vh, Vector2 center, List<Vector2> points, Color tint)
        {
            int at = vh.currentVertCount;
            vh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < points.Count; i++) vh.AddVert(points[i], tint, Vector2.zero);
            for (int i = 0; i < points.Count; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % points.Count);
        }

        private void Ellipse(VertexHelper vh, Vector3 center, float radius, Color tint)
        {
            var points = new List<Vector2>();
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2 / 36;
                points.Add(Project(center + new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius)));
            }
            Fan(vh, Project(center), points, tint);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float elevation = Mathf.Clamp(Elevation + (UiMotion.Reduced ? 0 : Tilt), 5, 60);
            _sin = Mathf.Sin(elevation * Mathf.Deg2Rad); _cos = Mathf.Cos(elevation * Mathf.Deg2Rad);
            _radius = r.width * .49f;
            // Drawn height = side * cos + 2R * sin; the side fills what is left.
            _side = Mathf.Max(4, (r.height - 2 * _radius * _sin) / _cos);
            _origin = new Vector2(r.center.x, r.yMin + _radius * _sin);
            float chamfer = r.width * .065f, R = _radius, inner = R - chamfer;
            var corners = new Vector3[6];
            for (int k = 0; k < 6; k++)
            {
                float a = (Angle + k * 60) * Mathf.Deg2Rad;
                corners[k] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            }
            var view = new Vector3(0, _sin, _cos);
            Color baseColor = color;
            int frontFace = -1; float frontDot = -1;
            // Side faces with bottom chamfer, main band and top chamfer.
            for (int k = 0; k < 6; k++)
            {
                Vector3 c0 = corners[k], c1 = corners[(k + 1) % 6];
                Vector3 outward = ((c0 + c1) * .5f).normalized;
                float facing = Vector3.Dot(outward, view);
                if (facing > frontDot) { frontDot = facing; frontFace = k; }
                if (facing <= 0) continue;
                float light = Lighting(outward);
                // Bottom chamfer (tilted down).
                Quad(vh, c0 * inner, c1 * inner, c1 * R + Vector3.up * chamfer, c0 * R + Vector3.up * chamfer,
                    Shade(baseColor, light * .62f, 0), Shade(baseColor, light * .78f, 0));
                // Main band with a gentle vertical gradient.
                Quad(vh, c0 * R + Vector3.up * chamfer, c1 * R + Vector3.up * chamfer, c1 * R + Vector3.up * (_side - chamfer), c0 * R + Vector3.up * (_side - chamfer),
                    Shade(baseColor, light * .86f, 0), Shade(baseColor, light * 1.04f, 0));
            }
            // Top chamfers face upward, so every one of them is visible.
            for (int k = 0; k < 6; k++)
            {
                Vector3 c0 = corners[k], c1 = corners[(k + 1) % 6];
                Vector3 outward = ((c0 + c1) * .5f).normalized;
                float light = Lighting(outward + Vector3.up * 1.2f);
                Quad(vh, c0 * R + Vector3.up * (_side - chamfer), c1 * R + Vector3.up * (_side - chamfer), c1 * inner + Vector3.up * _side, c0 * inner + Vector3.up * _side,
                    Shade(baseColor, light * 1.02f, .08f), Shade(baseColor, light * 1.1f, .3f));
            }
            // Top face and the threaded hole.
            var top = new List<Vector2>();
            for (int k = 0; k < 6; k++) top.Add(Project(corners[k] * inner + Vector3.up * _side));
            Vector3 topCenter = Vector3.up * _side;
            Fan(vh, Project(topCenter), top, Shade(baseColor, 1.06f, .16f));
            Ellipse(vh, topCenter, R * .5f, Shade(baseColor, .9f, .04f));
            Ellipse(vh, topCenter, R * .42f, Shade(baseColor, .62f, 0));
            Ellipse(vh, topCenter + Vector3.down * 2, R * .36f, Shade(baseColor, .78f, 0));
            Ellipse(vh, topCenter + Vector3.down * 4, R * .3f, Shade(baseColor, .5f, 0));
            Ellipse(vh, topCenter + Vector3.down * 6, R * .24f, Shade(baseColor, .66f, 0));
            Ellipse(vh, topCenter + Vector3.down * 8, R * .18f, Shade(baseColor, .38f, 0));
            if (Symbol >= 0 && frontFace >= 0 && frontDot > .2f) DrawSymbol(vh, corners[frontFace], corners[(frontFace + 1) % 6], baseColor);
        }

        // Embossed symbol on the face that points most toward the viewer;
        // it foreshortens with the face while the nut spins.
        private void DrawSymbol(VertexHelper vh, Vector3 c0, Vector3 c1, Color baseColor)
        {
            Vector3 a = c0 * _radius, b = c1 * _radius;
            Vector3 tangent = (b - a).normalized, outward = ((a + b) * .5f).normalized;
            Vector3 center = (a + b) * .5f + Vector3.up * (_side * .5f) + outward * .5f;
            float size = _side * .3f;
            _shape.Clear();
            NutsSymbols.Outline(Symbol, _shape);
            var shadow = new List<Vector2>(); var face = new List<Vector2>();
            foreach (var p in _shape)
            {
                Vector3 world = center + tangent * (p.x * size) + Vector3.up * (p.y * size);
                face.Add(Project(world));
                shadow.Add(Project(world + Vector3.down * size * .1f));
            }
            Vector3 middle = center + Vector3.up * (NutsSymbols.CenterY(Symbol) * size);
            Fan(vh, Project(middle + Vector3.down * size * .1f), shadow, Shade(baseColor, 1.12f, .18f));
            Fan(vh, Project(middle), face, Shade(baseColor, .62f, 0));
            if (Symbol == NutsSymbols.Sun) NutsSymbols.SunRays(vh, center, tangent, size, Shade(baseColor, .62f, 0), Project);
        }
    }

    // Unit-size symbol outlines (x right, y up, roughly -1..1).
    public static class NutsSymbols
    {
        public const int Heart = 0, Drop = 1, Leaf = 2, Sun = 3, Diamond = 4, Triangle = 5, Circle = 6, Count = 7;

        public static float CenterY(int symbol) { return symbol == Heart ? -.1f : symbol == Drop ? -.3f : symbol == Triangle ? -.2f : 0; }

        public static void Outline(int symbol, List<Vector3> points)
        {
            switch (symbol)
            {
                case Heart:
                    for (int i = 0; i < 40; i++)
                    {
                        float t = i * Mathf.PI * 2 / 40, s = Mathf.Sin(t);
                        points.Add(new Vector3(16 * s * s * s / 17f, (13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)) / 17f + .05f, 0));
                    }
                    break;
                case Drop:
                    for (int i = 0; i < 40; i++)
                    {
                        float t = i * Mathf.PI * 2 / 40, h = Mathf.Sin(t * .5f);
                        points.Add(new Vector3(.78f * Mathf.Sin(t) * h, .95f * Mathf.Cos(t) - .1f, 0));
                    }
                    break;
                case Leaf:
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.PI / 2 + i * Mathf.PI / 5, radius = i % 2 == 0 ? 1f : .45f;
                        points.Add(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0));
                    }
                    break;
                case Sun:
                    for (int i = 0; i < 28; i++) { float a = i * Mathf.PI * 2 / 28; points.Add(new Vector3(Mathf.Cos(a) * .5f, Mathf.Sin(a) * .5f, 0)); }
                    break;
                case Diamond:
                    points.Add(new Vector3(0, 1, 0)); points.Add(new Vector3(-.68f, 0, 0)); points.Add(new Vector3(0, -1, 0)); points.Add(new Vector3(.68f, 0, 0));
                    break;
                case Triangle:
                    points.Add(new Vector3(0, .9f, 0)); points.Add(new Vector3(-.9f, -.65f, 0)); points.Add(new Vector3(.9f, -.65f, 0));
                    break;
                default:
                    for (int i = 0; i < 28; i++) { float a = i * Mathf.PI * 2 / 28; points.Add(new Vector3(Mathf.Cos(a) * .75f, Mathf.Sin(a) * .75f, 0)); }
                    break;
            }
        }

        public static void SunRays(VertexHelper vh, Vector3 center, Vector3 tangent, float size, Color tint, System.Func<Vector3, Vector2> project)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4, spread = .2f;
                Vector3 tip = center + tangent * (Mathf.Cos(a) * size * 1.02f) + Vector3.up * (Mathf.Sin(a) * size * 1.02f);
                Vector3 left = center + tangent * (Mathf.Cos(a - spread) * size * .62f) + Vector3.up * (Mathf.Sin(a - spread) * size * .62f);
                Vector3 right = center + tangent * (Mathf.Cos(a + spread) * size * .62f) + Vector3.up * (Mathf.Sin(a + spread) * size * .62f);
                int at = vh.currentVertCount;
                vh.AddVert(project(tip), tint, Vector2.zero); vh.AddVert(project(left), tint, Vector2.zero); vh.AddVert(project(right), tint, Vector2.zero);
                vh.AddTriangle(at, at + 1, at + 2);
            }
        }
    }
}
