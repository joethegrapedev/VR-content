# Windows PowerShell 5.1. Never change system runtime settings or require admin.
[CmdletBinding()]
param(
    [switch]$Check,
    [switch]$Mirror,
    [string]$LinkRoot = "$env:ProgramFiles\Oculus"
)
$ErrorActionPreference = 'Stop'
$game = 'RSAF_VRWarehouse'
$data = "${game}_Data"

function Test-Checksums {
    $manifest = Join-Path $PSScriptRoot 'SHA256SUMS.txt'
    if (!(Test-Path -LiteralPath $manifest -PathType Leaf)) {
        throw 'Missing SHA256SUMS.txt. Use the packaged Windows release for full verification.'
    }
    $seen = @{}
    foreach ($line in (Get-Content -LiteralPath $manifest -Encoding UTF8)) {
        if ($line -notmatch '^([a-f0-9]{64})  (.+)$') { throw 'Invalid SHA256SUMS.txt entry.' }
        $expected = $Matches[1]
        $relative = $Matches[2]
        if ($relative -match '(^/|[:\\]|(^|/)\.\.(/|$))' -or $seen.ContainsKey($relative)) {
            throw "Invalid or duplicate checksum path $relative."
        }
        $seen[$relative] = $true
        $file = Join-Path $PSScriptRoot $relative
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing $relative." }
        $hasher = [System.Security.Cryptography.SHA256]::Create()
        $stream = [IO.File]::OpenRead($file)
        try {
            $actual = [BitConverter]::ToString($hasher.ComputeHash($stream)).Replace('-', '')
        } finally {
            $stream.Dispose()
            $hasher.Dispose()
        }
        if ($actual -ne $expected) {
            throw "Checksum mismatch for $relative. Extract a fresh Windows release."
        }
    }
    if (!$seen.ContainsKey("$game.exe")) { throw 'Missing game checksum.' }
    Write-Host "Verified $($seen.Count) SHA-256 checksums."
}

function Test-Install {
    $required = @(
        "$game.exe", 'UnityPlayer.dll', 'MonoBleedingEdge\EmbedRuntime\mono-2.0-bdwgc.dll',
        "$data\Managed\Assembly-CSharp.dll", "$data\Managed\Unity.XR.Oculus.dll",
        "$data\Plugins\x86_64\OVRPlugin.dll", "$data\Plugins\x86_64\OculusXRPlugin.dll",
        "$data\UnitySubsystems\OculusXRPlugin\UnitySubsystemsManifest.json",
        "$data\boot.config", "$data\globalgamemanagers", "$data\globalgamemanagers.assets",
        "$data\resources.assets", "$data\resources.assets.resS", "$data\level5.resS"
    )
    foreach ($i in 0..5) {
        $required += "$data\level$i", "$data\sharedassets$i.assets", "$data\sharedassets$i.assets.resS"
    }
    foreach ($name in $required) {
        $path = Join-Path $PSScriptRoot $name
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "Missing $name. Extract the complete Windows package into a new folder."
        }
        $size = (Get-Item -LiteralPath $path).Length
        if (!$size) { throw "Empty file $name. Extract the complete package again." }
        if ($size -lt 1024 -and (Get-Content -LiteralPath $path -TotalCount 1) -like 'version https://git-lfs*') {
            throw "$name is only a Git LFS pointer. Download the Windows release or run git lfs pull in your clone."
        }
    }
    # The original PC player saves inside its data folder. Never truncate an existing result.
    foreach ($relative in '_MyProject\saves','Output') {
        $dir = Join-Path $PSScriptRoot "$data\$relative"
        try {
            [void][IO.Directory]::CreateDirectory($dir)
            $probe = Join-Path $dir ([IO.Path]::GetRandomFileName())
            [IO.File]::Open($probe, 'CreateNew', 'Write', 'None').Dispose()
            [IO.File]::Delete($probe)
            foreach ($file in (Get-ChildItem -LiteralPath $dir -File)) {
                if ($file.Extension -in '.json','.xls') {
                    [IO.File]::Open($file.FullName, 'Open', 'Write', 'None').Dispose()
                }
            }
        } catch {
            throw "Cannot write to $dir. Close Excel and the game. Use an extracted folder you own. $($_.Exception.Message)"
        }
    }
    Write-Host 'Core game files present. Save and leaderboard locations writable.'
}

function Start-Mirror {
    $tool = Join-Path $LinkRoot 'Support\oculus-diagnostics\OculusMirror.exe'
    if (!(Test-Path -LiteralPath $tool -PathType Leaf)) {
        throw "Mirror utility missing at $tool. Use the game window or specify -LinkRoot for a custom installation."
    }
    Start-Process -FilePath $tool -WorkingDirectory (Split-Path $tool)
}

try {
    if (![Environment]::Is64BitOperatingSystem) { throw 'Use a 64-bit Windows PC.' }
    if ($Mirror -and $Check) { throw 'Choose either -Check or -Mirror.' }
    if ($Mirror) { Start-Mirror; exit 0 }
    if (Get-Process -Name $game -ErrorAction SilentlyContinue) {
        throw 'Warehouse is already running. Close it before starting again.'
    }
    Test-Install
    $client = Join-Path $LinkRoot 'Support\oculus-client\OculusClient.exe'
    if ($Check) {
        Test-Checksums
        if (!(Test-Path -LiteralPath $client)) { Write-Warning "Link client not found at $client." }
        Write-Host 'Local check only. Headset, GPU, runtime and HDMI still need a live test.'
        exit 0
    }
    if (!(Get-Process -Name OculusClient -ErrorAction SilentlyContinue)) {
        if (Test-Path -LiteralPath $client -PathType Leaf) {
            Start-Process -FilePath $client -WorkingDirectory (Split-Path $client)
        } else {
            Write-Warning 'Open Meta Horizon Link manually. If missing, install it from https://www.meta.com/quest/setup/'
        }
    }
    Write-Host '1. Sign in to Meta Horizon Link on this PC. Connect Quest 2 by USB.'
    Write-Host '2. In the headset open Link, disable Air Link, choose this PC and launch.'
    Write-Host '3. Wait until you see the PC VR environment inside the headset.'
    $answer = Read-Host 'Press Enter when ready to start Warehouse or type Q to cancel'
    if ($answer -match '^q') { exit 0 }
    $logs = Join-Path $env:LOCALAPPDATA 'VR Warehouse\Logs'
    [void][IO.Directory]::CreateDirectory($logs)
    $log = Join-Path $logs ("Player-{0:yyyyMMdd-HHmmss}.log" -f (Get-Date))
    Write-Host "Unity log: $log"
    $player = Start-Process -FilePath (Join-Path $PSScriptRoot "$game.exe") -WorkingDirectory $PSScriptRoot -ArgumentList ('-logFile "{0}"' -f $log) -PassThru
    if ($player.WaitForExit(5000)) { throw "Game closed during startup (exit $($player.ExitCode)). Check $log." }
    Write-Host 'Confirm stereo and head tracking in the headset. For HDMI use Windows + P, Duplicate.'
    Write-Host 'Show the game window. If blank or split, try Start-Warehouse.cmd -Mirror.'
    $player.WaitForExit()
    if ($player.ExitCode -ne 0) { throw "Game exited with code $($player.ExitCode). Check $log." }
    exit 0
} catch {
    Write-Host "Warehouse: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
