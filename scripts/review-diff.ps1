# review-diff.ps1 - headless AI review of your changes against REVIEW.md, before you commit or push.
#   ./scripts/review-diff.ps1               # staged changes (git diff --cached)
#   ./scripts/review-diff.ps1 -Base main    # everything on this branch since it left main
# Uses `claude -p --output-format json --json-schema`, so the verdict is a real boolean, not parsed prose.
# Exit 0 = no blockers, 1 = blockers found OR the reviewer could not run (fails closed).
# Works in Windows PowerShell 5.1 and PowerShell 7. Needs Claude Code on PATH and a login (or ANTHROPIC_API_KEY).
param([string]$Base)

$ErrorActionPreference = 'Stop'
Set-Location (git rev-parse --show-toplevel)

# UTF-8 in and out (Windows PowerShell 5.1 would send ASCII to native commands)
$OutputEncoding = New-Object System.Text.UTF8Encoding($false)
[Console]::OutputEncoding = $OutputEncoding

if ($Base) {
    $what = "this branch compared to $Base"
    $diff = git diff "$Base...HEAD" | Out-String
} else {
    $what = 'the staged changes'
    $diff = git diff --cached | Out-String
}
if ([string]::IsNullOrWhiteSpace($diff)) { Write-Host "Nothing to review ($what)."; exit 0 }

# Checklist + diff go in on stdin; the -p prompt stays short and free of quotes.
$review = Get-Content REVIEW.md -Raw
$stdin = "REVIEW CHECKLIST (REVIEW.md):`n$review`n`nDIFF ($what):`n$diff"
$prompt = 'You are a strict code reviewer. Review the DIFF on stdin against the REVIEW CHECKLIST on stdin. Report only real problems in changed lines. Set block to true only if there is at least one Blocker.'

$schema = '{"type":"object","properties":{"block":{"type":"boolean"},"summary":{"type":"string"},"findings":{"type":"array","items":{"type":"object","properties":{"severity":{"type":"string","enum":["Blocker","Should fix","Nit"]},"location":{"type":"string"},"problem":{"type":"string"},"fix":{"type":"string"}},"required":["severity","location","problem","fix"]}}},"required":["block","summary","findings"]}'

# Windows PowerShell 5.1 (and npm's claude.cmd shim) strip embedded double quotes from native arguments,
# which breaks the JSON schema. Escape them there. PowerShell 7.3+ calling claude.exe needs no escaping.
$claudeCmd = Get-Command claude -ErrorAction SilentlyContinue
$legacyArgs = ($PSVersionTable.PSVersion -lt [version]'7.3') -or ($claudeCmd -and $claudeCmd.Source -match '\.(cmd|bat)$')
if ($legacyArgs) { $schemaArg = $schema.Replace('"', '\"') } else { $schemaArg = $schema }

try {
    $json = ($stdin | claude -p $prompt --output-format json --json-schema $schemaArg --max-budget-usd 1 | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "claude exited with $LASTEXITCODE" }
    $result = $json | ConvertFrom-Json
    $verdict = $result.structured_output
} catch {
    Write-Host 'Reviewer could not run (login, limit or network) - blocking to be safe.' -ForegroundColor Red
    exit 1
}
if ($null -eq $verdict) { Write-Host 'No verdict - blocking to be safe.' -ForegroundColor Red; exit 1 }

Write-Host "AI review of $what"
Write-Host $verdict.summary
foreach ($f in $verdict.findings) {
    $color = switch ($f.severity) { 'Blocker' { 'Red' } 'Should fix' { 'Yellow' } default { 'Gray' } }
    Write-Host ("[{0}] {1} - {2}" -f $f.severity, $f.location, $f.problem) -ForegroundColor $color
    Write-Host ("    fix: {0}" -f $f.fix)
}
Write-Host ("Cost: `${0:N4}" -f [double]$result.total_cost_usd)

if ($verdict.block) { Write-Host 'Blockers found.' -ForegroundColor Red; exit 1 }
Write-Host 'No blockers.' -ForegroundColor Green
exit 0
