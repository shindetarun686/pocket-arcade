using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // "Grape" in-game styling shared by the reskinned screens: patterned backdrops, bevel and gloss on
    // pieces and panels, drop shadows and a framed board tray. Decoration only: nothing here takes input,
    // and every sprite is generated at runtime.
    public sealed partial class PocketArcadeApp
    {
        private enum GrapeMotif { Dots, Tiles, Diamonds, Suits }

        // Screens that get the backdrop. Tower, Ball Run and Darts draw their own scenery.
        private static readonly Dictionary<string, GrapeMotif> GrapeBackdrops = new Dictionary<string, GrapeMotif>
        {
            { "Reference.Nuts", GrapeMotif.Dots }, { "Reference.Petdoku", GrapeMotif.Tiles }, { "Reference.Pointers", GrapeMotif.Diamonds },
            { "VideoReview.MazePaint", GrapeMotif.Diamonds }, { "Reference.Shikaku", GrapeMotif.Tiles }, { "Reference.Matching", GrapeMotif.Tiles },
            { "Reference.ColorBlocks", GrapeMotif.Tiles }, { "Reference.Escape", GrapeMotif.Diamonds }, { "Reference.Backgammon", GrapeMotif.Diamonds },
            { "Reference.MultiFill", GrapeMotif.Dots }, { "Reference.BlockFill", GrapeMotif.Dots }, { "VideoReview.WaterSort", GrapeMotif.Dots },
            { "Reference.Domino", GrapeMotif.Diamonds }, { "Reference.Spades", GrapeMotif.Suits }, { "Reference.Spider", GrapeMotif.Suits },
            { "Reference.Spiderette", GrapeMotif.Suits }, { "Reference.Yatzy", GrapeMotif.Dots }, { "Reference.NumberDrop", GrapeMotif.Dots },
            { "Reference.CrossSums", GrapeMotif.Tiles }, { "Reference.NumberConnect", GrapeMotif.Diamonds }, { "Reference.ColorCards", GrapeMotif.Suits },
            { "Reference.ColorConnect", GrapeMotif.Dots }, { "Reference.Freecell", GrapeMotif.Suits }, { "Reference.Ludo", GrapeMotif.Diamonds },
            { "Reference.Solitaire", GrapeMotif.Suits }, { "Reference.Sudoku", GrapeMotif.Tiles }, { "Reference.Hearts", GrapeMotif.Suits },
            { "Reference.Reversi", GrapeMotif.Diamonds }, { "Reference.TapMatch", GrapeMotif.Tiles }, { "Reference.NumberSlide", GrapeMotif.Dots },
            { "Reference.ConnectFour", GrapeMotif.Dots }, { "Reference.TicTacToe", GrapeMotif.Diamonds }, { "Reference.WordGuess", GrapeMotif.Tiles },
            { "Reference.Minesweeper", GrapeMotif.Tiles }, { "Reference.Hangman", GrapeMotif.Dots }, { "Reference.SoundMemory", GrapeMotif.Diamonds },
            { "Reference.Snake", GrapeMotif.Dots }, { "Reference.Chess", GrapeMotif.Diamonds }, { "Reference.Chess2", GrapeMotif.Diamonds },
            { "Reference.Checkers", GrapeMotif.Diamonds }, { "Reference.Pool", GrapeMotif.Dots }, { "Reference.Memory", GrapeMotif.Tiles },
            { "Reference.Sliding", GrapeMotif.Tiles }, { "Reference.PingPong", GrapeMotif.Dots }, { "Reference.WoodenBlocks", GrapeMotif.Tiles },
            { "Reference.DotsBoxes", GrapeMotif.Diamonds }, { "Reference.Mancala", GrapeMotif.Dots }, { "Reference.Soccer", GrapeMotif.Diamonds },
            { "Reference.WordFinder", GrapeMotif.Tiles }, { "Reference.FruitMerge", GrapeMotif.Dots }, { "Reference.SandFall", GrapeMotif.Dots },
            { "Reference.SeaBattle", GrapeMotif.Diamonds }, { "Reference.AnimalStack", GrapeMotif.Dots }, { "Reference.GuessPerson", GrapeMotif.Tiles }, { "Reference.Archery", GrapeMotif.Dots }, { "Reference.Snakes", GrapeMotif.Dots }
        };

        // Page gradient (top, bottom) and the colour of the light behind the board, as in the approved mock-ups.
        // Screens that blend their page colour per turn (Ludo, Yatzy, Backgammon) have no entry, so the blend shows.
        private static readonly Dictionary<string, int[]> GrapeSkies = new Dictionary<string, int[]>
        {
            { "VideoReview.MazePaint", new[] { 0x2E1760, 0x160A30, 0x6B3FB0 } },
            { "Reference.Nuts", new[] { 0x3E2468, 0x1C0F36, 0x6A48B0 } }, { "Reference.Escape", new[] { 0x2A1C47, 0x120A22, 0x6B2FB3 } },
            { "Reference.ColorBlocks", new[] { 0x32206A, 0x140C2E, 0x6B4FD0 } }, { "Reference.MultiFill", new[] { 0x2A1C47, 0x120A22, 0x6B2FB3 } },
            { "Reference.BlockFill", new[] { 0x2A1C47, 0x120A22, 0x6B2FB3 } }, { "VideoReview.WaterSort", new[] { 0x2A1C47, 0x160D28, 0x6B2FB3 } },
            { "Reference.Spades", new[] { 0x1D1233, 0x120A22, 0x6B2FB3 } }, { "Reference.Spider", new[] { 0x25164A, 0x12092A, 0x6B2FB3 } },
            { "Reference.Spiderette", new[] { 0x1E3560, 0x0F1B36, 0x3A74C4 } }, { "Reference.NumberDrop", new[] { 0x3A2268, 0x160A2E, 0x7B4FD0 } },
            { "Reference.CrossSums", new[] { 0x2B2E6E, 0x12103A, 0x5A6CE0 } }, { "Reference.NumberConnect", new[] { 0x123F66, 0x0A1634, 0x2FA0D0 } },
            { "Reference.ColorCards", new[] { 0x43206E, 0x160930, 0x9A50D8 } }, { "Reference.ColorConnect", new[] { 0x241150, 0x0C0620, 0x4A3AB0 } },
            { "Reference.Freecell", new[] { 0x17406E, 0x0A1430, 0x3A8AD0 } }, { "Reference.Solitaire", new[] { 0x0F5A4C, 0x07221F, 0x2FB08A } },
            { "Reference.Sudoku", new[] { 0x2C1C6A, 0x0E0A2C, 0x5B5CE0 } }, { "Reference.Hearts", new[] { 0x4A1038, 0x1A0418, 0xC03A6A } },
            { "Reference.NumberSlide", new[] { 0x532A5E, 0x210E26, 0x704B99 } }, { "Reference.Minesweeper", new[] { 0x2F275B, 0x100D25, 0x594997 } },
            { "Reference.Hangman", new[] { 0x282359, 0x0D0A24, 0x554696 } }, { "Reference.SoundMemory", new[] { 0x262259, 0x0C0A24, 0x544596 } },
            { "Reference.Snake", new[] { 0x362468, 0x130B2B, 0x5D46A0 } }, { "Reference.Chess", new[] { 0x2F2159, 0x100924, 0x594596 } },
            { "Reference.Pool", new[] { 0x2A2251, 0x0E0A20, 0x564591 } }, { "Reference.Sliding", new[] { 0x2F2462, 0x100B28, 0x59479C } },
            { "Reference.PingPong", new[] { 0x352468, 0x130B2B, 0x5D46A0 } }, { "Reference.WoodenBlocks", new[] { 0x442840, 0x1A0D18, 0x664986 } },
            { "Reference.Soccer", new[] { 0x1E4940, 0x081C18, 0x4E5E86 } }, { "Reference.WordFinder", new[] { 0x1B4853, 0x071C21, 0x4D5D92 } },
            { "Reference.FruitMerge", new[] { 0x2A535B, 0x0E2125, 0x566497 } }, { "Reference.SandFall", new[] { 0x282051, 0x0D0920, 0x554491 } },
            { "Reference.Archery", new[] { 0x2A1660, 0xF08A9A, 0xFFD98A } }, { "Reference.Snakes", new[] { 0x241650, 0x0E0824, 0x5A3AB0 } },
            { "Reference.AnimalStack", new[] { 0x303A75, 0x111631, 0x5A55A8 } }
        };

        // True while the current game page is dark and styled by this kit: captions under buttons are then white.
        private static bool _grapeDarkPage;

        // Dialog colours: dim behind it, NO and YES with their lips.
        private static Color GrapeDim(byte alpha) { return Grape.C(0x150E22, alpha); }
        private static readonly Color GrapeNo = Grape.C(0xC93B68), GrapeNoLip = Grape.C(0x86203F);
        private static readonly Color GrapeYes = Grape.C(0x8A4FD6), GrapeYesLip = Grape.C(0x52288F);

        private static Color GrapeShade(Color c, float t) { var r = Color.Lerp(c, Color.black, t); r.a = c.a; return r; }
        private static Color GrapeTint(Color c, float t) { var r = Color.Lerp(c, Color.white, t); r.a = c.a; return r; }

        // ---- generated sprites ---------------------------------------------------------------------
        private static Sprite _grapeBevel, _grapeBevelOct, _grapeRing, _grapeFade;
        private static readonly Sprite[] _grapePatterns = new Sprite[4];

        private static Sprite GrapeSprite(Color32[] pixels, int w, int h, float border, TextureWrapMode wrap, string name)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = wrap, filterMode = FilterMode.Bilinear };
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        // Light top, shaded bottom lip, cut corners. Laid over any fill colour. Texture rows run bottom-up.
        private static Sprite GrapeBevelSprite(float cut, float border, string name)
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float up = y / (size - 1f), alpha, tone;
                if (y < 14) { tone = 0; alpha = .38f; }                                  // lip
                else if (y > size - 5) { tone = 1; alpha = .55f; }                       // top edge light
                else if (up > .62f) { tone = 1; alpha = Mathf.Lerp(.06f, .30f, (up - .62f) / .38f); }
                else { tone = 0; alpha = Mathf.Lerp(.12f, 0, up / .62f); }
                alpha *= Grape.ChamferAlpha(x, y, size, cut);
                byte v = (byte)(255 * tone);
                pixels[y * size + x] = new Color32(v, v, v, (byte)(255 * alpha));
            }
            return GrapeSprite(pixels, size, size, border, TextureWrapMode.Clamp, name);
        }

        private static Sprite GrapeBevel { get { return _grapeBevel != null ? _grapeBevel : (_grapeBevel = GrapeBevelSprite(28, 40, "Grape bevel")); } }
        private static Sprite GrapeBevelOct { get { return _grapeBevelOct != null ? _grapeBevelOct : (_grapeBevelOct = GrapeBevelSprite(128 * .29f, 0, "Grape octagon bevel")); } }

        // Thin outline with cut corners (card faces, framed panels).
        private static Sprite GrapeRing
        {
            get
            {
                if (_grapeRing != null) return _grapeRing;
                const int size = 128;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float ex = Mathf.Min(x + .5f, size - x - .5f), ey = Mathf.Min(y + .5f, size - y - .5f);
                    float depth = Mathf.Min(Mathf.Min(ex, ey), (ex + ey - 28) * .7071f);
                    float alpha = Mathf.Clamp01(depth + .5f) * Mathf.Clamp01(5.5f - depth);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
                }
                return _grapeRing = GrapeSprite(pixels, size, size, 40, TextureWrapMode.Clamp, "Grape ring");
            }
        }

        // Page shading: a little light at the top, darkening towards the bottom.
        private static Sprite GrapeFade
        {
            get
            {
                if (_grapeFade != null) return _grapeFade;
                const int h = 128;
                var pixels = new Color32[4 * h];
                for (int y = 0; y < h; y++)
                {
                    float up = y / (h - 1f);
                    byte v = (byte)(up > .55f ? 255 : 0);
                    float alpha = up > .55f ? Mathf.Lerp(0, .12f, (up - .55f) / .45f) : Mathf.Lerp(.5f, 0, up / .55f);
                    for (int x = 0; x < 4; x++) pixels[y * 4 + x] = new Color32(v, v, v, (byte)(255 * alpha));
                }
                return _grapeFade = GrapeSprite(pixels, 4, h, 0, TextureWrapMode.Clamp, "Grape fade");
            }
        }

        // White, opaque at the top and clear at the bottom: tinted, it turns a flat colour into a gradient.
        private static Sprite _grapeRamp;
        private static Sprite GrapeRamp
        {
            get
            {
                if (_grapeRamp != null) return _grapeRamp;
                const int h = 128;
                var pixels = new Color32[4 * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < 4; x++) pixels[y * 4 + x] = new Color32(255, 255, 255, (byte)(255 * y / (h - 1)));
                return _grapeRamp = GrapeSprite(pixels, 4, h, 0, TextureWrapMode.Clamp, "Grape ramp");
            }
        }

        private static bool GrapeInHeart(float x, float y)
        {
            float a = x * x + y * y - 1;
            return a * a * a - x * x * y * y * y < 0;
        }

        private static bool GrapeInSuit(int suit, float x, float y)
        {
            if (suit == 0) return GrapeInHeart(x * 1.2f, y * 1.2f);
            if (suit == 1) return Mathf.Abs(x) * 1.3f + Mathf.Abs(y) < 1;
            bool stem = y < -.2f && y > -1 && Mathf.Abs(x) < .12f + (-.2f - y) * .25f;
            if (suit == 2) return stem || GrapeInHeart(x * 1.2f, -y * 1.2f + .15f);
            return stem || x * x + (y - .45f) * (y - .45f) < .17f
                || (x - .45f) * (x - .45f) + (y + .1f) * (y + .1f) < .17f || (x + .45f) * (x + .45f) + (y + .1f) * (y + .1f) < .17f;
        }

        // One repeating 128 x 128 tile: a motif in the middle and one at each corner.
        private static Sprite GrapePattern(GrapeMotif motif)
        {
            int index = (int)motif;
            if (_grapePatterns[index] != null) return _grapePatterns[index];
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Offset from the nearest centre (tile middle or corner).
                float cx = x + .5f - 64, cy = y + .5f - 64;
                bool corner = Mathf.Abs(cx) + Mathf.Abs(cy) > 64;
                if (corner) { cx = (x + 64) % size + .5f - 64; cy = (y + 64) % size + .5f - 64; }
                float alpha = 0;
                if (motif == GrapeMotif.Dots)
                    alpha = Mathf.Clamp01((corner ? 3.5f : 7) - Mathf.Sqrt(cx * cx + cy * cy)) * .12f;
                else if (motif == GrapeMotif.Tiles)
                    alpha = Mathf.Abs(cx) < 22 && Mathf.Abs(cy) < 22 && Mathf.Abs(cx) + Mathf.Abs(cy) < 36 ? .045f : 0;
                else if (motif == GrapeMotif.Diamonds)
                    alpha = Mathf.Clamp01(2.2f - Mathf.Abs(Mathf.Abs(cx) + Mathf.Abs(cy) - 28)) * .09f;
                else
                    alpha = GrapeInSuit(corner ? 2 : 0, cx / 19, cy / 19) ? .065f : 0;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
            }
            return _grapePatterns[index] = GrapeSprite(pixels, size, size, 0, TextureWrapMode.Repeat, "Grape pattern " + motif);
        }

        // ---- shipped pictures (Assets/Resources/Reskin) ---------------------------------------------
        private static readonly Dictionary<string, Sprite> _grapeArt = new Dictionary<string, Sprite>();

        private static Sprite GrapeArtSprite(string path)
        {
            Sprite sprite;
            if (_grapeArt.TryGetValue(path, out sprite) && sprite != null) return sprite;
            var texture = Resources.Load<Texture2D>("Reskin/" + path);
            sprite = texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            _grapeArt[path] = sprite;
            return sprite;
        }

        // Settings picture by file name; a missing file draws nothing instead of a white box.
        private static Image GrapeArtImage(Transform parent, string name, Color tint, float x, float y, float w, float h)
        {
            var sprite = GrapeArtSprite("Settings/" + name);
            var image = GrapeImage(parent, "Art." + name, sprite, tint);
            image.enabled = sprite != null;
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        // ---- pieces --------------------------------------------------------------------------------
        private static Image GrapeImage(Transform parent, string name, Sprite sprite, Color tint)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            return image;
        }

        // Called by ReviewPage: translucent layers over the page colour, behind everything else.
        private void GrapeBackdrop(RectTransform page, Color color, string name)
        {
            _grapeDarkPage = false;
            GrapeMotif motif;
            if (!GrapeBackdrops.TryGetValue(name, out motif)) return;
            bool light = color.r * .3f + color.g * .59f + color.b * .11f > .6f;
            _grapeDarkPage = !light;
            var layer = new GameObject("Grape.Backdrop", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, -120, 720, ReviewHeight + 240);
            int[] sky;
            bool hasSky = GrapeSkies.TryGetValue(name, out sky);
            if (hasSky)
            {
                float night = ReferenceDarkMode ? .35f : 0;
                var floor = GrapeImage(layer, "SkyBottom", null, GrapeShade(Grape.C(sky[1]), night)); Stretch(floor.rectTransform);
                var top = GrapeImage(layer, "SkyTop", GrapeRamp, GrapeShade(Grape.C(sky[0]), night)); Stretch(top.rectTransform);
                color = GrapeShade(Grape.C(sky[2]), night);
                _grapeDarkPage = true; light = false;
            }
            var pattern = GrapeImage(layer, "Pattern", GrapePattern(motif), light ? new Color(.35f, .2f, .6f, .8f) : Color.white);
            pattern.type = Image.Type.Tiled; Stretch(pattern.rectTransform);
            var glow = GrapeImage(layer, "Glow", Art.Glow, light ? new Color(1, 1, 1, .8f) : hasSky ? new Color(color.r, color.g, color.b, .55f) : GrapeTint(color, .55f));
            Place(glow.rectTransform, -300, ReviewHeight * .5f + 120 - 760, 1320, 1520);
            var fade = GrapeImage(layer, "Fade", GrapeFade, new Color(1, 1, 1, light ? .35f : 1));
            Stretch(fade.rectTransform);
        }

        // The pattern and light of GrapeBackdrop belong on top of a flat page-colour panel, not under it.
        private static void GrapeOverPaint(RectTransform page, RectTransform paint)
        {
            var backdrop = page.Find("Grape.Backdrop");
            if (backdrop != null) backdrop.SetSiblingIndex(paint.GetSiblingIndex());
        }

        // Bevel and gloss over a panel or tile; follows the host's alpha so hidden hosts stay hidden.
        private static void GrapeGloss(Component host, float radius)
        {
            var image = host.GetComponent<Image>();
            var gloss = GrapeImage(host.transform, "Grape.Gloss", GrapeBevel, Color.white);
            gloss.type = Image.Type.Sliced; gloss.pixelsPerUnitMultiplier = 40f / Mathf.Max(1, radius);
            Stretch(gloss.rectTransform); gloss.transform.SetAsFirstSibling();
            if (image != null) gloss.gameObject.AddComponent<GrapeGlossFollow>().Bind(image, gloss);
        }

        private static void GrapeOctagonGloss(Component host)
        {
            var image = host.GetComponent<Image>();
            var gloss = GrapeImage(host.transform, "Grape.Gloss", GrapeBevelOct, Color.white);
            Stretch(gloss.rectTransform); gloss.transform.SetAsFirstSibling();
            if (image != null) gloss.gameObject.AddComponent<GrapeGlossFollow>().Bind(image, gloss);
        }

        private static void GrapeDrop(Component target, float depth)
        {
            var shadow = target.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .35f); shadow.effectDistance = new Vector2(2, -depth); shadow.useGraphicAlpha = true;
        }

        // A piece with volume: drop shadow plus bevel.
        private static void GrapeGem(Component host, float radius, float depth = 6)
        {
            GrapeDrop(host, depth);
            GrapeGloss(host, radius);
        }

        // Framed plate behind a "Level N" title, for screens that build their own header.
        private void GrapeLevelPlate(RectTransform page)
        {
            var plate = Panel(page, Grape.C(0x43287A)); plate.name = "Grape.LevelPlate";
            Place(plate, 206, 120, 308, 86); ReviewPlate(plate, Grape.C(0x43287A), 24);
            plate.GetComponent<Image>().raycastTarget = false;
            GrapeGem(plate, 24, 8);
        }

        // Thin gold line just inside a panel.
        private static void GrapeTrim(Transform host, float radius, float inset)
        {
            var line = GrapeImage(host, "Grape.Trim", GrapeRing, Grape.C(0xFFD66B, 170));
            line.type = Image.Type.Sliced; line.pixelsPerUnitMultiplier = 40f / Mathf.Max(1, radius);
            Stretch(line.rectTransform);
            line.rectTransform.offsetMin = new Vector2(inset, inset); line.rectTransform.offsetMax = new Vector2(-inset, -inset);
        }

        // Soft light behind something, e.g. a start dot or a lifted piece.
        private static Image GrapeGlow(Transform parent, float x, float y, float w, float h, Color tint)
        {
            var glow = GrapeImage(parent, "Grape.Glow", Art.Glow, tint);
            Place(glow.rectTransform, x, y, w, h);
            return glow;
        }

        // Dotted border just inside a panel of the given size.
        private static void GrapeDots(Transform host, float w, float h, float inset, float size, Color tint)
        {
            float x1 = w - inset, y1 = h - inset, step = size * 3;
            int across = Mathf.Max(1, Mathf.RoundToInt((x1 - inset) / step)), down = Mathf.Max(1, Mathf.RoundToInt((y1 - inset) / step));
            for (int i = 0; i <= across; i++)
            {
                float x = Mathf.Lerp(inset, x1, i / (float)across) - size / 2;
                Place(GrapeImage(host, "Grape.Dot", ReviewDisc(), tint).rectTransform, x, inset - size / 2, size, size);
                Place(GrapeImage(host, "Grape.Dot", ReviewDisc(), tint).rectTransform, x, y1 - size / 2, size, size);
            }
            for (int i = 1; i < down; i++)
            {
                float y = Mathf.Lerp(inset, y1, i / (float)down) - size / 2;
                Place(GrapeImage(host, "Grape.Dot", ReviewDisc(), tint).rectTransform, inset - size / 2, y, size, size);
                Place(GrapeImage(host, "Grape.Dot", ReviewDisc(), tint).rectTransform, x1 - size / 2, y, size, size);
            }
        }

        // Shaded strip behind a row of card slots.
        private void GrapeTopBand(Transform parent, float x, float y, float w, float h)
        {
            var band = Panel(parent, new Color(0, 0, 0, .25f)); band.name = "Grape.Band";
            Place(band, x, y, w, h); ReviewPlate(band, new Color(0, 0, 0, .25f), 20);
            band.GetComponent<Image>().raycastTarget = false;
        }

        // Raised frame with a gold line round a sunken surface. (x, y, w, h) is the playing area; the frame
        // grows outwards by pad. Call before building the board so that it stays behind.
        private RectTransform GrapeTray(Transform parent, float x, float y, float w, float h, Color inner, Color rim, float pad = 14, float radius = 30)
        {
            var tray = new GameObject("Grape.Tray", typeof(RectTransform)).GetComponent<RectTransform>();
            tray.SetParent(parent, false); Place(tray, x - pad, y - pad, w + 2 * pad, h + 2 * pad);
            System.Func<float, float, float, float, Color, float, RectTransform> plate = (px, py, pw, ph, tint, corner) =>
            {
                var panel = Panel(tray, tint); Place(panel, px, py, pw, ph); ReviewPlate(panel, tint, corner);
                panel.GetComponent<Image>().raycastTarget = false;
                return panel;
            };
            plate(0, 12, w + 2 * pad, h + 2 * pad, new Color(0, 0, 0, .35f), radius);
            var frame = plate(0, 0, w + 2 * pad, h + 2 * pad, rim, radius);
            GrapeGloss(frame, radius);
            plate(pad - 3, pad - 3, w + 6, h + 6, Grape.Reward, Mathf.Max(6, radius - pad + 3));
            plate(pad, pad, w, h, inner, Mathf.Max(4, radius - pad));
            return tray;
        }
    }

    // Keeps a gloss overlay white and as visible as the panel under it, even when game code recolours either.
    public sealed class GrapeGlossFollow : MonoBehaviour
    {
        private Image _host, _own;

        public void Bind(Image host, Image own) { _host = host; _own = own; Apply(); }

        private void LateUpdate() { Apply(); }

        private void Apply()
        {
            if (_host == null || _own == null) return;
            var wanted = new Color(1, 1, 1, _host.color.a);
            if (_own.color != wanted) _own.color = wanted;
            if (_own.enabled != _host.enabled) _own.enabled = _host.enabled;
        }
    }
}
