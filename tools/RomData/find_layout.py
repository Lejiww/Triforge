# Finds where another version of the game keeps what the extraction reads (the RomLayout of src/Triforge.RomData),
# from the USA one: each table by its contents (6-byte pieces of the USA table voting for where it starts in the
# other ROM), and the tables of pointers by the gaps between their pointers (the data they point to moved, not
# changed). What it prints is a proposal: RomDataCheck --versions then shows the assets made from both ROMs side by
# side (identical where the address is right and the version kept the USA's data).
#   python -I tools/RomData/find_layout.py <USA rom> <other rom> [Name...]   (Name...: also try them as pointer tables)
# How the French layout was made (2026-11-02): this, then the game's own tables of pointers (graphics: bank/high/low
# bytes; the NMI's tile maps) found by their shape, the end's code read in both ROMs (its tables moved to bank 0x8A,
# its texts as tile words: EndingText), the messages' numbers (one fewer from the fifth: Text.MessageId).
import collections, re, sys

def load(p):
    d = open(p, 'rb').read()
    return d[0x200:] if (len(d) & 0xfffff) == 0x200 else d

us, other = load(sys.argv[1]), load(sys.argv[2])
extra = set(sys.argv[3:])

def off(ea): return ((ea >> 16) & 0x7f) * 0x8000 + (ea & 0x7fff)
def ea_of(o, like): return (like & 0x800000) | ((o // 0x8000) << 16) | 0x8000 | (o % 0x8000)

repo = __file__.replace('\\', '/').rsplit('/tools/', 1)[0]
src = open(repo + '/src/Triforge.RomData/RomLayout.cs', encoding='utf-8').read()
us_part = src[src.index('public static readonly RomLayout Us'):src.index('public static readonly RomLayout Fr')]
items = [(m.group(1), int(m.group(2), 16)) for m in re.finditer(r'(\w+) = (0x[0-9a-fA-F]+)', us_part)]
items += [(m.group(1), int(m.group(3), 16)) for m in re.finditer(r'new\("(\w+)", (true|false), (0x[0-9a-fA-F]+), ', us_part)]

K = 6
idx = collections.defaultdict(list)
for i in range(len(other) - K):
    idx[other[i:i + K]].append(i)

def vote(ea, length=96):
    o = off(ea)
    votes = collections.Counter()
    for j in range(0, length - K, 2):
        hits = idx.get(us[o + j:o + j + K], [])
        if 0 < len(hits) <= 4:
            for h in hits:
                votes[h - j] += 1
    if not votes:
        return None, 0, 0
    best, n = votes.most_common(1)[0]
    sim = sum(1 for j in range(length) if best + j < len(other) and us[o + j] == other[best + j]) / length
    return best, n, sim

def diffstream(buf, parity):
    vals = [buf[i] | buf[i + 1] << 8 for i in range(parity, len(buf) - 1, 2)]
    return bytes(b for i in range(len(vals) - 1) for b in ((vals[i + 1] - vals[i]) & 0xffff).to_bytes(2, 'little'))

streams = None
def pointers(ea, n=24):
    global streams
    streams = streams or [diffstream(other, 0), diffstream(other, 1)]
    o = off(ea)
    vals = [us[o + 2 * i] | us[o + 2 * i + 1] << 8 for i in range(n)]
    pat = bytes(b for i in range(n - 1) for b in ((vals[i + 1] - vals[i]) & 0xffff).to_bytes(2, 'little'))
    res = []
    for par in (0, 1):
        k = streams[par].find(pat)
        while k >= 0:
            if k % 2 == 0:
                res.append(par + k)
            k = streams[par].find(pat, k + 1)
    return res

for name, ea in items:
    if not (ea & 0x8000):
        print('%-28s us=%06x  (not an address of the ROM: kept)' % (name, ea))
        continue
    b, n, sim = vote(ea)
    line = '%-28s us=%06x -> %s votes=%-3d same=%3.0f%%' % (name, ea, ('%06x' % ea_of(b, ea)) if b is not None else '?', n, sim * 100)
    if name in extra or b is None:
        line += '  pointers: ' + ','.join('%06x' % ea_of(x, ea) for x in pointers(ea)[:4])
    print(line)
