"""Builds Triforge's website into local/site/out/triforge/ (never published from here: see README.md).

Usage: python tools/site/build.py
Requires Python 3.10+ and Pillow. Reads docs/wiki, src/Directory.Build.props, src/Triforge.Api/Triforge.Api.csproj,
src/Triforge.RomData/RomVersions.cs and the launcher's logo. The build stops, with the list, when a link leads nowhere.
"""
import json
import posixpath
import re
import shutil
import sys
import time
import urllib.parse
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

import landing  # noqa: E402
import pages  # noqa: E402
from pages import HERE, LOGO, OUT, ROOT, Site  # noqa: E402
from reference import Reference  # noqa: E402

# Words that must never reach the site: a personal path, a ROM or game data file to fetch.
FORBIDDEN = [(re.compile(r"[A-Za-z]:\\Users\\|/home/\w+/|Documents[\\/]" + "Triforge"), "a personal path")]


def playable_versions() -> list[str]:
    """The labels of the versions of the game that have a layout (src/Triforge.RomData/RomVersions.cs)."""
    text = (ROOT / "src" / "Triforge.RomData" / "RomVersions.cs").read_text(encoding="utf-8")
    found = re.findall(r'V\("[0-9A-F]{40}",\s*"[^"]*",\s*"[^"]*",\s*"([^"]*)",\s*RomLayout\.\w+\)', text)
    if not found:
        raise SystemExit("No playable version found in src/Triforge.RomData/RomVersions.cs.")
    return found


def build_images(out: Path):
    from PIL import Image

    img = out / "img"
    img.mkdir(parents=True, exist_ok=True)
    logo = Image.open(LOGO).convert("RGBA")
    logo.save(img / "logo.webp", "WEBP", quality=90, method=6)
    # the mark: the triangles at the logo's left, cut to what is drawn
    left = logo.crop((0, 0, 305, logo.height))
    mark = left.crop(left.getbbox())
    side = max(mark.size)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(mark, ((side - mark.width) // 2, (side - mark.height) // 2))
    dark = (33, 25, 15, 255)

    def on_dark(size: int, margin: float) -> Image.Image:
        tile = Image.new("RGBA", (size, size), dark)
        inner = int(size * (1 - 2 * margin))
        small = square.resize((inner, inner), Image.LANCZOS)
        tile.paste(small, ((size - inner) // 2, (size - inner) // 2), small)
        return tile

    on_dark(68, 0.08).save(img / "mark.png", "PNG", optimize=True)
    on_dark(48, 0.06).save(img / "favicon.png", "PNG", optimize=True)
    on_dark(180, 0.12).save(img / "apple-touch-icon.png", "PNG", optimize=True)
    og = Image.new("RGBA", (1200, 630), dark)
    w = 960
    big = logo.resize((w, logo.height * w // logo.width), Image.LANCZOS)
    og.paste(big, ((1200 - w) // 2, (630 - big.height) // 2), big)
    og.convert("RGB").save(img / "og.png", "PNG", optimize=True)


def check_links(files: dict[str, str], assets: set[str]) -> list[str]:
    """Every address a page gives leads to a file of the site, and every #part to something that has that id."""
    ids = {url: set(re.findall(r'\bid="([^"]+)"', html)) for url, html in files.items()}
    problems = []
    link = re.compile(r'<(?:a|link|script|img)\b[^>]*?\b(?:href|src)="([^"]*)"')
    for url, html in files.items():
        folder = posixpath.dirname(url)
        for to in set(link.findall(html)):
            to = to.replace("&amp;", "&")
            if re.match(r"(https?:|mailto:)", to):
                continue
            path, _, part = to.partition("#")
            path = path.split("?")[0]
            target = posixpath.normpath(posixpath.join(folder, path)) if path else url
            if target.startswith(".."):
                problems.append(f"{url}: {to} leaves the site")
            elif target in files:
                if part and urllib.parse.unquote(part) not in ids[target]:
                    problems.append(f"{url}: {to} names a part that {target} does not have")
            elif target not in assets:
                problems.append(f"{url}: {to} leads to no file")
    return problems


def main() -> int:
    started = time.perf_counter()
    if not LOGO.exists():
        print(f"Logo not found: {LOGO}", file=sys.stderr)
        return 1
    site = Site()
    site.build_guides()
    ref = Reference(site)
    counts = ref.build()
    landing.build(site, playable_versions())

    symbols = ref.search_symbols()
    text = "window.TF_TEXT=" + json.dumps(site.text_index, ensure_ascii=False, separators=(",", ":")) + ";"
    assets = {"assets/site.css", "assets/site.js", "assets/search-symbols.js", "assets/search-text.js",
              "img/logo.webp", "img/mark.png", "img/favicon.png", "img/apple-touch-icon.png", "img/og.png"}

    problems = list(dict.fromkeys(site.broken)) + check_links(site.files, assets)
    for url, html in site.files.items():
        for rx, what in FORBIDDEN:
            if rx.search(html):
                problems.append(f"{url}: {what} ({rx.search(html).group()})")
    if problems:
        print(f"{len(problems)} problem(s), nothing written:", file=sys.stderr)
        for p in problems[:200]:
            print("  " + p, file=sys.stderr)
        return 1

    if OUT.exists():
        shutil.rmtree(OUT)
    (OUT / "assets").mkdir(parents=True)
    for url, html in site.files.items():
        target = OUT / url
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(html, encoding="utf-8", newline="\n")
    for name in ("site.css", "site.js"):
        shutil.copyfile(HERE / "assets" / name, OUT / "assets" / name)
    (OUT / "assets" / "search-symbols.js").write_text(symbols, encoding="utf-8", newline="\n")
    (OUT / "assets" / "search-text.js").write_text(text, encoding="utf-8", newline="\n")
    build_images(OUT)

    guides = sum(1 for u in site.files if u.split("/")[0] in ("play", "create", "mod", "docs"))
    total = sum(f.stat().st_size for f in OUT.rglob("*") if f.is_file())
    print(f"Triforge {site.game_version}, modding API {site.api_version}")
    print(f"{len(site.files)} pages: 1 front page, {guides} guide pages, {counts['types']} types, "
          f"{len(site.files) - 1 - guides - counts['types']} reference indexes "
          f"({counts['events']} events, {counts['index_entries']} names in the index A-Z)")
    print(f"search index: symbols {len(symbols.encode('utf-8')) / 1024:.0f} KB, text {len(text.encode('utf-8')) / 1024:.0f} KB "
          f"({len(site.text_index)} sections)")
    print(f"site: {total / 1048576:.1f} MB in {OUT.relative_to(ROOT).as_posix()} ({time.perf_counter() - started:.1f} s), 0 broken link")
    return 0


if __name__ == "__main__":
    sys.exit(main())
