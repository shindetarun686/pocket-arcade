using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // 4 in a Row following the user's recording Screen_Recording_20261124_152114
    // (1.75-11.04 s; UIReview/specs-20261124/44_CONNECT4.md) and the APK sheet
    // (apk-ui-analysis-20261124/44_CONNECT4.md): flat turn-coloured page
    // (#50596A neutral, #F49778 player, #61ACD4 bot), white Back and Restart
    // only, a full-width dark slab (#1E2730) with grey holes, discs (original
    // Snake_Corpo disc sprite, red #FC5F58 / blue #00BFF3) that fall BEHIND the
    // slab under constant acceleration and bounce, the red preview disc above the
    // board, "Bot thinking" pill and "Your turn" arc. The slab is drawn
    // independently from the measured geometry (the APK Connect4Grid sprite has
    // smaller holes than the recording). Win line, draw and round end are
    // inferred. Rules, AI and the duel save are the existing ConnectFourBoard /
    // DuelSave.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color C4Neutral = new Color32(36, 26, 99, 255);   // #50596A
        // Paper look: blue plastic board, sand-coloured holes, crimson and gold discs.
        private static readonly Color C4Slab = new Color32(66, 120, 172, 255);
        private static readonly Color C4Hole = new Color32(206, 194, 168, 255);
        private static readonly Color C4Blue = new Color32(236, 194, 70, 255);
        private const float C4Pitch = 100.67f, C4RowPitch = 101.9f, C4Disc = 96;
        private static Sprite _c4Slab;

        private void ShowReferenceConnectFour()
        {
            int session = ++_screenSession;
            const string id = "44_CONNECT4";
            const string prefix = "ConnectFour";
            const string key = "duel.ConnectFour.v1";
            var board = new ConnectFourBoard();
            // A brand-new profile lets the bot open (recorded); later rounds alternate.
            var save = VersusLoadDuel(key, id, board, 2);
            bool vsBot = save.vsComputer;
            string tier = SortDifficultyNames[Mathf.Clamp(save.strength, 0, SortDifficultyNames.Length - 1)];
            Func<int, bool> isRed = value => vsBot ? value == save.humanPlayer : value == 1;
            Func<bool> humanTurn = () => !vsBot || board.CurrentPlayer == save.humanPlayer;

            var page = ReviewPage(PaperPage, "Reference.ConnectFour.Paper");
            _versusBlendTokens.Clear();
            var paint = VersusPagePaint(page, prefix + ".Page", PaperPage);

            // Slab top y 527 at 1612; hole centres x 57 + 100.67 c, y 590 + 101.9 r.
            float top = ReviewHeight * .5f - 279;
            float spawnY = top - 31;
            Func<int, float> colX = c => 57 + c * C4Pitch;
            Func<int, float> rowY = r => top + 63 + r * C4RowPitch;
            var holes = Panel(page, C4Hole); holes.name = prefix + ".Holes"; holes.GetComponent<Image>().raycastTarget = false;
            Place(holes, 14, top + 20, 692, 662);
            var discLayer = VersusLayer(page, prefix + ".Discs");
            var slab = new GameObject(prefix + ".Board", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            slab.transform.SetParent(page, false); slab.sprite = ConnectFourSlab(); slab.color = C4Slab; slab.raycastTarget = false;
            Place(slab.rectTransform, -3, top, 726, 688);
            GrapeDrop(slab, 14);
            var lineLayer = VersusLayer(page, prefix + ".Lines");

            Func<int, float, float, Color, RectTransform> makeDisc = (index, x, y, color) =>
            {
                var sprite = Art.ReferenceIcon("Snake_Corpo");
                var image = new GameObject(prefix + ".Disc." + index, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(discLayer, false); image.raycastTarget = false;
                image.sprite = sprite != null ? sprite : ReviewDisc(); image.color = color;
                PlaceCentered(image.rectTransform, x - C4Disc / 2, y - C4Disc / 2, C4Disc, C4Disc);
                // Decoration: a darker inner ring and a small highlight (children ignore input and move with the disc).
                var inner = Panel(image.rectTransform, new Color(0, 0, 0, .18f)); inner.GetComponent<Image>().sprite = ReviewDisc(); inner.GetComponent<Image>().raycastTarget = false;
                Place(inner, C4Disc * .14f, C4Disc * .14f, C4Disc * .72f, C4Disc * .72f);
                var face = Panel(image.rectTransform, new Color(color.r, color.g, color.b, 1)); face.GetComponent<Image>().sprite = ReviewDisc(); face.GetComponent<Image>().raycastTarget = false;
                Place(face, C4Disc * .19f, C4Disc * .19f, C4Disc * .62f, C4Disc * .62f);
                var glint = Panel(image.rectTransform, new Color(1, 1, 1, .5f)); glint.GetComponent<Image>().sprite = ReviewDisc(); glint.GetComponent<Image>().raycastTarget = false;
                Place(glint, C4Disc * .24f, C4Disc * .20f, C4Disc * .22f, C4Disc * .15f);
                return image.rectTransform;
            };
            Func<int, Color> colorOf = value => isRed(value) ? PvCrimson : C4Blue;
            for (int r = 0; r < 6; r++)
                for (int c = 0; c < 7; c++)
                    if (board.Cell(r * 7 + c) != 0) makeDisc(r * 7 + c, colX(c), rowY(r), colorOf(board.Cell(r * 7 + c)));

            // Header: Back and Restart only (no title, score bar or pill).
            // Restart opens the APK shell RestartPopup ("Restart game?" / "You
            // will lose all your progress!"). PLAY VS. FRIEND uses the APK PvP
            // layout (pvpScorePosition=2 bottom-left, pvpExitPosition=0 top-right).
            _back = () => BackToLobby(id);
            bool accept = false, over = false;
            int[] friendTotals = VersusTotals(key, save);
            PaperVersusStatus status = null;
            if (vsBot)
            {
                PaperVersusHeader(page, prefix, tier, friendTotals[0], friendTotals[1], "YOU", "BOT", () => BackToLobby(id), () =>
                {
                    if (over) return;
                    VersusConfirm(prefix, "Restart game?", "You will lose all your progress!", () =>
                    {
                        board.Reset(); save.moves = new int[0]; save.gameCounted = false; SaveStore.Write(key, save);
                        ShowReferenceConnectFour();
                        AnalyticsRestart(id);
                    });
                });
                status = PaperVersusStatusCard(page, prefix,
                    (parent, cx, cy) => PaperVersusDisc(parent, cx, cy, 44, PvCrimson, PvCrimsonRim),
                    (parent, cx, cy) => PaperVersusDisc(parent, cx, cy, 44, C4Blue, PvGoldRim));
            }
            else VersusFriendHud(page, prefix, 2, 0, friendTotals[0], friendTotals[1], () => BackToLobby(id));

            RectTransform pill = null, preview = null;
            float previewX = colX(3);
            var random = new System.Random();
            int[] totals = VersusTotals(key, save);
            Action log = () => Debug.Log("ReferenceConnectFour tier=" + tier + " mode=" + (vsBot ? "bot" : "friend") + " moves=" + board.MoveCount
                + " turn=" + (board.Result != 0 ? "over" : vsBot ? (humanTurn() ? "you" : "bot") : (board.CurrentPlayer == 1 ? "red" : "blue"))
                + " result=" + board.Result + " wins=" + totals[0] + "-" + totals[1]);
            Action startTurn = null, finish = null;
            Action<int, RectTransform> play = null;

            // Preview disc above the board (centre column, cy 496), half behind the slab top.
            Action showPreview = () =>
            {
                if (over || board.Result != 0 || preview != null || !humanTurn()) return;
                previewX = colX(3);
                preview = makeDisc(-1, previewX, spawnY, colorOf(board.CurrentPlayer));
                preview.name = prefix + ".Preview";
            };

            startTurn = () =>
            {
                if (session != _screenSession || over) return;
                if (board.Result != 0) { finish(); return; }
                log();
                bool human = humanTurn();
                bool redTurn = vsBot ? human : board.CurrentPlayer == 1;
                VersusBlend(session, paint, PaperPage, .2f);
                if (human)
                {
                    showPreview();
                    if (vsBot) PaperVersusSetTurn(status, 1, Loc.T("Your turn"));
                    else VersusYourTurn(session, page, redTurn ? VersusArcCoral : VersusArcBlue, .2f, !redTurn);
                    accept = true;
                    return;
                }
                // Pill: fades in 0.1 s into the blend over 0.14 s; the bot drops
                // ~0.57 s after it is fully shown (recorded 0.57 / 0.59 s).
                if (vsBot) PaperVersusSetTurn(status, 2, Loc.T("Bot thinking"));
                else pill = VersusBotThinking(session, page, VersusPillOnPage, .14f, .1f);
                // The pill is a timed indicator: it starts fading ~0.82 s after it
                // starts to appear (4.10 -> 5.00, 6.97 -> 7.79, 9.84 -> 10.67 s),
                // independent of the drop. The opening bot move came only 0.14 s
                // after the pill was fully shown (4.25 -> 4.387 s), later ones 0.57 s.
                var shownPill = pill;
                VersusAfter(session, .1f + .82f, () =>
                {
                    if (pill == null || pill != shownPill) return;
                    pill = null; VersusEndThinking(session, shownPill, .13f, 0);
                });
                VersusAfter(session, .24f + (board.MoveCount == 0 ? .14f : .57f), () =>
                {
                    if (over || board.Result != 0 || humanTurn()) return;
                    int move = board.ChooseMove(save.strength, random);
                    if (move < 0) return;
                    var disc = makeDisc(-1, colX(move), spawnY, colorOf(board.CurrentPlayer));
                    play(move, disc);
                });
            };

            play = (column, disc) =>
            {
                if (!board.Move(column)) { if (disc != null && disc != preview) Destroy(disc.gameObject); return; }
                accept = false;
                if (disc == preview) preview = null;
                save.moves = board.ExportMoves(); SaveStore.Write(key, save);
                int row = 0; while (row < 5 && board.Cell(row * 7 + column) == 0) row++;
                disc.name = prefix + ".Disc." + (row * 7 + column);
                bool ended = board.Result != 0;
                ConnectFourFall(session, disc, colX(column), spawnY, rowY(row), () =>
                {
                    Play(Sfx.Place);
                    if (ended) return;
                    if (humanTurn())
                    {
                        // Red preview appears ~0.03 s after the bot disc lands; the
                        // page turns ~0.2 s after the impact (recorded 4.958 / 5.12 s).
                        VersusAfter(session, .03f, showPreview);
                        VersusAfter(session, .2f, startTurn);
                    }
                    else VersusAfter(session, .24f, startTurn);
                }, () => { if (ended) finish(); });
            };

            Action<int> drop = column =>
            {
                if (session != _screenSession || !accept || over || board.Result != 0 || !humanTurn()) return;
                if (column < 0 || column > 6 || board.Cell(column) != 0) return;
                accept = false;
                VersusDropTurnArc(session, page, .3f);
                if (preview == null) showPreview();
                var disc = preview;
                disc.anchoredPosition = new Vector2(colX(column), -spawnY);
                play(column, disc);
            };
            Func<float, int> nearest = x => Mathf.Clamp(Mathf.RoundToInt((x - 57) / C4Pitch), 0, 6);
            Action<float> follow = x =>
            {
                if (!accept || preview == null) return;
                previewX = Mathf.Clamp(x, colX(0), colX(6));
                preview.anchoredPosition = new Vector2(previewX, -spawnY);
            };
            // Columns: tap to drop, or drag the preview and release (APK tutorial page 1).
            for (int c = 0; c < 7; c++)
            {
                int column = c;
                var hit = ReviewButton(page, prefix + ".Column." + c, "", new Color(1, 1, 1, 0), () => drop(column), colX(c) - C4Pitch / 2, top - 150, C4Pitch, 838);
                hit.transition = Selectable.Transition.None;
                var input = hit.gameObject.AddComponent<VersusPointerInput>();
                input.Space = page;
                input.Pressed = p => follow(p.x);
                input.Dragged = p => follow(p.x);
                input.Released = p => { if (accept && preview != null) drop(nearest(previewX)); };
            }

            finish = () =>
            {
                if (over) return;
                over = true; accept = false;
                PaperVersusSetTurn(status, 0, "");
                VersusDropTurnArc(session, page, .2f);
                if (pill != null) { VersusEndThinking(session, pill, .1f, 0); pill = null; }
                if (preview != null) { Destroy(preview.gameObject); preview = null; }
                int result = board.Result;
                VersusCountDuel(key, save, board);
                totals = VersusTotals(key, save);
                int outcome = result == 3 ? 3 : vsBot ? (result == save.humanPlayer ? 1 : 2) : result;
                if (outcome == 3) AnalyticsDraw(id); else if (outcome == 1) AnalyticsWin(id); else AnalyticsLoss(id);
                log();
                float wait = .6f;
                if (result != 3)
                {
                    var cells = board.WinningCells;
                    var points = new Vector2[cells.Length];
                    for (int i = 0; i < cells.Length; i++) points[i] = new Vector2(colX(cells[i] % 7), rowY(cells[i] / 7));
                    Vector2 a, b; VersusLineEnds(points, out a, out b);
                    VersusWinLine(session, lineLayer, prefix + ".WinLine", a, b, 18, 30, .3f, .1f);
                    wait = .1f + .3f + .9f;
                }
                VersusAfter(session, wait, () => VersusRoundEnd(prefix, outcome, vsBot,
                    () => { VersusNextRound(key, save, board); ShowReferenceConnectFour(); AnalyticsNextLevel(id); }, () => BackToLobby(id)));
            };

            log();
            // Neutral slate page with the empty board for 0.6 s, then the first turn.
            if (MotionInstant) startTurn();
            else VersusAfter(session, .6f, startTurn);
        }

        // Disc falls from the spawn point (instantly at full size) with constant
        // acceleration ~3400 px/s^2 from ~280 px/s (6 rows in ~0.54 s), then
        // bounces back up (52 px for a 604 px fall, less for shorter falls) and
        // settles (recorded 4.387-5.30 s and 9.508 s).
        private void ConnectFourFall(int session, RectTransform disc, float x, float fromY, float toY, Action impact, Action settled)
        {
            if (MotionInstant)
            {
                if (disc != null) disc.anchoredPosition = new Vector2(x, -toY);
                if (impact != null) impact();
                if (settled != null) settled();
                return;
            }
            StartCoroutine(ConnectFourFallRoutine(session, disc, x, fromY, toY, impact, settled));
        }

        private IEnumerator ConnectFourFallRoutine(int session, RectTransform disc, float x, float fromY, float toY, Action impact, Action settled)
        {
            const float v0 = 280, gravity = 3400;
            float distance = Mathf.Max(0, toY - fromY);
            float fall = (-v0 + Mathf.Sqrt(v0 * v0 + 2 * gravity * distance)) / gravity;
            float time = 0;
            if (disc != null) disc.anchoredPosition = new Vector2(x, -fromY);
            while (time < fall)
            {
                yield return null;
                if (session != _screenSession || disc == null) yield break;
                time += Time.unscaledDeltaTime;
                float t = Mathf.Min(time, fall);
                disc.anchoredPosition = new Vector2(x, -(fromY + v0 * t + .5f * gravity * t * t));
            }
            disc.anchoredPosition = new Vector2(x, -toY);
            if (impact != null) impact();
            float ratio = distance / 604f, height = 52 * ratio * ratio * ratio;
            if (height > 3)
            {
                float span = .3f * Mathf.Sqrt(height / 52), bounce = 0;
                while (bounce < span)
                {
                    yield return null;
                    if (session != _screenSession || disc == null) yield break;
                    bounce += Time.unscaledDeltaTime;
                    disc.anchoredPosition = new Vector2(x, -(toY - height * Mathf.Sin(Mathf.PI * Mathf.Clamp01(bounce / span))));
                }
                disc.anchoredPosition = new Vector2(x, -toY);
                // Small settle after the bounce (1095 -> 1101 -> 1100).
                float settle = 0;
                while (settle < .08f)
                {
                    yield return null;
                    if (session != _screenSession || disc == null) yield break;
                    settle += Time.unscaledDeltaTime;
                    disc.anchoredPosition = new Vector2(x, -(toY + 1.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(settle / .08f))));
                }
                disc.anchoredPosition = new Vector2(x, -toY);
            }
            if (session == _screenSession && settled != null) settled();
        }

        // Independently drawn slab from the recorded measurements: white (tinted
        // at use) 726 x 688 units, top corners r 55, 8 px black outline, 42
        // transparent holes of 77 px with ~8 px black rings, slightly darker
        // inner line under the top outline. 1.5 texels per unit.
        private static Sprite ConnectFourSlab()
        {
            if (_c4Slab != null) return _c4Slab;
            const float k = 1.5f, width = 726, height = 688, radius = 55, outline = 8, left = -3;
            int tw = Mathf.CeilToInt(width * k), th = Mathf.CeilToInt(height * k);
            var pixels = new Color32[tw * th];
            for (int py = 0; py < th; py++)
                for (int px = 0; px < tw; px++)
                {
                    float ux = (px + .5f) / k, uy = (th - 1 - py + .5f) / k;   // slab units, y down from the top
                    float edge;
                    if (uy < radius && (ux < radius || ux > width - radius))
                    {
                        float ccx = ux < radius ? radius : width - radius;
                        edge = radius - Mathf.Sqrt((ux - ccx) * (ux - ccx) + (uy - radius) * (uy - radius));
                    }
                    else edge = Mathf.Min(Mathf.Min(ux, width - ux), Mathf.Min(uy, height - uy));
                    float alpha = Mathf.Clamp01(edge * k + .5f);
                    if (alpha <= 0) { pixels[py * tw + px] = new Color32(0, 0, 0, 0); continue; }
                    float value = Mathf.Clamp01((edge - outline) * k + .5f);
                    if (edge > outline && uy < 15) value *= .93f;
                    // Nearest hole.
                    float sx = ux + left;
                    int column = Mathf.Clamp(Mathf.RoundToInt((sx - 57) / C4Pitch), 0, 6);
                    int row = Mathf.Clamp(Mathf.RoundToInt((uy - 63) / C4RowPitch), 0, 5);
                    float hx = 57 + column * C4Pitch, hy = 63 + row * C4RowPitch;
                    float d = Mathf.Sqrt((sx - hx) * (sx - hx) + (uy - hy) * (uy - hy));
                    float hole = Mathf.Clamp01((38.5f - d) * k + .5f);
                    float ring = Mathf.Clamp01((46.5f - d) * k + .5f);
                    value *= 1 - ring;
                    alpha *= 1 - hole;
                    byte v = (byte)Mathf.RoundToInt(255 * value);
                    pixels[py * tw + px] = new Color32(v, v, v, (byte)Mathf.RoundToInt(255 * alpha));
                }
            var texture = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            texture.name = "Independent 4 in a Row slab"; texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels); texture.Apply(false, true);
            _c4Slab = Sprite.Create(texture, new Rect(0, 0, tw, th), new Vector2(.5f, .5f), 100);
            return _c4Slab;
        }
    }
}
