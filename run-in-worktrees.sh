#!/usr/bin/env bash
# Runs the tests in several git worktrees at the same time, the way several AI agents do. Works with the bash 3.2 of macOS.
#
#   ./run-in-worktrees.sh [-r rounds] [count] [branch]    3 rounds in 3 worktrees of the current commit by default
#
# The first round in a new worktree also creates its databases. The worktrees are kept for the next time.
set -euo pipefail

rounds=3
if [ "${1:-}" = -r ]; then
    rounds="$2"
    shift 2
fi
count="${1:-3}"
branch="${2:-HEAD}"

repository="$(cd "$(dirname "$0")" && pwd)"
commit="$(git -C "$repository" rev-parse --short "$branch^{commit}")"
directory="${WORKTREES_DIRECTORY:-$repository/../fast-dotnet-integration-tests-worktrees}/$commit"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export TESTINGPLATFORM_TELEMETRY_OPTOUT=1

for number in $(seq "$count"); do
    [ -d "$directory/$number" ] || git -C "$repository" worktree add --quiet --detach "$directory/$number" "$commit"
    echo "Building worktree $number"
    dotnet build "$directory/$number" --nologo --verbosity quiet
done

# Writes one line with the result. Perl measures the time because date has no fractions of a second on macOS.
run_tests() {
    local number="$1" log="$directory/$1.log" seconds
    seconds="$(perl -MTime::HiRes=clock_gettime,CLOCK_MONOTONIC -e '
        my $log = shift;
        my $start = clock_gettime(CLOCK_MONOTONIC);
        system("\"$ARGV[0]\" --progress off --no-ansi > \"$log\" 2>&1");
        printf "%.2f", clock_gettime(CLOCK_MONOTONIC) - $start;
    ' "$log" "$directory/$number/tests/TodoApi.Tests/bin/Debug/net11.0/TodoApi.Tests")"
    echo "  worktree $number: $seconds s, $(awk '$1 == "succeeded:" { print $2 }' "$log") passed, $(awk '$1 == "failed:" { print $2 }' "$log") failed"
}

for round in $(seq "$rounds"); do
    echo "Round $round"
    for number in $(seq "$count"); do
        run_tests "$number" &
    done
    wait
done
echo "The outputs of the last round are in $directory"
