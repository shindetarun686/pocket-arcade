using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Tower (139_TOWER) rebuilt from the original APK prefab
    // (UIReview/apk-ui-analysis-20261125/139_TOWER.md). Like the original it is
    // a real 3D scene: an orthographic camera (size 12, rotation 45/-45/0,
    // offset 20/35/-20) looks at 6.4 x 1 x 6.4 slabs standing on a 15-high
    // tower base; the slab slides up to 8 units along X and Z in turn at
    // 8.1 u/s (+0.8 per speed level). The camera renders into a RenderTexture
    // shown in a RawImage between the uGUI sky (palette SkyStart/SkyEnd,
    // alternating every 10 slabs), the translucent "Earth" arcs and stars, and
    // the shell HUD (MODE / ALL TIME pills in black 61 %). Slab colours run
    // through the palette's StackStart/End/AltStart/AltEnd; faces are shaded
    // per normal in the vertex colours (top light, right lighter grey, left
    // darker grey as the tutorial's StackStill sprites) and the lower tower
    // fades into the sky's bottom colour (StackMat fog). Tap anywhere (the
    // original TouchArea fires on press) places the slab; the overhang falls,
    // perfect placements show the expanding square glow (PerfectEffectSimple),
    // an isometric diamond with the streak counter (PerfectStackFeedback) and,
    // when the slab grows, the pink flash/gold burst (PerfectEffectBonus).
    // A miss offers the shared Save me (once, offline = revive at full size),
    // then the score Game Over card. Rules: TowerRefBoard (tower.v2.<tier>).
    public sealed partial class PocketArcadeApp
    {
        private TowerRefBoard _towerRef;
        private const int TowerLayer = 31;
        private static readonly Color TowerPill = Grape.C(0x372955, 235); // tutorial ScoreBar backgrounds #0000009C

        // ControllerTower.usableColors: SkyStart, SkyEnd, SkyAltStart, SkyAltEnd, StackStart, StackEnd, StackAltStart, StackAltEnd.
        // Slots 0-3 are the daylight sky pairs (soft, paper-friendly, chosen to sit apart from that palette's stack colours);
        // slots 4-7 are the stack colours, unchanged. TowerSeparate keeps the sky clear of the slabs at every height.
        private static readonly Color32[] TowerPaletteColors =
        {
            new Color32(0x96, 0xB8, 0xD2, 255), new Color32(0xE0, 0xE8, 0xE4, 255), new Color32(0xA8, 0xC4, 0xB0, 255), new Color32(0xE8, 0xEE, 0xE0, 255),
            new Color32(0x5B, 0x3A, 0xB0, 255), new Color32(0x95, 0x66, 0xE4, 255), new Color32(0xE6, 0x9A, 0xD8, 255), new Color32(0xFF, 0xC2, 0x3D, 255),
            new Color32(0xEE, 0xD0, 0xAA, 255), new Color32(0xF6, 0xEA, 0xD6, 255), new Color32(0xE8, 0xB8, 0xB0, 255), new Color32(0xF6, 0xE2, 0xD6, 255),
            new Color32(0x3A, 0x5F, 0xC4, 255), new Color32(0x4F, 0xA8, 0xE8, 255), new Color32(0x7D, 0xF5, 0xD4, 255), new Color32(0xBE, 0x9B, 0xFF, 255),
            new Color32(0x96, 0xC0, 0xC2, 255), new Color32(0xE0, 0xEC, 0xE6, 255), new Color32(0xBA, 0xC8, 0xDE, 255), new Color32(0xEA, 0xEE, 0xF0, 255),
            new Color32(0x8A, 0x2F, 0x7A, 255), new Color32(0xD6, 0x48, 0x7E, 255), new Color32(0xFF, 0x8A, 0x6B, 255), new Color32(0xFF, 0xD2, 0x7A, 255),
            new Color32(0xBA, 0xA8, 0xD0, 255), new Color32(0xEC, 0xE2, 0xEC, 255), new Color32(0xEE, 0xC4, 0xAA, 255), new Color32(0xF8, 0xE8, 0xDC, 255),
            new Color32(0x1F, 0x8A, 0x80, 255), new Color32(0x46, 0xD3, 0x9A, 255), new Color32(0xB6, 0xF0, 0x9A, 255), new Color32(0x6F, 0xA8, 0xFF, 255)
        };

        private static float TowerLum(Color c) { return .299f * c.r + .587f * c.g + .114f * c.b; }

        // Moves a sky colour away from the slab colours when it is too close to them (distance and brightness):
        // light slabs get a darker sky, dark slabs a lighter one. Hue is kept.
        private static Color TowerSeparate(Color sky, Color[] stacks)
        {
            float average = 0;
            for (int i = 0; i < stacks.Length; i++) average += TowerLum(stacks[i]);
            average /= stacks.Length;
            bool darker = average >= .5f;
            float ls = TowerLum(sky), target = ls;
            for (int i = 0; i < stacks.Length; i++)
            {
                Color c = stacks[i];
                float dr = sky.r - c.r, dg = sky.g - c.g, db = sky.b - c.b;
                if (Mathf.Sqrt(dr * dr + dg * dg + db * db) >= .42f) continue;
                float lc = TowerLum(c), t = darker ? lc - .26f : lc + .26f;
                target = darker ? Mathf.Min(target, t) : Mathf.Max(target, t);
            }
            target = Mathf.Clamp(target, .14f, .94f);
            Color result = sky;
            if (target > ls + .001f) result = Color.Lerp(sky, Color.white, (target - ls) / Mathf.Max(.01f, 1 - ls));
            else if (target < ls - .001f) result = Color.Lerp(sky, Color.black, (ls - target) / Mathf.Max(.01f, ls));
            result.a = 1;
            return result;
        }

        private static Color TowerPal(int palette, int slot)
        {
            Color c = TowerPaletteColors[(((palette % 4) + 4) % 4) * 8 + slot]; c.a = 1; return c;
        }

        private static Color TowerStackColor(int palette, int index)
        {
            float phase = TowerRefBoard.ColorPhase(index);
            int k = Mathf.FloorToInt(phase);
            return Color.Lerp(TowerPal(palette, 4 + k % 4), TowerPal(palette, 4 + (k + 1) % 4), phase - k);
        }

        private static Color TowerSkyTop(int palette, int sky) { return TowerPal(palette, sky == 0 ? 0 : 2); }
        private static Color TowerSkyBottom(int palette, int sky) { return TowerPal(palette, sky == 0 ? 1 : 3); }

        private static TowerRefBoard TowerRefNew(int tier)
        {
            return new TowerRefBoard(tier, new System.Random(Environment.TickCount).Next(TowerRefBoard.Palettes));
        }

        private sealed class TowerSlabView
        {
            public GameObject Go;
            public Mesh Mesh;
            public Color Color;
        }

        private sealed class TowerFall
        {
            public TowerSlabView View;
            public Vector3 Velocity, Axis;
            public float Angle, Spin;
        }

        private void ShowReferenceTower()
        {
            int session = ++_screenSession;
            const string id = "139_TOWER";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, TowerRefBoard.Tiers - 1);
            string saveKey = "tower.v2." + tier, bestKey = "tower.v2.best." + tier;
            if (_towerRef == null || _towerRef.Tier != tier)
            {
                try { _towerRef = TowerRefBoard.FromSave(SaveStore.Load<TowerRefSave>(saveKey)); if (_towerRef.Tier != tier) throw new ArgumentException("tier"); }
                catch (ArgumentException) { _towerRef = TowerRefNew(tier); }
            }
            // A finished game whose revive was used (or declined) starts over.
            if (_towerRef.IsOver && !_towerRef.CanRevive) _towerRef = TowerRefNew(tier);
            var board = _towerRef;
            bool fxOn = !MotionInstant;                                                       // decorative motion
            bool realtime = !MotionInstant || (UiMotion.Reduced && !SaveStore.UsesIsolatedTestStorage); // the slab must still move for reduced-motion players
            bool intro = fxOn && board.Height == 0 && !board.IsOver;
            bool finished = false;
            float H = ReviewHeight;
            int bestAtStart = Mathf.Max(0, Best(bestKey));
            Action save = () => SaveStore.Write(saveKey, board.Save());
            Action fresh = () => { _towerRef = TowerRefNew(tier); SaveStore.Write(saveKey, _towerRef.Save()); ShowReferenceTower(); };

            // ---- Page: sky, Earth arcs and stars (uGUI), 3D view, effects, tap area, HUD ----
            int skyIndex = TowerRefBoard.SkyIndex(board.Height);
            Color skyTop = TowerSkyTop(board.Palette, skyIndex), skyBottom = TowerSkyBottom(board.Palette, skyIndex);
            var page = WordKitPage(PaperPage, "Reference.Tower");
            _back = () => BackToLobby(id);
            Func<bool> alive = () => session == _screenSession && page != null;

            // Rounded scene card on the paper page: sky, decor, 3D view and effects live inside it (masked).
            const float cardX = 32, cardY = 180;
            float cardH = Mathf.Max(400, H - cardY - 60);
            var cardShadow = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .20f)); cardShadow.name = "Tower.CardShadow";
            Place(cardShadow, cardX, cardY + 10, 656, cardH); ReviewPlate(cardShadow, cardShadow.GetComponent<Image>().color, 44); cardShadow.GetComponent<Image>().raycastTarget = false;
            var card = Panel(page, Color.white); card.name = "Tower.Card"; Place(card, cardX, cardY, 656, cardH); ReviewPlate(card, Color.white, 44);
            card.GetComponent<Image>().raycastTarget = false; card.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var scene = new GameObject("Tower.Scene", typeof(RectTransform)).GetComponent<RectTransform>();
            scene.SetParent(card, false); Place(scene, -cardX, -cardY, 720, H);

            var sky = new GameObject("Tower.Sky", typeof(RectTransform), typeof(CanvasRenderer), typeof(TowerSkyGraphic)).GetComponent<TowerSkyGraphic>();
            sky.transform.SetParent(scene, false); sky.raycastTarget = false; Place(sky.rectTransform, 0, 0, 720, H);
            sky.Set(skyTop, skyBottom);

            var decor = TowerSubCanvas(scene, "Tower.Decor", H);
            GrapeGlow(decor, -240, H * .5f, 1200, H * .55f, new Color32(255, 244, 214, 110));   // light on the horizon
            // Background Elements/Earth1-3 (Cerchio_1024 ellipses: white 5.5 %, white 15 %, #00D6FF 8.6 %), proportions from the tutorial scene.
            var earth = new GameObject("Tower.Earth", typeof(RectTransform)).GetComponent<RectTransform>();
            earth.SetParent(decor, false); Place(earth, 0, 0, 720, H);
            NutsFxImage(earth, ReviewDisc(), new Color(1, 1, 1, 14 / 255f), 360, H * .078f + 765, 2390, 1530).name = "Tower.Earth1";
            NutsFxImage(earth, ReviewDisc(), new Color(1, 1, 1, 38 / 255f), 360, H * .096f + 620, 2090, 1240).name = "Tower.Earth2";
            NutsFxImage(earth, ReviewDisc(), new Color(1, 1, 1, 30 / 255f), 360, H * .096f + 715, 1780, 1430).name = "Tower.Earth3";
            NutsFxImage(earth, ReviewDisc(), new Color32(140, 182, 156, 255), 120, H * .95f, 760, 400).name = "Tower.HillA";
            NutsFxImage(earth, ReviewDisc(), new Color32(112, 160, 132, 255), 610, H * .97f, 820, 420).name = "Tower.HillB";
            // Background Elements/Stars: faint points that brighten as the tower climbs (three twinkle groups).
            var starGroups = new CanvasGroup[3];
            var starRandom = new System.Random(1390 + board.Palette);
            for (int g = 0; g < 3; g++)
            {
                var group = new GameObject("Tower.Stars." + g, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                group.SetParent(decor, false); Place(group, 0, 0, 720, H);
                starGroups[g] = group.GetComponent<CanvasGroup>(); starGroups[g].blocksRaycasts = false; starGroups[g].interactable = false;
                for (int s = 0; s < 14; s++)
                {
                    float size = 3 + (float)starRandom.NextDouble() * 4;
                    NutsFxImage(group, ReviewDisc(), Color.white, 12 + (float)starRandom.NextDouble() * 696, 220 + (float)starRandom.NextDouble() * (H * .7f - 220), size, size);
                }
            }
            RectTransform shootingStar = null;
            if (fxOn && Art.Glow != null)
            {
                shootingStar = NutsFxImage(decor, Art.Glow, new Color(1, 1, 1, .85f), -200, 300, 170, 7); shootingStar.name = "Tower.ShootingStar";
                shootingStar.localRotation = Quaternion.Euler(0, 0, 24); shootingStar.gameObject.SetActive(false);   // streak along its down-left travel
            }

            var raw = new GameObject("Tower.View", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(scene, false); raw.raycastTarget = false; Place(raw.rectTransform, 0, 0, 720, H);

            var fx = TowerSubCanvas(scene, "Tower.Fx", H);

            // TouchArea: full-screen, fires on press (Bottone onPress). The Button lets tests and keyboard submit place too.
            var tapGo = new GameObject("Tower.Tap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(TowerTapArea));
            tapGo.transform.SetParent(page, false);
            var tapRect = tapGo.GetComponent<RectTransform>(); Place(tapRect, 0, 0, 720, H);
            tapGo.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var tapButton = tapGo.GetComponent<Button>(); tapButton.transition = Selectable.Transition.None;
            var tapNav = tapButton.navigation; tapNav.mode = Navigation.Mode.None; tapButton.navigation = tapNav;
            var tapArea = tapGo.GetComponent<TowerTapArea>();

            PaperGameIconButton(page, "Tower.Back", "PaperBack", 8, 64, 96, 44, PaperText, () => BackToLobby(id));
            PaperGameIconButton(page, "Tower.Restart", "PaperReset", 616, 64, 96, 44, PaperText,
                () => Confirm("New game?", "Start a new tower? Your best score is kept.", () => { fresh(); AnalyticsRestart(id); }));
            var tierName = SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)];
            var tierLabel = ReviewText(page, PaperT(PaperMeSentence(tierName), tierName), 180, 34, 360, 26, 20, PaperText2, false);
            tierLabel.name = "Tower.Tier"; tierLabel.alignment = TextAnchor.MiddleCenter; tierLabel.raycastTarget = false;
            var headFigures = WordKitHeader(page, new[] { PaperT("Score", "SCORE"), PaperT("Perfect streak", "PERFECT"), PaperT("Best", "ALL TIME") },
                new[] { board.Score.ToString(), board.PerfectStreak.ToString(), Mathf.Max(board.Score, bestAtStart).ToString() },
                new[] { PaperText, PaperText, PaperText }, new[] { 130f, 200f, 130f });
            var pills = new[] { headFigures[0], headFigures[2] };
            var streakFigure = headFigures[1];

            // ---- 3D world (own layer, far from the origin, rendered only by the tower camera) ----
            var world = new GameObject("Tower.World");
            world.transform.position = new Vector3(5000, 0, 0);
            var camGo = new GameObject("Tower.Camera"); camGo.transform.SetParent(world.transform, false);
            camGo.transform.localRotation = Quaternion.Euler(45, -45, 0);                     // GameCamera rotation [D]
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 12;                               // [D]
            cam.clearFlags = CameraClearFlags.SolidColor; cam.cullingMask = 1 << TowerLayer;
            cam.nearClipPlane = .3f; cam.farClipPlane = 300; cam.depth = -50;
            cam.allowHDR = false; cam.allowMSAA = true; cam.useOcclusionCulling = false;
            // Headless runs (-nographics Unity tests) have a null graphics device;
            // off-screen rendering there crashes the editor, so the 3D view stays off.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) cam.enabled = false;
            RenderTexture rt = null; int rtW = 0, rtH = 0;
            Action makeTexture = () =>
            {
                int sw = Mathf.Max(64, Screen.width), sh = Mathf.Max(64, Screen.height);
                if (rt != null && sw == rtW && sh == rtH) return;
                rtW = sw; rtH = sh;
                float scale = Reference3DTextureScale(sw, sh);                                // WebGL <= 1600 px, devices <= 2400 px (real screen size)
                var next = new RenderTexture(Mathf.Max(32, Mathf.RoundToInt(sw * scale)), Mathf.Max(32, Mathf.RoundToInt(sh * scale)), 24, RenderTextureFormat.ARGB32);
                next.name = "Tower.RT"; next.antiAliasing = 4; next.Create();
                cam.targetTexture = next; raw.texture = next;
                if (rt != null) { rt.Release(); Destroy(rt); }
                rt = next;
            };
            makeTexture();

            var shader = Resources.Load<Shader>("Tower/TowerSlab");
            bool shaderFog = shader != null && shader.isSupported;
            if (!shaderFog) shader = Shader.Find("Sprites/Default");
            var material = new Material(shader) { name = "Tower.SlabMat" };
            var views = new List<TowerSlabView>();       // views[i] shows board.Stacks[firstView + i]
            int firstView = 0;
            var falls = new List<TowerFall>();
            var effects = new List<Func<float, bool>>(); // per-frame effect updates; false = finished

            Func<Color, TowerSlabView> makeView = color =>
            {
                var v = new TowerSlabView { Go = new GameObject("Tower.Slab"), Mesh = new Mesh(), Color = color };
                v.Mesh.name = "Tower.SlabMesh";
                TowerFillCube(v.Mesh, color, 0);
                v.Go.layer = TowerLayer; v.Go.transform.SetParent(world.transform, false);
                v.Go.AddComponent<MeshFilter>().sharedMesh = v.Mesh;
                var renderer = v.Go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                return v;
            };
            Action<TowerSlabView> dropView = v => { if (v == null) return; if (v.Go != null) Destroy(v.Go); if (v.Mesh != null) Destroy(v.Mesh); };
            Action<TowerSlabView, TowerRefSlab, float> placeView = (v, s, y) =>
            {
                v.Go.transform.localPosition = new Vector3(s.X, y, s.Z);
                v.Go.transform.localRotation = Quaternion.identity;
                v.Go.transform.localScale = new Vector3(s.W, TowerRefBoard.SlabHeight, s.D);
            };

            // TowerBase: 6.4 x 15 x 6.4 at y -9 below the still slab [D] (here -8: our still slab sits at 0, not -1).
            var baseView = makeView(TowerStackColor(board.Palette, 0));
            baseView.Go.name = "Tower.Base";
            baseView.Go.transform.localPosition = new Vector3(0, -8, 0);
            baseView.Go.transform.localScale = new Vector3(TowerRefBoard.DefaultSize, 15, TowerRefBoard.DefaultSize);
            TowerSlabView movingView = null;

            Action rebuildViews = () =>
            {
                foreach (var v in views) dropView(v);
                views.Clear();
                firstView = Mathf.Max(0, board.Stacks.Count - 32);
                for (int i = firstView; i < board.Stacks.Count; i++)
                {
                    var v = makeView(TowerStackColor(board.Palette, i)); v.Go.name = "Tower.Slab." + i;
                    placeView(v, board.Stacks[i], i); views.Add(v);
                }
                if (movingView != null) { dropView(movingView); movingView = null; }
                if (!board.IsOver)
                {
                    movingView = makeView(Grape.Reward); movingView.Go.name = "Tower.Moving";
                    placeView(movingView, board.Moving, board.Stacks.Count);
                }
            };
            Action trimViews = () =>
            {
                while (views.Count > 32) { dropView(views[0]); views.RemoveAt(0); firstView++; }
            };

            // ---- Camera follow: the top face sits about 58 % down the screen ----
            float camY = board.Height - 3.5f, introOffset = intro ? 8f : 0f, introTime = 0, startCam = -3.5f;
            Action placeCamera = () => { camGo.transform.localPosition = new Vector3(20, 35 + camY + introOffset, -20); };   // GameCamera position [D]
            Func<Vector3, Vector2> toPage = local =>
            {
                var vp = cam.WorldToViewportPoint(world.transform.TransformPoint(local));
                return new Vector2(vp.x * 720, (1 - vp.y) * H);
            };

            // ---- Sky / fog ----
            Color skyTopFrom = skyTop, skyBottomFrom = skyBottom, skyTopTo = skyTop, skyBottomTo = skyBottom;
            float skyBlend = 1;
            var towerSamples = new Color[3];
            Action applySky = () =>
            {
                Color top = Color.Lerp(skyTopFrom, skyTopTo, skyBlend), bottom = Color.Lerp(skyBottomFrom, skyBottomTo, skyBlend);
                // Keep the sky clear of the slab colours at the current height (readability).
                for (int i = 0; i < towerSamples.Length; i++) towerSamples[i] = TowerStackColor(board.Palette, Mathf.Max(0, board.Height - i * 8));
                top = TowerSeparate(top, towerSamples); bottom = TowerSeparate(bottom, towerSamples);
                sky.Set(top, bottom);
                var clear = Color.Lerp(top, bottom, .6f); clear.a = 0; cam.backgroundColor = clear;
                if (shaderFog)
                {
                    material.SetColor("_FogColor", bottom);
                    material.SetFloat("_FogTop", camY - 2.5f);
                    material.SetFloat("_FogBottom", camY - 40f);   // gentle depth cue: the lower slabs keep their own colour
                }
            };
            Action retargetSky = () =>
            {
                int index = TowerRefBoard.SkyIndex(board.Height);
                Color top = TowerSkyTop(board.Palette, index), bottom = TowerSkyBottom(board.Palette, index);
                if (top == skyTopTo && bottom == skyBottomTo) return;
                skyTopFrom = Color.Lerp(skyTopFrom, skyTopTo, skyBlend); skyBottomFrom = Color.Lerp(skyBottomFrom, skyBottomTo, skyBlend);
                skyTopTo = top; skyBottomTo = bottom; skyBlend = fxOn ? 0 : 1;
            };

            Action applyDecor = () =>
            {
                float rise = Mathf.Max(0, camY - startCam);
                earth.anchoredPosition = new Vector2(0, -Mathf.Min(4000, rise * 80));           // backgroundElementVerticalMovementGain 80 [D]
                float stars = .25f + .75f * Mathf.Clamp01(rise / 25f);
                for (int g = 0; g < 3; g++) starGroups[g].alpha = stars;
            };

            Action log = () =>
            {
                Debug.Log("ReferenceTower tier=" + tier + " height=" + board.Height + " score=" + board.Score + " best=" + Mathf.Max(0, Best(bestKey))
                    + " perfect=" + board.PerfectStreak + " bestPerfect=" + board.BestStreak + " over=" + board.IsOver + " revived=" + board.Revived
                    + " axis=" + (board.MoveOnX ? "X" : "Z") + " pos=" + board.Position.ToString("0.00") + " speed=" + board.Speed.ToString("0.00")
                    + " top=" + board.Top.W.ToString("0.00") + "x" + board.Top.D.ToString("0.00") + " palette=" + board.Palette);
            };

            Action updateScores = () =>
            {
                if (board.Score > Best(bestKey)) RecordBest(bestKey, board.Score, false);
                pills[0].text = board.Score.ToString();
                pills[1].text = Mathf.Max(0, Best(bestKey)).ToString();
                streakFigure.text = board.PerfectStreak.ToString();
            };

            // ---- Effects (screen-space overlays that follow the projected world points) ----
            Action<int, bool, int> perfectFx = (index, grew, streak) =>
            {
                if (!fxOn) return;
                var slab = board.Stacks[index];
                float seam = index - .5f;      // PerfectEffectSimplePrefab lies at y -0.49 under the placed slab [D]
                int rings = grew ? 3 : 1;      // tutorial bordersSize first/second/third borders
                for (int r = 0; r < rings; r++)
                {
                    var ring = TowerQuad(fx, "Tower.PerfectRing", Color.white, H); ring.Inner = new Vector2[4]; ring.InnerAlpha = 1; ring.OuterAlpha = 0;
                    float delay = r * .12f, life = grew ? .6f : .5f, time = -delay;  // perfectEffectDelayUntilClose 0.5 / bonus 0.6 [D]
                    var target = ring;
                    effects.Add(dt =>
                    {
                        time += dt;
                        if (target == null) return false;
                        if (time < 0) { target.color = new Color(1, 1, 1, 0); return true; }
                        float t = Mathf.Clamp01(time / life), e = 1 - (1 - t) * (1 - t);
                        float grow = 1 + (grew ? .9f : .55f) * e, thick = .32f + .25f * e;
                        float hw = slab.W / 2 * grow, hd = slab.D / 2 * grow;
                        TowerSetSquare(target.Outer, toPage, slab.X, seam, slab.Z, hw + thick, hd + thick);
                        TowerSetSquare(target.Inner, toPage, slab.X, seam, slab.Z, hw, hd);
                        target.color = new Color(1, 1, 1, 1 - t);
                        target.SetVerticesDirty();
                        if (t >= 1) { Destroy(target.gameObject); return false; }
                        return true;
                    });
                }
                Vector2 centre = toPage(new Vector3(slab.X, index + .5f, slab.Z));
                float ppu = H / 24f;   // orthographic size 12 -> 24 world units per screen height
                // Effects follow the placed slab while the camera keeps rising.
                var anchor = new Vector3(slab.X, index + .5f, slab.Z);
                var follow = new GameObject("Tower.FxFollow", typeof(RectTransform)).GetComponent<RectTransform>();
                follow.SetParent(fx, false); follow.anchorMin = follow.anchorMax = new Vector2(0, 1); follow.pivot = new Vector2(0, 1); follow.sizeDelta = Vector2.zero;
                Vector2 followStart = toPage(anchor); float followAge = 0;
                effects.Add(dt =>
                {
                    followAge += dt;
                    if (follow == null) return false;
                    var now = toPage(anchor); follow.anchoredPosition = new Vector2(now.x - followStart.x, -(now.y - followStart.y));
                    if (followAge > .3f && follow.childCount == 0) { Destroy(follow.gameObject); return false; }
                    return true;
                });
                Vector2 upPage = toPage(anchor + Vector3.up) - followStart;
                var glow = Art.Glow != null ? Art.Glow : ReviewDisc();
                // PerfectSimplePlacement (3) [D]: 33 glow dots from the slab's edges (BoxEdge
                // 6.4 x 6.4), speed 5 u/s for 1 s (direction up [I]), size 0.054 -> 0.11
                // units, colour #FFD2FC -> #F9FF8F, alpha 0 -> 0.56 (19 %) -> 0.
                for (int i = 0; i < 33; i++)
                {
                    float e = UnityEngine.Random.value * 4; int side = Mathf.Min(3, (int)e); float f = e - side;
                    float ex = side == 0 ? -slab.W / 2 + f * slab.W : side == 1 ? slab.W / 2 : side == 2 ? slab.W / 2 - f * slab.W : -slab.W / 2;
                    float ez = side == 0 ? -slab.D / 2 : side == 1 ? -slab.D / 2 + f * slab.D : side == 2 ? slab.D / 2 : slab.D / 2 - f * slab.D;
                    var at = toPage(new Vector3(slab.X + ex, index + .5f, slab.Z + ez));
                    var p = CardKitFxSprite(follow, glow, Color.white, at.x, at.y, Mathf.Max(6, .22f * ppu));
                    p.name = "Tower.PerfectSpark"; p.Life = 1;
                    p.Velocity = new Vector2(upPage.x, -upPage.y) * 5;
                    p.Size = new AnimationCurve(new Keyframe(0, .49f, 0, 0), new Keyframe(.19f, .5f, .4f, .4f), new Keyframe(1, 1, 0, 0));
                    p.Blend = true; p.From = new Color32(255, 210, 252, 255); p.To = new Color32(249, 255, 143, 255);
                    p.AlphaIn = .19f; p.AlphaHold = .19f; p.AlphaOut = 1; p.StartAlpha = .56f;
                }
                if (streak >= 2)
                {
                    // PerfectStackFeedback: isometric diamond on the top face with the streak counter (white, CocogooseNarrow -> menu font).
                    var diamond = TowerQuad(fx, "Tower.PerfectDiamond", new Color(1, 1, 1, .35f), H);
                    var label = ReviewText(fx, streak.ToString(), centre.x - 120, centre.y - 50, 240, 100, 64, Color.white);
                    label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "Tower.PerfectCounter";
                    var outline = label.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(0, 0, 0, .6f); outline.effectDistance = new Vector2(3, -3); // contrast on light slabs (designed)
                    UiMotion.Pop(label, 0, .22f);
                    float time = 0;
                    effects.Add(dt =>
                    {
                        time += dt;
                        if (diamond == null || label == null) return false;
                        float t = Mathf.Clamp01(time / .7f);
                        TowerSetSquare(diamond.Outer, toPage, slab.X, index + .5f, slab.Z, slab.W / 2, slab.D / 2);
                        diamond.color = new Color(1, 1, 1, .35f * (1 - t)); diamond.SetVerticesDirty();
                        Vector2 c = toPage(new Vector3(slab.X, index + .5f, slab.Z));
                        label.rectTransform.anchoredPosition = new Vector2(c.x - 120, -(c.y - 50) + 40 * t);
                        label.color = new Color(1, 1, 1, t < .6f ? 1 : 1 - (t - .6f) / .4f);
                        if (t >= 1) { Destroy(diamond.gameObject); Destroy(label.gameObject); return false; }
                        return true;
                    });
                }
                if (grew)
                {
                    // PerfectEffectBonusAltPrefab [D]: PerfectPlacement/Flash = #FF00AB glow
                    // 7 units, size 0.46 -> 1 (ease-out), alpha 0 -> 0.87 (18 %) -> 0 over
                    // 0.6 s; PerfectPlacement = 16 sparks from the slab edges (speed up
                    // to 21 u/s, limited to 1 u/s, dampen 0.4, drag 2.38), 0.18-0.3 units,
                    // #FFD2FC -> #F9FF8F, life 0.5 s, cream #FFFAB1 trails. (FireworksWin
                    // and Explosion are inactive in the prefab: no gold star burst.)
                    if (Art.Glow != null)
                    {
                        var flash = CardKitFxSprite(follow, Art.Glow, new Color32(255, 0, 171, 210), centre.x, centre.y, 7 * ppu);
                        flash.name = "Tower.BonusFlash"; flash.Life = .6f; flash.AlphaIn = .18f; flash.AlphaHold = .18f; flash.AlphaOut = 1; flash.StartAlpha = .87f;
                        flash.Size = new AnimationCurve(new Keyframe(0, .463f, 1.58f, 1.58f), new Keyframe(1, 1, 0, 0));
                    }
                    var dot = ReviewDisc();
                    for (int i = 0; i < 16; i++)
                    {
                        float e = UnityEngine.Random.value * 4; int side = Mathf.Min(3, (int)e); float f = e - side;
                        float ex = side == 0 ? -slab.W / 2 + f * slab.W : side == 1 ? slab.W / 2 : side == 2 ? slab.W / 2 - f * slab.W : -slab.W / 2;
                        float ez = side == 0 ? -slab.D / 2 : side == 1 ? -slab.D / 2 + f * slab.D : side == 2 ? slab.D / 2 : slab.D / 2 - f * slab.D;
                        var at = toPage(new Vector3(slab.X + ex, index + .5f, slab.Z + ez));
                        var outPage = toPage(new Vector3(slab.X + ex * 1.2f, index + .5f, slab.Z + ez * 1.2f)) - at;
                        var p = CardKitFxSprite(follow, glow, Color.white, at.x, at.y, (.6f + UnityEngine.Random.value * .4f) * .3f * ppu * 2);
                        p.name = "Tower.BonusSpark"; p.Life = .5f;
                        p.Velocity = new Vector2(outPage.x, -outPage.y).normalized * UnityEngine.Random.Range(.06f, 21.1f) * ppu;
                        p.Limit = 1 * ppu; p.LimitEnd = 100; p.Dampen = .4f;
                        p.Blend = true; p.From = new Color32(255, 210, 252, 255); p.To = new Color32(249, 255, 143, 255);
                        p.AlphaIn = .01f; p.AlphaHold = .01f; p.AlphaOut = 1;
                        p.TrailSprite = dot; p.TrailEvery = .08f * ppu; p.TrailSize = .2f * ppu; p.TrailTint = new Color32(255, 250, 177, 255); p.TrailAlpha = .59f; p.TrailLife = .4f;
                    }
                }
            };

            // Placed slab "Brighten" flash and size change (DoExpand) for growth / revive.
            Action<TowerSlabView, Vector3, Vector3> brighten = (view, fromScale, toScale) =>
            {
                if (view == null) return;
                if (!fxOn) { view.Go.transform.localScale = toScale; return; }
                float time = 0;
                effects.Add(dt =>
                {
                    time += dt;
                    if (view.Go == null) return false;
                    float t = Mathf.Clamp01(time / .25f);
                    TowerFillCube(view.Mesh, view.Color, .45f * (1 - t));
                    view.Go.transform.localScale = Vector3.Lerp(fromScale, toScale, 1 - (1 - t) * (1 - t));
                    return t < 1;
                });
            };

            Action<TowerRefSlab, float, Color, Vector3> spawnFall = (piece, y, color, outward) =>
            {
                if (!fxOn || piece == null) return;
                var v = makeView(color); v.Go.name = "Tower.Lost";
                placeView(v, piece, y);
                // StackLost: rigidbody with gravity, a short outward slice push (sliceTime 0.2, sliceForce 450) [D]; here a simple simulation.
                falls.Add(new TowerFall { View = v, Velocity = outward * 3.2f + new Vector3(0, 1.2f, 0), Axis = Vector3.Cross(Vector3.up, outward).normalized, Spin = 110 });
            };

            // ---- Game flow ----
            Action showScoreCard = () =>
            {
                finished = true;
                int score = board.Score, best = Mathf.Max(0, Best(bestKey));
                bool newBest = score > 0 && score >= best && score > bestAtStart;
                AnalyticsLoss(id, score);
                // The finished score is recorded; the next visit starts a new tower.
                SaveStore.Write(saveKey, TowerRefNew(tier).Save());
                Debug.Log("ReferenceTower gameover score=" + score + " best=" + best + " height=" + board.Height);
                NumbersGameOver("Tower", tier, score, best, newBest, () => { fresh(); AnalyticsNextLevel(id); }, () => { _towerRef = null; BackToLobby(id); });
            };

            Action revived = () =>
            {
                if (!alive() || !board.Revive()) return;
                finished = false;
                save();
                var top = views.Count > 0 ? views[views.Count - 1] : null;
                if (top != null)
                {
                    Vector3 from = top.Go.transform.localScale, to = new Vector3(board.Top.W, TowerRefBoard.SlabHeight, board.Top.D);
                    brighten(top, from, to);
                }
                movingView = makeView(Grape.Reward); movingView.Go.name = "Tower.Moving";
                placeView(movingView, board.Moving, board.Stacks.Count);
                Play(Sfx.Good);
                updateScores(); log();
            };

            Action gameOver = () =>
            {
                finished = true;
                save(); log();
                AnalyticsScore(id, board.Score);
                Play(Sfx.Bad);
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.1f, () =>
                {
                    if (board.CanRevive)
                    {
                        // APK: ControllerTower.Revive + ReviveSizeReset; offline Save me revives directly.
                        ShowLevelFailed(revived, () =>
                        {
                            // Score game: skip the shell's LEVEL FAILED card and show the score result.
                            _screenSession++;
                            board.Revived = true; save();
                            showScoreCard();
                        }, fresh, () => { _towerRef = null; BackToLobby(id); });
                    }
                    else showScoreCard();
                }));
            };

            float lastTap = -10;
            Action place = () =>
            {
                if (!alive() || finished || board.IsOver || _root.Find("ConfirmationOverlay") != null) return;
                if (realtime && Time.unscaledTime - lastTap < .08f) return;                    // tap debounce (ControllerTower._tapDebounceTimer [M])
                lastTap = Time.unscaledTime;
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                int index = board.Stacks.Count;   // index of the slab being placed
                var moving = board.Moving;
                var color = TowerStackColor(board.Palette, index);   // the gold moving slab takes its stack colour on landing
                var result = board.Place();
                if (result == null) return;
                Vector3 outward = result.OnX ? new Vector3(Mathf.Sign(result.Offset), 0, 0) : new Vector3(0, 0, Mathf.Sign(result.Offset));
                if (result.Kind == TowerRefResult.Miss)
                {
                    if (movingView != null) { dropView(movingView); movingView = null; }
                    spawnFall(moving, index, color, outward);
                    updateScores(); gameOver();
                    return;
                }
                // The moving slab becomes the placed slab.
                var placedView = movingView ?? makeView(color);
                movingView = null;
                placedView.Color = color; TowerFillCube(placedView.Mesh, color, 0);
                placedView.Go.name = "Tower.Slab." + index;
                Vector3 previousScale = new Vector3(moving.W, TowerRefBoard.SlabHeight, moving.D);
                placeView(placedView, result.Placed, index);
                views.Add(placedView); trimViews();
                if (result.Grew) brighten(placedView, previousScale, placedView.Go.transform.localScale);
                else brighten(placedView, placedView.Go.transform.localScale, placedView.Go.transform.localScale);
                if (result.Lost != null) spawnFall(result.Lost, index, color, outward);
                movingView = makeView(Grape.Reward); movingView.Go.name = "Tower.Moving";
                placeView(movingView, board.Moving, board.Stacks.Count);
                if (result.Kind == TowerRefResult.Perfect)
                {
                    Play(result.Grew ? Sfx.Merge : Sfx.Good);                                   // perfectSound "Medal" / growSound "stone-slide"
                    perfectFx(index, result.Grew, result.Streak);
                }
                else Play(Sfx.Place);                                                         // sliceSounds Palla/Scacchi
                if (fxOn) UiMotion.Pop(pills[0], 0, .18f);
                retargetSky();
                updateScores(); save(); log();
                if (!realtime) { camY = board.Height - 3.5f; placeCamera(); applySky(); applyDecor(); }
            };

            tapArea.Down = place;
            tapButton.onClick.AddListener(() => { if (tapArea.ConsumeDown()) return; place(); });

            // ---- Per-frame driver (no real-time movement in instant/test mode) ----
            var driver = UiMotion.Ensure<TowerRefDriver>(page.gameObject);
            float twinkle = 0, shootTimer = 6;
            driver.Key = () =>
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null) return;
                place();
            };
            driver.Cleanup = () =>
            {
                if (cam != null) cam.targetTexture = null;
                if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
                if (world != null) Destroy(world);
                foreach (var v in views) if (v.Mesh != null) Destroy(v.Mesh);
                foreach (var f in falls) if (f.View.Mesh != null) Destroy(f.View.Mesh);
                if (movingView != null && movingView.Mesh != null) Destroy(movingView.Mesh);
                if (baseView.Mesh != null) Destroy(baseView.Mesh);
                if (material != null) Destroy(material);
            };
            driver.Tick = dt =>
            {
                if (world == null) return;
                makeTexture();
                if (movingView != null && !board.IsOver) placeView(movingView, board.Moving, board.Stacks.Count);
                if (!realtime) return;   // tests drive the slider with _towerRef.SetPosition / Advance
                dt = Mathf.Min(dt, .05f);
                bool playing = alive() && !finished && !board.IsOver && _root.Find("ConfirmationOverlay") == null;
                if (playing) board.Advance(dt);
                if (movingView != null && !board.IsOver) placeView(movingView, board.Moving, board.Stacks.Count);
                float target = board.Height - 3.5f;
                camY = fxOn ? Mathf.Lerp(camY, target, 1 - Mathf.Exp(-dt * 6f)) : target;      // UpdateCameraPos (smoothed rise)
                if (introOffset > 0)
                {
                    introTime += dt;                                                          // startAnimDuration 1.5, ease 3 (OutSine) [D]
                    float t = Mathf.Clamp01(introTime / 1.5f);
                    introOffset = 8f * (1 - Mathf.Sin(t * Mathf.PI / 2));
                    if (t >= 1) introOffset = 0;
                }
                placeCamera();
                if (skyBlend < 1) skyBlend = Mathf.Min(1, skyBlend + dt);                     // DoFogColorAnim (1 s, designed)
                applySky(); applyDecor();
                for (int i = falls.Count - 1; i >= 0; i--)
                {
                    var f = falls[i];
                    if (f.View.Go == null) { falls.RemoveAt(i); continue; }
                    f.Velocity += new Vector3(0, -30f * dt, 0);
                    var tr = f.View.Go.transform;
                    tr.localPosition += f.Velocity * dt;
                    f.Angle += f.Spin * dt;
                    tr.localRotation = Quaternion.AngleAxis(-f.Angle, f.Axis);
                    if (tr.localPosition.y < camY - 40) { dropView(f.View); falls.RemoveAt(i); }
                }
                for (int i = effects.Count - 1; i >= 0; i--)
                    if (!effects[i](dt)) effects.RemoveAt(i);
                if (fxOn)
                {
                    twinkle += dt;
                    float stars = .25f + .75f * Mathf.Clamp01(Mathf.Max(0, camY - startCam) / 25f);
                    for (int g = 0; g < 3; g++) starGroups[g].alpha = stars * (.65f + .35f * Mathf.Sin(twinkle * 1.3f + g * 2.1f));
                    if (shootingStar != null)
                    {
                        // Background Elements/Shooting star: an occasional streak across the upper sky.
                        shootTimer -= dt;
                        // Shooting star velocityOverLifetime (-2, -2) [D]: it travels down and to the LEFT.
                        if (shootTimer <= 0 && !shootingStar.gameObject.activeSelf) { shootingStar.gameObject.SetActive(true); shootingStar.anchoredPosition = new Vector2(840, -260); }
                        if (shootingStar.gameObject.activeSelf)
                        {
                            shootingStar.anchoredPosition += new Vector2(-900, -400) * dt;
                            if (shootingStar.anchoredPosition.x < -140) { shootingStar.gameObject.SetActive(false); shootTimer = 7 + (float)starRandom.NextDouble() * 5; }
                        }
                    }
                }
            };

            // ---- Initial render ----
            rebuildViews();
            placeCamera(); applySky(); applyDecor();
            updateScores(); save(); log();
            if (board.IsOver) { finished = true; gameOver(); }
        }

        // Nested canvas so per-frame effect/twinkle changes only rebuild this layer (WebGL budget).
        private static RectTransform TowerSubCanvas(RectTransform page, string name, float height)
        {
            var layer = new GameObject(name, typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, 0, 720, height);
            return layer;
        }

        private static TowerQuadGraphic TowerQuad(RectTransform parent, string name, Color tint, float height)
        {
            var quad = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TowerQuadGraphic)).GetComponent<TowerQuadGraphic>();
            quad.transform.SetParent(parent, false); quad.raycastTarget = false; quad.color = tint;
            Place(quad.rectTransform, 0, 0, 720, height);
            return quad;
        }

        // Projected corners of a horizontal square (page units, y down).
        private static void TowerSetSquare(Vector2[] corners, Func<Vector3, Vector2> toPage, float x, float y, float z, float hw, float hd)
        {
            corners[0] = toPage(new Vector3(x - hw, y, z - hd));
            corners[1] = toPage(new Vector3(x + hw, y, z - hd));
            corners[2] = toPage(new Vector3(x + hw, y, z + hd));
            corners[3] = toPage(new Vector3(x - hw, y, z + hd));
        }

        // Unit cube with per-face colours: hidden faces first, then right (+X),
        // left (-Z) and top, so the mesh also draws correctly with a no-depth
        // fallback shader. White mixes in for the placement flash.
        private static readonly Vector3[] TowerFaceNormals = { Vector3.down, Vector3.left, Vector3.forward, Vector3.right, Vector3.back, Vector3.up };
        private static readonly float[] TowerFaceShade = { .55f, .6f, .6f, .86f, .7f, 1f };
        private static readonly Vector3[] TowerCubeVerts = new Vector3[24];
        private static readonly Color[] TowerCubeColors = new Color[24];
        private static readonly int[] TowerCubeTris = new int[36];

        private static void TowerFillCube(Mesh mesh, Color color, float flash)
        {
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = TowerFaceNormals[f];
                Vector3 up = Mathf.Abs(n.y) > .5f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(up, -n);
                Vector3 c = n * .5f;
                TowerCubeVerts[f * 4] = c + (-right + up) * .5f;
                TowerCubeVerts[f * 4 + 1] = c + (right + up) * .5f;
                TowerCubeVerts[f * 4 + 2] = c + (right - up) * .5f;
                TowerCubeVerts[f * 4 + 3] = c + (-right - up) * .5f;
                Color shaded = color * TowerFaceShade[f]; shaded.a = 1;
                if (f == 5) shaded = Color.Lerp(shaded, Color.white, .06f);
                if (flash > 0) shaded = Color.Lerp(shaded, Color.white, flash);
                for (int k = 0; k < 4; k++) TowerCubeColors[f * 4 + k] = shaded;
                int t = f * 6, v = f * 4;
                TowerCubeTris[t] = v; TowerCubeTris[t + 1] = v + 1; TowerCubeTris[t + 2] = v + 2;
                TowerCubeTris[t + 3] = v; TowerCubeTris[t + 4] = v + 2; TowerCubeTris[t + 5] = v + 3;
            }
            if (mesh.vertexCount != 24)
            {
                mesh.Clear();
                mesh.vertices = TowerCubeVerts;
                mesh.colors = TowerCubeColors;
                mesh.triangles = TowerCubeTris;
                mesh.RecalculateBounds();
            }
            else mesh.colors = TowerCubeColors;
        }

        // Two-colour vertical gradient (GradientBackground top/bottom colours).
        private sealed class TowerSkyGraphic : MaskableGraphic
        {
            private Color _top = Color.white, _bottom = Color.black;

            public void Set(Color top, Color bottom)
            {
                if (top == _top && bottom == _bottom) return;
                _top = top; _bottom = bottom; SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = rectTransform.rect;
                vh.AddVert(new Vector3(r.xMin, r.yMin), _bottom, Vector2.zero);
                vh.AddVert(new Vector3(r.xMin, r.yMax), _top, Vector2.zero);
                vh.AddVert(new Vector3(r.xMax, r.yMax), _top, Vector2.zero);
                vh.AddVert(new Vector3(r.xMax, r.yMin), _bottom, Vector2.zero);
                vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
            }
        }

        // Filled quad or quad ring from four page-space corners (top-left
        // origin, y down) with separate outer/inner alpha for the soft glow.
        private sealed class TowerQuadGraphic : MaskableGraphic
        {
            public Vector2[] Outer = new Vector2[4];
            public Vector2[] Inner;
            public float OuterAlpha = 1, InnerAlpha = 1;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                Color c = color;
                if (Inner == null)
                {
                    for (int i = 0; i < 4; i++) vh.AddVert(new Vector3(Outer[i].x, -Outer[i].y), c, Vector2.zero);
                    vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
                    return;
                }
                Color outer = new Color(c.r, c.g, c.b, c.a * OuterAlpha), inner = new Color(c.r, c.g, c.b, c.a * InnerAlpha);
                for (int i = 0; i < 4; i++) vh.AddVert(new Vector3(Outer[i].x, -Outer[i].y), outer, Vector2.zero);
                for (int i = 0; i < 4; i++) vh.AddVert(new Vector3(Inner[i].x, -Inner[i].y), inner, Vector2.zero);
                for (int i = 0; i < 4; i++)
                {
                    int a = i, b = (i + 1) % 4;
                    vh.AddTriangle(a, b, 4 + b); vh.AddTriangle(a, 4 + b, 4 + a);
                }
            }
        }

        // Full-screen press area (the original TouchArea reacts on press).
        private sealed class TowerTapArea : MonoBehaviour, IPointerDownHandler
        {
            public Action Down;
            private float _downAt = -10;

            public void OnPointerDown(PointerEventData data)
            {
                _downAt = Time.unscaledTime;
                if (Down != null) Down();
            }

            // True when the click that follows a handled press should be ignored.
            public bool ConsumeDown()
            {
                bool recent = Time.unscaledTime - _downAt < 3f;
                _downAt = -10;
                return recent;
            }
        }

        private sealed class TowerRefDriver : MonoBehaviour
        {
            public Action<float> Tick;
            public Action Key;
            public Action Cleanup;

            private void Update()
            {
                if (Key != null && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) Key();
                if (Tick != null) Tick(Time.unscaledDeltaTime);
            }

            private void OnDestroy()
            {
                var cleanup = Cleanup;
                Cleanup = null; Tick = null; Key = null;
                if (cleanup != null) cleanup();
            }
        }
    }
}
