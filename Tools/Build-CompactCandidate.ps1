# Build a local resource review candidate and exercise exactly those bytes in Unity.
param([Parameter(Mandatory)][string]$Payload,[Parameter(Mandatory)][string]$ProjectRoot)
$ErrorActionPreference='Stop'
if(Get-Process LBoL -ErrorAction SilentlyContinue){throw 'Close LBoL before running the protected resource build.'}
$payloadPath=(Resolve-Path -LiteralPath $Payload).Path
& (Join-Path $ProjectRoot 'Tests/Assert-PayloadVersion.ps1') -Payload $payloadPath
$version=(Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $payloadPath 'modinfo.json') | ConvertFrom-Json).Version
$tag='compact-'+$version+'-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+[guid]::NewGuid().ToString('N').Substring(0,6)
$work=Join-Path $ProjectRoot ('构建/'+$tag)
$evidence=Join-Path $ProjectRoot ('验证/'+$tag)
$inputPath=Join-Path $work 'source'
$outputPath=Join-Path $work 'KagerouPrototype'
$manifest=Join-Path $evidence 'compact-manifest.json'
$entry=Join-Path $ProjectRoot 'Tests/Run-RebirthSmoke.ps1'
$old=@{}
foreach($key in @(Get-ChildItem Env: | Where-Object Name -like 'KAGEROU_*')){
    $old[$key.Name]=$key.Value
}
try{
    foreach($key in $old.Keys){[Environment]::SetEnvironmentVariable($key,$null)}
    New-Item -ItemType Directory -Path $work,$evidence | Out-Null
    Copy-Item -LiteralPath $payloadPath -Destination $inputPath -Recurse
    # The subscribed release can share this version. Isolate the selector on a disposable copy.
    $infoPath=Join-Path $inputPath 'modinfo.json'
    $utf8=[Text.UTF8Encoding]::new($false,$true)
    $raw=$utf8.GetString([IO.File]::ReadAllBytes($infoPath))
    $title=[regex]'("Title"\s*:\s*)"(?:\\.|[^"\\])*"'
    if($title.Matches($raw).Count -ne 1){throw 'Expected a single mod title'}
    [IO.File]::WriteAllBytes($infoPath,$utf8.GetBytes($title.Replace($raw,'$1"Kagerou Local Verification"',1)))
    $probe=Join-Path $work 'probe'
    & dotnet build (Join-Path $ProjectRoot 'Tests/RuntimeSmoke/RuntimeSmoke.csproj') -c Release -o $probe --nologo
    if($LASTEXITCODE -ne 0){throw 'Native test probe build failed'}
    $env:KAGEROU_TEST_PLUGIN=Join-Path $probe 'RuntimeSmoke.dll'
    $env:KAGEROU_EXACT_PAYLOAD='1'
    $env:KAGEROU_TEST_BUILD=$inputPath
    $env:KAGEROU_TEST_MP='0'
    $baseline=New-Item -ItemType Directory -Path (Join-Path $evidence 'baseline')
    $env:KAGEROU_COMPACT_AUDIT=Join-Path $baseline.FullName 'native'
    & $entry -ArchiveRoot $baseline.FullName
    $reference=Join-Path $env:KAGEROU_COMPACT_AUDIT 'compact-asset-inventory.tsv'
    & python (Join-Path $ProjectRoot 'Tools/build_compact_assets.py') --inventory $reference --payload $inputPath --output $outputPath --report $manifest
    if($LASTEXITCODE -ne 0){throw 'Derivative build failed'}
    $env:KAGEROU_TEST_BUILD=$outputPath
    $env:KAGEROU_COMPACT_MANIFEST=$manifest
    $env:KAGEROU_COMPACT_REFERENCE=$reference
    foreach($mode in @('single','mp')){
        $run=New-Item -ItemType Directory -Path (Join-Path $evidence $mode)
        $env:KAGEROU_TEST_MP=if($mode -eq 'mp'){'1'}else{'0'}
        $env:KAGEROU_COMPACT_AUDIT=Join-Path $run.FullName 'native'
        & $entry -ArchiveRoot $run.FullName
    }
    Write-Output "Verified local review payload: $outputPath"
    Write-Output "Evidence: $evidence"
}finally{
    foreach($key in @(Get-ChildItem Env: | Where-Object Name -like 'KAGEROU_*')){[Environment]::SetEnvironmentVariable($key.Name,$null)}
    foreach($key in $old.Keys){[Environment]::SetEnvironmentVariable($key,$old[$key])}
}
