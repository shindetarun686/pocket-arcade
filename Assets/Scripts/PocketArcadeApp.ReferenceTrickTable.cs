using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shared table pieces of the HEARTS and Spades reference screens. Both
    // original prefabs share one layout (98_HEARTS / 134_SPADES HeartsShared,
    // SpadesController placements, world units, [D]):
    //   user hand (0, -3.92) cardScale 1.7, layoutWidth 5, visible ratio 0.2-0.5,
    //   stand-out 0.5; opponents' hands (+-2.9 | +-2.65, 0.25) and (0, 3.55)
    //   cardScale 1.4, face down; trick cards (0,-1.17) (-0.8,-0.17) (0,0.83)
    //   (0.8,-0.17) + 0.2 lift, cardScale 1.3; player frames (0,-2.5)
    //   (-1.9,0) (0,2.5) (1.9,0); deal 1.325 s, card move 0.4 s.
    // The world-to-page scale (110 px per unit) is inferred from the hand
    // layout width; cards come from the shared card kit.
    public sealed partial class PocketArcadeApp
    {
        private const float TrickUnit = 110f;
        private const float TrickHandCardW = 104f, TrickTableCardW = 84f, TrickBackCardW = 64f;
        private static readonly string[] TrickTierWords = { "EASY", "MEDIUM", "HARD" };
        private static readonly Color[] TrickTierInk = { new Color32(98, 173, 48, 255), new Color32(243, 181, 42, 255), new Color32(255, 95, 87, 255) };
        private static readonly Color[] TrickTierFace = { new Color32(118, 202, 62, 255), new Color32(255, 191, 47, 255), new Color32(255, 95, 87, 255) };
        private static readonly Color TrickGold = new Color32(255, 191, 47, 255);
        // Timings from the APK (HeartsShared / SpadesController / FxSettings).
        private const float TrickMoveSeconds = .4f, TrickDiscardDelay = .9f, TrickCollectBuffer = .1f, TrickBrokenSeconds = 1f;
        // Independent: pause before a bot plays (turnDuration is 0 in the prefab).
        private const float TrickBotSeconds = .55f;

        private float TrickCenterY { get { return Mathf.Max(690, ReviewHeight * .5f + 12); } }
        private Vector2 TrickAt(float wx, float wy) { return new Vector2(360 + wx * TrickUnit, TrickCenterY - wy * TrickUnit); }

        // Trick card centre for a seat (0 you, 1 left, 2 top, 3 right).
        private Vector2 TrickSlot(int seat)
        {
            if (seat == 1) return TrickAt(-.8f, .03f);
            if (seat == 2) return TrickAt(0, 1.03f);
            if (seat == 3) return TrickAt(.8f, .03f);
            return TrickAt(0, -.97f);
        }

        private Vector2 TrickHandAnchor(int seat, float sideX)
        {
            if (seat == 1) return TrickAt(-sideX, .25f);
            if (seat == 2) return TrickAt(0, 3.55f);
            if (seat == 3) return TrickAt(sideX, .25f);
            return TrickAt(0, -3.92f);
        }

        private RectTransform TrickLayer(Transform parent, string name)
        {
            var layer = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false); Place(layer, 0, 0, 720, ReviewHeight);
            return layer;
        }

        private RectTransform TrickCardAt(RectTransform parent, int card, bool faceUp, Vector2 centre, float width)
        {
            float h = width * CardKitAspect;
            return CardKitFace(parent, TrickRefCard.Suit(card), TrickRefCard.Rank(card), faceUp, centre.x - width / 2, centre.y - h / 2, width);
        }

        private static Vector2 TrickCentreOf(RectTransform card)
        {
            var tl = CardKitTopLeft(card); var s = card.sizeDelta;
            return new Vector2(tl.x + s.x / 2, tl.y + s.y / 2);
        }

        // FxSettings (Hearts / Spades) [D]: cards move with moveCardCurve (short
        // ease-in, long ease-out) over moveCardDuration 0.4 s; the finished trick
        // is collected with discardCurve (accelerating, slope 2 at the end).
        private void TrickFlyTo(RectTransform card, Vector2 centre, float seconds, Action done, AnimationCurve curve = null)
        {
            if (card == null) { if (done != null) done(); return; }
            var s = card.sizeDelta;
            CardKitFly(card, new Vector2(centre.x - s.x / 2, centre.y - s.y / 2), seconds, done, curve ?? CardKitDealCurve);
        }

        // User hand centres: the 5-unit layout, each card showing 20-50 % of its width.
        private List<Vector2> TrickFan(int count, float width)
        {
            var list = new List<Vector2>();
            if (count <= 0) return list;
            // APK layoutWidth is 5 units (~550 px); widened to 660 px so each
            // covered card keeps a larger tap strip (UI/UX touch-target rule).
            float layout = 660f;
            float step = count > 1 ? Mathf.Clamp((layout - width) / (count - 1), width * .2f, width * .5f) : 0;
            float total = width + step * (count - 1), start = 360 - total / 2 + width / 2;
            var anchor = TrickHandAnchor(0, 0);
            for (int i = 0; i < count; i++) list.Add(new Vector2(start + i * step, anchor.y));
            return list;
        }

        // Face-down opponent hand: a tight stack (cardOffset 0.1) at the seat anchor.
        private Vector2 TrickBackPosition(int seat, int index, int count, float sideX)
        {
            var anchor = TrickHandAnchor(seat, sideX);
            float offset = (index - (count - 1) / 2f) * .1f * TrickUnit;
            return seat == 2 ? new Vector2(anchor.x + offset, anchor.y) : new Vector2(anchor.x, anchor.y + offset);
        }

        private void TrickOpponentHand(RectTransform parent, string prefix, int seat, int count, float sideX)
        {
            for (int i = 0; i < count; i++)
            {
                var back = TrickCardAt(parent, 0, false, TrickBackPosition(seat, i, count, sideX), TrickBackCardW);
                back.name = prefix + ".Back." + seat + "." + i;
                back.GetComponent<Image>().raycastTarget = false;
                if (seat != 2) back.localRotation = Quaternion.Euler(0, 0, 90);
            }
        }

        // Full-screen popup in 720-unit space. Returns the content layer.
        private RectTransform TrickOverlay(string name, Color cover, out Action close, bool keepBack = false)
        {
            var existing = _root.Find(name); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, cover); overlay.name = name;
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject(name + ".Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            var previousBack = _back;
            // Escape route (UI/UX): a popup that waits for input (e.g. the Spades bid)
            // keeps the round Back button reachable above its cover.
            if (keepBack && previousBack != null)
                ReviewCircle(layer, name + ".Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => previousBack());
            close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
            if (!MotionInstant) UiMotion.Fade(overlay, .2f);
            return layer;
        }

        // Rounded panel; when taller than the page it is scaled to fit (returns the content holder).
        private RectTransform TrickPanel(RectTransform layer, string name, Color fill, float width, float height, float centreY)
        {
            float scale = Mathf.Min(1f, (ReviewHeight - 40) / height);
            var holder = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(layer, false); PlaceCentered(holder, 360 - width / 2, centreY - height / 2, width, height);
            holder.localScale = Vector3.one * scale;
            var plate = Panel(holder, fill); plate.name = name + ".Plate"; Stretch(plate); ReviewPlate(plate, fill, 40);
            plate.GetComponent<Image>().raycastTarget = true;
            if (!MotionInstant) UiMotion.Pop(holder, 0, .22f);
            return holder;
        }

        private Text TrickText(Transform parent, string value, float x, float y, float w, float h, int size, Color tint, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = ReviewText(parent, value, x, y, w, h, size, tint);
            t.alignment = align; t.raycastTarget = false; t.supportRichText = true;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(10, size / 2); t.resizeTextMaxSize = size;
            return t;
        }

        private Image TrickIcon(Transform parent, string sprite, Color tint, float x, float y, float w, float h)
        {
            var source = Art.ReferenceIcon(sprite);
            var img = new GameObject("Icon." + sprite, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false); img.sprite = source; img.preserveAspect = true; img.color = source == null ? Color.clear : tint;
            img.raycastTarget = false; Place(img.rectTransform, x, y, w, h);
            return img;
        }

        private static readonly string[] TrickSuitSprites = { "Cards/Solitaire_Clubs", "Cards/Solitaire_Diamonds", "Cards/Solitaire_Hearts", "Cards/Solitaire_Spades" };

        // Original difficulty strip: a small coloured face and "EASY Mode" in the tier colour.
        private void TrickDifficultyBadge(Transform parent, int tier, float centreX, float y)
        {
            tier = Mathf.Clamp(tier, 0, 2);
            var face = Panel(parent, TrickTierFace[tier]); face.name = "Trick.DifficultyFace";
            face.GetComponent<Image>().sprite = ReviewDisc(); face.GetComponent<Image>().raycastTarget = false;
            Place(face, centreX - 21, y, 42, 42);
            var ring = Panel(face, Color.black); ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false;
            Stretch(ring); ring.SetAsFirstSibling(); ring.offsetMin = new Vector2(-4, -4); ring.offsetMax = new Vector2(4, 4);
            for (int e = 0; e < 2; e++)
            {
                var eye = Panel(face, Color.black); eye.GetComponent<Image>().sprite = ReviewDisc(); eye.GetComponent<Image>().raycastTarget = false;
                Place(eye, 11 + e * 13, 14, 7, 9);
            }
            var left = TrickText(parent, Loc.T(TrickTierWords[tier]), centreX - 190, y + 2, 160, 38, 26, TrickTierInk[tier], TextAnchor.MiddleRight);
            var right = TrickText(parent, Loc.T("Mode"), centreX + 30, y + 2, 160, 38, 26, TrickTierInk[tier], TextAnchor.MiddleLeft);
            left.name = "Trick.DifficultyText"; right.name = "Trick.DifficultyMode";
        }

        // Centre notice ("Hearts broken" / "Spades Broken"): dark band, suit icon, white text.
        private void TrickBanner(RectTransform page, string name, string text, int suit, Color band, float centreY, float seconds)
        {
            var holder = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(page, false); Place(holder, 0, centreY - 120, 720, 240); holder.SetAsLastSibling();
            var strip = Panel(holder, new Color(band.r, band.g, band.b, .82f)); strip.GetComponent<Image>().raycastTarget = false;
            Place(strip, 0, 70, 720, 140);
            TrickIcon(holder, TrickSuitSprites[suit], Color.white, 310, 0, 100, 96);
            var label = TrickText(holder, Loc.T(text), 20, 104, 680, 74, 54, Color.white);
            label.name = name + ".Text";
            Debug.Log("ReferenceTrick banner=" + text);
            if (MotionInstant) { Destroy(holder.gameObject); return; }
            UiMotion.Pop(holder, 0, .2f);
            StartCoroutine(ShellFadeAway(holder.GetComponent<CanvasGroup>(), seconds, .25f));
        }

        // Floating score text (+10, BAG PENALTY -50 ...): rises and fades.
        private void TrickFloat(Transform parent, string text, Color tint, float x, float y)
        {
            var label = TrickText(parent, text, x - 150, y - 40, 300, 80, 40, tint);
            label.name = "Trick.Float";
            var group = UiMotion.Ensure<CanvasGroup>(label.gameObject);
            if (MotionInstant) { Destroy(label.gameObject); return; }
            var rect = label.rectTransform; Vector2 start = rect.anchoredPosition; int session = _screenSession;
            ReversiDotsTween(session, 0, 1.1f, t =>
            {
                if (rect == null) return;
                rect.anchoredPosition = start + new Vector2(0, 70 * t);
                group.alpha = t < .6f ? 1 : 1 - (t - .6f) / .4f;
            }, () => { if (label != null) Destroy(label.gameObject); });
        }

        // Coin with the position number (HeartsPlayerFrame #Position / score rows).
        private RectTransform TrickCoin(Transform parent, int position, float x, float y, float size)
        {
            var rim = Panel(parent, new Color32(255, 194, 9, 255)); rim.name = "Trick.Coin";
            rim.GetComponent<Image>().sprite = ReviewDisc(); rim.GetComponent<Image>().raycastTarget = false; Place(rim, x, y, size, size);
            var face = Panel(rim, new Color32(255, 211, 23, 255)); face.GetComponent<Image>().sprite = ReviewDisc(); face.GetComponent<Image>().raycastTarget = false;
            Place(face, size * .075f, size * .075f, size * .85f, size * .85f);
            var shadow = TrickText(rim, position.ToString(), 2, 2, size, size, Mathf.RoundToInt(size * .62f), new Color32(70, 48, 48, 54));
            shadow.name = "Trick.CoinShadow";
            var number = TrickText(rim, position.ToString(), 0, 0, size, size, Mathf.RoundToInt(size * .62f), Color.white);
            number.name = "Trick.CoinNumber";
            return rim;
        }

        // Original wide shell button (green / red background, shadow lip).
        private Button TrickButton(Transform parent, string name, string label, Color fill, Color lip, float x, float y, float w, float h, Action action, string icon = null)
        {
            var button = ShellLipButton(parent as RectTransform, name, icon == null ? label : "", fill, lip, x, y, w, h, action, 40);
            if (icon != null)
            {
                var img = TrickIcon(button.transform, icon, Color.white, w * .2f, (h - 5) * .2f, w * .6f, (h - 5) * .6f);
                img.name = name + ".Icon";
            }
            return button;
        }

        // Per-screen state of a trick table (Hearts / Spades).
        private sealed class TrickView
        {
            public int Session;
            public RectTransform Page, Table;
            public Text Header;
            public List<int> Selected = new List<int>();
            public bool ShowLast, InputOpen;
            public int[] Received;
            public int NoticeRound, IntroRound, SelectedBid = -1, DealRound;
            public float DealEnd;
            public Action ClosePopup;
            public Dictionary<int, RectTransform> Cards = new Dictionary<int, RectTransform>();
            public Vector2[] Frames = new Vector2[4];
        }

        // Round deal [D]: FxSettings dealDuration 1.325 s, delayBetweenPlayerDeal
        // 0.015 s, cards leave the Dealer placement (-2.41, -6.54) (below the
        // screen, bottom-left) one at a time round the table and travel with
        // moveCardCurve for moveCardDuration 0.4 s. Seat order left, top, right,
        // you [I]. Cards keep their drawing order (no raise while flying).
        private void TrickDealIn(TrickView v, string prefix, IList<int> hand, int round)
        {
            if (MotionInstant || v == null || v.Table == null || v.DealRound == round) return;
            v.DealRound = round;
            var dealer = TrickAt(-2.41f, -6.54f);
            float last = 0;
            for (int i = 0; i < hand.Count; i++)
            {
                RectTransform view;
                if (!v.Cards.TryGetValue(hand[i], out view) || view == null) continue;
                float delay = (i * 4 + 3) * .015f; last = Mathf.Max(last, delay);
                StartCoroutine(TrickDealRoutine(v, view, dealer, delay));
            }
            for (int seat = 1; seat < 4; seat++)
                for (int i = 0; i < 13; i++)
                {
                    var back = v.Table.Find(prefix + ".Back." + seat + "." + i) as RectTransform;
                    if (back == null) break;
                    float delay = (i * 4 + seat - 1) * .015f; last = Mathf.Max(last, delay);
                    StartCoroutine(TrickDealRoutine(v, back, dealer, delay));
                }
            v.DealEnd = Time.unscaledTime + last + TrickMoveSeconds;
        }

        private System.Collections.IEnumerator TrickDealRoutine(TrickView v, RectTransform card, Vector2 dealer, float delay)
        {
            var to = CardKitTopLeft(card); var s = card.sizeDelta;
            var from = new Vector2(dealer.x - s.x / 2, dealer.y - s.y / 2);
            CardKitMoveTo(card, from);
            float t = 0;
            while (t < delay) { if (card == null || v.Session != _screenSession) yield break; t += CardKitStep(); yield return null; }
            t = 0;
            while (t < TrickMoveSeconds)
            {
                if (card == null || v.Session != _screenSession) yield break;
                t += CardKitStep();
                CardKitMoveTo(card, Vector2.LerpUnclamped(from, to, CardKitDealCurve.Evaluate(Mathf.Clamp01(t / TrickMoveSeconds))));
                yield return null;
            }
            if (card != null) CardKitMoveTo(card, to);
        }

        private void TrickClosePopup(TrickView v)
        {
            if (v == null || v.ClosePopup == null) return;
            var close = v.ClosePopup; v.ClosePopup = null; close();
        }

        private static readonly Color TrickGreen = new Color32(49, 183, 67, 255), TrickGreenLip = new Color32(49, 176, 66, 255);
        private static readonly Color TrickRed = new Color32(211, 106, 96, 255), TrickRedLip = new Color32(200, 97, 88, 255);
    }
}
