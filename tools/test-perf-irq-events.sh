#!/usr/bin/env bash
# Fake tracefs checks: no root, perf, audio, ROM or system changes. MIT.
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/perf-irq-events.sh"
test_root=${1:?Specify a new test-evidence directory}
mkdir "$test_root"
required=(irq/irq_handler_entry irq/irq_handler_exit irq/softirq_entry irq/softirq_exit \
          irq_vectors/local_timer_entry irq_vectors/local_timer_exit)
make_event() {
    mkdir -p "$1/events/$2"
    printf '1\n' >"$1/events/$2/id"
    printf 'test schema\n' >"$1/events/$2/format"
}
make_required() {
    local event
    for event in "${required[@]}"; do make_event "$1" "$event"; done
}
make_required "$test_root/minimal"
perf_irq_events "$test_root/minimal"
[[ ${#IRQ_EVENTS[@]} -eq 6 && ${IRQ_EVENTS[4]} == irq_vectors:local_timer_entry ]]
mkdir "$test_root/empty"
if perf_irq_events "$test_root/empty" 2>"$test_root/empty.log"; then exit 1; fi
make_required "$test_root/optional"
make_event "$test_root/optional" irq_vectors/reschedule_entry
make_event "$test_root/optional" irq_vectors/reschedule_exit
perf_irq_events "$test_root/optional"
[[ ${#IRQ_EVENTS[@]} -eq 8 ]]
make_required "$test_root/unpaired"
make_event "$test_root/unpaired" irq_vectors/reschedule_entry
if perf_irq_events "$test_root/unpaired" 2>"$test_root/unpaired.log"; then exit 1; fi
make_required "$test_root/forbidden"
make_event "$test_root/forbidden" irq_vectors/irq_work_entry
make_event "$test_root/forbidden" irq_vectors/irq_work_exit
perf_irq_events "$test_root/forbidden"
[[ ${#IRQ_EVENTS[@]} -eq 6 && " ${IRQ_EVENTS[*]} " != *irq_work* ]]
make_required "$test_root/with spaces"
perf_irq_events "$test_root/with spaces"
[[ ${#IRQ_EVENTS[@]} -eq 6 ]]
printf 'IRQ-EVENT-SELECTION-OK cases=6\n'
