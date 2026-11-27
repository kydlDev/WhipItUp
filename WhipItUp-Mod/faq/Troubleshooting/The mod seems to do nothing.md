The mod seems to do nothing, what do I check?

Check that `[General] Enable Mod` is true in `BepInEx/config/com.kydldev.WhipItUp.cfg`, that KydlCore 1.2.0 or newer is installed, and that the weapon you want is not switched off by `Enable Paddle`, `Enable Flogger` or `Enable Whip` (these three need a game restart). The weapons only show up in the crafting list once you know their materials. If it still does nothing, turn on `[DebugLog] Enable`, reproduce it and read `BepInEx/LogOutput.log`.
