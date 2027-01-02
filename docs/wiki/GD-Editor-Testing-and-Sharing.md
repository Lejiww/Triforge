# GD Editor: Testing and Sharing

Playing what you made in the [GD Editor](GD-Editor), checking it, keeping it safe, and giving it to other players.

## Four ways to try something

| You want to try | Use |
|---|---|
| The whole game, from its beginning | **Test play** (F9), [below](#test-play) |
| One place of a map | A right click on the tile, **Play from here**. Link begins there; the start of a new game is not changed. A wall is refused |
| One event | **Test draft**, in the event's window: see [Try an event at once](GD-Editor-Events#try-an-event-at-once) |
| An enemy or an item | **Try it in the game** in the [attack planner](GD-Editor-Enemies#attacks-of-your-own), **Try whole item** at an [item](GD-Editor-Items) |

None of them saves anything, and none touches your own saves.

## Test play

**Test play** (F9, the button at the right of the toolbar, or **Game › Test play**) plays the game with your
changes, saved or not. It is a fresh game, played the normal way: a loading screen, then the map.

### Link's start tile

Link begins on his *start tile*, marked by a **gold star** on the map. To set it, choose the event layer (F7), right
click a tile of one of your own maps, or of a room you made, and choose **Set Link's start here**.

A project of the real game with no start tile of its own begins where the game begins: Link wakes up in his bed. With a start tile of its own he begins there, awake;
only his own house still puts him to bed while the story has not begun.
What Link has at the start is set in the database's **Game start** page: see
[Database](GD-Editor-Database#game-start).

### When the test refuses to start

The test checks the start before making anything, and says why it cannot begin:

| Case | What the editor says |
|---|---|
| An empty project with no start tile | No map of the project holds Link's start |
| The start tile's map was deleted | Link's start is on a map that is no longer in the project |
| The map was made smaller than the start tile's place | Link's start is off the map, with the map's size |

In each case, set the start tile again. Once the game runs, the status bar says when Link is there. If the game
closes or stalls before that, the editor says so and gives its last step. If it stops on an error later, the editor
shows the error and where its report is.

### Your saves are never touched

The test plays a copy of the game data, written apart with your unsaved changes, on a profile of its own. That
profile's saves are made fresh for each test, and it has no mods. Your profiles, your saves and the game data open
in the editor are not changed by a test. Starting a test closes the test still running; closing the editor closes
it too.

## What placed sprites and bosses do

A sprite put on a map keeps the game's behaviour. In the Inspector, **Behaviour** sets it:

| Choice | Effect |
|---|---|
| **The game's** | It acts as in the game |
| **Stays**, **Walks about**, **Comes to Link**, **Follows a route** | It becomes an event with commands, drawn with its own graphics: it moves as chosen and does not fight |

**A boss put away from its own room** fights as it does there, with its own graphics, and the other sprites around
it stay. Only the tricks of its room are missing: a floor that moves, water, torches to light. Ganon fights in the
light, and Kholdstare without its shell. Vitreous's 13 eyes take most of the sprite places: two other sprites at
most stay near it.

**Outdoors**, a heart, a rupee, bombs, arrows, a magic jar or a fairy put on a map stays hidden in a tree, as the
game's own do: it falls when Link dashes into the tree with the Pegasus Boots. In a room it shows at once.

### Placement limits

Some sprites do not go everywhere. The editor refuses them and says why in the status bar.

| Sprite | Where it goes |
|---|---|
| The pipes and the Cane of Somaria's platforms | Only in a room, on their rail or up and to the left of it: they ride a room's rail tiles |
| Trinexx | Only in its own room: its shell and body are drawn in that room's background (Turtle Rock's) |
| The storyteller | Only in its rooms (0E, 12, 14, 1A), where it knows which one it is |
| The telepathic tile | Nowhere: the game never uses it. A telepathic tile speaks through its room's tag |
| The dialogue tester | Nowhere: a debug leftover of the game |

A room holds 16 sprites at most; the game never brings in the others. **Check my game for problems** reports such rooms.

A piece of a room that would keep the game from loading the room is refused the same way: see
[Rooms and dungeons](GD-Editor-Rooms#pieces).

## Check my game

**Tools › Check my game for problems...** lists what would go wrong when the game is played. Each line is one click from its
map, and what the original game already has is not listed.

| Group | What is checked |
|---|---|
| Doors and exits | A door that leads nowhere; an entrance to a room that is not there; a way out of a room that is not there; a way out to no place; a room you made that no way leads to; an event that leads to a room or a map that is not there |
| Chests and keys | A chest with nothing in it; a dungeon with fewer small keys (chests, pots, enemies) than locked doors; a big key door or a big chest with no big key; a small key outside a dungeon, where the game counts none |
| Sprites | More than 16 sprites in one room; sprites whose pictures the room's graphics set lacks, with **Fix** when one set has them all |
| Events | An Autorun page that nothing stops, which would hold Link for ever |
| Tilesets | A tileset of yours whose picture is gone: **Re-import...** on the database's **Tilesets** page puts it back |
| The game's tables | Few pushable blocks or torches left free |

## Find on the maps

**Edit › Find on the maps...** (Ctrl+F) searches every map. Type a name or some words: a map, an enemy, a person,
an item in a chest or under a pot, what hides under a bush or a rock, the words of a message (the signs, the
telepathic tiles, the people and the events that show it), an event, a switch, a variable. Each result opens its
map.

## What I changed

**Tools › What I changed...** lists what is no longer as in the game data yours was made from: each area's tiles
and events, the world's doors, each room, the places and events you made, the common events, the game's tables, each
message, the database. A click goes there. **Put the game's back** makes that one thing as in the original;
Ctrl+Z takes it back.

## Export, import and pictures

| Command (File menu) | Effect |
|---|---|
| **Export this map...** | The map open with its events, written to a `.tfmap` file |
| **Export this map's events...** | The events with commands chosen, or all of the map's, written to a `.tfevents` file |
| **Import a map or events...** | Takes such a file into your game data. One step to undo |
| **Save the map as a picture...** | The map as the editor draws it, as a PNG |

Any map can be exported: one of the game's areas, a room, or a map of your own with its size, its look, its music, its
weather, both its layers and its tileset. What an import does depends on the file and on the map open:

| The file holds | Where it can go |
|---|---|
| A map of your own | A new map in the tree, or the map of yours that is open. An area of the game too, when it has the same size and the map has no tile of its own tileset |
| One of the game's areas | An area of the same size, a new map of your own, or the map of yours that is open. On a map of your own, the game's characters are left out |
| A room | The room open |
| Events | The map open, whatever it is |

When there is a choice, the editor asks. The events are always added to those already there. Their doors that lead to
another map of your own find the map with the same name; when there is none, the editor names it, and you choose where the
door leads again.

These files carry one map or its events between two projects or two people. To give a whole game, see
[Sharing your game](#sharing-your-game).

## Save, autosave and recovery

| What | How it works |
|---|---|
| **Save** (Ctrl+S) | Writes your changes into the game data. A save is whole or not at all |
| Earlier saves | Each save keeps the game data as it was before it; the last five are kept. **File › Go back to an earlier save...** restores one, and keeps what the game data is at that moment too |
| Autosave | Every two minutes, and at any error, the editor keeps a copy of the work not saved |
| Recovery | If the editor closed without saving, it asks "Get your work back?" the next time that game data is opened: **Get my changes back** or **Throw them away** |
| **File › Save as new game data...** (Ctrl+Shift+S) | Makes another game data from the one open, under the name you type, as the launcher will show it |
| Saving into an original game data | The editor asks "Keep the original game?": **Save as my own...** (the original stays as it is) or **Change the original** |

**Undo** (Ctrl+Z) takes back every action, one at a time; **Redo** is Ctrl+Y. The database's window and an event's
command list each have an undo of their own while they are open.

## Delete a project

A project is deleted in the launcher, not in the editor.

1. Save, and close the project in the editor. Close the game too.
2. In the launcher, open **Tools**, then **Your projects**, and press **Delete…** at the project.
3. Press **Move to Deleted files**. The project and its earlier saves go there.

It can be taken back from **Deleted files** on the same page. Adding your ROM again does not bring a project back. A profile that played it needs another game data.

## Sharing your game

### Making the file

**File › Share my game...** writes your game into one file, with the extension `.tfgame`, to give to other
players. The game is shared as it is saved: with unsaved changes, the editor offers **Save and share** first.

Sharing needs the game data of the ROM your game was made from to still be in the launcher. If it was removed, add
that ROM again, then share.

When it is done, the editor gives the file's size, the number of parts of the game changed and the number of files
of your own.

### What a .tfgame contains

A `.tfgame` file is a zip archive. It holds only how your game data differs from the data your ROM makes, and the
project's own files.

| Entry | Content |
|---|---|
| `game.json` | The game's name; what the project began as; the SHA-1 of the ROM it needs, that ROM's version and language; how the data was made; the date; the number of changed assets and of files |
| `data.patch` | The differences of the data file, asset by asset. An *asset* is one named part of the game data file. An asset that is the same as in the ROM's data is not in the file at all |
| `tables.patch` | The same for the version's tables file, only when it differs from the ROM's |
| `files/` | The project's own files: its maps, events, rooms, database, kept objects, tilesets, and the pictures, music and sounds you added |

For each changed asset, `data.patch` stores:

- the asset's name;
- two SHA-256 hashes: of the asset as the ROM makes it, and of the asset as you made it;
- the instructions that rebuild your asset from the ROM's one. Each instruction is either *copy* (a position and a
  length in the ROM's asset: no byte of it is stored) or *add* (bytes of yours, stored as they are). A run of 8
  bytes or more that the ROM's asset also holds is written as a copy; what is left between two copies is written
  as bytes.

The game data file itself, the tables file and the ROM are never put in a `.tfgame`.

### How a player adds it

A player needs Triforge and their own ROM of A Link to the Past: **the same ROM as the one your game was made
from**. The file names it by its SHA-1, and shows its version.

1. In the launcher, open **Game data**.
2. Press **Add a shared game…** and choose the `.tfgame` file. The same command is in a profile's game data menu.
3. The launcher finds the game data of that ROM, rebuilds your game data from it and adds it to the list under
   your game's name.
4. The launcher asks "Play it in this profile?": **Play it here** chooses it as that profile's game data. It can be
   chosen in any profile afterwards: see [Game data](Game-Data).

While rebuilding, each asset is checked by its hash twice: the ROM's asset before the instructions are applied, and
the result after. The game data the player gets is the same as yours, byte for byte.

### What the player sees when something is missing

| Case | What the launcher says |
|---|---|
| No ROM added yet | "Add your ROM first": a shared game holds only what its author made, and is played with the player's own ROM |
| A ROM added, but not the one the game needs | "This game is played with A Link to the Past (*the version*). Add that ROM first (Game data), then this game." |
| The data was made another way (another version of Triforge or of the ROM) | "This game was made from game data made another way [...]: it cannot be rebuilt here." Nothing is added |
| The file was shared by a later Triforge | "This game was shared by a newer Triforge: update Triforge to play it." |
| The file is not a shared game | "This file is not a shared game." |

The versions of the game Triforge reads are listed in [Supported game versions](Supported-Game-Versions).

## Mods and the GD Editor

A project is a game data like any other: a profile plays it with that profile's mods. Test play is the exception:
it runs with no mods. To try a project with mods, save it, choose it as
the game data of a profile that has them, and press **Play** in the launcher. See [Profiles](Profiles).

A mod can put its own enemies, people and bosses on the maps of your project: see
[Worlds made in the GD Editor](The-World#worlds-made-in-the-gd-editor). Such a game needs both files. Give the players the `.tfgame` of the world and the `.tfmod` of the mod.
