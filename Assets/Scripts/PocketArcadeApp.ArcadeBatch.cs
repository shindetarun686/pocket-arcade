using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private SnakeArcadeBoard _snakeArcade;
        private BallRunBoard _ballRun;
        private TowerArcadeBoard _towerArcade;

        private void ShowSnakeArcade()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceSnake(); return; }
            int session = ++_screenSession; const string id = "79_SNAKE2"; int difficulty = ReferenceDifficultyFor(id);
            if (_snakeArcade == null || _snakeArcade.Difficulty != difficulty) { try { _snakeArcade = SnakeArcadeBoard.FromSave(SaveStore.Load<SnakeArcadeSave>("snake2.v1." + difficulty)); } catch { _snakeArcade = new SnakeArcadeBoard(difficulty); } }
            var board = _snakeArcade; Action fresh = () => { _snakeArcade = new SnakeArcadeBoard(difficulty); SaveStore.Delete("snake2.v1." + difficulty); ShowSnakeArcade(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Snake", id, SortDifficultyNames[difficulty] + "  Eat food and avoid every wall", () => Confirm("Restart game?", "Reset this snake run?", fresh));
                SaveStore.Write("snake2.v1." + difficulty, board.Save()); Hud("Score", board.Score.ToString(), "Length", board.Body.Count.ToString());
                float side; var area = BoardArea(ContentTop + 25, 3, 920, new Color32(24, 50, 45, 255), out side); float gap = 3, cell = Mathf.Min((side - gap * (board.Width + 1)) / board.Width, (side - gap * (board.Height + 1)) / board.Height);
                for (int i = 0; i < board.Width * board.Height; i++)
                {
                    bool head = board.Body.Count > 0 && board.Body[0] == i, body = board.Body.Contains(i), food = board.Food == i;
                    Color color = head ? new Color32(255, 214, 89, 255) : body ? new Color32(75, 214, 142, 255) : food ? new Color32(255, 103, 121, 255) : new Color(1, 1, 1, .055f);
                    var p = Panel(area, color); Place(p, gap + i % board.Width * (cell + gap), gap + i / board.Width * (cell + gap), cell, cell); RoundSurface(p, color);
                }
                Action move = () => { Play(board.Alive ? Sfx.Tap : Sfx.Bad); render(); };
                ActionRow(BottomRow(1), new Act("Snake.Left", "LEFT", "chevron0", 1, () => { if (board.Move(3)) move(); }, board.Alive), new Act("Snake.Up", "UP", "chevron0", 2, () => { if (board.Move(0)) move(); }, board.Alive), new Act("Snake.Right", "RIGHT", "chevron1", 1, () => { if (board.Move(1)) move(); }, board.Alive));
                ActionRow(BottomRow(0), new Act("Snake.Down", "DOWN", "chevron1", 2, () => { if (board.Move(2)) move(); }, board.Alive), new Act("Snake.New", board.Alive ? "RESTART" : "PLAY AGAIN", "restart", 0, () => Confirm("New run?", "Reset the board?", fresh)));
                if (!board.Alive) Toast("Run over - restart to try again");
                Debug.Log("ArcadeBatch snake score=" + board.Score + " length=" + board.Body.Count + " alive=" + board.Alive);
            }; render();
        }

        private void ShowBallRun()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceBallRun(); return; }
            int session = ++_screenSession; const string id = "132_SLOPE"; int difficulty = ReferenceDifficultyFor(id);
            if (_ballRun == null || _ballRun.Difficulty != difficulty) { try { _ballRun = BallRunBoard.FromSave(SaveStore.Load<BallRunSave>("ballrun.v1." + difficulty)); } catch { _ballRun = new BallRunBoard(LevelSeed(id, 1), difficulty); } }
            var board = _ballRun; Action fresh = () => { _ballRun = new BallRunBoard(LevelSeed(id, board.Distance + 1), difficulty); SaveStore.Delete("ballrun.v1." + difficulty); ShowBallRun(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Ball Run", id, SortDifficultyNames[difficulty] + "  Steer across the endless platforms", () => Confirm("Restart run?", "Return to the beginning?", fresh));
                SaveStore.Write("ballrun.v1." + difficulty, board.Save()); Hud("Score", board.Score.ToString(), "Distance", board.Distance.ToString());
                float side; var area = BoardArea(ContentTop + 35, 3, 900, new Color32(20, 39, 67, 255), out side); int rows = 12; float gap = 7, cell = (side - gap * (BallRunBoard.Lanes + 1)) / BallRunBoard.Lanes, rowH = Mathf.Min(cell * .72f, (side - gap * (rows + 1)) / rows);
                for (int r = 0; r < rows; r++) for (int c = 0; c < BallRunBoard.Lanes; c++)
                {
                    int ahead = rows - 1 - r; bool player = ahead == 0 && c == board.Lane, obstacle = board.ObstacleLane(ahead) == c;
                    Color color = player ? new Color32(87, 218, 255, 255) : obstacle ? new Color32(255, 94, 113, 255) : ((c + r) % 2 == 0 ? new Color32(62, 78, 112, 255) : new Color32(51, 67, 101, 255));
                    var p = Panel(area, color); Place(p, gap + c * (cell + gap), gap + r * (rowH + gap), cell, rowH); RoundSurface(p, color);
                }
                Action stepLeft = () => { if (board.Step(-1)) { Play(board.Alive ? Sfx.Tap : Sfx.Bad); render(); } };
                Action step = () => { if (board.Step(0)) { Play(board.Alive ? Sfx.Tap : Sfx.Bad); render(); } };
                Action stepRight = () => { if (board.Step(1)) { Play(board.Alive ? Sfx.Tap : Sfx.Bad); render(); } };
                ActionRow(BottomRow(0), new Act("BallRun.Left", "LEFT", "chevron0", 1, stepLeft, board.Alive), new Act("BallRun.Go", "RUN", "play", 2, step, board.Alive), new Act("BallRun.Right", "RIGHT", "chevron1", 1, stepRight, board.Alive), new Act("BallRun.New", board.Alive ? "RESTART" : "AGAIN", "restart", 0, () => Confirm("New run?", "Reset the course?", fresh)));
                if (!board.Alive) Toast("Obstacle hit - start another run");
                Debug.Log("ArcadeBatch ballrun score=" + board.Score + " distance=" + board.Distance + " lane=" + board.Lane + " alive=" + board.Alive);
            }; render();
        }

        private void ShowTowerArcade()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceTower(); return; }
            int session = ++_screenSession; const string id = "139_TOWER"; int difficulty = ReferenceDifficultyFor(id);
            if (_towerArcade == null || _towerArcade.Difficulty != difficulty) { try { _towerArcade = TowerArcadeBoard.FromSave(SaveStore.Load<TowerArcadeSave>("tower.v1." + difficulty)); } catch { _towerArcade = new TowerArcadeBoard(difficulty); } }
            var board = _towerArcade; Action fresh = () => { _towerArcade = new TowerArcadeBoard(difficulty); SaveStore.Delete("tower.v1." + difficulty); ShowTowerArcade(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Tower", id, SortDifficultyNames[difficulty] + "  Align and drop each moving block", () => Confirm("Restart tower?", "Remove every placed block?", fresh));
                SaveStore.Write("tower.v1." + difficulty, board.Save()); Hud("Score", board.Score.ToString(), "Blocks", (board.Centers.Count - 1).ToString());
                float side; var area = BoardArea(ContentTop + 30, 3, 930, new Color32(39, 30, 60, 255), out side); int visible = Math.Min(10, board.Centers.Count), start = board.Centers.Count - visible; float blockH = side / 12f;
                for (int n = 0; n < visible; n++)
                {
                    int idx = start + n; float width = side * board.Widths[idx] / 1000f, x = side * (board.Centers[idx] - board.Widths[idx] / 2) / 1000f, y = side - (n + 2) * blockH;
                    Color color = BatchTwoColors[idx % BatchTwoColors.Length]; var p = Panel(area, color); Place(p, x, y, width, blockH - 5); RoundSurface(p, color);
                }
                if (board.Alive)
                {
                    float width = side * board.CurrentWidth / 1000f, x = side * (board.PreviewCenter - board.CurrentWidth / 2) / 1000f;
                    var preview = Panel(area, new Color32(255, 209, 102, 230)); Place(preview, x, side - blockH, width, blockH - 5); RoundSurface(preview, preview.GetComponent<Image>().color);
                }
                ActionRow(BottomRow(0), new Act("Tower.Left", "MOVE LEFT", "chevron0", 1, () => { if (board.Nudge(-1)) render(); }, board.Alive), new Act("Tower.Drop", "DROP", "check", 2, () => { if (board.Drop()) { Play(board.Alive ? Sfx.Place : Sfx.Bad); render(); } }, board.Alive), new Act("Tower.Right", "MOVE RIGHT", "chevron1", 1, () => { if (board.Nudge(1)) render(); }, board.Alive), new Act("Tower.New", board.Alive ? "RESTART" : "AGAIN", "restart", 0, () => Confirm("New tower?", "Clear this tower?", fresh)));
                if (!board.Alive) Toast("The block missed - build again");
                Debug.Log("ArcadeBatch tower score=" + board.Score + " blocks=" + (board.Centers.Count - 1) + " alive=" + board.Alive);
            }; render();
        }
    }
}
