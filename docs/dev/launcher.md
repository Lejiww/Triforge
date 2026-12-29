# The launcher

Triforge's own launcher: where the player picks a profile and plays, and where mods are installed, updated and managed.
A program of its own, `src/Triforge.Launcher`, beside the game (built into its `Launcher\`): a window of the system's web
view (Photino: WebView2 on Windows, WebKit on macOS and Linux) showing an interface in HTML (`ui/`: index.html, app.css,
app.js, inside the program, served as `app://localhost/`), the work done in C# (`Model/`; `Shell/Bridge`: the page's
requests as JSON messages `{id, do, args}`, answered `{id, ok, data, error}`; the program checks every request). It
never references the engine and talks to the game only through files and the game's launch arguments.
- The window has no frame of the system: its title bar is the page's (moved through the bridge), resized by its corner.
  No context menu, no zoom, no browser keys; the developer tools only with `--DEVTOOLS`.
- **The game's options of a profile** come from the game itself, never written twice: `Triforge.exe --profile <folder>
  --settings-export <json>` gives the options menu's lines (Presentation's `SettingsExport` over `GameSettings`: tab,
  group, label, help, choices, the profile's choice, the original game's), `--settings-set TAB/key=choice...` stores
  them in the profile's settings.json. A new option of the game appears in the launcher by itself.

## Rules

- **The game always works without the launcher.** The launcher prepares, the game plays.
- **Only in the launcher**: installing, removing and updating mods, turning them on and off, profiles, a mod's banner /
  pictures / videos / tags / license, the catalogue, backups of the game files (copies, import, export), choosing the
  ROM at the first start.
- **Stays in the game**: every option (video, HD effects, audio, controls, the game files' options), each mod's
  settings (screens the mods draw), the MODS tab read-only (icon, name, settings), the achievements screen.
- **Everything is the profile's.** A profile is `Profiles\<id>\` of the game: its `Mods\` (`Mods.off\`: those turned
  off), `saves\`, `settings.json`, `backups\` and `profile.json` (name, notes, last played, options). The game plays
  one with `--profile <folder>` (`GameFolders`). Started with no profile, **the game does not play**: it opens the
  launcher, or brings forward the one already open (`Host/LauncherGate`; SDL's message box only when it is missing or cannot start). The **debug profile**
  (`Profiles\Debug`: `--debug-profile`, or `--mods`, a mod being made in Visual Studio) is automatic and never shown
  nor changed by the launcher; its mods are the game's own `Mods\` unless `--mods` names others.
- **The profiles' folder may be another one** (Settings; `launcher.json`'s `folder`, `ProfileStore.Use`), so that a cloud drive carries
  them from one computer to the other. They are copied under a name no launcher takes for a profile, then given their own, `profile.json`
  last: one without it is still coming (`ProfileStore.Coming`), not shown and never written in. This computer's own go to the removed things
  once copied. The folder not there: said on Home and Profiles, nothing made in its place. `playing.json` in the profile
  (`src/Triforge.Game/SharedProfile.cs`, built into both programs; the game is given `--shared-profile <computer>`) says which computer plays
  it - a number drawn at random, `LauncherSettings.Computer`, never its name - and, the game over, what each file of `saves\` holds: the page asks
  before playing one that is open elsewhere or whose files are not all there (`play.elsewhere`).
- The launcher's own files: the game's `LauncherData\` (`launcher.json`: the profile chosen; `deleted\`: what was
  removed or deleted, never lost by a click). At its very first start it makes "My game" from what the game's
  folder held before profiles (`saves\`, `Mods\`, `settings.json`, copied).
- Tests: `tools/run-hidden.ps1` and `live.sh` play the test copy itself as the profile (`--profile <copy>`);
  `--no-profile` shows the game started alone. The launcher: `bash tools/launcher-shots.sh [--game=<copy>]
  [--size=W,H] [--catalog=<file>] [--news=<file>] [--allow-local] OUT page...` (its HTML in a hidden Chrome, made
  still - no opening picture, no animation -, with a copy's real state and what the program would answer about the
  mods, the catalogue and the news, `--TF_STATE`; `--keep` only prepares `local/launcher-ui/index.html`, for a tool
  that drives the page; the real window does not draw on the hidden desktop: the owner looks at it),
  `--TF_SELFTEST=<log>` (every profile button's work and the options through the game, then the news, the catalogue
  and the mods' protections - `Shell/SelfTestCatalog`: a catalogue read from a file, its packages served by the
  program itself on 127.0.0.1, never the internet; `--TF_TFMOD=<.tfmod>` a real mod, `--TF_TFMOD2` a newer version of
  it for the updates -, on a copy given by `--GAME`: never the owner's), `--TF_BRIDGETEST=<log>` (the page's first report through the real bridge); the real page, hidden: `--DEVPORT=<port>` then
  `node tools/launcher-cdp.mjs <port> "<js>" [shot.png]` (evaluate, click, picture of the system's web view).
- **The crash report** (`Model/CrashReports`): the game that stops on an error writes `crash-report.txt` in the profile
  (`src/Triforge/Host/CrashReport.cs`: the version, the system, the graphics card, the mods, the error, the log's last
  lines; the user's folder shown as `~`); the launcher tells the player once - when the game ends, or at its next
  start if it was closed - with the text to copy. A game stopped by the system with no report (its exit code): a
  shorter one is made here. Tests: the game's `--TF_CRASH=start` or `--TF_CRASH=<frame>`.
- **The speed test** (`src/Triforge/Host/SpeedTest`, options, SYSTEM): `SpeedTest` plays a game that is not the player's
  (`ZeldaRtl.ForeignGame`) in three places full of enemies and shots, each from the same state for each set of options (`SettingsStore.Try`: never written), then puts the
  player's game back. What fills them is `SpeedTest.Crowd` and `Strike`, by the test's own dice, so every run is the same game. `DeviceInfo` is all that is told of the device. `--TF_SPEEDTEST=<frame>` runs it from that frame of the game (60 or more), `--TF_SPEEDTEST=<frame>,balanced` as if Balanced were too slow on a device with little memory; its results are
  in the log and in `speed-test.json`.
- **The benchmarks** (`src/Triforge/Host/Benchmark`, options, SYSTEM): Triforge's default one, how they work and their tests are in `docs/dev/benchmarks.md`.
- **The bug log** (`src/Triforge/Host/BugLog`, off with the option **Bug log**): `bug-log.jsonl` in the profile, the whole
  session (`BugLog`: its lines), only ever added to, on a thread of its own (`SessionFile`); a new file is begun at 32 MB.
  `MemoryChanges` tells what each frame changed, by the names of `MemoryNames.g.cs` (made by
  `tools/scripts/gen_memory_names.py`: run it again when `Variables*.cs` changes). A bug is marked while playing (`BugLog.MarkNow`)
  and reported when the game closes (`ReportBug`): a text to read at once (`ReportText`) and the replay around that frame.
- **Its replay**: `bug-log.tfreplay` beside it (`SessionReplay`), every frame's buttons and a state of the game every 30
  seconds; a report holds 2 minutes before the moment and 30 seconds after it (`ReplayRecording.Cut`). The format is `ReplayFile`'s (Triforge.Engine),
  the same as `Game.Replay`'s files: version 2, version 1 is still read. The states are packed, then encrypted (AES-GCM) with a key made from
  `kLinkGraphics` of the game data file: they open with any official version of the game, and hold nothing readable without one.
  `BugReport` opens a file (options, SYSTEM, Debug menu, or `--bug-log <file>`), `ReplayPlayer` plays it and `ReplayControls` is
  its screen. Another build or other mods are only told of there; `Game.Replay.Play` still refuses them (races). Tests:
  `--TF_BUGTELL` the first-time pop-up in a `TF_SHOT` run; `--TF_BUGLOG=<seconds before the end>[,play][,fast]` skips the question; `zelda_debug.log` says whether every second was the same.
  `--TF_REPLAYLOG=<folder>` with it plays a file unattended and writes what the code did (`ReplayLog`), for
  `tools/scripts/compare_replays.py`. How to fix a bug with a report: `docs/wiki/Bug-Reports-and-Replays.md`.
- **The title screen filmed behind the page** gives way to the player: Play stops it (`GameInstall.StopFilming`), one game
  runs at a time in a folder.
- The page is given whole to the web view (`LoadRawString`: index.html with app.css and app.js in it, all inside the
  program); its logo and font come through the bridge (`asset`), mods' pictures inline in the state. WebView2 never
  follows a custom scheme's address for the page itself (`app://` stays about:blank): no such address is used.
