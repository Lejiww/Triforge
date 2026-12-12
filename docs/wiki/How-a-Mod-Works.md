# How a mod works

## What a mod is

A C# class library in its own folder, `Mods/<Id>/`, with its `Content` and `Data` folders beside it. The game loads
every library it finds there and makes one instance of each class deriving from [Mod](Mod). There is nothing to
enable: a mod in the folder is loaded. Players get a mod as one file, a `.tfmod`, that the game installs into that
folder ([Publishing a mod](Publishing-a-Mod)).

A mod is built against two libraries of the game:

- `Triforge.Api`: everything, as objects under [Game](Game). One line reaches it all: `using Triforge.Api;`
- `Triforge.Presentation`: the HD screens ([Screens and menus](Screens-and-Menus)).

The original game's code and the engine are not reached directly: a mod goes through the API.

## When its code runs

| Method | When | What it is for |
|---|---|---|
| `Load(context)` | Once at start, after the game's data is read. Mods load in the order of their dependencies. | Subscribe to events, register sprites, items, rooms, worlds, texts. |
| `LoadContent(context)` | After every mod's `Load`. | Load pictures, sounds and files; `context.Progress` shows each step on the loading screen. |
| `LoadServer(server)` | Once at start, after `Load`. | The mod's part on the server ([Multiplayer](Multiplayer)). |
| `PostLoad(context)` | Once every mod is loaded. | Work with what other mods registered. |
| `OnSaving(data)` | Each time the game writes the game file. | Put the last values in the mod's file data. |
| `Unload()` | When the game closes. | |

After that, a mod runs only when the game calls it: an event's handler, a behavior's `Update`, a sprite type's
`Update` and `Draw`, a screen's methods.

```csharp
public override void Load(ModContext context)
{
    Game.Events.Game.FileStarted.Subscribe(e => Log("A game file is played"));
}

public override void LoadContent(ModContext context)
{
    context.Progress("Reading the pictures", 1, 2);
}

public override void PostLoad(ModContext context)
{
    foreach (var type in Game.ModTypes)
        Log($"A mod's sprite type: {type.Name}");
}
```

## A frame of the game

The game runs 60 frames a second. Each frame it reads the buttons, runs the original game's logic for one frame,
then draws. Events are raised at the end of the frame, except `Game.Events.Input.Read`, raised as the buttons are
read. In a handler a mod may change the game freely: the change is what the game reads at its next frame.

What a mod draws lasts one frame. To keep a picture on the screen, draw it each frame from
`Game.Events.Frame.Ended`.

## The mod's own things

[ModContext](ModContext), given to `Load`, is what belongs to the mod:

```csharp
string file = context.PathOf("Content/notes.txt");          // a file of the mod's folder
ModImage icon = context.LoadImage("Content/icon.png");      // a picture of it
bool hard = context.Settings.Get("hard", false);            // a choice of the player, for every game file
int score = context.FileData.Get("score", 0);               // a value of the game file played
context.Log($"hard mode: {hard}, score: {score}");
```

- `Settings` is written to the mod's `settings.json`. `FileData` is saved with the game file, and restored with a
  save state. Values a mod keeps only in its own fields do not come back with a save state.
- A mod's data on any object of the game goes in that object's `Properties`, under a key the mod declares:

```csharp
var enraged = new PropertyKey<bool>("enraged", false);
Game.Enemies[EnemyId.Octorok].Spawned.Subscribe(e => e.Actor.Properties.Set(enraged, true));
```

## Identity, versions, dependencies

| Property | What it is |
|---|---|
| `Id` | The internal name: letters, digits and `_`. It names the mod's folder, its saved data and what it registers; other mods depend on it. Never change it once the mod is shared. |
| `Name`, `Author`, `Description`, `Website` | Shown to the player in the MODS tab. |
| `Version` | major.minor.patch. A fix is published with a new version: the game replaces an installed mod when the version differs. |
| `ApiVersion` | The API the mod was built for. A mod built for another major version of the API is refused, and the loading screen says so. |
| `Dependencies` | The mods it needs, loaded before it: `"OtherMod"`, or `"OtherMod>=1.2"`. If one is missing or too old, the mod is not loaded and the loading screen says why. |

```csharp
public override string Website => "https://example.org/my-mod";
public override string[] Dependencies => new[] { "OtherMod>=1.2" };
```

## When a mod fails

An exception in a mod is written once to `Mods/mods.log`, with its stack, and the game goes on. A sprite type that
fails is removed, a screen that fails closes, a behavior that fails stops and the game's own takes over. A mod that
fails in `Load` keeps the game on its loading screen, which shows the error.

## The rules that matter

A mod never contains the original game's files, takes its randomness from `Game.Random`, and reads the buttons
from the game. The full list, and why: [Rules and limits](Rules-and-Limits).
