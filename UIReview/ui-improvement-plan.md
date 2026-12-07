# APK-led Unity UI review and proposed first milestone

18 November 2026. **Inspection and proposal only. No Unity runtime UI, game logic, saves, catalog registrations or build output changed in this review.**

## Recommendation

Keep Unity uGUI and the existing twenty game entry points. Replace the independent paper/green list presentation with an APK-led, illustrated game grid. Approve and validate the main menu first; do not propagate a guessed theme across every screen.

See [main-menu-concept.svg](main-menu-concept.svg) for the proposed composition. It is an annotated design study, **not a screenshot of the original or a modified Unity build**. Original banner images are included for reference only, outside `Assets/`. Two columns, charcoal surface, title treatment, spacing and sample game order are provisional. The APK contains both default/dark-mode objects; its active/default theme is not confirmed.

## Evidence register

| ID | Source | What it establishes / limits |
|---|---|---|
| U1 | `Assets/Scripts/PocketArcadeApp.cs`, `Launch`, `Awake`, `BuildCanvas`, `Clear`, `ShowLauncher`, `Card`, `TopBar`, `Text`, `Button`, `Place`, `Confirm` | Runtime-created uGUI, legacy Text/font, fixed coordinate layout, one-column launcher, shared rectangular controls. Source observation, not original evidence. |
| U2 | `Assets/Scripts/PocketArcadeApp.Catalog.cs` and the six `PocketArcadeApp.*Games/LogicPuzzles.cs` presentation partials | Twenty registered launch actions, per-family screen rendering and existing controls. View/action/model concerns share methods; a visual refactor must preserve callbacks and state. |
| U3 | `Logs/web-preview/launcher.png`, `cross-sums.png`, `launcher-bottom.png`, `last-game.png` | Rendered current Unity Web preview at one desktop viewport. Current light shelf, text icons, generic toolbar, board and instructions. Not an Android or original-app capture. |
| R1 | `../analysis-input/reference/resources/selected-ui-declarations.json`, input SHA-256 `2415163cc945061e48740df166f05cb22745741b162cd4da83a3958b74b99615` | External UnityPy parser's static hierarchy/component evidence. `level1` GamesList **2756**, ScrollView **2741**, Content **2738**, Games **2749**. Games declares `GridLayoutGroup`, `ContentSizeFitter`, `GridLayoutMinColumnsScaler`; Content declares `VerticalLayoutGroup`. Exact runtime column count and spacing are not established. |
| R2 | Same file, GamesList title bar **1424**, settings button **3276**, dark background **4302/4303**, Scrollbar **2737** | Header, settings, default/dark-mode branches and scrollbar declarations. Active theme, icon appearance and final geometry remain unobserved. |
| R3 | `../analysis-input/reference/resources/validated-game-ui-config-header-checked-v2.json`, `level1` GameBannerButton **21000**, **25650** | Checked Cross Sums and Matching Numbers banner links to GameInfo **201**, **221**; title/underline/button and favorite/new/popular badge references. These do not prove badges are visible or how favorites work. Do not invent those functions. |
| R4 | `../analysis-input/reference/resources/ui-review/visual-evidence.json` and six adjacent PNGs | New reference-only UnityPy 1.25.4 decode: six **624 × 800** rounded portrait banner sprites, no decode errors. Sprite objects in `sharedassets1.assets`: Water Sort **86**, Sudoku **87**, Memory **90**, Nuts and Bolts **116**, Cross Sums **128**, Matching Numbers **132**. PNG SHA-256 values are recorded individually. These are packaged art, not full gameplay screenshots. |
| R5 | Same visual evidence, Font names in `resources.assets` **5751–5756** | Packaged names include `15-Brother1816-Black`, language-specific Noto fonts, `PerfectDOSVGA437`, `LiberationSans`. No font bytes exported; exact per-screen font assignment and redistribution rights remain unknown. |
| R6 | `../analysis-input/reference/resources/catalog-gameinfo-config.json` | Checked titles and per-game accent declarations. Cross Sums and Matching Numbers store approximately **#02C1EF**. An accent is not the entire screen palette. Tutorial-page flags/counts are configuration, not observed onboarding. |
| R7 | `original-resource-inventory.md`, REA APK parent `ev_3dc14df22757d4ea8526210d16b59a8082608904c13c8e6fbd07bb86fd41452e`, UnityFS parent `ev_e017be03614d694641a7b7678fb889688c81806df364c21e7fa899b8dc87badf` | Prior byte/container provenance retained in `resource-evidence.json`. REA does not decode Unity SerializedFile object presentation; R1–R6 are separately labeled external-parser evidence. The current REA session had no retained investigation or open target, so no duplicate archive analysis was performed. |

