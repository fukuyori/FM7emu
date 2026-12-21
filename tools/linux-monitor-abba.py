#!/usr/bin/env python3
"""Linux FM7 diagnostic runner: common main-task monitoring, optional host scan.

MIT. Run on the measurement host; product files and system settings are read-only.
Logs, manifests and samples are private artifacts in the supplied output directory.
"""
import argparse
import ctypes
import datetime
import hashlib
import json
import os
from pathlib import Path
import signal
import subprocess
import time


def parse_stat(raw):
    closing = raw.rindex(')')
    fields = raw[closing + 1:].split()
    return dict(comm=raw[raw.index('(') + 1:closing], state=fields[0],
                parent=int(fields[1]), group=int(fields[2]),
                cpu_ticks=int(fields[11]) + int(fields[12]),
                start_ticks=int(fields[19]), processor=int(fields[36]))


def optional_text(path):
    try:
        return Path(path).read_text().strip()
    except OSError:
        return None


def main_snapshot(pid, proc=Path('/proc'), sys=Path('/sys')):
    task = proc / str(pid) / 'task' / str(pid)
    stat = parse_stat((task / 'stat').read_text())
    sched = optional_text(task / 'schedstat')
    stat['schedstat'] = [int(n) for n in sched.split()] if sched else None
    cpu = sys / 'devices/system/cpu' / f"cpu{stat['processor']}"
    stat['freq_khz'] = optional_text(cpu / 'cpufreq/scaling_cur_freq')
    stat['core_type'] = optional_text(cpu / 'topology/core_type')
    return stat


def host_snapshot(proc=Path('/proc')):
    cpus = {}
    for line in (proc / 'stat').read_text().splitlines():
        fields = line.split()
        if fields and fields[0].startswith('cpu') and fields[0][3:].isdigit():
            cpus[fields[0][3:]] = [int(n) for n in fields[1:9]]
    processes, errors = {}, 0
    for entry in proc.iterdir():
        if not entry.name.isdigit():
            continue
        try:
            processes[entry.name] = parse_stat((entry / 'stat').read_text())
        except (OSError, ValueError, IndexError):
            errors += 1
    return dict(cpu_ticks=cpus, processes=processes, read_errors=errors)


