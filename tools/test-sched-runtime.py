"""Boundary and provenance checks for the saved runtime-event audit. MIT."""
import importlib.util
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location('runtime_audit', Path(__file__).with_name('analyze-sched-runtime.py'))
audit = importlib.util.module_from_spec(spec)
spec.loader.exec_module(audit)


class RuntimeAuditTests(unittest.TestCase):
    def parse(self, lines, tid=99):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary)/'events.txt'
            path.write_text(lines)
            return audit.runtime_events(path, tid)

    def test_payload_selects_task_even_when_another_actor_publishes(self):
        rows = self.parse(' other 7 [003] 1.000000001: sched:sched_stat_runtime: comm=sigma pid=99 runtime=12 [ns]\n'
                          ' sigma 99 [003] 1.000000002: sched:sched_stat_runtime: comm=other pid=7 runtime=30 [ns]\n')
        self.assertEqual((rows[0]['at_ns'], rows[0]['total_ns'], rows[0]['actor_tid']), (1000000001, 12, 7))
        self.assertEqual(len(rows), 1)

    def test_lost_records_are_rejected_even_without_matching_task(self):
        with self.assertRaisesRegex(ValueError, 'Lost'):
            self.parse('PERF_RECORD_LOST 1\n')

    def test_unknown_payload_is_rejected(self):
        with self.assertRaisesRegex(ValueError, 'payload'):
            self.parse(' sigma 99 [003] 1.0: sched:sched_stat_runtime: pid=99 bogus=1\n')

    def test_reversed_time_and_zero_delta_are_rejected(self):
        for first, second in ((2, 1), (1, 2)):
            delta = 1 if first > second else 0
            with self.assertRaises(ValueError):
                self.parse(f' sigma 99 [003] 1.{first:09d}: sched:sched_stat_runtime: comm=sigma pid=99 runtime=1 [ns]\n'
                           f' sigma 99 [003] 1.{second:09d}: sched:sched_stat_runtime: comm=sigma pid=99 runtime={delta} [ns]\n')

    def test_snapshot_can_publish_during_the_read(self):
        events = [dict(at_ns=2000, total_ns=30)]
        sample = dict(main=dict(schedstat=[30, 0, 0]), monotonic_ns=1900, main_end_ns=2100)
        result = audit.audit_snapshots(events, [sample])[0]
        self.assertEqual((result['publication_age_at_read_begin_ns'], result['publication_age_at_read_end_ns']), (-100, 100))

    def test_nonprefix_or_future_snapshot_is_rejected(self):
        for value, end in ((31, 2100), (30, 1999)):
            with self.assertRaises(ValueError):
                audit.audit_snapshots([dict(at_ns=2000, total_ns=30)],
                    [dict(main=dict(schedstat=[value, 0, 0]), monotonic_ns=1900, main_end_ns=end)])

    def test_window_retains_rounding_uncertainty_and_boundary_buckets(self):
        events = [dict(at_ns=(i+1)*1000, total_ns=total, delta_ns=delta)
                  for i, (delta, total) in enumerate(((10, 10), (20, 30), (30, 60), (40, 100)))]
        result = audit.publication_window(events, 1, 2, 0, 0)
        self.assertEqual(result['published_counter_delta_ns_range'], [0, 60])
        self.assertEqual(result['next_boundary_bucket_runtime_ns'], [30, 40])

    def test_missing_tail_bracket_is_rejected(self):
        with self.assertRaisesRegex(ValueError, 'bracket'):
            audit.publication_window([dict(at_ns=1000, total_ns=10, delta_ns=10)], 1, 2, 0, 0)

    def test_irq_events_are_retained_without_changing_scheduler_states(self):
        sched = audit.load('test_scheduler', 'analyze-perf-sched-preflight.py')
        text = (' idle 0 [003] 1.000000000: sched:sched_switch: idle:0 [120] R ==> sigma:99 [120]\n'
                ' sigma 99 [003] 1.000100000: irq:irq_handler_entry: irq=1 name=test\n'
                ' sigma 99 [003] 1.000110000: irq_vectors:local_timer_entry: vector=1\n'
                ' sigma 99 [003] 1.000120000: irq_vectors:local_timer_exit: vector=1\n'
                ' sigma 99 [003] 1.000130000: irq:irq_handler_exit: irq=1 ret=handled\n'
                ' sigma 99 [003] 1.001000000: sched:sched_switch: sigma:99 [120] R ==> idle:0 [120]\n')
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary)/'events.txt'
            path.write_text(text)
            events, intervals, lost, switches = sched.scheduler_intervals(path, 99)
        self.assertEqual((len(events), lost, switches), (6, [], 1))
        self.assertEqual(intervals, [(1000000000, 1001000000, 'on_cpu')])


if __name__ == '__main__':
    unittest.main()
