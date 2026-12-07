# Original APK resource inventory

Inspected 17 November 2026. This is a static resource investigation, not a visual or gameplay comparison. No original code was copied, no native method bodies were decompiled, and no original asset was imported into the recreation.

Current result: the external-parser follow-up below finds **71 named GameInfo assets and 71 same-name game banner objects**, not merely the 38 candidates found by the earlier metadata suffix heuristic. Those 71 declarations share 68 distinct numeric name prefixes; variants are preserved separately. Runtime reachability is still unknown. Native scene names, selected hierarchies and geometry, resource lookup keys, component identities, and a bounded set of header/length/reference-checked custom configuration values are now parsed. Actual game algorithms, runtime-selected configuration and final presentation are not established.

The subsequent complete GameInfo-only pass validates all 71 records: **60 store `includeInRelease = 1`; 11 store `includeInRelease = 0`**. These are serialized flags, not observed playable-game counts. All 71 serialized string IDs equal their asset names. Stored titles, descriptions, accent colors and mode/tutorial flags are now available in the separate catalog configuration evidence below.

## Evidence and identity

- Original carrier: [base.apk](../base.apk), 112,814,615 bytes, SHA-256 `cb2e5f0bbf6fda5813d6a97244bbe62d6a7698f33df0e28f038330505bc6662a`.
- The prior [metadata report](../rea-report.md) remains the source for the 38 candidate base game IDs. It is a suffix-based type inventory, not a confirmed launcher inventory. Its metadata was not reanalyzed in this pass.
- APK REA inspection parent: `ev_3dc14df22757d4ea8526210d16b59a8082608904c13c8e6fbd07bb86fd41452e`; graph manifest `agm_7471e91f5a46ef6bd573e14d40eb1da021f5401c56682b3b1774e932f78516ac`. Complete container-entry coverage: 1,856 ZIP members plus the root occurrence. This does not decode every member's semantics.
- Focused APK resource occurrence view: `ev_6171000d6429fa8973bc389bfd801a66d6cf8d67e200c9f222df4b0128bbce08`; resource node/hash view: `ev_02fe5ed0bd828ad7dbbe3f9210b70243648038f9f60a9f878aded5884991b2dd`.
- Retained, portable REA output: [resource-evidence.json](../analysis-input/reference/resources/resource-evidence.json). It includes the complete APK inventory and UnityFS inventory, not just displayed summaries. Evidence IDs identify records in that bundle; they are not external URLs.
- Ordinary shell evidence is labeled separately below. ZIP text members were read with .NET `ZipFile`/`StreamReader`; JSON declarations were parsed with PowerShell `ConvertFrom-Json`. These reads are not REA semantic-parser results.

## What is actually packaged

The APK's 66 top-level `assets/` member paths include these Unity-related resources. Sizes and identities are REA inventory facts; asset contents are not implied by filenames.

| APK member | Bytes | Established scope |
|---|---:|---|
| `assets/bin/Data/data.unity3d` | 51,967,630 | Byte-identified UnityFS container; its directory was parsed separately below |
| `assets/bin/Data/Managed/Metadata/global-metadata.dat` | 16,208,044 | Prior IL2CPP metadata inventory |
| `assets/bin/Data/resources.resource` | 1,834,208 | Opaque resource bytes; not decoded |
| `assets/bin/Data/sharedassets0.resource` | 1,760 | Opaque resource bytes; not decoded |
| `assets/bin/Data/sharedassets1.resource` | 254,112 | Opaque resource bytes; not decoded |
| `assets/bin/Data/unity default resources` | 1,121,184 | Filename and bytes only; objects not decoded |
| `assets/bin/Data/RuntimeInitializeOnLoads.json` | 5,810 | Parsed startup declarations, not executed callbacks |
| `assets/bin/Data/ScriptingAssemblies.json` | 6,822 | Parsed assembly-name declarations, not recovered DLL code |
| `assets/bin/Data/boot.config` | 171 | Parsed plain-text startup configuration |

