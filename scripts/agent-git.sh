#!/usr/bin/env bash
# Runtime wrapper for the installed AgentGit binary. scripts/install.sh copies it
# next to the binary in ~/.local/share/agentgit/<sha>/; it never builds anything.
# Run from the source checkout it refuses, since no binary lives there.

set -e

BIN_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

if [[ ! -x "${BIN_DIR}/AgentGit" ]]; then
    echo "Error: no AgentGit binary in ${BIN_DIR}. Install one with scripts/install.sh" >&2
    exit 1
fi

repo_dir="$1"
shift

if [[ -z "$repo_dir" ]]; then
    echo "Usage: agent-git.sh <repo-directory> [git commit args...]"
    echo "Example: agent-git.sh /path/to/repo -m \"my commit message\""
    exit 1
fi

if [[ ! -e "$repo_dir/.git" ]]; then
    echo "Error: Not a git repository: $repo_dir"
    exit 1
fi

# Commenting has its own script, so trusting this one covers commits only
if [[ "${1:-}" == "--comment" ]]; then
    echo "Error: use agent-comment.sh to comment" >&2
    exit 64
fi

export AGENT_GIT_REPO="$repo_dir"

pushd "${BIN_DIR}" > /dev/null
if [[ -f "${BIN_DIR}/fnox.toml" ]] && command -v fnox &> /dev/null; then
    fnox exec -- ./AgentGit "$@"
else
    ./AgentGit "$@"
fi
popd > /dev/null

# After successful push, check for an open PR (default: on, set AGENT_GIT_WATCH_PR=false to skip)
if [[ "${AGENT_GIT_WATCH_PR:-true}" != "false" ]]; then
    pushd "$repo_dir" > /dev/null
    pr_num=$(gh pr view --json number --jq '.number' 2>/dev/null || echo "")
    if [[ -n "$pr_num" ]]; then
        repo=$(gh repo view --json nameWithOwner --jq '.nameWithOwner' 2>/dev/null || echo "")
        if [[ -n "$repo" ]]; then
            cat <<WATCH_EOF
{"event":"watch_request","repo":"$repo","pr":"$pr_num","action":"To monitor this PR for CI and reviews, run ~/.local/bin/repokeel pr watch $pr_num --repo $repo"}
WATCH_EOF
        fi
    fi
    popd > /dev/null
fi
