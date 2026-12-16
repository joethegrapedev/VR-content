& $compiler /noconfig /nostdlib /target:library "/out:$m/WarehouseRays.dll" @refs tools/simulation/WarehouseRays.cs tools/simulation/WarehouseSession.cs
if ($LASTEXITCODE) { throw 'Ray compiler failed' }
# Compile and apply the changes before any test assembly or test data exists.
& $compiler /noconfig /nostdlib /target:exe /out:Patch.exe @refs tools/simulation/Patch.cs
if ($LASTEXITCODE) { throw 'Patch compiler failed' }
Copy-Item "$m/Unity.Burst.Cecil.dll" .
& .\Patch.exe "$m/Assembly-CSharp.dll" "$m/game.new" "$m/WarehouseRays.dll"
if ($LASTEXITCODE) { throw 'Timeout patch failed' }
Move-Item "$m/game.new" "$m/Assembly-CSharp.dll" -Force
$a = Get-Content "$d/ScriptingAssemblies.json" -Raw | ConvertFrom-Json
$a.names += 'WarehouseRays.dll'
$a.types += 16
$a | ConvertTo-Json -Compress | Set-Content "$d/ScriptingAssemblies.json" -Encoding utf8NoBOM
$b = Get-Content "$d/RuntimeInitializeOnLoads.json" -Raw | ConvertFrom-Json
$b.root += @{assemblyName='WarehouseRays'; nameSpace=''; className='WarehouseRays'; methodName='Boot'; loadTypes=0; isUnityClass=$true}
$b | ConvertTo-Json -Depth 6 -Compress | Set-Content "$d/RuntimeInitializeOnLoads.json" -Encoding utf8NoBOM
Copy-Item INSTALL-WINDOWS.md,Warehouse.ps1 player/
python tools/simulation/package.py
if ($LASTEXITCODE) { throw 'Packaging failed' }
& .\player\Start-Warehouse.cmd -Check
if ($LASTEXITCODE) { throw 'Installation check failed' }
