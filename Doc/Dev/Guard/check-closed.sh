#!/usr/bin/env bash
# Checks that a task is properly closed.
#
#   Doc/Dev/Guard/check-closed.sh NN-8 [--no-build]
#
# Checks:
#   1. Everything in check-docs.sh.
#   2. The task is gone from the backlog: no task file, no link in the backlog README.
#   3. Documentation: every document listed in the task's "## Documentation" section
#      exists and has a row for the task in its history table ("| NN-8 | ... |").
#      The list is read from the last committed version of the task file, so it works
#      after the file is deleted. A task that never had a backlog file must have a
#      history row in at least one document under Doc/.
#   4. dotnet build with 0 errors and dotnet test (skipped with --no-build).
#
# Exit code: 0 when everything passes, 1 otherwise, 2 for wrong usage.

set -u

usage() { echo "Usage: $0 NN-<number> [--no-build]" >&2; exit 2; }

ID=""
BUILD=1
for a in "$@"; do
    case "$a" in
        --no-build) BUILD=0 ;;
        NN-[0-9]*)  ID="$a" ;;
        *)          usage ;;
    esac
done
[[ "$ID" =~ ^NN-[0-9]+$ ]] || usage

ROOT="$(git rev-parse --show-toplevel 2>/dev/null)" || { echo "Not inside a Git repository." >&2; exit 2; }
cd "$ROOT" || exit 2

BACKLOG="Doc/Dev/Backlog"
HISTORY_ROW="^\|[[:space:]]*$ID[[:space:]]*\|"    # a history table row: | NN-8 | ... |
errors=0

fail() { echo "  FAIL  $*"; errors=$((errors + 1)); }
warn() { echo "  warn  $*"; }
ok()   { echo "  ok    $*"; }

echo "Closing $ID"
echo

# ---------------------------------------------------------------- 1. general checks
"$(dirname "$0")/check-docs.sh" || errors=$((errors + 1))
echo

# ---------------------------------------------------------------- 2. gone from the backlog
echo "Backlog"
left="$(ls "$BACKLOG/$ID-"*.md 2>/dev/null)"
[ -z "$left" ] || fail "the task file is still in the backlog: $left"
grep '^|' "$BACKLOG/README.md" | grep -q "](${ID}-" \
    && fail "the backlog README still lists $ID in its priority table"
[ -z "$left" ] && ok "$ID is not in the backlog"

# ---------------------------------------------------------------- 3. documentation
echo "Documentation"

# the task file as last committed: in HEAD, or in the parent of the commit that deleted it
task_path="$(git log --format= --name-only -- "$BACKLOG/$ID-*.md" | grep . | head -n 1)"
task_text=""
if [ -n "$task_path" ]; then
    if git cat-file -e "HEAD:$task_path" 2>/dev/null; then
        task_text="$(git show "HEAD:$task_path")"
    else
        deleted_in="$(git log -1 --format=%H -- "$task_path")"
        task_text="$(git show "$deleted_in^:$task_path" 2>/dev/null)"
    fi
fi

if [ -n "$task_text" ]; then
    docs="$(echo "$task_text" | perl -ne '
        $in = 1, next if /^## Documentation\s*$/;
        $in = 0 if /^## /;
        print "$1\n" while $in && /(Doc\/[^`\s)]+)/g;' | sort -u)"

    if [ -z "$docs" ]; then
        warn "the task's Documentation section lists no documents"
    fi
    for d in $docs; do
        if [ ! -e "$d" ]; then
            fail "$d is listed in the task but does not exist"
        elif [[ "$d" == *.md ]] && ! grep -Eq "$HISTORY_ROW" "$d"; then
            fail "$d has no row for $ID in its history table"
        else
            ok "$d"
        fi
    done
else
    warn "$ID never had a committed backlog file; looking for documents with a history row for it"
    found="$(grep -rlE "$HISTORY_ROW" Doc --include='*.md' 2>/dev/null | grep -v "^$BACKLOG/" | sort)"
    if [ -n "$found" ]; then
        while read -r f; do ok "$f"; done <<< "$found"
    else
        fail "no document under Doc/ has a history row for $ID"
    fi
fi

# ---------------------------------------------------------------- 4. build and tests
echo "Build and tests"
if [ "$BUILD" -eq 1 ]; then
    if out="$(dotnet build 2>&1)" && echo "$out" | grep -q " 0 Error(s)"; then
        ok "dotnet build: $(echo "$out" | grep -E 'Warning\(s\)' | tail -n 1 | xargs), 0 errors"
    else
        echo "$out" | grep -E " error |Error\(s\)" | sort -u | head -n 20
        fail "dotnet build failed"
    fi
    if out="$(dotnet test --no-build 2>&1)"; then
        ok "dotnet test: $(echo "$out" | grep -oE 'Failed: *[0-9]+, Passed: *[0-9]+, Skipped: *[0-9]+' | tail -n 1)"
    else
        echo "$out" | grep -E "Failed |Failed!|error" | head -n 20
        fail "dotnet test failed"
    fi
else
    echo "  skip  --no-build"
fi

# ---------------------------------------------------------------- result
echo
if [ "$errors" -eq 0 ]; then
    echo "check-closed: $ID is properly closed"
    exit 0
fi
echo "check-closed: $errors problem(s) closing $ID"
exit 1
