# Deforest a Planet Save Manager

Portable Windows utility for the [Steam edition of Deforest a Planet](https://store.steampowered.com/app/5326060/). Version 0.3 is in development.

## Back up or import a save

1. Close the game and wait for Steam Cloud to finish syncing.
2. Run DeforestSaveManager.exe and select **Back up now**. Identical saves share one backup.
3. Expand **Import** and choose a compatible game save. Import replaces both the active save and its .bak file. Keep a separate copy of important saves.
4. Start the game and check your progress.

For Android and itch.io exports, visit [Deforest a Planet Save Tools](https://deforest.ism-tools.com/).

## Build on Windows

Run Build.cmd from the source folder. It uses the .NET Framework C# compiler under Windows and produces a standalone, unsigned executable. No installer is required. Windows may show an unknown publisher warning.

Tests.cs and Dummy.cs are development files. The test suite requires an existing local game save as input and works on a temporary copy.

Unofficial community project by Nicolas1167. Free for personal use. All rights reserved.
