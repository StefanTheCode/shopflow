#!/usr/bin/env bash
# Jump to the start or end state of any course lesson.
#   ./lesson.sh u01        -> start of U01
#   ./lesson.sh u01 end    -> finished U01
# Set KEEP_DB=1 to skip the database reset. Needs `docker compose up -d`.
set -euo pipefail
lesson="${1:?usage: ./lesson.sh u01 [start|end]}"
stage="${2:-start}"
branch="$(echo "$lesson" | tr '[:upper:]' '[:lower:]')-$stage"
git checkout -f "$branch"
git clean -fd -e node_modules -e .next
if [ "${KEEP_DB:-0}" != "1" ]; then
  docker compose exec -T postgres psql -U shopflow -d postgres -q \
    -c "DROP DATABASE IF EXISTS shopflow WITH (FORCE);" -c "CREATE DATABASE shopflow;" \
    || echo "Database not reset - is 'docker compose up -d' running?"
fi
echo "Now on $branch. Run: dotnet build && dotnet test   (web: cd web && npm install && npm run dev)"
