# Troubleshooting

Paths are written from the Triforge folder ([where it is on your system](Installing#where-your-files-are)), with `\` as
on Windows; on Linux and macOS, read `/`.

## Starting Triforge

### The launcher's window does not open on Linux

The launcher's window is drawn by WebKitGTK. Install the package of your distribution that provides
`libwebkit2gtk-4.1`, then start `Launcher/TriforgeLauncher` again. If your distribution has none, take the
`.AppImage` or the `.flatpak` file instead: they bring their own. See [Installing](Installing#on-linux).

Started in a terminal, the Linux archive says "No usable version of libssl was found" on a system that only has
OpenSSL 4 (the newest Arch): install its OpenSSL 3 package if it has one, or take the `.AppImage` file.

### macOS refuses to open Triforge

Triforge is not signed with an Apple certificate. Allow it once in System Settings > Privacy & Security ("Open Anyway"):
see [Installing](Installing#on-macos). A Mac older than macOS 14 cannot open it.

### Windows shows "Windows protected your PC"

The programs are not signed, and SmartScreen warns about an unknown program the first times. Choose "More info",
then "Run anyway". Check your download first if you are unsure of it: see
[Installing](Installing#checking-the-download).

### The game says "Triforge starts from its launcher"

The game was started alone (`Triforge.exe`, or `Triforge` on Linux and macOS). It does not play that way: it plays
a profile, which the launcher gives it. Press **Open the launcher** in the message, or start
the launcher yourself: the shortcut or `Launcher\TriforgeLauncher.exe` on Windows, `Launcher/TriforgeLauncher` on
Linux, the application on macOS.

If the message adds "The launcher is missing", a part of Triforge was removed: install or unpack it again, whole.

### The launcher says "The game's files are missing."

The launcher was moved or copied without the rest of Triforge. Install or unpack it again, and keep its folder whole.

### "The game's data is missing"

The game was started without the game data the launcher makes. Start Triforge from its launcher and give your ROM:
see [First start and your ROM](First-Start-and-Your-ROM).

### "The game stopped on an error"

The launcher says so when the game ended by itself, at once or at its next start. A report was written:
`crash-report.txt`, in the profile's folder. It holds what happened, your system, your graphics card, the mods that were
on and the last lines of the game's log; nothing of your saves, and your user name is taken out. **Copy the report**, then
paste it in your message: see [Reporting a bug](#reporting-a-bug).

### "The game is running already."

Play was pressed while the game started from this launcher is still open. Close the game first.

## Your ROM

### The ROM is not recognised

"This ROM is not one Triforge knows" means the file's contents are not those of a version Triforge knows.

1. Check that the file is an unmodified ROM of a playable version: see
   [Supported game versions](Supported-Game-Versions). A patched, translated or changed ROM is another file.
2. Check that the file is the ROM itself, ending in `.sfc` or `.smc`, and not an archive holding it.
3. Compare its SHA-1 with the list in [Supported game versions](Supported-Game-Versions#checking-a-roms-sha-1-yourself).

Every message the launcher gives for a ROM is explained in
[First start and your ROM](First-Start-and-Your-ROM#when-the-rom-is-refused).

### "Triforge cannot play this version yet"

The ROM is a version Triforge recognises but cannot make game data from. Give one of the playable versions named in
the message.

## Mods

### A mod does not install

When the launcher installs a mod into a profile, the game checks the package. A refused package is reported in a
dialog titled with the mod's name and "could not be installed", or "installed, with problems". Each line names the
profile, the file and the reason.

| Reason given | What it means | What to do |
|---|---|---|
| "… is damaged or was changed (its SHA-256 differs from mod.json's)" | A file of the package is not the one its author packed. Every file is checked against the SHA-256 the package lists. | Download the `.tfmod` again from its author and add it again. |
| "… is missing", "… is not listed in mod.json", "it lists no file", "no mod.json in it" | The package is incomplete or was altered. | The same. |
| "made for a newer Triforge (modding API X.Y, this game has A.B): update the game" | The mod needs a newer version of Triforge than yours. | Use a newer Triforge, or an older version of the mod. |
| "made for an older Triforge (modding API X.Y, this game has A.B): it needs its author's update" | The mod was built for a modding API this Triforge no longer has. | Get a newer version of the mod from its author. |
| "made for a newer Triforge (package format N): update the game" | The package itself is of a kind this Triforge does not read. | Use a newer Triforge. |
| "… needs … which the library does not have." | The mod needs another mod that is not in the library. | Add the needed mod's `.tfmod` to the library, then install again. |

The modding API is the set of functions the game offers to mods. It has a version of two numbers. A mod runs when
the first number is the same as the game's and the second is not higher than the game's.

### A mod does not load

A mod that is installed but cannot run is not loaded; the rest of the game and the other mods still start. The game
shows the problem on its loading screen and writes it in the profile's mod log
(`Profiles\<id>\Mods\mods.log`), as a line of this form:

```text
14:02:11 [ExampleMod] ERROR cannot run: needs the mod 'OtherMod'
```

| After "cannot run:" | What it means | What to do |
|---|---|---|
| "made for a newer Triforge (modding API X.Y, this game has A.B): update the game" | See the table above. | Use a newer Triforge, or an older version of the mod. |
| "made for an older Triforge (modding API X.Y, this game has A.B): it needs its author's update" | See the table above. | Get a newer version of the mod. |
| "needs the mod 'OtherMod'" | A mod it needs is not in the profile, or is turned off. | Install or turn on that mod in the same profile. |
| "needs OtherMod 1.2 or newer, the one here is 1.0" | The needed mod is there, in too old a version. | Update the needed mod in that profile. |
| "needs the mod 'OtherMod', which cannot run" | The needed mod has a problem of its own. | Look for that mod's own line in the log. |
| "'A' and 'B' need each other (a circle of dependencies)" | Two mods each need the other. | Report it to their authors. |
| "id '…' already used by …" | Two mods of the profile have the same id. | Remove one of them from the profile. |

A line reading "… cannot be installed: …" under `[packages]` in the same log is a package the game refused at its
start: see [A mod does not install](#a-mod-does-not-install).

### A mod's line cannot be changed in the launcher

"Close the game before changing its files." Mods cannot be turned on, turned off, updated or removed while the game
runs.

### Joining an online game is refused

Joining needs the same game and exactly the same mods at the same versions as the host. See
[Playing online](Playing-Online).

## Files and folders

### Settings, saves or profiles are not kept

Look at the place your files are kept on your system: [Where your files are](Installing#where-your-files-are). It is
another place when Triforge was moved into a folder it may not write to (`Program Files`, `/opt`), or when you went from
one kind of file to another (from the Linux archive to the Flatpak). Close Triforge and copy `Profiles` and
`LauncherData` from the old place to the new one.

### Something was removed by mistake

Profiles, mods and game data removed in the launcher are moved to `LauncherData\deleted\` and stay there until
**Settings > Removed profiles and mods > Delete for good…** is used. See [Removed things](Profiles#removed-things).

Game files that were replaced can be brought back from a profile's backups: see
[Saves and backups](Saves-and-Backups).

## Where the logs are

| File | Written by | What it holds |
|---|---|---|
| `zelda_debug.log` | The game | The game's own log. It is written anew at each start of the game: copy it before starting the game again. |
| `Profiles\<id>\crash-report.txt` | The game, or the launcher when the game could not | The last time the game stopped on an error: the reason, the system, the mods that were on. |
| `Profiles\<id>\bug-log.jsonl`, `bug-log.tfreplay` | The game | The whole session, to read and to play again: see [The bug log](#the-bug-log). The next session is written over it. One that crashed is kept as `bug-log-previous` until a later session is closed. |
| `Profiles\<id>\Mods\mods.log` | The game | The mods of that profile: what was loaded, what each mod logged, every error a mod caused. Each line has the time, the mod's id in brackets, and the message. Written anew at each start. |
| `LauncherData\launcher-error.log` | The launcher | The reason of each crash of the launcher, with its date. |
| `LauncherData\editor-errors.log` | The GD Editor | The GD Editor's errors. |

`<id>` is the profile's folder name. **More > Open the folder** in a profile's page opens that folder
(**Show in Finder** on macOS, **Show in Files** on Android).

## The speed test

If the game is slow, or its sound breaks up, the options (SYSTEM, **Speed test**) tell what your device can run. The game plays three
places by itself in full screen for about two minutes, each full of enemies, shots and blasts: with each **Picture
quality** (Fast, Balanced, Beautiful), and with Beautiful in the widest picture (21:9, taller screen; not on a phone held upright, which has none). Your own game
waits and comes back as it was; nothing is saved over it. Back gives the test up.

The results say how many pictures a second were drawn and how many long pauses there were (the sound breaks up at each of them).
**Copy the details** copies all that was measured as text, with the speed of the game and how long a picture takes.
It is also kept as `speed-test.json` in the profile's folder. It holds the kind of device (a phone's model, the processor, the graphics card, the memory, the system, the screen's
size), the version of Triforge and how many mods are on. It holds no name, no serial number, no folder and nothing of your games. **Nothing is sent anywhere.**

## The bug log

The game keeps the whole session in the profile's folder as you play: `bug-log.jsonl`, to read, and `bug-log.tfreplay`, to
play again. There is nothing to turn on. If the game is slow on your device, turn **Bug log** off in the options (SYSTEM).

**When you see a bug, mark the moment and keep playing.** Press `M`, or click the left stick (L3), or pause the game and choose
**Mark this moment for bug report**. The button can be changed in the options (CONTROLS, **Change buttons**, **Mark a bug**).

**When you close the game**, it asks if you want to report what you marked; with nothing marked, it asks nothing. A replay of
your session opens at that moment: move to where the bug is if you need to, then choose **Create the bug log**. Say what happened,
which is needed, and give the report a name if you want one, then choose a folder. Each moment makes its own report: two files are
saved there, a small `.txt` (what you wrote, the version, the system, the mods, the place, the errors, what happened around that moment) and a
`.tfreplay` (the game from 2 minutes before the moment to 30 seconds after it). Once a report is saved, the
next moment you marked opens by itself. After the last one, the game tells how to post them in #bug-reports on Discord,
each report in a thread of its own. From the pause menu, **Report now** does it at once and the game goes on. Nothing is sent by itself.

The next session is written over this one, so the logs never pile up: report what you marked when the game asks.

If the game stopped on an error, take the `bug-log` files from the profile's folder, or the
`bug-log-previous` ones if you started the game again since.

> **Before you post it:** it holds the game file you were playing, your mods and their settings. The passwords and keys in the
> settings are left out, and so are your name on the computer (a folder that has it is written `~`) and the network addresses in the logs. The states of the game are
> encrypted: only someone who has the game can open them.

### Watching a replay

In the options, **SYSTEM**, turn **Debug menu** on and open the `.tfreplay` with **Replay**. It takes the game's data with the same
graphics of Link; with other mods or another Triforge it goes as near as it can and says from where it differs. Your own saves and
achievements are not touched, and your own game is back from the title screen. A seed of the Randomizer comes with it.

`Tab`, or a click of the left stick (L3), shows or hides the controls:

| Control | Keyboard | Controller |
|---|---|---|
| Go to any moment | Drag the bar, or the wheel; `Q` `E`: 10 seconds | On the bar, left and right: 1 second; L R: 10 seconds |
| Play or pause | `Space` | **Play** |
| Speed, from 0.1x to 8x | `Page Up` `Page Down` | Y X |
| One frame back or forward | `,` `.` (held: on and on) | **-1 frame** **+1 frame** |
| Choose the buttons of the next frames | **Buttons**, then `.` for each frame | **Buttons**, then **+1 frame** |
| Take the game over | **Play from here** | **Play from here** |

What you play or choose takes the place of what followed, and can be watched again too: **Undo** gives the replay back as it was,
**Save** keeps yours as a new file. On the bar, the marked moments are white and the errors red; a report opens 10 seconds before the
moment reported.

To fix a bug with a report, and check the fix on it, see [Bug reports and replays](Bug-Reports-and-Replays).

## Reporting a bug

Report bugs in [the project's issues](https://github.com/Lejiww/Triforge/issues). Give:

- the version of Triforge (the launcher's **Settings > About**) and your system;
- the version of the game you play, as the launcher names it (USA, France, Japan 1.0…);
- the mods of the profile, with their versions, or "no mod";
- what you did, what you expected and what happened, and whether it happens again with every mod turned off;
- the two files saved by the game for the moment you marked: they say most of this by themselves (see [The bug log](#the-bug-log));
- the report the launcher shows when the game stopped on an error (`crash-report.txt`);
- `zelda_debug.log` and the profile's `mods.log`, copied right after the problem; `launcher-error.log` for a
  problem of the launcher.

> **Warning:** Never attach a ROM, nor anything made from one: no `.sfc` or `.smc` file, and nothing from
> `LauncherData\roms\` (`rom.sfc`, `zelda3_assets.dat`, `zelda3_assets.tables`).
