# Deforest a Planet · Windows Save Manager

**[Download Save Manager v0.16 for Windows](https://github.com/Nicolas1167/Deforest-Win-App/releases/latest/download/DeforestSaveManager-Windows.zip)** · [Open the tools website](https://deforest.ism-tools.com/) · [View the game on Steam](https://store.steampowered.com/app/5326060/) · [Report a problem](https://github.com/Nicolas1167/Deforest-Win-App/issues)

**Portable beta for Windows 10 and 11** | .NET Framework 4.8 | Unsigned | [Release notes and checksums](https://github.com/Nicolas1167/Deforest-Win-App/releases/tag/v0.16)

Keep several runs of **Deforest a Planet** on the same PC, return to an earlier planet or bring your progress from itch.io or Android to Steam.

| Starting point | What you want to do | What you need |
| --- | --- | --- |
| Steam on Windows | [Back up your current run](#back-up-your-steam-save) | Save Manager only |
| itch.io | [Move browser progress to Steam](#itchio-to-pc) | Chrome or Edge · extension included |
| Android phone | [Move mobile progress to Steam](#android-to-pc) | USB data cable · Android exporter |
| Downloaded save | [Import a file](#import-a-save) | A compatible game save |
| Previous backup | [Restore a run](#restore-a-backup) | A snapshot from Save Manager |

> **Back up your Steam save first.** Importing or restoring replaces both your active save and its recovery file. Progress from two runs cannot be merged.

## Get started on Windows

1. [Download DeforestSaveManager-Windows.zip](https://github.com/Nicolas1167/Deforest-Win-App/releases/latest/download/DeforestSaveManager-Windows.zip). In File Explorer, right-click the ZIP and choose **Extract All**. Pick a folder you can write to.
2. If you've never played on Steam, launch the game once to create a save. Quit and let Steam Cloud finish syncing.
3. Paste this path into the address bar of any File Explorer window or press **Windows + R** and paste it there. Press **Enter**. Copy the entire folder somewhere safe before your first import.

   ```text
   %USERPROFILE%\AppData\LocalLow\Venusian Games\Deforest a Planet
   ```

4. Open the extracted folder and run **DeforestSaveManager.exe**. No installation or administrator access is required. Starting another copy closes the previous manager once any active transfer or dialog has finished.

## Back up your Steam save

Click **Back up now**. You can keep playing while it runs. The manager copies the last save written to disk, so wait for an autosave if you just reached a milestone.

Open **Save manager**, select the snapshot and click **Rename** to give it a label like “Before prestige”. Identical saves share one snapshot. The Source column distinguishes **Manual**, **AutoBackup** and **Import**. Expand **+** to see a recovery file.

## itch.io to PC

1. Expand **Import** and choose **itch.io**, then choose Chrome or Edge. Use the same browser profile you played in. If the exporter is already installed, skip to step 3.
2. The selected browser opens with the extensions address copied. If a blank tab appears, press **Ctrl + L**, **Ctrl + V**, then **Enter**. Enable **Developer mode**. In the manager, click **Next**, then **Prepare and copy folder**. In the browser, click **Load unpacked**, paste the path into **Folder** and click **Select Folder**. Keep that folder in place while the extension is installed.
3. Open [Deforest a Planet on itch.io](https://venusian-games.itch.io/deforest-a-planet), check your progress and let it autosave. With the game tab active, open **Save Exporter for Deforest a Planet** and click **Download save**.
4. In Save Manager, click **I downloaded my save**, then **Find latest in Downloads**. Check the date and planet, then [import the selected file](#import-a-save). Your browser save stays in place.

## Android to PC

1. Save and close the game on your phone. In **Import**, choose **Android / USB** and select Chrome or Edge to open the [Android to PC Save Exporter](https://deforest.ism-tools.com/#requirements) on your PC.
2. Follow the USB debugging instructions, connect your unlocked phone with a USB data cable and approve the connection on your phone.
3. Click **Find save files**. Download `deforest-save-11.json` and its `.bak` if available. Disconnect and turn off USB debugging.
4. Return to the manager and click **I downloaded my save**. Check the date and planet, then [import the JSON file](#import-a-save). **Compatibility across game versions is unconfirmed.** Keep the original files on your phone until you've verified your progress on Steam.

## Import a save

1. Close the game and wait for Steam Cloud to finish syncing.
2. Expand **Import**. If you haven't selected a save yet, click **Choose file** and open the downloaded JSON. You can leave its original filename intact.
3. Check the planet and file path. Click **Import selected file** and confirm. The manager archives the existing files before replacing them. Your downloaded copy stays unchanged.
4. Launch through Steam and verify your planet and upgrades. If Steam reports a sync conflict, compare the copies before choosing which one to keep.

**Optional automatic restart** — In **Settings**, enable the option to close the game before importing or restoring and relaunch it through Steam. The manager waits for a normal exit. It cannot verify Steam Cloud synchronization.

## Restore a backup

Close the game and wait for Steam Cloud. Expand **Save manager**, choose a snapshot by name, planet and playtime, then click **Restore** and confirm. Launch through Steam to check your progress.

Click **+** in the **Recovery** column to inspect a separate recovery copy. **Same** means both files contained identical progress.

Use **Ctrl + click** for individual rows or **Shift + click** for a range. Deleting a snapshot also removes its linked recovery files unless another snapshot needs them. Review the full list before confirming. The active Steam files stay untouched.

## Troubleshooting

- **Wrong download selected?** Use **Choose file** to select the exact JSON instead of the latest download.
- **Game still running?** Close it manually and retry. The manager won't force it to quit.
- **Save rejected?** Check that you selected a game save. Renaming a file cannot convert its format. A valid JSON structure alone does not guarantee game compatibility.
- **Need to recover manually?** Close the game and copy the current save folder somewhere safe. Click **Backups** and copy a known good snapshot into the game folder under both names, `deforest-save-11.json` and `deforest-save-11.json.bak`. Keep the archived original intact.

## Compatibility and privacy

Windows 10 or 11 · .NET Framework 4.8 · Portable beta · Unsigned executable. [Release notes and SHA-256 checksum](https://github.com/Nicolas1167/Deforest-Win-App/releases/latest)

The manager stores backups in **Deforest a Planet Backups** beside the game save folder. Moving the EXE leaves backups and settings in place. The manager has no telemetry or automatic updates. Saves may contain device identifiers and logs may include personal paths. Keep both out of public issues.

## Source and license

[Browse the C# source](Manager.cs) · [Build and test instructions](BUILD.txt) · [Full user guide](README.txt) · [Browser extension](https://github.com/Nicolas1167/Deforest-a-Planet-Save-Exporter)

To build locally, extract the full source archive and run **Build.cmd** with the .NET Framework compiler installed. Keep **Exporter.zip** intact.

Copyright 2026 Nicolas1167. Free for personal use. All rights reserved. The bundled Save Exporter 1.1.0 includes its own GPL-3.0-only license and source in Exporter.zip.

Unofficial community tool. No affiliation with Venusian Games, Valve or Steam. Use at your own risk.