The pre-existing `analysis-input/base` extraction contained only the metadata file when this investigation began. It did not contain the original Unity scenes or UI objects. The 51,967,630-byte UnityFS member was materialized separately for analysis at [reference/resources/data.unity3d](../analysis-input/reference/resources/data.unity3d), without overwriting any existing file. Its SHA-256 `2415163cc945061e48740df166f05cb22745741b162cd4da83a3958b74b99615` matches the APK member identity established by REA.

## UnityFS directory: available serialized containers

REA identified UnityFS format 8, engine-version declaration `2022.3.62f3`, player-version string `5.x.x`, 1,815 data blocks, and an available directory. It verified all 12 child member hashes. This establishes packaged bytes and directory declarations, not Unity object contents or runtime use.

Evidence: UnityFS inspection parent `ev_e017be03614d694641a7b7678fb889688c81806df364c21e7fa899b8dc87badf`; directory view `ev_5d005f945978ff6e5991bf172210d823f2e0a6660826c313c49904d7ad9bee9d`; per-member SHA-256 view `ev_58b08a775ffb245bc9c9bdef5afe45bd7bf8987eb2cd3ed5063d435a4745c1f3`; graph manifest `agm_9dc5c7930e99fdf02537116b799667c2641cf20ec8c117c795989de18b8bd9fd`. All rows are included in the portable evidence bundle.

| Internal member | Uncompressed bytes | What the name suggests, not decoded semantics |
|---|---:|---|
| `globalgamemanagers` | 15,250,700 | Global serialized settings/declarations candidate |
| `Resources/unity_builtin_extra` | 626,512 | Built-in serialized resources candidate |
| `globalgamemanagers.assets` | 1,711,748 | Global serialized asset objects candidate |
| `sharedassets0.assets` | 209,788 | Shared serialized assets candidate |
| `globalgamemanagers.assets.resS` | 3,952,144 | Streamed data companion |
| `sharedassets0.assets.resS` | 6,663,072 | Streamed data companion |
| `level0` | 254,864 | Scene-like serialized member |
| `sharedassets1.assets` | 320,000 | Shared serialized assets candidate |
| `sharedassets1.assets.resS` | 31,234,400 | Streamed data companion |
| `level1` | 5,772,696 | Scene-like serialized member |
| `resources.assets` | 111,655,504 | Large serialized resource container candidate |
| `resources.assets.resS` | 60,154,848 | Streamed data companion |

There are two scene-like filenames, **not two established mini-games**. Many games can be instantiated from shared resources. At this REA-container-only stage, no scene title, enabled-scene order, GameObject hierarchy, prefab association, RectTransform, text label, texture reference, material, font, animation curve, or serialized game configuration was decoded. The later external-parser pass below resolves some of these declarations, without establishing runtime use.

## Parsed startup declarations

### Runtime initialization

`RuntimeInitializeOnLoads.json` declares 32 initializer records; 12 name `Assembly-CSharp`. Relevant groups are:

- `JungleFrog.OfflineGames.Main.OfflineGamesProgressRestore` / `EarlyInit`.
- Shared haptics and thread utilities: `Haptic` / `ResetContinuous`, `ThreadUtil` / `AutoInitialize`.
- Game bridge registrations naming LudoClassic, Shikaku, Queens, RingSort, NumberDrop, and UnblockMe.
- Arrows declarations naming resource-cache reset, line-renderer buffer reset, and pan/zoom input-cache reset.

These are explicit JSON ownership/method-name declarations, not observations that callbacks executed, menus displayed, or any particular game rule applied. They corroborate resource/startup integration candidates only. They do not specify difficulty levels or available player modes.

Source member SHA-256: `1bd0f3f8a604215c83a129b306c6013675384bfd4525383f6486523109cb1d23`; REA node identity is retained in the focused node/hash view above. The declaration counts/grouping were parsed by the shell, not by an executed game.

### Presentation-related assembly declarations

`ScriptingAssemblies.json` contains 179 assembly-name declarations. Names include TextMeshPro, Unity UI, Universal Render Pipeline/2D, DOTween, LeanTween, EasyTextEffects, LottiePlugin, UnityUIExtensions, and haptic-feedback modules. Their presence suggests available presentation technologies, **not the particular fonts, colors, transitions, layout, timing, or visual states used by the app**. A declared assembly may be unused in a particular screen.

