#!/usr/bin/env bash
# Builds and measures the stages. Works with the bash 3.2 of macOS.
#
#   ./measure.sh build [stage...]        creates the missing worktrees of the stages and builds them
#   ./measure.sh [-n runs] [stage...]    measures the built stages (all of them by default)
#
# A stage is the name of a branch without "stage/", for example 03-database-pool.
set -euo pipefail

repository="$(cd "$(dirname "$0")" && pwd)"
stages_directory="${STAGES_DIRECTORY:-$repository/../fast-dotnet-integration-tests-stages}"
all_stages="00-baseline 01-parallel 02-respawn 03-database-pool 04-delete 05-database-tweaks 06-dotnet-tweaks 07-minimal-api 08-shared-host 09-database-lock"
single_test="FullyQualifiedName=TodoApi.Tests.ItemTests.CompletedItemKnowsWhenItWasCompleted"

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export TESTINGPLATFORM_TELEMETRY_OPTOUT=1

fail() {
    echo "ERROR: $*" >&2
    exit 1
}

build() {
    local stage directory
    for stage in "$@"; do
        directory="$stages_directory/$stage"
        [ -d "$directory" ] || git -C "$repository" worktree add "$directory" "stage/$stage"
        echo "Building $stage"
        dotnet build "$directory" --nologo --verbosity quiet
    done
}

# Runs the tests of a stage once and checks that they passed. Sets $seconds (wall-clock time of the process) and
# $test_count. Perl measures the time because date has no fractions of a second on macOS.
run_tests() {
    local stage="$1" kind="$2" executable log time_file
    executable="$stages_directory/$stage/tests/TodoApi.Tests/bin/Debug/net11.0/TodoApi.Tests"
    [ -x "$executable" ] || fail "$stage is not built, run ./measure.sh build $stage"
    log="$results/$stage-$kind.log"
    time_file="$results/time"
    set -- "$executable" --progress off --no-ansi
    [ "$kind" = all ] || set -- "$@" --filter "$single_test"

    perl -MTime::HiRes=clock_gettime,CLOCK_MONOTONIC -e '
        my $time_file = shift;
        my $start = clock_gettime(CLOCK_MONOTONIC);
        my $status = system(@ARGV);
        my $seconds = clock_gettime(CLOCK_MONOTONIC) - $start;
        open(my $file, ">", $time_file) or die $!;
        printf $file "%.3f\n", $seconds;
        exit($status == 0 ? 0 : 1);
    ' "$time_file" "$@" > "$log" 2>&1 || fail "tests of $stage failed, see $log"

    seconds="$(cat "$time_file")"
    test_count="$(awk '$1 == "total:" { print $2 }' "$log")"
    [ "$(awk '$1 == "succeeded:" { print $2 }' "$log")" = "$test_count" ] || fail "not all tests of $stage passed, see $log"
}

median() {
    sort -n | awk '{ values[NR] = $1 } END { print NR % 2 ? values[(NR + 1) / 2] : (values[NR / 2] + values[NR / 2 + 1]) / 2 }'
}

measure() {
    local stage kind run expected_count
    local expected_all=""
    results="$repository/results/$(date +%Y-%m-%d-%H%M%S)"
    mkdir -p "$results"
    echo "stage,tests,run,seconds" > "$results/runs.csv"
    echo "stage,single_test_median_seconds,all_tests_median_seconds" > "$results/medians.csv"

    for stage in "$@"; do
        for kind in single all; do
            run_tests "$stage" "$kind" # warm-up
            if [ "$kind" = single ]; then
                expected_count=1
            else
                expected_all="${expected_all:-$test_count}"
                expected_count="$expected_all"
            fi

            run=0
            while :; do
                [ "$test_count" = "$expected_count" ] || fail "$stage ran $test_count tests instead of $expected_count"
                [ "$run" -lt "$runs" ] || break
                run=$((run + 1))
                run_tests "$stage" "$kind"
                echo "$stage,$kind,$run,$seconds" >> "$results/runs.csv"
                echo "$stage, $kind, run $run: $seconds s"
            done
        done
        echo "$stage,$(awk -F, -v s="$stage" '$1 == s && $2 == "single" { print $4 }' "$results/runs.csv" | median),$(
            awk -F, -v s="$stage" '$1 == s && $2 == "all" { print $4 }' "$results/runs.csv" | median)" >> "$results/medians.csv"
    done

    echo
    echo "Medians of $runs runs, $expected_all tests:"
    echo
    awk -F, 'NR == 1 { printf "%-20s %14s %14s\n", "stage", "one test [s]", "all tests [s]"; next }
        { printf "%-20s %14.2f %14.2f\n", $1, $2, $3 }' "$results/medians.csv"
    echo
    echo "Results are in $results"
}

command=measure
runs=5
if [ "${1:-}" = build ]; then
    command=build
    shift
elif [ "${1:-}" = -n ]; then
    runs="${2:-}"
    case "$runs" in '' | *[!0-9]* | 0) fail "-n needs a positive number" ;; esac
    shift 2
fi
[ $# -gt 0 ] || set -- $all_stages
for stage in "$@"; do
    case " $all_stages " in *" $stage "*) ;; *) fail "unknown stage or option $stage" ;; esac
done
"$command" "$@"
