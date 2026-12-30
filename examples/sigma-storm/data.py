"""Pictures, background and tunes of Sigma Storm for the FM77AV engine.

The pictures, the hull profiles, the noise and the tunes are taken from
shmup-c64.fs (MIT License, Copyright (c) 2026 fukuyori). They are reduced
here to seven colors and shifted in advance to four horizontal positions.

Colors: 1 blue 2 orange 3 purple 4 green 5 gray 6 yellow 7 white, 0 clear.
"""
import math
import random

COLOR = {'.': 0, 'K': 0, 'W': 7, 'A': 7, 'C': 1, 'B': 1, 'N': 5, 'S': 7, 'T': 5,
         'U': 5, 'R': 2, 'D': 3, 'O': 2, 'Y': 6, 'G': 4, 'E': 4, 'P': 3, 'Q': 3,
         'M': 3, 'I': 7}
BANK = 4096


def half(rows):
    """Rows given as their left halves; the right halves mirror them."""
    rows = rows.split()
    width = max(map(len, rows))
    return [[COLOR[c] for c in (r + r[::-1]).center(2 * width, '.')] for r in rows]


SHIP = half('.....W .....W ....KA ....KC ...KCB ...KWB .K.KCN KAKBCN KCKBNC KBBNCA KNBNCW .KKTKC ...KUK')
BANKED = half('....W ....W ...KA ...KC ..KCB ..KWB .KCBN KABCN KBNNC KNNCW .KTKC ..KUK')
DART = half('.K... KRKKD KRDRD KDRRW .KRYY ..KDY ...KD')
WEAVER = half('..KKK .KPPA KPPAW KQPPP KQKQK .KOKK')
MINE = half('....K .KKDR ..KUT KKTYW KRTOY ..KUT .KKDR ....K')
CAP_P = half('.KKK KRIR KRRR KDRR KDDR .KKK')
CAP_B = half('.KKK KGWG KGGG KEGG KEEG .KKK')
GEM = half('.Y YW OY .O')
CANNON = half('..KKK .KUTS .KUOS .KUTT ..KUK ...KT ...KS')
HUNTER = half('....K ..KEE .KGEG KGEGG .KGGA ..KGW ...KG')
SWOOP = half('.....K .KCKNB KBNBCA .KNBCA ..KNBC ...KNB ....KN')


def sine(a):
    return round(1024 * math.sin(a * math.pi / 128))


def rotate(rows, n):
    """n equal turns of a picture which faces down, by sampling around its center."""
    out = []
    w, h = len(rows[0]), len(rows)
    for i in range(n):
        s, c = sine(i * 256 // n), sine(i * 256 // n + 64)
        turned = []
        for dy in range(-9, 10):
            row = []
            for dx in range(-9, 10):
                x = (dx * c + dy * s + 512) // 1024 + w // 2
                y = (dy * c - dx * s + 512) // 1024 + h // 2
                row.append(rows[y][x] if 0 <= x < w and 0 <= y < h else 0)
            turned.append(row)
        out.append((turned, 9, 9))
    return out


def canvas(w, h):
    return [[0] * w for _ in range(h)]


def disc(rows, x, y, r, color):
    for j in range(len(rows)):
        for i in range(len(rows[0])):
            if (i - x) ** 2 + (j - y) ** 2 <= r * r + r * 0.6:
                rows[j][i] = color(i, j) if callable(color) else color


def spinner(frame):
    rows = canvas(23, 23)
    for arm in range(4):
        for i in range(12):
            a = (frame * 16 + arm * 64 + i * 3) * math.pi / 128
            r = (i + 2) * 0.625
            disc(rows, 11 + math.cos(a) * r, 11 + math.sin(a) * r, 1.6 if i < 7 else 1, 2 if i < 7 else 3)
    disc(rows, 11, 11, 4, 0)
    disc(rows, 11, 11, 3.4, 5)
    disc(rows, 11, 11, 1.8, 6)
    disc(rows, 11, 11, 0.5, 7)
    return rows


def blast(radius, age):
    """One step of an explosion: a hot disc which hollows out and breaks up."""
    size = 2 * radius + 3
    rows = canvas(size, size)
    c = size // 2
    r = radius * (0.5 + 0.5 * age)
    noise = random.Random(int(radius * 100 + age * 10))
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - c, y - c) / r
            if d > 1 or d < 1.5 * age - 0.7 or age > 0.6 and noise.random() < age * 0.75:
                continue
            heat = d + age * 0.55
            rows[y][x] = 7 if heat < 0.45 else 6 if heat < 0.85 else 2 if heat < 1.35 else 3
    return rows


