using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp : MonoBehaviour
    {
        // Legacy role colors. Inside games they map to the Pocket Arcade skin
        // (Purple = primary, Ink = secondary, Mint = accent, Coral = warm/danger).
        private static readonly Color Background = new Color32(18, 22, 30, 255);
        private static readonly Color Ink = new Color32(37, 45, 38, 255);
        private static readonly Color Purple = new Color32(64, 99, 64, 255);
        private static readonly Color Coral = new Color32(169, 105, 70, 255);
        private static readonly Color Mint = new Color32(120, 147, 94, 255);
        private static Font _font;
        private RectTransform _root;
        private NumberSumsPuzzle _sums;
        private MatchingNumbersBoard _matching;
        private SlidingPuzzleBoard _sliding;
        private MemoryBoard _memory;
        private int _screenSession;
        private int _lives = 3;
        private int _hintSecond = -1;
        private bool _haptics;
        private bool _sound;
        private AudioSource _audio;
        private AudioClip _tapClip;
        private Action _back;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (FindFirstObjectByType<PocketArcadeApp>() != null) return;
            new GameObject("Pocket Arcade Offline").AddComponent<PocketArcadeApp>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            // Before any screen: analytics must be configured before the first event.
            ConfigureFirebaseAnalytics();
            // Ads (Android AdMob builds only): consent check, then ad loading.
            ConfigureAdMob();
            // Saved Maximum FPS, or the display's own refresh rate (60/90/120 Hz)
            // until the player picks one (quality-20261127).
            ApplyReferenceFrameLimit(ReferenceFpsPreference());
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _haptics = PlayerPrefs.GetInt("settings.haptics", 1) != 0;
            _sound = PlayerPrefs.GetInt("settings.sound", 1) != 0;
            _volume = Mathf.Clamp01(PlayerPrefs.GetFloat("settings.volume", .8f));
            UiMotion.Reduced = PlayerPrefs.GetInt("settings.reducedmotion", 0) != 0;
            _audio = gameObject.AddComponent<AudioSource>();
            gameObject.AddComponent<AudioListener>();
            _audio.playOnAwake = false;
            _audio.volume = 0.5f;
            _tapClip = Clip(Sfx.Tap);
            // Each screen restores its selected difficulty profile on first entry.
            // Loading here would bind a model before the shared setup selects a tier.
            EnsureEventSystem();
            BuildCanvas();
            ShowLauncher();
#if POCKET_ARCADE_DEVELOPMENT_PREVIEW
            Debug.Log("PocketArcade development preview ready: " + PlayableGames().Length + " playable modules.");
#endif
        }

        private static void EnsureEventSystem()
        {
            var system = FindFirstObjectByType<EventSystem>();
            if (system == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(events);
                system = events.GetComponent<EventSystem>();
            }
            // Unity's default 10 px drag threshold is ~0.6 mm on a 420 dpi phone,
            // so a resting finger turned taps on the scrolling menu into drags.
            // Use Android's own touch slop (8 dp) instead (quality-20261127).
            float dpi = Screen.dpi;
            system.pixelDragThreshold = dpi > 0 ? Mathf.Max(10, Mathf.RoundToInt(8f * dpi / 160f)) : 10;
        }

        private CanvasScaler _scaler;
        private Image _backdrop;
        private int _layoutWidth, _layoutHeight;
        private Rect _layoutSafeArea;
        private float _layoutChangedAt = -1;
        private Vector2 _layoutRootSize;

        private void BuildCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            _scaler = canvasObject.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1080, 1920);
            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            backdrop.SetParent(canvasObject.transform, false); Stretch(backdrop);
            _backdrop = backdrop.GetComponent<Image>();
            _backdrop.color = Ui.Bg; _backdrop.raycastTarget = false;
            var safeArea = new GameObject("Safe area", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(canvasObject.transform, false);
            _root = safeArea;
            ApplyScreenLayout();
            Canvas.ForceUpdateCanvases();
        }

        // Screens at least 16:9 tall fill the width (all phones, 720 x 1280
        // included). Shorter or wider windows (16:10 / 4:3 tablets, foldables,
        // split screen, landscape) get a centred 1080-unit column matched to the
        // height, so a reference page is never shorter than on a 16:9 phone.
        private const float ColumnAspect = 1.76f;

        private void ApplyScreenLayout()
        {
            _layoutWidth = Screen.width; _layoutHeight = Screen.height; _layoutSafeArea = Screen.safeArea;
            float width = Mathf.Max(1, _layoutWidth), height = Mathf.Max(1, _layoutHeight);
            var area = _layoutSafeArea;
            if (area.width < 1 || area.height < 1) area = new Rect(0, 0, width, height);
            bool column = height < width * ColumnAspect;
            _scaler.matchWidthOrHeight = column ? 1f : 0f;
            var safeArea = _root;
            safeArea.anchorMin = new Vector2(area.xMin / width, area.yMin / height);
            safeArea.anchorMax = new Vector2(area.xMax / width, area.yMax / height);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
            if (column)
            {
                // Centered 1080-wide column on landscape/tablet screens, kept
                // inside the horizontal safe area.
                float centre = (area.center.x / width);
                safeArea.anchorMin = new Vector2(centre, safeArea.anchorMin.y); safeArea.anchorMax = new Vector2(centre, safeArea.anchorMax.y);
                safeArea.sizeDelta = new Vector2(1080, safeArea.sizeDelta.y);
            }
            // Our screens use positions measured on 720 x 1612 recordings, which
            // include that phone's own top inset (~80 px above the menu TitleBar:
            // line at y 210, TitleBar 50 units = 134 px). The original adds only
            // the device's real safe area (KeepInSafeArea), so extend our root up by
            // the recorded inset: the real safe area stays the only top padding.
            safeArea.offsetMax = new Vector2(safeArea.offsetMax.x, safeArea.offsetMax.y + RecordedTopInset * 1080f / 720f);
        }

        // Window size or safe area changed (split screen, foldable fold/unfold,
        // desktop windowing, browser resize, cutout rotation). The scaler and
        // root follow immediately; the launcher and settings, which hold no game
        // state, are rebuilt once the size has been stable for 0.3 s. Game
        // screens keep their state and re-layout on the next screen change.
        private void TrackScreenLayout()
        {
            if (_scaler == null || _root == null) return;
            if (Screen.width != _layoutWidth || Screen.height != _layoutHeight || Screen.safeArea != _layoutSafeArea)
            {
                if (_layoutChangedAt < 0) _layoutRootSize = _root.rect.size;
                ApplyScreenLayout();
                _layoutChangedAt = Time.unscaledTime;
                return;
            }
            if (_layoutChangedAt < 0 || Time.unscaledTime - _layoutChangedAt < .3f) return;
            _layoutChangedAt = -1;
            Canvas.ForceUpdateCanvases();
            // A pure resolution change (Resolution slider, browser zoom) keeps
            // the same layout units: nothing to rebuild.
            var size = _root.rect.size;
            if (Mathf.Abs(size.x - _layoutRootSize.x) < 2 && Mathf.Abs(size.y - _layoutRootSize.y) < 2) return;
            Debug.Log("PocketArcade layout changed: " + _layoutWidth + "x" + _layoutHeight + " root=" + Mathf.RoundToInt(size.x) + "x" + Mathf.RoundToInt(size.y));
            if (_root.Find("VideoReview.Launcher") != null) ShowLauncher();
            else if (_root.Find("VideoReview.Settings") != null && !_referenceSettingsClosing) ShowVideoSettings();
        }

        // Areas outside the root (tablet side columns, system-bar insets with
        // edge-to-edge drawing) take the current page colour instead of a
        // fixed dark strip.
        private void SyncBackdrop()
        {
            if (_backdrop == null || _root == null) return;
            for (int i = 0; i < _root.childCount; i++)
            {
                var child = _root.GetChild(i);
                if (!child.gameObject.activeSelf) continue;
                var image = child.GetComponent<Image>();
                if (image == null) return;
                var tint = image.color; tint.a = 1;
                if (_backdrop.color != tint) _backdrop.color = tint;
                return;
            }
        }

        // Top inset baked into the recorded layouts (720-unit space); see the safe-area setup.
        private const float RecordedTopInset = 80f;

        private void Clear()
        {
            for (var index = _root.childCount - 1; index >= 0; index--)
            {
                var child = _root.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            var page = Panel(_root, _gameSkin != null ? _gameSkin.Page * 1.25f : Ui.Bg * 1.3f);
            page.GetComponent<Image>().sprite = Art.Gradient; page.GetComponent<Image>().type = Image.Type.Simple;
            var pageColor = page.GetComponent<Image>().color; pageColor.a = 1; page.GetComponent<Image>().color = pageColor;
            Stretch(page);
        }

        private void ShowLauncher()
        {
            AnalyticsExit("menu");
            _gameSkin = null;
            _lastScreenId = null;
            _screenSession++;
            _back = null;
            PersistClocks();
            Clear();
            if (VideoReviewEnabled || Art.HasReferenceArtwork) { BuildVideoLauncher(); return; }
            BuildIllustratedLauncher();
        }

        private void ShowSettings()
        {
            if (VideoReviewEnabled || Art.HasReferenceArtwork) { ShowVideoSettings(true); return; }
            _gameSkin = null;
            _screenSession++;
            Clear();
            TopBar("Settings", ShowLauncher);
            float y = 230;
            Button Toggle(string label, bool on, Action change)
            {
                var row = Panel(_root, Ui.Surface); RoundSurface(row, Ui.Surface); row.GetComponent<Image>().raycastTarget = false;
                Place(row, 60, y, ScreenW - 120, 130);
                var button = Button(_root, label + ": " + (on ? "ON" : "OFF"), on ? Ui.Accent : Ui.SurfaceHi, change);
                RoundSurface(button.GetComponent<RectTransform>(), on ? Ui.Accent : Ui.SurfaceHi);
                button.GetComponentInChildren<Text>().color = on ? Ui.PaperInk : Ui.Text;
                button.GetComponentInChildren<Text>().fontSize = 34;
                Place(button.GetComponent<RectTransform>(), 76, y + 14, ScreenW - 152, 102);
                y += 152;
                return button;
            }
            Toggle("SOUND", _sound, () =>
            {
                _sound = !_sound; PlayerPrefs.SetInt("settings.sound", _sound ? 1 : 0); PlayerPrefs.Save();
                Play(Sfx.Good); ShowSettings();
            });
            Toggle("VIBRATION", _haptics, () =>
            {
                _haptics = !_haptics; PlayerPrefs.SetInt("settings.haptics", _haptics ? 1 : 0); PlayerPrefs.Save();
                Haptic(30); ShowSettings();
            });
            Toggle("REDUCE MOTION", UiMotion.Reduced, () =>
            {
                UiMotion.Reduced = !UiMotion.Reduced; PlayerPrefs.SetInt("settings.reducedmotion", UiMotion.Reduced ? 1 : 0); PlayerPrefs.Save();
                ShowSettings();
            }).name = "Settings.ReduceMotion";
            var volumeLabel = Text(_root, "VOLUME", 30, FontStyle.Bold, Ui.Muted); volumeLabel.color = Ui.Muted;
            Place(volumeLabel.rectTransform, 70, y, 400, 50);
            y += 60;
            string[] names = { "LOW", "MEDIUM", "HIGH" }; float[] levels = { .35f, .65f, 1f };
            float width = (ScreenW - 120 - 40) / 3;
            for (int i = 0; i < 3; i++)
            {
                float level = levels[i]; bool active = Mathf.Abs(_volume - level) < .1f || (i == 1 && _volume > .5f && _volume < .9f);
                var choice = Button(_root, names[i], active ? Ui.Primary : Ui.Surface, () =>
                { _volume = level; PlayerPrefs.SetFloat("settings.volume", level); PlayerPrefs.Save(); Play(Sfx.Good); ShowSettings(); });
                choice.name = "Settings.Volume." + i;
                RoundSurface(choice.GetComponent<RectTransform>(), active ? Ui.Primary : Ui.Surface);
                choice.GetComponentInChildren<Text>().color = active ? Ui.OnPrimary : Ui.Text;
                Place(choice.GetComponent<RectTransform>(), 60 + i * (width + 20), y, width, 96);
            }
            y += 150;
            var reset = Button(_root, "RESET RECORDS", Ui.Surface, () => Confirm("Reset records?", "Best times, scores, levels and streaks return to zero. Saved games stay.", () =>
            {
                foreach (var game in PlayableGames())
                    foreach (var prefix in new[] { "best.", "level.", "streak.", "played.", "won." })
                        foreach (var suffix in new[] { "", ".0", ".1", ".2", ".3" }) SaveStore.Delete(prefix + game.Id + suffix);
                SaveStore.Flush(); ShowSettings(); Toast("Records cleared");
            }));
            reset.name = "Settings.ResetRecords";
            RoundSurface(reset.GetComponent<RectTransform>(), Ui.Surface); reset.GetComponentInChildren<Text>().color = Ui.Danger;
            Place(reset.GetComponent<RectTransform>(), 60, y, ScreenW - 120, 100);
            y += 150;
            var description = Text(_root, "All " + PlayableGames().Length + " games play fully offline. Progress saves on this device and resumes where you left off.\n\nPocket Arcade Offline", 30, FontStyle.Normal, Ui.Muted);
            description.color = Ui.Muted; description.alignment = TextAnchor.UpperCenter;
            Place(description.rectTransform, 90, y, ScreenW - 180, 260);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && _back != null) _back();
            TrackScreenLayout();
        }

        private void LateUpdate()
        {
            SyncBackdrop();
        }

        // Original in-game confirmation popups (APK level1 Game/RestartPopup,
        // ConfirmClosePopup, ResumeGamePopup and per-game RewardedVideoConfirmation;
        // parity pass 2026-11-26): a full-screen #332A3A dim at alpha F2 with no
        // card, a yellow #FFBF2F title (30 u -> ~80 px, centre y ~438), a white
        // description (16 u, centre y ~846) and two 96.7 x 45 u (260 x 121 px)
        // lip buttons 12 u apart at centre y ~1128, labelled "NO" / "YES".
        // Button colours follow the APK variants: restart (No green, Yes red),
        // quit "Are you sure?" (No red, Yes purple), token/rewarded (No red,
        // Yes green). Not observed in a recording [D only]; buttons reuse the
        // recorded Level Failed fills.
        private void Confirm(string title, string message, Action confirmed)
        {
            var overlay = Panel(_root, new Color(51 / 255f, 42 / 255f, 58 / 255f, 242 / 255f));
            overlay.gameObject.name = "ConfirmationOverlay";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("ConfirmationOverlay.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            // APK popups are centre-anchored.
            float shift = (ReviewHeight - 1612) * .5f;
            string key = (title ?? "").ToLowerInvariant();
            bool restart = key.Contains("restart") || key.Contains("new ") || key.Contains("reset") || key.Contains("start");
            bool reward = !restart && (key.StartsWith("use ") || key.Contains("free") || key.Contains("token"));
            Color green = ShellGreen, greenLip = new Color32(30, 146, 56, 255);
            Color red = ShellCoral, redLip = new Color32(211, 106, 89, 255);
            Color purple = ShellPurpleButton, purpleLip = new Color32(138, 85, 144, 255);
            Color noFill = restart ? green : red, noLip = restart ? greenLip : redLip;
            Color yesFill = restart ? red : reward ? green : purple, yesLip = restart ? redLip : reward ? greenLip : purpleLip;
            var heading = ReviewText(layer, Loc.T(title), 20, 388 + shift, 680, 110, 80, new Color32(255, 191, 47, 255));
            heading.name = "ConfirmationOverlay.Title"; heading.alignment = TextAnchor.MiddleCenter;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 34; heading.resizeTextMaxSize = 80;
            var detail = ReviewText(layer, Loc.T(message), 50, 770 + shift, 620, 152, 40, Color.white);
            detail.name = "ConfirmationOverlay.Description"; detail.alignment = TextAnchor.MiddleCenter;
            detail.resizeTextForBestFit = true; detail.resizeTextMinSize = 22; detail.resizeTextMaxSize = 40;
            var previousBack = _back;
            Action cancel = () => { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); _back = previousBack; };
            _back = cancel;
            ShellLipButton(layer, "Confirm.No", Loc.T("No").ToUpperInvariant(), noFill, noLip, 84, 1068 + shift, 260, 121, cancel, 46);
            ShellLipButton(layer, "Confirm.Yes", Loc.T("Yes").ToUpperInvariant(), yesFill, yesLip, 376, 1068 + shift, 260, 121,
                () => { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); _back = previousBack; confirmed(); }, 46);
            if (!MotionInstant) UiMotion.Fade(overlay, .25f);
        }

        private void TopBar(string title, Action back)
        {
            _back = back;
            var backButton = Button(_root, "<", new Color(1, 1, 1, .12f), back);
            backButton.name = "TopBar.Back";
            RoundSurface(backButton.GetComponent<RectTransform>(), new Color(1, 1, 1, .12f));
            var label = backButton.GetComponentInChildren<Text>(); label.fontSize = 58; label.color = Color.clear;
            var arrow = Glyph(backButton.transform, "arrow0", Color.white, 24, 24, 56, 56); arrow.Weight = 6;
            Place(backButton.GetComponent<RectTransform>(), 30, 34, 104, 104);
            var heading = Text(_root, title, 50, FontStyle.Bold, Ui.Text);
            heading.color = Color.white; heading.name = "TopBar.Title";
            heading.alignment = TextAnchor.MiddleCenter;
            Place(heading.rectTransform, 160, 30, -160, 80);
        }

        private static RectTransform Panel(Transform parent, Color color)
        {
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private static Text Text(Transform parent, string value, int size, FontStyle style, Color color)
        {
            // CrispText: glyphs rasterised at their real on-screen size (scaled pages).
            var text = new GameObject("Text", typeof(RectTransform), typeof(CrispText)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            // Lilita One for bold titles and labels, Baloo 2 for body text.
            var display = style == FontStyle.Bold ? Art.TitleFont : Art.BodyFont;
            text.font = display != null ? display : _font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = display != null ? FontStyle.Normal : style;
            text.color = _gameSkin != null && color == Ink ? _gameSkin.Text :
                _gameSkin != null && color == Coral ? Ui.Danger : color;
            text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private Button Button(Transform parent, string label, Color color, Action action)
        {
            var buttonObject = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.GetComponent<Image>().color = color;
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            if (_gameSkin != null)
            {
                Color fill = color == Purple ? _gameSkin.Primary : color == Ink ? _gameSkin.Secondary : color == Mint ? _gameSkin.Hint : color == Coral ? Ui.Danger : color;
                RoundSurface(buttonObject.GetComponent<RectTransform>(), fill);
                var states = button.colors; states.fadeDuration = .08f; states.selectedColor = Color.white;
                states.disabledColor = new Color(.6f, .6f, .6f, .45f); button.colors = states;
            }
            button.onClick.AddListener(() =>
            {
                // Ignore taps while a move animation is still playing.
                if (_animating) return;
                if (_sound) _audio.PlayOneShot(_tapClip, _volume * .7f);
                action();
            });
            var text = Text(buttonObject.transform, label, 30, FontStyle.Bold, ReadableOn(button.image.color));
            text.color = button.image.color.a < .3f ? Color.white : ReadableOn(button.image.color);
            text.alignment = TextAnchor.MiddleCenter;
            Stretch(text.rectTransform);
            buttonObject.AddComponent<PressScale>();
            if (_gameSkin != null) buttonObject.AddComponent<GameplayControlFocus>();
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(width < 0 ? 1 : 0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width < 0 ? width - x : width, height);
        }

        // Centered pivot variant for elements that scale/flip around their middle.
        private static void PlaceCentered(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x + width / 2, -y - height / 2);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
