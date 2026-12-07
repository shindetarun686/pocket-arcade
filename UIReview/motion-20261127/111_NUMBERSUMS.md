# 111_NUMBERSUMS Cross Sums: motion audit (2026-11-27)

Evidence: `WhatsApp Video 2026-11-24 at 3.24.34 PM (1).mp4` (spec `specs-20261124/111_NUMBERSUMS.md`), re-measured frame by frame with OpenCV (scripts in the session scratchpad `motion-b/sums_*.py`); APK prefab fields (`apk-ui/trees/resources.assets__111_NUMBERSUMS.json`). Ours = `PocketArcadeApp.ReferenceCrossSums.cs`.
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Entry | Hard cut to the complete board [O] | Same | match | - |
| Touch-down | Digit greys to ~50 % while held [O] | `SumsPress` greys to `#9A9BA0` | match | - |
| Erase (correct) | Digit vanishes on release; grey disc 99 > 84 > 61 > 49 > 31 > 24 > 11 > 0 px at ~0.04 s steps, i.e. 0.30-0.33 s, **fast then slow** (fits 1-(1-t)^1.6); colour `#E8E8EA` to dark slate, already `#5F646E` at +0.12 s [O] | 0.33 s **ease-in** (t^2: still 75 px at mid-time), colour lerp x1.6 (mid grey at +0.12 s) | **fixed** | 0.32 s, size 1-(1-t)^1.6, colour lerp x2.5 |
| Erase (chained) | A second erase can start while the first disc collapses [O] | Same (+0.08/0.05 s stagger for auto-resolved cells) | match | - |
| Mistake cell | Salmon `#FD8479` square appears on the tap frame, digit kept, fades to white in 0.4 s with a darker inner border [O]; **square also swells 109 > 124 px (x1.14) over the first 0.21 s** [O, re-measured] | 0.4 s fade with border, no swell | **fixed** | flash scales 1 > 1.14 (ease-out, first 0.21 s) while fading |
| Heart lost | Heart turns `#FF5A3C`, width 36 > 46 px (x1.28) by +0.16 s, holds to ~+0.25 s, then **shrinks to nothing** by +0.6 s while its centre rises **62 px, accelerating** (~t^1.6); stays opaque; white heart revealed underneath [O, re-measured] | x1.2 grow in 0.16 s, 34 px linear rise, alpha fade, 0.46 s total | **fixed** | 0.6 s: grow to 1.28 (0.16 s), hold, smooth shrink to 0, rise 62·t^1.6, no alpha fade |
| Tap lock after a mistake | `tapDelayAfterWrongAction 0.75` [D] | 0.75 s | match | - |
| Last heart > Level Failed | Modal begins 0.54 s after the last mistake (16.843 > 17.385) [O] | 0.51 s | **fixed** | 0.54 s |
| Level Failed modal | Dim and modal fade in together, 0.28 s [O] | Shared `ShowLevelFailed`: layer fades 0.26 s, **dim appears instantly** | shared issue | reported to lead (not my file) |
| NO THANKS > reset > LEVEL FAILED | Modal vanishes instantly, board resets +0.29 s, final screen fades 0.25 s at +1.24 s after NO THANKS [O] | 0.29 s reset, shared final delay 1.2 s, 0.26 s fade | match | - |
| Erase/Confirm toggle | `handleSlideDuration 0.3`, ease 7 (OutQuad-like) [D] | 0.3 s, ease-out quad | match | - |
| Hint line highlight | `rowColHighlightPulseStartAlpha 0.2`, `PulseTime 0.5` [D] | 0.2 > 1 over 0.5 s, hold, fade | match | - |
| Line complete flash, Confirm ring pop | Not recorded [?] | Independent white frame 0.45 s, ring pop 0.22 s | unknown | - |
| Level complete | Own "Level complete!" popup [D]; `autoWinPreDelay 1.4`, `autoWinTime 0.8` [D, meaning ?]; timing not recorded | 0.75 s then popup 1.5 s, then shared transition | unknown | - |

Compile: PASS (`Tests/Compile-WithoutEditor.ps1`). `SceTween` / `SceHeart` signatures unchanged.
