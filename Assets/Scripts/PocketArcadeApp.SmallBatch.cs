using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private PingPongBoard _pingPong;
        private MancalaBoard _mancala;
        private DartsBoard _darts;

        private void ShowPingPong()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferencePingPong(); return; }
            int session = ++_screenSession; const string id = "1_PINGPONG"; int difficulty = ReferenceDifficultyFor(id); string key = "pingpong.v1." + difficulty;
            if (_pingPong == null || _pingPong.Difficulty != difficulty) { try { _pingPong = PingPongBoard.FromSave(SaveStore.Load<PingPongSave>(key)); } catch { _pingPong = new PingPongBoard(difficulty); } }
            var board = _pingPong; Action fresh = () => { _pingPong = null; SaveStore.Delete(key); ShowPingPong(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Ping Pong", id, SortDifficultyNames[difficulty] + "  First to 7 points", () => Confirm("Restart match?", "Reset both scores?", fresh));
                SaveStore.Write(key, board.Save()); Hud("YOU", board.PlayerScore.ToString(), "CPU", board.CpuScore.ToString(), "RALLY", board.Rallies.ToString());
                float side; var area = BoardArea(ContentTop + 22, 1, 900, new Color32(35, 111, 139, 255), out side, 1.08f); float h = side * 1.08f;
                for (int i = 1; i < 5; i++) { var line = Panel(area, new Color(1, 1, 1, i == 2 ? .55f : .18f)); Place(line, 18, h * i / 5f, side - 36, i == 2 ? 5 : 2); line.GetComponent<Image>().raycastTarget = false; }
                float paddleW = side * board.PaddleWidth / 1000f, paddleH = 30;
                var cpu = Panel(area, new Color32(255, 103, 121, 255)); cpu.name = "PingPong.CpuPaddle"; Place(cpu, side * board.CpuX / 1000f - paddleW / 2, h * .12f, paddleW, paddleH); RoundSurface(cpu, cpu.GetComponent<Image>().color);
                var user = Panel(area, new Color32(255, 220, 92, 255)); user.name = "PingPong.PlayerPaddle"; Place(user, side * board.PlayerX / 1000f - paddleW / 2, h * .85f, paddleW, paddleH); RoundSurface(user, user.GetComponent<Image>().color);
                float ballSize = Mathf.Max(28, side * .045f); var ball = Panel(area, Color.white); ball.name = "PingPong.Ball"; ball.GetComponent<Image>().sprite = Art.Sphere; Place(ball, side * board.BallX / 1000f - ballSize / 2, h * board.BallY / 1000f - ballSize / 2, ballSize, ballSize);
                Action moveLeft = () => { if (board.MovePlayer(-1)) { Play(Sfx.Tap); render(); } };
                Action moveRight = () => { if (board.MovePlayer(1)) { Play(Sfx.Tap); render(); } };
                Action step = () => { if (board.Step()) { Play(board.Serving ? Sfx.Good : Sfx.Place); render(); } };
                ActionRow(BottomRow(0), new Act("PingPong.Left", "LEFT", "chevron0", 1, moveLeft, !board.Complete), new Act("PingPong.Play", board.Serving ? "SERVE" : "HIT / STEP", "play", 2, step, !board.Complete), new Act("PingPong.Right", "RIGHT", "chevron1", 1, moveRight, !board.Complete), new Act("PingPong.New", board.Complete ? "PLAY AGAIN" : "RESTART", "restart", 0, () => Confirm("New match?", "Reset both scores?", fresh)));
                if (board.Complete) Toast(board.PlayerScore > board.CpuScore ? "You won the match!" : "CPU won the match", board.PlayerScore > board.CpuScore ? Ui.Success : Ui.Danger);
                Debug.Log("SmallBatch pingpong score=" + board.PlayerScore + "-" + board.CpuScore + " serving=" + board.Serving + " complete=" + board.Complete);
            }; render();
        }

        private void ShowMancala()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceMancala(); return; }
            int session = ++_screenSession; const string id = "67_MANCALA"; int difficulty = ReferenceDifficultyFor(id); string key = "mancala.v1." + difficulty;
            if (_mancala == null || _mancala.Difficulty != difficulty) { try { _mancala = MancalaBoard.FromSave(SaveStore.Load<MancalaSave>(key)); } catch { _mancala = new MancalaBoard(difficulty); } }
            var board = _mancala; Action fresh = () => { _mancala = null; SaveStore.Delete(key); ShowMancala(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Mancala", id, SortDifficultyNames[difficulty] + "  Collect more stones than your rival", () => Confirm("Restart game?", "Return all stones to their starting pits?", fresh));
                SaveStore.Write(key, board.Save()); Hud("YOUR STORE", board.Holes[6].ToString(), "CPU STORE", board.Holes[13].ToString(), "MOVES", board.Moves.ToString());
                float side; var area = BoardArea(ContentTop + 34, 1, 980, new Color32(116, 70, 39, 255), out side, .64f); float h = side * .64f, gap = 12, storeW = 92, pitW = (side - storeW * 2 - gap * 9) / 6, pitH = (h - gap * 3) / 2;
                CardControl(area, "Mancala.CpuStore", board.Holes[13].ToString(), gap, gap, storeW, h - gap * 2, new Color32(174, 89, 76, 255), () => { }, false);
                CardControl(area, "Mancala.PlayerStore", board.Holes[6].ToString(), side - storeW - gap, gap, storeW, h - gap * 2, new Color32(235, 190, 80, 255), () => { }, false);
                for (int c = 0; c < 6; c++)
                {
                    int cpuPit = 12 - c; CardControl(area, "Mancala.CpuPit." + cpuPit, board.Holes[cpuPit].ToString(), storeW + gap * 2 + c * (pitW + gap), gap, pitW, pitH, new Color32(153, 69, 68, 255), () => { }, false);
                    int userPit = c; CardControl(area, "Mancala.PlayerPit." + userPit, board.Holes[userPit].ToString(), storeW + gap * 2 + c * (pitW + gap), gap * 2 + pitH, pitW, pitH, new Color32(255, 210, 103, 255), () => { if (board.PlayUser(userPit)) { Play(Sfx.Place); render(); } else Play(Sfx.Bad); }, board.Legal(userPit));
                }
                ActionRow(BottomRow(0), new Act("Mancala.New", board.Complete ? "PLAY AGAIN" : "RESTART", "restart", 0, () => Confirm("New game?", "Reset the Mancala board?", fresh)), new Act("Mancala.Rules", "RULES", "help", 2, () => ShowHelp("Mancala", HelpFor(id))));
                if (board.Complete) Toast(board.Winner == 2 ? "Draw game" : board.Winner == 0 ? "You collected the most stones!" : "CPU collected the most stones", board.Winner == 0 ? Ui.Success : board.Winner == 2 ? Ui.Gold : Ui.Danger);
                Debug.Log("SmallBatch mancala stores=" + board.Holes[6] + "-" + board.Holes[13] + " player=" + board.CurrentPlayer + " complete=" + board.Complete);
            }; render();
        }

        private void ShowDarts()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceDarts(); return; }
            int session = ++_screenSession; const string id = "105_DARTS"; int difficulty = ReferenceDifficultyFor(id); string key = "darts.v1." + difficulty;
            if (_darts == null || _darts.Difficulty != difficulty) { try { _darts = DartsBoard.FromSave(SaveStore.Load<DartsSave>(key)); } catch { _darts = new DartsBoard(difficulty); } }
            var board = _darts; Action fresh = () => { _darts = null; SaveStore.Delete(key); ShowDarts(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Darts", id, SortDifficultyNames[difficulty] + "  Reach exactly zero from 301", () => Confirm("Restart match?", "Reset both players to 301?", fresh));
                SaveStore.Write(key, board.Save()); Hud("YOU", board.PlayerRemaining.ToString(), "CPU", board.CpuRemaining.ToString(), "DART", (board.Darts + 1) + "/3");
                float side; var area = BoardArea(ContentTop + 20, 2, 770, new Color32(31, 43, 51, 255), out side); float center = side / 2;
                Color[] colors = { new Color32(239, 223, 190, 255), new Color32(34, 143, 115, 255), new Color32(208, 61, 71, 255), new Color32(239, 223, 190, 255), new Color32(34, 143, 115, 255), new Color32(208, 61, 71, 255) };
                float[] sizes = { .94f, .80f, .62f, .49f, .18f, .09f };
                for (int i = 0; i < sizes.Length; i++) { float s = side * sizes[i]; var ring = Panel(area, colors[i]); ring.name = "Darts.Ring." + i; ring.GetComponent<Image>().sprite = Art.Sphere; ring.GetComponent<Image>().raycastTarget = false; Place(ring, center - s / 2, center - s / 2, s, s); }
                var vertical = Panel(area, new Color(0, 0, 0, .22f)); vertical.GetComponent<Image>().raycastTarget = false; Place(vertical, center - 2, 34, 4, side - 68);
                var horizontal = Panel(area, new Color(0, 0, 0, .22f)); horizontal.GetComponent<Image>().raycastTarget = false; Place(horizontal, 34, center - 2, side - 68, 4);
                float marker = 34, mx = center + board.AimX * side * .0043f - marker / 2, my = center + board.AimY * side * .0043f - marker / 2; var aim = Panel(area, Color.white); aim.name = "Darts.Aim"; aim.GetComponent<Image>().sprite = Art.Sphere; Place(aim, mx, my, marker, marker);
                var score = Text(area, "AIM " + DartsBoard.ScoreAt(board.AimX, board.AimY) + (board.LastScore > 0 ? "   LAST " + board.LastScore : ""), 27, FontStyle.Bold, Color.white); score.alignment = TextAnchor.MiddleCenter; Place(score.rectTransform, 80, side - 58, side - 160, 48);
                int aimStep = 11; Action aimLeft = () => { board.Aim(-aimStep, 0); render(); }; Action aimRight = () => { board.Aim(aimStep, 0); render(); }; Action aimUp = () => { board.Aim(0, -aimStep); render(); }; Action aimDown = () => { board.Aim(0, aimStep); render(); };
                ActionRow(BottomRow(1), new Act("Darts.Left", "LEFT", "chevron0", 1, aimLeft, !board.Complete), new Act("Darts.Up", "UP", "chevron0", 1, aimUp, !board.Complete), new Act("Darts.Down", "DOWN", "chevron1", 1, aimDown, !board.Complete), new Act("Darts.Right", "RIGHT", "chevron1", 1, aimRight, !board.Complete));
                ActionRow(BottomRow(0), new Act("Darts.Throw", "THROW", "play", 2, () => { if (board.Throw()) { Play(board.LastScore > 0 ? Sfx.Place : Sfx.Bad); render(); } }, !board.Complete), new Act("Darts.Center", "CENTER AIM", "restart", 1, () => { board.Aim(-board.AimX, -board.AimY); render(); }, !board.Complete), new Act("Darts.New", board.Complete ? "PLAY AGAIN" : "RESTART", "restart", 0, () => Confirm("New match?", "Reset both scores?", fresh)));
                if (board.Complete) Toast(board.Winner == 0 ? "You checked out!" : "CPU checked out", board.Winner == 0 ? Ui.Success : Ui.Danger);
                Debug.Log("SmallBatch darts remaining=" + board.PlayerRemaining + "-" + board.CpuRemaining + " aim=" + board.AimX + "," + board.AimY + " last=" + board.LastScore + " complete=" + board.Complete);
            }; render();
        }
    }
}
