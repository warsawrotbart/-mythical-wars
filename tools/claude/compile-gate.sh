#!/usr/bin/env bash
input=$(cat)
retry=0
if printf '%s' "$input" | grep -Eq '"stop_hook_active"[[:space:]]*:[[:space:]]*true'; then
  retry=1
fi

session=$(printf '%s' "$input" | sed -n 's/.*"session_id"[[:space:]]*:[[:space:]]*"\([A-Za-z0-9_-]*\)".*/\1/p' | head -c 12)

warn() {
  echo "compile-gate: WARNING: $1" >&2
  printf '{"systemMessage": "compile-gate: WARNING: %s"}\n' "$1"
}

cd "${CLAUDE_PROJECT_DIR:-$(dirname "$0")/../..}" || { warn "project dir not found, compile check SKIPPED"; exit 0; }

changed=$( { git diff --name-only HEAD; git ls-files --others --exclude-standard; } 2>/dev/null | grep -E '\.cs$' | sort -u)
[ -z "$changed" ] && exit 0

if command -v pwsh >/dev/null 2>&1; then
  ps=(pwsh -NoProfile -File)
elif command -v powershell >/dev/null 2>&1; then
  ps=(powershell -NoProfile -ExecutionPolicy Bypass -File)
else
  warn "PowerShell not found, compile check SKIPPED - run compile-check manually"
  exit 0
fi

report=$("${ps[@]}" tools/claude/compile-check.ps1 -Quiet ${session:+-Tag "$session"} 2>&1)
code=$?

if [ $code -ne 0 ] && [ $code -ne 1 ]; then
  echo "compile-gate: $report" >&2
  warn "compile check SKIPPED or incomplete (no csproj or compile-check error) - run compile-check manually"
  exit 0
fi

if [ $code -eq 1 ]; then
  if [ $retry -eq 1 ]; then
    printf 'Compilation is still red:\n%s' "$report" >&2
    warn "agent stopped with RED compilation after a retry - orchestrator must run compile-check"
    exit 0
  fi
  printf 'Compilation is red, fix before finishing:\n%s' "$report" >&2
  exit 2
fi
exit 0
