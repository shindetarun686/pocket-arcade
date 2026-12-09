using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Sliding Puzzle presentation following the user's recording
    // "WhatsApp Video 2026-11-24 at 3.24.35 PM (2).mp4" (spec
    // UIReview/specs-20261124/60_SLIDINGPUZZLE.md, 720 x 1612 units) and the
    // APK prefab 60_SLIDINGPUZZLE: flat blue page with only the Back button,
    // a near-black framed board, picture tiles cut from SlidingPuzzle_Image_1
    // with Numbers_* digit sprites at the bottom left, a 1.95 s scramble
    // flicker, 0.15 s ease-out slides by tap or drag, the final image reveal
    // and the "Are you sure?" quit dialog (closeNeedsConfirmation=1). Board
    // sizes per tier come from SlidingRefModels.cs (save sliding.v2; the old
    // sliding.v1 save is left untouched).
    // Audit 2026-11-25 (UIReview/audit-20261125/60_SLIDINGPUZZLE.md): the
    // picture comes from the APK per-difficulty picture sets.
    public sealed partial class PocketArcadeApp
    {
        private SlidingRefBoard _slidingRef;
        private const string SlidingRefSaveKey = "sliding.v2";
        private static readonly Color SlidingRing = new Color32(0x9A, 0x6B, 0x3F, 255);   // walnut frame
        private static readonly Color SlidingWell = new Color32(0x3A, 0x28, 0x1F, 255);   // dark recess
        private static Color SlidingNumberInk { get { return PaperText; } }
        // APK EasyGameImages / MediumGameImages / HardGameImages (tiers 3-4 unused, independent).
        private static readonly string[][] SlidingTierImages = {
            new[] { "SlidingPuzzle_Image_1", "SlidingPuzzle_Image_3", "SlidingPuzzle_Image_7", "SlidingPuzzle_Image_9" },
            new[] { "SlidingPuzzle_Image_4", "SlidingPuzzle_Image_2" },
            new[] { "SlidingPuzzle_Image_5", "SlidingPuzzle_Image_6", "SlidingPuzzle_Image_8" },
            new[] { "SlidingPuzzle_Image_1", "SlidingPuzzle_Image_2", "SlidingPuzzle_Image_4", "SlidingPuzzle_Image_5" },
            new[] { "SlidingPuzzle_Image_6", "SlidingPuzzle_Image_7", "SlidingPuzzle_Image_8", "SlidingPuzzle_Image_9" } };

        private void ShowReferenceSliding()
        {
            int session = ++_screenSession;
            const string id = "60_SLIDINGPUZZLE";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SlidingRefBoard.TierSizes.Length - 1);
            bool scramble = false;
            if (_slidingRef == null || _slidingRef.Tier != tier)
            {
                _slidingRef = null;
                var saved = SaveStore.Load<SlidingRefSave>(SlidingRefSaveKey);
                if (saved != null)
                {
                    try { var restored = SlidingRefBoard.FromSave(saved); if (restored.Tier == tier) _slidingRef = restored; }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Sliding Puzzle save: " + error.Message); }
                }
                if (_slidingRef == null) { _slidingRef = SlidingRefBoard.Create(Environment.TickCount, tier); scramble = true; }
            }
            if (_slidingRef.IsSolved) { _slidingRef = SlidingRefBoard.Create(Environment.TickCount, tier); scramble = true; }
            var board = _slidingRef;
            int n = board.Size;
            Action save = () => SaveStore.Write(SlidingRefSaveKey, board.Save());
            Action next = () => { _slidingRef = SlidingRefBoard.Create(Environment.TickCount, tier); SaveStore.Write(SlidingRefSaveKey, _slidingRef.Save()); ShowReferenceSliding(); };
            bool busy = false, finished = false;

            // ---- Page and header: Back only (recorded) ----
            var page = ReviewPage(PaperPage, "Reference.Sliding");
            PzClearBackdrop(page);
            Action leave = () =>
            {
                if (finished) { BackToLobby(id); return; }
                SlidingQuitDialog(session, () =>
                {
                    // "next time you play you will start a new game"
                    SaveStore.Delete(SlidingRefSaveKey); _slidingRef = null; BackToLobby(id);
                });
            };
            _back = leave;
            PzHeaderBack(page, "SlidingPuzzle.Back", () => leave());

            // ---- Board: frame ring 672 x 668 (radius ~30), well inset 21, tiles pitch 153 at 4 x 4 ----
            float H = ReviewHeight;
            float fy = Mathf.Min(224 + Mathf.Max(0, (H - 1280) * .2f), H - 708);
            var frameShadow = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .26f)); frameShadow.name = "SlidingPuzzle.FrameShadow";
            Place(frameShadow, 24, fy + 12, 672, 668); ReviewPlate(frameShadow, frameShadow.GetComponent<Image>().color, 30); frameShadow.GetComponent<Image>().raycastTarget = false;
            var ring = Panel(page, SlidingRing); ring.name = "SlidingPuzzle.Frame"; Place(ring, 24, fy, 672, 668); ReviewPlate(ring, SlidingRing, 30);
            ring.GetComponent<Image>().raycastTarget = false;
            var well = Panel(page, SlidingWell); Place(well, 45, fy + 21, 630, 626); ReviewPlate(well, SlidingWell, 14);
            well.GetComponent<Image>().raycastTarget = false;
            const float gutter = 13;
            float pitch = (600 + gutter) / n, tile = pitch - gutter, span = n * pitch - gutter;
            var grid = new GameObject("SlidingPuzzle.Board", typeof(RectTransform)).GetComponent<RectTransform>();
            grid.SetParent(page, false); Place(grid, 60, fy + 37, span, span);
            Func<int, Vector2> anchorOf = i => new Vector2(i % n * pitch + tile / 2, -(i / n * pitch + tile / 2));

            // APK SlidingPuzzleGameController picture sets per difficulty (the
            // recorded Medium game shows Image_2). The board seed picks one so a
            // resumed board keeps its picture; Image_1 is the fallback while the
            // other pictures are not yet in Resources/ReferenceUI.
            string[] pictureSet = SlidingTierImages[Mathf.Clamp(tier, 0, SlidingTierImages.Length - 1)];
            string pictureName = pictureSet[(board.Seed & int.MaxValue) % pictureSet.Length];
            var picture = Art.ReferenceIcon(pictureName);
            if (picture == null) picture = Art.ReferenceIcon("SlidingPuzzle_Image_1");
            // Reference thumbnail under the board (decoration only: shows the picture being rebuilt).
            if (picture != null)
            {
                float thumbY = Mathf.Min(fy + 668 + 100, H - 205 - 24);
                var thumbCard = PaperCard(page, 257, thumbY, 205, 205, 32);
                thumbCard.name = "SlidingPuzzle.ThumbCard"; thumbCard.GetComponent<Image>().raycastTarget = false;
                var thumbMask = Panel(thumbCard, Color.white); thumbMask.name = "SlidingPuzzle.Thumb"; Place(thumbMask, 12, 12, 181, 181);
                ReviewPlate(thumbMask, Color.white, 22); thumbMask.GetComponent<Image>().raycastTarget = false;
                thumbMask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var thumbImage = new GameObject("Picture", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                thumbImage.transform.SetParent(thumbMask, false); thumbImage.sprite = picture; thumbImage.raycastTarget = false;
                Stretch(thumbImage.rectTransform);
            }
            var digitSprites = new Sprite[10];
            for (int d = 0; d < 10; d++) digitSprites[d] = Art.ReferenceIcon("Numbers_" + d);
            var tiles = new RectTransform[n * n];   // by tile value
            Action<int> tap = null;
            for (int i = 0; i < n * n; i++)
            {
                int value = board.Tile(i);
                if (value == 0) continue;
                int captured = value;
                var button = ReviewButton(grid, "SlidingPuzzle.Tile." + value, "", Color.white, () => tap(captured), 0, 0, tile, tile);
                var rect = button.GetComponent<RectTransform>();
                PlaceCentered(rect, i % n * pitch, i / n * pitch, tile, tile);
                ReviewPlate(rect, picture != null ? Color.white : new Color32(209, 248, 247, 255), Mathf.Max(4, 6 * tile / 140f));
                button.transition = Selectable.Transition.None;
                button.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                int home = value - 1;
                if (picture != null)
                {
                    var image = new GameObject("Picture", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    image.transform.SetParent(rect, false); image.sprite = picture; image.raycastTarget = false;
                    Place(image.rectTransform, -(home % n) * pitch, -(home / n) * pitch, span, span);
                }
                SlidingNumber(rect, value, tile, digitSprites);
                var drag = button.gameObject.AddComponent<SlidingDragInput>();
                drag.Swiped = direction =>
                {
                    // A drag towards the gap along the tile's row or column moves it.
                    int at = -1; for (int k = 0; k < n * n; k++) if (board.Tile(k) == captured) at = k;
                    int gap = board.EmptyIndex;
                    bool toward = (direction.x > 0 && at / n == gap / n && gap % n > at % n) || (direction.x < 0 && at / n == gap / n && gap % n < at % n)
                        || (direction.y < 0 && at % n == gap % n && gap / n > at / n) || (direction.y > 0 && at % n == gap % n && gap / n < at / n);
                    if (toward) tap(captured);
                };
                tiles[value] = rect;
            }

            Func<bool> alive = () => session == _screenSession && page != null;
            Action log = () =>
            {
                Debug.Log("ReferenceSliding tier=" + tier + " size=" + n + "x" + n + " picture=" + (picture != null ? picture.texture.name : "none") + " moves=" + board.Moves + " gap=" + board.EmptyIndex + " solved=" + board.IsSolved
                    + " tiles=" + string.Join(",", Array.ConvertAll(board.Tiles, v => v.ToString())) + " pitch=" + pitch.ToString("0.0"));
            };
            Action place = () =>
            {
                for (int i = 0; i < n * n; i++) { int v = board.Tile(i); if (v != 0 && tiles[v] != null) tiles[v].anchoredPosition = anchorOf(i); }
            };
            Action solved = () =>
            {
                finished = true;
                AnalyticsWin(id);
                RecordBest(id + ".moves." + tier, board.Moves, true);
                if (n == 4) RecordBest(id + ".moves", board.Moves, true);
                Play(Sfx.Good);
                int moves = board.Moves;
                float reveal = SlidingFinalImage(grid, picture, span, tile, alive);
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : reveal + .9f, () => ShowResult(true, "Puzzle solved!", "Solved in " + moves + " moves.",
                    new[] { new Stat("Moves", moves.ToString()) }, "NEXT LEVEL", next)));
            };

            tap = value =>
            {
                if (session != _screenSession || busy || finished) return;
                int at = -1; for (int k = 0; k < n * n; k++) if (board.Tile(k) == value) at = k;
                if (at < 0 || !board.CanSlide(at)) return;
                var before = board.Tiles;
                if (board.Slide(at) == 0) return;
                Play(Sfx.Place); save(); log();
                if (MotionInstant) { place(); if (board.IsSolved) solved(); return; }
                // Recorded slide (source-cell fraction 0.10, 0.28, 0.60, 0.82, 1.00 at 7.343-7.511 s).
                busy = true;
                var movers = new List<RectTransform>(); var from = new List<Vector2>(); var to = new List<Vector2>();
                for (int i = 0; i < n * n; i++)
                {
                    int v = board.Tile(i);
                    if (v == 0 || before[i] == v || tiles[v] == null) continue;
                    movers.Add(tiles[v]); from.Add(tiles[v].anchoredPosition); to.Add(anchorOf(i));
                }
                // Re-measured 2026-11-27 (slides at 7.34, 12.05, 15.63, 20.26, 26.21 s):
                // 0.16-0.18 s, nearly linear with a soft stop (1-(1-t)^1.25); the
                // earlier cubic ease-out front-loaded the motion.
                StartCoroutine(PetdokuTween(alive, 0, .17f, t =>
                {
                    float e = 1 - Mathf.Pow(1 - t, 1.25f);
                    for (int k = 0; k < movers.Count; k++) if (movers[k] != null) movers[k].anchoredPosition = Vector2.Lerp(from[k], to[k], e);
                }, () =>
                {
                    busy = false; place();
                    if (board.IsSolved) solved();
                }));
            };

            save(); log();
            // Recorded entry: the board arrives already scrambled and flickers
            // through random arrangements every frame for 1.95 s, then rests.
            if (scramble && !MotionInstant)
            {
                busy = true;
                StartCoroutine(SlidingScramble(alive, tiles, n, anchorOf, 1.95f, () => { busy = false; place(); }));
            }
            if (board.IsSolved) solved();
        }

        // Number badge: paper disc with the tile number, top-left of the tile (decoration; the tile keeps its input).
        private void SlidingNumber(RectTransform tile, int value, float size, Sprite[] digits)
        {
            float d = size * .27f, x = size * .05f, y = size * .05f;
            var disc = Panel(tile, new Color(.97f, .95f, .9f, .95f)); disc.name = "SlidingPuzzle.NumberDisc";
            disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
            Place(disc, x, y, d, d);
            var label = ReviewText(disc, value.ToString(), -d * .25f, 0, d * 1.5f, d, Mathf.RoundToInt(d * (value >= 10 ? .5f : .62f)), new Color32(0x2A, 0x1E, 0x2E, 255));
            label.alignment = TextAnchor.MiddleCenter; label.name = "SlidingPuzzle.Number"; label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private IEnumerator SlidingScramble(Func<bool> alive, RectTransform[] tiles, int n, Func<int, Vector2> anchorOf, float duration, Action done)
        {
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            var cells = new int[n * n];
            float time = 0, step = 0;
            while (time < duration)
            {
                if (!alive()) yield break;
                if (step <= 0)
                {
                    step = 1f / 24;
                    for (int i = 0; i < cells.Length; i++) cells[i] = i;
                    for (int i = cells.Length - 1; i > 0; i--) { int j = random.Next(i + 1); int t = cells[i]; cells[i] = cells[j]; cells[j] = t; }
                    int k = 0;
                    for (int v = 1; v < tiles.Length; v++) if (tiles[v] != null) tiles[v].anchoredPosition = anchorOf(cells[k++]);
                }
                yield return null;
                float dt = Time.unscaledDeltaTime; time += dt; step -= dt;
            }
            if (alive()) done();
        }

        // APK FinalImage (Solve): the whole picture fades in over the grid,
        // covering the gutters and the gap. Returns the reveal duration.
        private float SlidingFinalImage(RectTransform grid, Sprite picture, float span, float tile, Func<bool> alive)
        {
            var holder = Panel(grid, Color.white); holder.name = "SlidingPuzzle.FinalImage"; holder.GetComponent<Image>().raycastTarget = true;
            Place(holder, 0, 0, span, span); ReviewPlate(holder, picture != null ? Color.white : (Color)new Color32(209, 248, 247, 255), Mathf.Max(4, 6 * tile / 140f));
            holder.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (picture != null)
            {
                var image = new GameObject("Picture", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(holder, false); image.sprite = picture; image.raycastTarget = false; Stretch(image.rectTransform);
            }
            if (MotionInstant) return 0;
            var group = UiMotion.Ensure<CanvasGroup>(holder.gameObject); group.alpha = 0;
            StartCoroutine(PetdokuTween(alive, .12f, .5f, t =>
            {
                if (group == null) return;
                group.alpha = t; holder.localScale = Vector3.one * Mathf.Lerp(.985f, 1, t);
            }, () =>
            {
                if (holder != null) Art.Sparkle(holder, new Vector2(span / 2, span / 2), Color.white, 16, span * .6f);
            }));
            return .62f;
        }

        // Recorded quit dialog (57_DOTSBOXES.md 3.x; used here for
        // closeNeedsConfirmation=1): plum dim ~80%, gold "Are you sure?", white
        // three-line body, NO (coral) / YES (purple), 0.13 s fade.
        private void SlidingQuitDialog(int session, Action yes)
        {
            if (session != _screenSession) return;
            var existing = _root.Find("Sliding.QuitDialog"); if (existing != null) return;
            var overlay = Panel(_root, GrapeDim(228)); overlay.name = "Sliding.QuitDialog";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("Sliding.QuitDialog.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float shift = (ReviewHeight - 1612) * .35f;
            var title = ReviewText(layer, "Are you sure?", 20, 392 + shift, 680, 100, 82, Grape.NightReward); title.alignment = TextAnchor.MiddleCenter;
            var body = ReviewText(layer, "If you quit this game now, then\nnext time you play you will\nstart a new game.", 30, 765 + shift, 660, 165, 38, Color.white);
            body.alignment = TextAnchor.MiddleCenter; body.lineSpacing = 1.05f;
            var previousBack = _back;
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
            ShellLipButton(layer, "SlidingPuzzle.QuitNo", "NO", GrapeNo, GrapeNoLip, 84, 1068 + shift, 259, 121, close, 46);
            ShellLipButton(layer, "SlidingPuzzle.QuitYes", "YES", GrapeYes, GrapeYesLip, 377, 1068 + shift, 258, 121, () => { close(); yes(); }, 46);
            _back = close;
            if (!MotionInstant) UiMotion.Fade(layer, .13f);
        }

        // Reports a drag's direction once (screen space, y up) and cancels the
        // click that would otherwise follow on release.
        private sealed class SlidingDragInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public Action<Vector2> Swiped;
            public void OnBeginDrag(PointerEventData data)
            {
                data.eligibleForClick = false;
                Vector2 delta = data.position - data.pressPosition;
                if (Swiped == null || delta.sqrMagnitude < 1) return;
                Swiped(Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? new Vector2(Mathf.Sign(delta.x), 0) : new Vector2(0, Mathf.Sign(delta.y)));
            }
            public void OnDrag(PointerEventData data) { }
            public void OnEndDrag(PointerEventData data) { }
        }
    }
}