Source member SHA-256: `b4e90c0bb1506cf4d4bd99753e0b21124577b521c224bbd9a4df976bb7041604`; REA node/hash view above; assembly-name enumeration was an ordinary shell JSON parse.

### Boot configuration

The parsed `boot.config` declares fullscreen startup enabled, rendering outside the safe area enabled, HDR display disabled, native-debugger wait disabled, and a GC time-slice setting of 3. These are startup configuration values, not observed screen behavior; they do not reveal canvas dimensions, orientation, safe-area margins in individual menus, or UI geometry.

Source member SHA-256: `7d02f8fb2d3d4c85ef29dc454e4217f0d1e4242aca87471dba6d88a2e1900abc`; REA node/hash view above; key/value read by ordinary shell tools.

## Catalogs, level files, and menu configuration: bounded negative findings

- An ordinary shell search of all 1,856 APK ZIP-member names found no paths matching catalog/addressable markers, `/aa/`, `StreamingAssets`, localization/translation markers, NumberSums/MatchingNumbers, `.unity`, `.bundle`, `.ab`, numbered level filenames, or level JSON filenames. The exact search expression was `(?i)(catalog|addressable|/aa/|StreamingAssets|localiz|translation|NumberSums|MatchingNumbers|\.unity$|\.bundle$|\.ab$|level[0-9]+|level.*json)`.
- The 179 parsed assembly names contained no `Addressable` or `ResourceManager` name match.
- The complete UnityFS directory contains only the 12 members listed above, with no separately named catalog or per-game level file.

These searches establish **no separately named declaration at those boundaries**, not absence of level data, localization, menu configuration, resource lookup tables, remote configuration, or equivalent logic inside serialized objects. At this container-only stage, `resources.assets` was still opaque at object level; the external-parser follow-up below recovers selected declarations inside it. Android `res/` entries and ad SDK HTML/templates were not treated as the Unity game's own UI. A filename from an advertising component is not evidence for an in-game screen.

## External-parser follow-up: serialized objects

UnityPy **1.25.4**, installed separately in the isolated `analysis-input/tools/unity-resources-env` interpreter, read the same hash-verified `data.unity3d` copy without modifying it. Its outputs are **ordinary external-parser static declaration evidence, not REA Evidence and not runtime observations**. Native engine layouts were supplied by UnityPy's versioned type database because all eight serialized files have embedded type trees disabled.

Machine-readable evidence and reproducible, independently written analysis scripts:

- [unity-declarations.json](../analysis-input/reference/resources/unity-declarations.json): object counts, all 4,167 MonoScript identity declarations, all scene/global GameObjects, bounded resource-name samples, related MonoBehaviour base headers, parser errors and source identity. Produced by [inspect_unity_declarations.py](../analysis-input/reference/resources/inspect_unity_declarations.py).
- [game-catalog-candidates.json](../analysis-input/reference/resources/game-catalog-candidates.json): complete GameInfo/banner candidate list within this loaded bundle, exact owning file/object IDs, numeric-prefix collisions, banner-only entries, provenance and unknown reachability. Produced by [build_game_catalog.py](../analysis-input/reference/resources/build_game_catalog.py).
- [selected-ui-declarations.json](../analysis-input/reference/resources/selected-ui-declarations.json): whitelisted native globals; 1,708 selected UI GameObjects with ancestor paths, sibling order, native Transform/RectTransform geometry, native Canvas/presentation fields, and component class identities; 274 selected resource lookup keys; explicit failed custom-controller parse attempts. Produced by [inspect_selected_ui.py](../analysis-input/reference/resources/inspect_selected_ui.py).
- [selected-resource-links.json](../analysis-input/reference/resources/selected-resource-links.json): resolved lookup targets with object identities/names, NumberSums level-name groups, and 32 NumberSums/MatchingNumbers component/prefab declarations. Produced by [inspect_resource_links.py](../analysis-input/reference/resources/inspect_resource_links.py). TextAsset contents were neither exported nor interpreted.

