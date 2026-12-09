using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Chess Puzzles presentation following the user's recording
    // "WhatsApp Video 2026-11-24 at 3.24.33 PM" (Medium Level 2, mate in 2 as
    // Black; spec UIReview/specs-20261124/81_CHESSPUZZLE.md) and the APK UI
    // sheet (apk-ui-analysis-20261124/81_CHESSPUZZLE.md). Steel-blue page,
    // full-width black band with tan squares, cyan "Current Streak", status
    // texts, green VIEW SOLUTION, yellow 80 px hint (count, Free, video
    // badges), colour toast, bot reply 1.42 s after landing, check "sweat
    // drops", and "Puzzle Solved!" / "Checkmate!" with the step panel and coral
    // NEXT PUZZLE (no overlay). Pieces, drops and the puzzle set are
    // independently drawn / generated (ChessRefModels.cs).
    public sealed partial class PocketArcadeApp
    {
        private ChessRefGame _chessRef;
        private bool _chessFromNext;
        private const string ChessRefSaveKey = "chesspuzzle.v2";
        // Paper look: blue board, and move marks chosen apart from each other and from the dots:
        // my last move = gold, bot's last move = coral, selected = green, hint = violet, legal-move dot = dark ink,
        // capture target = red wash. Light / Dark are the two square shades the mark sits on.
        private static readonly Color ChessPage = new Color32(36, 21, 80, 255);
        private static readonly Color ChessLight = new Color32(214, 226, 240, 255);
        private static readonly Color ChessDark = new Color32(112, 150, 192, 255);
        private static readonly Color ChessHintLight = new Color32(172, 140, 226, 255);
        private static readonly Color ChessHintDark = new Color32(132, 96, 196, 255);
        private static readonly Color ChessSelectLight = new Color32(110, 214, 134, 255);
        private static readonly Color ChessSelectDark = new Color32(58, 170, 98, 255);
        private static readonly Color ChessDotLight = new Color32(44, 34, 48, 215);
        private static readonly Color ChessDotDark = new Color32(30, 22, 38, 225);
        private static readonly Color ChessCapture = new Color32(206, 48, 68, 175);
        private static readonly Color ChessPlayerLight = new Color32(246, 214, 84, 255);
        private static readonly Color ChessPlayerDark = new Color32(216, 172, 40, 255);
        private static readonly Color ChessBotLight = new Color32(242, 152, 132, 255);
        private static readonly Color ChessBotDark = new Color32(218, 108, 94, 255);
        private static readonly Color ChessPill = new Color32(67, 40, 122, 255);
        private static readonly Color ChessStreak = new Color32(255, 206, 92, 255);
        private static readonly Color ChessHelpGreen = new Color32(46, 125, 80, 255);
        private static readonly Color ChessSolvedGreen = new Color32(46, 125, 80, 255);
        private static readonly Color ChessGold = new Color32(160, 110, 20, 255);
        private static readonly Color ChessWrong = new Color32(176, 40, 56, 255);
        private static readonly Color ChessViewGreen = new Color32(64, 140, 108, 255);
        private static readonly Color ChessViewLip = new Color32(44, 108, 80, 255);
        private static readonly Color ChessNext = new Color32(122, 31, 61, 255);
        private static readonly Color ChessNextLip = new Color32(92, 20, 44, 255);
        private static readonly Color ChessStepActive = new Color32(122, 31, 61, 255);
        private static readonly Color ChessStepInactive = new Color32(120, 110, 116, 255);
        private static readonly Color ChessIconPink = new Color32(204, 137, 171, 255);
        private const float ChessSquareW = 83.75f, ChessSquareH = 83.25f;

        private void ShowReferenceChess()
        {
            int session = ++_screenSession;
            const string id = "81_CHESSPUZZLE";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            // "chesspuzzle." keys are scoped per difficulty track by SaveStore.
            string serialKey = "chesspuzzle.ref.serial." + tier, streakKey = "chesspuzzle.ref.streak." + tier;
            if (_chessRef == null || _chessRef.Tier != tier)
            {
                _chessRef = null;
                var saved = SaveStore.Load<ChessRefSave>(ChessRefSaveKey);
                if (saved != null && saved.tier == tier)
                    try { _chessRef = ChessRefGame.FromSave(saved); } catch (ArgumentException) { }
                if (_chessRef == null) _chessRef = new ChessRefGame(tier, SaveStore.GetInt(serialKey, 0));
            }
            var game = _chessRef;
            bool fromNext = _chessFromNext; _chessFromNext = false;
            int level = Level(id);
            int streak = SaveStore.GetInt(streakKey, 0);
            int freeHints = Mathf.Max(0, SaveStore.GetInt("chesspuzzle.ref.hints", 1));
            bool flip = !game.PlayerIsWhite, busy = false, viewingStart = false, hintActive = false, hintShowTarget = false;
            int selected = -1, lastPlayerMove = -1, lastBotMove = -1;
            var targets = new List<int>();
            if (game.Ply > 0) { if (game.Ply % 2 == 1) lastPlayerMove = game.LastMove; else lastBotMove = game.LastMove; }
            float sweatUntil = -1;
            Action save = () => SaveStore.Write(ChessRefSaveKey, game.Save());
            string playerName = game.PlayerIsWhite ? "White" : "Black";

            // ---- Header (recorded: back only, dark pill, white Level, cyan streak) ----
            var page = ReviewPage(PaperPage, "Reference.Chess.Paper");
            VersusPagePaint(page, "Chess.PageColour", PaperPage);
            _back = () => BackToLobby(id);
            PaperGameIconButton(page, "Chess.Back", "PaperBack", 8, 112, 96, 48, PaperText2, () => BackToLobby(id));
            var headPlate = PaperGameStatPlate(page, 100, 112, 520, 96);
            Func<string, float, float, float, float, int, Color, bool, Text> headText = (value, hx, hy, hw, hh, size, tint, bold) =>
            {
                var text = ReviewText(headPlate, value, hx, hy, hw, hh, size, tint, bold);
                text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
                text.resizeTextForBestFit = true; text.resizeTextMinSize = 12; text.resizeTextMaxSize = size;
                text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
                return text;
            };
            headText(PaperT("Current streak", "Current Streak"), 10, 8, 250, 30, 22, PaperText2, false);
            var streakText = headText(streak.ToString(), 10, 38, 250, 52, 42, PaperAccent, true);
            streakText.name = "Chess.Streak";
            headText(PaperT(PaperMeSentence(SortDifficultyNames[tier]), SortDifficultyNames[tier]), 270, 8, 240, 30, 22, PaperText2, false);
            headText("Level " + level, 270, 38, 240, 52, 42, PaperText, true);
            var status = new GameObject("Chess.Status", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            status.SetParent(page, false); Place(status, 0, 226, 720, 120);
            var statusGroup = status.GetComponent<CanvasGroup>();
            var statusMain = ReviewText(status, "", 20, 4, 680, 72, 56, ChessSolvedGreen); statusMain.alignment = TextAnchor.MiddleCenter; statusMain.lineSpacing = .9f;
            var statusSub = ReviewText(status, "", 20, 72, 680, 40, 32, ChessGold); statusSub.alignment = TextAnchor.MiddleCenter;
            int statusVersion = 0;
            Action<string, Color, int, string, float> setStatus = (main, color, size, sub, hold) =>
            {
                statusVersion++; int v = statusVersion;
                statusMain.text = main ?? ""; statusMain.color = color; statusMain.fontSize = size;
                statusSub.text = sub ?? "";
                statusGroup.alpha = 1;
                if (hold > 0 && !MotionInstant)
                    StartCoroutine(SceTween(() => session == _screenSession && statusVersion == v, hold, .7f, t => statusGroup.alpha = 1 - t, null));
            };

            // ---- Body: board band, prompt and controls (720 x 1612 geometry) ----
            float extra = ReviewHeight - 1612f, scale = Mathf.Min(1, ReviewHeight / 1612f);
            float bs = Mathf.Max(0, extra) * .45f, cs = Mathf.Max(0, extra) * .85f;
            var body = new GameObject("Chess.Body", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(page, false); Place(body, 360 * (1 - scale), 0, 720, 1612); body.localScale = Vector3.one * scale;
            PaperVersusFrame(body, "Chess.Band", 6, 434 + bs, 708, 743, 28, new Color32(38, 66, 102, 255), new Color32(62, 98, 142, 255), new Color32(18, 30, 52, 255));
            var well = Panel(body, new Color32(24, 34, 54, 255)); well.name = "Chess.Well"; well.GetComponent<Image>().raycastTarget = false;
            Place(well, 20, 467 + bs, 682, 679);
            Func<int, int> display = sq => flip ? 63 - sq : sq;
            Func<int, Vector2> centre = sq => { int d = display(sq); return new Vector2(25 + (d % 8 + .5f) * ChessSquareW, 473 + bs + (d / 8 + .5f) * ChessSquareH); };
            var squares = new Image[64];
            for (int sq = 0; sq < 64; sq++)
            {
                int d = display(sq);
                var square = Panel(body, ChessLight); square.name = "Chess.Square." + sq;
                Place(square, 25 + d % 8 * ChessSquareW, 473 + bs + d / 8 * ChessSquareH, ChessSquareW + .5f, ChessSquareH + .5f);
                squares[sq] = square.GetComponent<Image>(); squares[sq].raycastTarget = false;
            }
            // Coordinates in the frame margin (decoration; they ignore input).
            for (int k = 0; k < 8; k++)
            {
                string file = ((char)('a' + (flip ? 7 - k : k))).ToString(), rank = ((char)('1' + (flip ? k : 7 - k))).ToString();
                var rk = ReviewText(body, rank, 6, 473 + bs + k * ChessSquareH + ChessSquareH / 2 - 14, 18, 28, 18, new Color32(214, 226, 240, 255), false);
                rk.alignment = TextAnchor.MiddleCenter; rk.raycastTarget = false; rk.name = "Chess.Rank." + rank;
                var fl = ReviewText(body, file, 25 + k * ChessSquareW, 473 + bs + 8 * ChessSquareH + 6, ChessSquareW, 28, 22, new Color32(214, 226, 240, 255), false);
                fl.alignment = TextAnchor.MiddleCenter; fl.raycastTarget = false; fl.name = "Chess.File." + file;
            }
            var dotLayer = new GameObject("Chess.Dots", typeof(RectTransform)).GetComponent<RectTransform>();
            dotLayer.SetParent(body, false); Place(dotLayer, 0, 0, 720, 1612);
            var pieceLayer = new GameObject("Chess.Pieces", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            pieceLayer.SetParent(body, false); Place(pieceLayer, 0, 0, 720, 1612);
            var inputLayer = new GameObject("Chess.Input", typeof(RectTransform)).GetComponent<RectTransform>();
            inputLayer.SetParent(body, false); Place(inputLayer, 0, 0, 720, 1612);
            var fxLayer = new GameObject("Chess.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            fxLayer.SetParent(body, false); Place(fxLayer, 0, 0, 720, 1612);

            var pieces = new Dictionary<int, ChessPieceGraphic>();
            Action<char[]> buildPieces = board =>
            {
                foreach (var piece in pieces.Values) if (piece != null) Destroy(piece.gameObject);
                pieces.Clear();
                for (int sq = 0; sq < 64; sq++)
                {
                    char c = board[sq];
                    if (c == ChessRef.Empty) continue;
                    var p = new GameObject("Chess.Piece." + sq, typeof(RectTransform), typeof(CanvasRenderer), typeof(ChessPieceGraphic)).GetComponent<ChessPieceGraphic>();
                    p.transform.SetParent(pieceLayer, false); p.raycastTarget = false;
                    p.Kind = ChessRef.Kind(c); p.White = ChessRef.IsWhite(c); p.color = Color.white;
                    var at = centre(sq);
                    PlaceCentered(p.rectTransform, at.x - 37, at.y - 39, 74, 74);
                    pieces[sq] = p;
                }
            };
            buildPieces(game.BoardCopy());

            Action paint = () =>
            {
                for (int sq = 0; sq < 64; sq++)
                {
                    int d = display(sq);
                    bool light = (d / 8 + d % 8) % 2 == 0;
                    Color color = light ? ChessLight : ChessDark;
                    if (!viewingStart)
                    {
                        if (lastBotMove >= 0 && (ChessRef.From(lastBotMove) == sq || ChessRef.To(lastBotMove) == sq)) color = light ? ChessBotLight : ChessBotDark;
                        if (lastPlayerMove >= 0 && (ChessRef.From(lastPlayerMove) == sq || ChessRef.To(lastPlayerMove) == sq)) color = light ? ChessPlayerLight : ChessPlayerDark;
                        int hintMove = hintActive ? game.HintMove : -1;
                        if (hintMove >= 0 && (ChessRef.From(hintMove) == sq || hintShowTarget && ChessRef.To(hintMove) == sq)) color = light ? ChessHintLight : ChessHintDark;
                        if (sq == selected) color = light ? ChessSelectLight : ChessSelectDark;
                    }
                    squares[sq].color = color;
                }
                foreach (Transform dot in dotLayer) Destroy(dot.gameObject);
                foreach (int to in targets)
                {
                    int d = display(to);
                    bool light = (d / 8 + d % 8) % 2 == 0;
                    var at = centre(to);
                    // Small dark dot; a target that holds a piece gets a larger red wash that shows around the piece.
                    bool capture = game.PieceAt(to) != ChessRef.Empty;
                    float dotSize = capture ? 80 : 30;
                    var dot = NutsFxImage(dotLayer, ReviewDisc(), capture ? ChessCapture : (light ? ChessDotLight : ChessDotDark), at.x, at.y, dotSize, dotSize);
                    dot.name = "Chess.Dot." + to;
                }
            };

            // ---- Prompt and controls ----
            string promptText = game.MateIn <= 1 ? playerName + " to move" : "Find the mate in " + game.MateIn + " as " + playerName;
            var promptHolder = new GameObject("Chess.PromptCard", typeof(RectTransform)).GetComponent<RectTransform>();
            promptHolder.SetParent(body, false); Place(promptHolder, 0, 0, 720, 1612);
            PaperCard(promptHolder, 24, 1236 + cs, 672, 80, 28);
            foreach (var image in promptHolder.GetComponentsInChildren<Image>(false)) image.raycastTarget = false;
            PaperDisc(promptHolder, 62, 1236 + cs + 31, 18, ChessSolvedGreen);
            var prompt = ReviewText(body, promptText, 90, 1236 + cs, 590, 80, 32, PaperText, false); prompt.alignment = TextAnchor.MiddleLeft;
            prompt.horizontalOverflow = HorizontalWrapMode.Wrap; prompt.resizeTextForBestFit = true; prompt.resizeTextMinSize = 18; prompt.resizeTextMaxSize = 32;
            prompt.name = "Chess.Prompt";
            Action viewSolution = null, hint = null, next = null;
            var viewButton = ShellLipButton(body, "Chess.ViewSolution", "VIEW SOLUTION", ChessViewGreen, ChessViewLip, 193, 1347 + cs, 337, 86, () => viewSolution(), 31);
            PaperVersusTool hintView = null;
            Func<ShellBadge> badgeNow = () => game.UsedSolution ? ShellBadge.Video : game.HintUsed ? ShellBadge.Free : freeHints > 0 ? ShellBadge.Count : ShellBadge.Video;
            Action buildHint = () =>
            {
                if (hintView != null) Destroy(hintView.Button.gameObject);
                hintView = PaperVersusToolButton(body, "Chess.Hint", "Hint", "Hint", 646, 1380 + cs, 96, () => hint(), badgeNow(), freeHints);
            };
            buildHint();
            RectTransform post = null;
            Action log = () =>
            {
                Debug.Log("ReferenceChess level=" + level + " tier=" + tier + " serial=" + game.Serial + " mateIn=" + game.MateIn + " player=" + playerName
                    + " ply=" + game.Ply + " turn=" + (game.IsSolved ? "solved" : game.IsPlayerTurn ? "player" : "bot") + " streak=" + streak + " freeHints=" + freeHints
                    + " usedSolution=" + game.UsedSolution + " hintUsed=" + game.HintUsed + " board=" + ChessRef.BoardText(game.BoardCopy()));
            };

            // Step panel and NEXT PUZZLE replace the controls after a solve.
            Action showPostSolve = () =>
            {
                if (post != null || session != _screenSession) return;
                prompt.gameObject.SetActive(false); promptHolder.gameObject.SetActive(false); viewButton.gameObject.SetActive(false);
                foreach (Transform child in body) if (child.name == "Panel" && child.GetSiblingIndex() == viewButton.transform.GetSiblingIndex() - 1) child.gameObject.SetActive(false);
                if (hintView != null) hintView.Button.gameObject.SetActive(false);
                post = new GameObject("Chess.PostSolve", typeof(RectTransform)).GetComponent<RectTransform>();
                post.SetParent(body, false); Place(post, 0, 0, 720, 1612);
                var panel = Panel(post, PvInk); Place(panel, 233, 1181 + cs, 254, 131); ReviewPlate(panel, PvInk, 20);
                panel.GetComponent<Image>().raycastTarget = false;
                Button backStep = null, forwardStep = null;
                Action paintSteps = null;
                backStep = ChessStepButton(post, "Chess.StepBack", 256, 1206 + cs, 86, true, () =>
                {
                    if (viewingStart) return;
                    viewingStart = true; buildPieces(game.InitialBoard()); paint(); paintSteps();
                });
                forwardStep = ChessStepButton(post, "Chess.StepForward", 381, 1210 + cs, 78, false, () =>
                {
                    if (!viewingStart) return;
                    viewingStart = false; buildPieces(game.BoardCopy()); paint(); paintSteps();
                });
                paintSteps = () =>
                {
                    backStep.image.color = viewingStart ? ChessStepInactive : ChessStepActive;
                    forwardStep.image.color = viewingStart ? ChessStepActive : ChessStepInactive;
                    foreach (var icon in backStep.GetComponentsInChildren<Image>()) if (icon != backStep.image) icon.color = viewingStart ? (Color)new Color32(126, 142, 150, 255) : Color.white;
                    foreach (var icon in forwardStep.GetComponentsInChildren<Image>()) if (icon != forwardStep.image) icon.color = viewingStart ? Color.white : new Color32(126, 142, 150, 255);
                };
                paintSteps();
                ShellLipButton(post, "Chess.NextPuzzle", "NEXT PUZZLE", ChessNext, ChessNextLip, 206, 1347 + cs, 310, 86, () => next(), 31);
                log();
            };

            // ---- Moves ----
            Action<int, Action> animateMove = (move, done) =>
            {
                int from = ChessRef.From(move), to = ChessRef.To(move);
                ChessPieceGraphic mover; pieces.TryGetValue(from, out mover);
                ChessPieceGraphic captured; pieces.TryGetValue(to, out captured);
                pieces.Remove(from);
                char after = game.PieceAt(to);
                if (mover != null) { pieces[to] = mover; mover.name = "Chess.Piece." + to; }
                Vector2 a = centre(from), b = centre(to);
                Action land = () =>
                {
                    if (mover != null && after != ChessRef.Empty && ChessRef.Kind(after) != mover.Kind) { mover.Kind = ChessRef.Kind(after); mover.SetVerticesDirty(); }
                    if (done != null) done();
                };
                if (MotionInstant || mover == null)
                {
                    if (captured != null && captured != mover) Destroy(captured.gameObject);
                    if (mover != null) mover.rectTransform.anchoredPosition = new Vector2(b.x, -b.y + 2);
                    land(); return;
                }
                mover.transform.SetAsLastSibling();
                float duration = .27f; bool removed = false;
                StartCoroutine(SceTween(() => session == _screenSession && mover != null, 0, duration, t =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    var p = Vector2.Lerp(a, b, e);
                    mover.rectTransform.anchoredPosition = new Vector2(p.x, -p.y + 2);
                    if (!removed && captured != null && t * duration >= duration - .1f) { removed = true; Destroy(captured.gameObject); }
                }, () => { if (captured != null && !removed) Destroy(captured.gameObject); land(); }));
            };

            Action botMove = () =>
            {
                if (session != _screenSession || game.IsSolved || game.IsPlayerTurn) return;
                int move = game.BotReply();
                if (move < 0) { busy = false; return; }
                lastBotMove = move; save(); Play(Sfx.Place); paint();
                animateMove(move, () => { busy = false; paint(); log(); });
            };

            Action solvedFlow = () =>
            {
                if (game.UsedSolution) AnalyticsLoss(id); else AnalyticsWin(id);
                Play(Sfx.Win);
                setStatus("Puzzle Solved!", ChessSolvedGreen, 58, "Checkmate!", 0);
                if (!game.UsedSolution) { streak++; SaveStore.SetInt(streakKey, streak); streakText.text = streak.ToString(); }
                sweatUntil = Time.unscaledTime + 2f;
                if (MotionInstant) showPostSolve();
                else StartCoroutine(ResultAfter(session, .66f, showPostSolve));
            };

            Action<int> wrongFlow = move =>
            {
                Play(Sfx.Bad);
                if (streak != 0) { streak = 0; SaveStore.SetInt(streakKey, 0); streakText.text = "0"; }
                setStatus("Wrong move.\nTry again!", ChessWrong, 36, null, 2.2f);
                ChessPieceGraphic mover;
                if (MotionInstant || !pieces.TryGetValue(ChessRef.From(move), out mover) || mover == null) { log(); return; }
                busy = true;
                Vector2 a = centre(ChessRef.From(move)), b = centre(ChessRef.To(move));
                mover.transform.SetAsLastSibling();
                StartCoroutine(SceTween(() => session == _screenSession && mover != null, 0, .85f, t =>
                {
                    float s = t * .85f, k = s < .25f ? 1 - (1 - s / .25f) * (1 - s / .25f) : s < .6f ? 1 : 1 - Mathf.SmoothStep(0, 1, (s - .6f) / .25f);
                    var p = Vector2.Lerp(a, b, k);
                    mover.rectTransform.anchoredPosition = new Vector2(p.x, -p.y + 2);
                }, () => { busy = false; log(); }));
            };

            Action<int, bool> playerMove = (move, viaSolution) =>
            {
                if (session != _screenSession) return;
                int result = game.TryPlayerMove(move);
                if (result == ChessRefGame.MoveIllegal) return;
                selected = -1; targets.Clear();
                if (result == ChessRefGame.MoveWrong) { paint(); wrongFlow(move); return; }
                hintActive = false; hintShowTarget = false;
                lastPlayerMove = move; busy = true; save(); Play(Sfx.Place);
                if (result == ChessRefGame.MoveSolved) solvedFlow();
                else if (!viaSolution) setStatus("Correct!\nNow find the next move!", ChessSolvedGreen, 34, null, 3f);
                paint();
                animateMove(move, () =>
                {
                    if (result == ChessRefGame.MoveSolved) { busy = false; paint(); log(); return; }
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.42f, botMove));
                    log();
                });
            };

            Action<int> tapSquare = sq =>
            {
                if (session != _screenSession || busy || game.IsSolved || viewingStart || !game.IsPlayerTurn) return;
                char piece = game.PieceAt(sq);
                if (selected >= 0 && targets.Contains(sq)) { playerMove(ChessRef.MakeMove(selected, sq), false); return; }
                if (piece != ChessRef.Empty && ChessRef.Owns(piece, game.PlayerIsWhite))
                {
                    if (selected == sq) { selected = -1; targets.Clear(); }
                    else { selected = sq; targets.Clear(); foreach (int m in game.MovesFrom(sq)) targets.Add(ChessRef.To(m)); }
                    paint(); return;
                }
                if (piece != ChessRef.Empty && page.Find("Shell.Toast") == null)
                    ShellToast(page, "In this puzzle, you are playing as " + playerName + ", so you need to move a " + playerName + " piece!", null, 1.75f);
                selected = -1; targets.Clear(); paint();
            };
            for (int sq = 0; sq < 64; sq++)
            {
                int captured = sq, d = display(sq);
                var cell = ReviewButton(inputLayer, "Chess.Cell." + sq, "", new Color(1, 1, 1, 0), () => tapSquare(captured),
                    25 + d % 8 * ChessSquareW, 473 + bs + d / 8 * ChessSquareH, ChessSquareW, ChessSquareH);
                cell.transition = Selectable.Transition.None;
                var press = cell.GetComponent<PressScale>(); if (press != null) Destroy(press);
            }

            viewSolution = () =>
            {
                if (session != _screenSession || busy || !game.IsPlayerTurn) return;
                int move = game.ExpectedMove;
                if (move < 0) return;
                AnalyticsHint(id);
                game.UsedSolution = true; hintActive = false; hintShowTarget = false; selected = -1; targets.Clear();
                if (streak != 0) { streak = 0; SaveStore.SetInt(streakKey, 0); }
                streakText.text = "0";
                save(); buildHint(); paint();
                if (game.MovesLeft > 1) setStatus("Here's one move.\nNow find the next.", ChessHelpGreen, 34, null, 4.9f);
                busy = true;
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .29f, () => { busy = false; playerMove(move, true); }));
            };

            hint = () =>
            {
                if (session != _screenSession || busy || !game.IsPlayerTurn) return;
                if (game.HintMove < 0) return;
                // The button's badge decides: Count/Free hints are free; at the
                // video badge AdMob builds play a rewarded ad first (granted
                // directly where there are no ads).
                bool needsAd = badgeNow() == ShellBadge.Video;
                // Nothing more to show: never ask for a video then.
                if (needsAd && AdsEnabled && hintActive && hintShowTarget) return;
                WithRewardedAd(needsAd, () =>
                {
                    if (busy || !game.IsPlayerTurn || game.HintMove < 0) return;
                    if (!hintActive || !hintShowTarget) AnalyticsHint(id);
                    bool wasActive = hintActive;
                    if (hintActive) hintShowTarget = true;
                    hintActive = true;
                    if (!game.HintUsed)
                    {
                        game.HintUsed = true;
                        if (freeHints > 0) { freeHints--; SaveStore.SetInt("chesspuzzle.ref.hints", freeHints); }
                        save();
                    }
                    buildHint(); Play(Sfx.Pop); paint(); log();
                    if (!MotionInstant && !wasActive) StartCoroutine(ChessHintPulse(session, () => hintActive && !viewingStart ? FindPiece(pieces, game.HintMove) : null));
                });
            };

            next = () =>
            {
                if (session != _screenSession) return;
                if (game.UsedSolution) AnalyticsLoss(id); else AnalyticsWin(id);
                if (!game.UsedSolution) SetLevel(id, Level(id) + 1);
                int serial = game.Serial + 1;
                SaveStore.SetInt(serialKey, serial);
                _chessRef = new ChessRefGame(tier, serial);
                SaveStore.Write(ChessRefSaveKey, _chessRef.Save());
                _chessFromNext = true;
                ShowReferenceChess();
                AnalyticsNextLevel(id);
            };

            paint();

            // Check "sweat drops" from a king in check (recorded ~3-4 per second).
            if (!MotionInstant)
                StartCoroutine(ChessSweat(session, fxLayer, () =>
                {
                    if (viewingStart || game.IsSolved && Time.unscaledTime > sweatUntil) return null;
                    for (int side = 0; side < 2; side++)
                    {
                        bool white = side == 0;
                        if (!game.InCheck(white)) continue;
                        int king = ChessRef.King(game.BoardCopy(), white);
                        if (king >= 0) return centre(king);
                    }
                    return null;
                }));

            // Entry: recorded board first, pieces and prompt 0.62 s later. After
            // NEXT PUZZLE everything appears at once and the solved texts fade.
            if (fromNext)
            {
                setStatus("Puzzle Solved!", ChessSolvedGreen, 58, "Checkmate!", .08f);
            }
            else if (!MotionInstant && !game.IsSolved && game.Ply == 0)
            {
                var group = pieceLayer.GetComponent<CanvasGroup>(); group.alpha = 0; prompt.enabled = false;
                busy = true;
                StartCoroutine(ResultAfter(session, .62f, () => { group.alpha = 1; prompt.enabled = true; busy = false; }));
            }
            if (game.IsSolved)
            {
                setStatus("Puzzle Solved!", ChessSolvedGreen, 58, "Checkmate!", 0);
                showPostSolve();
            }
            else if (!game.IsPlayerTurn)
            {
                busy = true;
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .6f, botMove));
            }
            save(); log();
        }

        private static ChessPieceGraphic FindPiece(Dictionary<int, ChessPieceGraphic> pieces, int move)
        {
            if (move < 0) return null;
            ChessPieceGraphic piece;
            return pieces.TryGetValue(ChessRef.From(move), out piece) ? piece : null;
        }

        // Recorded hint pulse: grow to 1.43x in 0.16 s, hold 0.25 s, snap to
        // 0.92x, settle in 0.17 s; repeats about every 2.7 s while active.
        private IEnumerator ChessHintPulse(int session, Func<ChessPieceGraphic> target)
        {
            while (session == _screenSession)
            {
                var piece = target();
                if (piece == null) yield break;
                float time = 0;
                while (time < .58f)
                {
                    if (session != _screenSession || piece == null) yield break;
                    float s = time < .16f ? Mathf.Lerp(1, 1.43f, time / .16f) : time < .41f ? 1.43f : time < .43f ? .92f : Mathf.Lerp(.92f, 1, (time - .43f) / .15f);
                    piece.transform.localScale = Vector3.one * s;
                    yield return null; time += Time.unscaledDeltaTime;
                }
                if (piece != null) piece.transform.localScale = Vector3.one;
                time = 0;
                while (time < 2.1f) { if (session != _screenSession || target() != piece) { if (piece != null) piece.transform.localScale = Vector3.one; yield break; } yield return null; time += Time.unscaledDeltaTime; }
            }
        }

        private IEnumerator ChessSweat(int session, RectTransform fx, Func<Vector2?> source)
        {
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            while (session == _screenSession && fx != null)
            {
                var at = source();
                if (at.HasValue)
                {
                    var drop = new GameObject("Chess.SweatDrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(ChessDropGraphic)).GetComponent<ChessDropGraphic>();
                    drop.transform.SetParent(fx, false); drop.raycastTarget = false; drop.color = Color.white;
                    var rect = drop.rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
                    float side = random.Next(2) == 0 ? -1 : 1;
                    rect.anchoredPosition = new Vector2(at.Value.x + side * 22, -at.Value.y + 26);
                    float size = 24 + (float)random.NextDouble() * 12;
                    rect.sizeDelta = new Vector2(size * .82f, size);
                    rect.localRotation = Quaternion.Euler(0, 0, -side * (25 + (float)random.NextDouble() * 30));
                    var fxp = drop.gameObject.AddComponent<NutsFxParticle>();
                    fxp.Velocity = new Vector2(side * (110 + (float)random.NextDouble() * 90), 170 + (float)random.NextDouble() * 90);
                    fxp.Gravity = 520; fxp.Life = .42f; fxp.FadeIn = .04f; fxp.FadeOut = .2f; fxp.Spin = -side * 60;
                }
                float wait = .27f + (float)random.NextDouble() * .06f, time = 0;
                while (time < wait) { yield return null; time += Time.unscaledDeltaTime; if (session != _screenSession) yield break; }
            }
        }

        private Button ChessStepButton(RectTransform parent, string name, float x, float y, float size, bool back, Action action)
        {
            var button = ReviewButton(parent, name, "", ChessStepActive, action, x, y, size, size);
            ReviewPlate(button.GetComponent<RectTransform>(), ChessStepActive, 12);
            var states = button.colors; states.normalColor = states.selectedColor = states.highlightedColor = Color.white; button.colors = states;
            var sprite = Art.ReferenceIcon("NextStep");
            if (sprite != null)
            {
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(button.transform, false); icon.sprite = sprite; icon.preserveAspect = true; icon.raycastTarget = false;
                PlaceCentered(icon.rectTransform, size * .22f, size * .25f, size * .56f, size * .5f);
                if (back) icon.rectTransform.localScale = new Vector3(-1, 1, 1);
            }
            else
            {
                var arrow = ReviewText(button.transform, back ? "|<" : ">|", 0, 0, size, size, 34, Color.white); arrow.alignment = TextAnchor.MiddleCenter;
            }
            return button;
        }

        // Independently drawn flat chess piece: convex parts with a thick dark
        // outline and a soft drop shadow (recorded look: white or charcoal fill).
        private sealed class ChessPieceGraphic : MaskableGraphic
        {
            public char Kind = 'p';
            public bool White = true;
            private static readonly Dictionary<char, List<Vector2[]>> Shapes = new Dictionary<char, List<Vector2[]>>();

            private static List<Vector2[]> ShapeFor(char kind)
            {
                List<Vector2[]> parts;
                if (Shapes.TryGetValue(kind, out parts)) return parts;
                parts = new List<Vector2[]>();
                parts.Add(new[] { new Vector2(.18f, .07f), new Vector2(.82f, .07f), new Vector2(.85f, .11f), new Vector2(.85f, .17f), new Vector2(.81f, .21f), new Vector2(.19f, .21f), new Vector2(.15f, .17f), new Vector2(.15f, .11f) });
                switch (kind)
                {
                    case 'p':
                        parts.Add(Quad(.3f, .2f, .7f, .2f, .6f, .46f, .4f, .46f));
                        parts.Add(SceMesh.Ellipse(.5f, .47f, .17f, .045f, 20));
                        parts.Add(SceMesh.Ellipse(.5f, .63f, .145f, .145f, 24));
                        break;
                    case 'r':
                        parts.Add(Quad(.29f, .2f, .71f, .2f, .67f, .62f, .33f, .62f));
                        parts.Add(Quad(.25f, .6f, .75f, .6f, .75f, .76f, .25f, .76f));
                        parts.Add(Quad(.25f, .74f, .37f, .74f, .37f, .89f, .25f, .89f));
                        parts.Add(Quad(.44f, .74f, .56f, .74f, .56f, .89f, .44f, .89f));
                        parts.Add(Quad(.63f, .74f, .75f, .74f, .75f, .89f, .63f, .89f));
                        break;
                    case 'b':
                        parts.Add(Quad(.33f, .2f, .67f, .2f, .58f, .42f, .42f, .42f));
                        parts.Add(SceMesh.Ellipse(.5f, .43f, .18f, .045f, 20));
                        parts.Add(SceMesh.Ellipse(.5f, .6f, .16f, .17f, 24));
                        parts.Add(new[] { new Vector2(.36f, .64f), new Vector2(.64f, .64f), new Vector2(.5f, .84f) });
                        parts.Add(SceMesh.Ellipse(.5f, .87f, .05f, .05f, 12));
                        break;
                    case 'n':
                        parts.Add(new[] { new Vector2(.28f, .2f), new Vector2(.74f, .2f), new Vector2(.74f, .5f), new Vector2(.66f, .72f), new Vector2(.52f, .82f), new Vector2(.4f, .62f) });
                        parts.Add(new[] { new Vector2(.16f, .54f), new Vector2(.22f, .46f), new Vector2(.34f, .44f), new Vector2(.5f, .58f), new Vector2(.54f, .8f), new Vector2(.42f, .84f), new Vector2(.28f, .74f) });
                        parts.Add(new[] { new Vector2(.46f, .8f), new Vector2(.58f, .78f), new Vector2(.56f, .94f) });
                        break;
                    case 'q':
                        parts.Add(Quad(.31f, .2f, .69f, .2f, .62f, .46f, .38f, .46f));
                        parts.Add(SceMesh.Ellipse(.5f, .47f, .18f, .045f, 20));
                        parts.Add(Quad(.33f, .47f, .67f, .47f, .8f, .67f, .2f, .67f));
                        foreach (float x in new[] { .2f, .35f, .5f, .65f, .8f })
                        {
                            parts.Add(new[] { new Vector2(x - .065f, .6f), new Vector2(x + .065f, .6f), new Vector2(x, .79f) });
                            parts.Add(SceMesh.Ellipse(x, .8f, .05f, .05f, 12));
                        }
                        break;
                    default:
                        parts.Add(Quad(.31f, .2f, .69f, .2f, .63f, .46f, .37f, .46f));
                        parts.Add(SceMesh.Ellipse(.5f, .47f, .18f, .045f, 20));
                        parts.Add(Quad(.3f, .47f, .7f, .47f, .77f, .64f, .23f, .64f));
                        parts.Add(SceMesh.Ellipse(.5f, .65f, .27f, .085f, 24));
                        parts.Add(Quad(.455f, .68f, .545f, .68f, .545f, .95f, .455f, .95f));
                        parts.Add(Quad(.37f, .79f, .63f, .79f, .63f, .865f, .37f, .865f));
                        break;
                }
                Shapes[kind] = parts;
                return parts;
            }

            private static Vector2[] Quad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
            {
                return new[] { new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x2, y2), new Vector2(x3, y3) };
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = rectTransform.rect;
                var parts = ShapeFor(Kind);
                // Paper look: warm ivory and dark brown pieces with a dark outline.
                Color shadow = new Color(0, 0, 0, .26f * color.a), outline = new Color(.13f, .09f, .1f, color.a);
                Color fill = White ? new Color(.965f, .94f, .885f, color.a) : new Color(.26f, .18f, .2f, color.a);
                Color detail = White ? outline : new Color(.66f, .58f, .56f, color.a);
                foreach (var part in parts) SceMesh.Fan(vh, r, SceMesh.Expand(part, .065f), shadow, new Vector2(.045f, -.04f));
                foreach (var part in parts) SceMesh.Fan(vh, r, SceMesh.Expand(part, .065f), outline, Vector2.zero);
                foreach (var part in parts) SceMesh.Fan(vh, r, part, fill, Vector2.zero);
                if (Kind == 'n')
                {
                    SceMesh.Fan(vh, r, SceMesh.Ellipse(.4f, .7f, .036f, .036f, 10), detail, Vector2.zero);
                    SceMesh.Fan(vh, r, SceMesh.Ellipse(.22f, .53f, .022f, .022f, 8), detail, Vector2.zero);
                }
                else if (Kind == 'b') SceMesh.Capsule(vh, r, new Vector2(.57f, .67f), new Vector2(.47f, .57f), .018f, detail);
                else if (!White && (Kind == 'q' || Kind == 'k')) SceMesh.Capsule(vh, r, new Vector2(.3f, .52f), new Vector2(.7f, .52f), .012f, detail);
            }
        }

        // Teardrop for the check effect (black outline, pale blue fill).
        private sealed class ChessDropGraphic : MaskableGraphic
        {
            private static readonly Vector2[] Bulb = SceMesh.Ellipse(.5f, .36f, .3f, .3f, 20);
            private static readonly Vector2[] Tip = { new Vector2(.23f, .46f), new Vector2(.77f, .46f), new Vector2(.5f, .97f) };
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = rectTransform.rect;
                Color outline = new Color(.06f, .06f, .1f, color.a), fill = new Color(.86f, .92f, .98f, color.a);
                SceMesh.Fan(vh, r, SceMesh.Expand(Bulb, .09f), outline, Vector2.zero);
                SceMesh.Fan(vh, r, SceMesh.Expand(Tip, .09f), outline, Vector2.zero);
                SceMesh.Fan(vh, r, Bulb, fill, Vector2.zero);
                SceMesh.Fan(vh, r, Tip, fill, Vector2.zero);
                SceMesh.Fan(vh, r, SceMesh.Ellipse(.42f, .4f, .07f, .1f, 10), new Color(1, 1, 1, color.a), Vector2.zero);
            }
        }

        // Small mesh helpers (unit coordinates, y up) shared by the reference
        // Chess and Escape graphics.
        private static class SceMesh
        {
            public static Vector2[] Ellipse(float cx, float cy, float rx, float ry, int sides)
            {
                var points = new Vector2[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    points[i] = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
                }
                return points;
            }

            private static Vector2[] CounterClockwise(Vector2[] points)
            {
                float area = 0;
                for (int i = 0; i < points.Length; i++) { var a = points[i]; var b = points[(i + 1) % points.Length]; area += a.x * b.y - b.x * a.y; }
                if (area >= 0) return points;
                var reversed = (Vector2[])points.Clone(); Array.Reverse(reversed); return reversed;
            }

            // Outward offset of a convex polygon (mitred, limited).
            public static Vector2[] Expand(Vector2[] polygon, float distance)
            {
                var points = CounterClockwise(polygon);
                int n = points.Length; var result = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    Vector2 p0 = points[(i + n - 1) % n], p1 = points[i], p2 = points[(i + 1) % n];
                    Vector2 e1 = (p1 - p0).normalized, e2 = (p2 - p1).normalized;
                    Vector2 n1 = new Vector2(e1.y, -e1.x), n2 = new Vector2(e2.y, -e2.x);
                    Vector2 m = (n1 + n2).normalized;
                    float d = distance / Mathf.Max(.35f, Vector2.Dot(m, n1));
                    result[i] = p1 + m * d;
                }
                return result;
            }

            public static void Fan(VertexHelper vh, Rect r, Vector2[] polygon, Color tint, Vector2 offset)
            {
                int start = vh.currentVertCount;
                Vector2 centre = Vector2.zero; foreach (var p in polygon) centre += p; centre /= polygon.Length;
                vh.AddVert(Map(r, centre + offset), tint, Vector2.zero);
                for (int i = 0; i < polygon.Length; i++) vh.AddVert(Map(r, polygon[i] + offset), tint, Vector2.zero);
                for (int i = 0; i < polygon.Length; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % polygon.Length);
            }

            public static void Capsule(VertexHelper vh, Rect r, Vector2 a, Vector2 b, float radius, Color tint)
            {
                Vector2 d = b - a; float length = d.magnitude;
                Vector2 dir = length > .0001f ? d / length : Vector2.right, normal = new Vector2(-dir.y, dir.x);
                const int arc = 8;
                var points = new Vector2[(arc + 1) * 2];
                for (int i = 0; i <= arc; i++)
                {
                    float t = i * Mathf.PI / arc;
                    points[i] = b + (normal * Mathf.Cos(t) + dir * Mathf.Sin(t)) * radius;
                    points[arc + 1 + i] = a - (normal * Mathf.Cos(t) + dir * Mathf.Sin(t)) * radius;
                }
                Fan(vh, r, points, tint, Vector2.zero);
            }

            private static Vector2 Map(Rect r, Vector2 unit) { return new Vector2(r.xMin + unit.x * r.width, r.yMin + unit.y * r.height); }
        }
    }
}
