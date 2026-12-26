#requires -Version 5.1
<#
.SYNOPSIS
  M1-C-2 safe restore of the game save directory from a verified backup package.
.DESCRIPTION
  Default mode is DRY RUN: validates backup, target and paths, prints the plan,
  and changes nothing. Pass -ExecuteRestore to actually restore.

  Safety properties:
  - Refuses to run while the game process is running.
  - Rejects a backup root, backup payload root, target root, or existing safety root
    that is itself a reparse point (Junction/SymbolicLink/other) without following,
    modifying, or deleting the link.
  - Tree traversal is an explicit non-recursive stack walk (it does not use
    Get-ChildItem -Recurse) and rejects any subdirectory/file reparse point
    encountered BEFORE descending into or reading it. A subdirectory Junction in
    the backup payload or target aborts the operation without following the link.
  - SafetyRoot is MANDATORY: the caller must choose a directory outside the target,
    the backup, and the Git repository (no machine-specific default path).
  - Validates backup package SHA256 manifest before touching the target.
  - Production mode only accepts the exact expected save directory.
  - Requires the backup to be outside the target/repo and the target to be outside the repo.
  - Lists every EXTRA target file (not in backup) and warns explicitly when
    -AllowRemoveExtraTargetFiles is set that those extra files will be deleted.
  - Before any target change, copies the current target into a new pre-restore safety package
    outside the target, outside the backup, and outside the repo, and verifies it.
  - Never uses robocopy /MIR or any recursive sync/delete.
  - Target files absent from the backup ("extra" files) are NOT removed unless
    -AllowRemoveExtraTargetFiles is explicitly supplied; each removal is logged.
  - After restore, regenerates the target SHA256 manifest (written under SafetyRoot)
    and compares every file/size/hash and directory against the backup manifest.
    Only a complete match reports RESTORE_VERIFIED_IDENTICAL.
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$BackupDir,
  [string]$TargetDir = (Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen'),
  [Parameter(Mandatory = $true)][string]$SafetyRoot,
  [switch]$ExecuteRestore,
  [switch]$AllowRemoveExtraTargetFiles,
  [switch]$SimulationTest,
  [string]$ProcessName = 'Probably Stolen',
  [string]$RepoRoot = ''
)

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
$script:LogLines = New-Object System.Collections.ArrayList
$script:LogFilePath = ''

function Write-Log {
  param([string]$Message)
  $line = '[{0}] {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Message
  [void]$script:LogLines.Add($line)
  Write-Host $line
}

function Fail {
  param([string]$Message)
  Write-Log ('[FAIL] ' + $Message)
  if ($script:LogFilePath -ne '') { Save-LogFile $script:LogFilePath }
  exit 1
}

