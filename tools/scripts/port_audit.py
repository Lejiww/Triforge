"""Port audit: compare every C function of zelda3-reference with its C# counterpart.

Usage: python tools/scripts/port_audit.py [--ref external/zelda3-reference] [--out docs/dev]
Writes <out>/port-audit.md (human report) and <out>/port-audit.json (machine-readable).

Matching is by exact function name. Status per C function:
  MISSING  no C# method with that name
  EMPTY    C# body has no statements
  MARKED   C# body contains stub/TODO/simplif/not-implemented markers
  SHORT    C# body < 50% of the C body's statement count (C body >= 6 lines); worth a manual check
  OK       none of the above (does NOT prove correctness; only the diff harness does)
"""
import argparse
import json
import os
import re
from collections import defaultdict

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
# SDL/OpenGL/emulator glue in the C reference; not part of the game logic port.
PLATFORM_FILES = {"main.c", "opengl.c", "glsl_shader.c", "zelda_cpu_infra.c"}
MARKER_RE = re.compile(r"\b(stub|todo|simplif\w*|not implemented|notimplemented)\b", re.I)
CS_SKIP_DIRS = {"bin", "obj"}
CS_KEYWORDS = {"if", "while", "for", "foreach", "switch", "return", "new", "else", "catch",
               "using", "lock", "sizeof", "typeof", "nameof", "default"}
# C name -> C# name, for functions deliberately renamed in the port (keep in sync when renaming).
ALIASES = {
    "zelda_ppu_write": "PpuWrite", "zelda_ppu_write_word": "PpuWriteWord",
    "ZeldaDrawPpuFrame": "DrawPpuFrame", "ZeldaRunFrameInternal": "RunFrameInternal",
    "ZeldaRunFrame": "RunFrame", "ZeldaInitialize": "Initialize", "ZeldaReset": "Reset",
}
STATUS_ORDER = ["MISSING", "EMPTY", "MARKED", "SHORT", "OK"]


def strip_code(src, csharp):
    """Blank out comments and string/char literal contents, keeping newlines and offsets."""
    out, i, n = [], 0, len(src)
    while i < n:
        c = src[i]
        nxt = src[i + 1] if i + 1 < n else ""
        if c == "/" and nxt == "/":
            j = src.find("\n", i)
            j = n if j < 0 else j
            out.append(" " * (j - i))
            i = j
        elif c == "/" and nxt == "*":
            j = src.find("*/", i + 2)
            j = n if j < 0 else j + 2
            out.append(re.sub(r"[^\n]", " ", src[i:j]))
            i = j
        elif c in "\"'" or (csharp and c in "@$" and nxt in "\"@$"):
            j, verbatim = i, False
            while j < n and src[j] in "@$":
                verbatim |= src[j] == "@"
                j += 1
            if j >= n or src[j] not in "\"'":
                out.append(c)
                i += 1
                continue
            q = src[j]
            j += 1
            while j < n:
                if verbatim and src[j] == q and j + 1 < n and src[j + 1] == q:
                    j += 2
                    continue
                if not verbatim and src[j] == "\\":
                    j += 2
                    continue
                if src[j] == q or (not verbatim and src[j] == "\n"):
                    j += 1
                    break
                j += 1
            out.append(re.sub(r"[^\n]", " ", src[i:j]))
            i = j
        else:
            out.append(c)
            i += 1
    return "".join(out)


def count_lines(body):
    """Statement-ish size of a (comment/string-stripped) body, independent of line layout."""
    return body.count(";") + len(re.findall(r"\b(?:if|else|case|switch|while|for|foreach|do)\b", body))


def parse_c(path):
    """zelda3 style: definitions start at column 0 and end with '}' at column 0."""
    raw = open(path, encoding="utf-8", errors="replace").read()
    lines = strip_code(raw, False).split("\n")
    head_re = re.compile(r"^(?!typedef|static const|const |extern|#|\s)[\w\s\*]*?\b([A-Za-z_]\w*)\s*\(")
    funcs, i = [], 0
    while i < len(lines):
        m = head_re.match(lines[i])
        if m and not lines[i].rstrip().endswith(";"):
            j, ok = i, False
            while j < len(lines) and j < i + 6:
                if "{" in lines[j]:
                    ok = True
                    break
                if ";" in lines[j]:
                    break
                j += 1
            if ok:
                k = j
                while k < len(lines) and not lines[k].startswith("}"):
                    k += 1
                body = "\n".join(lines[j:k + 1])
                body = body[body.find("{") + 1:]
                body = body[:body.rfind("}")] if "}" in body else body
                funcs.append({"name": m.group(1), "line": i + 1, "lines": count_lines(body)})
                i = k + 1
                continue
        i += 1
    return funcs


