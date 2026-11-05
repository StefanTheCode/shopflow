# Stop: the agent is not done until the tests are green.
#   runs: dotnet test (repo root) + npm test --prefix web
#   red  -> exit 2: Claude gets the failing tests on stderr and has to keep working
#   green, or nothing uncommitted to check -> exit 0
# Exit 2 blocks. Exit 1 would NOT block - it is only a "hook error" and the agent stops anyway.
# Windows PowerShell 5.1 compatible. macOS/Linux: gate-tests.sh (see .claude/hooks/README.md).
# Read the hook input as UTF-8 (Windows PowerShell 5.1 would use the OEM code page)
$stdin = New-Object System.IO.StreamReader([Console]::OpenStandardInput(), [System.Text.Encoding]::UTF8)
$payload = $stdin.ReadToEnd() | ConvertFrom-Json

$cwd = [string]$payload.cwd
if (-not $cwd) { $cwd = $env:CLAUDE_PROJECT_DIR }
$root = (git -C $cwd rev-parse --show-toplevel 2>$null)
if (-not $root) { exit 0 }
Set-Location $root.Trim()

# 1. Nothing changed since the last commit -> nothing new to check (keeps question-only turns fast)
if (-not (git status --porcelain)) { exit 0 }

# 2. Run both test suites
$apiOutput = dotnet test 2>&1 | Out-String
$apiGreen = ($LASTEXITCODE -eq 0)
$webOutput = npm test --prefix web 2>&1 | Out-String
$webGreen = ($LASTEXITCODE -eq 0)
if ($apiGreen -and $webGreen) { exit 0 }

# 3. Already sent back once and still red -> don't loop forever, tell the human
if ($payload.stop_hook_active) {
    @{ systemMessage = 'Test gate: tests are still red after a retry. Check before you commit.' } | ConvertTo-Json -Compress
    exit 0
}

# 4. Red -> exit 2, the failing tests + the last 25 lines go back to Claude
$report = New-Object System.Collections.Generic.List[string]
$report.Add('Tests are failing. Fix the production code (not the tests) before you finish.')
foreach ($suite in @(@{ Name = 'dotnet test'; Green = $apiGreen; Output = $apiOutput },
                     @{ Name = 'npm test --prefix web'; Green = $webGreen; Output = $webOutput })) {
    if ($suite.Green) { continue }
    $lines = $suite.Output -split "`r?`n"
    $report.Add('')
    $report.Add("== $($suite.Name) ==")
    # every failed test (dotnet: "failed X", vitest: "FAIL X") + for dotnet its error message 2 lines below
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^\s*failed\s') {
            $report.Add($lines[$i].Trim())
            if ($i + 2 -lt $lines.Count) { $report.Add('    ' + $lines[$i + 2].Trim()) }
        }
        elseif ($lines[$i] -match '^\s*FAIL\s') { $report.Add($lines[$i].Trim()) }
    }
    $report.Add('-- last 25 lines --')
    $lines | Select-Object -Last 25 | ForEach-Object { $report.Add($_) }
}
[Console]::Error.WriteLine(($report -join "`n"))
exit 2
