"""CPU ownership, nesting and capture-boundary tests; no perf privileges. MIT."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location('irq_audit', Path(__file__).with_name('analyze-perf-irq-campaign.py'))
irq = importlib.util.module_from_spec(spec)
spec.loader.exec_module(irq)


class IrqAuditTests(unittest.TestCase):
    def test_nested_irqs_form_one_union(self):
        events = [(1, 3, 'sched:sched_waking', 'pid=99'),
                  (2, 3, 'irq:irq_handler_entry', 'irq=1 name=test'),
                  (3, 3, 'irq_vectors:local_timer_entry', 'vector=236'),
                  (4, 3, 'irq_vectors:local_timer_exit', 'vector=236'),
                  (5, 3, 'irq:irq_handler_exit', 'irq=1 ret=handled')]
        known, partial, counts = irq.irq_intervals(events)
        self.assertEqual((known, partial), ([(2, 5, 3)], []))
        self.assertEqual(sum(counts.values()), 4)
        self.assertEqual(irq.overlap(irq.grouped_union(known), {3: [(1, 8)]}, 0, 8), 3)

    def test_cpu_ownership_prevents_other_cpu_attribution(self):
        self.assertEqual(irq.overlap({4: [(2, 5)]}, {3: [(1, 8)]}, 0, 8), 0)

    def test_partial_capture_edges_are_not_invented(self):
        events = [(1, 3, 'sched:sched_waking', 'pid=99'),
                  (2, 3, 'irq:softirq_exit', 'vec=9 [action=RCU]'),
                  (4, 3, 'irq:softirq_entry', 'vec=9 [action=RCU]'),
                  (8, 3, 'sched:sched_waking', 'pid=99')]
        known, partial, _ = irq.irq_intervals(events)
        self.assertEqual((known, partial), ([], [(1, 2, 3), (4, 8, 3)]))
        self.assertEqual(irq.overlap(irq.grouped_union(partial), {3: [(0, 10)]}, 3, 6), 2)

    def test_mismatched_pair_is_rejected(self):
        with self.assertRaisesRegex(ValueError, 'nesting'):
            irq.irq_intervals([(1, 0, 'irq:irq_handler_entry', 'irq=1'),
                               (2, 0, 'irq:irq_handler_exit', 'irq=2')])

    def test_forbidden_or_noninterval_event_is_rejected(self):
        for name, payload in [('irq_vectors:irq_work_entry', 'vector=1'),
                              ('irq:softirq_raise', 'vec=9'), ('irq:irq_handler_entry', 'bogus=1')]:
            with self.assertRaises(ValueError):
                irq.irq_marker(name, payload)

    def test_main_task_migration_retains_cpu_identity(self):
        sched = irq.load('irq_test_sched', 'analyze-perf-sched-preflight.py')
        events = [(1, 0, 'sched:sched_switch', 'idle:0 [120] R ==> sigma:99 [120]'),
                  (4, 0, 'sched:sched_switch', 'sigma:99 [120] R ==> idle:0 [120]'),
                  (6, 1, 'sched:sched_switch', 'idle:0 [120] R ==> sigma:99 [120]'),
                  (9, 1, 'sched:sched_switch', 'sigma:99 [120] S ==> idle:0 [120]')]
        spans = irq.main_cpu_spans(events, 99, sched.SWITCH)
        self.assertEqual(spans, [(1, 4, 0), (6, 9, 1)])
        self.assertEqual(irq.overlap({0: [(2, 8)], 1: [(7, 10)]}, irq.grouped_union(spans), 0, 10), 4)

    def test_wrong_cpu_switch_out_is_rejected(self):
        sched = irq.load('irq_test_sched_bad', 'analyze-perf-sched-preflight.py')
        with self.assertRaisesRegex(ValueError, 'ownership'):
            irq.main_cpu_spans([(1, 0, 'sched:sched_switch', 'idle:0 [120] R ==> sigma:99 [120]'),
                               (2, 1, 'sched:sched_switch', 'sigma:99 [120] R ==> idle:0 [120]')], 99, sched.SWITCH)

    def test_overlapping_unknown_regions_are_merged(self):
        self.assertEqual(irq.grouped_union([(0, 4, 1), (0, 8, 1), (10, 12, 1)]), {1: [(0, 8), (10, 12)]})

    def test_synthetic_campaign_integrates_clock_mapping_and_cpu_join(self):
        # This is timing-only synthetic input, not evidence of a real capture.
        selected = ['irq:irq_handler_entry', 'irq:irq_handler_exit', 'irq:softirq_entry',
                    'irq:softirq_exit', 'irq_vectors:local_timer_entry', 'irq_vectors:local_timer_exit']
        events = (' idle 0 [003] 1.999999000: sched:sched_switch: idle:0 [120] R ==> sigma:99 [120]\n'
                  ' sigma 99 [003] 2.000001000: irq:irq_handler_entry: irq=1 name=test\n'
                  ' sigma 99 [003] 2.000001100: irq_vectors:local_timer_entry: vector=236\n'
                  ' sigma 99 [003] 2.000001200: irq_vectors:local_timer_exit: vector=236\n'
                  ' sigma 99 [003] 2.000001500: irq:irq_handler_exit: irq=1 ret=handled\n'
                  ' sigma 99 [003] 2.000004000: sched:sched_switch: sigma:99 [120] R ==> idle:0 [120]\n')
        log = ('RESULT frames=600 elapsed-us=1200 emitted=2 gaps=1 lost=0 underruns=1\n'
               'cpu_us,gen_us,flush_us,show_us,pace_us,total_us,emitted\n'+
               '2,0,0,0,0,2,2\n'*600+
               'PCM-WRITES-BEGIN\nstart_us,end_us,requested,accepted,ior,queued,underruns,pcm_frame,handle\n'
               '2000000,2000000,1,1,0,0,0,0,1\n2000002,2000002,1,1,0,0,1,1,1\nPCM-WRITES-END frames=2\n')
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            (root/'collection-mode.txt').write_text('--with-irq\n')
            (root/'irq-events-selected.txt').write_text('\n'.join(selected))
            for label in ('2-B', '3-B'):
                work, report = root/label, root/(label+'-perf')
                work.mkdir(); report.mkdir()
                (work/'run-result.json').write_text(json.dumps(dict(passed=True, frames=600, uid=1,
                    main_tid=99, offset_low_ns=0, offset_high_ns=0)))
                (work/'child.log').write_text(log)
                (report/'events.txt').write_text(events)
                (report/'raw-record-counts.json').write_text(json.dumps(dict(lost_records=0, sample_records=6)))
                (report/'header.txt').write_text('# clockid: monotonic (1)\n')
                (report/'evlist.txt').write_text('\n'.join(name+': type: 2 clockid: 1' for name in selected))
            result = irq.analyze(root)
        self.assertTrue(result['audit_passed'])
        for run in result['runs']:
            self.assertEqual(run['windows'][0]['recorded_irq_handler_ns'], 500)
            self.assertEqual(run['windows'][0]['recorded_irq_handler_ns_clock_range'], [0, 500])
            self.assertEqual(run['windows'][0]['other_on_cpu_including_unrecorded_interrupts_ns'], 1500)


if __name__ == '__main__':
    unittest.main()
