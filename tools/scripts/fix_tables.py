"""Copy the values of uniquely-named C constant tables into C# arrays of the same name that differ.

Usage: python tools/scripts/fix_tables.py NAME [NAME ...]

Only tables whose name is defined exactly once in the C reference are touched. The C# element
type is kept; values are written as in the C source (hex stays hex).
"""
import os
import re
import sys

sys.path.insert(0, os.path.dirname(__file__))
import check_tables as ct  # noqa: E402


def main():
    names = set(sys.argv[1:])
    cdefs = {}
    for f in os.listdir(ct.REF):
        if f.endswith(".c"):
            txt = ct.strip_comments(open(os.path.join(ct.REF, f), encoding="utf-8", errors="replace").read())
            for m in ct.C_RE.finditer(txt):
                vals = ct.values(m.group(4))
                if vals is not None and ct.declared_size(m.group(3)) > len(vals):
                    continue  # zero-padded by the declared size: fix by hand
                cdefs.setdefault(m.group(2), []).append(m.group(4))
    for d, dirs, files in os.walk(ct.SRC):
        dirs[:] = [x for x in dirs if x not in ("bin", "obj")]
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(d, f)
            txt = open(path, encoding="utf-8-sig").read()
            changed = False
            for name in names:
                if len(cdefs.get(name, [])) != 1:
                    continue
                body = re.sub(r"\s+", " ", cdefs[name][0]).strip().rstrip(",")
                pat = re.compile(r"((?:byte|sbyte|ushort|short|uint|int)\[\]\s+" + name + r"\s*=\s*(?:new\s+\w+\s*\[\s*\]\s*)?)\{.*?\};", re.S)
                new, n = pat.subn(lambda m: m.group(1) + "{ " + body + " };", txt)
                if n:
                    txt, changed = new, True
                    print(f"{os.path.relpath(path, ct.ROOT)}: {name} <- C values")
            if changed:
                open(path, "w", encoding="utf-8").write(txt)


if __name__ == "__main__":
    main()
