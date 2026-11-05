#!/usr/bin/env bash
# Notification: a desktop notification when Claude Code waits for you (permission prompt, idle).
# Notification hooks can't block anything - this is only a nudge.
# macOS/Linux version of notify.ps1 (needs jq). To switch, set the hook command in .claude/settings.json to
#   bash "${CLAUDE_PROJECT_DIR}/.claude/hooks/notify.sh"     (one-liner for all hooks: .claude/hooks/README.md)
MSG=$(jq -r '.message // "Claude Code needs your attention"')
if command -v osascript >/dev/null; then
  osascript -e "display notification \"${MSG//\"/\\\"}\" with title \"Claude Code - ShopFlow\""
elif command -v notify-send >/dev/null; then
  notify-send "Claude Code - ShopFlow" "$MSG"
fi
exit 0
