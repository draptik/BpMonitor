#!/usr/bin/env bash
# PreToolUse hook for Bash(git *) / Bash(gh *): backstop that hard-blocks Claude attribution/session links from reaching a commit or PR.
set -euo pipefail

input=$(cat)
cmd=$(printf '%s' "$input" | jq -r '.tool_input.command // ""')

deny() {
  jq -n --arg reason "$1" '{hookSpecificOutput:{hookEventName:"PreToolUse",permissionDecision:"deny",permissionDecisionReason:$reason}}'
  exit 0
}

case "$cmd" in
  *"git commit"*)
    if grep -qi "co-authored-by" <<< "$cmd"; then
      deny "git-workflow skill: NEVER add a Co-Authored-By trailer to commits — no Claude attribution, no exceptions."
    fi
    if grep -qi "claude-session" <<< "$cmd"; then
      deny "git-workflow skill: NEVER add a Claude-Session trailer/link to commits — no session IDs, no exceptions."
    fi
    ;;
  *"gh pr create"*|*"gh pr edit"*)
    body=""
    if grep -qi -- "--body-file" <<< "$cmd"; then
      body_file=$(printf '%s' "$cmd" | grep -oP -- '--body-file[= ]\K\S+' || true)
      if [ -n "$body_file" ] && [ -f "$body_file" ]; then
        body=$(cat "$body_file")
      fi
    fi
    combined="$cmd
$body"
    if ! reason=$(printf '%s' "$combined" | "$(dirname "$0")/../../scripts/check-pr-body.sh" 2>&1); then
      deny "git-workflow skill: $reason"
    fi
    ;;
esac
