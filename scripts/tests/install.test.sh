#!/usr/bin/env bash
# Checks are single-quoted on purpose: check() evals them after the vars are set.
# shellcheck disable=SC2016,SC2034
# Tests for scripts/install.sh and the installed scripts/agent-git.sh.
#
# Hermetic: a throwaway source repo with a local bare "origin", a fake dotnet
# that writes a stub AgentGit, and a temp install root. Nothing touches the
# real ~/.local/share/agentgit or the network.
#
# Run: scripts/tests/install.test.sh
set -u

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
T="$(mktemp -d "${TMPDIR:-/tmp}/agentgit-install-test.XXXXXX")"
trap 'rm -rf "$T"' EXIT

export GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1
export GIT_AUTHOR_NAME=test GIT_AUTHOR_EMAIL=test@example.invalid
export GIT_COMMITTER_NAME=test GIT_COMMITTER_EMAIL=test@example.invalid
export AGENT_GIT_WATCH_PR=false

pass=0 fail=0
ok()  { pass=$((pass + 1)); echo "ok   - $1"; }
bad() { fail=$((fail + 1)); echo "FAIL - $1"; }
check() { if eval "$2"; then ok "$1"; else bad "$1"; fi; }

# Fake dotnet: `publish ... -o DIR` writes a stub AgentGit that reports what it saw.
cat > "$T/dotnet" <<'EOF'
#!/usr/bin/env bash
out=""
while [ $# -gt 0 ]; do [ "$1" = "-o" ] && out=$2; shift; done
mkdir -p "$out"
cat > "$out/AgentGit" <<'STUB'
#!/usr/bin/env bash
echo "repo=$AGENT_GIT_REPO cwd=$(pwd -P) args=$*"
STUB
chmod +x "$out/AgentGit"
echo "published" >> "$(dirname "$0")/publish.log"
EOF
chmod +x "$T/dotnet"

# Source repo = copy of this checkout's scripts, committed on main, with an origin.
SRC="$T/src"; mkdir -p "$SRC/scripts" "$SRC/src/AgentGit"
cp "$HERE/install.sh" "$HERE/agent-git.sh" "$HERE/agent-comment.sh" "$SRC/scripts/"
echo '<Project/>' > "$SRC/src/AgentGit/AgentGit.csproj"
git -C "$SRC" init -q -b main && git -C "$SRC" add -A && git -C "$SRC" commit -q -m init
git init -q --bare "$T/origin.git"
git -C "$SRC" remote add origin "$T/origin.git" && git -C "$SRC" push -q origin main
# Local, untracked config the install must carry along.
echo '{"GitHubApp":{}}' > "$SRC/src/AgentGit/appsettings.json"
echo '# fnox' > "$SRC/fnox.toml"

ROOT="$T/root"
install() { AGENTGIT_HOME="$ROOT" DOTNET="$T/dotnet" "$SRC/scripts/install.sh" >"$T/out" 2>&1; }

# --- install from origin/main ---------------------------------------------
install; rc=$?
SHA=$(git -C "$SRC" rev-parse origin/main)
check "install exits 0" '[ $rc -eq 0 ]'
check "version dir named by origin/main sha" '[ -x "$ROOT/$SHA/AgentGit" ]'
check "current points at that version" '[ "$(readlink "$ROOT/current")" = "$SHA" ]'
check "wrapper installed next to binary" '[ -x "$ROOT/$SHA/agent-git.sh" ]'
check "comment wrapper installed next to binary" '[ -x "$ROOT/$SHA/agent-comment.sh" ]'
check "appsettings.json carried along" '[ -f "$ROOT/$SHA/appsettings.json" ]'
check "fnox.toml carried along" '[ -f "$ROOT/$SHA/fnox.toml" ]'
check "no worktree left behind" '[ "$(git -C "$SRC" worktree list | wc -l | tr -d " ")" = 1 ]'

# --- re-install of the same sha is a no-op ---------------------------------
install
check "same sha does not republish" '[ "$(wc -l < "$T/publish.log" | tr -d " ")" = 1 ]'

# --- builds origin/main, not the checked-out branch ------------------------
git -C "$SRC" switch -q -c feat/x && git -C "$SRC" commit -q --allow-empty -m wip
install
check "feature branch checkout does not change current" '[ "$(readlink "$ROOT/current")" = "$SHA" ]'

# --- a new commit on main installs a new version; old one kept for rollback -
git -C "$SRC" switch -q main && git -C "$SRC" commit -q --allow-empty -m next && git -C "$SRC" push -q origin main
install
SHA2=$(git -C "$SRC" rev-parse origin/main)
check "new main installs new version" '[ "$(readlink "$ROOT/current")" = "$SHA2" ]'
check "previous version kept" '[ -x "$ROOT/$SHA/AgentGit" ]'

# --- failed publish leaves current untouched --------------------------------
printf '#!/usr/bin/env bash\nexit 1\n' > "$T/dotnet-broken"; chmod +x "$T/dotnet-broken"
git -C "$SRC" commit -q --allow-empty -m broken && git -C "$SRC" push -q origin main
AGENTGIT_HOME="$ROOT" DOTNET="$T/dotnet-broken" "$SRC/scripts/install.sh" >"$T/out" 2>&1; rc=$?
check "failed publish exits non-zero" '[ $rc -ne 0 ]'
check "failed publish keeps current" '[ "$(readlink "$ROOT/current")" = "$SHA2" ]'

# --- installed wrapper runs its own binary, never rebuilds -----------------
REPO="$T/target"; git init -q "$REPO"
PATH_NO_FNOX="$T/nofnox"; mkdir -p "$PATH_NO_FNOX"
for t in bash git dirname pwd cat; do ln -s "$(command -v $t)" "$PATH_NO_FNOX/$t"; done
out=$(PATH="$PATH_NO_FNOX" "$ROOT/current/agent-git.sh" "$REPO" -m hi 2>&1)
check "wrapper passes repo and args to binary" '[[ "$out" == *"repo=$REPO"* && "$out" == *"args=-m hi"* ]]'
check "wrapper runs binary from its install dir" '[[ "$out" == *"cwd=$(cd "$ROOT/$SHA2" && pwd -P)"* ]]'

# --- wrapper run from the source checkout refuses (no binary there) --------
out=$(PATH="$PATH_NO_FNOX" "$ROOT/current/agent-comment.sh" "$REPO" 7 /tmp/body.md 2>&1); rc=$?
check "comment wrapper runs the binary" '[ "$rc" -eq 0 ]'
out=$(PATH="$PATH_NO_FNOX" "$ROOT/current/agent-comment.sh" "$REPO" 7 body.md 2>&1); rc=$?
check "comment wrapper refuses a relative file" '[ "$rc" -eq 64 ]'
out=$(PATH="$PATH_NO_FNOX" "$ROOT/current/agent-git.sh" "$REPO" --comment 7 /tmp/body.md 2>&1); rc=$?
check "commit wrapper refuses to comment" '[ "$rc" -eq 64 ]'

out=$(PATH="$PATH_NO_FNOX" "$SRC/scripts/agent-git.sh" "$REPO" -m hi 2>&1); rc=$?
check "uninstalled wrapper exits non-zero" '[ $rc -ne 0 ]'
check "uninstalled wrapper points at install.sh" '[[ "$out" == *"install.sh"* ]]'

# --- version dir is private to the user -----------------------------------
mode_of() { stat -c %a "$1" 2>/dev/null || stat -f %Lp "$1"; }  # GNU, then BSD/macOS
check "version dir is mode 700" '[ "$(mode_of "$ROOT/$SHA2")" = 700 ]'

# --- with fnox.toml installed, the wrapper runs the binary under fnox exec -
FNOX_PATH="$T/withfnox"; mkdir -p "$FNOX_PATH"
for t in bash git dirname pwd cat; do ln -s "$(command -v $t)" "$FNOX_PATH/$t"; done
{
    echo '#!/usr/bin/env bash'
    echo "echo \"fnox-cwd=\$(pwd -P)\" >> '$T/fnox.log'"
    echo '[ "$1" = exec ] && [ "$2" = -- ] && shift 2 && exec "$@"'
    echo 'exit 9'
} > "$FNOX_PATH/fnox"
chmod +x "$FNOX_PATH/fnox"
out=$(PATH="$FNOX_PATH" "$ROOT/current/agent-git.sh" "$REPO" -m hi 2>&1)
check "fnox exec wraps the binary" '[[ "$out" == *"args=-m hi"* ]] && [ -s "$T/fnox.log" ]'
check "fnox runs from the install dir" 'grep -q "fnox-cwd=$(cd "$ROOT/$SHA2" && pwd -P)" "$T/fnox.log"'

echo "# $pass passed, $fail failed"
[ "$fail" -eq 0 ]
