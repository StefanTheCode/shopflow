#!/usr/bin/env bash
# review-diff.sh - headless AI review of your changes against REVIEW.md, before you commit or push.
#   ./scripts/review-diff.sh           # staged changes (git diff --cached)
#   ./scripts/review-diff.sh main      # everything on this branch since it left main
# Uses `claude -p --output-format json --json-schema`, so the verdict is a real boolean, not parsed prose.
# Exit 0 = no blockers, 1 = blockers found OR the reviewer could not run (fails closed).
# Needs Claude Code on PATH, a login (or ANTHROPIC_API_KEY) and jq. Also usable in CI.
set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 1

if [ $# -gt 0 ]; then
  WHAT="this branch compared to $1"
  DIFF=$(git diff "$1...HEAD")
else
  WHAT="the staged changes"
  DIFF=$(git diff --cached)
fi
[ -n "$DIFF" ] || { echo "Nothing to review ($WHAT)."; exit 0; }

PROMPT='You are a strict code reviewer. Review the DIFF on stdin against the REVIEW CHECKLIST on stdin. Report only real problems in changed lines. Set block to true only if there is at least one Blocker.'
SCHEMA='{"type":"object","properties":{"block":{"type":"boolean"},"summary":{"type":"string"},"findings":{"type":"array","items":{"type":"object","properties":{"severity":{"type":"string","enum":["Blocker","Should fix","Nit"]},"location":{"type":"string"},"problem":{"type":"string"},"fix":{"type":"string"}},"required":["severity","location","problem","fix"]}}},"required":["block","summary","findings"]}'

# Checklist + diff go in on stdin; the -p prompt stays short.
RESULT=$({ printf 'REVIEW CHECKLIST (REVIEW.md):\n'; cat REVIEW.md; printf '\n\nDIFF (%s):\n%s\n' "$WHAT" "$DIFF"; } |
  claude -p "$PROMPT" --output-format json --json-schema "$SCHEMA" --max-budget-usd 1) ||
  { echo "Reviewer could not run (login, limit or network) - blocking to be safe."; exit 1; }

BLOCK=$(jq -r '.structured_output.block | if type == "boolean" then tostring else "missing" end' <<<"$RESULT" 2>/dev/null)
if [ "$BLOCK" != "true" ] && [ "$BLOCK" != "false" ]; then
  echo "No verdict - blocking to be safe."; exit 1
fi

echo "AI review of $WHAT"
jq -r '.structured_output.summary' <<<"$RESULT"
jq -r '.structured_output.findings[] | "[\(.severity)] \(.location) - \(.problem)\n    fix: \(.fix)"' <<<"$RESULT"
jq -r '"Cost: $\(.total_cost_usd // 0)"' <<<"$RESULT"

if [ "$BLOCK" = "true" ]; then echo "Blockers found."; exit 1; fi
echo "No blockers."
exit 0
