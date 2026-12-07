# Original app recording: visual reference review

## Source and extraction

User-supplied recording: `C:\Users\shind\Downloads\Screen_Recording_20261120_114731.mp4`.

- File size: 28,533,838 bytes.
- SHA-256: `3558c2b3de82707cc7a85412d79a0f36ac3dc382a8d61b270894e803fe70d5b6`.
- Decoded dimensions: 720 x 1612 pixels, portrait.
- All 1,485 video frames were decoded; last frame timestamp: 66.340 seconds.
- 34 reference frames were saved at approximately two-second intervals. Actual decoder timestamps and frame indices are recorded in the [manifest](original-recording-20261120/timeline/manifest.json).
- [Launcher contact sheet](original-recording-20261120/timeline/contact-sheet-01.jpg).
- [Settings and Water Sort contact sheet](original-recording-20261120/timeline/contact-sheet-02.jpg).

Use the `timeline/` subfolder as the authoritative extraction. The earlier images immediately above that folder were generated using random seeks, which produced timestamp drift, particularly during startup. Those preliminary images are retained but superseded.

These are frames from a user-supplied recording, inspected with OpenCV and the image viewer. They are independent evidence from the APK's REA archive inventory. The installed application's exact version and correspondence to the workspace APK have not been verified. The date in the source filename is not independently verified recording metadata.

## Coverage

| Recording position | Visible content | Evidence and boundary |
|---|---|---|
| Around 0s | Android store page, followed by launch | Identity visible on the store page; precise installed build unknown. |
| Around 4-8s | White loading screen, centered original logo, purple progress bar | Loading presentation only. |
| Around 10-34s | Scrolling launcher from top through footer | Two-column card layout, many banner designs, order within this recording, scrollbar and footer observed. |
| Around 36-40s | Settings | Labels and visible control states observed; underlying behavior not tested. |
| Around 42-46s | Launcher scroll back to Water Sort | Navigation back to the game list observed. |
| Around 48-66s | Water Sort, Medium, Level 1 | Opening arrangement, selected/lifted tube, changed liquid levels, and hint-count change visible. |

The recording does not show gameplay for the other 19 implemented games, game setup/difficulty selection, instructions, pause dialogs, win/lose screens, restart confirmation, or next-level flow. Launcher banners are not gameplay screenshots.

## Launcher findings

Reference: [12.02s](original-recording-20261120/timeline/frame-012.02s.png), [28.00s](original-recording-20261120/timeline/frame-028.00s.png), [34.01s](original-recording-20261120/timeline/frame-034.01s.png).

- The header is white with a small muted-pink, two-stroke menu icon at left and a thin warm divider. It contains considerable blank space. There is no large centered app title in the shown launcher frames.
- The scrolling area has a warm cream background, approximately `#FEF2E6` at one sampled background pixel. Compression and background decoration affect exact colors.
- Two wide card columns nearly fill the available width. Each tall card has a thick white rounded border, full-card artwork, an upper-left bold title and a short underline. Artwork is much richer than the current procedural launcher illustrations.
- Some cards have overlapping "MOST POPULAR!" or "NEW!" badges. Those are part of the observed original catalog presentation, not evidence that equivalent badges should label arbitrary prototype games.
- A translucent gray scroll thumb appears near the right edge. The final page includes other-app promotions, a share card, and a "MORE COMING SOON!" panel.
- Within the recorded viewport, the first rows are Nuts and Bolts/Petdoku, Snakes/Pointers, Maze Paint/Shikaku, then Matching Numbers/Color Blocks. This establishes this recording's visible order, not a universal catalog order across versions or settings.

Current source comparison: `Assets/Scripts/PocketArcadeApp.Launcher.cs`, `BuildIllustratedLauncher`, creates a centered "POCKET ARCADE" heading, a settings icon with text, different viewport margins and procedural card artwork. These are concrete reasons the current launcher differs from the recording.

Implementation implications: match header geometry, card proportions, warm page surface, border thickness, title alignment and scroll presentation. Keep the existing 20 routes. Independently recreate the required artwork with suitable usage rights; the recording is a reference, not a source asset library.

## Settings findings

Reference: [36.05s](original-recording-20261120/timeline/frame-036.05s.png).