The parser enumerated **355,443 objects**: 88,315 GameObjects, 81,344 MonoBehaviours, 4,167 MonoScripts, 69,871 RectTransforms, 18,444 Transforms, 3,896 TextAssets, 481 Sprites, 294 Texture2Ds, 110 AudioClips, six Fonts, and 1,045 AnimationClips, among other types. These counts do not measure independent visible screens, games, puzzles, or runtime-loaded assets. There were 14 unresolved MonoBehaviour script-pointer lookups, individually recorded in `unity-declarations.json`; they were not silently treated as empty declarations.

### A larger explicit catalog than the suffix heuristic

The complete parsed MonoBehaviour-header enumeration found 71 `JungleFrog.OfflineGames.Game.GameInfo` assets, all in `sharedassets1.assets`, object IDs **192 through 262**. Each has a distinct declared asset name. All 71 have a matching `Banner_<asset name>` GameObject in `level1` with a `GameBannerButton` component. This join is inferred from the exact name convention, **not a decoded custom GameInfo reference**. Every paired asset and banner object/component ID is retained in `game-catalog-candidates.json`.

There are **76** GameBannerButton components in total. Five extra banner declarations have no exact GameInfo-name join: `Banner_2PlayerGames`, `Banner_Antistress`, `Banner_4PlayerGames (1)`, `Banner_MoreComingSoon`, and `Banner_Share`. These are not counted as five additional games.

| Shared numeric name prefix | Distinct declarations retained |
|---|---|
| 108 | `108_FILL`, `108_FILL2` |
| 109 | `109_SPIDERETTE`, `109_SPIDERSOLITAIRE` |
| 128 | `128_ANIMALTOWER`, `128_ANIMALTOWER_BRAINROT` |

Consequently: **71 unique GameInfo asset names, 68 unique numeric prefixes, 76 banner components, zero runtime-confirmed reachable-game counts from this static pass**. Numeric prefixes are name-derived identifiers, not decoded ID fields. The larger list includes declarations such as Mahjong, Darts, Reversi, HexaSort, Nonograms, Wordle, WordFinder, Chess2, ChessPuzzle, Minesweeper, and others omitted by the old suffix rule. Display titles, availability and variant relationships must be confirmed in the original app. Do not use 38 as the full application count or silently collapse the three prefix collisions.

### Native scene/global declarations

`globalgamemanagers`, BuildSettings object **11**, explicitly declares the ordered scene paths `Assets/Scenes/Loader.unity` and `Assets/Scenes/Main.unity`, and Unity version `2022.3.62f3`. This is a build-time scene list, not a recorded scene transition.

PlayerSettings object **1** declares product `Offline Games`, company `Jungle Frog`, default width/height 1920/1080, orientation enum value 0, all four autorotation allowance flags enabled, fullscreen startup enabled, outside-safe-area rendering enabled, and active-input-handler value 0. Stored defaults do not establish actual Android viewport/orientation or game-specific orientation changes. Only these whitelisted presentation declarations were exported; unrelated settings and authentication fields were excluded from evidence JSON.

ResourceManager object **13** has **4,074 lookup entries** and 316,016 dependent-asset entries. The focused output retains 274 game/module lookup keys, not the unrelated manager payload. This directly establishes that numbered game roots, tutorials/settings, and NumberSums level-file names exist inside the serialized resource lookup table despite being absent as individual APK ZIP filenames.

### NumberSums and MatchingNumbers declarations

All GameObject IDs below are scoped to `resources.assets` in the hash-identified bundle.

| Declared module root | GameObject ID | Parsed subtree objects |
|---|---:|---:|
| `111_NUMBERSUMS` | 45194 | 401 |
| `111_NUMBERSUMS_TUTORIAL` | 45185 | 206 |
| `111_NUMBERSUMS_SETTINGS` | 11164 | 49 |
| `152_MATCHINGNUMBERS` | 45196 | 558 |
| `152_MATCHINGNUMBERS_TUTORIAL` | 45189 | 252 |

