#!/usr/bin/env python3
"""Prepare private fixed-state component timing with count-only controls. MIT."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import shutil


def load_bench():
    spec = importlib.util.spec_from_file_location('fixed_bench', Path(__file__).with_name('prepare-fixed-synth-bench.py'))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def wrapper(name, argument, returns, mode):
    inputs = argument + ' ' if argument else ''
    if mode == 'counted':
        return (f': {name} {{ {inputs}-- {returns} }}\n'
                f' 1 DP-CALLS +! {inputs}DP-RAW-{name} ;\n')
    return (f': {name} {{ {inputs}| dp-start -- {returns} }}\n'
            f' 1 DP-CALLS +! NTIME DROP TO dp-start {inputs}DP-RAW-{name}\n'
            f' NTIME DROP dp-start - DP-NS +! ;\n')


def prepare(project, phases, output, component, mode):
    bench_tools = load_bench()
    if output == project or output.is_relative_to(project) or output.is_relative_to((project/'roms').resolve()):
        raise ValueError('output must be separate from project and ROM inputs')
    output.mkdir(parents=True, exist_ok=False)
    shutil.copytree(project/'src', output/'src')
    (output/'roms').symlink_to((project/'roms').resolve(), target_is_directory=True)
    (output/'build').mkdir()
    machine = output/'src/fm7.fs'
    source = machine.read_text()
    marker = 'ALSO EXTENSION ALSO FM7 DEFINITIONS\n'
    assert source.count(marker) == 1
    machine.write_text(source.replace(marker, marker+'VARIABLE DP-CALLS VARIABLE DP-NS\n'))
    if mode != 'baseline':
        if component == 'ssg-clocks':
            path = output/'src/fm-card.fs'
            source = path.read_text()
            old = ('FM-CARD-TONE SSG-TONE-CLOCK FM-CARD-NOISE SSG-NOISE-CLOCK\n'
                   '   FM-CARD-ENVELOPE SSG-ENVELOPE-CLOCK')
            assert source.count(old) == 2
            source = source.replace(old,'DP-CLOCKS')
            clocks = ': DP-RAW-DP-CLOCKS ( -- ) '+old+' ;\n'+wrapper('DP-CLOCKS','','',mode)
            source = source.replace(': FM-CARD-TO-INNER ', clocks+': FM-CARD-TO-INNER ')
            path.write_text(source)
        else:
            path, name, argument, returns = {
                'renderer': ('src/fm-card.fs','FM-CARD-RENDER-TO','dp-value',''),
                'fm-step': ('src/audio/fm-chip.fs','FM-CHIP-STEP','dp-value','sample'),
                'fm-clock': ('src/audio/fm-channel.fs','FM-CHANNEL-CLOCK-NATIVE','dp-value',''),
                'fm-sample': ('src/audio/fm-channel.fs','FM-CHANNEL-NATIVE-SAMPLE','dp-channel dp-fm','raw op1'),
                'fm-envelope': ('src/audio/fm-envelope.fs','FM-EG-CLOCK-VALIDATED','dp-value',''),
                'fm-phase': ('src/audio/fm-phase.fs','FM-PHASE-CLOCK-CACHED','dp-value',''),
                'ssg-sample': ('src/fm-card.fs','FM-CARD-RENDER-SSG-SAMPLE','','sample'),
                'psg-advance': ('src/synth.fs','SYNTH-PSG-TO','dp-value',''),
            }[component]
            path = output/path
            source = path.read_text()
            body = bench_tools.definition(source,name)
            if component == 'psg-advance' and 'tick silent |' in body:
                argument = 'dp-value dp-silent'
            raw = body.replace(': '+name+' ', ': DP-RAW-'+name+' ',1)
            source = source.replace(body,raw+'\n'+wrapper(name,argument,returns,mode),1)
            path.write_text(source)
    definitions = phases.read_text().replace('GH-MAIN BYE','')
    begin = definitions.index('VARIABLE START-US VARIABLE PREV-GAPS')
    warmup = definitions.index('S" roms/fm7" ROM-LOAD',begin)
    entry = definitions.index(': GH-MAIN ',warmup)
    definitions = definitions[:begin]+definitions[warmup:entry]
    (output/'definitions.fs').write_text(definitions)
    codec = project/'prototypes/audio-task-state.fs'
    text = bench_tools.BENCH.replace('INCLUDE codec.fs',codec.read_text())
    text = text.replace('CREATE BB-SEED', ': BB-SYNTH-TO ( tick -- ) SYNTH-TO ;\nCREATE BB-SEED',1)
    text = text.replace('BB-SEED PT-DECODE UTIME DROP TO started',
                        'BB-SEED PT-DECODE 0 DP-CALLS ! 0 DP-NS ! UTIME DROP TO started')
    text = text.replace('." TIME " I . elapsed . CR',
                        '." TIME " I . elapsed . CR\n ." DETAIL " I . DP-CALLS @ . DP-NS @ . CR')
    (output/'bench.fs').write_text(text)
    paths = [phases,codec,Path(__file__).resolve(),Path(__file__).with_name('prepare-fixed-synth-bench.py')]
    paths.extend(p for p in (project/'src').rglob('*') if p.is_file())
    manifest = dict(component=component,mode=mode,detail_unit='nanoseconds',inputs={str(p.resolve()):hashlib.sha256(p.read_bytes()).hexdigest() for p in paths},
                    policy='Existing workload; device-free; one timed component per copy; alias check is supplemented by cross-copy state/PCM equality.')
    (output/'manifest.json').write_text(json.dumps(manifest,indent=2))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('project','phases','output'):
        parser.add_argument('--'+name,type=Path,required=True)
    parser.add_argument('--component',choices=('renderer','fm-step','ssg-clocks','ssg-sample','psg-advance','fm-clock','fm-sample','fm-envelope','fm-phase'),required=True)
    parser.add_argument('--mode',choices=('baseline','counted','timed'),required=True)
    args = parser.parse_args()
    prepare(args.project.resolve(),args.phases.resolve(),args.output.resolve(),args.component,args.mode)


if __name__ == '__main__':
    main()
