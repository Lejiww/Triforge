# FAQ

## The game

### Does Triforge include the game?

No. Triforge ships nothing of the original game: no ROM, and no data made from one.

### Why do I need a ROM?

Because Triforge holds none of the game's maps, graphics, music or texts. You give your own ROM of *A Link to the
Past*, and the launcher builds the game data from it on your computer. See
[First start and your ROM](First-Start-and-Your-ROM).

### Which versions of the game can I use?

Eight official versions, unmodified: USA, Europe, France, Germany, Canada (French), Japan 1.0, Japan 1.1 and
Japan 1.2. The list, with each ROM's SHA-1, is in [Supported game versions](Supported-Game-Versions).

### Can I play a ROM hack?

One: [Parallel Worlds](Parallel-Worlds), version 1.23, or its easier form, Parallel Remodel 1.1, from your own USA ROM and its authors' patch. Triforge does not play others: a
hack changes the game's own program, so each one has to be brought to Triforge by hand.

### Is Triforge an emulator?

No. An emulator imitates the console and runs the ROM's program on it. Triforge is a port: the game's own code,
rewritten in C# from zelda3, a reimplementation of the game in C. The ROM is used only to make the game data.

### Is it identical to the original?

Its rules are. The port was run beside zelda3 on recorded games: with no mod and the options of the GAME FILE tab off, the
game's memory is the same at every frame. The picture can differ: the world map is drawn anew at first (**World map**,
**Original** gives the Super Nintendo's back), and the HD effects are yours to turn on. What mods add exists only for them.

### Is Triforge affiliated with Nintendo?

No. Triforge is a fan-made project. It is not made, approved, sponsored or supported by Nintendo, and holds no file and no asset
of theirs.

### Can someone give me a ROM?

No. Never ask for one, nor post one: such messages are deleted. Use your own copy of the game.

## Triforge itself

### Is it free? What is its license?

Triforge's own code is under the MIT License: `LICENSE.txt` in the Triforge folder. `THIRD-PARTY-NOTICES.txt` lists
the work Triforge is built on, zelda3 among it, and its licenses.

### Which systems does it run on?

Windows 10 and 11, Linux (x64), SteamOS, macOS 14 or later (Intel and Apple silicon) and Android 8 or later. See [Installing](Installing).

### Do I have to install anything else?

No .NET runtime. The launcher's window uses the system's web view: WebView2 on Windows, WebKitGTK
(`libwebkit2gtk-4.1`) on Linux; the AppImage and the Flatpak bring their own. See [Installing](Installing#which-file).

### Does it need an internet connection?

Not to play alone. The launcher uses the internet for two things, and works without it:

- the news on its Home page; without a connection it shows the news it last read;
- the mod catalogue of its Browse page (see [The catalogue](Installing-Mods#the-catalogue-browse)).

A link in the news or on a mod's page opens in your web browser, only when you click it.

Playing with others needs a network connection between the players: see [Playing online](Playing-Online).

### Where are my files?

All in one place, the Triforge folder. Where it is depends on your system: see
[Where your files are](Installing#where-your-files-are).

| Path | What it holds |
|---|---|
| `Profiles\<id>\` | One profile: its `Mods\`, its `saves\`, its `settings.json`, its `backups\`. |
| `Profiles\<id>\saves\` | The profile's three game files and what goes with them. |
| `LauncherData\library\` | The `.tfmod` files of My mods. |
| `LauncherData\roms\` | Your ROMs and the game data made from them, one folder each. |
| `LauncherData\deleted\` | What was removed in the launcher, until it is deleted for good. |
| `LauncherData\settings.json` | The launcher's own settings. |

To move them to another disk or computer, see [Moving Triforge](Installing#moving-triforge).

## Playing

### Can I play with a controller?

Yes. The game reads the keyboard and controllers. The default keys and buttons, and how to change them, are in
[Controls](Controls).

### What is a profile?

A separate way of playing, with its own mods, its own three game files, its own settings and its own backups. See
[Profiles](Profiles).

### Can I keep several versions of the game?

Yes. Each ROM you add makes one game data, and each profile chooses the one it plays. See [Game data](Game-Data).

### Can I lose my saves by changing mods or versions?

A profile's game files are copied before each game, when **Back up before each game** is on in the launcher's
Settings; it is on at first, and the last 20 copies are kept for each profile. A copy can be brought back from the
profile's page. See [Saves and backups](Saves-and-Backups).

## Mods and making games

### Are mods safe?

A mod is a program that runs on your computer with the game. The launcher checks that
a mod's files are the ones its author packed; it does not judge what the mod does. Since 28 December 2026,
a mod enters the catalogue only once its source code, open on GitHub, was read and compared with its package. This is no
promise that it has no fault: install mods from authors you trust.

### Does a mod work on every version of the game?

Yes. A mod is written once and runs on every playable version.

### Why is a mod refused?

Most often because it was made for another version of Triforge's modding API, because its file is damaged, or
because a mod it needs is missing. See [Troubleshooting](Troubleshooting#mods).

### Do players need the same mods to play together?

Yes: the same game and exactly the same mods at the same versions. See [Playing online](Playing-Online).

### Can I make my own game?

Yes, in two ways:

- the **GD Editor**, opened from the launcher's Tools page, makes a game of your own from your copy of the game,
  without code: an empty game, or the whole game to change. A finished game is shared as a `.tfgame` file, which
  holds only what you made: see [Testing and sharing](GD-Editor-Testing-and-Sharing). The editor is a pre-alpha
  version, a demo that is not finished at all;
- **mods**, written in C# with Triforge's modding API: see [Getting started](Getting-Started).
