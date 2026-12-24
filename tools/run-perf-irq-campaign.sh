#!/usr/bin/env bash
# Dedicated entry point: one four-run IRQ-augmented attempt. MIT.
set -euo pipefail
if [[ $# -ne 0 ]]; then echo 'No arguments are needed.' >&2; exit 2; fi
here=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
exec bash "$here/run-perf-sched-campaign.sh" prepared --with-irq
