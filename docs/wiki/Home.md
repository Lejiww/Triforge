# Triforge documentation

Triforge plays *The Legend of Zelda: A Link to the Past* from your own copy of the game, on Windows, Linux, macOS and Android.
It is a port of the game's code with a launcher, mods, a game editor and play over the network. This documentation
has three parts: playing, creating a game with the GD Editor, and writing mods.

Triforge is a fan-made project: it has nothing to do with Nintendo, and ships nothing of the original game. You give your own
ROM, and the launcher builds the game data from it on your computer.

## Play

Start with the [Player guide](Player-Guide).

| Page | What it covers |
|---|---|
| [Installing](Installing) | The archive for each system, what each system needs, the warnings about unsigned programs. |
| [First start and your ROM](First-Start-and-Your-ROM) | What the launcher asks for, which files it accepts, what it does with your ROM. |
| [Supported game versions](Supported-Game-Versions) | The versions of the game that can be played. |
| [Parallel Worlds](Parallel-Worlds) | A whole new adventure made by fans, played from your own ROM and its authors' patch. |
| [Patches](Patches) | The game in your language, with other pictures or other maps: how to put a patch on it, step by step, and what works. |
| [Profiles](Profiles) | Separate ways of playing, each with its own mods, saves and settings. |
| [Game data](Game-Data) | The game data made from your ROMs, projects and shared games. |
| [Installing and updating mods](Installing-Mods) | The `.tfmod` file, the library, the catalogue. |
| [Game options](Game-Options) | Every option of the game, tab by tab. |
| [Controls](Controls) | Keyboard and controller. |
| [Saves and backups](Saves-and-Backups) | Game files, the launcher's copies, exporting and importing. |
| [Achievements](Achievements) | The achievements of the game and of the mods. |
| [RetroAchievements](RetroAchievements) | Playing for the achievements of retroachievements.org, on your account there. |
| [Playing together](Playing-Together) | Two to four players in one game: on one screen, or each on their own device of the same network. |
| [Playing online](Playing-Online) | Hosting and joining a game. |
| [Dedicated server](Dedicated-Server) | Running a server without a player. |
| [Translating Triforge](Translating) | The launcher and the menus in your language: one text file to fill in. |
| [Running a benchmark](Running-a-Benchmark) | How fast your device draws the game, and which settings to change. |
| [Troubleshooting](Troubleshooting) | Known problems, the logs, reporting a bug. |
| [FAQ](FAQ) | Short answers to common questions. |

## Create

The GD Editor changes the game itself, or builds a new one from an empty map, with no code. It is a
pre-alpha version, a demo that is not finished at all. Start with [The GD Editor](GD-Editor).

| Page | What it covers |
|---|---|
| [Maps](GD-Editor-Maps) | The layers, the drawing tools, tilesets, new maps. |
| [Terrain, Buildings, Generate](GD-Editor-Paint-and-Generate) | Draw a landscape, put up buildings, have a village, a dungeon or a whole world made. |
| [Rooms and dungeons](GD-Editor-Rooms) | Walls and floors, chests, puzzles, dungeons of your own, doors. |
| [Events](GD-Editor-Events) | People, chests, doors: pages, conditions, triggers, every command. |
| [The story](GD-Editor-Story) | Switches and variables, common events, a first quest. |
| [Enemies and bosses](GD-Editor-Enemies) | Enemies of your own, their pictures, moves and attacks. |
| [Items of your own](GD-Editor-Items) | Items for Link, put together from ready parts. |
| [The database](GD-Editor-Database) | The game's characters, texts, music, the title screen, your own files. |
| [Testing and sharing](GD-Editor-Testing-and-Sharing) | Test play, checking a game, sharing it as a `.tfgame`. |
| [Keys](GD-Editor-Keys) | The keyboard and the mouse. |
| [GDE MCP](GD-Editor-MCP) | Let your own AI app use the GD Editor. |

## Mod

A mod is a small C# library that changes the game through one entry point, `Game`. Start with
[Modding Triforge](Modding), then [Getting started](Getting-Started).

| Page | What it covers |
|---|---|
| [Modding Triforge](Modding) | What a mod is, and every modding guide. |
| [Publishing a mod](Publishing-a-Mod) | The `.tfmod` file and the catalogue. |
| [Compatibility and versioning](Compatibility-and-Versioning) | Which mods a game loads, what the API promises. |
| [API reference](API-Reference) | Every type and member, written from the game's libraries. |
| [Every event](Events-Index), [every enum](Enums-Index) | The API's events and its lists of names. |
