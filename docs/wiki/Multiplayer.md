# Multiplayer

Triforge plays together in the manner of Minecraft: one game is the **server**, the others join it. Every mod has
two parts, and the engine makes them talk whether the player is alone, hosting or joined.

- The **server part** (`LoadServer`) decides the mod's world: what the weather is, where a treasure lies, who won.
- The **player part** (`Load`) runs on every player's PC: it shows what the server decided and asks it for things.

Playing alone, the game is its own server and messages arrive at once: a mod written this way works alone and
together with the same code.

## The two parts

```csharp
public sealed class Tide { public bool High { get; set; } }
public sealed class RaiseTide { }

public sealed class TideMod : Mod
{
    public override string Id => "Tide";
    public override string Name => "Tide";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Me";
    public override string Description => "The tide, the same for every player.";

    // on the server: the tide is decided here
    public override void LoadServer(ModServer server)
    {
        var tide = new Tide();
        server.Share("tide", () => tide);                          // sent to every player while it changes
        server.On<RaiseTide>("raise", (player, request) => tide = new Tide { High = true });
        server.PlayerJoined.Subscribe(player => server.Print($"{player.Name} joined"));
    }

    // on every player's PC: the tide is shown and asked for
    public override void Load(ModContext context)
    {
        context.Server.OnShared<Tide>("tide", tide => Game.Graphics.Grade.Blue = tide.High ? 1.2f : 1f);
        Game.Events.Player.Died.Subscribe(e => context.Server.Send("raise", new RaiseTide()));
    }
}
```

`LoadServer` must be written by every mod. A mod with nothing to decide leaves it empty.

## Messages

A message is any class with public properties. It is named by a key, the same on both sides.

| On the server ([ModServer](ModServer)) | What it does |
|---|---|
| `Share(key, state, perSecond)` | A state sent to every player while it changes, and whole to each player who comes. |
| `Send(key, message)`, `Send(player, key, message)` | A message to every player, or to one. |
| `On<T>(key, (player, message) => ...)` | A player's request. |
| `Frame`, `PlayerJoined`, `PlayerLeft`, `Players` | The server's time and its players. |

| On a player's PC ([ServerLink](ServerLink), `context.Server`) | What it does |
|---|---|
| `OnShared<T>(key, apply)` | The server's state, each time it changes. |
| `On<T>(key, handler)` | A message from the server. |
| `Send(key, message)` | A request to the server. |
| `IsRemote` | True when the server is another PC. |

## The players

```csharp
foreach (var player in Game.Players.All)
    context.Log($"{player.Name} ({player.Color}), ping {player.Ping} ms, here: {player.IsHere}");
Game.Players.Joined.Subscribe(player => Game.Texts.Show($"{player.Name} is here!"));
Game.Players.ShowsLinks = true;          // the other players' Links drawn where they play the same place
```

`Game.Time` and `Game.Weather` are the server's: the same for everyone.

## The rules of playing together

- Nothing but messages goes over the network: never a file. Each player has the game and the mods themselves.
- Joining needs the same game and exactly the same mods at the same versions; a difference is refused, with a
  line for each.
- A player speaks only for themselves; the server checks. Never trust what a player part sends: check it in the
  server part.
- A dedicated server loads the same mods and runs their server parts with no player of its
  own: a server part must never need `Game.Link` or the screen. `server.IsDedicated` says so; `server.Command`
  adds a command to its console.

## Lower down

`Game.Net` is the session itself, for the mods that need more: typed messages between players, actors shared with
their look ([NetSession](NetSession)), the games heard on the local network, a transport of one's own.

## Good to know

- Test alone first: the two parts run in the same game and talk at once.
