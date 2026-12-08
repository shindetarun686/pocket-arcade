using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Pointer down / drag / up in the local space of a chosen rect (4 in a Row:
    // drag the preview disc, release to drop it).
    public sealed class VersusPointerInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<Vector2> Pressed, Dragged, Released;
        public RectTransform Space;

        private bool Local(PointerEventData data, out Vector2 local)
        {
            var rect = Space != null ? Space : (RectTransform)transform;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out local);
        }

        public void OnPointerDown(PointerEventData data) { Vector2 p; if (Pressed != null && Local(data, out p)) Pressed(p); }
        public void OnDrag(PointerEventData data) { Vector2 p; if (Dragged != null && Local(data, out p)) Dragged(p); }
        public void OnPointerUp(PointerEventData data) { Vector2 p; if (Released != null && Local(data, out p)) Released(p); }
    }

    // UI particle driven like a Unity ParticleSystem particle so the decoded
    // APK modules (Darts hit bursts, Mancala capture / free-move effects) can be
    // reproduced with their own numbers: Hermite key arrays
    // {t, value, inSlope, outSlope, ...} for size over life and the
    // clamp-velocity limit, linear {t, alpha, ...} pairs for alpha over life,
    // limit-velocity dampening per 1/60 s, spin, optional alignment to the
    // velocity (stretched billboards). Position units are the anchored units of
    // a top-left anchored parent (y up). Destroys itself at the end of its life.
    public sealed class VersusFxParticle : MonoBehaviour
    {
        public Vector2 Velocity;
        public float Life = 1, Delay, Spin, SpeedLimit, Dampen, Gravity, StartAlpha = 1;
        public float[] SizeKeys, AlphaKeys, LimitKeys;
        public bool AlignToVelocity;
        private RectTransform _rect;
        private Graphic _graphic;
        private Vector3 _scale;
        private float _age;

        public static float Hermite(float[] keys, float t)
        {
            if (keys == null || keys.Length < 4) return 1;
            if (t <= keys[0]) return keys[1];
            for (int i = 0; i + 7 < keys.Length; i += 4)
            {
                float t0 = keys[i], t1 = keys[i + 4];
                if (t > t1) continue;
                float dt = t1 - t0, s = dt > 0 ? (t - t0) / dt : 1, s2 = s * s, s3 = s2 * s;
                return (2 * s3 - 3 * s2 + 1) * keys[i + 1] + (s3 - 2 * s2 + s) * dt * keys[i + 3]
                    + (-2 * s3 + 3 * s2) * keys[i + 5] + (s3 - s2) * dt * keys[i + 6];
            }
            return keys[keys.Length - 3];
        }

        public static float Linear(float[] pairs, float t)
        {
            if (pairs == null || pairs.Length < 2) return 1;
            if (t <= pairs[0]) return pairs[1];
            for (int i = 0; i + 3 < pairs.Length; i += 2)
                if (t <= pairs[i + 2])
                {
                    float span = pairs[i + 2] - pairs[i];
                    return Mathf.Lerp(pairs[i + 1], pairs[i + 3], span > 0 ? (t - pairs[i]) / span : 1);
                }
            return pairs[pairs.Length - 1];
        }

        private void Start()
        {
            _rect = (RectTransform)transform;
            _graphic = GetComponent<Graphic>();
            _scale = _rect.localScale;
            Apply();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Delay > 0) { Delay -= dt; Apply(); return; }
            _age += dt;
            if (_age >= Life) { Destroy(gameObject); return; }
            float u = _age / Life;
            Velocity.y -= Gravity * dt;
            if (SpeedLimit > 0)
            {
                float limit = SpeedLimit * Mathf.Max(0, LimitKeys != null ? Hermite(LimitKeys, u) : 1), speed = Velocity.magnitude;
                if (speed > limit && speed > 0)
                {
                    float kept = limit + (speed - limit) * Mathf.Pow(1 - Mathf.Clamp01(Dampen), dt * 60);
                    Velocity *= kept / speed;
                }
            }
            _rect.anchoredPosition += Velocity * dt;
            if (AlignToVelocity && Velocity.sqrMagnitude > .01f) _rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg);
            else if (Spin != 0) _rect.localRotation = Quaternion.Euler(0, 0, _rect.localEulerAngles.z + Spin * dt);
            Apply();
        }

        private void Apply()
        {
            float u = Delay > 0 ? 0 : Mathf.Clamp01(_age / Mathf.Max(.001f, Life));
            if (_rect != null) _rect.localScale = _scale * Mathf.Max(0, SizeKeys != null ? Hermite(SizeKeys, u) : 1);
            if (_graphic == null) return;
            var tint = _graphic.color;
            tint.a = Delay > 0 ? 0 : StartAlpha * Mathf.Clamp01(AlphaKeys != null ? Linear(AlphaKeys, u) : 1);
            _graphic.color = tint;
        }
    }

    // Versus pieces shared by the recording-matched Tic Tac Toe, 4 in a Row and
    // Memory screens (specs-20261124/4_TRIS.md, 44_CONNECT4.md, 49_MEMORY.md,
    // shared-screens.md (e)3). It builds on the shell helpers (ShellVersusBar,
    // ShellYourTurn, ShellBotThinking) and only corrects their measured
    // geometry/timing; the round-end screen follows the APK shell texts
    // ("You win!" / "You lost!" / "Draw" / "RED WINS!" / "BLUE WINS!") in the
    // style of the recorded LEVEL FAILED screen (round end itself unobserved).
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color VersusPlayerPage = new Color32(244, 151, 120, 255);   // #F49778
        private static readonly Color VersusBotPage = new Color32(97, 172, 212, 255);       // #61ACD4
        private static readonly Color VersusRed = new Color32(252, 95, 88, 255);            // #FC5F58
        private static readonly Color VersusArcCoral = new Color32(228, 126, 98, 255);      // #E47E62
        // Friend mode: APK shell TurnBlue/Sfondo #479ABE (TurnRed/Sfondo #E2805F).
        private static readonly Color VersusArcBlue = new Color32(71, 154, 190, 255);
        // APK shell canvas units -> 720-wide page px (arc 210 u = 564 px recorded).
        private const float VersusUnit = 2.69f;
        // #1E2730 at ~57 %: reads #3B6170 over the blue page (recorded pill).
        private static readonly Color VersusPillOnPage = new Color(30 / 255f, 39 / 255f, 48 / 255f, .57f);
        private readonly Dictionary<Graphic, int> _versusBlendTokens = new Dictionary<Graphic, int>();

        // step(0..1) over duration after delay. MotionInstant: final state now.
        private void VersusAnimate(int session, float delay, float duration, Action<float> step, Action done)
        {
            if (MotionInstant) { if (step != null) step(1); if (done != null) done(); return; }
            StartCoroutine(VersusAnimateRoutine(session, delay, duration, step, done));
        }

        private IEnumerator VersusAnimateRoutine(int session, float delay, float duration, Action<float> step, Action done)
        {
            float time = 0;
            while (time < delay) { yield return null; if (session != _screenSession) yield break; time += Time.unscaledDeltaTime; }
            if (step != null) step(0);
            time = 0;
            while (time < duration)
            {
                yield return null;
                if (session != _screenSession) yield break;
                time += Time.unscaledDeltaTime;
                if (step != null) step(Mathf.Clamp01(time / duration));
            }
            if (session != _screenSession) yield break;
            if (step != null) step(1);
            if (done != null) done();
        }

        private void VersusAfter(int session, float delay, Action done) { VersusAnimate(session, delay, 0, null, done); }

        // Linear RGB blend of a page colour; a newer blend cancels an older one.
        private void VersusBlend(int session, Graphic target, Color to, float duration, float delay = 0)
        {
            if (target == null) return;
            int token; _versusBlendTokens.TryGetValue(target, out token); token++; _versusBlendTokens[target] = token;
            if (MotionInstant) { target.color = to; return; }
            Color from = target.color; bool started = false;
            VersusAnimate(session, delay, duration, t =>
            {
                int current;
                if (target == null || !_versusBlendTokens.TryGetValue(target, out current) || current != token) return;
                if (!started) { from = target.color; started = true; }
                target.color = Color.Lerp(from, to, t);
            }, null);
        }

        private void VersusFade(int session, CanvasGroup group, float to, float duration, float delay, bool destroyAtEnd)
        {
            if (group == null) return;
            if (MotionInstant) { group.alpha = to; if (destroyAtEnd) { group.gameObject.SetActive(false); Destroy(group.gameObject); } return; }
            float from = group.alpha; bool started = false;
            VersusAnimate(session, delay, duration, t =>
            {
                if (group == null) return;
                if (!started) { from = group.alpha; started = true; }
                group.alpha = Mathf.Lerp(from, to, t);
            }, () => { if (destroyAtEnd && group != null) Destroy(group.gameObject); });
        }

        private RectTransform VersusLayer(Transform parent, string name)
        {
            var layer = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false); Place(layer, 0, 0, 720, ReviewHeight);
            return layer;
        }

        private Image VersusPagePaint(RectTransform page, string name, Color color)
        {
            var paint = Panel(page, color); paint.name = name;
            Place(paint, 0, 0, 720, ReviewHeight);
            var image = paint.GetComponent<Image>(); image.raycastTarget = false;
            // The pattern and light of GrapeBackdrop belong on top of this flat colour, not under it.
            var backdrop = page.Find("Grape.Backdrop");
            if (backdrop != null) backdrop.SetSiblingIndex(paint.GetSiblingIndex());
            return image;
        }

        // Score bar (ShellVersusBar) plus the centre tab rising to y 113 and the
        // measured name/score centres (x 252 and 468; recordings f437 / f224).
        private Text[] VersusScoreBar(RectTransform page, string tier, int left, int right, string leftName, string rightName)
        {
            // The shared ShellVersusBar now draws the centre tab and the measured
            // 252 / 468 centres itself (parity pass 2026-11-26).
            var scores = ShellVersusBar(page, tier, left, right, leftName, rightName);
            return scores;
        }

        // "Your turn" arc (ShellYourTurn) with the recorded geometry: circle
        // centre (360, H-20) r 282-288, text cap ~57 at y 1492-1556, growing from
        // the bottom centre in 0.2 s (ease-out). The shell's 0.62 s hold and fade
        // still apply. fill: #E47E62 (Tic Tac Toe / 4 in a Row), #EC845D (Memory).
        // top: friend mode BLUE seat. The APK shell's TurnBlue / TurnBlueSmall
        // roots are rotated 180 degrees (TurnRed is not), so BLUE's "Your turn"
        // arc faces the player across the table from the top edge.
        private RectTransform VersusYourTurn(int session, RectTransform page, Color fill, float grow = .2f, bool top = false)
        {
            VersusDropTurnArc(session, page, 0);
            ShellYourTurn(page);
            var arc = page.Find("Shell.YourTurn") as RectTransform;
            if (arc == null) return null;
            arc.name = "Versus.YourTurn";
            foreach (var motion in arc.GetComponents<UiMotion>()) { motion.enabled = false; Destroy(motion); }
            PlaceCentered(arc, 78, top ? 20 - 282 : ReviewHeight - 302, 564, 564);
            if (top) arc.localRotation = Quaternion.Euler(0, 0, 180);
            var images = arc.GetComponentsInChildren<Image>();
            if (images.Length > 1) images[1].color = fill;
            var label = arc.GetComponentInChildren<Text>();
            if (label != null) { label.fontSize = 80; Place(label.rectTransform, 0, 160, 576, 120); label.alignment = TextAnchor.MiddleCenter; }
            // The shell grow coroutine sets the group alpha to 0 on its first
            // frame and then stops (renamed arc), so this grow owns the alpha:
            // the fill fades in with the growth (recorded 5.12-5.335 s) and is
            // fully visible through the hold until the shell fade (0.8 s).
            var group = arc.GetComponent<CanvasGroup>();
            if (MotionInstant) { if (group != null) group.alpha = 1; return arc; }
            if (group != null) group.alpha = 0;
            arc.localScale = new Vector3(.05f, .05f, 1);
            arc.anchoredPosition = new Vector2(360, top ? -1 : -(ReviewHeight - 1));
            VersusAnimate(session, 0, grow, t =>
            {
                if (arc == null) return;
                float s = Mathf.Lerp(.05f, 1, 1 - (1 - t) * (1 - t));
                arc.localScale = new Vector3(s, s, 1);
                arc.anchoredPosition = new Vector2(360, top ? -20 * s : -(ReviewHeight - 20 * s));
                if (group != null) group.alpha = Mathf.Clamp01(t * 1.6f);
            }, () => { if (group != null && arc != null && arc.name == "Versus.YourTurn") group.alpha = 1; });
            return arc;
        }

        // ---- PLAY VS. FRIEND layout (APK shell PvPLayout / GameScorePvP) ----
        // In the APK the friend game has its own layout instead of the top bar:
        // a 60 u white disc centred on the LEFT screen edge holding the two
        // scores turned 90 degrees (red #FF5F57 below, blue #00C2F0 above, a
        // #424952 dot between them) and a 60 u white "EXIT" disc centred on the
        // RIGHT edge. GameInfo pvpScorePosition / pvpExitPosition pick top (0),
        // middle (1) or bottom (2) anchors 50 u from the edge (Tic Tac Toe 1/1,
        // the other duel games 2/0). [D]/[F]; that the top bar is hidden while
        // this layout shows is inferred (the layout carries its own exit).
        // The exit keeps the test name <prefix>.Back. Returns {red, blue}.
        private Text[] VersusFriendHud(RectTransform page, string prefix, int scorePosition, int exitPosition, int red, int blue, Action exit)
        {
            float u = VersusUnit, disc = 60 * u;
            Func<int, float> anchorY = position => position == 0 ? 50 * u : position == 1 ? ReviewHeight / 2 : ReviewHeight - 50 * u;
            float sy = anchorY(scorePosition), ey = anchorY(exitPosition);
            var holder = new GameObject(prefix + ".FriendScore", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(page, false); Place(holder, 0, 0, 720, ReviewHeight);
            var plate = Panel(holder, Color.white); plate.name = prefix + ".FriendScore.Disc";
            plate.GetComponent<Image>().sprite = ReviewDisc(); plate.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(plate, -disc / 2, sy - disc / 2, disc, disc);
            var dot = Panel(holder, new Color32(66, 73, 82, 255)); dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(dot, 11.1f * u - 6.7f, sy - 6.7f, 13.4f, 13.4f);
            var scores = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                // PlayerScore (red) at (11.5, -15) u, BotScore (blue) at (11.5, +15) u, both rotated +90.
                float y = sy + (i == 0 ? 15 : -15) * u;
                var text = ReviewText(holder, (i == 0 ? red : blue).ToString(), 0, 0, 20 * u, 20 * u, Mathf.RoundToInt(12.5f * u),
                    i == 0 ? (Color)new Color32(255, 95, 87, 255) : (Color)new Color32(0, 194, 240, 255));
                text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
                text.resizeTextForBestFit = true; text.resizeTextMinSize = 16; text.resizeTextMaxSize = Mathf.RoundToInt(12.5f * u);
                PlaceCentered(text.rectTransform, 11.5f * u - 10 * u, y - 10 * u, 20 * u, 20 * u);
                text.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                text.name = prefix + (i == 0 ? ".FriendScore.Red" : ".FriendScore.Blue");
                scores[i] = text;
            }
            var button = ReviewButton(page, prefix + ".Back", "", Color.white, () => { if (exit != null) exit(); }, 720 - disc / 2, ey - disc / 2, disc, disc);
            button.image.sprite = ReviewDisc(); button.image.type = Image.Type.Simple;
            button.transition = Selectable.Transition.None;
            var word = ReviewText(button.transform, Loc.T("EXIT"), 0, 0, 51.1f * u, 21.9f * u, Mathf.RoundToInt(12.5f * u), new Color32(66, 73, 82, 255));
            word.alignment = TextAnchor.MiddleCenter; word.raycastTarget = false;
            word.resizeTextForBestFit = true; word.resizeTextMinSize = Mathf.RoundToInt(9.5f * u); word.resizeTextMaxSize = Mathf.RoundToInt(12.5f * u);
            PlaceCentered(word.rectTransform, disc / 2 - 9.7f * u - 25.55f * u, disc / 2 + .3f * u - 10.95f * u, 51.1f * u, 21.9f * u);
            word.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            return scores;
        }

        // Shell confirmation popup in the recorded Dots and Boxes style (APK
        // RestartPopup / ConfirmClosePopup: #332A3A @ 95 %, gold #FFBF2F title,
        // white body, NO / YES). Names <prefix>.Confirm, .ConfirmNo, .ConfirmYes.
        private void VersusConfirm(string prefix, string title, string body, Action yes)
        {
            var existing = _root.Find(prefix + ".Confirm"); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, new Color32(51, 42, 58, 242)); overlay.name = prefix + ".Confirm";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject(prefix + ".Confirm.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float shift = (ReviewHeight - 1612) * .35f;
            var heading = ReviewText(layer, Loc.T(title), 20, 386 + shift, 680, 112, 84, new Color32(255, 191, 47, 255));
            heading.alignment = TextAnchor.MiddleCenter; heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 40; heading.resizeTextMaxSize = 84;
            var detail = ReviewText(layer, Loc.T(body), 36, 760 + shift, 648, 176, 44, Color.white);
            detail.alignment = TextAnchor.MiddleCenter;
            var previousBack = _back;
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
            ShellLipButton(layer, prefix + ".ConfirmNo", "NO", new Color32(212, 104, 96, 255), new Color32(188, 86, 80, 255), 84, 1068 + shift, 259, 121, close, 46);
            ShellLipButton(layer, prefix + ".ConfirmYes", "YES", new Color32(145, 88, 155, 255), new Color32(122, 70, 132, 255), 377, 1068 + shift, 259, 121, () => { close(); yes(); }, 46);
            _back = close;
            Debug.Log("ReferenceVersus confirm=" + prefix + " title=" + title);
            if (!MotionInstant) UiMotion.Fade(overlay, .13f);
        }

        // The arc fades at once when the player acts (Memory 6.05-6.33 s).
        private void VersusDropTurnArc(int session, RectTransform page, float fade)
        {
            for (int i = page.childCount - 1; i >= 0; i--)
            {
                var child = page.GetChild(i) as RectTransform;
                if (child == null || child.name != "Versus.YourTurn") continue;
                if (MotionInstant || fade <= 0) { child.gameObject.SetActive(false); Destroy(child.gameObject); continue; }
                // Hand the visuals to a new holder so the shell timer stops driving them.
                var holder = new GameObject("Versus.YourTurn.Leaving", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                holder.SetParent(page, false); holder.SetSiblingIndex(child.GetSiblingIndex());
                holder.anchorMin = child.anchorMin; holder.anchorMax = child.anchorMax; holder.pivot = child.pivot;
                holder.anchoredPosition = child.anchoredPosition; holder.sizeDelta = child.sizeDelta; holder.localScale = child.localScale;
                var oldGroup = child.GetComponent<CanvasGroup>();
                var group = holder.GetComponent<CanvasGroup>(); group.alpha = oldGroup != null ? oldGroup.alpha : 1;
                while (child.childCount > 0) child.GetChild(0).SetParent(holder, false);
                child.gameObject.SetActive(false); Destroy(child.gameObject);
                VersusFade(session, group, 0, fade, 0, true);
            }
        }

        // "Bot thinking" pill (ShellBotThinking) with an alpha fade instead of the
        // pop, the per-game fill and the recorded text size (cap 40-42).
        private RectTransform VersusBotThinking(int session, RectTransform page, Color fill, float fadeIn, float delay)
        {
            var box = ShellBotThinking(page);
            box.name = "Versus.BotThinking";
            foreach (var motion in box.GetComponents<UiMotion>()) { motion.enabled = false; Destroy(motion); }
            box.localScale = Vector3.one;
            box.GetComponent<Image>().color = fill;
            var label = box.GetComponentInChildren<Text>();
            if (label != null) { label.fontSize = 55; Place(label.rectTransform, 0, 24, 554, 92); }
            var group = UiMotion.Ensure<CanvasGroup>(box.gameObject);
            if (!MotionInstant) { group.alpha = 0; VersusFade(session, group, 1, fadeIn, delay, false); }
            return box;
        }

        private void VersusEndThinking(int session, RectTransform box, float fade, float delay)
        {
            if (box == null) return;
            box.name = "Versus.BotThinking.Leaving";
            VersusFade(session, UiMotion.Ensure<CanvasGroup>(box.gameObject), 0, fade, delay, true);
        }

        // ---- Tic Tac Toe / 4 in a Row saves (existing DuelSave, key kept) ----

        private DuelSave VersusLoadDuel(string key, string id, DuelBoard board, int newHumanPlayer)
        {
            var save = SaveStore.Load<DuelSave>(key);
            if (save == null || save.version != 1) { save = new DuelSave(); save.humanPlayer = newHumanPlayer; }
            save.strength = ReferenceDifficultyFor(id);
            save.humanPlayer = save.humanPlayer == 2 ? 2 : 1;
            save.playerOneWins = Mathf.Max(0, save.playerOneWins);
            save.playerTwoWins = Mathf.Max(0, save.playerTwoWins);
            save.draws = Mathf.Max(0, save.draws);
            try { if (save.moves != null) board.RestoreMoves(save.moves); }
            catch (ArgumentException) { board.Reset(); save.gameCounted = false; }
            if (board.Result != 0)
            {
                // A finished round left on its result screen: count it, then deal a new one.
                VersusCountDuel(key, save, board);
                VersusNextRound(key, save, board);
            }
            save.gameCounted = false;
            save.moves = board.ExportMoves();
            SaveStore.Write(key, save);
            return save;
        }

        private static string VersusStem(string key) { return key.EndsWith(".v1", StringComparison.Ordinal) ? key.Substring(0, key.Length - 3) : key; }

        // Left/right totals shown in the bar: YOU/BOT wins against the bot, RED/BLUE wins between friends.
        private static int[] VersusTotals(string key, DuelSave save)
        {
            if (!save.vsComputer) return new[] { save.playerOneWins, save.playerTwoWins };
            string stem = VersusStem(key);
            return new[] { SaveStore.GetInt(stem + ".you", 0), SaveStore.GetInt(stem + ".bot", 0) };
        }

        private static void VersusCountDuel(string key, DuelSave save, DuelBoard board)
        {
            if (board.Result == 0 || save.gameCounted) return;
            if (board.Result == 1) save.playerOneWins++;
            else if (board.Result == 2) save.playerTwoWins++;
            else save.draws++;
            if (save.vsComputer && board.Result != 3)
            {
                string stem = VersusStem(key) + (board.Result == save.humanPlayer ? ".you" : ".bot");
                SaveStore.SetInt(stem, SaveStore.GetInt(stem, 0) + 1);
            }
            save.gameCounted = true;
            save.moves = board.ExportMoves();
            SaveStore.Write(key, save);
        }

        // Next round: empty board; against the bot the first move alternates
        // (inferred: the player opened in the Tic Tac Toe recording, the bot in
        // the 4 in a Row one; the original rule is unknown).
        private static void VersusNextRound(string key, DuelSave save, DuelBoard board)
        {
            board.Reset();
            save.gameCounted = false;
            save.moves = new int[0];
            if (save.vsComputer) save.humanPlayer = 3 - save.humanPlayer;
            SaveStore.Write(key, save);
        }

        // Endpoints of a winning line: the two cells farthest apart.
        private static void VersusLineEnds(Vector2[] points, out Vector2 a, out Vector2 b)
        {
            a = points.Length > 0 ? points[0] : Vector2.zero; b = a; float best = -1;
            for (int i = 0; i < points.Length; i++)
                for (int j = i + 1; j < points.Length; j++)
                {
                    float d = (points[i] - points[j]).sqrMagnitude;
                    if (d > best) { best = d; a = points[i]; b = points[j]; }
                }
        }

        // White winning line (APK RigaBianca / WinnerLine), drawn from a to b in
        // page units and grown over `grow` seconds.
        private RectTransform VersusWinLine(int session, Transform parent, string name, Vector2 a, Vector2 b, float thickness, float overhang, float grow, float delay)
        {
            Vector2 delta = b - a; float length = delta.magnitude + overhang * 2;
            Vector2 dir = delta.sqrMagnitude > 0 ? delta.normalized : Vector2.right;
            Vector2 start = a - dir * overhang;
            var line = Panel(parent, Color.white); line.name = name;
            ReviewPlate(line, Color.white, thickness / 2); line.GetComponent<Image>().raycastTarget = false;
            line.anchorMin = line.anchorMax = new Vector2(0, 1); line.pivot = new Vector2(0, .5f);
            line.anchoredPosition = new Vector2(start.x, -start.y);
            line.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            line.sizeDelta = new Vector2(length, thickness);
            if (MotionInstant) return line;
            line.sizeDelta = new Vector2(thickness, thickness);
            line.gameObject.SetActive(delay <= 0);
            VersusAnimate(session, delay, grow, t =>
            {
                if (line == null) return;
                line.gameObject.SetActive(true);
                line.sizeDelta = new Vector2(Mathf.Lerp(thickness, length, 1 - (1 - t) * (1 - t)), thickness);
            }, null);
            return line;
        }

        // Round end. outcome: 1 = left side (you / red) won, 2 = right side
        // (bot / blue) won, 3 = draw. The APK shell sets
        // useVictoryScreensWithButtons=1, so the duel end screens are
        // VictoryWithButtons / DefeatWithButtons / DrawWithButtons /
        // VictoryScreenRed|BlueWithButtons (level1 Game, [D]):
        //   win vs bot: cover #1A1917 @ 93 %, red #CF463F medal disc (105 u)
        //     with white/red ribbon bands and a gold coin (#FFC209 rim,
        //     #FFD317 face, white "1") clipped by the disc, "You win!"
        //     #CF463E (46.9 u) under it;
        //   loss: cover #332A3A @ 95 %, white "You lost!" (45 u);
        //   draw: cover #282C30 @ 95 %, white "Draw" (45 u);
        //   friend: cover #F79877 (red) / #62AED1 (blue) @ 96 % with a darker
        //     gradient (#854227 / #23546A), white "RED\nWINS!" / "BLUE\nWINS!";
        //   buttons bar 212.9 u below the centre: Home (45 u) + Play Again
        //     (145.3 u); Save me / Stats inactive.
        // Shell units are converted with VersusUnit (2.69 px/u, calibrated on
        // the recorded arc and LEVEL FAILED buttons). Button colours follow the
        // recorded LEVEL FAILED screen (the runtime colour choice is unknown);
        // the corner sparkles follow VictoryParticles (four corner anchors with
        // rotating stars). The screen itself has not been recorded.
        private void VersusRoundEnd(string prefix, int outcome, bool vsBot, Action playAgain, Action home)
        {
            var existing = _root.Find(prefix + ".Result"); if (existing != null) Destroy(existing.gameObject);
            bool win = vsBot && outcome == 1, lost = vsBot && outcome == 2, draw = outcome == 3;
            Color cover = draw ? new Color32(40, 44, 48, 242) : win ? new Color32(26, 25, 23, 237) : lost ? new Color32(51, 42, 58, 242)
                : outcome == 1 ? new Color32(247, 152, 119, 245) : new Color32(98, 174, 209, 245);
            var overlay = Panel(_root, cover); overlay.name = prefix + ".Result";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject(prefix + ".Result.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float u = VersusUnit, cy = ReviewHeight / 2;
            string word = draw ? "Draw" : vsBot ? (outcome == 1 ? "You win!" : "You lost!") : (outcome == 1 ? "RED\nWINS!" : "BLUE\nWINS!");
            Text title;
            if (!vsBot && !draw)
            {
                // Gradient: stretched, 163.9 u shorter than the screen, 155.3 u lower.
                var shade = new GameObject(prefix + ".Result.Gradient", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                shade.transform.SetParent(layer, false); shade.sprite = VersusGradient(); shade.raycastTarget = false;
                shade.color = outcome == 1 ? new Color32(133, 66, 39, 242) : new Color32(35, 84, 106, 242);
                float h = ReviewHeight - 163.9f * u;
                Place(shade.rectTransform, 0, cy + 155.3f * u - h / 2, 720, h);
                title = ReviewText(layer, Loc.T(word), 32, cy - 101.2f * u - 186, 656, 372, 121, Color.white);
                title.lineSpacing = .85f;
            }
            else if (win)
            {
                float medalTop = cy - 66 * u - 125 * u;
                float discY = medalTop + 25 * u + 52.5f * u, discD = 105 * u;
                var disc = new GameObject(prefix + ".Result.Medal", typeof(RectTransform), typeof(Image), typeof(Mask)).GetComponent<Image>();
                disc.transform.SetParent(layer, false); disc.sprite = ReviewDisc(); disc.color = new Color32(207, 70, 63, 255); disc.raycastTarget = false;
                disc.GetComponent<Mask>().showMaskGraphic = true;
                var medal = disc.rectTransform; PlaceCentered(medal, 360 - discD / 2, discY - discD / 2, discD, discD);
                // Ribbon bands (local to the disc centre; Unity y up -> page y down).
                Action<float, float, float, float, float, Color> band = (x, y, w, h, angle, tint) =>
                {
                    var strip = Panel(medal, tint); strip.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(strip, discD / 2 + x * u - w * u / 2, discD / 2 - y * u - h * u / 2, w * u, h * u);
                    strip.localRotation = Quaternion.Euler(0, 0, angle);
                };
                band(25.9f + 3, 43.9f - 1.6f, 23, 104.2f, -25, new Color(0, 0, 0, .11f));
                band(25.9f, 43.9f + 1.3f, 23, 104.2f, -25, Color.white);
                band(26.0f, 43.9f + .9f, 16.5f, 97.6f, -25, new Color32(212, 70, 63, 255));
                band(-22.4f - 3, 43.9f - 7f, 23, 104.2f, 25, new Color(0, 0, 0, .11f));
                band(-22.4f, 43.9f - 5.3f, 23, 104.2f, 25, Color.white);
                band(-25.0f, 43.9f + .8f, 16.5f, 97.6f, 25, new Color32(255, 95, 87, 255));
                float coin = 71.1f * u, coinY = discD / 2 + 27.4f * u;
                var shadow = Panel(medal, new Color(0, 0, 0, .1f)); shadow.GetComponent<Image>().sprite = ReviewDisc(); shadow.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(shadow, discD / 2 - coin / 2 + 4.7f * u, coinY - coin / 2 + 3.8f * u, coin, coin);
                var rim = Panel(medal, new Color32(255, 194, 9, 255)); rim.GetComponent<Image>().sprite = ReviewDisc(); rim.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(rim, discD / 2 - coin / 2, coinY - coin / 2, coin, coin);
                var face = Panel(medal, new Color32(255, 211, 23, 255)); face.GetComponent<Image>().sprite = ReviewDisc(); face.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(face, discD / 2 - coin * .425f, coinY - coin * .425f, coin * .85f, coin * .85f);
                var number = ReviewText(medal, "1", 0, 0, 61.7f * u, 50 * u, Mathf.RoundToInt(53.13f * u * .8f), Color.white);
                number.alignment = TextAnchor.MiddleCenter; number.raycastTarget = false;
                PlaceCentered(number.rectTransform, discD / 2 - 30.85f * u, coinY - 25 * u, 61.7f * u, 50 * u);
                title = ReviewText(layer, Loc.T(word), 4, medalTop + 160 * u, 712, 67 * u, 126, new Color32(207, 70, 62, 255));
                if (!MotionInstant) UiMotion.Pop(medal, .1f, .35f);
                if (!MotionInstant)
                {
                    // VictoryParticles: a cluster of spinning stars in every corner.
                    Vector2[] spots = { new Vector2(-61.8f - 21.7f, 102.4f - .7f), new Vector2(-61.8f - 33.8f, 102.4f - 69.6f), new Vector2(-61.8f + 35.4f, 102.4f + 31.8f),
                        new Vector2(-61.8f + 35.1f, 102.4f - 73.1f), new Vector2(-61.8f + 3.8f, 102.4f - 45.4f), new Vector2(-61.8f + 22.7f, 102.4f - 3f),
                        new Vector2(-61.8f - 49.6f, 102.4f - 31.9f), new Vector2(-61.8f - 14.1f, 102.4f + 30.6f), new Vector2(-61.8f + 36f, 102.4f - 33.1f) };
                    float[] sizes = { 33.4f, 33.4f, 33.4f, 17.2f, 24.5f, 24.5f, 9f, 12.8f, 9.2f };
                    Color[] colors = { new Color32(255, 200, 58, 255), new Color32(255, 154, 74, 255), new Color32(255, 111, 168, 255), Color.white };
                    // Anchor (1,0) as recorded; the others are its mirror images.
                    Vector2[] corners = { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };
                    for (int k = 0; k < corners.Length; k++)
                        for (int i = 0; i < spots.Length; i++)
                        {
                            Vector2 mirror = corners[k];
                            float x = (mirror.x > 0 ? 720 : 0) + mirror.x * spots[i].x * u;
                            float y = (mirror.y > 0 ? ReviewHeight : 0) - mirror.y * spots[i].y * u;
                            var star = NutsFxStar(layer, colors[(i + k) % colors.Length], x, y, sizes[i] * u);
                            var fx = star.gameObject.AddComponent<NutsFxParticle>();
                            fx.Velocity = Vector2.zero; fx.Gravity = 0; fx.Spin = (i % 2 == 0 ? 1 : -1) * 120; fx.Life = 600; fx.Delay = .15f + .03f * i; fx.FadeIn = .25f;
                        }
                }
            }
            else
            {
                // DefeatWithButtons / DrawWithButtons: text box anchored to the top.
                float top = (draw ? 156.8f : 155.2f) * u, height = (draw ? 136.3f : 139.6f) * u;
                title = ReviewText(layer, Loc.T(word), 20, top, 680, height, 121, Color.white);
            }
            title.name = prefix + ".ResultTitle"; title.alignment = TextAnchor.MiddleCenter; title.raycastTarget = false;
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 40; title.resizeTextMaxSize = title.fontSize;
            if (!MotionInstant) UiMotion.Pop(title.rectTransform, .08f, .3f);
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } };
            float barY = cy + 212.9f * u - 60;
            var homeButton = ShellLipButton(layer, prefix + ".Home", "", ShellCoral, new Color32(211, 106, 89, 255), 88, barY, 121, 121, () => { close(); home(); });
            var house = Art.ReferenceIcon("Home");
            if (house != null)
            {
                var img = new GameObject("HomeIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(homeButton.transform, false); img.sprite = house; img.preserveAspect = true; img.raycastTarget = false;
                Place(img.rectTransform, 27, 22, 67, 72);
            }
            ShellLipButton(layer, prefix + ".PlayAgain", "PLAY AGAIN", ShellGreen, new Color32(34, 157, 58, 255), 241, barY, 391, 121, () => { close(); playAgain(); });
            _back = () => { close(); home(); };
            Play(win || (!vsBot && !draw) ? Sfx.Win : draw ? Sfx.Tap : Sfx.Lose);
            if (!MotionInstant) UiMotion.Fade(overlay, .26f);
            Debug.Log("ReferenceVersus result=" + prefix + " outcome=" + (draw ? "draw" : outcome == 1 ? (vsBot ? "you" : "red") : (vsBot ? "bot" : "blue")));
        }

        // Independent vertical gradient (transparent top -> opaque bottom),
        // standing in for the APK GradienteBiancoVerticale1 sprite.
        private static Sprite _versusGradient;
        private static Sprite VersusGradient()
        {
            if (_versusGradient != null) return _versusGradient;
            const int height = 64;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[height];
            for (int y = 0; y < height; y++) pixels[y] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * (1 - y / (float)(height - 1))));
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _versusGradient = Sprite.Create(texture, new Rect(0, 0, 1, height), new Vector2(.5f, .5f), 100);
        }
    }
}
