# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

> **Live infrastructure:** every agent on this machine commits through the binary built here. After a merge to `main`, run `scripts/install.sh`. The agent-neutral rules are in `AGENTS.md`.

## What This Is

AgentGit is a .NET 10 Native AOT console app that gives AI agents bot identity when committing and pushing to GitHub repositories. It authenticates via the `stand-sure-ai` GitHub App using JWT → installation token flow.

## Build & Publish

```bash
# Build
dotnet build AgentGit.slnx

# Run tests
dotnet test AgentGit.slnx

# Install the binary agents run (builds origin/main, never the checked-out branch)
scripts/install.sh

# Install script tests (hermetic: fake dotnet, temp install root)
scripts/tests/install.test.sh
```

`scripts/install.sh` publishes `origin/main` in a throwaway worktree into
`~/.local/share/agentgit/<sha>/` and points `~/.local/share/agentgit/current`
at it. Each version dir holds `AgentGit`, `agent-git.sh`, and copies of the
local `src/AgentGit/appsettings.json` and `fnox.toml`. **Run it after every
merge to main** — nothing rebuilds automatically. Roll back with
`ln -sfn <older-sha> ~/.local/share/agentgit/current`.

The guarded hook (`~/.claude/hooks/agent-git-policy.sh`, `AGENT_GIT=`) runs
`~/.local/share/agentgit/current/agent-git.sh`, so checking out a branch here
never changes what agents commit with.

Uses the XML-based `.slnx` solution format (not `.sln`). Produces an ~8MB native arm64 binary.

## Usage

Agents don't call the binary directly. Use the wrapper script:

```bash
# Direct usage (the installed wrapper)
~/.local/share/agentgit/current/agent-git.sh /path/to/repo -m "commit message"
~/.local/share/agentgit/current/agent-git.sh /path/to/repo -am "stage and commit"
~/.local/share/agentgit/current/agent-git.sh /path/to/repo --allow-empty -m "empty commit"
```

All args after the repo path pass through to `git commit` unchanged.

**A Claude Code hook intercepts `git commit` globally** and rewrites it to use agent-git. Agents don't need to know about this tool — plain `git commit` just works with bot identity.

To comment on an issue or PR as the bot: `~/.local/share/agentgit/current/agent-comment.sh /path/to/repo 23 /absolute/path/comment.md`.

## Agent Workflow Chains

### Commit → Push → Watch

```
git add <files>
git commit -m "message"          # hook rewrites to agent-git
                                  # agent-git: commit (bot identity) → push (installation token)
                                  # wrapper emits: {"event":"watch_request","repo":"owner/repo","pr":"123"}
                                  # (if a PR exists for the current branch)
```

The watch_request JSON is emitted to stdout by default. Set `AGENT_GIT_WATCH_PR=false` to suppress.

### Commit → Push → Auto-PR (repos using Oui-DELIVER)

Repos with `.github/workflows/auto-pr.yml` automatically create a PR when a branch is pushed. No `gh pr create` needed — just push and the watch_request will fire on the next commit once the PR exists.

### Commit → Push → Create PR → Watch

For repos without auto-PR (like `stand-sure` personal repos):

```
git add <files>
git commit -m "message"          # agent-git handles commit + push
gh pr create --title "..." ...   # agent creates PR separately
repokeel pr watch <PR#>          # agent starts monitoring CI/reviews
```

### Environment Variables

| Variable | Default | Purpose |
|----------|---------|---------|
| `AGENT_GIT_REPO` | `$(pwd)` | Target repository path |
| `AGENT_GIT_WATCH_PR` | `true` | Emit watch_request JSON after push if PR exists |

## Dependencies

- **Microsoft.Extensions.Hosting** — Generic Host for config/DI
- **Microsoft.Extensions.Http** — HttpClient factory for GitHub API calls

No Octokit. All JSON uses source-generated `JsonSerializerContext` for AOT compatibility.

## Configuration

Settings via `src/AgentGit/appsettings.json` or environment variables (`GitHubApp__*`):

| Setting | Env Var | Purpose |
|---------|---------|---------|
| `GitHubApp:ClientId` | `GitHubApp__ClientId` | GitHub App Client ID (JWT issuer) |
| `GitHubApp:AppId` | `GitHubApp__AppId` | GitHub App ID (for bot email format) |
| `GitHubApp:PrivateKeyPath` | `GitHubApp__PrivateKeyPath` | Path to `.pem` private key file |
| `GitHubApp:AgentName` | `GitHubApp__AgentName` | Bot name (used in commit identity) |

`appsettings.json` is gitignored. Use `fnox exec` or env vars for secret management. Installation ID is resolved dynamically from the target repo's remote.

## Architecture

Native AOT binary with single-responsibility internal classes:

| Class | Responsibility |
|-------|---------------|
| `Program.cs` | DI wiring + orchestration (thin) |
| `JwtGenerator` | RSA JWT creation with source-gen JSON |
| `RemoteUrlParser` | Parse owner/repo from git remote URL |
| `GitHubAppAuthenticator` / `IGitHubAppAuthenticator` | Installation lookup + token exchange via HttpClient |
| `GitProcessRunner` / `IGitProcessRunner` | Git commit, push, branch, remote operations |
| `PrivateKeyValidator` | File existence + Unix permission checks |
| `AskPassScriptManager` | Cross-platform askpass script lifecycle |
| `LoggerMessages` | LoggerMessage source generator for structured logging |
| `GitHubAppSettings` | IOptions<T> configuration model |

**Flow:**
1. Load config via Generic Host + `IOptions<GitHubAppSettings>`
2. Validate private key permissions (`PrivateKeyValidator`)
3. Parse `owner/repo` from git remote (`RemoteUrlParser`)
4. Generate JWT (`JwtGenerator`) and exchange for installation token (`GitHubAppAuthenticator`)
5. `git commit` with bot identity env vars (`GitProcessRunner`)
6. `git push` via `GIT_ASKPASS` — token never in CLI args or `ps aux` (`GitProcessRunner`)

Bot identity format: `{agentName}[bot]` / `{botUserId}+{agentName}[bot]@users.noreply.github.com`.
`botUserId` is the bot account's GitHub user id (looked up via `GET /users/{agentName}[bot]`,
or set `GitHubApp:BotUserId` to skip the lookup) — **not** the App id. With the App id,
GitHub attributes the commit to no account and rulesets that require attributed
changes block the PR.

## Hook Integration

The hooks live in `~/.claude/hooks` (repo `stand-sure-org/claude-hooks`):

| File | Role |
|------|------|
| `agent-git-intercept.sh` | `PreToolUse:Bash` hook. Rewrites `git commit` (standalone or chained) to `agent-git-guarded.sh` for allow-listed repo owners; blocks deny-listed owners; leaves others as plain local commits. Advisory only — it sees command text, not the real cwd. |
| `agent-git-guarded.sh` | Run-time guard. Resolves the real repo, re-checks the owner policy, refuses the default branch, detached HEAD and `--no-verify`, then execs `AGENT_GIT`. Agents may call it directly: `agent-git-guarded.sh --no-gpg-sign -F msgfile`. |
| `agent-git-policy.sh` | Allow/deny lists and `AGENT_GIT`, the absolute path of the installed wrapper: `~/.local/share/agentgit/current/agent-git.sh`. |

So the chain is: `git commit` → intercept → `agent-git-guarded.sh` → installed `agent-git.sh` → `AgentGit` binary (commit + push).

**Never edit files under `~/.local/share/agentgit/` or the hooks in place** to test a change: every agent on the machine commits through them. Change this repo, merge, then run `scripts/install.sh`.
