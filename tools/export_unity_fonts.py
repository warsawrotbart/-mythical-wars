#!/usr/bin/env python3
"""Copies the fonts of the Unity version with lining figures by default: TextMeshPro does not read the lnum feature,
and old-style figures jump on badges. Both fonts are OFL without a reserved name; the licences lie beside them.

  py -3 tools/export_unity_fonts.py <folder>   CormorantSC-Bold.ttf, AlegreyaSans-Bold.ttf and *-OFL.txt from github.com/google/fonts
"""
from __future__ import annotations
import shutil, sys
from pathlib import Path
from fontTools.ttLib import TTFont

TARGET = Path(__file__).resolve().parents[1] / 'unity/Assets/MythicalWars/Fonts'


def lining(font: TTFont) -> dict[str, str]:
    table = font['GSUB'].table
    lookups = {index for record in table.FeatureList.FeatureRecord if record.FeatureTag == 'lnum' for index in record.Feature.LookupListIndex}
    result = {}
    for index in lookups:
        for part in table.LookupList.Lookup[index].SubTable:
            result.update(getattr(getattr(part, 'ExtSubTable', part), 'mapping', {}))
    return result


def main(folder: Path):
    TARGET.mkdir(parents=True, exist_ok=True)
    for path in sorted(folder.glob('*.ttf')):
        font = TTFont(path)
        figures = lining(font)
        for table in font['cmap'].tables:
            for code in range(ord('0'), ord('9') + 1):
                if code in table.cmap:
                    table.cmap[code] = figures.get(table.cmap[code], table.cmap[code])
        font.save(TARGET / path.name)
    for path in folder.glob('*-OFL.txt'):
        shutil.copy(path, TARGET / path.name)


if __name__ == '__main__':
    main(Path(sys.argv[1]))
