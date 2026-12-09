using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Paper-theme skin pieces for the arcade games Snake, Ping Pong, Darts, Pool, Soccer Pool, Archery and
    // Flappy jump: paper page, header (back, figures on a plate, restart), generated board textures.
    // Presentation only; nothing here touches rules, input or timing. Textures are generated once and cached.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Dictionary<string, Sprite> ArcSprites = new Dictionary<string, Sprite>();

        // ---- generated sprites ------------------------------------------------------------------------

        // Builds a cached sprite from a shader(u, v) -> colour (u right, v up, both 0..1).
        private static Sprite ArcSprite(string key, int w, int h, Func<float, float, Color> shade, bool tile)
        {
            Sprite sprite;
            if (ArcSprites.TryGetValue(key, out sprite) && sprite != null) return sprite;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = (Color32)shade((x + .5f) / w, (y + .5f) / h);
            texture.SetPixels32(pixels); texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            sprite.name = key; ArcSprites[key] = sprite;
            return sprite;
        }

        private static float ArcHash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        // Tileable value noise: (u, v) in 0..1, cells = lattice size.
        private static float ArcNoise(float u, float v, int cx, int cy)
        {
            float x = u * cx, y = v * cy;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int xa = ((x0 % cx) + cx) % cx, xb = (xa + 1) % cx, ya = ((y0 % cy) + cy) % cy, yb = (ya + 1) % cy;
            float a = Mathf.Lerp(ArcHash(xa, ya), ArcHash(xb, ya), fx), b = Mathf.Lerp(ArcHash(xa, yb), ArcHash(xb, yb), fx);
            return Mathf.Lerp(a, b, fy);
        }

        // Soft grain: neutral grey noise with alpha, tinted by the Image colour. Tile it over a surface.
        private static Sprite ArcGrainSprite()
        {
            return ArcSprite("arc.grain", 128, 128, (u, v) =>
            {
                float n = ArcNoise(u, v, 16, 16) * .5f + ArcNoise(u, v, 32, 32) * .3f + ArcNoise(u, v, 64, 64) * .2f;
                return n > .5f ? new Color(1, 1, 1, (n - .5f) * .5f) : new Color(0, 0, 0, (.5f - n) * .5f);
            }, true);
        }

        // Horizontal streaks (wood grain along x).
        private static Sprite ArcWoodGrainSprite()
        {
            return ArcSprite("arc.woodgrain", 128, 128, (u, v) =>
            {
                float n = ArcNoise(u, v, 3, 40) * .65f + ArcNoise(u, v, 6, 80) * .35f;
                return n > .5f ? new Color(1, .93f, .8f, (n - .5f) * .55f) : new Color(.2f, .1f, .03f, (.5f - n) * .55f);
            }, true);
        }

        // Vertical streaks (planks on a wall).
        private static Sprite ArcPlankGrainSprite()
        {
            return ArcSprite("arc.plankgrain", 128, 128, (u, v) =>
            {
                float n = ArcNoise(u, v, 40, 3) * .6f + ArcNoise(u, v, 80, 8) * .4f;
                return n > .5f ? new Color(1, .9f, .8f, (n - .5f) * .35f) : new Color(0, 0, 0, (.5f - n) * .55f);
            }, true);
        }

        // Fish-scale pattern for one snake segment: exactly one cell tall (4 rows), masked to a disc.
        private static Sprite ArcScaleSprite()
        {
            return ArcSprite("arc.scales", 64, 64, (u, v) =>
            {
                float dx0 = u - .5f, dy0 = v - .5f;
                float dist = Mathf.Sqrt(dx0 * dx0 + dy0 * dy0);
                float mask = Mathf.Clamp01((.5f - dist) / .035f);
                if (mask <= 0) return new Color(0, 0, 0, 0);
                const float rows = 4, cols = 3, radius = .2f;
                float bestRow = -100, bestDist = 1;
                for (int j = -1; j <= (int)rows; j++)
                {
                    float cy = (j + .5f) / rows;
                    for (int i = -1; i <= (int)cols; i++)
                    {
                        float cx = (i + ((j & 1) == 0 ? .25f : .75f)) / cols;
                        float dx = (u - cx) * 1f, dy = (v - cy) * 1.15f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < radius && j > bestRow) { bestRow = j; bestDist = d; }
                    }
                }
                if (bestRow < -50) return new Color(.05f, .2f, .15f, .55f * mask);
                float edge = Mathf.Clamp01((bestDist - (radius - .03f)) / .03f);
                return Color.Lerp(new Color(1, 1, 1, .10f * (1 - bestDist / radius)), new Color(.04f, .18f, .12f, .6f), edge) * new Color(1, 1, 1, mask);
            }, false);
        }

        // Brick wall tile (light mortar lines), used for the Ping Pong surround and the Flappy wall.
        private static Sprite ArcBrickSprite()
        {
            return ArcSprite("arc.brick", 128, 128, (u, v) =>
            {
                const int rows = 8;
                float ry = v * rows; int row = Mathf.FloorToInt(ry); float fy = ry - row;
                float rx = u * 4 + ((row & 1) == 0 ? 0 : .5f); int col = Mathf.FloorToInt(rx); float fx = rx - col;
                bool mortar = fy < .08f || fx < .04f;
                float tone = ArcHash(col + row * 7, row * 3) - .5f;
                if (mortar) return new Color(0, 0, 0, .16f);
                return tone > 0 ? new Color(1, 1, 1, tone * .22f) : new Color(0, 0, 0, -tone * .22f);
            }, true);
        }

        // Vertical light-to-dark shading: white at the top (alpha top), black at the bottom (alpha bottom).
        private static Sprite ArcShadeSprite()
        {
            return ArcSprite("arc.shade", 4, 64, (u, v) => v > .5f ? new Color(1, 1, 1, (v - .5f) * .3f) : new Color(0, 0, 0, (.5f - v) * .42f), false);
        }

        // ---- layout and pieces ------------------------------------------------------------------------

        // Covers the page backdrop with the paper colour (and nothing else); call right after ReviewPage.
        private void ArcPaperPage(RectTransform page)
        {
            var paint = Panel(page, PaperPage); paint.name = "Arc.PaperPage";
            Place(paint, 0, 0, 720, ReviewHeight); paint.GetComponent<Image>().raycastTarget = false;
        }

        // Image layer that never takes input. tile = repeat the sprite at its own size.
        private static Image ArcLayer(Transform parent, string name, Sprite sprite, Color tint, float x, float y, float w, float h, bool tile)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            if (tile && sprite != null) image.type = Image.Type.Tiled;
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        private static RectTransform ArcRounded(Transform parent, string name, Color color, float x, float y, float w, float h, float radius)
        {
            var rect = Panel(parent, color); rect.name = name;
            Place(rect, x, y, w, h); ReviewPlate(rect, color, radius); rect.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        // Soft shadow under a board card.
        private static void ArcShadow(Transform parent, float x, float y, float w, float h, float radius)
        {
            ArcRounded(parent, "Arc.Shadow", new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f), x + 2, y + 14, w - 4, h - 6, radius);
        }

        private static string ArcSentence(string upper)
        {
            if (string.IsNullOrEmpty(upper)) return "";
            string lower = upper.ToLowerInvariant();
            return char.ToUpperInvariant(lower[0]) + lower.Substring(1);
        }

        private Button ArcBack(RectTransform page, string name, Action action)
        {
            return PaperGameIconButton(page, name, "PaperBack", 18, 112, 96, 48, PaperText2, action);
        }

        private Button ArcRestart(RectTransform page, string name, Action action)
        {
            return PaperGameIconButton(page, name, "PaperReset", 606, 112, 96, 48, PaperText2, action);
        }

        private Text ArcFigure(Transform parent, string value, float x, float y, float w, int size, Color ink, bool bold)
        {
            var text = ReviewText(parent, value, x, y, w, size + 14, size, ink, bold);
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        // Header plate with two columns "label / figure" (Score / All time, Score / Best). Returns {left figure, right figure}.
        private Text[] ArcSoloBar(RectTransform page, string leftLabel, string leftValue, string rightLabel, string rightValue, string tierKey = null)
        {
            if (!string.IsNullOrEmpty(tierKey))
            {
                // Difficulty word ("Easy") as a small muted caption just above the plate.
                var tierText = ArcFigure(page, ArcSentence(Loc.T(tierKey)), 190, 78, 340, 20, PaperText2, false);
                tierText.name = "Arc.Tier";
            }
            var plate = PaperGameStatPlate(page, 190, 102, 340, 92);
            var scores = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? 0 : 170;
                var label = ArcFigure(plate, i == 0 ? leftLabel : rightLabel, x, 6, 170, 24, PaperText2, false);
                scores[i] = ArcFigure(plate, i == 0 ? leftValue : rightValue, x, 34, 170, 46, i == 0 ? PaperAccent : PaperText, true);
            }
            return scores;
        }

        // Header plate "You / tier VS / Bot" with the two figures. Returns {you figure, bot figure}.
        private Text[] ArcVersusBar(RectTransform page, string tier, int left, int right, string leftName, string rightName)
        {
            var plate = PaperGameStatPlate(page, 150, 102, 420, 92);
            var scores = new Text[2];
            ArcFigure(plate, ArcSentence(Loc.T(leftName)), 0, 6, 140, 24, PaperText2, false);
            ArcFigure(plate, ArcSentence(Loc.T(rightName)), 280, 6, 140, 24, PaperText2, false);
            ArcFigure(plate, ArcSentence(Loc.T(tier ?? "")), 140, 6, 140, 24, PaperText2, false);
            ArcFigure(plate, "VS", 140, 34, 140, 40, PaperText2, true);
            scores[0] = ArcFigure(plate, left.ToString(), 0, 34, 140, 46, PaperAccent, true);
            scores[1] = ArcFigure(plate, right.ToString(), 280, 34, 140, 46, PaperText, true);
            return scores;
        }

        // Muted caption under a board ("Drag to move your paddle").
        private Text ArcCaption(Transform parent, string text, float y)
        {
            var label = ReviewText(parent, text, 24, y, 672, 40, 30, PaperText2, false);
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label;
        }
    }
}