ResourceManager paths `111_numbersums`, `111_numbersums_tutorial`, `111_numbersums_settings`, `152_matchingnumbers`, and `152_matchingnumbers_tutorial` resolve to those root IDs. The exact native hierarchy, local active flags, sibling indices, geometry and component owners are in the focused UI JSON. Ancestor paths distinguish repeated names such as `Title` and `MiniGameSettingsElement`; an object name alone is not a unique selector.

NumberSums examples:

- Named native hierarchy includes `LivesController` with `Hearth 0`, `Hearth 1`, `Hearth 2`; `NumberCellsHolder`; row/column highlight frames; `Canvas/GameToggle`; mark/eraser icon objects; `PowerButtonHint`; completion/end-screen objects. This establishes serialized UI structure, not exact lives semantics or button actions.
- Five separate root GameObjects have a `NumberCellsGridController` header: `GridController4x4` **75477**, `GridController5x5` **55845**, `GridController6x6` **63068**, `GridController7x7` **65632**, and `GridController8x8` **22469**. These names suggest grid-size variants; they do not prove mode-to-grid mapping or reachability.
- **141** resource keys beginning `111_numbersums/levels_` resolve to TextAssets. Name-group counts are `all` 16, `easy` 25, `medium` 25, `hard` 25, and `extrahard` 50. These are file counts and naming groups, **not puzzle counts or verified difficulty rules**. Payloads were not read/exported.
- NumberSums controller component **269154**, 428 serialized bytes, is linked by its base header to the NumberSums MonoScript. `VisualsConfigData_A` is a named configuration-object candidate; its custom values remain undecoded.

MatchingNumbers examples:

- `Canvas/Container/GameHudView` has native child GameObjects `PowerButtonShuffle` **50256**, `PowerButtonUndo` **57341**, `PowerButtonAdd` **57342**, `PowerButtonHint` **64716**, and `stageCount` **19458**.
- `GridView` has named score effects, `Scroll View`, gradients, and `NoMoreMatchesPrompt`; separate next-level/end-screen objects are present.
- MatchingNumbers controller component **315764**, 536 serialized bytes, is linked by its base header to its MonoScript.

Native Canvas render-mode fields, sprite-renderer color declarations where applicable, Transform/RectTransform values and camera fields were exported only for the selected UI scope. This is materially better evidence than guessing the original layout, but some stored canvas transforms have zero scale/size and are clearly not a usable final screenshot specification by themselves. Runtime initialization, CanvasScaler, layout components and custom scripts can change the final arrangement. At this first external-parser stage, TMP text, UI Image colors/sprites, button callbacks, CanvasScaler settings and custom mode fields remained unparsed. The bounded schema-recovery stage below recovers selected values, not their actual runtime behavior.

## Bounded schema recovery and stronger validation

Authoritative custom-configuration evidence for this pass is [validated-game-ui-config-header-checked-v2.json](../analysis-input/reference/resources/validated-game-ui-config-header-checked-v2.json), 1,235,080 bytes, SHA-256 `c1f07d293e672d25c3849025796f816890e9f9093ca07b5864fa85db72c31811`. It contains **34 schema identities and 57 selected objects**, all passing the checks below. Each object retains its source member/path ID, serialized size, schema hash, bounded declarations and resolved reference checks. This is an external-parser result, not REA Evidence or a runtime capture.

Inputs were read-only and identity-bound:

- ARM64 `analysis-input/arm64-v8a/libil2cpp.so`: 97,686,832 bytes; SHA-256 `859a5941bf4fa850835ae664bda95641f3e080dcd2663b5be7caa4dce702ac48`.
- The existing 16,208,044-byte metadata: SHA-256 `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`.
- The existing UnityFS copy: SHA-256 `2415163cc945061e48740df166f05cb22745741b162cd4da83a3958b74b99615`.

