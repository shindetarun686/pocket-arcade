using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Explicit opt-in player capture/check. Ordinary launches never run this.
    public sealed partial class PocketArcadeApp
    {
        private bool _referenceCaptureMotion;
        private bool TryStartReferenceCapture()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-pocketarcade-reference-capture");
            if (at < 0 || at + 1 >= args.Length) return false;
            if (!SaveStore.UsesIsolatedTestStorage)
            {
                Debug.LogError("Reference capture requires isolated test saves."); Application.Quit(1); return true;
            }
            _capturing = true;
            // Isolation normally makes UI smoke tests synchronous. This explicit
            // capture exercises real player animation without touching user saves.
            _referenceCaptureMotion = true;
            StartCoroutine(ReferenceCaptureTour(args[at + 1]));
            return true;
        }

        private Button ReferenceCaptureButton(string name)
        {
            return _root.GetComponentsInChildren<Button>().Single(b => b.name == name && b.gameObject.activeInHierarchy);
        }

        private bool ReferenceCaptureCheck(bool passed, string name)
        {
            Debug.Log((passed ? "PASS: " : "FAIL: ") + "Reference capture " + name);
            if (!passed) Application.Quit(1);
            return passed;
        }

        private IEnumerator ReferenceCaptureTour(string folder)
        {
            Directory.CreateDirectory(folder);
            yield return new WaitForSeconds(1.4f);
            yield return Snap(folder, "launcher");
            var navigation = _root.GetComponentInChildren<LauncherNavigation>();
            int posterCount = _root.GetComponentsInChildren<RawImage>().Count(p => p.name == "Poster" && p.texture != null);
            if (!ReferenceCaptureCheck(posterCount == 20, "all twenty reference posters loaded")) yield break;
            navigation.Page(-1); yield return new WaitForSeconds(.2f); yield return Snap(folder, "launcher-scrolled");
            ShowWaterSort();
            yield return new WaitForSeconds(.4f);
            yield return Snap(folder, "water-sort");
            var move = _waterSortBoard.Hint();
            if (!ReferenceCaptureCheck(move.HasValue, "legal Water Sort move exists")) yield break;
            int moves = _waterSortBoard.Moves;
            var cells = _waterSortBoard.ExportSave().cells;
            ReferenceCaptureButton("water-sort-container-" + move.Value.From).onClick.Invoke();
            yield return new WaitForSeconds(.18f);
            yield return Snap(folder, "water-sort-selected");
            ReferenceCaptureButton("water-sort-container-" + move.Value.To).onClick.Invoke();
            yield return new WaitForSeconds(.52f);
            if (!ReferenceCaptureCheck(_waterSortBoard.Moves == moves, "pour remains view-only until completion")) yield break;
            var pouringView = ReferenceCaptureButton("water-sort-container-" + move.Value.From).GetComponent<RectTransform>();
            var pouringCorners = new Vector3[4]; pouringView.GetWorldCorners(pouringCorners);
            var pouringPage = (RectTransform)pouringView.parent;
            if (!ReferenceCaptureCheck(pouringCorners.All(p => { float px = pouringPage.InverseTransformPoint(p).x; return px >= pouringPage.rect.xMin - 2 && px <= pouringPage.rect.xMax + 2; }), "tilted source stays inside the page")) yield break;
            if (!ReferenceCaptureCheck(_root.GetComponentsInChildren<ReferencePourStreamGraphic>().Any(s => s.HasVisibleFlow), "liquid stream is visible mid-pour")) yield break;
            yield return Snap(folder, "water-sort-pouring");
            yield return new WaitForSeconds(1.2f);
            if (!ReferenceCaptureCheck(_waterSortBoard.Moves == moves + 1, "animated pour commits one model move")) yield break;
            yield return Snap(folder, "water-sort-after-pour");
            ReferenceCaptureButton("water-sort-undo").onClick.Invoke();
            yield return new WaitForSeconds(.1f);
            if (!ReferenceCaptureCheck(_waterSortBoard.Moves == moves && cells.SequenceEqual(_waterSortBoard.ExportSave().cells), "undo restores exact cells and move count")) yield break;
            yield return Snap(folder, "water-sort-undo");

            // Leave during travel: no delayed commit may alter the retained model.
            ReferenceCaptureButton("water-sort-container-" + move.Value.From).onClick.Invoke();
            ReferenceCaptureButton("water-sort-container-" + move.Value.To).onClick.Invoke();
            yield return new WaitForSeconds(.06f);
            ReferenceCaptureButton("water-sort-back").onClick.Invoke();
            yield return new WaitForSeconds(1.3f);
            if (!ReferenceCaptureCheck(_waterSortBoard.Moves == moves && cells.SequenceEqual(_waterSortBoard.ExportSave().cells), "back cancels animation without changing model")) yield break;

            ShowWaterSort();
            bool previousReduced = UiMotion.Reduced;
            UiMotion.Reduced = true;
            ReferenceCaptureButton("water-sort-container-" + move.Value.From).onClick.Invoke();
            ReferenceCaptureButton("water-sort-container-" + move.Value.To).onClick.Invoke();
            if (!ReferenceCaptureCheck(_waterSortBoard.Moves == moves + 1, "reduced motion commits synchronously")) yield break;
            ReferenceCaptureButton("water-sort-undo").onClick.Invoke();
            UiMotion.Reduced = previousReduced;

            ShowMazePaint();
            yield return new WaitForSeconds(.35f);
            yield return Snap(folder, "maze-paint");
            int[] mazeSolution = _mazePaint.InitialSolution();
            if (!ReferenceCaptureCheck(mazeSolution.Length > 0, "Maze Paint solution move exists")) yield break;
            int mazeDirection = mazeSolution[0], mazeMoves = _mazePaint.MoveCount, mazePosition = _mazePaint.Position;
            ReferenceCaptureButton("MazePaint.Move." + mazeDirection).onClick.Invoke();
            yield return new WaitForSeconds(.03f);
            if (!ReferenceCaptureCheck(_mazePaint.MoveCount == mazeMoves, "Maze Paint travel remains view-only until landing")) yield break;
            yield return Snap(folder, "maze-paint-moving");
            yield return new WaitForSeconds(1f);
            if (!ReferenceCaptureCheck(_mazePaint.MoveCount == mazeMoves + 1, "Maze Paint landing commits exactly one move")) yield break;
            yield return Snap(folder, "maze-paint-after-move");
            ReferenceCaptureButton("MazePaint.Undo").onClick.Invoke();
            yield return new WaitForSeconds(.1f);
            if (!ReferenceCaptureCheck(_mazePaint.MoveCount == mazeMoves && _mazePaint.Position == mazePosition, "Maze Paint undo restores position and move count")) yield break;
            ReferenceCaptureButton("MazePaint.Move." + mazeDirection).onClick.Invoke();
            yield return new WaitForSeconds(.03f);
            ReferenceCaptureButton("TopBar.Back").onClick.Invoke();
            yield return new WaitForSeconds(1f);
            if (!ReferenceCaptureCheck(_mazePaint.MoveCount == mazeMoves && _mazePaint.Position == mazePosition, "Maze Paint back cancels without a delayed commit")) yield break;

            foreach (string id in new[] { "99_WATERSORT", "118_RINGSORT" })
            {
                for (int tier = 0; tier < 5; tier++)
                {
                    SetReferenceDifficulty(id, tier); ShowLobby(GameById(id));
                    yield return new WaitForSeconds(.35f);
                    yield return Snap(folder, (id == "99_WATERSORT" ? "water-setup-" : "nuts-setup-") + tier);
                }
                SetReferenceDifficulty(id, 0);
            }
            ShowNutsAndBolts(); yield return new WaitForSeconds(.4f);
            yield return Snap(folder, "nuts-sort");
            if (!ReferenceCaptureCheck(_root.GetComponentsInChildren<NutsHexGraphic>().Any(), "nut graphics are visible")) yield break;
            var nutMove = _nutsSortBoard.Hint();
            if (!ReferenceCaptureCheck(nutMove.HasValue, "legal Nuts move exists")) yield break;
            int nutMoves = _nutsSortBoard.Moves;
            var nutCells = _nutsSortBoard.ExportSave().cells;
            ReferenceCaptureButton("nuts-sort-container-" + nutMove.Value.From).onClick.Invoke();
            yield return new WaitForSeconds(.25f); yield return Snap(folder, "nuts-selected");
            ReferenceCaptureButton("nuts-sort-container-" + nutMove.Value.To).onClick.Invoke();
            yield return new WaitForSeconds(.14f);
            if (!ReferenceCaptureCheck(_nutsSortBoard.Moves == nutMoves, "nut flight is view-only until landing")) yield break;
            yield return Snap(folder, "nuts-moving");
            yield return new WaitForSeconds(.65f);
            if (!ReferenceCaptureCheck(_nutsSortBoard.Moves == nutMoves + 1, "nut landing commits exactly one move")) yield break;
            ReferenceCaptureButton("nuts-sort-undo").onClick.Invoke();
            yield return new WaitForSeconds(.1f);
            if (!ReferenceCaptureCheck(_nutsSortBoard.Moves == nutMoves && nutCells.SequenceEqual(_nutsSortBoard.ExportSave().cells), "Nuts undo restores exact cells")) yield break;
            ReferenceCaptureButton("nuts-sort-container-" + nutMove.Value.From).onClick.Invoke();
            ReferenceCaptureButton("nuts-sort-container-" + nutMove.Value.To).onClick.Invoke();
            yield return new WaitForSeconds(.06f);
            ReferenceCaptureButton("nuts-sort-back").onClick.Invoke();
            yield return new WaitForSeconds(.65f);
            if (!ReferenceCaptureCheck(_nutsSortBoard.Moves == nutMoves && nutCells.SequenceEqual(_nutsSortBoard.ExportSave().cells), "Nuts back cancels without a delayed commit")) yield break;
            ShowSettings(); yield return new WaitForSeconds(.2f); yield return Snap(folder, "settings");
            ShowLauncher(); yield return new WaitForSeconds(.2f);
            SaveStore.ClearIsolatedTestSaves();
            File.WriteAllText(Path.Combine(folder, "capture-summary.json"), "{\"passed\":true,\"capturedUtc\":\"" + DateTime.UtcNow.ToString("O") + "\",\"originalParityVerified\":false,\"checks\":[\"20 posters\",\"legal animated pour\",\"exact undo\",\"cancel during travel\",\"reduced motion\",\"Maze Paint animated move\",\"Maze Paint exact undo\",\"Maze Paint cancel during travel\"]}");
            Debug.Log("PASS: Reference player capture and real animation/model checks completed.");
            Application.Quit();
        }
    }
}
