# PreToolUse (Edit|Write): the agent may not change existing tests or secret files.
#   - existing tests (api/tests/**, web/**/*.test.ts) are the spec: fix the code, not the test.
#     Creating a NEW test file is allowed, so agents can still add tests.
#   - .env* and appsettings.Production.json are never edited by an agent.
# Answers with a JSON "deny" (exit 0) - Claude sees the reason and has to find another way.
# Windows PowerShell 5.1 compatible. macOS/Linux: protect-paths.sh (see .claude/hooks/README.md).
# Read the hook input as UTF-8 (Windows PowerShell 5.1 would use the OEM code page)
$stdin = New-Object System.IO.StreamReader([Console]::OpenStandardInput(), [System.Text.Encoding]::UTF8)
$payload = $stdin.ReadToEnd() | ConvertFrom-Json
$file = [string]$payload.tool_input.file_path
if (-not $file) { exit 0 }

$path = $file.Replace('\', '/')
$name = Split-Path $file -Leaf

function Deny([string]$reason) {
    [ordered]@{ hookSpecificOutput = [ordered]@{
        hookEventName            = 'PreToolUse'
        permissionDecision       = 'deny'
        permissionDecisionReason = $reason
    } } | ConvertTo-Json -Depth 5 -Compress
    exit 0
}

# 1. Secrets - always blocked
if ($name -like '.env*' -or $name -eq 'appsettings.Production.json') {
    Deny "$name holds secrets and is protected. Ask the human to change it."
}

# 2. Existing tests - blocked; new test files are fine
$isTest = ($path -match '(^|/)api/tests/') -or ($path -match '(^|/)web/.*\.test\.tsx?$')
$exists = ($payload.tool_name -eq 'Edit') -or (Test-Path -LiteralPath $file)
if ($isTest -and $exists) {
    Deny "$name is an existing test - tests are the spec. Fix the production code instead. If you believe the test is wrong, stop and ask the human. (Adding a NEW test file is allowed.)"
}

exit 0
