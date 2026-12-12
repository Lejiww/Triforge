"""C conditions with a ++/-- on the right of && or ||: the side effect only happens when the left part allows it.

A C# port that hoists the ++/-- before the `if` changes behaviour (seen: the cape in deep water, the Somaria block
counter). For each such C line, looks for a C# line in the same function that keeps the ++/-- of that variable inside
the condition; prints the ones without it for review by eye. Usage: python tools/scripts/check_shortcircuit.py
"""
import os, re, sys
sys.path.insert(0, os.path.dirname(__file__))
import show_fn  # noqa: E402

REF = show_fn.REF
SITE = re.compile(r"(&&|\|\|)[^;{]*?((\+\+|--)\s*\(?\s*([A-Za-z_][\w\[\]\.>-]*)|([A-Za-z_][\w\[\]\.>-]*)\s*(\+\+|--))")


def enclosing(lines, n):
    for i in range(n, -1, -1):
        m = re.match(r"^[A-Za-z].*?\b(\w+)\([^;]*\)\s*\{", lines[i])
        if m:
            return m.group(1)


def main():
    left = 0
    for f in sorted(os.listdir(REF)):
        if not f.endswith(".c") or f == "main.c":
            continue
        lines = open(os.path.join(REF, f), encoding="utf-8", errors="replace").read().split("\n")
        for n, l in enumerate(lines):
            if "for (" in l or not SITE.search(l):
                continue
            m = SITE.search(l)
            var = (m.group(4) or m.group(5)).split("[")[0].split("->")[-1].split(".")[-1]
            fn = enclosing(lines, n)
            bodies = show_fn.cs_bodies(fn) if fn else []
            ok = False
            for b in bodies:
                body = b[1] if isinstance(b, tuple) else str(b)
                for cl in body.split("\n"):
                    if ("&&" in cl or "||" in cl) and re.search(r"(\+\+|--)\s*\(?\s*[\w.]*" + var + r"|" + var + r"[\w\[\]\(\), ]*(\+\+|--)", cl):
                        ok = True
            if not ok:
                left += 1
                print(f"{f}:{n + 1} {fn}: {l.strip()[:110]}")
    print(f"{left} site(s) to review by eye")


if __name__ == "__main__":
    main()
