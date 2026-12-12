# A version's RomLayout made from a close version's (a revision: Japan 1.1 from Japan 1.0; a PAL version from the
# France one): each ROM address of the base layout looked for in the other ROM by the base ROM's bytes there (the
# longest window found once, from 32 bytes down; else where the other's code reads it: the base's instructions that
# take that address found again by the code around them), and the layout's text printed again with the addresses
# moved. An address it cannot place is kept and marked "// CHECK": read it.
#   python -I tools/RomData/translate_layout.py <base rom> <other rom> <RomLayout name in RomLayout.cs> [new name]
import collections, os, re, sys

def load(p):
    d = open(p, 'rb').read()
    return d[0x200:] if (len(d) & 0xfffff) == 0x200 else d

base, other = load(sys.argv[1]), load(sys.argv[2])
name = sys.argv[3]
new_name = sys.argv[4] if len(sys.argv) > 4 else name + 'New'
here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, '..', '..', 'src', 'Triforge.RomData', 'RomLayout.cs'), encoding='utf-8').read()

start = src.index(f'public static readonly RomLayout {name} = new()')
depth, i = 0, src.index('{', start)
for j in range(i, len(src)):
    depth += {'{': 1, '}': -1}.get(src[j], 0)
    if depth == 0:
        end = j + 1
        break
block = src[start:end + 1]


def rom_offset(v):
    """The file offset of a ROM address written as the layouts write them (0x8BAAAA, or 0xBBAAAA below bank 0x20)."""
    bank, addr = (v >> 16) & 0xff, v & 0xffff
    if addr < 0x8000 or not (bank < 0x20 or 0x80 <= bank < 0xa0):
        return None
    return (bank & 0x7f) * 0x8000 + (addr & 0x7fff)


deltas = {}   # the shifts found in each bank: a table found more than once is taken where its bank's shift puts it


def find(o):
    """Where the base's bytes at o are in the other ROM: unchanged in place first, else found once, else among the
    places found the one its bank's shift (from the tables already placed) points to."""
    if base[o:o + 16] == other[o:o + 16]:
        return o
    candidates = []
    for n in (32, 24, 16, 12, 8):
        w = base[o:o + n]
        if len(w) < n:
            continue
        hits = []
        k = other.find(w)
        while k != -1 and len(hits) < 8:
            hits.append(k)
            k = other.find(w, k + 1)
        if len(hits) == 1:
            deltas.setdefault(o // 0x8000, []).append(hits[0] - o)
            return hits[0]
        if hits and not candidates:
            candidates = hits
    shifts = deltas.get(o // 0x8000)
    if candidates and shifts:
        shift = sorted(shifts)[len(shifts) // 2]
        best = min(candidates, key=lambda h: abs(h - o - shift))
        if abs(best - o - shift) <= 0x20:
            return best
    return None


# 65816 opcodes that take a 16-bit address (absolute, absolute indexed, JSR/JMP) or a 24-bit one (long)
ABS_OPS = {0x0d, 0x1d, 0x19, 0x2d, 0x3d, 0x39, 0x4d, 0x5d, 0x59, 0x6d, 0x7d, 0x79, 0x8d, 0x9d, 0x99, 0xad, 0xbd, 0xb9,
           0xcd, 0xdd, 0xd9, 0xed, 0xfd, 0xf9, 0xac, 0xbc, 0xae, 0xbe, 0x8c, 0x8e, 0x9c, 0x9e, 0x2c, 0x3c, 0xcc, 0xec,
           0x20, 0x4c, 0x6c, 0x7c, 0xfc, 0xa9, 0xa2, 0xa0, 0xf4}
LONG_OPS = {0x0f, 0x1f, 0x2f, 0x3f, 0x4f, 0x5f, 0x6f, 0x7f, 0x8f, 0x9f, 0xaf, 0xbf, 0xcf, 0xdf, 0xef, 0xff, 0x22, 0x5c}


def code_refs(o, near=4):
    """The places in the base ROM's code whose operand is the base's address o (or up to `near` bytes after it, a
    table read from its second entry): (operand's place, its size, how far after o it points)."""
    bank, a16 = o // 0x8000, 0x8000 | (o % 0x8000)
    refs = []
    for d in range(-near, near + 1):
        v = a16 + d
        if not 0x8000 <= v < 0x10000:
            continue
        lo, hi = v & 0xff, v >> 8
        for bk in (bank, bank | 0x80):
            pat = bytes([lo, hi, bk])
            k = base.find(pat)
            while k != -1:
                if base[k - 1] in LONG_OPS:
                    refs.append((k, 3, d))
                k = base.find(pat, k + 1)
        pat = bytes([lo, hi])
        k = base.find(pat)
        while k != -1 and len(refs) < 400:
            # a 16-bit operand: read by code in the table's own bank (its data bank most often)
            if base[k - 1] in ABS_OPS and k // 0x8000 == bank and base[k + 2:k + 3] not in (bytes([bank]), bytes([bank | 0x80])):
                refs.append((k, 2, d))
            k = base.find(pat, k + 1)
    return refs


def find_by_code(o):
    """Where the other ROM's code reads what the base's code reads at o: each reference's instruction found again by
    the code around it (its operand left out), its operand there; the address most of them give."""
    votes = collections.Counter()
    for k, n, d in code_refs(o):
        pre, post = base[k - 7:k], base[k + n:k + n + 6]
        hits = []
        h = other.find(pre)
        while h != -1 and len(hits) < 3:
            if other[h + 7 + n:h + 7 + n + 6] == post:
                hits.append(h + 7)
            h = other.find(pre, h + 1)
        if len(hits) != 1:
            continue
        p = hits[0]
        v = other[p] | other[p + 1] << 8
        bank = other[p + 2] & 0x7f if n == 3 else p // 0x8000
        if v < 0x8000:
            continue
        votes[bank * 0x8000 + (v & 0x7fff) - d] += 1
    if not votes:
        return None
    (best, count), = votes.most_common(1)
    return best if count >= 2 or len(votes) == 1 else None


moved = kept = checks = 0


def replace(m):
    global moved, kept, checks
    text = m.group(0)
    v = int(text, 16)
    o = rom_offset(v)
    if o is None:
        return text
    h = find(o)
    if h is None:
        h = find_by_code(o)
    if h is None:
        checks += 1
        return text + ' /* CHECK */'
    w = ((h // 0x8000) << 16) | 0x8000 | (h % 0x8000)
    w |= v & 0x800000
    if w == v:
        kept += 1
        return text
    moved += 1
    return f'0x{w:0{len(text) - 2}X}'


re.sub(r'0x[0-9A-Fa-f]{5,6}\b', replace, block)   # a first pass: each bank's shifts
moved = kept = checks = 0
out = re.sub(r'0x[0-9A-Fa-f]{5,6}\b', replace, block)
out = out.replace(f'public static readonly RomLayout {name} = new()', f'public static readonly RomLayout {new_name} = new()', 1)
print(out)
print(f'// {moved} addresses moved, {kept} the same, {checks} to check', file=sys.stderr)
