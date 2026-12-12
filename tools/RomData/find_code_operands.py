# Finds in another version's ROM each operand or small table of tools/RomData/code_operands.txt, and prints the
# lines of its RomLayout.CodeTables (only those whose value differs from the USA's: the game takes the C's value for
# the others). Each place is mapped through the alignment of the two ROMs' banks (the code around it unchanged, its
# operands moved), then checked against the code around it; a place found otherwise, or not at all, is said so.
#   python -I tools/RomData/find_code_operands.py <USA rom> <other rom> [--all] [--cs Name]
#   (--cs Name: printed as the C# array NameOperands of src/Triforge.RomData/RomLayout.Operands.cs)
#   ... --tables: every table of the C (static const arrays of src/*.c) found in the USA ROM, and those the other
#   version holds otherwise listed (the ones to add to code_operands.txt and to read through VersionTables)
import bisect, difflib, os, re, sys

def load(p):
    d = open(p, 'rb').read()
    return d[0x200:] if (len(d) & 0xfffff) == 0x200 else d

us, other = load(sys.argv[1]), load(sys.argv[2])
show_all = '--all' in sys.argv
here = os.path.dirname(os.path.abspath(__file__))
entries = []
overrides = {}   # (version, name) -> the place given by hand (a table the version laid out otherwise: overlapping...)
for line in open(os.path.join(here, 'code_operands.txt'), encoding='utf-8'):
    if not line.strip() or line.startswith('#'):
        continue
    if line.startswith('@'):
        versions, name, place = line[1:].split()[:3]
        bank, addr = place.split(':')
        for v in versions.split(','):
            overrides[(v, name)] = int(bank, 16) * 0x8000 + (int(addr, 16) & 0x7fff)
        continue
    m = re.match(r'(\w+)\s+([0-9A-Fa-f]{2}):([0-9A-Fa-f]{4})\s+(\d+)(w?)\s*(.*)', line)
    name, bank, addr, count, words, what = m.groups()
    entries.append((name, int(bank, 16) * 0x8000 + (int(addr, 16) & 0x7fff), int(count) * (2 if words else 1),
                    bool(words), int(count), what.strip()))

import hashlib, pickle
# the banks' alignment, slow to make: kept in local/romdata_align (outside git) for the next run on the same two ROMs
cache_path = os.path.join(here, '..', '..', 'local', 'romdata_align',
                          hashlib.sha1(us).hexdigest()[:12] + '-' + hashlib.sha1(other).hexdigest()[:12] + '.pkl')
try:
    aligned = pickle.load(open(cache_path, 'rb'))
except (OSError, EOFError, pickle.UnpicklingError):
    aligned = {}
aligned_count = len(aligned)

def blocks(bank):
    """The matching blocks of a bank of the USA ROM in the same bank of the other one."""
    if bank not in aligned:
        a, b = us[bank * 0x8000:(bank + 1) * 0x8000], other[bank * 0x8000:(bank + 1) * 0x8000]
        aligned[bank] = [(x.a, x.b, x.size) for x in difflib.SequenceMatcher(None, a, b, autojunk=False).get_matching_blocks() if x.size]
    return aligned[bank]

def save_alignment():
    if len(aligned) != aligned_count:
        os.makedirs(os.path.dirname(cache_path), exist_ok=True)
        pickle.dump(aligned, open(cache_path, 'wb'))

def context_score(o, p, n):
    """How many of the 12 bytes on each side of the place are the same in both ROMs."""
    return sum(us[o - k] == other[p - k] for k in range(1, 13)) + sum(us[o + n + k] == other[p + n + k] for k in range(12))

def by_alignment(o, n):
    bank = o // 0x8000
    bl = blocks(bank)
    starts = [x[0] for x in bl]
    i = bisect.bisect_right(starts, o % 0x8000) - 1
    if i < 0:
        return None
    a, b, _ = bl[i]
    return bank * 0x8000 + b + (o % 0x8000 - a)

