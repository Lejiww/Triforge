# Versions of the game

Triforge plays the zelda3 C, which is the USA version's code. Another version of A Link to the Past (France, Japan 1.0,
and the ones to come) differs from it in three separate ways, each kept in its own place. The game's code never asks
"which version is this?"; it asks for a behaviour or for a table.

| What differs | Where it is described | What the game reads |
|---|---|---|
| **Where everything is in the ROM** (graphics, rooms, music, text, ...) | `src/Triforge.RomData/RomLayout.cs`: one `RomLayout` per version (`Us`, `Fr`, ...) | the game's data, `zelda3_assets.dat`, made by RomData from the player's ROM |
| **What its code does** (glitches fixed or not, PAL screens, ...) | `src/Triforge.Game/ZeldaGame/Extensions/Versions/CodeDifference.cs` (the catalogue) and `CodeRevision.cs` (each version = its list of differences) | `GameCode.Has(CodeDifference.X)` |
| **The bytes its code holds** (the words its screens draw in tiles, its colours, its name-entry codes) and **its language** | `RomLayout.CodeTables` / `CodeConstants`; the dialogue's letters in `DialogueAlphabets` | `VersionTables.Words("kName", own)`, by the C table's name |

RomData writes `zelda3_assets.tables` beside the data. It holds the language, the name of the code's version
(`RomLayout.CodeRevision`) and the tables. The game reads it at start (`VersionTables.LoadBeside`), and that file
chooses the code's version (`GameCode.Use`). With no such file, the game plays the USA data with the USA code and the
C's tables, so it is byte-identical to the C.

## The code: differences, not versions

- `CodeDifference` names what a version does differently from the C (`FakeFlippers`, `PitFallVulnerable`,
  `PalFloorNames`...). Each entry says what that code does, what the C does instead, and where it is in each version
  (Japan 1.0: jpdasm's `BANK:ADDR`).
- `CodeRevision` is a version of the code, written as the list of the differences it has. A difference shared by
  several versions is written once: Japan 1.1 is Japan 1.0's list without the glitches it fixed, plus its own
  (`FlippersCheckedFirst`, `MosaicKeepsSongOnGroveAndFalls`); Japan 1.2 is 1.1's without the ones it fixed, plus
  `MirrorPortalInOverworldModuleOnly` and `GanonTorchesBeforeHisBlink`. A German version would be the French one's
  PAL screens plus its own.
- In a ported C function, a difference is the C's code with `GameCode.Has(...)` where that version takes another way.
  Only a line's worth goes there. Anything longer is a method of that class's `.Versions.cs` file
  (`Messaging.Versions.cs`, `Ancilla.Versions.cs`, ...), named for what it does. That way the C's functions stay as
  the C writes them.
- `--TF_CODEVERSION=jp10` plays another version's code on any data (tests).

## Text and numbering

- **Message numbers**: the game's code uses the USA's message numbers. A version that lacks some of the USA's
  messages lists them in `RomLayout.MissingMessages`: France lacks message 4, Japan 1.0 lacks 11 and 12. Its numbers
  are then turned into the USA's everywhere the data names a message (`Text.MessageId`).
- **Overworld 16x16 tiles**: the code names some tiles by number. A version that numbers them its own way gives
  `RomLayout.Map16Renumber`, and its data is renumbered as the USA's (`Map16Numbers`). France moved nine tiles. In
  Japan 1.0 the USA has ten more tiles.
- **A text of its own** (the Japanese kana and kanji: no dictionary, an 11x16 font, another renderer): the layout gives
  `RomLayout.OwnText`. The language's dialogue then holds that version's messages as its ROM holds them, and its
  font. Its code (`CodeDifference.JapaneseText`) reads them in place of the C's text engine.
- **The European versions' own codes** (France, Germany, the Canadian French one: commands from 0x70, the
  dictionary's words from 0x90): their dialogue keeps their messages as their ROM holds them
  (`Text.ReadRawMessages`, dialogue flags 8), and the C's engine decodes those codes
  (`DialogueAlphabets.RomEuropeanCodes`), so its text buffer holds what the ROM's holds. The mods' texts are written
  in them too (TextRegistry). Europe (English) uses the USA's codes.
- **Tables a routine reads past** (the name screen: left and right, or up and down, held together): the routine reads
  its bank as the ROM lays it out, the version's own bytes in `zelda3_assets.tables` (`RomLayout.NameFileRom`,
  `kNameFile_Rom`), since the C reads past its arrays there. The USA's data made from its ROM has a tables file too.
