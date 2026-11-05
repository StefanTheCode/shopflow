#!/usr/bin/env bash
# Stop: the agent is not done until the tests are green.
#   runs: dotnet test (repo root) + npm test --prefix web
#   red  -> exit 2: Claude gets the failing tests on stderr and has to keep working
#   green, or nothing uncommitted to check -> exit 0
# Exit 2 blocks. Exit 1 would NOT block - it is only a "hook error" and the agent stops anyway.
# macOS/Linux version of gate-tests.ps1 (needs jq). To switch, set the hook command in .claude/settings.json to
#   bash "${CLAUDE_PROJECT_DIR}/.claude/hooks/gate-tests.sh"     (one-liner for all hooks: .claude/hooks/README.md)
INPUT=$(cat)
CWD=$(jq -r '.cwd // empty' <<<"$INPUT")
ROOT=$(git -C "${CWD:-$CLAUDE_PROJECT_DIR}" rev-parse --show-toplevel 2>/dev/null) || exit 0
cd "$ROOT" || exit 0

# 1. Nothing changed since the last commit -> nothing new to check (keeps question-only turns fast)
[ -n "$(git status --porcelain)" ] || exit 0

# 2. Run both test suites
API_OUT=$(dotnet test 2>&1); API_RC=$?
WEB_OUT=$(npm test --prefix web 2>&1); WEB_RC=$?
[ $API_RC -eq 0 ] && [ $WEB_RC -eq 0 ] && exit 0

# 3. Already sent back once and still red -> don't loop forever, tell the human
if [ "$(jq -r '.stop_hook_active // false' <<<"$INPUT")" = "true" ]; then
  jq -nc '{systemMessage:"Test gate: tests are still red after a retry. Check before you commit."}'
  exit 0
fi

# 4. Red -> exit 2, the failing tests + the last 25 lines go back to Claude
{
  echo "Tests are failing. Fix the production code (not the tests) before you finish."
  if [ $API_RC -ne 0 ]; then
    printf '\n== dotnet test ==\n'
    # every failed test + its error message (2 lines below the name)
    awk '/^[[:space:]]*failed[[:space:]]/ { sub(/^[[:space:]]+/, ""); print; getline; getline; sub(/^[[:space:]]+/, "    "); print }' <<<"$API_OUT"
    echo "-- last 25 lines --"
    tail -n 25 <<<"$API_OUT"
  fi
  if [ $WEB_RC -ne 0 ]; then
    printf '\n== npm test --prefix web ==\n'
    grep -E '^[[:space:]]*FAIL[[:space:]]' <<<"$WEB_OUT" | sed 's/^[[:space:]]*//'
    echo "-- last 25 lines --"
    tail -n 25 <<<"$WEB_OUT"
  fi
} >&2
exit 2
