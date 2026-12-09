using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // ---------------------------------------------------------------------
    // Shared playing-card kit (original-APK look) for every card game.
    //
    // Conventions
    //   suit 0..3 = clubs, diamonds, hearts, spades (same order as
    //              PlayingCard.Suit in CardBatchModels.cs: card % 52 / 13)
    //   rank 0..12 = A, 2..10, J, Q, K
    //   x, y      = top-left of the card in the parent's 720-unit reference
    //               space (y grows downwards, like Place()); the card's pivot
    //               is its centre so it can flip and scale in place.
    //   width     = card width; height = width * CardKitAspect (36.6/26.3,
    //               measured from the original settings preview card).
    //
    // Usage
    //   var layer = Panel(page, Color.clear);  Place(layer, 0, 0, 720, H);
    //   var c = CardKitFace(layer, 2, 11, true, 40, 300, 92);   // queen of hearts
    //   CardKitButton(c, "Solitaire.Card.3.5", () => tap());     // test hook
    //   CardKitHighlight(c, true);                               // yellow selection
    //   CardKitFly(c, new Vector2(400, 120), .4f, () => render()); // instant under MotionInstant
    //   CardKitFlip(c, true, .2f, null);
    //   CardKitDraggable(c, () => cardsToCarry, (x, y) => drop(x, y));
    //   CardKitSlot(layer, CardKitSlotKind.Foundation, 2, x, y, 92); // empty pile placeholder
    //   page colour: CardKitTableColor("58_SOLITAIRE")
    //
    // Original evidence (resources.assets Card prefab / CardBaseProperties and
    // 58_SOLITAIRE_SETTINGS): navy outline + white face, rank glyph sprites
    // Solitaire_Numbers_1..13, small suit top-right and large centre symbol,
    // J/Q/K show a head icon (Modern) or a picture (Classic); back = white
    // with a #00C2F0 inset; highlight face #FFFAA5 + border #FFFC00; Modern
    // red #FF5F57 / black #283939, Classic red #B70006 / black #002140.
    // Sprites: Resources/ReferenceUI/Cards (exported from the APK).
    // ---------------------------------------------------------------------
    public sealed partial class PocketArcadeApp
    {
        public const float CardKitAspect = 36.6f / 26.3f;
        public enum CardKitSlotKind { Tableau, Foundation, FreeCell, Stock }
        // Card backs: Standard (Card prefab: white + #00C2F0 inset), Spider
        // (SpiderCardVariant: #FF5F57 inset + dark-red spider) and Spiderette
        // (SpideretteCardVariant: #8045A4 inset + navy spider).
        public enum CardKitBack { Standard, Spider, Spiderette }

        public static readonly Color CardKitModernRed = new Color32(192, 26, 52, 255);
        public static readonly Color CardKitModernBlack = new Color32(20, 14, 26, 255);
        public static readonly Color CardKitFaceCream = new Color32(250, 245, 232, 255);
        public static readonly Color CardKitClassicRed = new Color32(183, 0, 6, 255);
        public static readonly Color CardKitClassicBlack = new Color32(0, 33, 64, 255);
        public static readonly Color CardKitModernBorder = new Color32(206, 194, 170, 255);
        public static readonly Color CardKitClassicBorder = new Color32(1, 33, 64, 255);
        public static readonly Color CardKitBackDecal = new Color32(142, 28, 66, 255);
        public static readonly Color CardKitHighlightFace = new Color32(255, 250, 165, 255);
        public static readonly Color CardKitHighlightBorder = new Color32(255, 252, 0, 255);
        public static readonly Color CardKitTableauSlot = new Color32(0, 0, 0, 25);
        public static readonly Color CardKitTargetSlot = new Color32(0, 0, 0, 46);
        public static readonly Color CardKitTargetIcon = new Color32(255, 214, 107, 110);
        public static readonly Color CardKitStockRing = new Color32(231, 194, 90, 255);

        private static readonly string[] CardKitSuitNames = { "Clubs", "Diamonds", "Hearts", "Spades" };
        private static readonly string[] CardKitSuitLetters = { "C", "D", "H", "S" };
        private static readonly string[] CardKitFaceNames = { "Jack", "Queen", "King" };
        private static readonly string[] CardKitFaceLetters = { "J", "Q", "K" };

        // Original acceleration curve keys (SolitaireController/FreecellController).
        private static AnimationCurve _cardKitCurve;
        private static AnimationCurve CardKitCurve
        {
            get
            {
                if (_cardKitCurve == null)
                    _cardKitCurve = new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(.368f, .434f, 2.613f, 2.613f), new Keyframe(1, 1, -.044f, -.044f));
                return _cardKitCurve;
            }
        }

        // Other original card motion curves [D]:
        //  - Spider/Spiderette ClassicCardAnimator.moveCurve (0, .002, slope 3.19) -> (1, 1, slope 0): fast start, settles in.
        //  - Hearts/Spades FxSettings.moveCardCurve and CardPartyCardAnimator.moveCurve
        //    (0,0,0) (.101,.099, slope 1.90) (1,1,0): short ease-in, long ease-out.
        //  - Hearts/Spades FxSettings.discardCurve (0,0,0) -> (1,1, slope 2): accelerating (trick collection).
        private static AnimationCurve _cardKitEaseOut, _cardKitDealCurve, _cardKitDiscardCurve;
        public static AnimationCurve CardKitEaseOutCurve
        {
            get { if (_cardKitEaseOut == null) _cardKitEaseOut = new AnimationCurve(new Keyframe(0, .002f, 3.191f, 3.191f), new Keyframe(1, 1, 0, 0)); return _cardKitEaseOut; }
        }
        public static AnimationCurve CardKitDealCurve
        {
            get { if (_cardKitDealCurve == null) _cardKitDealCurve = new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(.1007f, .099f, 1.902f, 1.902f), new Keyframe(1, 1, 0, 0)); return _cardKitDealCurve; }
        }
        public static AnimationCurve CardKitDiscardCurve
        {
            get { if (_cardKitDiscardCurve == null) _cardKitDiscardCurve = new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(1, 1, 2, 2)); return _cardKitDiscardCurve; }
        }

        // Frame step for card tweens: a page rebuild makes the next frame long;
        // capping the step keeps the first part of a flight/flip from being
        // skipped (visible as a jump or a missing half-flip).
        private static float CardKitStep() { return Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); }

        // "Choose your style": 0 = Modern (original default, option 1), 1 = Classic.
        public static bool CardKitClassic
        {
            get { return SaveStore.GetInt("cards.style.v2", 0) == 1; }
            set { SaveStore.SetInt("cards.style.v2", value ? 1 : 0); SaveStore.Flush(); }
        }

        // Table (baize) colours: the dark edge colour of each game's table; CardKitTableGlow is the lighter
        // centre. Unknown ids fall back to the Solitaire green.
        public static Color CardKitTableColor(string id)
        {
            bool dark = ReferenceDarkMode;
            switch (id)
            {
                case "93_FREECELL": return dark ? (Color)new Color32(10, 34, 42, 255) : (Color)new Color32(17, 56, 66, 255);
                case "109_SPIDERETTE": return dark ? (Color)new Color32(22, 40, 20, 255) : (Color)new Color32(36, 60, 30, 255);
                default: return dark ? (Color)new Color32(9, 34, 25, 255) : (Color)new Color32(17, 58, 43, 255);
            }
        }

        public static Color CardKitTableGlow(string id)
        {
            bool dark = ReferenceDarkMode;
            switch (id)
            {
                case "93_FREECELL": return dark ? (Color)new Color32(28, 72, 84, 230) : (Color)new Color32(40, 100, 112, 235);
                case "109_SPIDERETTE": return dark ? (Color)new Color32(44, 74, 34, 230) : (Color)new Color32(66, 100, 48, 235);
                default: return dark ? (Color)new Color32(26, 78, 58, 230) : (Color)new Color32(46, 116, 86, 235);
            }
        }

        public static bool CardKitIsRed(int suit) { return suit == 1 || suit == 2; }
        public static Vector2 CardKitSize(float width) { return new Vector2(width, width * CardKitAspect); }
        public static string CardKitLabel(int suit, int rank)
        {
            string[] ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
            return ranks[Mathf.Clamp(rank, 0, 12)] + CardKitSuitLetters[Mathf.Clamp(suit, 0, 3)];
        }

        private static Sprite CardKitSprite(string name) { return Art.ReferenceIcon("Cards/" + name); }

        private static Image CardKitImage(Transform parent, string name, Sprite sprite, Color tint, bool preserve)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = sprite; image.color = tint;
            image.preserveAspect = preserve; image.raycastTarget = false;
            return image;
        }

        private static void CardKitRound(Image image, float radius)
        {
            image.sprite = LauncherRounded(); image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 40f / Mathf.Max(1, radius);
        }

        // Places a child centred at (cx, cy) measured from the card's top-left.
        private static void CardKitAt(RectTransform rect, float cx, float cy, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(cx, -cy); rect.sizeDelta = new Vector2(w, h);
        }

        // Builds one card. Returns its RectTransform (centre pivot, named
        // "Card.<label>"); the CardKitView component holds its state.
        private RectTransform CardKitFace(RectTransform parent, int suit, int rank, bool faceUp, float x, float y, float width, CardKitBack backStyle = CardKitBack.Standard)
        {
            suit = Mathf.Clamp(suit, 0, 3); rank = Mathf.Clamp(rank, 0, 12);
            float w = width, h = width * CardKitAspect, edge = Mathf.Max(1.5f, w * .053f), radius = w * .13f;
            bool classic = CardKitClassic;
            var root = new GameObject("Card." + CardKitLabel(suit, rank), typeof(RectTransform), typeof(Image), typeof(CardKitView));
            var rect = root.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            PlaceCentered(rect, x, y, w, h);
            var view = root.GetComponent<CardKitView>();
            view.Suit = suit; view.Rank = rank; view.Classic = classic;
            view.BorderColor = classic ? CardKitClassicBorder : CardKitModernBorder;
            view.Border = root.GetComponent<Image>(); view.Border.color = view.BorderColor; CardKitRound(view.Border, radius);
            view.Border.raycastTarget = true;

            // Face (cream paper).
            view.FrontColor = CardKitFaceCream;
            view.Front = CardKitImage(rect, "Front", null, CardKitFaceCream, false); CardKitRound(view.Front, radius - edge);
            var front = view.Front.rectTransform; front.anchorMin = Vector2.zero; front.anchorMax = Vector2.one;
            front.offsetMin = new Vector2(edge, edge); front.offsetMax = new Vector2(-edge, -edge);
            Color ink = CardKitIsRed(suit) ? (classic ? CardKitClassicRed : CardKitModernRed) : (classic ? CardKitClassicBlack : CardKitModernBlack);
            if (!classic) GrapeDrop(view.Border, Mathf.Max(2, w * .05f));
            // Index (rank, then the small suit under it) at the top left; pips or the picture to the right.
            view.Number = CardKitImage(rect, "Number", CardKitSprite("Solitaire_Numbers_" + (rank + 1)), ink, true);
            CardKitAt(view.Number.rectTransform, w * .20f, h * .12f, w * .32f, w * .32f);
            view.SuitSmall = CardKitImage(rect, "SuitSmall", CardKitSprite("Solitaire_" + CardKitSuitNames[suit] + "_White"), ink, true);
            CardKitAt(view.SuitSmall.rectTransform, w * .47f, h * .12f, w * .22f, w * .22f);
            if (rank >= 10)
            {
                view.SuitCenter = CardKitImage(rect, "Picture", CardKitSprite("Solitaire_" + CardKitSuitLetters[suit] + CardKitFaceLetters[rank - 10]), Color.white, true);
                CardKitAt(view.SuitCenter.rectTransform, w * .64f, h * .52f, w * .62f, w * .62f);
            }

            // Back: white card stock, burgundy panel with a fine lattice and a centre diamond.
            view.Back = CardKitImage(rect, "Back", null, Color.white, false); CardKitRound(view.Back, radius - edge);
            var back = view.Back.rectTransform; back.anchorMin = Vector2.zero; back.anchorMax = Vector2.one;
            back.offsetMin = new Vector2(edge, edge); back.offsetMax = new Vector2(-edge, -edge);
            float inset = (w - 2 * edge) * .055f;
            view.Decal = CardKitImage(back, "Decal", null, CardKitBackDecal, false); CardKitRound(view.Decal, Mathf.Max(1, radius - edge - inset * .5f));
            var decal = view.Decal.rectTransform; decal.anchorMin = Vector2.zero; decal.anchorMax = Vector2.one;
            decal.offsetMin = new Vector2(inset, inset); decal.offsetMax = new Vector2(-inset, -inset);
            var lattice = CardKitImage(view.Decal.rectTransform, "Lattice", CardKitLatticeSprite(), Color.white, false);
            Stretch(lattice.rectTransform);
            lattice.rectTransform.offsetMin = new Vector2(radius * .3f, radius * .3f); lattice.rectTransform.offsetMax = new Vector2(-radius * .3f, -radius * .3f);
            if (backStyle != CardKitBack.Standard)
            {
                var spider = CardKitSprite("Spider");
                Color body = backStyle == CardKitBack.Spider ? (Color)new Color32(250, 238, 214, 235) : (Color)new Color32(231, 194, 90, 245);
                Color shade = new Color32(40, 8, 24, 90);
                float sw = (w - 2 * edge) * .5f, sh = sw * 308f / 241f, bw = w - 2 * edge, bh = h - 2 * edge;
                var shadow = CardKitImage(view.Decal.rectTransform, "Spider.Shadow", spider, shade, true);
                CardKitAt(shadow.rectTransform, bw / 2 - inset + w * .03f, bh / 2 - inset + w * .035f, sw, sh);
                var icon = CardKitImage(view.Decal.rectTransform, "Spider", spider, body, true);
                CardKitAt(icon.rectTransform, bw / 2 - inset, bh / 2 - inset, sw, sh);
            }

            CardKitSetFaceUp(rect, faceUp);
            return rect;
        }

        private static CardKitView CardKitViewOf(RectTransform card) { return card == null ? null : card.GetComponent<CardKitView>(); }

        private static void CardKitSetFaceUp(RectTransform card, bool faceUp)
        {
            var view = CardKitViewOf(card); if (view == null) return;
            view.FaceUp = faceUp;
            view.Front.enabled = faceUp; view.Number.enabled = faceUp; view.SuitSmall.enabled = faceUp;
            if (view.SuitCenter != null) view.SuitCenter.enabled = faceUp;
            if (faceUp && view.Pips == null && view.Rank < 10) CardKitBuildPips(card, view);
            if (view.Pips != null) view.Pips.gameObject.SetActive(faceUp);
            view.Back.gameObject.SetActive(!faceUp);
        }

        // Pip layout of the number cards (built the first time a card shows its face). Columns 0 / 1 / 2 =
        // left / middle / right, rows 0..1 from the top to the bottom pip line.
        private static void CardKitBuildPips(RectTransform card, CardKitView view)
        {
            float w = card.sizeDelta.x, h = card.sizeDelta.y;
            bool classic = view.Classic, red = CardKitIsRed(view.Suit);
            Color ink = red ? (classic ? CardKitClassicRed : CardKitModernRed) : (classic ? CardKitClassicBlack : CardKitModernBlack);
            var holder = new GameObject("Pips", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(card, false); holder.anchorMin = Vector2.zero; holder.anchorMax = Vector2.one; holder.offsetMin = holder.offsetMax = Vector2.zero;
            view.Pips = holder;
            var sprite = CardKitSprite("Solitaire_" + CardKitSuitNames[view.Suit] + "_White");
            int n = view.Rank + 1;
            var cols = new List<int>(); var rows = new List<float>();
            Action<int, float> add = (c, r) => { cols.Add(c); rows.Add(r); };
            if (n == 1) add(1, .5f);
            else if (n == 2) { add(1, 0); add(1, 1); }
            else if (n == 3) { add(1, 0); add(1, .5f); add(1, 1); }
            else if (n <= 8 && n != 3)
            {
                if (n == 4 || n == 5) { add(0, 0); add(2, 0); add(0, 1); add(2, 1); if (n == 5) add(1, .5f); }
                else { add(0, 0); add(2, 0); add(0, .5f); add(2, .5f); add(0, 1); add(2, 1); if (n >= 7) add(1, .25f); if (n == 8) add(1, .75f); }
            }
            else
            {
                for (int i = 0; i < 4; i++) { add(0, i / 3f); add(2, i / 3f); }
                if (n == 9) add(1, .5f); else { add(1, 1f / 6f); add(1, 5f / 6f); }
            }
            float[] colX = { .47f, .64f, .81f };
            float size = n == 1 ? w * .5f : w * .19f;
            for (int i = 0; i < cols.Count; i++)
            {
                var pip = CardKitImage(holder, "Pip", sprite, ink, true);
                float y = n == 1 ? h * .52f : h * (.26f + .58f * rows[i]);
                CardKitAt(pip.rectTransform, w * colX[cols[i]], y, size, size);
                if (n > 1 && rows[i] > .5f) pip.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            }
        }

        // Burgundy back pattern: fine diagonal lattice with a diamond in the middle (cream lines, drawn once).
        private static Sprite _cardKitLattice;
        private static Sprite CardKitLatticeSprite()
        {
            if (_cardKitLattice != null) return _cardKitLattice;
            const int W = 104, H = 144;
            var pixels = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x + .5f, fy = y + .5f;
                float r1 = Mathf.Repeat(fx + fy, 16f), r2 = Mathf.Repeat(fx - fy + 1024f, 16f);
                float line = Mathf.Max(Mathf.Clamp01(1.5f - Mathf.Min(r1, 16f - r1)), Mathf.Clamp01(1.5f - Mathf.Min(r2, 16f - r2)));
                float alpha = line * .30f;
                float m = Mathf.Abs(fx - W / 2f) + Mathf.Abs(fy - H / 2f);
                if (m < 22f) alpha = .16f;
                float ring = Mathf.Clamp01(1.7f - Mathf.Abs(m - 25f)) * .9f;
                alpha = Mathf.Max(alpha, ring);
                pixels[y * W + x] = new Color32(255, 240, 222, (byte)(255 * Mathf.Clamp01(alpha)));
            }
            return _cardKitLattice = GrapeSprite(pixels, W, H, 0, TextureWrapMode.Clamp, "Card lattice");
        }

        // Original selection state: face #FFFAA5, border #FFFC00.
        private static void CardKitHighlight(RectTransform card, bool on)
        {
            var view = CardKitViewOf(card); if (view == null) return;
            view.Highlighted = on;
            view.Border.color = on ? CardKitHighlightBorder : view.BorderColor;
            view.Front.color = on ? CardKitHighlightFace : view.FrontColor;
        }

        // Darkens a card (e.g. a buried or unplayable card); 1 = normal.
        private static void CardKitDim(RectTransform card, float brightness)
        {
            var view = CardKitViewOf(card); if (view == null) return;
            view.FrontColor = new Color(CardKitFaceCream.r * brightness, CardKitFaceCream.g * brightness, CardKitFaceCream.b * brightness, 1);
            if (!view.Highlighted) view.Front.color = view.FrontColor;
        }

        // Adds a Button for taps and tests (name e.g. "Solitaire.Card.3.5").
        private Button CardKitButton(RectTransform card, string name, Action action)
        {
            card.name = name;
            var button = UiMotion.Ensure<Button>(card.gameObject);
            var view = CardKitViewOf(card);
            button.targetGraphic = view != null ? view.Border : card.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            var nav = button.navigation; nav.mode = Navigation.Mode.None; button.navigation = nav;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                if (_animating) return;
                if (action != null) action();
            });
            return button;
        }

        // Top-left of a card in its parent's reference coordinates.
        private static Vector2 CardKitTopLeft(RectTransform card)
        {
            var p = card.anchoredPosition; var s = card.sizeDelta;
            return new Vector2(p.x - s.x / 2, -p.y - s.y / 2);
        }

        private static void CardKitMoveTo(RectTransform card, Vector2 topLeft)
        {
            var s = card.sizeDelta;
            card.anchoredPosition = new Vector2(topLeft.x + s.x / 2, -topLeft.y - s.y / 2);
        }

        // Slides a card to `to` (top-left, parent space) with the original
        // acceleration curve. Under MotionInstant it jumps and calls `done`
        // synchronously. The card is raised above its siblings while moving.
        private void CardKitFly(RectTransform card, Vector2 to, float seconds, Action done)
        {
            CardKitFly(card, to, seconds, done, null, 0);
        }

        // Same, with one of the original curves (null = Solitaire/Freecell
        // accelerationCurve) and an optional start delay (the card waits where
        // it is; staggered deals).
        private void CardKitFly(RectTransform card, Vector2 to, float seconds, Action done, AnimationCurve curve, float delay = 0)
        {
            if (card == null) { if (done != null) done(); return; }
            if (MotionInstant || seconds <= 0) { CardKitMoveTo(card, to); if (done != null) done(); return; }
            card.SetAsLastSibling();
            StartCoroutine(CardKitFlyRoutine(card, to, seconds, done, curve ?? CardKitCurve, delay));
        }

        private IEnumerator CardKitFlyRoutine(RectTransform card, Vector2 to, float seconds, Action done, AnimationCurve curve, float delay)
        {
            int session = _screenSession;
            while (delay > 0)
            {
                if (card == null || session != _screenSession) yield break;
                delay -= CardKitStep(); yield return null;
            }
            if (card == null || session != _screenSession) yield break;
            Vector2 from = CardKitTopLeft(card); float t = 0;
            while (t < seconds)
            {
                if (card == null || session != _screenSession) yield break;
                t += CardKitStep();
                CardKitMoveTo(card, Vector2.LerpUnclamped(from, to, curve.Evaluate(Mathf.Clamp01(t / seconds))));
                yield return null;
            }
            if (card == null || session != _screenSession) yield break;
            CardKitMoveTo(card, to);
            if (done != null) done();
        }

        // Turns a card over (shrinks to its edge, swaps side, grows back).
        private void CardKitFlip(RectTransform card, bool toFaceUp, float seconds, Action done)
        {
            if (card == null) { if (done != null) done(); return; }
            if (MotionInstant || seconds <= 0) { CardKitSetFaceUp(card, toFaceUp); if (done != null) done(); return; }
            StartCoroutine(CardKitFlipRoutine(card, toFaceUp, seconds, done));
        }

        private IEnumerator CardKitFlipRoutine(RectTransform card, bool toFaceUp, float seconds, Action done)
        {
            float half = seconds / 2, t = 0; int session = _screenSession; Vector3 scale = card.localScale;
            while (t < half)
            {
                if (card == null || session != _screenSession) yield break;
                t += CardKitStep(); card.localScale = new Vector3(scale.x * (1 - Mathf.Clamp01(t / half)), scale.y, scale.z); yield return null;
            }
            if (card == null || session != _screenSession) yield break;
            CardKitSetFaceUp(card, toFaceUp); t = 0;
            while (t < half)
            {
                if (card == null || session != _screenSession) yield break;
                t += CardKitStep(); card.localScale = new Vector3(scale.x * Mathf.Clamp01(t / half), scale.y, scale.z); yield return null;
            }
            if (card == null || session != _screenSession) yield break;
            card.localScale = scale;
            if (done != null) done();
        }

        // Drag-and-drop. `carry` is asked when the drag starts and returns the
        // cards that travel together (first = grabbed card) or null to refuse.
        // `drop` receives the grabbed card's top-left (parent space) when the
        // finger lifts; the game decides and re-renders (snap back or move).
        private void CardKitDraggable(RectTransform card, Func<List<RectTransform>> carry, Action<float, float> drop)
        {
            var drag = UiMotion.Ensure<CardKitDrag>(card.gameObject);
            List<RectTransform> moving = null;
            drag.Begin = () =>
            {
                if (_animating) return false;
                moving = carry != null ? carry() : null;
                if (moving == null || moving.Count == 0) return false;
                // Original: grabbed cards show the highlight colours while held.
                foreach (var m in moving) if (m != null) { m.SetAsLastSibling(); CardKitHighlight(m, true); }
                return true;
            };
            drag.Move = delta =>
            {
                if (moving == null) return;
                foreach (var m in moving) if (m != null) m.anchoredPosition += delta;
            };
            drag.End = () =>
            {
                if (moving == null || moving.Count == 0 || moving[0] == null) return;
                var p = CardKitTopLeft(moving[0]);
                foreach (var m in moving) if (m != null) CardKitHighlight(m, false);
                moving = null;
                if (drop != null) drop(p.x, p.y);
            };
        }

        // Empty-pile placeholders from the original prefabs: tableau #00000019;
        // foundation / free cell #0000003F fill + border, suit icon #0000002F;
        // stock (empty, tap to recycle) shows the green restart ring.
        private RectTransform CardKitSlot(RectTransform parent, CardKitSlotKind kind, int suit, float x, float y, float width)
        {
            float w = width, h = width * CardKitAspect, radius = w * .13f;
            var slot = Panel(parent, kind == CardKitSlotKind.Tableau ? CardKitTableauSlot : kind == CardKitSlotKind.Stock ? new Color(0, 0, 0, 0) : CardKitTargetSlot);
            slot.name = "CardSlot." + kind; Place(slot, x, y, w, h);
            var image = slot.GetComponent<Image>(); CardKitRound(image, radius);
            if (kind == CardKitSlotKind.Foundation || kind == CardKitSlotKind.FreeCell)
            {
                var dash = GrapeImage(slot, "Card.Dash", CardKitDashSprite(w, h, radius), new Color(1f, .96f, .88f, .5f)); Stretch(dash.rectTransform);
            }
            if (kind == CardKitSlotKind.Foundation && suit >= 0 && suit <= 3)
            {
                var icon = CardKitImage(slot, "Icon", CardKitSprite("Solitaire_" + CardKitSuitNames[suit] + "_White"), new Color(1f, .96f, .88f, .22f), true);
                CardKitAt(icon.rectTransform, w / 2, h / 2, w * .55f, w * .55f);
            }
            if (kind == CardKitSlotKind.Stock)
            {
                var ring = Art.ReferenceIcon("Ring");
                var outer = CardKitImage(slot, "Ring", ring, CardKitStockRing, true); CardKitAt(outer.rectTransform, w / 2, h / 2, w * .62f, w * .62f);
                var inner = CardKitImage(slot, "Ring.Inner", ring, CardKitStockRing, true); CardKitAt(inner.rectTransform, w / 2, h / 2, w * .53f, w * .53f);
                var arrowSprite = Art.ReferenceIcon("RestartIcon"); if (arrowSprite == null) arrowSprite = Art.ReferenceIcon("Reshuffle");
                var arrow = CardKitImage(slot, "Arrow", arrowSprite, CardKitStockRing, true);
                CardKitAt(arrow.rectTransform, w / 2, h / 2, w * .34f, w * .34f);
            }
            return slot;
        }

        // Dashed rounded outline for empty free-cell / foundation places, drawn once per size (2 texels per unit).
        private static readonly Dictionary<int, Sprite> _cardKitDash = new Dictionary<int, Sprite>();
        private static Sprite CardKitDashSprite(float w, float h, float radius)
        {
            int key = Mathf.RoundToInt(w * 10) * 1000 + Mathf.RoundToInt(h);
            Sprite cached;
            if (_cardKitDash.TryGetValue(key, out cached) && cached != null) return cached;
            int W = Mathf.Max(8, Mathf.RoundToInt(w * 2)), H = Mathf.Max(8, Mathf.RoundToInt(h * 2));
            float r = Mathf.Min(radius * 2, Mathf.Min(W, H) / 2f - 1), thick = 3f, hx = W / 2f, hy = H / 2f, sx = hx - r, sy = hy - r;
            var pixels = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float ax = Mathf.Abs(x + .5f - hx), ay = Mathf.Abs(y + .5f - hy);
                float qx = ax - sx, qy = ay - sy;
                float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                float alpha = Mathf.Clamp01(thick / 2 + .5f - Mathf.Abs(d + thick / 2));
                if (alpha <= 0) continue;
                float t;
                if (qx > 0 && qy > 0) t = sx + r * Mathf.Atan2(qx, qy);
                else if (qy > 0) t = ax;
                else t = sx + r * Mathf.PI / 2 + (sy - ay);
                float phase = Mathf.Repeat(t, 16f);
                float on = Mathf.Clamp01(Mathf.Min(phase, 9f - phase) + .5f);
                alpha *= on;
                pixels[y * W + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
            }
            var sprite = GrapeSprite(pixels, W, H, 0, TextureWrapMode.Clamp, "Card dash");
            _cardKitDash[key] = sprite;
            return sprite;
        }

        // ------------------------------------------------------------------
        // Card table dressing shared by the card games (decoration only).
        // ------------------------------------------------------------------

        private static Sprite _cardKitWood, _cardKitFelt;

        // Wood rim around the screen, 9-sliced (rim 14 units at pixelsPerUnitMultiplier 2).
        private static Sprite CardKitWoodSprite()
        {
            if (_cardKitWood != null) return _cardKitWood;
            const int S = 192, rim = 28, border = 80; const float inner = 48f;
            var pixels = new Color32[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int ex = Mathf.Min(x, S - 1 - x), ey = Mathf.Min(y, S - 1 - y);
                // Inner (transparent) rounded rectangle: distance below 0 means inside the window.
                float qx = rim + inner - Mathf.Min(x + .5f, S - x - .5f), qy = rim + inner - Mathf.Min(y + .5f, S - y - .5f);
                float d;
                if (qx > 0 && qy > 0) d = new Vector2(qx, qy).magnitude - inner;
                else d = Mathf.Max(rim - Mathf.Min(x + .5f, S - x - .5f), rim - Mathf.Min(y + .5f, S - y - .5f));
                // d < 0: inside the window (hole); window edge at d = 0.
                if (d <= 0)
                {
                    float shade = Mathf.Clamp01(1f + d / 16f);                       // soft shadow cast onto the baize
                    pixels[y * S + x] = new Color32(0, 0, 0, (byte)(255 * shade * shade * .42f));
                    continue;
                }
                // Grain runs along the strip: by y in the top / bottom strips, by x in the side strips.
                float along = ex < ey ? y : x;
                float v = ex < ey ? x : y;
                float g = Mathf.Sin(v * .55f + Mathf.Sin(along * .09f) * 1.6f) * .5f + Mathf.Sin(v * 1.9f + 1.3f) * .22f + Mathf.Sin(v * .21f) * .3f;
                float tone = .5f + g * .45f;
                var dark = new Color(.36f, .21f, .13f); var light = new Color(.55f, .36f, .24f);
                var c = Color.Lerp(dark, light, Mathf.Clamp01(tone));
                if (d < 2.5f) c = Color.Lerp(c, new Color(.17f, .09f, .06f), .55f);    // dark lip beside the baize
                int outer = Mathf.Min(ex, ey);
                if (outer < 2) c = Color.Lerp(c, new Color(.74f, .52f, .36f), .4f);    // lit outer edge
                pixels[y * S + x] = (Color32)c;
            }
            return _cardKitWood = GrapeSprite(pixels, S, S, border, TextureWrapMode.Clamp, "Card table wood");
        }

        // Fine felt grain, tiled over the baize.
        private static Sprite CardKitFeltSprite()
        {
            if (_cardKitFelt != null) return _cardKitFelt;
            const int S = 64;
            var pixels = new Color32[S * S];
            var random = new System.Random(4711);
            for (int i = 0; i < pixels.Length; i++)
            {
                int n = random.Next(0, 100);
                pixels[i] = n < 50 ? new Color32(255, 255, 255, (byte)random.Next(0, 9)) : new Color32(0, 0, 0, (byte)random.Next(0, 14));
            }
            return _cardKitFelt = GrapeSprite(pixels, S, S, 0, TextureWrapMode.Repeat, "Card table felt");
        }

        // Baize (dark edge colour is the page colour, a lighter pool in the middle, felt grain) and the wood rim.
        // Call right after ReviewPage; everything it adds sits behind the game and ignores input.
        private void CardKitTable(RectTransform page, Color glow)
        {
            if (page == null) return;
            var backdrop = page.Find("Grape.Backdrop");
            if (backdrop != null) backdrop.gameObject.SetActive(false);
            var layer = new GameObject("CardTable", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, 0, 720, ReviewHeight);
            var pool = GrapeImage(layer, "CardTable.Pool", Art.Glow, glow);
            Place(pool.rectTransform, -220, ReviewHeight * .46f - 600, 1160, 1200);
            var felt = GrapeImage(layer, "CardTable.Felt", CardKitFeltSprite(), Color.white);
            felt.type = Image.Type.Tiled; felt.pixelsPerUnitMultiplier = 2f; Stretch(felt.rectTransform);
            var wood = GrapeImage(layer, "CardTable.Wood", CardKitWoodSprite(), Color.white);
            wood.type = Image.Type.Sliced; wood.pixelsPerUnitMultiplier = 2f; Stretch(wood.rectTransform);
            layer.SetSiblingIndex(backdrop != null ? backdrop.GetSiblingIndex() + 1 : 0);
        }

        // Back and restart: plain white line icons on the table, same names, rects and actions as before.
        private void CardKitBackRestart(RectTransform page, string backName, string restartName, Action back, Action restart)
        {
            PaperGameIconButton(page, backName, "PaperBack", 18, 112, 96, 48, Color.white, back);
            PaperGameIconButton(page, restartName, "PaperReset", 606, 112, 96, 48, Color.white, restart);
        }

        // Header figures on a paper plate: small muted label over a bold figure. One or two columns
        // (rightLabel null = one). Returns the figure texts.
        private Text[] CardKitStatHeader(RectTransform page, string leftLabel, string leftValue, string rightLabel, string rightValue)
        {
            bool two = rightLabel != null;
            float colW = 180, plateW = two ? colW * 2 + 24 : colW + 40, x0 = 360 - plateW / 2;
            var plate = PaperGameStatPlate(page, x0, 110, plateW, 92);
            var values = new Text[two ? 2 : 1];
            for (int i = 0; i < values.Length; i++)
            {
                float cx = (two ? 12 : 20) + i * colW;
                var label = ReviewText(plate, Loc.T(i == 0 ? leftLabel : rightLabel), cx, 8, colW, 28, 20, PaperText2, false);
                label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                float labelWidth = label.preferredWidth;
                if (labelWidth > colW - 12) label.fontSize = Mathf.Max(12, Mathf.FloorToInt(20 * (colW - 12) / labelWidth));
                values[i] = ReviewText(plate, i == 0 ? leftValue : rightValue, cx, 32, colW, 54, 42, PaperText, true);
                values[i].alignment = TextAnchor.MiddleCenter; values[i].raycastTarget = false;
                values[i].resizeTextForBestFit = true; values[i].resizeTextMinSize = 20; values[i].resizeTextMaxSize = 42;
            }
            if (two)
            {
                var rule = Panel(plate, PaperHair2); rule.name = "Paper.StatRule"; Place(rule, plateW / 2 - 1, 18, 2, 56); rule.GetComponent<Image>().raycastTarget = false;
            }
            return values;
        }

        // Bold tool button (Undo, Redo, Add column, Hint ...): paper face with an accent ring, line icon, caption
        // and optional count dot. The real transparent Button sits over it with the same rect. Returns a
        // ShellPowerButton so callers keep .Button / .BadgeText; use CardKitToolState instead of SetActive.
        private ShellPowerButton CardKitTool(RectTransform parent, string name, string icon, string label, float cx, float cy, float size,
            Action action, ShellBadge badge = ShellBadge.None, int count = 0)
        {
            float face = Mathf.Min(104f, size), x = cx - face / 2, y = cy - face / 2;
            var group = new GameObject(name + ".Tool", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            group.SetParent(parent, false); Stretch(group);
            var plate = PaperGameToolFace(group, x, y, face);
            float iconSize = face * .5f;
            PaperIcon(plate, icon, (face - 6 - iconSize) / 2, (face - 6 - iconSize) / 2, iconSize, PaperGameToolInk);
            var button = ReviewButton(group, name, "", Color.clear, action, x, y, face, face);
            var captionText = button.GetComponentInChildren<Text>();
            if (captionText != null) UnityEngine.Object.Destroy(captionText.gameObject);
            if (label != null) PaperGameToolCaption(group, Loc.T(label), x, y + face + 8, face);
            var state = new GameObject("Tool.State", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            state.transform.SetParent(group, false); state.raycastTarget = false; state.gameObject.SetActive(false);
            var view = new ShellPowerButton { Button = button, Circle = state, Fill = PaperAccent, CaptionInk = PaperText };
            if (badge == ShellBadge.Count)
            {
                float d = 38;
                var dot = Panel(group, PaperAccent); dot.name = name + ".Badge"; dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
                Place(dot, x + face - d * .7f, y - d * .3f, d, d);
                view.Badge = dot;
                view.BadgeText = ReviewText(dot, count.ToString(), 0, -1, d, d, Mathf.RoundToInt(d * .56f), Color.white);
                view.BadgeText.alignment = TextAnchor.MiddleCenter; view.BadgeText.raycastTarget = false;
            }
            else if (badge == ShellBadge.Video || badge == ShellBadge.Free)
            {
                float d = 38;
                var disc = Panel(group, new Color32(49, 163, 84, 255)); disc.name = name + (badge == ShellBadge.Video ? ".Video" : ".Free");
                disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
                Place(disc, x + face - d * .7f, y - d * .3f, d, d);
                view.Badge = disc;
                var clap = Art.ReferenceIcon("WatchAdIcon");
                if (clap != null)
                {
                    var img = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    img.transform.SetParent(disc, false); img.sprite = clap; img.preserveAspect = true; img.raycastTarget = false;
                    Place(img.rectTransform, d * .2f, d * .2f, d * .6f, d * .6f);
                }
                if (badge == ShellBadge.Video && AdsEnabled) UiMotion.Ensure<RewardedAdAvailability>(disc.gameObject);
            }
            return view;
        }

        // Same as ShellPowerButton.SetActive plus the dimmed look of the paper tool (face, icon, caption).
        private static void CardKitToolState(ShellPowerButton view, bool active)
        {
            if (view == null) return;
            view.SetActive(active);
            var group = view.Button != null && view.Button.transform.parent != null ? view.Button.transform.parent.GetComponent<CanvasGroup>() : null;
            if (group != null) group.alpha = active ? 1f : .45f;
        }

        // Bright stars + glow over a card (win cascade / completed run).
        private void CardKitSparkle(RectTransform parent, float cx, float cy, Color tint, int count)
        {
            if (MotionInstant || parent == null) return;
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            for (int i = 0; i < count; i++)
            {
                var star = NutsFxStar(parent, i % 3 == 0 ? Color.white : tint, cx + (float)(random.NextDouble() - .5) * 60, cy + (float)(random.NextDouble() - .5) * 60, 14 + (float)random.NextDouble() * 16);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                float a = (float)(random.NextDouble() * Math.PI * 2), speed = 120 + (float)random.NextDouble() * 220;
                fx.Velocity = new Vector2(Mathf.Cos(a) * speed, Mathf.Sin(a) * speed); fx.Gravity = 260; fx.Spin = 200; fx.Life = .9f + (float)random.NextDouble() * .5f;
            }
        }

        // ---------------------------------------------------------------
        // UI particle that follows the original ParticleSystem modules used
        // by the APK effects: start speed limited by a decaying speed limit
        // (limitVelocity + dampen), size-over-lifetime curve, alpha keys
        // (fade in until AlphaIn, hold until AlphaHold, gone at AlphaOut),
        // optional colour blend and a dotted trail (sub-emitter "rate over
        // distance"). Positions are anchored units of a top-left anchored
        // parent (y up, like NutsFxParticle). Used by the card games, Snake,
        // Tower and Color Cards effects.
        // ---------------------------------------------------------------
        private sealed class CardKitFxParticle : MonoBehaviour
        {
            public Vector2 Velocity;
            public float Life = 1, Delay, Spin, Gravity;
            public float Limit = -1, LimitEnd = 1, Dampen = 1;      // speed limit (units/s) easing to 0 at LimitEnd x life
            public AnimationCurve Size;                              // multiplies the start size (null = constant)
            public float AlphaIn, AlphaHold = 1, AlphaOut = 1, StartAlpha = 1;
            public bool Blend; public Color From, To;                // colour over lifetime
            public Sprite TrailSprite; public float TrailEvery, TrailSize, TrailLife = .69f, TrailAlpha = .67f; public Color TrailTint = Color.white;
            private RectTransform _rect; private Graphic _graphic; private Vector2 _size; private float _age, _sinceTrail;

            private void Start()
            {
                _rect = (RectTransform)transform; _graphic = GetComponent<Graphic>(); _size = _rect.sizeDelta;
                Apply(0);
            }

            private void Update()
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
                if (Delay > 0) { Delay -= dt; Apply(0); return; }
                _age += dt;
                if (_age >= Life) { Destroy(gameObject); return; }
                float u = _age / Life;
                Velocity.y -= Gravity * dt;
                if (Limit >= 0)
                {
                    float limit = Limit * Mathf.Clamp01(1 - u / Mathf.Max(.001f, LimitEnd)), speed = Velocity.magnitude;
                    if (speed > limit && speed > 0) Velocity *= Mathf.Lerp(1, limit / speed, 1 - Mathf.Pow(1 - Mathf.Clamp01(Dampen), dt * 30));
                }
                var step = Velocity * dt;
                _rect.anchoredPosition += step;
                if (Spin != 0) _rect.localRotation = Quaternion.Euler(0, 0, _rect.localEulerAngles.z + Spin * dt);
                if (TrailSprite != null && TrailEvery > 0)
                {
                    _sinceTrail += step.magnitude;
                    if (_sinceTrail >= TrailEvery && _rect.parent != null)
                    {
                        _sinceTrail = 0;
                        var dot = NutsFxImage(_rect.parent, TrailSprite, TrailTint, _rect.anchoredPosition.x, -_rect.anchoredPosition.y, TrailSize, TrailSize);
                        dot.SetSiblingIndex(Mathf.Max(0, _rect.GetSiblingIndex()));
                        var p = dot.gameObject.AddComponent<CardKitFxParticle>(); p.Life = TrailLife; p.StartAlpha = TrailAlpha; p.AlphaHold = 0; p.AlphaOut = 1;
                    }
                }
                Apply(u);
            }

            private void Apply(float u)
            {
                if (Size != null) _rect.sizeDelta = _size * Mathf.Max(0, Size.Evaluate(u));
                if (_graphic == null) return;
                float a;
                if (Delay > 0) a = 0;
                else if (u < AlphaIn) a = u / Mathf.Max(.001f, AlphaIn);
                else if (u <= AlphaHold) a = 1;
                else a = Mathf.Clamp01(1 - (u - AlphaHold) / Mathf.Max(.001f, AlphaOut - AlphaHold));
                var tint = Blend ? Color.Lerp(From, To, u) : _graphic.color;
                tint.a = (Blend ? Mathf.Lerp(From.a, To.a, u) : 1) * StartAlpha * a;
                _graphic.color = tint;
            }
        }

        private static CardKitFxParticle CardKitFxSprite(Transform parent, Sprite sprite, Color tint, float x, float y, float size)
        {
            var rect = NutsFxImage(parent, sprite, tint, x, y, size, size);
            rect.GetComponent<Image>().preserveAspect = true;
            return rect.gameObject.AddComponent<CardKitFxParticle>();
        }

        // Original patience win effect (58_SOLITAIRE / 109_SPIDER* Win_Effect,
        // 93_FREECELL WinEffect) [D]: one flat square particle (built-in cube
        // with Sprites-Default) in `square` colour that grows from 0 to
        // `size` page units (size-over-lifetime slope 4.7-6 at 0, full at
        // `growEnd` of its life), stays opaque until `holdFrac` and is gone at
        // `endFrac`. It sits behind the cards of `layer`.
        private void CardKitWinSquare(RectTransform layer, float cx, float cy, Color square, float size, float life, float growEnd, float holdFrac, float endFrac)
        {
            if (MotionInstant || layer == null) return;
            var rect = NutsFxImage(layer, null, square, cx, cy, size, size); rect.name = "CardKit.WinSquare";
            rect.SetAsFirstSibling();
            var p = rect.gameObject.AddComponent<CardKitFxParticle>();
            p.Life = life; p.AlphaIn = 0; p.AlphaHold = holdFrac; p.AlphaOut = endFrac;
            p.Size = new AnimationCurve(new Keyframe(0, 0, 4.72f, 4.72f), new Keyframe(growEnd, 1, 0, 0));
        }

        // Win_Effect/Stars [D]: `count` white Stella stars emitted along a
        // horizontal edge of half-width `halfWidth` (shape SingleSidedEdge),
        // rising under a speed limit of 1.23 units/s that eases to 0 at 57 % of
        // life, size 0 -> 0.263 x 2.48 units at 68 %, alpha 0 -> 1 (44 %) -> 0
        // (88 %) with a last blink at 90-93 %. `unit` = page units per world unit.
        private void CardKitWinStars(RectTransform layer, float cx, float cy, int count, float halfWidth, float unit, float lifeMin, float lifeMax)
        {
            if (MotionInstant || layer == null) return;
            var sprite = Art.ReferenceIcon("Stella");
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            for (int i = 0; i < count; i++)
            {
                float x = cx + ((float)random.NextDouble() * 2 - 1) * halfWidth * unit;
                var p = CardKitFxSprite(layer, sprite, Color.white, x, cy, 2.48f * unit);
                p.name = "CardKit.WinStar";
                p.Life = lifeMin + (float)random.NextDouble() * (lifeMax - lifeMin);
                p.Velocity = new Vector2(0, (2.13f + (float)random.NextDouble() * 9.9f) * unit); p.Limit = 1.23f * unit; p.LimitEnd = .573f;
                p.Size = new AnimationCurve(new Keyframe(0, 0, 1.14f, 1.14f), new Keyframe(.681f, .263f, .03f, .03f));
                p.AlphaIn = .44f; p.AlphaHold = .44f; p.AlphaOut = .88f;
            }
        }
    }
}
