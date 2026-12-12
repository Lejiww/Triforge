"""Bytes the reference build reads past the end of a C table (out-of-bounds reads the C# must reproduce).

Finds the table's address through zelda3ref.pdb (dbghelp, also static locals of functions), checks that no
relocation falls in the range (the bytes are then fixed, whatever the load address), and prints them as a C# list.
Usage: python tools/scripts/ref_oob_bytes.py kTable COUNT [--signed] [--func CFunction]
  COUNT = bytes to dump; --func for a static const declared inside that C function.
"""
import ctypes, ctypes.wintypes as wt, os, struct, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DLL = os.path.join(ROOT, "tools", "ZeldaDiff", "native", "out", "zelda3ref.dll")


class SYMBOL_INFO(ctypes.Structure):
    _fields_ = [("SizeOfStruct", wt.ULONG), ("TypeIndex", wt.ULONG), ("Reserved", ctypes.c_ulonglong * 2),
                ("Index", wt.ULONG), ("Size", wt.ULONG), ("ModBase", ctypes.c_ulonglong), ("Flags", wt.ULONG),
                ("Value", ctypes.c_ulonglong), ("Address", ctypes.c_ulonglong), ("Register", wt.ULONG),
                ("Scope", wt.ULONG), ("Tag", wt.ULONG), ("NameLen", wt.ULONG), ("MaxNameLen", wt.ULONG),
                ("Name", ctypes.c_char * 256)]


def symbol_rvas(name, func=None):
    dbg = ctypes.windll.dbghelp
    proc = wt.HANDLE(0x1234)
    dbg.SymSetOptions(0x2 | 0x4)  # SYMOPT_UNDNAME | SYMOPT_DEFERRED_LOADS
    dbg.SymInitialize(proc, os.path.dirname(DLL).encode(), False)
    dbg.SymLoadModuleEx.restype = ctypes.c_ulonglong
    base = dbg.SymLoadModuleEx(proc, None, DLL.encode(), None, ctypes.c_ulonglong(0x10000000), 0, None, 0)
    found = []
    CB = ctypes.WINFUNCTYPE(wt.BOOL, ctypes.POINTER(SYMBOL_INFO), wt.ULONG, ctypes.c_void_p)

    def cb(info, size, ctx):
        s = info.contents
        if s.Name.decode(errors="replace") == name:
            found.append((s.Address - base, s.Size))
        return True
    keep = CB(cb)
    if func is None:
        dbg.SymEnumSymbols(proc, ctypes.c_ulonglong(base), ("*!" + name).encode(), keep, None)
    else:
        # a static local is only visible in its function's scope: set the context to the function, enumerate locals
        fi = SYMBOL_INFO(); fi.SizeOfStruct = 88; fi.MaxNameLen = 255
        if not dbg.SymFromName(proc, func.encode(), ctypes.byref(fi)):
            sys.exit(f"function {func} not found in the pdb")
        frame = (ctypes.c_ulonglong * 32)()
        frame[0] = fi.Address  # IMAGEHLP_STACK_FRAME.InstructionOffset
        dbg.SymSetContext(proc, frame, None)
        dbg.SymEnumSymbols(proc, ctypes.c_ulonglong(0), name.encode(), keep, None)
    dbg.SymCleanup(proc)
    return sorted(set(found))


def main():
    name, count = sys.argv[1], int(sys.argv[2])
    signed = "--signed" in sys.argv
    d = open(DLL, "rb").read()
    pe = struct.unpack_from("<I", d, 0x3C)[0]
    nsec = struct.unpack_from("<H", d, pe + 6)[0]
    optsz = struct.unpack_from("<H", d, pe + 20)[0]
    o = pe + 24
    dd = o + (112 if struct.unpack_from("<H", d, o)[0] == 0x20B else 96)
    reloc_rva, reloc_size = struct.unpack_from("<II", d, dd + 5 * 8)
    secs = []
    s = o + optsz
    for _ in range(nsec):
        vs, va, rs, ra = struct.unpack_from("<IIII", d, s + 8)
        secs.append((va, vs, ra, rs))
        s += 40

    def r2o(r):
        for va, vs, ra, rs in secs:
            if va <= r < va + max(vs, rs):
                return r - va + ra
    func = sys.argv[sys.argv.index("--func") + 1] if "--func" in sys.argv else None
    rvas = symbol_rvas(name, func)
    if len(rvas) != 1:
        sys.exit(f"{name}: {len(rvas)} symbol(s) {rvas}; need exactly one")
    rva, size = rvas[0]
    p, end, hits = r2o(reloc_rva), r2o(reloc_rva) + reloc_size, []
    while p < end:
        page, bsz = struct.unpack_from("<II", d, p)
        if bsz == 0:
            break
        for j in range((bsz - 8) // 2):
            e = struct.unpack_from("<H", d, p + 8 + 2 * j)[0]
            a = page + (e & 0xFFF)
            if e >> 12 and rva <= a < rva + count:
                hits.append(a - rva)
        p += bsz
    if hits:
        sys.exit(f"{name}: relocations at offsets {hits[:10]}: those bytes depend on the load address")
    b = d[r2o(rva):r2o(rva) + count]
    vals = [x - 256 if signed and x > 127 else x for x in b]
    print(f"// {name}: rva 0x{rva:X}, {size} byte(s) in the C, {count} dumped")
    for i in range(0, count, 16):
        print("        " + ", ".join((str(v) if signed else f"0x{v:02x}") for v in vals[i:i + 16]) + ",")


if __name__ == "__main__":
    main()
