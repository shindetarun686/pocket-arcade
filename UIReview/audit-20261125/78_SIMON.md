# Audit 78_SIMON (Sound Memory) vs the original app, 2026-11-25

Evidence: [O] `specs-20261124/78_SIMON.md` (MEDIUM, rounds 1-5, no mistake shown); [D] prefab dump `apk-ui/trees/resources.assets__78_SIMON.json` (Simon fields); [F] GameInfo (`hasSinglePlayerScoreWithHighScore 1`, `hasTutorial 0`); static names (`JungleFrog.Games.Simon.Simon`: `extraLivesUsed`, `DoLose`, `get_GetLifeAnimationCamera`, `dualTapTimeThreshold`, `playbackSpeed*`).

## Key APK data [D]
`playbackSpeedMul 0.85`, `playbackSpeedIncreaseAfter 4`, `playbackSpeedIncreaseStep 0.025`, `playbackSpeedIncreaseLimit 1.15`, `buttonBulgeAmount 1.05`, `dualTapTimeThreshold 0.5`; EASY layout `Easy` (Blue, Green, Red), MEDIUM/HARD layout `MediumHard` (4 pads); `probOfSecondTile` EASY 0, MEDIUM 0, **HARD 0.4**.

## Table

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page `#375874`, Back only, MEDIUM MODE / ALL TIME pills | [O] | same | match | — |
| Wheel, quarter pads (cyan/green/yellow/red), gloss, shadow, SCORE centre | [O] | same | match | — |
| Pads per tier | EASY 3, MEDIUM/HARD 4 [D] | same | match | — |
| **HARD double steps** | 40 % of steps light two pads at once (`probOfSecondTile 0.4`) [D]; both must be pressed [I] | single pads, faster timing (independent) | **fixed** | `SecondPadAt(i)`; both pads light together; either order; round 1 always single [I] |
| **HARD speed** | same speed fields as MEDIUM [D] | lit .27 / pitch .52 s (independent) | **fixed** | HARD = MEDIUM .33 / .64 s |
| **Speed-up** | 0.85 → +0.025 per round after 4 rounds, max 1.15 [D]; rounds 1-4 constant [O] | constant | **fixed** | `PlaybackSpeed`; times scale by 0.85 / speed |
| Pad light: instant pale tint 0.33 s, no scale | [O] (prefab `buttonBulgeAmount 1.05` [D] not visible in the recording) | same | match ([O] wins) | — |
| 1.0 s start / round gap, yellow score flash 0.7 s, ALL TIME ripple once | [O] | same | match | — |
| **Mistake** | `extraLivesUsed`, `GetLifeAnimationCamera` like Hangman, whose loss shows the shared Level Failed / Save Me [D-names + O analogy] | own GAME OVER card, no Save Me | **fixed** [I] | shared `ShowLevelFailed`: SAVE ME replays the failed round with the score kept; NO THANKS → shared LEVEL FAILED (Home / PLAY AGAIN) |
| Final score screen | never recorded [?] | own card | replaced by the shared final screen | score stays visible in the header and wheel |
| Dual-tap time limit | `dualTapTimeThreshold 0.5` [D]; meaning [?] | — | not enforced | listed as unknown |
| Best per difficulty | [?] | one best for all tiers | unknown | — |
| Setup: PLAY only, no "?" | [O]/[F] | shared lobby | not mine | — |

## Saves
`soundmemory.v2` format unchanged. The double-step pads come from a second seeded generator, so the first pads of every existing save are the same as before. A game saved as over (closed during the modal) still starts a new game on return.

## Names
Unchanged: `Reference.SoundMemory`, `SoundMemory.Back`, `SoundMemory.Cell.<i>`, `SoundMemory.Score`, `PadAt`. New model members: `SecondPadAt`, `PlaybackSpeed`, `Revive`, `ExtraLivesUsed`, `TierSecondPadChance`. Removed: `SoundMemory.GameOver*` objects. Log adds `ReferenceSoundMemory saveMe score=N lives=N`.
