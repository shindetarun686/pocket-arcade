# Pocket Arcade Offline 0.1.0 — Android testing preview

This packages the current 20 playable Pocket Arcade modules. It is not the complete original-app catalog and has not been certified to match the original game's visuals, rules or behavior.

## Requirements

Android 7.1 or newer; ARMv7 or ARM64 processor; OpenGL ES 3 capable hardware. The single APK includes both ARM architectures. iPhones, Windows PCs, Android x86 devices and some Android TVs are not supported by this build.

## Before installing

This is a Unity development preview with debug signing, not a production Play Store release. On-device runtime testing is still required. Do not uninstall an existing Pocket Arcade build without backing up any progress you want to retain.

Download only the APK whose SHA-256 matches the accompanying `verification.json`. After downloading on Android, open it and, if needed, grant that browser or file manager permission to install apps from that source. Keep normal device security protections enabled.

## Known limits

- The current implementation contains 20 prototypes, not the full original app.
- Original-app visual and functional parity is unverified.
- Touch layout, performance, audio, save persistence and resume behavior need physical-device testing.
- Debug signing is for testing. A production release needs a separately managed release key and an update/distribution plan.

The download is not live until a verified APK has actually been uploaded and its returned public URL recorded.
