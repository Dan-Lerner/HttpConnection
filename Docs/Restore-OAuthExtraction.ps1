[CmdletBinding(SupportsShouldProcess = $true)]
param()

$ErrorActionPreference = 'Stop'
$backupRoot = Join-Path $PSScriptRoot 'Backups\2026-11-25-oauth-extraction'
$manifest = Get-Content -LiteralPath (Join-Path $backupRoot 'changes.json') -Raw |
    ConvertFrom-Json

function Get-ContainedPath([string]$Root, [string]$RelativePath) {
    if ([IO.Path]::IsPathRooted($RelativePath)) { throw 'Expected a relative path.' }
    $rootPath = [IO.Path]::GetFullPath($Root).TrimEnd('\') + '\'
    $fullPath = [IO.Path]::GetFullPath((Join-Path $rootPath $RelativePath))
    if (-not $fullPath.StartsWith($rootPath, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path escapes the expected directory: $RelativePath"
    }
    $ancestor = $fullPath
    while ($ancestor -and $ancestor.Length -ge $rootPath.TrimEnd('\').Length) {
        if (Test-Path -LiteralPath $ancestor) {
            $item = Get-Item -LiteralPath $ancestor -Force
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "Refusing a reparse point: $ancestor"
            }
        }
        $ancestor = Split-Path -Parent $ancestor
    }
    return $fullPath
}

$allowedRoots = @{
    library = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
    client = 'D:\Documents\Dan\Program\Dotnet\Templates\WpfClient'
    workspace = 'D:\Documents\Dan\Program\Dotnet'
}
$plan = @()

# Validate the complete plan before restoring or deleting any file.
foreach ($entry in $manifest.Files) {
    $rootPath = $allowedRoots[$entry.Root]
    if (-not $rootPath) { throw "Unknown root: $($entry.Root)" }
    if ($entry.Root -eq 'workspace' -and
        $entry.RelativePath -notin @('NuGet.Config', 'build\Pack-HttpConnection.ps1')) {
        throw 'Unexpected workspace-wide path.'
    }
    $target = Get-ContainedPath $rootPath $entry.RelativePath
    $exists = Test-Path -LiteralPath $target
    if ($entry.AfterHash) {
        if (-not $exists -or
            (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $entry.AfterHash) {
            throw "File changed after extraction; nothing restored: $target"
        }
    }
    elseif ($exists) {
        throw "Deleted file was recreated; nothing restored: $target"
    }

    $source = $null
    if ($entry.BeforeHash) {
        $source = Get-ContainedPath $backupRoot (Join-Path $entry.Root $entry.RelativePath)
        if (-not (Test-Path -LiteralPath $source) -or
            (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ne $entry.BeforeHash) {
            throw "Backup missing or changed; nothing restored: $source"
        }
    }
    $plan += [pscustomobject]@{ Target = $target; Source = $source; Hash = $entry.BeforeHash }
}

foreach ($entry in $plan) {
    if ($entry.Source) {
        if ($PSCmdlet.ShouldProcess($entry.Target, 'Restore original file')) {
            New-Item -ItemType Directory -Path (Split-Path -Parent $entry.Target) -Force |
                Out-Null
            Copy-Item -LiteralPath $entry.Source -Destination $entry.Target -Force
            if ((Get-FileHash -LiteralPath $entry.Target -Algorithm SHA256).Hash -ne $entry.Hash) {
                throw "Restore verification failed: $($entry.Target)"
            }
        }
    }
    elseif ($PSCmdlet.ShouldProcess($entry.Target, 'Remove file added by extraction')) {
        Remove-Item -LiteralPath $entry.Target
    }
}

if ($WhatIfPreference) {
    Write-Output "Rollback preview validated $($plan.Count) files; no files changed."
}
else {
    Write-Output "Restored $($plan.Count) affected paths. Backup preserved at $backupRoot"
}
