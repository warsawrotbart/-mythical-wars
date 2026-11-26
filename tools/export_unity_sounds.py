#!/usr/bin/env python3
"""Copies the sounds of the Unity version from the Kenney sets (CC0); the licences lie beside them.

  py -3 -I tools/export_unity_sounds.py <folder>   kenney_casino-audio.zip, kenney_rpg-audio.zip, kenney_impact-sounds.zip,
                                                   kenney_interface-sounds.zip from kenney.nl
Only the listed paths are read from the archives, in memory. Writes Sound/<Group>-<n>.ogg, the licences and Sources.txt,
leaves .meta to Unity; an extra .ogg in Sound/ is listed (exit 1), nothing is deleted.
"""
from __future__ import annotations
import contextlib, struct, sys, zipfile
from pathlib import Path

TARGET = Path(__file__).resolve().parents[1] / 'unity/Assets/MythicalWars/Sound'
MAX_SECONDS = 2.0
SETS = {
    'casino': ('kenney_casino-audio.zip', 'Kenney-Casino-Audio-License.txt'),
    'rpg': ('kenney_rpg-audio.zip', 'Kenney-RPG-Audio-License.txt'),
    'impact': ('kenney_impact-sounds.zip', 'Kenney-Impact-Sounds-License.txt'),
    'interface': ('kenney_interface-sounds.zip', 'Kenney-Interface-Sounds-License.txt'),
}
# Group -> (set, file in Audio/) by variant; the table "Звуки" of openspec/changes/add-battle-sound/design.md.
SOUNDS = [
    ('Hover', [('interface', 'tick_001')]),
    ('Click', [('interface', 'click_003')]),
    ('Denied', [('interface', 'error_004')]),
    ('Open', [('interface', 'open_001')]),
    ('CardPlay', [('casino', 'card-place-1'), ('casino', 'card-place-3')]),
    ('CardDraw', [('casino', 'card-slide-1'), ('casino', 'card-slide-5')]),
    ('CardBurn', [('casino', 'card-shove-2')]),
    ('Spell', [('interface', 'maximize_003')]),
    ('Weapon', [('rpg', 'drawKnife1')]),
    ('HeroPower', [('impact', 'impactBell_heavy_003')]),
    ('Attack', [('rpg', 'knifeSlice')]),
    ('Summon', [('impact', 'impactWood_heavy_000')]),
    ('HitLight', [('impact', 'impactPunch_medium_000'), ('impact', 'impactPunch_medium_002')]),
    ('HitHeavy', [('impact', 'impactPunch_heavy_001')]),
    ('HitCrushing', [('impact', 'impactPlate_heavy_000')]),
    ('Death', [('impact', 'impactSoft_heavy_001')]),
    ('Heal', [('interface', 'glass_001')]),
    ('Buff', [('interface', 'pluck_001')]),
    ('Turn', [('rpg', 'bookFlip1')]),
    ('DayNight', [('impact', 'impactBell_heavy_002')]),
    ('Victory', [('rpg', 'handleCoins')]),
    ('Defeat', [('impact', 'impactBell_heavy_000')]),
]


def vorbis(data: bytes) -> tuple[int, int, float]:
    """Sample rate, channels and seconds from the Ogg pages: the identification header and the last granule position."""
    try:
        return pages(data)
    except (struct.error, IndexError, ZeroDivisionError) as error:
        raise ValueError(f'broken Ogg stream: {error}') from error


def pages(data: bytes) -> tuple[int, int, float]:
    if data[:4] != b'OggS':
        raise ValueError('not an Ogg stream')
    offset, granule, first = 0, 0, None
    while offset < len(data):
        if data[offset:offset + 4] != b'OggS':
            raise ValueError(f'broken Ogg page at {offset}')
        position, = struct.unpack_from('<q', data, offset + 6)
        count = data[offset + 26]
        lengths = data[offset + 27:offset + 27 + count]
        body = offset + 27 + count
        if first is None:
            first = data[body:body + sum(lengths)]
        if position >= 0:
            granule = position
        offset = body + sum(lengths)
    if first is None or first[:7] != b'\x01vorbis':
        raise ValueError('not Vorbis')
    channels, rate = first[11], struct.unpack_from('<I', first, 12)[0]
    return rate, channels, granule / rate


def write(path: Path, data: bytes):
    if not path.exists() or path.read_bytes() != data:
        path.write_bytes(data)


def main(folder: Path) -> int:
    for archive, _ in SETS.values():
        if not (folder / archive).is_file():
            print('No archive', folder / archive)
            return 1
    files, sources = {}, []
    try:
        with contextlib.ExitStack() as stack:
            archives = {key: stack.enter_context(zipfile.ZipFile(folder / archive)) for key, (archive, _) in SETS.items()}
            for group, variants in SOUNDS:
                for number, (key, name) in enumerate(variants, 1):
                    file, inner = f'{group}-{number}.ogg', f'Audio/{name}.ogg'
                    files[file] = archives[key].read(inner)
                    sources.append(f'{file} ← {SETS[key][0]}:{inner}')
            licences = {SETS[key][1]: archives[key].read('License.txt') for key in SETS}
    except KeyError as error:
        print('No path in archive:', error)
        return 1
    except zipfile.BadZipFile as error:
        print('Broken archive:', error)
        return 1
    print('file\tHz\tchannels\ts\tbytes')
    failed = False
    for file, data in files.items():
        try:
            rate, channels, seconds = vorbis(data)
        except ValueError as error:
            print(file, error)
            failed = True
            continue
        print(f'{file}\t{rate}\t{channels}\t{seconds:.3f}\t{len(data)}')
        if seconds > MAX_SECONDS:
            print(file, f'is longer than {MAX_SECONDS} s')
            failed = True
    if failed:
        return 1
    TARGET.mkdir(parents=True, exist_ok=True)
    for file, data in files.items():
        write(TARGET / file, data)
    for file, data in licences.items():
        write(TARGET / file, data)
    write(TARGET / 'Sources.txt', ('\n'.join(sources) + '\n').encode('utf-8'))
    print('total', sum(len(data) for data in files.values()), 'bytes in', len(files), 'files')
    extra = sorted(path.name for path in TARGET.glob('*.ogg') if path.name not in files)
    if extra:
        print('Extra sounds in', TARGET, *extra, sep='\n  ')
        return 1
    return 0


if __name__ == '__main__':
    if len(sys.argv) != 2:
        print(__doc__.strip())
        sys.exit(1)
    sys.exit(main(Path(sys.argv[1])))
