"""Check the self-authored bus trace against both declared timer phases. MIT."""
from pathlib import Path


def compare_trace_contract(forth_path: Path, native_path: Path) -> dict:
    """Keep raw differences, and require every row to match its timing contract.

    This models bus-trace.fs only: all register writes occur at tick zero,
    Timer A=1023, Timer B=255, followed by one clear/disable at the last row.
    Forth starts Timer B with zero FM steps; the accepted native contract has
    already made one FM step at tick zero. BUSY must still match the baseline.
    """
    def read(path):
        cases = {}
        current = None
        for line in path.read_text(encoding='utf-8-sig').splitlines():
            if line.startswith('CASE '):
                current = tuple(map(int, line.split()[1:]))
                if current in cases:
                    raise ValueError('duplicate trace case')
                cases[current] = []
            elif line.strip():
                if current is None:
                    raise ValueError('trace row before case header')
                row = list(map(int, line.split()))
                if len(row) != 5:
                    raise ValueError('trace row must have five fields')
                cases[current].append(row)
        return cases

    forth, native = read(forth_path), read(native_path)
    expected_cases = [(reg, mode) for reg in (45, 46, 47) for mode in (5, 10, 15, 133)]
    if list(forth) != expected_cases or list(native) != expected_cases:
        raise ValueError('unexpected trace case sequence')
    errors, differences, rows = [], 0, 0
    for reg, mode in expected_cases:
        scale = {45: 6, 46: 3, 47: 2}[reg]
        period_a, period_b = 12 * scale, 16 * 12 * scale
        a, b = forth[reg, mode], native[reg, mode]
        if len(a) != 258 or len(b) != 258:
            raise ValueError('each case must have 258 trace rows')
        for index, (old, new) in enumerate(zip(a, b)):
            rows += 1
            differences += int(old != new)
            cpu = min(index, 256) * 11
            tick = cpu * 1228800 // 2000000
            busy = old[2] & ~3
            if new[2] & ~3 != busy:
                errors.append({'case': [reg, mode], 'row': index, 'field': 'non_timer_status'})
            for name, row, steps_at_zero in (('forth', old, 0), ('native', new, 1)):
                flags, deadlines = 0, []
                if index != 257:  # final row follows clear/disable of both timers
                    if mode & 1:
                        deadlines.append((tick // period_a + 1) * period_a)
                        if mode & 4 and tick >= period_a:
                            flags |= 1
                    if mode & 2:
                        first_b = (16 - steps_at_zero) * 12 * scale
                        if tick < first_b:
                            deadlines.append(first_b)
                        else:
                            deadlines.append(first_b + ((tick-first_b)//period_b+1)*period_b)
                        if mode & 8 and tick >= first_b:
                            flags |= 2
                next_cpu = ((min(deadlines)*2000000 + 1228799)//1228800
                            if deadlines else 9223372036854775807)
                expected = [cpu, tick, busy | flags, -1 if flags else 0, next_cpu]
                if row != expected:
                    errors.append({'case': [reg, mode], 'row': index, 'backend': name,
                                   'actual': row, 'expected': expected})
    return {'ok': not errors, 'rows_per_backend': rows, 'raw_different_rows': differences,
            'contracts': {'forth': 'no FM step before tick-0 writes',
                          'native': 'one FM step before tick-0 writes; MED uniform FM timing'},
            'errors': errors}
