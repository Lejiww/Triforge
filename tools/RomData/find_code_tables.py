# The tables the zelda3 C code holds (static const arrays: tile maps, letters, positions...), found in the USA ROM by
# their contents, then where the other version keeps them (its own contents voting, as find_layout.py); prints those
# that differ there: what the game's code must take from that version (VersionTables) to draw its screens right.
#   python -I tools/RomData/find_code_tables.py <USA rom> <other rom> [reference folder] [--all]
import collections, glob, os, re, sys

def load(p):
    d = open(p, 'rb').read()
    return d[0x200:] if (len(d) & 0xfffff) == 0x200 else d

us, other = load(sys.argv[1]), load(sys.argv[2])
ref = sys.argv[3] if len(sys.argv) > 3 and not sys.argv[3].startswith('--') else os.path.join(os.path.dirname(__file__), '..', '..', 'external', 'zelda3-reference')
show_all = '--all' in sys.argv

def ea_of(o): return 0x800000 | ((o // 0x8000) << 16) | 0x8000 | (o % 0x8000)

SIZES = {'uint8': (1, False), 'int8': (1, True), 'uint16': (2, False), 'int16': (2, True), 'uint32': (4, False)}
arr = re.compile(r'static\s+const\s+(uint8|int8|uint16|int16)\s+(\w+)((?:\[[^\]]*\])+)\s*=\s*\{(.*?)\};', re.S)

def values(body):
    body = re.sub(r'//[^\n]*', '', body)
    body = re.sub(r'/\*.*?\*/', '', body, flags=re.S)
    out = []
    for t in re.split(r'[,{}\s]+', body):
        t = t.strip()
        if not t:
            continue
        try:
            out.append(int(t, 0))
        except ValueError:
            return None
    return out

def tobytes(vals, tp):
    n, signed = SIZES[tp]
    try:
        return b''.join(int(v).to_bytes(n, 'little', signed=signed) for v in vals)
    except OverflowError:
        return None

# The C's structures (typedef struct X { int8 x, y; uint8 c; } X;): their fields' types in order. A table of them
# is held by the ROM field by field (its x's, then its y's...), so each field is looked for as a table of its own.
STRUCTS = {}
for f in glob.glob(os.path.join(ref, 'src', '*.[ch]')):
    for m in re.finditer(r'typedef\s+struct\s+\w*\s*\{([^}]*)\}\s*(\w+)\s*;', open(f, encoding='utf-8', errors='replace').read()):
        fields = []
        for decl in m.group(1).split(';'):
            if not decl.strip():
                continue
            parts = decl.strip().split(None, 1)
            if len(parts) != 2 or parts[0] not in SIZES:
                fields = None
                break
            fields += [parts[0]] * len([n for n in parts[1].split(',') if n.strip()])
        if fields:
            STRUCTS[m.group(2)] = fields
struct_arr = re.compile(r'static\s+const\s+(\w+)\s+(\w+)\s*\[[^\]]*\]\s*=\s*\{(.*?)\};', re.S)

tables = []
for f in sorted(glob.glob(os.path.join(ref, 'src', '*.c'))):
    src = open(f, encoding='utf-8', errors='replace').read()
    for m in struct_arr.finditer(src):
        st, name, body = m.groups()
        fields = STRUCTS.get(st)
        vals = values(body) if fields else None
        if not vals or len(vals) % len(fields):
            continue
        line = src.count('\n', 0, m.start()) + 1
        for k, tp in enumerate(fields):
            column = vals[k::len(fields)]
            b = tobytes(column, tp) if len(column) >= 6 else None
            if b and len(set(b)) > 2:
                tables.append((os.path.basename(f), line, f'{name}.{k}', tp, b))
    for m in arr.finditer(src):
        tp, name, dims, body = m.groups()
        vals = values(body)
        if not vals or len(vals) < 6:
            continue
        b = tobytes(vals, tp)
        if b and len(set(b)) > 2:
            line = src.count('\n', 0, m.start()) + 1
            tables.append((os.path.basename(f), line, name, tp, b))

K = 6
idx = collections.defaultdict(list)
for i in range(len(other) - K):
    idx[other[i:i + K]].append(i)

def where_other(o, length):
    votes = collections.Counter()
    for j in range(0, max(1, length - K), 1):
        hits = idx.get(us[o + j:o + j + K], [])
        if 0 < len(hits) <= 3:
            for h in hits:
                votes[h - j] += 1
    # the neighbours too (a table changed in the other version still sits among unchanged ones)
    for j in list(range(-48, 0, 2)) + list(range(length, length + 48, 2)):
        hits = idx.get(us[o + j:o + j + K], [])
        if 0 < len(hits) <= 3:
            for h in hits:
                votes[h - j] += 1
    return votes.most_common(1)[0] if votes else (None, 0)

found = 0
for f, line, name, tp, b in tables:
    hits = [m.start() for m in re.finditer(re.escape(b), us)]
    if len(hits) != 1:
        continue
    found += 1
    o = hits[0]
    w, n = where_other(o, len(b))
    if w is None:
        print('%-14s %5d %-40s %-6s %5d B us=%06x  other=?' % (f, line, name, tp, len(b), ea_of(o)))
        continue
    ob = other[w:w + len(b)]
    same = sum(1 for k in range(len(b)) if b[k] == ob[k])
    if same != len(b) or show_all:
        print('%-14s %5d %-40s %-6s %5d B us=%06x other=%06x votes=%-3d same=%5.1f%%' % (f, line, name, tp, len(b), ea_of(o), ea_of(w), n, 100 * same / len(b)))
print('tables in the code: %d, found once in the USA ROM: %d' % (len(tables), found), file=sys.stderr)
