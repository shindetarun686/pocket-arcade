# 1_PINGPONG — Ping Pong (APK evidence sheet, 2026-11-26)

Labels: **[D]** direct serialized APK data / metadata / localisation, **[F]** GameInfo flag, **[I]** inferred or independently designed, **[?]** unknown.
No runtime recording exists for this game. Nothing below is runtime-verified.

Probe outputs (read-only, scratch `scratchpad/apk-pingpong/`): `trees/resources.assets__1_PINGPONG(.json|_TUTORIAL.json)` (apk-ui `dump_trees.py`), `pp_full.json` (full 3D transforms, colliders, camera, trail, all custom fields — `tools/probe_pp.py`), `sprites/` (Racchetta, Cerchio_128_Bucato, Bordo — `tools/export_pp.py`). Roots in `apk-ui/roots.json`: `1_PINGPONG` (resources.assets Transform 97170, 40 nodes) and `1_PINGPONG_TUTORIAL` (97171, 60 nodes). There is **no `1_PINGPONG_SETTINGS`** root.

## GameInfo [F] (`catalog-gameinfo-config.json`, sharedassets1.assets 228)
title "Ping Pong"; isTwoPlayer=1, canPlayVsHuman=1, supportsSoloMode=0, soloModeUsesDifficulty=1, disableDifficultySelect=0, **hasMinigameSettings=0 (no gear)**, hasTutorial=1 (tutorialIsPaged, **3 pages**, marker indexes 0/2/4), hasTwoPlayerScore=1, isLevelBased=0, hasStatistics=0, pvpScorePosition=1, pvpExitPosition=1, gameColor (1.0, 0.749, 0.184) = **#FFBF2F** (matches SetupScreenData).
Description (setup screen): "Use your finger to move the racket and to spin the ball. Get 7 points to win!" (matches SetupScreenData).
=> Setup layout: **Versus (PLAY VS. BOT / PLAY VS. FRIEND)**, no gear, "?" shown. SetupScreenData currently has `(5, false, true, ...)` — should be `(3, true, false, true, false, "#FFBF2F", ...)`.

## Difficulty tiers
- [D] `ControllerPingPong`: `difficultyInvervalEasy (0.3, 0.5)`, `difficultyInvervalMedium (0.4, 0.6)`, `difficultyInvervalHard (0.85, 1.0)`, `difficultyInvervalOnline (0, 0)`, `difficultyRandomVariationPercentage 0.2`, `differenceOfScoreForExtremeDifficulty 3`, fields `difficultyRandomSelectedAtStart`, `difficultyRandom(Inverse)`, `difficultyValue(Inverse)`.
- **Tier count: 3 (Easy / Medium / Hard)** [D three intervals + F disableDifficultySelect=0]. No Extra/Ultra.
- [D] `RacchettaBLU` (CPU=1): `velocitaCPU 0.15`, `intervalloVelocitaCPU (0.15, 0.2)`; `RacchettaROSSA` (player): `velocitaCPU 2.0`, interval (0, 0).
- [I] Ours: base difficulty drawn once per match inside the interval, ±20 % per shot; lead of 3 lifts the bot to min(1, tier max + 0.25); bot aim error ±((1−d)·5.5 + playerPower·2.4 + 0.08·rally), reaction delay (1−d)·0.45 s, speed cap 4+8d u/s, lerp 0.15–0.2 per tick, wide-error chance (1−d)·0.25 per bot shot.

