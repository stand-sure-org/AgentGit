# AGENTS.md

Instructions for any coding agent working in this repo (Claude, Gemini, Codex, …).
`CLAUDE.md` has the full detail; these are the rules that matter most.

## This repo is live infrastructure

Every agent on this machine commits and pushes through the binary built from
this repo. A broken install breaks all of them at once.

- **After a PR merges to `main`, run `scripts/install.sh`.** Nothing rebuilds
  automatically. It builds `origin/main` into `~/.local/share/agentgit/<sha>/`
  and moves `~/.local/share/agentgit/current` to it. Re-running for an
  installed sha does nothing.
- **Never edit the installed files or `~/.claude/hooks/*` in place** to try
  something out. Change this repo, open a PR, merge, install.
- Checking out a branch here is safe: the installed binary does not change.
- Roll back with `ln -sfn <older-sha> ~/.local/share/agentgit/current`.

## Build and test

```bash
dotnet build AgentGit.slnx
dotnet test AgentGit.slnx
scripts/tests/install.test.sh
```

The SDK is pinned in `global.json` (10.0.405). If `packages.lock.json` changes
after a build, you are on a different SDK — don't commit that churn.

## Committing

Commit with `~/.claude/hooks/agent-git-guarded.sh --no-gpg-sign -F <msgfile>`
from inside the repo (or pass the repo path first). It refuses the default
branch, so work on a feature branch. Pushes open a draft PR automatically
(`auto-pr.yaml`); the automated review skips drafts, so run `gh pr ready <n>`.