## Existing Unity structure and gaps

`Launch → Awake → BuildCanvas → ShowLauncher → registered game.Open` builds the application without a prefab-based UI scene. `BuildCanvas` uses Screen Space Overlay, a CanvasScaler reference of **1080 × 1920**, width matching, and an initial safe-area calculation. `Place` lays out elements with explicit top-left positions. `Clear` deactivates/destroys the current screen's children; most render functions recreate controls after actions.

- Main menu: oversized brand/subtitle, tall white cards, `SUM`/`10`/`?` text icons and separate small PLAY buttons. Only about four entries fit the visible shelf. Settings is a large bottom button. This diverges structurally from the packaged grid and illustrated banners (U1/U3 versus R1/R4).
- Setup/instructions: not a uniform screen family. Some games expose mode/difficulty/rules controls in gameplay; others place instructions under the board. APK declarations include `GameDifficulty`, `GameModeAndDifficulty`, `SettingsMiniGame` and separate tutorial roots, but their visible flow still needs capture (R1).
- Gameplay: shared generic paper/green toolbar and control vocabulary, with family-specific layouts. Original art demonstrates distinct game identities: cyan numeric puzzles, plum/yellow Memory, purple Water Sort and dark 3D Nuts and Bolts (R4). Banner art is not proof that each actual board uses that exact composition.
- Results/navigation: several results are inline status labels or custom per-game prompts, plus shared confirmation overlays. Original hierarchy has separate GameCanvas result containers, including `GameOverWonScore/ScoreResult`. Exact dialogs, buttons and transitions require screenshots.
- Browser usability: drag scrolling reaches Shikaku; the preceding automated wheel input did not move the shelf. Returning to the launcher recreates it rather than preserving its scroll position (U1/U3). Both are UI/navigation concerns, not game-rule changes.

## Main-menu redesign approach — approve this first

1. **Compact top bar.** Keep the new app identity, move settings into the compact header following the packaged top-left settings placement. Use a sprite/vector-rendered icon with a larger invisible hit area, not a font glyph. Do not add search, categories, currencies or extra navigation without reference evidence.
2. **Illustrated game shelf.** Use a portrait grid of rounded, art-led cards at the source art's **624:800** ratio. Two columns are shown as a phone-layout hypothesis, not recovered fact; runtime captures must settle count, density and breakpoints. Replace tiny separate PLAY controls with a full-card activation target bound to the same existing launch callback.
3. **Game titles over artwork.** Source banners leave room near their tops; checked banner components separately reference title and underline objects. Show a bold short title in this area, with wrapping and contrast checked. Exact title alignment/underline is provisional until the original screen is available.
4. **Theme and accents.** Show the dark-mode variant for this design study, with provisional charcoal shell **#252A32** and white labels. Retain each game's observed illustration/accent character. Do not force all boards to cyan or apply a generic neon/clay design system. Default/light mode remains to be captured.
5. **Reliable browsing.** A clipped vertical ScrollRect, visible scrollbar or equivalent pointer/keyboard alternative, drag threshold, stable card bounds and preserved scroll position on return. Press/focus/disabled states belong to reusable components. All twenty implemented entries remain; sample order in the study is not the original ordering.
6. **Keep preview status honest.** Put development-status text outside the game composition where possible, without hiding essential navigation. Do not simulate original badges, ads, purchases, locks or unavailable games as working features.

The reference-only concept uses original banner art solely to make the proposed hierarchy clear. Production asset strategy must be decided separately: original assets only if authorized/licensed; otherwise independently recreate their visual composition with suitable rights. Do not copy the original app's name/logo or export its font into the build by assumption.

## Unity-compatible implementation, after approval

Stay with **Canvas/uGUI**, not HTML/CSS, React, Tailwind or a UI Toolkit migration. Proposed presentation-only hierarchy:

```text
AppCanvas
  SafeAreaRoot
    HeaderView
    LauncherScrollView (ScrollRect + RectMask2D)
      Content (GridLayoutGroup / responsive sizing)
        GameCardView × existing 20 registrations
      Scrollbar
  ModalLayer
  PreviewNoticeLayer
```

