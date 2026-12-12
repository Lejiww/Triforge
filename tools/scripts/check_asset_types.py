"""Check that every Assets.GetAssetU8/I8/U16/I16(kXxx_idx, ...) call reads the element width/sign
that external/zelda3-reference/src/assets.h declares for kXxx.

Usage: python tools/scripts/check_asset_types.py
"""
import os
import re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ASSETS_H = os.path.join(ROOT, "external", "zelda3-reference", "src", "assets.h")
SRC = os.path.join(ROOT, "src", "Triforge.Game")

DECL_RE = re.compile(r"#define (k\w+) \(\((u?int(8|16|32))\*\)g_asset_ptrs\[\d+\]\)")
CALL_RE = re.compile(r"GetAsset(U8|I8|U16|I16)\(\s*(?:Assets\.)?(k\w+)_idx")
WANT = {"uint8": "U8", "int8": "I8", "uint16": "U16", "int16": "I16"}


def main():
    types = {}
    for line in open(ASSETS_H, encoding="utf-8", errors="replace"):
        m = DECL_RE.search(line)
        if m:
            types[m.group(1)] = m.group(2)
    bad = 0
    for d, dirs, files in os.walk(SRC):
        dirs[:] = [x for x in dirs if x not in ("bin", "obj")]
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(d, f)
            for no, line in enumerate(open(path, encoding="utf-8-sig", errors="replace"), 1):
                for m in CALL_RE.finditer(line):
                    kind, name = m.groups()
                    want = WANT.get(types.get(name, ""))
                    # A signed read of an unsigned table (or vice versa) with the same width is only a
                    # problem if the result is widened; flag width mismatches always, sign mismatches too.
                    if want and kind != want:
                        bad += 1
                        rel = os.path.relpath(path, ROOT).replace("\\", "/")
                        print(f"{rel}:{no}: GetAsset{kind}({name}) but assets.h declares {types[name]}")
    print(f"{bad} mismatch(es)")


if __name__ == "__main__":
    main()
