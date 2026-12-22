# Achievements

An achievement is a goal the game notices by itself while you play: an item found, a dungeon won, a boss beaten without being hurt. The game only reads what happens; achievements never change how it plays.

## What there is

**The original game's set**, named **A Link to the Past**, has 100 achievements (counted in the game's own list: 82 entries, two of them repeated for each of the ten dungeons that give a pendant or a crystal). They cover:

- the story, from the first sword to the Triforce;
- each dungeon's pendant or crystal, and all of them;
- each boss beaten without being hurt;
- every item, the bottles, the hearts, the upgrades;
- a few places;
- challenges: a dungeon cleared without a hit, the game finished within a time, without a Game Over, with three hearts.

Some have a goal counted in steps (all seven crystals, twenty hearts): they show a progress, such as 3 / 7, until done.

**Mods add their own sets.** Each mod's achievements are listed apart from the original game's, under the mod's name.

**Secrets.** Five achievements of the original game's set are hidden, and a mod may hide some of its own. A hidden achievement shows as **???** with no description until it is earned.

## Each game file has its own

Achievements belong to a game file, not to the profile: the three game files of a profile each earn theirs. A game file copied or erased on the file select takes its achievements with it.

The option **Achievements** of the GAME FILE tab (on by default) turns them off for one game file: nothing is unlocked and nothing pops up. See [Game Options](Game-Options#this-game-file).

When an achievement is earned, a card **Achievement unlocked** shows over the game with a sound.

When a game file opens with things already done (a game file played before its achievements were counted, a mod added later), they are unlocked at once and a single card says how many: "N already earned in this game file".

### Timed and deathless achievements

The game counts, for each game file, the time played and the Game Overs. The time is counted in game frames, sixty to a second: it stops in the pause menu, the item menu and the maps, and runs as fast as the game under turbo.

The achievements that depend on them (finishing within a time, without a Game Over) can only be earned on a game file counted from its very start. A game file first seen with progress already made has no known past: its **Play time** shows a plus, and those achievements stay locked.

## Clean achievements

An achievement is *clean* when it was earned with none of these since the game file was opened:

- a state loaded: a save state (`F1` … `F10`), a replay, or the resume of **Autosave**;
- the game run faster than the console: the turbo key, or **Game speed** x2;
- **Debug mode**.

An achievement found already done when the game file opened is not clean either.

Clean is only a mark: the achievement is earned either way. Once one of these happened, everything earned afterwards is not clean, until the game file is opened again (back to the title, then the file select).

| Where | The mark |
|---|---|
| In the game | A small Triforce on the achievement; the screen's footer reads "Earned with no state loaded, turbo or debug mode" |
| In the launcher | A ★ before the date; the tab reads "★ earned without save states or turbo" |

## Where they are shown

### In the game

Press `Esc` and choose **Achievements** in the pause menu. The screen has one tab per set (the original game's, then each mod's) with its count, and for each achievement its name, what to do, and its progress, **Locked**, or the day it was earned. `Q` / `E` (L / R) change the set; left / right show all of them, the earned ones or the locked ones.

It shows the game file being played. With none, it says "Start or load a game file to earn achievements."; with the option off, "Achievements are off for this game file (Options, Game file)."

### In the launcher

Open a profile and choose its **Achievements** tab. It gathers the profile's three game files:

- an achievement is earned when at least one game file earned it; the date is the earliest, and "file 1, 3" tells which game files have it;
- a progress is the best of the three;
- a card per set (the original game, each mod) shows its count and filters the list; **All**, **Earned** and **To earn** filter it too.

The profile's **Overview** tab shows the count and the latest ones earned.

The list is written by the game while it runs: a profile never played shows "No achievement yet."

## Where they are stored

In the profile's `saves\` folder (see [Saves and Backups](Saves-and-Backups#where-the-saves-live)):

| File | Content |
|---|---|
| `saves\achievements.json` | Every achievement the profile's game knows: the original game's set and the installed mods' (name, description, hidden or not, goal). Written by the game each time it runs. |
| `saves\file1.achievements.json` … `file3.achievements.json` | What each game file earned: when, the progress, clean or not; and the game file's time played, Game Overs and last place. |

They are part of the launcher's backups and of an export of the game files. The achievements of a mod that is no longer installed stay in the game file and show again when the mod is back.
