DEFOREST A PLANET   /   SAVE MANAGER 0.20
Unofficial Windows beta by Nicolas1167

Extract the ZIP. Run DeforestSaveManager.exe from a writable local folder.
Only the EXE is needed. It uses Windows Forms and .NET Framework 4.x
(target Windows 10/11 with .NET Framework 4.8). No admin rights required.
The executable is unsigned. Use a trusted copy. No automatic updates.

PROFILES AND HISTORY
Start with PC for everyday backups. Back up now always records the active profile, even while you preview another history. Identical saves reuse one archived copy.

1. Upgrading from an earlier release? Back up your current game. Open Save history and choose Rename active profile if you want another name. All saves includes your earlier backups and labels.
2. In All saves, Ctrl-click or Shift-click related main versions. Choose Add to profile and type a name or select one. The top selected version becomes the resume point. Repeat for each run. Adding versions leaves Steam alone.
3. Choose a name under Browse profile. Switch backs up the active run and loads the chosen profile's resume point. Restore lets you go back to a specific version. Close the game first or enable automatic cycling in Settings.
4. When importing, choose the destination profile or type a new name. Use Remove from profile to detach entries without deleting files. Delete removes archived files after confirmation. Shared versions must be detached first.

Profiles are local to this Windows user. Copy the whole backup folder, including profiles.json, when moving your history. Steam Cloud and external file changes cannot tell the manager which profile you intended. Verify the active name before backing up.

LIVE BACKUP
Back up now works while playing, even with automatic restart enabled. It reads the latest stable on-disk files and never closes or restarts the game. It does not trigger an autosave. Unwritten progress is excluded. Changed or busy files are retried. Identical backups are reused.

ANDROID USB
Choose Import > Android / USB. Open https://deforest.ism-tools.com/android.html in your default browser or select Chrome or Edge. WebUSB works in supported desktop browsers including Opera. Firefox lacks WebUSB. Follow the USB guide, download the JSON and return to select it. Check its date and planet, especially if you have also exported itch.io saves. No extension required.

ITCH.IO   /   CHROME AND EDGE
Choose Chrome or Edge. Read the instructions, then click Open Chrome and copy address or Open Edge and copy address. If a blank tab opens, press Ctrl+L, Ctrl+V, Enter. Enable Developer mode. Click Next, then Prepare and copy folder. In the browser click Load unpacked, paste the path and select the folder. Copy all instructions is available on every screen.
Other Chromium browsers can try the experimental unpacked folder option. Use the same profile where you played. The bundled extension is not a signed Firefox add-on. Manual installation is temporary while Google reviews the Chrome Web Store submission. Expand Import, click itch.io and choose Chrome or Edge. In the browser profile used to play, load the exporter once. Skip setup if already installed. The manager extracts a verified copy of the bundled extension under %LOCALAPPDATA%\ISM Tools\Deforest. Keep the folder in place until removing the extension via your browser. No browser settings change automatically.
Open the itch.io game, let it autosave, then use the extension to Download save. Find latest in Downloads checks for deforest-save-11.json and numbered downloads. Review the date and planet. Use Choose file for other locations. Import still needs confirmation.

Opening another copy requests a normal shutdown of the previous manager. Finish any open dialogs. The new instance waits up to three minutes for the old one to exit.

GET STARTED
1. Launch the Steam edition once. Close it and let Steam Cloud finish syncing.
   Keep an independent copy of the entire game folder before your first test.
2. Expand Import and choose any valid game save. The filename does not matter. The app names
   the installed copy automatically and leaves the source file unchanged.
   Nearby .json and .bak saves appear in a dropdown. Reopening Import rescans the
   app folder and clears manual selections. If several are present, pick one.
3. Check the planet and file path. Import selected file asks before writing.
   The app checks the expected JSON structure, not gameplay compatibility.
   Planet numbers assume a zero-based Meta.PlanetIndex. v is the save schema.
4. Verify progress in game. If Steam reports a conflict, check the copies
   carefully before deciding which version to retain.

OPTIONAL STEAM CYCLE
Enable the checkbox in Settings before importing or restoring. After confirmation, the
app requests a normal game exit and waits up to 30 seconds. It never forces
an exit. If the game stays open, close it manually and retry. After a short
save stability check, the app backs up, switches, verifies and requests a
Steam launch (app 5326060), even when the game was initially closed.
The option defaults to off and persists. The manager waits for Steam to release the game and checks for its process for up to 45 seconds after launch. This does not verify Steam Cloud sync or gameplay.
If transfer fails the game may remain closed. Review the log before retrying.

MANAGE
Source shows Import, AutoBackup (before replacement), or Manual (Back up now). Older snapshots with inconclusive history show Backup. Reused content keeps its original source. A verified import or restore moves above its automatic backup. Keep manager.log for ordering and legacy classification.
The grid displays save name, source, planet, save version, playtime and recovery status. Hover over the name for the full label and timestamp.
Ctrl-click adds individual rows. Shift-click selects a range. Restore and Rename require exactly one selection. Batch deletion lists every selected row before the final permanent confirmation including linked recovery files.
Playtime uses Meta.TotalPlaySeconds from the save, rounded down to seconds. Missing totals show Time unavailable.
Deleting a main snapshot also removes its exclusive recovery copies after two
confirmations. The final red button is permanent. Cancel to keep the backup.
Deleting the active version's backup leaves both live files unchanged.
The same content may be archived again the next time you switch saves.
Back up now saves changed content. Expand Save history, select a version,
edit its display name and click Rename. A blank name resets the label.
Select Restore to switch. Existing main and recovery files are archived
by SHA-256 before replacement. Both live files receive the selected bytes.
Click + in the Recovery column to show purple recovery rows. Click minus to collapse. Same indicates identical content. Select the row to restore or delete. Renaming applies to the whole group. Identical files share one snapshot. A recovery
copy shared by other versions cannot be deleted from the recovery view.
Keep manager.log and .pairs files for grouping. Older backups without a
confirmed link remain separate. Unpaired copies retain their own labels.
A new autosave or metadata change can produce a new version. No pruning.
For manual imports and restores, close the game first. The optional guard checks for Deforest a Planet.exe,
not Steam Cloud or other tools. Disabling it persists until re-enabled.

LOCAL DATA
Game folder under %USERPROFILE%\AppData\LocalLow\Venusian Games\
  Deforest a Planet\deforest-save-11.json and deforest-save-11.json.bak
Sibling folder Deforest a Planet Backups\ holds dated snapshots, labels,
guard setting and manager.log. Moving the EXE does not move these files.
Saves can include device identifiers. Logs may contain paths and hashes.
The app has no networking or telemetry. Do not publish personal saves.

RECOVERY
If a file is unreadable the app may refuse to proceed. Close the game.
Copy the entire live folder elsewhere. Open Backup folder, select a known good
snapshot and copy it into the game folder under both live filenames above.
Keep the original archive intact. Verify in game. File replacement is atomic
per file, not across the pair. A crash may require manual recovery.

NOTICE
Copyright 2026 Nicolas1167. All rights reserved. Free for personal use.
No affiliation with or endorsement by Venusian Games, Valve or Steam.
Game assets and trademarks belong to their owners. No game files included.
Provided as is without warranty to the extent permitted by applicable law.
You accept the risk of data loss. Mandatory legal rights are unaffected.
The license of the browser extension does not apply to this standalone app.
The bundled unmodified Save Exporter 1.2.0 is separately licensed under GPL-3.0-only. Its complete source and LICENSE are in Exporter.zip inside the EXE, extracted by Prepare extension, and in the source package.
