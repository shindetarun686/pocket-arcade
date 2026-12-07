using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Water Sort, Nuts and Bolts and Dots and Boxes.
    public sealed partial class PocketArcadeApp
    {
        private WaterSortBoard _waterSortBoard;
        private NutsAndBoltsBoard _nutsSortBoard;
        private DotsAndBoxesBoard _dotsBoxesBoard;
        private static readonly Color[] SortColors = {
            new Color32(240, 72, 84, 255), new Color32(64, 132, 246, 255), new Color32(60, 200, 110, 255), new Color32(255, 196, 48, 255),
            new Color32(170, 96, 236, 255), new Color32(255, 132, 40, 255), new Color32(40, 206, 210, 255)
        };

        // A symbol per colour so colour-blind players can sort too.
        private static readonly string[] SortSymbols = { "star", "ring", "plus", "check", "disc", "cross", "bulb" };

        private static void SortSymbol(RectTransform parent, int color, float w, float h)
        {
            float size = Mathf.Min(w, h) * .5f;
            var mark = Glyph(parent, SortSymbols[color % SortSymbols.Length], new Color(1, 1, 1, .78f), (w - size) / 2, (h - size) / 2, size, size);
            mark.Weight = Mathf.Max(3, size * .12f);
        }

        private void ShowWaterSort() { ShowColorSort(false); }
        private void ShowNutsAndBolts() { ShowColorSort(true); }

        private static int SortSeed(bool nuts, int level) { return level * 7919 + (nuts ? 104729 : 15485863); }

        // Nuts levels changed size and move rules on 2026-11-24 (save version
        // 2). Their progress uses new keys; old v1 saves are left in place.
        private const string NutsSaveKey = "sort.nuts.v2";
        private const int NutsHintsPerLevel = 2;
        private static string SortTrack(string id, int difficulty)
        {
            return id == "118_RINGSORT" ? id + ".v2." + difficulty : id + "." + difficulty;
        }


        private void ShowColorSort(bool nuts)
        {
            int session = ++_screenSession;
            string prefix = nuts ? "nuts-sort" : "water-sort";
            string saveKey = nuts ? NutsSaveKey : "sort.water.v1";
            string id = nuts ? "118_RINGSORT" : "99_WATERSORT";
            ColorSortBoard board = nuts ? (ColorSortBoard)_nutsSortBoard : _waterSortBoard;
            // Each difficulty has its own level track; harder tracks start with more colours.
            int difficulty = Mathf.Clamp(SaveStore.GetInt("sortdiff." + id, 0), 0, 4), offset = SortDifficultyOffsets[difficulty];
            string track = SortTrack(id, difficulty);
            Func<int, ColorSortBoard> create = level => nuts ? (ColorSortBoard)new NutsAndBoltsBoard(SortSeed(true, level * 4 + difficulty), level + offset) : new WaterSortBoard(SortSeed(false, level * 4 + difficulty), level + offset);
            if (board == null)
            {
                var saved = SaveStore.Load<SortBoardSave>(saveKey);
                try
                {
                    if (saved == null || (saved.level > 0 && saved.level != Level(track) + offset)) board = create(Level(track));
                    else
                    {
                        board = saved.level > 0 ? (nuts ? (ColorSortBoard)new NutsAndBoltsBoard(saved.seed, saved.level) : new WaterSortBoard(saved.seed, saved.level))
                            : nuts ? (ColorSortBoard)new NutsAndBoltsBoard(saved.seed) : new WaterSortBoard(saved.seed);
                        board.Restore(saved);
                    }
                }
                catch (ArgumentException) { board = create(Level(track)); }
                if (nuts) _nutsSortBoard = (NutsAndBoltsBoard)board; else _waterSortBoard = (WaterSortBoard)board;
            }
            int selected = -1, hintFrom = -1, hintTo = -1, poured = -1, rejected = -1, pourFrom = -1, pourAmount = 0;
            Vector2 pourReturn = Vector2.zero;

            // Water: the source tube flies over the target, tilts its mouth
            // down and pours; the new layers then flow in and the tube returns.
            IEnumerator Pour(int from, int to, int countFrom, int amount, Color liquid)
            {
                var source = _root.Find(prefix + "-container-" + from) as RectTransform;
                var target = _root.Find(prefix + "-container-" + to) as RectTransform;
                if (source == null || target == null) yield break;
                float w = source.rect.width, h = source.rect.height;
                // Rotate about the tube's mouth (top centre).
                Vector3 home = source.TransformPoint(new Vector3(w / 2, 0, 0));
                source.pivot = new Vector2(.5f, 1); source.position = home;
                source.SetAsLastSibling();
                bool leftward = target.position.x < source.position.x;
                Vector3 mouthTarget = target.TransformPoint(new Vector3(leftward ? w * 1.15f : -w * .15f, h * .3f, 0));
                yield return Fly(source, mouthTarget, leftward ? 72 : -72, .26f, 30);
                // Liquid stream from the mouth into the target, while the source drains.
                Vector3 mouth = source.position, intoTarget = target.TransformPoint(new Vector3(target.rect.width / 2, -target.rect.height * .15f, 0));
                var stream = new GameObject("PourStream", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                stream.SetParent(_root, false); stream.SetAsLastSibling();
                var streamImage = stream.GetComponent<Image>(); streamImage.color = liquid; streamImage.raycastTarget = false;
                streamImage.sprite = Art.Bevel; streamImage.type = Image.Type.Sliced;
                float scale = _root.lossyScale.x; Vector3 delta = intoTarget - mouth;
                stream.pivot = new Vector2(.5f, 1); stream.position = mouth;
                stream.sizeDelta = new Vector2(w * .2f, delta.magnitude / scale);
                stream.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg + 90);
                UiMotion.GrowY(stream, .12f);
                var draining = new System.Collections.Generic.List<RectTransform>();
                for (int k = 0; k < amount; k++) { var layer = source.Find("Tube.FluidMask/" + prefix + "-color-" + from + "-" + (countFrom - 1 - k)) as RectTransform; if (layer != null) { var bottom = layer.TransformPoint(new Vector3(layer.rect.xMin, layer.rect.yMin, 0)); layer.pivot = Vector2.zero; layer.position = bottom; draining.Add(layer); } }
                float time = 0, pour = .34f;
                while (time < pour)
                {
                    time += Time.unscaledDeltaTime; float t = Mathf.Clamp01(time / pour);
                    foreach (var layer in draining) if (layer != null) layer.localScale = new Vector3(1, 1 - t, 1);
                    streamImage.color = new Color(liquid.r, liquid.g, liquid.b, t > .85f ? (1 - t) / .15f : 1);
                    yield return null;
                }
                Destroy(stream.gameObject);
                pourReturn = (Vector2)((source.position - home) / _root.lossyScale.x);
            }

            // Nuts: the lifted top nut arcs over to the target bolt.
            IEnumerator NutFlight(int from, int to, int countFrom, int countTo)
            {
                var nut = _root.Find(prefix + "-container-" + from + "/" + prefix + "-color-" + from + "-" + (countFrom - 1)) as RectTransform;
                var target = _root.Find(prefix + "-container-" + to) as RectTransform;
                if (nut == null || target == null) yield break;
                float h = target.rect.height, unit = (h * .86f) / board.Height;
                Vector3 landing = target.TransformPoint(new Vector3(0, -(h - 20 - (countTo + 1) * unit), 0));
                Vector3 above = target.TransformPoint(new Vector3(0, unit * 1.2f, 0));
                Detach(nut);
                NutSpinner.Spin(nut, .32f, 1300);
                yield return Fly(nut, above, 0, .2f, 70);
                yield return Fly(nut, landing, 0, .1f, 0, false);
            }

            bool reported = board.IsSolved;
            Action<ColorSortBoard> replace = next =>
            {
                if (nuts) _nutsSortBoard = (NutsAndBoltsBoard)next; else _waterSortBoard = (WaterSortBoard)next;
                SaveStore.SetInt(prefix + ".hints", nuts ? NutsHintsPerLevel : 3);
                ShowColorSort(nuts);
            };
            Action restartLevel = () => replace(board.Level > 0 ? create(board.Level - offset) : nuts ? (ColorSortBoard)new NutsAndBoltsBoard(board.Seed) : new WaterSortBoard(board.Seed));
            Action nextLevel = () =>
            {
                int level = board.Level > 0 ? board.Level - offset + 1 : Level(track);
                SetLevel(track, level); SetLevel(id, Math.Max(Level(id), level)); replace(create(level));
            };

            Action<string> render = null;
            if (nuts && Art.HasReferenceArtwork)
            {
                ShowReferenceNuts(board, session, difficulty, offset, track, saveKey, replace, restartLevel, nextLevel);
                return;
            }
            if (!nuts && (VideoReviewEnabled || Art.HasReferenceArtwork))
            {
                ShowVideoWaterSort(board, session, difficulty, offset, track, prefix, saveKey, replace, restartLevel, nextLevel);
                return;
            }
            render = message =>
            {
                if (session != _screenSession) return;
                int level = board.Level > 0 ? board.Level - offset : Level(track);
                GameplayScreen(nuts ? "Nuts and Bolts" : "Water Sort", id, (board.Level > 0 ? "LEVEL " + level + "  ·  " + SortDifficultyNames[difficulty] : "CLASSIC BOARD"),
                    () => Confirm("Restart level?", "Return this level to its starting position?", restartLevel));
                SortNameBackButton(prefix);
                SaveStore.Write(saveKey, board.ExportSave());
                int hints = SaveStore.GetInt(prefix + ".hints", 3);
                var hud = Hud("Moves", board.Moves.ToString(), "Sorted", CountComplete(board) + " / " + board.Colors);

                int tubes = board.Tubes, perRow = Mathf.CeilToInt(tubes / 2f);
                float top = ContentTop + 60, bottom = BottomRow(0) - 40;
                float slotW = Mathf.Min(240, (ScreenW - 80) / perRow), tubeW = slotW * .7f;
                float rowH = Mathf.Min((bottom - top) / 2f, tubeW * 3.1f + 70), tubeH = rowH - 70;
                for (int tube = 0; tube < tubes; tube++)
                {
                    int captured = tube, row = tube < perRow ? 0 : 1, column = row == 0 ? tube : tube - perRow;
                    int inRow = row == 0 ? perRow : tubes - perRow;
                    float left = (ScreenW - inRow * slotW) / 2 + column * slotW + (slotW - tubeW) / 2;
                    float y = top + row * rowH + (selected == tube && !nuts ? -38 : 0);
                    bool locked = board.IsLocked(tube);
                    var container = Button(_root, "", Color.clear, () =>
                    {
                        if (board.IsSolved) return;
                        if (locked)
                        {
                            Confirm("Use the spare " + (nuts ? "bolt" : "tube") + "?", "Unlock one extra empty " + (nuts ? "bolt" : "tube") + " for this level.", () =>
                            { board.UnlockExtraTube(); Play(Sfx.Good); render("Spare " + (nuts ? "bolt" : "tube") + " unlocked"); });
                            return;
                        }
                        hintFrom = hintTo = -1;
                        if (selected < 0)
                        {
                            if (board.Count(captured) == 0 || board.IsComplete(captured)) { rejected = captured; Play(Sfx.Bad); render(null); return; }
                            selected = captured; Play(Sfx.Tap); render(null);
                        }
                        else if (selected == captured) { selected = -1; render(null); }
                        else
                        {
                            int from = selected, to = captured, countFrom = board.Count(from), countTo = board.Count(to);
                            if (!board.Move(from, to)) { rejected = captured; selected = -1; Play(Sfx.Bad); render(null); return; }
                            pourAmount = countFrom - board.Count(from); pourFrom = nuts ? -1 : from; selected = -1; poured = to;
                            var sound = board.IsComplete(to) ? Sfx.Good : nuts ? Sfx.Place : Sfx.Pop;
                            if (!nuts) Play(Sfx.Pop);
                            Color liquid = SortColors[board.ColorAt(to, board.Count(to) - 1) % SortColors.Length];
                            Sequence(nuts ? NutFlight(from, to, countFrom, countTo) : Pour(from, to, countFrom, pourAmount, liquid), () =>
                            {
                                Play(sound); render(null);
                                // A finished stack bursts with sparkles.
                                if (board.IsComplete(to)) { var done = _root.Find(prefix + "-container-" + to) as RectTransform; if (done != null) { var c = done.TransformPoint(done.rect.center); Vector2 local; RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, RectTransformUtility.WorldToScreenPoint(null, c), null, out local); Art.Sparkle(_root, new Vector2(local.x - _root.rect.xMin, _root.rect.yMax - local.y), liquid, 22, 220); } }
                            });
                            return;
                        }
                    });
                    container.gameObject.name = prefix + "-container-" + tube;
                    container.interactable = !board.IsSolved;
                    var rect = container.GetComponent<RectTransform>();
                    Place(rect, left, y, tubeW, tubeH);
                    BoardTile(container, Color.clear, Color.clear);
                    int arriving = poured == tube ? board.Count(tube) - pourAmount : -1;
                    if (nuts) DrawBolt(container, board, tube, tubeW, tubeH, locked, prefix, selected == tube, arriving);
                    else DrawTube(container, board, tube, tubeW, tubeH, locked, prefix, arriving);
                    if (tube == pourFrom && pourReturn != Vector2.zero) UiMotion.Slide(container, pourReturn, .22f);
                    if (selected == tube || hintFrom == tube || hintTo == tube)
                        Glyph(rect, "border", hintTo == tube ? Ui.Accent : Ui.Primary, -10, -10, tubeW + 20, tubeH + 20).Weight = 5;
                    if (board.IsComplete(tube))
                    {
                        var check = Panel(rect, Ui.Success); check.GetComponent<Image>().sprite = DuelDisc(); check.GetComponent<Image>().raycastTarget = false;
                        Place(check, tubeW / 2 - 26, -62, 52, 52);
                        Glyph(check, "check", Color.white, 10, 10, 32, 32).Weight = 5;
                        if (poured == tube) UiMotion.Pop(check, .1f, .3f);
                    }
                    if (poured == tube) UiMotion.Pulse(container);
                    if (hintFrom == tube || hintTo == tube) UiMotion.Wobble(container, hintTo == tube ? .25f : 0);
                    if (selected == tube && !nuts) UiMotion.Wobble(container);
                    if (rejected == tube) UiMotion.Shake(container);
                }
                poured = rejected = pourFrom = -1; pourReturn = Vector2.zero;
                ActionRow(BottomRow(0),
                    new Act(prefix + "-undo", "UNDO", "undo", 1, () => { board.Undo(); selected = -1; hintFrom = hintTo = -1; render(null); }, board.CanUndo && !board.IsSolved),
                    new Act(prefix + "-hint", "HINT", "bulb", 1, () =>
                    {
                        if (hints <= 0) { Toast("No hints left on this level"); return; }
                        var hint = board.Hint();
                        if (!hint.HasValue) { Toast(board.HasExtraTube && !board.ExtraUnlocked ? "Stuck! Undo or try the spare" : "Stuck! Undo a few moves"); Play(Sfx.Bad); return; }
                        SaveStore.SetInt(prefix + ".hints", hints - 1);
                        selected = -1; hintFrom = hint.Value.From; hintTo = hint.Value.To; Play(Sfx.Pop);
                        render("Move " + (hintFrom + 1) + " onto " + (hintTo + 1));
                    }, !board.IsSolved, hints.ToString()),
                    new Act(prefix + "-new", board.Level > 0 ? "SKIP" : "LEVELS", "plus", 0, () => Confirm(board.Level > 0 ? "Skip level?" : "Go to levels?", board.Level > 0 ? "Move on to the next level without finishing this one?" : "Leave this classic board and continue with numbered levels?", () =>
                    { int next = board.Level > 0 ? board.Level - offset + 1 : Level(track); SetLevel(track, next); replace(create(next)); })));
                if (message != null) Toast(message);
                if (board.IsSolved && !reported)
                {
                    reported = true;
                    bool best = board.Level > 0 && RecordBest(id + ".moves." + board.Level, board.Moves, true);
                    StartCoroutine(ResultAfter(session, .45f, () => ShowResult(true, "Level " + level + " complete!", "Every colour has its own " + (nuts ? "bolt." : "tube."),
                        new[] { new Stat("Moves", board.Moves.ToString(), best), new Stat("Next", "Level " + (level + 1) + " · " + (nuts ? NutsAndBoltsBoard.ColorsForNutsLevel(level + 1 + offset) : ColorSortBoard.ColorsForLevel(level + 1 + offset)) + " colours") }, "NEXT LEVEL", nextLevel)));
                }
            };
            render(null);
        }

        private static int CountComplete(ColorSortBoard board)
        {
            int complete = 0; for (int t = 0; t < board.Tubes; t++) if (board.IsComplete(t)) complete++;
            return complete;
        }

        private void DrawTube(Button container, ColorSortBoard board, int tube, float w, float h, bool locked, string prefix, int arrivingFrom = -1)
        {
            var rect = container.GetComponent<RectTransform>();
            var fluid = new GameObject("Tube.FluidMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(GameplayGlyph), typeof(Mask)).GetComponent<RectTransform>();
            fluid.SetParent(rect, false); Place(fluid, 0, 0, w, h);
            var maskGlyph = fluid.GetComponent<GameplayGlyph>(); maskGlyph.Kind = "tube-fill"; maskGlyph.raycastTarget = false;
            fluid.GetComponent<Mask>().showMaskGraphic = false;
            float unit = (h * .9f) / ColorSortBoard.Capacity;
            for (int slot = 0; slot < ColorSortBoard.Capacity; slot++)
            {
                int color = board.ColorAt(tube, slot); if (color < 0) continue;
                var segment = Panel(fluid, SortColors[color % SortColors.Length]); segment.name = prefix + "-color-" + tube + "-" + slot;
                segment.GetComponent<Image>().raycastTarget = false;
                Place(segment, 0, h - (slot + 1) * unit - 2, w, unit + 2);
                var gloss = Panel(segment, new Color(1, 1, 1, .16f)); gloss.GetComponent<Image>().raycastTarget = false; Place(gloss, w * .16f, 0, w * .12f, unit + 2);
                SortSymbol(segment, color, w, unit + 2);
                // Newly poured layers fall in and settle.
                if (arrivingFrom >= 0 && slot >= arrivingFrom) { UiMotion.Fade(segment, .18f, (slot - arrivingFrom) * .06f); UiMotion.Slide(segment, new Vector2(0, unit * .9f), .22f, (slot - arrivingFrom) * .06f); }
            }
            var glass = Glyph(rect, "tube-glass", locked ? new Color(1, 1, 1, .25f) : new Color(1, 1, 1, .85f), 0, 0, w, h);
            container.targetGraphic = glass;
            if (locked) Glyph(rect, "lock", new Color(1, 1, 1, .7f), w * .25f, h * .55f, w * .5f, w * .5f).Weight = 5;
        }

        private void DrawBolt(Button container, ColorSortBoard board, int tube, float w, float h, bool locked, string prefix, bool lifted, int arrivingFrom = -1)
        {
            var rect = container.GetComponent<RectTransform>();
            var basePlate = Panel(rect, locked ? new Color(1, 1, 1, .15f) : (Color)new Color32(120, 128, 146, 255)); basePlate.GetComponent<Image>().raycastTarget = false;
            Place(basePlate, -w * .08f, h - 20, w * 1.16f, 20); RoundSurface(basePlate, basePlate.GetComponent<Image>().color);
            var spindle = Panel(rect, locked ? new Color(1, 1, 1, .15f) : (Color)new Color32(176, 182, 196, 255)); spindle.name = "Bolt.Spindle";
            spindle.GetComponent<Image>().raycastTarget = false; Place(spindle, w * .42f, h * .06f, w * .16f, h * .92f);
            container.targetGraphic = spindle.GetComponent<Image>();
            for (float y = h * .08f; y < h * .96f; y += 14)
            {
                var thread = Panel(spindle, new Color(0, 0, 0, .18f)); thread.GetComponent<Image>().raycastTarget = false;
                Place(thread, 0, y - h * .06f, w * .16f, 3);
            }
            float unit = (h * .86f) / board.Height;
            int count = board.Count(tube);
            for (int slot = 0; slot < board.Height; slot++)
            {
                int color = board.ColorAt(tube, slot); if (color < 0) continue;
                var segment = Panel(rect, Color.clear); segment.name = prefix + "-color-" + tube + "-" + slot;
                segment.GetComponent<Image>().raycastTarget = false;
                // The selected bolt's top nut lifts clear of the thread.
                float lift = lifted && slot == count - 1 ? (board.Height - count) * unit + unit * .9f : 0;
                Place(segment, 0, h - 20 - (slot + 1) * unit - lift, w, unit - 6);
                Glyph(segment, "nut", SortColors[color % SortColors.Length], 0, 0, w, unit - 6);
                SortSymbol(segment, color, w, unit - 6);
                if (lift > 0) { UiMotion.Slide(segment, new Vector2(0, -lift), .2f); NutSpinner.Spin(segment, .22f, 1100); }
                if (arrivingFrom >= 0 && slot >= arrivingFrom) { UiMotion.Bounce(segment, new Vector2(0, unit * .35f), .28f); NutSpinner.Spin(segment, .3f, -1000); }
            }
            if (locked) Glyph(rect, "lock", new Color(1, 1, 1, .7f), w * .2f, h * .4f, w * .6f, w * .6f).Weight = 5;
        }

        private void ShowDotsAndBoxes()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceDotsBoxes(); return; }
            int session = ++_screenSession;
            const string id = "57_DOTSBOXES";
            int difficulty = ReferenceDifficultyFor(id), profileSize = difficulty + 3;
            if (_dotsBoxesBoard == null)
            {
                var saved = SaveStore.Load<DotsAndBoxesSave>("dotsboxes.v1");
                try { _dotsBoxesBoard = saved == null ? new DotsAndBoxesBoard(profileSize, true) : DotsAndBoxesBoard.FromSave(saved); }
                catch (ArgumentException) { _dotsBoxesBoard = new DotsAndBoxesBoard(profileSize, true); }
            }
            var board = _dotsBoxesBoard;
            bool cpuRunning = false, reported = board.IsComplete;
            int[] boxesBefore = null;
            Action render = null;
            Action<int, bool> fresh = (size, cpu) => { _dotsBoxesBoard = new DotsAndBoxesBoard(size, cpu); ShowDotsAndBoxes(); };

            IEnumerator Computer()
            {
                cpuRunning = true;
                while (session == _screenSession && board.AgainstComputer && board.CurrentPlayer == 2 && !board.IsComplete)
                {
                    yield return new WaitForSeconds(.42f);
                    if (session != _screenSession) yield break;
                    int edge = board.ChooseComputerMove(null);
                    boxesBefore = Boxes(board);
                    if (edge < 0 || !board.Play(edge)) break;
                    Play(Sfx.Place); render();
                }
                cpuRunning = false;
                if (session == _screenSession) render();
            }

            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Dots and Boxes", id, SortDifficultyNames[difficulty] + "  ·  " + (board.AgainstComputer ? "VS COMPUTER" : "TWO PLAYERS") + "  ·  " + board.Size + " x " + board.Size,
                    () => Confirm("Restart board?", "Clear every line and begin again?", () => fresh(board.Size, board.AgainstComputer)));
                SortNameBackButton("dots-boxes");
                SaveStore.Write("dotsboxes.v1", board.ExportSave());
                string p1 = board.AgainstComputer ? "You" : "Player 1", p2 = board.AgainstComputer ? "CPU" : "Player 2";
                var hud = Hud(p1, board.Score(1).ToString(), p2, board.Score(2).ToString());
                if (!board.IsComplete) { var active = hud[board.CurrentPlayer - 1].Rect; Glyph(active, "border", SortColors[board.CurrentPlayer - 1], 0, 0, active.sizeDelta.x, active.sizeDelta.y).Weight = 4; }
                float side;
                var area = BoardArea(ContentTop + 20, 3, 980, Ui.Paper, out side);
                float margin = side * .1f, spacing = (side - margin * 2) / board.Size;
                var current = Boxes(board);
                for (int row = 0; row < board.Size; row++)
                for (int col = 0; col < board.Size; col++)
                {
                    int owner = board.BoxOwner(row, col);
                    if (owner == 0) continue;
                    var box = Panel(area, Color.Lerp(SortColors[owner == 1 ? 0 : 1], Color.white, .25f));
                    box.gameObject.name = "dots-boxes-claim-" + row + "-" + col;
                    box.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(box, margin + col * spacing + 10, margin + row * spacing + 10, spacing - 20, spacing - 20);
                    RoundSurface(box, box.GetComponent<Image>().color);
                    var player = Text(box, owner == 1 ? (board.AgainstComputer ? "YOU" : "P1") : (board.AgainstComputer ? "CPU" : "P2"), Mathf.RoundToInt(spacing * .2f), FontStyle.Bold, Color.white);
                    player.color = Color.white; player.alignment = TextAnchor.MiddleCenter; Stretch(player.rectTransform);
                    if (boxesBefore != null && boxesBefore[row * board.Size + col] == 0) UiMotion.Pop(box, .05f, .28f);
                }
                boxesBefore = null;
                bool humanTurn = !board.AgainstComputer || board.CurrentPlayer == 1;
                for (int edge = 0; edge < board.EdgeCount; edge++)
                {
                    int captured = edge, owner = board.EdgeOwner(edge);
                    Color color = owner == 0 ? new Color32(214, 220, 232, 255) : SortColors[owner - 1];
                    var line = Button(area, "", color, () =>
                    {
                        if (cpuRunning || (board.AgainstComputer && board.CurrentPlayer != 1)) return;
                        boxesBefore = Boxes(board);
                        if (!board.Play(captured)) return;
                        bool scored = Total(Boxes(board)) > Total(boxesBefore);
                        Play(scored ? Sfx.Good : Sfx.Place);
                        render();
                        if (board.AgainstComputer && board.CurrentPlayer == 2 && !board.IsComplete) StartCoroutine(Computer());
                    });
                    line.gameObject.name = "dots-boxes-edge-" + edge;
                    BoardTile(line, color, Color.clear, true);
                    line.interactable = board.CanPlay(edge) && humanTurn && !cpuRunning;
                    float thick = Mathf.Max(16, spacing * .1f);
                    if (edge < board.HorizontalCount)
                        Place(line.GetComponent<RectTransform>(), margin + edge % board.Size * spacing + 14, margin + edge / board.Size * spacing - thick / 2, spacing - 28, thick);
                    else
                    {
                        int index = edge - board.HorizontalCount;
                        Place(line.GetComponent<RectTransform>(), margin + index % (board.Size + 1) * spacing - thick / 2, margin + index / (board.Size + 1) * spacing + 14, thick, spacing - 28);
                    }
                    ExpandEdgeHitArea(line);
                    if (edge == board.LastEdge)
                    {
                        var visual = line.transform.Find("Edge.Visual");
                        if (visual != null) { if (edge < board.HorizontalCount) UiMotion.GrowX(visual, .18f); else UiMotion.GrowY(visual, .18f); }
                    }
                }
                for (int row = 0; row <= board.Size; row++)
                for (int col = 0; col <= board.Size; col++)
                {
                    var dot = Panel(area, Ui.PaperInk);
                    dot.GetComponent<Image>().raycastTarget = false;
                    Place(dot, margin + col * spacing - 13, margin + row * spacing - 13, 26, 26);
                    dot.GetComponent<Image>().sprite = DuelDisc();
                }
                string turn = board.IsComplete ? "" : board.AgainstComputer ? (board.CurrentPlayer == 1 ? "Your turn" : "Computer is drawing…") : "Player " + board.CurrentPlayer + "'s turn";
                var banner = Text(_root, turn, 32, FontStyle.Bold, Ui.Text); banner.color = board.IsComplete ? Ui.Text : SortColors[board.CurrentPlayer - 1] * .4f + Color.white * .6f;
                banner.alignment = TextAnchor.MiddleCenter; Place(banner.rectTransform, 60, BottomRow(2) - 4, ScreenW - 120, 60);
                ActionRow(BottomRow(1),
                    new Act("dots-boxes-mode", board.AgainstComputer ? "VS CPU" : "2 PLAYERS", null, 1, () => Confirm("Change opponent?", "Start a new board " + (board.AgainstComputer ? "for two players" : "against the computer") + "?", () => fresh(board.Size, !board.AgainstComputer)), !cpuRunning),
                    new Act("dots-boxes-size", SortDifficultyNames[difficulty], null, 1, () => ShowLobby(GameById(id)), !cpuRunning));
                ActionRow(BottomRow(0),
                    new Act("dots-boxes-undo", "UNDO", "undo", 1, () => { board.UndoDecision(); reported = false; render(); }, board.CanUndo && !cpuRunning),
                    new Act("dots-boxes-restart", "NEW GAME", "restart", 0, () => { if (board.IsComplete) fresh(board.Size, board.AgainstComputer); else Confirm("Restart board?", "Clear every line and begin again?", () => fresh(board.Size, board.AgainstComputer)); }, !cpuRunning));
                if (board.IsComplete && !reported)
                {
                    reported = true;
                    string heading = board.Winner == 0 ? "Draw" : board.AgainstComputer ? (board.Winner == 1 ? "You win!" : "Computer wins") : "Player " + board.Winner + " wins!";
                    if (board.Winner == 1 || !board.AgainstComputer) Streak(id, board.Winner == 1); else Streak(id, false);
                    StartCoroutine(ResultAfter(session, .5f, () => ShowResult(board.Winner != 0 && (board.Winner == 1 || !board.AgainstComputer), heading, "Boxes " + board.Score(1) + " – " + board.Score(2),
                        board.AgainstComputer ? new[] { new Stat("Win streak", Streak(id).ToString()) } : null, "PLAY AGAIN", () => fresh(board.Size, board.AgainstComputer))));
                }
            };
            render();
            if (board.AgainstComputer && board.CurrentPlayer == 2 && !board.IsComplete) StartCoroutine(Computer());
        }

        private static int[] Boxes(DotsAndBoxesBoard board)
        {
            var boxes = new int[board.Size * board.Size];
            for (int i = 0; i < boxes.Length; i++) boxes[i] = board.BoxOwner(i / board.Size, i % board.Size);
            return boxes;
        }

        private static int Total(int[] boxes) { int n = 0; foreach (var b in boxes) if (b != 0) n++; return n; }

        private void SortNameBackButton(string prefix)
        {
            var back = _root.Find("TopBar.Back");
            if (back != null) back.gameObject.name = prefix + "-back";
        }
    }
}
