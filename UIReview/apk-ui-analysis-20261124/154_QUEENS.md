# 154_QUEENS — Petdoku: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `154_QUEENS`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based; level text in mauve (shell altLevelTextColor #9C5878; recording #9A577A) [D, R] |
| Level label | 'Level N' mauve [R] |
| Bottom controls | Undo (bottom-left) / MainActionToggle centre (X-cross vs Cat icon) / Hint (bottom-right), PowerButtons with labels [D] |
| Lives / score / timer | TopControls: 'QueensRemaining' pill '0/10' (count green #76CA3E, '/10' #935A5A) + LivesView 3 hearts (Solitaire_Hearts) in white pill [D, R hearts #B50006] |
| Background / theme | camera #F7F2EF; recording page #FDF0ED [D, R] |
| Completion | NextLevelTransition; EveryLevel default title 'GREAT!' [D] |
| Failure | out of hearts -> shell fail/extra life [I] |
| Tutorial / how-to-play | runs in game (tutorialRunsInGame); QueensLocalization2 text e.g. 'Excellent! You now know all the rules!' [F, D] |
| Notable per-game UI | RulesGuide strip (3 pills #F4E3D4: '1 Cat per color', '1 Cat per column and row', 'Cats cannot touch'); EmojiToast; hint modal with APPLY (QueensHintApplyButton prefab); settings: Placement Mode, Pet theme, Random pet, Auto Fill, Colorblind [D, R] |
| Evidence strength | direct object + recording |

## Source objects

- Prefab root `154_QUEENS`: `resources.assets` transform path_id 88786, GameObject path_id 45187, 516 nodes. Root components: `JungleFrog.Games.Queens.QueensController`, `JungleFrog.Games.Queens.QueensView`, `JungleFrog.Games.Queens.QueensEmojiToastController`.
- `154_QUEENS_TUTORIAL`: not present in the bundle.
- `154_QUEENS_SETTINGS`: `resources.assets` transform 224395, 178 nodes.
- GameInfo `154_QUEENS`: `sharedassets1.assets` path_id 222 (see `catalog-gameinfo-config.json`).
- Camera `154_QUEENS/Camera` (path_id 104790): clear colour `#F7F2EFFF`, orthographic size 5.0. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/154_QUEENS.md` [R].

## GameInfo UI flags [F]

`gameColor=#925B5A`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=0`, `tutorialNumPages=0`, `tutorialRunsInGame=1`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=1`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
154_QUEENS
  Canvas
    Container
      TopControls
      #RulesGuide
      #RulesGuideWithExample
      EmojiToast
      Queens Board
      PowerButtonUndo
      PowerButtonHint
      MainActionToggle
    DebugInfoText
  Camera
  NextLevelCanvas
    #NextLevel
      #Old
      #EveryLevel
      #Every10s
      #Every100s
      #Every1000s
      #Wisdom
      #EndScreenButtons
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Container/TopControls/QueensRemaining/QueenCount` | 0<color=#935A5A>/10</color> | 12.0 | `#76CA3EFF` | yes | 15797 |
| `iner/RulesGuideWithExample/OneCatPerColorBackground/OneCatPerColorText` | 1 Cat per color | 8.5 | `#1F1A29FF` | yes | 77731 |
| `tainer/RulesGuideWithExample/OneCatPerLineBackground/OneCatPerLineText` | 1 Cat per column and row | 8.5 | `#1F1A29FF` | yes | 77506 |
| `er/RulesGuideWithExample/CatsCannotTouchBackground/CatsCannotTouchText` | Cats cannot touch | 8.5 | `#1F1A29FF` | yes | 9964 |
| `Canvas/Container/PowerButtonUndo/Available/Label` | Undo | 50.0 | `#FFBF2FFF` | yes | 45575 |
| `Canvas/Container/PowerButtonHint/Available/Label` | Hint | 50.0 | `#FFBF2FFF` | yes | 13561 |
| `NextLevelCanvas/NextLevel/EveryLevel/Title` | GREAT! | 122.37 | `#FFB600FF` | yes | 13562 |
| `NextLevelCanvas/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 36847 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/Container/PowerButtonUndo` | JButton,PowerButton | anchor [0.0, 0.0]-[0.0, 0.0] pos [22.0, 32.0] size [128.0, 128.0] scale [0.19, 0.19] | PowerButtonFrame, Undo | Undo | yes |
| `Canvas/Container/PowerButtonHint` | JButton,PowerButton | anchor [1.0, 0.0]-[1.0, 0.0] pos [-22.0, 32.0] size [128.0, 128.0] scale [0.19, 0.19] | PowerButtonFrame, Hint | Hint | yes |
| `LevelCanvas/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `lCanvas/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |

## Level-complete transition (NextLevelTransition / NextLevelElement) [D]

| Variant | Cover | Glow | Title default | Title colour | Size |
|---|---|---|---|---|---|
| Old | `#594064C5` | Alone `#1E172ED9` |  | `#FFBF2FFF` | 122.37 |
| EveryLevel | `#594064C5` | Alone `#37275ED9` | GREAT! | `#FFB600FF` | 122.37 |
| Every10s | `#594064C5` | Alone `#4B1F54D9` | next puzzle | `#E92BC6FF` | 122.37 |
| Every100s | `#406164C5` | Alone `#1C3C36D9` | next puzzle | `#2BE98FFF` | 122.37 |
| Every1000s | `#644046C5` | Alone `#4B2D3DFF` | Level 1000 | `#9BE92BFF` | 122.37 |

Variant selection (every level / every 10th / 100th / 1000th, `Old`, `Wisdom`) is inferred from object names; the runtime praise word replaces the default title (observed: AWESOME!, OUTSTANDING!, CONGRATS!, AMAZING!) [D names, R words, I selection].

## Game settings panel (_SETTINGS prefab) [D]

- `MiniGameSettingsElement/Title`: “Placement Mode” (15.0, `#935B97FF`)
- (hidden) `MiniGameSettingsElement/Description`: “Double tap” (14.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Double tap” (13.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement (1)/Description`: “Long press” (13.0, `#424952FF`)
- `iniGameSettingsElement/MiniGameSettingsOptions/Option1/Title`: “Double tap” (8.65, `#FFFFFFFF`)
- `iniGameSettingsElement/MiniGameSettingsOptions/Option2/Title`: “Long press” (8.75, `#FFFFFFFF`)
- `MiniGameSettingsElement/Title`: “Pet” (15.0, `#935B97FF`)
- (hidden) `MiniGameSettingsElement/Description`: “Theme A” (14.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Theme A” (13.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Theme B” (13.0, `#424952FF`)
- (hidden) `iniGameSettingsElement/MiniGameSettingsOptions/Option1/Title`: “Title” (11.1, `#FFFFFFFF`)
- `MiniGameSettingsElement/RandomPetToggle/Description`: “Random pet” (13.0, `#424952FF`)
- `GameAssistanceSettingsElement/Title`: “Game Assistance” (15.0, `#935B97FF`)
- (hidden) `GameAssistanceSettingsElement/Description`: “Auto Fill” (14.0, `#424952FF`)
- `eAssistanceSettingsElement/AutoFillToggleElement/Description`: “Auto Fill” (13.0, `#424952FF`)
- `ssistanceSettingsElement/ColorblindToggleElement/Description`: “Colorblind mode” (13.0, `#424952FF`)

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×9 (path_id 50), `BackgroundCrown` 112×74 ×7 (path_id 43), `BordoCircle` 278×278 ×12 (path_id 69), `Cat` 153×153 ×5 (path_id 5969), `Cerchio_1024` 1024×1024 ×133 (path_id 25), `Cerchio_128` 128×128 ×96 (path_id 67), `Cerchio_128` 128×128 ×16 (path_id 34), `Hint` 218×218 ×2 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `PowerButtonFrame` 216×216 ×2 (path_id 5955), `Solitaire_Hearts` 192×183 ×3 (path_id 5889), `Solitaire_Hearts_Light` 192×183 ×3 (path_id 6024), `Star2` 118×118 ×3 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×2 (path_id 6010), `TokenValueFreeBackground` 51×98 ×2 (path_id 57), `Undo` 218×218 ×2 (path_id 5905), `UnlockIcon` 313×378 ×2 (path_id 40), `WatchAdIcon` 358×397 ×4 (path_id 58), `Xcross` 100×100 ×25 (path_id 5994), `loader` 500×500 ×4 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/154_QUEENS/Cat__5969.png`, `sprites/154_QUEENS/Solitaire_Hearts_Light__6024.png`, `sprites/154_QUEENS/Solitaire_Hearts__5889.png`, `sprites/154_QUEENS/Xcross__5994.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
