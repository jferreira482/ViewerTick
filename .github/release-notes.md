Beta. New look: the number in LED dots, like the clock, inside an "on air" frame that turns red when live, amber while waiting and pink when something needs you. Setup is three numbered steps that tick when filled, and they fold away while live. The picture for OBS and vMix and the big panel have the same look.

Fixed: when ViewerTick was stopped, the picture in OBS and vMix still showed "LIVE · Stopped". Now nothing is on air until there is a number.

- **Windows 10 and 11:** `ViewerTick.exe`. Nothing to install.
- **Mac, macOS 11 or later:** `ViewerTick-Mac.zip`. The first time, macOS blocks it: System Settings, Privacy & Security, Open Anyway.
- **Android 7 or later:** `ViewerTick.apk`. For the clock and for a full-screen number; it does not feed OBS.

The files are not signed by Microsoft or Apple, so expect a warning. The new look passed automatic tests on Windows and Mac; the clock works as in 0.9.3, used on a real Ulanzi TC001 with AWTRIX NG. The Android app passed automatic tests with both kinds of clock but has not been used on a real phone yet. Please [tell us how it went](https://github.com/jferreira482/ViewerTick/issues).
