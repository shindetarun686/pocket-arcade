# Original app vs Pocket Arcade: runtime comparison (2026-11-19)

Both apps were run on the same Android 11 emulator (x86_64 with ARM translation, WHPX acceleration, 3 GB RAM, host GPU with GLES 3). The original was observed for features and flow only. None of its art, layout or code was used.

## How each app ran

| | Original (`com.JindoBlu.OfflineGames`) | Pocket Arcade 0.2.0 |
|---|---|---|
| 64-bit ARM build | Crashed at start (SIGILL under ARM translation) | Not tested; the 32-bit build was used |
| 32-bit ARM build | Runs: consent screen, then "Loading 10000+ levels" (about 90 s), then launcher | Runs: the launcher appears straight away |
| Frame rate shown in its own settings | 16 FPS | Not measured |
| Android back button | Ignored inside games (on-screen arrow only) | Works on every screen and pop-up |
| Graphics API needs | Ran with GLES 2 only (older engine) | Needs GLES 3 or Vulkan. 0.2.1 adds a Vulkan fallback for weak GLES 3 drivers |

## Features seen in the original, and what Pocket Arcade does

| Feature in the original | Pocket Arcade |
|---|---|
| Setup screen per game: rules, difficulty slider, PLAY with level number | **0.2.1 lobby**: artwork, summary, records, difficulty or mode chips, PLAY/CONTINUE, how-to-play |
| Favourite star per game | **0.2.1**: favourites get a star on their card and move to the top of the launcher |
| "Most popular" / "New!" card tags | Not added. Progress pills show each player's own level or best |
| Sort games: difficulty plus level number, hint count, undo, restart, extra bolt or tube | Four difficulty tracks (Easy to Expert) with separate levels, solver hints (3 per level), undo, restart, free spare tube |
| Nuts: only the top nut lifts | **0.2.1**: same interaction |
| Symbols on nuts for colour-blind players | **0.2.1**: a symbol on every nut and liquid band |
| Medium nuts levels use 5 nuts per bolt | Not matched: Pocket Arcade bolts hold 4; difficulty comes from more colours |
| Settings: volume, music, dark mode, vibration, ads, resolution, FPS, language | Sound, vibration, volume, reset records. No ads, no tracking consent screen |

## Where Pocket Arcade is now ahead

- No level-loading screen: the launcher appears within seconds, while the original spent about 90 seconds on "Loading 10000+ levels" on the same emulator (startup was not timed precisely).
- No ads, no consent wall and no network use.
- The Android back button works everywhere.
- Hints (3 per level) and the spare tube are free; the original ties its extra-bolt helper to video ads.
- Records, streaks, best times and a win pop-up are in every game.

## Still unknown

- Physical-phone performance for both apps.
- Content for 51 of the original's 71 catalogue entries, which are not part of Pocket Arcade's 20 games.
