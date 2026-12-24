#!/usr/bin/env python3
"""Prepare private benchmark copies using only the existing workload and renderer. MIT."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil


EXTRA = r'''
600 CONSTANT PS-MAX-FRAMES
CREATE PS-TIMES PS-MAX-FRAMES 6 * CELLS ALLOT
CREATE PS-PCM PS-MAX-FRAMES 1024 * 2* ALLOT
VARIABLE PS-COUNT VARIABLE PS-ELAPSED VARIABLE PS-GAPS VARIABLE PS-LOST VARIABLE PS-UNDER
CREATE PS-STATE PT-STATE-BYTES ALLOT
: PS-APPEND { address frames -- }
 PS-COUNT @ frames + PS-MAX-FRAMES 1024 * > ABORT" generated PCM trace full"
 address PS-PCM PS-COUNT @ 2* + frames 2* MOVE frames PS-COUNT +! ;
: PS-FILE { address length path path-length | fid -- }
 path path-length W/O BIN CREATE-FILE THROW TO fid
 address length fid WRITE-FILE THROW fid CLOSE-FILE THROW ;
: PS-CPU-FILE { cpu path path-length | fid saved -- }
 R.A CPU-LIVE - 6 CELLS <> ABORT" CPU scalar layout changed"
 path path-length W/O BIN CREATE-FILE THROW TO fid
 CURRENT-CPU @ TO saved cpu CPU-SWITCH
 CYCLES 1 CELLS fid WRITE-FILE THROW
 R.A STATE-BYTES 6 CELLS - fid WRITE-FILE THROW
 saved CPU-SWITCH fid CLOSE-FILE THROW ;
: PS-DUMP ( -- )
 PS-PCM PS-COUNT @ 2* S" build/generated.pcm" PS-FILE
 PS-STATE PT-ENCODE PS-STATE PT-STATE-BYTES S" build/audio-state.bin" PS-FILE
 MAIN-CPU S" build/main-state.bin" PS-CPU-FILE
 SUB-CPU S" build/sub-state.bin" PS-CPU-FILE
 MAIN-CPU CPU-RAM CPU-FIELD @ 65536 S" build/main-ram.bin" PS-FILE
 SUB-CPU CPU-RAM CPU-FIELD @ 65536 S" build/sub-ram.bin" PS-FILE
 PS-TIMES NB-ROW @ 6 * CELLS S" build/timeline.bin" PS-FILE
 ." RESULT frames=" NB-ROW @ . ." elapsed-us=" PS-ELAPSED @ .
 ." emitted=" NB-EMITTED @ . ." gaps=" PS-GAPS @ . ." lost=" PS-LOST @ .
 ." underruns=" PS-UNDER @ . CR
 ." cpu_us,gen_us,flush_us,show_us,pace_us,total_us,emitted" CR
 NB-ROW @ 0 DO 7 0 DO NB-ROWS J 7 * I + CELLS + @ .
  I 6 < IF ." ," THEN LOOP CR LOOP ;
'''

TIME_STORES = r'''
 start PS-TIMES NB-ROW @ 6 * CELLS + !
 after-cpu PS-TIMES NB-ROW @ 6 * 1+ CELLS + !
 after-gen PS-TIMES NB-ROW @ 6 * 2 + CELLS + !
 after-flush PS-TIMES NB-ROW @ 6 * 3 + CELLS + !
 after-show PS-TIMES NB-ROW @ 6 * 4 + CELLS + !
 after-pace PS-TIMES NB-ROW @ 6 * 5 + CELLS + !
'''


def replace_once(text, old, new):
    if text.count(old) != 1:
        raise RuntimeError('Benchmark anchor changed: ' + old[:100])
    return text.replace(old, new)


def prepare(project, output):
    output.mkdir(parents=True, exist_ok=False)
    source = (project / 'prototypes/native-audio/bench.fs').read_text()
    workload = source[source.index(': NB-W '):source.index(': NB-SINK ')]
    codec = (project / 'prototypes/audio-task-state.fs').read_text()
    loopback = (project / 'prototypes/native-audio/loopback-trace.fs').read_text()
    source = replace_once(source, 'INCLUDE src/player.fs', 'INCLUDE src/player.fs\n' + codec)
    source = replace_once(source, 'CREATE NB-ROWS 18000 7 * CELLS ALLOT',
                          'CREATE NB-ROWS 600 7 * CELLS ALLOT\n' + EXTRA)
    source = replace_once(source, ': NB-SINK ( address frames -- ) DUP NB-EMITTED +! AUDIO-WRITE ;',
                          ': NB-SINK ( address frames -- ) DUP NB-EMITTED +! 2DUP PS-APPEND AUDIO-WRITE ;')
    start = source.index(': NB-REPORT ')
    end = source.index(': NB-CLEANUP ', start)
    source = source[:start] + r''': NB-REPORT ( -- )
 UTIME DROP NB-START @ - PS-ELAPSED !
 AUDIO-GAPS @ PS-GAPS ! AUDIO-LOST @ PS-LOST !
 AUDIO-HANDLE @ ?DUP IF PCM-UNDERRUNS THROW ELSE 0 THEN PS-UNDER ! ;
''' + source[end:]
    source = replace_once(source, ': NB-CLEANUP ( -- ) AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;',
                          ": NB-CLEANUP ( -- ) ['] AUDIO-DRAIN CATCH >R AUDIO-CLOSE PLAYER-WINDOW-CLOSE R> THROW ;")
    source = replace_once(source, 'DUP 1 18001 WITHIN', 'DUP 1 601 WITHIN')
    source = replace_once(source, 'NB-MAIN\nBYE',
                          ': PS-FINAL-MAIN ( -- ) NB-MAIN PS-DUMP LC-WRITES @ IF LC-DUMP THEN ;\nPS-FINAL-MAIN\nBYE')
    observed = replace_once(source, '1 NB-ROW +! ;', TIME_STORES + '1 NB-ROW +! ;')
    prepared = {}
    for name, benchmark, device in (
        ('gate-reference', source, False), ('gate-observed', observed, False),
        ('campaign', observed, True)):
        target = output / name
        shutil.copytree(project / 'src', target / 'src')
        shutil.copytree(project / 'roms', target / 'roms')
        (target / 'build').mkdir()
        audio = target / 'src/audio.fs'
        audio.write_text(loopback + '\n' + audio.read_text().replace('PCM-WRITE', 'LC-PCM-WRITE'))
        text = benchmark
        if not device:
            text = replace_once(text, 'FALSE PLAYER-HEADLESS ! FALSE PLAYER-MUTED !',
                                'TRUE PLAYER-HEADLESS ! TRUE PLAYER-MUTED !')
            text = replace_once(text, 'PLAYER-WINDOW-OPEN AUDIO-OPEN PLAYER-REBASE', 'PLAYER-REBASE')
            text = replace_once(text, 'PLAYER-SHOW UTIME DROP', 'UTIME DROP')
            text = replace_once(text, 'PLAYER-PACE UTIME DROP', 'UTIME DROP')
        if workload not in text:
            raise RuntimeError('Existing workload was changed')
        (target / 'bench.fs').write_text(text)
        prepared[name] = {str(p.relative_to(target)): hashlib.sha256(p.read_bytes()).hexdigest()
                          for p in target.rglob('*') if p.is_file()}
    result = dict(workload_sha256=hashlib.sha256(workload.encode()).hexdigest(), prepared=prepared)
    (output / 'prepared.json').write_text(json.dumps(result, indent=2))
    print(json.dumps(dict(output=str(output), workload_sha256=result['workload_sha256'], variants=list(prepared)), indent=2))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    prepare(args.project.resolve(), args.output.resolve())


if __name__ == '__main__':
    main()
