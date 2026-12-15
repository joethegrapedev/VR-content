$ErrorActionPreference = 'Stop'
$root = Join-Path $env:RUNNER_TEMP 'VR Warehouse'
python -m zipfile -e Builds/VR-Warehouse-Windows.zip "$root"
if ($LASTEXITCODE) { throw 'Extraction failed' }
Set-Location $root
if ((Test-Path 'RSAF_VRWarehouse_Data/Output/*.xls') -or
    (Test-Path 'RSAF_VRWarehouse_Data/_MyProject/saves/PlayerInfo.json')) { throw 'Session data present' }
& .\Start-Warehouse.cmd -Check
if ($LASTEXITCODE) { throw 'Verification failed' }
$file = 'RSAF_VRWarehouse_Data/boot.config'
Copy-Item $file original
try {
    Add-Content $file 'invalid'
    & .\Start-Warehouse.cmd -Check
    if (!$LASTEXITCODE) { throw 'Corrupt config accepted' }
    Set-Content $file 'version https://git-lfs.github.com/spec/v1'
    & .\Start-Warehouse.cmd -Check
    if (!$LASTEXITCODE) { throw 'LFS pointer accepted' }
} finally { Move-Item original $file -Force }
$log = Join-Path $env:RUNNER_TEMP 'Warehouse.log'
$player = Start-Process -FilePath "$root\RSAF_VRWarehouse.exe" -WorkingDirectory $root -ArgumentList ('-batchmode -nographics -logFile "{0}"' -f $log) -PassThru
try {
    $early = $player.WaitForExit(20000)
} finally {
    if (!$player.HasExited) { $player.Kill(); $player.WaitForExit() }
}
Get-Content $log -Tail 100
$text = Get-Content $log -Raw
if ($early -or $text -notmatch 'Initialize engine version' -or $text -notmatch 'ReloadAssembly|Reloading assemblies|MonoManager|End Mono' -or
    $text -notmatch 'UnloadTime|Unloading [0-9]+ unused serialized files' -or
    $text -match 'Failed to load player data|Crash!!!|Fatal error|DllNotFoundException|FileNotFoundException|NullReferenceException|TypeLoadException|MissingMethodException') {
    throw 'Unity startup failed or insufficient evidence of scene initialization'
}
Write-Host 'Windows headless startup passed. No headset, graphics, inputs or HDMI tested.'
exit 0