- White header, muted-pink back chevron, centered warm-brown "SETTINGS" title, warm divider.
- Warm cream page, bold dark labels, pink slider tracks, purple thumbs and compact toggle switches.
- Visible items: Volume, Music, Dark Mode, Vibration, Targeted Ads, Resolution, Maximum FPS and Language. Music and Dark Mode appear off; Vibration and Targeted Ads appear on in this capture.
- A separate peach FPS preview panel shows "60 FPS"; a purple "System Language" button is visible.
- Decorative warm shapes and terms/privacy text occupy the footer.

The recording does not demonstrate what each setting changes. Match the visual components for implemented settings; do not add inert advertising, language or graphics controls merely to imitate a screenshot.

## Water Sort findings

Reference: [opening at 48.05s](original-recording-20261120/timeline/frame-048.05s.png), [lifted selection at 50.05s](original-recording-20261120/timeline/frame-050.05s.png), [after moves at 60.01s](original-recording-20261120/timeline/frame-060.01s.png), [hint sequence at 64.05s](original-recording-20261120/timeline/frame-064.05s.png).

| Component | Observed original | Existing Unity source / historical capture | Required work |
|---|---|---|---|
| Page | Very dark plum with subtle texture; sample at (360,350) is `#29203A` | Historical capture has a lighter, flat purple page | Add a game-specific dark background and subtle texture. |
| Header | Circular white back button, small "MEDIUM" pill, white "Level 1", circular restart at right | Game-name top bar and separate status text | Match icon geometry and header hierarchy where corresponding functionality exists. |
| Board | Four tubes in top row, four usable tubes below, plus a faded locked extra-tube slot | `ShowColorSort` uses six containers in two rows of three | This is partly a model/content difference, not purely a skin issue. Preserve the existing model during visual-only work and record the remaining layout mismatch. |
| Colors | Six liquid colors visible; four bands per filled tube | Four model colors, with A-D badges | Match fluid saturation, highlights and glass rendering; retain readable non-color cues in a way that does not dominate the liquid. Six-color puzzles need separate model work. |
| Glass | Narrow flared rim, pale lilac contour, rounded bottom, translucent side reflections | Existing `SortVessel` uses a procedural mask and outline | Refine the vessel mesh, lip and layered highlights. |
| Selection | A chosen tube is visibly raised above its row at 50.05s | Current source changes label/border and rebuilds the screen | Add a presentation-only lift and preserve selection callbacks. |
| Transfer | Intermediate raised/tilted tube is visible in the hint sequence; liquids change between frames | Current source applies `board.Move` and redraws immediately | Inspect denser frames before measuring animation timing; use model-confirmed transfers to drive view motion. |
| Bottom controls | Large circular yellow Undo and Hint controls near lower corners, labels below, hint count badge | Current source uses wide Undo/Restart/New Arrangement buttons and permanent rules text | Rework presentation of supported actions; functional hint support must be checked before exposing a hint control. |
| Extra tube | Faded locked tube with a yellow plus and small green video badge | No equivalent in inspected source | Underlying unlock/reward behavior is unknown. Do not create a fake rewarded action. |
| Instructions | No permanent instructions block in shown gameplay | Long rules text stays below the board | Put existing rules behind a help interaction while keeping them accessible. |

The hint badge changes from 2 to 1 during the final sequence. The exact hint algorithm, purchase/reward behavior, level-generation rules, full animation timings and solved-state presentation cannot be determined from the sampled frames.

Source boundaries: current `Assets/Scripts/PocketArcadeApp.SortGames.cs` and `PocketArcadeApp.GameplaySkin.cs` were inspected. The [existing Water Sort image](gameplay-delivery/99_WATERSORT.png) is a historical build capture, not a freshly captured latest build. Additional source changes may exist; recheck live state before implementation.

## Work order supported by this recording

1. Match launcher layout and shared settings styling using these timestamped references.
2. Implement Water Sort's visual treatment: dark surface, glass, spacing, icon styling and selection/transfer presentation. Preserve model behavior and saves.
3. Capture the updated Unity screen at the same aspect ratio and compare it side by side with the original.
4. Use further original recordings for the remaining game-specific gameplay screens. Transfer only verified shared components across games; do not infer every game's board or HUD from Water Sort.

No Unity source or APK was changed during this evidence-ingestion pass. No audio was analyzed. User reports that the installed Pocket Arcade APK works; this remains user-reported device feedback rather than an automated device test.
