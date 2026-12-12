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
  one with `--profile <folder>` (`GameFolders`). Started with no profile, **the game does not play**: it says to go
  through the launcher (`Host/LauncherGate`, SDL's message box, with "Open the launcher"). The **debug profile**
  (`Profiles\Debug`: `--debug-profile`, or `--mods`, a mod being made in Visual Studio) is automatic and never shown
  nor changed by the launcher; its mods are the game's own `Mods\` unless `--mods` names others.
- The launcher's own files: the game's `LauncherData\` (`launcher.json`: the profile chosen; `deleted\`: what was
  removed or deleted, never lost by a click). At its very first start it makes "My game" from what the game's
  folder held before profiles (`saves\`, `Mods\`, `settings.json`, copied).
- Tests: `tools/run-hidden.ps1` and `live.sh` play the test copy itself as the profile (`--profile <copy>`);
  `--no-profile` shows the game started alone. The launcher: `bash tools/launcher-shots.sh OUT page...` (its HTML in a
  hidden Chrome with a copy's real state, `--TF_STATE`; the real window does not draw on the hidden desktop: the owner
  looks at it), `--TF_SELFTEST=<log>` (every profile button's work and the options through the game, on a copy given by
  `--GAME`: never the owner's), `--TF_BRIDGETEST=<log>` (the page's first report through the real bridge); the real page, hidden: `--DEVPORT=<port>` then
  `node tools/launcher-cdp.mjs <port> "<js>" [shot.png]` (evaluate, click, picture of the system's web view).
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
   **the news** (`src/Triforge.Launcher/news.json`: inside the program, and the repository's copy online when it can be
   read, kept in LauncherData
ews.json; the newest shown; an item may have a link).
5. **A profile's picture, clips** (done) — the game takes short clips of the player's own game (Host/Moments: when a
   scene has shown steadily - water, a room lit by torches, outdoors, the Dark World, the world map -, 3 s at 20
   pictures a second, 480 wide, encoded two a frame so the game never stops; saves\moments\<scene>.tfclip, a zip of
   clip.json and JPEG; one a scene, again after a day, none more often than every 5 minutes, never in a menu, a fade,
   turbo or the tests unless --TF_PREVIEWS). The launcher plays them back and forth on a canvas (no seam): behind Play,
   behind a profile's top; a still on its cards; the picture chosen in its page (profile.json's cover). Nothing of the
   game is shipped: only the player's own pictures, on their computer.
6. **Achievements, Saves** (done) — the game writes the achievements it knows (its own set and the loaded mods') to
   the profile's saves\achievements.json as it runs and as it closes; the launcher crosses it with each game file's
   unlocks: a profile's Achievements tab (by source, earned / to earn, the clean ★, the secrets as ???), Saves (every
   profile's game files and copies, each block headed by its profile).
   **A profile's game options** (done): in each profile's page, its "Game options" tab (never in the launcher's own
   Settings), tabs and groups as in the game, its help, the original game's choice, "back to the original game's" per
   tab; the game got a Volume, a sound quality and the controller's stick (moves Link, dead zone) at the same time.
   **The launcher's Settings** (done; LauncherData\settings.json): while the game runs (step aside and come back, stay
   open, close), a copy before each game and how many kept, the page it opens on, reduce motion, its folders (the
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
   profile and the tests, it reads its own Assets\zelda3_assets.dat). The USA and France versions make their data; the
   others are recognised (`RomVersions`) and named to the player. Another version: its `RomLayout` (every address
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
8. **Catalogue** (for the release) — browsing and installing from an online list (hosting and moderation: with a team).
9. **Packaging** (done; publishing is for the release) — the launcher and the game together for Windows, macOS and
   Linux: `bash tools/package-release.sh <version>` (docs/dev/release.md); the mods that come with Triforge
   (`IncludedMods\`) go into the library at the first start (`Library.AddIncluded`).

## Tools (docs/dev/editor.md)
The menu's **Tools** page lists the tools that change the game itself (the Map Editor; the others marked "Later").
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
