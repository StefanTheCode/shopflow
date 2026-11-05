#!/usr/bin/env bash
# PostToolUse (Edit|Write): format the file the agent just changed.
#   .cs                     -> dotnet format whitespace (uses .editorconfig)
#   .ts .tsx .css .json     -> prettier (only files inside web/, uses web/.prettierrc)
# Never blocks: a formatting problem must not stop the agent.
# macOS/Linux version of format.ps1 (needs jq). To switch, set the hook command in .claude/settings.json to
#   bash "${CLAUDE_PROJECT_DIR}/.claude/hooks/format.sh"     (one-liner for all hooks: .claude/hooks/README.md)
INPUT=$(cat)
FILE=$(jq -r '.tool_input.file_path // empty' <<<"$INPUT")
CWD=$(jq -r '.cwd // empty' <<<"$INPUT")
[ -n "$FILE" ] && [ -f "$FILE" ] || exit 0

# Repo root from the session's cwd (works inside worktrees, unlike CLAUDE_PROJECT_DIR)
ROOT=$(git -C "${CWD:-$CLAUDE_PROJECT_DIR}" rev-parse --show-toplevel 2>/dev/null) || exit 0
case "$FILE" in "$ROOT"/*) ;; *) exit 0 ;; esac
REL="${FILE#"$ROOT"/}"

case "$REL" in
  *.cs)
    (cd "$ROOT" && dotnet format whitespace --folder --include "$REL" >/dev/null 2>&1) ;;
  web/*.ts|web/*.tsx|web/*.css|web/*.json)
    (cd "$ROOT/web" && npx --no-install prettier --write "$FILE" >/dev/null 2>&1) ;;
esac
exit 0
