using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // SEA BATTLE (84_BATTLESHIP) reference screen, pass 2: layout, colours,
    // ship shapes, marks and timings follow the decoded APK scene
    // (UIReview/apk-ui-analysis-20261130/84_BATTLESHIP.md). Every graphic is
    // drawn here from code (no original sprite pixels); wording is our own.
    // [D] camera background #404A64; red (#DE8E6E) / blue (#3F7CAC) rounded
    //   panels 5.78 x 4.58 world units at y -2.78 / +2.78 (corner 0.2 u);
    //   boards 9 x 7, cell pitch 0.6 u at y -2.75 / +2.75; cell 92 % rounded
    //   square #00000072 (#000000D4 when hit); miss = dark X (#0000005E),
    //   hit = white ring disc over a black dot; sunk = gold 8-point stars
    //   (#FFBB00); ship silhouettes destroyer / submarine / cruiser /
    //   battleship / carrier (white art, dark outline, light-grey shade,
    //   tinted #FF5F57 / #00C2F0) at 85-96 % of their cells; cannon (coloured
    //   base disc with black ring, grey #505050 barrel) appears for a shot,
    //   aims in 0.1 s, cannonball flight 1.0 s growing to about twice its size
    //   mid-air; placement UI: dark top half, title, Random button
    //   (#44AB58 / lip #379F4C), red tray (#DE8E6E) with white 14 % ship slots
    //   in two rows, big green Save button, "bot placing" top half #3271B2;
    //   fleet icons per player, sunk icons #383838; timings 1.0 s pass, 0.1 s
    //   + 0.3 s background change, bot 0.75-1.5 s, 0.4 s per bot ship + 1.5 s,
    //   end reveal 0.6 opacity after 1.5 s, result after 6 s (tap skips).
    // [I] board-width limit on the camera fit, fleet icons in the middle band,
    //   the non-target panel dimmed while a player aims, fire / smoke and
    //   splash particles, page shake 3 / 10 px from the 0.03 / 0.1 shakes.
    public sealed partial class PocketArcadeApp
    {
        private SeaBattleRefGame _seaBattleRef;
        private const string SeaBattleRefKey = "seabattle.ref.v1.";
        // Paper look: wooden frame panels with a water inset, steel ships, white splash rings, orange hits.
        private static readonly Color SeaBattleCamera = new Color32(168, 156, 150, 255);        // dim target for the panel that is not aimed at
        private static readonly Color[] SeaBattlePanel = { new Color32(255, 228, 232, 255), new Color32(226, 238, 255, 255) };           // tint of the wooden panel sprite
        private static readonly Color SeaBattleWater = new Color32(62, 122, 176, 255);
        private static readonly Color SeaBattleTray = new Color32(104, 66, 46, 255);
        private static readonly Color SeaBattleCell = new Color(1, 1, 1, .07f);
        private static readonly Color SeaBattleHitCell = new Color(0, 0, 0, .22f);
        private static readonly Color SeaBattleMissMark = new Color(1, 1, 1, .9f);
        private static readonly Color[] SeaBattleShipColor = { new Color32(146, 160, 182, 255), new Color32(146, 160, 182, 255) };
        private static readonly Color SeaBattleValid = new Color32(118, 202, 62, 255);          // [D]
        private static readonly Color SeaBattleInvalid = new Color32(224, 68, 60, 255);         // [D]
        private static readonly Color SeaBattleSunk = new Color32(56, 56, 56, 255);             // [D] destroyed UI ship
        private static readonly Color SeaBattleStar = new Color32(255, 187, 0, 255);            // [D] HitStar #FFBB00
        private static Color SeaBattleGreen { get { return PaperAccent; } }
        private static Color SeaBattleGreenLip { get { return DiceKitDarker(PaperAccent, .78f); } }
        private static readonly Color SeaBattleBotPlacing = new Color32(18, 68, 122, 255);    // [D] BotPlacing #3271B2
        private const float SeaBattlePassDelay = 1f, SeaBattleBlendDelay = .1f, SeaBattleBlend = .3f, SeaBattleFlight = 1f, SeaBattleAim = .1f,
            SeaBattleBotPlaceShip = .4f, SeaBattleBotAfterPlace = 1.5f, SeaBattleEndReveal = 1.5f, SeaBattleEndDelay = 6f,
            SeaBattleOwnOpacity = .2f, SeaBattleEndOpacity = .6f;
        // [D] visual length / height of each ship graphic in cells (sprite size x 1.3 / 100 at the 2.6 u prefab cell).
        private static readonly float[] SeaBattleShipLength = { .85f, .95f, .93f, .935f, .94f };
        private static readonly float[] SeaBattleShipHeight = { .82f, .95f, .78f, .80f, .96f };

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceSeaBattleMode(bool vsBot) { SaveStore.SetInt(SeaBattleRefKey + "mode", vsBot ? 1 : 0); }

        private void ShowReferenceSeaBattle()
        {
            const string id = "84_BATTLESHIP";
            int tier = SeaBattleRefGame.ClampTier(ReferenceDifficultyFor(id));
            bool vsBot = SaveStore.GetInt(SeaBattleRefKey + "mode", 1) != 0;
            string key = SeaBattleRefKey + tier;
            var random = new System.Random(MotionInstant ? 84 : Environment.TickCount);
            var save = SaveStore.Load<SeaBattleRefSave>(key);
            if (save == null || save.version != 1) save = new SeaBattleRefSave { version = 1 };
            if (_seaBattleRef == null || _seaBattleRef.Tier != tier || _seaBattleRef.VsBot != vsBot)
            {
                _seaBattleRef = null;
                try { if (save.ships != null && save.vsBot == vsBot && save.tier == tier) _seaBattleRef = SeaBattleRefGame.FromSave(save); }
                catch (ArgumentException) { _seaBattleRef = null; }
            }
            if (_seaBattleRef == null || _seaBattleRef.IsOver)
            {
                _seaBattleRef = new SeaBattleRefGame(tier, vsBot, save.nextStarter, random);
                save.counted = false;
            }
            _seaBattleRef.WriteTo(save); SaveStore.Write(key, save);
            if (_seaBattleRef.Phase == SeaBattleRefGame.Placement) SeaBattlePlacement(_seaBattleRef, save, key, random);
            else SeaBattleBattle(_seaBattleRef, save, key, random);
        }

        // ---------------- shared geometry ----------------

        // Page pixels per world unit [D camera orthographic size 6 = 12 u tall], limited so the 5.4 u board fits the width [I].
        private float SeaBattleUnit { get { return Mathf.Min(720f / 5.4f, ReviewHeight / 12f); } }
        // Canvas 800 x 600 matched on height [D scaler]: canvas units -> page units.
        private float SeaBattleCanvas { get { return ReviewHeight / 600f; } }
        private Vector2 SeaBattleWorld(float wx, float wy) { return new Vector2(360 + wx * SeaBattleUnit, ReviewHeight / 2 - wy * SeaBattleUnit); }
        private static float SeaBattleBoardY(int board) { return board == 0 ? -2.75f : 2.75f; }
        private Vector2 SeaBattleCellCentre(int board, int cell)
        {
            int x = cell % SeaBattleRefGame.Width, y = cell / SeaBattleRefGame.Width;
            return SeaBattleWorld((x - 4) * .6f, SeaBattleBoardY(board) + (3 - y) * .6f);
        }

        // Rounded panel behind a board [D BackgroundRed / BackgroundBlue].
        private Image SeaBattlePanelImage(RectTransform parent, int board)
        {
            float u = SeaBattleUnit; var c = SeaBattleWorld(0, board == 0 ? -2.78f : 2.78f);
            var panel = Panel(parent, SeaBattlePanel[board]); panel.name = "SeaBattle.Panel." + board;
            PlaceCentered(panel, c.x - 5.78f * u / 2, c.y - 4.58f * u / 2, 5.78f * u, 4.58f * u);
            ReviewPlate(panel, SeaBattlePanel[board], .204f * u); panel.GetComponent<Image>().raycastTarget = false;
            panel.GetComponent<Image>().sprite = BoardPaperPlateSprite(0);
            // Water inset under the cells (decoration, child of the panel).
            var water = Panel(panel, SeaBattleWater); water.name = "SeaBattle.Water." + board;
            Place(water, .14f * u, .14f * u, 5.5f * u, 4.3f * u); ReviewPlate(water, SeaBattleWater, .1f * u); water.GetComponent<Image>().raycastTarget = false;
            return panel.GetComponent<Image>();
        }

        // One ship graphic centred on its cells; vertical ships turn 90 degrees.
        private RectTransform SeaBattleShip(Transform parent, string name, int type, bool vertical, float cell, Color tint, float alpha)
        {
            int size = SeaBattleRefGame.ShipSizes[type];
            var holder = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); holder.anchorMin = holder.anchorMax = new Vector2(0, 1); holder.pivot = new Vector2(0, 1);
            holder.sizeDelta = vertical ? new Vector2(cell, cell * size) : new Vector2(cell * size, cell);
            var g = new GameObject("Hull", typeof(RectTransform), typeof(CanvasRenderer), typeof(SeaBattleShipGraphic)).GetComponent<SeaBattleShipGraphic>();
            g.transform.SetParent(holder, false); g.raycastTarget = false; g.Type = type; g.color = new Color(tint.r, tint.g, tint.b, alpha);
            var r = g.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(cell * size * SeaBattleShipLength[type], cell * SeaBattleShipHeight[type]);
            if (vertical) r.localRotation = Quaternion.Euler(0, 0, -90);
            return holder;
        }

        private static void SeaBattleTint(RectTransform ship, Color tint, float alpha)
        {
            if (ship == null) return;
            foreach (var g in ship.GetComponentsInChildren<SeaBattleShipGraphic>()) g.color = new Color(tint.r, tint.g, tint.b, alpha);
        }

        // Rounded cell square at 92 % of the 0.6 u pitch [D Graphic 59.84 x 0.04 at 0.6 / 2.6].
        private Image SeaBattleCellImage(RectTransform parent, string name, Vector2 centre, Color color, Action tap)
        {
            float u = SeaBattleUnit, s = .552f * u;
            var b = ReviewButton(parent, name, "", color, () => { if (tap != null) tap(); }, centre.x - s / 2, centre.y - s / 2, s, s);
            b.transition = Selectable.Transition.None; ReviewPlate(b.GetComponent<RectTransform>(), color, .047f * u + 2);
            return b.image;
        }

        // ---------------- placement ----------------

        private void SeaBattlePlacement(SeaBattleRefGame game, SeaBattleRefSave save, string key, System.Random random)
        {
            int session = ++_screenSession;
            const string id = "84_BATTLESHIP";
            bool vsBot = game.VsBot;
            int p = game.IsReady(0) ? 1 : 0;   // the player placing now
            float H = ReviewHeight, u = SeaBattleUnit, k = SeaBattleCanvas, mid = H / 2, cell = .6f * u;
            var page = ReviewPage(PaperPage, "Reference.SeaBattle");
            BoardPaperBackdrop(page, "SeaBattle.PageColour");
            _back = () => BackToLobby(id);
            // [D] own board panel below the middle (placement ships of player 2 are turned 180 degrees in the APK;
            // here BLUE places on the same lower board after the pass card [I]).
            SeaBattlePanelImage(page, 0).color = SeaBattlePanel[p];
            PaperGameIconButton(page, "SeaBattle.Back", "PaperBack", 14, 106, 84, 40, PaperText, () => BackToLobby(id));
            // [D] TitleText at +232.8 and Descriptiontext at +172 canvas units above the middle.
            string who = vsBot ? "" : (p == 0 ? "RED: " : "BLUE: ");
            var title = ReviewText(page, Loc.T(who + "Position your fleet"), 130, mid - 232.8f * k - 40, 460, 80, Mathf.RoundToInt(23 * k), PaperText);
            title.alignment = TextAnchor.MiddleCenter; title.resizeTextForBestFit = true; title.resizeTextMinSize = 24; title.resizeTextMaxSize = Mathf.RoundToInt(23 * k);
            var hintLine = ReviewText(page, Loc.T(vsBot ? "Drag every ship onto your grid, tap a ship to turn it" : "Keep the screen hidden from your friend"),
                40, mid - 172f * k - 30, 640, 60, Mathf.RoundToInt(10.5f * k), PaperText2, false);
            hintLine.alignment = TextAnchor.MiddleCenter;

            Func<int, Vector2> cellCentre = c => SeaBattleCellCentre(0, c);
            Vector2 c0 = cellCentre(0);
            float boardX = c0.x - cell / 2, boardY = c0.y - cell / 2;
            float boardW = cell * SeaBattleRefGame.Width, boardH = cell * SeaBattleRefGame.Height;

            var boardLayer = new GameObject("SeaBattle.PlaceBoard", typeof(RectTransform)).GetComponent<RectTransform>();
            boardLayer.SetParent(page, false); Place(boardLayer, 0, 0, 720, H);
            var cells = new Image[SeaBattleRefGame.Cells];
            int selected = -1;
            Action redraw = null;
            Action<int> tapCell = null;
            for (int c = 0; c < SeaBattleRefGame.Cells; c++)
            {
                int at = c;
                cells[c] = SeaBattleCellImage(boardLayer, "SeaBattle.PlaceCell." + c, cellCentre(c), SeaBattleCell, () => { if (tapCell != null) tapCell(at); });
                cells[c].raycastTarget = false;
            }

            // [D] tray: red rounded panel 267.6 x 92.3 canvas units centred 40.1 above the middle,
            // white 14 % ship slots in two rows (destroyer, submarine, cruiser / battleship, carrier).
            float trayW = Mathf.Min(720, 267.6f * k), trayH = 92.3f * k, trayCY = mid - 40.1f * k;
            var tray = Panel(page, SeaBattleTray); tray.name = "SeaBattle.Tray"; tray.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(tray, 360 - trayW / 2, trayCY - trayH / 2, trayW, trayH); ReviewPlate(tray, SeaBattleTray, 6 * k);
            float trayCell = Mathf.Min(cell * .9f, 25.3f * k);   // [D] _standbySize 0.9 / tray row height 25.3
            Vector2[] slotCentre =
            {
                new Vector2(360 - 91.6f * k, trayCY - 20.9f * k), new Vector2(360 - 12.5f * k, trayCY - 20.9f * k), new Vector2(360 + 79.1f * k, trayCY - 20.9f * k),
                new Vector2(360 - 66.4f * k, trayCY + 17.8f * k), new Vector2(360 + 54.2f * k, trayCY + 17.8f * k),
            };
            // Slot order follows the APK rows: 0 destroyer, 1 submarine, 2 cruiser / 3 battleship, 4 carrier.
            for (int s = 0; s < SeaBattleRefGame.Ships; s++)
            {
                var ghost = SeaBattleShip(tray.parent, "SeaBattle.Slot." + s, s, false, trayCell, Color.white, 36 / 255f);
                int size = SeaBattleRefGame.ShipSizes[s];
                ghost.anchoredPosition = new Vector2(slotCentre[s].x - trayCell * size / 2, -(slotCentre[s].y - trayCell / 2));
            }
            Func<int, Vector2> traySlot = s => new Vector2(slotCentre[s].x - trayCell * SeaBattleRefGame.ShipSizes[s] / 2, slotCentre[s].y - trayCell / 2);

            var shipLayer = new GameObject("SeaBattle.Ships", typeof(RectTransform)).GetComponent<RectTransform>();
            shipLayer.SetParent(page, false); Place(shipLayer, 0, 0, 720, H);
            var shipRects = new RectTransform[SeaBattleRefGame.Ships];
            Button saveButton = null, randomButton = null;
            Func<string> state = () =>
            {
                int placed = 0; for (int s = 0; s < SeaBattleRefGame.Ships; s++) if (game.ShipPlaced(p, s)) placed++;
                return "phase=placement mode=" + (vsBot ? "bot" : "friend") + " tier=" + game.Tier + " player=" + (p == 0 ? "red" : "blue") + " placed=" + placed + "/5 selected=" + selected;
            };
            redraw = () =>
            {
                for (int i = shipLayer.childCount - 1; i >= 0; i--) Destroy(shipLayer.GetChild(i).gameObject);
                for (int c = 0; c < SeaBattleRefGame.Cells; c++) cells[c].color = SeaBattleCell;
                for (int s = 0; s < SeaBattleRefGame.Ships; s++)
                {
                    RectTransform r;
                    if (game.ShipPlaced(p, s))
                    {
                        r = SeaBattleShip(shipLayer, "SeaBattle.Ship." + s, s, game.ShipVertical(p, s), cell, SeaBattleShipColor[p], 1);
                        r.anchoredPosition = new Vector2(boardX + game.ShipX(p, s) * cell, -(boardY + game.ShipY(p, s) * cell));
                    }
                    else
                    {
                        r = SeaBattleShip(shipLayer, "SeaBattle.Ship." + s, s, false, trayCell, SeaBattleShipColor[p], 1);
                        var at = traySlot(s); r.anchoredPosition = new Vector2(at.x, -at.y);
                        if (s == selected)
                        {
                            var ring = Panel(r, new Color(1, 1, 1, .5f)); ring.GetComponent<Image>().raycastTarget = false; ring.SetAsFirstSibling();
                            int size = SeaBattleRefGame.ShipSizes[s];
                            Place(ring, -5, -5, trayCell * size + 10, trayCell + 10); ReviewPlate(ring, new Color(1, 1, 1, .5f), trayCell * .5f);
                        }
                    }
                    shipRects[s] = r;
                }
                bool all = game.AllPlaced(p);
                // [D] the tray is replaced by the big Save button once every ship is on the grid.
                tray.gameObject.SetActive(!all);
                for (int s = 0; s < SeaBattleRefGame.Ships; s++) { var slot = page.Find("SeaBattle.Slot." + s); if (slot != null) slot.gameObject.SetActive(!all); }
                if (saveButton != null) saveButton.transform.parent.gameObject.SetActive(all);
            };

            Func<Vector2, int> shipAt = pt =>
            {
                for (int s = SeaBattleRefGame.Ships - 1; s >= 0; s--)
                {
                    var r = shipRects[s]; if (r == null) continue;
                    Vector2 tl = new Vector2(r.anchoredPosition.x, -r.anchoredPosition.y);
                    float w = r.sizeDelta.x * r.localScale.x, h = r.sizeDelta.y * r.localScale.y;
                    if (pt.x >= tl.x - 6 && pt.x <= tl.x + w + 6 && pt.y >= tl.y - 6 && pt.y <= tl.y + h + 6) return s;
                }
                return -1;
            };
            Func<Vector2, int> cellAt = pt =>
            {
                int x = Mathf.FloorToInt((pt.x - boardX) / cell), y = Mathf.FloorToInt((pt.y - boardY) / cell);
                return x < 0 || y < 0 || x >= SeaBattleRefGame.Width || y >= SeaBattleRefGame.Height ? -1 : y * SeaBattleRefGame.Width + x;
            };
            Action changed = () => { game.WriteTo(save); SaveStore.Write(key, save); redraw(); Debug.Log("ReferenceSeaBattle " + state()); };

            tapCell = c =>
            {
                if (session != _screenSession || selected < 0) return;
                int x = c % SeaBattleRefGame.Width, y = c / SeaBattleRefGame.Width, s = selected;
                bool ok = game.Place(p, s, x, y, false) || game.Place(p, s, Mathf.Min(x, SeaBattleRefGame.Width - SeaBattleRefGame.ShipSizes[s]), y, false)
                    || game.Place(p, s, x, Mathf.Min(y, SeaBattleRefGame.Height - SeaBattleRefGame.ShipSizes[s]), true);
                if (ok) { selected = -1; Play(Sfx.Place); changed(); }
                else { Play(Sfx.Bad); if (!MotionInstant && shipRects[s] != null) UiMotion.Shake(shipRects[s]); }
            };

            // Drag input over the tray and the board.
            var inputLayer = Panel(page, new Color(0, 0, 0, 0)); inputLayer.name = "SeaBattle.PlaceInput";
            float inputTop = trayCY - trayH / 2 - 20;
            Place(inputLayer, 0, inputTop, 720, boardY + boardH + 16 - inputTop);
            var input = UiMotion.Ensure<VersusPointerInput>(inputLayer.gameObject); input.Space = page;
            int dragging = -1; bool moved = false; Vector2 grab = Vector2.zero, pressAt = Vector2.zero; bool fromTray = false;
            Action<int, int, int, bool> paintDrop = (s, x, y, vertical) =>
            {
                for (int c = 0; c < SeaBattleRefGame.Cells; c++) cells[c].color = SeaBattleCell;
                if (s < 0) return;
                bool valid = game.CanPlace(p, s, x, y, vertical);
                for (int n = 0; n < SeaBattleRefGame.ShipSizes[s]; n++)
                {
                    int cx = vertical ? x : x + n, cy = vertical ? y + n : y;
                    if (cx >= 0 && cy >= 0 && cx < SeaBattleRefGame.Width && cy < SeaBattleRefGame.Height)
                        cells[cy * SeaBattleRefGame.Width + cx].color = valid ? SeaBattleValid : SeaBattleInvalid;
                }
            };
            Func<int, int[]> dropCell = s =>
            {
                var r = shipRects[s];
                float left = r.anchoredPosition.x, top = -r.anchoredPosition.y;
                return new[] { Mathf.RoundToInt((left - boardX) / cell), Mathf.RoundToInt((top - boardY) / cell) };
            };
            input.Pressed = local =>
            {
                if (session != _screenSession) return;
                var pt = new Vector2(local.x, -local.y); pressAt = pt;
                int s = shipAt(pt); dragging = s; moved = false;
                if (s < 0) { int c = cellAt(pt); if (c >= 0 && tapCell != null) tapCell(c); return; }
                fromTray = !game.ShipPlaced(p, s);
                var r = shipRects[s]; grab = pt - new Vector2(r.anchoredPosition.x, -r.anchoredPosition.y);
                r.SetAsLastSibling();
            };
            input.Dragged = local =>
            {
                if (dragging < 0 || session != _screenSession) return;
                var pt = new Vector2(local.x, -local.y);
                if (!moved && (pt - pressAt).magnitude < 12) return;
                var r = shipRects[dragging];
                if (!moved)
                {
                    moved = true; Play(Sfx.Tap);
                    if (fromTray)
                    {
                        // [D] _scaleAnimationTime 0.2: grows from the tray size to the board size.
                        float grow = cell / trayCell; grab *= grow;
                        if (MotionInstant) r.localScale = Vector3.one * grow;
                        else { var rr = r; VersusAnimate(session, 0, .2f, t => { if (rr != null) rr.localScale = Vector3.one * Mathf.Lerp(1, grow, 1 - (1 - t) * (1 - t)); }, null); }
                    }
                }
                Vector2 tl = pt - grab; r.anchoredPosition = new Vector2(tl.x, -tl.y);
                bool vertical = !fromTray && game.ShipVertical(p, dragging);
                var drop = dropCell(dragging); paintDrop(dragging, drop[0], drop[1], vertical);
            };
            input.Released = local =>
            {
                if (dragging < 0 || session != _screenSession) return;
                int s = dragging; dragging = -1;
                if (!moved)
                {
                    if (!fromTray)
                    {
                        if (game.Rotate(p, s)) { Play(Sfx.Flip); changed(); }
                        else { Play(Sfx.Bad); if (!MotionInstant) UiMotion.Shake(shipRects[s]); }
                    }
                    else { selected = selected == s ? -1 : s; Play(Sfx.Tap); redraw(); Debug.Log("ReferenceSeaBattle " + state()); }
                    return;
                }
                bool vertical = !fromTray && game.ShipVertical(p, s);
                var drop = dropCell(s);
                int oldX = game.ShipX(p, s), oldY = game.ShipY(p, s); bool wasPlaced = game.ShipPlaced(p, s);
                if (wasPlaced) game.Remove(p, s);
                if (game.Place(p, s, drop[0], drop[1], vertical)) { selected = -1; Play(Sfx.Place); }
                else if (wasPlaced)
                {
                    var pt = new Vector2(local.x, -local.y);
                    if (cellAt(pt) < 0 && pt.y < boardY - cell * .5f) Play(Sfx.Tap);
                    else { game.Place(p, s, oldX, oldY, vertical); Play(Sfx.Bad); }
                }
                else Play(Sfx.Bad);
                changed();
            };

            // [D] Random: green lip button 120 x 45 x 0.8 canvas units at +118.7; Save: 120 x 45 x 1.3 at +50.
            float rw = 96 * k, rh = 36 * k;
            randomButton = SeaBattleLip(page, "SeaBattle.Random", "RANDOM", 360 - rw / 2, mid - 118.7f * k - rh / 2, rw, rh, Mathf.RoundToInt(13 * k), () =>
            {
                if (session != _screenSession) return;
                game.RandomPlace(p, random); selected = -1; Play(Sfx.Place); changed();
                // [D] auto placement: ships appear 0.15 s apart, 0.5 s each with an ease-out curve.
                if (!MotionInstant) for (int s = 0; s < shipRects.Length; s++) if (shipRects[s] != null) UiMotion.Pop(shipRects[s], .15f * s, .5f);
            });
            float sw = 156 * k, sh = 58.5f * k;
            saveButton = SeaBattleLip(page, "SeaBattle.Save", "SAVE", 360 - sw / 2, mid - 50 * k - sh / 2, sw, sh, Mathf.RoundToInt(20 * k), () =>
            {
                if (session != _screenSession || !game.Confirm(p)) return;
                Play(Sfx.Good);
                game.WriteTo(save); SaveStore.Write(key, save);
                Debug.Log("ReferenceSeaBattle saved player=" + (p == 0 ? "red" : "blue") + " phase=" + game.Phase);
                if (game.Phase == SeaBattleRefGame.Battle && vsBot)
                {
                    // [D] BotPlacing: blue #3271B2 top half; 0.4 s per ship, then 1.5 s.
                    var cover = Panel(page, SeaBattleBotPlacing); cover.name = "SeaBattle.BotPlacing"; cover.GetComponent<Image>().raycastTarget = true;
                    Place(cover, 0, 0, 720, mid);
                    var text = ReviewText(cover, Loc.T("The bot is hiding its ships"), 40, mid - 59f * k - 50, 640, 100, Mathf.RoundToInt(16 * k), Color.white); text.alignment = TextAnchor.MiddleCenter;
                    if (!MotionInstant) UiMotion.Fade(cover, .2f);
                    VersusAfter(session, SeaBattleBotPlaceShip * SeaBattleRefGame.Ships + SeaBattleBotAfterPlace, () => { if (session == _screenSession) SeaBattleBattle(game, save, key, random); });
                }
                else if (game.Phase == SeaBattleRefGame.Battle) SeaBattlePassCard(session, page, "Both fleets are ready", game.Starter == 0 ? "RED fires first." : "BLUE fires first.", () => SeaBattleBattle(game, save, key, random));
                else SeaBattlePassCard(session, page, "Pass the phone to BLUE", "No peeking at the red fleet!", () => SeaBattlePlacement(game, save, key, random));
            });
            redraw();
            Debug.Log("ReferenceSeaBattle enter " + state());
        }

        // Green rounded button with a darker lip [D Bottone Green #44AB58 / #379F4C, 1.5 u lift], in its own holder.
        private Button SeaBattleLip(RectTransform parent, string name, string text, float x, float y, float w, float h, int fontSize, Action action)
        {
            var holder = new GameObject(name + ".Holder", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); Place(holder, x, y, w, h + 4);
            var lip = Panel(holder, SeaBattleGreenLip); lip.GetComponent<Image>().raycastTarget = false; Place(lip, 0, 4, w, h); ReviewPlate(lip, SeaBattleGreenLip, h / 2);
            var b = ReviewButton(holder, name, "", SeaBattleGreen, action, 0, 0, w, h); ReviewPlate(b.GetComponent<RectTransform>(), SeaBattleGreen, h / 2);
            var label = b.GetComponentInChildren<Text>(); label.text = Loc.T(text); label.color = Color.white; label.fontSize = fontSize;
            if (Art.ReferenceMenuFont != null) label.font = Art.ReferenceMenuFont;
            return b;
        }

        // Full-screen pass card [D PlayerFinished #325873 / 1stPlayerMessage]; own wording.
        private void SeaBattlePassCard(int session, RectTransform page, string heading, string body, Action next)
        {
            var cover = Panel(page, new Color32(50, 88, 115, 255)); cover.name = "SeaBattle.PassCard"; Stretch(cover); cover.GetComponent<Image>().raycastTarget = true;
            float H = ReviewHeight;
            var t = ReviewText(cover, Loc.T(heading), 40, H / 2 - 170, 640, 120, 54, Color.white); t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 28; t.resizeTextMaxSize = 54;
            var b = ReviewText(cover, Loc.T(body), 40, H / 2 - 40, 640, 80, 30, new Color(1, 1, 1, .85f), false); b.alignment = TextAnchor.MiddleCenter;
            SeaBattleLip(cover, "SeaBattle.Continue", "READY", 210, H / 2 + 80, 300, 104, 40, () => { if (session == _screenSession) next(); });
            if (!MotionInstant) UiMotion.Fade(cover, .2f);
        }

        // ---------------- battle ----------------

        private void SeaBattleBattle(SeaBattleRefGame game, SeaBattleRefSave save, string key, System.Random random)
        {
            int session = ++_screenSession;
            const string id = "84_BATTLESHIP";
            bool vsBot = game.VsBot;
            float H = ReviewHeight, u = SeaBattleUnit, k = SeaBattleCanvas, mid = H / 2, cell = .6f * u;
            var page = ReviewPage(PaperPage, "Reference.SeaBattle");
            BoardPaperBackdrop(page, "SeaBattle.PageColour");
            Action leave = () => BackToLobby(id);
            _back = () => VersusConfirm("SeaBattle", "Leave the battle?", "Your battle is saved for later.", leave);
            var field = new GameObject("SeaBattle.Field", typeof(RectTransform)).GetComponent<RectTransform>();
            field.SetParent(page, false); Place(field, 0, 0, 720, H);
            var panels = new[] { SeaBattlePanelImage(field, 0), SeaBattlePanelImage(field, 1) };

            var cellImg = new Image[2][]; var marks = new RectTransform[2][];
            var fleetIcons = new RectTransform[2][];
            var shipViews = new RectTransform[2][];
            Action<int, int> fire = null;
            bool inputOpen = false;
            Func<int, int, Vector2> centre = (b, c) => SeaBattleCellCentre(b, c);
            for (int b = 0; b < 2; b++)
            {
                cellImg[b] = new Image[SeaBattleRefGame.Cells]; marks[b] = new RectTransform[SeaBattleRefGame.Cells];
                shipViews[b] = new RectTransform[SeaBattleRefGame.Ships]; fleetIcons[b] = new RectTransform[SeaBattleRefGame.Ships];
                for (int c = 0; c < SeaBattleRefGame.Cells; c++)
                {
                    int board = b, at = c;
                    // Board 1 is fired at by RED (named Cell), board 0 by BLUE / the bot (OwnCell).
                    cellImg[b][c] = SeaBattleCellImage(field, (b == 1 ? "SeaBattle.Cell." : "SeaBattle.OwnCell.") + c, centre(b, c), SeaBattleCell,
                        () => { if (fire != null && inputOpen) fire(board, at); });
                }
            }
            var shipLayer = new GameObject("SeaBattle.ShipViews", typeof(RectTransform)).GetComponent<RectTransform>();
            shipLayer.SetParent(field, false); Place(shipLayer, 0, 0, 720, H);
            var markLayer = new GameObject("SeaBattle.Marks", typeof(RectTransform)).GetComponent<RectTransform>();
            markLayer.SetParent(field, false); Place(markLayer, 0, 0, 720, H);
            // Fleet status [D UIGameplayPlayerContainer ship icons] in the middle band [I position], fitted to 532 px.
            float bandTop = mid - .49f * u, bandBottom = mid + .49f * u;
            float aspectSum = 0; float[] aspect = { 340f / 164, 571f / 190, 559f / 156, 748f / 160, 938f / 192 };
            foreach (float a in aspect) aspectSum += a;
            float iconH = Mathf.Min((bandBottom - bandTop) / 2 - 10, (Mathf.Min(720, 198 * k) - 4 * 10) / aspectSum);
            for (int b = 0; b < 2; b++)
            {
                float total = aspectSum * iconH + 40, ix = 360 - total / 2;
                float iy = b == 1 ? mid - 8 - iconH : mid + 8;
                for (int s = 0; s < SeaBattleRefGame.Ships; s++)
                {
                    float w = aspect[s] * iconH;
                    var icon = new GameObject("SeaBattle.Fleet." + b + "." + s, typeof(RectTransform), typeof(CanvasRenderer), typeof(SeaBattleShipGraphic)).GetComponent<SeaBattleShipGraphic>();
                    icon.transform.SetParent(field, false); icon.raycastTarget = false; icon.Type = s; icon.color = SeaBattleShipColor[b];
                    Place(icon.rectTransform, ix, iy, w, iconH); ix += w + 10;
                    fleetIcons[b][s] = icon.rectTransform;
                }
            }
            Text[] scores;
            if (vsBot)
            {
                scores = BoardPaperBar(page, "SeaBattle",
                    () => VersusConfirm("SeaBattle", "Leave the battle?", "Your battle is saved for later.", leave), null,
                    Loc.T("YOU"), save.youWins.ToString(), null, null, Loc.T("BOT"), save.botWins.ToString(),
                    Mathf.Max(8f, ReviewHeight / 2 - 5.07f * SeaBattleUnit - 100f));
            }
            else scores = VersusFriendHud(page, "SeaBattle", 1, 1, save.redWins, save.blueWins,
                () => VersusConfirm("SeaBattle", "Leave the battle?", "Your battle is saved for later.", leave));
            if (!vsBot) BoardPaperFriendSwatches(page, "SeaBattle", 1, VersusArcCoral, VersusArcBlue);
            var fx = new GameObject("SeaBattle.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            fx.SetParent(page, false); Place(fx, 0, 0, 720, H);

            Action<int, int> drawMark = (b, c) =>
            {
                int v = game.ShotAt(b, c);
                if (marks[b][c] != null) { Destroy(marks[b][c].gameObject); marks[b][c] = null; }
                cellImg[b][c].color = v == SeaBattleRefGame.Hit ? SeaBattleHitCell : SeaBattleCell;
                if (v == SeaBattleRefGame.None) return;
                var ctr = centre(b, c);
                var holder = new GameObject("SeaBattle.Mark." + b + "." + c, typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(markLayer, false); PlaceCentered(holder, ctr.x - cell / 2, ctr.y - cell / 2, cell, cell);
                if (v == SeaBattleRefGame.Miss)
                {
                    // [D] dark X of three bars (0.35 u long diagonal, 0.1 u thick).
                    for (int i = 0; i < 2; i++)
                    {
                        var bar = Panel(holder, SeaBattleMissMark); bar.GetComponent<Image>().raycastTarget = false;
                        float len = .35f * u, th = .1f * u;
                        PlaceCentered(bar, cell / 2 - len / 2, cell / 2 - th / 2, len, th); ReviewPlate(bar, SeaBattleMissMark, th / 2);
                        bar.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45 : -45);
                    }
                }
                else
                {
                    // [D] black dot under a white ring disc (Snake_Corpo look), 0.33 u.
                    float d = .33f * u;
                    var dot = Panel(holder, new Color32(226, 92, 36, 255)); dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(dot, cell / 2 - d / 2, cell / 2 - d / 2, d, d);
                    var ring = Panel(holder, new Color32(255, 196, 70, 255)); ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(ring, cell / 2 - d * .5f, cell / 2 - d * .5f, d, d);
                    var white = Panel(holder, new Color32(255, 238, 170, 255)); white.GetComponent<Image>().sprite = ReviewDisc(); white.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(white, cell / 2 - d * .41f, cell / 2 - d * .41f, d * .82f, d * .82f);
                }
                marks[b][c] = holder;
            };
            Action<int, int, float, Color> showShip = (b, s, alpha, tint) =>
            {
                if (shipViews[b][s] != null) Destroy(shipViews[b][s].gameObject);
                Vector2 first = centre(b, game.ShipCell(b, s, 0));
                var r = SeaBattleShip(shipLayer, "SeaBattle.ShipView." + b + "." + s, s, game.ShipVertical(b, s), cell, tint, alpha);
                r.anchoredPosition = new Vector2(first.x - cell / 2, -(first.y - cell / 2));
                shipViews[b][s] = r;
            };
            Action paintFleets = () =>
            {
                for (int b = 0; b < 2; b++)
                    for (int s = 0; s < SeaBattleRefGame.Ships; s++)
                    {
                        bool sunk = game.IsSunk(b, s);
                        var icon = fleetIcons[b][s].GetComponent<SeaBattleShipGraphic>(); icon.color = sunk ? SeaBattleSunk : SeaBattleShipColor[b];
                        if (sunk) showShip(b, s, 1, SeaBattleShipColor[b]);
                        else if (vsBot && b == 0) showShip(b, s, SeaBattleOwnOpacity, SeaBattleShipColor[0]);
                    }
            };
            for (int b = 0; b < 2; b++) for (int c = 0; c < SeaBattleRefGame.Cells; c++) drawMark(b, c);
            paintFleets();

            Func<string> state = () => "phase=" + (game.IsOver ? "over" : "battle") + " mode=" + (vsBot ? "bot" : "friend") + " tier=" + game.Tier
                + " turn=" + (game.IsOver ? "over" : vsBot ? (game.Current == 0 ? "you" : "bot") : (game.Current == 0 ? "red" : "blue"))
                + " shipsRed=" + game.ShipsLeft(0) + " shipsBlue=" + game.ShipsLeft(1) + " shots=" + game.ShotsFired + " hits=" + game.HitsMade + " winner=" + game.Winner;

            // [I] the panel being aimed at keeps its colour, the shooter's own panel dims (0.1 s delay, 0.3 s fade [D timings]).
            Action<bool> paintTurn = instant =>
            {
                int target = 1 - game.Current;
                for (int b = 0; b < 2; b++)
                {
                    Color to = b == target || game.IsOver ? SeaBattlePanel[b] : Color.Lerp(SeaBattlePanel[b], SeaBattleCamera, .45f);
                    if (instant || MotionInstant) panels[b].color = to; else VersusBlend(session, panels[b], to, SeaBattleBlend, SeaBattleBlendDelay);
                }
            };
            paintTurn(true);

            Action beginTurn = null, finish = null;
            Action<int> shake = px =>
            {
                if (MotionInstant || px <= 0) return;
                VersusAnimate(session, 0, .25f, t => { if (field != null) field.anchoredPosition = new Vector2(Mathf.Sin(t * 60) * px * (1 - t), Mathf.Cos(t * 47) * px * .5f * (1 - t)); },
                    () => { if (field != null) field.anchoredPosition = Vector2.zero; });
            };
            Action<Vector2, Color, int, float, float> particles = (at, tint, count, speed, rise) =>
            {
                if (MotionInstant) return;
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2 / count + UnityEngine.Random.value * .5f, sz = cell * (.12f + UnityEngine.Random.value * .12f);
                    var dot = NutsFxImage(fx, ReviewDisc(), tint, at.x, at.y, sz, sz);
                    var p = dot.gameObject.AddComponent<NutsFxParticle>();
                    p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * (.5f + UnityEngine.Random.value) + new Vector2(0, rise);
                    p.Gravity = rise > 0 ? -rise * .5f : cell * 4; p.Life = .55f + UnityEngine.Random.value * .3f; p.FadeIn = .02f; p.FadeOut = .3f; p.Grow = rise > 0 ? 1.2f : 0;
                }
            };
            Action<int, int, SeaBattleRefShot> landed = (b, c, shot) =>
            {
                drawMark(b, c);
                var ctr = centre(b, c);
                if (shot.Result == SeaBattleRefGame.Miss)
                {
                    Play(Sfx.Place); shake(3);
                    if (!MotionInstant)
                    {
                        // splash: white ring growing out of the water [I], water droplets
                        var splash = NutsFxImage(fx, ReviewDisc(), new Color(1, 1, 1, .7f), ctr.x, ctr.y, cell * .3f, cell * .3f);
                        VersusAnimate(session, 0, .45f, t => { if (splash != null) { splash.sizeDelta = Vector2.one * cell * (.3f + t * 1.1f); splash.GetComponent<Image>().color = new Color(1, 1, 1, .7f * (1 - t)); } },
                            () => { if (splash != null) Destroy(splash.gameObject); });
                        particles(ctr, new Color32(200, 232, 255, 255), 7, cell * 2.2f, 0);
                        if (marks[b][c] != null) UiMotion.Pop(marks[b][c], 0, .2f);
                    }
                }
                else
                {
                    Play(shot.Result == SeaBattleRefGame.Sunk ? Sfx.Win : Sfx.Pop); shake(10);
                    particles(ctr, new Color32(255, 150, 40, 255), 10, cell * 2.6f, 0);       // fire burst [I]
                    particles(ctr, new Color(.25f, .25f, .28f, .7f), 5, cell * .4f, cell * 1.6f); // smoke [I]
                    if (marks[b][c] != null && !MotionInstant) UiMotion.Pop(marks[b][c], 0, .25f);
                    if (shot.Result == SeaBattleRefGame.Sunk)
                    {
                        paintFleets();
                        if (shipViews[b][shot.Ship] != null && !MotionInstant) UiMotion.Fade(shipViews[b][shot.Ship], .3f);
                        if (fleetIcons[b][shot.Ship] != null && !MotionInstant) UiMotion.Pulse(fleetIcons[b][shot.Ship]);
                        // [D] gold 8-point star (0.98 u) on every cell of the sunk ship [I pop / fade timing].
                        for (int n = 0; n < SeaBattleRefGame.ShipSizes[shot.Ship]; n++)
                        {
                            var sc = centre(b, game.ShipCell(b, shot.Ship, n));
                            var star = new GameObject("SeaBattle.SinkStar", typeof(RectTransform), typeof(CanvasRenderer), typeof(SeaBattleShipGraphic)).GetComponent<SeaBattleShipGraphic>();
                            star.transform.SetParent(fx, false); star.Type = SeaBattleShipGraphic.Star; star.color = SeaBattleStar; star.raycastTarget = false;
                            PlaceCentered(star.rectTransform, sc.x - .49f * u, sc.y - .49f * u, .98f * u, .98f * u);
                            if (MotionInstant) { Destroy(star.gameObject); continue; }
                            var st = star; float delay = n * .08f;
                            st.rectTransform.localScale = Vector3.zero;
                            VersusAnimate(session, delay, .7f, t =>
                            {
                                if (st == null) return;
                                float grow = t < .3f ? UiMotion.EaseOutBounce(t / .3f) : 1;
                                st.rectTransform.localScale = Vector3.one * grow * .8f;
                                st.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 60);
                                st.color = new Color(SeaBattleStar.r, SeaBattleStar.g, SeaBattleStar.b, t < .6f ? 1 : 1 - (t - .6f) / .4f);
                            }, () => { if (st != null) Destroy(st.gameObject); });
                        }
                        ShellToast(page, b == 1 ? (vsBot ? "You sank a ship!" : "RED sank a ship!") : (vsBot ? "The bot sank one of your ships" : "BLUE sank a ship!"), "sank", .9f);
                    }
                }
            };

            // Cannon [D BattleshipCanon]: coloured base, black ring, grey barrel; aims in 0.1 s.
            Func<int, RectTransform> makeCannon = shooter =>
            {
                var at = SeaBattleWorld(0, shooter == 0 ? -4f : 4f);
                float s = .8f * u;                     // Canon_player scale 0.8 (world units per local unit)
                var holder = new GameObject("SeaBattle.Cannon", typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(fx, false); holder.anchorMin = holder.anchorMax = new Vector2(0, 1); holder.pivot = new Vector2(.5f, .5f);
                holder.anchoredPosition = new Vector2(at.x, -at.y); holder.sizeDelta = new Vector2(2.6f * s, 2.6f * s);
                Func<Color, float, float, float, float, RectTransform> disc = (tint, x, y, w, h) =>
                {
                    var d = Panel(holder, tint); d.GetComponent<Image>().raycastTarget = false; d.anchorMin = d.anchorMax = new Vector2(.5f, .5f); d.pivot = new Vector2(.5f, .5f);
                    d.anchoredPosition = new Vector2(x * s, y * s); d.sizeDelta = new Vector2(w * s, h * s); ReviewPlate(d, tint, Mathf.Min(w, h) * s / 2);
                    return d;
                };
                disc(new Color(0, 0, 0, .129f), shooter == 0 ? .35f : -.32f, shooter == 0 ? -.32f : .15f, 2.56f, 2.56f);   // shadow
                disc(Color.black, 0, 0, 2.56f, 2.56f);                                   // outline ring
                disc(SeaBattleShipColor[shooter], 0, 0, 2.01f, 2.01f);                   // base
                disc(new Color(0, 0, 0, .239f), 0, 0, 2.01f, 2.01f);                     // base shade
                var barrel = new GameObject("Barrel", typeof(RectTransform)).GetComponent<RectTransform>();
                barrel.SetParent(holder, false); barrel.anchorMin = barrel.anchorMax = new Vector2(.5f, .5f); barrel.pivot = new Vector2(.5f, .5f);
                barrel.anchoredPosition = Vector2.zero; barrel.sizeDelta = Vector2.one;
                Func<Color, float, float, float, float, RectTransform> part = (tint, x, y, w, h) =>
                {
                    var d = Panel(barrel, tint); d.GetComponent<Image>().raycastTarget = false; d.anchorMin = d.anchorMax = new Vector2(.5f, .5f); d.pivot = new Vector2(.5f, .5f);
                    d.anchoredPosition = new Vector2(x * s, y * s); d.sizeDelta = new Vector2(w * s, h * s); ReviewPlate(d, tint, Mathf.Min(w, h) * s / 2);
                    return d;
                };
                part(Color.black, 0, .5f - .032f, 1.47f, 2.54f);                          // body outline
                part(new Color32(80, 80, 80, 255), 0, .5f - .041f, 1.1f, 2.12f);         // body #505050
                part(Color.black, 0, 1.25f, 1.5f, 1f);                                    // mouth outline
                part(new Color32(80, 80, 80, 255), 0, 1.25f, 1.1f, .65f);                 // mouth
                part(Color.black, 0, 1.25f - .351f * .65f, .9f, .55f);                    // hole
                part(new Color(1, 1, 1, .282f), shooter == 0 ? -.263f : .262f, .5f - .247f, .29f, .67f);   // highlight
                holder.localRotation = Quaternion.Euler(0, 0, shooter == 0 ? 0 : 180);
                return holder;
            };

            fire = (b, c) =>
            {
                if (session != _screenSession || game.IsOver || b != 1 - game.Current || !game.CanFire(c)) return;
                inputOpen = false; VersusDropTurnArc(session, page, .2f);
                int shooter = game.Current;
                var shot = game.Fire(c);
                game.WriteTo(save); SaveStore.Write(key, save);
                Debug.Log("ReferenceSeaBattle fire board=" + b + " cell=" + c + " result=" + (shot.Result == 1 ? "miss" : shot.Result == 2 ? "hit" : "sunk") + " " + state());
                var ctr = centre(b, c);
                Action after = () =>
                {
                    if (session != _screenSession) return;
                    landed(b, c, shot);
                    if (shot.GameOver) { VersusAfter(session, .4f, finish); return; }
                    if (shot.TurnPasses)
                    {
                        VersusAfter(session, SeaBattlePassDelay, () =>
                        {
                            if (session != _screenSession) return;
                            paintTurn(false);
                            VersusAfter(session, SeaBattleBlendDelay + SeaBattleBlend, beginTurn);
                        });
                    }
                    else VersusAfter(session, .35f, () => { if (session == _screenSession) { if (game.IsBotTurn) beginTurn(); else inputOpen = true; } });
                };
                if (MotionInstant) { after(); return; }
                // [D] cannon appears, aims (0.1 s), fires a cannonball that flies 1.0 s and swells to ~2x mid-air.
                var cannon = makeCannon(shooter);
                var muzzleWorld = SeaBattleWorld(0, shooter == 0 ? -4f : 4f);
                Vector2 dir = ctr - muzzleWorld; float aim = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg - 90;
                float from = shooter == 0 ? 0 : 180;
                cannon.localScale = Vector3.zero;
                Play(Sfx.Tap);
                VersusAnimate(session, 0, .15f, t => { if (cannon != null) cannon.localScale = Vector3.one * (1 - (1 - t) * (1 - t)); }, null);
                VersusAnimate(session, .15f, SeaBattleAim, t => { if (cannon != null) cannon.localRotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(from, aim, t)); }, () =>
                {
                    if (session != _screenSession) return;
                    Play(Sfx.Pop);
                    Vector2 start = muzzleWorld + dir.normalized * 1.3f * .8f * u;
                    particles(start, new Color(1, 1, 1, .8f), 6, cell * 1.5f, 0);             // shoot puff
                    if (cannon != null) UiMotion.Pulse(cannon);
                    float ball = .3f * u;
                    var cb = NutsFxImage(fx, ReviewDisc(), new Color32(40, 44, 52, 255), start.x, start.y, ball, ball);
                    var hi = Panel(cb, new Color(1, 1, 1, .35f)); hi.GetComponent<Image>().sprite = ReviewDisc(); hi.GetComponent<Image>().raycastTarget = false;
                    Place(hi, ball * .2f, ball * .15f, ball * .3f, ball * .3f);
                    VersusAnimate(session, 0, SeaBattleFlight, t =>
                    {
                        if (cb == null) return;
                        var pos = Vector2.Lerp(start, ctr, t);
                        cb.anchoredPosition = new Vector2(pos.x, -pos.y);
                        // [D] _canonballSizeCurve: 1 -> ~2 -> 1 (Hermite slopes 3.1 / -5.4)
                        float t2 = t * t, t3 = t2 * t;
                        float size = (2 * t3 - 3 * t2 + 1) + (t3 - 2 * t2 + t) * 3.097f + (-2 * t3 + 3 * t2) + (t3 - t2) * -5.387f;
                        cb.localScale = Vector3.one * size;
                    }, () =>
                    {
                        if (cb != null) Destroy(cb.gameObject);
                        if (cannon != null) VersusAnimate(session, 0, .15f, t => { if (cannon != null) cannon.localScale = Vector3.one * (1 - t); }, () => { if (cannon != null) Destroy(cannon.gameObject); });
                        after();
                    });
                });
            };

            beginTurn = () =>
            {
                if (session != _screenSession || game.IsOver) return;
                Debug.Log("ReferenceSeaBattle turn " + state());
                if (game.IsBotTurn)
                {
                    float think = .75f + (float)random.NextDouble() * .75f;   // [D] _botPlayTime 0.75-1.5 s
                    int target = game.BotTarget(random);
                    var ctr = centre(0, target);
                    RectTransform cross = null;
                    if (!MotionInstant)
                    {
                        // [D] Crosshair: white ring (BordoCircle, 0.64 u) and thin white lines (0.92 u x 0.035 u).
                        float d = .64f * u, line = .92f * u, th = Mathf.Max(3, .035f * u);
                        cross = NutsFxImage(fx, ReviewDisc(), new Color(1, 1, 1, 0), ctr.x, ctr.y, line, line);
                        var ring = new GameObject("Ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(HangStrokeGraphic)).GetComponent<HangStrokeGraphic>();
                        ring.transform.SetParent(cross, false); ring.raycastTarget = false; ring.color = Color.white; Stretch(ring.rectTransform);
                        ring.Ring = true; ring.Center = new Vector2(line / 2, line / 2); ring.Radius = d / 2 - th; ring.Width = th * 1.6f;
                        var v = Panel(cross, Color.white); v.GetComponent<Image>().raycastTarget = false; Place(v, line / 2 - th / 2, 0, th, line);
                        var hl = Panel(cross, Color.white); hl.GetComponent<Image>().raycastTarget = false; Place(hl, 0, line / 2 - th / 2, line, th);
                        UiMotion.Pop(cross, 0, .2f);
                    }
                    VersusAfter(session, MotionInstant ? 0 : think, () =>
                    {
                        if (cross != null) Destroy(cross.gameObject);
                        if (session == _screenSession && game.IsBotTurn) fire(0, target);
                    });
                    return;
                }
                inputOpen = true;
                bool top = !vsBot && game.Current == 1;
                VersusYourTurn(session, page, game.Current == 0 ? VersusArcCoral : VersusArcBlue, .2f, top);
            };

            finish = () =>
            {
                if (session != _screenSession || !game.IsOver) return;
                inputOpen = false; VersusDropTurnArc(session, page, 0); paintTurn(false);
                int outcome = game.Winner == 0 ? 1 : 2;
                if (outcome == 1) AnalyticsWin(id); else AnalyticsLoss(id);
                if (!save.counted)
                {
                    if (vsBot) { if (outcome == 1) save.youWins++; else save.botWins++; }
                    else { if (outcome == 1) save.redWins++; else save.blueWins++; }
                    save.nextStarter = 1 - game.Starter; save.counted = true;
                    game.WriteTo(save); SaveStore.Write(key, save);
                }
                scores[0].text = (vsBot ? save.youWins : save.redWins).ToString(); scores[1].text = (vsBot ? save.botWins : save.blueWins).ToString();
                Debug.Log("ReferenceSeaBattle end outcome=" + outcome + " " + state());
                Action playAgain = () => { _seaBattleRef = null; ShowReferenceSeaBattle(); AnalyticsNextLevel(id); };
                bool shown = false;
                Action result = () =>
                {
                    if (shown || session != _screenSession) return; shown = true;
                    VersusRoundEnd("SeaBattle", outcome, vsBot, playAgain, () => BackToLobby(id));
                };
                // [D] every ship shown at 0.6 opacity after 1.5 s; result after 6 s (tap skips).
                VersusAfter(session, MotionInstant ? 0 : SeaBattleEndReveal, () =>
                {
                    if (session != _screenSession) return;
                    for (int b = 0; b < 2; b++)
                        for (int s = 0; s < SeaBattleRefGame.Ships; s++)
                            if (!game.IsSunk(b, s)) { showShip(b, s, SeaBattleEndOpacity, SeaBattleShipColor[b]); if (!MotionInstant) UiMotion.Fade(shipViews[b][s], .3f); }
                    var skip = ReviewButton(page, "SeaBattle.SkipEnd", "", new Color(0, 0, 0, 0), result, 0, 0, 720, H);
                    skip.transition = Selectable.Transition.None;
                });
                VersusAfter(session, MotionInstant ? 0 : SeaBattleEndDelay, result);
            };

            Debug.Log("ReferenceSeaBattle enter " + state());
            if (game.IsOver) finish();
            else VersusAfter(session, .45f, beginTurn);
        }

        // Independent ship silhouettes in the APK's flat style (white body, dark
        // outline, light-grey lower shade) tinted by color; Type 5 = 8-point star.
        private sealed class SeaBattleShipGraphic : MaskableGraphic
        {
            public const int Star = 5;
            public int Type;

            private static Vector2[] RoundRect(float x0, float y0, float x1, float y1, float r, int seg)
            {
                r = Mathf.Min(r, (x1 - x0) / 2, (y1 - y0) / 2);
                var pts = new List<Vector2>();
                Vector2[] c = { new Vector2(x1 - r, y1 - r), new Vector2(x0 + r, y1 - r), new Vector2(x0 + r, y0 + r), new Vector2(x1 - r, y0 + r) };
                for (int q = 0; q < 4; q++)
                    for (int i = 0; i <= seg; i++)
                    {
                        float a = (q * 90 + i * 90f / seg) * Mathf.Deg2Rad;
                        pts.Add(c[q] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                    }
                return pts.ToArray();
            }

            private static Vector2[] Circle(float cx, float cy, float r, int seg)
            {
                var p = new Vector2[seg];
                for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2 / seg; p[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r); }
                return p;
            }

            private static Vector2[] Expand(Vector2[] poly, float d)
            {
                int n = poly.Length; var outp = new Vector2[n];
                float area = 0; for (int i = 0; i < n; i++) { var a = poly[i]; var b = poly[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
                float sign = area >= 0 ? 1 : -1;
                for (int i = 0; i < n; i++)
                {
                    Vector2 p0 = poly[(i + n - 1) % n], p1 = poly[i], p2 = poly[(i + 1) % n];
                    Vector2 e1 = (p1 - p0).normalized, e2 = (p2 - p1).normalized;
                    Vector2 n1 = new Vector2(e1.y, -e1.x) * sign, n2 = new Vector2(e2.y, -e2.x) * sign;
                    Vector2 m = (n1 + n2); if (m.sqrMagnitude < 1e-6f) m = n1; m.Normalize();
                    outp[i] = p1 + m * d / Mathf.Max(.4f, Vector2.Dot(m, n1));
                }
                return outp;
            }

            // Keeps the part of a convex polygon below y = limit.
            private static Vector2[] ClipBelow(Vector2[] poly, float limit)
            {
                var res = new List<Vector2>();
                for (int i = 0; i < poly.Length; i++)
                {
                    Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                    bool ina = a.y <= limit, inb = b.y <= limit;
                    if (ina) res.Add(a);
                    if (ina != inb) { float t = (limit - a.y) / (b.y - a.y); res.Add(Vector2.Lerp(a, b, t)); }
                }
                return res.ToArray();
            }

            private void Fill(VertexHelper vh, Vector2[] poly, Color c)
            {
                if (poly == null || poly.Length < 3) return;
                var r = rectTransform.rect; int start = vh.currentVertCount;
                Vector2 centre = Vector2.zero; foreach (var p in poly) centre += p; centre /= poly.Length;
                vh.AddVert(new Vector2(r.xMin + centre.x, r.yMin + centre.y), c, Vector2.zero);
                for (int i = 0; i < poly.Length; i++) vh.AddVert(new Vector2(r.xMin + poly[i].x, r.yMin + poly[i].y), c, Vector2.zero);
                for (int i = 0; i < poly.Length; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % poly.Length);
            }

            private Vector2[] U(float w, float h, params float[] xy)
            {
                var p = new Vector2[xy.Length / 2];
                for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[2 * i] * w, xy[2 * i + 1] * h);
                return p;
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var rr = rectTransform.rect; float w = rr.width, h = rr.height;
                Color tint = color;
                if (Type == Star)
                {
                    int start = vh.currentVertCount; Vector2 c = new Vector2(rr.xMin + w / 2, rr.yMin + h / 2);
                    vh.AddVert(c, tint, Vector2.zero);
                    for (int i = 0; i <= 16; i++)
                    {
                        float a = Mathf.PI / 2 + i * Mathf.PI / 8, rad = (i % 2 == 0 ? .5f : .2f) * Mathf.Min(w, h);
                        vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad, tint, Vector2.zero);
                        if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
                    }
                    return;
                }
                Color fill = tint, shade = new Color(tint.r * .91f, tint.g * .91f, tint.b * .91f, tint.a);
                Color dark = new Color(tint.r * .235f, tint.g * .235f, tint.b * .235f, tint.a);
                float ol = h * .1f;                       // outline ~10 % of the hull height [D sprite]
                var hull = new List<Vector2[]>(); var details = new List<KeyValuePair<Vector2[], Color>>();
                switch (Type)
                {
                    case 0: // destroyer: rounded block, two turrets at the bow, two stern slots
                        hull.Add(RoundRect(ol, ol, w - ol, h - ol, h * .3f, 5));
                        for (int i = 0; i < 2; i++)
                        {
                            float cy = h * (i == 0 ? .68f : .32f);
                            details.Add(new KeyValuePair<Vector2[], Color>(Circle(w * .76f, cy, h * .15f, 14), dark));
                            details.Add(new KeyValuePair<Vector2[], Color>(RoundRect(w * .76f, cy - h * .045f, w * .92f, cy + h * .045f, h * .04f, 2), dark));
                            details.Add(new KeyValuePair<Vector2[], Color>(RoundRect(w * .03f, cy - h * .15f, w * .1f, cy + h * .15f, w * .035f, 3), dark));
                            details.Add(new KeyValuePair<Vector2[], Color>(RoundRect(w * .05f, cy - h * .1f, w * .08f, cy + h * .1f, w * .015f, 2), fill));
                        }
                        break;
                    case 1: // submarine: long body, tail fin, conning tower
                        hull.Add(RoundRect(w * .12f, h * .2f, w - ol, h * .8f, h * .3f, 6));
                        hull.Add(U(w, h, .015f, .5f, .14f, .28f, .14f, .72f));
                        hull.Add(RoundRect(w * .06f, h * .04f, w * .12f, h * .96f, w * .03f, 3));
                        hull.Add(RoundRect(w * .68f, ol * .6f, w * .8f, h - ol * .6f, w * .06f, 4));
                        break;
                    case 2: // cruiser: pointed hull, turret near the bow
                        hull.Add(U(w, h, .02f, .5f, .2f, .92f, .7f, .92f, .985f, .5f, .7f, .08f, .2f, .08f));
                        details.Add(new KeyValuePair<Vector2[], Color>(Circle(w * .77f, h * .5f, h * .17f, 14), dark));
                        details.Add(new KeyValuePair<Vector2[], Color>(RoundRect(w * .77f, h * .45f, w * .87f, h * .55f, h * .05f, 2), dark));
                        break;
                    case 3: // battleship: square stern, pointed bow, round and box turrets
                        hull.Add(U(w, h, .015f, .08f, .58f, .08f, .985f, .5f, .58f, .92f, .015f, .92f));
                        details.Add(new KeyValuePair<Vector2[], Color>(Circle(w * .1f, h * .5f, h * .24f, 16), shade));
                        details.Add(new KeyValuePair<Vector2[], Color>(Circle(w * .1f, h * .5f, h * .14f, 14), dark));
                        details.Add(new KeyValuePair<Vector2[], Color>(RoundRect(w * .02f, h * .45f, w * .1f, h * .55f, h * .05f, 2), dark));
                        details.Add(new KeyValuePair<Vector2[], Color>(RoundRect(w * .69f, h * .33f, w * .79f, h * .7f, h * .07f, 3), dark));
                        details.Add(new KeyValuePair<Vector2[], Color>(RoundRect(w * .78f, h * .45f, w * .86f, h * .55f, h * .05f, 2), dark));
                        break;
                    default: // carrier: flight deck, island, three jets
                        hull.Add(RoundRect(w * .01f, h * .1f, w * .99f, h * .62f, h * .08f, 3));
                        hull.Add(U(w, h, .0f, .5f, .03f, .86f, .28f, .95f, .35f, .88f, .35f, .55f));
                        hull.Add(U(w, h, .35f, .55f, .35f, .88f, .68f, .98f, .7f, .55f));
                        for (int i = 0; i < 3; i++)
                        {
                            float x = .1f + i * .07f;
                            details.Add(new KeyValuePair<Vector2[], Color>(U(w, h, x, .82f, x + .045f, .62f, x + .065f, .52f, x - .01f, .58f), dark));
                        }
                        break;
                }
                foreach (var part in hull) Fill(vh, Expand(part, ol), dark);
                foreach (var part in hull) Fill(vh, part, fill);
                // light-grey lower shade [D] inside the main hull piece
                Fill(vh, ClipBelow(hull[0], h * .34f), shade);
                foreach (var d in details) Fill(vh, d.Key, d.Value);
            }
        }
    }
}