def parse_cs(path):
    raw = open(path, encoding="utf-8-sig", errors="replace").read()
    code = strip_code(raw, True)
    head_re = re.compile(r"^\s*(?:(?:public|private|internal|protected|static|unsafe|override|virtual|new|extern|partial)\s+)+"
                         r"[\w<>\[\],\.\?\s]*?\b([A-Za-z_]\w*)\s*\(")
    lines = code.split("\n")
    offsets, pos = [], 0
    for l in lines:
        offsets.append(pos)
        pos += len(l) + 1
    res = []
    for li, l in enumerate(lines):
        m = head_re.match(l)
        if not m or m.group(1) in CS_KEYWORDS:
            continue
        p, depth = offsets[li] + m.end(), 1
        while p < len(code) and depth:
            depth += {"(": 1, ")": -1}.get(code[p], 0)
            p += 1
        mm = re.match(r"\s*(?:where[^{;=]*)?(\{|=>|;)", code[p:p + 400])
        if not mm or mm.group(1) == ";":
            continue
        if mm.group(1) == "=>":
            end = code.find(";", p)
            body_code, body_raw, nlines = code[p:end], raw[p:end], 1
        else:
            b = p + mm.end() - 1
            depth, q = 0, b
            while q < len(code):
                if code[q] == "{":
                    depth += 1
                elif code[q] == "}":
                    depth -= 1
                    if depth == 0:
                        break
                q += 1
            body_code, body_raw = code[b + 1:q], raw[b + 1:q]
            nlines = count_lines(body_code)
        res.append({"name": m.group(1), "line": li + 1, "lines": nlines,
                    "empty": re.sub(r"\s", "", body_code) == "",
                    "markers": sorted({x.lower() for x in MARKER_RE.findall(body_raw)})})
    return res


