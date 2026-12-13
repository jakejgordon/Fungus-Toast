[CmdletBinding()]
param(
    [string]$ProjectPath = '',
    [string]$SourceProject = '',
    [switch]$WhatIf
)

<#
.SYNOPSIS
Copies a Unity Library into a fresh worktree so its first Editor open, build or batch run skips most of the import.

.DESCRIPTION
A new worktree has no FungusToast.Unity\Library, so its first Unity start imports every asset and compiles every
shader from nothing. This copies the Library of the most recently used other checkout of this repository (the main
checkout or another worktree) on the same Unity version, skipping any project an Editor or batch Unity has open.

Left behind, so Unity rebuilds them:
- lock files (*-lock), which belong to the source's Editor;
- Bee build graphs (Library\Bee\*.dag*, *-inputdata.json), which hold the source folder's absolute paths. Scrapvolution
  found that a copied graph made a later player build read the old folder's files and fail with "scripts had compiler
  errors" and no error CS line once that folder was removed. Compiled artifacts still come across.

Does nothing when the target already has a Library. The copy only saves time: on failure it removes the partial copy,
and Unity imports from scratch as before. Adapted from Scrapvolution's Run-UnityPass.ps1 Library seed.

  .\scripts\seed_unity_library.ps1            # from the worktree's root, before its first Unity start
  .\scripts\seed_unity_library.ps1 -WhatIf    # only say which Library it would copy
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not $ProjectPath) { $ProjectPath = Join-Path $repository 'FungusToast.Unity' }
$ProjectPath = [IO.Path]::GetFullPath($ProjectPath).TrimEnd('\')
$library = Join-Path $ProjectPath 'Library'
if (Test-Path -LiteralPath $library) {
    Write-Host "$library already exists; nothing to seed."
    exit 0
}

$version = Get-Content -LiteralPath (Join-Path $ProjectPath 'ProjectSettings\ProjectVersion.txt') -Raw
$open = @(Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" -ErrorAction SilentlyContinue |
    Where-Object CommandLine | ForEach-Object { $_.CommandLine.Replace('/', '\') })

function Test-Source {
    param([string]$Project)
    return $Project -ne $ProjectPath -and
        (Test-Path -LiteralPath (Join-Path $Project 'Library\ArtifactDB')) -and
        (Get-Content -LiteralPath (Join-Path $Project 'ProjectSettings\ProjectVersion.txt') -Raw -ErrorAction SilentlyContinue) -eq $version -and
        -not ($open | Where-Object { $_.IndexOf($Project, [StringComparison]::OrdinalIgnoreCase) -ge 0 })
}

if ($SourceProject) {
    $SourceProject = [IO.Path]::GetFullPath($SourceProject).TrimEnd('\')
    if (-not (Test-Source $SourceProject)) {
        Write-Host "$SourceProject has no Library on Unity $($version.Trim().Split("`n")[0]), or a Unity process has it open."
        exit 2
    }
} else {
    $SourceProject = git -C $repository worktree list --porcelain | Where-Object { $_ -like 'worktree *' } |
        ForEach-Object { [IO.Path]::GetFullPath((Join-Path $_.Substring(9) 'FungusToast.Unity')).TrimEnd('\') } |
        Where-Object { Test-Source $_ } |
        Sort-Object { (Get-Item -LiteralPath (Join-Path $_ 'Library\ArtifactDB')).LastWriteTime } -Descending |
        Select-Object -First 1
}
if (-not $SourceProject) {
    Write-Host 'No other checkout has a closed Library on this Unity version; Unity will import from scratch.'
    exit 0
}

if ($WhatIf) {
    Write-Host "Would copy $SourceProject\Library to $library"
    exit 0
}

Write-Host "Copying Library from $SourceProject..."
$started = Get-Date
robocopy (Join-Path $SourceProject 'Library') $library /E /MT:16 /R:1 /W:1 /NFL /NDL /NJH /NJS /NP `
    /XF '*-lock' '*.dag' '*.dag.*' '*.dag_*' '*-inputdata.json' | Out-Null
$code = $LASTEXITCODE
if ($code -ge 8) {
    Remove-Item -LiteralPath $library -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Copy failed (robocopy exit $code); Unity will import from scratch."
    exit 1
}
Write-Host ("Seeded in {0:N0} s." -f ((Get-Date) - $started).TotalSeconds)
exit 0
