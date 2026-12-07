using UnityEngine;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PocketArcade
{
    public sealed class ReferenceSettingsDisplay : MonoBehaviour
    {
        public Text Label;
        private float _elapsed;
        private int _frames;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int PocketArcadeSetResolutionScale(float scale);
#endif
        public static void SetWebResolution(float scale)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (PocketArcadeSetResolutionScale(Mathf.Clamp(scale, .5f, 1)) != 1)
                Debug.LogWarning("PocketArcade: Web canvas render-scale bridge could not find the canvas.");
#endif
        }
        private void Update()
        {
            if (Label == null) return;
            _elapsed += Time.unscaledDeltaTime; ++_frames;
            if (_elapsed < .4f) return;
            Label.text = Mathf.RoundToInt(_frames / Mathf.Max(.001f, _elapsed)).ToString();
            _elapsed = 0; _frames = 0;
        }
    }

    // Smoothness preview inside the live FPS card. Recording 124327 (all 96
    // decoded frames) shows a vertical gravity bounce of roughly 0.67 s with a
    // brief impact accent on each landing. Path, accent and squash here are an
    // independent implementation; position is recomputed every rendered frame
    // from unscaled time, so a lower Maximum FPS visibly steps the motion.
    public sealed class ReferenceSettingsFpsBall : MonoBehaviour
    {
        public RectTransform Ball;
        public Graphic[] ImpactMarks;
        public float Left, HighTop, LowTop;
        public float Period = .67f;
        private const float ImpactSeconds = .12f, SquashSeconds = .07f;

        private void OnEnable() { Apply(); }
        private void Update() { Apply(); }

        private void Apply()
        {
            if (Ball == null) return;
            if (UiMotion.Reduced)
            {
                Ball.anchoredPosition = new Vector2(Left, -LowTop);
                Ball.localScale = Vector3.one;
                SetMarks(0);
                return;
            }
            float period = Mathf.Max(.2f, Period);
            float phase = Mathf.Repeat(Time.unscaledTime, period) / period;
            float u = phase * 2 - 1;
            float lift = 1 - u * u; // parabola: zero at each landing, one at the apex
            float top = Mathf.Lerp(LowTop, HighTop, lift);
            float sinceImpact = phase * period;
            float squash = sinceImpact < SquashSeconds ? 1 - sinceImpact / SquashSeconds : 0;
            float size = Ball.sizeDelta.y;
            float scaleY = 1 - .12f * squash, scaleX = 1 + .1f * squash;
            // Keep the squashed ball resting on the floor rather than floating.
            Ball.anchoredPosition = new Vector2(Left - size * (scaleX - 1) * .5f, -(top + size * (1 - scaleY)));
            Ball.localScale = new Vector3(scaleX, scaleY, 1);
            SetMarks(sinceImpact < ImpactSeconds ? 1 - sinceImpact / ImpactSeconds : 0);
        }

        private void SetMarks(float alpha)
        {
            if (ImpactMarks == null) return;
            for (int i = 0; i < ImpactMarks.Length; i++)
            {
                if (ImpactMarks[i] == null) continue;
                var tint = ImpactMarks[i].color; tint.a = alpha * .8f; ImpactMarks[i].color = tint;
                ImpactMarks[i].enabled = alpha > .01f;
            }
        }
    }

    // Independently drawn scenery based on the shapes visible behind the
    // settings recording. It is decorative, non-interactive uGUI geometry.
    public sealed class ReferenceSettingsScenery : MaskableGraphic
    {
        public bool Dark;
        // Extra top space when the page is taller than 1612 (rows stay centred).
        public float OffsetY;
        private void Quad(VertexHelper mesh, float x, float y, float width, float height, Color tint)
        {
            var rect = rectTransform.rect; int first = mesh.currentVertCount;
            mesh.AddVert(new Vector2(rect.xMin + x, rect.yMax - y), tint, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin + x + width, rect.yMax - y), tint, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin + x + width, rect.yMax - y - height), tint, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin + x, rect.yMax - y - height), tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
        }
        private void Disc(VertexHelper mesh, float x, float y, float radiusX, float radiusY, Color tint)
        {
            var rect = rectTransform.rect; var center = new Vector2(rect.xMin + x, rect.yMax - y);
            int first = mesh.currentVertCount; mesh.AddVert(center, tint, Vector2.zero);
            const int segments = 36;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY), tint, Vector2.zero);
            }
            for (int i = 0; i < segments; i++) mesh.AddTriangle(first, first + 1 + i, first + 2 + i);
        }
        private void Cloud(VertexHelper mesh, float x, float y, float scale, Color tint)
        {
            Disc(mesh, x + 42 * scale, y, 44 * scale, 48 * scale, tint);
            Disc(mesh, x + 102 * scale, y + 2 * scale, 43 * scale, 42 * scale, tint);
            Quad(mesh, x + 20 * scale, y + 3 * scale, 106 * scale, 43 * scale, tint);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); float height = rectTransform.rect.height;
            Color cloud = Dark ? new Color32(76, 65, 85, 255) : new Color32(255, 255, 255, 230);
            Cloud(mesh, 312, 498 + OffsetY, 1.06f, cloud);
            Cloud(mesh, 366, 1025 + OffsetY, 1.08f, cloud);
            Color hills = Dark ? new Color32(67, 48, 62, 255) : new Color32(253, 230, 210, 255);
            Disc(mesh, 173, height - 30, 205, 152, hills);
            Disc(mesh, 414, height - 30, 235, 143, hills);
            Disc(mesh, 718, height - 25, 205, 170, hills);
            Color ground = Dark ? new Color32(82, 54, 65, 255) : new Color32(252, 213, 185, 255);
            Quad(mesh, 0, height - 80, 720, 80, ground);
            float[] cities = { 54, 74, 159, 184, 574, 598, 619, 640 };
            for (int i = 0; i < cities.Length; i++) Quad(mesh, cities[i], height - 90 - i % 3 * 4, 7 + i % 2 * 3, 16 + i % 3 * 4, ground);
        }
    }

    public sealed class ReferenceSettingsGlobe : MaskableGraphic
    {
        private void Line(VertexHelper mesh, Vector2 a, Vector2 b, float weight)
        {
            var normal = new Vector2(-(b - a).y, (b - a).x).normalized * weight * .5f;
            int first = mesh.currentVertCount;
            mesh.AddVert(a - normal, color, Vector2.zero); mesh.AddVert(a + normal, color, Vector2.zero);
            mesh.AddVert(b + normal, color, Vector2.zero); mesh.AddVert(b - normal, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
        }
        private void Ellipse(VertexHelper mesh, Vector2 center, float rx, float ry)
        {
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2 / 36, b = (i + 1) * Mathf.PI * 2 / 36;
                Line(mesh, center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry),
                    center + new Vector2(Mathf.Cos(b) * rx, Mathf.Sin(b) * ry), 2.6f);
            }
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); var r = rectTransform.rect; var center = r.center;
            float radius = Mathf.Min(r.width, r.height) * .43f;
            Ellipse(mesh, center, radius, radius); Ellipse(mesh, center, radius * .43f, radius);
            Line(mesh, center + Vector2.left * radius, center + Vector2.right * radius, 2.6f);
            Line(mesh, center + new Vector2(-radius * .87f, radius * .5f), center + new Vector2(radius * .87f, radius * .5f), 2.6f);
            Line(mesh, center + new Vector2(-radius * .87f, -radius * .5f), center + new Vector2(radius * .87f, -radius * .5f), 2.6f);
        }
    }
}
