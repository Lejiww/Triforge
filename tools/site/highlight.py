"""Syntax colouring done when the site is built: C#, JSON, XML and shell, as HTML spans.

No library: each language is one regular expression of alternatives, read from left to right. A C# identifier that
names a type of the API becomes a link to its page (`link_type` gives the address, or None).
"""
import re
from html import escape

CS_KEYWORDS = set("""abstract as base bool break byte case catch char checked class const continue decimal default
delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int
interface internal is lock long namespace new null object operator out override params private protected public
readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint
ulong unchecked unsafe ushort using virtual void volatile while var get set init when where yield async await record
nameof not and or with is""".split())

_CS = re.compile(r"""
    (?P<com>//[^\n]*|/\*.*?\*/)
  | (?P<str>\$?@"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])+')
  | (?P<num>\b0[xX][0-9a-fA-F_]+[uUlL]*\b|\b\d[\d_]*(?:\.\d+)?(?:[eE][+-]?\d+)?[fFdDmMuUlL]*\b)
  | (?P<id>@?[A-Za-z_]\w*)
  | (?P<ws>\s+)
  | (?P<op>.)
""", re.S | re.X)

_JSON = re.compile(r"""
    (?P<com>//[^\n]*|/\*.*?\*/)
  | (?P<key>"(?:\\.|[^"\\\n])*"(?=\s*:))
  | (?P<str>"(?:\\.|[^"\\\n])*")
  | (?P<num>-?\b\d+(?:\.\d+)?(?:[eE][+-]?\d+)?\b)
  | (?P<kw>\b(?:true|false|null)\b)
  | (?P<op>.)
""", re.S | re.X)

_XML = re.compile(r"""
    (?P<com><!--.*?-->)
  | (?P<tag></?[\w:.-]+|/?>)
  | (?P<str>"[^"\n]*")
  | (?P<attr>[\w:.-]+(?==))
  | (?P<op>.)
""", re.S | re.X)

_SH = re.compile(r"""
    (?P<com>(?:(?<=\s)|^)\#[^\n]*)
  | (?P<str>"(?:\\.|[^"\\\n])*"|'[^'\n]*')
  | (?P<op>.)
""", re.S | re.X | re.M)


def _span(cls: str, text: str) -> str:
    return f'<span class="{cls}">{escape(text, quote=False)}</span>'


def _simple(rx, code: str, classes: dict) -> str:
    out, plain = [], []
    for m in rx.finditer(code):
        kind = m.lastgroup
        if kind in classes:
            if plain:
                out.append(escape("".join(plain), quote=False))
                plain = []
            out.append(_span(classes[kind], m.group()))
        else:
            plain.append(m.group())
    if plain:
        out.append(escape("".join(plain), quote=False))
    return "".join(out)


def csharp(code: str, link_type=None) -> str:
    """C# as spans. `link_type(name)` gives the address of a type's page, or None."""
    out = []
    tokens = list(_CS.finditer(code))
    for i, m in enumerate(tokens):
        kind, text = m.lastgroup, m.group()
        if kind == "com":
            out.append(_span("c", text))
        elif kind == "str":
            out.append(_span("s", text))
        elif kind == "num":
            out.append(_span("n", text))
        elif kind == "id":
            if text in CS_KEYWORDS:
                out.append(_span("k", text))
                continue
            nxt = code[m.end():m.end() + 1]
            after_dot = code[m.start() - 1:m.start()] == "." if m.start() else False
            href = link_type(text, nxt == "<") if link_type and text[0].isupper() and not after_dot else None
            if href:
                out.append(f'<a class="t" href="{href}">{escape(text)}</a>')
            elif nxt == "(" or (nxt == "<" and re.match(r"<[\w, .?\[\]]+>\(", code[m.end():])):
                out.append(_span("f", text))
            elif text[0].isupper() and i > 0 and tokens[i - 1].lastgroup == "ws" and i > 1 \
                    and tokens[i - 2].group() in ("class", "struct", "enum", "interface", "record", "new", ":"):
                out.append(_span("t", text))
            else:
                out.append(escape(text))
        else:
            out.append(escape(text, quote=False))
    return "".join(out)


def json(code: str) -> str:
    return _simple(_JSON, code, {"com": "c", "key": "p", "str": "s", "num": "n", "kw": "k"})


def xml(code: str) -> str:
    return _simple(_XML, code, {"com": "c", "tag": "k", "str": "s", "attr": "p"})


def shell(code: str) -> str:
    return _simple(_SH, code, {"com": "c", "str": "s"})


LANGS = {
    "csharp": "C#", "cs": "C#", "json": "JSON", "xml": "XML", "sh": "Shell", "bash": "Shell",
    "powershell": "PowerShell", "text": "", "": "",
}


def render(code: str, lang: str, link_type=None) -> str:
    lang = (lang or "").lower()
    if lang in ("csharp", "cs"):
        return csharp(code, link_type)
    if lang == "json":
        return json(code)
    if lang == "xml":
        return xml(code)
    if lang in ("sh", "bash", "powershell"):
        return shell(code)
    return escape(code, quote=False)
