using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Per-game lobby: artwork, summary, records, difficulty/mode choice,
    // favourite toggle and PLAY/CONTINUE. Gameplay back returns here.
    public sealed partial class PocketArcadeApp
    {
        private static readonly string[] SortDifficultyNames = { "EASY", "MEDIUM", "HARD", "EXTRA HARD", "ULTRA HARD" };
        private static readonly int[] SortDifficultyOffsets = { 0, 3, 6, 10, 14 };

        private static bool IsFavourite(string id) { return SaveStore.GetInt("fav." + id, 0) != 0; }

        private PlayableGame GameById(string id) { return PlayableGames().FirstOrDefault(g => g.Id == id); }

        private int _lobbyDirection = 1;

        private void BackToLobby(string id)
        {
            // Recorded original (4 in a Row, Tic Tac Toe, Sound Memory, Reversi and the
            // 2026-11-24 multi-game recording): Back from a game goes straight to the
            // menu - fade to white 0.12 s, ~0.2 s white, menu fades in.
            AnalyticsExit("back");
            if (Art.HasReferenceArtwork)
            {
                if (MotionInstant) { ShowLauncher(); return; }
                ReferenceFadeToWhite(.12f, .2f, () => { _launcherRevealFromWhite = true; ShowLauncher(); });
                return;
            }
            _lobbyDirection = -1;
            var game = GameById(id);
            if (game == null) ShowLauncher(); else ShowLobby(game);
        }

        private void ShowLobby(PlayableGame game)
        {
            // A game that returns to its setup screen ends its session.
            AnalyticsExit("lobby");
            if (Art.HasReferenceArtwork) { ShowReferenceLobby(game); return; }
            _screenSession++;
            _gameSkin = null; _lastScreenId = null;
            PersistClocks();
            Color accent = LauncherArtwork.BackgroundFor(game.Id);
            _gameSkin = new GameSkin { Id = game.Id, Accent = accent, Page = Color.Lerp(Ui.Bg, accent, .22f), Header = Color.Lerp(Ui.Bg, accent, .55f), Text = Ui.Text, OnHeader = Color.white, Primary = Ui.Primary, Secondary = Color.Lerp(Ui.SurfaceHi, accent, .18f), Hint = Ui.Accent };
            Clear();
            var marker = Panel(_root, Color.clear); marker.name = "Lobby"; marker.GetComponent<Image>().raycastTarget = false; Place(marker, 0, 0, 1, 1);
            TopBar(game.Title, ShowLauncher);
            ScreenEnter(_lobbyDirection); _lobbyDirection = 1;
            bool fav = IsFavourite(game.Id);
            var star = HeaderIcon("Lobby.Favourite", "star", "", ScreenW - 134, () =>
            {
                SaveStore.SetInt("fav." + game.Id, IsFavourite(game.Id) ? 0 : 1); SaveStore.Flush();
                Play(Sfx.Pop); ShowLobby(game); Toast(IsFavourite(game.Id) ? "Added to favourites" : "Removed from favourites");
            });
            star.GetComponentInChildren<GameplayGlyph>().color = fav ? Ui.Gold : new Color(1, 1, 1, .45f);

            // Artwork card.
            float artH = Mathf.Clamp(ScreenH - 190 - 520, 560, 1100), artW = Mathf.Min(ScreenW - 120, artH * 624f / 800f);
            var card = Panel(_root, accent); card.name = "Lobby.Art"; card.GetComponent<Image>().raycastTarget = false;
            card.GetComponent<Image>().sprite = LauncherRounded(); card.GetComponent<Image>().type = Image.Type.Sliced;
            Place(card, (ScreenW - artW) / 2, 190, artW, artH);
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = new GameObject("Lobby artwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(LauncherArtwork));
            art.transform.SetParent(card, false); Stretch(art.GetComponent<RectTransform>());
            art.GetComponent<LauncherArtwork>().SetGame(game.Id);
            if (!AddPoster(card, game.Id)) AddLauncherNumbers(card, game.Id);
            UiMotion.Pop(card, 0, .3f);

            float y = 190 + artH + 30;
            var summary = Text(_root, game.Summary, 34, FontStyle.Normal, Ui.Text); summary.color = Ui.Text;
            summary.alignment = TextAnchor.MiddleCenter; Place(summary.rectTransform, 80, y, ScreenW - 160, 90);
            y += 100;
            string progress = LauncherProgress(game.Id);
            if (progress != null)
            {
                var pill = Panel(_root, new Color(1, 1, 1, .08f)); pill.GetComponent<Image>().raycastTarget = false;
                Place(pill, (ScreenW - 520) / 2, y, 520, 64); RoundSurface(pill, new Color(1, 1, 1, .08f));
                var label = Text(pill, progress, 28, FontStyle.Bold, Ui.Gold); label.color = Ui.Gold; label.alignment = TextAnchor.MiddleCenter; Stretch(label.rectTransform);
                y += 84;
            }

            // Difficulty / mode choices.
            string[] options; int selected; Action<int> choose;
            LobbyOptions(game.Id, out options, out selected, out choose);
            if (options != null)
            {
                var caption = Text(_root, game.Id == "57_DOTSBOXES" ? "BOARD SIZE" : game.Id == "4_TRIS" || game.Id == "44_CONNECT4" || game.Id == "117_REVERSI" ? "OPPONENT" : "DIFFICULTY", 24, FontStyle.Bold, Ui.Muted);
                caption.color = Ui.Muted; caption.alignment = TextAnchor.MiddleCenter; Place(caption.rectTransform, 60, y, ScreenW - 120, 40);
                y += 48;
                float gap = 14, w = (ScreenW - 96 - gap * (options.Length - 1)) / options.Length;
                for (int i = 0; i < options.Length; i++)
                {
                    int choice = i; bool on = i == selected;
                    var b = Button(_root, options[i], on ? Mint : Ink, () => { choose(choice); Play(Sfx.Tap); ShowLobby(game); });
                    b.name = "Lobby.Option." + i; b.GetComponentInChildren<Text>().fontSize = w < 230 ? 24 : 28;
                    Place(b.GetComponent<RectTransform>(), 48 + i * (w + gap), y, w, 92);
                }
            }

            string playLabel = LobbyHasProgress(game.Id) ? "CONTINUE" : "PLAY";
            var play = ActionRow(BottomRow(0), new Act("Lobby.Play", playLabel, "arrow1", 0, () => OpenGameWithAnalytics(game)));
            UiMotion.Pulse(play[0], .35f);
            var how = ActionRow(BottomRow(1), new Act("Lobby.Help", "HOW TO PLAY", null, 1, () => ShowHelp("How to play", HelpFor(game.Id) ?? game.Summary, game.Id)));
            _back = ShowLauncher;
        }

        private bool LobbyHasProgress(string id)
        {
            switch (id)
            {
                case "111_NUMBERSUMS": return SaveStore.Load<SumsSave>("sums.v1") != null;
                case "152_MATCHINGNUMBERS": return SaveStore.Load<MatchingSave>("matching.v1") != null || SaveStore.Load<MatchingRefSave>("matching.v2") != null;
                case "49_MEMORY": return SaveStore.Load<MemorySave>("memory.v1") != null || SaveStore.Load<MemoryDuelSave>("memory.v2") != null || SaveStore.Load<MemoryDuelSave>("memory.friend.v2") != null;
                case "60_SLIDINGPUZZLE": return SaveStore.Load<SlidingSave>("sliding.v1") != null || SaveStore.Load<SlidingRefSave>("sliding.v2") != null;
                case "59_SUDOKU": return SaveStore.Load<SudokuSave>("sudoku.v1") != null;
                case "80_MINESWEEPER": return SaveStore.Load<MinesweeperSave>("minesweeper.v1") != null;
                case "73_2048": return SaveStore.Load<NumberSlideSave>("numberslide.v1") != null;
                default: return false;
            }
        }

        private void LobbyOptions(string id, out string[] options, out int selected, out Action<int> choose)
        {
            options = null; selected = 0; choose = null;
            switch (id)
            {
                case "59_SUDOKU":
                    options = new[] { "EASY", "MEDIUM", "HARD" };
                    selected = SaveStore.GetInt("pref.sudoku", _sudoku != null ? _sudoku.Difficulty : 0);
                    choose = d =>
                    {
                        SaveStore.SetInt("pref.sudoku", d);
                        if (_sudoku == null) { var save = SaveStore.Load<SudokuSave>("sudoku.v1"); if (save != null) { try { _sudoku = new SudokuBoard(save.seed, 0); _sudoku.Restore(save); } catch (ArgumentException) { _sudoku = null; } } }
                        if (_sudoku == null || _sudoku.Difficulty != d)
                        { _sudoku = new SudokuBoard(Environment.TickCount, d); SaveStore.SetInt("sudoku.mistakes", 0); SaveStore.SetInt("sudoku.hints", 3); ResetClock("59_SUDOKU"); }
                    };
                    break;
                case "80_MINESWEEPER":
                    options = new[] { "EASY", "MEDIUM", "HARD" };
                    selected = SaveStore.GetInt("pref.mines", 0);
                    choose = d =>
                    {
                        SaveStore.SetInt("pref.mines", d);
                        int size = new[] { 9, 12, 16 }[d];
                        if (_minesweeper == null)
                        {
                            var save = SaveStore.Load<MinesweeperSave>("minesweeper.v1");
                            if (save != null) { try { _minesweeper = new MinesweeperBoard(save.seed, save.width, save.height, save.mineCount); _minesweeper.Restore(save); } catch (ArgumentException) { _minesweeper = null; } }
                        }
                        if (_minesweeper == null || _minesweeper.Width != size)
                        { _minesweeper = new MinesweeperBoard(Environment.TickCount, size, size, new[] { 10, 22, 40 }[d]); ResetClock("80_MINESWEEPER"); }
                    };
                    break;
                case "99_WATERSORT": case "118_RINGSORT":
                    options = SortDifficultyNames;
                    selected = SaveStore.GetInt("sortdiff." + id, 0);
                    bool nuts = id == "118_RINGSORT";
                    choose = d =>
                    {
                        SaveStore.SetInt("sortdiff." + id, d);
                        if (nuts) _nutsSortBoard = null; else _waterSortBoard = null;
                        SaveStore.Delete(nuts ? NutsSaveKey : "sort.water.v1");
                    };
                    break;
                case "4_TRIS": case "44_CONNECT4": case "117_REVERSI":
                {
                    string key = "duel." + (id == "4_TRIS" ? "TicTacToe" : id == "44_CONNECT4" ? "ConnectFour" : "Reversi") + ".v1";
                    var save = SaveStore.Load<DuelSave>(key) ?? new DuelSave();
                    options = new[] { "CPU EASY", "CPU MEDIUM", "CPU HARD", "2 PLAYERS" };
                    selected = save.vsComputer ? Mathf.Clamp(save.strength, 0, 2) : 3;
                    choose = d =>
                    {
                        var current = SaveStore.Load<DuelSave>(key) ?? new DuelSave();
                        bool cpu = d < 3;
                        if (current.vsComputer != cpu) { current.moves = null; current.gameCounted = false; }
                        current.vsComputer = cpu; if (cpu) current.strength = d;
                        SaveStore.Write(key, current);
                    };
                    break;
                }
                case "57_DOTSBOXES":
                    options = new[] { "3 x 3", "4 x 4", "5 x 5", "6 x 6" };
                    selected = ReferenceDifficultyFor(id);
                    choose = d => SetReferenceDifficulty(id, d);
                    break;
                case "92_FLOW":
                    options = SortDifficultyNames;
                    selected = ReferenceDifficultyFor(id);
                    choose = d => SetReferenceDifficulty(id, d);
                    break;
            }
        }
    }
}
