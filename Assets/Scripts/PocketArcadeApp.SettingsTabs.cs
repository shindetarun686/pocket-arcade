using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Settings in two tabs: "Basics" (control room) and "Play & About".
    // Every existing preference keeps its key and behaviour.
    public sealed partial class PocketArcadeApp
    {
        private int _settingsTab;
        private const string DefaultDifficultyKey = "home.defaultDifficulty";

        private void BuildReferenceSettingsContents(RectTransform page)
        {
            EnsureReferenceSettingsPreferences();
            float h = ReviewHeight;
            PaperMeHeader(page, Loc.Current == "en" ? "Settings" : PaperMeSentence(Loc.T("SETTINGS")), "TopBar.Back", CloseReferenceSettings);
            PaperMeTabs(page, 190, _settingsTab, "Basics", "Play & About", "Settings.Tab.", tab => { _settingsTab = tab; ShowVideoSettings(); });

            // Opened from Home: the Home bottom bar stays, with Settings active.
            bool withNav = _referenceSettingsReturn == null;
            float navH = withNav ? 128 : 0;
            const float top = 262;
            var viewport = Panel(page, Color.clear); viewport.name = "Settings.Viewport";
            Place(viewport, 0, top, 720, Mathf.Max(200, h - top - navH));
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("Settings.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false); scroll.content = body;

            float end = _settingsTab == 0 ? BuildSettingsBasics(page, body) : BuildSettingsPlayAbout(page, body);
            Place(body, 0, 0, 720, Mathf.Max(end, h - top - navH));
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
            if (withNav) HomeNav(page, HomeTabHome, h, navH, 3);
            Debug.Log("ReferenceSettings language=" + Loc.Current + " setting=" + Loc.Setting + " dark=" + ReferenceDarkMode);
        }

        // Icon and title at the left of a 112-high row that starts at rowY inside a card.
        private void PaperMeRowHead(Transform card, float rowY, string icon, string title, Color ink)
        {
            float labelX = 32;
            if (!string.IsNullOrEmpty(icon)) { PaperIcon(card, icon, 32, rowY + 34, 44, PaperText2); labelX = 100; }
            PaperMeLabel(card, title, labelX, rowY, 330, 112, 30, ink, TextAnchor.MiddleLeft);
        }

        // ---- Basics ------------------------------------------------------------

        private float BuildSettingsBasics(RectTransform page, RectTransform body)
        {
            // Volume: big figure and a thin slider.
            var volume = PaperCard(body, 32, 32, 656, 176);
            PaperIcon(volume, "PaperVolume", 32, 32, 44, PaperText2);
            PaperMeLabel(volume, PaperMeSentence(Loc.T("VOLUME")), 100, 28, 330, 52, 30, PaperText, TextAnchor.MiddleLeft);
            var percent = PaperMeLabel(volume, Mathf.RoundToInt(_volume * 100) + "%", 440, 24, 184, 60, 40, PaperText, TextAnchor.MiddleRight, true);
            PaperMeSlider(volume, "Settings.Volume", 4, 96, 648, 0, 1, _volume, false, value =>
            {
                _volume = value; PlayerPrefs.SetFloat("settings.volume", value); PlayerPrefs.Save();
                percent.text = Mathf.RoundToInt(value * 100) + "%";
            });

            // Music (not part of this build), sound and vibration.
            var toggles = PaperCard(body, 32, 232, 656, 336);
            PaperLine(toggles, 32, 111, 592); PaperLine(toggles, 32, 223, 592);
            PaperMeRowHead(toggles, 0, "PaperMusic", Loc.T("Music"), PaperText);
            PaperMeLabel(toggles, PaperMeSentence(Loc.T("SOON")), 340, 0, 180, 112, 24, PaperText3, TextAnchor.MiddleRight);
            PaperSwitchVisual(toggles, 536, 30, false, .4f);
            PaperMeRowHead(toggles, 112, "PaperVolume", Loc.T("Sound"), PaperText);
            PaperSwitchVisual(toggles, 536, 142, _sound);
            ReviewButton(toggles, "Settings.SoundTile", "", Color.clear, () =>
            {
                _sound = !_sound; PlayerPrefs.SetInt("settings.sound", _sound ? 1 : 0); PlayerPrefs.Save(); ShowVideoSettings();
            }, 436, 112, 220, 112);
            PaperMeRowHead(toggles, 224, "PaperVibrate", Loc.T("Vibration"), PaperText);
            PaperSwitchVisual(toggles, 536, 254, _haptics);
            ReviewButton(toggles, "Settings.Vibration", "", Color.clear, () =>
            {
                _haptics = !_haptics; PlayerPrefs.SetInt("settings.haptics", _haptics ? 1 : 0); PlayerPrefs.Save(); Buzz(); ShowVideoSettings();
            }, 436, 224, 220, 112);

            // Appearance: two cards, the chosen one ringed.
            PaperMeLabel(body, Loc.T("Appearance"), 32, 608, 400, 32, 24, PaperText3, TextAnchor.MiddleLeft);
            for (int i = 0; i < 2; i++)
            {
                int dark = i;
                bool selected = (i == 1) == ReferenceDarkMode;
                var tile = PaperCard(body, 32 + i * 340, 656, 316, 144);
                if (selected) PaperMeRing(tile, 0, 0, 316, 144, 24, 4, PaperSurface);
                PaperIcon(tile, i == 0 ? "PaperSun" : "PaperMoon", 24, 24, 44, selected ? PaperText : PaperText2);
                PaperMeLabel(tile, Loc.T(i == 0 ? "Day" : "Night"), 24, 84, 268, 40, 28, PaperText, TextAnchor.MiddleLeft);
                ReviewButton(tile, i == 0 ? "Settings.LightMode" : "Settings.DarkMode", "", Color.clear, () =>
                {
                    PlayerPrefs.SetInt("settings.reference.darkmode", dark); PlayerPrefs.Save(); ShowVideoSettings();
                }, 0, 0, 316, 144);
            }

            // Display: value at the right of each row, slider underneath.
            var display = PaperCard(body, 32, 832, 656, 336);
            PaperLine(display, 32, 167, 592);
            PaperMeLabel(display, Loc.T("Resolution"), 32, 8, 330, 80, 30, PaperText, TextAnchor.MiddleLeft);
            float resolution = Mathf.Clamp(PlayerPrefs.GetFloat("settings.reference.resolution", 1), .5f, 1);
            var scale = PaperMeLabel(display, Mathf.RoundToInt(resolution * 100) + "%", 424, 8, 200, 80, 28, PaperText2, TextAnchor.MiddleRight);
            var resolutionSlider = PaperMeSlider(display, "Settings.Resolution", 4, 84, 648, .5f, 1, resolution, false, value =>
            {
                PlayerPrefs.SetFloat("settings.reference.resolution", value); PlayerPrefs.Save();
                scale.text = Mathf.RoundToInt(value * 100) + "%";
                ApplyReferenceResolution(value);
            });
#if UNITY_EDITOR
            resolutionSlider.interactable = false;
#endif
            PaperMeLabel(display, Loc.T("Max FPS"), 32, 176, 330, 80, 30, PaperText, TextAnchor.MiddleLeft);
            int cap = ReferenceFpsPreference();
            var limit = PaperMeLabel(display, cap.ToString(), 424, 176, 200, 80, 28, PaperText2, TextAnchor.MiddleRight);
            PaperMeSlider(display, "Settings.MaximumFPS", 4, 252, 648, 30, 120, cap, true, value =>
            {
                int frames = Mathf.RoundToInt(value); PlayerPrefs.SetInt("settings.reference.fps", frames); PlayerPrefs.Save();
                limit.text = frames.ToString();
                ApplyReferenceFrameLimit(frames);
            });

            // Language, targeted ads (not part of this build) and additional settings.
            var more = PaperCard(body, 32, 1200, 656, 336);
            PaperLine(more, 32, 111, 592); PaperLine(more, 32, 223, 592);
            PaperMeRowHead(more, 0, null, Loc.T("Language"), PaperText);
            PaperMeLabel(more, Loc.PickerNames[Loc.PickerIndex], 276, 0, 300, 112, 28, PaperText2, TextAnchor.MiddleRight);
            PaperIcon(more, "PaperChevron", 588, 38, 36, PaperText3);
            ReviewButton(more, "Settings.Language", "", Color.clear, () => ShowReferenceLanguagePicker(body, new Rect(288, 1200, 400, 112)), 0, 0, 656, 112);
            PaperMeRowHead(more, 112, null, Loc.T("Targeted Ads"), PaperText3);
            PaperMeLabel(more, Loc.T("Off"), 276, 112, 348, 112, 28, PaperText3, TextAnchor.MiddleRight);
            PaperMeRowHead(more, 224, null, Loc.T("More"), PaperText);
            PaperMeLabel(more, Loc.T("Settings"), 276, 224, 300, 112, 28, PaperText2, TextAnchor.MiddleRight);
            PaperIcon(more, "PaperChevron", 588, 262, 36, PaperText3);
            ReviewButton(more, "Settings.Additional", "", Color.clear, () => ShowReferenceAdditionalSettings(page), 0, 224, 656, 112);

            string disclosure = AdsEnabled ? "ads and usage analytics" : "usage analytics, no ad tracking";
            var footer = PaperMeLabel(body, "Pocket Arcade · plays offline · " + disclosure, 30, 1568, 660, 44, 22, PaperText3, TextAnchor.MiddleCenter);
            footer.name = "Settings.Footer";
            return 1650;
        }

        // ---- Play & About ------------------------------------------------------

        private float BuildSettingsPlayAbout(RectTransform page, RectTransform body)
        {
            PaperMeLabel(body, Loc.T("Default difficulty"), 32, 32, 600, 32, 24, PaperText3, TextAnchor.MiddleLeft);
            var play = PaperCard(body, 32, 72, 656, 224);
            int chosen = PlayerPrefs.GetInt(DefaultDifficultyKey, 0);
            string[] art = { "DifficultyEasy", "DifficultyMedium", "DifficultyHard", "DifficultyExtraHard", "DifficultyUltraHard" };
            string[] words = { "Easy", "Medium", "Hard", "Extra", "Ultra" };
            for (int i = 0; i < art.Length; i++)
            {
                int tier = i;
                float x = 24 + i * 126;
                if (i == chosen) PaperMeRing(play, x, 24, 104, 128, 20, 4, PaperSurface);
                HomeArt(play, art[i], x + 16, 36, 72, 72);
                PaperMeLabel(play, Loc.T(words[i]), x, 112, 104, 32, 22, i == chosen ? PaperText : PaperText3, TextAnchor.MiddleCenter);
                ReviewButton(play, "Settings.Difficulty." + i, "", Color.clear, () =>
                {
                    PlayerPrefs.SetInt(DefaultDifficultyKey, tier); PlayerPrefs.Save(); ShowVideoSettings();
                }, x, 24, 104, 128);
            }
            PaperMeLabel(play, Loc.T("Used for games you have not set yet"), 24, 168, 608, 32, 24, PaperText3, TextAnchor.MiddleLeft);

            PaperMeLabel(body, Loc.T("Reminder"), 32, 336, 600, 32, 24, PaperText3, TextAnchor.MiddleLeft);
            var remind = PaperCard(body, 32, 376, 656, 224);
            PaperLine(remind, 32, 111, 592);
            bool reminding = PlayerPrefs.GetInt(ReminderOnKey, 0) != 0;
            int hour = PlayerPrefs.GetInt(ReminderHourKey, 18);
            PaperIcon(remind, "PaperBell", 32, 38, 36, PaperText2);
            PaperMeLabel(remind, Loc.T("Daily reminder"), 92, 14, 420, 48, 30, PaperText, TextAnchor.MiddleLeft);
            PaperMeLabel(remind, Loc.T("Your grape misses you!").TrimEnd('!'), 92, 60, 420, 36, 24, PaperText3, TextAnchor.MiddleLeft);
            PaperSwitchVisual(remind, 536, 30, reminding);
            ReviewButton(remind, "Settings.Reminder", "", Color.clear, () => { SetDailyReminder(!reminding, hour); ShowVideoSettings(); }, 436, 0, 220, 112);
            PaperMeLabel(remind, Loc.T("Remind me at"), 32, 112, 230, 112, 28, PaperText2, TextAnchor.MiddleLeft);
            int[] hours = { 9, 18, 21 };
            for (int i = 0; i < hours.Length; i++)
            {
                int at = hours[i];
                string stamp = at.ToString("00") + ":00";
                Action pick = () => { SetDailyReminder(reminding, at); ShowVideoSettings(); };
                if (at == hour) PaperPrimaryButton(remind, "Settings.Reminder." + at, stamp, 270 + i * 122, 140, 110, 56, pick, 24, 16);
                else PaperSecondaryButton(remind, "Settings.Reminder." + at, stamp, 270 + i * 122, 140, 110, 56, PaperSurface, pick, 24, 16);
            }

            PaperMeLabel(body, Loc.T("About"), 32, 640, 600, 32, 24, PaperText3, TextAnchor.MiddleLeft);
            var about = PaperCard(body, 32, 680, 656, 336);
            PaperLine(about, 32, 111, 592); PaperLine(about, 32, 223, 592);
            // The two links are not supplied yet: shown, but switched off.
            SettingsAboutRow(about, "Settings.Privacy", 0, "Privacy policy", PrivacyPolicyUrl);
            SettingsAboutRow(about, "Settings.Terms", 112, "Terms of use", TermsOfUseUrl);
            PaperIcon(about, "PaperInfo", 32, 262, 36, PaperText2);
            PaperMeLabel(about, Loc.T("App version"), 92, 224, 300, 112, 30, PaperText, TextAnchor.MiddleLeft);
            PaperMeLabel(about, Application.version, 400, 224, 224, 112, 24, PaperText3, TextAnchor.MiddleRight);

            PaperMeOutlineButton(body, "Settings.Reset", PaperMeSentence(Loc.T("RESET PROGRESS")), "PaperReset", 32, 1048, 656, 88, () => ShowResetCheck(page));
            return 1200;
        }

        // Fill these in when the pages exist.
        private const string PrivacyPolicyUrl = "", TermsOfUseUrl = "";

        private void SettingsAboutRow(Transform list, string name, float y, string title, string url)
        {
            bool live = url.Length > 0;
            var row = ReviewButton(list, name, "", Color.clear, () => Application.OpenURL(url), 0, y, 656, 112);
            row.interactable = live;
            PaperIcon(list, name == "Settings.Privacy" ? "PaperShield" : "PaperDoc", 32, y + 38, 36, live ? PaperText2 : PaperText3);
            PaperMeLabel(list, Loc.T(title), 92, y, 420, 112, 30, live ? PaperText : PaperText3, TextAnchor.MiddleLeft);
            PaperIcon(list, "PaperChevron", 588, y + 38, 36, PaperText3);
        }

        // ---- Reset -------------------------------------------------------------

        private void ShowResetCheck(RectTransform page)
        {
            float h = ReviewHeight;
            var blocker = ReviewButton(page, "Reset.Blocker", "", PaperGameDim, () => { }, 0, 0, 720, h);
            blocker.transition = Selectable.Transition.None;
            Action previous = _back;
            Action close = () => { blocker.gameObject.SetActive(false); Destroy(blocker.gameObject); _back = previous; };
            _back = close;

            // Paragraph first, so the card can be sized to it.
            var message = ReviewText(blocker.transform, Loc.T("Levels, scores, statistics and badges\nwill be erased. Favourites and\nsettings stay.\nThis cannot be undone.").Replace("\n", " "),
                48, 0, 528, 40, 28, PaperText2, false);
            message.alignment = TextAnchor.UpperLeft; message.raycastTarget = false;
            message.horizontalOverflow = HorizontalWrapMode.Wrap; message.verticalOverflow = VerticalWrapMode.Overflow;
            message.lineSpacing = 1.1f;
            float messageH = Mathf.Clamp(message.preferredHeight, 40, 220);
            float cardH = 48 + 56 + 16 + messageH + 48 + 96 + 48;
            float top = Mathf.Max(24, (h - cardH) / 2 - 40);
            var card = PaperCard(blocker.transform, 48, top, 624, cardH, 32);
            card.GetComponent<Image>().raycastTarget = true;
            var heading = ReviewText(card, Loc.T("Start over?"), 48, 48, 528, 56, 48, PaperText);
            heading.alignment = TextAnchor.MiddleLeft; heading.raycastTarget = false;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 28; heading.resizeTextMaxSize = 48;
            message.transform.SetParent(card, false);
            Place(message.rectTransform, 48, 48 + 56 + 16, 528, messageH);
            float buttonsY = 48 + 56 + 16 + messageH + 48;
            var keep = PaperSecondaryButton(card, "Reset.Keep", PaperT("Cancel", "KEEP MY PROGRESS"), 48, buttonsY, 252, 96, PaperSurface, close, 32, 22);
            PaperGameRegularCaption(keep);
            // Filled danger button; same action as before: close, erase, rebuild Settings.
            Color danger = ReferenceDarkMode ? Grape.NightDanger : Grape.DayDanger;
            var erase = ReviewButton(card, "Reset.Erase", "", danger, () => { close(); ResetProgress(); ShowVideoSettings(); }, 324, buttonsY, 252, 96);
            ReviewPlate(erase.GetComponent<RectTransform>(), danger, 22);
            var eraseOld = erase.GetComponentInChildren<Text>();
            if (eraseOld != null) UnityEngine.Object.Destroy(eraseOld.gameObject);
            var eraseCaption = ReviewText(erase.transform, PaperT("Erase", "Erase everything"), 8, 0, 236, 96, 32, PaperOnAccent);
            eraseCaption.alignment = TextAnchor.MiddleCenter; eraseCaption.raycastTarget = false;
            eraseCaption.resizeTextForBestFit = true; eraseCaption.resizeTextMinSize = 16; eraseCaption.resizeTextMaxSize = 32;
        }

        // Everything saved is erased except the preferences listed here.
        private void ResetProgress()
        {
            string[] keep = {
                "settings.language", "settings.haptics", "settings.sound", "settings.volume", "settings.reducedmotion",
                "settings.reference.darkmode", "settings.reference.fps", "settings.reference.resolution",
                "review.coloursymbols", "freecell.automove.v2", "cards.style.v2", "ads.launches",
                "snakes.ref.finger", "snakes.ref.lefthanded", "snakes.ref.fixedstick",
                "pref.checkers.forcedCapture", "pref.pointers.sparkleTrail", "pref.sudoku.helpWithNotes", "pref.shikaku.drawOver",
                "pref.pool.guideline", "pref.pool.splitControls", "pref.pool.cueLeft", "pref.spades.pointsToWin",
                "pref.yatzy.previews", "pref.yatzy.multiple", "pref.yatzy.solo",
                "pref.ludo.fourToWin", "pref.ludo.autoRoll", "pref.ludo.offerRerolls", "pref.ludo.bots",
                HomeListKey, HomeSortKey, DefaultDifficultyKey, ReminderOnKey, ReminderHourKey,
                ProfileNameKey, ProfileGrapeKey };
            var games = PlayableGames();
            // Automated tests use their own key prefix and must never wipe real saves.
            if (SaveStore.UsesIsolatedTestStorage) return;
            var kept = new System.Collections.Generic.List<Action>();
            var names = new System.Collections.Generic.List<string>(keep);
            foreach (var game in games) names.Add("fav." + game.Id);
            foreach (var name in names)
            {
                string key = name;
                if (!PlayerPrefs.HasKey(key)) continue;
                if (key == "settings.volume" || key == "settings.reference.resolution")
                {
                    float f = PlayerPrefs.GetFloat(key); kept.Add(() => PlayerPrefs.SetFloat(key, f));
                }
                else if (key == "settings.language" || key == ProfileNameKey)
                {
                    string text = PlayerPrefs.GetString(key); kept.Add(() => PlayerPrefs.SetString(key, text));
                }
                else
                {
                    int number = PlayerPrefs.GetInt(key); kept.Add(() => PlayerPrefs.SetInt(key, number));
                }
            }
            PlayerPrefs.DeleteAll();
            foreach (var restore in kept) restore();
            PlayerPrefs.Save();
            // Drop boards and clocks held in memory so they are not saved back.
            foreach (var game in games) OnReferenceDifficultyChanged(game.Id, 0);
            _clocks.Clear();
        }
    }
}
