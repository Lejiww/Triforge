# How far another version's code is from the USA's, function by function: each function of the zelda3 C (its USA
# address in a comment, "// 8xxxxx"; its length: up to the next function's address) found in the other ROM (pieces of
# its bytes voting for where it starts), its bytes compared there with the operands masked (a 16/24-bit address that
# moved is not a change of the code). Prints each function's state and a summary by C file:
#   same      - identical bytes
#   moved     - only addresses differ (relocated data/code)
#   changed   - instructions differ (a behaviour of that version, to port)
#   not found - nothing of it found (rewritten, or moved beyond recognition)
#   python tools/RomData/compare_code.py <USA rom> <other rom> [--list changed|moved|same|'not found'|all] [--from <rom>]
# --from <rom>: each function taken from that version (found there from the USA's) and compared with the other's: what
# a revision changed from the version it came from (Japan 1.1 --from Japan 1.0; a PAL version --from the France one).
# The list gives each function's place in the other ROM (BANK:ADDR, LoROM; '-' when not found).
import collections, difflib, glob, os, re, sys

def load(p):
    d = open(p, 'rb').read()
    return d[0x200:] if (len(d) & 0xfffff) == 0x200 else d

us, other = load(sys.argv[1]), load(sys.argv[2])
base = load(sys.argv[sys.argv.index('--from') + 1]) if '--from' in sys.argv else None
show = sys.argv[sys.argv.index('--list') + 1] if '--list' in sys.argv else None
ref = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'external', 'zelda3-reference')

def off(ea): return ((ea >> 16) & 0x7f) * 0x8000 + (ea & 0x7fff)

funcs = []
for f in glob.glob(os.path.join(ref, 'src', '*.c')):
    for m in re.finditer(r'^[A-Za-z][^\n;]*?(\w+)\([^)]*\)\s*\{\s*//\s*([0-9a-f]{6})', open(f, encoding='utf-8', errors='replace').read(), re.M):
        funcs.append((int(m.group(2), 16), m.group(1), os.path.basename(f)))
funcs = sorted(set(funcs))
# lengths: to the next function in the same bank (all of it: a change in a long function's end counts), at most 8 KB
items = []
for i, (ea, name, f) in enumerate(funcs):
    nxt = funcs[i + 1][0] if i + 1 < len(funcs) else ea + 64
    n = nxt - ea if (nxt >> 16) == (ea >> 16) and nxt > ea else 64
    items.append((ea, min(n, 8192), name, f))

K = 8
idx = collections.defaultdict(list)
for i in range(len(other) - K):
    idx[other[i:i + K]].append(i)

# 65816 instruction lengths (opcode -> bytes), M/X flags taken as 16-bit for immediates when ambiguous is not
# needed: operands are masked by position from the USA side's decoding with the flags unknown, so compare loosely
def masked(b):
    return bytes(b)

def where(o, n, src=None, index=None):
    """Where the n bytes of src (the USA's) at o are in the ROM index was made of (the other's), by 8-byte votes."""
    src, index = src or us, index or idx
    votes = collections.Counter()
    for j in range(0, max(1, n - K), 2):
        for h in index.get(src[o + j:o + j + K], [])[:4]:
            votes[h - j] += 1
    return votes.most_common(1)[0] if votes else (None, 0)

base_idx = None
if base is not None:
    base_idx = collections.defaultdict(list)
    for i in range(len(base) - K):
        base_idx[base[i:i + K]].append(i)

stats = collections.defaultdict(collections.Counter)
rows = []
for ea, n, name, f in items:
    o = off(ea)
    a = us[o:o + n]
    if base is not None:
        # the function in the base version first, then the base's bytes looked for in the other
        q, _ = where(o, n, us, base_idx)
        if q is None:
            stats[f]['not found'] += 1
            stats['(all)']['not found'] += 1
            rows.append(('not found', ea, n, name, f, None))
            continue
        a = base[q:q + n]
        o, src = q, base
    else:
        src = us
    p, v = where(o, n, src)
    if p is None:
        state = 'not found'
    else:
        b = other[p:p + n]
        # positional first: differing runs of at most 3 bytes (an address, a constant) and nothing else
        runs, k = [], 0
        while k < len(a):
            if a[k] != b[k]:
                j = k
                while j < len(a) and a[j] != b[j] and j - k < 4:
                    j += 1
                runs.append(j - k)
                k = j
            else:
                k += 1
        if a == b:
            state = 'same'
        elif all(r <= 3 for r in runs) and sum(runs) <= max(6, len(a) // 4):
            state = 'moved'
        else:
            sm = difflib.SequenceMatcher(None, a, b, autojunk=False)
            # differing bytes in runs of at most 2 next to an opcode-like byte: an operand; else the code itself
            changed = 0
            for tag, i1, i2, j1, j2 in sm.get_opcodes():
                if tag == 'equal':
                    continue
                if tag == 'replace' and i2 - i1 == j2 - j1 and i2 - i1 <= 3:
                    continue   # an address / a constant of the same size
                changed += max(i2 - i1, j2 - j1)
            state = 'moved' if changed == 0 else 'changed'
    stats[f][state] += 1
    stats['(all)'][state] += 1
    rows.append((state, ea, n, name, f, p))

if show:
    for state, ea, n, name, f, p in rows:
        if state == show or show == 'all':
            where = '-' if p is None else '%02X:%04X' % (p // 0x8000, 0x8000 + p % 0x8000)
            print('%-9s %06x %-7s %4d %-14s %s' % (state, ea, where, n, f, name))
print('%-16s %6s %6s %8s %10s' % ('file', 'same', 'moved', 'changed', 'not found'))
for f in sorted(stats, key=lambda k: (k == '(all)', k)):
    s = stats[f]
    print('%-16s %6d %6d %8d %10d' % (f, s['same'], s['moved'], s['changed'], s['not found']))
