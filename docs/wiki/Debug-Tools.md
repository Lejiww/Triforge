# Debug tools

The mod makers' tools are part of the game. They work in the **debug mode**: on when the game is started by
**Play** from a mod's project, or turned on in the options (SYSTEM: **Debug menu**, then **Debug mode**). They need a window of 1280 x 720
at least.

## The dev panel

Play opens a window beside the game.

- **While the game starts**: its steps (game started, mods built, loaded, running) with the build's lines. A mod
  that fails stops the game on its loading screen, and the panel shows the error.
- **The log, live**: the mods' lines, the build's, the engine's. Search it (text or regular expression), filter by
  level and by source, open an error's stack under it, jump to the next error with **F8**. A double click on a
  build error opens its file.
- **The toolbar** drives the game:

| Button | Key | What it does |
|---|---|---|
| Rebuild | F5 | The game closes, the mods are built again, the game starts again. |
| Restart | Ctrl+R | The game starts again with the same build. |
| Pause | F9 | |
| Turbo | F10 | The game runs fast. |
| Inspector | Ctrl+I | |
| Screenshot | F12 | Saved in the project's `.triforge\Screenshots`. |
| Reload data | | The `Data` files applied again. |
| Save / Load state | | The whole game kept in a slot, and brought back. |

- **Beside**: each mod with its errors and warnings, and the game now (place, Link, health, frame, pictures per
  second).

## Your log

```csharp
context.Log("The bridge is built");
context.LogWarning("No save found, starting fresh");
try
{
    File.ReadAllText(context.PathOf("Data/levels.txt"));
}
catch (Exception error)
{
    context.LogError("levels.txt could not be read", error);
}
```

The lines go to the panel and to `Mods/mods.log`, under the mod's id. An error a mod does not catch is written
there too, once, with its stack; the game goes on.

## The inspector

**Ctrl+I** opens a panel on the right of the game, which is paused or left running. Click an actor in the game to
choose it.

| Tab | What it shows and does |
|---|---|
| Actors | Link, every sprite and ancilla: place, speed, state, health, timers, type, behavior, look, the mods' data. Kill, hurt, remove, bring to Link. |
| Link | Health, magic, rupees, bombs, arrows, pendants and crystals, every item with its level, the bottles. |
| Place | The room or the area, its contents, the dungeon's keys, map and compass, the sprites, chests and entrances. |
| Texts | Every text, now and original. Show one in the game. |
| Graphics | Each sheet's picture, the palettes. |
| Data | The mods' JSON files and their problems. Apply them again. |
| Network | The sessions, the players, their pings. |

**F5** runs or pauses, **F10** steps one frame, **Ctrl+H** shows the hitboxes. A search can be typed at any time.

```csharp
if (Game.Ui.Inspector.IsAvailable)
    Game.Ui.Inspector.Open("Texts");
```

## The debug overlay

**F3** shows blocks of text over the game: the engine (pictures and frames per second, memory), where the game is,
Link, the actors by slot, the mods, the network. **F3+B** shows the hitboxes, colored by kind. A mod adds its own
lines:

```csharp
int wave = 1;
Game.Ui.Debug.Add("MyMod", () => $"wave {wave}\nenemies {Game.Actors.Enemies.Alive.Count()}");
```

## Stopping in your code

Play in Visual Studio starts the game under the debugger: a breakpoint in the mod stops the game there, with every
value to read. A game restarted from the panel has no debugger; press Play again for one.

## Starting the game your way

A mod reads the arguments the game was started with (`Game.Launch`): a switch of its own for tests, written
`--NAME=value`.

```csharp
if (Game.Launch.Has("MYMOD_FAST"))
    context.Log("fast start");
int wave = Game.Launch.Get("MYMOD_WAVE", 1);
```

## Good to know

- Save states keep the mods' data that is in `context.FileData` and in `sprite.Data<T>()`; a mod's own variables
  are not brought back.
- The API's comments show in the editor as you type.

## A player's bug report

A report can be opened in the debug mode too, with a breakpoint in your mod: see [Bug reports and replays](Bug-Reports-and-Replays).
