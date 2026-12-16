"""The site's frame and its guides: where each page goes, the bar at the top, the menus, the page around a text."""
import re
import urllib.parse
from html import escape
from pathlib import Path

import md
from api import Api, INDEX_PAGES
from site_config import (API_DOMAINS, API_GAME_OBJECT_DOMAINS, BASE_URL, DOCS_HOME, ISSUES_URL, PROFILE_URL,
                         PUBLISHER, REPO_URL, SECTIONS, YEAR)

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WIKI = ROOT / "docs" / "wiki"
OUT = ROOT / "local" / "site" / "out" / "triforge"
LOGO = ROOT / "src" / "Triforge.Launcher" / "ui" / "img" / "logo.png"

KIND_LETTER = {"class": "C", "enum": "E", "struct": "S", "interface": "I", "record": "R", "record struct": "S",
               "delegate": "D"}
ICON_MENU = ('<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 6h18M3 12h18M3 18h18" stroke="currentColor" '
             'stroke-width="2.5" fill="none"/></svg>')
ICON_SEARCH = ('<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="10.5" cy="10.5" r="6.5" stroke="currentColor" '
               'stroke-width="2.5" fill="none"/><path d="M15.5 15.5 21 21" stroke="currentColor" stroke-width="2.5"/></svg>')


def read_versions() -> tuple[str, str]:
    """Triforge's version (src/Directory.Build.props) and the modding API's (ModApiVersion in Triforge.Api.csproj)."""
    props = (ROOT / "src" / "Directory.Build.props").read_text(encoding="utf-8")
    game = re.search(r"<Version>([^<]+)</Version>", props)
    proj = (ROOT / "src" / "Triforge.Api" / "Triforge.Api.csproj").read_text(encoding="utf-8")
    api = re.search(r"<ModApiVersion>\s*(\d+\.\d+)\s*</ModApiVersion>", proj)
    if not game or not api:
        raise SystemExit("The versions could not be read (src/Directory.Build.props, src/Triforge.Api/Triforge.Api.csproj).")
    return game.group(1).strip(), api.group(1)


