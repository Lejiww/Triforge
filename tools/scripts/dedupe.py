"""Collapse duplicate C# definitions of a zelda3 function into its canonical class.

Usage:
  python tools/scripts/dedupe.py Name keep=<Class>          keep the copy in <Class>, move it to the canonical
                                                         class if needed, delete every other copy
  python tools/scripts/dedupe.py Name keep=canonical       same, keeping the copy already in the canonical class
  python tools/scripts/dedupe.py --fix-calls               build, then qualify unresolved calls (CS0103) with the
                                                         class that defines them and make CS0122 targets public;
                                                         repeat until the build is clean or stuck

Always review the kept body against the C (tools/scripts/show_fn.py) before running this.
"""
import os
import re
import subprocess
import sys
from collections import defaultdict

sys.path.insert(0, os.path.dirname(__file__))
import port_audit as pa  # noqa: E402
import find_duplicates as fd  # noqa: E402

ROOT = pa.ROOT
SRC = os.path.join(ROOT, "src", "Triforge.Game")
PROJECT = os.path.join(SRC, "Triforge.csproj")
# Files whose main class is not named after the file.
FILE_CLASS = {"Variables": "Ram"}


def cs_files():
    for d, dirs, files in os.walk(SRC):
        dirs[:] = [x for x in dirs if x not in ("bin", "obj")]
        for f in files:
            if f.endswith(".cs"):
                yield os.path.join(d, f)


def definitions(name):
    return [(p, m["line"]) for p in cs_files() for m in pa.parse_cs(p) if m["name"] == name]


def method_span(path, line):
    """(start, end) character offsets of the method at 1-based `line`, including its leading
    doc/comment/attribute lines and the trailing newline."""
    raw = open(path, encoding="utf-8-sig").read()
    code = pa.strip_code(raw, True)
    lines = raw.split("\n")
    offs = [0]
    for l in lines:
        offs.append(offs[-1] + len(l) + 1)
    first = line - 1
    while first > 0 and re.match(r"\s*(///|//|\[)", lines[first - 1]):
        first -= 1
    p = code.find("(", offs[line - 1])
    depth = 0
    while True:
        depth += {"(": 1, ")": -1}.get(code[p], 0)
        p += 1
        if depth == 0:
            break
    m = re.match(r"\s*(\{|=>)", code[p:])
    if m.group(1) == "=>":
        end = code.find(";", p) + 1
    else:
        q, depth = p + m.end() - 1, 0
        while True:
            depth += {"{": 1, "}": -1}.get(code[q], 0)
            if depth == 0:
                break
            q += 1
        end = q + 1
    nl = raw.find("\n", end)
    end = len(raw) if nl < 0 else nl + 1
    # swallow one following blank line
    if raw[end:end + 1] == "\n" or raw[end:end + 2] == "\r\n":
        end = raw.find("\n", end) + 1
    return offs[first], end, raw


def cut(path, line):
    start, end, raw = method_span(path, line)
    text = raw[start:end]
    open(path, "w", encoding="utf-8").write(raw[:start] + raw[end:])
    return text


def class_file(cls):
    if cls == "SpriteMain":
        return os.path.join(SRC, "ZeldaGame", "SpriteMain.cs")
    for p in cs_files():
        if os.path.splitext(os.path.basename(p))[0] == cls:
            return p
    raise SystemExit(f"no file for class {cls}")


def insert_into_class(path, text):
    raw = open(path, encoding="utf-8-sig").read()
    # last closing brace of the (single, file-scoped namespace) top-level class
    idx = raw.rstrip().rfind("}")
    text = re.sub(r"^(\s*)private static", r"\1public static", text, count=1, flags=re.M)
    text = re.sub(r"^(\s*)internal static", r"\1public static", text, count=1, flags=re.M)
    open(path, "w", encoding="utf-8").write(raw[:idx].rstrip("\n") + "\n\n" + text.rstrip("\n") + "\n" + raw[idx:])


