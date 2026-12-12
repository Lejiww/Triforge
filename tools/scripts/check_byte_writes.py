"""Find C functions that write a variable through BYTE(v) = ... whose C# twin writes the whole word (v = ...).

Usage: python tools/scripts/check_byte_writes.py

Masked writes like `v = (ushort)(v & 0xff00 | x)` are reported too: check them by eye (most are correct).
Run from the repo root; the C reference is expected in external/zelda3-reference.
"""
import re,glob,os
def funcs(files, hdr):
    out={}
    for f in files:
        cur=None
        for i,line in enumerate(open(f,encoding='utf-8',errors='ignore')):
            m=hdr.match(line)
            if m: cur=m.group(1); out.setdefault(cur,[])
            if cur: out[cur].append((os.path.basename(f),i+1,line.rstrip()))
    return out
C=funcs(glob.glob('external/zelda3-reference/src/*.c'), re.compile(r'^[a-zA-Z].*?\b(\w+)\([^;]*\)\s*\{'))
CS=funcs(glob.glob('src/Triforge.Game/ZeldaGame/*.cs'), re.compile(r'^    (?:\w+ )*static\b[^=(]*?\b(\w+)\('))
for n,lines in sorted(C.items()):
    bvars=set()
    fullw=set()
    for _,_,l in lines:
        for v in re.findall(r'\bBYTE\((\w+)\)\s*(?:=|\+=|-=|\|=|&=|\^=)(?!=)',l): bvars.add(v)
        for v in re.findall(r'(?<![\w(.\[])(\w+)\s*(?:=|\+=|-=|\|=|&=|\^=)(?!=)',l): fullw.add(v)
    bvars-=fullw
    if not bvars or n not in CS: continue
    for _,ln,l in CS[n]:
        for v in bvars:
            if re.search(r'(?<![\w.\[])%s\s*(?:=|\+=|-=|\|=|&=|\^=)(?!=)'%v,l) and 'BYTE' not in l:
                print(f'{n}: {v}  C# line {ln}: {l.strip()}')
