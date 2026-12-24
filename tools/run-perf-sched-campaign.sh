#!/usr/bin/env bash
# Four bounded runs: Sigma/monitor as desktop user; only perf recording/report as root. MIT.
set -euo pipefail
if [[ ${EUID} -ne 0 || ! ${SUDO_UID:-} =~ ^[0-9]+$ || ${SUDO_UID} -eq 0 || ! ${SUDO_GID:-} =~ ^[0-9]+$ ]]; then
    echo 'Run with sudo from the measurement desktop account.' >&2
    exit 2
fi
campaign_root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
prepared_name=${1:-prepared}
irq_mode=${2:-}
if [[ $# -gt 2 || ( -n $irq_mode && $irq_mode != --with-irq ) ]]; then
    echo 'Usage: run-perf-sched-campaign.sh [prepared-name] [--with-irq]' >&2
    exit 2
fi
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
extra_events=()
if [[ $irq_mode == --with-irq ]]; then
    /usr/sbin/runuser -u "$campaign_user" -- /usr/bin/python3 "$campaign_root/check-perf-irq-ready.py" \
        --prepared "$prepared_root" --package "$campaign_root"
    source "$campaign_root/perf-irq-events.sh"
    tracing=/sys/kernel/tracing
    if [[ ! -r $tracing/events/sched/sched_switch/id ]]; then tracing=/sys/kernel/debug/tracing; fi
    perf_irq_events "$tracing"
    for event in "${IRQ_EVENTS[@]}"; do extra_events+=(-e "$event"); done
    # A dedicated IRQ package permits one attempt only, including failed or
    # partial captures. Inspect retained evidence before preparing another.
    mkdir "$campaign_root/irq-recording-started"
    chown "$SUDO_UID:$SUDO_GID" "$campaign_root/irq-recording-started"
fi
campaign=$(mktemp -d "$campaign_root/campaign-XXXXXX")
chown "$SUDO_UID:$SUDO_GID" "$campaign"
restore_result_owner() {
    find "$campaign" -maxdepth 2 -type f -user root -exec chown --no-dereference "$SUDO_UID:$SUDO_GID" {} +
}
trap restore_result_owner EXIT
printf '%s\n' "${irq_mode:-sched-only}" >"$campaign/collection-mode.txt"
sha256sum "$campaign_root/run-perf-sched-campaign.sh" "$campaign_root/run-perf-sched-bench.py" \
    "$campaign_root/linux-monitor-abba.py" "$campaign_root/perf-sched-record-statistics.py" \
    >"$campaign/input-scripts.sha256"
if [[ $irq_mode == --with-irq ]]; then
    sha256sum "$campaign_root/perf-irq-events.sh" >>"$campaign/input-scripts.sha256"
    sha256sum "$campaign_root/check-perf-irq-ready.py" "$campaign_root/run-perf-irq-campaign.sh" >>"$campaign/input-scripts.sha256"
    cp "$campaign_root/ready-inputs.json" "$campaign/ready-inputs.json"
    printf '%s\n' "${IRQ_EVENTS[@]}" >"$campaign/irq-events-selected.txt"
    for event in "${IRQ_EVENTS[@]}"; do
        printf '\n### %s\n' "$event" >>"$campaign/irq-event-formats.txt"
        event_path=${event/:/\/}
        cat "$tracing/events/$event_path/format" >>"$campaign/irq-event-formats.txt"
    done
fi
printf '%s\n' "$campaign"
run_index=0
for run_condition in A B B A; do
    run_index=$((run_index+1))
    run_label=$run_index-$run_condition
    printf 'Starting %s (600 frames)\n' "$run_label"
    if [[ $irq_mode == --with-irq ]]; then
        cmp -- "$campaign/ready-inputs.json" "$campaign_root/ready-inputs.json"
        /usr/sbin/runuser -u "$campaign_user" -- /usr/bin/python3 "$campaign_root/check-perf-irq-ready.py" \
            --prepared "$prepared_root" --package "$campaign_root" >"$campaign/$run_label-preflight.log"
    fi
    if [[ $run_condition == B ]]; then
        /usr/bin/timeout --signal=INT --kill-after=3s 65s \
            /usr/bin/perf sched record -a --clockid mono -m 256 "${extra_events[@]}" -o "$campaign/$run_label.perf.data" -- \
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
