#!/usr/bin/env bash
# Four bounded runs: Sigma/monitor as desktop user; only perf recording/report as root. MIT.
set -euo pipefail
if [[ ${EUID} -ne 0 || ! ${SUDO_UID:-} =~ ^[0-9]+$ || ${SUDO_UID} -eq 0 || ! ${SUDO_GID:-} =~ ^[0-9]+$ ]]; then
    echo 'Run with sudo from the measurement desktop account.' >&2
    exit 2
fi
campaign_root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
prepared_name=${1:-prepared}
if [[ ! $prepared_name =~ ^prepared([-a-zA-Z0-9]*)$ ]]; then
    echo 'Expected a prepared directory name inside this task folder.' >&2
    exit 2
fi
prepared_root=$campaign_root/$prepared_name
test -f "$prepared_root/gate-result.json"
test -f "$campaign_root/run-perf-sched-bench.py"
test -f "$campaign_root/linux-monitor-abba.py"
test -f "$campaign_root/perf-sched-record-statistics.py"
campaign_user=$(getent passwd "$SUDO_UID" | cut -d: -f1)
test -n "$campaign_user"
campaign=$(mktemp -d "$campaign_root/campaign-XXXXXX")
chown "$SUDO_UID:$SUDO_GID" "$campaign"
restore_result_owner() {
    find "$campaign" -maxdepth 2 -type f -user root -exec chown --no-dereference "$SUDO_UID:$SUDO_GID" {} +
}
trap restore_result_owner EXIT
printf '%s\n' "$campaign"
run_index=0
for run_condition in A B B A; do
    run_index=$((run_index+1))
    run_label=$run_index-$run_condition
    printf 'Starting %s (600 frames)\n' "$run_label"
    if [[ $run_condition == B ]]; then
        /usr/bin/timeout --signal=INT --kill-after=3s 65s \
            /usr/bin/perf sched record -a --clockid mono -m 256 -o "$campaign/$run_label.perf.data" -- \
            /usr/sbin/runuser -u "$campaign_user" -- /usr/bin/python3 "$campaign_root/run-perf-sched-bench.py" \
            --prepared "$prepared_root" --output "$campaign/$run_label" --condition "$run_condition" \
            >"$campaign/$run_label.stdout" 2>"$campaign/$run_label.stderr"
    else
        /usr/bin/timeout --signal=INT --kill-after=3s 65s \
            /usr/sbin/runuser -u "$campaign_user" -- /usr/bin/python3 "$campaign_root/run-perf-sched-bench.py" \
            --prepared "$prepared_root" --output "$campaign/$run_label" --condition "$run_condition" \
            >"$campaign/$run_label.stdout" 2>"$campaign/$run_label.stderr"
    fi
    printf 'Completed %s (details in run-result.json)\n' "$run_label"
done
# Report work runs after all four measured workloads and their audio devices end.
for run_label in 2-B 3-B; do
    reports=$campaign/$run_label-perf
    mkdir "$reports"
    chown "$SUDO_UID:$SUDO_GID" "$reports"
    /usr/bin/perf script -i "$campaign/$run_label.perf.data" --header-only >"$reports/header.txt" 2>"$reports/header.stderr"
    /usr/bin/perf evlist -i "$campaign/$run_label.perf.data" -v >"$reports/evlist.txt" 2>"$reports/evlist.stderr"
    /usr/bin/perf script -i "$campaign/$run_label.perf.data" --ns --show-lost-events >"$reports/events.txt" 2>"$reports/events.stderr"
    /usr/bin/perf sched timehist -i "$campaign/$run_label.perf.data" --state -S >"$reports/timehist.txt" 2>"$reports/timehist.stderr"
    /usr/bin/perf script -i "$campaign/$run_label.perf.data" -D 2>"$reports/raw-dump.stderr" | \
        /usr/sbin/runuser -u "$campaign_user" -- /usr/bin/python3 "$campaign_root/perf-sched-record-statistics.py" \
        >"$reports/raw-record-counts.json"
done
printf 'Saved four runs: %s\n' "$campaign"
