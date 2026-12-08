using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        // Settings page measured from the ORIGINAL APK (level1 Main
        // "Popups/Settings": centre-anchored RectTransforms in a 600-unit-high
        // canvas, 1 unit = 1612/600 px at 720 x 1612) and checked against
        // recording 124327 frame 0. Rows keep the original order: Volume,
        // Music, Dark Mode, Vibration, Targeted Ads, Resolution, Maximum FPS
        // (+ live FPS card), Language dropdown. Services this offline build does
        // not have (music track, ads) stay visibly disabled; our extra working
        // options live behind "Additional settings" in the original's
        // Change-Privacy-Options button slot (hidden in the recording).
        private const float SettingsUnit = 1612f / 600f;
        private static readonly Color SettingsKnob = Grape.DayPrimary;     // Handle / On knob #935B98
        private static readonly Color SettingsOnPill = Grape.C(0xD6C2F5);  // On background #E5BFD2
        private static readonly Color SettingsOffPill = Grape.C(0xCFC6DE); // Off background #D2D2D2
        private static readonly Color SettingsOffKnob = Grape.DayMuted;    // Off knob #606060
        private static readonly Color SettingsCheck = Grape.DayPrimary;   // CheckIcon1/2 #AD71B2
        private static readonly Color SettingsCross = Grape.DayMuted;   // XIcon1/2 #848484
        // DarkModeToggler text colours: light #525963, dark #FFFFFF.
        private static Color SettingsInk { get { return ReferenceDarkMode ? Grape.NightInk : Grape.DayInk; } }

        private Action _referenceSettingsReturn;
        private bool _referencePreferencesApplied, _referenceSettingsClosing;
        private int _referenceNativeWidth, _referenceNativeHeight;

        private void ReturnFromReferenceSettings()
        {
            var destination = _referenceSettingsReturn;
            _referenceSettingsReturn = null;
            if (destination != null) destination(); else ShowLauncher();
        }

        // Original popup "Transizione": static fields 0.3 / 1.03 / 0.2 were
        // decoded (inferred: 0.3 s fade-in from 103 % scale, 0.2 s fade-out).
        // No recording shows the settings opening or closing.
        private void CloseReferenceSettings()
        {
            if (_referenceSettingsClosing) return;
            var page = _root.Find("VideoReview.Settings") as RectTransform;
            if (page == null || MotionInstant) { ReturnFromReferenceSettings(); return; }
            _referenceSettingsClosing = true;
            StartCoroutine(ReferenceSettingsTransition(page, false, () => { _referenceSettingsClosing = false; ReturnFromReferenceSettings(); }));
        }

        private IEnumerator ReferenceSettingsTransition(RectTransform page, bool opening, Action done)
        {
            int session = _screenSession;
            var group = UiMotion.Ensure<CanvasGroup>(page.gameObject);
            Vector3 baseScale = page.localScale;
            float duration = opening ? .3f : .2f, time = 0;
            while (time < duration)
            {
                if (page == null || session != _screenSession) { _referenceSettingsClosing = false; yield break; }
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration), eased = 1 - (1 - t) * (1 - t);
                group.alpha = opening ? eased : 1 - eased;
                if (opening && !UiMotion.Reduced) page.localScale = baseScale * Mathf.Lerp(1.03f, 1, eased);
                yield return null;
            }
            if (page != null) { group.alpha = opening ? 1 : 0; page.localScale = baseScale; }
            if (done != null) done();
        }

        private void EnsureReferenceSettingsPreferences()
        {
            if (_referencePreferencesApplied) return;
            _referencePreferencesApplied = true;
            _referenceNativeWidth = Mathf.Max(1, Screen.width);
            _referenceNativeHeight = Mathf.Max(1, Screen.height);
            ApplyReferenceFrameLimit(ReferenceFpsPreference());
            float scale = Mathf.Clamp(PlayerPrefs.GetFloat("settings.reference.resolution", 1), .5f, 1);
#if UNITY_WEBGL && !UNITY_EDITOR
            ApplyReferenceResolution(scale);
#else
            if (!Mathf.Approximately(scale, 1)) ApplyReferenceResolution(scale);
#endif
        }

        // Default Maximum FPS = the display's highest refresh rate (60, 90 or
        // 120 Hz panels), so scrolling and drags are as smooth and low-latency
        // as the screen allows. A value the player saved always wins.
        // (quality-20261127; previously a fixed 60.)
        private static int _displayRefresh;
        private static int DisplayRefreshCap()
        {
            if (_displayRefresh > 0) return _displayRefresh;
            double best = Screen.currentResolution.refreshRateRatio.value;
            var modes = Screen.resolutions;   // one allocation, cached result
            if (modes != null)
                for (int i = 0; i < modes.Length; i++)
                    if (modes[i].refreshRateRatio.value > best) best = modes[i].refreshRateRatio.value;
            if (double.IsNaN(best) || best < 30) best = 60;
            _displayRefresh = Mathf.Clamp(Mathf.RoundToInt((float)best), 30, 120);
            return _displayRefresh;
        }

        private static int ReferenceFpsPreference()
        {
            return Mathf.Clamp(PlayerPrefs.GetInt("settings.reference.fps", DisplayRefreshCap()), 30, 120);
        }

        private static void ApplyReferenceFrameLimit(float value)
        {
            int cap = Mathf.Clamp(Mathf.RoundToInt(value), 30, 120);
#if UNITY_WEBGL && !UNITY_EDITOR
            // Browsers pace frames with requestAnimationFrame (vSync); a cap at
            // or above the display rate keeps that path instead of timer pacing.
            if (cap >= DisplayRefreshCap()) { QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; return; }
#endif
            // Android/iOS ignore vSyncCount and pace to targetFrameRate (Swappy).
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = cap;
        }

        private void ApplyReferenceResolution(float scale)
        {
            scale = Mathf.Clamp(scale, .5f, 1);
#if UNITY_WEBGL && !UNITY_EDITOR
            ReferenceSettingsDisplay.SetWebResolution(scale);
#elif !UNITY_EDITOR
            // Desktop/mobile builds change the real output buffer, including
            // ScreenSpaceOverlay UI. This is not camera-only render scaling.
            Screen.SetResolution(Mathf.Max(240, Mathf.RoundToInt(_referenceNativeWidth * scale)),
                Mathf.Max(240, Mathf.RoundToInt(_referenceNativeHeight * scale)), Screen.fullScreenMode);
#endif
        }

        // Original centre-anchored rect (units) -> top-left rect in content px.
        private static Rect SettingsRect(float centreY, float x, float y, float width, float height)
        {
            float w = width * SettingsUnit, h = height * SettingsUnit;
            return new Rect(360 + x * SettingsUnit - w / 2, centreY - y * SettingsUnit - h / 2, w, h);
        }

        // Row title: 15 units (40 px) auto-sized down to 10.9 units (29 px).
        private Text SettingsLabel(Transform parent, string value, Rect r)
        {
            var label = ReviewText(parent, value, r.x, r.y, r.width, r.height, 40, SettingsInk);
            label.alignment = TextAnchor.UpperLeft; label.raycastTarget = false;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 29; label.resizeTextMaxSize = 40;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        // Cut-corner rail, purple fill and a white octagon knob (96 px invisible touch width).
        private Slider ReferenceSettingsSlider(Transform parent, string name, Rect r, float minimum, float maximum, float current,
            bool wholeNumbers, Action<float> change)
        {
            var rect = Panel(parent, Color.clear); rect.name = name;
            Place(rect, r.x, r.y, r.width, r.height);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = minimum; slider.maxValue = maximum; slider.wholeNumbers = wholeNumbers;
            const float rail = 16, knob = 44, inset = 20;
            var track = Panel(rect, SettingsRail); track.name = "Background";
            Place(track, 0, (r.height - rail) / 2, r.width, rail); ReviewPlate(track, SettingsRail, rail / 2);
            track.GetComponent<Image>().raycastTarget = false;
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(rect, false); Place(fillArea, 0, (r.height - rail) / 2, r.width, rail);
            var fill = Panel(fillArea, SettingsAccent); fill.name = "Fill"; Stretch(fill); ReviewPlate(fill, SettingsAccent, rail / 2);
            fill.GetComponent<Image>().raycastTarget = false;
            var area = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(rect, false); Stretch(area);
            area.offsetMin = new Vector2(inset, 0); area.offsetMax = new Vector2(-inset, 0);
            var handle = Panel(area, Color.clear); handle.name = "Handle";
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.sizeDelta = new Vector2(96, 0);
            var dot = Panel(handle, Color.white); dot.name = "Handle (1)";
            dot.anchorMin = dot.anchorMax = new Vector2(.5f, .5f); dot.sizeDelta = new Vector2(knob, knob); dot.anchoredPosition = Vector2.zero;
            dot.GetComponent<Image>().sprite = Grape.Octagon; dot.GetComponent<Image>().raycastTarget = false;
            GrapeDrop(dot, 4);
            var core = Panel(dot, SettingsAccent); core.name = "Core";
            core.anchorMin = core.anchorMax = new Vector2(.5f, .5f); core.sizeDelta = new Vector2(24, 24); core.anchoredPosition = Vector2.zero;
            core.GetComponent<Image>().sprite = Grape.Octagon; core.GetComponent<Image>().raycastTarget = false;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = dot.GetComponent<Image>();
            slider.SetValueWithoutNotify(current);
            slider.onValueChanged.AddListener(value => change(value));
            return slider;
        }

        // Original ButtonToggle (100 x 50 units): pill 48.8 x 25 units, knob
        // 25 units; On = pink pill, check left, purple knob overhanging right;
        // Off = grey pill, dark knob left, grey cross right.
        private Button ReferenceSettingsToggle(Transform parent, string name, string title, float centreY, float labelY, float toggleY,
            bool on, Action change, bool available = true)
        {
            SettingsLabel(parent, title, SettingsRect(centreY, -27.7f, labelY, 175.8f, 23.7f));
            var hit = SettingsRect(centreY, 82.7f, toggleY, 100, 50);
            var button = ReviewButton(parent, name, "", Color.clear, change ?? (() => { }), hit.x, hit.y, hit.width, hit.height);
            float pillW = 48.8f * SettingsUnit, pillH = 25 * SettingsUnit, knob = 25 * SettingsUnit;
            float pillX = (100 / 2f + 7.8f) * SettingsUnit - pillW / 2, pillY = (50 / 2f - 3.4f) * SettingsUnit - pillH / 2;
            var pill = Panel(button.transform, on ? SettingsOnPill : SettingsOffPill); pill.name = on ? "On" : "Off";
            Place(pill, pillX, pillY, pillW, pillH); ReviewPlate(pill, pill.GetComponent<Image>().color, pillH / 2);
            pill.GetComponent<Image>().raycastTarget = false;
            if (on) Glyph(button.transform, "check", SettingsCheck, pillX + 23, pillY + 21, 28, 28).Weight = 6.7f;
            else Glyph(button.transform, "cross", SettingsCross, pillX + 82, pillY + 22, 24, 24).Weight = 6.7f;
            var dot = Panel(button.transform, on ? SettingsKnob : SettingsOffKnob); dot.name = "CheckIcon";
            dot.GetComponent<Image>().sprite = Grape.Octagon; dot.GetComponent<Image>().raycastTarget = false;
            Place(dot, (100 / 2f + (on ? 22.4f : -4.1f)) * SettingsUnit - knob / 2, pillY, knob, knob);
            if (!available)
            {
                // Not present in this offline build: visibly disabled, never simulated.
                button.interactable = false;
                UiMotion.Ensure<CanvasGroup>(button.gameObject).alpha = .55f;
            }
            return button;
        }

        // Card layout of the approved Settings design (reskin/mockups/settings_rich.py, drawn at 1.5x).
        private static Color SettingsCardColor { get { return ReferenceDarkMode ? Grape.C(0x271A44) : Grape.C(0xF8F4FF); } }
        private static Color SettingsInner { get { return ReferenceDarkMode ? Grape.C(0x34245A) : Grape.C(0xFFFFFF); } }
        private static Color SettingsText { get { return ReferenceDarkMode ? Grape.C(0xF5F0FF) : Grape.C(0x1E0F4A); } }
        private static Color SettingsMutedText { get { return ReferenceDarkMode ? Grape.C(0xBFB0E4) : Grape.C(0x53448A); } }
        private static Color SettingsLine { get { return ReferenceDarkMode ? Grape.C(0x46346E) : Grape.C(0xE4DBF6); } }
        private static Color SettingsRail { get { return ReferenceDarkMode ? Grape.C(0x52407E) : Grape.C(0xD3CBE8); } }
        private static Color SettingsPillFill { get { return ReferenceDarkMode ? Grape.C(0x4A2E86) : Grape.C(0xEBDDFF); } }
        private static Color SettingsPillInk { get { return ReferenceDarkMode ? Grape.C(0xE2D2FF) : Grape.C(0x6B1FD6); } }
        private static Color SettingsIconInk { get { return ReferenceDarkMode ? Grape.C(0xC7A6FF) : Grape.C(0x7A2FE0); } }
        private static readonly Color SettingsAccent = Grape.C(0x7B34E4);
        private static Color SettingsPageTop { get { return ReferenceDarkMode ? Grape.C(0x3A1F78) : Grape.C(0x7F55D9); } }
        private static Color SettingsPageBottom { get { return ReferenceDarkMode ? Grape.C(0x120A24) : Grape.C(0xE7DFFB); } }

        private RectTransform SettingsBox(Transform parent, string name, float x, float y, float w, float h, Color fill, float radius, float depth)
        {
            var box = Panel(parent, fill); box.name = name; Place(box, x, y, w, h); ReviewPlate(box, fill, radius);
            box.GetComponent<Image>().raycastTarget = false;
            if (depth > 0) GrapeDrop(box, depth);
            return box;
        }

        private Text SettingsWord(Transform parent, string value, float x, float y, float w, float h, int size, Color tint, TextAnchor anchor)
        {
            var label = ReviewText(parent, value, x, y, w, h, size, tint);
            label.alignment = anchor; label.raycastTarget = false;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 16; label.resizeTextMaxSize = size;
            return label;
        }

        // Card with a badge and a heading; rows are placed inside it from y = 76.
        private RectTransform SettingsCard(Transform body, float y, float h, string title, string icon)
        {
            var card = SettingsBox(body, "Settings.Card." + icon, 27, y, 666, h, SettingsCardColor, 30, 8);
            var badge = SettingsBox(card, "Badge", 20, 14, 52, 44, SettingsAccent, 14, 4);
            GrapeGloss(badge, 14);
            GrapeArtImage(badge, icon, Color.white, 10, 6, 32, 32);
            SettingsWord(card, title, 86, 12, 556, 48, 30, SettingsText, TextAnchor.MiddleLeft);
            return card;
        }

        // Cut-corner pill with an octagon knob. Not available: visibly dimmed and never simulated.
        private Button SettingsSwitch(Transform parent, string name, float x, float y, bool on, Action change, bool available = true)
        {
            var button = ReviewButton(parent, name, "", Color.clear, change ?? (() => { }), x, y, 96, 72);
            var pill = SettingsBox(button.transform, on ? "On" : "Off", 12, 16, 72, 40, on ? SettingsAccent : SettingsRail, 16, 0);
            var knob = Panel(pill, Color.white); knob.name = "CheckIcon"; Place(knob, on ? 36 : 3, 3, 34, 34);
            knob.GetComponent<Image>().sprite = Grape.Octagon; knob.GetComponent<Image>().raycastTarget = false;
            GrapeDrop(knob, 3);
            if (!available)
            {
                button.interactable = false;
                UiMotion.Ensure<CanvasGroup>(button.gameObject).alpha = .55f;
            }
            return button;
        }

        private Text SettingsValuePill(Transform parent, float x, float y, string value)
        {
            var pill = SettingsBox(parent, "Value", x, y, 100, 44, SettingsPillFill, 14, 0);
            return SettingsWord(pill, value, 4, 0, 92, 44, 23, SettingsPillInk, TextAnchor.MiddleCenter);
        }

        private void SettingsThemeTile(Transform card, string name, string title, string icon, float x, Color fill, Color ink, Color iconInk, bool selected, int dark)
        {
            if (selected) SettingsBox(card, name + ".Ring", x - 5, 71, 291, 110, SettingsAccent, 24, 0);
            var button = ReviewButton(card, name, "", fill, () =>
            {
                PlayerPrefs.SetInt("settings.reference.darkmode", dark); PlayerPrefs.Save(); ShowVideoSettings();
            }, x, 76, 281, 100);
            ReviewPlate(button.GetComponent<RectTransform>(), fill, 20);
            GrapeArtImage(button.transform, icon, iconInk, 116, 8, 48, 48);
            SettingsWord(button.transform, title, 10, 56, 261, 38, 25, ink, TextAnchor.MiddleCenter);
            if (!selected) return;
            var mark = Panel(card, SettingsAccent); mark.name = name + ".Mark"; Place(mark, x + 258, 58, 40, 40);
            mark.GetComponent<Image>().sprite = Grape.Octagon; mark.GetComponent<Image>().raycastTarget = false;
            GrapeArtImage(mark, "check", Color.white, 7, 7, 26, 26);
        }

        private void SettingsRowDivider(Transform box, float y)
        {
            SettingsBox(box, "Line", 76, y, 536, 2, SettingsLine, 1, 0);
        }

        private void BuildReferenceFpsCard(RectTransform body, Rect r)
        {
            var card = Panel(body, SettingsPillFill);
            card.name = "Settings.LiveFPS"; Place(card, r.x, r.y, r.width, r.height); ReviewPlate(card, card.GetComponent<Image>().color, 36);
            card.GetComponent<Image>().raycastTarget = false;
            Color fpsInk = ReferenceDarkMode ? Grape.NightInk : Grape.DayPrimary;
            var counter = ReviewText(card, "--", 15, 8, 180, 60, 48, fpsInk);
            counter.gameObject.AddComponent<ReferenceSettingsDisplay>().Label = counter;
            var fpsLabel = ReviewText(card, "FPS", 15, 66, 160, 43, 33, fpsInk);
            // Short rounded streaks fanning from the landing point; drawn
            // before the ball so the ball covers their inner ends.
            var marks = new Graphic[4];
            float[] markX = { 46, 32, 181, 195 }, markAngle = { 40, 72, -40, -72 }, markLength = { 26, 20, 26, 20 };
            for (int i = 0; i < marks.Length; i++)
            {
                var mark = Panel(card, fpsInk); mark.name = "Reference.FPSImpact." + i;
                mark.anchorMin = mark.anchorMax = new Vector2(0, 1); mark.pivot = new Vector2(.5f, 0);
                mark.sizeDelta = new Vector2(8, markLength[i]);
                mark.anchoredPosition = new Vector2(markX[i], -302);
                mark.localRotation = Quaternion.Euler(0, 0, markAngle[i]);
                var markImage = mark.GetComponent<Image>(); markImage.raycastTarget = false;
                ReviewPlate(mark, fpsInk, 4); markImage.enabled = false;
                marks[i] = markImage;
            }
            // Palla: 40-unit white ball at (1.4, -44.3) of the scene, moving 60 units.
            var ball = Panel(card, Color.white); ball.name = "Reference.FPSBall";
            ball.GetComponent<Image>().sprite = ReviewDisc(); ball.GetComponent<Image>().raycastTarget = false;
            Place(ball, 60, 209, 107, 107);
            var bounce = card.gameObject.AddComponent<ReferenceSettingsFpsBall>();
            bounce.Ball = ball; bounce.ImpactMarks = marks;
            bounce.Left = 60; bounce.HighTop = 47; bounce.LowTop = r.height - 107;
            // Keep the readout above the ball: on short pages the card is
            // shorter and the ball otherwise covers the "FPS" label (quality-20261127).
            counter.transform.SetAsLastSibling(); fpsLabel.transform.SetAsLastSibling();
        }

        // Language row: flag, chosen language and a chevron; the picker opens next to pickerAnchor.
        private void BuildReferenceLanguageButton(RectTransform body, RectTransform row, Rect r, Rect pickerAnchor)
        {
            int index = Loc.PickerIndex;
            var language = ReviewButton(row, "Settings.Language", "", Color.clear, () => ShowReferenceLanguagePicker(body, pickerAnchor), r.x, r.y, r.width, r.height);
            AddFlag(language.transform, Loc.PickerFlags[index], 4, (r.height - 28) / 2, 42, 28);
            var caption = ReviewText(language.transform, Loc.PickerNames[index], 54, 0, r.width - 100, r.height, 24, SettingsMutedText);
            caption.name = "Settings.Language.Caption"; caption.alignment = TextAnchor.MiddleRight; caption.raycastTarget = false;
            caption.resizeTextForBestFit = true; caption.resizeTextMinSize = 18; caption.resizeTextMaxSize = 24;
            GrapeArtImage(language.transform, "chevron", SettingsText, r.width - 36, (r.height - 28) / 2, 28, 28);
        }

        private static void AddFlag(Transform parent, string sprite, float x, float y, float w, float h)
        {
            var icon = Art.ReferenceIcon(sprite);
            if (icon == null) return;
            var flag = new GameObject("Flag", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            flag.transform.SetParent(parent, false); flag.sprite = icon; flag.preserveAspect = true; flag.raycastTarget = false;
            Place(flag.rectTransform, x, y, w, h);
        }

        // Dropdown list (original "Template"): opens upward (no room below),
        // dropdown width, 25-unit rows with flag + native language name, the
        // chosen row marked by a 30 % purple pill, 0.15 s alpha fade, a
        // screen-wide blocker closes it. "System Language" is the original's
        // own first option text (English in every language; it has no entry
        // in the original string table).
        private void ShowReferenceLanguagePicker(RectTransform body, Rect anchor)
        {
            var old = body.Find("Settings.LanguagePicker.Blocker"); if (old != null) Destroy(old.gameObject);
            var blocker = ReviewButton(body, "Settings.LanguagePicker.Blocker", "", Color.clear, () => { }, 0, 0, 720, body.rect.height);
            Stretch(blocker.GetComponent<RectTransform>());
            Action previousBack = _back;
            Action close = () => { if (blocker != null) { blocker.gameObject.SetActive(false); Destroy(blocker.gameObject); } _back = previousBack; };
            blocker.onClick.RemoveAllListeners(); blocker.onClick.AddListener(() => close());
            _back = close;
            const int rows = 12;
            float rowHeight = 25 * SettingsUnit, padding = 7.6f * SettingsUnit;
            float height = rows * rowHeight + padding * 2, width = anchor.width;
            float top = anchor.y - 2.6f * SettingsUnit - height;
            if (top < 8) top = anchor.y + anchor.height + 2.6f * SettingsUnit; // fall back to opening downward
            var popup = Panel(blocker.transform, Color.clear); popup.name = "Settings.LanguagePicker";
            Place(popup, anchor.x, top, width, height);
            var glow = Panel(popup, Grape.C(0x221535, 60)); glow.name = "FrameShadow";
            Place(glow, -10, -6, width + 20, height + 18); ReviewPlate(glow, glow.GetComponent<Image>().color, 30);
            glow.GetComponent<Image>().raycastTarget = false;
            Color background = ReferenceDarkMode ? Grape.NightSurfaceHi : Grape.DaySurface;
            var panel = Panel(popup, background); panel.name = "Background"; Stretch(panel); ReviewPlate(panel, background, 22);
            Color ink = ReferenceDarkMode ? Grape.NightInk : Grape.DayInk;
            int selected = Loc.PickerIndex;
            for (int i = 0; i < rows; i++)
            {
                string code = Loc.PickerCodes[i];
                float y = padding + i * rowHeight;
                var row = ReviewButton(popup, "Language.Option." + code, "", Color.clear, () =>
                {
                    close();
                    Loc.SetLanguage(code);
                    ShowVideoSettings();
                }, 0, y, width, rowHeight);
                if (i == selected)
                {
                    var mark = Panel(row.transform, new Color(SettingsKnob.r, SettingsKnob.g, SettingsKnob.b, .3f)); mark.name = "Item Checkmark";
                    float markW = Mathf.Min(width - 16, 100.5f * SettingsUnit), markH = 20.1f * SettingsUnit;
                    Place(mark, (width - markW) / 2, (rowHeight - markH) / 2 + 3, markW, markH); ReviewPlate(mark, mark.GetComponent<Image>().color, markH / 2);
                    mark.GetComponent<Image>().raycastTarget = false;
                }
                AddFlag(row.transform, Loc.PickerFlags[i], 7.1f * SettingsUnit, (rowHeight - 13.8f * SettingsUnit) / 2 + 3, 20.5f * SettingsUnit, 13.8f * SettingsUnit);
                var label = ReviewText(row.transform, Loc.PickerNames[i], 84, 3, width - 92, rowHeight, 30, ink);
                label.alignment = TextAnchor.MiddleLeft; label.raycastTarget = false;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = 30;
            }
            if (!MotionInstant) UiMotion.Fade(popup, .15f);
            Debug.Log("ReferenceSettings languagePicker open selected=" + Loc.PickerCodes[selected]);
        }

        private void ShowReferenceAdditionalSettings(RectTransform page)
        {
            var overlay = Panel(page, new Color(0, 0, 0, .55f)); overlay.name = "Settings.AdditionalOverlay";
            Place(overlay, 0, 0, 720, ReviewHeight);
            // EEA/UK players (UMP "privacy options required") get a button to
            // review or change their ad consent; the card grows to fit it.
            bool privacy = GameAds.Service.PrivacyOptionsRequired;
            float extra = privacy ? 95 : 0;
            var card = Panel(overlay, ReviewCream); Place(card, 25, Mathf.Max(235, (ReviewHeight - 690 - extra) / 2), 670, 690 + extra);
            ReviewPlate(card, ReviewCream, 32);
            Action close = () => { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); _back = CloseReferenceSettings; };
            _back = close;
            var heading = ReviewText(card, "ADDITIONAL SETTINGS", 32, 25, 600, 60, 34, SettingsInk);
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 24; heading.resizeTextMaxSize = 34;
            Action reopen = () => { ShowVideoSettings(); ShowReferenceAdditionalSettings(_root.GetChild(_root.childCount - 1).GetComponent<RectTransform>()); };
            AdditionalToggle(card, "Settings.Sound", "Sound effects", 110, _sound, () =>
            {
                _sound = !_sound; PlayerPrefs.SetInt("settings.sound", _sound ? 1 : 0); PlayerPrefs.Save(); reopen();
            });
            AdditionalToggle(card, "Settings.ReduceMotion", "Reduce motion", 215, UiMotion.Reduced, () =>
            {
                UiMotion.Reduced = !UiMotion.Reduced; PlayerPrefs.SetInt("settings.reducedmotion", UiMotion.Reduced ? 1 : 0); PlayerPrefs.Save(); reopen();
            });
            // "Colorblind mode" is the original app's own term for this kind of
            // option; here it adds symbols to Water Sort colours.
            AdditionalToggle(card, "Settings.ColourSymbols", Loc.T("Colorblind mode"), 320, PlayerPrefs.GetInt("review.coloursymbols", 0) != 0, () =>
            {
                PlayerPrefs.SetInt("review.coloursymbols", PlayerPrefs.GetInt("review.coloursymbols", 0) == 0 ? 1 : 0); PlayerPrefs.Save(); reopen();
            });
            string adsLine = AdsEnabled ? "Music is not part of this build; videos and ads need a connection." : "Music and targeted ads are not part of this offline build.";
            var note = ReviewText(card, "Colorblind mode adds symbols to Water Sort colours.\n" + adsLine + "\nVibration works in the Android app; FPS depends on the display.\nSaved games and records are preserved.", 47, 410, 590, 150, 23, SettingsInk, false);
            note.alignment = TextAnchor.UpperLeft;
            if (privacy)
            {
                var options = ReviewButton(card, "Settings.PrivacyOptions", Loc.T("Privacy options"), SettingsKnob,
                    () => GameAds.Service.ShowPrivacyOptions(null), 47, 575, 574, 75);
                options.GetComponentInChildren<Text>().color = Color.white; ReviewPlate(options.GetComponent<RectTransform>(), SettingsKnob, 20);
            }
            // No destructive reset is offered until all legacy/profile record
            // keys can be cleared consistently without desynchronising saves.
            var done = ReviewButton(card, "Settings.Additional.Close", Loc.T("OK"), SettingsKnob, close, 47, 575 + extra, 574, 75);
            done.GetComponentInChildren<Text>().color = Color.white; ReviewPlate(done.GetComponent<RectTransform>(), SettingsKnob, 20);
            if (!MotionInstant) { UiMotion.Fade(overlay, .15f); UiMotion.Pop(card, 0, .22f); }
        }

        private void AdditionalToggle(RectTransform card, string name, string title, float y, bool on, Action change)
        {
            var label = ReviewText(card, title, 47, y + 9, 440, 55, 40, SettingsInk);
            label.raycastTarget = false; label.resizeTextForBestFit = true; label.resizeTextMinSize = 26; label.resizeTextMaxSize = 40;
            float pillW = 48.8f * SettingsUnit, pillH = 25 * SettingsUnit, knob = 25 * SettingsUnit;
            var button = ReviewButton(card, name, "", Color.clear, change, 480, y - 20, 170, 107);
            var pill = Panel(button.transform, on ? SettingsOnPill : SettingsOffPill);
            Place(pill, 30, 20, pillW, pillH); ReviewPlate(pill, pill.GetComponent<Image>().color, pillH / 2); pill.GetComponent<Image>().raycastTarget = false;
            if (on) Glyph(button.transform, "check", SettingsCheck, 53, 41, 28, 28).Weight = 6.7f;
            else Glyph(button.transform, "cross", SettingsCross, 112, 42, 24, 24).Weight = 6.7f;
            var dot = Panel(button.transform, on ? SettingsKnob : SettingsOffKnob);
            dot.GetComponent<Image>().sprite = Grape.Octagon; dot.GetComponent<Image>().raycastTarget = false;
            Place(dot, on ? 30 + pillW - knob + 7 : 30, 20, knob, knob);
        }
    }
}