UnityPy 1.25.4 and TypeTreeGeneratorAPI 0.0.10 were parameterized with the bundle's declared Unity version `2022.3.62f3`. The independently written [validate_generated_schemas.py](../analysis-input/reference/resources/validate_generated_schemas.py) performs the bounded recovery. It does not export original code, dummy DLLs, TextAsset contents, textures, fonts or audio. Processes ran sequentially with owned timeouts, not parallel large analysis loads. The first attempt completed in 19.4 seconds; the final 57-object pass completed in 19.6 seconds.

Two compatibility defects mattered:

1. The IL2CPP loader exposes extensionless assembly names. `Assembly-CSharp` generates a schema, while `Assembly-CSharp.dll` fails. This differs from UnityPy helper normalization. The focused [schema-api-diagnostic.json](../analysis-input/reference/resources/schema-api-diagnostic.json) retains the actual API requests/results.
2. The API-generated native MonoBehaviour prefix misplaces alignment and produces an invalid script pointer even when total byte consumption is correct. **Length checks alone were insufficient.** The final schemas replace only the recognized four-field native prefix with UnityPy's independent, versioned native MonoBehaviour layout and retain the generated custom fields. The API's root-prefix toggle did not remove that prefix in this profile; the recognized replacement is explicitly recorded per schema.

The final acceptance checks are: strict complete-object parsing, consumed length equal to the declared object size, equality of `m_GameObject`, `m_Enabled`, `m_Script` and `m_Name` against independently parsed native headers, and resolution of the inspected non-null object references. **All 57 pass length/header checks and all 340 non-null references resolve.** This validates the selected candidate layouts substantially better than a byte-count check; it does not prove every generated schema or every runtime meaning.

Earlier `generated-schema-validation.json` is the failed assembly-name attempt. `validated-game-ui-config.json` is a **provisional length-only result with an invalid generated base prefix; do not use it as validated configuration or pointer evidence**. `validated-game-ui-config-canonical.json` records the rejected root-toggle attempt. They are retained for audit, not acceptance. The earlier 56-object header-checked file is superseded by the final `-v2` file, which adds a real standard Unity UI Button sample. JSON preserves case-sensitive field names such as `SOUND` and `sound`; use a case-sensitive JSON reader rather than Windows PowerShell 5's case-insensitive object conversion.

### Selected menu/game configuration now established statically

| Finding | File/object evidence | Limit |
|---|---|---|
| NumberSums' declared player-facing title is **Cross Sums**; its serialized ID is `111_NUMBERSUMS` | `sharedassets1.assets` GameInfo **201** | A stored title, not an observed localized label |
| Cross Sums is flagged level-based, supports progress reset, has minigame settings and five paged tutorial pages | GameInfo **201** | Flags do not prove which controls are reachable in a given runtime state |
| Its stored description specifies marking/removing grid numbers to satisfy row/column totals and claims unique puzzle solutions | GameInfo **201** | A declared rules description; uniqueness and implementation are not mathematically/runtime verified |
| Matching Numbers' ID/title are `152_MATCHINGNUMBERS` / **Matching Numbers**; it declares high-score support, progress reset and seven paged tutorial pages | `sharedassets1.assets` GameInfo **221** | Not evidence of an executed game or score calculation |
| Its stored description specifies equal-number or sum-to-ten pairs and clearing the board; an extra-life description describes a reshuffle to continue | GameInfo **221** | Direction, obstruction, wrap rules, costs and actual availability remain unknown |
| The two scene banner components actually reference GameInfo **201** and **221**, respectively | `level1` GameBannerButton **21000**, **25650** | Stronger than the name-only join for these two; the other 69 joins were not schema-decoded in this bounded pass |
| Stored game accent color is approximately RGBA `(2,193,239,255)` for both GameInfo records | GameInfo **201**, **221**, `gameColor` | Does not establish the entire rendered palette |

Some inherited flags have combinations that should not be interpreted in isolation: for example, player-mode flags/defaults are present even where the two-player flag is off. Raw fields are retained; this report does not infer an available multiplayer mode from such defaults.

### Selected UI/control/configuration values

