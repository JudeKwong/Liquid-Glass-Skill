#requires -Version 5.1
<#
.SYNOPSIS
    把 .dsh/skills/<Name> 镜像到 Claude Code 与 Codex 的技能目录。

.DESCRIPTION
    DSH 读 .dsh/skills/，Claude Code 读 .claude/skills/，Codex 读 .agents/skills/。
    两份镜像提交进仓库，克隆后即可被各自工具发现；本脚本负责让它们与源目录保持一致。

.PARAMETER Name
    技能目录名，默认 liquid-glass。

.PARAMETER Check
    只比对不写入。任何缺失或内容差异都返回退出码 1，可用于提交前自检或 CI。

.EXAMPLE
    pwsh scripts/sync-skills.ps1
    pwsh scripts/sync-skills.ps1 -Check
#>
[CmdletBinding()]
param(
    [string] $Name = 'liquid-glass',
    [switch] $Check
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root ".dsh/skills/$Name"
$targets = @(
    (Join-Path $root ".claude/skills/$Name"),
    (Join-Path $root ".agents/skills/$Name")
)

if (-not (Test-Path -LiteralPath $source -PathType Container)) {
    Write-Error "源目录不存在：$source"
    exit 2
}

function Get-TreeHash {
    param([string] $Dir)

    if (-not (Test-Path -LiteralPath $Dir -PathType Container)) { return $null }

    $map = @{}
    Get-ChildItem -LiteralPath $Dir -Recurse -File -Force | ForEach-Object {
        $rel = $_.FullName.Substring($Dir.Length + 1).Replace('\', '/')
        $map[$rel] = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
    }
    return $map
}

function Format-Diff {
    param($Expected, $Actual, [string] $Label)

    $expected = if ($null -eq $Expected) { @{} } else { $Expected }
    $actual = if ($null -eq $Actual) { @{} } else { $Actual }

    $lines = @()
    foreach ($key in ($expected.Keys | Sort-Object)) {
        if (-not $actual.ContainsKey($key)) { $lines += "  缺文件  $Label/$key" }
        elseif ($actual[$key] -ne $expected[$key]) { $lines += "  内容不同 $Label/$key" }
    }
    foreach ($key in ($actual.Keys | Sort-Object)) {
        if (-not $expected.ContainsKey($key)) { $lines += "  多余文件 $Label/$key" }
    }
    return $lines
}

$sourceHash = Get-TreeHash -Dir $source
$failed = $false

foreach ($target in $targets) {
    $label = $target.Substring($root.Length + 1).Replace('\', '/')

    if ($Check) {
        $targetHash = Get-TreeHash -Dir $target
        if ($null -eq $targetHash) {
            Write-Host "✗ $label 不存在"
            $failed = $true
            continue
        }
        $diff = Format-Diff -Expected $sourceHash -Actual $targetHash -Label $label
        if ($diff.Count -gt 0) {
            Write-Host "✗ $label 与源目录不一致："
            $diff | ForEach-Object { Write-Host $_ }
            $failed = $true
        } else {
            Write-Host "✓ $label 一致（$($sourceHash.Count) 个文件）"
        }
        continue
    }

    # 安全护栏：只允许落在本仓库的 .claude/skills 或 .agents/skills 下。
    $normalized = $target.Replace('\', '/')
    if ($normalized -notmatch '/(\.claude|\.agents)/skills/' -or -not $normalized.EndsWith("/$Name")) {
        Write-Error "拒绝写入可疑路径：$target"
        exit 2
    }

    if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    Copy-Item -Path (Join-Path $source '*') -Destination $target -Recurse -Force
    Write-Host "→ $label 已同步"
}

if ($Check) {
    if ($failed) {
        Write-Host ""
        Write-Host "镜像已漂移：先运行 pwsh scripts/sync-skills.ps1 再提交。"
        exit 1
    }
    Write-Host ""
    Write-Host "全部一致（源目录 $($sourceHash.Count) 个文件）。"
    exit 0
}

exit 0