# Shades of a hull from edge to ridge. A pair is a stipple of two colors.
STEEL = [(0, 5), (5, 0), (5, 5), (5, 5), (5, 5), (5, 7), (7, 5), (7, 7)]
MOSS = [(0, 4), (4, 0), (0, 4), (4, 5), (5, 5), (5, 7), (7, 5), (7, 7)]
RED = [(0, 3), (3, 0), (3, 3), (2, 3), (2, 2), (2, 2), (6, 2), (7, 7)]


def hull(profile, world_rows, ramp, details):
    height = world_rows * 5 // 8
    width = 2 * (max(profile) * 5 // 8) + 2
    rows = canvas(width, height + 2)
    cx = width // 2
    for y in range(height):
        pos = y * (len(profile) - 1) / (height - 1)
        s = min(int(pos), len(profile) - 2)
        hw = int((profile[s] + (profile[s + 1] - profile[s]) * (pos - s)) * 0.625)
        for x in range(hw):
            level = (hw - x) * 7 // max(hw, 1)
            if (y + 3) % 7 == 0:
                level -= 2
            if (x + 4) % 8 == 0:
                level -= 1
            for px, lit in ((cx - x - 1, level), (cx + x, level - 1)):
                rows[y + 1][px] = ramp[max(0, min(7, lit))][(px + y) & 1]
    for kind, *args in details:
        if kind == 'lights':
            x, y, n, gap, color = args
            for i in range(n):
                px = round((x + i * gap) * 0.625)
                for xx in (cx + px, cx - px - 1):
                    rows[y * 5 // 8 + 1][xx] = color
        else:
            y, r, color = args
            disc(rows, cx - 0.5, y * 0.625, r * 0.625, color)
    return rows


GUN = hull((4, 10, 16, 17, 14, 9, 3), 26, RED,
           [('lights', 4, 12, 3, 4, 6), ('disc', 13, 6, 0), ('disc', 13, 4, 2), ('disc', 13, 2, 6)])
CARRIER = hull((10, 26, 34, 36, 36, 36, 34, 26, 14), 46, MOSS,
               [('lights', 6, 8, 4, 7, 6), ('lights', 6, 36, 4, 7, 6), ('disc', 22, 9, 0), ('disc', 22, 6, 2), ('disc', 22, 2, 7)])
BOSS = hull((5, 12, 24, 44, 60, 64, 52, 34, 28, 30, 16, 5), 66, STEEL,
            [('lights', 10, 22, 5, 11, 6), ('lights', 34, 34, 3, 9, 1), ('disc', 30, 15, 0),
             ('disc', 30, 12, 1), ('disc', 30, 9, 0), ('disc', 30, 7, 3), ('disc', 30, 3, 7), ('disc', 56, 5, 2)])


def centered(rows):
    return rows, len(rows[0]) // 2, len(rows) // 2


NAMES = {}


def sprites():
    """(name, picture, center x, center y) in the order of the image numbers."""
    out = []

    def add(name, *pictures):
        NAMES[name] = len(out) + 1
        out.extend(p if isinstance(p, tuple) else centered(p) for p in pictures)
    add('SHIP', SHIP)
    add('BANK', BANKED)
    add('WEAVE', WEAVER)
    add('DART', DART)
    add('MINE', MINE)
    add('GUN', GUN)
    add('CANON', CANNON)
    add('GEM', GEM)
    add('CAPP', CAP_P)
    add('CAPB', CAP_B)
    add('SWOOP', *rotate(SWOOP, 8))
    add('HUNT', *rotate(HUNTER, 8))
    add('SPIN', *(spinner(f) for f in range(4)))
    add('BLAST', *(blast(6, a) for a in (0.1, 0.45, 0.85)))
    add('BOOM', *(blast(8, a) for a in (0.1, 0.4, 0.65, 0.95)))
    return out


def crop(picture):
    rows, cx, cy = picture
    ys = [y for y, r in enumerate(rows) if any(r)]
    xs = [x for x in range(len(rows[0])) if any(r[x] for r in rows)]
    x0, y0 = min(xs), min(ys)
    return [r[x0:max(xs) + 1] for r in rows[y0:max(ys) + 1]], x0 - cx, y0 - cy


def bits(row, plane):
    return bytes(sum(bool(c & plane) << (7 - i) for i, c in enumerate(row[x:x + 8])) for x in range(0, len(row), 8))


class Bank:
    """The 64 KiB expansion. An item never crosses a 4 KiB bank."""
    def __init__(self):
        self.data = bytearray()

    def add(self, block):
        assert len(block) <= BANK
        if len(self.data) % BANK + len(block) > BANK:
            self.align()
        at = len(self.data)
        self.data += block
        return at // BANK, at % BANK

    def align(self):
        self.data += bytes(-len(self.data) % BANK)


def pack_sprite(memory, picture):
    """Columns of rows of three planes, for shifts of 0, 2, 4 and 6 pixels."""
    rows, dx, dy = crop(picture)
    w, h = len(rows[0]), len(rows)
    wide = (w + 6 + 7) // 8
    block = bytearray()
    for shift in (0, 2, 4, 6):
        planes = [[bits(([0] * shift + r + [0] * 40)[:wide * 8], p)
                   for r in rows] for p in (1, 2, 4)]
        for x in range(wide):
            for y in range(h):
                block += bytes(p[y][x] for p in planes)
    size = wide * h * 3
    assert size < 256 and len(block) == 4 * size, (w, h)
    bank, at = memory.add(block)
    # Screen left = biased x + 48 + dx. Screen top = biased y - 32 + dy.
    return [bank, at >> 8, at & 255, wide, h, 48 + dx, (dy - 32) & 255, size]


def pack_big(memory, rows, wide):
    """An opaque rectangle with a margin of two pixels, so that a move erases the old."""
    w, h = len(rows[0]), len(rows)
    rows = [[0] * w] * 2 + rows + [[0] * w] * 2
    entry = []
    for shift in (0, 2, 4, 6):
        block = bytearray()
        for r in rows:
            line = ([0] * (shift + 2) + r + [0] * 40)[:wide * 8]
            assert sum(map(bool, line)) == sum(map(bool, r)), 'too narrow'
            for p in (1, 2, 4):
                block += bits(line, p)
        bank, at = memory.add(block)
        entry += [bank, at >> 8, at & 255]
    return [wide, len(rows), 48 - w // 2 - 2, (-32 - h // 2 - 2) & 255] + entry


STRIP = 512
WIDTH = 152


def backdrop():
    """The space of the first stage. 0 black 1 dim star 2 blue 3 gray 4 purple 5 star."""
    rng = random.Random(12345)
    table = [rng.randrange(256) for _ in range(256)]

    def lattice(ix, iy):
        return table[(ix + 57 * iy) % 251]

    def noise(x, y, c):
        ix, iy, tx, ty, p = x // c, y // c, x % c * 256 // c, y % c * 256 // c, STRIP // c
        a, b = (lattice(ix, j) + (lattice(ix + 1, j) - lattice(ix, j)) * tx // 256
                for j in (iy, (iy + 1) % p))
        return a + (b - a) * ty // 256
    shades = (0, 0, 0, 2, 2, 3, 3, 4)
    rows = []
    for y in range(STRIP):
        row = []
        for x in range(WIDTH):
            v = (noise(x, y, 64) * 4 + noise(x, y, 32) * 2 + noise(x, y, 16)) // 7
            level = max(0, min(7, (v - 92) // 22))
            if level & 1 and (x // 2 + y) & 1:
                level -= 1
            row.append(shades[level])
        rows.append(row)
    for i in range(240):
        rows[rng.randrange(STRIP)][rng.randrange(WIDTH)] = 5 if i % 4 == 0 else 1
    return rows


# Tunes. Four strings to a bar: lead in eighths (MML), chord, bass note, drums.
CHORDS = dict(Am='4a 5c 5e 5a', F='4f 4a 5c 5f', G='4g 4b 5d 5g', Em='4e 4g 4b 5e', Dm='4d 4f 4a 5d',
              E='4e 4g# 4b 5e', C='4c 4e 4g 5c', D='4d 4f# 4a 5d', B='4b 5d# 5f# 5b')
BASS = dict(Am='2a', F='2f', G='2g', Em='2e', E='2e', Dm='2d', C='3c', D='2d', B='2b')
T1 = [(5, 'E4AB>C4<BA', 'Am'), (5, 'A4FGA4GF', 'F'), (5, 'G4DEF4ED', 'G'), (5, 'E2R4EF', 'Em'),
      (5, 'E4AB>CDE<B', 'Am'), (6, 'F4.EDC<A4', 'F'), (5, 'F4A>D4C<B4', 'Dm'), (5, 'G#2B2', 'E')]
T2 = [(5, 'G4E>C4<GE>C<', 'C'), (5, 'D4<B>G4DG4', 'G'), (5, 'E4C>C4<AEA', 'Am'), (5, 'F2A4G4', 'F'),
      (5, 'G4E>C4DE4', 'C'), (5, 'D4<B>D4GA4', 'G'), (5, 'A4FAG4FE', 'F'), (5, 'D2G2', 'G')]
TB = [(5, 'EGB>E<BGEB', 'Em'), (5, 'EG>C<GECEG', 'C'), (5, 'DF#A>D<AF#DA', 'D'), (5, 'D#F#B>D#<BF#D#B', 'B'),
      (5, 'E>E<BGE>E<BG', 'Em'), (5, 'E>E<CGE>E<CG', 'C'), (5, 'D>D<AF#D>D<AF#', 'D'), (5, 'F#2B2', 'B')]


def midi(name):
    return 12 * (int(name[0]) + 1) + {'c': 0, 'd': 2, 'e': 4, 'f': 5, 'g': 7, 'a': 9, 'b': 11}[name[1]] + ('#' in name)


def lead(octave, text):
    """Sixteen steps of an MML bar whose default length is an eighth."""
    out = []
    i = 0
    while i < len(text):
        c = text[i]
        i += 1
        if c in '<>':
            octave += 1 if c == '>' else -1
            continue
        sharp = text[i:i + 1] == '#'
        i += sharp
        steps = 2
        if text[i:i + 1].isdigit():
            steps = 16 // int(text[i])
            i += 1
            if text[i:i + 1] == '.':
                steps = steps * 3 // 2
                i += 1
        out += [0 if c == 'R' else midi(f'{octave}{c.lower()}{"#" * sharp}')] + [255] * (steps - 1)
    assert len(out) == 16, (text, len(out))
    return out


def tunes():
    """Rows of a sixteenth: lead, bass, arpeggio. Eight bars of 16 rows each."""
    out = bytearray()
    for tune in (T1, T2, TB):
        for octave, melody, chord in tune:
            arp = [midi(n) for n in CHORDS[chord].split()]
            low = midi(BASS[chord])
            bass = [low, 0, low, 0, low + 12, 0, low, 0] * 2
            for step, note in enumerate(lead(octave, melody)):
                out += bytes((note, bass[step], arp[step % 4]))
    assert len(out) == 3 * 384 and all(n in (0, 255) or 12 <= n <= 107 for n in out)
    return bytes(out)


def orbs():
    """Shots shifted by 0..7: five words of the outer plane, three of the core."""
    out = []
    for outer, core in ((('.###.', '#####', '#####', '#####', '.###.'), ('.###.', '.###.', '.###.')),
                        (('.....', '.###.', '.###.', '.###.', '.....'), ('..#..', '.###.', '..#..'))):
        for shift in range(8):
            for row in outer + core:
                v = int(row.replace('.', '0').replace('#', '1'), 2) << (11 - shift)
                out += [v >> 8, v & 255]
    return out


def bolts():
    """The player's shots, eight rows in one plane: single, triple, spread, missile."""
    shapes = (['....##....'] * 6 + ['.....' * 2] * 2,
              ['....##....'] * 2 + ['#...##...#'] * 6,
              ['...####...'] * 2 + ['....##....'] * 2 + ['..........'] * 4,
              ['....##....', '...####...', '...####...', '....##....', '....##....', '...#..#...'] + ['..........'] * 2)
    out = []
    for shape in shapes:
        for shift in range(0, 8, 2):
            for row in shape:
                v = int(row.replace('.', '0').replace('#', '1'), 2) << (6 - shift)
                out += [v >> 8, v & 255]
    return out


def build():
    memory = Bank()
    strip = backdrop()
    # Bank n holds rows 64n .. 64n+63 of the strip, 64 bytes a row, 57 in use.
    for row in strip:
        memory.data += b''.join(bits(row, p) for p in (1, 2, 4)) + bytes(7)
    boss = pack_big(memory, BOSS, 12)
    carrier = pack_big(memory, CARRIER, 8)
    tune = memory.add(tunes())
    pictures = [pack_sprite(memory, p) for p in sprites()]
    assert len(memory.data) <= 65536, len(memory.data)
    text = []

    def emit(name, data):
        data = list(data)
        text.append(name + ' equ *')
        text.extend('        fcb ' + ','.join(map(str, data[i:i + 16])) for i in range(0, len(data), 16))
    emit('st_boss', boss)
    emit('st_carrier', carrier)
    emit('st_dir', [b for p in pictures for b in p])
    emit('st_orbs', orbs())
    emit('st_bolts', bolts())
    emit('st_sin', [round(127 * math.sin(i * math.pi / 128)) & 255 for i in range(256)])
    emit('st_atan', [round(math.atan(i / 32) * 128 / math.pi) for i in range(33)])
    text += [f'tune_bank equ {tune[0]}', f'tune_at equ {tune[1]}', f'st_blocks equ {(len(memory.data) + 255) // 256}']
    text += [f'im_{k.lower()} equ {v}' for k, v in NAMES.items()]
    print('expansion', len(memory.data), 'bytes,', len(pictures), 'sprites')
    return bytes(memory.data), '\n'.join(text) + '\n'


if __name__ == '__main__':
    import sys
    from PIL import Image
    build()
    pal = [(0, 0, 0), (0, 136, 255), (221, 136, 85), (204, 68, 204), (0, 204, 85), (136, 153, 170), (238, 238, 119), (255, 255, 255)]
    sheet = Image.new('RGB', (330, 200))
    for y, row in enumerate(backdrop()[:200]):
        for x, c in enumerate(row):
            sheet.putpixel((x, y), [(0, 0, 0), (119, 119, 119), (0, 0, 119), (51, 51, 51), (102, 34, 102), (255, 255, 255)][c])
    x = y = 0
    for rows in [p[0] for p in sprites()] + [CARRIER, BOSS]:
        if x + len(rows[0]) > 170:
            x, y = 0, y + 24
        for j, r in enumerate(rows):
            for i, c in enumerate(r):
                if c and y + j < 200:
                    sheet.putpixel((156 + x + i, y + j), pal[c])
        x += len(rows[0]) + 2
    sheet.resize((1320, 800), 0).save(sys.argv[1])
