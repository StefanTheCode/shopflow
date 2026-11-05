# Hooks

Wired up in `.claude/settings.json`. Every hook exists twice: `.ps1` (Windows, Windows PowerShell 5.1+) and `.sh`
(macOS / Linux / WSL, needs `jq`). The committed settings call the PowerShell versions.

| Event                     | Script          | What it does                                                                                                                                    |
| ------------------------- | --------------- | ----------------------------------------------------------------------------------------------------------------------------------------------- |
| PreToolUse `Edit\|Write`  | `protect-paths` | Denies edits to existing tests (`api/tests/**`, `web/**/*.test.ts`) and to `.env*` / `appsettings.Production.json`. New test files are allowed. |
| PostToolUse `Edit\|Write` | `format`        | `.cs` → `dotnet format whitespace`, `web/**/*.ts(x)/.css/.json` → prettier. Never blocks.                                                       |
| Stop                      | `gate-tests`    | Runs `dotnet test` + `npm test --prefix web` when there are uncommitted changes. Red → exit 2, the agent keeps working.                         |
| Notification              | `notify`        | Desktop notification when Claude Code waits for you.                                                                                            |

## Switch to the bash versions (macOS / Linux / WSL)

In `.claude/settings.json`, replace each
`powershell -NoProfile -ExecutionPolicy Bypass -File \"${CLAUDE_PROJECT_DIR}/.claude/hooks/NAME.ps1\"`
with `bash \"${CLAUDE_PROJECT_DIR}/.claude/hooks/NAME.sh\"` - or run this from the repo root:

```bash
sed -i.bak -E 's#powershell -NoProfile -ExecutionPolicy Bypass -File (\\"[^"]*/\.claude/hooks/[a-z-]+)\.ps1#bash \1.sh#' .claude/settings.json && rm .claude/settings.json.bak
```

Don't commit that change if teammates are on Windows. Turn all hooks off for a session with
`"disableAllHooks": true` in `.claude/settings.local.json`.

## Try a hook by hand

```bash
echo '{"tool_name":"Edit","tool_input":{"file_path":"api/tests/ProductsApi.Tests/LoyaltyPointsTests.cs"}}' | bash .claude/hooks/protect-paths.sh
```

```powershell
'{"tool_name":"Edit","tool_input":{"file_path":"api/tests/ProductsApi.Tests/LoyaltyPointsTests.cs"}}' | powershell -NoProfile -File .claude/hooks/protect-paths.ps1
```
