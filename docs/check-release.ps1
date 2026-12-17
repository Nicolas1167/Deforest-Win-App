$ErrorActionPreference = "Stop"
$config = Get-Content "$PSScriptRoot/release.json" -Raw | ConvertFrom-Json
$web = New-Object Net.WebClient
$hash = [Security.Cryptography.SHA256]::Create()
foreach($item in @(@("Deforest-Win-App",$config.windows,"DeforestSaveManager-Windows.zip"),@("Deforest-a-Planet-Save-Exporter",$config.extension,"Deforest-a-Planet-Save-Exporter.zip"))){
  $base = "https://github.com/Nicolas1167/"+$item[0]+"/releases/"
  $version = $web.DownloadData($base+"download/v"+$item[1]+"/"+$item[2])
  $live = $web.DownloadData($base+"latest/download/"+$item[2])
  $digest = [BitConverter]::ToString($hash.ComputeHash($live)).Replace("-","").ToLower()
  if($digest -ne [BitConverter]::ToString($hash.ComputeHash($version)).Replace("-","") -or !$web.DownloadString($base+"latest/download/SHA256SUMS.txt").Contains($digest)){throw $item[0]}
  if($item[0] -like "*Exporter" -and $digest -ne (Get-FileHash "$PSScriptRoot/../Exporter.zip").Hash){throw "Embedded extension differs"}
  Write-Output ("Verified "+$item[0]+" "+$item[1])
}
foreach($name in "","windows.html","extension.html","phone.html","android.html","support.html","privacy.html"){
  if(!$web.DownloadString($config.website+$name).Contains("suite20.css")){throw "Check page $name"}
}
if(!$config.storeUrl){Write-Warning "Store URL pending"}
if(!$config.extensionScreenshot){Write-Warning "Extension screenshot pending"}