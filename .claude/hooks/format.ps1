# PostToolUse (Edit|Write): format the file the agent just changed.
#   .cs                     -> dotnet format whitespace (uses .editorconfig)
#   .ts .tsx .css .json     -> prettier (only files inside web/, uses web/.prettierrc)
# Never blocks: a formatting problem must not stop the agent.
# Windows PowerShell 5.1 compatible. macOS/Linux: format.sh (see .claude/hooks/README.md).
# Read the hook input as UTF-8 (Windows PowerShell 5.1 would use the OEM code page)
$stdin = New-Object System.IO.StreamReader([Console]::OpenStandardInput(), [System.Text.Encoding]::UTF8)
$payload = $stdin.ReadToEnd() | ConvertFrom-Json
$file = [string]$payload.tool_input.file_path
if (-not $file -or -not (Test-Path -LiteralPath $file)) { exit 0 }

# Repo root from the session's cwd (works inside worktrees, unlike CLAUDE_PROJECT_DIR)
$cwd = [string]$payload.cwd
if (-not $cwd) { $cwd = $env:CLAUDE_PROJECT_DIR }
$root = (git -C $cwd rev-parse --show-toplevel 2>$null)
if (-not $root) { exit 0 }
$root = $root.Trim().Replace('\', '/')
$path = $file.Replace('\', '/')
if (-not $path.StartsWith("$root/", [StringComparison]::OrdinalIgnoreCase)) { exit 0 }
$relative = $path.Substring($root.Length + 1)

if ($relative -match '\.cs$') {
    Push-Location $root
    try { dotnet format whitespace --folder --include $relative *> $null } finally { Pop-Location }
}
elseif ($relative -match '^web/.+\.(ts|tsx|css|json)$') {
    Push-Location (Join-Path $root 'web')
    try { npx --no-install prettier --write $file *> $null } finally { Pop-Location }
}
exit 0
