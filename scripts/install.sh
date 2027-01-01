#!/usr/bin/env bash
# Install the AgentGit binary that agents commit with: ~/.claude/hooks/agent-git-guarded.sh
# execs AGENT_GIT from agent-git-policy.sh, which is $AGENTGIT_HOME/current/agent-git.sh.
#
# Builds origin/main (never the checked-out branch) in a throwaway worktree and
# installs it as $AGENTGIT_HOME/<sha>/, then points $AGENTGIT_HOME/current at it.
# Each version dir is self-contained: AgentGit, agent-git.sh, and copies of the
# local (untracked) appsettings.json and fnox.toml from this checkout.
#
# Re-running for an already-installed sha is a no-op. A failed build leaves
# `current` untouched. Old versions are kept; roll back with
#   ln -sfn <older-sha> "$AGENTGIT_HOME/current"
#
# Usage: scripts/install.sh
# Env:   AGENTGIT_HOME  install root   (default ~/.local/share/agentgit)
#        DOTNET         dotnet command (default dotnet)
set -euo pipefail

REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
ROOT="${AGENTGIT_HOME:-$HOME/.local/share/agentgit}"
DOTNET="${DOTNET:-dotnet}"

git -C "$REPO" fetch -q origin main
SHA="$(git -C "$REPO" rev-parse origin/main)"

if [[ -x "$ROOT/$SHA/AgentGit" && "$(readlink "$ROOT/current" 2>/dev/null)" == "$SHA" ]]; then
    echo "agentgit: $SHA already installed and current"
    exit 0
fi

mkdir -p "$ROOT"
WORK="$(mktemp -d "${TMPDIR:-/tmp}/agentgit-build.XXXXXX")"
STAGE="$ROOT/.stage-$SHA-$$"
cleanup() {
    git -C "$REPO" worktree remove --force "$WORK/src" 2>/dev/null || true
    rm -rf "$WORK" "$STAGE"
}
trap cleanup EXIT

git -C "$REPO" worktree add -q --detach "$WORK/src" "$SHA"

echo "agentgit: publishing $SHA"
"$DOTNET" publish "$WORK/src/src/AgentGit/AgentGit.csproj" -c Release -o "$STAGE" --nologo

[[ -x "$STAGE/AgentGit" ]] || { echo "agentgit: publish produced no AgentGit binary" >&2; exit 1; }
chmod 700 "$STAGE"

install -m 0755 "$WORK/src/scripts/agent-git.sh" "$STAGE/agent-git.sh"
install -m 0755 "$WORK/src/scripts/agent-comment.sh" "$STAGE/agent-comment.sh"
for f in src/AgentGit/appsettings.json fnox.toml; do
    if [[ -f "$REPO/$f" ]]; then
        install -m 0600 "$REPO/$f" "$STAGE/$(basename "$f")"
    fi
done

rm -rf "${ROOT:?}/$SHA"
mv "$STAGE" "$ROOT/$SHA"
ln -sfn "$SHA" "$ROOT/current"
echo "agentgit: installed $SHA -> $ROOT/current"
