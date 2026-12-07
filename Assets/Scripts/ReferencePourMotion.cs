using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Water Sort pour stream. The pour motion itself lives in
    // PocketArcadeApp.ReferenceWaterSort.cs (WaterPourMotion).
    // Recording (99_WATERSORT.md 3.2): a vertical 7-8 px bar in the liquid
    // colour at full length from the first frame (no growth from the lip), cut
    // in a single frame, with a 3-lobed splash crown (~24 px wide, 15-20 px
    // tall) riding the rising surface that settles flat in ~0.05 s.
    // Coordinates are local to the graphic's rect (the caller stretches it over
    // the page with a top-left pivot). Allocates nothing per frame.
    internal sealed class ReferencePourStreamGraphic : MaskableGraphic
    {
        private Vector2 _top, _surface;
        private Color _liquid;
        private float _width, _crown, _crownWidth;
        private bool _stream;
        internal bool HasVisibleFlow { get { return _stream && _width > 0; } }

        public void Set(Vector2 top, Vector2 surface, Color liquid, float width, bool stream, float crown, float crownWidth)
        {
            _top = top; _surface = surface; _liquid = liquid; _width = width; _stream = stream;
            _crown = Mathf.Clamp01(crown); _crownWidth = crownWidth; SetVerticesDirty();
        }

        private static void Disc(VertexHelper vh, Vector2 center, float rx, float ry, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= 16; i++)
            {
                float a = Mathf.PI * 2 * i / 16;
                vh.AddVert(center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry), tint, Vector2.zero);
                if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_width <= 0) return;
            Color tint = _liquid * color;
            if (_stream && _top.y > _surface.y)
            {
                float half = _width * .5f;
                int i = vh.currentVertCount;
                vh.AddVert(new Vector2(_top.x - half, _surface.y), tint, Vector2.zero);
                vh.AddVert(new Vector2(_top.x - half, _top.y), tint, Vector2.zero);
                vh.AddVert(new Vector2(_top.x + half, _top.y), tint, Vector2.zero);
                vh.AddVert(new Vector2(_top.x + half, _surface.y), tint, Vector2.zero);
                vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
            }
            if (_crown <= 0) return;
            float s = _crownWidth / 24f, c = _crown, flat = Mathf.Max(.35f, c);
            float x = _top.x, y = _surface.y;
            Disc(vh, new Vector2(x - 7 * s, y + 4 * s * c), 6.5f * s, 6.5f * s * flat, tint);
            Disc(vh, new Vector2(x + 7 * s, y + 4 * s * c), 6.5f * s, 6.5f * s * flat, tint);
            Disc(vh, new Vector2(x, y + 9 * s * c), 8 * s, 8 * s * flat, tint);
        }
    }
}
