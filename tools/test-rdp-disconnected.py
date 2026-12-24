#!/usr/bin/env python3
"""Safety checks without starting audio, Sigma or network processes. MIT."""
import contextlib
import importlib.util
import io
import json
from pathlib import Path
import tempfile
import types
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location('disconnected', Path(__file__).with_name('run-rdp-disconnected.py'))
runner = importlib.util.module_from_spec(spec)
spec.loader.exec_module(runner)


class CaptureGuards(unittest.TestCase):
    def exercise(self, case):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline, output = root/'baseline.json', root/'result'
            state = dict(sink='saved', volume='unchanged', mute='unchanged')
            baseline.write_text(json.dumps(dict(passed=True, frames=600, before=state, after=state)))
            fake = types.SimpleNamespace(desktop_environment=lambda: {}, check_idle=lambda env: None,
                                         sink_state=lambda env: dict(state, sink='different') if case == 'sink' else state)
            if case == 'existing':
                output.mkdir()
                (output/'keep').write_text('original')
            calls = []

            def invoke(args, **kwargs):
                calls.append(args)
                if len(calls) == 2:
                    folder = output/'1-disconnected'
                    folder.mkdir()
                    (folder/'run-result.json').write_text(json.dumps(dict(passed=True)))
                return types.SimpleNamespace(returncode=0)

            values = [['connected']] if case == 'connected' else [[], ['reconnected'] if case == 'reconnected' else []]
            argv = ['capture', '--package', str(root), '--baseline', str(baseline), '--output', str(output)]
            with patch('sys.argv', argv), patch.object(runner.os, 'getuid', return_value=1000, create=True), \
                 patch.object(runner, 'load_runner', return_value=fake), \
                 patch.object(runner, 'connections', side_effect=values), \
                 patch.object(runner.subprocess, 'run', side_effect=invoke), \
                 contextlib.redirect_stdout(io.StringIO()), contextlib.redirect_stderr(io.StringIO()):
                if case in ('connected', 'sink'):
                    with self.assertRaises(SystemExit): runner.main()
                    self.assertFalse(output.exists())
                elif case == 'existing':
                    with self.assertRaises(FileExistsError): runner.main()
                    self.assertEqual((output/'keep').read_text(), 'original')
                else:
                    self.assertEqual(runner.main(), 1 if case == 'reconnected' else 0)
                    self.assertEqual(json.loads((output/'disconnected-result.json').read_text())['passed'], case == 'success')
            self.assertEqual(len(calls), 2 if case in ('success', 'reconnected') else 1)

    def test_connected_does_not_start_capture(self): self.exercise('connected')
    def test_changed_sink_does_not_start_capture(self): self.exercise('sink')
    def test_existing_output_is_preserved(self): self.exercise('existing')
    def test_one_successful_capture_only(self): self.exercise('success')
    def test_reconnected_result_fails_without_retry(self): self.exercise('reconnected')


if __name__ == '__main__':
    unittest.main()
