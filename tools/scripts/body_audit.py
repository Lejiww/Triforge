"""Find C# functions whose body lost part of the C: calls or RAM variables used by the C function
that its C# twin never mentions. This catches "compressed" ports that port_audit's size check misses.

Usage: python tools/scripts/body_audit.py [--min N] [--file sprite_main.c] [--name REGEX]
Writes docs/dev/body-audit.txt (one line per suspicious function, worst first).
"""
import argparse
import os
import re
import sys
from collections import defaultdict

sys.path.insert(0, os.path.dirname(__file__))
import port_audit as pa  # noqa: E402

REF = os.path.join(pa.ROOT, "external", "zelda3-reference", "src")
SRC = os.path.join(pa.ROOT, "src", "Triforge.Game")

# C macros / helpers with no 1:1 C# call, and keywords
IGNORE = {
    "if", "while", "for", "switch", "return", "sizeof", "do", "case", "else", "default", "break", "continue", "goto",
    "BYTE", "WORD", "DWORD", "HIBYTE", "LOBYTE", "XY", "assert", "countof", "arraysize", "abs", "memcpy", "memset",
    "uint8", "uint16", "uint32", "int8", "int16", "int32", "uint", "int", "bool", "const", "static", "void", "struct",
    "GetOamCurPtr", "kJoypadL_A", "kJoypadL_X", "kJoypadL_R", "kJoypadL_L", "kJoypadH_B", "kJoypadH_Y",
    "kJoypadH_Select", "kJoypadH_Start", "kJoypadH_Up", "kJoypadH_Down", "kJoypadH_Left", "kJoypadH_Right",
    "true", "false", "NULL", "g_ram", "oam_buf", "R0", "R2", "R4", "R6", "R8", "R10", "R12", "R14", "R16", "R18", "R20",
    "assert", "printf", "EmuSyncMemoryRegion", "EmuSynchronizeWholeState", "FindInByteArray", "FindInWordArray",
    "WORD_PTR", "PAIR16", "uint8_t", "x", "y", "k", "j", "i", "t", "a", "b", "c", "d", "info", "oam", "pt",
}


def ram_names():
    """Global variable names declared in variables.h / features.h / zelda_rtl.h (macros onto g_ram)."""
    names = set()
    for f in ("variables.h", "features.h", "zelda_rtl.h"):
        p = os.path.join(REF, f)
        if os.path.exists(p):
            for m in re.finditer(r"#define\s+([A-Za-z_]\w*)\s*\(", open(p, encoding="utf-8", errors="replace").read()):
                names.add(m.group(1))
    return names


def c_functions():
    res = {}
    for f in sorted(os.listdir(REF)):
        if not f.endswith(".c") or f in pa.PLATFORM_FILES:
            continue
        raw = open(os.path.join(REF, f), encoding="utf-8", errors="replace").read()
        lines = pa.strip_code(raw, False).split("\n")
        for fn in pa.parse_c(os.path.join(REF, f)):
            i = fn["line"] - 1
            k = i
            while k < len(lines) and not lines[k].startswith("}"):
                k += 1
            body = "\n".join(lines[i:k + 1])
            body = body[body.find("{") + 1:]
            res.setdefault(fn["name"], (f, fn["line"], body))
    return res


