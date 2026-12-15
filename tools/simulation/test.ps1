$ErrorActionPreference = 'Stop'
$e = (mkdir evidence).FullName
$env:VR_TEST_PATH = $e
curl.exe -fsSL --retry 2 https://github.com/joethegrapedev/VR-content/releases/download/windows-link-v1-rc1/VR-Warehouse-Windows.zip -o player.zip
if ((Get-FileHash player.zip).Hash -ne 'da34118f34473203397db38b745057b1e17622d9d560533b414db554b3a03028') { throw 'Incorrect player' }
tar -xf player.zip -C (mkdir player).FullName
if ($LASTEXITCODE) { throw 'Unzip failed' }
$d = Resolve-Path player/RSAF_VRWarehouse_Data
$m = "$d/Managed"
$compiler = (Get-ChildItem 'C:/Program Files/Microsoft Visual Studio/2022/*/MSBuild/Current/Bin/Roslyn/csc.exe')[0].FullName
$refs = Get-ChildItem "$m/*.dll" | ForEach-Object { "/reference:$($_.FullName)" }
. ./tools/simulation/build.ps1
& $compiler /noconfig /nostdlib /target:library "/out:$m/Simulation.dll" @refs tools/simulation/Simulation.cs
if ($LASTEXITCODE) { throw 'Compile failed' }
$a = Get-Content "$d/ScriptingAssemblies.json" -Raw | ConvertFrom-Json
$a.names += 'Simulation.dll'
$a.types += 16
$a | ConvertTo-Json -Compress | Set-Content "$d/ScriptingAssemblies.json" -Encoding utf8NoBOM
$b = Get-Content "$d/RuntimeInitializeOnLoads.json" -Raw | ConvertFrom-Json
$b.root += @{assemblyName='Simulation'; nameSpace=''; className='Simulation'; methodName='Boot'; loadTypes=0; isUnityClass=$true}
$b | ConvertTo-Json -Depth 6 -Compress | Set-Content "$d/RuntimeInitializeOnLoads.json" -Encoding utf8NoBOM
cd player
$p = Start-Process .\RSAF_VRWarehouse.exe -ArgumentList "-force-d3d11 -force-driver-type-warp -screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile $e/player.log" -PassThru
try {
    for($i=0; $i -lt 240; $i++) {
        if ($p.WaitForExit(2000)) { break }
        if(Test-Path "$e/player.log") {
            $log = Get-Content "$e/player.log" -Raw
            if ($log -match 'Exception:|Crash!!!|Failed to initialize graphics' -or ($i -gt 23 -and $log -notmatch 'SIM: boot')) { break }
        }
    }
    if (!$p.HasExited) { $p.Kill(); throw 'Simulation failed or stalled' }
} finally {
    Get-Content "$e/player.log" | Select-String 'SIM:|Exception|[Mm]ock|Renderer:|[Ff]ailed' | Select-Object -First 60
}
if (!(Test-Path "$e/complete") -or $p.ExitCode -ne 0) { throw 'Incomplete simulation' }
Move-Item ../RC2.zip "$e/VR-Warehouse-Windows.zip"
