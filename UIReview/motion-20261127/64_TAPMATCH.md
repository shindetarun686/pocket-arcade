# 64_TAPMATCH Tap Match: motion audit (2026-11-27)

No recording exists. Evidence: APK data (`scratchpad/apk-b2-tapmatch/trees/resources.assets__64_TAPMATCH*.json`, `Tile_CollectLastCard.json`), sheet `apk-ui-analysis-20261125/64_TAPMATCH.md`. Re-checked 2026-11-27: the TapMatch scripts carry **no timing fields**. `Layer_FlyIn` is an audio clip (`layerFlyInAudioClip`, volume 0.2), not an animation, so "layers fly in" stays [I]. The solve effect prefab `Tile_CollectLastCard` holds particle systems Light, Dots (active), Ring, Glow, Beam (inactive); module values not dumped [?]. Ours = `PocketArcadeApp.ReferenceTapMatch.cs`.
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Level intro | `Layer_FlyIn` sound at level start [D]; motion [I] | Layers slide up in turn (0.34 s, 0.11 s per layer) | unknown | - |
| Tap a card | `Tile_Click` [D]; motion [?] | 0.13 s lift + 0.2 s fly to the stack slot, stack shifts 0.18 s | unknown | - |
| Uncovered card | Locked tint -> white [D colours]; timing [?] | 0.2 s brighten + pulse | unknown | - |
| Triple solved | `Tile_CollectLastCard` (Light + Dots) + `Tile_Solve` sound [D] | Glow flash, star, coloured dots, 0.07 + 0.27 s collapse | match (look [I]) | - |
| Back / Shuffle powers | Motion [?] | 0.28 s slide back; 0.22 s flip per card | unknown | - |
| Stack full / lose | `Stack_Full` sound, FirstTimeLose bubble [D] | Tray shake + note, Level Failed flow | unknown | - |
| Level complete | Not in data [?] | Three fireworks, shared transition after 1.1 s | unknown | - |

No change: no APK timing exists to compare against and no glitch was found in the code paths.
Compile: PASS.
