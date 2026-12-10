#!/usr/bin/env bash
# Checks the backlog and the documentation. Safe to run at any time.
#
#   Doc/Dev/Guard/check-docs.sh
#
# Checks:
#   1. Backlog: file names, even and unique task numbers, title line, required sections.
#   2. Backlog README: its priority table lists exactly the task files.
#   3. Links: relative links in Markdown documents point to existing files.
#   4. English only: no Cyrillic text in any file of the repository.
#   5. markdownlint, if it is installed.
#
# Exit code: 0 when everything passes, 1 otherwise.

set -u

ROOT="$(git rev-parse --show-toplevel 2>/dev/null)" || { echo "Not inside a Git repository." >&2; exit 2; }
cd "$ROOT" || exit 2

BACKLOG="Doc/Dev/Backlog"
REQUIRED_SECTIONS=("Goal" "Why" "Scope" "Out of scope" "Open questions" "Done when" "Documentation")
errors=0

fail() { echo "  FAIL  $*"; errors=$((errors + 1)); }
ok()   { echo "  ok    $*"; }

# ---------------------------------------------------------------- 1. backlog files
echo "Backlog tasks"
task_ids=""
for f in "$BACKLOG"/*.md; do
    [ -e "$f" ] || continue
    name="$(basename "$f")"
    [ "$name" = "README.md" ] && continue

    if [[ ! "$name" =~ ^NN-([0-9]+)-[a-z0-9-]+\.md$ ]]; then
        fail "$f: the name must be NN-<number>-<slug>.md (lower-case slug)"
        continue
    fi
    num="${BASH_REMATCH[1]}"
    id="NN-$num"
    task_ids="$task_ids $id"

    [ $((num % 2)) -eq 0 ] || fail "$f: task numbers are even, $id is odd (odd numbers are merge requests)"
    head -n 1 "$f" | grep -q "^# $id: ." || fail "$f: the first line must be '# $id: <title>'"
    for s in "${REQUIRED_SECTIONS[@]}"; do
        grep -qx "## $s" "$f" || fail "$f: missing section '## $s'"
    done
done

dups="$(echo "$task_ids" | tr ' ' '\n' | grep . | sort | uniq -d)"
[ -z "$dups" ] || fail "duplicate task numbers: $(echo $dups)"
count="$(echo "$task_ids" | wc -w | tr -d ' ')"
ok "$count task file(s) checked"

# ---------------------------------------------------------------- 2. backlog README table
echo "Backlog README"
readme="$BACKLOG/README.md"
if [ ! -f "$readme" ]; then
    fail "$readme is missing"
else
    # task files linked from table rows
    linked="$(grep '^|' "$readme" | grep -o '](NN-[0-9]*-[a-z0-9-]*\.md)' | sed 's/^](//; s/)$//' | sort -u)"
    for l in $linked; do
        [ -f "$BACKLOG/$l" ] || fail "$readme links $l, but there is no such task file"
    done
    for id in $task_ids; do
        f="$(ls "$BACKLOG/$id-"*.md 2>/dev/null | head -n 1)"
        echo "$linked" | grep -qx "$(basename "$f")" || fail "$f is not in the priority table of $readme"
    done
    ok "priority table matches the task files"
fi

# ---------------------------------------------------------------- 3. relative links
echo "Links"
md_files="$( (git ls-files '*.md'; git ls-files --others --exclude-standard '*.md') | sort -u)"
broken="$(echo "$md_files" | while read -r f; do [ -f "$f" ] && echo "$f"; done | perl -e '
    use strict; use warnings;
    use File::Basename qw(dirname);
    while (my $file = <STDIN>) {
        chomp $file;
        open(my $fh, "<", $file) or next;
        my $fence = 0;
        while (my $line = <$fh>) {
            if ($line =~ /^\s*```/) { $fence = !$fence; next; }
            next if $fence;
            $line =~ s/`[^`]*`//g;                       # ignore inline code
            while ($line =~ /\]\(([^)\s]+)\)/g) {
                my $target = $1;
                next if $target =~ m{^(https?:|mailto:|#)};
                $target =~ s/#.*$//;
                next if $target eq "";
                my $path = dirname($file) . "/" . $target;
                print "$file:$.: $1\n" unless -e $path;
            }
        }
        close $fh;
    }')"
if [ -n "$broken" ]; then
    while read -r b; do fail "broken link $b"; done <<< "$broken"
else
    ok "$(echo "$md_files" | grep -c .) Markdown file(s), all relative links resolve"
fi

# ---------------------------------------------------------------- 4. English only
echo "English only"
cyr="$( (git ls-files; git ls-files --others --exclude-standard) | sort -u | while read -r f; do [ -f "$f" ] && echo "$f"; done | perl -CSD -e '
    use strict; use warnings;
    while (my $file = <STDIN>) {
        chomp $file;
        next if -B $file;                                # skip binary files
        open(my $fh, "<:encoding(UTF-8)", $file) or next;
        while (my $line = <$fh>) {
            if ($line =~ /\p{Cyrillic}/) {
                chomp $line;
                print "$file:$.: ", substr($line, 0, 100), "\n";
            }
        }
        close $fh;
    }' 2>/dev/null)"
if [ -n "$cyr" ]; then
    while read -r c; do fail "Cyrillic text: $c"; done <<< "$cyr"
else
    ok "no Cyrillic text in the repository"
fi

# ---------------------------------------------------------------- 5. markdownlint (optional)
echo "markdownlint"
if command -v markdownlint >/dev/null 2>&1; then
    # MD013 (line length) is off: long lines are fine in tables and prose.
    if echo "$md_files" | xargs markdownlint --disable MD013 --; then
        ok "markdownlint passed"
    else
        fail "markdownlint reported problems (see above)"
    fi
else
    echo "  skip  markdownlint is not installed (npm install -g markdownlint-cli)"
fi

# ---------------------------------------------------------------- result
echo
if [ "$errors" -eq 0 ]; then
    echo "check-docs: all checks passed"
    exit 0
fi
echo "check-docs: $errors problem(s)"
exit 1
