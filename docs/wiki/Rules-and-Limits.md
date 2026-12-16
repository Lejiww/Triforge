# Rules and limits

## Rules

### Nothing of the original game in a mod

Never share any data of the original game: no byte of the ROM, no graphic taken out of it, no music, no `.zspr`
holding the original sheet. Each player brings their own game. What a mod needs of it, it makes as the game runs,
from the game the player loaded: `Game.Graphics` gives every sheet, `Game.Sprites[...].Pictures` the game's
sprites, `ModWorld.CopyArea` an area.

The build warns (`warning TFGAME`) and the package refuses a ROM or a game data file
([Publishing a mod](Publishing-a-Mod)).

### Changes happen between frames

Events are raised at the end of a frame of the game, except `Game.Events.Input.Read`. A handler may change the
game freely; the change applies at the next frame.

### What a mod draws lasts one frame

Draw again each frame.

### The game is deterministic: keep it so

With the same start and the same buttons each frame, the game plays the same. Replays, races and playing together
rely on it.

- Take chance from `Game.Random`, never from `new System.Random()`. It has a seed, it is apart from the game's
  own, and it is kept in the game file and in save states.
- Never let the clock (`DateTime`, `Stopwatch`) decide anything of the game.
- Nothing that changes the game may depend on the picture or on its speed.
- What the mod must find again with a saved state goes in `context.FileData`.

```csharp
Game.Random.Seed = 1234;                             // a race: the same chance for everyone
int prize = Game.Random.Next(3);
```

### A mod that fails does not stop the game

An error is written once to `Mods/mods.log` and the game goes on. A sprite type at fault is removed, a screen at
fault closes.

### With other mods

- Names, never numbers: the game's things have names in the API (`SpriteId.Octorok`, `MusicTrack.Kakariko`).
  They hold for every version of the game.
- Other mods change the game too. Read the state when it is needed rather than keeping a copy, and undo with
  `Reset` rather than by writing an old value back.
- New rooms, entrances and types get their numbers from the API (`FirstFreeRoom`, `Add`, `Register`): two mods
  never take the same.

## Limits

- **Rendering.** A mod cannot add its own rendering passes (shaders): it draws pictures and changes colors and
  light.
- **Japanese versions.** The letters a mod adds to the font (accents...) do not exist there.
- **Worlds.** A world is a grid of 8 x 8 cells of 512 pixels. For more, several worlds are joined by their edges.
  An area takes any rectangle of cells.
- **Rooms.** A room is 512 x 512 pixels. A big room joins several, played as one. In a room: 16 pots, blocks and
  torches at most, together.
- **Controllers.** The second controller is not read.
- **The mod kit** (the template, its setup, the dev panel) is for Windows. A finished mod runs wherever the game
  runs.

## The versions of the game

Triforge plays every official version of the game, and a mod is the same for all of them. Where versions differ
(a text, a letter, a tune), the API answers for the version the player has. A mod that names things rather than
counting bytes has nothing to do.

## The versions of the API

The API has a version: major, minor (`ModApi.Version`). A new minor version adds things and breaks nothing. A new
major version may change or remove things.

- A mod's library records the version it was built with; nothing is written by hand (`Mod.ApiVersion` reads it).
- The game runs a mod built for the same major version and for its own minor version or an older one. Any other is
  refused, when its package is installed and when it loads, and the loading screen says why: made for an older
  Triforge (its author rebuilds it), or for a newer one (the player updates the game).
- What changes in each version is listed in the repository's `docs/API-CHANGELOG.md`.
- A member about to go is first marked obsolete, for at least one minor version: the build of a mod using it warns,
  and says what to use instead.

**Outside this promise**, and free to change at any version: `Game.Memory` (the game's own memory, by its names in the
original code), the bytes the game stores things as (`FromStored`, `RoomDefinition.Header`, `RoomDefinition.Decode`),
and anything reached without the API. A mod's package whose library references the game's own code is refused.

`Game.Version` is Triforge's own version, not the API's.
