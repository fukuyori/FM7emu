"""Compare timestamped WASAPI loopback packets with the PCM accepted by Sigma. MIT."""
from pathlib import Path
import argparse
import csv
import json
import re
import struct
import numpy as np

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('directory', type=Path)
parser.add_argument('--require-exact', action='store_true', help='return failure if the accepted PCM is not exactly present with valid capture continuity')
args = parser.parse_args()

def read_wave(path):
    raw = path.read_bytes()
    assert raw[:4] == b'RIFF' and raw[8:12] == b'WAVE'
    chunks, pos = {}, 12
    while pos + 8 <= len(raw):
        name, size = struct.unpack_from('<4sI', raw, pos)
        chunks[name] = raw[pos+8:pos+8+size]
        pos += 8 + size + (size & 1)
    fmt = chunks[b'fmt ']
    encoding, channels, rate, _, align, bits = struct.unpack_from('<HHIIHH', fmt)
    if encoding == 65534:
        encoding = struct.unpack_from('<I', fmt, 24)[0]
    if encoding == 3 and bits == 32:
        data = np.frombuffer(chunks[b'data'], '<f4').astype(np.float64)
    elif encoding == 1 and bits == 16:
        data = np.frombuffer(chunks[b'data'], '<i2').astype(np.float64) / 32768
    else:
        raise ValueError(f'unhandled format {encoding}/{bits}')
    assert align == channels * bits // 8
    return data.reshape(-1, channels), rate

def zero_runs(signal, minimum):
    mask = np.asarray(signal == 0, dtype=np.int8)
    edges = np.diff(np.r_[0, mask, 0])
    return [{'start_frame': int(a), 'frames': int(b-a)}
            for a, b in zip(np.flatnonzero(edges == 1), np.flatnonzero(edges == -1)) if b-a >= minimum]

def position_gaps(packets):
    return [{'packet': int(b['packet']), 'frames': int(b['device_position'] - a['device_position'] - a['frames'])}
            for a, b in zip(packets, packets[1:]) if b['device_position'] != a['device_position'] + a['frames']]

