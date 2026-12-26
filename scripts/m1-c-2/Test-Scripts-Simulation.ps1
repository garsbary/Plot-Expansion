#requires -Version 5.1
<#
.SYNOPSIS
  Simulation tests for M1-C-2 backup / restore scripts.
.DESCRIPTION
  Runs ONLY inside a newly created independent temporary directory under %TEMP%.
  It never reads, writes, lists, or restores the real game save directory, never
  launches the game, and never touches the game install directory or the repo
  contents (except writing the requested -LogPath). Test-created Junction links
  (and SymbolicLink if the OS privilege allows creating one) are recorded and
  removed non-recursively before the temp root is deleted. T24/T25 verify that a
  subdirectory Junction inside a backup source / restore target is rejected
  before descending, read, copied, modified, or deleted, leaving both the source
  tree and the external junction target unchanged.
#>
[CmdletBinding()]
param(
  [string]$LogPath = ''
)

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
$script:LogLines = New-Object System.Collections.ArrayList
$script:PassCount = 0
$script:TestLinks = New-Object System.Collections.ArrayList

function Write-Log {
  param([string]$Message)
  $line = '[{0}] {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Message
  [void]$script:LogLines.Add($line)
  Write-Host $line
  if ($LogPath -ne '') {
    $enc = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllLines($LogPath, [string[]]$script:LogLines, $enc)
  }
}

function Assert-True {
  param([bool]$Condition, [string]$Name)
  if (-not $Condition) {
    Write-Log ('TEST_FAIL: ' + $Name)
    throw ('assertion failed: ' + $Name)
  }
  $script:PassCount++
  Write-Log ('TEST_PASS: ' + $Name)
}

