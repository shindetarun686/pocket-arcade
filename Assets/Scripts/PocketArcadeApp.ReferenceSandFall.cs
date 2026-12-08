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

        private static readonly Color SandRefPage = new Color32(29, 20, 72, 255);        // Camera background #2D2F37 [D]
        private static readonly Color SandRefStage = new Color32(28, 21, 80, 255);       // Stage/CanvasBack/Background #2C365D [D]
        private static readonly Color SandRefRim = new Color32(122, 95, 208, 255);        // Stage Frame / Preview Frame #2C3E73 [D]
        private static readonly Color SandRefShadow = new Color32(29, 37, 68, 34);       // InnerShadow #1D254422 [D]
        private static readonly Color SandRefPreview = new Color32(18, 12, 56, 255);     // Preview Background #121D46 [D]
        private static readonly Color SandRefLimitLine = new Color32(74, 58, 154, 255);  // LongLine #2B3E73 [D]
        private static readonly Color SandRefLimitDash = new Color32(181, 244, 242, 255); // dashes #B5F4F2 [D]
        private static readonly Color SandRefPink = new Color32(138, 79, 214, 255);     // PowerButton Pink #DE669E [D]
        private static readonly Color SandRefPill = new Color32(67, 40, 122, 255);        // [I] shell pills on the charcoal page
        private static readonly Color SandRefDanger = new Color32(255, 95, 87, 255);     // GameOverBar #FF5F57 [D]

        // SandFallStageWritter.Colors [D]: Default, Alternate1, Alternate2, Border per colour
        // (yellow, green, pink, purple, blue, orange, brown).
        private static readonly Color32[,] SandRefColors =
        {
            { new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) },
            { new Color32(250, 241, 0, 255), new Color32(255, 248, 59, 255), new Color32(250, 217, 2, 255), new Color32(255, 248, 59, 255) },
            { new Color32(81, 232, 1, 255), new Color32(88, 248, 0, 255), new Color32(78, 214, 3, 255), new Color32(87, 248, 2, 255) },
            { new Color32(255, 0, 99, 255), new Color32(255, 42, 125, 255), new Color32(233, 0, 90, 255), new Color32(254, 43, 125, 255) },
            { new Color32(120, 52, 235, 255), new Color32(138, 68, 253, 255), new Color32(107, 33, 229, 255), new Color32(138, 68, 253, 255) },
            { new Color32(0, 167, 235, 255), new Color32(0, 181, 255, 255), new Color32(1, 156, 219, 255), new Color32(2, 181, 255, 255) },
            { new Color32(255, 158, 1, 255), new Color32(255, 168, 28, 255), new Color32(255, 148, 0, 255), new Color32(255, 181, 36, 255) },
            { new Color32(154, 81, 80, 255), new Color32(173, 93, 92, 255), new Color32(144, 68, 67, 255), new Color32(173, 93, 92, 255) }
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

            var page = ReviewPage(SandRefPage, "Reference.SandFall");
            _back = () => { save(); BackToLobby(id); };
            ReviewCircle(page, "SandFall.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => { save(); BackToLobby(id); });
            ReviewCircle(page, "SandFall.Restart", "restart", null, 606, 112, 96, Color.white, ReviewPink,
                () => { if (!finished) Confirm(Loc.T("New game?"), Loc.T("Clear the sand and start again? Your best score is kept."), () => { fresh(); AnalyticsRestart(id); }); });
            var pills = ShellModeHeader(page, SortDifficultyNames[tier] + " MODE", game.Score.ToString(), "ALL TIME", Mathf.Max(game.Score, bestAtStart).ToString(), SandRefPill);

            // ---- stage: Canvas 915 x 1931 matched on height; Stage 560 x 1344 at (-81, +28) from the centre [D] ----
            float cs = H / 1931f;
            float stageW = 560 * cs, stageH = 1344 * cs;
            float stageX = 360 - 81 * cs - stageW / 2, stageY = H / 2 - 28 * cs - stageH / 2;
            stageY = Mathf.Max(stageY, 214);   // keep clear of the shell header on short screens
            var v = new SandRefView { Page = page, StageW = stageW, StageH = stageH, Grain = stageW / SandFallRefGame.W };
            float rimW = 13 * cs;
            var rim = Panel(page, SandRefRim); rim.name = "SandFall.Rim"; Place(rim, stageX - rimW, stageY - rimW, stageW + 2 * rimW, stageH + 2 * rimW);
            ReviewPlate(rim, SandRefRim, 30 * cs); rim.GetComponent<Image>().raycastTarget = false;
            var stage = Panel(page, SandRefStage); stage.name = "SandFall.Stage"; Place(stage, stageX, stageY, stageW, stageH);
            ReviewPlate(stage, SandRefStage, 18 * cs); v.Stage = stage;
            var inner = Panel(stage, SandRefShadow); inner.name = "SandFall.InnerShadow"; Stretch(inner); inner.GetComponent<Image>().raycastTarget = false;
            inner.offsetMin = new Vector2(0, 0); inner.offsetMax = new Vector2(0, 0); ReviewPlate(inner, SandRefShadow, 18 * cs);
            // Limit bar: LongLine #2B3E73 10 units tall with #B5F4F2 30 x 10 dashes every 40, 218 below the top [D].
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

            // ---- right column (PowerButtonsOnRight [D]): Preview (346, 396), Rainbow / Sweep / Erase / Undo at
            //      (346, 174 / -6 / -186 / -366), scale 0.6 of 218 units, all pink ----
            float colX = 360 + 346 * cs, powerSize = 218 * .6f * cs;
            Func<float, float> rowY = y => H / 2 - y * cs;
            float pvW = 170 * cs, pvH = 163 * cs, pvY = rowY(396);
            var previewFrame = Panel(page, SandRefRim); previewFrame.name = "SandFall.NextFrame"; Place(previewFrame, colX - pvW / 2, pvY - pvH / 2, pvW, pvH);
            ReviewPlate(previewFrame, SandRefRim, 34 * cs); previewFrame.GetComponent<Image>().raycastTarget = false;
            var previewBox = Panel(page, SandRefPreview); previewBox.name = "SandFall.Next"; Place(previewBox, colX - 79 * cs, pvY - 73 * cs, 158 * cs, 146 * cs);
            ReviewPlate(previewBox, SandRefPreview, 28 * cs); previewBox.GetComponent<Image>().raycastTarget = false;
            v.NextTex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "SandFall.NextPiece", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            v.NextPx = new Color32[32 * 32];
            v.Next = new GameObject("SandFall.NextPiece", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            v.Next.transform.SetParent(previewBox, false); v.Next.texture = v.NextTex; v.Next.raycastTarget = false;
            Place(v.Next.rectTransform, 24 * cs, 18 * cs, 110 * cs, 110 * cs);

            Action rainbow = null, sweep = null, erase = null, undo = null;
            var rainbowView = ShellPower(page, "SandFall.Rainbow", "SandRef.NoIcon", null, colX, rowY(174), powerSize, SandRefPink, () => rainbow(), ShellBadge.Count, game.RainbowsLeft);
            var rIcon = new GameObject("Icon.Rainbow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            rIcon.transform.SetParent(rainbowView.Button.transform, false); rIcon.sprite = SandRefRainbowIcon(); rIcon.preserveAspect = true; rIcon.raycastTarget = false;
            Place(rIcon.rectTransform, powerSize * .1f, powerSize * .1f, powerSize * .8f, powerSize * .8f); rainbowView.Icon = rIcon;
            var sweepView = ShellPower(page, "SandFall.Clear", "Broom", null, colX, rowY(-6), powerSize, SandRefPink, () => sweep(), ShellBadge.Count, game.SweepsLeft);
            var eraseView = ShellPower(page, "SandFall.Erase", "Erase", null, colX, rowY(-186), powerSize, SandRefPink, () => erase(), ShellBadge.Count, game.ErasesLeft);
            var undoView = ShellPower(page, "SandFall.Undo", "Undo", null, colX, rowY(-366), powerSize, SandRefPink, () => undo(), ShellBadge.Count, game.UndosLeft);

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
                            px[(Hh - 1 - y) * W + x] = new Color32(255, 255, 255, (byte)(10 + 26 * t));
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
                if (!sparkled && bestAtStart > 0 && game.Score > bestAtStart) { sparkled = true; if (!calm && !stepMode) NumbersSparkle(page, 468, 176, new Color32(54, 199, 181, 255)); }
                rainbowView.SetActive(game.CanRainbow && !finished); sweepView.SetActive(game.CanSweep && !finished);
                eraseView.SetActive(game.CanErase && !finished); undoView.SetActive(game.CanUndo && !finished);
                rainbowView.BadgeText.text = game.RainbowsLeft.ToString(); sweepView.BadgeText.text = game.SweepsLeft.ToString();
                eraseView.BadgeText.text = game.ErasesLeft.ToString(); undoView.BadgeText.text = game.UndosLeft.ToString();
                if (rIcon != null) rIcon.color = game.CanRainbow && !finished ? Color.white : new Color(1, 1, 1, .35f);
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
            var label = ReviewText(v.Fx, word, 0, y - 70, v.StageW, 70, 54, Color.white); label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 26; label.resizeTextMaxSize = 54;
            var outline = label.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.1f, .1f, .25f, .8f); outline.effectDistance = new Vector2(3, -3);
            var fx = label.gameObject.AddComponent<NutsFxParticle>(); fx.Velocity = new Vector2(0, 50); fx.Life = c.BoardCleared ? 1.75f : 1.0f; fx.FadeIn = .08f; fx.FadeOut = .35f;
            NumbersFlyText(v.Fx, "+" + c.Points, new Vector2(v.StageW / 2, -(y + 10)), new Color32(255, 230, 120, 255), 40);
            if (c.Combo >= 2)
            {
                var combo = ReviewText(v.Fx, Loc.T("Combo") + " x" + c.Combo, 0, y + 30, v.StageW, 50, 38, new Color32(255, 177, 120, 255)); combo.alignment = TextAnchor.MiddleCenter;
                var co = combo.gameObject.AddComponent<Outline>(); co.effectColor = new Color(.1f, .1f, .25f, .8f); co.effectDistance = new Vector2(2, -2);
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
            var cover = Panel(v.Page, new Color(.05f, .06f, .14f, .72f)); cover.name = "SandFall.Picker";
            Place(cover, 0, 0, 720, ReviewHeight);
            var closeButton = cover.gameObject.AddComponent<Button>(); closeButton.transition = Selectable.Transition.None; closeButton.onClick.AddListener(() => close());
            float boxH = 150 + colors.Count * 96;
            var box = Panel(cover, new Color32(36, 44, 80, 255)); box.name = "SandFall.Picker.Box";
            Place(box, 160, (ReviewHeight - boxH) / 2, 400, boxH); ReviewPlate(box, new Color32(36, 44, 80, 255), 36);
            var title = ReviewText(box, Loc.T("Pick a colour to wipe out"), 20, 22, 360, 90, 34, Color.white); title.alignment = TextAnchor.MiddleCenter;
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

        // Rainbow power icon: a plus-shaped mosaic of rainbow squares with a white
        // outline (own drawing of the RainbowIcon idea [D]).
        private static Sprite SandRefRainbowIcon()
        {
            if (_sandRefRainbowIcon != null) return _sandRefRainbowIcon;
            const int size = 140, cell = 20;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "SandFall.RainbowIcon", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            // 5 x 5 grid, plus shape (centre 3 x 3 + arms), offset so the mosaic is centred
            int[,] map = { { 0, 0, 1, 0, 0 }, { 0, 1, 1, 1, 0 }, { 1, 1, 1, 1, 1 }, { 0, 1, 1, 1, 0 }, { 0, 0, 1, 0, 0 } };
            Color32[] cols = { SandRefRainbowBand[0], SandRefRainbowBand[4], SandRefRainbowBand[2], SandRefRainbowBand[6], SandRefRainbowBand[5], SandRefRainbowBand[1], SandRefRainbowBand[3] };
            int o = (size - 5 * cell) / 2;
            Func<int, int, bool> on = (cx, cy) => cx >= 0 && cy >= 0 && cx < 5 && cy < 5 && map[cy, cx] == 1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int gx = (x - o) >= 0 ? (x - o) / cell : -1, gy = (y - o) >= 0 ? (y - o) / cell : -1;
                    bool inside = on(gx, gy);
                    // white outline: within 5 px of a filled cell
                    bool near = false;
                    for (int dy = -5; dy <= 5 && !near; dy += 5) for (int dx = -5; dx <= 5 && !near; dx += 5)
                    {
                        int qx = x + dx - o, qy = y + dy - o;
                        if (qx >= 0 && qy >= 0 && on(qx / cell, qy / cell)) near = true;
                    }
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (inside) { c = cols[(gx + gy * 2) % cols.Length]; int lx = (x - o) % cell, ly = (y - o) % cell; if (lx < 2 || ly < 2) c = Color32.Lerp(c, new Color32(255, 255, 255, 255), .25f); }
                    else if (near) c = new Color32(255, 255, 255, 255);
                    px[y * size + x] = c;
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return _sandRefRainbowIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }
    }
}