class Site:
    def __init__(self):
        self.api = Api(WIKI)
        self.game_version, self.api_version = read_versions()
        self.files: dict[str, str] = {}        # address in the site -> HTML
        self.broken: list[str] = []
        self.text_index: list[list] = []       # [page title, heading, address, section, text]
        self.guides = {p.stem: p for p in self.api.guides}
        self.url: dict[str, str] = {}          # wiki page (lower case) -> address in the site
        self.section_of: dict[str, dict] = {}
        self.order: dict[str, list[str]] = {}  # section -> its pages in order
        self._place()
        self._domains()
        self._menus: dict[str, str] = {}

    # --- where everything goes

    def _place(self):
        self.url[DOCS_HOME.lower()] = "docs/index.html"
        placed = {DOCS_HOME}
        for sec in SECTIONS:
            names = [sec["home"]] + [n for _, group in sec["groups"] for n in group]
            self.order[sec["id"]] = names
            for name in names:
                if name not in self.guides:
                    raise SystemExit(f"site_config.py names the page {name}, which docs/wiki does not have.")
                if name in placed:
                    raise SystemExit(f"site_config.py names the page {name} twice.")
                placed.add(name)
                self.section_of[name] = sec
                self.url[name.lower()] = f"{sec['id']}/" + ("index" if name == sec["home"] else name.lower()) + ".html"
        left = sorted(set(self.guides) - placed)
        if left:
            raise SystemExit("These pages of docs/wiki are in no section of tools/site/site_config.py: " + ", ".join(left))
        self.url["api-reference"] = "api/index.html"
        self.url["events-index"] = "api/all-events.html"
        self.url["enums-index"] = "api/all-enums.html"
        for t in self.api.types:
            self.url[t.page.lower()] = f"api/{t.page}.html"

    def _domains(self):
        rules = [(name, re.compile(rx)) for name, rx in API_DOMAINS]
        for t in self.api.types:
            t.domain = next((name for name, rx in rules if rx.search(t.base)), "")
            if not t.domain:
                for way in t.reached:
                    m = re.match(r"Game\.(\w+)", way)
                    if m and m.group(1) in API_GAME_OBJECT_DOMAINS:
                        t.domain = API_GAME_OBJECT_DOMAINS[m.group(1)]
                        break
            t.domain = t.domain or "Other"
        names = [name for name, _ in API_DOMAINS] + ["Other"]
        self.domains = [(d, sorted((t for t in self.api.types if t.domain == d), key=lambda t: t.name.lower()))
                        for d in names]
        self.domains = [(d, ts) for d, ts in self.domains if ts]

    # --- links

    def type_url(self, t, member=None) -> str:
        return "../" + self.url[t.page.lower()] + (f"#{urllib.parse.quote(member.anchor)}" if member else "")

    def resolver(self, page: str):
        """What a page's Markdown links become. A link to a page that is not there is kept for the build's report."""
        def resolve(to: str, body: str):
            if re.match(r"(https?:|mailto:)", to):
                return to
            if to.startswith("#"):
                return to
            name, _, part = to.partition("#")
            name = urllib.parse.unquote(name)
            url = self.url.get(name.lower())
            if url is None:
                self.broken.append(f"docs/wiki/{page}.md: link to a page that is not there: {to}")
                return None
            t = self.api.by_page.get(name)
            if t and not part:
                label = re.sub(r"<[^>]+>", "", body).replace("&lt;", "<").replace("&gt;", ">")
                owner, _, name_of = label.rpartition(".")
                if owner.split("<")[0] == t.base:
                    m = self.api.member(t, name_of.split("(")[0])
                    if m:
                        return self.type_url(m.owner, m)
            return "../" + url + (f"#{part}" if part else "")
        return resolve

    def code_linker(self, own_page: str = ""):
        """A piece of inline code that names a type or a member of the API leads to it."""
        def link(text: str):
            if len(text) > 80 or not re.match(r"^(new\s+)?[A-Za-z_]", text) or " " in text.replace("new ", "", 1).split("(")[0]:
                return None
            found = self.api.resolve_path(text)
            if not found:
                return None
            t, member = found
            if member is None and (t.page == own_page or "." not in text and text != t.base):
                return None
            if member is None and text.split("(")[0].split("<")[0] != t.base:
                return None
            return self.type_url(t, member)
        return link

    def type_linker(self):
        def link(name: str, generic: bool = False):
            t = self.api.find(name, generic or None)
            return self.type_url(t) if t else None
        return link

    def markdown(self, page: str, shift=0) -> md.Markdown:
        return md.Markdown(self.resolver(page), self.code_linker(page), self.type_linker(), shift)

    # --- the frame

    def head(self, url: str, title: str, desc: str) -> str:
        root = "../" * url.count("/")
        full = f"{title} · Triforge" if title != "Triforge" else "Triforge: an adventure engine for A Link to the Past"
        canonical = BASE_URL + (url[:-10] if url.endswith("index.html") else url)
        return f"""<!doctype html>
<html lang="en" data-root="{root}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{escape(full)}</title>
<meta name="description" content="{escape(desc[:300])}">
<meta name="referrer" content="strict-origin-when-cross-origin">
<meta name="color-scheme" content="light dark">
<meta name="theme-color" content="#b28c57">
<link rel="canonical" href="{canonical}">
<meta property="og:type" content="website">
<meta property="og:site_name" content="Triforge">
<meta property="og:title" content="{escape(full)}">
<meta property="og:description" content="{escape(desc[:300])}">
<meta property="og:url" content="{canonical}">
<meta property="og:image" content="{BASE_URL}img/og.png">
<link rel="icon" href="{root}img/favicon.png" type="image/png">
<link rel="apple-touch-icon" href="{root}img/apple-touch-icon.png">
<link rel="stylesheet" href="{root}assets/site.css">
<script src="{root}assets/site.js" defer></script>
</head>
"""

    def top(self, url: str, current: str, menu: bool) -> str:
        root = "../" * url.count("/")
        tabs = [("play", "Play", "play/index.html"), ("create", "Create", "create/index.html"),
                ("mod", "Mod", "mod/index.html"), ("api", "API", "api/index.html")]
        on = ' aria-current="true"'
        links = "".join(f'<a href="{root}{to}"{on if key == current else ""}>{label}</a>' for key, label, to in tabs)
        burger = ('<input type="checkbox" id="navtoggle" class="navtoggle sr" aria-label="Show the menu">'
                  f'<label class="navtoggle__btn" for="navtoggle">{ICON_MENU}<span>Menu</span></label>' if menu else "")
        return f"""<a class="skip" href="#main">Skip to content</a>
<header class="top">
  <div class="top__in">
    {burger}
    <a class="brand" href="{root}index.html" aria-label="Triforge, home"><img src="{root}img/mark.png" width="34" height="34" alt=""><span>Triforge</span></a>
    <nav class="sections" aria-label="Sections">{links}</nav>
    <div class="top__end">
      <button type="button" class="searchbtn" id="searchbtn" hidden aria-label="Search" aria-haspopup="dialog" aria-keyshortcuts="/ Control+K">{ICON_SEARCH}<span>Search</span><kbd>/</kbd></button>
      <span class="versions"><span>Triforge {escape(self.game_version)}</span><span>Modding API {escape(self.api_version)}</span></span>
      <a class="toplink" href="{REPO_URL}">GitHub</a>
    </div>
  </div>
</header>
"""

    def foot(self, url: str) -> str:
        root = "../" * url.count("/")
        return f"""<footer class="foot">
  <nav aria-label="Site">
    <span>© {YEAR} <a href="{PROFILE_URL}">{PUBLISHER}</a></span>
    <a href="{root}docs/index.html">Documentation</a>
    <a href="{REPO_URL}">GitHub</a>
    <a href="{REPO_URL}/blob/master/LICENSE">MIT License</a>
    <a href="{REPO_URL}/blob/master/THIRD-PARTY-NOTICES.txt">Third-party notices</a>
    <a href="{ISSUES_URL}">Report a problem</a>
  </nav>
  <p>Triforge {escape(self.game_version)}, modding API {escape(self.api_version)}. Triforge is not affiliated with Nintendo and holds nothing of the original game: no ROM, no data made from one. Players give their own ROM, and the launcher makes the game's data from it on their computer.</p>
</footer>
<dialog class="search" id="search" aria-label="Search the documentation">
  <div class="search__bar">
    <input type="search" role="combobox" aria-expanded="true" aria-controls="search-list" aria-autocomplete="list" aria-label="Search" placeholder="Search types, members, guides" autocomplete="off" spellcheck="false">
    <button type="button" class="search__close">Close</button>
  </div>
  <div class="search__status" role="status" aria-live="polite"></div>
  <ul class="search__list" id="search-list" role="listbox" aria-label="Results"></ul>
  <div class="search__keys"><span><kbd>↑</kbd> <kbd>↓</kbd> choose</span><span><kbd>Enter</kbd> open</span><span><kbd>Esc</kbd> close</span></div>
</dialog>
</body>
</html>
"""

    def page(self, url: str, title: str, desc: str, body: str, *, current: str, menu: str = "", crumbs=None,
             toc=None, prev=None, nxt=None, wide=False):
        """One documentation page: the bar, the menu at the left, the text, "On this page" at the right."""
        crumbs_html = ""
        if crumbs:
            items = "".join(f'<li><a href="../{to}">{escape(label)}</a></li>' for label, to in crumbs)
            crumbs_html = f'<nav class="crumbs" aria-label="Breadcrumb"><ol>{items}<li aria-current="page">{escape(title)}</li></ol></nav>'
        toc_side = toc_inline = ""
        if toc and len(toc) > 1:
            lis = "".join(f'<li class="l{lv}"><a href="#{hid}">{escape(text)}</a></li>' for lv, hid, text in toc)
            toc_side = f'<nav class="toc toc--side" aria-label="On this page"><h2>On this page</h2><ul>{lis}</ul></nav>'
            toc_inline = f'<details class="toc toc--inline"><summary>On this page</summary><ul>{lis}</ul></details>'
        pager = ""
        if prev or nxt:
            a = f'<a class="prev" href="../{prev[1]}" rel="prev"><span>Previous</span><strong>{escape(prev[0])}</strong></a>' if prev else ""
            b = f'<a class="next" href="../{nxt[1]}" rel="next"><span>Next</span><strong>{escape(nxt[0])}</strong></a>' if nxt else ""
            pager = f'<nav class="pager" aria-label="Previous and next page">{a}{b}</nav>'
        if menu:
            here = f'href="../{url}"'
            menu = menu.replace(here, here + ' aria-current="page"', 1)
            m = re.search(r'<details class="typegroup"(?=(?:(?!</details>).)*aria-current="page")', menu, re.S)
            if m:
                menu = menu[:m.start()] + '<details class="typegroup" open' + menu[m.end():]
        html = (self.head(url, title, desc) + "<body>\n" + self.top(url, current, bool(menu))
                + '<div class="layout">\n'
                + (f'<nav class="side" id="side" aria-label="Pages">{menu}</nav>\n' if menu else "<div></div>")
                + f'<main class="main{" main--wide" if wide else ""}" id="main" tabindex="-1">{crumbs_html}<article>{toc_inline}{body}</article>{pager}</main>\n'
                + (toc_side or "<div></div>") + "\n</div>\n" + self.foot(url))
        self.files[url] = html

    # --- the menus at the left

    def guide_menu(self, sec: dict) -> str:
        if sec["id"] in self._menus:
            return self._menus[sec["id"]]
        out = [f'<ul><li><a class="home" href="../{self.url[sec["home"].lower()]}">{escape(self.title_of(sec["home"]))}</a></li></ul>']
        for label, names in sec["groups"]:
            out.append(f"<h2>{escape(label)}</h2><ul>")
            out += [f'<li><a href="../{self.url[n.lower()]}">{escape(self.title_of(n))}</a></li>' for n in names]
            out.append("</ul>")
        if sec["id"] == "mod":
            out.append('<h2>Reference</h2><ul><li><a href="../api/index.html">API reference</a></li>'
                       '<li><a href="../api/all-events.html">Every event</a></li>'
                       '<li><a href="../api/all-enums.html">Every enum</a></li>'
                       '<li><a href="../api/all-members-a.html">Index A–Z</a></li></ul>')
        self._menus[sec["id"]] = "".join(out)
        return self._menus[sec["id"]]

    def docs_menu(self) -> str:
        out = ['<ul><li><a class="home" href="../docs/index.html">Documentation</a></li></ul>']
        for sec in SECTIONS:
            out.append(f'<h2>{escape(sec["title"])}</h2><ul>')
            out += [f'<li><a href="../{self.url[n.lower()]}">{escape(self.title_of(n))}</a></li>' for n in self.order[sec["id"]]]
            out.append("</ul>")
        out.append('<h2>Reference</h2><ul><li><a href="../api/index.html">API reference</a></li></ul>')
        return "".join(out)

    def api_menu(self) -> str:
        if "api" in self._menus:
            return self._menus["api"]
        out = ['<ul><li><a class="home" href="../api/index.html">API reference</a></li>'
               '<li><a href="../api/all-events.html">Every event</a></li>'
               '<li><a href="../api/all-enums.html">Every enum</a></li>'
               '<li><a href="../api/all-members-a.html">Index A–Z</a></li>'
               '<li><a href="../mod/index.html">Modding guides</a></li></ul>',
               '<div hidden><label class="filter__label" for="typefilter">Filter the types</label>'
               '<input class="filter" id="typefilter" type="search" placeholder="Name of a type" autocomplete="off" spellcheck="false">'
               '<p class="filter__none" id="typefilter-none" role="status" hidden>No type has that name.</p></div>',
               f"<h2>Types by subject</h2>"]
        for domain, types in self.domains:
            out.append(f'<details class="typegroup"><summary>{escape(domain)} <span class="count">{len(types)}</span></summary><ul>')
            for t in types:
                out.append(f'<li data-n="{escape(t.name.lower())}"><a href="../{self.url[t.page.lower()]}">'
                           f'<span class="b b--{t.kind.split()[0]}" title="{t.kind}">{KIND_LETTER.get(t.kind, "T")}</span>'
                           f'<span>{escape(t.name)}</span></a></li>')
            out.append("</ul></details>")
        self._menus["api"] = "".join(out)
        return self._menus["api"]

    # --- the guides

    def title_of(self, name: str) -> str:
        if not hasattr(self, "_titles"):
            self._titles = {}
            for n, path in self.guides.items():
                with path.open(encoding="utf-8") as f:
                    first = f.readline().strip()
                self._titles[n] = md.plain(first.lstrip("# ")) if first.startswith("#") else n.replace("-", " ")
        return self._titles[name]

    def build_guides(self):
        for sec in SECTIONS:
            names = self.order[sec["id"]]
            for k, name in enumerate(names):
                doc = self.markdown(name).render(self.guides[name].read_text(encoding="utf-8"))
                url = self.url[name.lower()]
                crumbs = [("Documentation", "docs/index.html")]
                if name != sec["home"]:
                    crumbs.append((sec["title"], self.url[sec["home"].lower()]))
                prev = (self.title_of(names[k - 1]), self.url[names[k - 1].lower()]) if k else None
                nxt = (self.title_of(names[k + 1]), self.url[names[k + 1].lower()]) if k + 1 < len(names) else None
                self.page(url, doc.title or name, doc.lead or sec["lead"], doc.html, current=sec["id"],
                          menu=self.guide_menu(sec), crumbs=crumbs, toc=doc.toc, prev=prev, nxt=nxt)
                self.index_text(doc, url, sec["title"])
        # the documentation's front page: docs/wiki's Home, the sections as cards under its first paragraph
        doc = self.markdown(DOCS_HOME).render(self.guides[DOCS_HOME].read_text(encoding="utf-8"))
        cards = "".join(
            f'<li><a class="card" href="../{self.url[s["home"].lower()]}"><h2>{escape(s["title"])}</h2><p>{escape(s["lead"])}</p></a></li>'
            for s in SECTIONS)
        cards += ('<li><a class="card" href="../api/index.html"><h2>API reference</h2>'
                  f'<p>{len(self.api.types)} types and their members, every event, every enum, an index from A to Z.</p></a></li>')
        body = doc.html.replace("</p>", f'</p>\n<ul class="cards">{cards}</ul>', 1)
        self.page("docs/index.html", doc.title or "Documentation", doc.lead, body, current="docs",
                  menu=self.docs_menu(), toc=doc.toc)
        self.index_text(doc, "docs/index.html", "Docs")

    def index_text(self, doc: md.Doc, url: str, section: str):
        for hid, heading, text in doc.sections:
            if not text and not heading:
                continue
            self.text_index.append([doc.title, heading, url + (f"#{hid}" if hid else ""), section, text])
