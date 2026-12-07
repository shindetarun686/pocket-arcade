using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private FlowBoard _flow;
        private static readonly Color[] FlowColors = {
            new Color32(252, 74, 77, 255), new Color32(255, 229, 0, 255),
            new Color32(0, 184, 63, 255), new Color32(35, 112, 233, 255),
            new Color32(166, 57, 172, 255), new Color32(255, 132, 20, 255),
            new Color32(0, 194, 202, 255), new Color32(240, 92, 165, 255)
        };

        private string FlowSaveKey(int difficulty) { return "flow.v1." + difficulty; }

        private void ShowColorConnect()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceColorConnect(); return; }
            int session = ++_screenSession;
            const string id = "92_FLOW";
            int difficulty = ReferenceDifficultyFor(id);
            if (_flow == null || _flow.Difficulty != difficulty)
            {
                var saved = SaveStore.Load<FlowSave>(FlowSaveKey(difficulty));
                try { _flow = saved == null ? new FlowBoard(LevelSeed(id, Level(id)), difficulty) : FlowBoard.FromSave(saved); }
                catch (ArgumentException) { _flow = new FlowBoard(LevelSeed(id, Level(id)), difficulty); }
            }
            FlowBoard board = _flow;
            bool reported = board.IsSolved;
            int hinted = -1;
            Action fresh = () => { _flow = new FlowBoard(LevelSeed(id, Level(id)), difficulty); SaveStore.Delete(FlowSaveKey(difficulty)); ShowColorConnect(); };
            Action next = () => { SetLevel(id, Level(id) + 1); _flow = new FlowBoard(LevelSeed(id, Level(id)), difficulty); SaveStore.Delete(FlowSaveKey(difficulty)); ShowColorConnect(); };
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Color Connect", id, SortDifficultyNames[difficulty] + "  Level " + Level(id), () => Confirm("Restart level?", "Clear every path and start this board again?", fresh));
                SaveStore.Write(FlowSaveKey(difficulty), board.Save());
                Hud("Connected", ConnectedCount(board) + " / " + board.ColorCount, "Board", board.Size + " x " + board.Size);
                float side;
                var area = BoardArea(ContentTop + 40, 2, 980, new Color32(35, 43, 55, 255), out side);
                float pad = side * .035f, cell = (side - pad * 2) / board.Size;

                for (int color = 0; color < board.ColorCount; color++)
                {
                    int[] path = board.Path(color);
                    for (int i = 1; i < path.Length; i++)
                    {
                        int a = path[i - 1], b = path[i];
                        float ax = pad + (a % board.Size + .5f) * cell, ay = pad + (a / board.Size + .5f) * cell;
                        float bx = pad + (b % board.Size + .5f) * cell, by = pad + (b / board.Size + .5f) * cell;
                        var line = Panel(area, FlowColors[color]); line.GetComponent<Image>().raycastTarget = false;
                        float thick = cell * .28f;
                        Place(line, Mathf.Min(ax, bx) - (ax == bx ? thick / 2 : 0), Mathf.Min(ay, by) - (ay == by ? thick / 2 : 0),
                            ax == bx ? thick : Mathf.Abs(ax - bx) + thick, ay == by ? thick : Mathf.Abs(ay - by) + thick);
                    }
                }

                for (int cellIndex = 0; cellIndex < board.Size * board.Size; cellIndex++)
                {
                    int captured = cellIndex;
                    var tile = Button(area, "", new Color32(28, 34, 46, 255), () =>
                    {
                        bool changed = board.IsEndpoint(captured) ? board.Begin(captured) : board.Extend(captured);
                        if (!changed) { Play(Sfx.Bad); UiMotion.Shake(area); return; }
                        hinted = -1; Play(Sfx.Tap); render();
                    });
                    tile.name = "Flow.Cell." + cellIndex;
                    Place(tile.GetComponent<RectTransform>(), pad + cellIndex % board.Size * cell, pad + cellIndex / board.Size * cell, cell - 3, cell - 3);
                    tile.GetComponent<Image>().sprite = GameRounded(); tile.GetComponent<Image>().type = Image.Type.Sliced;
                    int color = board.PathColor(cellIndex); if (color < 0) color = board.EndpointColor(cellIndex);
                    if (color >= 0)
                    {
                        var dot = Panel(tile.transform, FlowColors[color]); dot.name = "Flow.Dot." + cellIndex; dot.GetComponent<Image>().sprite = DuelDisc(); dot.GetComponent<Image>().raycastTarget = false;
                        float diameter = board.IsEndpoint(cellIndex) ? cell * .62f : cell * .34f;
                        Place(dot, (cell - 3 - diameter) / 2, (cell - 3 - diameter) / 2, diameter, diameter);
                        if (cellIndex == hinted) UiMotion.Pulse(dot);
                    }
                }

                // A transparent board-level hit surface supplies the original
                // continuous drag gesture. Tap-to-step remains supported by the
                // same gesture adapter for mouse accessibility.
                var gesture = Panel(area, new Color(0, 0, 0, 0)); gesture.name = "Flow.Gesture";
                Stretch(gesture.GetComponent<RectTransform>());
                gesture.GetComponent<Image>().raycastTarget = true;
                gesture.gameObject.AddComponent<FlowDragInput>().Configure(area.GetComponent<RectTransform>(), board, pad, cell, () =>
                {
                    hinted = -1; Play(Sfx.Tap); render();
                });

                ActionRow(BottomRow(0),
                    new Act("Flow.Undo", "UNDO", "undo", 1, () => { if (board.Undo()) { hinted = -1; Play(Sfx.Tap); render(); } }, board.CanUndo && !board.IsSolved),
                    new Act("Flow.Hint", "HINT", "bulb", 1, () =>
                    {
                        int nextCell = board.Hint();
                        if (nextCell < 0) { Toast(board.ActiveColor < 0 ? "Choose a coloured endpoint" : "This path has left its solution. Undo or restart it"); Play(Sfx.Bad); return; }
                        hinted = nextCell; Play(Sfx.Pop); render();
                    }, !board.IsSolved),
                    new Act("Flow.Restart", "RESET", "restart", 0, () => Confirm("Restart level?", "Clear all paths?", fresh), !board.IsSolved));

                if (board.IsSolved && !reported)
                {
                    reported = true; RecordBest(id + ".level", Level(id), false);
                    StartCoroutine(ResultAfter(session, .55f, () => ShowResult(true, "Brilliant!", "Every colour is connected.", new[] { new Stat("Level", Level(id).ToString(), false) }, "NEXT LEVEL", next)));
                }
            };
            render();
        }

        private static int ConnectedCount(FlowBoard board)
        {
            int count = 0; for (int color = 0; color < board.ColorCount; color++) if (board.IsConnected(color)) count++; return count;
        }
    }
}
