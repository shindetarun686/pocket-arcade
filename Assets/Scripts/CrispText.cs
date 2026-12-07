using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // uGUI's legacy Text rasterises dynamic-font glyphs at fontSize x the
    // canvas scale factor and ignores any transform scale below the canvas.
    // Our recorded-reference pages are 720-unit layouts scaled by
    // ScreenW / 720 (= 1.5) inside the 1080-unit canvas, so every label was
    // rasterised at 2/3 of its on-screen pixel size and then magnified,
    // which made text visibly softer than the original app's TextMeshPro.
    // CrispText rasterises at the real on-screen size instead. Geometry and
    // layout in canvas units are unchanged; only the glyph bitmap density is.
    // (quality-20261127)
    public sealed class CrispText : Text
    {
        private const float Step = .25f;        // quantised so small animations do not regenerate text
        private const float MaxBoost = 3f;
        private const float MaxGlyphPixels = 256f; // keeps dynamic font atlases bounded
        private readonly UIVertex[] _quad = new UIVertex[4];
        private float _boost = 1;
        private int _phase;

        protected override void Awake()
        {
            base.Awake();
            _phase = GetInstanceID() & 3;
        }

        // Extra on-screen magnification between this text and its root canvas.
        private float MeasureBoost()
        {
            var local = canvas;
            if (local == null || local.pixelPerfect) return 1;
            var root = local.rootCanvas;
            if (root == null) return 1;
            float own = Mathf.Abs(transform.lossyScale.y), reference = Mathf.Abs(root.transform.lossyScale.y);
            if (own < 1e-5f || reference < 1e-5f) return 1;
            float raw = own / reference;
            if (raw < 1 + Step * .5f) return 1;
            float boost = Mathf.Min(MaxBoost, Mathf.Round(raw / Step) * Step);
            float size = Mathf.Max(fontSize, resizeTextForBestFit ? resizeTextMaxSize : 0) * Mathf.Max(.01f, local.scaleFactor);
            if (size * boost > MaxGlyphPixels) boost = Mathf.Max(1, MaxGlyphPixels / Mathf.Max(1, size));
            return boost;
        }

        private void LateUpdate()
        {
            // Text that was built while its parent was still scaling in (pop,
            // zoom) sharpens once the transform settles. Checked every 4th frame.
            if (((Time.frameCount + _phase) & 3) != 0) return;
            var current = font;
            if (current == null || !current.dynamic) return;
            if (Mathf.Abs(MeasureBoost() - _boost) > .01f) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            var current = font;
            if (current == null) return;
            float boost = current.dynamic ? MeasureBoost() : 1;
            _boost = boost;
            if (boost <= 1.001f) { base.OnPopulateMesh(toFill); return; }

            // Same as Text.OnPopulateMesh with a higher generation scale. The
            // font-texture callback is suppressed while populating, as in Text.
            m_DisableFontTextureRebuiltCallback = true;
            try
            {
                var settings = GetGenerationSettings(rectTransform.rect.size);
                float pixels = settings.scaleFactor * boost;
                settings.scaleFactor = pixels;
                cachedTextGenerator.PopulateWithErrors(text, settings, gameObject);
                IList<UIVertex> verts = cachedTextGenerator.verts;
                float unitsPerPixel = 1 / pixels;
                int count = verts.Count;
                toFill.Clear();
                for (int i = 0; i < count; ++i)
                {
                    int index = i & 3;
                    _quad[index] = verts[i];
                    _quad[index].position *= unitsPerPixel;
                    if (index == 3) toFill.AddUIVertexQuad(_quad);
                }
            }
            finally
            {
                m_DisableFontTextureRebuiltCallback = false;
            }
        }
    }
}
