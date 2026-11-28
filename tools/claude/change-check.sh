#!/usr/bin/env bash
# Usage: tools/claude/change-check.sh <change-id> [--close]   (run from the repository root)
# Default: gate for /feat-run. --close: also the gate for archiving in /feat-close.

set -u
LC_ALL=C
export LC_ALL

id="${1:-}"
mode="${2:-}"
if [ -z "$id" ]; then
  echo "usage: $0 <change-id> [--close]" >&2
  exit 2
fi
if [ -n "$mode" ] && [ "$mode" != "--close" ]; then
  echo "unknown option: $mode" >&2
  exit 2
fi

dir="openspec/changes/$id"
if [ ! -d "$dir" ]; then
  echo "FAIL: $dir not found (run from the repository root)"
  exit 1
fi

fails=0
fail() {
  echo "FAIL: $1"
  fails=$((fails + 1))
}

if ! grep -q '^schema: mw-cycle' "$dir/.openspec.yaml" 2>/dev/null; then
  fail ".openspec.yaml: schema is not mw-cycle - run /feat-brief $id"
fi

risk_map="docs/ai-pipeline.md"
table_rows() {
  awk -v sec="$1" '
    $0 ~ "^## " { ins = ($0 == "## " sec); rows = 0; next }
    ins && /^\|/ {
      rows++
      if (rows <= 2) next
      line = $0
      sub(/^[ \t]*\|/, "", line)
      sub(/\|[ \t]*$/, "", line)
      n = split(line, cells, "|")
      out = ""
      for (i = 1; i <= n; i++) {
        c = cells[i]
        gsub(/^[ \t]+|[ \t]+$/, "", c)
        out = out (i > 1 ? "\t" : "") c
      }
      print out
    }
  ' "$2"
}

risks=$(table_rows "Карта рисков" "$risk_map" 2>/dev/null | cut -f1)
if [ -z "$risks" ]; then
  fail "$risk_map: «## Карта рисков» table not found"
fi

yes_risks=""
if [ ! -s "$dir/recon.md" ]; then
  fail "recon.md is missing or empty"
elif ! grep -q '^## Данные' "$dir/recon.md"; then
  fail "recon.md: no «## Данные» section (карты, колоды, ключи хранилища; «нет» — если не касается)"
elif ! grep -q '^## Правила' "$dir/recon.md"; then
  fail "recon.md: no «## Правила» section (сверка с ТЗ, Правилами и Библиотекой; «нет» — если зона правил не касается)"
elif ! grep -q '^## Риски' "$dir/recon.md"; then
  fail "recon.md: no «## Риски» table (docs/ai-pipeline.md, «Карта рисков»)"
else
  recon_rows=$(table_rows "Риски" "$dir/recon.md")
  while IFS= read -r risk; do
    [ -n "$risk" ] || continue
    row=$(printf '%s\n' "$recon_rows" | awk -F'\t' -v r="$risk" '$1 == r' | head -1)
    if [ -z "$row" ]; then
      fail "recon.md «Риски»: no row for «${risk}»"
      continue
    fi
    answer=$(printf '%s' "$row" | cut -f2)
    why=$(printf '%s' "$row" | cut -f3)
    case "$answer" in
      да|Да) yes_risks="$yes_risks$risk
" ;;
      нет|Нет) ;;
      *) fail "recon.md «Риски»: «${risk}» must be «да» or «нет», got «${answer}»" ;;
    esac
    [ -n "$why" ] || fail "recon.md «Риски»: «${risk}» has empty «Почему»"
  done <<EOF
$risks
EOF
  unknown=$(printf '%s\n' "$recon_rows" | cut -f1 | grep -vxF "$risks" | grep -v '^$')
  if [ -n "$unknown" ]; then
    fail "recon.md «Риски»: rows not in the risk map:"
    printf '  %s\n' "$unknown"
  fi
fi

proposal="$dir/proposal.md"
sostav=""
if [ ! -f "$proposal" ]; then
  fail "proposal.md is missing"
