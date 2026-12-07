# BlueStacks live-reference access check

Checked: 2026-11-21, approximately 11:16 IST.

Target: original Offline Games app, package `com.JindoBlu.OfflineGames`, running in the user's BlueStacks installation. Scope is visual and animation evidence for the 20 already implemented games; no new games or emulator installation.

## Observed access results

- PowerShell `Get-Process` found no process named BlueStacks, HD-Player, HD-Adb or Bstk, and no window title matching BlueStacks or Offline Games. A subsequent host-level `Win32_Process` query for `HD-Player.exe`, `HD-Adb.exe`, `BlueStacks.exe` and `BstkSVC.exe` also returned no matching process.
- The existing local ADB executable at `analysis-input/tools/android/platform-tools/adb.exe` started its local server and returned an empty `adb devices -l` list. The host-level check returned the same empty device list. No app launch, screenshot or screen recording was possible through ADB.
- No BlueStacks installation was found at `C:\Program Files\BlueStacks_nxt`, `C:\Program Files\BlueStacks`, `C:\ProgramData\BlueStacks_nxt` or `C:\ProgramData\BlueStacks`. Bounded, shallow checks of Program Files, Program Files (x86), ProgramData, `C:\app` and `C:\Ezygamers` found no directory named BlueStacks/Bstk/now.gg.
- Selected BlueStacks registry keys and uninstall entries did not identify an installation. The checked current-user/public desktop and Start Menu locations did not identify a BlueStacks shortcut.
- REA `list_adb_devices` returned `capability_unavailable`: its server cannot resolve an ADB executable from PATH. The separate shell checks above used an existing executable by absolute path; they are shell observations, not REA Evidence records. No REA configuration or unrelated software was changed.

## Limits and next requirement

These are bounded negative checks, not proof that BlueStacks is absent from the entire PC. A custom install location, another Windows account or another PC remains possible. Access to the other account's `C:\Users\SEEMA SHINDE\Desktop` was denied; its contents were not inspected.

The user needs to open BlueStacks on this PC and leave the original app visible, or provide the BlueStacks executable/install path. If it is already open but inaccessible to this session, a screenshot and the shortcut's Target path will establish the intended instance. No live original-app screenshots, timings or gameplay observations were collected in this attempt. Existing supplied-video and packaged-resource evidence remains separate and valid within its documented coverage.

Once connected, capture the original launcher/posters first, then setup, gameplay interactions and short animation clips for the existing 20-game scope. Do not clear app data, reinstall the original app, spend currency or trigger paid/rewarded actions to obtain references.
