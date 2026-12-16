"""The API reference's pages: one per type, the front page, every event, every enum, the index from A to Z, and
the search index of the symbols."""
import json
import re
import urllib.parse
from html import escape

import highlight
import md
from api import GROUPS, Member, ApiType, first_sentence, split_params, read_type_expr, _IDENT
from pages import Site

GROUP_TITLE = {"Constructors": "Constructors", "Properties": "Properties", "Fields": "Fields", "Events": "Events",
               "Methods": "Methods", "Values": "Values"}
SEARCH_KIND = {"class": "c", "enum": "n", "struct": "s", "record struct": "s", "interface": "i", "record": "r",
               "delegate": "d", "method": "m", "property": "p", "field": "f", "event": "e", "value": "v"}
_KEYWORDS = set("public protected static abstract virtual override const readonly event new get set init out ref in "
                "params this void bool byte sbyte short ushort int uint long ulong float double decimal char string "
                "object null true false class struct enum interface record sealed delegate where".split())


class Reference:
    def __init__(self, site: Site):
        self.site = site
        self.api = site.api
        self.md = {}
        self.all_types = sorted(self.api.types, key=lambda t: t.name.lower())

    # --- pieces

    def code(self, text: str, own: ApiType | None = None) -> str:
        """A signature or a type as HTML: its keywords marked, every type of the API a link to its page."""
        out, pos = [], 0
        for m in _IDENT.finditer(text):
            out.append(escape(text[pos:m.start()], quote=False))
            pos = m.end()
            word = m.group()
            if word in _KEYWORDS:
                out.append(f'<span class="k">{word}</span>')
                continue
            generic = text[m.end():m.end() + 1] == "<"
            t = self.api.find(word, generic or None)
            if t is None and "." in word:
                parts = word.split(".")
                t = self.api.find(parts[-1], generic or None) if not parts[0][0].islower() else None
            if t is not None and t is not own:
                out.append(f'<a href="{self.site.type_url(t)}">{escape(word)}</a>')
            else:
                out.append(escape(word))
        out.append(escape(text[pos:], quote=False))
        return "".join(out)

    def sig(self, m: Member) -> str:
        """A member's full signature, its name set apart."""
        sig = m.sig
        if m.group == "Constructors":
            at = sig.find(m.owner.base.split(".")[-1] + "(")
            name = m.owner.base.split(".")[-1]
        else:
            name = "this" if m.name == "this" else m.name
            found = re.search(r"(?<=\s)" + re.escape(name) + r"(?=\s*[({<\[]|\s*$)", sig)
            at = found.start() if found else -1
        if at < 0:
            return self.code(sig, None)
        return (self.code(sig[:at]) + f'<span class="nm">{escape(name)}</span>' + self.code(sig[at + len(name):]))

    @staticmethod
    def breakable(name: str) -> str:
        """A long name as HTML, with a place to break before each capital and after each dot or underscore."""
        name = escape(name)
        return re.sub(r"(?<=[a-z0-9])(?=[A-Z])|(?<=[._])(?=\w)", "<wbr>", name) if len(name) > 14 else name

    def inline(self, t: ApiType, text: str) -> str:
        return self._md(t).inline(text)

    def _md(self, t: ApiType) -> md.Markdown:
        if t.page not in self.md:
            self.md[t.page] = self.site.markdown(t.page, shift=1)
        return self.md[t.page]

    def summary(self, t: ApiType) -> str:
        para = t.doc.split("\n\n")[0].replace("\n", " ") if t.doc else ""
        return first_sentence(para)

    def member_link(self, m: Member, with_owner=True) -> str:
        label = (m.owner.name + "." if with_owner else "") + m.label
        return f'<a href="{self.site.type_url(m.owner, m)}">{escape(label)}</a>'

    def type_link(self, t: ApiType) -> str:
        return f'<a href="{self.site.type_url(t)}">{escape(t.name)}</a>'

    # --- a type's page

    def type_page(self, t: ApiType, prev, nxt):
        site, out, toc = self.site, [], []
        kind_class = t.kind.split()[0]
        out.append(f'<div class="typehead"><h1>{escape(t.name)}</h1><span class="b b--{kind_class}">{escape(t.kind)}</span></div>')
        out.append(f'<p class="typemeta">Namespace <code>{escape(t.ns)}</code> · subject: {escape(t.domain)}</p>')
        out.append(self._md(t).code_block(t.decl, "csharp"))
        doc = self._md(t).render(t.doc) if t.doc else None
        if doc:
            out.append(doc.html)
        facts = []
        if t.reached:
            ways = ", ".join(f"<code>{escape(w)}</code>" for w in t.reached)
            facts.append(("Reached with", ways))
        if t.is_a:
            chain = " › ".join(self.type_link(self.api.by_page[p]) for p in t.is_a if p in self.api.by_page)
            facts.append(("Inherits from", chain))
        if t.implements:
            facts.append(("Implements", ", ".join(self.type_link(self.api.by_page[p]) for p in t.implements)))
        kinds = [self.api.by_page[p] for p in t.its_kinds if p in self.api.by_page]
        if kinds:
            facts.append(("Derived types", ", ".join(self.type_link(k) for k in kinds)))
        impl = [x for x in t.implemented_by if x not in kinds]
        if impl:
            facts.append(("Implemented by" if t.kind == "interface" else "Used as a base by",
                          ", ".join(self.type_link(x) for x in impl)))
        if facts:
            out.append('<dl class="facts">' + "".join(f"<div><dt>{k}</dt><dd>{v}</dd></div>" for k, v in facts) + "</dl>")

        groups = [(g, t.group(g)) for g in (("Values",) if t.kind == "enum" else GROUPS) if t.group(g)]
        if len(t.members) >= 12:
            out.append('<div class="memberfilter" hidden><label for="memberfilter">Filter the members</label>'
                       '<input class="filter" id="memberfilter" type="search" placeholder="A name or a word" autocomplete="off" spellcheck="false">'
                       '<output id="memberfilter-count" for="memberfilter"></output></div>')
        for g, members in groups:
            gid = g.lower()
            toc.append((2, gid, f"{GROUP_TITLE[g]} ({len(members)})"))
            out.append(md.heading(2, gid, f"{GROUP_TITLE[g]} <span class=\"count\">({len(members)})</span>"))
            if g == "Values":
                rows = "".join(
                    f'<tr id="{escape(m.anchor)}"><td class="mname"><a href="#{urllib.parse.quote(m.anchor)}">{self.breakable(m.name)}</a></td>'
                    f'<td class="mtype">{escape(m.type)}</td><td>{self.inline(t, m.desc)}</td></tr>' for m in members)
                out.append('<div class="tablewrap"><table class="members"><thead><tr><th scope="col">Value</th>'
                           f'<th scope="col">Number</th><th scope="col">What it is</th></tr></thead><tbody>{rows}</tbody></table></div>')
                continue
            rows = []
            for m in members:
                static = '<span class="static">static</span>' if m.static and t.base not in ("Game",) and g != "Constructors" else ""
                name = f'<a href="#{urllib.parse.quote(m.anchor)}">{self.breakable(m.name if g != "Constructors" else t.base.split(".")[-1])}</a>'
                if g in ("Methods", "Constructors"):
                    name += "(" + self.code(m.params_short) + ")"
                elif m.name == "this":
                    name += "[" + self.code(m.params_short) + "]"
                typ = f'<td class="mtype">{self.code(m.type)}</td>' if g != "Constructors" else ""
                rows.append(f'<tr>{typ}<td class="mname">{name}{static}</td><td>{self.inline(t, first_sentence(m.desc))}</td></tr>')
            head = ('<th scope="col">Type</th>' if g != "Constructors" else "") + \
                   f'<th scope="col">{GROUP_TITLE[g][:-1] if g != "Properties" else "Property"}</th><th scope="col">What it does</th>'
            if g == "Methods":
                head = head.replace(">Type<", ">Returns<")
            out.append(f'<div class="tablewrap"><table class="members"><thead><tr>{head}</tr></thead><tbody>{"".join(rows)}</tbody></table></div>')

        if t.inherited:
            toc.append((2, "inherited-members", "Inherited members"))
            out.append(md.heading(2, "inherited-members", "Inherited members"))
            for page, names in t.inherited:
                b = self.api.by_page.get(page)
                if not b:
                    continue
                links = []
                for n in names:
                    mem = self.api.member(b, n.rstrip("()"))
                    links.append(f'<a href="{site.type_url(mem.owner, mem)}">{escape(n)}</a>' if mem else escape(n))
                out.append(f'<p class="inherited">From {self.type_link(b)}: {", ".join(links)}</p>')

        if t.kind != "enum" and t.members:
            toc.append((2, "member-details", "Member details"))
            out.append(md.heading(2, "member-details", "Member details"))
            for g, members in groups:
                for m in members:
                    title = escape(m.name if g != "Constructors" else t.base.split(".")[-1])
                    anchor = urllib.parse.quote(m.anchor)
                    part = [f'<section class="member" id="{escape(m.anchor)}"><h3 class="member__head">{title}'
                            f'<a class="anchor" href="#{anchor}" aria-label="Link to {title}" title="Link to this member">#</a>'
                            f' <span class="b b--{m.kind}">{"event" if m.is_game_event else m.kind}</span></h3>',
                            f'<pre class="sig" tabindex="0">{self.sig(m)}</pre>']
                    params = split_params(m.params) if m.params else []
                    if params:
                        rows = []
                        for p in params:
                            pm = re.match(r"((?:(?:out|ref|in|params|this)\s+)*)", p)
                            end = read_type_expr(p, pm.end())
                            rest = p[end:].strip()
                            pname, _, default = rest.partition(" = ")
                            extra = f" (optional, {escape(default)} when left out)" if default else ""
                            rows.append(f"<div><dt>{escape(pname)}</dt><dd>{self.code(p[:end])}{extra}</dd></div>")
                        part.append('<p class="subhead">Parameters</p><dl class="params">' + "".join(rows) + "</dl>")
                    if m.desc:
                        part.append(f"<p>{self.inline(t, m.desc)}</p>")
                    part.append("</section>")
                    out.append("".join(part))

        cross = [("Events carrying it", t.events), ("Returned by", t.returned_by), ("Taken by", t.used_by)]
        if any(lst for _, lst in cross):
            toc.append((2, "where-it-is-used", "Where it is used"))
            out.append(md.heading(2, "where-it-is-used", "Where it is used"))
            for label, lst in cross:
                if not lst:
                    continue
                items = "".join(f"<li>{self.member_link(m)}</li>" for m in lst)
                out.append(f'<details class="xref"{" open" if len(lst) <= 16 else ""}><summary>{label} ({len(lst)})</summary><ul>{items}</ul></details>')

        desc = md.plain(self.summary(t)) or f"{t.name}, a {t.kind} of Triforge's modding API."
        site.page(site.url[t.page.lower()], t.name, desc, "\n".join(out), current="api", menu=site.api_menu(),
                  crumbs=[("Documentation", "docs/index.html"), ("Mod", "mod/index.html"), ("API reference", "api/index.html")],
                  toc=toc, prev=prev, nxt=nxt, wide=True)

    # --- the indexes

    def front_page(self):
        site, api = self.site, self.api
        members = sum(len(t.members) for t in api.types)
        out = ["<h1>API reference</h1>",
               f'<p class="lead">Every type and member a mod can use: {len(api.types)} types, {members} members, '
               f"written from the game's own libraries and their comments (modding API {escape(site.api_version)}).</p>",
               '<p>A mod needs one line, <code>using Triforge.Api;</code>, and starts from '
               f'{self.type_link(api.by_page["Game"])}. See also <a href="all-events.html">every event</a>, '
               '<a href="all-enums.html">every enum</a>, the <a href="all-members-a.html">index from A to Z</a> '
               'and the <a href="../mod/index.html">guides</a>.</p>']
        toc = [(2, "the-game-objects", "The Game objects")]
        out.append(md.heading(2, "the-game-objects", "The Game objects"))
        game = api.by_page["Game"]
        rows = "".join(
            f'<tr><td class="mname"><a href="{site.type_url(game, m)}">Game.{escape(m.name)}</a></td>'
            f'<td class="mtype">{self.code(m.type)}</td><td>{self.inline(game, first_sentence(m.desc))}</td></tr>'
            for m in game.group("Properties"))
        out.append('<div class="tablewrap"><table class="members"><thead><tr><th scope="col">Object</th><th scope="col">Its type</th>'
                   f'<th scope="col">What it is</th></tr></thead><tbody>{rows}</tbody></table></div>')
        toc.append((2, "types-by-subject", "Types by subject"))
        out.append(md.heading(2, "types-by-subject", "Types by subject"))
        for domain, types in site.domains:
            hid = md.slug(domain)
            toc.append((3, hid, domain))
            out.append(md.heading(3, hid, f"{escape(domain)} <span class=\"count\">({len(types)})</span>"))
            rows = "".join(
                f'<tr><td class="mname">{self.type_link(t)}</td><td><span class="b b--{t.kind.split()[0]}">{escape(t.kind)}</span></td>'
                f"<td>{self.inline(t, self.summary(t))}</td></tr>" for t in types)
            out.append('<div class="tablewrap"><table class="members"><thead><tr><th scope="col">Type</th><th scope="col">Kind</th>'
                       f'<th scope="col">What it is</th></tr></thead><tbody>{rows}</tbody></table></div>')
        site.page("api/index.html", "API reference", f"Every type and member of Triforge's modding API: {len(api.types)} types.",
                  "\n".join(out), current="api", menu=site.api_menu(),
                  crumbs=[("Documentation", "docs/index.html"), ("Mod", "mod/index.html")], toc=toc, wide=True)

    def events_page(self):
        site = self.site
        groups = self.api.game_events()
        total = sum(len(ms) for _, ms in groups)
        out = ["<h1>Every event</h1>",
               f'<p class="lead">The {total} events a mod can listen to, under the object that has each.</p>',
               f'<p><code>Subscribe</code> a handler to an event; the events that can be stopped give a '
               f'{self.type_link(self.api.by_page["CancelArgs"])}. How events work: <a href="../mod/events.html">Events</a>.</p>']
        toc = []
        taken = set()
        for t, members in groups:
            label = t.reached[0] if t.reached else t.name
            hid = md.slug(label.replace(".", "-").replace("[", "").replace("]", ""), taken)
            toc.append((2, hid, label))
            out.append(md.heading(2, hid, f"<code>{escape(label)}</code>"))
            note = "" if t.reached else ": each one of them has these events"
            out.append(f"<p>{self.type_link(t)}{note}</p>")
            rows = []
            for m in members:
                carried = [x for x in self.api.types_in(m.type) if x.base != "GameEvent"]
                inner = re.search(r"<(.*)>", m.type)
                gives = self.code(inner.group(1)) if inner else "—"
                rows.append(f'<tr><td class="mname">{self.member_link(m, with_owner=False)}</td><td class="mtype">{gives}</td>'
                            f"<td>{self.inline(t, m.desc)}</td></tr>")
            out.append('<div class="tablewrap"><table class="members"><thead><tr><th scope="col">Event</th><th scope="col">It gives</th>'
                       f'<th scope="col">When</th></tr></thead><tbody>{"".join(rows)}</tbody></table></div>')
        site.page("api/all-events.html", "Every event", f"The {total} events a Triforge mod can listen to.", "\n".join(out),
                  current="api", menu=site.api_menu(),
                  crumbs=[("Documentation", "docs/index.html"), ("Mod", "mod/index.html"), ("API reference", "api/index.html")],
                  toc=toc, wide=True)
        return total

    def enums_page(self):
        site = self.site
        enums = [t for t in self.all_types if t.kind == "enum"]
        rows = "".join(
            f'<tr><td class="mname">{self.type_link(t)}</td><td class="ta-right">{len(t.members)}</td>'
            f"<td>{self.inline(t, self.summary(t))}</td></tr>" for t in enums)
        out = ["<h1>Every enum</h1>",
               f'<p class="lead">The game\'s things have names, never bare numbers: each of these {len(enums)} enums is a list of them.</p>',
               '<div class="tablewrap"><table class="members"><thead><tr><th scope="col">Enum</th><th scope="col" class="ta-right">Values</th>'
               f'<th scope="col">What it names</th></tr></thead><tbody>{rows}</tbody></table></div>']
        site.page("api/all-enums.html", "Every enum", f"The {len(enums)} enums of Triforge's modding API.", "\n".join(out),
                  current="api", menu=site.api_menu(),
                  crumbs=[("Documentation", "docs/index.html"), ("Mod", "mod/index.html"), ("API reference", "api/index.html")],
                  wide=True)

    def index_pages(self) -> int:
        """Every type and member by its first letter, a page per letter."""
        site = self.site
        entries = []       # (sort key, name html, where html, summary html)
        for t in self.api.types:
            entries.append((t.base.split(".")[-1], self.type_link(t),
                            f'<span class="b b--{t.kind.split()[0]}">{escape(t.kind)}</span>', self.inline(t, self.summary(t))))
            for m in t.members:
                if m.group == "Constructors":
                    continue
                kind = "event" if m.is_game_event else m.kind
                entries.append((m.name, f'<a href="{site.type_url(t, m)}">{escape(m.label)}</a>',
                                f'<span class="b b--{kind}">{kind}</span> {self.type_link(t)}',
                                self.inline(t, first_sentence(m.desc))))
        letters: dict[str, list] = {}
        for e in entries:
            c = e[0][0].upper()
            letters.setdefault(c if c.isalpha() and c.isascii() else "_", []).append(e)
        keys = sorted(letters)
        for k in keys:
            nav = "".join(
                f'<li><a href="all-members-{x.lower()}.html">{x}</a></li>' for x in keys)
            nav = nav.replace(f'href="all-members-{k.lower()}.html"', f'href="all-members-{k.lower()}.html" aria-current="page"')
            rows = "".join(f"<tr><td>{name}</td><td>{where}</td><td>{text}</td></tr>"
                           for _, name, where, text in sorted(letters[k], key=lambda e: (e[0].lower(), e[1])))
            out = [f"<h1>Index: {k}</h1>",
                   f'<p class="lead">Every type and member of the API whose name starts with {k}: {len(letters[k])} of {len(entries)}.</p>',
                   f'<nav aria-label="Letters"><ul class="letters">{nav}</ul></nav>',
                   '<div class="tablewrap"><table class="indexlist"><thead><tr><th scope="col">Name</th><th scope="col">In</th>'
                   f'<th scope="col">What it is</th></tr></thead><tbody>{rows}</tbody></table></div>']
            site.page(f"api/all-members-{k.lower()}.html", f"Index: {k}", f"Types and members of Triforge's modding API starting with {k}.",
                      "\n".join(out), current="api", menu=site.api_menu().replace('href="../api/all-members-a.html"', f'href="../api/all-members-{k.lower()}.html"') if k != "A" else site.api_menu(),
                      crumbs=[("Documentation", "docs/index.html"), ("Mod", "mod/index.html"), ("API reference", "api/index.html")],
                      wide=True)
        return len(entries)

    def build(self) -> dict:
        types = self.all_types
        for i, t in enumerate(types):
            prev = (types[i - 1].name, self.site.url[types[i - 1].page.lower()]) if i else None
            nxt = (types[i + 1].name, self.site.url[types[i + 1].page.lower()]) if i + 1 < len(types) else None
            self.type_page(t, prev, nxt)
        self.front_page()
        events = self.events_page()
        self.enums_page()
        entries = self.index_pages()
        return {"types": len(types), "events": events, "index_entries": entries}

    # --- the search index of the symbols

    def search_symbols(self) -> str:
        pages, page_no, items = [], {}, []

        def page_of(t):
            url = self.site.url[t.page.lower()]
            if url not in page_no:
                page_no[url] = len(pages)
                pages.append(url)
            return page_no[url]

        def short(text: str, n=110) -> str:
            text = md.plain(first_sentence(text))
            return text if len(text) <= n else text[:n - 1].rsplit(" ", 1)[0] + "…"

        for t in self.all_types:
            items.append([t.name, SEARCH_KIND.get(t.kind, "c"), page_of(t), "", "", short(self.summary(t))])
        for t in self.all_types:
            seen = set()
            for m in t.members:
                if m.group == "Constructors" or m.name in seen:
                    continue
                seen.add(m.name)
                kind = "e" if m.is_game_event else SEARCH_KIND[m.kind]
                items.append([m.name, kind, page_of(t), m.anchor, t.name, short(m.desc, 90)])
        return "window.TF_SYMBOLS=" + json.dumps({"pages": pages, "items": items}, ensure_ascii=False, separators=(",", ":")) + ";"
