using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Approved 2026-11-24 (UIReview/howto-complete-proposal/approval-sheet.jpg):
    // "HOW TO PLAY" card from recording 123528 (16.0 s) and the dimmed praise
    // level-complete screen from recordings 113945 / 115226. Measurements are in
    // 720 x 1612 reference units; graphics are independently drawn.
    public sealed partial class PocketArcadeApp
    {
        // Parity pass 2026-11-26 (UIReview/parity-20261126/shared-screens.md):
        // colours are the APK Tutorial popup values (level1 Main/Popups/Tutorial),
        // which match recording 123528 at 16.0 s within compression noise.
        private static readonly Color HowCream = new Color32(255, 242, 225, 255);   // RoundedBackground #FFF2E1
        private static readonly Color HowInk = new Color32(66, 73, 82, 255);        // title #424952
        private static readonly Color HowPurple = new Color32(147, 91, 152, 255);   // button Purple #935B98
        private static readonly Color HowPurpleLip = new Color32(141, 85, 144, 255); // shadow #8D5590
        private static readonly Color HowGrey = new Color32(83, 100, 103, 255);     // button Gray #536467
        private static readonly Color HowGreyLip = new Color32(79, 87, 96, 255);    // shadow #4F5760
        private static readonly Color HowArrowOff = new Color32(110, 136, 142, 255); // JButton foregroundColorWhenDeactivated #6E888E
        private static readonly Color HowDotOn = new Color32(255, 155, 93, 255);    // SlideIndicator #FF9B5D
        private static readonly Color HowDotOff = new Color32(255, 221, 175, 255);  // #FFDDAF
        private static readonly string[] LevelPraise = { "AMAZING!", "WELL DONE!", "CONGRATS!", "AWESOME!", "BRILLIANT!", "GREAT!", "OUTSTANDING!" };
        private int _levelPraiseIndex;

        // Recorded-style help: one page per paragraph of the game's rules.
        private void ShowHowToPlay(string id, string body)
        {
            AnalyticsTutorial(id);
            var existing = _root.Find("HelpOverlay"); if (existing != null) Destroy(existing.gameObject);
            var pages = new List<string>();
            foreach (var part in (body ?? "").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
                if (part.Trim().Length > 0) pages.Add(Loc.T(part.Trim().Replace("\n", " ")));
            if (pages.Count == 0) pages.Add(body ?? "");
            // Prefer the original game's own tutorial pages from the APK.
            string[] original;
            if (id != null && HowToPlayPages.Pages.TryGetValue(id, out original) && original.Length > 0)
            {
                // Page texts are original terms: other languages come from the
                // original string table (English when a page has none).
                pages.Clear();
                foreach (var entry in original) pages.Add(Loc.T(entry));
            }
            if (pages.Count > 4) { pages[3] = string.Join(" ", pages.GetRange(3, pages.Count - 3).ToArray()); pages.RemoveRange(4, pages.Count - 4); }

            // APK Panel #000000D0: the white setup title behind measures #2F2F2F
            // in the recording, i.e. black at 81.6 %.
            var overlay = Panel(_root, new Color(0, 0, 0, 208 / 255f)); overlay.name = "HelpOverlay";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            float height = ReviewHeight, fit = Mathf.Min(1, (height - 40) / 1242f);
            var layer = new GameObject("HowToPlay", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, height); layer.localScale = Vector3.one * (ScreenW / 720f);
            var card = Panel(layer, HowCream); card.name = "HowToPlay.Card";
            // Content sits 1.5 APK units (4 px) below centre: card y 189-1431 recorded.
            Place(card, 6 + 708 * (1 - fit) / 2, (height - 1242 * fit) / 2 + 4, 708, 1242); card.localScale = Vector3.one * fit;
            ReviewPlate(card, HowCream, 60);
            var title = ReviewText(card, Loc.T("HOW TO PLAY"), 0, 30, 708, 70, 54, HowInk); title.alignment = TextAnchor.MiddleCenter;
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 30; title.resizeTextMaxSize = 54;
            var panel = Panel(card, Color.white); Place(panel, 22, 124, 664, 880); ReviewPlate(panel, Color.white, 38);
            var art = Panel(panel, new Color32(91, 61, 96, 255)); art.name = "HowToPlay.Art"; Place(art, 25, 23, 614, 572);
            ReviewPlate(art, new Color32(91, 61, 96, 255), 10); art.gameObject.AddComponent<RectMask2D>();
            HowToPlayArt(art, id);
            var text = ReviewText(panel, "", 30, 615, 604, 250, 37, HowInk); text.alignment = TextAnchor.UpperCenter; text.lineSpacing = .92f;
            // Translations can be longer than the English page: shrink to fit.
            text.supportRichText = true; text.resizeTextForBestFit = true; text.resizeTextMinSize = 24; text.resizeTextMaxSize = 37;
            // SlideIndicator: 13-unit dots, 4.56 spacing -> 34 px at a 46 px
            // pitch, centre y 1245 (card 1040) in the recording.
            var dots = new Image[pages.Count];
            float dotsLeft = 354 - (pages.Count * 46 - 12) / 2f;
            for (int i = 0; i < pages.Count; i++)
            {
                var dot = Panel(card, HowDotOff); dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
                Place(dot, dotsLeft + i * 46, 1040, 34, 34); dots[i] = dot.GetComponent<Image>();
            }
            int page = 0;
            Button previous = null, next = null;
            Image previousLip = null, nextLip = null, previousIcon = null, nextIcon = null;
            Action show = null;
            var previousBack = _back;
            Action close = () => { CloseOverlay(overlay); _back = previousBack; };
            _back = close;
            // Recorded boxes: previous x 74-167 / next x 552-647 at y 1306-1401,
            // OK x 204-517 at y 1294-1412; each has a ~6 px darker bottom lip.
            previous = HowLipButton(card, "Help.Previous", "", HowGrey, HowGreyLip, () => { if (page > 0) { page--; show(); } }, 68, 1117, 95, 95, out previousLip);
            previousIcon = HowArrow(previous.transform, false, 95);
            Image okLip;
            var ok = HowLipButton(card, "Help.Close", Loc.T("OK"), HowPurple, HowPurpleLip, close, 198, 1105, 314, 118, out okLip);
            var okText = ok.GetComponentInChildren<Text>(); okText.color = Color.white; okText.fontSize = 44;
            if (Art.ReferenceMenuFont != null) okText.font = Art.ReferenceMenuFont;
            next = HowLipButton(card, "Help.Next", "", HowPurple, HowPurpleLip, () => { if (page < pages.Count - 1) { page++; show(); } }, 546, 1117, 95, 95, out nextLip);
            nextIcon = HowArrow(next.transform, true, 95);
            show = () =>
            {
                text.text = pages[page];
                for (int i = 0; i < dots.Length; i++) dots[i].color = i == page ? HowDotOn : HowDotOff;
                bool canBack = page > 0, canForward = page < pages.Count - 1;
                previous.image.color = canBack ? HowPurple : HowGrey; previousLip.color = canBack ? HowPurpleLip : HowGreyLip;
                next.image.color = canForward ? HowPurple : HowGrey; nextLip.color = canForward ? HowPurpleLip : HowGreyLip;
                // Deactivated JButtons tint their icon #6E888E (recorded on page 1).
                if (previousIcon != null) previousIcon.color = canBack ? Color.white : HowArrowOff;
                if (nextIcon != null) nextIcon.color = canForward ? Color.white : HowArrowOff;
                if (!MotionInstant) { UiMotion.Fade(text, .18f); UiMotion.Pulse(dots[page]); }
            };
            show();
            if (!MotionInstant) { UiMotion.Fade(overlay, .18f); UiMotion.Pop(card, .02f, .26f); }
        }

        // Original popup button: flat fill over a darker full-size shadow that
        // shows as a lip along the bottom edge.
        private Button HowLipButton(RectTransform parent, string name, string label, Color fill, Color lip, Action action, float x, float y, float w, float h, out Image lipImage)
        {
            var under = Panel(parent, lip); under.name = name + ".Lip"; Place(under, x, y, w, h); ReviewPlate(under, lip, 16);
            lipImage = under.GetComponent<Image>(); lipImage.raycastTarget = false;
            var button = ReviewButton(parent, name, label, fill, action, x, y, w, h - 6);
            ReviewPlate(button.GetComponent<RectTransform>(), fill, 16);
            return button;
        }

        // Original NextStep icon (->|), mirrored for the previous button.
        private Image HowArrow(Transform button, bool forward, float size)
        {
            var sprite = Art.ReferenceIcon("NextStep");
            if (sprite != null)
            {
                var icon = new GameObject("Icon.NextStep", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(button, false); icon.sprite = sprite; icon.preserveAspect = true; icon.raycastTarget = false;
                PlaceCentered(icon.rectTransform, size * .2f, size * .2f - 3, size * .6f, size * .6f);
                if (!forward) icon.rectTransform.localScale = new Vector3(-1, 1, 1);
                return icon;
            }
            // Fallback drawing: arrow with an end bar, |<-  and  ->|
            var arrow = Glyph(button, forward ? "arrow1" : "arrow0", Color.white, 22, 19, 52, 52); arrow.Weight = 6.5f; arrow.raycastTarget = false;
            var bar = Panel(button, Color.white); bar.GetComponent<Image>().raycastTarget = false;
            Place(bar, forward ? 70 : 20, 23, 6.5f, 44);
            return null;
        }

        // Demo picture for the card, drawn with the game's own pieces where
        // they exist; other games show their menu poster.
        private void HowToPlayArt(RectTransform art, string id)
        {
            if (id == "118_RINGSORT")
            {
                art.GetComponent<Image>().color = new Color32(36, 20, 62, 255);
                int[][] stacks = { new[] { 0, 0, 3 }, new[] { 3, 1 }, new[] { 1 } };
                float nut = 104, pitch = nut * NutsHexGraphic.PitchRatio, boltH = NutsBoltGraphic.Height(nut, 3);
                for (int b = 0; b < 3; b++)
                {
                    var holder = new GameObject("HowToPlay.Bolt", typeof(RectTransform)).GetComponent<RectTransform>();
                    holder.SetParent(art, false); Place(holder, 50 + b * 180, 330 - boltH / 2 + 60, 150, boltH);
                    var bolt = new GameObject("Bolt", typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsBoltGraphic)).GetComponent<NutsBoltGraphic>();
                    bolt.transform.SetParent(holder, false); Stretch(bolt.rectTransform); bolt.NutWidth = nut; bolt.Stack = 3; bolt.raycastTarget = false;
                    float baseTop = boltH - NutsBoltGraphic.BaseTop(nut), lift = nut * .49f * Mathf.Sin(NutsHexGraphic.Elevation * Mathf.Deg2Rad);
                    for (int k = 0; k < stacks[b].Length; k++)
                    {
                        bool lifted = b == 1 && k == stacks[b].Length - 1;
                        var hex = new GameObject("Nut", typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsHexGraphic)).GetComponent<NutsHexGraphic>();
                        hex.transform.SetParent(holder, false); hex.raycastTarget = false;
                        float top = baseTop - k * pitch + lift - nut * NutsHexGraphic.HeightRatio - (lifted ? pitch * 2.6f : 0);
                        Place(hex.rectTransform, (150 - nut) / 2, top, nut, nut * NutsHexGraphic.HeightRatio);
                        hex.color = ReferenceNutColors[stacks[b][k]]; hex.Symbol = ReferenceNutSymbols[stacks[b][k]];
                    }
                }
                return;
            }
            if (id == "141_ARROWS")
            {
                art.GetComponent<Image>().color = PointerPage;
                float cell = 54;
                var dots = new GameObject("HowToPlay.Dots", typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerDotsGraphic)).GetComponent<PointerDotsGraphic>();
                dots.transform.SetParent(art, false); TopLeft(dots.rectTransform, 614, 572);
                dots.Columns = 11; dots.Rows = 10; dots.Cell = cell; dots.Origin = new Vector2(10, -16); dots.color = new Color32(160, 182, 182, 255); dots.raycastTarget = false;
                int[][] paths = { new[] { 2, 7, 2, 6, 2, 5, 2, 4, 2, 3, 3, 3, 4, 3, 5, 3, 6, 3 }, new[] { 6, 5, 7, 5, 8, 5, 9, 5 }, new[] { 6, 1, 6, 2, 7, 2, 8, 2, 9, 2 } };
                for (int p = 0; p < paths.Length; p++)
                {
                    var line = new GameObject("HowToPlay.Pointer", typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerPathGraphic)).GetComponent<PointerPathGraphic>();
                    line.transform.SetParent(art, false); TopLeft(line.rectTransform, 614, 572); line.raycastTarget = false; line.Cell = cell; line.color = Color.white;
                    var points = new List<Vector2>();
                    for (int i = 0; i < paths[p].Length; i += 2) points.Add(new Vector2(10 + (paths[p][i] + .5f) * cell, -16 - (paths[p][i + 1] + .5f) * cell));
                    Vector2 last = points[points.Count - 1], dir = (last - points[points.Count - 2]).normalized;
                    points.Add(last + dir * 1200);
                    line.SetPath(points, points.Count - 1);
                    if (p == 0) { line.Style = PointerPathGraphic.Look.Rainbow; line.Offset = cell * .6f; }
                }
                return;
            }
            var poster = Art.ReferencePoster(id);
            if (poster != null)
            {
                var image = new GameObject("HowToPlay.Poster", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(art, false); image.texture = poster; image.raycastTarget = false;
                float w = 614, h = w * poster.height / Mathf.Max(1f, poster.width);
                Place(image.rectTransform, 0, (572 - h) / 2, w, h);
            }
        }

        // Recorded level-complete (shared-screens.md (c), APK NextLevelTransition;
        // parity pass 2026-11-26). Escape f305-f400 timeline from the first
        // letter: the light streak and star burst start with the cover, letters
        // appear left to right in ~0.33 s, the purple cover (#594064 at alpha C5,
        // the board stays visible through it) reaches full strength at ~0.8 s,
        // the next level swaps in UNDER the cover ~0.63 s after the word is
        // complete (with the NewLevelEffect sparkle on the new "Level N"), the
        // word holds ~1.7 s, fades over 0.3 s, then the cover fades over 0.6 s.
        // Every 10th / 100th / 1000th level uses the APK's variant colours.
        private void ShowLevelPraise(Action advance, string word = null, Color? color = null, int level = 0)
        {
            // Analytics: praise is shown only for a completed level.
            AnalyticsSharedLevelEnd(GameOutcome.Win);
            advance = AnalyticsContinueAfter(advance);
            if (MotionInstant) { advance(); return; }
            // Callers that do not pass the level: read the shell "Level N" label.
            if (level <= 0) level = PraiseCurrentLevel();
            // Praise words are original terms ("Amazing!" ...): shown upper-case
            // in the current language.
            word = Loc.T(word ?? LevelPraise[_levelPraiseIndex++ % LevelPraise.Length]);
            int variant = level <= 0 ? 0 : level % 1000 == 0 ? 3 : level % 100 == 0 ? 2 : level % 10 == 0 ? 1 : 0;
            // EveryLevel title #FFB600 renders #FCCA43 in every recording; the
            // recorded gold is kept for the common variant.
            Color[] titles = { new Color32(252, 202, 67, 255), new Color32(233, 43, 198, 255), new Color32(43, 233, 143, 255), new Color32(155, 233, 43, 255) };
            Color[] glows = { new Color32(55, 39, 94, 217), new Color32(75, 31, 84, 217), new Color32(28, 60, 54, 217), new Color32(75, 45, 61, 255) };
            Color[] covers = { new Color32(89, 64, 100, 197), new Color32(89, 64, 100, 197), new Color32(64, 97, 100, 197), new Color32(100, 64, 70, 197) };
            StartCoroutine(LevelPraiseSequence(advance, word, color ?? titles[variant], glows[variant], covers[variant]));
        }

        private int PraiseCurrentLevel()
        {
            var label = PraiseFind(_root, "Shell.Level");
            if (label == null) return 0;
            var text = label.GetComponent<Text>(); if (text == null) return 0;
            int value = 0; bool any = false;
            foreach (char c in text.text) { if (c >= '0' && c <= '9') { value = value * 10 + (c - '0'); any = true; } else if (any) break; }
            return any ? value : 0;
        }

        private static Transform PraiseFind(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (!child.gameObject.activeInHierarchy) continue;
                if (child.name == name) return child;
                var found = PraiseFind(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private RectTransform BuildPraiseLayer(string word, Color title, Color glow, Color cover, out Text front, out Text back, out CanvasGroup group, out CanvasGroup wordGroup)
        {
            var overlay = Panel(_root, cover); overlay.name = "LevelPraise";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            group = UiMotion.Ensure<CanvasGroup>(overlay.gameObject);
            var layer = new GameObject("LevelPraise.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            var words = new GameObject("LevelPraise.Word", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            words.SetParent(layer, false); Place(words, 0, 0, 720, ReviewHeight);
            wordGroup = words.GetComponent<CanvasGroup>();
            // Word centred on the page (NEXT LEVEL x 82-642, y 771-841 at H 1612).
            float y = ReviewHeight * .5f - 60;
            NutsFxImage(words, Art.Glow, glow, 360, y + 60, 760, 300);
            back = ReviewText(words, word, 3, y + 4, 720, 120, 96, new Color32(68, 39, 27, 255)); back.alignment = TextAnchor.MiddleCenter; back.supportRichText = true;
            front = ReviewText(words, word, 0, y, 720, 120, 96, title); front.alignment = TextAnchor.MiddleCenter; front.supportRichText = true;
            foreach (var label in new[] { back, front }) { label.resizeTextForBestFit = true; label.resizeTextMinSize = 48; label.resizeTextMaxSize = 96; }
            return layer;
        }

        private static string RevealText(string word, int visible)
        {
            visible = Mathf.Clamp(visible, 0, word.Length);
            return visible >= word.Length ? word : word.Substring(0, visible) + "<color=#00000000>" + word.Substring(visible) + "</color>";
        }

        // Small four-point sparkles in an ellipse around the word and board.
        private void PraiseTwinkles(RectTransform layer, Color title, int count, float delayFrom, float delaySpread)
        {
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000) + count));
            float y = ReviewHeight * .5f;
            for (int i = 0; i < count; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2;
                var twinkle = NutsFxStar(layer, i % 3 == 0 ? Color.white : i % 3 == 1 ? (Color)new Color32(255, 110, 230, 255) : title,
                    360 + Mathf.Cos(a) * (240 + (float)random.NextDouble() * 90), y - Mathf.Sin(a) * (300 + (float)random.NextDouble() * 160), 8 + (float)random.NextDouble() * 6);
                var fx = twinkle.gameObject.AddComponent<NutsFxParticle>(); fx.Life = .5f + (float)random.NextDouble() * .6f;
                fx.Delay = delayFrom + (float)random.NextDouble() * delaySpread; fx.Grow = 1;
            }
        }

        // NewLevelEffect on the new "Level N" label (Escape f350, Fill f240):
        // two white dots on either side cross the label, then an expanding
        // ring of small dots fades out; about 1 s, under the praise cover.
        private void ShellNewLevelEffect()
        {
            var labelTransform = PraiseFind(_root, "Shell.Level");
            var label = labelTransform != null ? labelTransform.GetComponent<Text>() : null;
            var page = labelTransform != null ? labelTransform.parent as RectTransform : null;
            if (label == null || page == null) return;
            var rect = label.rectTransform;
            float w = rect.rect.width, h = rect.rect.height;
            float cx = rect.anchoredPosition.x + w * (.5f - rect.pivot.x), cy = -rect.anchoredPosition.y + h * (rect.pivot.y - .5f);
            float half = Mathf.Min(w, label.preferredWidth) / 2 + 6;
            for (int side = -1; side <= 1; side += 2)
            {
                var dot = NutsFxImage(page, ReviewDisc(), Color.white, cx + side * half, cy, 46, 46);
                var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(-side * half / .32f, 0); fx.Life = .32f; fx.FadeIn = .05f; fx.FadeOut = .12f; fx.Grow = -.6f;
            }
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2 / 14;
                var dot = NutsFxImage(page, ReviewDisc(), Color.white, cx, cy, 9, 9);
                var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(Mathf.Cos(a) * 230, Mathf.Sin(a) * 75); fx.Life = .62f; fx.Delay = .28f; fx.FadeOut = .4f;
            }
        }

        private IEnumerator LevelPraiseSequence(Action advance, string word, Color title, Color glow, Color cover)
        {
            int session = _screenSession;
            Text front, back; CanvasGroup group, wordGroup;
            var layer = BuildPraiseLayer(word, title, glow, cover, out front, out back, out group, out wordGroup);
            front.text = back.text = RevealText(word, 0);
            group.alpha = 0;
            _back = () => { };
            Play(Sfx.Win);
            float y = ReviewHeight * .5f;
            // Thin magenta light streak across the word line (~0.17 s).
            var streak = NutsFxImage(layer, Art.Glow, new Color32(224, 64, 160, 255), 360, y, 720, 26);
            var streakFx = streak.gameObject.AddComponent<NutsFxParticle>(); streakFx.Life = .2f; streakFx.FadeOut = .12f; streakFx.StartAlpha = .8f;
            // ~20 five-point stars burst from radius ~90 to ~260 in 0.3 s, then
            // drift and fade by ~0.55 s.
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            Color[] starColors = { new Color32(255, 200, 58, 255), new Color32(255, 154, 74, 255), new Color32(255, 111, 168, 255), new Color32(210, 60, 240, 255) };
            // [O] Water Sort CONGRATS: ~30-40 stars fly ~330 px over ~0.6 s, then small
            // ring outlines pop at +0.67..0.83 s before the twinkles.
            const int starCount = 36;
            for (int i = 0; i < starCount; i++)
            {
                float a = i * Mathf.PI * 2 / starCount + (float)random.NextDouble() * .2f;
                var star = NutsFxStar(layer, starColors[i % starColors.Length], 360 + Mathf.Cos(a) * 90, y - Mathf.Sin(a) * 90, 20 + (float)random.NextDouble() * 12);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (520 + (float)random.NextDouble() * 80); fx.Life = .6f; fx.FadeOut = .3f; fx.Spin = 220;
            }
            var ringSprite = Art.ReferenceIcon("Ring");
            if (ringSprite != null)
                for (int i = 0; i < 10; i++)
                {
                    float a = (float)random.NextDouble() * Mathf.PI * 2, r = 150 + (float)random.NextDouble() * 170;
                    var ring = NutsFxImage(layer, ringSprite, starColors[i % starColors.Length], 360 + Mathf.Cos(a) * r, y - Mathf.Sin(a) * r, 20, 20);
                    var ringFx = ring.gameObject.AddComponent<NutsFxParticle>();
                    ringFx.Delay = .67f + (float)random.NextDouble() * .16f; ringFx.Life = .32f; ringFx.FadeIn = .05f; ringFx.FadeOut = .2f; ringFx.Grow = .8f;
                }
            PraiseTwinkles(layer, title, 22, .3f, .7f);
            float time = 0;
            const float reveal = .33f, coverIn = .8f, swapAt = reveal + .63f;
            while (time < swapAt)
            {
                if (session != _screenSession || layer == null) yield break;
                time += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(time / coverIn);
                front.text = back.text = RevealText(word, Mathf.CeilToInt(word.Length * Mathf.Clamp01(time / reveal)));
                // Letters land slightly darker; the gold brightens for ~0.4 s.
                front.color = Color.Lerp(title * .82f, title, Mathf.Clamp01((time - reveal) / .4f)); front.color = new Color(front.color.r, front.color.g, front.color.b, 1);
                yield return null;
            }
            // Next level swaps in under the full-strength cover (single-frame cut).
            var overlay = group.transform as RectTransform;
            advance();
            if (overlay != null && overlay.gameObject.activeInHierarchy)
            {
                // The screen updated in place: keep the existing praise cover on top.
                overlay.SetAsLastSibling();
            }
            else
            {
                layer = BuildPraiseLayer(word, title, glow, cover, out front, out back, out group, out wordGroup);
                PraiseTwinkles(layer, title, 12, 0, .4f);
            }
            front.text = back.text = word; front.color = title;
            group.alpha = 1;
            session = _screenSession;
            ShellNewLevelEffect();
            var previousBack = _back; _back = () => { };
            // Word holds ~1.7 s after completion, i.e. ~1.07 s after the swap.
            time = 0;
            while (time < 1.07f) { if (session != _screenSession || layer == null) yield break; time += Time.unscaledDeltaTime; yield return null; }
            time = 0;
            while (time < .3f && wordGroup != null) { time += Time.unscaledDeltaTime; wordGroup.alpha = 1 - Mathf.Clamp01(time / .3f); yield return null; }
            time = 0;
            while (time < .6f && group != null) { time += Time.unscaledDeltaTime; group.alpha = 1 - Mathf.Clamp01(time / .6f); yield return null; }
            if (group != null) Destroy(group.gameObject);
            _back = previousBack;
        }
    }
}