- `UITheme` ScriptableObject: semantic shell/surface/text/accent/state tokens, spacing, radius and type roles. Per-game appearance overrides, not model parameters.
- `GameCardView`, `HeaderView`, `ActionButtonView`, `InstructionPanelView`, `ResultPanelView`: reusable prefabs with existing callbacks. Instantiate once and update view state where practical; avoid coupling new layout code to puzzle rules.
- TextMeshPro with explicitly licensed font assets and tested glyph/fallback coverage. Installed TMP declarations in the original establish technology availability, not a license to ship its fonts. Inspect current package availability before implementation.
- Nine-sliced sprites for rounded panels and consistent sprite icons; SpriteAtlas where useful. Keep reference files outside `Assets/`; no new rendering pipeline is required for this milestone.
- CanvasScaler/anchors and width-constrained board containers; recompute safe area on resize/orientation changes. Derive reference coordinates from captured viewport measurements rather than treating serialized Canvas reference resolutions as device pixels.
- Keep models, legal actions, AI, scoring, puzzle generation, hints/lives costs, saved-data schemas and catalog membership unchanged. Moving controls must not silently change their availability or order of execution. Do not add tutorial steps or setup options that imply unimplemented behavior.

## Rollout and acceptance gates

| Stage | Deliverable | Gate before proceeding |
|---|---|---|
| 0 — now | Evidence-backed review and main-menu study | User reviews direction; unknowns remain visible. No runtime screen changes. |
| 1 — reference | Original launcher/theme/scroll captures, app version, viewport, locale | Confirm grid columns, title/icon positions, ordering, font treatment and theme. User-provided screenshots/video are sufficient to begin; emulator remains stopped. |
| 2 — menu only | Unity menu prototype using existing twenty callbacks | Side-by-side at the same viewport; approve density, typography, art treatment, top bar and navigation. Check all twenty entries reachable. |
| 3 — setup/instructions | Shared setup and tutorial presentation for existing functionality | Match captured panels; preserve current game state and callbacks. No new rule/mode implementation. |
| 4 — gameplay | Cross Sums and Matching Numbers first, then other existing games by family | Compare equivalent initial/selected/invalid/help/paused states. Do not extrapolate one puzzle's palette to every game. |
| 5 — results/navigation | Existing result, confirmation and back flows | Compare win/loss/resume states where existing logic supports them; no new outcome logic. |

For each stage: retain screenshots and a difference list; test small/tall phone layouts and PC portrait preview, safe-area/resize behavior, text wrapping, visible keyboard focus, press feedback, single-pointer scrolling alternatives and Android-sized touch areas. Treat Unity reference units, physical pixels, CSS pixels and Android dp as distinct measurements. Use 48dp as the Android touch-target design guideline and verify its effective rendered size; do not blindly set `RectTransform` to 48 units. Normal text contrast target 4.5:1, meaningful icon/control contrast 3:1. These are review targets, not current compliance claims.

Run the existing model suite and twenty-route Unity UI tests after approved implementation as no-logic-change regressions, then rendered Web/Windows checks. Existing parity approval counts stay unchanged until original comparisons pass.

## How UI/UX Pro Max influenced this proposal

- Read its full guide and applied its consistency, semantic-token, safe-area, target-size, focus, state-preservation and gesture-alternative checks to Unity concepts.
- Queried `casual mobile games dark catalog --design-system`. Its marketing-layout/pink palette/handwritten-font result was off-target. Retried with `dark game library --domain style`: dark-surface/contrast guidance is applicable, but cyberpunk/glow suggestions are not. Neither generated palette nor web/framework recommendations were adopted as original-app facts or persisted as an approved design system.
- Queried `dragging movements --domain ux`: returned the relevant single-pointer-alternative guidance. Applied it to the current drag-only browser shelf issue.
- The skill has no Unity stack dataset. Unity implementation advice here comes from inspected project structure, not a fabricated Unity-specific skill result. No package installation was needed.

## Still unknown / required reference input

No original runtime launcher, setup, gameplay or result screen is present in the scoped reference folder. Packaged art and serialized hierarchies cannot establish final layout, active/default theme, camera/render effects, localization, runtime flags, exact font binding, order, badge visibility, animation, or responsive states. The emulator has **not** been restarted.

Before describing a menu implementation as matching, obtain an original-app launcher screenshot plus a short scroll recording, showing the desired theme, app version and viewport. Then capture setup, instructions, representative gameplay and results for Cross Sums/Matching Numbers. These references resolve measurements; they do not authorize changes to game logic.
