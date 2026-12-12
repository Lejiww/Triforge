"""Compare every constant table of the C reference with the C# array of the same name.

Usage: python tools/scripts/check_tables.py [--verbose]

C side: `static const <int type> kName[...] = { ... };` (also non-static const) in src/*.c.
C# side: `<int type>[] kName = { ... };` / `new T[] { ... }` / `new T[N]` (placeholder) in src/Triforge.Game.
Values are compared numerically after reducing both to the C element width, so signed/unsigned
spellings of the same bits match. Tables of structs (DrawMultipleData, ...) are skipped.
"""
import os
import re
import sys

sys.path.insert(0, os.path.dirname(__file__))
import find_duplicates as fd  # noqa: E402

# C# class -> C files its tables can come from (class files hold the port of one C file).
CLASS_TO_C = {}
for cfile, cls in fd.CANONICAL.items():
    CLASS_TO_C.setdefault(cls, set()).add(cfile)

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
REF = os.path.join(ROOT, "external", "zelda3-reference", "src")
SRC = os.path.join(ROOT, "src", "Triforge.Game")

C_RE = re.compile(r"(?:static\s+)?const\s+(u?int(?:8|16|32))\s+(k\w+)\s*\[([^\]]*)\]\s*=\s*\{(.*?)\};", re.S)
CS_RE = re.compile(r"(?:byte|sbyte|ushort|short|uint|int)\[\]\s+(k\w+)\s*=\s*(?:new\s+\w+\s*\[\s*\]\s*)?\{(.*?)\};", re.S)
CS_EMPTY_RE = re.compile(r"(?:byte|sbyte|ushort|short|uint|int)\[\]\s+(k\w+)\s*=\s*new\s+\w+\s*\[\s*([^\]\s]+)\s*\]\s*;")
NUM_RE = re.compile(r"-?0x[0-9a-fA-F]+|-?\d+")
CAST_RE = re.compile(r"\((?:byte|sbyte|ushort|short|int|uint|int8|uint8|int16|uint16)\)")


def strip_comments(t):
    t = re.sub(r"/\*.*?\*/", " ", t, flags=re.S)
    return re.sub(r"//[^\n]*", " ", t)


def values(body):
    body = CAST_RE.sub("", strip_comments(body))
    body = re.sub(r"unchecked\s*\(", "(", body)
    if re.search(r"[A-Za-z_]\w*\s*\(|\b(?!0x)[A-Za-z_]\w*\b", body.replace("0x", "")):
        # expressions / identifiers: allow simple ones only
        if re.search(r"[A-Za-z_]", re.sub(r"0x[0-9a-fA-F]+", "", body)):
            return None
    return [int(x, 0) for x in NUM_RE.findall(body)]


def declared_size(dim):
    """Element count of a C array dimension like `48`, `8 * 6` or `` (0 if not a constant)."""
    if not re.fullmatch(r"[\d\s*+x()a-fA-F]*", dim) or not dim.strip():
        return 0
    try:
        return int(eval(dim, {"__builtins__": {}}))
    except Exception:
        return 0


def main():
    verbose = "--verbose" in sys.argv
    ctabs = {}
    for f in os.listdir(REF):
        if f.endswith(".c"):
            txt = strip_comments(open(os.path.join(REF, f), encoding="utf-8", errors="replace").read())
            for m in C_RE.finditer(txt):
                vals = values(m.group(4))
                if vals is not None:
                    vals += [0] * (declared_size(m.group(3)) - len(vals))  # C zero-fills to the declared size
                    bits = int(re.search(r"\d+", m.group(1)).group())
                    ctabs.setdefault(m.group(2), []).append((f, bits, vals))
    bad = 0
    checked = 0
    for d, dirs, files in os.walk(SRC):
        dirs[:] = [x for x in dirs if x not in ("bin", "obj")]
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(d, f)
            txt = open(path, encoding="utf-8-sig", errors="replace").read()
            rel = os.path.relpath(path, ROOT).replace("\\", "/")
            allowed = CLASS_TO_C.get(fd.class_of(path))
            for m in CS_EMPTY_RE.finditer(txt):
                if m.group(1) in ctabs:
                    bad += 1
                    print(f"{rel}: {m.group(1)} is a placeholder (new T[{m.group(2)}]) but the C has data")
            for m in CS_RE.finditer(txt):
                name = m.group(1)
                if name not in ctabs:
                    continue
                cands = [t for t in ctabs[name] if allowed is None or t[0] in allowed] or ctabs[name]
                if len(ctabs[name]) > 1 and not any(allowed and t[0] in allowed for t in ctabs[name]):
                    continue  # generic name defined in several other C files: can't tell which one
                csv = values(m.group(2))
                if csv is None:
                    continue
                # several C tables may share a name (function-local statics); accept any match
                ok = False
                for cf, bits, cv in cands:
                    mask = (1 << bits) - 1
                    if len(cv) == len(csv) and all((a & mask) == (b & mask) for a, b in zip(cv, csv)):
                        ok = True
                        break
                checked += 1
                if not ok:
                    bad += 1
                    cf, bits, cv = cands[0]
                    diffs = [(i, a, b) for i, (a, b) in enumerate(zip(cv, csv)) if (a & ((1 << bits) - 1)) != (b & ((1 << bits) - 1))]
                    print(f"{rel}: {name} differs from {cf} (C {len(cv)} values, C# {len(csv)})"
                          + (f" first diffs {diffs[:4]}" if verbose or diffs else ""))
    print(f"{checked} tables compared, {bad} mismatch(es)")


if __name__ == "__main__":
    main()
