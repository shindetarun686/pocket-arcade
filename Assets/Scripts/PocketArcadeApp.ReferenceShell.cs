using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shared in-game shell pieces of the original app, measured from the APK
    // UI data (UIReview/apk-ui-analysis-20261124) and the recordings
    // (UIReview/specs-20261124/shared-screens.md). All coordinates are 720 x
    // 1612 reference units on a ReviewPage. Icons come from Resources/ReferenceUI.
    public sealed partial class PocketArcadeApp
    {
        public static readonly Color ShellYellow = Grape.PrimaryMid;
        public static readonly Color ShellPink = Grape.C(0xB83D74);
        public static readonly Color ShellBlue = Grape.InfoMid;
        public static readonly Color ShellInactive = Grape.C(0x4A4260);
        public static readonly Color ShellInactiveIcon = Grape.C(0x8C83A3);
        public static readonly Color ShellGreen = Grape.PrimaryMid;
        public static readonly Color ShellPurpleButton = Grape.InfoMid;
        public static readonly Color ShellCoral = Grape.DangerMid;

        public enum ShellBadge { None, Count, Free, Video }

        // One original power button: circle, ring, white icon, optional label
        // and badge. Keep the returned view to change state later.
        public sealed class ShellPowerButton
        {
            public Button Button;
            public Image Circle, Icon, Frame;
            public Text Label, BadgeText;
            public RectTransform Badge;
            public Color Fill, CaptionInk;
            public void SetActive(bool active)
            {
                Button.interactable = active;
                Circle.color = active ? Fill : ShellInactive;
                if (Icon != null) Icon.color = active ? Color.white : ShellInactiveIcon;
                if (Label != null) Label.color = active ? CaptionInk : (_grapeDarkPage ? ShellInactiveIcon : (Color)new Color32(73, 51, 54, 255));
                // APK PowerButton/Inactive is a flat #2E333A disc drawn over the
                // ring (recorded 2048 / Escape Undo before the first move).
                if (Frame != null) Frame.enabled = active;
            }
        }

        private ShellPowerButton ShellPower(Transform parent, string name, string icon, string label, float cx, float cy, float size, Color fill,
            Action action, ShellBadge badge = ShellBadge.None, int count = 0)
        {
            var view = new ShellPowerButton { Fill = fill, CaptionInk = _grapeDarkPage ? Color.white : fill };
            view.Button = ReviewButton(parent, name, "", fill, action, cx - size / 2, cy - size / 2, size, size);
            view.Circle = view.Button.image; view.Circle.sprite = Grape.Octagon; view.Circle.type = Image.Type.Simple;
            var states = view.Button.colors; states.disabledColor = Color.white; states.normalColor = states.selectedColor = Color.white;
            states.pressedColor = new Color(.88f, .88f, .88f, 1); view.Button.colors = states;
            var ring = Art.ReferenceIcon("PowerButtonFrame");
            if (ring != null)
            {
                var frame = new GameObject("PowerButtonFrame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                frame.transform.SetParent(view.Button.transform, false); frame.sprite = ring; frame.raycastTarget = false; Stretch(frame.rectTransform);
                frame.color = Grape.C(0xFFD66B);
                view.Frame = frame;
            }
            GrapeOctagonGloss(view.Button); GrapeDrop(view.Button, Mathf.Max(4, size * .07f));
            var sprite = Art.ReferenceIcon(icon);
            if (sprite != null)
            {
                view.Icon = new GameObject("Icon." + icon, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                view.Icon.transform.SetParent(view.Button.transform, false); view.Icon.sprite = sprite; view.Icon.preserveAspect = true;
                view.Icon.raycastTarget = false; Place(view.Icon.rectTransform, size * .2f, size * .2f, size * .6f, size * .6f);
            }
            if (label != null)
            {
                // Label centre ~0.71 x size below the circle centre (2048 "Undo").
                view.Label = ReviewText(view.Button.transform, Loc.T(label), -30, size * 1.21f - 17, size + 60, 34, Mathf.RoundToInt(size * .22f), view.CaptionInk);
                view.Label.alignment = TextAnchor.MiddleCenter; view.Label.raycastTarget = false;
                view.Label.resizeTextForBestFit = true; view.Label.resizeTextMinSize = 12; view.Label.resizeTextMaxSize = Mathf.RoundToInt(size * .22f);
            }
            if (badge == ShellBadge.Count)
            {
                float d = size >= 120 ? 44 : 40;
                view.Badge = Panel(view.Button.transform, Color.white); view.Badge.name = name + ".Badge";
                view.Badge.GetComponent<Image>().sprite = ReviewDisc(); view.Badge.GetComponent<Image>().raycastTarget = false;
                Place(view.Badge, size * .83f - d / 2, -size * .05f, d, d);
                // APK Value/Stroke #0000003C: a dark translucent ring (reads grey on
                // the light Cross Sums page, darker on blue/charcoal pages).
                var ringBadge = Panel(view.Badge, new Color(0, 0, 0, 60 / 255f)); ringBadge.GetComponent<Image>().sprite = ReviewDisc();
                ringBadge.GetComponent<Image>().raycastTarget = false; Stretch(ringBadge); ringBadge.SetAsFirstSibling();
                ringBadge.offsetMin = new Vector2(-2, -2); ringBadge.offsetMax = new Vector2(2, 2);
                view.BadgeText = ReviewText(view.Badge, count.ToString(), 0, -1, d, d, Mathf.RoundToInt(d * .62f), new Color32(58, 63, 74, 255));
                view.BadgeText.alignment = TextAnchor.MiddleCenter;
                // APK count badges use Figtree ExtraBold (fonts.md section 6).
                if (Art.BadgeNumberFont != null) { view.BadgeText.font = Art.BadgeNumberFont; view.BadgeText.fontStyle = FontStyle.Normal; }
            }
            else if (badge == ShellBadge.Free)
            {
                view.Badge = Panel(view.Button.transform, new Color32(39, 161, 66, 255)); view.Badge.name = name + ".Free";
                ReviewPlate(view.Badge, new Color32(39, 161, 66, 255), 13); view.Badge.GetComponent<Image>().raycastTarget = false;
                Place(view.Badge, size / 2 - 41, size - 18, 82, 26);
                view.BadgeText = ReviewText(view.Badge, Loc.T("Free"), 0, -2, 82, 30, 22, Color.white); view.BadgeText.alignment = TextAnchor.MiddleCenter;
                view.BadgeText.resizeTextForBestFit = true; view.BadgeText.resizeTextMinSize = 12; view.BadgeText.resizeTextMaxSize = 22;
            }
            else if (badge == ShellBadge.Video)
            {
                float d = Mathf.Clamp(size * .4f, 34, 44);
                // APK AddWithVideo: #0000003C stroke (108.9) around a #31B743 disc
                // (94); the recorded crops show the same dark outline.
                view.Badge = Panel(view.Button.transform, new Color(0, 0, 0, 60 / 255f)); view.Badge.name = name + ".Video";
                view.Badge.GetComponent<Image>().sprite = ReviewDisc(); view.Badge.GetComponent<Image>().raycastTarget = false;
                Place(view.Badge, size * .86f - d / 2, size * .86f - d / 2, d, d);
                var green = Panel(view.Badge, new Color32(49, 183, 67, 255)); green.GetComponent<Image>().sprite = ReviewDisc(); green.GetComponent<Image>().raycastTarget = false;
                Place(green, d * .068f, d * .068f, d * .864f, d * .864f);
                var clap = Art.ReferenceIcon("WatchAdIcon");
                if (clap != null)
                {
                    var img = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    img.transform.SetParent(green, false); img.sprite = clap; img.preserveAspect = true; img.raycastTarget = false;
                    float g = d * .864f;
                    Place(img.rectTransform, g * .2f, g * .2f, g * .6f, g * .6f);
                }
                MarkRewardedButton(view.Button.gameObject);
            }
            return view;
        }

        // Header type A: difficulty pill + "Level N" (Stage N, Puzzle N...).
        private Text ShellLevelHeader(RectTransform page, string tier, string level, bool lightPage, Color? pillColor = null, bool framed = true)
        {
            if (framed && !string.IsNullOrEmpty(level))
            {
                Color frameFill = pillColor ?? Grape.DayPrimary;
                var levelPlate = Panel(page, frameFill); levelPlate.name = "Shell.LevelPlate"; Place(levelPlate, 206, 120, 308, 86); ReviewPlate(levelPlate, frameFill, 24);
                levelPlate.GetComponent<Image>().raycastTarget = false; GrapeGem(levelPlate, 24, 8);
            }
            var box = Panel(page, Grape.Reward); box.name = "Shell.Pill"; Place(box, 270, 107, 179, 29); ReviewPlate(box, Grape.Reward, 13);
            box.GetComponent<Image>().raycastTarget = false; GrapeGem(box, 13, 3);
            var tierText = ReviewText(box, Loc.T((tier ?? "").ToUpperInvariant()), 0, -2, 179, 31, 17, Grape.C(0x4A2C00)); tierText.alignment = TextAnchor.MiddleCenter;
            tierText.resizeTextForBestFit = true; tierText.resizeTextMinSize = 10; tierText.resizeTextMaxSize = 17;
            var levelText = ReviewText(page, Loc.T(level), 160, 150, 400, 48, 40, Color.white);
            levelText.name = "Shell.Level"; levelText.alignment = TextAnchor.MiddleCenter;
            return levelText;
        }

        // Header type B: two dark pills ("MEDIUM MODE" / "CURRENT STREAK" and
        // "ALL TIME" with a crown). Returns {left value, right value}.
        private Text[] ShellModeHeader(RectTransform page, string leftLabel, string leftValue, string rightLabel, string rightValue, Color pillFill, Color? rightValueColor = null)
        {
            // Measured on 2048 f70 (720 x 1612): "MEDIUM MODE" x 178-326, cap y
            // 137-151 (centre 144); value "0" cap y 164-189 (centre 177); the
            // crown peak rises to y 92 and its two wings show as bars at y 110-117
            // on either side (x 392-437 / 500-542).
            var texts = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                var box = Panel(page, pillFill); box.name = i == 0 ? "Shell.ModePill" : "Shell.BestPill";
                Place(box, i == 0 ? 160 : 376, 123, 184, 81); ReviewPlate(box, pillFill, 12); box.GetComponent<Image>().raycastTarget = false;
                GrapeGem(box, 18, 7);
                if (i == 1 && Art.ReferenceIcon("BackgroundCrown") != null)
                {
                    // Full crown sprite (peak + wings); its lower body hides behind the pill.
                    var crown = new GameObject("Crown", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    crown.transform.SetParent(box, false); crown.sprite = Art.ReferenceIcon("BackgroundCrown"); crown.preserveAspect = true;
                    crown.color = pillFill; crown.raycastTarget = false; Place(crown.rectTransform, 22, -32, 140, 93);
                }
                Color valueInk = i == 1 ? (rightValueColor ?? (Color)new Color32(54, 199, 181, 255)) : Color.white;
                // 2048 / Hangman: the ALL TIME label is tinted like its value.
                var label = ReviewText(box, Loc.T(i == 0 ? leftLabel : rightLabel), 4, 8, 176, 24, 21, valueInk); label.alignment = TextAnchor.MiddleCenter;
                // One-line box: best fit shrinks long labels ("CURRENT STREAK") instead of wrapping onto the digits.
                // Best fit still wraps with this font, so size it from the measured width.
                label.resizeTextForBestFit = false; label.horizontalOverflow = HorizontalWrapMode.Overflow; label.fontSize = 21;
                float labelWidth = label.preferredWidth;
                if (labelWidth > 168) label.fontSize = Mathf.Max(12, Mathf.FloorToInt(21 * 168 / labelWidth));
                ShellHeavy(label);
                texts[i] = ReviewText(box, i == 0 ? leftValue : rightValue, 0, 30, 184, 48, 35, valueInk);
                texts[i].alignment = TextAnchor.MiddleCenter;
                ShellHeavy(texts[i]);
            }
            return texts;
        }

        // The original Cocogoose labels render heavier than our single font
        // weight: a 0.8 px same-colour outline thickens the strokes.
        private static void ShellHeavy(Text text)
        {
            if (text == null) return;
            var outline = UiMotion.Ensure<Outline>(text.gameObject);
            outline.effectColor = text.color; outline.effectDistance = new Vector2(.8f, -.8f); outline.useGraphicAlpha = true;
        }

        // Header type C: YOU vs BOT score bar. Returns {you, bot} score texts.
        // Measured on Tic Tac Toe f375 (720 x 1612): bar x 161-558, y 124-202,
        // centre tab x 284-436 rising to y 113; APK GameScoreBot fill #46303A at
        // alpha C8 (blends to the measured #604851 over the coral page). "YOU"
        // #FF5F57 / "BOT" #00C2F0 centred at x 252 / 468, cap y 135-153; scores
        // cap y 164-191; "VS" white at x 338-385; tier word in the tab, y 125-137.
        private Text[] ShellVersusBar(RectTransform page, string tier, int you, int bot, string leftName = "YOU", string rightName = "BOT")
        {
            Color fill = Grape.C(0x3A2433, 235);
            Color youInk = new Color32(255, 95, 87, 255), botInk = new Color32(0, 194, 240, 255);
            // An older wrapper drew its own tab before calling this; keep one tab.
            var oldTab = page.Find("Versus.BarTab"); if (oldTab != null) { oldTab.gameObject.SetActive(false); Destroy(oldTab.gameObject); }
            // The tab shows only above the bar (clipped), so the translucent fill
            // is not doubled where the two overlap.
            var clip = new GameObject("Shell.VersusTab", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            clip.SetParent(page, false); Place(clip, 284, 113, 152, 11);
            var tabPlate = Panel(clip, fill); Place(tabPlate, 0, 0, 152, 34); ReviewPlate(tabPlate, fill, 10); tabPlate.GetComponent<Image>().raycastTarget = false;
            // Named apart from the old "Shell.VersusBar" so the earlier +/-18 px
            // label correction in ReferenceVersus no longer applies on top.
            var bar = Panel(page, fill); bar.name = "Shell.VersusScore"; Place(bar, 161, 124, 397, 79);
            ReviewPlate(bar, fill, 16); bar.GetComponent<Image>().raycastTarget = false;
            GrapeGem(bar, 20, 8);
            var tab = ReviewText(bar, Loc.T((tier ?? "").ToUpperInvariant()), 123, -6, 152, 26, 16, new Color32(205, 189, 240, 255)); tab.alignment = TextAnchor.MiddleCenter;
            tab.resizeTextForBestFit = true; tab.resizeTextMinSize = 10; tab.resizeTextMaxSize = 16;
            var left = ReviewText(bar, Loc.T(leftName), 21, 4, 140, 30, 22, youInk); left.alignment = TextAnchor.MiddleCenter;
            var vs = ReviewText(bar, "VS", 149, 26, 100, 44, 32, Color.white); vs.alignment = TextAnchor.MiddleCenter;
            var right = ReviewText(bar, Loc.T(rightName), 237, 4, 140, 30, 22, botInk); right.alignment = TextAnchor.MiddleCenter;
            foreach (var side in new[] { left, right }) { side.resizeTextForBestFit = true; side.resizeTextMinSize = 12; side.resizeTextMaxSize = 22; }
            var scores = new Text[2];
            scores[0] = ReviewText(bar, you.ToString(), 21, 30, 140, 48, 36, youInk); scores[0].alignment = TextAnchor.MiddleCenter;
            scores[1] = ReviewText(bar, bot.ToString(), 237, 30, 140, 48, 36, botInk); scores[1].alignment = TextAnchor.MiddleCenter;
            foreach (var label in new[] { tab, left, vs, right, scores[0], scores[1] }) ShellHeavy(label);
            return scores;
        }

        public static readonly Color ShellTurnPlayer = new Color32(252, 158, 120, 255);
        public static readonly Color ShellTurnBot = new Color32(89, 167, 216, 255);

        // "Your turn" arc (Tic Tac Toe f375, APK TurnRed): circle centre
        // (360, H-20), outer radius 282 with a 13 px white ring, fill #E2805F,
        // "Your turn" white, cap y 1492-1556. It grows from the circle centre in
        // ~0.18 s (widths 44 -> 564), holds ~0.62 s, then fades over 0.35 s.
        private void ShellYourTurn(RectTransform page)
        {
            var arc = new GameObject("Shell.YourTurn", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            arc.SetParent(page, false); PlaceCentered(arc, 360 - 282, ReviewHeight - 20 - 282, 564, 564);
            var ring = Panel(arc, Color.white); ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false; Stretch(ring);
            var disc = Panel(arc, new Color32(226, 128, 95, 255)); disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
            Place(disc, 13, 13, 538, 538);
            var text = ReviewText(arc, Loc.T("Your turn"), 0, 157, 564, 120, 80, Color.white); text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 36; text.resizeTextMaxSize = 80;
            if (MotionInstant) { Destroy(arc.gameObject, .1f); return; }
            StartCoroutine(ShellArcGrow(arc, .18f));
            StartCoroutine(ShellFadeAway(arc.GetComponent<CanvasGroup>(), .18f + .62f, .35f));
        }

        private IEnumerator ShellArcGrow(RectTransform arc, float duration)
        {
            int session = _screenSession; float time = 0;
            var group = arc.GetComponent<CanvasGroup>();
            while (arc != null && session == _screenSession && time < duration)
            {
                // A wrapper that renames the arc takes over its animation.
                if (arc.name != "Shell.YourTurn") yield break;
                float t = Mathf.Clamp01(time / duration), s = Mathf.Lerp(.08f, 1, 1 - (1 - t) * (1 - t));
                arc.localScale = new Vector3(s, s, 1); if (group != null) group.alpha = Mathf.Clamp01(t * 1.6f);
                time += Time.unscaledDeltaTime; yield return null;
            }
            if (arc != null && arc.name == "Shell.YourTurn") { arc.localScale = Vector3.one; if (group != null) group.alpha = 1; }
        }

        // "Bot thinking" box under the score bar; destroy it when the bot moves.
        // APK TurnBot/Ombra: #33545B at alpha D4, 210 x 52.9 units -> x 78-641,
        // y 226-367 (Tic Tac Toe f354); white text x 182-537 (font ~55, APK 20.8 u).
        // Recorded entry is a 0.13-0.17 s alpha fade, no scale.
        private RectTransform ShellBotThinking(RectTransform page)
        {
            Color fill = new Color(51 / 255f, 84 / 255f, 91 / 255f, 212 / 255f);
            var box = Panel(page, fill); box.name = "Shell.BotThinking"; Place(box, 78, 226, 563, 141);
            ReviewPlate(box, fill, 40); box.GetComponent<Image>().raycastTarget = false;
            var text = ReviewText(box, Loc.T("Bot thinking"), 0, 24, 563, 92, 55, Color.white); text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 24; text.resizeTextMaxSize = 55;
            if (!MotionInstant) UiMotion.Fade(box, .15f);
            return box;
        }

        // In-game tip toast (APK ToastHint; 2048 f200, Chess f436): box x 19-701,
        // black at alpha D0 (#000000D0 reads #201617 over the 2048 page),
        // radius ~24; a ~70 px #504B4E disc on the top-left corner with a
        // #EFBD4C bulb; white text cap ~26 (line pitch ~46), keyword red #E62C07.
        // Slides up ~160 px while fading in (0.38 s), holds, fades out 0.35 s.
        private void ShellToast(RectTransform page, string text, string keyword, float hold)
        {
            Color shade = new Color(0, 0, 0, 208 / 255f);
            var toast = new GameObject("Shell.Toast", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            toast.SetParent(page, false); Place(toast, 19, 704, 682, 204); toast.SetAsLastSibling();
            var box = Panel(toast, shade); Stretch(box); ReviewPlate(box, shade, 24);
            box.GetComponent<Image>().raycastTarget = false;
            var bulbDisc = Panel(toast, new Color32(80, 75, 78, 255)); bulbDisc.name = "Shell.Toast.Bulb";
            bulbDisc.GetComponent<Image>().sprite = ReviewDisc(); bulbDisc.GetComponent<Image>().raycastTarget = false;
            Place(bulbDisc, -22, -31, 70, 70);
            var bulb = Art.ReferenceIcon("Bulb");
            if (bulb != null)
            {
                var img = new GameObject("Bulb", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(bulbDisc, false); img.sprite = bulb; img.preserveAspect = true; img.raycastTarget = false;
                img.color = new Color32(239, 189, 76, 255); Place(img.rectTransform, 21, 15, 28, 40);
            }
            text = Loc.T(text); if (keyword != null) keyword = Loc.T(keyword);
            string rich = keyword != null && text.Contains(keyword) ? text.Replace(keyword, "<color=#E62C07>" + keyword + "</color>") : text;
            var label = ReviewText(toast, rich, 36, 16, 610, 172, 36, Color.white); label.alignment = TextAnchor.MiddleCenter; label.supportRichText = true;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 22; label.resizeTextMaxSize = 36;
            if (MotionInstant) { Destroy(toast.gameObject, hold); return; }
            UiMotion.Slide(toast, new Vector2(0, -60), .38f); UiMotion.Fade(toast, .38f); // [O] Chess recording: rises ~50-80 units while fading in
            StartCoroutine(ShellFadeAway(toast.GetComponent<CanvasGroup>(), .38f + hold, .35f));
        }

        private IEnumerator ShellFadeAway(CanvasGroup group, float wait, float duration)
        {
            int session = _screenSession; float time = 0;
            while (time < wait) { if (group == null || session != _screenSession) yield break; time += Time.unscaledDeltaTime; yield return null; }
            time = 0;
            while (group != null && time < duration) { time += Time.unscaledDeltaTime; group.alpha = 1 - Mathf.Clamp01(time / duration); yield return null; }
            if (group != null) Destroy(group.gameObject);
        }

        // Rounded button with a darker bottom lip (failure screens).
        private Button ShellLipButton(RectTransform parent, string name, string text, Color fill, Color lip, float x, float y, float w, float h, Action action, int fontSize = 40)
        {
            // Callers pass the old per-colour lips; the shared fills get their matching Grape lip.
            if (fill == ShellGreen) lip = Grape.PrimaryLip; else if (fill == ShellCoral) lip = Grape.DangerLip; else if (fill == ShellPurpleButton) lip = Grape.InfoLip;
            var under = Panel(parent, lip); Place(under, x, y + 5, w, h); ReviewPlate(under, lip, 16); under.GetComponent<Image>().raycastTarget = false;
            var button = ReviewButton(parent, name, "", fill, action, x, y, w, h - 5);
            ReviewPlate(button.GetComponent<RectTransform>(), fill, 16);
            if (!string.IsNullOrEmpty(text))
            {
                var label = ReviewText(button.transform, Loc.T(text), 8, 0, w - 16, h - 5, fontSize, Color.white); label.alignment = TextAnchor.MiddleCenter;
                label.lineSpacing = .85f; label.raycastTarget = false;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = fontSize;
            }
            return button;
        }

        // Failure flow: "Level failed" extra-life offer (paper dialog over the dimmed game), then the
        // final "Level failed" dialog with Home / Play again. In AdMob builds Save me plays a rewarded ad
        // first (WithRewardedAd); elsewhere it grants the extra life directly.
        // onNoThanks runs before the final screen (e.g.
        // Hangman reveals the word, Cross Sums resets the board).
        private void ShowLevelFailed(Action saveMe, Action onNoThanks, Action playAgain, Action home, float finalDelay = 1.2f)
        {
            int session = _screenSession;
            var existing = _root.Find("Shell.LevelFailed"); if (existing != null) Destroy(existing.gameObject);
            // Analytics: SAVE ME continues the same attempt; the attempt ends
            // (once) when the final LEVEL FAILED stage is reached.
            playAgain = AnalyticsContinueAfter(playAgain);
            Action<bool> build = null;
            build = final =>
            {
                if (final) AnalyticsSharedLevelEnd(GameOutcome.Loss);
                var overlay = Panel(_root, PaperGameDim); overlay.name = "Shell.LevelFailed";
                Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
                // The dim fades in together with the dialog.
                if (!MotionInstant) UiMotion.Fade(overlay, .25f);
                var layer = new GameObject("Shell.LevelFailed.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
                float cardH = final ? 424 : 592;
                float cardY = Mathf.Max(24, (ReviewHeight - cardH) / 2 + (final ? 0 : 36));
                var card = PaperCard(layer, 48, cardY, 624, cardH, 32);
                // Heart in a paper circle, then the slab title.
                var disc = PaperDisc(card, 256, 48, 112, PaperPage);
                PaperIcon(disc, "PaperHeart", 36, 36, 40, PaperAccent);
                var title = ReviewText(card, PaperT("Level failed", final ? "LEVEL FAILED" : "Level Failed"), 48, 184, 528, 56, 48, PaperText);
                title.alignment = TextAnchor.MiddleCenter; title.raycastTarget = false;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 28; title.resizeTextMaxSize = 48;
                var previousBack = _back;
                Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
                if (!final)
                {
                    var body = ReviewText(card, PaperT("Tap Save me to get an extra life and finish the level", "Tap 'Save Me' to receive an\nextra life to finish the level"), 48, 256, 528, 80, 28, PaperText2, false);
                    body.alignment = TextAnchor.UpperCenter; body.raycastTarget = false; body.lineSpacing = 1.1f;
                    body.resizeTextForBestFit = true; body.resizeTextMinSize = 20; body.resizeTextMaxSize = 28;
                    // SAVE ME is a rewarded ad in AdMob builds (greyed with no ad loaded).
                    var save = PaperPrimaryButton(card, "Shell.SaveMe", PaperT("Save me", "SAVE ME!"), 48, 384, 528, 88,
                        () => WithRewardedAd(true, () => { close(); saveMe(); }), 32, 20);
                    MarkRewardedButton(save.gameObject);
                    var noThanks = ReviewButton(card, "Shell.NoThanks", PaperT("No thanks", "NO\nTHANKS"), Color.clear, () =>
                    {
                        close();
                        if (onNoThanks != null) onNoThanks();
                        StartCoroutine(ResultAfter(session, MotionInstant ? 0 : finalDelay, () => build(true)));
                    }, 48, 488, 528, 56);
                    var noThanksText = noThanks.GetComponentInChildren<Text>();
                    if (noThanksText != null)
                    {
                        noThanksText.color = PaperText3; noThanksText.fontSize = 28; noThanksText.alignment = TextAnchor.MiddleCenter;
                        if (Art.BodyFont != null) { noThanksText.font = Art.BodyFont; noThanksText.fontStyle = FontStyle.Normal; }
                    }
                    _back = () => { close(); if (onNoThanks != null) onNoThanks(); build(true); };
                }
                else
                {
                    var homeButton = PaperSecondaryButton(card, "Shell.Home", Loc.T("Home"), 48, 288, 252, 88, PaperSurface, () => { close(); home(); }, 32, 20);
                    PaperGameRegularCaption(homeButton);
                    PaperPrimaryButton(card, "Shell.PlayAgain", PaperT("Play again", "PLAY AGAIN"), 324, 288, 252, 88, () => { close(); playAgain(); }, 32, 20);
                    _back = () => { close(); home(); };
                }
                Play(Sfx.Lose);
                if (!MotionInstant) UiMotion.Fade(layer, .26f);
            };
            build(false);
        }
    }
}