- **A version without the USA's song list** (Japan 1.0 chooses the overworld's music by rules): `RomLayout.OwMusicSets = 0`.

## The mods' API on every version

A mod is written once and runs on every version (the API names things, the engine finds them in the player's
version). What the API gives is checked against each version (`RomDataCheck --versions`, `--sheets`, `--credits`):

| What a mod gives | On every version |
|---|---|
| Rooms, areas, entrances, dungeons, sprites, items, sounds, songs, RAM (`Game.Memory`) | the same numbers: the port plays one game, the data is renumbered as the USA's |
| Messages | the USA's numbers; a message a version lacks is put in its place (`RomLayout.MissingMessages`) |
| Overworld 16x16 tiles | the USA's numbers (`Map16Renumber`); the version's own tiles take the places of the ones it lacks |
| Graphics sheets | the same numbers; a few hold the version's own pictures (letters, kana, title, "The End": listed in `GraphicsRegistry.SpriteSheets` / `BackgroundSheets`); a sprite of the game by name (`SpriteType.Pictures`) is drawn by that version's code |
| Sprite, main and aux tile sets | the version's own tables (`kSpriteTilesets`...), read and changed through the API |
| A mod's texts | written in the version's codes (`TextRegistry`: the European codes, the Japanese messages); the Japanese font has capitals only, no accented letters (`ExtFont`) |
| Credits written anew (`Game.Story.Credits`) | each version's letters (`RomLayout.CreditsLetters`, the tables' `kCredits_Letters`: the USA's and Europe's, the French, German and Canadian ones', the Japanese ones') and digits (`kEnding_Credits_DigitChar`); a sign the font lacks (`_`, `&`...) is drawn on tiles free in the version played (`CreditsMarks.Tiles`); the scenes' captions are where each version has its text (`EndingText.Compile`, `TextLayerMove`); the font's second half is sent to the screen's memory as the French, German, Canadian and Japanese ROMs do (`kFont_SecondHalf`: small Y and Z, full stop...); the Japanese roll has 392 lines, the others 394 (`StaffLineCount`); a line the mod does not touch keeps its place |
| Letters drawn with the game's HUD letters (`ModImage.Text`, the mods' items' names) | where a version's HUD has kana instead (`RomLayout.HudNoLatinLetters`, `kHud_NoLatinLetters`), drawn in the digits' style |
| An area's song (`Area.SetMusic` / `MusicAt`) | a version that chooses the music by rules (`OverworldMusicByRules`, the Japanese ones) answers what its rules play; once a mod gives a song, that version plays the areas' list as the others do (`IWorldRules.PlaysSongList`, the list read from the data: `$7F5B00` holds its font's offsets) |
| The language | `Game.Edition.Language`: a mod chooses its own texts by it |

## Adding a version

A version is supported when the port plays it as its ROM does: its data, and every behaviour of its code (its own
glitches, the ones it fixed, its PAL timings, its screens). Two checks make sure of it: the static one reads every
function its code changes (step 3), the dynamic one runs its ROM beside the port (step 7) and finds what the first
missed - for Japan 1.0 it found the item menu's ability box and cursor, the title's triangles, the tile type a tool
reads, and for France its PAL lines, intro, spotlight and colours.

1. **Its ROM**: add its SHA-1 to `RomVersions.All`, with its language.
2. **Its layout**: add a `RomLayout` (addresses: `tools/RomData/find_layout.py`; check with
   `RomDataCheck --versions <usa rom> <its rom>`). Give it its `CodeRevision` name. A version that numbers its 16x16
   tiles or its messages otherwise gives `Map16Renumber` / `MissingMessages`: the data is renumbered as the USA's, and
   the game reads the version's own numbers where its code uses a tile's number as a value (`kMap16ToOwnNumber`).
3. **Its code**: measure the gap with `python tools/RomData/compare_code.py <usa rom> <its rom> --list changed`.
   Read each changed function in that version's disassembly. Each real behaviour becomes a `CodeDifference`, unless
   the catalogue already has it. Port it where the C function is, then list it in its `CodeRevision`. A revision of
   a version already supported (Japan 1.1 after 1.0, a PAL version after France) is compared with it instead:
   `compare_code.py <usa rom> <its rom> --from <the version it came from>` lists what the revision changed; each
   difference of the older one is then checked at its place (fixed, as the USA has it, or kept).
   `tools/RomData/translate_layout.py <older rom> <its rom> <older layout>` makes its layout from the older one's
   (step 2; check each `CHECK` it marks, and tables of pointers whose values moved).
4. **Its tables and constants**: what its code holds differently - the screens' words and colours go into
   `RomLayout.CodeTables` (read from its ROM) under the C's name. Its timings and speeds (a PAL version retimed about
   150 of them for 50 frames a second), and any operand or small table of the code: one line each in
   `tools/RomData/code_operands.txt` (a name, the USA's address, its size), the game reading it through
   `VersionTables.Byte / Word / Bytes / Words` (the C's value the default: the USA unchanged), and
   `python -I tools/RomData/find_code_operands.py <usa rom> <its rom> --cs <Name>` finds them all in its ROM (by the
   alignment of the two ROMs and the code around each) and prints its `RomLayout.CodeOperands` array, kept in
   `src/Triforge.RomData/RomLayout.Operands.cs` (generated). `--tables` lists every table of the C that ROM holds
   otherwise, to add to the list. A value with no operand in the USA's code (a `STZ` made a `LDA #` ...) is a
   `CodeDifference`.
5. **Its language**: the dialogue's letters come from the asset tool's alphabets (`tools/RomData/gen_names.py`
   generates `DialogueAlphabets.Generated.cs`). Names in the saves are converted between versions by `NameLanguages`.
   A version with a text engine of its own (Japan 1.0) gets it ported (`RomLayout.OwnText`, a `CodeDifference`).
6. Check that the USA stays identical to the C (ZeldaDiff), then test the version in a hidden run.
7. **RomDiff** (`tools/RomDiff/README.md`): `find_version_places.py` gives its places, a class in
   `tools/RomDiff/Versions` describes it, and its original ROM runs beside the port from power-on, through
   ZeldaDiff's scripts and zelda3's 13 reference chapters. Every WRAM difference that is not one of its memory rules
   is a bug of the port, fixed by steps 2-5.

## Japan 1.0, 1.1, 1.2

See `docs/dev/todo.md` for what remains. Their differences are in `CodeRevision.Japan10`, `Japan11` and `Japan12`.
Japan 1.1 has the USA's 16x16 and 32x32 tiles (no renumbering); Japan 1.2 also fixed a room overlay as the USA has it
(data, taken from its ROM). All three run identical to their ROM under RomDiff (power-on, ZeldaDiff's scripts, the
13 chapters), but for the two places where zelda3's C differs from every ROM (`tools/RomDiff/README.md`).

## A hack as a version: Parallel Worlds

A hack that is a game of its own is one more version (`RomVersion.Hack`, language `pw`), made from the player's USA ROM and
its patch. Nothing of it is in Triforge: what its code says is written as rules, what its ROM holds is read from it.

- `RomLayout.ParallelWorlds` (addresses, `CodeTables` named `kPw_*`), `CodeRevision` with `ParallelWorldsRules`,
  `WideStatusDisplay` and `ItemMenuOf24`. Its rules are asked with `ParallelWorlds.On`, each with its address in the hack's code.
- Its saves are apart (`OwnSaves`: `saves/parallel-worlds/`), as its game files are another game's.
- Its status display and item menu: `Hud.ParallelWorlds.cs`. What places the HUD asks `Hud.StatusIsHigh`; the second screen's
  menu asks `Hud.MenuIsHigh`. The pictures a mod asks for (equipment, pendants, counters) are its own.
- What the normal map's facts are used for has its own answer here: `PwMapNames`, `PwBorders`, `ParallelWorlds.Rains`, the
  achievements left out (`GameAchievements.HoldsInParallelWorlds`), the options it always has (greyed, `OptionsAlwaysSo`).
- **Parallel Remodel** (`RomLayout.ParallelRemodel`, `CodeRevision.ParallelRemodel`, language `pr`) is the same hack made easier: the
  rules of Parallel Worlds hold (`ParallelWorlds.On`), but it was made from version 1.1: what 1.23 added is asked with
  `ParallelWorlds.Of123`, and what only Parallel Remodel has with `ParallelWorlds.Remodel`. Its own faults in
  its ROM are put right where they are read (`RomLayout.RoomSpriteSets`).
- A mod knows it by `Game.Edition.Language == "pw"` (both; `Game.Edition.Code` tells them apart: `pw`, `pr`). One for the original game stays off here (`Mod.OriginalGameOnly`; older packages:
  the list in `ModsPerVersion`, which also holds the few options of mods that start with another value here, never over a choice made).