def classify(fn, best):
    if fn["platform"]:
        return "PLATFORM"
    if not best:
        return "MISSING"
    if best["empty"]:
        return "EMPTY"
    if best["markers"]:
        return "MARKED"
    if fn["lines"] >= 6 and best["lines"] < 0.5 * fn["lines"]:
        return "SHORT"
    return "OK"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--ref", default=os.path.join(ROOT, "external", "zelda3-reference"))
    ap.add_argument("--src", default=os.path.join(ROOT, "src", "Triforge.Game"))
    ap.add_argument("--out", default=os.path.join(ROOT, "docs", "dev"))
    a = ap.parse_args()

    cfuncs = []
    ref_src = os.path.join(a.ref, "src")
    for f in sorted(os.listdir(ref_src)):
        if f.endswith(".c"):
            for fn in parse_c(os.path.join(ref_src, f)):
                fn["file"], fn["platform"] = f, f in PLATFORM_FILES
                cfuncs.append(fn)

    cs = defaultdict(list)
    for d, dirs, files in os.walk(a.src):
        dirs[:] = [x for x in dirs if x not in CS_SKIP_DIRS]
        for f in files:
            if f.endswith(".cs"):
                p = os.path.join(d, f)
                for m in parse_cs(p):
                    m["file"] = os.path.relpath(p, ROOT).replace("\\", "/")
                    cs[m["name"]].append(m)

    # Names that only appear in C# comments (e.g. "// PushBlock_HandleFalling" where the body was inlined)
    mentions = defaultdict(list)
    for d, dirs, files in os.walk(a.src):
        dirs[:] = [x for x in dirs if x not in CS_SKIP_DIRS]
        for f in files:
            if f.endswith(".cs"):
                p = os.path.join(d, f)
                rel = os.path.relpath(p, ROOT).replace("\\", "/")
                for li, l in enumerate(open(p, encoding="utf-8-sig", errors="replace"), 1):
                    if "//" in l:
                        for w in re.findall(r"[A-Za-z_]\w+", l[l.index("//"):]):
                            mentions[w].append(f"{rel}:{li}")

    rows = []
    for fn in cfuncs:
        cands = cs.get(fn["name"], []) or cs.get(ALIASES.get(fn["name"], ""), [])
        if not cands and fn["name"].startswith("SpritePrep_"):  # SpritePrep.cs uses Prep_X for SpritePrep_X
            cands = cs.get("Prep_" + fn["name"][len("SpritePrep_"):], [])
        best = max(cands, key=lambda x: x["lines"]) if cands else None
        status = classify(fn, best)
        rows.append({"name": fn["name"], "status": status,
                     "c_file": fn["file"], "c_line": fn["line"], "c_lines": fn["lines"],
                     "cs_file": best and best["file"], "cs_line": best and best["line"],
                     "cs_lines": best and best["lines"], "markers": best["markers"] if best else [],
                     "mentioned_at": mentions.get(fn["name"], [])[:3] if status == "MISSING" else []})

    cnames = {r["name"] for r in rows}
    cs_only_empty = [{"name": name, "file": m["file"], "line": m["line"]}
                     for name, ms in cs.items() if name not in cnames for m in ms if m["empty"]]

    os.makedirs(a.out, exist_ok=True)
    with open(os.path.join(a.out, "port-audit.json"), "w") as fp:
        json.dump({"functions": rows, "cs_only_empty": cs_only_empty}, fp, indent=1)

    tot = defaultdict(int)
    per = defaultdict(lambda: defaultdict(int))
    for r in rows:
        tot[r["status"]] += 1
        per[r["c_file"]][r["status"]] += 1
    game = [r for r in rows if r["status"] != "PLATFORM"]

    L = ["# Port audit: zelda3 C -> C#", "",
         "Generated by `tools/scripts/port_audit.py`. Name-based matching; `OK` means "
         "\"present and not obviously incomplete\", not \"verified\".", "",
         f"Game-logic C functions: **{len(game)}** — "
         + ", ".join(f"{s}: **{tot[s]}**" for s in STATUS_ORDER)
         + f" (platform glue ignored: {tot['PLATFORM']})", "",
         "## By C file", "",
         "| C file | " + " | ".join(STATUS_ORDER) + " | OK % |",
         "|---|" + "---|" * (len(STATUS_ORDER) + 1)]
    for f in sorted(per, key=lambda f: -(per[f]["MISSING"] + per[f]["EMPTY"] + per[f]["MARKED"])):
        if f in PLATFORM_FILES:
            continue
        n = sum(per[f].values())
        L.append(f"| {f} | " + " | ".join(str(per[f][s]) for s in STATUS_ORDER)
                 + f" | {100 * per[f]['OK'] // max(n, 1)} |")
    for s in STATUS_ORDER[:-1]:
        sel = sorted((r for r in game if r["status"] == s), key=lambda r: (r["c_file"], r["c_line"]))
        L += ["", f"## {s} ({len(sel)})"]
        cur = None
        for r in sel:
            if r["c_file"] != cur:
                cur = r["c_file"]
                L += ["", f"### {cur}", ""]
            extra = ((" — mentioned in comment at " + ", ".join(f"`{m}`" for m in r["mentioned_at"])
                      + " (inlined? verify)") if r["mentioned_at"] else "") if s == "MISSING" else (
                f" -> `{r['cs_file']}:{r['cs_line']}` ({r['cs_lines']}/{r['c_lines']} stmts"
                + (", " + "/".join(r["markers"]) if r["markers"] else "") + ")")
            L.append(f"- `{r['name']}` ({r['c_file']}:{r['c_line']}, {r['c_lines']} stmts){extra}")
    if cs_only_empty:
        L += ["", f"## C#-only empty methods ({len(cs_only_empty)})", ""]
        L += [f"- `{e['name']}` `{e['file']}:{e['line']}`"
              for e in sorted(cs_only_empty, key=lambda e: (e["file"], e["line"]))]
    with open(os.path.join(a.out, "port-audit.md"), "w", encoding="utf-8") as fp:
        fp.write("\n".join(L) + "\n")
    print(f"C game functions: {len(game)}  " + "  ".join(f"{s}={tot[s]}" for s in STATUS_ORDER + ["PLATFORM"]))
    print(f"C#-only empty methods: {len(cs_only_empty)}")


if __name__ == "__main__":
    main()
