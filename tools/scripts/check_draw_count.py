"""Compare the entry count `n` passed to Sprite_DrawMultiple(PlayerDeferred) per function, C vs C#.
The C# overload is (k, src, srcOffset, n): swapped offset/count arguments show up here.

Usage: python tools/scripts/check_draw_count.py  (from the repo root)
"""
import re,glob
from collections import Counter
def split(a):
    out=[];d=0;cur=''
    for ch in a:
        if ch in '([{': d+=1
        if ch in ')]}': d-=1
        if ch==',' and d==0: out.append(cur.strip()); cur=''
        else: cur+=ch
    out.append(cur.strip()); return out
def scan(files,hdr,cs):
    out={}
    for f in files:
        cur=None
        for line in open(f,encoding='utf-8',errors='ignore'):
            m=hdr.match(line)
            if m: cur=m.group(1); out.setdefault(cur,Counter())
            if not cur: continue
            for fn,args in re.findall(r'\b(Sprite_DrawMultiple(?:PlayerDeferred)?)\((.*)\);',line):
                a=split(args)
                if not cs: n=a[2]
                else:
                    if fn.endswith('Deferred') and len(a)==5: n=a[2]
                    else: n=a[3]
                out[cur][n]+=1
    return out
C=scan(glob.glob('external/zelda3-reference/src/*.c'),re.compile(r'^[a-zA-Z].*?\b(\w+)\([^;]*\)\s*\{'),False)
CS=scan(glob.glob('src/Triforge.Game/ZeldaGame/*.cs'),re.compile(r'^    (?:\w+ )*static\b[^=(]*?\b(\w+)\('),True)
for n,c in sorted(C.items()):
    if c and n in CS and c!=CS[n]: print(n,dict(c),'| C#',dict(CS[n]))
