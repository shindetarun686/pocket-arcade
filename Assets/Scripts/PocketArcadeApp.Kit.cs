using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shared Pocket Arcade presentation kit: palette, layout, HUD chips, action
    // bars, toasts, result/help overlays, sound effects, records and clocks.
    // Independent design; no original-app art, layout or code is used.
    public sealed partial class PocketArcadeApp
    {
        private static class Ui
        {
            public static readonly Color Bg = Grape.NightPage;
            public static readonly Color Surface = Grape.NightSurface;
            public static readonly Color SurfaceHi = Grape.NightSurfaceHi;
            public static readonly Color Text = Grape.NightInk;
            public static readonly Color Muted = Grape.NightMuted;
            public static readonly Color Primary = Grape.NightPrimary;
            public static readonly Color OnPrimary = Grape.NightPage;
            public static readonly Color Accent = Grape.NightInfo;
            public static readonly Color Danger = Grape.NightDanger;
            public static readonly Color Success = new Color32(84, 214, 132, 255);
            public static readonly Color Gold = Grape.NightReward;
            public static readonly Color Paper = new Color32(246, 248, 251, 255);
            public static readonly Color PaperInk = Grape.DayInk;
        }

        // ---------- Layout ----------
        private float ScreenW { get { return _root != null && _root.rect.width > 100 ? _root.rect.width : 1080; } }
        private float ScreenH { get { return _root != null && _root.rect.height > 100 ? _root.rect.height : 1920; } }
        private const float HudTop = 178, ContentTop = 300;
        // Action rows are 120 units (about 48dp on a typical phone) with 14-unit gaps.
        private const float RowHeight = 120;
        private float BottomRow(int fromBottom) { return ScreenH - 36 - fromBottom * (RowHeight + 14) - RowHeight; }

        // A centered square play area between `top` and the reserved bottom rows.
        private RectTransform BoardArea(float top, int reservedRows, float maxSide, Color color, out float side, float aspect = 1)
        {
            float available = BottomRow(reservedRows - 1) - 34 - top;
            side = Mathf.Max(420, Mathf.Min(maxSide, Mathf.Min(available / aspect, ScreenW - 60)));
            var board = Panel(_root, color); board.name = "Board";
            Place(board, (ScreenW - side) / 2, top + Mathf.Max(0, (available - side * aspect) * .35f), side, side * aspect);
            if (color.a > 0) RoundSurface(board, color, true); else board.GetComponent<Image>().raycastTarget = false;
            return board;
        }

        private static void PlaceIn(RectTransform rect, float x, float y, float w, float h) { Place(rect, x, y, w, h); }

        // ---------- Header, HUD and actions ----------
        private Text _headerSubtitle;
        private string _lastScreenId;

        private Text HeaderSubtitle(string value)
        {
            var label = Text(_root, value, 25, FontStyle.Bold, Ui.Muted);
            label.alignment = TextAnchor.MiddleCenter; Place(label.rectTransform, 220, 106, ScreenW - 440, 38);
            label.color = new Color(1, 1, 1, .72f);
            return _headerSubtitle = label;
        }

        private Button HeaderIcon(string name, string glyph, string label, float x, Action action)
        {
            // The button's own label stays empty; the visible symbol is a
            // separate child so header icons never read as game controls.
            var button = Button(_root, "", new Color(1, 1, 1, .12f), action);
            button.name = name;
            Place(button.GetComponent<RectTransform>(), x, 34, 104, 104);
            RoundSurface(button.GetComponent<RectTransform>(), new Color(1, 1, 1, .12f));
            if (glyph != null) { var icon = Glyph(button.transform, glyph, Color.white, 24, 24, 56, 56); icon.Weight = 6; }
            else
            {
                var symbol = Text(button.transform, label, 54, FontStyle.Bold, Color.white); symbol.color = Color.white;
                symbol.alignment = TextAnchor.MiddleCenter; symbol.name = "Symbol"; Place(symbol.rectTransform, 0, 0, 104, 104);
            }
            return button;
        }

        private sealed class HudChip { public Text Value; public Text Caption; public RectTransform Rect; }

        private HudChip[] Hud(params string[] captionValuePairs)
        {
            int count = captionValuePairs.Length / 2; var chips = new HudChip[count];
            float gap = 18, width = Mathf.Min(300, (ScreenW - 80 - gap * (count - 1)) / Mathf.Max(1, count));
            float left = (ScreenW - (width * count + gap * (count - 1))) / 2;
            for (int i = 0; i < count; i++)
            {
                var chip = Panel(_root, new Color(1, 1, 1, .08f)); chip.name = "Hud." + captionValuePairs[i * 2];
                chip.GetComponent<Image>().raycastTarget = false;
                Place(chip, left + i * (width + gap), HudTop, width, 104); RoundSurface(chip, new Color(1, 1, 1, .08f));
                var caption = Text(chip, Loc.T(captionValuePairs[i * 2].ToUpperInvariant()), 21, FontStyle.Bold, Ui.Muted);
                caption.alignment = TextAnchor.MiddleCenter; caption.color = new Color(1, 1, 1, .6f); Place(caption.rectTransform, 0, 10, width, 30);
                var value = Text(chip, captionValuePairs[i * 2 + 1], 40, FontStyle.Bold, Ui.Text);
                value.alignment = TextAnchor.MiddleCenter; value.color = Color.white; Place(value.rectTransform, 0, 40, width, 54);
                chips[i] = new HudChip { Value = value, Caption = caption, Rect = chip };
            }
            return chips;
        }

        private struct Act
        {
            public string Label, Icon, Name, Badge; public int Style; public Action Run; public bool Enabled;
            public Act(string name, string label, string icon, int style, Action run, bool enabled = true, string badge = null)
            { Name = name; Label = label; Icon = icon; Style = style; Run = run; Enabled = enabled; Badge = badge; }
        }

        // Style: 0 primary, 1 secondary, 2 accent, 3 danger.
        private Button[] ActionRow(float y, params Act[] actions)
        {
            float gap = 22, width = (ScreenW - 96 - gap * (actions.Length - 1)) / actions.Length;
            var result = new Button[actions.Length];
            for (int i = 0; i < actions.Length; i++)
            {
                var a = actions[i];
                Color fill = a.Style == 0 ? Purple : a.Style == 2 ? Mint : a.Style == 3 ? Coral : Ink;
                var button = Button(_root, Loc.T(a.Label), fill, a.Run);
                if (a.Name != null) button.name = a.Name;
                button.interactable = a.Enabled;
                Place(button.GetComponent<RectTransform>(), 48 + i * (width + gap), y, width, RowHeight);
                var text = button.GetComponentInChildren<Text>(); text.fontSize = width < 230 ? 26 : 30;
                if (a.Icon != null && width >= 200)
                {
                    var icon = Glyph(button.transform, a.Icon, text.color, 22, 30, 44, 44); icon.Weight = 5;
                    text.rectTransform.offsetMin = new Vector2(52, 0);
                }
                if (a.Badge != null)
                {
                    var badge = Panel(button.transform, Grape.DangerMid); badge.GetComponent<Image>().raycastTarget = false;
                    Place(badge, width - 46, -14, 50, 50); badge.GetComponent<Image>().sprite = DuelDisc();
                    var count = Text(badge, a.Badge, 25, FontStyle.Bold, Color.white); count.color = Color.white;
                    count.alignment = TextAnchor.MiddleCenter; Stretch(count.rectTransform);
                }
                result[i] = button;
            }
            return result;
        }

        // ---------- Feedback: toasts and floating text ----------
        private void Toast(string message, Color? tint = null)
        {
            if (string.IsNullOrEmpty(message) || _root == null) return;
            message = Loc.T(message);
            var old = _root.Find("Toast"); if (old != null) Destroy(old.gameObject);
            var pill = Panel(_root, tint ?? new Color(.06f, .08f, .11f, .92f)); pill.name = "Toast";
            pill.GetComponent<Image>().raycastTarget = false;
            float width = Mathf.Min(ScreenW - 120, 120 + message.Length * 17);
            Place(pill, (ScreenW - width) / 2, HudTop + 118, width, 78); RoundSurface(pill, tint ?? new Color(.06f, .08f, .11f, .92f));
            var label = Text(pill, message, 28, FontStyle.Bold, Color.white); label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter; Place(label.rectTransform, 20, 0, width - 40, 78);
            UiMotion.Pop(pill, 0, .18f);
            UiMotion.Float(pill, 2.2f, 26, .2f);
        }

        private void FloatText(Transform parent, string value, float x, float y, Color color, int size = 44)
        {
            var label = Text(parent, value, size, FontStyle.Bold, color); label.color = color;
            label.alignment = TextAnchor.MiddleCenter; Place(label.rectTransform, x - 150, y - 40, 300, 80);
            var shadow = label.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, .45f); shadow.effectDistance = new Vector2(0, -3);
            UiMotion.Float(label, .9f, 110);
        }

        // ---------- Sound and haptics ----------
        private enum Sfx { Tap, Place, Good, Bad, Win, Lose, Merge, Flip, Pop }
        private readonly Dictionary<Sfx, AudioClip> _sfx = new Dictionary<Sfx, AudioClip>();
        private float _volume = .8f;

        private static AudioClip Tone(string name, float seconds, Func<float, float> frequency, Func<float, float> envelope, float harmonics = .25f)
        {
            int count = Mathf.CeilToInt(44100 * seconds); var samples = new float[count]; float phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count; phase += 2 * Mathf.PI * frequency(t) / 44100f;
                samples[i] = (Mathf.Sin(phase) + harmonics * Mathf.Sin(phase * 2)) * envelope(t) * .5f;
            }
            var clip = AudioClip.Create(name, count, 1, 44100, false); clip.SetData(samples, 0); return clip;
        }

        private AudioClip Clip(Sfx kind)
        {
            AudioClip clip;
            if (_sfx.TryGetValue(kind, out clip)) return clip;
            Func<float, float> pluck = t => Mathf.Min(1, t * 40) * Mathf.Pow(1 - t, 2.2f);
            switch (kind)
            {
                case Sfx.Tap: clip = Tone("tap", .06f, t => 660, pluck, .1f); break;
                case Sfx.Place: clip = Tone("place", .09f, t => 520 - 120 * t, pluck); break;
                case Sfx.Good: clip = Tone("good", .16f, t => t < .5f ? 660 : 880, pluck); break;
                case Sfx.Bad: clip = Tone("bad", .22f, t => 220 - 70 * t, t => Mathf.Min(1, t * 30) * (1 - t), .55f); break;
                case Sfx.Merge: clip = Tone("merge", .12f, t => 440 + 420 * t, pluck); break;
                case Sfx.Flip: clip = Tone("flip", .07f, t => 900 - 400 * t, pluck, .05f); break;
                case Sfx.Pop: clip = Tone("pop", .08f, t => 380 + 600 * t, pluck, .05f); break;
                case Sfx.Win: clip = Tone("win", .7f, t => t < .25f ? 523 : t < .5f ? 659 : t < .75f ? 784 : 1046, t => Mathf.Min(1, (t * 4 % 1) * 30) * Mathf.Pow(1 - (t * 4 % 1), 1.5f)); break;
                default: clip = Tone("lose", .6f, t => t < .33f ? 392 : t < .66f ? 330 : 262, t => Mathf.Min(1, (t * 3 % 1) * 30) * (1 - (t * 3 % 1))); break;
            }
            _sfx[kind] = clip; return clip;
        }

        private void Play(Sfx kind)
        {
            if (!_sound || _audio == null) return;
            _audio.PlayOneShot(Clip(kind), _volume);
            if ((kind == Sfx.Good || kind == Sfx.Merge) && _root != null)
            {
                // Sparkle burst where the player just tapped.
                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, Input.mousePosition, null, out local))
                    Art.Sparkle(_root, new Vector2(local.x - _root.rect.xMin, _root.rect.yMax - local.y), kind == Sfx.Good ? Ui.Gold : Ui.Accent, kind == Sfx.Good ? 16 : 10);
            }
            // Haptics only for meaningful events: light for progress, firm for errors and endings.
            int pulse = kind == Sfx.Bad ? 45 : kind == Sfx.Win ? 70 : kind == Sfx.Lose ? 60 : kind == Sfx.Good ? 22 : kind == Sfx.Merge ? 14 : kind == Sfx.Place ? 8 : 0;
            if (pulse > 0) Haptic(pulse);
        }

        private void Buzz()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (_haptics && Application.isMobilePlatform) Handheld.Vibrate();
