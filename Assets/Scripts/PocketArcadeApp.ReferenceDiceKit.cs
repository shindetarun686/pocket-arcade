using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shared dice pieces for the Backgammon, Ludo and Yatzy screens
    // (2026-11-27). Everything here is drawn procedurally in Pocket Arcade's own
    // rounded "clay" style - no original sprites, fonts or text. Gameplay
    // timings come from the APK data where it has them (die roll 0.5-0.7 s,
    // BackgammonDice _movementCurve) and are otherwise independent.
    // UI/UX Pro Max checklist applied: chunky rounded plates with a darker
    // under-plate (claymorphism: double shadow, 16-24 px radius), soft press
    // (~0.2 s pop), touch targets >= 96 page units (48 dp on a 360 dp phone)
    // with >= 16 units between controls, disabled controls at 45 % opacity and
    // not interactable, state shown with text/shape as well as colour,
    // reduced motion (MotionInstant / UiMotion.Reduced) = no animation.

    // Pips of one die (3 x 3 grid).
    public sealed class DiceKitFace : MonoBehaviour
    {
        public Image[] Pips;
        public int Value;
        private static readonly int[][] Layout =
        {
            new int[0], new[] { 4 }, new[] { 2, 6 }, new[] { 2, 4, 6 }, new[] { 0, 2, 6, 8 }, new[] { 0, 2, 4, 6, 8 }, new[] { 0, 2, 3, 5, 6, 8 }
        };

        public void Show(int value)
        {
            Value = value < 0 ? 0 : value > 6 ? 6 : value;
            if (Pips == null) return;
            for (int i = 0; i < Pips.Length; i++) if (Pips[i] != null) Pips[i].enabled = Array.IndexOf(Layout[Value], i) >= 0;
        }
    }

    // A filled triangle in rect-normalised coordinates (Backgammon points, Ludo centre).
    public sealed class DiceKitTriangle : MaskableGraphic
    {
        public Vector2 A = new Vector2(0, 0), B = new Vector2(1, .5f), C = new Vector2(0, 1);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            Func<Vector2, Vector2> at = p => new Vector2(r.xMin + p.x * r.width, r.yMin + p.y * r.height);
            vh.AddVert(at(A), color, Vector2.zero); vh.AddVert(at(B), color, Vector2.zero); vh.AddVert(at(C), color, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
        }
    }

    // Gentle breathing scale for "you can move this" highlights (off with reduced motion).
    public sealed class DiceKitPulse : MonoBehaviour
    {
        public float Amount = .08f, Speed = 5f;
        private Vector3 _base;
        private float _t;
        private void Start() { _base = transform.localScale; }
        private void Update()
        {
            if (UiMotion.Reduced) return;
            _t += Time.unscaledDeltaTime;
            transform.localScale = _base * (1 + Amount * (.5f + .5f * Mathf.Sin(_t * Speed)));
        }
    }

    public sealed partial class PocketArcadeApp
    {
        // Pocket Arcade dice palette (own colours).
        private static readonly Color DiceKitIvory = new Color32(250, 244, 230, 255);
        private static readonly Color DiceKitInk = new Color32(38, 28, 40, 255);
        private static readonly Color DiceKitShade = new Color32(0, 0, 0, 56);
        private static readonly Color DiceKitGreen = new Color32(122, 28, 60, 255);
        private static readonly Color DiceKitGreenDark = new Color32(84, 20, 42, 255);
        private static readonly Color DiceKitSlate = new Color32(108, 96, 110, 255);
        // BackgammonDice _movementCurve [D]: (-0.004, 0.129, 1.239) (0.716, 0.936, 0.673) (1, 1, 0).
        private static readonly float[] DiceKitThrowCurve = { -.004f, .129f, 1.239f, 1.239f, .716f, .936f, .673f, .673f, 1, 1, 0, 0 };

        private static Color DiceKitDarker(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

        private static Image DiceKitDisc(Transform parent, string name, Color color, float cx, float cy, float d)
        {
            var rect = Panel(parent, color); rect.name = name;
            var image = rect.GetComponent<Image>(); image.sprite = ReviewDisc(); image.raycastTarget = false;
            PlaceCentered(rect, cx - d / 2, cy - d / 2, d, d);
            return image;
        }

        private static Image DiceKitPlate(Transform parent, string name, Color color, float x, float y, float w, float h, float radius)
        {
            var rect = Panel(parent, color); rect.name = name;
            ReviewPlate(rect, color, radius); rect.GetComponent<Image>().raycastTarget = false;
            Place(rect, x, y, w, h);
            return rect.GetComponent<Image>();
        }

        private static DiceKitTriangle DiceKitTri(Transform parent, string name, Color color, float x, float y, float w, float h, Vector2 a, Vector2 b, Vector2 c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(DiceKitTriangle));
            go.transform.SetParent(parent, false);
            var tri = go.GetComponent<DiceKitTriangle>(); tri.color = color; tri.raycastTarget = false; tri.A = a; tri.B = b; tri.C = c;
            Place(tri.rectTransform, x, y, w, h);
            return tri;
        }

        // One die centred at (cx, cy): soft drop shadow, darker body edge,
        // lighter face, pips. Returns the centred holder (rotate / scale it).
        private RectTransform DiceKitDie(Transform parent, string name, float cx, float cy, float size, Color body, Color pip, int value)
        {
            var holder = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); PlaceCentered(holder, cx - size / 2, cy - size / 2, size, size);
            float r = size * .22f;
            DiceKitPlate(holder, "Shadow", DiceKitShade, size * .03f, size * .09f, size, size, r);
            DiceKitPlate(holder, "Edge", DiceKitDarker(body, .82f), 0, size * .04f, size, size * .96f, r);
            var face = DiceKitPlate(holder, "Body", body, 0, 0, size, size * .9f, r);
            DiceKitPlate(holder, "Shine", new Color(1, 1, 1, .35f), size * .14f, size * .07f, size * .45f, size * .1f, size * .05f);
            var pips = new Image[9];
            float step = size * .26f, d = size * .19f;
            for (int i = 0; i < 9; i++)
            {
                float px = size / 2 + (i % 3 - 1) * step, py = size * .45f + (i / 3 - 1) * step;
                pips[i] = DiceKitDisc(face.transform, "Pip." + i, pip, px, py, d);
            }
            var view = holder.gameObject.AddComponent<DiceKitFace>(); view.Pips = pips; view.Show(value);
            return holder;
        }

        private static void DiceKitShow(RectTransform die, int value)
        {
            if (die == null) return;
            var face = die.GetComponent<DiceKitFace>(); if (face != null) face.Show(value);
        }

        private static void DiceKitTint(RectTransform die, Color body)
        {
            if (die == null) return;
            var edge = die.Find("Edge"); if (edge != null) edge.GetComponent<Image>().color = DiceKitDarker(body, .82f);
            var face = die.Find("Body"); if (face != null) face.GetComponent<Image>().color = body;
        }

        // Tumbling throw from `from` to `to` (page px, y down) over `duration`
        // along the APK throw curve: random faces while it spins, then it settles
        // on `value` with a small pop. MotionInstant: lands at once.
        private void DiceKitRoll(int session, RectTransform die, int value, Vector2 from, Vector2 to, float duration, float delay, Action landed)
        {
            if (die == null) { if (landed != null) landed(); return; }
            Action settle = () =>
            {
                if (die == null) return;
                die.anchoredPosition = new Vector2(to.x, -to.y); die.localRotation = Quaternion.identity; die.localScale = Vector3.one;
                DiceKitShow(die, value);
            };
            if (MotionInstant) { settle(); if (landed != null) landed(); return; }
            var rng = new System.Random(value * 7919 + die.GetInstanceID());
            float spin = (rng.Next(2) == 0 ? -1 : 1) * (540 + rng.Next(360));
            float lastSwap = -1;
            VersusAnimate(session, delay, duration, t =>
            {
                if (die == null) return;
                float e = Mathf.Clamp01(VersusFxParticle.Hermite(DiceKitThrowCurve, t));
                Vector2 p = Vector2.Lerp(from, to, e);
                float hop = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.15f)) * 26 * (1 - t);
                die.anchoredPosition = new Vector2(p.x, -(p.y - hop));
                die.localRotation = Quaternion.Euler(0, 0, spin * (1 - e));
                die.localScale = Vector3.one * (1 + .18f * Mathf.Sin(Mathf.PI * t));
                if (t < .85f && t - lastSwap > .07f) { lastSwap = t; DiceKitShow(die, 1 + rng.Next(6)); }
            }, () =>
            {
                settle();
                if (die != null) UiMotion.Pop(die, 0, .18f);
                if (landed != null) landed();
            });
        }

        // Rounded pill button with a darker under-plate (pressed look) and a white label.
        private Button DiceKitPill(Transform parent, string name, string label, Color fill, float x, float y, float w, float h, Action action)
        {
            var holder = new GameObject(name + ".Holder", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); Place(holder, x, y, w, h + 8);
            DiceKitPlate(holder, "Under", DiceKitDarker(fill, .78f), 0, 8, w, h, h / 2);
            var button = ReviewButton(holder, name, "", fill, () => { if (action != null) action(); }, 0, 0, w, h);
            ReviewPlate(button.GetComponent<RectTransform>(), fill, h / 2);
            button.transition = Selectable.Transition.None;
            GrapeGloss(button, h / 2);
            var text = ReviewText(button.transform, Loc.T(label), 0, 0, w, h, Mathf.RoundToInt(h * .42f), Color.white);
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; text.name = "Label";
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 18; text.resizeTextMaxSize = Mathf.RoundToInt(h * .42f);
            return button;
        }

        private static void DiceKitSetLabel(Button button, string label)
        {
            if (button == null) return;
            var text = button.transform.Find("Label"); if (text != null) text.GetComponent<Text>().text = Loc.T(label);
        }

        // Disabled = 45 % opacity and not interactable; hidden = gone.
        private static void DiceKitEnable(Button button, bool enabled, bool visible = true)
        {
            if (button == null) return;
            button.interactable = enabled;
            var group = button.transform.parent != null ? button.transform.parent.GetComponent<CanvasGroup>() : null;
            if (group != null) { group.alpha = !visible ? 0 : enabled ? 1 : .45f; group.blocksRaycasts = visible && enabled; }
        }

        // Recolours a DiceKitPill (face + under-plate), e.g. seat colour / grey
        // "inactive" state as the APK buttons swap their GameRed / Gray plates.
        private static void DiceKitRecolor(Button button, Color fill)
        {
            if (button == null) return;
            button.image.color = fill;
            var under = button.transform.parent != null ? button.transform.parent.Find("Under") : null;
            if (under != null) under.GetComponent<Image>().color = DiceKitDarker(fill, .78f);
        }

        // Visible-but-inactive controls drawn grey at full opacity (APK "Gray"
        // button state) instead of the 45 % fade; still not interactable.
        private static readonly Color DiceKitGrey = new Color32(196, 188, 182, 255);
        private static void DiceKitState(Button button, bool enabled, Color onColor, bool visible = true)
        {
            if (button == null) return;
            DiceKitEnable(button, enabled, visible);
            DiceKitRecolor(button, enabled ? onColor : DiceKitGrey);
            var group = button.transform.parent != null ? button.transform.parent.GetComponent<CanvasGroup>() : null;
            if (group != null && visible) group.alpha = 1;
        }

        // Round icon button drawn with our own glyphs (undo, restart, check, ...).
        private Button DiceKitIcon(Transform parent, string name, string glyph, float cx, float cy, float size, Color fill, Color ink, Action action)
        {
            var holder = new GameObject(name + ".Holder", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); PlaceCentered(holder, cx - size / 2, cy - size / 2, size, size + 7);
            var under = DiceKitDisc(holder, "Under", DiceKitDarker(fill, .78f), size / 2, size / 2 + 7, size);
            under.rectTransform.anchorMin = under.rectTransform.anchorMax = new Vector2(0, 1);
            var button = ReviewButton(holder, name, "", fill, () => { if (action != null) action(); }, 0, 0, size, size);
            button.image.sprite = ReviewDisc(); button.image.type = Image.Type.Simple; button.transition = Selectable.Transition.None;
            var icon = Glyph(button.transform, glyph, ink, size * .24f, size * .24f, size * .52f, size * .52f);
            icon.Weight = size * .07f;
            return button;
        }

        // Burst of our own four-point stars and dots (capture / bonus / home).
        private void DiceKitBurst(RectTransform layer, Vector2 centre, Color color, int count, float radius)
        {
            if (MotionInstant || layer == null) return;
            var rng = new System.Random(Environment.TickCount);
            for (int k = 0; k < count; k++)
            {
                float a = (float)(rng.NextDouble() * Math.PI * 2), speed = radius * (2.2f + (float)rng.NextDouble() * 1.8f);
                bool star = k % 2 == 0;
                float size = radius * (star ? .5f : .22f) * (.7f + (float)rng.NextDouble() * .6f);
                var fx = star ? NutsFxStar(layer, k % 4 == 0 ? Color.white : color, centre.x, centre.y, size)
                    : NutsFxImage(layer, ReviewDisc(), Color.white, centre.x, centre.y, size, size);
                var p = fx.gameObject.AddComponent<VersusFxParticle>();
                p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed; p.Life = .55f + (float)rng.NextDouble() * .3f;
                p.SpeedLimit = speed * .4f; p.LimitKeys = new[] { 0, 1, 0, 0, .5f, 0, 0, 0 }; p.Dampen = .25f;
                p.SizeKeys = new[] { 0, .2f, 4, 4, .25f, 1, 0, 0, 1, 0, -2, -2 }; p.AlphaKeys = new[] { 0, 1, .6f, 1, 1, 0 };
                p.Spin = star ? 180 : 0;
            }
            var ring = NutsFxImage(layer, ReviewDisc(), new Color(color.r, color.g, color.b, .5f), centre.x, centre.y, radius * 2, radius * 2);
            var g = ring.gameObject.AddComponent<VersusFxParticle>();
            g.Life = .35f; g.SizeKeys = new[] { 0, .3f, 3, 3, 1, 1.3f, 0, 0 }; g.AlphaKeys = new[] { 0, .8f, 1, 0 };
        }

        // Short message pill (own wording) that rises in, holds and fades.
        private RectTransform DiceKitToast(RectTransform page, string name, string text, float y, float hold)
        {
            var old = page.Find(name); if (old != null) Destroy(old.gameObject);
            var toast = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            toast.SetParent(page, false); Place(toast, 60, y, 600, 104); toast.SetAsLastSibling();
            DiceKitPlate(toast, "Box", new Color(.11f, .12f, .15f, .9f), 0, 0, 600, 104, 30);
            var label = ReviewText(toast, Loc.T(text), 24, 8, 552, 88, 32, Color.white);
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "Text";
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 20; label.resizeTextMaxSize = 32;
            toast.GetComponent<CanvasGroup>().blocksRaycasts = false;
            Debug.Log("DiceKit toast " + name + " \"" + text + "\"");
            int session = _screenSession;
            if (MotionInstant) { Destroy(toast.gameObject, hold); return toast; }
            UiMotion.Slide(toast, new Vector2(0, -40), .3f); UiMotion.Fade(toast, .3f);
            VersusFade(session, toast.GetComponent<CanvasGroup>(), 0, .3f, .3f + hold, true);
            return toast;
        }

        // "Your turn" arc that never blocks taps on the controls beneath it.
        private void DiceKitTurnArc(int session, RectTransform page)
        {
            var arc = VersusYourTurn(session, page, VersusArcCoral, .13f, false);
            if (arc == null) return;
            var group = UiMotion.Ensure<CanvasGroup>(arc.gameObject); group.blocksRaycasts = false; group.interactable = false;
            foreach (var g in arc.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        // Moves a piece along page-space waypoints with a small hop per leg.
        // pulse: extra scale at the top of each hop (Ludo's APK Piece has none).
        private void DiceKitHop(int session, RectTransform piece, IList<Vector2> path, float perLeg, float lift, Action<int> legDone, Action done, float pulse = .12f)
        {
            if (piece == null || path == null || path.Count == 0) { if (done != null) done(); return; }
            if (MotionInstant)
            {
                var last = path[path.Count - 1]; piece.anchoredPosition = new Vector2(last.x, -last.y);
                if (legDone != null) for (int i = 0; i < path.Count; i++) legDone(i);
                if (done != null) done(); return;
            }
            Vector2 start = new Vector2(piece.anchoredPosition.x, -piece.anchoredPosition.y);
            for (int i = 0; i < path.Count; i++)
            {
                int leg = i; Vector2 a = i == 0 ? start : path[i - 1], b = path[i];
                VersusAnimate(session, i * perLeg, perLeg, t =>
                {
                    if (piece == null) return;
                    if (t <= 0.0001f) piece.SetAsLastSibling();
                    float e = 1 - (1 - t) * (1 - t);
                    Vector2 p = Vector2.Lerp(a, b, e);
                    piece.anchoredPosition = new Vector2(p.x, -(p.y - lift * Mathf.Sin(Mathf.PI * t)));
                    piece.localScale = Vector3.one * (1 + pulse * Mathf.Sin(Mathf.PI * t));
                }, () => { if (piece != null) piece.localScale = Vector3.one; if (legDone != null) legDone(leg); if (leg == path.Count - 1 && done != null) done(); });
            }
        }
    }
}
