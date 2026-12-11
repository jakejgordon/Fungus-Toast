[CmdletBinding()]
param(
    [string[]]$Clicks = @('Custom Game', 'Start Game', 'Start Game'),
    [int]$StepSeconds = 4,
    [int]$SettleSeconds = 15,
    [string]$OutDir,
    [string]$UnityCli = (Join-Path $env:LOCALAPPDATA 'Unity\bin\unity.exe')
)

<#
.SYNOPSIS
Play-mode smoke test of FungusToast.Unity through the Unity CLI bridge (docs/UNITY_AGENT_TESTING.md).

.DESCRIPTION
Needs the Editor already open on this checkout's FungusToast.Unity (`unity open FungusToast.Unity`) and idle.
Backs up the development saves, mutes the Editor until Play Mode ends, enters Play Mode, captures the main menu, presses each button in -Clicks by its
visible label, captures after each press and again after -SettleSeconds, collects console warnings and errors,
exits Play Mode, and restores the saves even when a step fails.

Captures and console output go to -OutDir (default TEMP/unity-smoke/<timestamp>, gitignored). Exits 1 when the
console shows an error or exception, or a button was not found.

  .\scripts\unity_smoke.ps1
  .\scripts\unity_smoke.ps1 -Clicks 'Campaign' -SettleSeconds 5
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$projectPath = Join-Path $repoRoot 'FungusToast.Unity'
if (-not $OutDir) { $OutDir = Join-Path $repoRoot ('TEMP/unity-smoke/' + (Get-Date -Format 'yyyyMMdd-HHmmss')) }
$OutDir = [IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$saveDir = Join-Path $env:USERPROFILE 'AppData\LocalLow\jakejgordon\Fungus Toast'
$backupDir = Join-Path $OutDir 'save-backup'
$helperDir = Join-Path $projectPath 'Temp\agent'
New-Item -ItemType Directory -Force -Path $helperDir | Out-Null

$env:UNITY_NO_BANNER = '1'
$env:UNITY_PROJECT_PATH = $projectPath
if (-not (Test-Path $UnityCli)) { throw "Unity CLI not found at $UnityCli. Install it or pass -UnityCli." }

function Invoke-Bridge {
    param([Parameter(Mandatory)][string[]]$Arguments)
    $text = & $UnityCli command @Arguments --result-only 2>&1 | Out-String
    try { return $text | ConvertFrom-Json } catch { throw "unity command $($Arguments -join ' ') failed: $text" }
}

function Save-Capture {
    param([Parameter(Mandatory)][string]$Name)
    # Inline base64 only: a save_path is written under Assets/ and would create a tracked asset.
    $capture = Invoke-Bridge @('capture_game_view')
    $file = Join-Path $OutDir "$Name.png"
    [IO.File]::WriteAllBytes($file, [Convert]::FromBase64String($capture.base64))
    Write-Host "captured $file"
}

function Wait-PlayMode {
    param([Parameter(Mandatory)][string]$State)
    for ($i = 0; $i -lt 60; $i++) {
        # While the domain reloads the bridge answers with an error envelope instead of a status.
        try { $status = Invoke-Bridge @('editor_status') } catch { $status = $null }
        if ($status -and $status.PSObject.Properties['playMode'] -and $status.playMode -eq $State -and
            -not $status.compiling -and -not $status.domainReloadInProgress) { return }
        Start-Sleep -Seconds 1
    }
    throw "Editor did not reach play mode '$State'."
}

function Invoke-Click {
    param([Parameter(Mandatory)][string]$Label)
    if ($Label.Contains('"')) { throw 'Button labels may not contain quote characters.' }
    $file = Join-Path $helperDir 'click.cs'
    @"
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(UnityEngine.FindObjectsSortMode.None)) {
    if (t.text != null && t.text.Trim() == "$Label" && t.isActiveAndEnabled) {
        var b = t.GetComponentInParent<UnityEngine.UI.Button>();
        if (b != null && b.interactable) { b.onClick.Invoke(); return "clicked"; }
    }
}
return "not found";
"@ | Set-Content -LiteralPath $file -Encoding utf8
    return (Invoke-Bridge @('eval_file', '--file', $file)).result
}

$status = Invoke-Bridge @('editor_status')
if ($status.status -ne 'ready' -or $status.playMode -ne 'stopped') {
    throw "Editor is not idle (status=$($status.status), playMode=$($status.playMode)). Open it with: unity open `"$projectPath`""
}

New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
Get-ChildItem -Path $saveDir -Filter *.json -File -ErrorAction SilentlyContinue | Copy-Item -Destination $backupDir
$failures = New-Object System.Collections.Generic.List[string]

try {
    Invoke-Bridge @('clear_console') | Out-Null
    # Silent by default: mute the Editor until Play Mode ends (Assets/Editor/AgentPlayModeAudio.cs restores it).
    $muteFile = Join-Path $helperDir 'mute.cs'
    'return AgentPlayModeAudio.MuteUntilPlayModeEnds();' | Set-Content -LiteralPath $muteFile -Encoding utf8
    try { Invoke-Bridge @('eval_file', '--file', $muteFile) | Out-Null } catch { Write-Warning "Could not mute the Editor: $_" }
    Invoke-Bridge @('editor_play') | Out-Null
    Wait-PlayMode 'playing'
    Start-Sleep -Seconds $StepSeconds
    Save-Capture '00-start'

    $step = 1
    foreach ($label in $Clicks) {
        $result = Invoke-Click $label
        Write-Host "press '$label': $result"
        if ($result -ne 'clicked') { $failures.Add("button '$label' $result") }
        Start-Sleep -Seconds $StepSeconds
        Save-Capture ('{0:00}-{1}' -f $step, ($label -replace '[^A-Za-z0-9]+', '-'))
        $step++
    }

    Start-Sleep -Seconds $SettleSeconds
    Save-Capture ('{0:00}-settled' -f $step)

    $console = Invoke-Bridge @('console', '--level', 'warning', '--tail', '200')
    $console | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $OutDir 'console.json') -Encoding utf8
    foreach ($entry in $console.entries) {
        if ($entry.level -in @('error', 'exception', 'assert')) { $failures.Add("console $($entry.level): $($entry.message.Split("`n")[0])") }
    }
    Write-Host ("console: {0} error, {1} warn" -f $console.counts.error, $console.counts.warn)
}
finally {
    try { Invoke-Bridge @('editor_stop') | Out-Null } catch { Write-Warning "Could not exit play mode: $_" }
    foreach ($file in Get-ChildItem -Path $backupDir -Filter *.json -File) {
        Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $saveDir $file.Name) -Force
    }
    Get-ChildItem -Path $saveDir -Filter *.json -File -ErrorAction SilentlyContinue |
        Where-Object { -not (Test-Path (Join-Path $backupDir $_.Name)) } |
        ForEach-Object { Remove-Item -LiteralPath $_.FullName; Write-Host "removed save created by the run: $($_.Name)" }
    Write-Host "saves restored from $backupDir"
}

if ($failures.Count -gt 0) {
    $failures | ForEach-Object { Write-Host "FAIL $_" }
    exit 1
}
Write-Host "Smoke test passed. Output: $OutDir"
