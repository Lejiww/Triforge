"""The Markdown of docs/wiki as HTML: headings, paragraphs, tables, lists, block quotes, fenced code, inline code,
bold, italic and links (`[text](Page)`, `[text](Page#part)`, `[[Page]]`, plain addresses).

A `Doc` is one rendered page: its HTML, its title, its headings (the "On this page" list) and its text by
section (the search index). Links are resolved by the caller (`resolve`), which also records the broken ones.
"""
import re
from html import escape

import highlight

_ENTITY = re.compile(r"&(?:[a-zA-Z]+|#\d+|#x[0-9a-fA-F]+);")
_FENCE = re.compile(r"^(\s*)(`{3,}|~{3,})\s*([\w+#-]*)\s*$")
_HEADING = re.compile(r"^(#{1,6})\s+(.*?)\s*#*\s*$")
_LIST = re.compile(r"^(\s*)([-*+]|\d{1,3}[.)])\s+(.*)$")
_TABLE_SEP = re.compile(r"^\s*\|?\s*:?-{1,}:?\s*(\|\s*:?-{1,}:?\s*)*\|?\s*$")
_HR = re.compile(r"^\s*([-*_])(\s*\1){2,}\s*$")
_CELL_SPLIT = re.compile(r"(?<!\\)\|")

_INLINE = re.compile(r"""
    (?P<code>(?P<tick>`+)(?P<codetext>.+?)(?P=tick)(?!`))
  | (?P<wiki>\[\[(?P<wikitext>[^\]|]+)(?:\|(?P<wikito>[^\]]+))?\]\])
  | (?P<link>\[(?P<text>(?:[^\[\]]|\[[^\]]*\])*)\]\((?P<to>[^)\s]+)(?:\s+"[^"]*")?\))
  | (?P<auto><(?P<autourl>https?://[^>\s]+)>)
  | (?P<url>https?://[^\s<>)\]]*[^\s<>)\].,;:!?'"])
  | (?P<bold>\*\*(?P<boldtext>(?:[^*]|\*(?!\*))+)\*\*)
  | (?P<em>(?<![\w*])\*(?P<emtext>[^*\s](?:[^*]*[^*\s])?)\*(?![\w*]))
  | (?P<em2>(?<![\w_])_(?P<em2text>[^_\s](?:[^_]*[^_\s])?)_(?![\w_]))
  | (?P<esc>\\(?P<escchar>[\\`*_{}\[\]()#+\-.!|<>]))
  | (?P<br>\s{2,}\n)
""", re.X | re.S)


def esc(text: str) -> str:
    """Text as HTML, the entities already written (&lt;) kept."""
    out, pos = [], 0
    for m in _ENTITY.finditer(text):
        out.append(escape(text[pos:m.start()], quote=False))
        out.append(m.group())
        pos = m.end()
    out.append(escape(text[pos:], quote=False))
    return "".join(out)


def slug(text: str, taken: set | None = None) -> str:
    """The id of a heading, as GitHub makes it: lower case, spaces as hyphens, punctuation dropped."""
    s = re.sub(r"<[^>]+>", "", text)
    s = re.sub(r"&[a-zA-Z#0-9]+;", "", s).strip().lower()
    s = re.sub(r"[^\w\- ]", "", s).replace(" ", "-")
    s = s or "section"
    if taken is None:
        return s
    base, n = s, 1
    while s in taken:
        s = f"{base}-{n}"
        n += 1
    taken.add(s)
    return s


def plain(text: str) -> str:
    """Markdown inline text without its marks (the search index, the titles)."""
    text = re.sub(r"`+([^`]*)`+", r"\1", text)
    text = re.sub(r"\[\[([^\]|]+)(?:\|[^\]]+)?\]\]", r"\1", text)
    text = re.sub(r"\[((?:[^\[\]]|\[[^\]]*\])*)\]\([^)]*\)", r"\1", text)
    text = re.sub(r"\*\*|(?<!\w)[*_]|[*_](?!\w)", "", text)
    text = text.replace("\\|", "|").replace("&lt;", "<").replace("&gt;", ">").replace("&amp;", "&")
    return re.sub(r"\s+", " ", text).strip()


class Doc:
    def __init__(self):
        self.html = ""
        self.title = ""
        self.lead = ""                 # the first paragraph, as plain text
        self.toc: list[tuple[int, str, str]] = []          # (level, id, text)
        self.sections: list[list] = []                     # [id, heading, text]
        self.ids: set[str] = set()


