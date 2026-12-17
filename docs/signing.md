# Optional Windows signing

The portable beta is distributed unsigned until a public identity is validated. The default mode checks a local build without signing, changing files or contacting Azure for a signature.

    .\docs\sign-release.ps1 -Exe .\DeforestSaveManager.exe

For a future signed release, review the public certificate subject with the owner. Use a validated Microsoft Artifact Signing Public Trust profile and a dedicated signing identity with the Certificate Profile Signer role scoped to that profile. Install the official Microsoft client tools and authenticate with an authorized Azure identity. Keep local metadata outside the repository.

    .\docs\sign-release.ps1 -Exe .\DeforestSaveManager.exe -Sign -Metadata C:\Signing\metadata.json -Publisher "Expected certificate name"

Only run the second command on an approved, tested release build. It consumes a signature and writes to a new folder. Check the reported file path, timestamp, signer and hash before packaging that copy. Recheck the extracted ZIP. Create a new tag and checksums. Never silently swap previously published binaries.

[Microsoft setup](https://learn.microsoft.com/azure/artifact-signing/quickstart) | [Signing tools](https://learn.microsoft.com/azure/artifact-signing/how-to-signing-integrations)