#endif
        }

        // ---------- Records, levels, streaks ----------
        private static int Best(string key) { return SaveStore.GetInt("best." + key, -1); }

        // Returns true when `value` beats the stored record.
        private static bool RecordBest(string key, int value, bool lowerIsBetter)
        {
            int best = Best(key);
            bool better = best < 0 || (lowerIsBetter ? value < best : value > best);
            if (better) { SaveStore.SetInt("best." + key, value); SaveStore.Flush(); }
            return better;
        }

        private static int Level(string game) { return Mathf.Max(1, SaveStore.GetInt("level." + game, 1)); }
        private static void SetLevel(string game, int level) { SaveStore.SetInt("level." + game, Mathf.Max(1, level)); SaveStore.Flush(); }

        private static int Streak(string game, bool? result = null)
        {
            int streak = SaveStore.GetInt("streak." + game, 0);
            if (result.HasValue) { streak = result.Value ? streak + 1 : 0; SaveStore.SetInt("streak." + game, streak); SaveStore.SetInt("played." + game, SaveStore.GetInt("played." + game) + 1); if (result.Value) SaveStore.SetInt("won." + game, SaveStore.GetInt("won." + game) + 1); SaveStore.Flush(); }
            return streak;
        }

        private static string FormatTime(int seconds) { seconds = Mathf.Max(0, seconds); return seconds >= 3600 ? (seconds / 3600) + ":" + (seconds / 60 % 60).ToString("00") + ":" + (seconds % 60).ToString("00") : (seconds / 60) + ":" + (seconds % 60).ToString("00"); }

        // ---------- Game clocks ----------
        private sealed class GameClock { public string Key; public float Seconds; public bool Running = true; }
        private readonly Dictionary<string, GameClock> _clocks = new Dictionary<string, GameClock>();

        private GameClock ClockFor(string key)
        {
            GameClock clock;
            if (!_clocks.TryGetValue(key, out clock)) _clocks[key] = clock = new GameClock { Key = key, Seconds = SaveStore.GetInt("clock." + key, 0) };
            return clock;
        }

        private void ResetClock(string key) { var clock = ClockFor(key); clock.Seconds = 0; clock.Running = true; SaveStore.SetInt("clock." + key, 0); }
        private void PersistClocks() { foreach (var clock in _clocks.Values) SaveStore.SetInt("clock." + clock.Key, Mathf.FloorToInt(clock.Seconds)); SaveStore.Flush(); }
        private void OnApplicationPause(bool paused) { if (paused) PersistClocks(); AnalyticsApplicationPause(paused); }
        private void OnApplicationQuit() { PersistClocks(); AnalyticsExit("app_quit"); }

        private sealed class ClockTicker : MonoBehaviour
        {
            public GameClock Clock; public Text Label; private int _shown = -1;
            private void Update()
            {
                if (Clock == null || Label == null) return;
                if (Clock.Running) Clock.Seconds += Time.unscaledDeltaTime;
                int whole = Mathf.FloorToInt(Clock.Seconds);
                if (whole != _shown) { _shown = whole; Label.text = FormatTime(whole); }
            }
        }

        private void BindClock(Text label, GameClock clock, bool running)
        {
            clock.Running = running;
            label.text = FormatTime(Mathf.FloorToInt(clock.Seconds));
            var ticker = label.gameObject.AddComponent<ClockTicker>(); ticker.Clock = clock; ticker.Label = label;
        }

        // ---------- Overlays ----------
        private sealed class Stat
        {
            public string Label, Value; public bool Best;
            public Stat(string label, string value, bool best = false) { Label = label; Value = value; Best = best; }
        }

        private RectTransform OverlayCard(string name, float height, out RectTransform overlay)
        {
            overlay = Panel(_root, new Color(0, 0, 0, .62f)); overlay.name = name; Stretch(overlay);
            var card = Panel(overlay, Ui.Surface); card.name = name + ".Card";
            float top = Mathf.Max(200, (ScreenH - height) / 2);
            Place(card, 70, top, ScreenW - 140, height); RoundSurface(card, Ui.Surface, true);
            UiMotion.Fade(overlay, .18f); UiMotion.Pop(card, .03f, .26f);
            return card;
        }

        private void ShowResult(bool win, string title, string subtitle, Stat[] stats, string primaryLabel, Action primary, string secondaryLabel = null, Action secondary = null)
        {
            // Analytics: a win card always ends the attempt. Losses and draws
            // are reported by the game's own hook first (win=false also covers
            // draws and retry offers, so it is not interpreted here).
            if (win) AnalyticsSharedLevelEnd(GameOutcome.Win);
            primary = AnalyticsContinueAfter(primary);
            secondary = AnalyticsContinueAfter(secondary);
            // Approved recorded level-complete: dimmed praise, then the next
            // level starts by itself (no results card).
            if (win && Art.HasReferenceArtwork && primary != null && (primaryLabel == "NEXT LEVEL" || primaryLabel == "NEXT PUZZLE"))
            {
                ShowLevelPraise(primary);
                return;
            }
            // Celebrate on the board itself first, then bring in the result card.
            var board = _root.Find("Board") as RectTransform;
            if (win && board != null && !MotionInstant)
            {
                WinWave(board);
                int session = _screenSession;
                StartCoroutine(ResultAfter(session, .6f, () => ShowResultNow(win, title, subtitle, stats, primaryLabel, primary, secondaryLabel, secondary)));
                return;
            }
            ShowResultNow(win, title, subtitle, stats, primaryLabel, primary, secondaryLabel, secondary);
        }

        private void ShowResultNow(bool win, string title, string subtitle, Stat[] stats, string primaryLabel, Action primary, string secondaryLabel = null, Action secondary = null)
        {
            var existing = _root.Find("ResultOverlay"); if (existing != null) Destroy(existing.gameObject);
            int rows = stats == null ? 0 : stats.Length;
            // Paper card: heading, one line of detail, stat tiles side by side, then the buttons (same actions as before).
            var overlay = Panel(_root, PaperGameDim); overlay.name = "ResultOverlay"; Stretch(overlay);
            var layer = new GameObject("ResultOverlay.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            string detailText = Loc.T(subtitle ?? "");
            bool hasDetail = !string.IsNullOrEmpty(detailText);
            int cols = Mathf.Min(rows, 3), tileRows = rows == 0 ? 0 : (rows + cols - 1) / cols;
            const float tileH = 124, gap = 16;
            float cardH = 48 + 64 + (hasDetail ? 12 + 104 : 0) + (rows > 0 ? 28 + tileRows * tileH + (tileRows - 1) * gap : 0)
                + 36 + 88 + (secondaryLabel != null ? 16 + 88 : 0) + 8 + 72 + 24;
            float cardY = Mathf.Max(24, (ReviewHeight - cardH) / 2 - 24);
            var holder = new GameObject("Result.CardHolder", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(layer, false); Place(holder, 48, cardY, 624, cardH);
            var card = PaperCard(holder, 0, 0, 624, cardH, 32);
            float y = 48;
            var heading = ReviewText(card, Loc.T(title), 32, y, 560, 64, 52, PaperText);
            heading.alignment = TextAnchor.MiddleCenter; heading.raycastTarget = false;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 28; heading.resizeTextMaxSize = 52;
            y += 64;
            if (hasDetail)
            {
                var detail = ReviewText(card, detailText, 48, y + 12, 528, 104, 26, PaperText2, false);
                detail.alignment = TextAnchor.UpperCenter; detail.raycastTarget = false;
                detail.horizontalOverflow = HorizontalWrapMode.Wrap; detail.verticalOverflow = VerticalWrapMode.Overflow;
                y += 12 + 104;
            }
            if (rows > 0)
            {
                y += 28;
                float tileW = (528 - gap * (cols - 1)) / cols;
                for (int i = 0; i < rows; i++)
                {
                    float tx = 48 + (i % cols) * (tileW + gap), ty = y + (i / cols) * (tileH + gap);
                    bool best = stats[i].Best;
                    var edge = Panel(card, best ? PaperAccent : PaperHair2); edge.GetComponent<Image>().raycastTarget = false;
                    Place(edge, tx, ty, tileW, tileH); ReviewPlate(edge, best ? PaperAccent : PaperHair2, 22);
                    var tile = Panel(card, PaperPage); tile.GetComponent<Image>().raycastTarget = false;
                    Place(tile, tx + (best ? 3 : 2), ty + (best ? 3 : 2), tileW - (best ? 6 : 4), tileH - (best ? 6 : 4)); ReviewPlate(tile, PaperPage, best ? 19 : 20);
                    var label = ReviewText(card, Loc.T(stats[i].Label), tx + 8, ty + 14, tileW - 16, 32, 24, PaperText3, false);
                    label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                    label.resizeTextForBestFit = true; label.resizeTextMinSize = 14; label.resizeTextMaxSize = 24;
                    var value = ReviewText(card, stats[i].Value, tx + 8, ty + 50, tileW - 16, 60, 44, best ? PaperAccent : PaperText);
                    value.alignment = TextAnchor.MiddleCenter; value.raycastTarget = false;
                    value.resizeTextForBestFit = true; value.resizeTextMinSize = 20; value.resizeTextMaxSize = 44;
                }
                y += tileRows * tileH + (tileRows - 1) * gap;
            }
            y += 36;
            var go = PaperPrimaryButton(card, "Result.Primary", PaperMeSentence(Loc.T(primaryLabel)), 48, y, 528, 88, () => { CloseOverlay(overlay); primary(); }, 32, 24);
            y += 88;
            if (secondaryLabel != null)
            {
                y += 16;
                PaperSecondaryButton(card, "Result.Secondary", PaperMeSentence(Loc.T(secondaryLabel)), 48, y, 528, 88, PaperSurface, () => { CloseOverlay(overlay); if (secondary != null) secondary(); }, 32, 24);
                y += 88;
            }
            y += 8;
            var menu = ReviewButton(card, "Result.Menu", "", new Color(0, 0, 0, 0), () => { CloseOverlay(overlay); ShowLauncher(); }, 184, y, 256, 72);
            var menuText = menu.GetComponentInChildren<Text>(); if (menuText != null) UnityEngine.Object.Destroy(menuText.gameObject);
            var menuCaption = ReviewText(menu.transform, PaperT("Home", "MENU"), 0, 0, 256, 72, 28, PaperText2, false);
            menuCaption.alignment = TextAnchor.MiddleCenter; menuCaption.raycastTarget = false;
            _back = () => { CloseOverlay(overlay); ShowLauncher(); };
            Play(win ? Sfx.Win : Sfx.Lose);
            if (win) Confetti(overlay);
            if (!MotionInstant) { UiMotion.Fade(overlay, .18f); UiMotion.Pop(holder, .03f, .26f); }
        }

        private void CloseOverlay(RectTransform overlay)
        {
            if (overlay == null) return;
            overlay.gameObject.SetActive(false); Destroy(overlay.gameObject);
        }

        private void Confetti(RectTransform parent)
        {
            var random = new System.Random();
            Color[] colors = { Ui.Primary, Ui.Accent, Ui.Danger, Ui.Gold, new Color32(120, 150, 255, 255) };
            for (int i = 0; i < 46; i++)
            {
                var piece = Panel(parent, colors[i % colors.Length]); piece.GetComponent<Image>().raycastTarget = false;
                Place(piece, (float)random.NextDouble() * ScreenW, -40 - (float)random.NextDouble() * 200, 18 + random.Next(14), 26 + random.Next(16));
                UiMotion.Rise(piece, new Vector2(((float)random.NextDouble() - .5f) * 500, -(ScreenH + 300)), 1.6f + (float)random.NextDouble() * 1.4f, (float)random.NextDouble() * .5f);
            }
        }

        private void ShowHelp(string title, string body, string id = null)
        {
            if (Art.HasReferenceArtwork) { ShowHowToPlay(id, body); return; }
            AnalyticsTutorial(id);
            RectTransform overlay;
            var card = OverlayCard("HelpOverlay", Mathf.Min(ScreenH - 300, 420 + body.Length * .62f), out overlay);
            float width = ScreenW - 140, height = card.sizeDelta.y;
            var heading = Text(card, Loc.T(title.ToUpperInvariant()), 44, FontStyle.Bold, Ui.Text); heading.color = Ui.Primary;
            heading.alignment = TextAnchor.MiddleCenter; Place(heading.rectTransform, 40, 36, width - 80, 70);
            var text = Text(card, Loc.T(body), 31, FontStyle.Normal, Ui.Text); text.color = Ui.Text; text.alignment = TextAnchor.UpperLeft;
            text.lineSpacing = 1.12f; Place(text.rectTransform, 60, 130, width - 120, height - 280);
            var previousBack = _back;
            Action close = () => { CloseOverlay(overlay); _back = previousBack; };
            _back = close;
            var ok = Button(card, Loc.T("Got it"), Purple, close); ok.name = "Help.Close";
            Place(ok.GetComponent<RectTransform>(), 50, height - 140, width - 100, 100);
        }
    }
}
