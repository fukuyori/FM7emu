#!/usr/bin/env python3
"""Validate macOS tap raw buffers and compare stereo PCM exactly. MIT."""
import argparse
import importlib.util
import json
import hashlib
import re
import math
from pathlib import Path
import numpy as np

_spec = importlib.util.spec_from_file_location('linux_audio_analysis', Path(__file__).with_name('analyze-linux-native-audio.py'))
_linux = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_linux)
trace_result = _linux.trace_result


def require(condition, message):
    if not condition:
        raise ValueError(message)


def integer(value, name, minimum=0):
    require(type(value) is int and value >= minimum, f'invalid {name}')
    return value


def decode(metadata, raw):
    """Return float64 values without quantization/resampling, plus clock evidence."""
    require(metadata.get('captureCompleted') is True, 'captureCompleted is not true')
    require(metadata.get('storageFailure') == 0, 'capture storage failure')
    require(metadata.get('cleanupErrors') == [], 'cleanup failed or absent')
    require(metadata.get('formatUnchanged') is True and metadata['format'] == metadata['finalFormat'], 'ASBD changed')
    if metadata.get('tapKind') == 'deviceStreamOfProcesses':
        require(metadata.get('aggregateInputFormatUnchanged') is True
                and metadata.get('aggregateInputFormat') == metadata['format']
                and metadata.get('aggregateInputFinalFormat') == metadata['format'],
                'aggregate IOProc ASBD differs from tap ASBD')
        require(metadata.get('aggregateClock') == 'defaultOutputMainSubDevice'
                and metadata.get('tapDriftCompensation') is False
                and metadata.get('physicalOutputZeroed') is True
                and metadata.get('tapStreamIndex') == 0,
                'unexpected device-stream capture topology')
        uid = metadata.get('defaultOutputUID')
        require(isinstance(uid, str) and bool(uid)
                and metadata.get('tapDeviceUID') == uid
                and metadata.get('aggregateMainSubDeviceUID') == uid
                and metadata.get('aggregateFinalMainSubDeviceUID') == uid
                and metadata.get('formatNotifications') == 0,
                'capture clock/device changed or format notification received')
    for device in ('Input', 'Output'):
        before = integer(metadata.get(f'default{device}Before'), f'default {device}', 1)
        require(before == metadata.get(f'default{device}After'), f'default {device} changed')
    f = metadata['format']
    require(f.get('formatID') == int.from_bytes(b'lpcm', 'big'), 'not linear PCM')
    require(f.get('sampleRate') == 48000 and f.get('channelsPerFrame') == 2, '48k stereo required; no resampling')
    flags = integer(f.get('formatFlags'), 'format flags')
    # Supported flags: float, big endian, signed integer, packed, noninterleaved.
    require(flags & ~47 == 0 and flags & 8, 'unsupported PCM layout/flags (packed required)')
    bits = integer(f.get('bitsPerChannel'), 'bits per channel')
    floating, signed, planar = bool(flags & 1), bool(flags & 4), bool(flags & 32)
    require((floating and not signed and bits in (32, 64)) or (signed and not floating and bits in (16, 32)), 'unsupported PCM representation')
    sample_bytes = bits // 8
    frame_bytes = sample_bytes * (1 if planar else 2)
    require(f.get('bytesPerFrame') == frame_bytes and f.get('framesPerPacket') == 1
            and f.get('bytesPerPacket') == frame_bytes and f.get('reserved') == 0, 'ASBD byte/packet layout mismatch')
    dtype = np.dtype(('>' if flags & 2 else '<') + ('f' if floating else 'i') + str(sample_bytes))
    records = metadata.get('records')
    require(isinstance(records, list) and records, 'empty records')
    require(integer(metadata.get('rawBytes'), 'rawBytes') == len(raw), 'raw byte count mismatch')
    callback_count = integer(metadata.get('callbacks'), 'callbacks', 1)
    cursor, position, total_frames = 0, 0, 0
    pieces, previous_time, previous_frames = [], None, None
    sample_intervals = host_intervals = 0
    for callback in range(callback_count):
        require(position < len(records), 'missing callback')
        first = records[position]
        count = integer(first.get('buffers'), 'buffer count', 1)
        require(count == (2 if planar else 1), 'unknown buffer/channel layout')
        group = records[position:position + count]
        require(len(group) == count, 'partial callback')
        arrays = []
        for index, record in enumerate(group):
            require(record.get('callback') == callback and record.get('buffer') == index
                    and record.get('buffers') == count, 'callback/buffer ordering mismatch')
            require(record.get('channels') == (1 if planar else 2), 'buffer channel count mismatch')
            size = integer(record.get('bytes'), 'buffer bytes', 1)
            require(record.get('offset') == cursor and size % frame_bytes == 0
                    and cursor + size <= len(raw), 'raw offset/size mismatch')
            for name in ('now', 'inputTime', 'outputTime'):
                stamp = record.get(name)
                require(isinstance(stamp, dict), 'missing timestamp')
                valid = integer(stamp.get('flags'), 'timestamp flags')
                require(valid & ~31 == 0, 'unknown timestamp flags')
                if valid & 1:
                    require(isinstance(stamp.get('sampleTime'), (int, float)) and math.isfinite(stamp['sampleTime']), 'invalid sampleTime')
                if valid & 2:
                    require(str(stamp.get('hostTime')).isdigit(), 'invalid hostTime')
                require(stamp == first.get(name), 'timestamps differ within callback')
            array = np.frombuffer(raw, dtype=dtype, count=size // sample_bytes, offset=cursor)
            arrays.append(array.reshape(-1, 1 if planar else 2))
            cursor += size
        require(all(len(a) == len(arrays[0]) for a in arrays), 'planar frame count mismatch')
        frames = len(arrays[0])
        time = first['inputTime']
        require(time['flags'] & 3, 'input timestamp has neither valid sample nor host time')
        if previous_time is not None:
            require((time['flags'] & 3) == (previous_time['flags'] & 3), 'input timestamp validity changed')
            if time['flags'] & 1:
                require(time['sampleTime'] == previous_time['sampleTime'] + previous_frames, 'input sampleTime gap/overlap')
                sample_intervals += 1
            if time['flags'] & 2:
                require(int(time['hostTime']) > int(previous_time['hostTime']), 'input hostTime not strictly increasing')
                host_intervals += 1
        previous_time, previous_frames = time, frames
        block = np.concatenate(arrays, axis=1) if planar else arrays[0]
        block = block.astype(np.float64)
        require(np.isfinite(block).all(), 'nonfinite PCM values')
        if not floating:
            block /= 2 ** (bits - 1)
        pieces.append(block)
        total_frames += frames
        position += count
    require(position == len(records) and cursor == len(raw), 'unconsumed records/raw bytes')
    return np.concatenate(pieces), dict(callbacks=callback_count, frames=total_frames,
        sample_time_intervals_checked=sample_intervals, host_time_intervals_checked=host_intervals,
        limitation='Tap input timestamps are not DAC presentation timestamps. Host time monotonicity alone does not establish frame continuity.')


def channel_result(expected, captured):
    require(len(expected) >= 128 and np.any(expected), 'accepted trace too short or all zero')
    anchor = int(np.flatnonzero(expected)[0])
    require(anchor + 128 <= len(expected), 'insufficient nonzero anchor length')
    needle = expected[anchor:anchor + 128]
    hits = [int(at) - anchor for at in np.flatnonzero(captured == needle[0])
            if at + 128 <= len(captured) and np.array_equal(captured[at:at + 128], needle)]
    if len(hits) != 1:
        return dict(exact=False, error='exact alignment anchor absent or ambiguous', anchor_hits=len(hits))
    offset = hits[0]
    if offset < 0:
        return dict(exact=False, error='accepted prefix missing', offset_frames=offset)
    observed = captured[offset:offset + len(expected)]
    mismatches = np.flatnonzero(observed != expected[:len(observed)])
    return dict(exact=len(observed) == len(expected) and len(mismatches) == 0,
        offset_frames=offset, compared_frames=len(observed), missing_tail_frames=len(expected) - len(observed),
        mismatch_frames=len(mismatches), first_mismatch=int(mismatches[0]) if len(mismatches) else None,
        tail_frames_compared=min(128, len(observed)) if len(observed) == len(expected) else 0)


def identity(metadata, expected_pid):
    require(isinstance(metadata, dict), "capture metadata must be an object")
    integer(expected_pid, "manifest child_pid", 1)
    require(integer(metadata.get("pid"), "capture pid", 1) == expected_pid, "capture PID differs from manifest child_pid")
    integer(metadata.get("processObject"), "capture processObject", 1)


def analyze_run(folder, frames, expected_pid):
    metadata = json.loads((folder / 'capture/capture.json').read_text(encoding='utf-8'))
    identity(metadata, expected_pid)
    captured, clocks = decode(metadata, (folder / 'capture/buffers.raw').read_bytes())
    accepted = (folder / 'accepted.pcm').read_bytes()
    require(len(accepted) % 2 == 0, 'partial accepted S16 sample')
    expected = np.frombuffer(accepted, dtype='<i2').astype(np.float64) / 32768
    channels = [channel_result(expected, captured[:, ch]) for ch in range(2)]
    trace = trace_result((folder / 'child.log').read_text(encoding='utf-8', errors='replace'), len(expected))
    require(trace.get('counters', {}).get('measurement_end', {}).get('frames') == frames, 'RESULT frame count mismatch')
    aligned = all(c['exact'] for c in channels)
    same_offset = aligned and channels[0]['offset_frames'] == channels[1]['offset_frames']
    return dict(run=folder.name, exact=bool(aligned and same_offset and trace['valid']), channels=channels,
        evidence_sha256={str(path.relative_to(folder)): hashlib.sha256(path.read_bytes()).hexdigest()
                         for path in [folder / 'accepted.pcm', folder / 'child.log', folder / 'capture/capture.json', folder / 'capture/buffers.raw']},
        stereo_offsets_equal=bool(same_offset), accepted_frames=len(expected), capture_frames=len(captured), clocks=clocks, trace=trace)


def valid_hashes(value):
    return isinstance(value, dict) and bool(value) and all(
        isinstance(k, str) and bool(k) and isinstance(v, str) and re.fullmatch(r'[0-9a-f]{64}', v)
        for k, v in value.items())


def manifest_result(m):
    require(isinstance(m, dict), "manifest must be an object")
    require(isinstance(m.get("runs"), list) and all(isinstance(r, dict) for r in m["runs"]), "manifest runs must be objects")
    runs = m.get('runs', [])
    expected_order = [(1, 'forth'), (2, 'native'), (3, 'native'), (4, 'forth')]
    complete = (m.get('completed') is True and not m.get('error')
        and [(r.get('index'), r.get('variant')) for r in runs] == expected_order
        and valid_hashes(m.get('inputs')) and all(valid_hashes(r.get('inputs')) for r in runs)
        and type(m.get('frames')) is int and m['frames'] > 0 and m.get('exit_mode') in ('queued', 'stop1')
        and all(r.get('completed') is True and not r.get('error') and r.get('child_exit') == 0
            and r.get('recorder_exit') == 0 and type(r.get('child_pid')) is int and r['child_pid'] > 0
            and all(r.get(key) is True for key in ('accepted_exists', 'inputs_unchanged', 'fixed_inputs_unchanged', 'recorder_alive_after_tail')) for r in runs))
    state = bool(m.get('state_before')) and m.get('state_before') == m.get('state_after') and m.get('state_unchanged') is True
    return bool(complete), bool(state)


def analyze(folder):
    m = json.loads((folder / 'manifest.json').read_text(encoding='utf-8'))
    complete, state = manifest_result(m)
    results = []
    # Do not derive paths from untrusted/unfinished manifest entries.
    for index, variant in [(1, 'forth'), (2, 'native'), (3, 'native'), (4, 'forth')]:
        run = folder / f'{index}-{variant}'
        try:
            manifest_runs = m.get('runs', [])
            matching = [r for r in manifest_runs if r.get('index') == index and r.get('variant') == variant]
            require(len(matching) == 1, 'missing or duplicate manifest run')
            results.append(analyze_run(run, m.get('frames'), matching[0].get('child_pid')))
        except (OSError, ValueError, KeyError, TypeError, OverflowError) as error:
            results.append(dict(run=run.name, exact=False, error=str(error)))
    return dict(exact=bool(complete and state and all(r['exact'] for r in results)),
        campaign_completed=complete, state_unchanged=state, runs=results,
        hash_evidence='Source SHA256 records and unchanged gates required; absolute Mac input paths are not reread by this offline analyzer.',
        comparison='Exact numeric equality to S16/32768 on both channels; no tolerance, normalization or resampling.')


def self_test():
    import copy
    expected = np.random.default_rng(3518).integers(-30000, 30000, 2000, dtype=np.int16).astype(np.float64) / 32768
    captured = np.r_[np.zeros(200), expected, np.zeros(100)]
    assert channel_result(expected, captured)['exact']
    assert not channel_result(expected, captured[:1800])['exact']
    assert not channel_result(expected, np.r_[captured[:900], np.zeros(7), captured[900:]])['exact']
    assert not channel_result(expected, captured * 0.5)['exact']
    for planar in (False, True):
        for floating, bits in ((True, 32), (True, 64), (False, 16), (False, 32)):
            dtype = ('f' if floating else 'i') + str(bits // 8)
            blocks, records, offset = [], [], 0
            for callback, start in enumerate((0, 1000)):
                pair = np.column_stack([expected[start:start + 1000]] * 2)
                value = pair if floating else pair * 2 ** (bits - 1)
                buffers = [value[:, 0], value[:, 1]] if planar else [value]
                for index, buffer in enumerate(buffers):
                    raw = buffer.astype('<' + dtype).tobytes()
                    t = dict(flags=3, sampleTime=start, hostTime=str(start + 1))
                    records.append(dict(callback=callback, buffer=index, buffers=len(buffers), channels=1 if planar else 2,
                        offset=offset, bytes=len(raw), now=t, inputTime=t, outputTime=t))
                    blocks.append(raw); offset += len(raw)
            frame_bytes = bits // 8 * (1 if planar else 2)
            fmt = dict(formatID=int.from_bytes(b'lpcm', 'big'), sampleRate=48000, channelsPerFrame=2,
                formatFlags=8 | (1 if floating else 4) | (32 if planar else 0), bitsPerChannel=bits,
                bytesPerFrame=frame_bytes, bytesPerPacket=frame_bytes, framesPerPacket=1, reserved=0)
            m = dict(captureCompleted=True, storageFailure=0, cleanupErrors=[], formatUnchanged=True, format=fmt,
                finalFormat=copy.deepcopy(fmt), defaultInputBefore=1, defaultInputAfter=1, defaultOutputBefore=2,
                defaultOutputAfter=2, rawBytes=offset, callbacks=2, records=records)
            raw = b''.join(blocks)
            decoded, _ = decode(m, raw)
            assert np.array_equal(decoded, np.column_stack([expected] * 2))
            device = dict(copy.deepcopy(m), tapKind='deviceStreamOfProcesses',
                aggregateInputFormat=copy.deepcopy(fmt), aggregateInputFinalFormat=copy.deepcopy(fmt),
                aggregateInputFormatUnchanged=True, aggregateClock='defaultOutputMainSubDevice',
                tapDriftCompensation=False, physicalOutputZeroed=True, tapStreamIndex=0,
                defaultOutputUID='test-output', tapDeviceUID='test-output',
                aggregateMainSubDeviceUID='test-output', aggregateFinalMainSubDeviceUID='test-output',
                formatNotifications=0)
            assert np.array_equal(decode(device, raw)[0], decoded)
            for mutate in (lambda x: x['aggregateInputFormat'].update(sampleRate=44100),
                           lambda x: x['aggregateInputFinalFormat'].update(channelsPerFrame=1),
                           lambda x: x.update(aggregateInputFormatUnchanged=False),
                           lambda x: x.update(tapDriftCompensation=True),
                           lambda x: x.update(formatNotifications=1),
                           lambda x: x.update(aggregateFinalMainSubDeviceUID='other-device')):
                broken = copy.deepcopy(device); mutate(broken)
                try:
                    decode(broken, raw)
                except ValueError:
                    pass
                else:
                    raise AssertionError('invalid device-stream capture accepted')
            big = copy.deepcopy(m)
            big['format']['formatFlags'] |= 2
            big['finalFormat']['formatFlags'] |= 2
            big_raw = np.frombuffer(raw, dtype='<' + dtype).astype('>' + dtype).tobytes()
            assert np.array_equal(decode(big, big_raw)[0], decoded)
            for mutate in (lambda x: x['records'][0].update(offset=1),
                           lambda x: x['records'][-1]['inputTime'].update(sampleTime=1001),
                           lambda x: x['format'].update(bytesPerFrame=99),
                           lambda x: (x['format'].update(formatFlags=24), x['finalFormat'].update(formatFlags=24)),
                           lambda x: x.update(captureCompleted=False),
                           lambda x: x.update(storageFailure=1),
                           lambda x: x['records'][0].update(bytes=0),
                           lambda x: x['records'][-1]['inputTime'].update(hostTime='1'),
                           lambda x: x.update(defaultOutputAfter=3)):
                broken = copy.deepcopy(m); mutate(broken)
                try:
                    decode(broken, raw)
                except ValueError:
                    pass
                else:
                    raise AssertionError('broken capture accepted')
    runs = [dict(index=i, variant=v, completed=True, child_exit=0, recorder_exit=0, child_pid=i,
        accepted_exists=True, inputs_unchanged=True, fixed_inputs_unchanged=True, recorder_alive_after_tail=True, inputs={'file': 'a' * 64})
        for i, v in [(1, 'forth'), (2, 'native'), (3, 'native'), (4, 'forth')]]
    m = dict(completed=True, runs=runs, frames=300, exit_mode='stop1', inputs={'file': 'a' * 64}, state_before={'volume': 30},
             state_after={'volume': 30}, state_unchanged=True)
    assert manifest_result(m) == (True, True)
    for broken in [dict(m, completed=False), dict(m, runs=runs[:3]), dict(m, inputs={}), dict(m, exit_mode='unknown'), dict(m, state_after={'volume': 31})]:
        assert manifest_result(broken) != (True, True)
    identity({'pid': 123, 'processObject': 45}, 123)
    for metadata, pid in [({'pid': 124, 'processObject': 45}, 123),
                          ({'processObject': 45}, 123), ({'pid': 123}, 123),
                          ({'pid': 123, 'processObject': 45}, None),
                          ({'pid': 123, 'processObject': 0}, 123)]:
        try:
            identity(metadata, pid)
        except ValueError:
            pass
        else:
            raise AssertionError('invalid capture identity accepted')
    no_pid = copy.deepcopy(m)
    del no_pid['runs'][0]['child_pid']
    assert not manifest_result(no_pid)[0]
    print('Self-test passed: float32/64, s16/s32, planar/interleaved, exact/tail/zero insertion, layout/time/capture/manifest/PID failures')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path, nargs='?')
    parser.add_argument('--self-test', action='store_true')
    args = parser.parse_args()
    if args.self_test:
        self_test(); return 0
    if args.folder is None:
        parser.error('campaign folder required')
    try:
        result = analyze(args.folder)
    except (OSError, ValueError, KeyError, TypeError) as error:
        result = dict(exact=False, error=str(error))
    rendered = json.dumps(result, indent=2, allow_nan=False)
    (args.folder / 'analysis.json').write_text(rendered + '\n', encoding='utf-8')
    print(rendered)
    return 0 if result['exact'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
