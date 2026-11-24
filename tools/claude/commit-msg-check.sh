#!/usr/bin/env bash
# Commit message check, rules: AGENTS.md, "Git".
#   commit-msg-check.sh --message <msg>  manual check of a message
#   commit-msg-check.sh --file <path>    manual check of a message file (editor format, # lines are comments)
#   commit-msg-check.sh                  Claude PreToolUse hook (Bash, PowerShell), JSON on stdin
# Exit 0 - ok, not a commit, or message unknown (fail-open); 1 - bad message (manual); 2 - bad message (hook, blocks the call).

export LC_ALL=C

types='feat|fix|refactor|perf|art|test|docs|build|chore'
trailers='Co-authored-by|Signed-off-by|Reviewed-by|Acked-by|Tested-by|Reported-by|Suggested-by|Helped-by|Cc|Refs|Fixes|Closes|Change-Id'
help="format: <type>(<scope>): <summary> - types $types; scope kebab-case (module or change id); summary in English, imperative, lowercase start, no period; whole line <= 72 chars; no body (git trailers like Co-Authored-By allowed after a blank line). Example: fix(battle): keep hero power after reload. Rules: AGENTS.md, Git."

check_message() {
  local msg=$1 mode=$2 subject second rest bad line
  if [ "$mode" = editor ]; then
    msg=$(printf '%s\n' "$msg" | sed '/^# -\{24\} >8 -\{24\}$/,$d' | grep -v '^#')
  fi
  msg=$(printf '%s\n' "$msg" | tr -d '\r' | sed -e 's/[[:space:]]*$//' | sed -e '/./,$!d')
  subject=$(printf '%s\n' "$msg" | head -n 1)
  second=$(printf '%s\n' "$msg" | sed -n 2p)
  rest=$(printf '%s\n' "$msg" | tail -n +2 | grep -v '^[[:space:]]*$')

  case $subject in
    "Merge branch '"*|"Merge branches '"*|"Merge remote-tracking branch '"*|"Merge tag '"*|"Merge commit '"*|"Merge pull request #"*) return 0 ;;
    "Revert \""*|"Reapply \""*|"fixup! "*|"squash! "*|"amend! "*) return 0 ;;
  esac

  if [ -z "$subject" ]; then
    echo "empty commit message"; return 1
  fi
  if [ -n "$rest" ]; then
    bad=$(printf '%s\n' "$rest" | grep -Eiv "^($trailers): [^[:space:]]" | head -n 1)
    if [ -n "$second" ]; then
      bad=$second
    fi
    if [ -n "$bad" ]; then
      echo "commit message must be one line (only git trailers after a blank line), body found: $bad"; return 1
    fi
  fi
  if [ ${#subject} -gt 72 ]; then
    echo "subject is ${#subject} chars, max 72: $subject"; return 1
  fi
  if printf '%s' "$subject" | grep -q '[^ -~]'; then
    echo "subject must be printable ASCII (English, no tabs): $subject"; return 1
  fi
  if ! printf '%s' "$subject" | grep -Eq "^($types)\([a-z0-9]+(-[a-z0-9]+)*\): [a-z]"; then
    echo "bad subject: $subject"; return 1
  fi
  if printf '%s' "$subject" | grep -q '\.$'; then
    echo "subject ends with a period: $subject"; return 1
  fi
  line=${subject#*: }
  line=${line%% *}
  if printf '%s' "$line" | grep -Eqx '(add|fix|updat|remov|chang|implement|refactor|mov|renam|creat|delet|replac|improv|introduc)(ed|es|s)'; then
    echo "summary must be imperative ('$line'): $subject"; return 1
  fi
  return 0
}

json_string_field() {
  printf '%s' "$1" | awk -v key="$2" 'BEGIN { RS = "\001" }
  {
    i = index($0, "\"" key "\"")
    if (!i) exit 1
    s = substr($0, i + length(key) + 2)
    if (!match(s, /^[ \t\r\n]*:[ \t\r\n]*"/)) exit 1
    s = substr(s, RLENGTH + 1)
    n = length(s); j = 1
    while (j <= n) {
      k = j
      while (k <= n) { c = substr(s, k, 1); if (c == "\"" || c == "\\") break; k++ }
      printf "%s", substr(s, j, k - j)
      if (k > n || c == "\"") break
      c = substr(s, k + 1, 1); j = k + 2
      if (c == "n") printf "\n"
      else if (c == "t") printf "\t"
      else if (c == "r") printf "\r"
      else if (c == "u") { printf "?"; j += 4 }
      else if (c != "b" && c != "f") printf "%s", c
    }
    found = 1
    exit
  }
  END { if (!found) exit 1 }'
}

# Shell lexer: splits the command into words and segments (&&, ||, ;, |, &, (, ), newline),
# keeps heredoc / here-string bodies per segment, marks words with expansions as dynamic.
# Globals: R - unread input, PS - 1 for PowerShell.

word_add() {
  cur+=$1; cur_on=1
}

finish_word() {
  [ $cur_on = 1 ] || { cur=''; cur_dyn=0; cur_q=0; return 0; }
  case $redir in
    '') W[${#W[@]}]=$cur; WD[${#WD[@]}]=$cur_dyn; WS[${#WS[@]}]=$seg ;;
    herestr) SIN[$seg]=$cur; SIND[$seg]=$cur_dyn ;;
    heredoc|heredoc-) HD[${#HD[@]}]=$cur; HDS[${#HDS[@]}]=$redir; HDQ[${#HDQ[@]}]=$cur_q; HDSEG[${#HDSEG[@]}]=$seg ;;
  esac
  redir=''; cur=''; cur_on=0; cur_dyn=0; cur_q=0
}

end_segment() {
  finish_word
  seg=$((seg + 1))
}

read_heredocs() {
  local i=0 pos body
  while [ $i -lt ${#HD[@]} ]; do
    pos=$(printf '%s' "$R" | awk -v d="${HD[$i]}" -v strip="${HDS[$i]}" '
      { c = $0; sub(/\r$/, "", c); if (strip == "heredoc-") sub(/^\t+/, "", c)
        if (c == d) { print off, length($0) + 1; done = 1; exit }
        off += length($0) + 1 }
      END { if (!done) print off + 0, -1 }')
    body=${R:0:${pos% *}}
    if [ "${pos#* }" = -1 ]; then R=''; else R=${R:$((${pos% *} + ${pos#* }))}; fi
    SIN[${HDSEG[$i]}]=$body
    SIND[${HDSEG[$i]}]=0
    if [ "${HDQ[$i]}" = 0 ]; then
      case $body in *'$'*|*'`'*) SIND[${HDSEG[$i]}]=1 ;; esac
    fi
    i=$((i + 1))
  done
  HD=(); HDS=(); HDQ=(); HDSEG=()
}

skip_parens() {
  local depth=0 chunk c
  while [ -n "$R" ]; do
    chunk=${R%%[()]*}
    [ "$chunk" = "$R" ] && return 1
    c=${R:${#chunk}:1}
    R=${R:$((${#chunk} + 1))}
    if [ "$c" = '(' ]; then depth=$((depth + 1)); else depth=$((depth - 1)); fi
    [ $depth -eq 0 ] && return 0
  done
  return 1
}

cat_heredoc_subst() {
  local hdr re strip delim quoted body line cmp after
  hdr=${R%%$'\n'*}
  [ "$hdr" = "$R" ] && return 1
  re='^\$\([[:space:]]*cat[[:space:]]*<<(-?)[[:space:]]*(['"'"'"]?)([A-Za-z_][A-Za-z0-9_]*)['"'"'"]?[[:space:]]*$'
  [[ ${hdr%$'\r'} =~ $re ]] || return 1
  strip=${BASH_REMATCH[1]}; quoted=${BASH_REMATCH[2]}; delim=${BASH_REMATCH[3]}
  after=${R:$((${#hdr} + 1))}
  body=''
  while :; do
    [ -z "$after" ] && return 1
    line=${after%%$'\n'*}
    if [ "$line" = "$after" ]; then after=''; else after=${after:$((${#line} + 1))}; fi
    cmp=${line%$'\r'}
    [ -n "$strip" ] && cmp=${cmp#"${cmp%%[!$'\t']*}"}
    cmp=${cmp#"${cmp%%[! ]*}"}
    [ "$cmp" = "$delim" ] && break
    body+=$line$'\n'
  done
  after=${after#"${after%%[!$' \t\r\n']*}"}
  [ "${after:0:1}" = ')' ] || return 1
  R=${after:1}
  word_add "$body"
  if [ -z "$quoted" ]; then
    case $body in *'$'*|*'`'*) cur_dyn=1 ;; esac
  fi
  return 0
}

lex_dollar() {
  local n=${R:1:1} name
  case $n in
    '(')
      if [ "$PS" = 0 ] && cat_heredoc_subst; then return 0; fi
      R=${R:1}; skip_parens || return 1
      cur_dyn=1; cur_on=1 ;;
    '{')
      name=${R%%\}*}
      [ "$name" = "$R" ] && return 1
      R=${R:$((${#name} + 1))}
      cur_dyn=1; cur_on=1 ;;
    [A-Za-z_]|[0-9]|'@'|'*'|'#'|'?'|'$'|'!'|'-')
      R=${R:2}
      name=${R%%[!A-Za-z0-9_:]*}
      R=${R:${#name}}
      cur_dyn=1; cur_on=1 ;;
    "'")
      [ "$PS" = 1 ] && { word_add '$'; R=${R:1}; return 0; }
      R=${R:2}
      while :; do
        name=${R%%[\\\']*}
        [ "$name" = "$R" ] && return 1
        if [ "${R:${#name}:1}" = "'" ]; then R=${R:$((${#name} + 1))}; break; fi
        R=${R:$((${#name} + 2))}
      done
      cur_dyn=1; cur_on=1 ;;
    *)
      word_add '$'; R=${R:1} ;;
  esac
  return 0
}

lex_dquote() {
  local chunk c n
  R=${R:1}; cur_on=1
  while :; do
    if [ "$PS" = 1 ]; then chunk=${R%%[\"\`\$]*}; else chunk=${R%%[\"\\\`\$]*}; fi
    [ "$chunk" = "$R" ] && return 1
    cur+=$chunk
    R=${R:${#chunk}}
    c=${R:0:1}; n=${R:1:1}
    case $c in
      '"')
        if [ "$PS" = 1 ] && [ "$n" = '"' ]; then cur+='"'; R=${R:2}; continue; fi
        R=${R:1}; return 0 ;;
      '\')
        case $n in
          '$'|'`'|'"'|'\') cur+=$n ;;
          $'\n') ;;
          *) cur+="\\$n" ;;
        esac
        R=${R:2} ;;
      '`')
        if [ "$PS" = 1 ]; then
          case $n in n) cur+=$'\n' ;; t) cur+=$'\t' ;; *) cur+=$n ;; esac
          R=${R:2}
        else
          R=${R:1}; chunk=${R%%\`*}
          [ "$chunk" = "$R" ] && return 1
          R=${R:$((${#chunk} + 1))}; cur_dyn=1
        fi ;;
      '$')
        lex_dollar || return 1 ;;
    esac
  done
}

lex() {
  local chunk c n m part close
  R=$1; PS=$2
  W=(); WD=(); WS=(); SIN=(); SIND=(); HD=(); HDS=(); HDQ=(); HDSEG=()
  seg=0; cur=''; cur_on=0; cur_dyn=0; cur_q=0; redir=''
  while [ -n "$R" ]; do
    if [ "$PS" = 1 ]; then
      chunk=${R%%[$' \t\r\n']*}; chunk=${chunk%%[\'\"\$\`\;\&\|\(\)\<\>\#\@]*}
    else
      chunk=${R%%[$' \t\r\n']*}; chunk=${chunk%%[\'\"\\\$\`\;\&\|\(\)\<\>\#]*}
    fi
    if [ -n "$chunk" ]; then word_add "$chunk"; R=${R:${#chunk}}; continue; fi
    c=${R:0:1}; n=${R:1:1}; m=${R:2:1}
    case $c in
      ' '|$'\t'|$'\r') finish_word; R=${R:1} ;;
      $'\n') finish_word; R=${R:1}; read_heredocs; end_segment ;;
      ';'|'('|')') end_segment; R=${R:1} ;;
      '|')
        end_segment
        if [ "$n" = '|' ] || [ "$n" = '&' ]; then R=${R:2}; else R=${R:1}; fi ;;
      '&')
        if [ "$n" = '>' ]; then
          finish_word; redir=skip; R=${R:2}; [ "${R:0:1}" = '>' ] && R=${R:1}
        else
          end_segment
          if [ "$n" = '&' ]; then R=${R:2}; else R=${R:1}; fi
        fi ;;
      '<'|'>')
        case $cur in *[!0-9]*|'') finish_word ;; *) cur=''; cur_on=0 ;; esac
        if [ "$c$n$m" = '<<<' ]; then redir=herestr; R=${R:3}
        elif [ "$c$n$m" = '<<-' ]; then redir=heredoc-; R=${R:3}
        elif [ "$c$n" = '<<' ]; then redir=heredoc; R=${R:2}
        else
          redir=skip; R=${R:1}
          case ${R:0:1} in '>'|'&'|'|') R=${R:1} ;; esac
        fi ;;
      '#')
        if [ $cur_on = 0 ]; then
          part=${R%%$'\n'*}; R=${R:${#part}}
        else
          word_add '#'; R=${R:1}
        fi ;;
      '\')
        if [ "$n" = $'\n' ]; then R=${R:2}
        elif [ -z "$n" ]; then R=''
        else word_add "$n"; R=${R:2}
        fi ;;
      "'")
        R=${R:1}; cur_on=1; cur_q=1
        while :; do
          part=${R%%\'*}
          [ "$part" = "$R" ] && return 1
          cur+=$part; R=${R:$((${#part} + 1))}
          if [ "$PS" = 1 ] && [ "${R:0:1}" = "'" ]; then cur+="'"; R=${R:1}; else break; fi
        done ;;
      '"')
        cur_q=1; lex_dquote || return 1 ;;
      '$')
        lex_dollar || return 1 ;;
      '`')
        if [ "$PS" = 1 ]; then
          case $n in n) word_add $'\n' ;; t) word_add $'\t' ;; $'\n') ;; *) word_add "$n" ;; esac
          R=${R:2}
        else
          R=${R:1}; part=${R%%\`*}
          [ "$part" = "$R" ] && return 1
          R=${R:$((${#part} + 1))}; cur_dyn=1; cur_on=1
        fi ;;
      '@')
        if [ $cur_on = 0 ] && { [ "$n" = '"' ] || [ "$n" = "'" ]; } && { [ "$m" = $'\n' ] || [ "${R:2:2}" = $'\r\n' ]; }; then
          R=${R#@?}; R=${R#$'\r'}; R=${R#$'\n'}
          close=$'\n'"$n@"
          part=${R%%"$close"*}
          [ "$part" = "$R" ] && return 1
          R=${R:$((${#part} + ${#close}))}
          part=${part%$'\r'}
          word_add "$part"; cur_q=1
          if [ "$n" = '"' ]; then case $part in *'$'*) cur_dyn=1 ;; esac; fi
        else
          word_add '@'; R=${R:1}
        fi ;;
      *) word_add "$c"; R=${R:1} ;;
    esac
  done
  read_heredocs
  finish_word
  return 0
}

# Checks every `git commit` segment. Prints the reason and returns 1 if a message is known and bad.
check_command() {
  local total=${#W[@]} i=0 j s
  while [ $i -lt $total ]; do
    s=${WS[$i]}; j=$i
    while [ $j -lt $total ] && [ "${WS[$j]}" = "$s" ]; do j=$((j + 1)); done
    check_segment $i $j || return 1
    i=$j
  done
  return 0
}

check_segment() {
  local k=$1 e=$2 w d base gitc='' msg='' nm=0 dyn=0 reuse=0 file='' fdyn=0 opts ch val vdyn s
  s=${WS[$k]}
  while [ $k -lt $e ]; do
    w=${W[$k]}
    if [[ $w =~ ^[A-Za-z_][A-Za-z0-9_]*= ]]; then k=$((k + 1)); continue; fi
    case $w in '{'|'!'|time|command|exec|env|nohup|'&') k=$((k + 1)) ;; *) break ;; esac
  done
  [ $k -lt $e ] || return 0
  [ "${WD[$k]}" = 0 ] || return 0
  base=${W[$k]##*/}; base=${base##*\\}
  case $base in git|git.exe|Git.exe|GIT.EXE) ;; *) return 0 ;; esac
  k=$((k + 1))
  while [ $k -lt $e ]; do
    w=${W[$k]}
    case $w in
      -C) gitc=${W[$((k + 1))]}; k=$((k + 2)) ;;
      -c|--git-dir|--work-tree|--namespace|--super-prefix|--config-env|--list-cmds|--attr-source) k=$((k + 2)) ;;
      -*) k=$((k + 1)) ;;
      *) break ;;
    esac
  done
  [ $k -lt $e ] && [ "${W[$k]}" = commit ] && [ "${WD[$k]}" = 0 ] || return 0
  k=$((k + 1))
  while [ $k -lt $e ]; do
    w=${W[$k]}; d=${WD[$k]}; k=$((k + 1))
    val=''; vdyn=0
    case $w in
      --) break ;;
      --message=*) val=${w#--message=}; vdyn=$d ;;
      --message) [ $k -lt $e ] || return 0; val=${W[$k]}; vdyn=${WD[$k]}; k=$((k + 1)) ;;
      --file=*) file=${w#--file=}; fdyn=$d; continue ;;
      --file) [ $k -lt $e ] || return 0; file=${W[$k]}; fdyn=${WD[$k]}; k=$((k + 1)); continue ;;
      --reuse-message=*|--reedit-message=*|--fixup=*|--squash=*) reuse=1; continue ;;
      --reuse-message|--reedit-message|--fixup|--squash) reuse=1; k=$((k + 1)); continue ;;
      --author|--date|--cleanup|--trailer|--template|--pathspec-from-file) k=$((k + 1)); continue ;;
      --*) continue ;;
      -?*)
        opts=${w#-}
        while [ -n "$opts" ]; do
          ch=${opts:0:1}; opts=${opts:1}
          case $ch in
            m|F|c|C|t)
              if [ -n "$opts" ]; then val=$opts; vdyn=$d
              else [ $k -lt $e ] || return 0; val=${W[$k]}; vdyn=${WD[$k]}; k=$((k + 1))
              fi
              opts=''
              case $ch in
                F) file=$val; fdyn=$vdyn; val='' ;;
                c|C) reuse=1; val='' ;;
                t) val='' ;;
                m) [ -n "$val" ] || [ $vdyn = 1 ] || val=' ' ;;
              esac
              [ "$ch" = m ] || continue 2 ;;
            u|S) opts='' ;;
          esac
        done
        [ -n "$val" ] || [ $vdyn = 1 ] || continue ;;
      *) continue ;;
    esac
    [ $vdyn = 1 ] && dyn=1
    if [ $nm -eq 0 ]; then msg=$val; else msg+=$'\n\n'$val; fi
    nm=$((nm + 1))
  done
  [ $reuse = 1 ] && return 0
  [ $dyn = 1 ] && return 0
  if [ $nm -eq 0 ]; then
    [ -n "$file" ] && [ $fdyn = 0 ] || return 0
    if [ "$file" = - ]; then
      [ -n "${SIN[$s]+x}" ] && [ "${SIND[$s]}" = 0 ] || return 0
      msg=${SIN[$s]}
    else
      case $file in /*|[A-Za-z]:*) ;; *) [ -n "$gitc" ] && file=$gitc/$file ;; esac
      [ -f "$file" ] || return 0
      msg=$(cat "$file")
    fi
  fi
  check_message "$msg" arg && return 0
  return 1
}

case ${1:-} in
  --file)
    reason=$(check_message "$(cat "$2")" editor) && { echo ok; exit 0; }
    echo "$reason" >&2
    echo "$help" >&2
    exit 1
    ;;
  --message)
    reason=$(check_message "$2" arg) && { echo ok; exit 0; }
    echo "$reason" >&2
    echo "$help" >&2
    exit 1
    ;;
esac

input=$(cat)
[ ${#input} -le 262144 ] || exit 0
case $input in *commit*) ;; *) exit 0 ;; esac
cmd=$(json_string_field "$input" command) || exit 0
case $cmd in *git*commit*) ;; *) exit 0 ;; esac
tool=$(json_string_field "$input" tool_name)
cwd=$(json_string_field "$input" cwd) && [ -d "$cwd" ] && cd "$cwd"
ps=0
[ "$tool" = PowerShell ] && ps=1
lex "$cmd" $ps || exit 0
reason=$(check_command) && exit 0
echo "Commit blocked: $reason" >&2
echo "$help" >&2
exit 2
