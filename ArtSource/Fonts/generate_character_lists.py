"""Generate TMP character-list TextAssets using the installed fonts, without dependencies."""
from pathlib import Path
import json
import struct
import unicodedata

ROOT = Path(__file__).resolve().parents[2]
FONT_DIR = ROOT / 'Assets/_Project/_Graphics/Font'
OUT = FONT_DIR / 'CharacterLists'


def font_codepoints(path):
    data = path.read_bytes()
    u16 = lambda p: struct.unpack_from('>H', data, p)[0]
    u32 = lambda p: struct.unpack_from('>I', data, p)[0]
    tables = {}
    for i in range(u16(4)):
        p = 12 + i * 16
        tag, _, offset, length = struct.unpack_from('>4sIII', data, p)
        tables[tag] = (offset, length)
    cmap = tables[b'cmap'][0]
    result = set()
    visited = set()
    for i in range(u16(cmap + 2)):
        p = cmap + 4 + i * 8
        platform, encoding, offset = struct.unpack_from('>HHI', data, p)
        if platform != 0 and not (platform == 3 and encoding in (1, 10)):
            continue
        sub = cmap + offset
        if sub in visited:
            continue
        visited.add(sub)
        fmt = u16(sub)
        if fmt == 12:
            for j in range(u32(sub + 12)):
                start, end, glyph = struct.unpack_from('>III', data, sub + 16 + j * 12)
                result.update(cp for cp in range(start, end + 1) if glyph + cp - start != 0)
        elif fmt == 4:
            count = u16(sub + 6) // 2
            ends = sub + 14
            starts = ends + count * 2 + 2
            deltas = starts + count * 2
            offsets = deltas + count * 2
            for j in range(count):
                start, end = u16(starts + j * 2), u16(ends + j * 2)
                delta, relative = u16(deltas + j * 2), u16(offsets + j * 2)
                for cp in range(start, min(end, 0xFFFE) + 1):
                    if relative:
                        glyph = u16(offsets + j * 2 + relative + (cp - start) * 2)
                        if glyph:
                            glyph = (glyph + delta) & 0xFFFF
                    else:
                        glyph = (cp + delta) & 0xFFFF
                    if glyph:
                        result.add(cp)
    return result


def printable(cp):
    return unicodedata.category(chr(cp)) not in {'Cc', 'Cf', 'Cs', 'Co', 'Cn', 'Zl', 'Zp'}


def encoded_characters(codec):
    result = set()
    for cp in range(0x10000):
        if not printable(cp):
            continue
        try:
            chr(cp).encode(codec, errors='strict')
        except UnicodeEncodeError:
            continue
        result.add(cp)
    return result


def main():
    OUT.mkdir(exist_ok=True)
    report = []
    common = set(range(0x20, 0x7F))
    # Modern typography, CJK punctuation, full/half-width forms and UI symbols.
    for start, end in [(0x2000, 0x206F), (0x3000, 0x303F), (0xFF00, 0xFFEF)]:
        common.update(range(start, end + 1))
    common.update(map(ord, '€¥￥¢£©®™℃°×÷±−→←↑↓★☆♥♡✓✔'))
    profiles = [
        ('Japanese', 'JP', 'shift_jis', [(0x3040, 0x309F), (0x30A0, 0x30FF), (0x31F0, 0x31FF)]),
        ('Chinese_Simplified', 'SC', 'gb2312', [(0x00A0, 0x024F)]),
        ('Chinese_Traditional', 'TC', 'big5', [(0x3100, 0x312F), (0x31A0, 0x31BF)]),
    ]
    for language, region, codec, extra_ranges in profiles:
        font = FONT_DIR / f'NotoSans{region}-VariableFont_wght.ttf'
        supported = font_codepoints(font)
        requested = encoded_characters(codec) | common
        for start, end in extra_ranges:
            requested.update(range(start, end + 1))
        requested = {cp for cp in requested if printable(cp)}
        included = sorted(requested & supported)
        text = ''.join(map(chr, included))
        path = OUT / f'CustomCharacters_{language}.txt'
        path.write_text(text, encoding='utf-8')
        # Verify actual output, not just the intermediate set.
        saved = path.read_text(encoding='utf-8')
        assert len(saved) == len(set(saved)) == len(included)
        assert all(ord(c) in supported and printable(ord(c)) for c in saved)
        assert not path.read_bytes().startswith(b'\xef\xbb\xbf')
        entry = {
            'file': path.relative_to(ROOT).as_posix(),
            'source_font': font.name,
            'base_encoding': codec,
            'character_count': len(saved),
            'han_character_count': sum(0x3400 <= ord(c) <= 0x9FFF for c in saved),
            'unsupported_requested_codepoints_omitted': [f'U+{cp:04X}' for cp in sorted(requested - supported)],
            'coverage_note': 'Broad baseline, not all Unicode or a guarantee for every translation/name.',
        }
        report.append(entry)
        print(f'{path.name}: {len(saved)} characters; all mapped by {font.name}')
    (Path(__file__).parent / 'character-list-report.json').write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


if __name__ == '__main__':
    main()