def observe(pid, full, main_reader=main_snapshot, host_reader=host_snapshot):
    sample = dict(wall_us=time.time_ns() // 1000, monotonic_ns=time.monotonic_ns())
    try:
        sample['main'] = main_reader(pid)
    except (OSError, ValueError, IndexError) as error:
        sample['main'] = None
        sample['main_error'] = type(error).__name__
    sample['main_end_ns'] = time.monotonic_ns()
    sample['host_start_ns'] = time.monotonic_ns()
    if full:
        try:
            sample['host'] = host_reader()
        except (OSError, ValueError, IndexError) as error:
            sample['host'] = None
            sample['host_error'] = type(error).__name__
    sample['host_end_ns'] = time.monotonic_ns()
    sample['end_ns'] = time.monotonic_ns()
    return sample


def hashes(paths):
    return {str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(set(paths))}


def files_under(folder):
    return [p for p in folder.rglob('*') if p.is_file()]


def integrity(args):
    return dict(runtime=hashes([args.runtime.resolve(), *files_under(args.include)]),
                protected=hashes([*files_under(args.repo / 'src'), *files_under(args.repo / 'roms')]),
                diagnostic=hashes([args.diagnostic / 'phases.fs', *files_under(args.diagnostic / 'src')]),
                runner=hashes([Path(__file__).resolve()]),
                repo_head=subprocess.check_output(['git', '-C', str(args.repo), 'rev-parse', 'HEAD'], text=True).strip(),
                repo_status=subprocess.check_output(['git', '-C', str(args.repo), 'status', '--porcelain'], text=True),
                repo_diff_sha256=hashlib.sha256(subprocess.check_output(
                    ['git', '-C', str(args.repo), 'diff', '--binary', 'HEAD'])).hexdigest())


def descendants(pid, known, proc=Path('/proc')):
    """Targeted /proc/PID/task/*/children walk, common to A and B; no host scan."""
    pending, seen = [pid], set()
    while pending:
        current = pending.pop()
        if current in seen:
            continue
        seen.add(current)
        try:
            identity = parse_stat((proc / str(current) / 'stat').read_text())
            known[str(current)] = identity['start_ticks']
            for task in (proc / str(current) / 'task').iterdir():
                children = optional_text(task / 'children')
                if children:
                    pending.extend(int(n) for n in children.split())
        except (OSError, ValueError, IndexError):
            continue


def subreaper():
    # Linux UAPI PR_SET_CHILD_SUBREAPER=36; affects this runner, not OS policy.
    libc = ctypes.CDLL(None, use_errno=True)
    if libc.prctl(36, 1, 0, 0, 0) != 0:
        raise OSError(ctypes.get_errno(), 'cannot enable child subreaper')


def reap_group(group):
    while True:
        try:
            pid, _ = os.waitpid(-group, os.WNOHANG)
            if pid == 0:
                break
        except ChildProcessError:
            break


def group_exists(group):
    try:
        os.killpg(group, 0)
        return True
    except ProcessLookupError:
        return False


def cleanup_group(process):
    """Only the new process group created for this run; adopt/reap descendants."""
    actions = []
    for sig in (signal.SIGTERM, signal.SIGKILL):
        if not group_exists(process.pid):
            break
        try:
            os.killpg(process.pid, sig)
        except ProcessLookupError:
            break
        actions.append(signal.Signals(sig).name)
        end = time.monotonic() + 2
        while time.monotonic() < end:
            try:
                process.wait(timeout=0.02)
            except subprocess.TimeoutExpired:
                pass
            if process.returncode is not None:
                reap_group(process.pid)
            if not group_exists(process.pid):
                break
            time.sleep(0.02)
    process.wait(timeout=3)
    reap_group(process.pid)
    if group_exists(process.pid):
        raise RuntimeError('owned process group remains')
    return actions


def direct_children():
    children = {}
    for task in Path(f'/proc/{os.getpid()}/task').iterdir():
        for pid in (optional_text(task / 'children') or '').split():
            try:
                children[pid] = parse_stat(Path(f'/proc/{pid}/stat').read_text())['start_ticks']
            except (OSError, ValueError, IndexError):
                pass
    return children


def cleanup_adopted(known, preexisting):
    """Reap own adopted descendants, including helpers which created a new session."""
    actions = []
    def live():
        # No child is launched concurrently by this runner. Existing children are excluded.
        for pid, started in direct_children().items():
            if preexisting.get(pid) != started:
                descendants(int(pid), known)
        remaining = {}
        for pid, started in known.items():
            if preexisting.get(pid) == started:
                continue
            try:
                identity = parse_stat(Path(f'/proc/{pid}/stat').read_text())
                if identity['start_ticks'] != started:
                    continue
                try:
                    reaped, _ = os.waitpid(int(pid), os.WNOHANG)
                    if reaped:
                        continue
                except ChildProcessError:
                    pass
                remaining[pid] = started
            except (OSError, ValueError, IndexError):
                pass
        return remaining
    for sig in (signal.SIGTERM, signal.SIGKILL):
        pending = live()
        if not pending:
            break
        for pid, started in pending.items():
            try:
                current = parse_stat(Path(f'/proc/{pid}/stat').read_text())
                if current['start_ticks'] == started:
                    os.kill(int(pid), sig)
            except (ProcessLookupError, FileNotFoundError):
                pass
        actions.append(signal.Signals(sig).name)
        end = time.monotonic() + 2
        while time.monotonic() < end and live():
            time.sleep(0.02)
    remaining = live()
    if remaining:
        raise RuntimeError('owned adopted children remain: ' + str(remaining))
    return actions


def run_child(command, cwd, env, log_path, full, deadline):
    samples, known = [], {}
    preexisting = direct_children()
    if preexisting:
        raise RuntimeError('runner already has child processes; measurement not started')
    record = dict(command=command, host_scan=full, interval_seconds=1,
                  deadline_seconds=deadline, forced_deadline=False)
    with log_path.open('x') as log:
        start = time.monotonic()
        next_wakeup = start
        process = subprocess.Popen(command, cwd=cwd, env=env, stdout=log,
                                   stderr=subprocess.STDOUT, start_new_session=True)
        record['pid'] = process.pid
        failure = None
        try:
            while process.poll() is None:
                if time.monotonic() - start >= deadline:
                    record['forced_deadline'] = True
                    break
                # Both conditions have the same targeted child tracking and main snapshot.
                tracking_start = time.monotonic_ns()
                descendants(process.pid, known)
                tracking_end = time.monotonic_ns()
                sample = observe(process.pid, full)
                sample['child_tracking_start_ns'] = tracking_start
                sample['child_tracking_end_ns'] = tracking_end
                next_wakeup += 1
                sample['skipped_wakeups'] = 0
                while next_wakeup <= time.monotonic():
                    next_wakeup += 1
                    sample['skipped_wakeups'] += 1
                samples.append(sample)
                try:
                    process.wait(timeout=max(0.001, min(next_wakeup, start + deadline) - time.monotonic()))
                except subprocess.TimeoutExpired:
                    pass
        except BaseException as error:
            failure = error
        finally:
            # No sample JSON is written while the measurement process runs.
            record['process_elapsed_seconds'] = time.monotonic() - start
            try:
                record['cleanup_signals'] = cleanup_group(process)
            except BaseException as error:
                record['cleanup_error'] = repr(error)
            try:
                record['adopted_cleanup_signals'] = cleanup_adopted(known, preexisting)
            except BaseException as error:
                record['adopted_cleanup_error'] = repr(error)
            record['exit_code'] = process.returncode
            record['owned_group_remaining'] = group_exists(process.pid)
            record['owned_identities'] = known
            record['samples'] = samples
            record['main_read_errors'] = sum(s['main'] is None for s in samples)
        if failure is not None:
            record['runner_error'] = repr(failure)
    return record


def environment():
    session = dict(line.split('=', 1) for line in subprocess.check_output(
        ['systemctl', '--user', 'show-environment'], text=True).splitlines() if '=' in line)
    env = os.environ.copy()
    env.update(DISPLAY=session.get('DISPLAY', ':0'), XAUTHORITY=session.get('XAUTHORITY', ''),
               XDG_RUNTIME_DIR=session.get('XDG_RUNTIME_DIR', '/run/user/1000'),
               PULSE_SERVER='unix:/run/user/1000/pulse/native')
    if not Path(env['XAUTHORITY']).is_file():
        raise RuntimeError('desktop Xauthority unavailable')
    if not Path('/run/user/1000/pulse/native').is_socket():
        raise RuntimeError('existing audio endpoint unavailable')
    if subprocess.check_output(['systemctl', '--user', 'is-active', 'pipewire'], text=True).strip() != 'active':
        raise RuntimeError('PipeWire is not active')
    return env


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--repo', required=True, type=Path)
    parser.add_argument('--diagnostic', required=True, type=Path)
    parser.add_argument('--output', required=True, type=Path)
    parser.add_argument('--runtime', type=Path, default=Path('/usr/bin/sigma'))
    parser.add_argument('--include', type=Path, default=Path('/usr/lib/sigma/include'))
    parser.add_argument('--frames', type=int, default=18000)
    parser.add_argument('--conditions', choices=('AB', 'ABBA'), default='ABBA')
    parser.add_argument('--deadline', type=float, default=360)
    parser.add_argument('--preflight', action='store_true')
    args = parser.parse_args()
    if args.frames <= 0 or args.deadline <= 0:
        parser.error('frames and deadline must be positive')
    args.repo, args.diagnostic = args.repo.resolve(), args.diagnostic.resolve()
    args.output = args.output.resolve()
    if args.output.is_relative_to(args.repo) and not args.output.is_relative_to(args.repo / 'build'):
        parser.error('output inside the repository must be under build')
    args.output.mkdir(parents=True, exist_ok=False)
    env = environment()
    baseline = integrity(args)
    version = subprocess.check_output([str(args.runtime), '--version'], text=True).strip()
    manifest = dict(runtime_version=version, baseline=baseline,
                    environment={key: env.get(key) for key in (
                        'DISPLAY', 'XAUTHORITY', 'XDG_RUNTIME_DIR', 'PULSE_SERVER', 'LANG', 'LC_ALL')},
                    kernel_sched_schedstats=optional_text('/proc/sys/kernel/sched_schedstats'),
                    clock_ticks_per_second=os.sysconf('SC_CLK_TCK'),
                    monitor_policy='same main-task snapshot and absolute 1-second wakeups; B adds host scan',
                    output_policy='manifest before first child; per-run samples after child/group exit',
                    prior_runtime_comparison='not a controlled version comparison with earlier measurements')
    (args.output / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    print(json.dumps(dict(output=str(args.output), runtime_version=version)), flush=True)
    if args.preflight:
        return
    subreaper()
    for index, condition in enumerate(args.conditions, 1):
        before = integrity(args)
        if before != baseline:
            raise RuntimeError('fixed inputs changed before run')
        stem = f'{index}-{condition}'
        print('BEGIN ' + stem, flush=True)
        record = run_child([str(args.runtime), 'phases.fs', str(args.frames)], args.diagnostic,
                           env, args.output / (stem + '.log'), condition == 'B', args.deadline)
        after = integrity(args)
        record.update(condition=condition, frames=args.frames, fixed_before=before,
                      fixed_after=after, integrity_unchanged=(after == baseline),
                      finished=datetime.datetime.now().astimezone().isoformat())
        (args.output / (stem + '.json')).write_text(json.dumps(record, indent=2) + '\n')
        print(json.dumps({k: record[k] for k in ('condition', 'exit_code', 'integrity_unchanged',
                                               'forced_deadline', 'process_elapsed_seconds')}), flush=True)
        if (record['exit_code'] != 0 or record['forced_deadline'] or not record['integrity_unchanged']
                or any(k in record for k in ('runner_error', 'cleanup_error', 'adopted_cleanup_error'))):
            raise RuntimeError('run failed; remaining conditions were not executed')
    print('COMPLETE', flush=True)


if __name__ == '__main__':
    main()
