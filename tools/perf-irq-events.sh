#!/usr/bin/env bash
# Select readable, paired IRQ tracepoints; no recording or system changes. MIT.
perf_irq_events() {
    local tracing=$1 event name entry exit
    IRQ_EVENTS=()
    for event in irq/irq_handler_entry irq/irq_handler_exit irq/softirq_entry irq/softirq_exit \
                 irq_vectors/local_timer_entry irq_vectors/local_timer_exit; do
        if [[ ! -r $tracing/events/$event/id || ! -r $tracing/events/$event/format ]]; then
            printf 'Required IRQ event is not readable: %s\n' "$event" >&2
            return 2
        fi
        IRQ_EVENTS+=("${event/\//:}")
    done
    # irq_work_exit explicitly forbids perf sampling in the kernel. Do not
    # select it or pretend that irq_work/NMI/firmware time is covered here.
    for name in spurious_apic error_apic x86_platform_ipi reschedule call_function \
                call_function_single threshold_apic deferred_error_apic thermal_apic; do
        entry=$tracing/events/irq_vectors/${name}_entry
        exit=$tracing/events/irq_vectors/${name}_exit
        if [[ -e $entry || -e $exit ]]; then
            if [[ ! -r $entry/id || ! -r $entry/format || ! -r $exit/id || ! -r $exit/format ]]; then
                printf 'Incomplete optional IRQ pair: %s\n' "$name" >&2
                return 2
            fi
            IRQ_EVENTS+=("irq_vectors:${name}_entry" "irq_vectors:${name}_exit")
        fi
    done
}
