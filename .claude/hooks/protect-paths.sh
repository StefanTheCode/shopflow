#!/usr/bin/env bash
# PreToolUse (Edit|Write): the agent may not change existing tests or secret files.
#   - existing tests (api/tests/**, web/**/*.test.ts) are the spec: fix the code, not the test.
#     Creating a NEW test file is allowed, so agents can still add tests.
#   - .env* and appsettings.Production.json are never edited by an agent.
# Answers with a JSON "deny" (exit 0) - Claude sees the reason and has to find another way.
# macOS/Linux version of protect-paths.ps1 (needs jq). To switch, set the hook command in .claude/settings.json to
#   bash "${CLAUDE_PROJECT_DIR}/.claude/hooks/protect-paths.sh"     (one-liner for all hooks: .claude/hooks/README.md)
INPUT=$(cat)
FILE=$(jq -r '.tool_input.file_path // empty' <<<"$INPUT")
TOOL=$(jq -r '.tool_name // empty' <<<"$INPUT")
[ -n "$FILE" ] || exit 0
FILE="${FILE//\\//}"            # normalize Windows backslashes
NAME=$(basename "$FILE")

deny() {
  jq -nc --arg r "$1" '{hookSpecificOutput:{hookEventName:"PreToolUse",permissionDecision:"deny",permissionDecisionReason:$r}}'
  exit 0
}

# 1. Secrets - always blocked
case "$NAME" in
  .env*|appsettings.Production.json) deny "$NAME holds secrets and is protected. Ask the human to change it." ;;
esac

# 2. Existing tests - blocked; new test files are fine
if [[ "$FILE" =~ (^|/)api/tests/ || "$FILE" =~ (^|/)web/.*\.test\.tsx?$ ]]; then
  if [ "$TOOL" = "Edit" ] || [ -e "$FILE" ]; then
    deny "$NAME is an existing test - tests are the spec. Fix the production code instead. If you believe the test is wrong, stop and ask the human. (Adding a NEW test file is allowed.)"
  fi
fi
exit 0
