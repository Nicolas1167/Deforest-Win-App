[CmdletBinding()]
param(
 [Parameter(Mandatory)][string]$Exe,
 [switch]$Sign,
 [string]$Metadata,
 [string]$Publisher,
 [string]$Tools = "${env:ProgramFiles(x86)}\Microsoft\ArtifactSigningClientTools\bin"
)
$ErrorActionPreference = 'Stop'
$file = Get-Item -LiteralPath $Exe
if ($file.Name -ne 'DeforestSaveManager.exe') { throw 'Expected DeforestSaveManager.exe' }
$tool = Join-Path $Tools 'signtool.exe'
$dll = Join-Path $Tools 'Azure.CodeSigning.Dlib.dll'
$existing = Get-AuthenticodeSignature -LiteralPath $file.FullName
if (!$Sign) {
 [pscustomobject]@{Version=$file.VersionInfo.FileVersion;Status=$existing.Status;Publisher=$existing.SignerCertificate.Subject;Timestamped=($null -ne $existing.TimeStamperCertificate);ClientTools=((Test-Path $tool) -and (Test-Path $dll));SHA256=(Get-FileHash $file.FullName).Hash}
 return
}
if ($existing.Status -ne 'NotSigned' -or !$Metadata -or !$Publisher) { throw 'Provide an unsigned build, metadata path and expected publisher.' }
foreach ($path in $tool,$dll) {
 $check = Get-AuthenticodeSignature -LiteralPath $path
 if ($check.Status -ne 'Valid' -or $check.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation,') { throw "Unverified Microsoft component $path" }
}
$meta = (Get-Item -LiteralPath $Metadata).FullName
$config = Get-Content -Raw -LiteralPath $meta | ConvertFrom-Json
if ($config.Endpoint -notmatch '^https://[a-z0-9-]+\.codesigning\.azure\.net/?$' -or !$config.CodeSigningAccountName -or !$config.CertificateProfileName) { throw 'Check Azure public endpoint, account and profile.' }
$folder = Join-Path $file.DirectoryName ('signed-'+[guid]::NewGuid().ToString('N'))
New-Item -Type Directory -Path $folder | Out-Null
$copy = Join-Path $folder $file.Name
Copy-Item -LiteralPath $file.FullName -Destination $copy
try {
 & $tool sign /fd SHA256 /tr http://timestamp.acs.microsoft.com /td SHA256 /dlib $dll /dmdf $meta $copy
 if ($LASTEXITCODE) {throw 'Signing failed'}
 & $tool verify /pa /all /tw $copy
 if ($LASTEXITCODE) {throw 'Verification failed'}
 $sig = Get-AuthenticodeSignature -LiteralPath $copy
 if ($sig.Status -ne 'Valid' -or !$sig.TimeStamperCertificate -or $sig.SignerCertificate.GetNameInfo('SimpleName',$false) -ne $Publisher) {throw 'Check signature, timestamp and expected publisher'}
 Get-FileHash -LiteralPath $copy
} catch {
 if (Test-Path -LiteralPath $copy) {Remove-Item -LiteralPath $copy}
 throw
}