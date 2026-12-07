# 49_MEMORY Memory: motion audit (2026-11-27)

Evidence: [O] `WhatsApp Video 2026-11-24 at 3.24.33 PM (1).mp4` via `specs-20261124/49_MEMORY.md` and its strips (re-checked `anim_3.678-5.924s_deal.png`); [D] APK `maxCardAngle 8`, `Red/Blue Leave Point` (already in the code); ours: `PocketArcadeApp.ReferenceMemory.cs` + `PocketArcadeApp.ReferenceVersus.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Deal | cards fly from a stack near (330,780), upper rows first, ~75 ms apart, slight overshoot, 1.67 s for 22 cards [O] | 75 ms stagger, 0.32 s back-ease flight, ~1.9 s for 22 | match (0.2 s longer in total) | - |
| First turn | page brightens over ~1 s, arc grows 0.17 s while the last cards land [O] | blend 1 s starting 0.4 s before the deal ends | match | - |
| Card flip | 3D turn ~0.5 s, edge-on at the middle, projected height x1.16 near edge-on [O] | cos width, 1 + 0.16 sin height, 0.5 s, face swapped at 50 % | match | (hinge drift ~25 px not reproduced; minor) |
| Mismatch | pair held ~1.5 s, both flip back together in 0.45 s while the page blends 0.45 s and the pill fades in 0.17 s [O] | same | match | - |
| Bot timing | first flip 0.83-0.89 s after the pill is shown; flips 1.0 s apart; pill fades ~0.3 s as the first card turns [O] | 0.85 s, 1.0 s, 0.3 s | match | - |
| "Your turn" arc | grows 0.17 s, holds ~0.62 s, fades 0.3 s; drops at once when you tap [O] | grow 0.17 s; **invisible until the fade** (shared bug) | **fixed** (shared) | see `4_TRIS.md` |
| Match | hold 0.65 s, score changes at once, pair straightens/converges/enlarges (0.71 s), holds 0.12 s, rises with acceleration under the score bar; gone 1.4 s after it started [O] | same | match | - |
| Same player keeps the turn | page stays, no pill, next bot flip 0.64 s after the pair leaves [O] | same | match | - |
| Your matched pair, round end, friend mode | not recorded [?] | pair leaves downwards (APK Red Leave Point), shell result [D]/[I] | unknown | - |
