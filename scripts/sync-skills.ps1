# Copies the Claude Code skills in .claude/skills to .agents/skills, where Codex looks for them.
# (GitHub Copilot reads .claude/skills directly.) Run it after you add or change a skill:
#   ./scripts/sync-skills.ps1
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root '.claude/skills'
$target = Join-Path $root '.agents/skills'

# Mirror: remove the old copies first so deleted or renamed skills disappear too.
if (Test-Path $target) { Remove-Item $target -Recurse -Force }
New-Item -ItemType Directory -Path $target -Force | Out-Null

Get-ChildItem -Path $source -Directory | ForEach-Object {
    Copy-Item -Path $_.FullName -Destination $target -Recurse
    Write-Host "synced $($_.Name)"
}
