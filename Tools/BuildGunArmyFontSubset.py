"""Build the embedded CJK fallback font from an OFL-licensed Noto Sans SC TTF.

Requires fonttools. Example:
    python Tools/BuildGunArmyFontSubset.py --source C:/Windows/Fonts/NotoSansSC-VF.ttf
"""

import argparse
from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont


ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "Assets/GunArmy/Resources/GunArmyCjkSubset.ttf"
TEXT_EXTENSIONS = {".cs", ".json", ".txt", ".md", ".asset", ".prefab", ".unity"}


def collect_characters():
    characters = set(range(32, 127))
    characters.update((9, 10, 13, 0xFFFD))

    # GB2312 level-one ideographs cover ordinary Chinese names and chat in
    # addition to every character found in the current game source/UI data.
    for lead in range(0xB0, 0xD8):
        for trail in range(0xA1, 0xFF):
            try:
                characters.add(ord(bytes((lead, trail)).decode("gb2312")))
            except UnicodeDecodeError:
                pass

    source_root = ROOT / "Assets/GunArmy"
    for path in source_root.rglob("*"):
        if path.is_file() and path.suffix.lower() in TEXT_EXTENSIONS:
            characters.update(ord(char) for char in path.read_text(encoding="utf-8-sig", errors="ignore"))
    return characters


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", type=Path, required=True, help="OFL-licensed Noto Sans SC TrueType font")
    args = parser.parse_args()

    font = TTFont(args.source)
    if "fvar" in font:
        font = instantiateVariableFont(font, {"wght": 400}, inplace=True)

    options = subset.Options()
    options.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14, 16, 17]
    options.name_legacy = True
    options.notdef_glyph = True
    options.recalc_bounds = True
    options.recalc_timestamp = False
    subsetter = subset.Subsetter(options=options)
    subsetter.populate(unicodes=collect_characters())
    subsetter.subset(font)

    names = {
        1: "GunArmy CJK Subset",
        2: "Regular",
        4: "GunArmy CJK Subset Regular",
        6: "GunArmyCjkSubset-Regular",
        16: "GunArmy CJK Subset",
        17: "Regular",
    }
    for name_id, value in names.items():
        font["name"].setName(value, name_id, 3, 1, 0x409)
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    font.save(OUTPUT)
    print(f"{OUTPUT}: {OUTPUT.stat().st_size:,} bytes, {len(font.getBestCmap()):,} characters")


if __name__ == "__main__":
    main()