- The look is the "Starlight" design (the game's HD screens: starry night, gold, Inter); the mockups are the reference.

## Steps

1. **Foundations** (done) — the game's `--profile <folder>`; the launcher's project, window, theme and menu; the pages
   in place; Play starts the game with the chosen profile; pictures of the launcher without showing it
   (now `tools/launcher-shots.sh`). The interface moved from Avalonia to HTML (the mockups' look, at once).
2. **Profiles** (done) — the Profiles page (cards, new, import), a profile's page: Play, rename, notes, its mods as a
   table (turn off / on, its log, remove), its game files (names, hearts, time played), backups (made before each
   game; make, bring back, export, import), duplicate / share / open the folder /
   delete. The mod table's "update" and "page" come with step 3, a profile's picture with step 5; the load order
   is the game's (a mod after those it needs).
3. **Mods** (done) — the library (`LauncherData\library\`: one .tfmod a mod, its last version; at its first use, the
   profiles' .tfmod go into it), **My mods** (the library's and the profiles' mods: search, filters, the profiles
   having each, Install…), **a mod's page** (banner, icon, tags, description, pictures, its versions' notes, about:
   version, API, license, what it needs, size, website), **the install question** (which profiles; those having it
   ticked and grey, an older version shown as its update; or a new profile named after it), adding .tfmod (the
   system's file picker, or dropped on the window: sent in pieces through the bridge), a profile's table: update
   and page. **Installing is the game's** (`Triforge.exe --profile <folder> --install-mods`: the profile's .tfmod
   installed now, every file checked, a mod's settings kept on an update): the launcher only puts the .tfmod in the
   profile's Mods\, and moves it with its mod when turned off or removed (left there, the game installs it again).
   A mod a mod needs comes too when the library has it.
4. **Home** (done) — **the start screen** (the logo over the whole window, a loading bar and what is being read; it goes
   once the page's pictures are decoded and its clips can play, never before 1.4 s: no empty frame shows), the
   profile picker and Play, Continue, every profile listed (each one's own game files, achievements and saves are in
   its page, never on the home page),
   **the news** (below: "The news and the version announced").
5. **A profile's picture, clips** (done) — the game takes one short clip of the player's own game (Host/Moments: after 5 to 15
   minutes of play, drawn at random so that players' clips differ, when a scene has shown steadily - water, a room lit by torches, outdoors, the Dark World, the world map -, 10 s at 20
   pictures a second, 480 wide; saves\moments\<scene>.tfclip, a zip of clip.json and JPEG; a profile that has a clip
   is never filmed again; never in a menu, a fade, turbo or the tests unless --TF_PREVIEWS). The game must not slow down
   for it: the graphics card makes the pictures small and they are read back a few pictures later (Host/PictureGrab),
   encoded and written on other threads (Host/ImageFiles). Never read the window back while the game is played
   (GetBackBufferData: 20 to 30 ms at 3440x1440). The launcher plays the clip on a canvas: behind Play,
   behind a profile's top; a still on its cards; the picture chosen in its page (profile.json's cover). Nothing of the
   game is shipped: only the player's own pictures, on their computer.
6. **Achievements** (done) — the game writes the achievements it knows (its own set and the loaded mods') to
   the profile's saves\achievements.json as it runs and as it closes; the launcher crosses it with each game file's
   unlocks: a profile's Achievements tab (by source, earned / to earn, the clean ★, the secrets as ???). There is no
   Saves page: it only repeated what each profile's page shows (its game files, its copies, "Back up").
   **A profile's game options** (done): in each profile's page, its "Game options" tab (never in the launcher's own
   Settings), tabs and groups as in the game, its help, the original game's choice, "back to the original game's" per
   tab; the game got a Volume, a sound quality and the controller's stick (moves Link, dead zone) at the same time.
   **The launcher's Settings** (done; LauncherData\settings.json): while the game runs (step aside and come back, stay
   open, close; on a Steam Deck stepping aside is closing: with a window of the launcher's still there the controller can stay
   the desktop's, typing Escape and Enter in the game, so the game opens the launcher again as it ends: `--launcher-after`; none of this
   for a profile started with `--play=<profile>`, from Steam or a shortcut: no window of the launcher at all, `Model/DirectStart.cs`), a copy
   before each game and how many kept, the page it opens on, reduce motion, its folders (the
   game, the profiles, the deleted things: open, empty), its version; its window's place and size kept.
7. **The game's side** (done) — the MODS tab only shows the mods (each line's help: managing them is the launcher's).
   **The game data** (done): each profile plays a game data (profile.json's `rom`: the SHA-1 of the ROM it was made
   from), so profiles may play different versions of the game. The **Game data** page lists them as a table (name -
   the player's own, shown where one is chosen -, version, language, the profiles playing it, added, size; rename,
   remove: to the deleted things), "+ Add game data" (a ROM chosen or dropped; the same ROM again says it is there).
   Play: with no data, the ROM dialog (the launcher's own, in its look; what is wrong said inside it); with one, it is
   used; with several, **the start menu** ("Which game?", the profile's last one chosen first; arrows, Enter,
   double click). A profile's page shows its data (its stats, "This profile" > Game data, Change...); the home's
   line under Play names it when there are several. A ROM is read once for every profile: `LauncherData\roms\<SHA-1>\` keeps the
   player's file (rom.sfc), which version it is (rom.json) and the game's data made from it (zelda3_assets.dat, by
   `Triforge.RomData`: the zelda3 asset tool in C#, byte for byte its file; made again from rom.sfc when
   `GameDataBuilder.Version` changes). The game is started with `--assets <that file>` (without it, as for the debug
   profile and the tests, it reads its own Assets\zelda3_assets.dat). Every official version makes its data (USA, Europe,
   France, Germany, Canada, Japan 1.0, 1.1, 1.2: a `RomLayout` each); any other ROM is named to the player and refused. Another version: its `RomLayout` (every address
   the extraction reads, the work unchanged; `tools/RomData/find_layout.py` proposes them, `RomDataCheck --versions`
   checks them); other languages' dialogue can already be added from their ROMs (`GameDataBuilder.Build(rom,
   dialogueRoms)`, the tool's --languages). **France**: its data is the same game (121 of the 165 assets identical to
   the USA's), its colours the PAL ones, its dialogue French (the messages renumbered as the USA's, the game choosing
   the data's own language, the mods' texts in its letters and codes: DialogueAlphabets). Its 16x16 tiles are renumbered
   as the USA's (nine moved: `Map16Numbers`; the code names some), its 32x32 tiles are its own (2221 groups), its
   screens' text layer (0x7800) brought to the USA's (0x6000), and the tables its code holds its own way are written
   beside its data (`zelda3_assets.tables`, the game's `VersionTables`: the HUD's and the item menu's words, the file
   select, copy, erase and name screens with their PAL name grid, the intro's pictures, its colours; the ITEM / DO
   labels it does not draw; its dungeon floor indicator - RC, 1e, -1 - and its dungeon map's label and floors, its name filter for
   [Name]); its timings (PAL, 50 Hz) and its messages' numbers stay the USA's. A game file's name is the font's tiles of the
   version that wrote it: the profile's saves\names.lang notes that version and the name's letters, and the file
   select writes the name again in the tiles of the version played (`NameLanguages`; files never noted: the USA's). Found with
   `tools/RomData/find_code_tables.py` (the C's tables that differ), `find_code_refs.py`, `find_tables_best.py`. Tests: `--TF_SELFTEST` with `--TF_ROM=<rom>`.
8. **Catalogue** (done) — the **Browse** page: the mods their authors published, searched and filtered by tag, each
   with its page, its versions, installed in a click (below: "The catalogue").
9. **Packaging** (done; publishing is for the release) — the launcher and the game together for Windows, macOS and
   Linux: `bash tools/package-release.sh <version>` (docs/dev/release.md); the mods that come with Triforge
   (`IncludedMods\`) go into the library at the first start (`Library.AddIncluded`).

## The news and the version announced
One file, `news.json`: `{ "latest": { "version", "date", "url", "notes" }, "items": [ { "date", "kind", "title",
"text", "link", "lead", "new", "better", "fixed", "thanks" } ] }`. `lead` is one sentence; `new`, `better` and `fixed` are
lists of short sentences, `thanks` one sentence: Home shows them as lists, the newest open, the others folded (a click, A
on a controller). `text` says the same in one paragraph, for the launchers up to 1.0.4, which know only it: always both. Its home is the repository `Lejiww/Triforge-news` (branch main, read at
`raw.githubusercontent.com`; what goes there is kept in `local/catalog/Triforge-news`, with a README on publishing an
item and announcing a version). `Model/News` reads, in this order, the copy inside the program
(`src/Triforge.Launcher/news.json`), the copy kept from the last time (`LauncherData\news.json`) and the online one
(4 s at most); a copy read later wins unless its newest date is older, so a correction published on the same day
shows. `--NEWS=<address or file>` reads another one (not kept).
- **A newer version**: when `latest.version` is above the launcher's own (`News.OwnVersion`), Home and Settings ›
  About say "Triforge X is available" with a button that opens `latest.url` in the browser (http or https only).
  Nothing is downloaded by the launcher.
- Settings › About: the version, the guides (the wiki), the project page, and the license files found beside the game
  (`LICENSE.txt`, `THIRD-PARTY-NOTICES.txt`: opened as text files; a button only when the file is there).
- The addresses the launcher opens or reads are in `Model/Links`.

## Triforge updated by the launcher
`Model/ProgramUpdate`. When the news announce a newer version, the launcher offers it once at its start, then keeps an
Update button on Home and in Settings. What Update does:
1. the file this copy came from (`Triforge-<version>-` then `win-x64-setup.exe`, `win-x64.zip`, `linux-x64.tar.gz`,
   `linux-x64.AppImage`, `osx-arm64.tar.gz`, `android.apk`...) downloaded from the GitHub release `v<version>` into
   `LauncherData\update`, its SHA-256 checked against that release's `SHA256SUMS.txt`;
2. the new launcher started once with `--VERSION`: it must say that version, else nothing is changed;
3. put in place: Windows' setup run silent in the same folder (`/RELAUNCH=1` opens the launcher again: `setup.iss`); the
   archives' files and folders moved in, those before moved to `LauncherData\update\old` (all go back when one fails; the
   player's names - Profiles, saves, Mods, LauncherData, Assets, settings.json - are refused in a package); the AppImage's
   one file changed (its path comes from AppRun, `--APPIMAGE`); Android: the system's installer, which asks the player;
4. the new launcher started with `--UPDATED=<process>`: it waits for the one before to close, removes what is left, says so.

A copy that cannot do it only has "See what is new": a Flatpak, a folder that cannot be written to, a build of the
repository, a launcher with `--GAME`. **So a release's file names, its `SHA256SUMS.txt`, the folder `Triforge` in the
archives and `--VERSION` never change**: the versions already out rely on them. Published in this order: the release
first, the news after (the news are what offers it).
Tests: `--TF_SELFTEST` (the moves, the way back); for real, a package and a newer one served by this computer:
`--NEWS=http://127.0.0.1:8765/news.json --RELEASES=http://127.0.0.1:8765/ --ALLOW_LOCAL` (then `v<version>/<file>`).

## The catalogue
The repository `Lejiww/Triforge-mods` (what goes there is kept in `local/catalog/Triforge-mods`) keeps the mods
themselves. An author's pull request adds only a `.tfmod` to `incoming/`; `tools/validate.py` (the main branch's copy,
`validate.yml`, read rights only) checks it as data: only .tfmod files added in incoming/, the package's mod.json
(id, version, api, name, author, description, license, dependencies, tags), the files it lists with their SHA-256 and
no other, its pictures (PNG/JPEG/WebP/GIF, 4 MB), 95 MB at most, no ROM nor game data, id not reserved and owned by
the account proposing it (the first to publish an id owns it), version not published. After the merge `publish.yml`
runs `tools/publish.py`: each package becomes a release of the repository (tag `<Id>-<version>`: the .tfmod and its
pictures), `mods/<Id>.json` gets the version (url, sha256, size, api, dependencies, date, changes) and the mod's
name, author, owner, description, license, website, tags and picture addresses from its newest version; then
`build_index.py` makes `index.json` (`{ "format": 1, "updated", "mods": [...] }`). Nothing is written by hand.
- `Model/Catalog` reads `index.json` (`Links.Catalog`; `--CATALOG=<address or file>` another one), 6 s at most, not
  more often than every 5 minutes unless asked (Refresh), and keeps it in `LauncherData\catalog.json`: with no
  internet the last list is shown and said to be so; nothing ever read: "The catalogue could not be reached", with
  what still works. An entry that is not well formed is left out (id, version numbers, an address that is not https,
  a SHA-256 that is not one); a `format` above the launcher's: "made for a newer Triforge".
- **Installing** (`Catalog.Fetch`): the file is downloaded into `LauncherData\downloads` (https only; 200 MB at most
  and never more than the index says; given up after 30 s of silence; its progress told to the page), its SHA-256
  compared with the index's, the `id` and `version` of its mod.json too, and only then put in the library. The mods
  it needs (`Catalog.Plan`: from the catalogue, those the library lacks) are listed and asked about once, then
  downloaded the same way. Putting it in a profile stays the game's work (`--install-mods`).
- **Versions**: the library keeps one version a mod, except a version asked by its number (a mod's Versions tab),
  kept beside the others; the profile it goes into stays at it (profile.json's `kept`): no update offered, "Update
  all" leaves it - what a multiplayer game on an older version needs.
- **Updates**: a profile's mod has an update when the library or the catalogue holds a newer version this game can
  load; its Update button, the profile's "Update all" and My mods' "Updates" filter use it.
- **Pictures** of the catalogue are read by the program (`Catalog.Picture`: https, 4 MB, a real PNG / JPEG / GIF /
  WebP by its first bytes, kept in `LauncherData\catalog-pictures`) and given to the page as data: the page itself
  never reaches the internet.
- **Compatibility** (`GameApi`): the game's modding API is the version of `Triforge.Api.dll` beside it (its assembly
  version; 1.x means "not said": no warning). A mod loads when its `api` has the same major number and a minor not
  above the game's. Shown wherever a mod is: Browse, My mods, a mod's page and each of its versions, a profile's
  Mods tab ("X was made for another version of Triforge and will not load"). `GameApi.Wants` says what one that does not load
  waits for: `triforge` (a newer one) or `author`. Such a version is never downloaded nor installed (`ModsBridge.Refuse`), and a
  .tfmod given by hand is not added: the page offers Triforge's update (`askTriforge`), or says that the author's is needed.
- **Going on after Triforge's update**: what was being installed is kept in `settings.json` (`next`; a .tfmod given by hand in
  `LauncherData\waiting`) and taken up once by a newer launcher (`ModsBridge.KeepForNewer`, `Next`), within a day.
- **Before Play** (`ModsBridge.BeforePlay`, `beforePlay` in the page): the catalogue read again if it was not lately (2.5 s at
  most), then the mods that will not load and those with an update. In `profile.json`, `skipped`: the versions not to ask about;
  `without`: the mods that do not load the player plays without, at which `--play` (`DirectStart`) no longer stops.

## What protects the player
- **Where a mod comes from** is always said, never more: "From the catalogue" (its file is, byte for byte, one the
  index lists), "Comes with Triforge", "Added by you". No "verified", no "safe": the catalogue checks that the file is
  the author's, not what its code does, and its pages say so.
- **A .tfmod added by hand** (picked or dropped) that the catalogue does not list is asked about once: "This mod does
  not come from the catalogue. A mod is a program: only add mods from people you trust." (`ModsBridge.Offer` /
  `Confirm`; the files accepted are remembered by their SHA-256 in `LauncherData\trusted.txt`).
- **A shared profile** is opened first (`ProfileStore.Inspect`): its mods are listed, those not from the catalogue
  marked (a mod counts as the catalogue's only when its .tfmod is one the index lists and its installed files are that
  package's), and nothing is made before the player agrees. Its files are counted as they are written (20 000 files,
  2 GB), none outside the profile, and a failed import leaves no folder.
- **Installing**: `Library.InstallInto` puts the previous .tfmod aside and brings it back when the game refuses the new
  one (the refused one removed); the game's answer is read whole (`ERROR <file>: why` lines, its exit code: 0, or 1
  with those lines; anything else is a failure said as such), within 60 s, and kept in `LauncherData\install.log`.
