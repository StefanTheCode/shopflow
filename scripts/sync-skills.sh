#!/usr/bin/env bash
# Copies the Claude Code skills in .claude/skills to .agents/skills, where Codex looks for them.
# (GitHub Copilot reads .claude/skills directly.) Run it after you add or change a skill:
#   ./scripts/sync-skills.sh
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source="$root/.claude/skills"
target="$root/.agents/skills"

# Mirror: remove the old copies first so deleted or renamed skills disappear too.
rm -rf "$target"
mkdir -p "$target"

for dir in "$source"/*/; do
  name="$(basename "$dir")"
  cp -R "$dir" "$target/$name"
  echo "synced $name"
done