def by_context(o, n):
    """The place whose 8 bytes before and 6 after are the USA's, found once in the whole ROM."""
    for before, after in ((8, 6), (6, 6), (12, 0), (0, 12), (8, 0), (6, 0), (4, 3), (0, 6)):
        pre, post = us[o - before:o], us[o + n:o + n + after]
        hits, k = [], other.find(pre) if pre else -1
        if not pre:
            k = other.find(post)
            while k != -1 and len(hits) < 2:
                hits.append(k - n); k = other.find(post, k + 1)
        while pre and k != -1 and len(hits) < 2:
            if other[k + before + n:k + before + n + after] == post:
                hits.append(k + before)
            k = other.find(pre, k + 1)
        if len(hits) == 1:
            return hits[0]
    return None

def snes(o):
    return 0x800000 | (o // 0x8000) << 16 | 0x8000 | (o % 0x8000)

if '--tables' in sys.argv:
    import glob
    ref = os.path.join(here, '..', '..', 'external', 'zelda3-reference', 'src')
    known = {e[0] for e in entries}
    for f in sorted(glob.glob(os.path.join(ref, '*.c'))):
        text = open(f, encoding='utf-8', errors='replace').read()
        for m in re.finditer(r'static const (u?int(8|16)) (\w+)\[\d*\] = \{([^}]*)\}', text):
            name, wide = m.group(3), m.group(2) == '16'
            try:
                vals = [int(v, 0) for v in re.findall(r'-?(?:0x[0-9a-fA-F]+|\d+)', m.group(4))]
            except ValueError:
                continue
            if len(vals) < 2 or name in known:
                continue
            raw = b''.join((v & 0xffff).to_bytes(2, 'little') if wide else (v & 0xff).to_bytes(1, 'little') for v in vals)
            if len(raw) < 3 or us.count(raw) != 1:
                continue
            o = us.find(raw); n = len(raw)
            p = by_alignment(o, n)
            if p is None or context_score(o, p, n) < 12:
                p = by_context(o, n)
            if p is None:
                print(f'{name:40s} {o // 0x8000:02X}:{0x8000 | o % 0x8000:04X} {len(vals)}{"w" if wide else ""}  (not placed: {os.path.basename(f)})')
            elif other[p:p + n] != raw:
                print(f'{name:40s} {o // 0x8000:02X}:{0x8000 | o % 0x8000:04X} {len(vals)}{"w" if wide else ""}  {os.path.basename(f)}: {raw[:12].hex(" ")} -> {other[p:p + 12].hex(" ")}')
    save_alignment()
    sys.exit(0)

cs = sys.argv[sys.argv.index('--cs') + 1] if '--cs' in sys.argv else None
if cs:
    print(f'    /// <summary>{cs}: its code operands that are not the USA ones (find_code_operands.py).</summary>')
    print(f'    public static Raw[] {cs}Operands => new Raw[]   // (a property: the layouts are made before the fields of another file)')
    print('    {')
for name, o, n, words, count, what in entries:
    p, how = by_alignment(o, n), 'aligned'
    if (cs, name) in overrides:
        p, how = overrides[(cs, name)], 'aligned'
    elif p is None or context_score(o, p, n) < 16:
        p, how = by_context(o, n), 'by its code'
    if p is None:
        print(f'        // {name}: NOT FOUND ({what}): read that version\'s code')
        continue
    mine, theirs = us[o:o + n], other[p:p + n]
    if mine == theirs and not show_all:
        continue
    shown = lambda b: b[:12].hex(' ') + (' ...' if len(b) > 12 else '')
    note = f'{what}; the USA\'s {shown(mine)}, this one\'s {shown(theirs)}'
    flag = '' if how == 'aligned' else f' (placed {how})'
    print(f'        new("{name}", {"true" if words else "false"}, 0x{snes(p):06X}, {count}),   // {note}{flag}')
if cs:
    print('    };')
save_alignment()
