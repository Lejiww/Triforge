# For the C code's tables of the files given: where the other version holds the table most like the USA one (every
# position of its ROM scored by the bytes equal over the whole table; numpy), the score there and at the next best
# place. A table of tiles keeps its attributes (palette, flips) and its layout when its words change, so its best place
# stands out even when its letters are all different. Then: --dump NAME shows that table in both ROMs as words and
# letters (tile & 0xff from 0x50: A...).
#   python tools/RomData/find_tables_best.py <USA rom> <other rom> <file.c>... [--dump NAME]
import glob, os, re, sys
import numpy as np

def load(p):
    d = open(p, 'rb').read()
    return d[0x200:] if (len(d) & 0xfffff) == 0x200 else d

us, other = load(sys.argv[1]), load(sys.argv[2])
args = sys.argv[3:]
dump = args[args.index('--dump') + 1] if '--dump' in args else None
files = [a for a in args if a.endswith('.c')]
ref = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'external', 'zelda3-reference')
O = np.frombuffer(other, dtype=np.uint8)

def ea_of(o): return 0x800000 | ((o // 0x8000) << 16) | 0x8000 | (o % 0x8000)

SIZES = {'uint8': (1, False), 'int8': (1, True), 'uint16': (2, False), 'int16': (2, True)}
arr = re.compile(r'static\s+const\s+(uint8|int8|uint16|int16)\s+(\w+)((?:\[[^\]]*\])+)\s*=\s*\{(.*?)\};', re.S)

def values(body):
    body = re.sub(r'//[^\n]*', '', body)
    body = re.sub(r'/\*.*?\*/', '', body, flags=re.S)
    out = []
    for t in re.split(r'[,{}\s]+', body):
        if t.strip():
            try:
                out.append(int(t, 0))
            except ValueError:
                return None
    return out

def best(b):
    L = len(b)
    n = len(O) - L
    score = np.zeros(n, dtype=np.int32)
    for k in range(L):
        score += (O[k:k + n] == b[k])
    order = np.argsort(score)[::-1]
    first = int(order[0])
    second = next(int(i) for i in order[1:] if abs(int(i) - first) > 8)
    return first, int(score[first]), second, int(score[second])

def letters(ws):
    return ''.join(chr(0x41 + (w & 0xff) - 0x50) if 0x50 <= (w & 0xff) < 0x6a else ('.' if (w & 0xff) in (0xf5, 0x7f) else '#') for w in ws)

for f in files:
    src = open(os.path.join(ref, 'src', f), encoding='utf-8', errors='replace').read()
    for m in arr.finditer(src):
        tp, name, dims, body = m.groups()
        if dump and name != dump:
            continue
        vals = values(body)
        if not vals or len(vals) < 4:
            continue
        nb, signed = SIZES[tp]
        try:
            b = b''.join(int(v).to_bytes(nb, 'little', signed=signed) for v in vals)
        except OverflowError:
            continue
        hits = [x.start() for x in re.finditer(re.escape(b), us)]
        where = ('us=%06x' % ea_of(hits[0])) if len(hits) == 1 else ('us:%d' % len(hits))
        p1, s1, p2, s2 = best(b)
        identical = other[p1:p1 + len(b)] == b
        print('%-14s %-40s %-6s %5d B %-10s best=%06x %5.1f%%  next=%06x %5.1f%% %s' % (
            f, name, tp, len(b), where, ea_of(p1), 100 * s1 / len(b), ea_of(p2), 100 * s2 / len(b), '(same)' if identical else ''))
        if dump and nb == 2:
            ws_us = [b[i] | b[i + 1] << 8 for i in range(0, len(b), 2)]
            ob = other[p1:p1 + len(b)]
            ws_o = [ob[i] | ob[i + 1] << 8 for i in range(0, len(ob), 2)]
            for r in range(0, len(ws_us), 16):
                print('  us ' + ' '.join('%04x' % w for w in ws_us[r:r + 16]) + '  ' + letters(ws_us[r:r + 16]))
                print('  ot ' + ' '.join('%04x' % w for w in ws_o[r:r + 16]) + '  ' + letters(ws_o[r:r + 16]))
