#!/usr/bin/env bash
# Short scheduler trace. Only perf/report commands run as root; Sigma runs as caller. MIT.
set -euo pipefail
if [[ ${EUID} -ne 0 || ! ${SUDO_UID:-} =~ ^[0-9]+$ || ${SUDO_UID} -eq 0 || ! ${SUDO_GID:-} =~ ^[0-9]+$ ]]; then
    echo 'Run this script with sudo from the normal measurement account.' >&2
    exit 2
fi
probe_root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
probe_user=$(getent passwd "$SUDO_UID" | cut -d: -f1)
test -n "$probe_user"
test -f "$probe_root/perf-sched-clock-probe.py"
test -f "$probe_root/perf-sched-clock-probe.fs"
probe_source_args=()
probe_mode=${1:-clock}
if [[ "$probe_mode" == --fixed-work ]]; then
    test -f "$probe_root/perf-sched-work-probe.fs"
    probe_source_args=(--source "$probe_root/perf-sched-work-probe.fs")
elif [[ "$probe_mode" != clock ]]; then
    echo 'Expected no argument, or --fixed-work.' >&2
    exit 2
fi
probe_run=$(mktemp -d "$probe_root/recording-XXXXXX")
chown "$SUDO_UID:$SUDO_GID" "$probe_run"
restore_result_owner() {
    find "$probe_run" -maxdepth 1 -type f -exec chown --no-dereference "$SUDO_UID:$SUDO_GID" {} +
}
trap restore_result_owner EXIT
printf '%s\n' "$probe_run"
probe_output=$probe_run
if [[ "$probe_mode" == --fixed-work ]]; then
    /usr/sbin/runuser -u "$probe_user" -- /usr/bin/python3 "$probe_root/perf-sched-clock-probe.py" \
        "$probe_run/untraced-before" "${probe_source_args[@]}" >"$probe_run/untraced-before.stdout"
    probe_output=$probe_run/traced
fi
set +e
/usr/bin/timeout --signal=INT --kill-after=2s 15s \
    /usr/bin/perf sched record -a --clockid mono -m 256 -o "$probe_run/perf.data" -- \
    /usr/sbin/runuser -u "$probe_user" -- /usr/bin/python3 \
    "$probe_root/perf-sched-clock-probe.py" "$probe_output" "${probe_source_args[@]}" \
    >"$probe_run/record.stdout" 2>"$probe_run/record.stderr"
probe_exit=$?
set -e
printf '%s\n' "$probe_exit" >"$probe_run/record-exit.txt"
if [[ $probe_exit -eq 0 ]]; then
    if [[ "$probe_mode" == --fixed-work ]]; then
        /usr/sbin/runuser -u "$probe_user" -- /usr/bin/python3 "$probe_root/perf-sched-clock-probe.py" \
            "$probe_run/untraced-after" "${probe_source_args[@]}" >"$probe_run/untraced-after.stdout"
        cp "$probe_output/clock-probe.json" "$probe_run/clock-probe.json"
        cp "$probe_output/sigma-clock.log" "$probe_run/sigma-clock.log"
    fi
    /usr/bin/perf script -i "$probe_run/perf.data" --header-only >"$probe_run/header.txt" 2>"$probe_run/header.stderr"
    /usr/bin/perf evlist -i "$probe_run/perf.data" -v >"$probe_run/evlist.txt" 2>"$probe_run/evlist.stderr"
    /usr/bin/perf script -i "$probe_run/perf.data" --ns --show-lost-events >"$probe_run/events.txt" 2>"$probe_run/events.stderr"
    /usr/bin/perf sched timehist -i "$probe_run/perf.data" --state -S >"$probe_run/timehist.txt" 2>"$probe_run/timehist.stderr"
    /usr/bin/perf script -i "$probe_run/perf.data" -D >"$probe_run/raw-dump.txt" 2>"$probe_run/raw-dump.stderr"
fi
# The EXIT handler returns only this new directory's regular result files to the caller.
cat "$probe_run/record.stderr"
if [[ -f "$probe_run/clock-probe.json" ]]; then
    /usr/bin/python3 -c 'import json,sys; r=json.load(open(sys.argv[1])); print("clock probe passed:",r["passed"],"main TID:",r["main_tid"])' "$probe_run/clock-probe.json"
fi
printf 'Saved results: %s\n' "$probe_run"
exit "$probe_exit"
