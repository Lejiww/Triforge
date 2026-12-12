"""Find hard-coded WRAM addresses whose own comment names a different variable.

Usage: python tools/scripts/check_ram_literals.py

Checks lines like
    g_ram[0x0C8] = 0x1f; // BYTE(palette_filter_countdown)
against external/zelda3-reference/src/variables.h (+ features.h kRam_*). Understood comment forms:
BYTE(v), LOBYTE(v), HIBYTE(v), WORD(v), v, v[i] (constant index), &v. Lines whose comment names
no known variable are ignored.
"""
import os
import re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
REF = os.path.join(ROOT, "external", "zelda3-reference", "src")
SRC = os.path.join(ROOT, "src", "Triforge.Game")

DEF_RE = re.compile(r"^#define\s+(\w+)\s+\((\*)?\((u?int(8|16|32))\s*\*\)\(g_ram\s*\+\s*(0x[0-9A-Fa-f]+|\d+)\)\)")
ENUM_RE = re.compile(r"^\s*(kRam_\w+)\s*=\s*0x([0-9A-Fa-f]+)")
# g_ram[0xNNN (+ i)] and BitConverter-style (g_ram, 0xNNN)
ACCESS_RE = re.compile(r"g_ram(?:\[|\s*,)\s*0x([0-9A-Fa-f]+)\s*(?:\+\s*(\w+)\s*)?[\]\),]")
COMMENT_VAR_RE = re.compile(r"(LOBYTE|HIBYTE|BYTE|WORD)?\(?&?\s*([A-Za-z_]\w*)\s*(?:\[\s*(\d+)\s*\])?\)?")


def load_vars():
    v = {}
    for line in open(os.path.join(REF, "variables.h"), encoding="utf-8", errors="replace"):
        m = DEF_RE.match(line)
        if m:
            v[m.group(1)] = (int(m.group(5), 0), int(m.group(4)) // 8)
    for line in open(os.path.join(REF, "features.h"), encoding="utf-8", errors="replace"):
        m = ENUM_RE.match(line)
        if m:
            v[m.group(1)] = (int(m.group(2), 16), 1)
    return v


def main():
    var = load_vars()
    bad = 0
    for d, dirs, files in os.walk(SRC):
        dirs[:] = [x for x in dirs if x not in ("bin", "obj")]
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(d, f)
            for no, line in enumerate(open(path, encoding="utf-8-sig", errors="replace"), 1):
                if "//" not in line:
                    continue
                code, comment = line.split("//", 1)
                accesses = ACCESS_RE.findall(code)
                if len(accesses) != 1:
                    continue
                idx = accesses[0][1]
                addr = int(accesses[0][0], 16) + (int(idx) if idx.isdigit() else 0)
                m = COMMENT_VAR_RE.match(comment.strip())
                if not m or m.group(2) not in var:
                    continue
                base, size = var[m.group(2)]
                want = base + (int(m.group(3)) * size if m.group(3) else 0) + (1 if m.group(1) == "HIBYTE" else 0)
                if addr != want:
                    bad += 1
                    rel = os.path.relpath(path, ROOT).replace("\\", "/")
                    print(f"{rel}:{no}: g_ram[0x{addr:X}] but comment says {comment.strip()} = 0x{want:X}")
    print(f"{bad} mismatch(es)")


def check_variables_cs():
    """Compare every RAM-backed property/array in Variables.cs with variables.h (address and width)."""
    var = load_vars()
    path = os.path.join(SRC, "ZeldaGame", "Variables.cs")
    prop_re = re.compile(r"public static (byte|sbyte|ushort|short|uint|int) (\w+) \{ get => (?:\(\w+\))?(?:g_ram\[0x([0-9A-Fa-f]+)\]|BitConverter\.To(U?Int(16|32))\(g_ram, 0x([0-9A-Fa-f]+)\))")
    arr_re = re.compile(r"public static readonly Ram(Byte|Ushort)Array (\w+) = new Ram\w+Array\(g_ram, 0x([0-9A-Fa-f]+)\)")
    get_re = re.compile(r"public static (byte|ushort) Get_(\w+)\(int i\) => (?:g_ram\[0x([0-9A-Fa-f]+) \+ i\]|BitConverter\.ToUInt16\(g_ram, 0x([0-9A-Fa-f]+) \+ i \* 2\))")
    off_re = re.compile(r"public const int (\w+)_offset = 0x([0-9A-Fa-f]+);")
    width = {"byte": 1, "sbyte": 1, "ushort": 2, "short": 2, "uint": 4, "int": 4}
    bad = 0
    for no, line in enumerate(open(path, encoding="utf-8-sig"), 1):
        m = prop_re.search(line)
        if m:
            name, addr = m.group(2), int(m.group(3) or m.group(6), 16)
            w = width[m.group(1)]
        elif arr_re.search(line):
            m = arr_re.search(line)
            name, addr, w = m.group(2), int(m.group(3), 16), 1 if m.group(1) == "Byte" else 2
        elif get_re.search(line):
            m = get_re.search(line)
            name, addr, w = m.group(2), int(m.group(3) or m.group(4), 16), 1 if m.group(1) == "byte" else 2
        elif off_re.search(line):
            m = off_re.search(line)
            name, addr = m.group(1), int(m.group(2), 16)
            w = var[name][1] if name in var else 0
        else:
            continue
        if name not in var:
            continue
        want_addr, want_w = var[name]
        if addr != want_addr or w != want_w:
            bad += 1
            print(f"Variables.cs:{no}: {name} is 0x{addr:X}/{w}B, variables.h says 0x{want_addr:X}/{want_w}B")
    print(f"{bad} Variables.cs mismatch(es)")


if __name__ == "__main__":
    main()
    check_variables_cs()