def cs_functions():
    res = defaultdict(list)
    head_re = re.compile(r"^\s*(?:(?:public|private|internal|protected|static|unsafe|override|virtual|new|extern|partial)\s+)+"
                         r"[\w<>\[\],\.\?\s]*?\b([A-Za-z_]\w*)\s*\(")
    for d, dirs, files in os.walk(SRC):
        dirs[:] = [x for x in dirs if x not in pa.CS_SKIP_DIRS]
        for f in files:
            if not f.endswith(".cs"):
                continue
            p = os.path.join(d, f)
            code = pa.strip_code(open(p, encoding="utf-8-sig", errors="replace").read(), True)
            for m in re.finditer(head_re.pattern, code, re.M):
                name = m.group(1)
                if name in pa.CS_KEYWORDS:
                    continue
                p0, depth = m.end(), 1
                while p0 < len(code) and depth:
                    depth += {"(": 1, ")": -1}.get(code[p0], 0)
                    p0 += 1
                mm = re.match(r"\s*(?:where[^{;=]*)?(\{|=>|;)", code[p0:p0 + 400])
                if not mm or mm.group(1) == ";":
                    continue
                if mm.group(1) == "=>":
                    body = code[p0:code.find(";", p0)]
                else:
                    b = p0 + mm.end() - 1
                    depth, q = 0, b
                    while q < len(code):
                        if code[q] == "{":
                            depth += 1
                        elif code[q] == "}":
                            depth -= 1
                            if depth == 0:
                                break
                        q += 1
                    body = code[b + 1:q]
                line = code.count("\n", 0, m.start()) + 1
                res[name].append((os.path.relpath(p, pa.ROOT).replace("\\", "/"), line, body))
    return res


def idents(body):
    ids = set(re.findall(r"\b[A-Za-z_]\w*\b", body))
    # C# array accessors: Get_x(i) / Set_x(i, v) stand for x[i]
    return ids | {re.sub(r"^(?:Get|Set)_", "", w) for w in ids}


def calls(body):
    return set(re.findall(r"\b([A-Za-z_]\w*)\s*\(", body))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--min", type=int, default=1, help="minimum number of missing names to report")
    ap.add_argument("--file", help="only this C file")
    ap.add_argument("--name", help="only C function names matching this regex")
    a = ap.parse_args()

    ram = ram_names()
    cfn = c_functions()
    csfn = cs_functions()
    out = []
    for name, (cfile, cline, cbody) in cfn.items():
        if a.file and cfile != a.file:
            continue
        if a.name and not re.search(a.name, name):
            continue
        cands = csfn.get(name) or csfn.get(pa.ALIASES.get(name, "")) or []
        if not cands and name.startswith("SpritePrep_"):
            cands = csfn.get("Prep_" + name[len("SpritePrep_"):], [])
        if not cands:
            continue
        # follow thin wrappers (body = a single call) to the function doing the work
        texts, seen, todo = [], {name}, [b for _, _, b in cands]
        while todo:
            b = todo.pop()
            texts.append(b)
            cl = calls(b) - IGNORE
            if b.count(";") <= 1 and len(cl) == 1:
                callee = next(iter(cl))
                if callee not in seen and callee in csfn:
                    seen.add(callee)
                    todo += [bb for _, _, bb in csfn[callee]]
        cs_ids = idents("\n".join(texts))
        # calls of C functions that exist in the port, missing from the C# body
        miss_calls = sorted(c for c in calls(cbody) - IGNORE
                            if c in cfn and c not in cs_ids and c != name)
        # RAM variables used by the C body, never mentioned by the C# body
        miss_vars = sorted(v for v in (idents(cbody) & ram) - IGNORE if v not in cs_ids)
        n = len(miss_calls) + len(miss_vars)
        if n >= a.min:
            f, l, _ = cands[0]
            out.append((n, name, cfile, cline, f, l, miss_calls, miss_vars))
    out.sort(key=lambda r: (-r[0], r[1]))
    path = os.path.join(pa.ROOT, "docs", "dev", "body-audit.txt")
    with open(path, "w", encoding="utf-8") as fp:
        for n, name, cfile, cline, f, l, mc, mv in out:
            fp.write(f"{n:3} {name}  ({cfile}:{cline} -> {f}:{l})  calls={','.join(mc)}  vars={','.join(mv)}\n")
    print(f"{len(out)} functions with missing calls/variables -> {os.path.relpath(path, pa.ROOT)}")
    per = defaultdict(int)
    for r in out:
        per[r[2]] += 1
    print("per C file:", ", ".join(f"{f}={n}" for f, n in sorted(per.items(), key=lambda x: -x[1])))
    for r in out[:15]:
        print(f"{r[0]:3} {r[1]}  calls={','.join(r[6])}  vars={','.join(r[7])}"[:200])


if __name__ == "__main__":
    main()
