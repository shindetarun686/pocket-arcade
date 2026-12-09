using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Accepts a pointer only inside one pad's ring sector of the round wheel
    // (degrees counter-clockwise from +x, wheel-local units).
    public sealed class SoundPadHitFilter : MonoBehaviour, ICanvasRaycastFilter
    {
        public RectTransform Wheel;
        public Vector2 Centre;
        public float From, To, Inner, Outer;

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            Vector2 local;
            if (Wheel == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(Wheel, screenPoint, eventCamera, out local)) return true;
            var d = local - Centre; float r = d.magnitude;
            if (r < Inner || r > Outer) return false;
            float a = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - From, 360f);
            return a <= Mathf.Repeat(To - From, 360f);
        }
    }

    // Sound Memory following UIReview/specs-20261124/78_SIMON.md and the APK
    // sheet 78_SIMON.md: steel-blue page, Back only, MEDIUM MODE / ALL TIME
    // pills, one round wheel (original Circle3b quarter pads, Circle3p thirds on
    // Easy, RingHighlight gloss), SCORE in the dark centre, instant pale pad
    // lights (0.33 s, playback pitch 0.65 s), 1.0 s gap after a round, yellow
    // score flash and a one-off ALL TIME ripple. No REPLAY / NEW GAME buttons.
    // APK Simon settings: Hard lights two pads together on 40 % of the steps,
    // playback speeds up by 2.5 % per round after four rounds (0.85 to 1.15),
    // and a mistake offers the shared Save Me (APK extraLivesUsed). The
    // screens after NO THANKS were never recorded.
    public sealed partial class PocketArcadeApp
    {
        private SoundMemoryRefGame _soundRef;
        private bool _soundRecordRippled;
        private static readonly Color SoundPage = new Color32(27, 22, 80, 255);       // #375874
        private static readonly Color SoundPill = new Color32(67, 40, 122, 255);        // #121F2C
        private static readonly Color SoundTeal = new Color32(61, 221, 185, 255);      // #3DDDB9
        private static readonly Color SoundFlash = new Color32(122, 31, 61, 255);        // score flash on the cream centre (paper burgundy)
        private static readonly Color SoundInk = new Color32(36, 26, 38, 255);
        // Four-pad order (paper theme): top-left green, top-right pink, bottom-left gold, bottom-right blue.
        private static readonly Color[] SoundPads4 = { new Color32(95, 174, 138, 255), new Color32(224, 114, 138, 255), new Color32(216, 174, 69, 255), new Color32(91, 143, 201, 255) };
        private static readonly Color[] SoundLit4 = { new Color32(201, 234, 217, 255), new Color32(248, 211, 220, 255), new Color32(246, 230, 181, 255), new Color32(207, 224, 242, 255) };
        // Easy (APK prefab "Easy"): Blue upper-left, Green upper-right, Red bottom.
        private static readonly Color[] SoundPads3 = { SoundPads4[0], SoundPads4[1], SoundPads4[3] };
        private static readonly Color[] SoundLit3 = { SoundLit4[0], SoundLit4[1], SoundLit4[3] };
        // Lit time and playback pitch per tier at the APK start speed (0.85);
        // EASY/MEDIUM measured, HARD shares the APK speed fields with MEDIUM,
        // tiers 3-4 independent. Later rounds scale by 0.85 / PlaybackSpeed.
        private static readonly float[] SoundLitSeconds = { .33f, .33f, .33f, .22f, .18f };
        private static readonly float[] SoundPitchSeconds = { .65f, .64f, .64f, .43f, .35f };

        private void ShowReferenceSoundMemory()
        {
            int session = ++_screenSession;
            const string id = "78_SIMON";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SoundMemoryRefGame.Tiers - 1);
            if (_soundRef == null || _soundRef.Tier != tier)
            {
                _soundRef = null;
                var saved = SaveStore.Load<SoundMemoryRefSave>("soundmemory.v2");
                if (saved != null)
                    try { var restored = SoundMemoryRefGame.FromSave(saved); if (restored.Tier == tier) _soundRef = restored; }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Sound Memory save: " + error.Message); }
            }
            if (_soundRef == null || _soundRef.IsOver) _soundRef = new SoundMemoryRefGame(Environment.TickCount, tier);
            var game = _soundRef;
            game.RestartRound();
            Action save = () => SaveStore.Write("soundmemory.v2", game.Save());
            save();
            Action fresh = () => { _soundRef = new SoundMemoryRefGame(Environment.TickCount, tier); SaveStore.Write("soundmemory.v2", _soundRef.Save()); ShowReferenceSoundMemory(); };

            var page = BlockPaperPage("Reference.SoundMemory");
            _back = () => BackToLobby(id);
            PaperGameIconButton(page, "SoundMemory.Back", "PaperBack", 19, 112, 96, 52, PaperText2, () => BackToLobby(id));
            int bestAtStart = Mathf.Max(0, Best(id + ".score"));
            var pills = BlockPaperFigures(page, new[] { PaperT("Score", "SCORE"), PaperT("All time", "ALL TIME") },
                new[] { game.Score.ToString(), Mathf.Max(bestAtStart, game.Score).ToString() }, 150);

            // Wheel centred on the page (360, 806 on the 1612 recording).
            float cy = ReviewHeight * .5f;
            // Dark console panel behind the wheel with the difficulty name (decoration only).
            {
                float panelY = Mathf.Max(cy - 400, 220), panelH = 800;
                var panelDrop = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); panelDrop.name = "SoundMemory.PanelShadow";
                panelDrop.GetComponent<Image>().raycastTarget = false;
                Place(panelDrop, 24, panelY + 12, 672, panelH); ReviewPlate(panelDrop, panelDrop.GetComponent<Image>().color, 40);
                var panel = Panel(page, new Color32(47, 40, 52, 255)); panel.name = "SoundMemory.Panel"; panel.GetComponent<Image>().raycastTarget = false;
                Place(panel, 24, panelY, 672, panelH); ReviewPlate(panel, new Color32(47, 40, 52, 255), 40);
                var tag = Panel(page, new Color32(66, 58, 72, 255)); tag.name = "SoundMemory.Tier"; tag.GetComponent<Image>().raycastTarget = false;
                Place(tag, 260, panelY + 22, 200, 54); ReviewPlate(tag, new Color32(66, 58, 72, 255), 27);
                var tagText = ReviewText(tag, SortDifficultyNames[tier], 0, 0, 200, 54, 30, new Color32(150, 140, 156, 255));
                tagText.alignment = TextAnchor.MiddleCenter; tagText.raycastTarget = false;
            }
            var wheel = new GameObject("SoundMemory.Wheel", typeof(RectTransform)).GetComponent<RectTransform>();
            wheel.SetParent(page, false); Place(wheel, 0, 0, 720, ReviewHeight);
            SoundDisc(wheel, new Color(0, 0, 0, .22f), 360 + 8, cy + 14, 328);
            SoundDisc(wheel, new Color32(14, 9, 16, 255), 360, cy, 328);
            SoundDisc(wheel, new Color32(30, 22, 32, 255), 360, cy, 311);
            int padCount = game.Pads;
            var colors = padCount == 3 ? SoundPads3 : SoundPads4;
            var lit = padCount == 3 ? SoundLit3 : SoundLit4;
            var pads = new Image[padCount]; var buttons = new Button[padCount]; var flashTokens = new int[padCount];
            bool playing = false;
            Action<int> press = null;
            for (int i = 0; i < padCount; i++)
            {
                int pad = i;
                Button button; Image image; float from, to;
                if (padCount == 4)
                {
                    bool right = i % 2 == 1, bottom = i >= 2;
                    button = ReviewButton(wheel, "SoundMemory.Cell." + i, "", new Color(1, 1, 1, 0), () => press(pad), right ? 380 : 75, bottom ? cy + 21 : cy - 285, 265, 264);
                    image = SoundPadImage(button.transform, "Circle3b", colors[i]);
                    Stretch(image.rectTransform); image.rectTransform.localScale = new Vector3(right ? -1 : 1, bottom ? -1 : 1, 1);
                    from = right ? (bottom ? 270 : 0) : (bottom ? 180 : 90); to = from + 90;
                    if (i == 0) SoundGloss(button.transform, "RingHighlightLarge", 29, 57, 147, 187, .5f);
                    if (i == 3) SoundGloss(button.transform, "RingHighlightSmall", 67, 15, 70, 90, .45f);
                    if (i == 1)
                    {
                        var dot = Panel(button.transform, new Color(1, 1, 1, .6f)); dot.GetComponent<Image>().sprite = ReviewDisc();
                        dot.GetComponent<Image>().raycastTarget = false; Place(dot, 22, 31, 20, 20);
                    }
                }
                else
                {
                    // 120-degree pads: the APK places Blue/Green/Red as one shape
                    // turned +120 / 0 / -120 degrees about the wheel centre.
                    float turn = i == 0 ? 120 : i == 1 ? 0 : -120, rad = turn * Mathf.Deg2Rad, k = 289f / 588f;
                    float w = 579 * k, h = 875 * k;
                    var offset = new Vector2(147.2f * Mathf.Cos(rad) - 74f * Mathf.Sin(rad), 147.2f * Mathf.Sin(rad) + 74f * Mathf.Cos(rad));
                    button = ReviewButton(wheel, "SoundMemory.Cell." + i, "", new Color(1, 1, 1, 0), () => press(pad), 0, 0, w, h);
                    PlaceCentered(button.GetComponent<RectTransform>(), 360 + offset.x - w / 2, cy - offset.y - h / 2, w, h);
                    button.transform.localRotation = Quaternion.Euler(0, 0, turn);
                    image = SoundPadImage(button.transform, "Circle3p", colors[i]); Stretch(image.rectTransform);
                    // Gloss along the outer arc (placement on Easy not recorded; inferred).
                    var gloss = SoundGloss(button.transform, "RingHighlightSmall", w * .6f, h * .22f, w * .24f, h * .22f, .45f);
                    if (gloss != null) gloss.rectTransform.localScale = new Vector3(1, -1, 1);
                    from = turn - 30; to = turn + 90;
                }
                Destroy(button.GetComponent<PressScale>());
                button.transition = Selectable.Transition.None;
                var filter = button.gameObject.AddComponent<SoundPadHitFilter>();
                filter.Wheel = wheel; filter.Centre = new Vector2(360, -cy); filter.From = from; filter.To = to; filter.Inner = 118; filter.Outer = 330;
                pads[i] = image; buttons[i] = button;
            }
            SoundDisc(wheel, new Color32(20, 13, 22, 255), 360, cy, 122);
            SoundDisc(wheel, new Color32(239, 230, 214, 255), 360, cy, 110);
            var heading = ReviewText(wheel, "SCORE:", 240, cy - 49, 240, 46, 37, SoundInk); heading.alignment = TextAnchor.MiddleCenter;
            var score = ReviewText(wheel, game.Score.ToString(), 240, cy - 6, 240, 76, 58, SoundInk);
            score.name = "SoundMemory.Score"; score.alignment = TextAnchor.MiddleCenter;

            Action log = () => Debug.Log("ReferenceSoundMemory tier=" + tier + " pads=" + game.Pads + " score=" + game.Score + " length=" + game.Length
                + " best=" + Mathf.Max(0, Best(id + ".score")) + " over=" + game.IsOver + " playing=" + playing);
            Action<int, bool> light = (pad, on) => { if (pads[pad] != null) pads[pad].color = on ? lit[pad] : colors[pad]; };
            Action startPlayback = null;
            startPlayback = () =>
            {
                game.RestartRound();
                if (MotionInstant) { playing = false; log(); return; }
                playing = true;
                StartCoroutine(SoundPlayback(game, light, tier, 1f, session, () => { playing = false; log(); }));
            };
            press = pad =>
            {
                if (session != _screenSession || playing || game.IsOver) return;
                PlayPatternTone(pad);
                int token = ++flashTokens[pad];
                light(pad, true);
                if (MotionInstant) light(pad, false);
                else StartCoroutine(SoundUnlight(pad, token, flashTokens, light, SoundLitSeconds[tier], session));
                var result = game.Press(pad);
                if (result == SoundMemoryRefInput.RoundComplete)
                {
                    save();
                    RecordBest(id + ".rounds", game.Score, false);
                    bool record = RecordBest(id + ".score", game.Score, false) && game.Score > bestAtStart;
                    score.text = game.Score.ToString(); pills[0].text = game.Score.ToString();
                    pills[1].text = Mathf.Max(0, Best(id + ".score")).ToString();
                    if (!MotionInstant)
                    {
                        StartCoroutine(SoundScoreFlash(score, session));
                        if (record && !_soundRecordRippled) { _soundRecordRippled = true; StartCoroutine(SoundRipple(pills[1], session)); }
                    }
                    startPlayback();
                }
                else if (result == SoundMemoryRefInput.Wrong)
                {
                    save(); Play(Sfx.Bad); Haptic(60);
                    RecordBest(id + ".rounds", game.Score, false);
                    RecordBest(id + ".score", game.Score, false);
                    AnalyticsScore(id, game.Score);
                    // Shared Level Failed (APK Simon extraLivesUsed, same flow as the
                    // recorded Hangman loss): offline SAVE ME replays the failed round.
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .75f, () => ShowLevelFailed(() =>
                    {
                        if (session != _screenSession || !game.Revive()) return;
                        save(); Debug.Log("ReferenceSoundMemory saveMe score=" + game.Score + " lives=" + game.ExtraLivesUsed);
                        startPlayback();
                    }, null, fresh, ShowLauncher)));
                }
                log();
            };

            log();
            if (!MotionInstant) StartCoroutine(SoundScoreFlash(score, session));
            startPlayback();
        }

        private static Image SoundPadImage(Transform parent, string sprite, Color color)
        {
            var image = new GameObject("Pad", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = Art.ReferenceIcon(sprite); image.color = color; image.raycastTarget = false;
            return image;
        }

        private static Image SoundGloss(Transform parent, string sprite, float x, float y, float w, float h, float alpha)
        {
            var source = Art.ReferenceIcon(sprite); if (source == null) return null;
            var image = new GameObject("Gloss", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = source; image.color = new Color(1, 1, 1, alpha); image.raycastTarget = false;
            image.preserveAspect = true; PlaceCentered(image.rectTransform, x, y, w, h);
            return image;
        }

        private static void SoundDisc(Transform parent, Color color, float cx, float cy, float radius)
        {
            var disc = Panel(parent, color); disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
            Place(disc, cx - radius, cy - radius, radius * 2, radius * 2);
        }

        private IEnumerator SoundPlayback(SoundMemoryRefGame game, Action<int, bool> light, int tier, float delay, int session, Action done)
        {
            yield return Wait(delay);
            float scale = SoundMemoryRefGame.SpeedStart / game.PlaybackSpeed;
            float on = SoundLitSeconds[tier] * scale, off = Mathf.Max(.05f, (SoundPitchSeconds[tier] - SoundLitSeconds[tier]) * scale);
            int[] pattern = game.Pattern;
            for (int i = 0; i < pattern.Length; i++)
            {
                if (session != _screenSession) yield break;
                int second = game.SecondPadAt(i);
                light(pattern[i], true); PlayPatternTone(pattern[i]);
                if (second >= 0) light(second, true);
                yield return Wait(on);
                if (session != _screenSession) yield break;
                light(pattern[i], false);
                if (second >= 0) light(second, false);
                if (i < pattern.Length - 1) yield return Wait(off);
            }
            if (session == _screenSession) done();
        }

        private IEnumerator SoundUnlight(int pad, int token, int[] tokens, Action<int, bool> light, float seconds, int session)
        {
            yield return Wait(seconds);
            if (session == _screenSession && tokens[pad] == token) light(pad, false);
        }

        // Score digit: white to yellow 0.26 s, hold 0.17 s, back to white 0.3 s.
        private IEnumerator SoundScoreFlash(Text digit, int session)
        {
            float time = 0;
            while (digit != null && session == _screenSession && time < .73f)
            {
                time += Time.unscaledDeltaTime;
                float t = time < .26f ? time / .26f : time < .43f ? 1 : 1 - (time - .43f) / .3f;
                digit.color = Color.Lerp(SoundInk, SoundFlash, Mathf.Clamp01(t));
                yield return null;
            }
            if (digit != null) digit.color = SoundInk;
        }

        // New-record cue on the ALL TIME value: a soft white circle grows from
        // about 23 to 94 px (0.62 s), pulses twice and is gone after 1.37 s.
        private IEnumerator SoundRipple(Text value, int session)
        {
            yield return Wait(.34f);
            if (value == null || session != _screenSession) yield break;
            var box = value.transform.parent;
            var valueRect = value.rectTransform;
            float ringX = valueRect.anchoredPosition.x + valueRect.sizeDelta.x / 2, ringY = -valueRect.anchoredPosition.y + valueRect.sizeDelta.y / 2;
            foreach (var pulse in new[] { new Vector3(0, .62f, 23), new Vector3(.75f, .2f, 60), new Vector3(1.08f, .17f, 60) })
            {
                var ring = NutsFxImage(box, ReviewDisc(), PaperAccent, ringX, ringY, pulse.z, pulse.z);
                var fx = ring.gameObject.AddComponent<NutsFxParticle>();
                fx.Delay = pulse.x; fx.Life = pulse.y; fx.StartAlpha = .35f; fx.FadeIn = .05f; fx.FadeOut = pulse.y * .6f; fx.Grow = 94f / pulse.z - 1;
            }
        }
    }
}
