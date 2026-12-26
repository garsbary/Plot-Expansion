#requires -Version 5.1
<#
.SYNOPSIS
  Read-only behavior probe for Windows PowerShell 5.1 directory enumeration of
  a subdirectory Junction. Runs ONLY in a newly created independent temp directory
  under %TEMP%, creates a Junction pointing to a sibling external directory, prints
  what Get-ChildItem returns, then removes the Junction non-recursively and cleans
  up the temp root. It never touches the game, its save directory, or the repo.
#>
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

$root = Join-Path ([System.IO.Path]::GetTempPath()) ('PlotExpansion-PS51Probe-' + [guid]::NewGuid().ToString('N'))
$root = [System.IO.Path]::GetFullPath($root).TrimEnd('\')
[void][System.IO.Directory]::CreateDirectory($root)
$link = Join-Path $root 'src\sub_junction'
try {
  $src = Join-Path $root 'src'
  $ext = Join-Path $root 'external'
  [void][System.IO.Directory]::CreateDirectory($src)
  [void][System.IO.Directory]::CreateDirectory($ext)
  [System.IO.File]::WriteAllText((Join-Path $src 'src_file.txt'), 'source')
  [System.IO.File]::WriteAllText((Join-Path $ext 'external_secret.txt'), 'EXTERNAL-SECRET')
  [void](New-Item -ItemType Junction -Path $link -Target $ext -ErrorAction Stop)

  Write-Output ('PSVersion=' + $PSVersionTable.PSVersion.ToString())
  Write-Output ('PSEdition=' + $PSVersionTable.PSEdition)
  Write-Output ('OS=' + [System.Environment]::OSVersion.VersionString)
  Write-Output ('link attributes=' + [System.IO.File]::GetAttributes($link))
  Write-Output ('external direct children count=' + @(Get-ChildItem -LiteralPath $ext -Force).Count)

  Write-Output '--- Get-ChildItem -LiteralPath <src> -Recurse -Force -Directory ---'
  $dirs = @(Get-ChildItem -LiteralPath $src -Recurse -Force -Directory)
  Write-Output ('count=' + $dirs.Count)
  foreach ($d in $dirs) {
    Write-Output ('DIR rel=' + $d.FullName.Substring($root.Length + 1) + ' attrs=' + $d.Attributes)
  }
  Write-Output ('directory enumeration entered external target? ' + [bool](@($dirs | Where-Object { $_.FullName -like ($ext + '*') }).Count -gt 0))

  Write-Output '--- Get-ChildItem -LiteralPath <src> -Recurse -Force -File ---'
  $files = @(Get-ChildItem -LiteralPath $src -Recurse -Force -File)
  Write-Output ('count=' + $files.Count)
  foreach ($f in $files) {
    Write-Output ('FILE rel=' + $f.FullName.Substring($root.Length + 1) + ' attrs=' + $f.Attributes + ' len=' + $f.Length)
  }
  Write-Output ('file enumeration entered external target? ' + [bool](@($files | Where-Object { $_.FullName -like ($ext + '*') }).Count -gt 0))

  Write-Output '--- Get-ChildItem -LiteralPath <src> -Recurse -Force (all) ---'
  $all = @(Get-ChildItem -LiteralPath $src -Recurse -Force)
  Write-Output ('count=' + $all.Count)
  foreach ($a in $all) {
    Write-Output ('ALL rel=' + $a.FullName.Substring($root.Length + 1) + ' attrs=' + $a.Attributes)
  }

  Write-Output '--- Explicit direct enumeration of the Junction path (shows target is reachable if entered) ---'
  $jChildren = @(Get-ChildItem -LiteralPath $link -Force)
  Write-Output ('direct children of junction path count=' + $jChildren.Count)
  foreach ($c in $jChildren) {
    Write-Output ('JUNCTION_CHILD rel=' + $c.FullName.Substring($root.Length + 1))
  }
}
finally {
  if (Test-Path -LiteralPath $link) {
    $attrs = [System.IO.File]::GetAttributes($link)
    if (($attrs -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
      [System.IO.Directory]::Delete($link, $false)
    }
  }
  if (Test-Path -LiteralPath $root) {
    Remove-Item -LiteralPath $root -Recurse -Force
  }
  Write-Output ('cleanup done; temp root exists=' + (Test-Path -LiteralPath $root))
}
