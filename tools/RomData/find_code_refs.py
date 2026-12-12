# Where the other version's code reads each of the C code's tables: the USA ROM's instructions that take the table's
# address (16-bit operand, or 24-bit), the same instructions found in the other ROM (the bytes around them, the
# operand left open), their operand there. Surer than the contents (a version may keep an old copy of a table it no
# longer reads). Prints, for the tables of the files given, the address(es) the other version reads and how much of
# the table is the same there.
#   python -I tools/RomData/find_code_refs.py <USA rom> <other rom> <file.c>...
import collections, glob, os, re, sys

def load(p):
    d = open(p, 'rb').read()
    return d[0x200:] if (len(d) & 0xfffff) == 0x200 else d

us, other = load(sys.argv[1]), load(sys.argv[2])
files = set(sys.argv[3:])
ref = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'external', 'zelda3-reference')

def off(ea): return ((ea >> 16) & 0x7f) * 0x8000 + (ea & 0x7fff)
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

def refs_in_other(ea):
    """The other ROM's operands at the places its code matches the USA code reading ea (within 4 bytes of it)."""
    lo, hi, bank = ea & 0xff, (ea >> 8) & 0xff, (ea >> 16) & 0xff
    res = collections.Counter()
    for m in re.finditer(re.escape(bytes([lo, hi])), us):
        o = m.start()
        if o < 6 or o + 8 > len(us):
            continue
        op = us[o - 1]
        # a plausible instruction: an absolute / long addressing opcode before the operand
        if op not in (0xb9, 0xbd, 0xad, 0xbf, 0xaf, 0xb7, 0xa9, 0xa2, 0xa0, 0xdd, 0xd9, 0xcd, 0x7d, 0x79, 0x6d, 0x3d, 0x39, 0x2d,
                      0x1d, 0x19, 0x0d, 0x5d, 0x59, 0x4d, 0xfd, 0xf9, 0xed, 0xbe, 0xbc, 0xae, 0xac, 0xdf, 0xcf, 0x7f, 0x6f, 0x3f, 0x2f):
            continue
        long = op in (0xbf, 0xaf, 0xdf, 0xcf, 0x7f, 0x6f, 0x3f, 0x2f)
        if long and (us[o + 2] & 0x7f) != (bank & 0x7f):
            continue
        n = 3 if long else 2
        for k in (6, 5, 4):
            pat = re.escape(us[o - k:o]) + b'(' + b'.' * n + b')' + re.escape(us[o + n:o + n + 3])
            hits = list(re.finditer(pat, other, re.S))
            if len(hits) == 1:
                v = hits[0].group(1)
                if long:
                    nea = (v[0] | v[1] << 8 | v[2] << 16) | 0x800000
                else:
                    # a short operand: the bank of the data the code reads (the other ROM's code bank, as the USA one)
                    code_bank_us, code_bank_other = o // 0x8000, hits[0].start() // 0x8000
                    data_bank = (bank & 0x7f) - code_bank_us + code_bank_other if (bank & 0x7f) == code_bank_us else bank & 0x7f
                    nea = 0x800000 | data_bank << 16 | v[0] | v[1] << 8
                res[nea] += 1
                break
    return res

for f in sorted(glob.glob(os.path.join(ref, 'src', '*.c'))):
    if os.path.basename(f) not in files:
        continue
    src = open(f, encoding='utf-8', errors='replace').read()
    for m in arr.finditer(src):
        tp, name, dims, body = m.groups()
        vals = values(body)
        if not vals or len(vals) < 4:
            continue
        n, signed = SIZES[tp]
        try:
            b = b''.join(int(v).to_bytes(n, 'little', signed=signed) for v in vals)
        except OverflowError:
            continue
        hits = [x.start() for x in re.finditer(re.escape(b), us)]
        if len(hits) != 1:
            print('%-14s %-40s %5d B  in the USA ROM: %d times' % (os.path.basename(f), name, len(b), len(hits)))
            continue
        ea = ea_of(hits[0])
        votes = refs_in_other(ea)
        line = '%-14s %-40s %5d B us=%06x' % (os.path.basename(f), name, len(b), ea)
        for a, c in votes.most_common(3):
            ob = other[off(a):off(a) + len(b)]
            same = sum(1 for k in range(len(b)) if k < len(ob) and b[k] == ob[k])
            line += '  %06x:%d %3.0f%%' % (a, c, 100 * same / len(b))
        print(line)
