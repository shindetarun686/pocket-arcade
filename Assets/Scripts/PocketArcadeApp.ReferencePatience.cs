using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shared pieces of the four patience screens (Solitaire, Freecell, Spider,
    // Spiderette): "move, then re-render" with every card flying from where it
    // was on the previous render (original moveDuration 0.4 s, acceleration
    // curve in the card kit), drop-target lookup, the original refusal toasts
    // and the bottom power-button geometry measured from the prefabs' canvas
    // (800 x 600 reference, match height: 1 canvas unit = ReviewHeight / 600).
    public sealed partial class PocketArcadeApp
    {
        private sealed class PatienceFx
        {
            public Dictionary<int, Vector2> Last = new Dictionary<int, Vector2>(), Next = new Dictionary<int, Vector2>();
            public Dictionary<int, bool> LastFace = new Dictionary<int, bool>(), NextFace = new Dictionary<int, bool>();
            public Dictionary<int, float> Override = new Dictionary<int, float>();
            public Dictionary<int, float> Delay = new Dictionary<int, float>();   // staggered deals (dealStaggerSeconds)
            public Dictionary<int, RectTransform> Views = new Dictionary<int, RectTransform>();
            public float Seconds = .4f;
            public AnimationCurve Curve;                                          // null = Solitaire/Freecell accelerationCurve
            public void Commit()
            {
                Last = Next; LastFace = NextFace; Next = new Dictionary<int, Vector2>(); NextFace = new Dictionary<int, bool>(); Override.Clear(); Delay.Clear();
            }
        }

        // Builds one card at its final place; if it was somewhere else (or face
        // down) on the previous render it flies (and flips) into place.
        private RectTransform PatiencePlace(RectTransform layer, PatienceFx fx, int id, bool faceUp, float x, float y, float w, CardKitBack back)
        {
            var card = CardKitFace(layer, PatienceCard.Suit(id), PatienceCard.Rank(id), faceUp, x, y, w, back);
            var to = new Vector2(x, y); Vector2 from; bool wasUp;
            fx.Next[id] = to; fx.NextFace[id] = faceUp; fx.Views[id] = card;
            if (MotionInstant) return card;
            float delay; if (!fx.Delay.TryGetValue(id, out delay)) delay = 0;
            if (fx.Last.TryGetValue(id, out from) && (from - to).sqrMagnitude > 1)
            {
                float seconds; if (!fx.Override.TryGetValue(id, out seconds)) seconds = fx.Seconds;
                int index = card.GetSiblingIndex();
                CardKitMoveTo(card, from);
                CardKitFly(card, to, seconds, () => { if (card != null) card.SetSiblingIndex(Mathf.Min(index, card.parent.childCount - 1)); }, fx.Curve, delay);
            }
            if (faceUp && fx.LastFace.TryGetValue(id, out wasUp) && !wasUp)
            {
                CardKitSetFaceUp(card, false);
                if (delay > 0) ReversiDotsAfter(_screenSession, delay, () => CardKitFlip(card, true, .24f, null));
                else CardKitFlip(card, true, .24f, null);
            }
            return card;
        }

        // Remembers where an unrendered card (stock, finished pile) sits so it
        // can fly out from there on the next render.
        private static void PatienceVirtual(PatienceFx fx, int id, float x, float y, bool faceUp)
        {
            fx.Next[id] = new Vector2(x, y); fx.NextFace[id] = faceUp;
        }

        // A temporary card that flies from its last place to `to` and vanishes
        // (Spider: completed run moving to the top-left pile).
        private void PatienceGhost(RectTransform layer, PatienceFx fx, int id, Vector2 to, float w, float delay, CardKitBack back)
        {
            Vector2 from;
            if (MotionInstant || !fx.Last.TryGetValue(id, out from)) return;
            var card = CardKitFace(layer, PatienceCard.Suit(id), PatienceCard.Rank(id), true, from.x, from.y, w, back);
            card.GetComponent<Image>().raycastTarget = false; card.name = "Patience.Ghost";
            StartCoroutine(PatienceGhostRoutine(card, to, delay, fx.Curve));
        }

        private IEnumerator PatienceGhostRoutine(RectTransform card, Vector2 to, float delay, AnimationCurve curve)
        {
            float t = 0; while (t < delay) { if (card == null) yield break; t += CardKitStep(); yield return null; }
            if (card == null) yield break;
            CardKitFly(card, to, .35f, () => { if (card != null) Destroy(card.gameObject); }, curve);
        }

        // Index of the centre nearest to `value` within `reach`, or -1.
        private static int PatienceNearest(float value, IList<float> centres, float reach)
        {
            int best = -1; float bestDistance = reach;
            for (int i = 0; i < centres.Count; i++) { float d = Mathf.Abs(centres[i] - value); if (d <= bestDistance) { bestDistance = d; best = i; } }
            return best;
        }

        // Original refusal / help strings (localisation table of the APK).
        private static string PatienceRefusalText(PatienceRefusal reason, bool freecell, bool spider, out string keyword)
        {
            keyword = null;
            switch (reason)
            {
                case PatienceRefusal.OnlyAces:
                    keyword = "Aces";
                    return freecell ? "Only Aces and then ascending numbered cards of the same suit can be placed on these four piles!" : "Only Aces can be placed on an empty top square!";
                case PatienceRefusal.OnlyKings: keyword = "Kings"; return "Only Kings can be placed in empty columns!";
                case PatienceRefusal.AcesToTop: return "Move Aces to the top squares (and then follow with 2,3,4,etc of the same suit). Win by getting all the cards to the top!";
                case PatienceRefusal.Basic:
                    if (spider) return null;
                    return "To move a card onto a column, it needs to have a number one less than the card it is being placed on top of, and be of the opposite (red / black) colour!";
                case PatienceRefusal.NotInOrder:
                    if (spider) return "A move can be made only if the cards being moved are in a descending sequence";
                    return "You can't move this pile, as the cards in it are not in the right order (descending with alternating red/black colours!";
                case PatienceRefusal.PileTooBig: keyword = "extra hard"; return "To move a pile this large, you'd need more free-cells or empty columns to move the individual cards through!\n\nNote - this rule is only enforced in extra hard difficulty.";
                case PatienceRefusal.OnlyOneCard: return "Only one card can be placed in each of these free-cells!";
                case PatienceRefusal.FreeCellsFull: return "All free-cells are already occupied!";
                case PatienceRefusal.FreeCellLocked: keyword = "locked"; return "You can't move a card to this free-cell, as it is locked. If you really want to use this bonus free-cell, then tap it to watch a video ad in order to unlock it!";
                case PatienceRefusal.CantMove: return "This card can't be moved anywhere!";
            }
            return null;
        }

        private void PatienceRefuse(RectTransform page, RectTransform card, PatienceRefusal reason, bool freecell, bool spider)
        {
            Play(Sfx.Bad);
            if (card != null && !MotionInstant) UiMotion.Shake(card);
            string keyword; string text = PatienceRefusalText(reason, freecell, spider, out keyword);
            if (text != null && page != null) ShellToast(page, text, keyword, 2.2f);
        }

        // Bottom power buttons: canvas (x, -222) with button scale `scale`
        // (218-unit circle): returns centre and diameter in page units.
        private Vector3 PatiencePowerSpot(float canvasX, float scale)
        {
            float H = ReviewHeight, k = H / 600f;
            float size = Mathf.Clamp(218 * scale * k, 84, 132);
            float cy = Mathf.Min(H / 2 + 222 * k, H - size / 2 - 52);
            // Horizontal spacing stops growing past the 1612-high reference page:
            // on 21:9 screens the row (Spider: Undo at -97, Add Column at +97)
            // otherwise ran off both edges of the 720-wide page.
            float kx = Mathf.Min(k, 1612f / 600f);
            return new Vector3(360 + canvasX * kx, cy, size);
        }

        // Shrinks a column's spacing so it ends above `bottom`.
        private static void PatienceSteps(int hidden, int up, float top, float bottom, float cardH, ref float hiddenStep, ref float upStep)
        {
            float need = hidden * hiddenStep + Mathf.Max(0, up - 1) * upStep + cardH;
            if (top + need <= bottom || up + hidden <= 1) return;
            float room = bottom - top - cardH;
            float upRoom = room - hidden * hiddenStep;
            if (up > 1 && upRoom > (up - 1) * upStep * .42f) { upStep = upRoom / (up - 1); return; }
            float scale = Mathf.Max(.25f, room / Mathf.Max(1, hidden * hiddenStep + Mathf.Max(0, up - 1) * upStep));
            hiddenStep *= scale; upStep *= scale;
        }

        private RectTransform PatienceLayer(RectTransform page)
        {
            var layer = Panel(page, new Color(0, 0, 0, 0)); layer.name = "Board";
            Place(layer, 0, 0, 720, ReviewHeight); layer.GetComponent<Image>().raycastTarget = false;
            return layer;
        }

        // Shared restart confirmation of the original streak games.
        private void PatienceRestartStreak(string id, Action restart)
        {
            Confirm("Restart game?", Streak(id) > 0 ? "If you restart now, it will count as a loss and end your current win streak!" : "If you restart now, it will count as a loss!",
                () => { Streak(id, false); restart(); });
        }

        // Original win effects [D] (prefab positions, mapped by each screen):
        //  58_SOLITAIRE Win_Effect: gold #FFBF2F square to 4.7 units, life 1.5 s
        //    (opaque to 46 %, gone at 81 %), 7 Stella stars along +-1.96 units, life 1-1.5 s.
        //  109_SPIDER*/Foundation Win_Effect: gold square to 5 units, life 2 s
        //    (opaque to 56 %, gone at 83 %), 5 stars along +-2.2 units, life 0.8-1 s.
        //  93_FREECELL WinEffect: blue #09669A square to 10 x 0.5 = 5 units, life 1.5 s;
        //    Finish: 10 star outlines (RatingStar_Emply) bursting from r 0.36 at
        //    6.45 u/s (limit 1.23 u/s easing to 0, dampen 0.24), 45 deg/s spin,
        //    life 1 s, each leaving white dots (Particle_Street: every 1/2.48 unit,
        //    0.1 unit, alpha 0.67 -> 0 in 0.69 s).
        private void PatienceWinFx(RectTransform layer, string id, float cx, float cy, float unit)
        {
            if (MotionInstant || layer == null) return;
            Play(Sfx.Win);
            if (id == "93_FREECELL")
            {
                CardKitWinSquare(layer, cx, cy, new Color32(9, 102, 154, 255), 5f * unit, 1.5f, .813f, .46f, .81f);
                var outline = Art.ReferenceIcon("RatingStar_Emply"); var dot = ReviewDisc();
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 2 / 10 + .2f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var p = CardKitFxSprite(layer, outline, Color.white, cx + dir.x * .36f * unit, cy - dir.y * .36f * unit, .78f * unit);
                    p.name = "Freecell.WinStar"; p.Life = 1;
                    p.Velocity = dir * 6.45f * unit; p.Limit = 1.23f * unit; p.LimitEnd = .573f; p.Dampen = .24f; p.Spin = 45;
                    p.Size = new AnimationCurve(new Keyframe(0, 0, 1.14f, 1.14f), new Keyframe(.7f, .77f, .03f, .03f));
                    p.AlphaIn = .44f; p.AlphaHold = .44f; p.AlphaOut = 1;
                    p.TrailSprite = dot; p.TrailEvery = unit / 2.48f; p.TrailSize = .1f * unit;
                }
                return;
            }
            if (id.StartsWith("109_"))
            {
                CardKitWinSquare(layer, cx, cy, new Color32(255, 191, 47, 255), 5f * unit, 2f, .762f, .56f, .83f);
                CardKitWinStars(layer, cx, cy, 5, 2.2f, unit, .8f, 1f);
                return;
            }
            CardKitWinSquare(layer, cx, cy, new Color32(255, 191, 47, 255), 4.7f * unit, 1.5f, .813f, .46f, .81f);
            CardKitWinStars(layer, cx, cy, 7, 1.96f, unit, 1f, 1.5f);
        }

        // LastCardTrailEffect (109_SPIDER* trailEffect) [D]: gold sparkles
        // (#FFB900..white, 0.1-0.2 units, life 0.5-1 s, size 0 -> 0.975 at 38 % -> 0)
        // dropped every 1/3.41 unit along a flying card's path.
        private IEnumerator PatienceTrail(RectTransform card, RectTransform layer, float unit, float delay, float seconds)
        {
            int session = _screenSession; float t = 0;
            while (t < delay) { if (card == null || session != _screenSession) yield break; t += CardKitStep(); yield return null; }
            if (card == null) yield break;
            var sprite = Art.ReferenceIcon("Star2"); var random = new System.Random(card.GetInstanceID());
            Vector2 last = card.anchoredPosition; float travelled = 0, every = unit / 3.41f; t = 0;
            while (t < seconds + .05f)
            {
                if (card == null || layer == null || session != _screenSession) yield break;
                t += CardKitStep();
                var now = card.anchoredPosition; travelled += (now - last).magnitude; last = now;
                while (travelled >= every)
                {
                    travelled -= every;
                    float size = (.1f + (float)random.NextDouble() * .1f) * unit * 2.2f;
                    var tint = Color.Lerp(new Color32(255, 185, 0, 255), Color.white, (float)random.NextDouble());
                    var p = CardKitFxSprite(layer, sprite, tint, now.x + ((float)random.NextDouble() - .5f) * card.sizeDelta.x * .6f,
                        -now.y + ((float)random.NextDouble() - .5f) * card.sizeDelta.y * .5f, size);
                    p.name = "Spider.Trail"; p.Life = .5f + (float)random.NextDouble() * .5f; p.Spin = (float)(random.NextDouble() - .5) * 90;
                    p.Size = new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(.38f, .975f, .06f, .06f), new Keyframe(1, 0, -2, -2));
                }
                yield return null;
            }
        }
    }
}
