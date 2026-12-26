# Bug reports and replays

A player's bug report lets you stand where they stood: the same place, the same items, the same seed, and every button they
pressed. This page is for whoever fixes the bug, in the engine or in a mod: reading a report, watching it, finding the
cause, then **playing the same report again to see that the bug is gone**.

How a player makes one is in [Troubleshooting](Troubleshooting#the-bug-log). An AI agent has its own page:
[docs/AI-BUG-REPORTS.md](https://github.com/Lejiww/Triforge/blob/main/docs/AI-BUG-REPORTS.md).

## In short

1. Read the `.txt`: what the player says, the mods, the errors.
2. Start the game with the same mods, open the `.tfreplay`, and watch the bug happen.
3. Fix it.
4. Open **the same `.tfreplay`** in the fixed build. Go back to **before the cause** of the bug and let it play. The bug must not
   happen.
5. Choose **Play from here** just before it, and try it with your own hands too.

## The two files

| File | What it is |
|---|---|
| `bug-report-<name>-<date>.txt` | To read: what the player wrote, their setup, and what the game did around the moment. |
| `bug-report-<name>-<date>.tfreplay` | To play: the game from 2 minutes before the moment to 30 seconds after it. |

You need both, and your own copy of the game: a report holds no ROM and nothing drawn from one. The states inside the
`.tfreplay` are encrypted with a key made from the game's own data, so they open only for someone who has the game.

The player's whole session can be asked for too: `bug-log.jsonl` and `bug-log.tfreplay` in the profile's folder. It opens the same
way. The next session is written over it, so ask soon.

### Reading the .txt

| Section | What it says |
|---|---|
| `Name`, `Said` | The report's name, if any, and what the player says happened. |
| `Triforge`, `System`, `Graphics`, `Game` | The version of Triforge and of its API, the system, the graphics card, the version of the game (USA, Europe...). |
| `Input` | Keyboard, controller or touch, when the moment was marked. |
| `Seed` | The Randomizer's seed. Left out without one. |
| `Replay` | The `.tfreplay` that goes with it. |
| `Session` | When the game was started, and the moment reported, in time played and in frames. |
| **Mods** | Each mod, its version and its `[id]`. |
| **Options** | The options that are not on their default. |
| **Where** | The place, Link, his items and the story at that moment, then the sprites around him. |
| **State** | The game's own values that are not 0, by the names they have in the code. |
| **Errors** | Every error of the session, with where in the code it was thrown. |
| **The logs' last lines** | The end of the game's log and of the mods'. |
| **The minute before it, and what followed** | A line a second: the place, Link, the buttons. |
| **What the code did, frame by frame** | Every value the code changed, on the frame it did. |

There are 60 frames in a second. The last section reads like this:

```
777 link_rupees_goal 1F4>1FE
```

On frame 777, `link_rupees_goal` went from `1F4` to `1FE`. Numbers there are hexadecimal: 500 to 510, so ten rupees were
given. The names are those of `src/Triforge.Game/ZeldaGame/Variables.cs`: search the code for one to find what
writes it. A value that changes all the time is left out until it rests, then shown as `=1F4`.

## Loading a report

### In the game

1. Take the profile the bug belongs to, or make one with the mods the `.txt` lists, in the same versions.
2. In the game, open the options, **SYSTEM**, and turn **Debug menu** on.
3. Choose **Replay** and pick the `.tfreplay`.
4. Read the question before you choose **Open**. It says what is not the same as on the player's side: another version of Triforge, a mod
   that is missing or in another version, other options. It opens all the same.

Your own game ends there, so save it first. Your saves and achievements are not touched, and your own game is back from the title
screen. The player's seed, game file, and the options that change how the game plays come with the replay: there is nothing to set.

### From a command line

```
Triforge.exe --profile C:\Test\Profile --mods C:\Test\Mods --assets <the launcher's folder>\LauncherData\roms\zelda3_assets.dat --bug-log C:\Test\bug-report.tfreplay
```

- `--profile` is a folder for that run's saves and logs. Take an empty one, not a profile you play with.
- `--mods` is the folder of the mods to load. An empty folder is the game without any mod.
- `--bug-log` is the report to open.

On Linux and macOS the program is `Triforge`.

## Finding the bug

A report opens 10 seconds before the moment the player marked, paused. The white line on the bar is that moment; red lines are
errors. `Tab`, or a click of the left stick (L3), shows or hides the controls. They are all listed in
[Troubleshooting](Troubleshooting#watching-a-replay).

- Play it slowly (`Page Down`), or a frame at a time (`,` and `.`), until you have the **first frame that is wrong**. Players mark a
  bug after they see it, so the cause is before the mark, sometimes long before it.
- The controls show the frame's number, counted from the start of the file. The time beside it is the clock's, the same as in the
  `.txt`: use it to go from one to the other.
- Look at that frame in the `.txt`: which value changed, and what writes it.
- **Play from here** gives you the game at that point, to try other things. **Undo** puts the replay back.
- Start the game under the debugger (see [Debug tools](Debug-Tools)), put a breakpoint in the code you suspect, and play the replay
  up to it.

**Is it a mod or the engine?** Play the report again without the mod you suspect. If the bug still happens at the same
frame, that mod is not the cause. If it does not, that is a good clue, not a proof: without the mod the game may have gone
another way before it got there.

## Checking that it is fixed

The replay holds the player's buttons, not a film: the game is really played again, by the code you have now. So the report that
showed you the bug is also the test of your fix.

### 1. See the bug first

Open the report in the build **without** the fix, and see the bug happen. If you do not see it there, seeing
nothing after the fix proves nothing.

Note the time or the frame where it goes wrong, and one moment before its cause.

### 2. Open the same report with the fix

Build, start the game again, and open the same `.tfreplay`. The question now says that the game, or your mod, is not the same version. That is
expected.

### 3. Go to before the cause, and let it play

Drag the bar to **before the cause**, not only before the moment you see the bug, then press Play. If you do not know where the
cause is, start from the beginning of the file.

> **Warning:** Do not jump past the cause. The file holds the whole state of the game every 30 seconds, as it was on the player's
> side. A jump may land on one of these, with the damage of the bug already in it, and your fix would seem not to work.

### 4. Read the result

| What you see | What it means |
|---|---|
| The bug does not happen, and the controls say **Differs from the recording** | The fix changed the game at that point. This is what a working fix looks like. |
| The bug does not happen, and nothing differs | The bug does not come from the game's own values (a picture, a sound), or the replay did not go through it. Look at step 1 again. |
| The bug still happens | It is not fixed, or you jumped past the cause. Play from the beginning of the file once. |
| It differs well **before** the cause | Something else changed too: another version, a mod, an option. Make the setup nearer to the player's. |

Once it differs, the player's buttons may no longer fit: they walked around a chest that is now open, and walk into a wall. What
comes long after your fix proves nothing, good or bad.

### 5. Play it yourself

Go back to just before the bug and choose **Play from here**. Do what the player did, then try to break it another way: from the
other side, with another item, by leaving the room and coming back.

Then play a little further on. A fix that breaks the next room is not a fix.

## Comparing two builds without watching

`--TF_REPLAYLOG=<folder>` plays a whole report at full speed, writes down what the code did, and closes the game. Run it once with
the bug and once with the fix:

```
Triforge.exe --profile C:\Test\Profile --mods C:\Test\Mods --assets <...>\zelda3_assets.dat --bug-log report.tfreplay --TF_BUGLOG=9999,fast --TF_REPLAYLOG=C:\Test\before
```

The folder then holds:

- `recorded.jsonl`: what happened on the player's side;
- `replayed.jsonl`: what this build did with the same buttons. Its last line says how it ended.

```
python tools/scripts/compare_replays.py C:\Test\before\replayed.jsonl C:\Test\after\replayed.jsonl
```

It gives the first frame where the two builds part, and what each did from there. This is a mod that gave ten rupees a second in
place of one, before and after:

```
The same until frame 297.

before:
     297 code animated_tile_data_src AA80>AE80, link_rupees_goal 1A4>1AE
after:
     297 code animated_tile_data_src AA80>AE80, link_rupees_goal 1A4>1A5
```

They part where the fix is, and nowhere before it: the fix does what it should, and nothing else changed on the way. Two runs of the same build
are the same to the last frame, so any difference is yours.

It needs a window, which it opens. `tools/run-hidden.ps1` hides it on Windows; on Linux, use a virtual screen (`xvfb-run`).

## For a mod

Everything above goes for a mod, with a few things of its own:

- **Change your mod's version** with the fix. The question then says so, and you can be sure of which one is loaded.
- A replay carries what your mod keeps with the game: `context.FileData`, and `sprite.Data<T>()`. It does **not** carry
  your mod's own fields. After a jump they are what they were before it. If your bug depends on one, play
  from the beginning of the file, and think of moving that value to `context.FileData`: it would be wrong after loading a save too.
- A mod that uses the clock, `System.Random` or a file of the player will not do the same twice. Take the game's own random numbers and
  frames: see [Multiplayer](Multiplayer), which needs the same.
- Your mod's `context.Log` lines are in the report. A line where something is decided is worth a lot there.

## What a replay cannot show

- **What other players did.** Online, only this player's side is recorded: items that came from others do not arrive.
- **What is only seen or heard.** Graphics cards, screens and sound are not recorded. `System`, `Graphics` and `Options` in the
  `.txt` are what you have for these.
- **What came earlier than the file.** Ask for the whole session if the cause is more than 2 minutes before the mark.
- **A crash's last frames**, at times: the log is written every few seconds.

## Before you share one

A report holds the player's game file, their mods and their settings. Passwords, keys and the player's name on the computer
are left out, but the name given to Link is in it. Share it where the player did, not elsewhere. Never attach a ROM or
`zelda3_assets.dat` with it.

The code is described in [docs/dev/launcher.md](https://github.com/Lejiww/Triforge/blob/main/docs/dev/launcher.md).
