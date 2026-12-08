using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // "Spotlight" home: today's pick, category filters, continue playing,
    // recently played, grid/list and sorting, with Categories, Favourites and
    // Search screens. Presentation and menu navigation only.
    public sealed partial class PocketArcadeApp
    {
        private const int HomeTabHome = 0, HomeTabCategories = 1, HomeTabFavourites = 2, HomeTabSearch = 3, HomeTabVineyard = 4, HomeTabProfile = 5;
        private const string HomeRecentKey = "home.recent", HomeListKey = "home.list", HomeSortKey = "home.sort";

        private int _homeTab, _homeCategory = -1, _homeFilter = -1;
        private string _homeQuery = "";
        private float _homeStripX;

        private static readonly string[] HomeCategoryNames = { "Puzzle", "Logic", "Numbers", "Word", "Cards", "Board", "Arcade" };
        private static readonly int[] HomeCategoryColors = { 0xF0467C, 0x2F9BE8, 0xFF7A45, 0x2FB67C, 0xD93A4A, 0x9A6B3F, 0xE8A600 };
        private static readonly string[][] HomeCategoryGames = {
            new[] { "60_SLIDINGPUZZLE", "99_WATERSORT", "118_RINGSORT", "141_ARROWS", "125_AMAZE", "92_FLOW", "108_FILL", "108_FILL2", "110_UNBLOCKME", "62_BLOCKPUZZLE", "116_BLOCKBLAST", "64_TAPMATCH" },
            new[] { "154_QUEENS", "158_SHIKAKU", "80_MINESWEEPER", "49_MEMORY", "78_SIMON", "145_GUESS_THE_PERSON" },
            new[] { "111_NUMBERSUMS", "152_MATCHINGNUMBERS", "59_SUDOKU", "73_2048", "115_NUMBERDROP", "83_2248" },
            new[] { "74_WORDLE", "76_HANGMAN", "75_WORDFINDER" },
            new[] { "58_SOLITAIRE", "93_FREECELL", "109_SPIDERSOLITAIRE", "109_SPIDERETTE", "102_CARDPARTY", "98_HEARTS", "134_SPADES" },
            new[] { "4_TRIS", "44_CONNECT4", "117_REVERSI", "57_DOTSBOXES", "67_MANCALA", "107_DOMINO", "87_BACKGAMMON", "70_LUDO", "71_YAZY", "66_CHESS2", "81_CHESSPUZZLE", "23_DAMA", "84_BATTLESHIP" },
            new[] { "79_SNAKE2", "132_SLOPE", "139_TOWER", "1_PINGPONG", "105_DARTS", "3_POOL", "82_SOCCERSTARS", "112_ARCHERY2", "95_WATERMELON", "72_FLAPPYDUNK", "121_SANDFALL", "128_ANIMALTOWER", "136_SNAKES" } };
        private static readonly string[] HomeSortNames = { "Classic", "A-Z", "Most played" };

        private static Color HomeCard { get { return ReferenceDarkMode ? Grape.NightSurface : Color.white; } }
        private static Color HomeMuted { get { return ReferenceDarkMode ? Grape.C(0xBCAED6) : Grape.C(0x5C4C75); } }
        private static Color HomeAccent { get { return ReferenceDarkMode ? Grape.NightPrimary : Grape.DayPrimary; } }

        // ---- Play history ------------------------------------------------------

        private static List<string> HomeRecent()
        {
            return PlayerPrefs.GetString(HomeRecentKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        private static void HomeRememberPlay(string id)
        {
            var recent = HomeRecent();
            recent.Remove(id); recent.Insert(0, id);
            PlayerPrefs.SetString(HomeRecentKey, string.Join(",", recent.Take(6).ToArray()));
            PlayerPrefs.SetInt("home.plays." + id, PlayerPrefs.GetInt("home.plays." + id, 0) + 1);
            HomeRememberDay(id);
            PlayerPrefs.Save();
        }

        private PlayableGame[] HomeSorted(IEnumerable<PlayableGame> games)
        {
            int sort = PlayerPrefs.GetInt(HomeSortKey, 0);
            if (sort == 1) return games.OrderBy(g => Loc.T(g.Title), StringComparer.CurrentCultureIgnoreCase).ToArray();
            var classic = games.OrderBy(g => IsFavourite(g.Id) ? 0 : 1).ThenBy(g => Array.IndexOf(LauncherOriginalOrder, g.Id));
            if (sort == 2) return classic.OrderByDescending(g => PlayerPrefs.GetInt("home.plays." + g.Id, 0)).ToArray();
            return classic.ToArray();
        }

        private void HomeGo(int tab, int category = -1)
        {
            _homeTab = tab; _homeCategory = category;
            if (tab != HomeTabSearch) _homeQuery = "";
            _launcherPosition = 1; _launcherReturnId = null;
            ShowLauncher();
        }

        private void HomeOpen(PlayableGame game, ScrollRect scroll)
        {
            if (scroll != null) _launcherPosition = scroll.verticalNormalizedPosition;
            _launcherReturnId = game.Id;
            _setupRevealFromWhite = true;
            AnalyticsSelectGame(game.Id);
            if (VideoReviewEnabled && game.Id == "99_WATERSORT") OpenGameWithAnalytics(game); else ShowLobby(game);
        }

        // ---- Screen ------------------------------------------------------------

        private void BuildVideoLauncher()
        {
            EnsureReferenceSettingsPreferences();
            float h = ReviewHeight;
            var page = ReviewPage(ReviewCream, "VideoReview.Launcher");
            HomeGradient(page, Grape.C(ReferenceDarkMode ? 0x150E22 : 0xF6F1FF), Grape.C(ReferenceDarkMode ? 0x150E22 : 0xE8DEFA), 0, 0, 720, h);
            int tab = _homeTab, category = _homeCategory;
            bool inCategory = tab == HomeTabCategories && category != -1;
            _back = null;
            if (inCategory) _back = () => HomeGo(HomeTabCategories);
            else if (tab != HomeTabHome) _back = () => HomeGo(HomeTabHome);
            if (tab == HomeTabVineyard) { BuildVineyard(page, h); return; }
            if (tab == HomeTabProfile) { BuildProfile(page, h); return; }

            const float headerH = 190, navH = 120;
            var viewport = Panel(page, new Color(1, 1, 1, 0)); viewport.name = "Launcher.Viewport";
            Place(viewport, 0, headerH, 720, h - headerH - navH);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic; scroll.elasticity = .05f;
            scroll.decelerationRate = .125f; scroll.scrollSensitivity = 65;

            var content = new GameObject("Game shelf", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(viewport, false); content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero; scroll.content = content;

            // Everything above the game cards; it follows the list as it scrolls.
            var top = new GameObject("Home.Top", typeof(RectTransform)).GetComponent<RectTransform>();
            top.SetParent(viewport, false); Place(top, 0, 0, 720, 0);

            bool categoryList = tab == HomeTabCategories && !inCategory;
            bool list = PlayerPrefs.GetInt(HomeListKey, 0) != 0;
            var grid = content.GetComponent<GridLayoutGroup>(); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            var navigation = viewport.gameObject.AddComponent<LauncherNavigation>();
            navigation.Columns = list ? 1 : 3;
            navigation.BannerWidth = list ? 656 : 208;
            navigation.CellAspect = list ? 112f / 656f : 370f / 208f;
            grid.spacing = list ? new Vector2(0, 14) : new Vector2(16, 24);

            var all = PlayableGames();
            PlayableGame[] games;
            float y = 0;
            if (categoryList)
            {
                games = new PlayableGame[0];
                y = HomeCategoryCards(top, all);
            }
            else
            {
                if (tab == HomeTabHome) y = HomeSpotlight(top, all, scroll);
                IEnumerable<PlayableGame> shown = all;
                string heading = "All games";
                if (inCategory && category >= 0) shown = all.Where(g => HomeCategoryGames[category].Contains(g.Id));
                else if (tab == HomeTabHome && _homeFilter >= 0)
                {
                    shown = all.Where(g => HomeCategoryGames[_homeFilter].Contains(g.Id));
                    heading = HomeCategoryNames[_homeFilter];
                }
                else if (tab == HomeTabFavourites) { shown = all.Where(g => IsFavourite(g.Id)); heading = "Favourites"; }
                games = HomeSorted(shown);
                if (tab == HomeTabSearch) y = 16;
                else
                {
                    HomeToolbar(top, y + 14, inCategory ? games.Length + " " + Loc.T("games") : Loc.T(heading) + " (" + games.Length + ")", list);
                    y += 100;
                }
                if (tab == HomeTabFavourites && games.Length == 0)
                {
                    var empty = ReviewText(top, "Tap the star on a game to keep it here.", 40, y + 60, 640, 120, 32, HomeMuted);
                    empty.alignment = TextAnchor.MiddleCenter;
                }
            }
            top.sizeDelta = new Vector2(720, y);
            grid.padding = new RectOffset(32, 32, Mathf.RoundToInt(y), 40);
            top.gameObject.AddComponent<HomeFollowScroll>().Content = content;
            navigation.Initialize(scroll, grid);
            for (int i = 0; i < games.Length; i++) HomeGameCell(content, games[i], i, list, scroll, navigation);
            navigation.Refresh();
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = _launcherPosition;
            scroll.onValueChanged.AddListener(v => _launcherPosition = scroll.verticalNormalizedPosition);

            if (tab == HomeTabSearch) HomeSearchHeader(page, content, all, list, scroll, navigation, headerH);
            else
            {
                string title = tab == HomeTabFavourites ? "Favourites"
                    : inCategory ? (category >= 0 ? HomeCategoryNames[category] : "All games") : "Categories";
                HomeHeader(page, Loc.T(title), inCategory, navigation, headerH);
            }
            HomeNav(page, tab, h, navH);
            Debug.Log("VideoReview screen=launcher tab=" + tab + " games=" + games.Length);
            if (_launcherRevealFromWhite) { _launcherRevealFromWhite = false; ReferenceWhiteReveal(.12f); }
        }

        // ---- Header, toolbar, bottom bar ---------------------------------------

        private void HomeHeader(RectTransform page, string title, bool back, LauncherNavigation navigation, float height)
        {
            var header = HomeGradient(page, Grape.C(0x4A2380), Grape.C(_homeTab == HomeTabHome ? 0x3F1F6F : 0x2E1A4F), 0, 0, 720, height);
            header.name = "Reference.Header"; header.GetComponent<Image>().raycastTarget = true;
            var toTop = header.gameObject.AddComponent<Button>(); toTop.transition = Selectable.Transition.None;
            toTop.onClick.AddListener(navigation.ScrollToTop);
            float x = 36;
            if (back)
            {
                ReviewCircle(header, "Home.Back", "chevron0", null, 32, 90, 76, Color.white, Grape.DayPrimary, () => HomeGo(HomeTabCategories));
                x = 132;
            }
            if (_homeTab == HomeTabHome) HomeGreeting(header);
            else ReviewText(header, title, x, 90, 500 - x, 76, 44, Color.white);
            var search = HomeShape(header, "Home.Search", Grape.Octagon, Color.white, 608, 90, 76, 76, () => HomeGo(HomeTabSearch));
            HomeSprite(search.transform, "search", Grape.DayPrimary, 38, 38);
            GrapeDrop(search, 6);
            if (_homeTab == HomeTabHome)
            {
                var trophy = HomeShape(header, "Home.Trophy", Grape.Octagon, Grape.C(0xFFC23D), 516, 90, 76, 76, () => HomeGo(HomeTabVineyard));
                HomeSprite(trophy.transform, "cup", Grape.C(0x5A3600), 38, 38);
                GrapeDrop(trophy, 6);
            }
        }

        private void HomeSearchHeader(RectTransform page, RectTransform content, PlayableGame[] all, bool list,
            ScrollRect scroll, LauncherNavigation navigation, float height)
        {
            var header = HomeGradient(page, Grape.C(0x4A2380), Grape.C(0x2E1A4F), 0, 0, 720, height);
            header.name = "Reference.Header";
            ReviewCircle(header, "Home.Back", "chevron0", null, 32, 90, 76, Color.white, Grape.DayPrimary, () => HomeGo(HomeTabHome));
            var box = Panel(header, Color.white); box.name = "Home.SearchBox"; Place(box, 130, 90, 558, 76);
            ReviewPlate(box, Color.white, 38);
            var hint = ReviewText(box, Loc.T("Search 60 games"), 30, 8, 500, 60, 30, Grape.C(0x9A8CB5));
            var typed = ReviewText(box, "", 30, 8, 500, 60, 30, Grape.DayInk);
            typed.supportRichText = false;
            var input = box.gameObject.AddComponent<InputField>();
            input.textComponent = typed; input.placeholder = hint; input.targetGraphic = box.GetComponent<Image>();
            input.characterLimit = 30;

            Action<string> apply = query =>
            {
                _homeQuery = query;
                string q = query.Trim();
                for (int i = content.childCount - 1; i >= 0; i--)
                {
                    var old = content.GetChild(i); old.SetParent(null, false); Destroy(old.gameObject);
                }
                var found = HomeSorted(all.Where(g => q.Length == 0 || Loc.T(g.Title).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || g.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0));
                for (int i = 0; i < found.Length; i++) HomeGameCell(content, found[i], i, list, scroll, navigation);
                navigation.Refresh();
            };
            input.text = _homeQuery;
            if (_homeQuery.Length > 0) apply(_homeQuery);
            input.onValueChanged.AddListener(value => apply(value));
        }

        private void HomeToolbar(RectTransform top, float y, string heading, bool list)
        {
            var title = ReviewText(top, heading, 36, y, 380, 56, 32, ReviewInk);
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 20; title.resizeTextMaxSize = 32;
            var toggle = Panel(top, HomeCard); Place(toggle, 432, y, 128, 56); ReviewPlate(toggle, HomeCard, 18);
            for (int i = 0; i < 2; i++)
            {
                bool asList = i == 1, active = asList == list;
                Color fill = active ? Grape.DayPrimary : HomeCard, ink = active ? Color.white : HomeMuted;
                var button = HomeShape(toggle, asList ? "Home.List" : "Home.Grid", GrapeBevel, fill, 4 + i * 64, 4, 56, 48, () =>
                {
                    PlayerPrefs.SetInt(HomeListKey, asList ? 1 : 0); PlayerPrefs.Save(); _launcherPosition = 1; ShowLauncher();
                });
                HomeSprite(button.transform, asList ? "list" : "grid", ink, 28, 24);
            }
            int sort = Mathf.Clamp(PlayerPrefs.GetInt(HomeSortKey, 0), 0, HomeSortNames.Length - 1);
            var sorter = ReviewButton(top, "Home.Sort", Loc.T(HomeSortNames[sort]), HomeCard, () =>
            {
                PlayerPrefs.SetInt(HomeSortKey, (sort + 1) % HomeSortNames.Length); PlayerPrefs.Save(); _launcherPosition = 1; ShowLauncher();
            }, 572, y, 120, 56);
            ReviewPlate(sorter.GetComponent<RectTransform>(), HomeCard, 18);
            var label = sorter.GetComponentInChildren<Text>();
            label.color = ReviewInk; label.rectTransform.offsetMax = new Vector2(-30, 0);
            HomeSprite(sorter.transform, "down", ReviewInk, 100, 28);
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 16; label.resizeTextMaxSize = 26;
        }

        private void HomeNav(RectTransform page, int tab, float h, float navH)
        {
            var bar = Panel(page, HomeCard); bar.name = "Home.Nav"; Place(bar, 0, h - navH, 720, navH);
            string[] names = { "Home", "Categories", "Favourites", "Settings" }, icons = { "home", "cats", "star", "gear" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                bool active = i == tab || (tab == HomeTabSearch && i == 0);
                Color ink = active ? HomeAccent : Grape.C(0x9A8CB5);
                var button = HomeShape(bar, i == 3 ? "Launcher.Settings" : "Home.Tab." + names[i], null, Color.clear, i * 180, 0, 180, navH, () =>
                {
                    if (index == 3) { _referenceSettingsReturn = null; ShowSettings(); return; }
                    if (index == HomeTabHome) _homeFilter = -1;
                    HomeGo(index);
                });
                HomeSprite(button.transform, icons[i], ink, 90, 34);
                var text = ReviewText(button.transform, Loc.T(names[i]), 0, 62, 180, 40, 21, ink);
                text.alignment = TextAnchor.MiddleCenter;
            }
        }

        // ---- Home sections -----------------------------------------------------

        private float HomeSpotlight(RectTransform top, PlayableGame[] all, ScrollRect scroll)
        {
            HomeGradient(top, Grape.C(0x3F1F6F), Grape.C(0x2E1A4F), 0, 0, 720, 280);

            // Today's pick: one game per calendar day.
            var today = DateTime.Now;
            var pick = all[(today.Year * 367 + today.DayOfYear) % all.Length];
            var card = HomeShape(top, "Home.TodaysPick", GrapeBevel, Grape.C(0x8A4FD6), 32, 6, 656, 340, () => HomeOpen(pick, scroll));
            GrapeDrop(card, 12);
            var glow = Panel(card.transform, Grape.C(0xFFD25A, 140)); Place(glow, 268, 4, 380, 330);
            glow.GetComponent<Image>().sprite = HomeGlow(); glow.GetComponent<Image>().raycastTarget = false;
            ReviewText(card.transform, Loc.T("TODAY'S PICK"), 36, 26, 360, 40, 26, Grape.C(0xFFD25A));
            var name = ReviewText(card.transform, Loc.T(pick.Title), 36, 76, 360, 84, 58, Color.white);
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 28; name.resizeTextMaxSize = 58;
            var about = ReviewText(card.transform, (Loc.Current == "en" ? RewordedDescription(pick.Id) : null) ?? Loc.T(pick.Summary), 36, 142, 360, 62, 23, Grape.C(0xEADFFF), false);
            about.verticalOverflow = VerticalWrapMode.Truncate;
            var play = Panel(card.transform, Grape.C(0xFFC23D)); Place(play, 36, 226, 210, 76); GrapeDrop(play.GetComponent<Image>(), 8);
            var playImage = play.GetComponent<Image>(); playImage.sprite = GrapeBevel; playImage.type = Image.Type.Sliced; playImage.raycastTarget = false;
            ReviewText(play, Loc.T("PLAY"), 0, 0, 210, 76, 38, Grape.C(0x3A1E00)).alignment = TextAnchor.MiddleCenter;
            HomeThumb(card.transform, pick.Id, 408, 34, 216, 272, 30);

            // Category filters (swipe sideways).
            float y = 376;
            var strip = Panel(top, new Color(1, 1, 1, 0)); strip.name = "Home.Filters"; Place(strip, 0, y, 720, 76);
            strip.gameObject.AddComponent<RectMask2D>();
            var row = new GameObject("Filters", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(strip, false);
            float x = 32;
            for (int i = -1; i < HomeCategoryNames.Length; i++)
            {
                int index = i;
                string label = Loc.T(i < 0 ? "All" : HomeCategoryNames[i]);
                bool active = _homeFilter == i;
                float width = 74 + label.Length * 17;
                Color fill = active ? Grape.DayPrimary : HomeCard;
                var chip = ReviewButton(row, "Home.Filter." + (i + 1), "", fill, () => { _homeFilter = index; ShowLauncher(); }, x, 4, width, 66);
                ReviewPlate(chip.GetComponent<RectTransform>(), fill, 33);
                if (i >= 0)
                {
                    var dot = Panel(chip.transform, Grape.C(HomeCategoryColors[i])); Place(dot, 20, 24, 18, 18);
                    var image = dot.GetComponent<Image>(); image.sprite = ReviewDisc(); image.raycastTarget = false;
                }
                var text = ReviewText(chip.transform, label, i < 0 ? 0 : 36, 0, i < 0 ? width : width - 40, 66, 27, active ? Color.white : ReviewInk);
                text.alignment = TextAnchor.MiddleCenter;
                x += width + 12;
            }
            Place(row, 0, 0, x + 20, 76);
            var side = strip.gameObject.AddComponent<HomeSideScroll>();
            side.content = row; side.viewport = strip; side.vertical = false; side.Outer = scroll;
            row.anchoredPosition = new Vector2(_homeStripX, 0);
            side.onValueChanged.AddListener(v => _homeStripX = row.anchoredPosition.x);
            y += 100;

            // Continue playing and recently played appear after the first game.
            var recent = HomeRecent().Select(id => all.FirstOrDefault(g => g.Id == id)).Where(g => g != null).ToList();
            if (recent.Count == 0) return y;
            var last = recent[0];
            var resume = HomeShape(top, "Home.Continue", null, HomeCard, 32, y, 656, 156, () => HomeOpen(last, scroll));
            ReviewPlate(resume.GetComponent<RectTransform>(), HomeCard, 36);
            HomeThumb(resume.transform, last.Id, 18, 16, 108, 124, 22);
            ReviewText(resume.transform, Loc.T("CONTINUE PLAYING"), 152, 18, 380, 32, 21, HomeAccent);
            var lastName = ReviewText(resume.transform, Loc.T(last.Title), 152, 52, 380, 52, 36, ReviewInk);
            lastName.resizeTextForBestFit = true; lastName.resizeTextMinSize = 22; lastName.resizeTextMaxSize = 36;
            var setup = SetupInfoFor(last.Id);
            if (setup != null && setup.LevelLine)
            {
                int tier = ReferenceDifficultyFor(last.Id);
                string track = last.Id == "99_WATERSORT" || last.Id == "118_RINGSORT" ? SortTrack(last.Id, tier) : last.Id;
                int level = Level(track);
                // The bar shows progress through the current set of ten levels.
                Color rail = Grape.C(ReferenceDarkMode ? 0x463663 : 0xE4DBF6);
                var empty = Panel(resume.transform, rail); Place(empty, 152, 114, 300, 16); ReviewPlate(empty, rail, 8);
                var filled = Panel(resume.transform, Grape.C(0x3FB46A)); Place(filled, 152, 114, 30 * ((level - 1) % 10 + 1), 16);
                ReviewPlate(filled, Grape.C(0x3FB46A), 8);
                empty.GetComponent<Image>().raycastTarget = filled.GetComponent<Image>().raycastTarget = false;
                ReviewText(resume.transform, Loc.Numbered("Level", level), 472, 104, 90, 36, 21, HomeMuted);
            }
            var go = Panel(resume.transform, Grape.C(0x3FB46A)); Place(go, 560, 42, 72, 72);
            go.GetComponent<Image>().sprite = Grape.Octagon; go.GetComponent<Image>().raycastTarget = false;
            GrapeDrop(go.GetComponent<Image>(), 6);
            HomeSprite(go, "play", Color.white, 37, 36);
            y += 180;

            ReviewText(top, Loc.T("Recently played"), 36, y, 500, 44, 32, ReviewInk);
            for (int i = 0; i < Mathf.Min(5, recent.Count); i++)
            {
                var game = recent[i];
                var tile = HomeShape(top, "Home.Recent." + game.Id, null, Color.clear, 32 + i * 134, y + 54, 120, 120, () => HomeOpen(game, scroll));
                HomeThumb(tile.transform, game.Id, 0, 0, 120, 120, 36);
            }
            return y + 184;
        }

        private float HomeCategoryCards(RectTransform top, PlayableGame[] all)
        {
            for (int i = 0; i <= HomeCategoryNames.Length; i++)
            {
                bool everything = i == HomeCategoryNames.Length;
                int index = everything ? -2 : i;
                float x = 32 + (i % 2) * 336, y = 24 + (i / 2) * 308;
                Color fill = everything ? Grape.DayPrimary : Grape.C(HomeCategoryColors[i]);
                // -2 means "all games" inside the Categories tab.
                var card = HomeShape(top, "Home.Category." + i, GrapeBevel, fill, x, y, 320, 286, () => HomeGo(HomeTabCategories, index));
                GrapeDrop(card, 10);
                if (everything)
                {
                    ReviewText(card.transform, all.Length.ToString(), 0, 50, 320, 120, 96, Grape.C(0xFFC23D)).alignment = TextAnchor.MiddleCenter;
                    ReviewText(card.transform, Loc.T("All games"), 0, 190, 320, 56, 38, Color.white).alignment = TextAnchor.MiddleCenter;
                    continue;
                }
                var ids = HomeCategoryGames[i];
                HomeThumb(card.transform, ids[1 % ids.Length], 26, 40, 104, 124, 20);
                HomeThumb(card.transform, ids[0], 190, 40, 104, 124, 20);
                HomeThumb(card.transform, ids[2 % ids.Length], 103, 22, 114, 150, 20);
                ReviewText(card.transform, Loc.T(HomeCategoryNames[i]), 28, 190, 270, 50, 38, Color.white);
                ReviewText(card.transform, ids.Length + " " + Loc.T("games"), 28, 242, 270, 32, 23, Color.white, false);
            }
            return 24 + 4 * 308;
        }

        // ---- Game cards --------------------------------------------------------

        private void HomeGameCell(RectTransform content, PlayableGame game, int index, bool list, ScrollRect scroll, LauncherNavigation navigation)
        {
            var cell = new GameObject("GameCard_" + game.Id, typeof(RectTransform)).GetComponent<RectTransform>();
            cell.SetParent(content, false);
            var banner = new GameObject("Banner", typeof(RectTransform)).GetComponent<RectTransform>();
            banner.SetParent(cell, false);
            banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(.5f, .5f);
            banner.sizeDelta = list ? new Vector2(656, 112) : new Vector2(208, 370);
            banner.anchoredPosition = Vector2.zero;

            Color frameColor = HomeCard;
            var frame = Panel(banner, frameColor); frame.name = "Frame"; Stretch(frame);
            ReviewPlate(frame, frameColor, list ? 30 : 28); frame.GetComponent<Image>().raycastTarget = false;
            if (!list) GrapeDrop(frame.GetComponent<Image>(), 8);
            var card = ReviewButton(banner, "Launch_" + game.Id, "", frameColor, () => HomeOpen(game, scroll), 0, 0, 1, 1);
            var cardRect = card.GetComponent<RectTransform>();
            if (list) Place(cardRect, 12, 11, 70, 90); else Place(cardRect, 8, 8, 192, 248);
            ReviewPlate(cardRect, frameColor, list ? 18 : 22);
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (!AddPoster(card.transform, game.Id))
            {
                var art = new GameObject("Fallback illustration", typeof(RectTransform), typeof(CanvasRenderer), typeof(LauncherArtwork)).GetComponent<LauncherArtwork>();
                art.transform.SetParent(card.transform, false); Stretch(art.rectTransform); art.SetGame(game.Id);
                AddLauncherNumbers(card.transform, game.Id);
            }

            if (list)
            {
                // The whole row opens the game.
                HomeShape(banner, "Row", null, Color.clear, 0, 0, 656, 112, () => HomeOpen(game, scroll));
                var name = ReviewText(banner, Loc.T(game.Title), 106, 14, 450, 48, 31, ReviewInk);
                name.resizeTextForBestFit = true; name.resizeTextMinSize = 20; name.resizeTextMaxSize = 31;
                int c = Array.FindIndex(HomeCategoryGames, ids => ids.Contains(game.Id));
                if (c >= 0) ReviewText(banner, Loc.T(HomeCategoryNames[c]), 106, 64, 300, 32, 22, Grape.C(HomeCategoryColors[c]));
                if (IsFavourite(game.Id)) HomeSprite(banner, "star", Grape.C(0xE8A600), 600, 56);
            }
            if (!list)
            {
                // The whole card opens the game, not only the poster.
                HomeShape(banner, "Row", null, Color.clear, 0, 256, 208, 114, () => HomeOpen(game, scroll));
                int c = Array.FindIndex(HomeCategoryGames, ids => ids.Contains(game.Id));
                if (c >= 0)
                {
                    float width = 30 + HomeCategoryNames[c].Length * 13;
                    var pill = HomePlate(banner, 16, 222, width, 36, Grape.C(HomeCategoryColors[c]), 0, 18);
                    ReviewText(pill, Loc.T(HomeCategoryNames[c]), 0, 0, width, 36, 19, Color.white).alignment = TextAnchor.MiddleCenter;
                }
                var title = ReviewText(banner, Loc.T(game.Title), 8, 270, 192, 44, 27, ReviewInk);
                title.alignment = TextAnchor.MiddleCenter;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 16; title.resizeTextMaxSize = 27;
                string line = HomeCardLine(game.Id);
                if (line != null)
                {
                    var info = HomePlate(banner, 20, 318, 168, 38, Grape.C(ReferenceDarkMode ? 0x372955 : 0xF0EAFB), 0, 19);
                    var cupIcon = HomeArt(info, "Home_cup", 8, 1, 36, 36); cupIcon.color = Grape.C(0xE8A600);
                    ReviewText(info, line, 40, 0, 124, 38, 21, HomeMuted, false).alignment = TextAnchor.MiddleCenter;
                }
                else
                {
                    ReviewText(banner, Loc.T("Not played yet"), 8, 318, 192, 38, 20, Grape.C(0x9A8CB5), false).alignment = TextAnchor.MiddleCenter;
                    HomeArt(banner, "Home_ribbon", 138, -8, 76, 48);
                }
            }
            card.gameObject.AddComponent<LauncherCardFocus>().Initialize(navigation, index);
        }

        // ---- Small drawing helpers ---------------------------------------------

        private Button HomeShape(Transform parent, string name, Sprite sprite, Color fill, float x, float y, float w, float h, Action action)
        {
            var button = ReviewButton(parent, name, "", fill, action, x, y, w, h);
            if (sprite != null)
            {
                button.image.sprite = sprite;
                button.image.type = sprite == Grape.Octagon ? Image.Type.Simple : Image.Type.Sliced;
            }
            return button;
        }

        // Poster crop used outside the game list (named "Thumb", never "Poster").
        private void HomeThumb(Transform parent, string id, float x, float y, float w, float h, float radius)
        {
            var texture = Art.Poster(id);
            if (texture == null) return;
            var holder = Panel(parent, Color.white); Place(holder, x, y, w, h); ReviewPlate(holder, Color.white, radius);
            holder.GetComponent<Image>().raycastTarget = false;
            holder.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var image = new GameObject("Thumb", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(holder, false); image.texture = texture; image.raycastTarget = false; Stretch(image.rectTransform);
            float want = w / h, have = texture.width / (float)texture.height;
            image.uvRect = have > want ? new Rect((1 - want / have) / 2, 0, want / have, 1) : new Rect(0, (1 - have / want) / 2, 1, have / want);
        }

        // Icons rendered from the approved drawings (Resources/ReferenceUI/Home_*).
        private void HomeSprite(Transform parent, string kind, Color ink, float cx, float cy)
        {
            var image = new GameObject("Icon." + kind, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = Art.ReferenceIcon("Home_" + kind);
            image.color = ink; image.raycastTarget = false;
            Place(image.rectTransform, cx - 32, cy - 32, 64, 64);
        }

        private static readonly Dictionary<string, Sprite> HomeSprites = new Dictionary<string, Sprite>();

        private static RectTransform HomeGradient(Transform parent, Color from, Color to, float x, float y, float w, float h)
        {
            string key = ColorUtility.ToHtmlStringRGB(from) + ColorUtility.ToHtmlStringRGB(to);
            Sprite sprite;
            if (!HomeSprites.TryGetValue(key, out sprite) || sprite == null)
            {
                var texture = new Texture2D(1, 64, TextureFormat.RGBA32, false);
                texture.wrapMode = TextureWrapMode.Clamp;
                for (int i = 0; i < 64; i++) texture.SetPixel(0, i, Color.Lerp(to, from, i / 63f));
                texture.Apply();
                HomeSprites[key] = sprite = Sprite.Create(texture, new Rect(0, 0, 1, 64), new Vector2(.5f, .5f), 100);
            }
            var rect = Panel(parent, Color.white); Place(rect, x, y, w, h);
            var image = rect.GetComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
            return rect;
        }

        private static Sprite HomeGlow()
        {
            Sprite sprite;
            if (HomeSprites.TryGetValue("glow", out sprite) && sprite != null) return sprite;
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f)));
            texture.Apply();
            return HomeSprites["glow"] = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100);
        }
    }

    // Keeps the sections above the game cards moving with the list.
    public sealed class HomeFollowScroll : MonoBehaviour
    {
        public RectTransform Content;
        private void LateUpdate()
        {
            if (Content != null) ((RectTransform)transform).anchoredPosition = new Vector2(0, Content.anchoredPosition.y);
        }
    }

    // Sideways filter strip: mostly-vertical drags go to the page behind it.
    public sealed class HomeSideScroll : ScrollRect
    {
        public ScrollRect Outer;
        private bool _outer;
        public override void OnBeginDrag(PointerEventData data)
        {
            _outer = Outer != null && Mathf.Abs(data.delta.y) > Mathf.Abs(data.delta.x);
            if (_outer) Outer.OnBeginDrag(data); else base.OnBeginDrag(data);
        }
        public override void OnDrag(PointerEventData data) { if (_outer) Outer.OnDrag(data); else base.OnDrag(data); }
        public override void OnEndDrag(PointerEventData data) { if (_outer) Outer.OnEndDrag(data); else base.OnEndDrag(data); }
        public override void OnInitializePotentialDrag(PointerEventData data)
        {
            if (Outer != null) Outer.OnInitializePotentialDrag(data);
            base.OnInitializePotentialDrag(data);
        }
    }
}
