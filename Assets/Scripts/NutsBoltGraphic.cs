using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Independently drawn bolt for Nuts and Bolts: a wide silver base disc,
    // a thick shaded shaft with rounded ridges exactly as long as the stack
    // and a dome tip. A locked spare is a short dark stub, as recorded.
    public sealed class NutsBoltGraphic : MaskableGraphic
    {
        public float NutWidth = 100;
        public int Stack = 4;
        public bool Locked;
        // When >= 0, draws only the shaft from this height above the base top
        // (the part that emerges through the top nut's hole) and the tip.
        public float ShaftFrom = -1;
        public static readonly Color Silver = new Color32(214, 218, 230, 255);
        public static readonly Color Stub = new Color32(118, 130, 150, 255);

        // Layout shared with the screen code (all in UI units, y up).
        public static float BaseThickness(float nut) { return nut * .17f; }
        public static float BaseRadiusY(float nut) { return nut * .6f * Mathf.Sin(NutsHexGraphic.Elevation * Mathf.Deg2Rad) * 1.15f; }
        public static float BaseTop(float nut) { return 4 + BaseThickness(nut) + BaseRadiusY(nut); }
        public static float TipExtra(float nut) { return nut * .04f; }
        public static float DomeHeight(float nut) { return nut * .13f; }
        public static float Height(float nut, int stack)
        {
            return BaseTop(nut) + stack * nut * NutsHexGraphic.PitchRatio + TipExtra(nut) + DomeHeight(nut) + 2;
        }

        private static Color Scale(Color c, float k, float alpha)
        {
            return new Color(Mathf.Min(1, c.r * k), Mathf.Min(1, c.g * k), Mathf.Min(1, c.b * k), alpha);
        }

        private void Ellipse(VertexHelper vh, float cx, float cy, float rx, float ry, Color center, Color edge, float from = 0, float to = 360)
        {
            int at = vh.currentVertCount, steps = 40;
            vh.AddVert(new Vector3(cx, cy), center, Vector2.zero);
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
                vh.AddVert(new Vector3(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry), edge, Vector2.zero);
                if (i > 0) vh.AddTriangle(at, at + i, at + i + 1);
            }
        }

        private void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int at = vh.currentVertCount;
            vh.AddVert(a, ca, Vector2.zero); vh.AddVert(b, cb, Vector2.zero); vh.AddVert(c, cc, Vector2.zero); vh.AddVert(d, cd, Vector2.zero);
            vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
        }

        // Cylinder brightness across the shaft: dark rims, highlight left of centre.
        private static float Profile(float u)
        {
            float rim = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI), .55f);
            float highlight = Mathf.Exp(-Mathf.Pow((u - .34f) / .16f, 2));
            return .48f + .42f * rim + .26f * highlight;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float cx = r.center.x, nut = NutWidth, alpha = color.a;
            Color metal = Locked ? Stub : Silver;
            Color plinth = Locked ? Stub : (Color)new Color32(196, 202, 214, 255);   // light steel base under a metal rod
            float baseRx = nut * .6f, baseRy = BaseRadiusY(nut), thick = BaseThickness(nut), baseTop = r.yMin + BaseTop(nut);
            float half = nut * .2f, pitch = nut * NutsHexGraphic.PitchRatio;
            float length = Locked ? pitch * .9f : Stack * pitch + TipExtra(nut);
            float bottom = baseTop, top = baseTop + length;
            if (ShaftFrom >= 0) bottom = baseTop + ShaftFrom;
            else
            {
                // Soft contact shadow.
                Ellipse(vh, cx, baseTop - thick - 1, baseRx * 1.08f, baseRy * 1.15f, new Color(0, 0, 0, .28f * alpha), new Color(0, 0, 0, 0));
                // Base disc: side band, then the lit top.
                Ellipse(vh, cx, baseTop - thick, baseRx, baseRy, Scale(plinth, .62f, alpha), Scale(plinth, .55f, alpha), 180, 360);
                Quad(vh, new Vector2(cx - baseRx, baseTop - thick), new Vector2(cx - baseRx, baseTop), new Vector2(cx + baseRx, baseTop), new Vector2(cx + baseRx, baseTop - thick),
                    Scale(plinth, .66f, alpha), Scale(plinth, .74f, alpha), Scale(plinth, .6f, alpha), Scale(plinth, .5f, alpha));
                Ellipse(vh, cx, baseTop, baseRx, baseRy, Scale(plinth, 1.18f, alpha), Scale(plinth, .9f, alpha));
                Ellipse(vh, cx - baseRx * .12f, baseTop + baseRy * .1f, baseRx * .7f, baseRy * .62f, Scale(plinth, 1.3f, alpha * .55f), Scale(plinth, 1f, 0));
            }
            const int strips = 14;
            for (int i = 0; i < strips; i++)
            {
                float u0 = i / (float)strips, u1 = (i + 1) / (float)strips;
                float x0 = cx - half + u0 * half * 2, x1 = cx - half + u1 * half * 2;
                Color c0 = Scale(metal, Profile(u0), alpha), c1 = Scale(metal, Profile(u1), alpha);
                Quad(vh, new Vector2(x0, bottom), new Vector2(x0, top), new Vector2(x1, top), new Vector2(x1, bottom), c0, c0, c1, c1);
            }
            // Rounded thread ridges: a dark groove under a light crest, curved
            // downward in the middle because the shaft is seen from above.
            float ridge = pitch / 3f, sag = half * .32f;
            float firstRidge = baseTop + ridge * .8f;
            if (bottom > firstRidge) firstRidge += Mathf.Ceil((bottom - firstRidge) / ridge) * ridge;
            for (float y = firstRidge; y < top - ridge * .45f; y += ridge)
            {
                for (int i = 0; i < strips; i++)
                {
                    float u0 = i / (float)strips, u1 = (i + 1) / (float)strips;
                    float x0 = cx - half + u0 * half * 2, x1 = cx - half + u1 * half * 2;
                    float y0 = y - Mathf.Sin(u0 * Mathf.PI) * sag, y1 = y - Mathf.Sin(u1 * Mathf.PI) * sag;
                    float p0 = Profile(u0), p1 = Profile(u1);
                    Quad(vh, new Vector2(x0, y0 - ridge * .2f), new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x1, y1 - ridge * .2f),
                        Scale(metal, p0 * .62f, alpha), Scale(metal, p0 * .7f, alpha), Scale(metal, p1 * .7f, alpha), Scale(metal, p1 * .62f, alpha));
                    Quad(vh, new Vector2(x0, y0), new Vector2(x0, y0 + ridge * .28f), new Vector2(x1, y1 + ridge * .28f), new Vector2(x1, y1),
                        Scale(metal, p0 * 1.12f, alpha), Scale(metal, p0 * 1.02f, alpha), Scale(metal, p1 * 1.02f, alpha), Scale(metal, p1 * 1.12f, alpha));
                }
            }
            // Dome tip.
            float dome = Locked ? DomeHeight(nut) * .8f : DomeHeight(nut);
            Ellipse(vh, cx, top, half, dome, Scale(metal, 1.08f, alpha), Scale(metal, .7f, alpha), 0, 180);
            Ellipse(vh, cx - half * .3f, top + dome * .35f, half * .35f, dome * .3f, Scale(metal, 1.3f, alpha * .8f), Scale(metal, 1.1f, 0));
        }
    }

    // Silver dome that closes a completed bolt.
    public sealed class NutsCapGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float cx = r.center.x, rx = r.width / 2, rimRy = r.height * .26f, rimY = r.yMin + rimRy;
            Color silver = NutsBoltGraphic.Silver;
            AddEllipse(vh, cx, rimY, rx, rimRy, new Color(silver.r * .62f, silver.g * .62f, silver.b * .66f, color.a), 0, 360);
            AddEllipse(vh, cx, rimY + rimRy * .3f, rx * .94f, r.height - rimRy * 1.3f, new Color(silver.r * 1.04f, silver.g * 1.04f, silver.b * 1.04f, color.a), 0, 180,
                new Color(silver.r * .78f, silver.g * .78f, silver.b * .82f, color.a));
            AddEllipse(vh, cx, rimY + rimRy * .3f, rx * .94f, rimRy * .9f, new Color(silver.r * .9f, silver.g * .9f, silver.b * .94f, color.a), 180, 360);
            AddEllipse(vh, cx - rx * .3f, rimY + r.height * .42f, rx * .3f, r.height * .16f, new Color(1, 1, 1, .9f * color.a), 0, 360, new Color(1, 1, 1, 0));
        }

        private static void AddEllipse(VertexHelper vh, float cx, float cy, float rx, float ry, Color center, float from, float to, Color? edge = null)
        {
            int at = vh.currentVertCount;
            vh.AddVert(new Vector3(cx, cy), center, Vector2.zero);
            Color rim = edge ?? center;
            for (int i = 0; i <= 36; i++)
            {
                float a = Mathf.Lerp(from, to, i / 36f) * Mathf.Deg2Rad;
                vh.AddVert(new Vector3(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry), rim, Vector2.zero);
                if (i > 0) vh.AddTriangle(at, at + i, at + i + 1);
            }
        }
    }

    // Four-point twinkle used by the completion and praise effects.
    public sealed class NutsStarGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect; var c = r.center;
            float outer = Mathf.Min(r.width, r.height) / 2, inner = outer * .22f;
            int at = vh.currentVertCount;
            vh.AddVert(c, color, Vector2.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4 + Mathf.PI / 2, radius = i % 2 == 0 ? outer : inner;
                vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, color, Vector2.zero);
            }
            for (int i = 0; i < 8; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % 8);
        }
    }
}
