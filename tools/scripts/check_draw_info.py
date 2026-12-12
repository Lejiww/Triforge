"""Compare, per function, the Sprite_DrawMultiple / Sprite_DrawMultiplePlayerDeferred calls of the C and the C#:
which variant is called and whether PrepOamCoordsRet *info is passed (C: non-NULL, C#: ref/out info).
A missing info leaves the shadow / follow-up draw at (0,0).

Usage: python tools/scripts/check_draw_info.py  (from the repo root)
"""
import re,glob
from collections import Counter
def scan(files, hdr, cs):
    out={}
    for f in files:
        cur=None
        for line in open(f,encoding='utf-8',errors='ignore'):
            m=hdr.match(line)
            if m: cur=m.group(1); out.setdefault(cur,Counter())
            if not cur: continue
            for fn,args in re.findall(r'\b(Sprite_DrawMultiple(?:PlayerDeferred)?)\((.*?)\);',line):
                if cs: info = 'ref ' in args or 'out ' in args
                else: info = args.split(',')[-1].strip()!='NULL'
                out[cur][(fn,info)]+=1
    return out
C=scan(glob.glob('external/zelda3-reference/src/*.c'), re.compile(r'^[a-zA-Z].*?\b(\w+)\([^;]*\)\s*\{'),False)
CS=scan(glob.glob('src/Triforge.Game/ZeldaGame/*.cs'), re.compile(r'^    (?:\w+ )*static\b[^=(]*?\b(\w+)\('),True)
for n,c in sorted(C.items()):
    if not c: continue
    d=CS.get(n)
    if d is None: print(n,'NOT FOUND in C#'); continue
    if c!=d:
        # ignore info mismatch when C# lacks info but C doesn't use it afterwards? report all
        print(n,dict(c),'| C#',dict(d))
