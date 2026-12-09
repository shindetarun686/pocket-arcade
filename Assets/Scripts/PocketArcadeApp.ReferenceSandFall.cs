using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // SAND FALL (121_SANDFALL) rebuilt as a real-time falling-sand puzzle on
    // the shared Reference shell. Rules: SandFallRefGame (APK SandFall*
    // members and serialized tier settings, UIReview/apk-ui-analysis-20261130/
    // 121_SANDFALL.md). Layout follows the prefab [D]: a tall stage on the
    // left with a dashed limit bar near the top, and a column on the right
    // with the next-piece preview, Rainbow, Clear, Erase and Undo power
    // buttons; a colour picker pop-up for Erase; score / combo celebrations
    // over the cleared band. The whole stage is one 80 x 192 point-filtered
    // texture rewritten each frame (no object per grain). Own colours,
    // wording and icons except the shared shell icons (Broom, Erase, Undo).
    // Saves: sandfall.ref.v1.<tier> (Codex's sandfall.v1.* untouched).
    public sealed partial class PocketArcadeApp
    {
        private SandFallRefGame _sandFallRef;
        private static Sprite _sandRefRainbowIcon;

        // Paper look (approved mock-up 13): cream stage striped like wallpaper, plum frame, muted sand.
        private static readonly Color SandRefPage = new Color32(243, 238, 228, 255);
        private static readonly Color SandRefStage = new Color32(250, 244, 232, 255);
        private static readonly Color SandRefRim = new Color32(74, 53, 69, 255);
        private static readonly Color SandRefRimDark = new Color32(42, 31, 44, 255);
        private static readonly Color SandRefShadow = new Color32(80, 50, 40, 18);
        private static readonly Color SandRefPreview = new Color32(250, 244, 232, 255);
        private static readonly Color SandRefLimitLine = new Color32(122, 140, 170, 46);
        private static readonly Color SandRefLimitDash = new Color32(122, 160, 198, 190);
        private static readonly Color SandRefPink = new Color32(122, 31, 61, 255);
        private static readonly Color SandRefPill = new Color32(67, 40, 122, 255);
        private static readonly Color SandRefDanger = new Color32(220, 70, 70, 255);
        private static readonly Color SandRefMaroon = new Color32(122, 31, 61, 255);

        // Muted sand colours (yellow, green, pink, purple, blue, orange, brown): Default, Alternate1, Alternate2, Border.
        private static readonly Color32[,] SandRefColors =
        {
            { new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) },
            { new Color32(201, 162, 74, 255), new Color32(214, 176, 92, 255), new Color32(186, 148, 62, 255), new Color32(222, 190, 115, 255) },
            { new Color32(79, 154, 122, 255), new Color32(96, 170, 138, 255), new Color32(66, 138, 108, 255), new Color32(110, 180, 150, 255) },
            { new Color32(176, 71, 90, 255), new Color32(192, 88, 106, 255), new Color32(160, 60, 78, 255), new Color32(205, 110, 125, 255) },
            { new Color32(122, 90, 160, 255), new Color32(140, 108, 176, 255), new Color32(106, 76, 144, 255), new Color32(158, 130, 192, 255) },
            { new Color32(79, 134, 184, 255), new Color32(98, 150, 198, 255), new Color32(66, 118, 168, 255), new Color32(120, 166, 210, 255) },
            { new Color32(210, 128, 79, 255), new Color32(222, 144, 98, 255), new Color32(192, 114, 66, 255), new Color32(232, 160, 120, 255) },
            { new Color32(138, 106, 74, 255), new Color32(154, 122, 88, 255), new Color32(122, 92, 62, 255), new Color32(170, 138, 104, 255) }
        };
        // RainbowColors [D]
        private static readonly Color32[] SandRefRainbowBand =
        {
            new Color32(255, 198, 0, 255), new Color32(255, 162, 0, 255), new Color32(251, 39, 8, 255), new Color32(251, 4, 251, 255),
            new Color32(141, 92, 254, 255), new Color32(113, 194, 251, 255), new Color32(0, 245, 112, 255)
        };

        private static Color32[] _sandRefToneTable;

        private static Color32 SandRefTone(int color, int tone, float time, int x, int y)
        {
            if (color != SandFallRefGame.Rainbow)
            {
                if (_sandRefToneTable == null)
                {
                    _sandRefToneTable = new Color32[8 * 4];
                    for (int c0 = 1; c0 <= 7; c0++) for (int t0 = 0; t0 < 4; t0++) _sandRefToneTable[c0 * 4 + t0] = SandRefToneSlow(c0, t0, 0, 0, 0);
                }
                return _sandRefToneTable[Mathf.Clamp(color, 1, 7) * 4 + (tone & 3)];
            }
            return SandRefToneSlow(color, tone, time, x, y);
        }

        private static Color32 SandRefToneSlow(int color, int tone, float time, int x, int y)
        {
            Color c;
            if (color == SandFallRefGame.Rainbow)
            {
                int band = ((x + y) / 6 + (int)(time / .3f)) % SandRefRainbowBand.Length;   // RainbowColorChangeTime 0.3 [D]
                c = SandRefRainbowBand[(band + SandRefRainbowBand.Length) % SandRefRainbowBand.Length];
            }
            else return SandRefColors[Mathf.Clamp(color, 1, 7), tone & 3];
            if (tone == 1) c = Color.Lerp(c, Color.white, .12f);
            else if (tone == 2) c = Color.Lerp(c, Color.black, .08f);
            else if (tone == 3) c = Color.Lerp(c, Color.white, .2f);
            return c;
        }

        private static string SandRefKey(int tier) { return "sandfall.ref.v1." + tier; }

        private sealed class SandRefView
        {
            public RectTransform Page, Stage, Fx;
            public Texture2D Tex, NextTex;
            public Color32[] Px, NextPx;
            public RawImage Image, Next;
            public float Grain, StageW, StageH;
            public readonly List<Image> Dashes = new List<Image>();
            public readonly List<float> ExitTime = new List<float>();
            public readonly List<SandFallRefClear> Exits = new List<SandFallRefClear>();
            public RectTransform Picker;
        }

        private void ShowReferenceSandFall()
        {
            int session = ++_screenSession;
            const string id = "121_SANDFALL";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 2);
            bool stepMode = MotionInstant && !UiMotion.Reduced;
            bool calm = UiMotion.Reduced;
            string key = SandRefKey(tier);
            if (_sandFallRef == null || _sandFallRef.Tier != tier)
            {
                try { _sandFallRef = SandFallRefGame.FromSave(SaveStore.Load<SandFallRefSave>(key)); if (_sandFallRef.Tier != tier || _sandFallRef.Over) throw new ArgumentException("stale"); }
                catch (ArgumentException) { _sandFallRef = new SandFallRefGame(tier, stepMode ? 1210 + tier : Environment.TickCount); }
            }
            var game = _sandFallRef;
            string bestKey = id + ".ref." + tier;
            int bestAtStart = Mathf.Max(0, Best(bestKey));
            bool finished = false, sparkled = false;
            float acc = 0, clock = 0, lastSave = 0;
            int seenLandings = game.Landings;
            Action save = () => SaveStore.Write(key, game.ToSave());
            Action newGame = () => { _sandFallRef = new SandFallRefGame(tier, stepMode ? 1211 + tier : Environment.TickCount); SaveStore.Write(key, _sandFallRef.ToSave()); };
            Action fresh = () => { newGame(); ShowReferenceSandFall(); };
            float H = ReviewHeight;

            var page = ReviewPage(PaperPage, "Reference.SandFall");
            // Paper look: no night-sky backdrop behind the cream board.
            var oldBackdrop = page.Find("Grape.Backdrop"); if (oldBackdrop != null) oldBackdrop.gameObject.SetActive(false);
            _grapeDarkPage = false;
            _back = () => { save(); BackToLobby(id); };
            PaperGameIconButton(page, "SandFall.Back", "PaperBack", 15, 72, 80, 44, PaperText2, () => { save(); BackToLobby(id); });
            PaperGameIconButton(page, "SandFall.Restart", "PaperReset", 625, 72, 80, 44, PaperText2,
                () => { if (!finished) Confirm(Loc.T("New game?"), Loc.T("Clear the sand and start again? Your best score is kept."), () => { fresh(); AnalyticsRestart(id); }); });
            var pills = SandRefHeader(page, PaperT("Score", "SCORE"), game.Score.ToString(), PaperT("Best", "ALL TIME"), Mathf.Max(game.Score, bestAtStart).ToString());

            // ---- stage: same 560 x 1344 proportions, scaled to fit between the header and the tool row ----
            float toolTop = H - 187;
            float availTop = 168, availBottom = toolTop - 14;
            float cs = Mathf.Min((availBottom - availTop - 24) / 1344f, .8f);
            float stageW = 560 * cs, stageH = 1344 * cs;
            float rimW = 12 * cs;
            float pvW = 170 * cs, pvH = 163 * cs, gap = 22;
            float blockW = stageW + 2 * rimW + gap + pvW;
            float stageX = (720 - blockW) / 2 + rimW;
            float stageY = availTop + (availBottom - availTop - stageH) / 2;
            var v = new SandRefView { Page = page, StageW = stageW, StageH = stageH, Grain = stageW / SandFallRefGame.W };
            var rim = Panel(page, SandRefRim); rim.name = "SandFall.Rim"; Place(rim, stageX - rimW, stageY - rimW, stageW + 2 * rimW, stageH + 2 * rimW);
            ReviewPlate(rim, SandRefRim, 30 * cs); rim.GetComponent<Image>().raycastTarget = false;
            var rimInner = Panel(page, SandRefRimDark); rimInner.name = "SandFall.RimInner"; Place(rimInner, stageX - 3, stageY - 3, stageW + 6, stageH + 6);
            ReviewPlate(rimInner, SandRefRimDark, 21 * cs); rimInner.GetComponent<Image>().raycastTarget = false;
            var stage = Panel(page, SandRefStage); stage.name = "SandFall.Stage"; Place(stage, stageX, stageY, stageW, stageH);
            ReviewPlate(stage, SandRefStage, 18 * cs); v.Stage = stage;
            // Wallpaper stripes (decoration only).
            for (int i = 1; i < 9; i += 2)
            {
                var band = Panel(stage, new Color32(214, 190, 160, 34)); band.name = "SandFall.Stripe"; band.GetComponent<Image>().raycastTarget = false;
                Place(band, stageW * i / 9f, 0, stageW / 9f, stageH);
            }
            var inner = Panel(stage, SandRefShadow); inner.name = "SandFall.InnerShadow"; Stretch(inner); inner.GetComponent<Image>().raycastTarget = false;
            inner.offsetMin = new Vector2(0, 0); inner.offsetMax = new Vector2(0, 0); ReviewPlate(inner, SandRefShadow, 18 * cs);
            // Limit bar: faint line with dashes, 218 below the top [D].
            float limitY = SandFallRefGame.LimitRow * (stageH / SandFallRefGame.H);
            var limit = new GameObject("SandFall.Limit", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            limit.SetParent(stage, false); Place(limit, 0, limitY - 5 * cs, stageW, 10 * cs);
            var longLine = Panel(limit, SandRefLimitLine); longLine.GetComponent<Image>().raycastTarget = false; Stretch(longLine);
            for (float x = stageW / 2 - 440 * cs - 15 * cs; x < stageW; x += 40 * cs)
            {
                if (x + 30 * cs < 0) continue;
                var dash = Panel(limit, SandRefLimitDash); dash.GetComponent<Image>().raycastTarget = false; Place(dash, x, 0, 30 * cs, 10 * cs);
                v.Dashes.Add(dash.GetComponent<Image>());
            }
            v.Tex = new Texture2D(SandFallRefGame.W, SandFallRefGame.H, TextureFormat.RGBA32, false) { name = "SandFall.Grid", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            v.Px = new Color32[SandFallRefGame.W * SandFallRefGame.H];
            v.Image = new GameObject("SandFall.Sand", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            v.Image.transform.SetParent(stage, false); v.Image.texture = v.Tex; v.Image.raycastTarget = false; Stretch(v.Image.rectTransform);
            v.Fx = new GameObject("SandFall.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            v.Fx.SetParent(page, false); Place(v.Fx, stageX, stageY, stageW, stageH);

            // ---- next-piece preview beside the stage ----
            float colX = stageX + stageW + rimW + gap + pvW / 2, pvY = stageY + pvH / 2;
            var previewFrame = Panel(page, SandRefRim); previewFrame.name = "SandFall.NextFrame"; Place(previewFrame, colX - pvW / 2, pvY - pvH / 2, pvW, pvH);
            ReviewPlate(previewFrame, SandRefRim, 34 * cs); previewFrame.GetComponent<Image>().raycastTarget = false;
            var previewBox = Panel(page, SandRefPreview); previewBox.name = "SandFall.Next"; Place(previewBox, colX - 79 * cs, pvY - 73 * cs, 158 * cs, 146 * cs);
            ReviewPlate(previewBox, SandRefPreview, 28 * cs); previewBox.GetComponent<Image>().raycastTarget = false;
            v.NextTex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "SandFall.NextPiece", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            v.NextPx = new Color32[32 * 32];
            v.Next = new GameObject("SandFall.NextPiece", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            v.Next.transform.SetParent(previewBox, false); v.Next.texture = v.NextTex; v.Next.raycastTarget = false;
            Place(v.Next.rectTransform, 24 * cs, 18 * cs, 110 * cs, 110 * cs);

            // ---- tool row under the stage: outlined rounded squares, line icon, caption, count dot ----
            Action rainbow = null, sweep = null, erase = null, undo = null;
            var rainbowView = SandRefTool(page, "SandFall.Rainbow", SandRefRainbowIcon(), PaperT("Rainbow", "Rainbow"), 132, toolTop, () => rainbow(), game.RainbowsLeft);
            var sweepView = SandRefTool(page, "SandFall.Clear", Art.ReferenceIcon("Broom"), PaperT("Broom", "Clear"), 284, toolTop, () => sweep(), game.SweepsLeft);
            var eraseView = SandRefTool(page, "SandFall.Erase", Art.ReferenceIcon("Erase"), PaperT("Erase", "Erase"), 436, toolTop, () => erase(), game.ErasesLeft);
            var undoView = SandRefTool(page, "SandFall.Undo", Art.ReferenceIcon("Undo"), PaperT("Undo", "Undo"), 588, toolTop, () => undo(), game.UndosLeft);

            Func<bool> alive = () => session == _screenSession && page != null;

            Action drawNext = () =>
            {
                for (int i = 0; i < v.NextPx.Length; i++) v.NextPx[i] = new Color32(0, 0, 0, 0);
                int tw, th; SandFallRefGame.TileSize(game.NextType, 0, out tw, out th);
                var tiles = SandFallRefGame.Tiles(game.NextType, 0);
                int ox = (32 - tw * 8) / 2, oy = (32 - th * 8) / 2;
                for (int t = 0; t < tiles.Length; t += 2)
                    for (int yy = 0; yy < 8; yy++) for (int xx = 0; xx < 8; xx++)
                    {
                        int tone = xx == 0 || yy == 0 || xx == 7 || yy == 7 ? 3 : ((xx * 7 + yy * 3) % 9 == 0 ? 1 : 0);
                        int gx = ox + tiles[t] * 8 + xx, gy = oy + tiles[t + 1] * 8 + yy;
                        v.NextPx[(31 - gy) * 32 + gx] = SandRefTone(game.NextColor, tone, 0, gx, gy);
                    }
                v.NextTex.SetPixels32(v.NextPx); v.NextTex.Apply(false);
            };

            // Composes grid + piece + aim column + exit flashes into the stage texture.
            Action draw = () =>
            {
                var px = v.Px; var grid = game.Grid; int W = SandFallRefGame.W, Hh = SandFallRefGame.H;
                for (int y = 0; y < Hh; y++)
                {
                    int row = (Hh - 1 - y) * W, src = y * W;
                    for (int x = 0; x < W; x++)
                    {
                        byte g = grid[src + x];
                        px[row + x] = g == 0 ? new Color32(0, 0, 0, 0) : SandRefTone(SandFallRefGame.BaseColor(g), SandFallRefGame.Tone(g), clock, x, y);
                    }
                }
                if (!game.Over && !finished)
                {
                    int pw = game.PieceW, ph = game.PieceH, y0 = (int)Math.Floor(game.Y);
                    // Aim column (curveAimColor [D]): a faint light from the piece down to the sand.
                    int land = SandRefLandRow(game, y0);
                    for (int x = game.X; x < game.X + pw; x++)
                        for (int y = y0 + ph; y < land + ph && y < Hh; y++)
                        {
                            if (grid[y * W + x] != 0) continue;
                            float t = (y - y0 - ph) / (float)Mathf.Max(1, land - y0);
                            px[(Hh - 1 - y) * W + x] = new Color32(90, 130, 175, (byte)(18 + 40 * t));
                        }
                    for (int py = 0; py < ph; py++)
                    {
                        int gy = y0 + py; if (gy < 0 || gy >= Hh) continue;
                        for (int pxx = 0; pxx < pw; pxx++)
                        {
                            byte g = game.PieceGrain(pxx, py); if (g == 0) continue;
                            px[(Hh - 1 - gy) * W + game.X + pxx] = SandRefTone(SandFallRefGame.BaseColor(g), SandFallRefGame.Tone(g), clock, game.X + pxx, gy);
                        }
                    }
                }
                // Removed clusters flash white and fade (exit simulator, FRAME_TO_LIVE 30 [D]).
                for (int e = 0; e < v.Exits.Count; e++)
                {
                    float t = v.ExitTime[e];
                    byte a = (byte)(255 * Mathf.Clamp01(1 - t / .5f));
                    var clr = v.Exits[e];
                    for (int i = 0; i < clr.Cells.Length; i++)
                    {
                        int p = clr.Cells[i], x = p % W, y = p / W;
                        if (grid[p] != 0) continue;
                        Color32 c = SandRefTone(SandFallRefGame.BaseColor(clr.Values[i]), SandFallRefGame.Tone(clr.Values[i]), clock, x, y);
                        c = Color32.Lerp(c, new Color32(255, 255, 255, 255), Mathf.Clamp01(1 - t / .25f)); c.a = a;
                        px[(Hh - 1 - y) * W + x] = c;
                    }
                }
                v.Tex.SetPixels32(px); v.Tex.Apply(false);
                // Limit bar warns when the sand comes near it.
                bool near = game.HighestRow() < SandFallRefGame.LimitRow + 24 || game.Over;
                foreach (var dash in v.Dashes)
                    dash.color = game.Over ? SandRefDanger : near ? new Color(1, .35f, .35f, calm || stepMode ? .85f : .5f + .4f * Mathf.Abs(Mathf.Sin(clock * 5))) : (Color)SandRefLimitDash;
            };

            Action updateScores = () =>
            {
                if (game.Score > Best(bestKey)) RecordBest(bestKey, game.Score, false);
                pills[0].text = game.Score.ToString();
                pills[1].text = Mathf.Max(0, Best(bestKey)).ToString();
                if (!sparkled && bestAtStart > 0 && game.Score > bestAtStart) { sparkled = true; if (!calm && !stepMode) NumbersSparkle(page, 437, 127, new Color32(201, 162, 74, 255)); }
                rainbowView.SetActive(game.CanRainbow && !finished); sweepView.SetActive(game.CanSweep && !finished);
                eraseView.SetActive(game.CanErase && !finished); undoView.SetActive(game.CanUndo && !finished);
                rainbowView.BadgeText.text = game.RainbowsLeft.ToString(); sweepView.BadgeText.text = game.SweepsLeft.ToString();
                eraseView.BadgeText.text = game.ErasesLeft.ToString(); undoView.BadgeText.text = game.UndosLeft.ToString();
            };

            Action log = () =>
            {
                Debug.Log("ReferenceSandFall tier=" + tier + " score=" + game.Score + " best=" + Mathf.Max(0, Best(bestKey)) + " lines=" + game.Lines
                    + " colors=" + game.NumColors + " speed=" + game.FallSpeed.ToString("0.000") + " piece=" + SandFallRefGame.TypeNames[game.Type] + ":" + game.Color
                    + (game.IsRainbow ? ":rainbow" : "") + " x=" + game.X + " y=" + Mathf.RoundToInt((float)game.Y) + " rot=" + game.Rot
                    + " next=" + SandFallRefGame.TypeNames[game.NextType] + ":" + game.NextColor + " pieces=" + game.Pieces + " grains=" + game.GrainCount()
                    + " top=" + game.HighestRow() + " powers=" + game.RainbowsLeft + "/" + game.SweepsLeft + "/" + game.ErasesLeft + "/" + game.UndosLeft + " over=" + game.Over);
            };

            Action finishGame = null;
            Action events = () =>
            {
                if (game.Landings != seenLandings)
                {
                    seenLandings = game.Landings; Play(Sfx.Place);   // landingSound "Terra_1"
                    drawNext(); save(); log();
                }
                if (game.Clears.Count == 0) return;
                foreach (var c in game.Clears)
                {
                    Play(Sfx.Good);   // lineDoneSound
                    v.Exits.Add(c); v.ExitTime.Add(stepMode ? 1 : 0);
                    if (!stepMode) SandRefCelebrate(v, c, calm);
                }
                game.Clears.Clear();
                updateScores(); save(); log();
                AnalyticsScore(id, game.Score);
            };

            // ---- actions ----
            Func<bool> blocked = () => !alive() || finished || _root.Find("ConfirmationOverlay") != null || v.Picker != null;
            Action afterPower = () => { updateScores(); draw(); save(); log(); AnalyticsScore(id, game.Score); };
            rainbow = () => { if (blocked() || !game.UseRainbow()) return; Play(Sfx.Good); afterPower(); };   // rainbowGrantedSound
            sweep = () =>
            {
                if (blocked()) return;
                if (game.UseSweep() == 0) return;
                Play(Sfx.Good);   // sweepSound
                if (!calm && !stepMode)
                {
                    var flash = NutsFxImage(v.Fx, Art.Glow, new Color(1, 1, 1, .7f), stageW / 2, stageH * .9f, stageW * 1.4f, stageH * .35f);
                    var f = flash.gameObject.AddComponent<NutsFxParticle>(); f.Life = .5f; f.FadeOut = .4f;
                }
                afterPower();
            };
            undo = () => { if (blocked() || !game.Undo()) return; Play(Sfx.Tap); v.Exits.Clear(); v.ExitTime.Clear(); seenLandings = game.Landings; drawNext(); afterPower(); };
            Action<int> pickColor = null;
            erase = () =>
            {
                if (blocked() || !game.CanErase) return;
                v.Picker = SandRefPicker(v, game.ColorsOnBoard(), c => pickColor(c), () => { if (v.Picker != null) Destroy(v.Picker.gameObject); v.Picker = null; });
            };
            pickColor = c =>
            {
                if (v.Picker != null) { Destroy(v.Picker.gameObject); v.Picker = null; }
                if (!alive() || finished) return;
                if (game.UseErase(c) > 0) { Play(Sfx.Good); afterPower(); }   // removeColorSound
            };

            finishGame = () =>
            {
                if (finished) return;
                finished = true;
                updateScores(); draw(); log();
                int score = game.Score;
                AnalyticsLoss(id, score);
                RecordBest(bestKey, score, false);
                int best = Mathf.Max(0, Best(bestKey));
                Debug.Log("ReferenceSandFall gameover tier=" + tier + " score=" + score + " best=" + best + " lines=" + game.Lines);
                newGame();
                Play(Sfx.Bad);
                // Limit/GameOver: red bar with gradients pulsing on the stage [D].
                var bar = Panel(stage, new Color32(255, 95, 87, 206)); bar.name = "SandFall.GameOverBar"; bar.GetComponent<Image>().raycastTarget = false;   // #FF5F57CE [D]
                Place(bar, 0, limitY - 5 * cs, stageW, 10 * cs);
                var grad = new GameObject("SandFall.GameOverGlow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                grad.transform.SetParent(stage, false); grad.sprite = Art.Glow; grad.color = new Color32(255, 95, 87, 111);   // gradients #FF5F576F [D] grad.raycastTarget = false;
                Place(grad.rectTransform, -stageW * .2f, limitY - 60, stageW * 1.4f, 120);
                Action show = () => NumbersGameOver("SandFall", tier, score, best, score > 0 && score >= best && score > bestAtStart, () => { ShowReferenceSandFall(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
                if (stepMode) show(); else StartCoroutine(ResultAfter(session, 1.3f, show));
            };

            // ---- touch: drag to move, tap to rotate, swipe down to drop (tutorial steps 1-3) ----
            var touch = Panel(page, new Color(0, 0, 0, 0)); touch.name = "SandFall.Touch";
            Place(touch, 0, stageY - 10, stageX + stageW + 10, stageH + 20);
            var input = UiMotion.Ensure<NumbersDragInput>(touch.gameObject);
            Vector2 downAt = Vector2.zero; float downTime = 0; int downX = 0; bool moved = false, swiped = false;
            input.Down = p => { if (blocked()) return; downAt = p; downTime = Time.unscaledTime; downX = game.X; moved = false; swiped = false; };
            input.Move = p =>
            {
                if (blocked() || swiped) return;
                Vector2 d = p - downAt;
                float dt = Time.unscaledTime - downTime;
                if (d.y > 70 && d.y > Mathf.Abs(d.x) * 2 && dt < .35f) { swiped = true; game.FastDrop(); Play(Sfx.Flip); log(); return; }
                if (Mathf.Abs(d.x) > 8) moved = true;
                if (moved) game.MoveTo(downX + Mathf.RoundToInt(d.x / v.Grain));
            };
            input.Up = p =>
            {
                if (blocked()) return;
                Vector2 d = p - downAt;
                if (!swiped && !moved && d.magnitude < 14 && Time.unscaledTime - downTime < .4f)
                {
                    if (game.Rotate()) Play(Sfx.Flip);   // rotateSound "Switch"
                    else if (!calm && !stepMode) UiMotion.Shake(stage);
                }
                if (stepMode) { draw(); log(); }
            };
            touch.SetSiblingIndex(stage.GetSiblingIndex() + 1);

            // Hidden controls for tests: drop in one of the ten tile columns, rotate, advance.
            Action<string, Action> hidden = (name, action) =>
            {
                var b = ReviewButton(page, name, "", new Color(0, 0, 0, 0), action, 0, 0, 1, 1);
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            };
            for (int i = 0; i < SandFallRefGame.W / SandFallRefGame.Tile; i++)
            {
                int col = i;
                hidden("SandFall.Drop." + i, () =>
                {
                    if (blocked()) return;
                    game.MoveTo(col * SandFallRefGame.Tile); game.DropAndSettle(4000);
                    events(); draw(); updateScores(); log();
                    if (game.Over) finishGame();
                });
            }
            hidden("SandFall.Rotate", () => { if (blocked()) return; game.Rotate(); draw(); log(); });
            hidden("SandFall.Step", () => { if (blocked()) return; for (int i = 0; i < 50 && !game.Over; i++) game.Step(); events(); draw(); log(); if (game.Over) finishGame(); });
            for (int c = 1; c <= SandFallRefGame.Rainbow; c++) { int color = c; hidden("SandFall.EraseColor." + c, () => pickColor(color)); }

            // ---- frame loop ----
            Action<float> frame = dt =>
            {
                if (!alive() || finished) return;
                clock += dt;
                if (_root.Find("ConfirmationOverlay") == null && v.Picker == null)
                {
                    acc += dt; int steps = 0;
                    while (acc >= .02f && steps < 4) { game.Step(); acc -= .02f; steps++; }
                    if (steps == 4) acc = 0;
                }
                for (int e = v.Exits.Count - 1; e >= 0; e--) { v.ExitTime[e] += dt; if (v.ExitTime[e] > .5f) { v.Exits.RemoveAt(e); v.ExitTime.RemoveAt(e); } }
                events();
                draw();
                lastSave += dt; if (lastSave > 3) { lastSave = 0; save(); }
                if (game.Over) finishGame();
            };

            drawNext(); draw(); updateScores(); log();
            if (game.Over) { finishGame(); return; }
            if (!stepMode) StartCoroutine(SandRefTicker(alive, frame));
        }

        // Row the piece box would rest at if dropped straight down (per-column scan).
        private static int SandRefLandRow(SandFallRefGame game, int y0)
        {
            int pw = game.PieceW, ph = game.PieceH, W = SandFallRefGame.W, H = SandFallRefGame.H;
            int best = H - ph;
            for (int px = 0; px < pw; px++)
            {
                int lowest = -1;
                for (int py = ph - 1; py >= 0; py--) if (game.PieceGrain(px, py) != 0) { lowest = py; break; }
                if (lowest < 0) continue;
                int x = game.X + px, sandTop = H;
                for (int y = Math.Max(0, y0 + lowest + 1); y < H; y++) if (game.Grid[y * W + x] != 0) { sandTop = y; break; }
                best = Math.Min(best, sandTop - 1 - lowest);
            }
            return Math.Max(y0, best);
        }

        private IEnumerator SandRefTicker(Func<bool> alive, Action<float> frame)
        {
            while (alive()) { frame(Mathf.Min(Time.unscaledDeltaTime, 1f / 20f)); yield return null; }
        }

        // Score + celebration over the cleared band (SandFallCelebration: score
        // 0.2 s delay / 1.0 s, combo 1.45 s, board clear 1.75 s [D]; own words).
        private void SandRefCelebrate(SandRefView v, SandFallRefClear c, bool calm)
        {
            float y = (c.MinY + c.MaxY) / 2f * v.Grain;
            string word = c.BoardCleared ? Loc.T("Stage clear!") : c.Grains >= 1400 ? Loc.T("Amazing!") : c.Grains >= 800 ? Loc.T("Great!") : Loc.T("Nice!");
            var label = ReviewText(v.Fx, word, 0, y - 70, v.StageW, 70, 54, SandRefMaroon); label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 26; label.resizeTextMaxSize = 54;
            var outline = label.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(1, .97f, .92f, .85f); outline.effectDistance = new Vector2(2, -2);
            var fx = label.gameObject.AddComponent<NutsFxParticle>(); fx.Velocity = new Vector2(0, 50); fx.Life = c.BoardCleared ? 1.75f : 1.0f; fx.FadeIn = .08f; fx.FadeOut = .35f;
            NumbersFlyText(v.Fx, "+" + c.Points, new Vector2(v.StageW / 2, -(y + 10)), new Color32(160, 118, 30, 255), 40);
            if (c.Combo >= 2)
            {
                var combo = ReviewText(v.Fx, Loc.T("Combo") + " x" + c.Combo, 0, y + 30, v.StageW, 50, 38, SandRefMaroon); combo.alignment = TextAnchor.MiddleCenter;
                var co = combo.gameObject.AddComponent<Outline>(); co.effectColor = new Color(1, .97f, .92f, .85f); co.effectDistance = new Vector2(2, -2);
                var cf = combo.gameObject.AddComponent<NutsFxParticle>(); cf.Life = 1.45f; cf.FadeOut = .4f; cf.Velocity = new Vector2(0, 30);
            }
            if (calm) return;
            UiMotion.Pop(label, 0, .25f);
            var glow = NutsFxImage(v.Fx, Art.Glow, new Color(1, 1, 1, .6f), v.StageW / 2, y, v.StageW * 1.5f, Mathf.Max(60, (c.MaxY - c.MinY + 8) * v.Grain * 1.6f));
            var g = glow.gameObject.AddComponent<NutsFxParticle>(); g.Life = .5f; g.FadeIn = .04f; g.FadeOut = .4f;
            Color tint = c.Color >= 1 && c.Color <= 7 ? (Color)SandRefColors[c.Color, 0] : Color.white;
            for (int i = 0; i < 12; i++)
            {
                float x = v.StageW * (i + .5f) / 12f;
                var star = NutsFxStar(v.Fx, i % 2 == 0 ? Color.white : tint, x, y, 16 + (i % 3) * 6);
                var p = star.gameObject.AddComponent<NutsFxParticle>(); p.Velocity = new Vector2((i - 6) * 12, 180 + (i % 4) * 40); p.Gravity = 380; p.Spin = 200; p.Life = .7f; p.FadeOut = .3f;
            }
        }

        // Erase colour picker (SandFallColorPicker: cover + a column of colour buttons [D]; own wording).
        private RectTransform SandRefPicker(SandRefView v, List<int> colors, Action<int> pick, Action close)
        {
            var cover = Panel(v.Page, PaperGameDim); cover.name = "SandFall.Picker";
            Place(cover, 0, 0, 720, ReviewHeight);
            var closeButton = cover.gameObject.AddComponent<Button>(); closeButton.transition = Selectable.Transition.None; closeButton.onClick.AddListener(() => close());
            float boxH = 150 + colors.Count * 96;
            var box = Panel(cover, PaperSurface); box.name = "SandFall.Picker.Box";
            Place(box, 160, (ReviewHeight - boxH) / 2, 400, boxH); ReviewPlate(box, PaperSurface, 36);
            var title = ReviewText(box, Loc.T("Pick a colour to wipe out"), 20, 22, 360, 90, 34, PaperText); title.alignment = TextAnchor.MiddleCenter;
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 20; title.resizeTextMaxSize = 34;
            for (int i = 0; i < colors.Count; i++)
            {
                int c = colors[i];
                Color fill = c == SandFallRefGame.Rainbow ? (Color)SandRefRainbowBand[2] : (Color)SandRefColors[c, 0];
                var b = ReviewButton(box, "SandFall.Pick." + c, "", fill, () => pick(c), 110, 120 + i * 96, 180, 80);
                ReviewPlate(b.GetComponent<RectTransform>(), fill, 40);
                var shine = Panel(b.transform, new Color(1, 1, 1, .25f)); shine.GetComponent<Image>().raycastTarget = false; Place(shine, 14, 8, 152, 22); ReviewPlate(shine, new Color(1, 1, 1, .25f), 11);
            }
            if (!MotionInstant) { UiMotion.Fade(cover, .2f); UiMotion.Pop(box, 0, .22f); }
            return cover;
        }

        // Rainbow tool icon: two concentric arcs drawn as a white line icon (tinted by the caller).
        private static Sprite SandRefRainbowIcon()
        {
            if (_sandRefRainbowIcon != null) return _sandRefRainbowIcon;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "SandFall.RainbowIcon", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float cx = size / 2f, cy = size * .36f, stroke = 8f;
            float[] radii = { 50f, 30f };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + .5f - cx, dy = y + .5f - cy;
                    float cover = 0;
                    if (dy >= -stroke / 2)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        for (int r = 0; r < radii.Length; r++) cover = Mathf.Max(cover, Mathf.Clamp01(stroke / 2 + .5f - Mathf.Abs(d - radii[r])));
                        if (dy < 0) cover *= Mathf.Clamp01(1 + dy / (stroke / 2));
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * cover));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return _sandRefRainbowIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }

        // Header: back and restart sit at the sides; Score and Best are two centred figures. Returns {score, best}.
        private Text[] SandRefHeader(RectTransform page, string leftLabel, string leftValue, string rightLabel, string rightValue)
        {
            var texts = new Text[2];
            string[] labels = { leftLabel, rightLabel }, values = { leftValue, rightValue };
            float[] centres = { 272, 437 };
            PaperGameStatPlate(page, 172, 62, 365, 96);
            for (int i = 0; i < 2; i++)
            {
                var label = ReviewText(page, labels[i], centres[i] - 90, 68, 180, 36, 24, PaperText2, false);
                label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 14; label.resizeTextMaxSize = 24;
                texts[i] = ReviewText(page, values[i], centres[i] - 90, 98, 180, 58, 46, PaperText);
                texts[i].alignment = TextAnchor.MiddleCenter; texts[i].raycastTarget = false;
                texts[i].resizeTextForBestFit = true; texts[i].resizeTextMinSize = 24; texts[i].resizeTextMaxSize = 46;
            }
            return texts;
        }

        private sealed class SandRefToolView
        {
            public Button Button;
            public Image Face, Icon;
            public Text Label, BadgeText;
            public Color FaceColor;
            public CanvasGroup Group;
            public void SetActive(bool active)
            {
                Button.interactable = active;
                if (Group != null) Group.alpha = active ? 1f : .45f;
            }
        }

        // One tool: bold paper face (104) with accent ring, tinted line icon, caption under it and a count dot on the corner.
        private SandRefToolView SandRefTool(RectTransform page, string name, Sprite icon, string caption, float cx, float top, Action action, int count)
        {
            const float size = 104;
            var view = new SandRefToolView { FaceColor = Color.clear };
            view.Button = ReviewButton(page, name, "", Color.clear, action, cx - size / 2, top, size, size);
            var oldLabel = view.Button.GetComponentInChildren<Text>();
            if (oldLabel != null) UnityEngine.Object.Destroy(oldLabel.gameObject);
            view.Group = view.Button.gameObject.AddComponent<CanvasGroup>();
            view.Face = view.Button.image;
            PaperGameToolFace(view.Button.transform, 0, 0, size);
            if (icon != null)
            {
                view.Icon = new GameObject("Icon." + name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                view.Icon.transform.SetParent(view.Button.transform, false); view.Icon.sprite = icon; view.Icon.preserveAspect = true;
                view.Icon.color = PaperGameToolInk; view.Icon.raycastTarget = false;
                Place(view.Icon.rectTransform, size * .27f, size * .27f, size * .46f, size * .46f);
            }
            view.Label = PaperGameToolCaption(view.Button.transform, caption, 0, size + 8, size);
            const float d = 34;
            var dot = Panel(view.Button.transform, PaperAccent); dot.name = name + ".Badge";
            dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
            Place(dot, size - d + 10, -12, d, d);
            view.BadgeText = ReviewText(dot, count.ToString(), 0, -1, d, d, 22, Color.white);
            view.BadgeText.alignment = TextAnchor.MiddleCenter; view.BadgeText.raycastTarget = false;
            return view;
        }
    }
}
