param([string]$ProjectRoot=(Split-Path $PSScriptRoot -Parent),[switch]$LaunchChain)
$ErrorActionPreference='Stop'
# Keep this gate ASCII-only so Windows PowerShell can diagnose a BOM regression.
if($LaunchChain){
 $files=@('Tests/Run-RebirthSmoke.ps1','Tests/Run-SmokeProtected.ps1','Tests/Run-Smoke.ps1','Tests/Start-HiddenGame.ps1','Tests/Assert-ModResourceLog.ps1') | ForEach-Object {Get-Item -LiteralPath (Join-Path $ProjectRoot $_)}
}else{
 $files=Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'Tools'),(Join-Path $ProjectRoot 'Tests') -Filter '*.ps1' -Recurse -File | Where-Object {$_.FullName -notmatch '[\\/](?:bin|obj|node_modules|SmokeProtectedBackups)[\\/]'}
}
$strict=[Text.UTF8Encoding]::new($false,$true)
foreach($file in $files){
 $b=[IO.File]::ReadAllBytes($file.FullName)
 $bom=$b.Length -ge 3 -and $b[0] -eq 239 -and $b[1] -eq 187 -and $b[2] -eq 191
 [void]$strict.GetString($b)
 $nonAscii=$false;foreach($v in $b){if($v -gt 127){$nonAscii=$true;break}}
 if($nonAscii -and !$bom){throw ('Non-ASCII PowerShell source must be UTF-8 with BOM: '+$file.FullName)}
}
Write-Output ('PASS: PowerShell source encoding ('+@($files).Count+' scripts).')
