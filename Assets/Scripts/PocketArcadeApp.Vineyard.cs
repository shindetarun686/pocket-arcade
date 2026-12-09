using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // "My Vineyard" (statistics and badges) and the details on game cards.
    // Reads saved progress; changes no game rules.
    public sealed partial class PocketArcadeApp
    {
        private const string HomeDaysKey = "home.days", HomeBestStreakKey = "home.bestStreak";
        private int _vineyardTab;

        // ---- Records -----------------------------------------------------------

        private static List<string> HomeDays()
        {
            return PlayerPrefs.GetString(HomeDaysKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        private static string HomeDay(DateTime day) { return day.ToString("yyyyMMdd", CultureInfo.InvariantCulture); }

        private static int HomeStreak()
        {
            var days = HomeDays();
            var day = DateTime.Today;
            // The streak is still alive if yesterday was played.
            if (!days.Contains(HomeDay(day))) day = day.AddDays(-1);
            int streak = 0;
            while (days.Contains(HomeDay(day))) { streak++; day = day.AddDays(-1); }
            return streak;
        }

        private static void HomeRememberDay(string id)
        {
            var days = HomeDays();
            string today = HomeDay(DateTime.Today);
            if (!days.Contains(today))
            {
                days.Add(today);
                if (days.Count > 40) days.RemoveRange(0, days.Count - 40);
                PlayerPrefs.SetString(HomeDaysKey, string.Join(",", days.ToArray()));
            }
            PlayerPrefs.SetInt(HomeBestStreakKey, Mathf.Max(PlayerPrefs.GetInt(HomeBestStreakKey, 0), HomeStreak()));
            int tier = ReferenceDifficultyFor(id);
            if (tier >= 2) PlayerPrefs.SetInt("home.playedHard", 1);
            if (tier >= 4) PlayerPrefs.SetInt("home.playedUltra", 1);
        }

        private static int HomePlays(string id) { return PlayerPrefs.GetInt("home.plays." + id, 0); }

        private static int HomeLevel(string id)
        {
            return Level(id == "99_WATERSORT" || id == "118_RINGSORT" ? SortTrack(id, ReferenceDifficultyFor(id)) : id);
        }

        private static bool HomeHasLevels(string id) { var info = SetupInfoFor(id); return info != null && info.LevelLine; }

        // Best score or time saved for the selected difficulty, or null.
        private static string HomeRecord(string id)
        {
            int tier = ReferenceDifficultyFor(id);
            int score = Mathf.Max(Best(id + ".score"), Best(id + ".score." + tier));
            if (score > 0) return "Best " + score.ToString("N0", CultureInfo.InvariantCulture);
            int time = Best(id + ".time." + tier);
            if (time < 0) time = Best(id + ".time");
            if (time > 0) return "Best " + (time / 60).ToString("00") + ":" + (time % 60).ToString("00");
            int rounds = Best(id + ".rounds");
            if (rounds > 0) return "Best " + rounds;
            int wins = SaveStore.GetInt("won." + id, 0);
            return wins > 0 ? wins + (wins == 1 ? " win" : " wins") : null;
        }

        // The line under a card's name; null means the game is untouched.
        private static string HomeCardLine(string id)
        {
            if (HomeHasLevels(id) && HomeLevel(id) > 1) return Loc.Numbered("Level", HomeLevel(id));
            var record = HomeRecord(id);
            if (record != null) return record;
            int plays = HomePlays(id);
            if (plays == 0) return null;
            return HomeHasLevels(id) ? Loc.Numbered("Level", HomeLevel(id)) : plays + (plays == 1 ? " play" : " plays");
        }

        // ---- Screen ------------------------------------------------------------

        private void BuildVineyard(RectTransform page, float h)
        {
            PaperMeHeader(page, Loc.T("My Vineyard"), "Home.Back", () => HomeGo(HomeTabHome));
            PaperMeTabs(page, 190, _vineyardTab, "Statistics", "Badges", "Vineyard.Tab.", tab => { _vineyardTab = tab; ShowLauncher(); });

            var viewport = Panel(page, Color.clear); viewport.name = "Vineyard.Viewport";
            Place(viewport, 0, 262, 720, h - 262);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("Vineyard.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false); scroll.content = body;

            float end = _vineyardTab == 0 ? BuildStatistics(body) : BuildBadges(body);
            Place(body, 0, 0, 720, Mathf.Max(end, h - 262));
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
        }

        private float BuildStatistics(RectTransform body)
        {
            var all = PlayableGames();

            // Play streak: big figure, seven weekday dots and the player's grape.
            var hero = PaperCard(body, 32, 32, 656, 296);
            PaperMeLabel(hero, PaperMeSentence(Loc.T("PLAY STREAK")), 32, 28, 300, 32, 24, PaperText3, TextAnchor.MiddleLeft);
            var count = ReviewText(hero, HomeStreak().ToString(), 32, 68, 300, 96, 88, PaperAccent);
            count.alignment = TextAnchor.MiddleLeft; count.raycastTarget = false;
            count.horizontalOverflow = HorizontalWrapMode.Overflow;
            float countWidth = Mathf.Max(count.preferredWidth, 50);
            Place(count.rectTransform, 32, 68, countWidth + 4, 96);
            PaperMeLabel(hero, Loc.T("days in a row"), 32 + countWidth + 16, 108, 250, 56, 28, PaperText2, TextAnchor.MiddleLeft);
            var days = HomeDays();
            var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            for (int i = 0; i < 7; i++)
            {
                bool played = days.Contains(HomeDay(monday.AddDays(i)));
                float x = 32 + i * 52;
                if (played) PaperDisc(hero, x, 192, 40, PaperAccent);
                else { PaperDisc(hero, x, 192, 40, PaperHair2); PaperDisc(hero, x + 2, 194, 36, PaperSurface); }
                PaperMeLabel(hero, "MTWTFSS".Substring(i, 1), x - 6, 236, 52, 28, 20, PaperText3, TextAnchor.MiddleCenter);
            }
            HomeArt(hero, "Avatar_" + ProfileGrape, 480, 76, 144, 144);

            int[] numbers = {
                all.Sum(g => HomePlays(g.Id)), all.Count(g => HomePlays(g.Id) > 0),
                all.Where(g => HomeHasLevels(g.Id)).Sum(g => HomeLevel(g.Id) - 1), all.Count(g => IsFavourite(g.Id)) };
            string[] captions = { "games played", "of 60 tried", "levels cleared", "favourites" };
            for (int i = 0; i < 4; i++)
            {
                var tile = PaperCard(body, 32 + (i % 2) * 340, 352 + (i / 2) * 168, 316, 144);
                PaperMeLabel(tile, numbers[i].ToString(), 32, 20, 252, 68, 56, PaperText, TextAnchor.MiddleLeft, true);
                PaperMeLabel(tile, PaperMeCap(Loc.T(captions[i]).Replace("60", all.Length.ToString())), 32, 88, 252, 36, 24, PaperText3, TextAnchor.MiddleLeft);
            }

            float y = 704;
            PaperMeLabel(body, Loc.T("Most played"), 32, y, 500, 44, 32, PaperText, TextAnchor.MiddleLeft, true);
            y += 56;
            var most = all.Where(g => HomePlays(g.Id) > 0).OrderByDescending(g => HomePlays(g.Id)).Take(3).ToArray();
            if (most.Length == 0)
            {
                PaperMeLabel(body, Loc.T("Play a game to start your vineyard."), 32, y, 656, 50, 26, PaperText2, TextAnchor.MiddleLeft);
                y += 70;
            }
            for (int i = 0; i < most.Length; i++)
            {
                var game = most[i];
                HomeThumb(body, game.Id, 32, y + 16, 80, 80, 20);
                PaperMeLabel(body, Loc.T(game.Title), 136, y + 12, 380, 40, 30, PaperText, TextAnchor.MiddleLeft);
                PaperMeLabel(body, HomePlays(game.Id) + " " + Loc.T("plays"), 528, y + 12, 160, 40, 24, PaperText3, TextAnchor.MiddleRight);
                var rail = Panel(body, PaperHair); rail.name = "Vineyard.Rail"; Place(rail, 136, y + 66, 552, 6);
                ReviewPlate(rail, PaperHair, 3); rail.GetComponent<Image>().raycastTarget = false;
                var bar = Panel(body, PaperAccent); bar.name = "Vineyard.Bar";
                Place(bar, 136, y + 66, Mathf.Max(6, 552f * HomePlays(game.Id) / HomePlays(most[0].Id)), 6);
                ReviewPlate(bar, PaperAccent, 3); bar.GetComponent<Image>().raycastTarget = false;
                if (i < most.Length - 1) PaperLine(body, 32, y + 111, 656);
                y += 112;
            }

            var scored = all.Where(g => HomeRecord(g.Id) != null && HomeRecord(g.Id).StartsWith("Best ", StringComparison.Ordinal))
                .OrderByDescending(g => HomePlays(g.Id)).Take(3).ToArray();
            if (scored.Length > 0)
            {
                y += 24;
                PaperMeLabel(body, Loc.T("Best scores"), 32, y, 500, 44, 32, PaperText, TextAnchor.MiddleLeft, true);
                y += 64;
                for (int i = 0; i < scored.Length; i++)
                {
                    var tile = PaperCard(body, 32 + i * 227, y, 202, 120);
                    HomeThumb(tile, scored[i].Id, 16, 24, 72, 72, 18);
                    PaperMeLabel(tile, HomeRecord(scored[i].Id).Substring(5), 96, 30, 96, 60, 28, PaperText, TextAnchor.MiddleCenter, true);
                }
                y += 120;
            }
            return y + 50;
        }

        private float BuildBadges(RectTransform body)
        {
            var all = PlayableGames();
            int plays = all.Sum(g => HomePlays(g.Id)), tried = all.Count(g => HomePlays(g.Id) > 0);
            int levels = all.Where(g => HomeHasLevels(g.Id)).Sum(g => HomeLevel(g.Id) - 1);
            int streak = PlayerPrefs.GetInt(HomeBestStreakKey, 0);
            var got = new bool[12];
            got[0] = plays >= 1;
            got[1] = tried >= 10;
            got[2] = HomeCategoryGames.All(ids => ids.Any(id => HomePlays(id) > 0));
            got[3] = streak >= 3;
            got[4] = streak >= 7;
            got[5] = levels >= 25;
            got[6] = levels >= 100;
            got[7] = all.Count(g => IsFavourite(g.Id)) >= 5;
            got[8] = PlayerPrefs.GetInt("home.playedHard", 0) != 0;
            got[9] = PlayerPrefs.GetInt("home.playedUltra", 0) != 0;
            got[10] = plays >= 100;
            got[11] = got.Take(11).All(b => b);
            string[] names = { "First sip", "Explorer", "Globetrotter", "On a roll", "Faithful", "Climber", "Summit", "Collector", "Brave", "Fearless", "Marathon", "Grape King" };
            string[] how = { "Play 1 game", "Try 10 games", "Try all 7 categories", "3 day streak", "7 day streak", "Clear 25 levels",
                "Clear 100 levels", "5 favourites", "Play on Hard", "Play on Ultra Hard", "Play 100 games", "Earn all others" };

            // "N of 12" in the title face, the rest of the sentence beside it.
            int earned = got.Count(b => b);
            string sentence = Loc.T("of 12 grapes ripened");
            int cut = sentence.IndexOf("12", StringComparison.Ordinal);
            string figure = earned + " " + sentence, rest = "";
            if (cut >= 0 && cut + 2 < sentence.Length) { figure = earned + " " + sentence.Substring(0, cut + 2); rest = sentence.Substring(cut + 2).Trim(); }
            var big = ReviewText(body, figure, 32, 32, 400, 56, 40, PaperText, true);
            big.alignment = TextAnchor.MiddleLeft; big.raycastTarget = false; big.horizontalOverflow = HorizontalWrapMode.Overflow;
            float bigWidth = Mathf.Max(big.preferredWidth, 80);
            Place(big.rectTransform, 32, 32, bigWidth + 4, 56);
            if (rest.Length > 0) PaperMeLabel(body, rest, 32 + bigWidth + 16, 32, 656 - bigWidth - 16, 56, 28, PaperText2, TextAnchor.MiddleLeft);
            var rail = Panel(body, PaperHair); rail.name = "Vineyard.Progress"; Place(rail, 32, 104, 656, 6);
            ReviewPlate(rail, PaperHair, 3); rail.GetComponent<Image>().raycastTarget = false;
            var fill = Panel(body, PaperAccent); fill.name = "Vineyard.ProgressFill";
            Place(fill, 32, 104, Mathf.Max(6, 656f * earned / 12), 6);
            ReviewPlate(fill, PaperAccent, 3); fill.GetComponent<Image>().raycastTarget = false;
            if (earned == 0) fill.gameObject.SetActive(false);

            int[] faces = { 2, 1, 0, 4, 5, 6, 7, 3, 9, 8, 10, 11 };
            Color locked = ReferenceDarkMode ? new Color(.6f, .6f, .6f, .45f) : new Color(.45f, .45f, .45f, .45f);
            for (int i = 0; i < names.Length; i++)
            {
                float cell = 656f / 3 - 8, x = 32 + (i % 3) * (cell + 12), y = 150 + (i / 3) * 274;
                float tileX = x + (cell - 152) / 2;
                var edge = Panel(body, PaperHair); edge.name = "Badge.Edge." + i; Place(edge, tileX, y, 152, 152);
                ReviewPlate(edge, PaperHair, 40); edge.GetComponent<Image>().raycastTarget = false;
                var tile = Panel(body, PaperSurface); tile.name = "Badge." + i; Place(tile, tileX + 2, y + 2, 148, 148);
                ReviewPlate(tile, PaperSurface, 38); tile.GetComponent<Image>().raycastTarget = false;
                var face = HomeArt(body, "Avatar_" + faces[i], tileX + 24, y + 24, 104, 104);
                if (!got[i]) face.color = locked;
                else PaperSeal(body, tileX + 138, y - 6, 20);
                PaperMeLabel(body, Loc.T(names[i]), x, y + 168, cell, 36, 28, got[i] ? PaperText : PaperText3, TextAnchor.MiddleCenter);
                PaperMeLabel(body, Loc.T(how[i]), x, y + 204, cell, 30, 22, PaperText3, TextAnchor.MiddleCenter);
            }
            return 150 + 3 * 274 + 240;
        }

        // ---- Shared pieces -----------------------------------------------------

        // Cut-corner plate with an optional drop; radius > 0 gives a rounded plate instead.
        private RectTransform HomePlate(Transform parent, float x, float y, float w, float h, Color fill, float depth, float radius = 0)
        {
            var rect = Panel(parent, fill); Place(rect, x, y, w, h);
            var image = rect.GetComponent<Image>(); image.raycastTarget = false;
            if (radius > 0) ReviewPlate(rect, fill, radius);
            else { image.sprite = GrapeBevel; image.type = Image.Type.Sliced; }
            if (depth > 0) GrapeDrop(image, depth);
            return rect;
        }

        private Image HomeArt(Transform parent, string asset, float x, float y, float w, float h)
        {
            var image = new GameObject("Art." + asset, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = Art.ReferenceIcon(asset); image.raycastTarget = false;
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        private void HomeTabs(Transform parent, float y, int active, string first, string second, string name, Action<int> choose)
        {
            var bar = HomePlate(parent, 32, y, 656, 84, HomeCard, 0, 42);
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                Color fill = i == active ? Grape.DayPrimary : Color.clear;
                var tab = ReviewButton(bar, name + i, "", fill, () => choose(index), 8 + i * 322, 8, 318, 68);
                ReviewPlate(tab.GetComponent<RectTransform>(), fill, 34);
                ReviewText(tab.transform, Loc.T(i == 0 ? first : second), 0, 0, 318, 68, 30, i == active ? Color.white : HomeMuted).alignment = TextAnchor.MiddleCenter;
            }
        }
    }
}