def block_trace(reference, segment, block=240):
    """Track exact 5ms source blocks; all-zero prefixes are explicitly ambiguous."""
    scaled = segment * 32768
    if not np.array_equal(scaled, np.rint(scaled)):
        return {'available': False, 'reason': 'captured samples are not exact S16 values'}
    source = np.rint(reference * 32768).astype('<i2')
    recorded = np.rint(scaled).astype('<i2')
    lookup = {}
    for index in range(len(source)//block):
        lookup.setdefault(source[index*block:(index+1)*block].tobytes(), []).append(index)
    cursor, inserted, correspondence, unknown = None, [], [], []
    for index in range(len(recorded)//block):
        part = recorded[index*block:(index+1)*block]
        candidates = lookup.get(part.tobytes(), [])
        if cursor is not None and cursor in candidates:
            cursor += 1
        elif not np.any(part) and cursor is not None and np.any(source[cursor*block:(cursor+1)*block]):
            inserted.append(index)
        elif len(candidates) == 1 and np.any(part):
            matched = candidates[0]
            correspondence.append({'recorded_block': index, 'source_block': matched,
                                   'previous_expected_source_block': cursor})
            cursor = matched+1
        elif cursor is not None:
            unknown.append(index)
    groups = []
    for index in inserted:
        if groups and groups[-1]['start_block']+groups[-1]['blocks'] == index:
            groups[-1]['blocks'] += 1
        else:
            groups.append({'start_block': index, 'blocks': 1})
    return {'available': True, 'block_frames': block, 'inserted_zero_frames_after_source_start': len(inserted)*block,
            'inserted_zero_intervals': groups, 'source_correspondence_changes': correspondence,
            'unmatched_blocks': unknown, 'note': 'Exact block content matching; no source identity is assigned to the ambiguous leading silence.'}

def align(reference, signal):
    n, m = len(reference), len(signal)
    assert m >= n and np.var(reference) > 0
    centered = reference - np.mean(reference)
    length = 1 << (n + m - 2).bit_length()
    convolution = np.fft.irfft(np.fft.rfft(signal, length) * np.fft.rfft(centered[::-1], length), length)
    dot = convolution[n-1:m]
    sums = np.r_[0.0, np.cumsum(signal)]
    squares = np.r_[0.0, np.cumsum(signal*signal)]
    variance = (squares[n:] - squares[:-n]) - (sums[n:] - sums[:-n])**2 / n
    denom = np.sqrt(np.maximum(variance, 0) * np.dot(centered, centered))
    correlations = np.divide(dot, denom, out=np.zeros_like(dot), where=denom > 0)
    lag = int(np.argmax(np.abs(correlations)))
    segment = signal[lag:lag+n]
    gain = float(np.dot(centered, segment - np.mean(segment)) / np.dot(centered, centered))
    offset = float(np.mean(segment) - gain * np.mean(reference))
    residual = segment - (gain*reference + offset)
    return lag, {'correlation': float(correlations[lag]), 'gain': gain, 'dc_offset': offset,
                 'rms': float(np.sqrt(np.mean(segment*segment))),
                 'peak': float(np.max(np.abs(segment))),
                 'residual_rms': float(np.sqrt(np.mean(residual*residual)))}

results = []
manifest = json.loads((args.directory / 'manifest.json').read_text(encoding='utf-8'))
for run in manifest['runs']:
    path = args.directory / f"{run['index']}-{run['variant']}"
    packets = [json.loads(line) for line in (path / 'packets.jsonl').read_text(encoding='utf-8').splitlines()]
    captured, rate = read_wave(path / 'capture.wav')
    reference = np.frombuffer((path / 'accepted.pcm').read_bytes(), '<i2').astype(np.float64) / 32768
    assert rate == 48000, 'explicit resampling would be required for a different endpoint rate'
    assert len(captured) == sum(p['frames'] for p in packets)
    text = (path / 'child.log').read_text(encoding='utf-8-sig')
    section = text.split('PCM-WRITES-BEGIN', 1)[1].split('PCM-WRITES-END', 1)[0].strip()
    writes = [{k: int(v.strip()) for k, v in row.items()} for row in csv.DictReader(section.splitlines())]
    total = 0
    for write in writes:
        assert write['pcm_frame'] == total and 0 <= write['accepted'] <= write['requested']
        assert write['ior'] == 0
        total += write['accepted']
    assert total == len(reference)
    signal = np.mean(captured, axis=1)
    lag, metrics = align(reference, signal)
    channel_matches = [int(np.count_nonzero(captured[lag:lag+len(reference), c] == reference))
                       for c in range(captured.shape[1])]
    segment = signal[lag:lag+len(reference)]
    minimum = rate//200  # Report >=5ms here; exact comparison has no tolerance.
    zeros = zero_runs(segment, minimum)
    all_zeros = zero_runs(segment, 1)
    unexpected = [z for z in zeros if np.any(reference[z['start_frame']:z['start_frame']+z['frames']] != 0)]
    unexpected_any = [z for z in all_zeros if np.any(reference[z['start_frame']:z['start_frame']+z['frames']] != 0)]
    active_packets = [p for p in packets if p['wav_frame'] < lag+len(reference) and p['wav_frame']+p['frames'] > lag]
    # A removed packet must be reported as unobserved data, independently of flags.
    removed = len(packets)//2
    fault_gaps = position_gaps(packets[:removed] + packets[removed+1:])
    assert any(g['frames'] >= packets[removed]['frames'] for g in fault_gaps)
    # A synthetic zero interval in a private numeric copy must be detected.
    injection = len(reference)//2
    width = rate//10
    assert np.any(reference[injection:injection+width] != 0)
    artificial = segment.copy()
    artificial[injection:injection+width] = 0
    injected_runs = zero_runs(artificial, minimum)
    assert any(z['start_frame'] <= injection and z['start_frame']+z['frames'] >= injection+width for z in injected_runs)
    # The repaired waveOut path has also reported 36..80-frame intervals.
    # Verify those remain visible below the 5ms display threshold.
    small_start = injection + int(np.flatnonzero(reference[injection:] != 0)[0])
    for small_width in (36, 80):
        artificial_small = segment.copy()
        artificial_small[small_start:small_start+small_width] = 0
        assert any(z['start_frame'] <= small_start and z['start_frame']+z['frames'] >= small_start+small_width
                   for z in zero_runs(artificial_small, 1))
    # A dropped 80ms device tail must fail full-reference equality.
    assert np.any(reference[-3840:] != 0)
    truncated = signal.copy()
    truncated[lag+len(reference)-3840:lag+len(reference)] = 0
    truncated_lag, _ = align(reference, truncated)
    assert not np.array_equal(reference, truncated[truncated_lag:truncated_lag+len(reference)])
    block_injection = (len(reference)//2//240)*240
    inserted = np.r_[reference[:block_injection], np.zeros(4800), reference[block_injection:]]
    block_control = block_trace(reference, inserted)
    assert block_control['available'] and block_control['inserted_zero_frames_after_source_start'] == 4800
    def frame_qpc(frame):
        packet = next(p for p in packets if p['wav_frame'] <= frame < p['wav_frame']+p['frames'])
        return packet['qpc_100ns'] + (frame-packet['wav_frame'])*10_000_000/rate
    # Read-time QPC/UTC pairs calibrate Sigma's UTIME (Unix us) to packet QPC.
    utc_minus_qpc = np.asarray([p['read_unix_us']*10 - p['read_qpc_100ns'] for p in packets], dtype=np.float64)
    first_write_qpc = writes[0]['start_us']*10 - float(np.median(utc_minus_qpc))
    exit_timing = {}
    end_match = re.search(r'^LC-END-STATE queued=\s*(\d+)\s+underruns=\s*(\d+)', text, re.MULTILINE)
    end_state = ({'queued': int(end_match[1]), 'underruns': int(end_match[2])} if end_match else {})
    markers = dict((name, int(us)) for name, us in re.findall(r'^LC-(DRAIN|CLOSE)-BEGIN us=\s*(\d+)', text, re.MULTILINE))
    if markers:
        assert set(markers) == {'DRAIN', 'CLOSE'}
        close_qpc = markers['CLOSE']*10 - float(np.median(utc_minus_qpc))
        exit_timing = {'engine_drain_ms': (markers['CLOSE']-markers['DRAIN'])/1000,
                       'close_to_observed_child_exit_ms': (run['child_ended_qpc_100ns']-close_qpc)/10000,
                       'limit': 'Includes window cleanup/runtime shutdown; child exit observed by a 2ms polling recorder, UTC/QPC calibration also contributes error.'}
    summary_line = next(line for line in text.splitlines() if line.startswith('RESULT '))
    counters = {k: int(v) for k,v in re.findall(r'([\w-]+)=\s*(-?\d+)', summary_line)}
    item = {'run': run['index'], 'variant': run['variant'], 'accepted_frames': total,
            'recorded_frames': len(captured), 'write_calls': len(writes), 'alignment_wav_frame': lag,
            'metrics': metrics, 'zero_run_minimum_frames': minimum, 'zero_runs': zeros,
            'exact_frames_per_channel': channel_matches,
            'all_reference_samples_exact_in_all_channels': all(n == len(reference) for n in channel_matches),
            'source_block_trace': block_trace(reference, captured[lag:lag+len(reference), 0]),
            'channels_identical_during_reference': bool(np.all(captured[lag:lag+len(reference)] == captured[lag:lag+len(reference), :1])),
            'unexpected_zero_runs': unexpected, 'all_zero_runs': all_zeros,
            'unexpected_zero_runs_any_length': unexpected_any, 'position_gaps': position_gaps(packets),
            'startup_discontinuity_packets': [p['packet'] for p in packets if p['flags'] & 1 and p['wav_frame']+p['frames'] <= lag],
            'discontinuities_during_reference': [p['packet'] for p in active_packets if p['flags'] & 1],
            'timestamp_errors_during_reference': [p['packet'] for p in active_packets if p['flags'] & 4],
            'utc_qpc_offset_spread_us': float(np.ptp(utc_minus_qpc)/10),
            'first_write_to_reference_start_ms': float((frame_qpc(lag)-first_write_qpc)/10000),
            'exit_timing': exit_timing,
            'post_drain_state': end_state,
            'pcm_counters_before_drain': counters,
            'endpoint_unchanged': run['endpoint_before'] == run['endpoint_after'],
            'default_endpoint_unchanged': (run['default_endpoint_after'] == run['endpoint_before']['id']) if 'default_endpoint_after' in run else None,
            'detector_controls': {'removed_packet_detected': True, 'synthetic_100ms_zero_detected': True,
                                  'synthetic_36frame_zero_detected': True, 'synthetic_80frame_zero_detected': True,
                                  'synthetic_80ms_tail_truncation_detected': True,
                                  'synthetic_100ms_source_block_gap_detected': True},
            'limit': 'Digital output at the selected render endpoint, not physical speaker output or subjective listening. No waveform tolerance is asserted.'}
    item['accepted_pcm_exact_at_endpoint'] = bool(item['all_reference_samples_exact_in_all_channels']
        and not item['position_gaps'] and not item['discontinuities_during_reference']
        and not item['timestamp_errors_during_reference'] and item['endpoint_unchanged']
        and item['default_endpoint_unchanged'] and run['recorder_exit'] == 0
        and run['child_exit'] == 0 and run['error'] is None and run['inputs_unchanged'])
    results.append(item)
    print(run['index'], run['variant'], 'r=', round(metrics['correlation'], 8), 'gain=', round(metrics['gain'], 8),
          'exact_channels=', channel_matches, 'unexpected_zero_runs=', len(unexpected),
          'capture_gaps=', len(item['position_gaps']), flush=True)
(args.directory / 'analysis.json').write_text(json.dumps({'runs': results}, indent=2), encoding='utf-8')
if args.require_exact and not all(run['accepted_pcm_exact_at_endpoint'] for run in results):
    raise SystemExit(1)
