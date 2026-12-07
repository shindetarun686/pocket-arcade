using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Evidence-backed launcher/settings and Water Sort presentation. The same
    // views run in ordinary players when the verified reference artwork is bundled.
    public sealed partial class PocketArcadeApp
    {
        private static bool VideoReviewEnabled
        {
            get
            {
#if POCKET_ARCADE_VIDEO_REVIEW
                return true;
#else
                return false;
#endif
            }
        }
        private static bool ReferenceDarkMode { get { return PlayerPrefs.GetInt("settings.reference.darkmode", 0) != 0; } }
        private static Color ReviewCream { get { return ReferenceDarkMode ? new Color32(40, 35, 49, 255) : new Color32(254, 242, 230, 255); } }
        private static Color ReviewHeaderFill { get { return ReferenceDarkMode ? new Color32(49, 42, 58, 255) : Color.white; } }
        private static readonly Color ReviewPink = new Color32(204, 137, 171, 255); // recorded chevron #CC89AB
        private static readonly Color ReviewPurple = new Color32(143, 88, 157, 255);
        private static Color ReviewInk { get { return ReferenceDarkMode ? new Color32(247, 234, 241, 255) : new Color32(70, 73, 79, 255); } }
        private static readonly Color ReviewPlum = new Color32(40, 31, 57, 255);
        private static readonly Color ReviewGold = new Color32(255, 197, 40, 255);
        private static Sprite _reviewDisc;
        private static Sprite ReviewDisc()
        {
            if (_reviewDisc != null) return _reviewDisc;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x + .5f - size / 2, y + .5f - size / 2).magnitude;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(size / 2 - distance)));
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _reviewDisc = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
        }
        private float ReviewHeight { get { return ScreenH * 720f / ScreenW; } }

        private RectTransform ReviewPage(Color color, string name)
        {
            _gameSkin = null;
            Clear();
            var bg = _root.GetChild(_root.childCount - 1).GetComponent<Image>();
            bg.sprite = null; bg.color = color;
            var page = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(_root, false);
            Place(page, 0, 0, 720, ReviewHeight);
            page.localScale = Vector3.one * (ScreenW / 720f);
            return page;
        }

        private static void ReviewPlate(RectTransform rect, Color color, float radius = 32)
        {
            var image = rect.GetComponent<Image>();
            image.color = color; image.sprite = LauncherRounded(); image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 40f / Mathf.Max(1, radius);
        }

        private Text ReviewText(Transform parent, string value, float x, float y, float w, float h, int size, Color tint, bool bold = true)
        {
            var label = Text(parent, value, size, bold ? FontStyle.Bold : FontStyle.Normal, tint);
            label.color = tint;
            if (bold && Art.ReferenceMenuFont != null) { label.font = Art.ReferenceMenuFont; label.fontStyle = FontStyle.Normal; }
            Place(label.rectTransform, x, y, w, h);
            return label;
        }

        private Button ReviewButton(Transform parent, string name, string value, Color fill, Action action, float x, float y, float w, float h)
        {
            var button = Button(parent, value, fill, action);
            button.name = name;
            Place(button.GetComponent<RectTransform>(), x, y, w, h);
            button.GetComponentInChildren<Text>().color = ReviewInk;
            return button;
        }

        private Button ReviewCircle(Transform parent, string name, string kind, string label, float x, float y, float size, Color fill, Color ink, Action action)
        {
            var button = ReviewButton(parent, name, "", fill, action, x, y, size, size);
            button.image.sprite = ReviewDisc(); button.image.type = Image.Type.Simple;
            string assetName = kind == "undo" ? "Undo" : kind == "bulb" ? "Hint" : kind == "restart" ? "RestartIcon" : null;
            // "ref:<Name>" uses any original icon imported into Resources/ReferenceUI
            // (Add, Bolt, Erase, Pencil, Shovel, Flag, Broom, Reshuffle, Home, Settings, ...).
            if (assetName == null && kind != null && kind.StartsWith("ref:")) assetName = kind.Substring(4);
            var sourceIcon = assetName == null ? null : Art.ReferenceIcon(assetName);
            Image referenceIcon = null;
            if (sourceIcon != null)
            {
                referenceIcon = new GameObject("Reference.Icon." + assetName, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                referenceIcon.transform.SetParent(button.transform, false); referenceIcon.sprite = sourceIcon; referenceIcon.preserveAspect = true;
                referenceIcon.color = ink; referenceIcon.raycastTarget = false;
                Place(referenceIcon.rectTransform, size * .14f, size * .14f, size * .72f, size * .72f);
            }
            else
            {
                var icon = Glyph(button.transform, kind, ink, size * .22f, size * .22f, size * .56f, size * .56f);
                icon.Weight = size * .065f;
            }
            if (fill == ReviewGold && Art.ReferenceIcon("PowerButtonFrame") != null)
            {
                var frame = new GameObject("Reference.PowerButtonFrame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                frame.transform.SetParent(button.transform, false); frame.sprite = Art.ReferenceIcon("PowerButtonFrame"); frame.raycastTarget = false; Stretch(frame.rectTransform);
                if (referenceIcon != null) referenceIcon.transform.SetAsLastSibling();
            }
            Text caption = null;
            if (label != null)
            {
                caption = ReviewText(button.transform, label, -30, size + 4, size + 60, 36, 24, fill);
                caption.alignment = TextAnchor.MiddleCenter;
            }
            var states = button.colors;
            states.normalColor = states.selectedColor = Color.white;
            states.disabledColor = referenceIcon != null ? Color.white : new Color(.43f, .47f, .51f, .55f);
            states.highlightedColor = new Color(.96f, .93f, 1, 1); states.pressedColor = new Color(.84f, .78f, .9f, 1);
            button.colors = states;
            if (referenceIcon != null) button.gameObject.AddComponent<ReferenceCircleState>().Initialize(button, referenceIcon, caption, fill, ink);
            return button;
        }

        private void ReviewHeader(RectTransform page, string title, Action back, bool menu = false, int headingSize = 46)
        {
            var header = Panel(page, ReviewHeaderFill); header.name = "Reference.Header";
            Place(header, 0, 0, 720, 218); header.GetComponent<Image>().raycastTarget = false;
            var divider = Panel(header, new Color32(216, 159, 127, 255));
            Place(divider, 0, 209, 720, 9); divider.GetComponent<Image>().raycastTarget = false;
            var b = ReviewButton(header, menu ? "Launcher.Settings" : "TopBar.Back", "", Color.clear, back, 10, 107, 112, 96);
            if (menu)
            {
                foreach (var line in new[] { new Vector3(38, 140, 64), new Vector3(38, 165, 39) })
                {
                    var stroke = Panel(b.transform, ReviewPink); stroke.GetComponent<Image>().raycastTarget = false;
                    Place(stroke, line.x - 10, line.y - 107, line.z, 10); ReviewPlate(stroke, ReviewPink);
                }
            }
            else
            {
                var chevron = ReviewText(b.transform, "‹", 22, 8, 60, 76, 68, ReviewPink);
                chevron.alignment = TextAnchor.MiddleCenter;
            }
            if (title != null)
            {
                var heading = ReviewText(header, title, 130, 126, 460, 72, headingSize,
                    ReferenceDarkMode ? new Color32(241, 179, 144, 255) : new Color32(168, 90, 57, 255));
                heading.alignment = TextAnchor.MiddleCenter;
            }
        }

        private static Color ReviewCardColor(string id)
        {
            switch (id)
            {
                case "118_RINGSORT": case "125_AMAZE": return ReviewPlum;
                case "154_QUEENS": case "158_SHIKAKU": return ReviewCream;
                case "141_ARROWS": return new Color32(191, 235, 244, 255);
                case "152_MATCHINGNUMBERS": case "111_NUMBERSUMS": case "59_SUDOKU": case "4_TRIS": return new Color32(0, 185, 222, 255);
                case "99_WATERSORT": return new Color32(80, 48, 98, 255);
                case "73_2048": return new Color32(169, 91, 103, 255);
                case "76_HANGMAN": return new Color32(255, 178, 118, 255);
                default: return LauncherArtwork.BackgroundFor(id);
            }
        }

        // ---- Main menu (original GamesList popup) --------------------------------
        // Evidence: UIReview/parity-20261126/launcher.md. [D] = decoded level1
        // GamesList hierarchy, [O] = Screen_Recording_20261120_114731 /
        // 20261122_123528 / 20261124_152114 measured at 720 x 1612.
        // Banner geometry in px of the 338.25 x 429.5 reference banner (original
        // cell 126 x 160 units x 2.6845 px per unit).
        private const float LauncherBannerW = 338.25f, LauncherBannerH = 429.5f;
        private const float LauncherUnit = 2.687f;   // px per original canvas unit at 720 x 1612
        private bool _launcherRevealFromWhite, _setupRevealFromWhite;
        private static float _launcherCapRatio = -1;

        // Original visible order of the release banners [O] (recording 20261120,
        // 10-36 s), reduced to the games present in this app; the 7 games added 2026-11-27
        // sit at their APK GamesList hierarchy positions [D].
        private static readonly string[] LauncherOriginalOrder = {
            "118_RINGSORT", "154_QUEENS", "141_ARROWS", "125_AMAZE", "158_SHIKAKU", "152_MATCHINGNUMBERS",
            "116_BLOCKBLAST", "110_UNBLOCKME", "132_SLOPE", "87_BACKGAMMON", "108_FILL2", "139_TOWER", "99_WATERSORT", "107_DOMINO", "108_FILL",
            "134_SPADES", "109_SPIDERETTE", "109_SPIDERSOLITAIRE", "71_YAZY", "105_DARTS", "115_NUMBERDROP", "111_NUMBERSUMS",
            "83_2248", "102_CARDPARTY", "92_FLOW", "93_FREECELL", "70_LUDO", "58_SOLITAIRE", "59_SUDOKU", "98_HEARTS",
            "117_REVERSI", "64_TAPMATCH", "73_2048", "44_CONNECT4", "4_TRIS", "74_WORDLE", "80_MINESWEEPER",
            "76_HANGMAN", "78_SIMON", "79_SNAKE2", "66_CHESS2", "81_CHESSPUZZLE", "23_DAMA", "3_POOL", "49_MEMORY", "60_SLIDINGPUZZLE", "1_PINGPONG",
            "62_BLOCKPUZZLE", "57_DOTSBOXES", "67_MANCALA", "82_SOCCERSTARS", "112_ARCHERY2", "75_WORDFINDER", "95_WATERMELON", "72_FLAPPYDUNK",
            "84_BATTLESHIP", "121_SANDFALL", "128_ANIMALTOWER", "136_SNAKES", "145_GUESS_THE_PERSON" };

        // Two-line titles as wrapped by the original [O]; every other English
        // title is one line. Translated titles wrap automatically.
        private static string LauncherTitleBreak(string id)
        {
            switch (id)
            {
                case "118_RINGSORT": return "NUTS AND|BOLTS";
                case "152_MATCHINGNUMBERS": return "MATCHING|NUMBERS";
                case "108_FILL2": return "MULTI-COLOR|FILL";
                case "109_SPIDERSOLITAIRE": return "SPIDER|SOLITAIRE";
                case "92_FLOW": return "COLOR|CONNECT";
                case "78_SIMON": return "SOUND|MEMORY";
                case "81_CHESSPUZZLE": return "CHESS|PUZZLES";
                case "60_SLIDINGPUZZLE": return "SLIDING|PUZZLE";
                case "57_DOTSBOXES": return "DOTS AND|BOXES";
                case "62_BLOCKPUZZLE": return "WOODEN|BLOCKS";
                default: return null;
            }
        }

        // Banner Title m_fontColor and Underline Image colour per game [D].
        private static void LauncherBannerInk(string id, out Color title, out Color underline)
        {
            string t, u;
            switch (id)
            {
                case "118_RINGSORT": t = "FD6184"; u = "FD6084"; break;
                case "154_QUEENS": t = u = "D5457C"; break;
                case "141_ARROWS": t = u = "00A2C8"; break;
                case "125_AMAZE": t = u = "FF3976"; break;
                case "158_SHIKAKU": t = u = "D95F93"; break;
                case "116_BLOCKBLAST": case "102_CARDPARTY": case "73_2048": t = u = "FFBF2F"; break;
                case "110_UNBLOCKME": t = "FF5A61"; u = "FE5B61"; break;
                case "132_SLOPE": t = "D646A5"; u = "D645A5"; break;
                case "108_FILL2": case "108_FILL": t = "B8B8BE"; u = "B7B7BF"; break;
                case "139_TOWER": t = "24416E"; u = "23426E"; break;
                case "99_WATERSORT": t = "E0B6F3"; u = "DFB5F3"; break;
                case "134_SPADES": t = "0D4114"; u = "0E4114"; break;
                case "109_SPIDERETTE": t = "BB7BE2"; u = "BB7CE3"; break;
                case "109_SPIDERSOLITAIRE": t = u = "CA544D"; break;
                case "105_DARTS": t = "78230C"; u = "79220D"; break;
                case "115_NUMBERDROP": t = u = "80CD64"; break;
                case "111_NUMBERSUMS": t = u = "075887"; break;
                case "83_2248": t = u = "04C770"; break;
                case "92_FLOW": t = u = "FFBC30"; break;
                case "93_FREECELL": t = u = "9ECDEC"; break;
                case "58_SOLITAIRE": t = u = "043F19"; break;
                case "59_SUDOKU": t = u = "C9F5FF"; break;
                case "98_HEARTS": t = "950F13"; u = "960F14"; break;
                case "117_REVERSI": t = "86CDFF"; u = "85CDFF"; break;
                case "64_TAPMATCH": t = u = "712D2A"; break;
                case "44_CONNECT4": t = "01CFFF"; u = "00C2F0"; break;
                case "4_TRIS": t = "232629"; u = "222528"; break;
                case "74_WORDLE": t = u = "414852"; break;
                case "80_MINESWEEPER": t = u = "ECFBFF"; break;
                case "76_HANGMAN": t = u = "E2310C"; break;
                case "78_SIMON": t = u = "00C1EF"; break;
                case "79_SNAKE2": t = u = "FD5E58"; break;
                case "81_CHESSPUZZLE": t = u = "74CA3D"; break;
                case "49_MEMORY": t = u = "FFBB30"; break;
                case "1_PINGPONG": t = u = "424952"; break;
                case "62_BLOCKPUZZLE": t = "FFC578"; u = "FFC57A"; break;
                case "57_DOTSBOXES": t = "EC5E56"; u = "FF5F57"; break;
                case "67_MANCALA": t = "FFC375"; u = "FFC376"; break;
                // Code-drawn cards added 2026-11-27 (no original banner): inks chosen
                // for >= 4.5:1 contrast on LauncherArtwork.BackgroundFor [I].
                case "66_CHESS2": t = u = "FFD66B"; break;      // on #5B4FA6, 4.8:1
                case "23_DAMA": t = u = "3D0F0A"; break;        // on #E05A47, 4.5:1
                case "87_BACKGAMMON": t = u = "FFE6A6"; break;  // on #2B6F4A, 4.9:1
                case "70_LUDO": t = u = "FFFFFF"; break;        // on #2E4E9A, 7.9:1
                case "71_YAZY": t = u = "4A2208"; break;        // on #F2A93B, 6.9:1
                case "107_DOMINO": t = u = "FFFFFF"; break;     // on #17767E, 5.3:1
                case "3_POOL": t = u = "8EE3A8"; break;         // on #243B63, 7.3:1
                default: t = u = "FFFFFF"; break;    // Matching Numbers, Sliding Puzzle
            }
            if (!ColorUtility.TryParseHtmlString("#" + t, out title)) title = Color.white;
            if (!ColorUtility.TryParseHtmlString("#" + u, out underline)) underline = title;
        }

        private static Color LauncherHex(string hex, float alpha = 1)
        {
            Color c; if (!ColorUtility.TryParseHtmlString("#" + hex, out c)) c = Color.white;
            c.a = alpha; return c;
        }

        // Cap height / font size of the menu font, so titles reproduce the
        // recorded cap heights whichever font asset is bundled.
        private static float LauncherCapRatio(Font font)
        {
            if (_launcherCapRatio > 0) return _launcherCapRatio;
            float ratio = .72f;
            if (font != null)
            {
                font.RequestCharactersInTexture("H", 100, FontStyle.Normal);
                CharacterInfo info;
                if (font.GetCharacterInfo('H', out info, 100, FontStyle.Normal) && info.glyphHeight > 20) ratio = info.glyphHeight / 100f;
            }
            return _launcherCapRatio = ratio;
        }

        private static float LauncherTextWidth(Font font, string value, int size)
        {
            if (font == null || string.IsNullOrEmpty(value)) return 0;
            font.RequestCharactersInTexture(value, size, FontStyle.Normal);
            float width = 0; CharacterInfo info;
            foreach (char c in value) if (font.GetCharacterInfo(c, out info, size, FontStyle.Normal)) width += info.advance;
            return width;
        }

        private Image LauncherImage(Transform parent, string name, Sprite sprite, Color color, float cx, float cy, float w, float h, bool preserve)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = sprite; image.color = color; image.raycastTarget = false;
            image.preserveAspect = preserve;
            SetupCentre(image.rectTransform, cx, cy, w, h);
            return image;
        }

        // Title (CocogooseNarrow in the original, upper-case style, top-left
        // aligned, autosize 13.6 -> 5.05 units) and its rounded underline.
        // Measured [O]: title caps from x 41, cap top y 46, cap height 27,
        // line pitch 34; underline x 40, 117.5 x 9, 17 px under the last line.
        // reduceBannerTextHeight (Number Connect 8, Number Merge 4) keeps the
        // title on one line, shrinking it when needed [F]/[O].
        private void LauncherBannerTitle(RectTransform banner, PlayableGame game, Color titleColor, Color underlineColor)
        {
            string id = game.Id, localTitle = Loc.T(game.Title);
            bool translated = localTitle != game.Title;
            string upper = Loc.IsCjk ? localTitle : localTitle.ToUpperInvariant();
            int reduce = id == "83_2248" ? 8 : id == "115_NUMBERDROP" ? 4 : 0;
            int maxLines = reduce > 0 ? 1 : 2;
            const float boxWidth = 274, capFull = 27;
            Font font = Art.ReferenceMenuFont;
            float capRatio = LauncherCapRatio(font);
            Func<float, int> sizeFor = k => Mathf.Max(8, Mathf.RoundToInt(capFull * k / capRatio));

            string[] lines = null;
            string pattern = translated ? null : LauncherTitleBreak(id);
            if (pattern != null && pattern.Replace("|", " ") == upper) lines = pattern.Split('|');
            float scale = 1;
            if (lines == null)
            {
                if (!translated || font == null) lines = new[] { upper };
                else
                {
                    // Greedy word wrap like TMP, then autosize until it fits.
                    for (int attempt = 0; attempt < 14; attempt++, scale *= .93f)
                    {
                        int size = sizeFor(scale);
                        var built = new System.Collections.Generic.List<string>();
                        string current = "";
                        foreach (var word in upper.Split(' '))
                        {
                            string candidate = current.Length == 0 ? word : current + " " + word;
                            if (current.Length > 0 && LauncherTextWidth(font, candidate, size) > boxWidth) { built.Add(current); current = word; }
                            else current = candidate;
                        }
                        if (current.Length > 0) built.Add(current);
                        lines = built.ToArray();
                        if (lines.Length <= maxLines && lines.All(l => LauncherTextWidth(font, l, size) <= boxWidth)) break;
                    }
                    if (lines.Length > maxLines) lines = new[] { upper };
                }
            }
            // Autosize: shrink until the widest line fits the 274 px box.
            float widest = lines.Max(l => LauncherTextWidth(font, l, sizeFor(scale)));
            if (widest > boxWidth) scale *= boxWidth / widest;
            scale = Mathf.Max(scale, 5.05f / 13.6f);
            int fontSize = sizeFor(scale);
            float capTop = 37.6f + 8.4f * scale, capHeight = capFull * scale, pitch = 34 * scale;
            for (int i = 0; i < lines.Length; i++)
            {
                var line = SetupCapText(banner, lines[i], 40, capTop + capHeight / 2 + i * pitch, boxWidth, fontSize, titleColor, TextAnchor.MiddleLeft);
                line.name = "Title." + i;
            }
            var underline = Panel(banner, underlineColor); underline.name = "Underline";
            underline.GetComponent<Image>().raycastTarget = false;
            Place(underline, 40, capTop + capHeight + (lines.Length - 1) * pitch + 17, 117.5f, 9);
            ReviewPlate(underline, underlineColor, 4.5f);
        }

        // NEW! / MOST POPULAR! badges: original sprites (imported as
        // ReferenceUI/NewBadge, PopularBadge) at banner offset (-35.5, -39.2)
        // units, scale 0.4 [D]; label caps measured on the recording [O].
        private void LauncherBannerBadge(RectTransform banner, bool popular)
        {
            var sprite = Art.ReferenceIcon(popular ? "PopularBadge" : "NewBadge");
            if (sprite == null) return;
            var host = new GameObject(popular ? "PopularBadge" : "NewBadge", typeof(RectTransform)).GetComponent<RectTransform>();
            host.SetParent(banner, false); Place(host, 0, 0, LauncherBannerW, LauncherBannerH);
            LauncherImage(host, "Badge", sprite, Color.white, 73.8f, 320f, 191.1f, 126.7f, true);
            float ratio = LauncherCapRatio(Art.ReferenceMenuFont);
            if (popular)
            {
                SetupCapText(host, Loc.T("MOST"), -60, 301.5f, 244, Mathf.RoundToInt(28 / ratio), Color.white, TextAnchor.MiddleCenter);
                SetupCapText(host, Loc.T("POPULAR!"), -60, 338f, 243, Mathf.RoundToInt(15 / ratio), Color.white, TextAnchor.MiddleCenter);
            }
            else SetupCapText(host, Loc.T("NEW!"), -60, 317f, 243, Mathf.RoundToInt(31 / ratio), Color.white, TextAnchor.MiddleCenter);
        }

        // Fixed background behind the list (GameBackground/Content_Default) [D]:
        // cream page, two drifting three-circle clouds, nine elliptical hills,
        // a ground bar and eight crown tufts at the bottom.
        private void LauncherBackground(RectTransform page, float h)
        {
            bool dark = ReferenceDarkMode;
            Color hill = dark ? LauncherHex("252729") : LauncherHex("FEE8D7");
            Color ground = dark ? LauncherHex("2C2F30") : LauncherHex("FED7BE");
            Color cloud = dark ? LauncherHex("252729") : Color.white;
            float u = LauncherUnit, bottomCentre = h - 15.6f * u;
            var layer = new GameObject("Launcher.Background", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, 0, 720, h);

            Vector3[] clouds = { new Vector3(-118.2f, -145.7f, .03f), new Vector3(109.1f, 49.0f, .02f) };
            for (int c = 0; c < clouds.Length; c++)
            {
                var root = new GameObject("Cloud." + c, typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(layer, false); Place(root, 360 + clouds[c].x * u, h / 2 - clouds[c].y * u, 0, 0);
                float s = .4f * u;
                var pill = LauncherImage(root, "Puff", LauncherRounded(), cloud, -3.9f * s, 19.0f * s, 140.8f * s, 67.8f * s, false);
                pill.type = Image.Type.Sliced; pill.pixelsPerUnitMultiplier = 40f / (33.9f * s);
                LauncherImage(root, "Puff.1", ReviewDisc(), cloud, -43f * s, 7f * s, 91.8f * s, 91.8f * s, false);
                LauncherImage(root, "Puff.2", ReviewDisc(), cloud, 27.1f * s, 12f * s, 81.8f * s, 81.8f * s, false);
                var drift = root.gameObject.AddComponent<LauncherCloudDrift>();
                drift.Travel = (c == 0 ? 179.42f : -179.42f) * u; drift.CyclesPerSecond = clouds[c].z;
            }

            float[,] hills = { { 29.0f, 48.4f, 138.5f, 63.2f }, { 132.6f, 56.6f, 138.5f, 63.2f }, { 244.5f, 45.2f, 138.5f, 63.2f },
                { 353.6f, 57.5f, 138.5f, 63.2f }, { -375.5f, 41.6f, 138.5f, 63.2f }, { -271.9f, 49.8f, 138.5f, 63.2f },
                { -160.0f, 38.4f, 138.5f, 63.2f }, { -66.1f, 52.4f, 117.7f, 53.7f }, { 448.0f, 45.0f, 138.5f, 63.2f } };
            for (int i = 0; i < hills.GetLength(0); i++)
            {
                float w = hills[i, 2] * u, hh = hills[i, 3] * u;
                var image = LauncherImage(layer, "Hill." + i, ReviewDisc(), hill, 0, 0, w, hh, false);
                Place(image.rectTransform, 360 + (hills[i, 0] - .54f * hills[i, 2]) * u, bottomCentre - hills[i, 1] * u, w, hh);
            }
            var bar = Panel(layer, ground); bar.name = "Ground"; bar.GetComponent<Image>().raycastTarget = false;
            Place(bar, 0, h - 30 * u, 720, 30 * u);
            var crown = Art.ReferenceIcon("BackgroundCrown");
            if (crown != null)
            {
                float[,] tufts = { { -68.1f, 14, 9.3f }, { -191.4f, 14, 9.3f }, { 78.0f, 14, 9.3f }, { -109.3f, 9, 5.9f },
                    { 45.9f, 9, 5.9f }, { 96.3f, 9, 5.9f }, { 235.4f, 14, 9.3f }, { 194.2f, 9, 5.9f } };
                for (int i = 0; i < tufts.GetLength(0); i++)
                    LauncherImage(layer, "Crown." + i, crown, ground, 360 + tufts[i, 0] * u, bottomCentre - 17.2f * u, tufts[i, 1] * u, tufts[i, 2] * u, false);
            }
        }

        private void BuildVideoLauncher()
        {
            EnsureReferenceSettingsPreferences();
            bool dark = ReferenceDarkMode;
            float h = ReviewHeight;
            var page = ReviewPage(dark ? LauncherHex("202224") : LauncherHex("FEF2E1"), "VideoReview.Launcher");
            LauncherBackground(page, h);

            // List: viewport from the header bar's lower edge so cards pass under
            // the translucent header shadow; content padding 2/2/13/60 units,
            // cells 126 x 160, spacing 8 (first card top at y 253) [D]/[O].
            var viewport = Panel(page, new Color(1, 1, 1, 0)); viewport.name = "Launcher.Viewport";
            Place(viewport, 0, 209, 720, h - 209);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.horizontal = false;
            // Original ScrollRect: Elastic 0.05, deceleration 0.125, sensitivity 65 [D].
            scroll.movementType = ScrollRect.MovementType.Elastic; scroll.elasticity = .05f;
            scroll.decelerationRate = .125f; scroll.scrollSensitivity = 65;
            var content = new GameObject("Game shelf", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(viewport, false); content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero; scroll.content = content;
            var grid = content.GetComponent<GridLayoutGroup>(); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.spacing = new Vector2(21.5f, 21.5f); grid.padding = new RectOffset(11, 11, 44, 161);
            var navigation = viewport.gameObject.AddComponent<LauncherNavigation>();
            navigation.CellAspect = 160f / 126f; navigation.BannerWidth = LauncherBannerW;
            navigation.Initialize(scroll, grid);
            // Favourites first [I: GameBannerButton keeps an originalIndex], then
            // the original order [O].
            var games = PlayableGames().OrderBy(g => IsFavourite(g.Id) ? 0 : 1).ThenBy(g => Array.IndexOf(LauncherOriginalOrder, g.Id)).ToArray();
            Color frameColor = dark ? LauncherHex("2F2E2F") : Color.white;   // Frame DarkModeToggler [D]
            for (int i = 0; i < games.Length; i++)
            {
                var game = games[i];
                var cell = new GameObject("GameCard_" + game.Id, typeof(RectTransform)).GetComponent<RectTransform>();
                cell.SetParent(content, false);
                var banner = new GameObject("Banner", typeof(RectTransform)).GetComponent<RectTransform>();
                banner.SetParent(cell, false);
                banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(.5f, .5f);
                banner.sizeDelta = new Vector2(LauncherBannerW, LauncherBannerH); banner.anchoredPosition = Vector2.zero;

                // Frame: white rounded border filling the cell (BordoRounded) [D];
                // outer corner radius ~43 px [O].
                var frame = Panel(banner, frameColor); frame.name = "Frame"; Stretch(frame);
                ReviewPlate(frame, frameColor, 43); frame.GetComponent<Image>().raycastTarget = false;

                bool hasPoster = Art.Poster(game.Id) != null;
                Color plate = hasPoster ? frameColor : ReviewCardColor(game.Id);
                var card = ReviewButton(banner, "Launch_" + game.Id, "", plate, () =>
                {
                    _launcherPosition = scroll.verticalNormalizedPosition;
                    _launcherReturnId = game.Id;
                    _setupRevealFromWhite = true;
                    AnalyticsSelectGame(game.Id);
                    // Keep the existing APK's difficulty/help/favourite lobby.
                    // The isolated video review retains its direct Water Sort route.
                    if (VideoReviewEnabled && game.Id == "99_WATERSORT") OpenGameWithAnalytics(game); else ShowLobby(game);
                }, 0, 0, 1, 1);
                var cardRect = card.GetComponent<RectTransform>();
                // Poster "Image" 118.3 x 151.8 units centred in the 126 x 160 cell [D].
                Stretch(cardRect); cardRect.offsetMin = new Vector2(10.35f, 11f); cardRect.offsetMax = new Vector2(-10.35f, -11f);
                ReviewPlate(cardRect, plate, 38);
                card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                // Press feedback: frame-only grow, no tint, no shrink [D].
                card.transition = Selectable.Transition.None;
                var shrink = card.GetComponent<PressScale>(); if (shrink != null) Destroy(shrink);
                card.gameObject.AddComponent<LauncherBannerPress>().Frame = frame;
                if (!AddPoster(card.transform, game.Id))
                {
                    var art = new GameObject("Fallback illustration", typeof(RectTransform), typeof(CanvasRenderer), typeof(LauncherArtwork)).GetComponent<LauncherArtwork>();
                    art.transform.SetParent(card.transform, false); Stretch(art.rectTransform); art.SetGame(game.Id);
                    AddLauncherNumbers(card.transform, game.Id);
                }

                // Badges sit outside the poster mask and may overhang the frame.
                if (game.Id == "118_RINGSORT" || game.Id == "152_MATCHINGNUMBERS") LauncherBannerBadge(banner, true);   // [O]
                else if (game.Id == "158_SHIKAKU") LauncherBannerBadge(banner, false);                               // [D]+[O]
                if (IsFavourite(game.Id))
                {
                    // FavoriteBadge: 56 px white disc + StarCollect #FFBF2F, centre
                    // 21 px from the right edge and 17 px from the top [D].
                    var favourite = new GameObject("Favourite", typeof(RectTransform)).GetComponent<RectTransform>();
                    favourite.SetParent(banner, false); Place(favourite, 0, 0, LauncherBannerW, LauncherBannerH);
                    LauncherImage(favourite, "Badge", ReviewDisc(), Color.white, 317.3f, 16.6f, 56.4f, 56.4f, false);
                    var star = Art.ReferenceIcon("StarCollect");
                    if (star != null) LauncherImage(favourite, "Star", star, LauncherHex("FFBF2F"), 317.3f, 15.2f, 56.6f, 37.5f, true);
                    else Glyph(favourite, "star", LauncherHex("FFBF2F"), 297, -4, 40, 40);
                }
                Color titleColor, underlineColor;
                LauncherBannerInk(game.Id, out titleColor, out underlineColor);
                LauncherBannerTitle(banner, game, titleColor, underlineColor);
                card.gameObject.AddComponent<LauncherCardFocus>().Initialize(navigation, i);
            }
            navigation.Refresh(); Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = _launcherPosition;

            // Scroll handle: 40 px rounded pill #22272B at 43 % (dark #FFF1DC),
            // right edge 15 px from the screen edge, auto-hidden [D]/[O].
            var track = Panel(page, new Color(0, 0, 0, 0)); track.name = "Launcher.Scrollbar"; Place(track, 666, 218, 40, h - 227);
            track.GetComponent<Image>().raycastTarget = false;
            Color handleColor = dark ? LauncherHex("FFF1DC", .427f) : LauncherHex("22272B", .427f);
            var handle = Panel(track, handleColor); Stretch(handle); ReviewPlate(handle, handleColor, 20);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>(); scrollbar.handleRect = handle; scrollbar.targetGraphic = handle.GetComponent<Image>(); scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.transition = Selectable.Transition.None;
            scroll.verticalScrollbar = scrollbar;
            track.gameObject.AddComponent<LauncherScrollbarAutoHide>().Scroll = scroll;
            scroll.onValueChanged.AddListener(v => _launcherPosition = scroll.verticalNormalizedPosition);

            LauncherHeader(page, navigation, dark);
            Debug.Log("VideoReview screen=launcher games=" + games.Length);
            if (_launcherRevealFromWhite) { _launcherRevealFromWhite = false; ReferenceWhiteReveal(.12f); }
        }

        // Header (TopPanel/TitleBar): white bar to y 209, translucent shadow
        // #CB805E @ 71 % to y 218 (dark: #181818 bar, #242829 @ 94.5 %), and
        // the two-line menu icon #CD89AB (dark white) that opens Settings.
        // Lines 66 x 10 at x 38, y 140 and 40 x 10 at x 38, y 164 [D]/[O].
        // Tapping the bar scrolls the list to the top (ScrollToTopTapArea) [D].
        private void LauncherHeader(RectTransform page, LauncherNavigation navigation, bool dark)
        {
            var header = Panel(page, dark ? LauncherHex("181818") : Color.white); header.name = "Reference.Header";
            Place(header, 0, 0, 720, 209);
            var toTop = header.gameObject.AddComponent<Button>(); toTop.transition = Selectable.Transition.None;
            toTop.onClick.AddListener(navigation.ScrollToTop);
            var shadow = Panel(page, dark ? LauncherHex("242829", .945f) : LauncherHex("CB805E", .71f)); shadow.name = "Launcher.HeaderShadow";
            Place(shadow, 0, 209, 720, 9); shadow.GetComponent<Image>().raycastTarget = false;
            var menu = ReviewButton(header, "Launcher.Settings", "", Color.clear, () => { _referenceSettingsReturn = null; ShowSettings(); }, 10, 97, 112, 116);
            Color ink = dark ? Color.white : LauncherHex("CD89AB");
            foreach (var line in new[] { new Vector3(38, 140, 66), new Vector3(38, 164, 41) })
            {
                var stroke = Panel(menu.transform, ink); stroke.GetComponent<Image>().raycastTarget = false;
                Place(stroke, line.x - 10, line.y - 97, line.z, 10); ReviewPlate(stroke, ink, 5);
            }
        }

        // ---- Screen transitions (menu <-> setup <-> game) ---------------------
        // The original fades screens through white [O]: menu -> setup is a cut
        // to white, then the setup fades in (~0.25 s, strong ease-out); a game
        // or setup leaves by fading to white over ~0.12 s, and the menu returns
        // by fading in from white over ~0.12 s. Dark mode uses the dark page
        // colour instead of white [I].
        private Color ReferenceTransitionColor { get { return ReferenceDarkMode ? LauncherHex("202224") : Color.white; } }

        private void ReferenceWhiteReveal(float duration)
        {
            if (MotionInstant || _root == null) return;
            var cover = new GameObject("Transition.Cover", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            cover.transform.SetParent(_root, false); Stretch(cover.rectTransform); cover.raycastTarget = false;
            cover.color = ReferenceTransitionColor;
            StartCoroutine(ReferenceCoverFade(cover, 1, 0, duration, 0));
        }

        // Fades the current screen to white, optionally holds, then runs `then`
        // (input is locked meanwhile; instant under tests/reduced motion).
        private void ReferenceFadeToWhite(float duration, float hold, Action then)
        {
            if (MotionInstant || _root == null) { then(); return; }
            var cover = new GameObject("Transition.Cover", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            cover.transform.SetParent(_root, false); Stretch(cover.rectTransform); cover.raycastTarget = true;
            var tint = ReferenceTransitionColor; tint.a = 0; cover.color = tint;
            Sequence(ReferenceCoverFade(cover, 0, 1, duration, hold), then);
        }

        // Setup Back / Android back: fade to white, then the menu fades in [I:
        // same white pattern as the recorded game exits].
        private void LeaveSetupToLauncher()
        {
            ReferenceFadeToWhite(.12f, 0, () => { _launcherRevealFromWhite = true; ShowLauncher(); });
        }

        // PLAY: fade to white over ~0.13 s, white hold ~0.25 s (the original
        // shows its own logo here; this app keeps a plain white hold), then
        // the game [O]. The game's own entrance is outside this file.
        private void OpenGameFromSetup(PlayableGame game)
        {
            ReferenceFadeToWhite(.13f, .25f, () => OpenGameWithAnalytics(game));
        }

        // Setup entrance: from the menu (or back from a game) the setup fades
        // in from white; favourite/settings rebuilds appear instantly [O].
        private void RevealSetupIfEntering(int direction)
        {
            bool entering = _setupRevealFromWhite || direction < 0;
            _setupRevealFromWhite = false;
            if (entering) ReferenceWhiteReveal(.25f);
        }

        private static IEnumerator ReferenceCoverFade(Image cover, float from, float to, float duration, float hold)
        {
            float time = 0;
            while (time < duration && cover != null)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration), eased = to < from ? 1 - (1 - t) * (1 - t) * (1 - t) : t;
                var c = cover.color; c.a = Mathf.Lerp(from, to, eased); cover.color = c;
                yield return null;
            }
            if (cover == null) yield break;
            var final = cover.color; final.a = to; cover.color = final;
            float wait = 0; while (wait < hold) { wait += Time.unscaledDeltaTime; yield return null; }
            if (to <= 0 && cover != null) Destroy(cover.gameObject);
        }

        // animateOpen: entering from another screen (original popup fade-in);
        // rebuilds after a toggle / language change appear instantly.
        private void ShowVideoSettings(bool animateOpen = false)
        {
            ++_screenSession; _back = CloseReferenceSettings; _referenceSettingsClosing = false;
            var page = ReviewPage(ReviewCream, "VideoReview.Settings");
            // Title: TMP "Settings", upper-case style, 22 units (59 px), #B7643F.
            ReviewHeader(page, Loc.T("SETTINGS"), CloseReferenceSettings, false, 59);
            var heading = page.Find("Reference.Header");
            if (heading != null)
                foreach (var text in heading.GetComponentsInChildren<Text>())
                    if (text.text == Loc.T("SETTINGS")) { text.color = SettingsTitleInk; text.resizeTextForBestFit = true; text.resizeTextMinSize = 30; text.resizeTextMaxSize = 59; }
            BuildReferenceSettingsContents(page);
            if (animateOpen && !MotionInstant) StartCoroutine(ReferenceSettingsTransition(page, true, null));
            Debug.Log("VideoReview screen=settings");
        }

        // Water Sort now lives in PocketArcadeApp.ReferenceWaterSort.cs
        // (recording-matched rebuild, 2026-11-24); this entry point is kept.
        private void ShowVideoWaterSort(ColorSortBoard board, int session, int difficulty, int offset, string track, string prefix, string saveKey,
            Action<ColorSortBoard> replace, Action restart, Action next)
        {
            ShowReferenceWaterSort(board, session, difficulty, offset, track, prefix, saveKey, replace, restart, next);
        }

    }
}