function Get-NormPath {
  param([string]$Path)
  if ([string]::IsNullOrWhiteSpace($Path)) { throw 'empty path' }
  return [System.IO.Path]::GetFullPath($Path).TrimEnd('\')
}

function Test-SameOrUnder {
  param([string]$Child, [string]$Parent)
  $c = Get-NormPath $Child
  $p = Get-NormPath $Parent
  if ([string]::Equals($c, $p, [System.StringComparison]::OrdinalIgnoreCase)) { return $true }
  return $c.StartsWith($p + '\', [System.StringComparison]::OrdinalIgnoreCase)
}

function Test-IsReparsePoint {
  param([string]$Path)
  $attrs = [System.IO.File]::GetAttributes($Path)
  return (($attrs -band [System.IO.FileAttributes]::ReparsePoint) -ne 0)
}

function Get-Sha256 {
  param([string]$Path)
  $sha = [System.Security.Cryptography.SHA256]::Create()
  $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::Read)
  try {
    $bytes = $sha.ComputeHash($stream)
    return ([System.BitConverter]::ToString($bytes)).Replace('-', '').ToLowerInvariant()
  }
  finally {
    $stream.Dispose()
    $sha.Dispose()
  }
}

function Get-SafeTree {
  param([string]$Root)
  $rootFull = Get-NormPath $Root
  try { $rootIsReparse = Test-IsReparsePoint $rootFull }
  catch { throw ('cannot read directory attributes: ' + $_.Exception.Message + '; refusing to continue: ' + $rootFull) }
  if ($rootIsReparse) {
    throw ('root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to follow, read, copy, modify, or delete it: ' + $rootFull)
  }
  $dirList = New-Object System.Collections.ArrayList
  $fileList = New-Object System.Collections.ArrayList
  $stack = New-Object System.Collections.Stack
  $stack.Push($rootFull)
  while ($stack.Count -gt 0) {
    $current = [string]$stack.Pop()
    $entries = @(Get-ChildItem -LiteralPath $current -Force)
    foreach ($entry in $entries) {
      $attrs = $entry.Attributes
      # Check BEFORE descending/copying/reading: any reparse point (including a subdirectory Junction) aborts the walk.
      if (($attrs -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw ('reparse point (Junction/SymbolicLink or other reparse type) encountered in directory tree; refusing to follow, read, copy, modify, or delete it: ' + $entry.FullName)
      }
      if (($attrs -band [System.IO.FileAttributes]::Directory) -ne 0) {
        [void]$dirList.Add($entry.FullName)
        $stack.Push($entry.FullName)
      }
      else {
        [void]$fileList.Add($entry)
      }
    }
  }
  return [pscustomobject]@{
    Root = $rootFull
    Directories = @($dirList | Sort-Object)
    Files = @($fileList | Sort-Object FullName)
  }
}

function Get-Manifest {
  param([string]$Root)
  $tree = Get-SafeTree -Root $Root
  $rootFull = $tree.Root
  $items = @()
  foreach ($f in $tree.Files) {
    $rel = $f.FullName.Substring($rootFull.Length + 1).Replace('\', '/')
    $items += [pscustomobject]@{
      RelativePath = $rel
      Length = [int64]$f.Length
      SHA256 = (Get-Sha256 $f.FullName)
    }
  }
  return $items
}

function Get-DirectoryList {
  param([string]$Root)
  $tree = Get-SafeTree -Root $Root
  $rootFull = $tree.Root
  $dirs = @()
  foreach ($d in $tree.Directories) {
    $dirs += $d.Substring($rootFull.Length + 1).Replace('\', '/')
  }
  return $dirs
}

function Test-SafeRelativePath {
  param([string]$Rel)
  if ([string]::IsNullOrWhiteSpace($Rel)) { return $false }
  if ($Rel.StartsWith('/') -or $Rel.StartsWith('\')) { return $false }
  if ($Rel -match '^[A-Za-z]:') { return $false }
  $parts = $Rel -split '/'
  foreach ($p in $parts) {
    if ($p -eq '' -or $p -eq '.' -or $p -eq '..') { return $false }
  }
  return $true
}

function Read-ManifestFile {
  param([string]$Path)
  if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw ('manifest not found: ' + $Path) }
  $lines = [System.IO.File]::ReadAllLines($Path, [System.Text.Encoding]::UTF8)
  $items = @()
  $seen = @{}
  foreach ($raw in $lines) {
    $line = $raw.TrimStart([char]0xFEFF).TrimEnd("`r", "`n")
    if ($line -eq '') { throw 'blank line in SHA256SUMS.txt is not allowed' }
    if ($line -notmatch '^([0-9a-fA-F]{64}) \*(.+)$') { throw ('invalid manifest line: ' + $line) }
    $hash = $Matches[1].ToLowerInvariant()
    $rel = $Matches[2].Replace('\', '/')
    if (-not (Test-SafeRelativePath $rel)) { throw ('unsafe relative path in manifest: ' + $rel) }
    if ($seen.ContainsKey($rel)) { throw ('duplicate manifest path: ' + $rel) }
    $seen[$rel] = $true
    $items += [pscustomobject]@{ RelativePath = $rel; Length = [int64]-1; SHA256 = $hash }
  }
  if ($items.Count -eq 0) { throw 'manifest is empty' }
  return $items
}

function Compare-Manifests {
  param($Expected, $Actual, [string]$ExpectedName, [string]$ActualName)
  $diffs = New-Object System.Collections.ArrayList
  $expMap = @{}
  foreach ($e in @($Expected)) {
    if ($expMap.ContainsKey($e.RelativePath)) { [void]$diffs.Add("duplicate in $ExpectedName`: $($e.RelativePath)") }
    $expMap[$e.RelativePath] = $e
  }
  $actMap = @{}
  foreach ($a in @($Actual)) {
    if ($actMap.ContainsKey($a.RelativePath)) { [void]$diffs.Add("duplicate in $ActualName`: $($a.RelativePath)") }
    $actMap[$a.RelativePath] = $a
  }
  foreach ($k in $expMap.Keys) {
    if (-not $actMap.ContainsKey($k)) {
      [void]$diffs.Add("missing in $ActualName`: $k")
    }
    else {
      if ([int64]$expMap[$k].Length -ge 0 -and [int64]$expMap[$k].Length -ne [int64]$actMap[$k].Length) {
        [void]$diffs.Add("length mismatch: $k expected=$($expMap[$k].Length) actual=$($actMap[$k].Length)")
      }
      if (-not [string]::Equals($expMap[$k].SHA256, $actMap[$k].SHA256, [System.StringComparison]::OrdinalIgnoreCase)) {
        [void]$diffs.Add("sha256 mismatch: $k expected=$($expMap[$k].SHA256) actual=$($actMap[$k].SHA256)")
      }
    }
  }
  foreach ($k in $actMap.Keys) {
    if (-not $expMap.ContainsKey($k)) { [void]$diffs.Add("extra in $ActualName`: $k") }
  }
  return $diffs
}

function Copy-TreeNoDelete {
  param([string]$Source, [string]$Destination)
  $src = Get-NormPath $Source
  $dst = Get-NormPath $Destination
  if (-not (Test-Path -LiteralPath $src -PathType Container)) { throw ('source is not a directory: ' + $src) }
  if (Test-Path -LiteralPath $dst) { throw ('destination already exists: ' + $dst) }
  # Walk and validate the whole tree BEFORE creating the destination or copying anything.
  $tree = Get-SafeTree -Root $src
  [void][System.IO.Directory]::CreateDirectory($dst)
  foreach ($d in $tree.Directories) {
    $rel = $d.Substring($src.Length + 1)
    [void][System.IO.Directory]::CreateDirectory((Join-Path $dst $rel))
  }
  foreach ($f in $tree.Files) {
    $rel = $f.FullName.Substring($src.Length + 1)
    $to = Join-Path $dst $rel
    $parent = [System.IO.Path]::GetDirectoryName($to)
    if (-not [System.IO.Directory]::Exists($parent)) { [void][System.IO.Directory]::CreateDirectory($parent) }
    [System.IO.File]::Copy($f.FullName, $to, $false)
  }
}

function Write-TextNoBom {
  param([string]$Path, [string[]]$Lines)
  $enc = New-Object System.Text.UTF8Encoding($false)
  [System.IO.File]::WriteAllLines($Path, $Lines, $enc)
}

function Save-LogFile {
  param([string]$Path)
  try {
    Write-TextNoBom -Path $Path -Lines ([string[]]$script:LogLines)
  }
  catch {
    Write-Host ('[WARN] could not write log file: ' + $_.Exception.Message)
  }
}

function Write-SafetyPackage {
  param([string]$SourceDir, [string]$DestDir, [string]$Kind)
  [void][System.IO.Directory]::CreateDirectory($DestDir)
  $payload = Join-Path $DestDir 'payload'
  $before = @(Get-Manifest $SourceDir)
  $dirsBefore = @(Get-DirectoryList $SourceDir)
  Copy-TreeNoDelete -Source $SourceDir -Destination $payload
  $after = @(Get-Manifest $SourceDir)
  $backupManifest = @(Get-Manifest $payload)
  $dirsBackup = @(Get-DirectoryList $payload)
  $d1 = @(Compare-Manifests -Expected $before -Actual $after -ExpectedName 'targetBefore' -ActualName 'targetAfter')
  $d2 = @(Compare-Manifests -Expected $before -Actual $backupManifest -ExpectedName 'targetBefore' -ActualName 'safetyPayload')
  if ($d1.Count -gt 0 -or $d2.Count -gt 0) {
    throw 'safety backup verification failed (target changed or copy mismatch)'
  }
  $sumLines = @()
  foreach ($m in $backupManifest) { $sumLines += ($m.SHA256 + ' *' + $m.RelativePath) }
  Write-TextNoBom -Path (Join-Path $DestDir 'SHA256SUMS.txt') -Lines ([string[]]$sumLines)
  Write-TextNoBom -Path (Join-Path $DestDir 'DIRECTORIES.txt') -Lines ([string[]]@($dirsBackup | Sort-Object))
  $meta = [ordered]@{
    schema = 1
    kind = $Kind
    createdAtUtc = (Get-Date).ToUniversalTime().ToString('o')
    sourceDir = (Get-NormPath $SourceDir)
    fileCount = $backupManifest.Count
    directoryCount = $dirsBackup.Count
    verification = 'VERIFIED_IDENTICAL'
  }
  Write-TextNoBom -Path (Join-Path $DestDir 'backup-info.json') -Lines @(($meta | ConvertTo-Json -Depth 5))
}

try {
  if (-not $RepoRoot) { $RepoRoot = Join-Path $PSScriptRoot '..\..' }
  $repoFull = Get-NormPath $RepoRoot
  $expectedSave = Get-NormPath (Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen')
  $backupFull = Get-NormPath $BackupDir
  $targetFull = Get-NormPath $TargetDir
  $safetyRootFull = Get-NormPath $SafetyRoot

  Write-Log 'RESTORE START'
  Write-Log ('mode=' + $(if ($SimulationTest) { 'SIMULATION_TEST' } else { 'PRODUCTION' }))
  Write-Log ('executeRestore=' + [bool]$ExecuteRestore)
  Write-Log ('allowRemoveExtraTargetFiles=' + [bool]$AllowRemoveExtraTargetFiles)
  Write-Log ('backupDir=' + $backupFull)
  Write-Log ('targetDir=' + $targetFull)
  Write-Log ('safetyRoot=' + $safetyRootFull)

  if (-not (Test-Path -LiteralPath $backupFull -PathType Container)) { Fail ('backup directory does not exist: ' + $backupFull) }
  if (-not (Test-Path -LiteralPath $targetFull -PathType Container)) { Fail ('target directory does not exist: ' + $targetFull) }

  # If the backup root or target root itself is a reparse point, reject before reading/enumerating/modifying anything; never follow or alter the link.
  try { $backupIsReparse = Test-IsReparsePoint $backupFull }
  catch { Fail ('cannot read backup source root directory attributes: ' + $_.Exception.Message + '; refusing to continue') }
  if ($backupIsReparse) {
    Fail ('backup source root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to follow, read, modify, or delete it: ' + $backupFull)
  }
  try { $targetIsReparse = Test-IsReparsePoint $targetFull }
  catch { Fail ('cannot read restore target root directory attributes: ' + $_.Exception.Message + '; refusing to continue') }
  if ($targetIsReparse) {
    Fail ('restore target root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to follow, read, modify, or delete it: ' + $targetFull)
  }
  if (Test-Path -LiteralPath $safetyRootFull) {
    try { $safetyRootIsReparse = Test-IsReparsePoint $safetyRootFull }
    catch { Fail ('cannot read safety root attributes: ' + $_.Exception.Message + '; refusing to continue') }
    if ($safetyRootIsReparse) {
      Fail ('safety root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to write through or modify it: ' + $safetyRootFull)
    }
  }

  if ($SimulationTest) {
    if (Test-SameOrUnder $targetFull $expectedSave) { Fail 'SIMULATION_TEST must not use the real save directory as target' }
  }
  else {
    if (-not [string]::Equals($targetFull, $expectedSave, [System.StringComparison]::OrdinalIgnoreCase)) {
      Fail ('target is not the expected game save directory: ' + $targetFull)
    }
  }
  if (Test-SameOrUnder $targetFull $repoFull) { Fail 'target must not be inside the repository' }
  if (Test-SameOrUnder $backupFull $repoFull) { Fail 'backup directory must not be inside the repository' }
  if (Test-SameOrUnder $backupFull $targetFull) { Fail 'backup must not be inside the target directory' }
  if (Test-SameOrUnder $targetFull $backupFull) { Fail 'target must not be inside the backup directory' }
  if (Test-SameOrUnder $safetyRootFull $targetFull) { Fail 'safety root must be outside the target directory' }
  if (Test-SameOrUnder $targetFull $safetyRootFull) { Fail 'target must not be inside the safety root' }
  if (Test-SameOrUnder $safetyRootFull $backupFull) { Fail 'safety root must not be inside the backup directory' }
  if (Test-SameOrUnder $backupFull $safetyRootFull) { Fail 'backup must not be inside the safety root' }
  if (Test-SameOrUnder $safetyRootFull $repoFull) { Fail 'safety root must be outside the Git repository' }
  if (Test-SameOrUnder $safetyRootFull $expectedSave) { Fail 'safety root must be outside the real save directory' }

  $running = @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue)
  if ($running.Count -gt 0) {
    $pids = ($running | ForEach-Object { $_.Id }) -join ','
    Fail ('game process is running (' + $ProcessName + ', pid=' + $pids + '); close the game first')
  }
  Write-Log ('game process check: no running process named ' + $ProcessName)

  $payloadDir = Join-Path $backupFull 'payload'
  $manifestPath = Join-Path $backupFull 'SHA256SUMS.txt'
  if (-not (Test-Path -LiteralPath $payloadDir -PathType Container)) { Fail 'backup payload directory missing' }
  try { $payloadIsReparse = Test-IsReparsePoint $payloadDir }
  catch { Fail ('cannot read backup payload root attributes: ' + $_.Exception.Message + '; refusing to continue') }
  if ($payloadIsReparse) {
    Fail ('backup payload root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to follow, read, modify, or delete it: ' + $payloadDir)
  }
  if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) { Fail 'backup SHA256SUMS.txt missing' }

  Write-Log 'validating backup package manifest against backup payload...'
  $backupExpected = @(Read-ManifestFile $manifestPath)
  $backupActual = @(Get-Manifest $payloadDir)
  $bDiffs = @(Compare-Manifests -Expected $backupExpected -Actual $backupActual -ExpectedName 'backupManifest' -ActualName 'backupPayload')
  if ($bDiffs.Count -gt 0) {
    foreach ($d in $bDiffs) { Write-Log ('  ' + $d) }
    Fail 'backup package verification FAILED; refusing to touch target'
  }
  $backupNames = @($backupActual | ForEach-Object { $_.RelativePath })
  if ($backupNames -notcontains 'saves_index.es3') { Fail 'backup payload does not contain saves_index.es3; refusing to restore' }
  Write-Log ('backup verification: OK (files=' + $backupActual.Count + ')')

  $currentManifest = @(Get-Manifest $targetFull)
  $currentNames = @($currentManifest | ForEach-Object { $_.RelativePath })
  $backupNameSet = @{}
  foreach ($n in $backupNames) { $backupNameSet[$n] = $true }
  $currentNameSet = @{}
  foreach ($n in $currentNames) { $currentNameSet[$n] = $true }
  $extraFiles = @($currentNames | Where-Object { -not $backupNameSet.ContainsKey($_) } | Sort-Object)
  $missingInTarget = @($backupNames | Where-Object { -not $currentNameSet.ContainsKey($_) } | Sort-Object)
  $changedFiles = @()
  $currentMap = @{}
  foreach ($m in $currentManifest) { $currentMap[$m.RelativePath] = $m }
  $backupMap = @{}
  foreach ($m in $backupActual) { $backupMap[$m.RelativePath] = $m }
  foreach ($n in $backupNames) {
    if ($currentNameSet.ContainsKey($n)) {
      $c = $currentMap[$n]
      $b = $backupMap[$n]
      if ([int64]$c.Length -ne [int64]$b.Length -or -not [string]::Equals($c.SHA256, $b.SHA256, [System.StringComparison]::OrdinalIgnoreCase)) {
        $changedFiles += $n
      }
    }
  }
  Write-Log ('target current files=' + $currentManifest.Count + ', backup files=' + $backupActual.Count)
  Write-Log ('plan: overwriteOrCreate=' + $backupActual.Count + ', missingInTarget=' + $missingInTarget.Count + ', changedInTarget=' + $changedFiles.Count + ', extraInTarget=' + $extraFiles.Count)
  if ($extraFiles.Count -gt 0) {
    Write-Log ('extra target files (not in backup): count=' + $extraFiles.Count)
    foreach ($f in $extraFiles) { Write-Log ('  EXTRA: ' + $f) }
    Write-Log ('WARNING: the ' + $extraFiles.Count + ' EXTRA target file(s) listed above are not present in the backup.')
    if ($AllowRemoveExtraTargetFiles) {
      Write-Log 'WARNING: -AllowRemoveExtraTargetFiles is set: those EXTRA target files WILL BE DELETED from the target if -ExecuteRestore runs (a pre-restore safety package is created and verified first). Review every EXTRA entry before executing.'
    }
    else {
      Write-Log 'WARNING: -AllowRemoveExtraTargetFiles is NOT set: execution would refuse to delete those EXTRA target files.'
    }
  }
  if ($changedFiles.Count -gt 0) {
    Write-Log 'changed target files (will be replaced by backup version):'
    foreach ($f in $changedFiles) { Write-Log ('  CHANGED: ' + $f) }
  }
  if ($missingInTarget.Count -gt 0) {
    Write-Log 'files missing in target (will be created from backup):'
    foreach ($f in $missingInTarget) { Write-Log ('  MISSING: ' + $f) }
  }

  if (-not $ExecuteRestore) {
    if ($extraFiles.Count -gt 0 -and -not $AllowRemoveExtraTargetFiles) {
      Write-Log 'DRY_RUN: -ExecuteRestore not supplied; no changes made. Note: extra target files exist and -AllowRemoveExtraTargetFiles would be required to remove them.'
    }
    else {
      Write-Log 'DRY_RUN: -ExecuteRestore not supplied; validation passed; no changes made.'
    }
    Write-Log 'RESTORE_DRY_RUN_OK'
    exit 0
  }

  if ($extraFiles.Count -gt 0 -and -not $AllowRemoveExtraTargetFiles) {
    Fail ('target has ' + $extraFiles.Count + ' extra file(s) not present in backup; refusing to delete without -AllowRemoveExtraTargetFiles')
  }

  $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
  [void][System.IO.Directory]::CreateDirectory($safetyRootFull)
  $safetyDir = Join-Path $safetyRootFull ('pre_restore_' + $stamp)
  if (Test-Path -LiteralPath $safetyDir) { Fail ('pre-restore safety directory already exists; refusing to overwrite: ' + $safetyDir) }
  $restoreLog = Join-Path $safetyRootFull ('restore_' + $stamp + '.log')
  $script:LogFilePath = $restoreLog
  Write-Log ('creating pre-restore safety package: ' + $safetyDir)
  try {
    Write-SafetyPackage -SourceDir $targetFull -DestDir $safetyDir -Kind 'm1-c-2-pre-restore-safety'
  }
  catch {
    Fail ('pre-restore safety backup FAILED; target untouched: ' + $_.Exception.Message)
  }
  Write-Log ('pre-restore safety package verified: ' + $safetyDir)

  try {
    if ($extraFiles.Count -gt 0) {
      Write-Log ('WARNING: deleting ' + $extraFiles.Count + ' extra target file(s) not present in backup because -AllowRemoveExtraTargetFiles was explicitly supplied; pre-restore safety package: ' + $safetyDir)
      foreach ($rel in $extraFiles) {
        if (-not (Test-SafeRelativePath $rel)) { throw ('unsafe extra path: ' + $rel) }
        $p = Join-Path $targetFull ($rel.Replace('/', '\'))
        if (-not (Test-SameOrUnder $p $targetFull)) { throw ('extra path escapes target: ' + $rel) }
        if (Test-Path -LiteralPath $p -PathType Leaf) {
          Write-Log ('[REMOVE_EXTRA] ' + $rel)
          [System.IO.File]::Delete($p)
        }
      }
    }

    $targetDirsBefore = @(Get-DirectoryList $targetFull)
    $backupDirSet = @{}
    foreach ($d in @(Get-DirectoryList $payloadDir)) { $backupDirSet[$d] = $true }
    $extraDirs = @($targetDirsBefore | Where-Object { -not $backupDirSet.ContainsKey($_) } | Sort-Object { $_.Length } -Descending)
    foreach ($d in $extraDirs) {
      $dp = Join-Path $targetFull ($d.Replace('/', '\'))
      if (-not (Test-SameOrUnder $dp $targetFull)) { throw ('extra directory escapes target: ' + $d) }
      if ([System.IO.Directory]::Exists($dp)) {
        $remaining = @(Get-ChildItem -LiteralPath $dp -Force)
        if ($remaining.Count -eq 0) {
          Write-Log ('[REMOVE_EXTRA_DIR] ' + $d)
          [System.IO.Directory]::Delete($dp, $false)
        }
        else {
          throw ('extra directory is not empty after extra file removal: ' + $d)
        }
      }
    }

    foreach ($d in @(Get-DirectoryList $payloadDir)) {
      if (-not (Test-SafeRelativePath $d)) { throw ('unsafe directory in backup: ' + $d) }
      [void][System.IO.Directory]::CreateDirectory((Join-Path $targetFull ($d.Replace('/', '\'))))
    }
    foreach ($m in $backupActual) {
      if (-not (Test-SafeRelativePath $m.RelativePath)) { throw ('unsafe path in backup: ' + $m.RelativePath) }
      $src = Join-Path $payloadDir ($m.RelativePath.Replace('/', '\'))
      $dst = Join-Path $targetFull ($m.RelativePath.Replace('/', '\'))
      if (-not (Test-SameOrUnder $dst $targetFull)) { throw ('target path escapes target: ' + $m.RelativePath) }
      $parent = [System.IO.Path]::GetDirectoryName($dst)
      if (-not [System.IO.Directory]::Exists($parent)) { [void][System.IO.Directory]::CreateDirectory($parent) }
      [System.IO.File]::Copy($src, $dst, $true)
    }
  }
  catch {
    Write-Log ('[FAIL] restore operation error: ' + $_.Exception.Message)
    Write-Log ('[FAIL] target may be partially restored. Pre-restore safety package: ' + $safetyDir)
    Write-Log ('RECOVERY: run Restore-SaveDirectory.ps1 -BackupDir "' + $safetyDir + '" -TargetDir "' + $targetFull + '" -SafetyRoot "<new safety root>" -ExecuteRestore -AllowRemoveExtraTargetFiles')
    Write-Log 'RESTORE_FAILED'
    Save-LogFile $restoreLog
    exit 1
  }

  $after = @(Get-Manifest $targetFull)
  $finalDiffs = @(Compare-Manifests -Expected $backupActual -Actual $after -ExpectedName 'backupPayload' -ActualName 'targetAfterRestore')
  $dirsAfter = @(Get-DirectoryList $targetFull)
  $dirsBackup = @(Get-DirectoryList $payloadDir)
  $dirDiff = @(Compare-Object -ReferenceObject @($dirsBackup | Sort-Object) -DifferenceObject @($dirsAfter | Sort-Object))
  if ($finalDiffs.Count -gt 0 -or $dirDiff.Count -gt 0) {
    foreach ($d in $finalDiffs) { Write-Log ('  ' + $d) }
    foreach ($d in $dirDiff) { Write-Log ('  DIR_DIFF: ' + $d) }
    Write-Log ('[FAIL] post-restore verification FAILED; pre-restore safety package: ' + $safetyDir)
    Write-Log ('RECOVERY: run Restore-SaveDirectory.ps1 -BackupDir "' + $safetyDir + '" -TargetDir "' + $targetFull + '" -SafetyRoot "<new safety root>" -ExecuteRestore -AllowRemoveExtraTargetFiles')
    Write-Log 'RESTORE_FAILED'
    Save-LogFile $restoreLog
    exit 1
  }

  $verifiedSumLines = @()
  foreach ($m in @($after | Sort-Object RelativePath)) { $verifiedSumLines += ($m.SHA256 + ' *' + $m.RelativePath) }
  $verifiedManifestPath = Join-Path $safetyRootFull ('restore_' + $stamp + '_verified_SHA256SUMS.txt')
  Write-TextNoBom -Path $verifiedManifestPath -Lines ([string[]]$verifiedSumLines)

  Write-Log ('post-restore files=' + $after.Count + ', directories=' + $dirsAfter.Count + ', all sizes and SHA256 match backup')
  Write-Log ('post-restore SHA256 manifest written: ' + $verifiedManifestPath)
  Write-Log ('pre-restore safety package: ' + $safetyDir)
  Write-Log 'RESTORE_VERIFIED_IDENTICAL'
  Save-LogFile $restoreLog
  exit 0
}
catch {
  Fail ('unexpected error: ' + $_.Exception.Message)
}