function Get-NormPath {
  param([string]$Path)
  return [System.IO.Path]::GetFullPath($Path).TrimEnd('\')
}

function Test-SameOrUnder {
  param([string]$Child, [string]$Parent)
  $c = Get-NormPath $Child
  $p = Get-NormPath $Parent
  if ([string]::Equals($c, $p, [System.StringComparison]::OrdinalIgnoreCase)) { return $true }
  return $c.StartsWith($p + '\', [System.StringComparison]::OrdinalIgnoreCase)
}

function Get-TreeMap {
  param([string]$Root)
  $rootFull = Get-NormPath $Root
  $map = @{}
  foreach ($f in @(Get-ChildItem -LiteralPath $rootFull -Recurse -Force -File | Sort-Object FullName)) {
    $rel = $f.FullName.Substring($rootFull.Length + 1).Replace('\', '/')
    $map[$rel] = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant() + ':' + $f.Length
  }
  return $map
}

function Test-MapEqual {
  param($A, $B)
  if ($A.Count -ne $B.Count) { return $false }
  foreach ($k in $A.Keys) {
    if (-not $B.ContainsKey($k)) { return $false }
    if ($A[$k] -ne $B[$k]) { return $false }
  }
  return $true
}

function Copy-TreeLocal {
  param([string]$Source, [string]$Dest)
  $src = Get-NormPath $Source
  $dst = Get-NormPath $Dest
  [void][System.IO.Directory]::CreateDirectory($dst)
  foreach ($d in @(Get-ChildItem -LiteralPath $src -Recurse -Force -Directory | Sort-Object FullName)) {
    $rel = $d.FullName.Substring($src.Length + 1)
    [void][System.IO.Directory]::CreateDirectory((Join-Path $dst $rel))
  }
  foreach ($f in @(Get-ChildItem -LiteralPath $src -Recurse -Force -File | Sort-Object FullName)) {
    $rel = $f.FullName.Substring($src.Length + 1)
    $to = Join-Path $dst $rel
    $parent = [System.IO.Path]::GetDirectoryName($to)
    if (-not [System.IO.Directory]::Exists($parent)) { [void][System.IO.Directory]::CreateDirectory($parent) }
    [System.IO.File]::Copy($f.FullName, $to, $true)
  }
}

function Write-TextFile {
  param([string]$Path, [string]$Text)
  $parent = [System.IO.Path]::GetDirectoryName($Path)
  if (-not [System.IO.Directory]::Exists($parent)) { [void][System.IO.Directory]::CreateDirectory($parent) }
  $enc = New-Object System.Text.UTF8Encoding($false)
  [System.IO.File]::WriteAllText($Path, $Text, $enc)
}

function Test-IsReparse {
  param([string]$Path)
  return ((([System.IO.File]::GetAttributes($Path)) -band [System.IO.FileAttributes]::ReparsePoint) -ne 0)
}

function Invoke-ChildScript {
  param([string]$Script, [string[]]$Arguments)
  $exe = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
  $old = $ErrorActionPreference
  $ErrorActionPreference = 'Continue'
  try {
    $out = & $exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $Script @Arguments 2>&1 | Out-String
    $code = $LASTEXITCODE
  }
  finally {
    $ErrorActionPreference = $old
  }
  return [pscustomobject]@{ Code = [int]$code; Output = [string]$out }
}

$tempRoot = ''
try {
  $scriptsDir = $PSScriptRoot
  $backupScript = Join-Path $scriptsDir 'Backup-SaveDirectory.ps1'
  $restoreScript = Join-Path $scriptsDir 'Restore-SaveDirectory.ps1'
  $repoRoot = Get-NormPath (Join-Path $scriptsDir '..\..')
  Assert-True (Test-Path -LiteralPath $backupScript -PathType Leaf) 'backup script exists'
  Assert-True (Test-Path -LiteralPath $restoreScript -PathType Leaf) 'restore script exists'

  $tempBase = [System.IO.Path]::GetTempPath()
  $tempRoot = Join-Path $tempBase ('PlotExpansion-M1C2-ScriptTest-' + [guid]::NewGuid().ToString('N'))
  $tempRoot = Get-NormPath $tempRoot
  Assert-True (-not (Test-SameOrUnder $tempRoot $repoRoot)) 'temp root is outside repository'
  Assert-True ($tempRoot.StartsWith((Get-NormPath $tempBase) + '\', [System.StringComparison]::OrdinalIgnoreCase)) 'temp root is inside system temp'
  [void][System.IO.Directory]::CreateDirectory($tempRoot)
  Write-Log ('SIMULATION TEMP ROOT: ' + $tempRoot)

  $src = Join-Path $tempRoot 'save_src'
  $backupRoot = Join-Path $tempRoot 'backups'
  $safetyRoot = Join-Path $tempRoot 'safety'
  [void][System.IO.Directory]::CreateDirectory((Join-Path $src 'ModData'))
  [void][System.IO.Directory]::CreateDirectory((Join-Path $src 'ModConfigs'))
  [void][System.IO.Directory]::CreateDirectory((Join-Path $src 'Unity\cache'))
  Write-TextFile (Join-Path $src 'saves_index.es3') '{"slots":[1,2],"last":2}'
  Write-TextFile (Join-Path $src 'save_1.es3') 'SAVE1-ORIGINAL-CONTENT-AAAAAAAAAAAAAAAA'
  Write-TextFile (Join-Path $src 'save_2.es3') 'SAVE2-ORIGINAL-CONTENT-BBBBBBBBBBBBBB'
  Write-TextFile (Join-Path $src 'Player.log') "line1`nline2`n"
  Write-TextFile (Join-Path $src 'ModData\plot_expansion_lun.dat') '{"schema":1,"favor":12}'
  Write-TextFile (Join-Path $src 'ModConfigs\cfg.json') '{"enabled":true}'
  Write-TextFile (Join-Path $src 'Unity\cache\state.txt') 'unity-cache-stub'
  $srcOriginal = Get-TreeMap $src
  Write-Log ('source files=' + $srcOriginal.Count)

  # T1: backup refusal - not expected production source
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $src, '-BackupRoot', (Join-Path $tempRoot 'prod_backups'))
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'not the expected game save directory') 'T1 production mode rejects non-standard source'
  Assert-True (-not (Test-Path -LiteralPath (Join-Path $tempRoot 'prod_backups'))) 'T1 no backup root created on refusal'

  # T2: backup refusal - backup root inside source
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $src, '-BackupRoot', (Join-Path $src '_backup_inside'), '-SimulationTest')
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'before|outside') 'T2 rejects backup root inside source'

  # T3: backup refusal - backup root inside repo (using fake repo path under temp)
  $fakeRepo = Join-Path $tempRoot 'fake_repo'
  [void][System.IO.Directory]::CreateDirectory($fakeRepo)
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $src, '-BackupRoot', (Join-Path $fakeRepo 'backups'), '-SimulationTest', '-RepoRoot', $fakeRepo)
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'outside the Git repository') 'T3 rejects backup root inside repository'

  # T4: backup refusal - source missing expected marker
  $badSrc = Join-Path $tempRoot 'bad_src'
  [void][System.IO.Directory]::CreateDirectory($badSrc)
  Write-TextFile (Join-Path $badSrc 'random.txt') 'x'
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $badSrc, '-BackupRoot', (Join-Path $tempRoot 'bad_backups'), '-SimulationTest')
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'saves_index.es3') 'T4 rejects source without expected save markers'

  # T5: backup refusal - process check (use current host process name with overridden ProcessName)
  $myName = (Get-Process -Id $PID).ProcessName
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $src, '-BackupRoot', $backupRoot, '-SimulationTest', '-ProcessName', $myName)
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'game process is running') 'T5 rejects when configured process is running'

  # T6: backup success
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $src, '-BackupRoot', $backupRoot, '-SimulationTest')
  Write-Log ('--- T6 backup output ---'); Write-Log $r.Output
  Assert-True ($r.Code -eq 0 -and $r.Output -match 'BACKUP_SUCCESS' -and $r.Output -match 'VERIFIED_IDENTICAL') 'T6 backup success output'
  $backupDirs = @(Get-ChildItem -LiteralPath $backupRoot -Directory | Where-Object { $_.Name -like 'backup_*' })
  Assert-True ($backupDirs.Count -eq 1) 'T6 exactly one backup directory created'
  $backupDir = $backupDirs[0].FullName
  $payloadDir = Join-Path $backupDir 'payload'
  Assert-True (Test-Path -LiteralPath (Join-Path $backupDir 'SHA256SUMS.txt') -PathType Leaf) 'T6 SHA256SUMS.txt exists'
  Assert-True (Test-Path -LiteralPath (Join-Path $backupDir 'backup-info.json') -PathType Leaf) 'T6 backup-info.json exists'
  Assert-True (Test-Path -LiteralPath (Join-Path $backupDir 'DIRECTORIES.txt') -PathType Leaf) 'T6 DIRECTORIES.txt exists'
  Assert-True (@(Get-ChildItem -LiteralPath $backupRoot -File -Filter '*.log').Count -ge 1) 'T6 backup log exists'
  $backupMap = Get-TreeMap $payloadDir
  Assert-True (Test-MapEqual $srcOriginal $backupMap) 'T6 payload equals source'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T6 source unchanged after backup'

  # T7: backup refusal - existing target not overwritten
  $existingRoot = Join-Path $tempRoot 'existing_backups'
  $existingTarget = Join-Path $existingRoot 'backup_fixed'
  [void][System.IO.Directory]::CreateDirectory($existingTarget)
  Write-TextFile (Join-Path $existingTarget 'KEEP.txt') 'do-not-overwrite'
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $src, '-BackupRoot', $existingRoot, '-BackupSuffix', 'fixed', '-SimulationTest')
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'refusing to overwrite') 'T7 refuses existing backup target'
  Assert-True ((Get-Content -Raw -LiteralPath (Join-Path $existingTarget 'KEEP.txt')).Trim() -eq 'do-not-overwrite') 'T7 existing target content untouched'

  # T8: restore refusal - non-standard target in production mode
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $src, '-SafetyRoot', $safetyRoot)
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'not the expected game save directory') 'T8 production restore rejects non-standard target'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T8 target unchanged on refusal'

  # T9: restore dry run (no changes, no safety dir)
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $src, '-SafetyRoot', $safetyRoot, '-SimulationTest')
  Write-Log ('--- T9 restore dry-run output ---'); Write-Log $r.Output
  Assert-True ($r.Code -eq 0 -and $r.Output -match 'RESTORE_DRY_RUN_OK') 'T9 dry-run succeeds without changes'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T9 target unchanged after dry-run'
  Assert-True (-not (Test-Path -LiteralPath $safetyRoot)) 'T9 no safety directory created by dry-run'

  # mutate target to simulate test session changes
  Write-TextFile (Join-Path $src 'save_1.es3') 'SAVE1-MUTATED-DURING-TEST-XXXXXXXX'
  Write-TextFile (Join-Path $src 'save_16.es3') 'SAVE16-NEW-TEST-SLOT'
  Write-TextFile (Join-Path $src 'NewDir\extra.txt') 'extra-dir-file'
  [System.IO.File]::Delete((Join-Path $src 'ModData\plot_expansion_lun.dat'))
  $mutatedMap = Get-TreeMap $src
  Assert-True (-not (Test-MapEqual $srcOriginal $mutatedMap)) 'T10 target mutated for restore tests'

  # T11: restore dry-run with extra files (plan only, no changes)
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $src, '-SafetyRoot', $safetyRoot, '-SimulationTest')
  Assert-True ($r.Code -eq 0 -and $r.Output -match 'RESTORE_DRY_RUN_OK' -and $r.Output -match 'extraInTarget=2') 'T11 dry-run reports 2 extra files, no changes'
  Assert-True (Test-MapEqual $mutatedMap (Get-TreeMap $src)) 'T11 target still mutated after dry-run'

  # T12: restore refuses extra files without explicit switch (no safety dir, no target change)
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $src, '-SafetyRoot', $safetyRoot, '-SimulationTest', '-ExecuteRestore')
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'AllowRemoveExtraTargetFiles') 'T12 refuses extra files without explicit switch'
  Assert-True (Test-MapEqual $mutatedMap (Get-TreeMap $src)) 'T12 target unchanged when extra removal refused'
  Assert-True (-not (Test-Path -LiteralPath $safetyRoot)) 'T12 no safety dir created before refusal'

  # T13: restore success with safety package and explicit extra removal
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $src, '-SafetyRoot', $safetyRoot, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles')
  Write-Log ('--- T13 restore output ---'); Write-Log $r.Output
  Assert-True ($r.Code -eq 0 -and $r.Output -match 'RESTORE_VERIFIED_IDENTICAL') 'T13 restore reports identical'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T13 target equals original backup after restore'
  Assert-True (-not (Test-Path -LiteralPath (Join-Path $src 'save_16.es3'))) 'T13 extra file removed'
  Assert-True (-not (Test-Path -LiteralPath (Join-Path $src 'NewDir'))) 'T13 empty extra directory removed'
  $safetyDirs = @(Get-ChildItem -LiteralPath $safetyRoot -Directory | Where-Object { $_.Name -like 'pre_restore_*' })
  Assert-True ($safetyDirs.Count -eq 1) 'T13 pre-restore safety package created'
  $safetyDir = $safetyDirs[0].FullName
  Assert-True (Test-MapEqual $mutatedMap (Get-TreeMap (Join-Path $safetyDir 'payload'))) 'T13 safety package equals pre-restore mutated target'
  Assert-True (@(Get-ChildItem -LiteralPath $safetyRoot -File -Filter 'restore_*.log').Count -ge 1) 'T13 restore log exists'

  # T14: tampered backup is rejected before touching target
  $tamperedDir = Join-Path $tempRoot 'tampered_backup'
  Copy-TreeLocal -Source $backupDir -Dest $tamperedDir
  Write-TextFile (Join-Path $tamperedDir 'payload\save_2.es3') 'TAMPERED-CONTENT'
  $safety2 = Join-Path $tempRoot 'safety_tampered'
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $tamperedDir, '-TargetDir', $src, '-SafetyRoot', $safety2, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles')
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'backup package verification FAILED') 'T14 tampered backup rejected'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T14 target unchanged after rejected backup'
  Assert-True (-not (Test-Path -LiteralPath $safety2)) 'T14 no safety dir created for rejected backup'

  # T15: restore process check (configured process running) rejected before changes
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $src, '-SafetyRoot', $safety2, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles', '-ProcessName', $myName)
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'game process is running') 'T15 restore rejects when configured process is running'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T15 target unchanged on process refusal'

  # T16: safety package can itself be used as a restore source (recovery path)
  $safety3 = Join-Path $tempRoot 'safety_recovery'
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $safetyDir, '-TargetDir', $src, '-SafetyRoot', $safety3, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles')
  Write-Log ('--- T16 recovery restore output ---'); Write-Log $r.Output
  Assert-True ($r.Code -eq 0 -and $r.Output -match 'RESTORE_VERIFIED_IDENTICAL') 'T16 recovery from safety package succeeds'
  Assert-True (Test-MapEqual $mutatedMap (Get-TreeMap $src)) 'T16 recovery target equals safety package content'

  # T17: original backup restore again (repeatability)
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $src, '-SafetyRoot', $safety3, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles')
  Assert-True ($r.Code -eq 0 -and $r.Output -match 'RESTORE_VERIFIED_IDENTICAL') 'T17 original backup restore repeat succeeds'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T17 target restored to original again'

  # T18: restore refuses a backup directory located inside repository
  $repoBackup = Join-Path $repoRoot 'docs'
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $repoBackup, '-TargetDir', $src, '-SafetyRoot', $safetyRoot, '-SimulationTest')
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'backup directory must not be inside the repository') 'T18 restore rejects existing repo-internal directory as backup'

  # T19: manifest with path traversal is rejected before touching target
  $evilBackup = Join-Path $tempRoot 'evil_backup'
  Copy-TreeLocal -Source $backupDir -Dest $evilBackup
  Write-TextFile (Join-Path $evilBackup 'SHA256SUMS.txt') ("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef *../escape.txt`n")
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $evilBackup, '-TargetDir', $src, '-SafetyRoot', $safetyRoot, '-SimulationTest', '-ExecuteRestore')
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'unsafe relative path in manifest') 'T19 manifest path traversal rejected'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T19 target unchanged after traversal rejection'

  # T20: backup refuses a Junction as the SourceDir root itself (must not follow, read, modify, or delete it)
  $jReal = Join-Path $tempRoot 'junction_backup_real'
  $jLink = Join-Path $tempRoot 'junction_backup_link'
  Copy-TreeLocal -Source $src -Dest $jReal
  [void](New-Item -ItemType Junction -Path $jLink -Target $jReal -ErrorAction Stop)
  [void]$script:TestLinks.Add($jLink)
  Write-Log ('for T20 junction link created: ' + $jLink + ' -> ' + $jReal)
  $jBefore = Get-TreeMap $jReal
  $jBackupRoot = Join-Path $tempRoot 'junction_backup_dest'
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $jLink, '-BackupRoot', $jBackupRoot, '-SimulationTest')
  Write-Log ('--- T20 backup refusal output ---'); Write-Log $r.Output
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'source root directory is a reparse point') 'T20 backup rejects Junction source root'
  Assert-True (Test-MapEqual $jBefore (Get-TreeMap $jReal)) 'T20 junction target content unchanged after backup refusal'
  Assert-True ((Test-Path -LiteralPath $jLink) -and (Test-IsReparse $jLink)) 'T20 junction link itself preserved after backup refusal'
  Assert-True (-not (Test-Path -LiteralPath $jBackupRoot)) 'T20 no backup directory created after source reparse refusal'

  # T21: restore refuses a Junction as the TargetDir root itself (must not follow, modify, or delete it)
  $jtReal = Join-Path $tempRoot 'junction_restore_real'
  $jtLink = Join-Path $tempRoot 'junction_restore_link'
  Copy-TreeLocal -Source $src -Dest $jtReal
  [void](New-Item -ItemType Junction -Path $jtLink -Target $jtReal -ErrorAction Stop)
  [void]$script:TestLinks.Add($jtLink)
  Write-Log ('for T21 junction link created: ' + $jtLink + ' -> ' + $jtReal)
  $jtBefore = Get-TreeMap $jtReal
  $jtSafety = Join-Path $tempRoot 'junction_restore_safety'
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $jtLink, '-SafetyRoot', $jtSafety, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles')
  Write-Log ('--- T21 restore refusal output ---'); Write-Log $r.Output
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'restore target root directory is a reparse point') 'T21 restore rejects Junction target root'
  Assert-True (Test-MapEqual $jtBefore (Get-TreeMap $jtReal)) 'T21 junction target content unchanged after restore refusal'
  Assert-True ((Test-Path -LiteralPath $jtLink) -and (Test-IsReparse $jtLink)) 'T21 junction link itself preserved after restore refusal'
  Assert-True (-not (Test-Path -LiteralPath $jtSafety)) 'T21 no safety directory created after target reparse refusal'

  # T22 (conditional): SymbolicLink root coverage only if this environment can create one inside the temp root.
  $slLink = Join-Path $tempRoot 'symlink_root_link'
  $slReal = Join-Path $tempRoot 'symlink_root_real'
  Copy-TreeLocal -Source $src -Dest $slReal
  $slCreated = $false
  try {
    [void](New-Item -ItemType SymbolicLink -Path $slLink -Target $slReal -ErrorAction Stop)
    [void]$script:TestLinks.Add($slLink)
    $slCreated = $true
    Write-Log ('for T22 SymbolicLink created: ' + $slLink + ' -> ' + $slReal)
  }
  catch {
    Write-Log ('TEST_SKIP: SymbolicLink root rejection not exercised on this machine (could not create SymbolicLink; likely missing SeCreateSymbolicLinkPrivilege/Developer Mode): ' + $_.Exception.Message)
  }
  if ($slCreated) {
    $slBefore = Get-TreeMap $slReal
    $slDest = Join-Path $tempRoot 'symlink_backup_dest'
    $r = Invoke-ChildScript $backupScript @('-SourceDir', $slLink, '-BackupRoot', $slDest, '-SimulationTest')
    Assert-True ($r.Code -ne 0 -and $r.Output -match 'source root directory is a reparse point') 'T22 backup rejects SymbolicLink source root'
    Assert-True (Test-MapEqual $slBefore (Get-TreeMap $slReal)) 'T22 symlink target content unchanged after backup refusal'
    Assert-True ((Test-Path -LiteralPath $slLink) -and (Test-IsReparse $slLink)) 'T22 symlink link itself preserved after backup refusal'
    Assert-True (-not (Test-Path -LiteralPath $slDest)) 'T22 no backup directory created after symlink source refusal'

    $slSafety = Join-Path $tempRoot 'symlink_restore_safety'
    $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $slLink, '-SafetyRoot', $slSafety, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles')
    Assert-True ($r.Code -ne 0 -and $r.Output -match 'restore target root directory is a reparse point') 'T22 restore rejects SymbolicLink target root'
    Assert-True (Test-MapEqual $slBefore (Get-TreeMap $slReal)) 'T22 symlink target content unchanged after restore refusal'
    Assert-True ((Test-Path -LiteralPath $slLink) -and (Test-IsReparse $slLink)) 'T22 symlink link itself preserved after restore refusal'
    Assert-True (-not (Test-Path -LiteralPath $slSafety)) 'T22 no safety directory created after symlink target refusal'
  }

  # T23: SafetyRoot is mandatory (no machine-specific default directory)
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $src, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles')
  Write-Log ('--- T23 omitted SafetyRoot output ---'); Write-Log $r.Output
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'SafetyRoot') 'T23 restore rejects omitted mandatory SafetyRoot'
  Assert-True (Test-MapEqual $srcOriginal (Get-TreeMap $src)) 'T23 target unchanged when SafetyRoot omitted'

  # T24: subdirectory Junction inside backup source tree is rejected BEFORE descending/reading/copying; external target untouched
  $subExt = Join-Path $tempRoot 'subdir_junction_external'
  $subSrc = Join-Path $tempRoot 'subdir_junction_source'
  $subBackup = Join-Path $tempRoot 'subdir_junction_backup_dest'
  [void][System.IO.Directory]::CreateDirectory($subExt)
  [void][System.IO.Directory]::CreateDirectory($subSrc)
  Write-TextFile (Join-Path $subExt 'external_secret.txt') 'EXTERNAL-SECRET-MUST-NOT-BE-READ-OR-COPIED'
  Write-TextFile (Join-Path $subSrc 'saves_index.es3') '{"slots":[1]}'
  Write-TextFile (Join-Path $subSrc 'save_1.es3') 'SAVE1-SUBDIR-JUNCTION-TEST'
  Write-TextFile (Join-Path $subSrc 'nested\keep.txt') 'keep'
  $subLink = Join-Path $subSrc 'linked_external'
  [void](New-Item -ItemType Junction -Path $subLink -Target $subExt -ErrorAction Stop)
  [void]$script:TestLinks.Add($subLink)
  Write-Log ('for T24 subdirectory junction created: ' + $subLink + ' -> ' + $subExt)
  $subExtBefore = Get-TreeMap $subExt
  $subSrcBefore = Get-TreeMap $subSrc
  Write-Log ('T24 baseline external files=' + $subExtBefore.Count + ', source files=' + $subSrcBefore.Count)
  $r = Invoke-ChildScript $backupScript @('-SourceDir', $subSrc, '-BackupRoot', $subBackup, '-SimulationTest')
  Write-Log ('--- T24 subdirectory junction backup refusal output ---'); Write-Log $r.Output
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'reparse point .* encountered in directory tree; refusing to follow' -and $r.Output -match 'linked_external') 'T24 backup rejects subdirectory Junction inside source tree'
  Assert-True ($r.Output -notmatch 'external_secret\.txt') 'T24 refusal output does not enumerate external junction target file'
  Assert-True (-not (Test-Path -LiteralPath $subBackup)) 'T24 no backup directory created after subdirectory Junction refusal'
  Assert-True ((Test-MapEqual $subExtBefore (Get-TreeMap $subExt)) -and ($subExtBefore.Count -eq 1)) 'T24 external junction target content unchanged after refusal'
  Assert-True ((Test-MapEqual $subSrcBefore (Get-TreeMap $subSrc)) -and ($subSrcBefore.Count -eq 3)) 'T24 source directory content unchanged after refusal'
  Assert-True ((Test-Path -LiteralPath $subLink) -and (Test-IsReparse $subLink)) 'T24 subdirectory junction link itself preserved'
  Assert-True (@(Get-ChildItem -LiteralPath $subLink -Force).Count -eq 1) 'T24 junction still resolves to untouched external directory'
  Assert-True (-not (Test-Path -LiteralPath (Join-Path $subBackup 'external_secret.txt'))) 'T24 external file not copied into backup destination'

  # T25: subdirectory Junction inside restore target tree is rejected BEFORE any target change; external target untouched
  $subTarget = Join-Path $tempRoot 'subdir_junction_target'
  $subTargetSafety = Join-Path $tempRoot 'subdir_junction_safety'
  Copy-TreeLocal -Source $src -Dest $subTarget
  $subTargetLink = Join-Path $subTarget 'linked_external'
  [void](New-Item -ItemType Junction -Path $subTargetLink -Target $subExt -ErrorAction Stop)
  [void]$script:TestLinks.Add($subTargetLink)
  Write-Log ('for T25 subdirectory junction created: ' + $subTargetLink + ' -> ' + $subExt)
  $subTargetBefore = Get-TreeMap $subTarget
  $r = Invoke-ChildScript $restoreScript @('-BackupDir', $backupDir, '-TargetDir', $subTarget, '-SafetyRoot', $subTargetSafety, '-SimulationTest', '-ExecuteRestore', '-AllowRemoveExtraTargetFiles')
  Write-Log ('--- T25 subdirectory junction restore refusal output ---'); Write-Log $r.Output
  Assert-True ($r.Code -ne 0 -and $r.Output -match 'reparse point .* encountered in directory tree; refusing to follow' -and $r.Output -match 'linked_external') 'T25 restore rejects subdirectory Junction inside target tree'
  Assert-True ((Test-MapEqual $subTargetBefore (Get-TreeMap $subTarget)) -and ($subTargetBefore.Count -eq $srcOriginal.Count)) 'T25 restore target content unchanged after subdirectory Junction refusal'
  Assert-True (Test-MapEqual $subExtBefore (Get-TreeMap $subExt)) 'T25 external junction target content unchanged after restore refusal'
  Assert-True ((Test-Path -LiteralPath $subTargetLink) -and (Test-IsReparse $subTargetLink)) 'T25 subdirectory junction link itself preserved after restore refusal'
  Assert-True (-not (Test-Path -LiteralPath $subTargetSafety)) 'T25 no safety directory created after restore subdirectory Junction refusal'

  Write-Log ('SIMULATION_TEST_PASS count=' + $script:PassCount)
}
catch {
  Write-Log ('SIMULATION_TEST_FAILED: ' + $_.Exception.Message)
  exit 1
}
finally {
  if ($tempRoot -ne '') {
    try {
      $tempBaseNorm = Get-NormPath ([System.IO.Path]::GetTempPath())
      $leaf = [System.IO.Path]::GetFileName($tempRoot)
      if ($tempRoot.StartsWith($tempBaseNorm + '\', [System.StringComparison]::OrdinalIgnoreCase) -and $leaf.StartsWith('PlotExpansion-M1C2-ScriptTest-')) {
        # Remove only test-created reparse links non-recursively first, so no cleanup walk ever traverses a link target.
        foreach ($link in $script:TestLinks) {
          try {
            if (Test-Path -LiteralPath $link) {
              if (Test-IsReparse $link) {
                [System.IO.Directory]::Delete($link, $false)
                Write-Log ('[cleanup] removed test reparse link (non-recursive): ' + $link)
              }
            }
          }
          catch {
            Write-Log ('[cleanup] failed to remove test link ' + $link + ': ' + $_.Exception.Message)
          }
        }
        if (Test-Path -LiteralPath $tempRoot) { Remove-Item -LiteralPath $tempRoot -Recurse -Force }
        Write-Log ('[cleanup] removed temp test root: ' + $tempRoot)
      }
      else {
        Write-Log ('[cleanup] skipped: temp root path safety check failed: ' + $tempRoot)
      }
    }
    catch {
      Write-Log ('[cleanup] failed: ' + $_.Exception.Message)
    }
  }
}
exit 0
