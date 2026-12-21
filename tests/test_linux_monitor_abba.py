"""Monitoring scope and owned-process cleanup tests (MIT). No ROM/game data."""
import importlib.util
import os
from pathlib import Path
import sys
import tempfile
import subprocess
import time
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location('monitor', Path(__file__).resolve().parents[1] / 'tools/linux-monitor-abba.py')
monitor = importlib.util.module_from_spec(spec)
spec.loader.exec_module(monitor)


def stat_line(ticks=3):
    fields = ['0'] * 37
    fields[0], fields[1], fields[2] = 'R', '1', '123'
    fields[11], fields[12], fields[19], fields[36] = str(ticks), '4', '5678', '1'
    return '123 (worker ) with spaces) ' + ' '.join(fields)


class ObservationTests(unittest.TestCase):
    def test_reads_main_task_not_process_total(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            task = root / 'proc/123/task/123'
            task.mkdir(parents=True)
            (task / 'stat').write_text(stat_line())
            (task / 'schedstat').write_text('100 20 3')
            (root / 'proc/123/stat').write_text(stat_line(999))
            freq = root / 'sys/devices/system/cpu/cpu1/cpufreq'
            freq.mkdir(parents=True)
            (freq / 'scaling_cur_freq').write_text('4500000')
            value = monitor.main_snapshot(123, root / 'proc', root / 'sys')
            self.assertEqual(value['cpu_ticks'], 7)
            self.assertEqual(value['schedstat'], [100, 20, 3])
            self.assertEqual(value['comm'], 'worker ) with spaces')
            self.assertEqual(value['freq_khz'], '4500000')

    def test_conditions_differ_only_in_host_reader(self):
        main_calls, host_calls = [], []
        def main(pid):
            main_calls.append(pid)
            return dict(cpu_ticks=123)
        def host():
            host_calls.append(True)
            return dict(processes={})
        a = monitor.observe(42, False, main, host)
        b = monitor.observe(42, True, main, host)
        self.assertEqual(main_calls, [42, 42])
        self.assertEqual(host_calls, [True])
        self.assertEqual(a['main'], b['main'])
        self.assertNotIn('host', a)
        self.assertIn('host', b)
        for sample in (a, b):
            times = [sample[k] for k in ('monotonic_ns', 'main_end_ns', 'host_start_ns', 'host_end_ns', 'end_ns')]
            self.assertEqual(times, sorted(times))

    def test_disappearing_main_is_recorded_and_host_still_runs(self):
        def missing(pid):
            raise FileNotFoundError('exited')
        result = monitor.observe(1, True, missing, lambda: {'present': True})
        self.assertIsNone(result['main'])
        self.assertEqual(result['main_error'], 'FileNotFoundError')
        self.assertEqual(result['host'], {'present': True})

    def test_host_scan_tolerates_a_disappearing_entry(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / 'stat').write_text('cpu 1 2 3\ncpu0 1 2 3 4 5 6 7 8\n')
            (root / '123').mkdir()
            (root / '123/stat').write_text(stat_line())
            (root / '124').mkdir()
            result = monitor.host_snapshot(root)
            self.assertEqual(result['cpu_ticks']['0'], [1, 2, 3, 4, 5, 6, 7, 8])
            self.assertEqual(result['processes']['123']['start_ticks'], 5678)
            self.assertEqual(result['read_errors'], 1)


@unittest.skipUnless(sys.platform == 'linux', 'Linux process groups/subreaper required')
class LifecycleTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        monitor.subreaper()

    def child(self, code, deadline=3, full=False):
        with tempfile.TemporaryDirectory() as directory:
            return monitor.run_child([sys.executable, '-c', code], directory, os.environ.copy(),
                                     Path(directory) / 'out.log', full, deadline)

    def test_nonzero_exit_and_orphaned_helper_are_preserved_and_reaped(self):
        code = 'import subprocess,sys; subprocess.Popen([sys.executable,"-c","import time; time.sleep(60)"]); sys.exit(3)'
        result = self.child(code)
        self.assertEqual(result['exit_code'], 3)
        self.assertFalse(result['owned_group_remaining'])
        self.assertTrue(result['cleanup_signals'])
        self.assertFalse(monitor.group_exists(result['pid']))

    def test_deadline_reaps_group(self):
        code = 'import subprocess,sys,time; subprocess.Popen([sys.executable,"-c","import time; time.sleep(60)"]); time.sleep(60)'
        result = self.child(code, deadline=0.2)
        self.assertTrue(result['forced_deadline'])
        self.assertNotEqual(result['exit_code'], 0)
        self.assertFalse(monitor.group_exists(result['pid']))

    def test_helper_which_starts_another_session_is_reaped(self):
        code = ('import subprocess,sys; subprocess.Popen([sys.executable,"-c",'
                '"import time; time.sleep(60)"],start_new_session=True)')
        result = self.child(code)
        self.assertEqual(result['exit_code'], 0)
        self.assertTrue(result['adopted_cleanup_signals'])
        self.assertNotIn('adopted_cleanup_error', result)
        for pid, started in result['owned_identities'].items():
            path = Path(f'/proc/{pid}/stat')
            if path.exists():
                self.assertNotEqual(monitor.parse_stat(path.read_text())['start_ticks'], started)

    def test_preexisting_child_is_not_touched(self):
        unrelated = subprocess.Popen([sys.executable, '-c', 'import time; time.sleep(60)'])
        try:
            with self.assertRaisesRegex(RuntimeError, 'already has child'):
                self.child('pass')
            self.assertIsNone(unrelated.poll())
        finally:
            unrelated.terminate()
            unrelated.wait(timeout=3)

    def test_sampling_exception_also_cleans_up(self):
        with patch.object(monitor, 'observe', side_effect=RuntimeError('probe failure')):
            result = self.child('import time; time.sleep(60)')
        self.assertIn('probe failure', result['runner_error'])
        self.assertFalse(monitor.group_exists(result['pid']))

    def test_host_cost_does_not_shift_one_second_schedule(self):
        original = monitor.observe
        def costly(pid, full):
            value = original(pid, False)
            time.sleep(0.3)
            return value
        with patch.object(monitor, 'observe', side_effect=costly):
            result = self.child('import time; time.sleep(2.6)', deadline=4, full=True)
        times = [s['monotonic_ns'] for s in result['samples']]
        self.assertGreaterEqual(len(times), 3)
        for before, after in zip(times, times[1:]):
            self.assertLess(abs((after - before) / 1e9 - 1), 0.2)
        self.assertEqual(result['exit_code'], 0)


if __name__ == '__main__':
    unittest.main()
