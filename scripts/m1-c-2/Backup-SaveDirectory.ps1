#requires -Version 5.1
<#
.SYNOPSIS
  M1-C-2 safe full backup of the game save directory.
.DESCRIPTION
  Preparation-stage script. It NEVER deletes or modifies the source save directory.
  It validates source/target paths, refuses to overwrite an existing backup,
  copies the whole selected directory tree, and verifies SHA256 manifests of
  both source and backup. It does not use robocopy /MIR or any sync/delete tool.
  A source root, existing backup root, or any child encountered during tree
  traversal that is itself a reparse point (Junction/SymbolicLink/other) is
  rejected without following, modifying, or deleting the link. Traversal is an
  explicit non-recursive stack walk (it does not use Get-ChildItem -Recurse),
  and each child is checked for ReparsePoint BEFORE descending into it.

  Default (production) mode only accepts the exact expected save directory:
    %USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen

  -SimulationTest is only for independent temporary test directories. It refuses
  to use the real save directory, the game install directory, or the repo.
#>
[CmdletBinding()]
param(
  [string]$SourceDir = (Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen'),
  [Parameter(Mandatory = $true)]  [string]$BackupRoot,
  [string]$BackupSuffix = '',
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
  return @($items)
}

function Get-DirectoryList {
  param([string]$Root)
  $tree = Get-SafeTree -Root $Root
  $rootFull = $tree.Root
  $dirs = @()
  foreach ($d in $tree.Directories) {
    $dirs += $d.Substring($rootFull.Length + 1).Replace('\', '/')
  }
  return @($dirs)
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
      if ($expMap[$k].Length -ne $actMap[$k].Length) {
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
  return @($diffs)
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

try {
  if (-not $RepoRoot) {
    $RepoRoot = Join-Path $PSScriptRoot '..\..'
  }
  $repoFull = Get-NormPath $RepoRoot
  if (-not (Test-Path -LiteralPath $repoFull -PathType Container)) { Fail ('repo root not found: ' + $repoFull) }

  $expectedSave = Get-NormPath (Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen')
  $sourceFull = Get-NormPath $SourceDir
  $backupRootFull = Get-NormPath $BackupRoot

  Write-Log 'BACKUP START'
  Write-Log ('mode=' + $(if ($SimulationTest) { 'SIMULATION_TEST' } else { 'PRODUCTION' }))
  Write-Log ('source=' + $sourceFull)
  Write-Log ('backupRoot=' + $backupRootFull)
  Write-Log ('expectedSave=' + $expectedSave)
  Write-Log ('repoRoot=' + $repoFull)

  if (-not (Test-Path -LiteralPath $sourceFull -PathType Container)) { Fail ('source directory does not exist: ' + $sourceFull) }

  # If the source root itself is a reparse point, reject before enumerating/reading anything; never follow or alter the link.
  try { $sourceIsReparse = Test-IsReparsePoint $sourceFull }
  catch { Fail ('cannot read source root directory attributes: ' + $_.Exception.Message + '; refusing to continue') }
  if ($sourceIsReparse) {
    Fail ('source root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to follow, read, modify, or delete it: ' + $sourceFull)
  }

  if ($SimulationTest) {
    if (Test-SameOrUnder $sourceFull $expectedSave) { Fail 'SIMULATION_TEST must not use the real save directory' }
  }
  else {
    if (-not [string]::Equals($sourceFull, $expectedSave, [System.StringComparison]::OrdinalIgnoreCase)) {
      Fail ('source is not the expected game save directory: ' + $sourceFull)
    }
  }

  if (Test-SameOrUnder $sourceFull $repoFull) { Fail 'source must not be inside the repository' }
  if (-not (Test-Path -LiteralPath (Join-Path $sourceFull 'saves_index.es3') -PathType Leaf)) {
    Fail 'source directory does not look like the expected game save directory (missing saves_index.es3)'
  }
  $saveFiles = @(Get-ChildItem -LiteralPath $sourceFull -Filter 'save_*.es3' -File -Force)
  if ($saveFiles.Count -lt 1) { Fail 'source directory does not contain any save_*.es3 file' }

  if (Test-SameOrUnder $backupRootFull $sourceFull) { Fail 'backup root must be outside the source save directory' }
  if (Test-SameOrUnder $backupRootFull $repoFull) { Fail 'backup root must be outside the Git repository' }
  if (Test-SameOrUnder $backupRootFull $expectedSave) { Fail 'backup root must be outside the real save directory' }
  if (Test-SameOrUnder $sourceFull $backupRootFull) { Fail 'backup root must not be an ancestor of the source directory' }
  if (Test-Path -LiteralPath $backupRootFull) {
    try { $backupRootIsReparse = Test-IsReparsePoint $backupRootFull }
    catch { Fail ('cannot read backup root attributes: ' + $_.Exception.Message + '; refusing to continue') }
    if ($backupRootIsReparse) {
      Fail ('backup root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to write through or modify it: ' + $backupRootFull)
    }
  }

  $running = @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue)
  if ($running.Count -gt 0) {
    $pids = ($running | ForEach-Object { $_.Id }) -join ','
    Fail ('game process is running (' + $ProcessName + ', pid=' + $pids + '); close the game first')
  }
  Write-Log ('game process check: no running process named ' + $ProcessName)

  $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
  if ($BackupSuffix -ne '') {
    if ($BackupSuffix -notmatch '^[A-Za-z0-9._-]+$') { Fail 'BackupSuffix contains invalid characters' }
    $targetName = 'backup_' + $BackupSuffix
  }
  else {
    $targetName = 'backup_' + $stamp
  }
  $targetDir = Join-Path $backupRootFull $targetName
  if (Test-Path -LiteralPath $targetDir) { Fail ('backup target already exists; refusing to overwrite: ' + $targetDir) }
  if (Test-SameOrUnder $targetDir $sourceFull) { Fail 'backup target must be outside the source directory' }
  if (Test-SameOrUnder $targetDir $repoFull) { Fail 'backup target must be outside the Git repository' }
  Write-Log ('backupTarget=' + $targetDir)
  Write-Log 'target path validation: PASS (outside source, outside repo, not existing)'

  Write-Log 'reading source manifest BEFORE creating any backup target or copying...'
  $sourceBefore = @(Get-Manifest $sourceFull)
  $dirsBefore = @(Get-DirectoryList $sourceFull)
  Write-Log ('source files=' + $sourceBefore.Count + ', directories=' + $dirsBefore.Count)

  [void][System.IO.Directory]::CreateDirectory($backupRootFull)
  [void][System.IO.Directory]::CreateDirectory($targetDir)
  $payloadDir = Join-Path $targetDir 'payload'
  $logPath = Join-Path $backupRootFull ($targetName + '.log')
  $script:LogFilePath = $logPath

  Write-Log ('copying source tree to payload (no delete, no robocopy): ' + $payloadDir)
  Copy-TreeNoDelete -Source $sourceFull -Destination $payloadDir
  Write-Log 'copy finished; verifying...'

  $sourceAfter = @(Get-Manifest $sourceFull)
  $dirsAfter = @(Get-DirectoryList $sourceFull)
  $backupManifest = @(Get-Manifest $payloadDir)
  $dirsBackup = @(Get-DirectoryList $payloadDir)

  $diffsSource = @(Compare-Manifests -Expected $sourceBefore -Actual $sourceAfter -ExpectedName 'sourceBefore' -ActualName 'sourceAfter')
  $diffsCopy = @(Compare-Manifests -Expected $sourceBefore -Actual $backupManifest -ExpectedName 'sourceBefore' -ActualName 'backupPayload')

  if ($diffsSource.Count -gt 0) {
    Write-Log 'source changed during backup:'
    foreach ($d in $diffsSource) { Write-Log ('  ' + $d) }
    Write-Log 'ERROR: backup source changed during copy; backup is INVALID'
    Write-Log 'BACKUP_FAILED'
    Save-LogFile $logPath
    exit 1
  }
  if ($diffsCopy.Count -gt 0) {
    Write-Log 'backup payload does not match source:'
    foreach ($d in $diffsCopy) { Write-Log ('  ' + $d) }
    Write-Log 'ERROR: backup verification failed; backup is INVALID'
    Write-Log 'BACKUP_FAILED'
    Save-LogFile $logPath
    exit 1
  }

  $sourceDirsSorted = @($dirsBefore | Sort-Object)
  $backupDirsSorted = @($dirsBackup | Sort-Object)
  if (($sourceDirsSorted -join '|') -ne ($backupDirsSorted -join '|')) {
    Write-Log 'directory structure mismatch between source and backup payload'
    Write-Log 'BACKUP_FAILED'
    Save-LogFile $logPath
    exit 1
  }

  $sumLines = @()
  foreach ($m in $backupManifest) { $sumLines += ($m.SHA256 + ' *' + $m.RelativePath) }
  Write-TextNoBom -Path (Join-Path $targetDir 'SHA256SUMS.txt') -Lines ([string[]]$sumLines)
  Write-TextNoBom -Path (Join-Path $targetDir 'DIRECTORIES.txt') -Lines ([string[]]@($dirsBackup | Sort-Object))

  $meta = [ordered]@{
    schema = 1
    kind = 'm1-c-2-save-backup'
    createdAtUtc = (Get-Date).ToUniversalTime().ToString('o')
    simulationTest = [bool]$SimulationTest
    sourceDir = $sourceFull
    backupDir = $targetDir
    payloadDir = $payloadDir
    fileCount = $backupManifest.Count
    directoryCount = $dirsBackup.Count
    sha256Manifest = 'SHA256SUMS.txt'
    directoriesList = 'DIRECTORIES.txt'
    verification = 'VERIFIED_IDENTICAL'
  }
  $metaJson = $meta | ConvertTo-Json -Depth 5
  Write-TextNoBom -Path (Join-Path $targetDir 'backup-info.json') -Lines @($metaJson)

  Write-Log ('file count: ' + $backupManifest.Count)
  Write-Log ('directory count: ' + $dirsBackup.Count)
  Write-Log ('directory structure: ' + (($dirsBackup | Sort-Object) -join ', '))
  Write-Log ('manifest: ' + (Join-Path $targetDir 'SHA256SUMS.txt'))
  Write-Log ('verification: VERIFIED_IDENTICAL (sourceAfter == backupPayload; sourceBefore == sourceAfter)')
  Write-Log ('backupDir: ' + $targetDir)
  Write-Log 'BACKUP_SUCCESS'
  Save-LogFile $logPath
  exit 0
}
catch {
  Fail ('unexpected error: ' + $_.Exception.Message)
}