else
  sostav=$(grep -m1 '^Состав:' "$proposal" | sed 's/<!--.*-->//g')
  if [ -z "$sostav" ]; then
    fail "proposal.md: no «Состав:» line"
  elif printf '%s' "$sostav" | grep -q 'предварительн'; then
    fail "proposal.md: «Состав» is preliminary - questions first"
    sostav=""
  fi
  if ! grep -q '^Утверждено: [0-9]\{4\}-[0-9]\{2\}-[0-9]\{2\}, .' "$proposal"; then
    fail "proposal.md: no «Утверждено: <ГГГГ-ММ-ДД>, <кто>» line"
  fi
  if ! grep -q '^## Вопросы' "$proposal"; then
    fail "proposal.md: no «## Вопросы» section"
  else
    open_questions=$(awk '
      /^## Вопросы/ { inq = 1; next }
      /^## / { inq = 0 }
      inq && /^\|/ {
        rows++
        if (rows <= 2) next
        line = $0
        sub(/^[ \t]*\|/, "", line)
        sub(/\|[ \t]*$/, "", line)
        n = split(line, cells, "|")
        who = cells[n]
        gsub(/[ \t]/, "", who)
        if (n < 3 || who == "") print "  " $0
      }
    ' "$proposal")
    if [ -n "$open_questions" ]; then
      fail "proposal.md: open questions (empty «Кто решил»):"
      printf '%s\n' "$open_questions"
    fi
  fi
fi

if [ -n "$sostav" ]; then
  has_specs=0
  printf '%s' "$sostav" | grep -Eq '[:,] *specs( |\(|,|;|$)' && has_specs=1
  if printf '%s' "$sostav" | grep -Eq '[:,] *design( |\(|,|;|$)'; then
    [ -f "$dir/design.md" ] || fail "«Состав» lists design, design.md is missing"
  else
    [ ! -f "$dir/design.md" ] || fail "design.md exists but «Состав» does not list design"
  fi
  skip=0
  grep -q '^skip_specs: *true' "$dir/.openspec.yaml" 2>/dev/null && skip=1
  spec_files=$(find "$dir/specs" -name spec.md 2>/dev/null | head -1)
  if [ "$has_specs" -eq 1 ]; then
    [ -n "$spec_files" ] || fail "«Состав» lists specs, specs/**/spec.md is missing"
    [ "$skip" -eq 0 ] || fail "«Состав» lists specs, but .openspec.yaml has skip_specs: true"
  else
    [ "$skip" -eq 1 ] || fail "no specs in «Состав», .openspec.yaml needs skip_specs: true"
    [ -z "$spec_files" ] || fail "no specs in «Состав», but specs/ has deltas"
  fi
  while IFS= read -r risk; do
    [ -n "$risk" ] || continue
    printf '%s' "$sostav" | grep -qF "$risk" || fail "proposal.md «Состав»: triggered risk «${risk}» not listed"
  done <<EOF
$yes_risks
EOF
fi

tasks="$dir/tasks.md"
if [ ! -f "$tasks" ]; then
  fail "tasks.md is missing"
else
  grep -q '^## [0-9][0-9]*\. Проверка' "$tasks" || fail "tasks.md: no «## N. Проверка» group"
  grep -q '^## Анализ' "$tasks" || fail "tasks.md: no «## Анализ» section"
  check_items=$(awk '
    /^## [0-9]+\. Проверка/ { inc = 1; next }
    /^## / { inc = 0 }
    inc && /^- \[/ { print }
  ' "$tasks")
  while IFS= read -r risk; do
    [ -n "$risk" ] || continue
    printf '%s\n' "$check_items" | grep -qF "[${risk}]" || fail "tasks.md «Проверка»: no item tagged «[${risk}]» for a triggered risk"
  done <<EOF
$yes_risks
EOF
fi

if command -v openspec >/dev/null 2>&1; then
  if ! out=$(openspec validate "$id" --strict 2>&1); then
    fail "openspec validate $id --strict:"
    printf '%s\n' "$out" | tail -20
  fi
else
  fail "openspec CLI not found (AGENTS.md, «Проверка»)"
fi

if [ "$mode" = "--close" ]; then
  review="$dir/review.md"
  if [ ! -f "$review" ]; then
    fail "review.md is missing - run /feat-review $id"
  else
    for source in simplify контракт баги; do
      grep -Eq "^\| *R[0-9]+ *\| *$source *\||^$source: находок нет" "$review" || fail "review.md: nothing from «${source}» (row or «$source: находок нет»)"
    done
    unstatused=$(awk '
      /^\| *R[0-9]+ *\|/ {
        line = $0
        sub(/^[ \t]*\|/, "", line)
        sub(/\|[ \t]*$/, "", line)
        n = split(line, cells, "|")
        st = cells[n]
        gsub(/^[ \t]+|[ \t]+$/, "", st)
        if (st !~ /^(починено|бэклог \[→ .+\]|отклонено: .+)/) print "  " $0
      }
    ' "$review")
    if [ -n "$unstatused" ]; then
      fail "review.md: findings without a valid status:"
      printf '%s\n' "$unstatused"
    fi
    grep -q '^Прогоны: ' "$review" || fail "review.md: no «Прогоны:» line"
    grep -q '^Хвосты: ' "$review" || fail "review.md: no «Хвосты:» line"
    risks_line=$(grep -m1 '^Риски: ' "$review")
    if [ -z "$risks_line" ]; then
      fail "review.md: no «Риски:» line"
    else
      while IFS= read -r risk; do
        [ -n "$risk" ] || continue
        printf '%s' "$risks_line" | grep -qF "$risk" || fail "review.md «Риски:»: no result for triggered risk «${risk}»"
      done <<EOF
$yes_risks
EOF
    fi
  fi
  if [ -f "$tasks" ] && grep -q '^- \[ \]' "$tasks"; then
    fail "tasks.md: unchecked tasks remain (do them, or move to backlog and mark «[x] … → backlog»)"
  fi
fi

if [ "$fails" -gt 0 ]; then
  echo "change-check $id${mode:+ $mode}: $fails problem(s)"
  exit 1
fi
echo "change-check $id${mode:+ $mode}: OK"