- NumberSums controller **269154** declares a wrong-action tap delay of **0.75 seconds**, highlight pulse time **0.5 seconds**, auto-win pre-delay about **1.4 seconds** and auto-win duration about **0.8 seconds**. These are serialized configuration parameters, not observed event timings or a recovered algorithm.
- NumberSums visual-config object **253812** declares auto-complete spacing **0.25 seconds** and a post-completion setting of **1 second**. Its five grid-controller records and lives/settings/hint component layouts also pass the final checks; no puzzle payloads were exported.
- MatchingNumbers HUD **300199** declares an add-button bump scale about **1.15**, with duration/settle settings about **0.12/0.16 seconds**. GridView **309716** declares shuffle move duration about **0.6 seconds** and variance about **0.3 seconds**. These are defaults, not proof that every shuffle executes those exact animations.
- CanvasScaler records include reference resolutions **915×1931** on NumberSums Canvas (**269576**) and MatchingNumbers' NextLevelCanvas (**303707**), while MatchingNumbers' main Canvas (**319287**) stores **800×600**. Scale/match enum values and the full bounded scalar fields are in the JSON; they should be compared with runtime viewport behavior, not treated as final device resolution.
- Five Image and five TMP samples were parsed. Examples include NumberSums check-icon Image **293454**, whose stored tint is approximately **#424952**, and handle-shadow Image **287659**, whose stored tint is approximately **#CFA993**. Sprite references resolve but sprite pixels were not exported.
- MatchingNumbers TMP **291965** stores `Stage 1` at font-size value **10**. NumberSums TMP samples store a `Free` label (**270962**), a numeric `3` (**310968**), and `Unlocks at level 12` (**317426**). These are saved UI text/defaults, **not proof of an actual hint cost, stage state, or unlock rule**.
- A real `UnityEngine.UI.Button` instance in `level1`, object **22902**, passes all checks at **500 bytes**; its schema hash is `6fd71e44a5e7abc0565665627159ee1d83bc1cd12b5b049d1aa3e47fcac3b609`. Five separate custom `JButton` records were also checked. `JButton` is reported as its own custom class, not assumed to inherit standard Button behavior.

The final evidence records callbacks only as serialized declarations/references where selected; it contains no method bodies. These recovered values can guide an evidence-based implementation, but they do not establish complete gameplay logic, all game modes, localization, frame-perfect UI parity, or runtime-loaded overrides.

## Complete 71-record GameInfo configuration pass

[catalog-gameinfo-config.json](../analysis-input/reference/resources/catalog-gameinfo-config.json), **402,858 bytes**, SHA-256 `b5903aced906e611a857ee5298319c52c4a1ad66e72cc872394ef408fd228d31`, adds checked title/ID/accent/description/tutorial/mode declarations for every pinned GameInfo candidate. It was produced by [parse_catalog_gameinfo.py](../analysis-input/reference/resources/parse_catalog_gameinfo.py) in 5.4 seconds, using the already validated GameInfo schema rather than generating new schemas or loading the native binary again. No other new custom type was parsed.

The reused GameInfo schema hash is `b75ba9876151816e56b1d20f533b104464f13fbe08fb71756b638f0c53794559`. Source schema evidence and the original candidate inventory are hash-linked in the output. The pinned [game-catalog-candidates.json](../analysis-input/reference/resources/game-catalog-candidates.json) remains unchanged at SHA-256 `6e9ae90d3e6464ce0db5f13f99597c5ca102a227148ccee127e8a10cfdc2c0ad`; the progress ledger and gameplay files were not modified.

Results within this static scope:

- **71 of 71** GameInfo objects pass strict complete reads, exact serialized sizes, independent native-header equality and resolved-script-class checks.
- All **142** non-null references resolve; no rejected records or parser errors occur.
- There are **71 unique serialized string IDs**, all equal to the corresponding asset name; no ID mismatch or duplicate ID was found. Shared numeric prefixes remain name-derived groupings, not a reason to merge distinct IDs.
- **60 records have the release flag set; 11 have it unset.** No runtime-reachable-game count is established.
- There are **60 unique stored titles**. Twelve records store the title `Ping Pong`: the `1_PINGPONG` record and the 11 release-unset records listed below. Reused/default title data is a plausible explanation, not proof of their implementation status or runtime visibility.
- Strings were bounded to 1,200 characters and arrays to 40 items. No field required truncation in this pass. Icons remain references only; no image, audio, font, TextAsset or code payload was exported.

