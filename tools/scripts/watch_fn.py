"""Temporarily instrument a C# method with RamWatch.Check() after each top-level statement.

Usage:
  python tools/scripts/watch_fn.py Name          # instrument (backup kept in .watchbak)
  python tools/scripts/watch_fn.py --restore     # restore every instrumented file

Then: ZeldaDiff.exe ... --ZELDA_WATCH=0xSTART-0xEND and grep WATCH zelda_debug.log.
"""
import glob
import os
import re
import shutil
import sys

sys.path.insert(0, os.path.dirname(__file__))
import port_audit as pa  # noqa: E402

SRC = os.path.join(pa.ROOT, "src", "Triforge.Game")

if sys.argv[1] == "--restore":
    for bak in glob.glob(os.path.join(SRC, "**", "*.cs.watchbak"), recursive=True):
        shutil.move(bak, bak[:-len(".watchbak")])
        print("restored", os.path.relpath(bak[:-len(".watchbak")], pa.ROOT))
    sys.exit(0)

name = sys.argv[1]
for d, dirs, files in os.walk(SRC):
    dirs[:] = [x for x in dirs if x not in ("bin", "obj")]
    for f in files:
        if not f.endswith(".cs"):
            continue
        path = os.path.join(d, f)
        for m in pa.parse_cs(path):
            if m["name"] != name:
                continue
            if not os.path.exists(path + ".watchbak"):
                shutil.copy(path, path + ".watchbak")
            lines = open(path, encoding="utf-8-sig").read().split("\n")
            i = m["line"] - 1
            while "{" not in lines[i]:
                i += 1
            indent = None
            out = lines[:i + 1] + [f'        RamWatch.Check("{name}: start");']
            depth = lines[i].count("{") - lines[i].count("}")
            j = i + 1
            while depth > 0 and j < len(lines):
                l = lines[j]
                out.append(l)
                depth += l.count("{") - l.count("}")
                st = l.strip()
                nxt = next((x.strip() for x in lines[j + 1:] if x.strip()), "")
                prev = lines[j - 1].strip() if j > 0 else ""
                braceless_if = re.match(r"(else\s+)?if\s*\(|else$|for\s*\(|while\s*\(|foreach\s*\(", prev) and not prev.endswith(("{", ";", "}"))
                if (depth == 1 and st.endswith(";") and not st.startswith(("return", "break", "goto", "continue"))
                        and not nxt.startswith("else") and not braceless_if):
                    label = st[:50].replace('"', "'")
                    out.append(" " * (len(l) - len(l.lstrip())) + f'RamWatch.Check("{name} L{j + 1}: {label}");')
                j += 1
            out += lines[j:]
            open(path, "w", encoding="utf-8").write("\n".join(out))
            print("instrumented", name, "in", os.path.relpath(path, pa.ROOT))