- **What a package says is not trusted**: mod.json is read up to 1 MB (bytes counted, not the size the zip claims), a
  picture up to 8 MB; `ModInfo.Picture` only reads a picture (by its extension and its first bytes) inside the mod's
  own folder or package, whatever path mod.json gives.
- **The bridge** (`Shell/Bridge`): a request that cannot be read or that fails in an unexpected way is still answered
  ("Something went wrong. Nothing was changed.", the detail in `LauncherData\launcher-error.log`), so no button stays
  waiting. `rom.add`, `rom.recognise` and `data.addShared` only take a file the player picked in the system's dialog
  during this session, of a sensible size and extension; a dropped file is refused past 200 MB.

## A hack given as a patch

Parallel Worlds and Parallel Remodel are added like a ROM: its `.ips` or `.ups`, or the `.zip` it is downloaded in, put on the USA ROM the player added
before (`GameData`), or its ROM already patched. The result is known by its SHA-1, any other is refused with what to do.
A profile can play them all: `Profile` counts the saves of the game it plays, the copies (`Backups`) hold them all.

## The controller

`ui/pad.js` (computers; a phone gives its page a controller as keys, `Assets.Page(phone: true)` leaves it out): the cross or the
left stick moves the ring to the nearest control, the right button presses, the bottom one goes back, the shoulders turn the
menu's pages or a dialog's tabs, the right stick scrolls. A field opens a keyboard on the screen; a bar is one control, moved by
left and right; a list opens on a press, up and down go round in it. The buttons are named as the controller names them (Xbox, PlayStation, Nintendo) in a line at
the foot of the page. It listens only while the launcher has the focus and no game it started is being played (the state's
`playing`: what a system says of the focus is not enough), once every button is released.
The rule for every page added: **what can be clicked can be reached with the cross, then pressed; what the controller does, the
mouse does too.** The system's own file window (choosing the ROM) is not the launcher's: it needs the mouse or the keyboard.