## Scene (PingPongShared) — world units, Y up, camera looking straight down
- [D] Main Camera: orthographic **size 20**, position (0, 15, −0.04), rotation 90° about X (top-down), clear colour **#FBCF6E**; DarkModeToggler dark colour **#3D3729**. SbloccaFPS maxFPS 60.
- [D] Tavolo (BoxCollider 12.16 × 1.2 × 21.92): Campo_Bordo (Bordo sliced 8.18 × 14.7 ×1.5 = **12.27 × 22.05**, black, square 50-px frame), Campo_Fill (Quad sliced **10.969 × 20.756**, **#76CA3E**), LineaBianca (Quad 4 × 129.73 → **0.64 × 20.76**, white, along the table), ReteBordo (Quad 68.68 × 5.03 → **10.99 × 0.80**, black) + ReteInterno (68.68 × 1.24 → **10.99 × 0.20**, white) across the middle. Sorting: frame 0, fill 1, line 2, net 4/5, trail 6, shadows 8, ball 80/81, rackets 100.
- [D] Rackets: RacchettaROSSA (giocatore 1, player) at **(0, 2, −12)**, sprite **Racchetta** (464×592 rect, 414×542 visible, 100 px/u) tinted **#FF5F57**, head toward the net; RacchettaBLU (giocatore 2, CPU) at (0, 2.89, **+12**), tinted **#00D0FF**, sprite turned 180°. MeshRenderer disabled (sprites only). CapsuleCollider radius **1.67**, height 10, centre **±0.66 toward the table**. Shadows OmbraRacchetta1/2: same sprite, **#00000033**, local (+0.5, −2, 0) → 0.5 u to the right on the table, visible only inside the table SpriteMask.
- [D] Racchetta fields: `lerpVelocitaRacchetta 0.5`, `altezzaRacchetta 2`, `numeroSampleVettoreTiro 30`, `secondiSuCuiFareIlSampling 0.2`, `angoloMassimoConsentitoGesture 15`, `parametri {spin, direzione, potenza}`.
- [D] Pallina at serve (0, 2, −8): `raggioPallina 0.4`, `tempoAnimazione(Iniziale) 0.9`, Bezier (CurvaTraiettoria: start (0,0,−6), handles (0, 3.99, −3.53) / (0, 2.86, 4.67), end (1.5, 0, 7), group turned 180° about Y), `modificatoreDirezione 8`, `modificatoreSpin 0.3`, `modificatorePotenza 7`, `coefficienteRimbalzo 30`, `altezzaArco 6`, `curvaAnimazione` Hermite (0,0 slope 1.3627) → (1,1 slope 0.3368), `coordinataPavimento −6`, centre points (0, −6, ±5), serve positions **(0, 2, ±8)**, `suoniPallina` = AudioClip **"PingPong1"** (0.10 s), `isServing`.
- [D] Ball look: Sprite/Bordo = Cerchio_128_Bucato (ring) ×0.18 black (≈1.86 u), Dentro = Cerchio_128 ×0.1 white (≈1.02 u); ScalaInBaseAdAltezza (axis Y): height 1→5 scale 1.0→1.4, height −1→−5 scale 1.0→0.7. OmbraPallina: Cerchio_128 ×0.2 (2.05 u) #00000033, `modificatoreAltezza 0.8`, masked to the table. OmbraPallinaSotto: Cerchio_1024 ×0.12 (1.23 u) #00000033 at local (+0.3, −3.5), sorting −10 (floor, under the table). TrailPallina: time **0.3 s**, width 1.5 → 0, white, alpha 0 → 1 (at 57 %) → 1.
- [D] Touch: TriggerGiocatoreSUD (box 30 × 25 centred z −13 → bottom half) → `RacchettaROSSA.OnKeep / OnRelease`; TriggerGiocatoreNORD (same, turned 180° → top half) → RacchettaBLU. Touchable thresholds: drag 0.01, swipe 0.03 / 0.3 s.
- [D] Vincoli DX/SX: AncoraAiBordi right/left on the camera → racket x limited to the screen edges (±9.24 on the authored aspect).
- [D] ControllerPingPong: `scoreToWin 7`, `isVsComputer`, `gameRotationSinglePlayer/MultiplayerPlayer 0`, `playerControlsOpponent`.
- [D] Metadata member names (small-batch REA bundle): `PallinaCaduta`, `posizionePallinaCPU`, `ultimoCollisoreToccato`, `tweenPallina`, `altezzaPallinaDalSuolo`, `RacchettaNord/Sud`, `TipoCollisore` (Collisore types 0 = blue racket, 1 = red racket, 2 = table).
- [?] Who serves after a point, deuce/win-by-2, net collision, exact shot formula, CPU tracking formula, in-game sounds besides PingPong1, point-scored effects.

## HUD / flow
- [F] hasTwoPlayerScore=1 → the shared YOU vs BOT bar shows the match points (tutorial TutorialScore: dark pill #48333B, "You" #FF5F56 / "Bot" #00C1EF, scores #FE5E56 / #05B7E1, "VS" white). Friend mode: shell PvP layout with score disc and EXIT at the middle (pvpScorePosition 1 / pvpExitPosition 1).
- [D] Tutorial victory screen ("You win!" #CF463E, medal with ribbon and gold "1") = the shell's VictoryWithButtons (already in `VersusRoundEnd`).
- [I] Our flow: you serve first; the point loser serves next; the ball hovers at the serve position until the server's racket meets it; bot serves 0.8 s after the point pause (0.9 s); no restart button (duel layout).

## Tutorial pages (1_PINGPONG_TUTORIAL, TextStep01–04, 3 pages) [D texts, I grouping]
1. Move your finger on the screen to control the paddle / Time your swipe to control speed and direction
2. Who makes the opponet not hit the ball gain a point
3. First player to score 7 points wins!
(Original spelling "opponet" kept. 4 text objects on 3 pages with markers 0/2/4 — grouping 1+2 / 3 / 4 is [I].) Tutorial scene: green table 90×150 with black outline, white centre line and net, red racket bottom, blue racket top, ball #FFFFFF with black outline and #0000001E shadow, score "You 6 VS Bot 0", tutorial hand (Mano) and victory medal.

## Sprites imported
`Assets/Resources/PingPong/Racchetta.png` (resources.assets 6027, 414×542 visible, SHA-256 35be711b…b3f7; new GUID). Ball, shadows, table and net are drawn with discs/quads as in the original (Cerchio/Quad primitives). Redistribution rights not established.