class Markdown:
    def __init__(self, resolve=None, link_code=None, link_type=None, heading_shift=0):
        self.resolve = resolve or (lambda to, text: to)
        self.link_code = link_code or (lambda text: None)
        self.link_type = link_type
        self.shift = heading_shift

    # --- inline

    def inline(self, text: str) -> str:
        out, pos = [], 0
        for m in _INLINE.finditer(text):
            out.append(esc(text[pos:m.start()]))
            pos = m.end()
            kind = m.lastgroup
            if m.group("code"):
                code = m.group("codetext").replace("\\|", "|").strip()
                href = self.link_code(code)
                body = f"<code>{escape(code, quote=False)}</code>"
                out.append(f'<a class="codelink" href="{href}">{body}</a>' if href else body)
            elif m.group("wiki"):
                label = m.group("wikitext").strip()
                to = (m.group("wikito") or label).strip().replace(" ", "-")
                out.append(self._a(to, esc(label)))
            elif m.group("link"):
                out.append(self._a(m.group("to"), self.inline(m.group("text"))))
            elif m.group("auto"):
                out.append(self._a(m.group("autourl"), esc(m.group("autourl"))))
            elif m.group("url"):
                out.append(self._a(m.group("url"), esc(m.group("url"))))
            elif m.group("bold"):
                out.append(f"<strong>{self.inline(m.group('boldtext'))}</strong>")
            elif m.group("em"):
                out.append(f"<em>{self.inline(m.group('emtext'))}</em>")
            elif m.group("em2"):
                out.append(f"<em>{self.inline(m.group('em2text'))}</em>")
            elif m.group("esc"):
                out.append(escape(m.group("escchar"), quote=False))
            elif m.group("br"):
                out.append("<br>\n")
        out.append(esc(text[pos:]))
        return "".join(out)

    def _a(self, to: str, body: str) -> str:
        href = self.resolve(to, body)
        if href is None:
            return body
        ext = ' class="ext" rel="noopener"' if re.match(r"https?://", href) else ""
        return f'<a href="{escape(href)}"{ext}>{body}</a>'

    # --- blocks

    def render(self, text: str) -> Doc:
        doc = Doc()
        text = re.sub(r"<!--.*?-->", "", text.replace("\r\n", "\n"), flags=re.S)
        self._doc = doc
        doc.sections.append(["", "", ""])
        doc.html = self._blocks(text.split("\n"), top=True)
        for s in doc.sections:
            s[2] = re.sub(r"\s+", " ", s[2]).strip()
        return doc

    def _say(self, text: str):
        self._doc.sections[-1][2] += " " + text

    def _blocks(self, lines: list[str], top=False) -> str:
        doc, out, i, n = self._doc, [], 0, len(lines)
        while i < n:
            line = lines[i]
            if not line.strip():
                i += 1
                continue
            m = _FENCE.match(line)
            if m:
                indent, fence, lang = len(m.group(1)), m.group(2), m.group(3)
                j, body = i + 1, []
                while j < n and not (lines[j].strip().startswith(fence[0] * 3) and lines[j].strip().strip(fence[0]) == ""):
                    body.append(lines[j][indent:] if lines[j][:indent].strip() == "" else lines[j])
                    j += 1
                out.append(self.code_block("\n".join(body), lang))
                self._say("\n".join(body))
                i = j + 1
                continue
            m = _HEADING.match(line)
            if m:
                level, raw = len(m.group(1)), m.group(2)
                label = plain(raw)
                if top and level == 1 and not doc.title:
                    doc.title = label
                    out.append(f"<h1>{self.inline(raw)}</h1>")
                else:
                    hid = slug(label, doc.ids)
                    shown = min(6, level + self.shift)
                    out.append(heading(shown, hid, self.inline(raw)))
                    if top:
                        doc.toc.append((shown, hid, label))
                        doc.sections.append([hid, label, ""])
                i += 1
                continue
            if _HR.match(line) and not _LIST.match(line):
                out.append("<hr>")
                i += 1
                continue
            if "|" in line and i + 1 < n and _TABLE_SEP.match(lines[i + 1]) and "-" in lines[i + 1]:
                j = i + 2
                while j < n and lines[j].strip() and "|" in lines[j]:
                    j += 1
                out.append(self._table(lines[i:j]))
                i = j
                continue
            if line.lstrip().startswith(">"):
                j, body = i, []
                while j < n and lines[j].strip() and (lines[j].lstrip().startswith(">") or body):
                    if not lines[j].lstrip().startswith(">") and _block_start(lines[j]):
                        break
                    body.append(re.sub(r"^\s*>\s?", "", lines[j]))
                    j += 1
                    if j < n and not lines[j].strip() and j + 1 < n and lines[j + 1].lstrip().startswith(">"):
                        body.append("")
                        j += 1
                inner = self._blocks(body)
                kind = re.match(r"\s*<p><strong>(Note|Warning|Tip|Important):?</strong>", inner)
                cls = f' class="callout callout--{kind.group(1).lower()}"' if kind else ""
                out.append(f"<blockquote{cls}>{inner}</blockquote>")
                i = j
                continue
            if _LIST.match(line):
                html, i = self._list(lines, i)
                out.append(html)
                continue
            j, para = i, []
            while j < n and lines[j].strip() and not (j > i and _block_start(lines[j], lines[j + 1] if j + 1 < n else "")):
                para.append(lines[j].strip())
                j += 1
            textp = "\n".join(para)
            if top and not doc.lead and doc.title:
                doc.lead = plain(textp)
            self._say(plain(textp))
            out.append(f"<p>{self.inline(textp)}</p>")
            i = j
        return "\n".join(out)

    def code_block(self, code: str, lang: str) -> str:
        name = highlight.LANGS.get(lang.lower(), lang)
        label = f'<span class="code__lang">{escape(name)}</span>' if name else ""
        body = highlight.render(code, lang, self.link_type)
        return (f'<div class="code" data-lang="{escape(lang.lower())}">{label}'
                f'<pre tabindex="0"><code>{body}</code></pre></div>')

    def _table(self, rows: list[str]) -> str:
        def cells(row: str) -> list[str]:
            row = row.strip()
            if row.startswith("|"):
                row = row[1:]
            if row.endswith("|") and not row.endswith("\\|"):
                row = row[:-1]
            return [c.strip() for c in _CELL_SPLIT.split(row)]

        head = cells(rows[0])
        align = []
        for c in cells(rows[1]):
            align.append("center" if c.startswith(":") and c.endswith(":") else "right" if c.endswith(":") else "")
        out = ['<div class="tablewrap"><table>', "<thead><tr>"]
        for k, c in enumerate(head):
            out.append(f'<th scope="col"{_al(align, k)}>{self.inline(c)}</th>')
        out.append("</tr></thead><tbody>")
        for row in rows[2:]:
            out.append("<tr>")
            cs = cells(row)
            for k in range(len(head)):
                c = cs[k] if k < len(cs) else ""
                self._say(plain(c))
                out.append(f"<td{_al(align, k)}>{self.inline(c)}</td>")
            out.append("</tr>")
        out.append("</tbody></table></div>")
        return "".join(out)

    def _list(self, lines: list[str], i: int) -> tuple[str, int]:
        first = _LIST.match(lines[i])
        base = len(first.group(1))
        ordered = first.group(2)[0].isdigit()
        items, n = [], len(lines)
        while i < n:
            m = _LIST.match(lines[i])
            if not m or len(m.group(1)) != base or m.group(2)[0].isdigit() != ordered:
                break
            width = base + len(m.group(2)) + 1
            body = [m.group(3)]
            i += 1
            while i < n:
                line = lines[i]
                if not line.strip():
                    k = i
                    while k < n and not lines[k].strip():
                        k += 1
                    if k < n and len(lines[k]) - len(lines[k].lstrip()) >= min(width, base + 2):
                        body.append("")
                        i = k
                        continue
                    if k < n and (mm := _LIST.match(lines[k])) and len(mm.group(1)) == base \
                            and mm.group(2)[0].isdigit() == ordered:
                        i = k
                    break
                indent = len(line) - len(line.lstrip())
                mm = _LIST.match(line)
                if mm and indent <= base:
                    break
                if indent <= base and _block_start(line):
                    break
                body.append(line[min(indent, width):] if indent >= base + 2 else line.strip())
                i += 1
            items.append(body)
        out = []
        for body in items:
            inner = self._blocks(body)
            if inner.startswith("<p>") and inner.count("<p>") == 1:
                inner = inner.replace("<p>", "", 1).replace("</p>", "", 1)
            out.append(f"<li>{inner}</li>")
        tag = "ol" if ordered else "ul"
        start = ""
        if ordered:
            num = int(re.match(r"\d+", first.group(2)).group())
            start = f' start="{num}"' if num != 1 else ""
        return f"<{tag}{start}>\n" + "\n".join(out) + f"\n</{tag}>", i


def _al(align: list[str], k: int) -> str:
    return f' class="ta-{align[k]}"' if k < len(align) and align[k] else ""


def _block_start(line: str, after: str = "") -> bool:
    return bool(_FENCE.match(line) or _HEADING.match(line) or _LIST.match(line) or line.lstrip().startswith(">")
                or ("|" in line and _TABLE_SEP.match(after) and "-" in after))


def heading(level: int, hid: str, inner: str) -> str:
    return (f'<h{level} id="{hid}">{inner}'
            f'<a class="anchor" href="#{hid}" aria-label="Link to this section" title="Link to this section">#</a>'
            f"</h{level}>")
