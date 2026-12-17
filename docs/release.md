# Release checklist

1. Confirm game format compatibility with a clean browser profile and a disposable copy of a Steam save. Test Chrome and Edge, manual import, backup, profile switching, recovery, Android USB and phone sharing.
2. Build the extension ZIP with manifest.json at its root, local icons, full source and GPL license. Reuse the exact archive in Windows and update its pinned SHA-256, folder name, About dialog and docs. Run the Windows harness against temporary saves. Verify signing status.
3. Update release.json and both screenshots in the extension repository and website (exporter-open.png and exporter.png). Keep the store artwork separate. Never publish saves or private data.
4. Publish matching Git tags and releases with stable download names and checksums. Verify public downloads with check-release.ps1. Check social previews in each repository setting.
5. Update the existing Chrome Web Store item with the tested extension ZIP, current listing, promo art, screenshots and permissions. Once approved, verify its URL, add it to both repositories, release.json and the website, then test both installation paths.
6. Retain the prior release and website backup. For rollback, restore the matching pages, assets and release pointers together. Do not replace user saves.
Before packaging a signed build, use [the signing guide](signing.md). Rebuild ZIPs and checksums from the verified signed copy.