The release-unset declarations are `90_MILL`, `101_MAHJONG`, `119_HEXASORT`, `124_BUBBLES`, `128_ANIMALTOWER_BRAINROT`, `140_CONQUER`, `142_NONOGRAMS`, `159_JUMP`, `160_CARPARK`, `168_REMOVEBLOCKS`, and `170_CROSSING`. Do not present those 11 as confirmed playable games or silently erase them from the evidence inventory.

Several stored player-facing names differ materially from internal identifiers. Examples include `73_2048` → **Number Slide**, `102_CARDPARTY` → **Color Cards**, `110_UNBLOCKME` → **Escape**, `111_NUMBERSUMS` → **Cross Sums**, `118_RINGSORT` → **Nuts and Bolts**, `141_ARROWS` → **Pointers**, and `154_QUEENS` → **Petdoku**. The two `108_` declarations store **Block Fill** and **Multi-Color Fill**. The complete ID/title mapping is in the JSON; these examples are stored declarations, not a claim that the original rendered or localized exactly those strings during a capture.

Existing banner-name joins are reconciled with the now-decoded GameInfo IDs without re-parsing other custom types. The two previously checked banner-to-GameInfo links for Cross Sums and Matching Numbers are retained as stronger prior reference evidence. The other 69 banner joins remain naming-convention matches, not newly verified custom links. Tutorial counts, score/mode flags and rules descriptions remain declarative; none proves implemented rule variants, player-accessible modes, game availability or live configuration overrides.

## What cannot be determined in this pass

1. The original launcher's reachable game count, player-facing names/order/categories, unlocked states, or which of the 71 GameInfo declarations appear in practice.
2. Runtime startup transitions, all remaining custom prefab/catalog wiring, and which stored configuration values are actually used. BuildSettings scene names/order, selected native hierarchies and the two selected banner-to-GameInfo references are known statically as described above.
3. Mode/difficulty/player-count choices; board dimensions and puzzle sets; scoring, hints, lives, undo, legal moves, end conditions, AI, and save/resume rules.
4. Exact final UI, icon/sprite content, typography, runtime spacing/colors, texture atlases, materials, animation timings, sounds, or responsive behavior. Selected stored native geometry is known; final rendered appearance is not.
5. Runtime selections or server/experiment-controlled settings. Packaged declarations alone do not prove the values actually used.
6. Visual or behavioral equivalence of the four existing prototypes, or completeness of a future implementation.

## Actual tool boundary and safe follow-up

REA 6.9.0's UnityFS operation reports explicitly that it inventories the container but **does not decode SerializedFile objects, textures, meshes, or runtime asset behavior**. Its current tool catalog has no Unity SerializedFile-object inspection operation. All **81,344 MonoBehaviours lack embedded custom type trees**. The initial plain UnityPy full-parse attempts failed because of that absence. The later bounded schema generator resolves selected custom layouts with the additional header/length/reference checks above; it does not remove the runtime-observation boundary or validate all other custom types. No partial header or uncorrected generated prefix is accepted as a full configuration. Metadata alone still does not establish behavior.

Next useful evidence is an emulator/device capture of the original app, restricted to that app: every launcher page, game setup/rules screen, mode, shared dialog, and representative game state. Reconcile it against all 71 named catalog declarations, including variants and non-game banners. Further static recovery can reuse the validated schema-construction workflow, with independent header, length and reference checks for each selected record; do not guess missing layouts from object size or field names. Neither route requires copying original source code or importing original assets into the recreation. Match the observed app version, viewport, locale, and starting state before comparing screenshots or rules.

The original reference files remain in the analysis tree, separate from Unity `Assets/` and the browser demo. The investigation did not run the original app, install anything, change user settings, or modify gameplay files. The opened archive session was closed after its evidence was exported; shared investigation history was not reset.
