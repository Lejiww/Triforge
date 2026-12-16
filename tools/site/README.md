# Triforge's website

A static generator for the public site `https://lejiww.github.io/triforge/`: the front page, the documentation
(Play, Create, Mod) and the API reference, with a search that works offline.

## Building

```
python tools/site/build.py
```

Python 3.10 or later and Pillow (for the logo's pictures). Nothing else: no package to download, no build of the game.
The site is written from scratch each time into `local/site/out/triforge/` (not versioned).

The build stops and writes nothing when a link leads to a page or a part that is not there, when a page of
`docs/wiki` written by hand is in no section, or when a page holds a personal path. It lists every problem.

## What it reads

| Source | For |
|---|---|
| `docs/wiki/*.md` written by hand | The guides. `Home.md` is the documentation's front page. |
| `docs/wiki/*.md` written by `tools/ApiReference` (one page per type) | The API reference: each type's kind, declaration, text and members. |
| `src/Directory.Build.props` (`Version`) | Triforge's version, shown on every page. |
| `src/Triforge.Api/Triforge.Api.csproj` (`ModApiVersion`) | The modding API's version, shown on every page. |
| `src/Triforge.RomData/RomVersions.cs` | The playable versions of the game named on the front page. |
| `src/Triforge.Launcher/ui/img/logo.png` | The logo, the icons. |

After a change to the API, run `dotnet run --project tools/ApiReference` first (it writes the reference pages of
`docs/wiki`), then build the site again: it takes whatever pages are there.

## What it writes

In `local/site/out/triforge/`:

- `index.html`: the front page;
- `docs/index.html`: the documentation's front page;
- `play/`, `create/`, `mod/`: the guides, one page per page of the wiki (`index.html` is each section's front page);
- `api/`: `index.html` (the Game objects, every type by subject), a page per type, `all-events.html`,
  `all-enums.html`, `all-members-<letter>.html` (the index from A to Z);
- `assets/`: `site.css`, `site.js`, and the search index (`search-symbols.js`: types, members, enum values;
  `search-text.js`: the guides by heading), read only when the search is first opened;
- `img/`: the logo and the icons.

Every address is relative, so the folder works under any address and opened as files.

## Adding a guide

Write `docs/wiki/My-Page.md` (first line `# Title`), link it from `Home.md` and `_Sidebar.md`, and add its name to a
group of `SECTIONS` in `site_config.py`. Links between pages are written as in the wiki: `[text](Page-Name)` or
`[text](Page-Name#heading)`. Inline code that names a type or a member of the API (`Game.Sound.PlayEffect`,
`RoomId.LinksHouse`) becomes a link to it by itself.

## Publishing

Nothing is automatic. The owner copies the content of `local/site/out/triforge/` into the `triforge/` folder of the
GitHub Pages repository `Lejiww/lejiww.github.io`, and commits there. This generator never copies, commits or sends
anything.

## Rules

- No resource from anywhere else: no CDN, no font, script or picture from a third party, no tracker. A page makes no
  request outside the site. The fonts are the reader's system fonts.
- Static HTML, no framework. Every page reads and navigates without JavaScript; JavaScript adds the search, the
  filters, the copy buttons and the marking of the words searched for.
- Light and dark follow the device. Pages are usable from the keyboard, on a phone, and printed.
- English only.
- Nothing of the original game: no ROM, no game graphics, no screenshot of the game (it would show the original
  game's graphics). Pictures are the project's own logo and diagrams drawn in CSS.
- No personal path (`C:\Users\...`), no path outside the Triforge folder or the repository.
- The texts say only what the code and the documentation of this repository say.

## Files

| File | What it holds |
|---|---|
| `build.py` | The entry point: builds everything, checks every link, writes the site. |
| `site_config.py` | Addresses, the sections and the order of their pages, the reference's subjects. |
| `pages.py` | Where each page goes, the frame of a page (bar, menus, "On this page"), the guides. |
| `md.py` | The wiki's Markdown as HTML. |
| `highlight.py` | Colours for C#, JSON, XML and shell code, done at build time. |
| `api.py` | The API as data, read from the reference pages; what takes, returns or carries each type. |
| `reference.py` | The reference's pages and the search index of the symbols. |
| `landing.py` | The front page. |
| `assets/site.css`, `assets/site.js` | The style sheet and the script, copied as they are. |
