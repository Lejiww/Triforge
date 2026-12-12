"""Print a function's C reference body and every C# definition of it, for side-by-side review.

Usage: python tools/scripts/show_fn.py Name [Name ...]
"""
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import port_audit as pa  # noqa: E402

ROOT = pa.ROOT
REF = os.path.join(ROOT, "external", "zelda3-reference", "src")
SRC = os.path.join(ROOT, "src", "Triforge.Game")


def c_body(name):
    for f in sorted(os.listdir(REF)):
        if not f.endswith(".c"):
            continue
        path = os.path.join(REF, f)
        for fn in pa.parse_c(path):
            if fn["name"] == name:
                lines = open(path, encoding="utf-8", errors="replace").read().split("\n")
                end = fn["line"] - 1
                while end < len(lines) and not lines[end].startswith("}"):
                    end += 1
                return f"{f}:{fn['line']}", "\n".join(lines[fn["line"] - 1:end + 1])
    return None, None


def cs_bodies(name):
    res = []
    for d, dirs, files in os.walk(SRC):
        dirs[:] = [x for x in dirs if x not in ("bin", "obj")]
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(d, f)
            for m in pa.parse_cs(path):
                if m["name"] != name:
                    continue
                lines = open(path, encoding="utf-8-sig", errors="replace").read().split("\n")
                i, depth, seen = m["line"] - 1, 0, False
                out = []
                while i < len(lines):
                    out.append(lines[i])
                    depth += lines[i].count("{") - lines[i].count("}")
                    seen |= "{" in lines[i]
                    if (seen and depth <= 0) or (not seen and lines[i].rstrip().endswith(";")):
                        break
                    i += 1
                res.append((f"{os.path.relpath(path, ROOT)}:{m['line']}", "\n".join(out)))
    return res


for name in sys.argv[1:]:
    where, body = c_body(name)
    print(f"===== C {where or '(not found)'}")
    print(body or "")
    for where, body in cs_bodies(name):
        print(f"----- C# {where}")
        print(body)
    print()
