#!/usr/bin/env bash
# Comments on an issue or PR as the bot. scripts/install.sh copies this next to the
# binary, like agent-git.sh. The repo is the directory's origin remote.
#
# Usage: agent-comment.sh <repo-directory> <issue-or-PR-number> <absolute path of the text file>
# The last log line is the comment's address.
set -euo pipefail

BIN_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

if [[ $# -ne 3 || "$3" != /* ]]; then
    echo "Usage: agent-comment.sh <repo-directory> <number> <absolute path of the text file>" >&2
    exit 64
fi
if [[ ! -x "${BIN_DIR}/AgentGit" ]]; then
    echo "Error: no AgentGit binary in ${BIN_DIR}. Install one with scripts/install.sh" >&2
    exit 1
fi
if [[ ! -e "$1/.git" ]]; then
    echo "Error: Not a git repository: $1" >&2
    exit 1
fi

AGENT_GIT_REPO="$(cd "$1" && pwd)"
export AGENT_GIT_REPO
cd "$BIN_DIR"
if [[ -f fnox.toml ]] && command -v fnox &> /dev/null; then
    exec fnox exec -- ./AgentGit --comment "$2" "$3"
fi
exec ./AgentGit --comment "$2" "$3"
