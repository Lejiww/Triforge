"""List C functions that have more than one C# implementation.

Usage: python tools/scripts/find_duplicates.py [--all]

The canonical C# home of a C function is the class named after its C file
(dungeon.c -> Dungeon, sprite_main.c -> SpriteMain*, ...). Any other copy should be
a pure forwarder to the canonical one, or not exist. Non-forwarding copies are bugs
waiting to happen: callers in that class silently run a different (often empty or
simplified) body. By default only those are listed; --all also lists forwarders.
"""
import argparse
import os
import re
import sys
from collections import defaultdict

sys.path.insert(0, os.path.dirname(__file__))
import port_audit as pa  # noqa: E402

CANONICAL = {
    "ancilla.c": "Ancilla", "attract.c": "Attract", "audio.c": "Audio",  # config.c (ini parsing) is host-specific, not checked
    "dungeon.c": "Dungeon", "ending.c": "Ending", "hud.c": "Hud", "load_gfx.c": "LoadGfx",
    "messaging.c": "Messaging", "misc.c": "Misc", "nmi.c": "Nmi", "overlord.c": "Overlord",
    "overworld.c": "Overworld", "player.c": "Player", "player_oam.c": "PlayerOam", "poly.c": "Poly",
    "select_file.c": "SelectFile", "sprite.c": "Sprite", "sprite_main.c": "SpriteMain",
    "tagalong.c": "Tagalong", "tile_detect.c": "TileDetect", "util.c": "Util", "zelda_rtl.c": "ZeldaRtl",
}


def class_of(path):
    base = os.path.splitext(os.path.basename(path))[0]
    return "SpriteMain" if base.startswith("SpriteMain") else base


def body_of(path, line):
    """Raw text of the method starting at 1-based line (up to the matching brace or ';')."""
    raw = open(path, encoding="utf-8-sig", errors="replace").read()
    code = pa.strip_code(raw, True)
    lines = code.split("\n")
    start = sum(len(l) + 1 for l in lines[:line - 1])
    p = code.find("(", start)
    depth = 0
    while p < len(code):
        depth += {"(": 1, ")": -1}.get(code[p], 0)
        p += 1
        if depth == 0:
            break
    m = re.match(r"\s*(\{|=>)", code[p:])
    if not m:
        return ""
    if m.group(1) == "=>":
        return code[p + m.end():code.find(";", p)].strip()
    b = p + m.end() - 1
    depth, q = 0, b
    while q < len(code):
        depth += {"{": 1, "}": -1}.get(code[q], 0)
        if depth == 0:
            break
        q += 1
    return code[b + 1:q].strip()


def is_forwarder(name, body, canonical):
    # `Canonical.Name(args)` or `return Canonical.Name(args);` with nothing else.
    pat = rf"^(return\s+)?(\w+\.)*{canonical}\.{re.escape(name)}\s*\([^;{{}}]*\)\s*;?$"
    return re.match(pat, body.strip()) is not None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--all", action="store_true")
    a = ap.parse_args()
    root = pa.ROOT
    src = os.path.join(root, "src", "Triforge.Game")
    ref = os.path.join(root, "external", "zelda3-reference", "src")

    cfile = {}
    for f in os.listdir(ref):
        if f.endswith(".c"):
            for fn in pa.parse_c(os.path.join(ref, f)):
                cfile[fn["name"]] = f
    cs = defaultdict(list)
    for d, dirs, files in os.walk(src):
        dirs[:] = [x for x in dirs if x not in ("bin", "obj")]
        for f in files:
            if f.endswith(".cs"):
                p = os.path.join(d, f)
                for m in pa.parse_cs(p):
                    cs[m["name"]].append((p, m["line"]))

    bad = 0
    for name in sorted(cs, key=lambda n: (cfile.get(n, ""), n)):
        if name not in cfile or cfile[name] not in CANONICAL:
            continue
        copies = cs[name]
        if len({class_of(p) for p, _ in copies}) < 2:
            continue
        canonical = CANONICAL[cfile[name]]
        for p, line in copies:
            if class_of(p) == canonical:
                continue
            body = body_of(p, line)
            fwd = is_forwarder(name, body, canonical)
            if fwd and not a.all:
                continue
            bad += not fwd
            rel = os.path.relpath(p, root).replace("\\", "/")
            kind = "forwarder" if fwd else ("EMPTY" if body == "" else "COPY")
            has_canon = any(class_of(q) == canonical for q, _ in copies)
            print(f"{kind:9s} {name:45s} {rel}:{line}  (C: {cfile[name]}, canonical {canonical}"
                  f"{'' if has_canon else ' MISSING'})  | {body[:70]!r}")
    print(f"\n{bad} non-forwarding duplicate(s)")


if __name__ == "__main__":
    main()