## Files opened with Triforge

A file given to the launcher ("Open with", its icon, a drop on its window; on Android "Open with" and "Share", `OpenActivity`):

- a **.tfmod** is offered as one added by hand (My mods);
- **the game's own ROM** is added to the game data (a profile keeps the one it plays);
- **anything else is for a mod**: `Mod.Opens` says which kinds (`opens` in the package's mod.json). The page asks which profile
  (only those with a mod turned on that opens it), leaves the file in that profile's `Opened\` (`Model/OpenedFiles`; written as
  `.part`, then renamed) and plays it. The game empties that folder every second (`Input/GivenFiles`): a file given while it runs
  is there at once (`Game.Events.Program.FileGiven`). 64 MB at most.
- **One launcher**: it holds `LauncherData\launcher.lock`; a second start with files leaves their names in `LauncherData\asked\`
  for the first one, brings it forward and ends. With no file, a second launcher opens as before.
- **Said to the systems**: the Windows setup lists Triforge under "Open with" for these kinds, without taking them from another
  program (only .tfmod opens with it); the Flatpak knows .tfmod, .aplttp and .aplttpbeta; macOS: the drop on the window only (its "Open with"
  goes through events the window library does not give).
- Tests: `--TF_SELFTEST` (given, two launchers), and a file as the launcher's argument with `--DEVPORT` for the real page.

## The languages
The launcher and the texts Triforge adds to the game in the player's language: one file per language, `src/Triforge/Languages/<code>.po`
(the translators' usual format: the English, then theirs; `X-Name`, the language's name as its speakers write it), delivered with the game
in `Languages/`. The players make them (wiki, `Translating.md`); a text not translated shows in English. Not in it: the game's own dialogues,
the mods' texts, the GD Editor, the news, the logs and what the team reads in a bug report.
- **`python tools/texts.py`** (the game built before) gathers the texts and writes `Triforge.pot`, then brings each language's file up to
  date: what is new is added empty, what is gone taken away. It says what each one misses and refuses a text whose `{0}` are not the
  English one's. `--check` writes nothing and stops when `Triforge.pot` is not up to date: `release-push.sh` runs it.
- **A new sentence**: in the page, `txt(...)` or `T(...)` around one that holds a name or a number (each `${...}` is a hole `{0}`),
  `esc(...)` for what others wrote (a mod's name, a profile's: never translated); `plural(n, 'mod')` for a number of things. In C#,
  `Language.Say("...")` where it is shown; in the game, an `EngineTexts` line. Then `tools/texts.py`.
- The page is translated as it is drawn (`Lang` in `ui/app.js`: a watcher over the texts and names that appear), so its code stays in English.
- The language: the player's choice (Settings, Language; `LauncherSettings.Language`), else the system's when there is a file for it
  ("pt-BR", else "pt", else another "pt-..."). A `.po` dropped on the window is kept in `LauncherData/Languages` and chosen: it goes
  before the delivered one of the same code. The game is given the file (`--language`); its fonts have Europe's Latin letters
  and Cyrillic (`Content/Fonts/*.spritefont`). Fraunces, the titles' font, has no Cyrillic: a language written with it
  has its titles in Vollkorn (`UiTheme.Load`; in the page, its Cyrillic letters alone, `cyrillicTitles` in `ui/app.js`).
  A language written with Chinese characters has fonts of its own, loaded for it alone (`HanText`, `HanTitle`, `HanMapNames`): the Latin
  letters of ours and Noto's characters at our fonts' measures, those the translations use and, for the text, the 3,755 most common
  ones. `python tools/han_fonts.py` makes them again when a translation brings a new one (`tools/texts.py` says so); `UiLetters` cuts
  the lines between the characters. No other alphabet yet. In the page, the system's own fonts.
- Tests: `SelfTestLanguage`; `bash tools/launcher-shots.sh --language=FILE.po ...` for the pictures.

## Accessibility
The page has its landmarks (the menu, the page), tabs with their roles and the arrow keys, every action a real
button, dialogs announced as such (the keyboard kept inside, Escape, the focus given back to what opened them), a
visible focus ring everywhere, a live region for the short messages, and "Reduce motion" (also taken from the
system's own setting). Checked on the still pages at 1024 x 700 and 1920 x 1080 with axe-core (no finding) and by
keyboard.

## Tools (docs/dev/editor.md)
The menu's **Tools** page presents the GD Editor (what it is, in plain words) and lists the player's projects.
Each works on a whole game data: New game data (a whole copy of another, `GameData.CreateFrom`: `edited`, `base`, an
id of its own, never made again from a ROM) or Change a game data; then the launcher opens the editor on it
(`GameInstall.OpenEditor`: `--launcher --assets --name --id`). Played as any other game data, with the profile's mods.
**A shared game** (the GD Editor's More › Share my game: a `.tfgame`, Triforge.RomData's `SharedGame`): only what its
author made - the data's differences from the data their ROM makes, asset by asset (bytes copied from the ROM's data,
the author's own bytes), and the project's files. Game data › **Add a shared game...** (and the profile's data menu):
`GameData.AddShared` finds the ROM it names among the player's (else says which version to add), makes its data,
rebuilds the author's game data byte for byte (each asset checked by its hash: made another way, refused) into a new
game data (`edited`, `base` the ROM), then offers to play it in the profile shown. Tested by `--TF_SELFTEST`.
New project offers three kinds: an empty game, the real game, and **An example** (`GameData.CreateExample`: the GD
Editor's example project, its files embedded from src/Triforge.Launcher/Example).
