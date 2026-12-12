# Your first mod

This page starts from the mod the template made ([Getting started](Getting-Started)) and adds one thing at a time.
Every example here is built against the game before the page is published.

## The mod's class

A mod is one class deriving from [Mod](Mod). The game makes one instance of it when it starts.

```csharp
using Triforge.Api;

public sealed class MyMod : Mod
{
    public override string Id => "MyMod";            // its name for the game: letters, digits, _ ; never change it once shared
    public override string Name => "My mod";         // its name for the players
    public override Version Version => new(1, 0, 0);
    public override string Author => "Me";
    public override string Description => "What it does, in a sentence.";

    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext context)
    {
        Log("Hello from MyMod");
    }
}
```

- `Id`, `Name`, `Version`, `Author` and `Description` are required: a mod without them does not load, and the
  loading screen says why.
- `Load` runs once, after the game's data is read. It is where a mod subscribes to events and registers what it
  adds. `context` is the mod's own [ModContext](ModContext): its folder, its log, its settings.
- `LoadServer` is the mod's part on the server. Every mod has one; it stays empty until the mod decides something
  all players must see the same ([Multiplayer](Multiplayer)).
- `Log` writes to `Mods/mods.log`, shown live in the dev panel.

## React to the game

Everything that happens is an event under `Game.Events`, or on the object it happens to.

```csharp
Game.Events.World.RoomEntered.Subscribe(e => context.Log($"Link is in {e.Room.Name}"));
Game.Events.World.AreaEntered.Subscribe(e => context.Log($"Link is in {e.Area.Name}"));
Game.Link.Damaged.Subscribe(e => context.Log($"Link lost {e.Amount}"));
```

More in [Events](Events); the whole list is [Every event](Events-Index).

## Change the game

`Game` gives the game's things by name. Changing a number is one line.

```csharp
Game.Enemies[EnemyId.Octorok].Health = 12;               // every Octorok, from now on
Game.Link.Rupees += 50;
Game.Sound.PlayEffect(SoundEffect.Secret);
foreach (var enemy in Game.Actors.Enemies.Alive.Near(Game.Link, 48))
    enemy.SetVelocityAwayFrom(Game.Link, 16);
```

Things are named, never numbered: `EnemyId.Octorok`, `SoundEffect.Secret`, `AreaId.Kakariko`. Your editor lists
them as you type; [Every enum](Enums-Index) lists them all.

## Say something

```csharp
var welcome = Game.Texts.Add("Welcome home, [Name]!");
Game.Events.World.RoomEntered.Subscribe(e =>
{
    if (e.Room.Id == RoomId.LinksHouse)
        welcome.Show();
});
```

The text opens in the game's own text box. `[Name]` is the player's name; see [Texts](Texts).

## Remember things

A mod keeps two kinds of values:

- `context.Settings`: the player's choices, for every game file;
- `context.FileData`: the progress of the game file being played. It is saved with the game, and comes back with a
  save state.

```csharp
int visits = context.FileData.Get("visits", 0);
Game.Events.World.RoomEntered.Subscribe(e =>
{
    if (e.Room.Id != RoomId.LinksHouse) return;
    visits++;
    context.FileData.Set("visits", visits);
    if (context.Settings.Get("announce", true))
        context.Log($"Home, visit {visits}");
});
```

## Draw a picture

Put a PNG in the project's `Content` folder: any size, any colors, cut in frames of the size you give. A mod draws
between two frames of the game, and what it draws lasts one frame: draw again each frame.

```csharp
var star = context.LoadImage("Content/star.png", 16, 16);    // frames of 16 x 16
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (!Game.World.IsPlaying) return;
    int frame = (int)(e.Frame / 8 % star.FrameCount);
    Game.Graphics.DrawWorld(star, frame, Game.Link.X, Game.Link.Y - 24);
});
```

`DrawWorld` takes world pixels, `DrawScreen` the screen's. More in [Graphics](Graphics).

## Content with no code

`Data/example.json` in the template changes the game with no C# at all, and is read again while the game runs
each time the file is saved:

```json
{
  "types": {
    "Octorok": { "health": 6 }
  }
}
```

See [Data files](Data-Files).

## Try it

Press Play. The dev panel shows the mod loaded and each of its log lines. In the game, **Ctrl+I** opens the
inspector (actors, Link, the place, the texts) and **F3** the debug overlay. See [Debug tools](Debug-Tools).

## Where next

- [How a mod works](How-a-Mod-Works): the order things run in, and the rules.
- [Actors](Actors) and [Behaviors](Writing-Behaviors): the living things of the game.
- [The world](The-World): rooms, areas, entrances.
- [A complete game](A-Complete-Game): everything together.
