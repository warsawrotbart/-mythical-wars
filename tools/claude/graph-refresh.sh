#!/usr/bin/env bash
set -u

cd "${CLAUDE_PROJECT_DIR:-$(cd "$(dirname "$0")/../.." && pwd)}" || exit 0

if ! command -v graphify >/dev/null 2>&1; then
  echo "graph-refresh: graphify не установлен (pip install graphifyy) — граф не обновлён" >&2
  exit 0
fi

head=$(git rev-parse HEAD 2>/dev/null) || exit 0
hash_cmd="shasum"
command -v shasum >/dev/null 2>&1 || hash_cmd="sha1sum"
dirty=$( {
  git diff HEAD -- '*.cs' '*.js'
  git ls-files --others --exclude-standard -z -- '*.cs' '*.js' | xargs -0 cat 2>/dev/null
} | $hash_cmd | cut -c1-40)
stamp="$head $dirty"
stamp_file="graphify-out/.stamp"

if [ -f "$stamp_file" ] && [ -f graphify-out/graph.json ] && [ "$(cat "$stamp_file")" = "$stamp" ]; then
  exit 0
fi

if ! graphify update . --force >/dev/null 2>&1; then
  echo "graph-refresh: graphify update упал — граф может быть устаревшим" >&2
  exit 0
fi

mkdir -p graphify-out
printf '%s' "$stamp" > "$stamp_file"
echo "graph-refresh: граф кода обновлён"