def collapse(name, keep):
    cfile = {fn["name"]: f for f in os.listdir(os.path.join(ROOT, "external", "zelda3-reference", "src"))
             if f.endswith(".c") for fn in pa.parse_c(os.path.join(ROOT, "external", "zelda3-reference", "src", f))}
    canonical = fd.CANONICAL[cfile[name]]
    defs = definitions(name)
    keep_cls = canonical if keep == "canonical" else keep
    kept = [d for d in defs if fd.class_of(d[0]) == keep_cls]
    if len(kept) != 1:
        raise SystemExit(f"{name}: expected one definition in {keep_cls}, found {kept}")
    in_place = keep_cls == canonical
    # Cut bottom-up per file so line numbers stay valid.
    text = None
    for p, line in sorted(defs, key=lambda d: (d[0], -d[1])):
        if (p, line) == kept[0]:
            if in_place:
                continue
            text = cut(p, line)
        else:
            cut(p, line)
    if not in_place:
        insert_into_class(class_file(canonical), text)
    else:
        # The kept copy may have been private; other classes now call it.
        p, line = definitions(name)[0]
        lines = open(p, encoding="utf-8-sig").read().split("\n")
        lines[line - 1] = re.sub(r"\b(private|internal)\s+static", "public static", lines[line - 1], count=1)
        open(p, "w", encoding="utf-8").write("\n".join(lines))
    print(f"{name}: kept {keep_cls} copy in {canonical}, removed {len(defs) - 1} other(s)")


ERR_RE = re.compile(r"^(?P<file>[^(]+)\((?P<line>\d+),(?P<col>\d+)\): error (?P<code>CS\d+): (?P<msg>.*?)(\[|$)")


def build():
    env = dict(os.environ, DOTNET_CLI_UI_LANGUAGE="en", VSLANG="1033")
    r = subprocess.run(["dotnet", "build", PROJECT, "-v", "q", "-nologo", "-clp:NoSummary"],
                       capture_output=True, text=True, env=env)
    errs = {}
    for l in r.stdout.splitlines():
        m = ERR_RE.match(l.strip())
        if m:
            errs[(m["file"], int(m["line"]), int(m["col"]), m["code"])] = m["msg"]
    return errs


def defining_classes():
    res = defaultdict(set)
    for p in cs_files():
        for m in pa.parse_cs(p):
            res[m["name"]].add(FILE_CLASS.get(fd.class_of(p), fd.class_of(p)))
    return res


def fix_calls():
    for it in range(20):
        errs = build()
        if not errs:
            print("build clean")
            return
        defs = defining_classes()
        edits = defaultdict(list)
        stuck = []
        for (f, line, col, code), msg in errs.items():
            name = re.search(r"'([^']+)'", msg)
            name = name and name.group(1)
            if code == "CS0103" and name in defs and len(defs[name]) == 1:
                edits[f].append((line, col, ("prefix", next(iter(defs[name])) + ".")))
            elif code == "CS0117" and re.search(r"'(\w+)' does not contain a definition for '(\w+)'", msg):
                old_cls, member = re.search(r"'(\w+)' does not contain a definition for '(\w+)'", msg).groups()
                if member in defs and len(defs[member]) == 1:
                    edits[f].append((line, col, ("requalify", (old_cls, next(iter(defs[member])), member))))
                else:
                    stuck.append(f"{os.path.relpath(f, ROOT)}({line},{col}) {code} {msg}")
            elif code == "CS0122" and name:
                n = name.split(".")[-1].split("(")[0]
                for p, l in definitions(n):
                    edits[p].append((l, 0, ("public", None)))
            else:
                stuck.append(f"{os.path.relpath(f, ROOT)}({line},{col}) {code} {msg}")
        if not edits:
            print("cannot auto-fix:\n  " + "\n  ".join(sorted(stuck)))
            return
        for f, es in edits.items():
            lines = open(f, encoding="utf-8-sig").read().split("\n")
            for line, col, (kind, arg) in sorted(set(es), key=lambda e: (-e[0], -e[1])):
                s = lines[line - 1]
                if kind == "prefix":
                    lines[line - 1] = s[:col - 1] + arg + s[col - 1:]
                elif kind == "requalify":
                    old_cls, new_cls, member = arg
                    lines[line - 1] = re.sub(rf"\b{old_cls}\.{member}\b", f"{new_cls}.{member}", s, count=1)
                else:
                    lines[line - 1] = re.sub(r"\b(private|internal)\s+static", "public static", s, count=1)
            open(f, "w", encoding="utf-8").write("\n".join(lines))
        print(f"pass {it + 1}: fixed {sum(len(v) for v in edits.values())} site(s), {len(stuck)} other error(s)")
    print("gave up after 20 passes")


if __name__ == "__main__":
    if sys.argv[1:] == ["--fix-calls"]:
        fix_calls()
    else:
        name, keep = sys.argv[1], sys.argv[2].split("=", 1)[1]
        collapse(name, keep)
