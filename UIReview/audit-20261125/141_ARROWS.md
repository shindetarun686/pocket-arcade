# 141_ARROWS (Pointers) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferencePointers.cs` (+ `PointerPathGraphic.cs`, `PointerPathModels.cs`) against the original app.
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence used: recording `Screen_Recording_20261124_151334.mp4` (Medium L1, 37 s; frames re-extracted every 1 s for this audit); frame `specs-20261124/frames/ui-matrix/141_ARROWS_151334_t06.015s_gameplay.png` (pixel-sampled); `UIReview/pointers-flow-review-20261124/`; prefab dump `resources.assets__141_ARROWS.json` (`ArrowsController`, `ArrowsProgressBar`, `ArrowsLivesController`, `HintsButtonController`, `EmojiToastView`, `ArrowsPanZoom`); GameInfo flags.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page | `#D4E8E6` [O] | `#D4E8E6` | match | - |
| Back / Restart | white circles 20-114 / 604-700 x 112-207, pink icons [O] | same | match | - |
| Pill | `#9DA3A1` "MEDIUM" [O] | `#9EA8AA` | fixed | `#9DA3A1` |
| "Level N" | `#9A577A` [O] | `#A04E76` | fixed | `#9A577A` |
| Hearts | 3 red hearts 266-454 x 247-289 [O]; `LivesController` with LifeLost animation [D] | same layout | match | - |
| Heart loss | blocked pointer turns red, bumps, heart pops then turns white; the red pointer stays [O 27-31 s] | same | match | - |
| Progress bar | 12 px fill `#A2B6B4` at y 320-331 on a page-coloured track, soft 12 px shadow below [O]; `tweenDuration 1.0`, ease 9 (out-cubic) [D] | visible track `#C8DCDA`, fill `#98AAAA`, hard 5 px shade, jumps instantly | fixed | measured colours/shadow; fill tweens 1.0 s out-cubic |
| Hint button | gold 100 px, 575-675 x 1358-1456 (centre 625,1407), **green video badge** at (660,1442), no caption [O]; `PowerButtonHint` [D] | centre (650,1400), no badge | fixed | `ShellPower` at (625, H-205) with the video badge; offline the hint is free |
| Hint presentation | [?] not used in the recording | free pointer highlighted blue | unknown | kept |
| Grid toggle button | `GridToggleButton` bottom-left [D] but **not visible** in the recording [O] | none | match | - |
| Ad banner | bottom banner [O] | none (offline) | not applicable | - |
| Tap feedback | `clickEffectPrefab` [D], `tapDelayAfterWrongAction 0.35` [D]; visual [?] | rainbow exit with sparkles, red bump | match (O) | kept |
| Emoji toasts | `EmojiToastView` (pop 0.18, show 1.5 s) with "Smart Move!", "Great!"... [D]; none appeared in 37 s of play [O] | none | unknown | trigger rule unknown; not added |
| Board pan/zoom | `ArrowsPanZoom` (zoom-in animation 0.75 s on start, pinch) [D]; the board looked static in the recording [O] | static board | unknown | not added |
| Level complete | `celebrationParticlesPrefab` "Confetti" in `ConfettiContainer` + shared `NextLevel` transition [D]; not recorded [?] | straight to the shared praise after 0.25 s | fixed (partly) | independent confetti shower, then the shared praise after 0.9 s (timing [I]) |
| Failure (3 lives lost) | not recorded; `forceShowPlayAgainInGameOver = 1` [F]; shared shell failure flow [I] | own "Out of lives" card with TRY AGAIN / SKIP LEVEL | fixed | shared `ShowLevelFailed`: Save me (offline: +1 life, continue) / No thanks -> LEVEL FAILED with Home / PLAY AGAIN. Re-entering a level with 0 lives reopens it |
| Tutorial hand | none [O]; `tutorialRunsInGame 0` [F] | none | match | - |
| How to play | 3 pages [F], `_TUTORIAL` TextStep01-03 [D] | identical | match | - |
| Settings | "Visual Effects: Sparkle trail" [D] | sparkles always on | unknown | settings screen is shared |

Unknown: hint visual, emoji-toast trigger, zoom animation, confetti timing, level-complete and game-over screens (never recorded), sparkle-trail setting.

Tests: `Pointers.Hint`, `Pointers.Restart`, `Pointers.Back`, `Pointers.Path.N`, `Pointers.Board`, `Pointers.Heart.N` unchanged (the hint is now a `ShellPower` button with the same name; `Capture-PointersFlow.cjs` clicks (650, H-212), which is still inside it). The video badge is `Pointers.Hint.Video`.
