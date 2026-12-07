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
        private static readonly Color SettingsTrack = new Color32(210, 210, 210, 255);   // Slider Background #D2D2D2
        private static readonly Color SettingsFill = new Color32(205, 137, 171, 255);    // Slider Fill #CD89AB
        private static readonly Color SettingsKnob = new Color32(147, 91, 152, 255);     // Handle / On knob #935B98
        private static readonly Color SettingsOnPill = new Color32(229, 191, 210, 255);  // On background #E5BFD2
        private static readonly Color SettingsOffPill = new Color32(210, 210, 210, 255); // Off background #D2D2D2
        private static readonly Color SettingsOffKnob = new Color32(96, 96, 96, 255);    // Off knob #606060
        private static readonly Color SettingsCheck = new Color32(173, 113, 178, 255);   // CheckIcon1/2 #AD71B2
        private static readonly Color SettingsCross = new Color32(132, 132, 132, 255);   // XIcon1/2 #848484
        private static readonly Color SettingsButtonShadow = new Color32(141, 85, 144, 255); // ButtonBackgrounds/Purple shadow #8D5590
        // DarkModeToggler text colours: light #525963, dark #FFFFFF.
        private static Color SettingsInk { get { return ReferenceDarkMode ? Color.white : (Color)new Color32(82, 89, 99, 255); } }
        private static Color SettingsTitleInk { get { return ReferenceDarkMode ? (Color)new Color32(241, 179, 144, 255) : (Color)new Color32(183, 100, 63, 255); } } // Title #B7643F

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

        // Unity Slider like the original: grey 10-unit rail, pink fill up to
        // the value, 25-unit purple knob, knob travel inset 10 units per side.
        private Slider ReferenceSettingsSlider(Transform parent, string name, Rect r, float minimum, float maximum, float current,
            bool wholeNumbers, Action<float> change)
        {
            var rect = Panel(parent, Color.clear); rect.name = name;
            Place(rect, r.x, r.y, r.width, r.height);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = minimum; slider.maxValue = maximum; slider.wholeNumbers = wholeNumbers;
            float rail = 10 * SettingsUnit, knob = 25 * SettingsUnit, inset = 10 * SettingsUnit;
            var track = Panel(rect, SettingsTrack); track.name = "Background";
            Place(track, 0, (r.height - rail) / 2, r.width, rail); ReviewPlate(track, SettingsTrack, rail / 2);
            track.GetComponent<Image>().raycastTarget = false;
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(rect, false); Place(fillArea, 0, (r.height - rail) / 2, r.width, rail);
            var fill = Panel(fillArea, SettingsFill); fill.name = "Fill"; Stretch(fill); ReviewPlate(fill, SettingsFill, rail / 2);
            fill.GetComponent<Image>().raycastTarget = false;
            var area = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(rect, false); Stretch(area);
            area.offsetMin = new Vector2(inset, 0); area.offsetMax = new Vector2(-inset, 0);
            // 50-unit invisible touch target with the visible 25-unit knob.
            var handle = Panel(area, Color.clear); handle.name = "Handle";
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.sizeDelta = new Vector2(knob * 2, 0);
            var dot = Panel(handle, SettingsKnob); dot.name = "Handle (1)";
            dot.anchorMin = dot.anchorMax = new Vector2(.5f, .5f); dot.sizeDelta = new Vector2(knob, knob); dot.anchoredPosition = Vector2.zero;
            dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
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
            dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
            Place(dot, (100 / 2f + (on ? 22.4f : -4.1f)) * SettingsUnit - knob / 2, pillY, knob, knob);
            if (!available)
            {
                // Not present in this offline build: visibly disabled, never simulated.
                button.interactable = false;
                UiMotion.Ensure<CanvasGroup>(button.gameObject).alpha = .55f;
            }
            return button;
        }

        private void BuildReferenceSettingsContents(RectTransform page)
        {
            EnsureReferenceSettingsPreferences();
            var viewport = Panel(page, Color.clear); viewport.name = "Settings.Viewport";
            Place(viewport, 0, 218, 720, Mathf.Max(200, ReviewHeight - 218));
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("Settings.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false);
            // The original centres its rows on the screen; shorter screens scroll.
            float pageHeight = Mathf.Max(ReviewHeight, 1612), height = pageHeight - 218, c = pageHeight / 2 - 218;
            Place(body, 0, 0, 720, height); scroll.content = body;
            var scenery = new GameObject("Reference.SettingsScenery", typeof(RectTransform), typeof(CanvasRenderer), typeof(ReferenceSettingsScenery)).GetComponent<ReferenceSettingsScenery>();
            scenery.transform.SetParent(body, false); Stretch(scenery.rectTransform);
            scenery.Dark = ReferenceDarkMode; scenery.OffsetY = (pageHeight - 1612) / 2; scenery.raycastTarget = false;

            SettingsLabel(body, Loc.T("Volume"), SettingsRect(c, -28.1f, 187.1f, 176.6f, 23.7f));
            ReferenceSettingsSlider(body, "Settings.Volume", SettingsRect(c, -.6f, 167.5f, 231.5f, 36.1f), 0, 1, _volume, false, value =>
            {
                _volume = value; PlayerPrefs.SetFloat("settings.volume", value); PlayerPrefs.Save();
            });
            ReferenceSettingsToggle(body, "Settings.Music", Loc.T("Music"), c, 125.6f, 126.3f, false, null, false);
            ReferenceSettingsToggle(body, "Settings.DarkMode", Loc.T("Dark Mode"), c, 88.7f, 88.7f, ReferenceDarkMode, () =>
            {
                PlayerPrefs.SetInt("settings.reference.darkmode", ReferenceDarkMode ? 0 : 1); PlayerPrefs.Save(); ShowVideoSettings();
            });
            ReferenceSettingsToggle(body, "Settings.Vibration", Loc.T("Vibration"), c, 50.8f, 50.2f, _haptics, () =>
            {
                _haptics = !_haptics; PlayerPrefs.SetInt("settings.haptics", _haptics ? 1 : 0); PlayerPrefs.Save(); Buzz(); ShowVideoSettings();
            });
            // TargetedAds wrapper (8.2, 13.8): label (-35.9, -0.7), toggle (74.5, 0).
            ReferenceSettingsToggle(body, "Settings.TargetedAds", Loc.T("Targeted Ads"), c, 13.1f, 13.8f, false, null, false);

            SettingsLabel(body, Loc.T("Resolution"), SettingsRect(c, -44.7f, -27.1f, 143.3f, 23.7f));
            float resolution = Mathf.Clamp(PlayerPrefs.GetFloat("settings.reference.resolution", 1), .5f, 1);
            var resolutionSlider = ReferenceSettingsSlider(body, "Settings.Resolution", SettingsRect(c, -49, -46.2f, 134.8f, 36.1f), .5f, 1, resolution, false, value =>
            {
                PlayerPrefs.SetFloat("settings.reference.resolution", value); PlayerPrefs.Save();
                ApplyReferenceResolution(value);
            });
#if UNITY_EDITOR
            resolutionSlider.interactable = false;
#endif
            SettingsLabel(body, Loc.T("Maximum FPS"), SettingsRect(c, -44.7f, -82.8f, 143.3f, 23.7f));
            int cap = ReferenceFpsPreference();
            ReferenceSettingsSlider(body, "Settings.MaximumFPS", SettingsRect(c, -49, -101.9f, 134.8f, 36.1f), 30, 120, cap, true, value =>
            {
                int limit = Mathf.RoundToInt(value); PlayerPrefs.SetInt("settings.reference.fps", limit); PlayerPrefs.Save();
                ApplyReferenceFrameLimit(limit);
            });
            BuildReferenceFpsCard(body, SettingsRect(c, 78.2f, -74.3f, 84.1f, 117.5f));

            SettingsLabel(body, Loc.T("Language"), SettingsRect(c, -44.7f, -131.8f, 143.3f, 23.7f));
            var dropdown = SettingsRect(c, -62.5f, -163.5f, 107.8f, 41.2f);
            BuildReferenceLanguageButton(body, dropdown);
            var additionalRect = SettingsRect(c, 62.9f, -163.5f, 107.1f, 41.2f);
            var shadow = Panel(body, SettingsButtonShadow); shadow.name = "Settings.Additional.Shadow";
            Place(shadow, additionalRect.x, additionalRect.y, additionalRect.width, additionalRect.height);
            ReviewPlate(shadow, SettingsButtonShadow, 16); shadow.GetComponent<Image>().raycastTarget = false;
            var additional = ReviewButton(body, "Settings.Additional", "", SettingsKnob,
                () => ShowReferenceAdditionalSettings(page), additionalRect.x, additionalRect.y, additionalRect.width, additionalRect.height - 3 * SettingsUnit);
            ReviewPlate(additional.GetComponent<RectTransform>(), SettingsKnob, 16);
            var additionalText = ReviewText(additional.transform, "ADDITIONAL\nSETTINGS", 15, 0, additionalRect.width - 30, additionalRect.height - 3 * SettingsUnit, 28, Color.white);
            additionalText.alignment = TextAnchor.MiddleCenter; additionalText.lineSpacing = .8f; additionalText.raycastTarget = false;
            additionalText.resizeTextForBestFit = true; additionalText.resizeTextMinSize = 20; additionalText.resizeTextMaxSize = 30;

            // Original footer slot (0, -255.4): "Our Terms and Privacy Policy."
            // Those are the publisher's policies, so this build states its own.
            // 2026-12-03: Firebase usage analytics (advertising ID disabled).
            // 2026-12-04: AdMob builds show ads (user option A), so they say so.
            var footerRect = SettingsRect(c, 0, -255.4f, 212.5f, 19.9f);
            string disclosure = AdsEnabled ? "ads and usage analytics" : "usage analytics, no ad tracking";
            var footer = ReviewText(body, "<color=#935B98>Pocket Arcade</color> · plays offline · " + disclosure, footerRect.x - 60, footerRect.y,
                footerRect.width + 120, footerRect.height, 30, SettingsInk);
            footer.alignment = TextAnchor.MiddleCenter; footer.supportRichText = true;
            footer.resizeTextForBestFit = true; footer.resizeTextMinSize = 22; footer.resizeTextMaxSize = 32;
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
            Debug.Log("ReferenceSettings language=" + Loc.Current + " setting=" + Loc.Setting + " dark=" + ReferenceDarkMode);
        }

        private void BuildReferenceFpsCard(RectTransform body, Rect r)
        {
            var card = Panel(body, ReferenceDarkMode ? new Color32(92, 67, 73, 255) : new Color32(237, 202, 177, 255)); // RoundedCorner #EDCAB1
            card.name = "Settings.LiveFPS"; Place(card, r.x, r.y, r.width, r.height); ReviewPlate(card, card.GetComponent<Image>().color, 36);
            card.GetComponent<Image>().raycastTarget = false;
            Color fpsInk = ReferenceDarkMode ? new Color32(242, 178, 149, 255) : new Color32(183, 100, 63, 255);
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

        // Original TMP_Dropdown: purple (#935B98) 107.8 x 41.2 units, flag in a
        // #FEF2E1 frame at 5.8 units, white caption (12 -> 8 units auto size).
        private void BuildReferenceLanguageButton(RectTransform body, Rect r)
        {
            int index = Loc.PickerIndex;
            var language = ReviewButton(body, "Settings.Language", "", SettingsKnob, () => ShowReferenceLanguagePicker(body, r), r.x, r.y, r.width, r.height);
            ReviewPlate(language.GetComponent<RectTransform>(), SettingsKnob, 16);
            var frame = Panel(language.transform, new Color32(254, 242, 225, 255)); frame.name = "FlagFrame";
            ReviewPlate(frame, frame.GetComponent<Image>().color, 9); frame.GetComponent<Image>().raycastTarget = false;
            Place(frame, 5.8f * SettingsUnit, (r.height - 16.8f * SettingsUnit) / 2, 23.4f * SettingsUnit, 16.8f * SettingsUnit);
            AddFlag(language.transform, Loc.PickerFlags[index], 7.3f * SettingsUnit, (r.height - 13.7f * SettingsUnit) / 2, 20.3f * SettingsUnit, 13.7f * SettingsUnit);
            var caption = ReviewText(language.transform, Loc.PickerNames[index], 35.15f * SettingsUnit, 7 * SettingsUnit, 67.7f * SettingsUnit, 28.2f * SettingsUnit, 32, Color.white);
            caption.name = "Settings.Language.Caption"; caption.alignment = TextAnchor.MiddleLeft; caption.lineSpacing = .8f; caption.raycastTarget = false;
            caption.resizeTextForBestFit = true; caption.resizeTextMinSize = 21; caption.resizeTextMaxSize = 32;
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
            var glow = Panel(popup, new Color32(150, 76, 50, 46)); glow.name = "FrameShadow";
            Place(glow, -10, -6, width + 20, height + 18); ReviewPlate(glow, glow.GetComponent<Image>().color, 30);
            glow.GetComponent<Image>().raycastTarget = false;
            Color background = ReferenceDarkMode ? new Color32(229, 191, 210, 255) : new Color32(255, 249, 239, 255);
            var panel = Panel(popup, background); panel.name = "Background"; Stretch(panel); ReviewPlate(panel, background, 22);
            Color ink = ReferenceDarkMode ? new Color32(44, 47, 48, 255) : new Color32(64, 70, 82, 255);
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
            dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
            Place(dot, on ? 30 + pillW - knob + 7 : 30, 20, knob, knob);
        }
    }
}
