# Data files

Much of a mod can be written with no code: the `.json` files of its `Data` folder are read when the mods are
loaded and applied through the API. They are read again while the game runs, each time one changes: save the file,
look at the game.

## What a file holds

```json
{
  "types": {
    "Octorok": {
      "health": 12,
      "touchDamage": 2,
      "look": { "image": "Content/slime.png", "frameWidth": 16, "frameHeight": 16, "frameTime": 10, "mirror": true },
      "behavior": { "chase": { "speed": 16 } }
    }
  },
  "enemies": {
    "Slime": {
      "health": 6,
      "contactDamage": 1,
      "look": { "image": "Content/slime.png", "frameWidth": 16 },
      "behavior": { "near": { "range": 80, "near": { "chase": { "speed": 12 } }, "far": { "wander": { "speed": 6 } } } }
    }
  },
  "spawns": [
    { "area": "LinksHouse", "type": "Slime", "x": 360, "y": 260 },
    { "room": "LinksHouse", "type": "Octorok", "x": 300, "y": 300 }
  ],
  "texts": { "SignLostWoods": "Ah, [Name]!" },
  "engineTexts": { "pause.continue": "Back to it" },
  "palettes": { "MainSprites": { "3": "#FF0000" } }
}
```

| Section | What it does |
|---|---|
| `types` | Changes a type that exists: a sprite of the game (by its name), an ancilla, or a mod's own. `health`, `touchDamage`, `look`, `behavior`. |
| `enemies` | New enemies of this mod, made from the file. Give a `look`: the type draws nothing itself. With no `behavior` it stays in place. |
| `spawns` | Puts a type in a room or an area, by their names, each time Link comes in (`x`, `y` in the place's pixels). |
| `texts` | The messages of the text box, by name ([MessageId](MessageId)). |
| `engineTexts` | The engine's own texts, by key. |
| `palettes` | Colors of a palette, by name ([PaletteId](PaletteId)) then by color number. |
| `sheets` | A graphics sheet replaced by a picture and its colors (`"sprite Moldorm"`, `"background KakarikoArea1"`: [SpriteSheetId](SpriteSheetId), [BackgroundSheetId](BackgroundSheetId)). |

## Behaviors, in a file

One name with its numbers, a name alone (`"still"`), or a list of them:

| Behavior | Its numbers |
|---|---|
| `original` | The game's own. |
| `still` | |
| `chase`, `flee` | `speed` |
| `keepDistance` | `min`, `max`, `speed` |
| `wander` | `speed`, `radius`, `turnEvery` |
| `patrol` | `speed`, `loop`, `points` (a list of `[x, y]`) |
| `shoot` | `type`, `every`, `speed`, `range` |
| `all` | `parts` (a list of behaviors) |
| `near` | `range`, `near`, `far` (two behaviors) |

They are the same as in code: [Behaviors](Writing-Behaviors).

## Writing them

- Comments and trailing commas are allowed.
- The game's things are written by their names in the API (`"LinksHouse"`, `"Octorok"`); numbers may be written in
  hexadecimal as text: `"0x5C"`.
- Colors are `"#RRGGBB"` or `"#RRGGBBAA"`.
- Pictures are paths from the mod's folder: `"Content/slime.png"`.
- A bad entry is written to `Mods/mods.log` with its place (`Data/enemies.json: enemies.Slime: why`) and skipped;
  the rest is applied.

## Reloaded as the game runs

When a file of `Data` changes, or a picture of `Content`, what the file gave is undone and the file applied again:
it always gives what it says now. A file deleted gives nothing. From code:

```csharp
Game.Data.Definitions.Applied.Subscribe(e => context.Log($"{e.Path}: {e.Problems.Count} problem(s)"));
foreach (string file in Game.Data.Definitions.Files)
    context.Log(file);
Game.Data.Definitions.ReloadAll();
```

In the debug mode, the inspector's Data tab lists the files and their problems ([Debug tools](Debug-Tools)).

## Your own files

A mod reads its own files as it likes: `context.PathOf("Data/levels.txt")` gives the full path of a file of the
mod's folder.

## Files of the player

A mod asks the player for a file, or offers them one to keep, with [Game.Ui.Files](PlayerFiles). On a computer the
game shows the folders on a screen of its own, for the controller as for the mouse; on a phone the system's screen
opens. The mod only gets the file the player chose.

```csharp
Game.Ui.Files.Choose("Choose a map", new[] { ".map" }, (name, bytes) => context.Log($"{name}: {bytes.Length} bytes"));
Game.Ui.Files.Keep("my level.map", new byte[] { 1, 2, 3 }, name => context.Log($"kept as {name}"));
```

A mod that names the kinds of files it opens gets those the player opens with Triforge from outside, or drops on
the window. The launcher offers the profiles that have the mod, starts the game, and the game gives the file:

```csharp
public sealed class MapsMod : Mod
{
    public override string Id => "Maps";
    public override string Name => "Maps";
    public override Version Version => new(1, 0, 0);
    public override string Author => "You";
    public override string[] Opens => new[] { ".map" };

    public override void Load(ModContext context) =>
        Game.Events.Program.FileGiven.Subscribe(e =>
        {
            if (e.Kind != ".map")
                return;
            e.Handled = true;   // taken: the other mods leave it alone
            context.Log($"{e.Name}: {e.Bytes.Length} bytes");
        });

    public override void LoadServer(ModServer server) { }
}
```

Treat such a file as anything from outside: check it before using it, and say on the screen what is wrong with one that
cannot be read. A file of more than 64 MB is not given.
