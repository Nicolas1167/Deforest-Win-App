# Deforest a Planet Save Manager

**[Download for Windows](https://github.com/Nicolas1167/Deforest-Win-App/releases/latest/download/DeforestSaveManager-Windows.zip)** · [Release notes and checksums](https://github.com/Nicolas1167/Deforest-Win-App/releases/latest) · [Android and browser transfers](https://deforest.ism-tools.com/)

Back up your Steam saves, switch between runs or bring your itch.io progress to Windows. This unofficial portable beta runs on Windows 10 and 11 with .NET Framework 4.8.

## Start here

1. Download **DeforestSaveManager-Windows.zip** above and extract it to a writable folder. The executable is unsigned and requires no installation or administrator access.
2. Launch the Steam game once, close it and wait for Steam Cloud to finish syncing. Keep a separate copy of your game save folder.
3. Run **DeforestSaveManager.exe** and click **Back up now**. You can also back up while playing. Only progress already saved to disk is included.
4. To switch saves, close the game, choose **Import** or select a backup and click **Restore**. Check the planet and path before confirming. Both the live save and its recovery file will be replaced.
5. Launch through Steam and verify your progress. If Steam reports a sync conflict, compare the copies carefully.

## Moving from itch.io

Open **Import**, choose **itch.io / Chrome or Edge** and follow the setup instructions in the browser profile you played in. Export after the game autosaves, then select **Find latest in Downloads** and review the file before importing.

See the [full guide](README.txt) for automatic game restart, backup locations and manual recovery. Avoid posting saves and logs in public issues. They can contain identifiers and personal paths.

## Source and build

Browse [Manager.cs](Manager.cs) or download the **Source code (zip)** asset from a release. Extract the entire project and run **Build.cmd** on Windows with the .NET Framework compiler. Keep Exporter.zip intact. See [BUILD.txt](BUILD.txt) for test instructions. Close the game before running the test harness.

## Usage

Copyright 2026 Nicolas1167. Free for personal use. All rights reserved. The bundled [Save Exporter](https://github.com/Nicolas1167/Deforest-a-Planet-Save-Exporter) 1.1.0 has its own GPL-3.0-only license and source inside Exporter.zip. See the [notice](README.txt). Unaffiliated with Venusian Games, Valve or Steam. Use at your own risk.
