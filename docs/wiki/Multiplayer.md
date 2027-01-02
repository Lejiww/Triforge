# Multiplayer

There are two ways of playing together, and a mod may care for one, the other, both or none:

- **Several players in one file**: two to four Links in the same game, on one computer (a view each, or all on one screen) or each on
  their own device on the same network. See the next part. A mod that does nothing about it already works.
- **Each in their own file, joined to a server**: the rest of this page.

## Several players in one file

`Game.Link` is one Link at a time. In an event about Link (hurt, an item, a button...), and in what an enemy does with the Link it aims at,
it is the one it happens to. The rest of the time it is the one the game follows, usually the first player. So a mod made for one player
needs no change, unless it looks for Link by itself: a trap, an enemy of its own, a mark over his head.

```csharp
Game.Events.Frame.Ended.Subscribe(_ =>
{
    var spikes = new Box(1200, 640, 32, 32);
    foreach (var player in Game.Players.Links)                 // one player alone: a list of one
        if (!player.IsDown && player.HitBox.Overlaps(spikes))
            player.Do(link => link.Damage(8));                 // Game.Link is that one until it is over
});
```

| In `Game.Players` | What it is |
|---|---|
| `Links` | Every Link of the file ([LinkPlayer](LinkPlayer)): number, color, place, hearts, magic, whether they are down. |
| `Current` | The one `Game.Link` is now. |
| `Elsewhere` | The players who are in another place of the world, for a map or a card: number, color, name, head, hearts, magic, room or area, place on the world's map. |
| `GoTo(number)`, `CanGoTo(number)` | Takes this device's player to another one, wherever they are; whether he can now, or why not. |
| `Nearest(x, y)` | The closest one standing: who an enemy of yours should go for. |
| `StayTogether` | On several devices, the players go everywhere together, as around one screen. For a rule whose figures must be the same for all. |
| `HaveViews` | Each player of this device has a view of their own (a split screen). |
| `ShareOnePicture` | All see one picture for now, what the game's own camera shows ([a scene for everybody](#a-scene-for-everybody)). |
| `InOnePicture` | They chose one picture for all: each one's hearts have a corner of it ([whose corner is it](#whose-corner-is-it)). |
| `SpectatorControls` | Those who are out have the game's buttons for it; false: they are the mod's. |
| `AddComputer(color, name)`, `Computers` | [A player the computer plays](#a-player-the-computer-plays), and those there are. |

What each one has of their own: their place, hearts, magic, item in hand, color. What belongs to all: the items found, rupees, bombs, arrows,
keys, the hearts' number, the story. A player with no heart left lies there five seconds, then comes back beside another one.

### A player who is out

Your mod can decide otherwise. `Player.GettingUp` comes as one of them is about to stand again, or as somebody comes into the game:

```csharp
int lives = 3;
Game.Events.Player.GettingUp.Subscribe(e =>
{
    if (e.IsNew)
        return;                                                // somebody comes into the game
    if (lives > 1)
        lives--;                                               // they stand again, with three hearts (e.Health)
    else
        e.StaysOut = true;                                     // they watch the others until the end
});
```

Who is out becomes a spectator: no Link of theirs in the world, nothing they can touch. They follow one of those who stand (L and R: another one), look
around the whole room or area with the cross, and show a place to everybody with Y. Triforge tells them their buttons. `IsSpectator` says it, `Watch()` puts
somebody out at once, and `GetUp(health)` brings them back. When nobody stands any more, the game ends as usual.

Your mod can give them something else to do. With `SpectatorControls` false the game leaves their buttons alone, and they come as ever through `Input.ReadOther`
(those of the first player through `Input.Read`). `Device`, `ButtonName` and `DrawButton` say what that player has in hand:

```csharp
using Triforge.Presentation.Ui;

Game.Events.Game.FileStarted.Subscribe(_ => Game.Players.SpectatorControls = false);   // until the title
Game.Events.Input.ReadOther.Subscribe(e =>
{
    if (e.Player.IsSpectator && (e.Pressed & Buttons.A) != 0)
        Game.Link.Heal(8);                                     // a heart from the one who is out
});
Game.Ui.Hud.AddFixed(p =>
{
    foreach (var player in Game.Players.Links)
        if (player.IsSpectator && !player.IsComputer)
        {
            float x = 20 * p.S, y = p.Height - 30 * p.S * player.Number;
            x += player.DrawButton(p, Buttons.A, x, y) + 6 * p.S;
            p.Text("Give a heart", x, y - 10 * p.S, UiTheme.Text);
        }
});
```

### One falls, the others stay

A hole with a room below takes everybody along, as a door does. `Player.FallingBelow` comes as one of them falls, and your mod can keep the others where they are:

```csharp
Game.Events.Player.FallingBelow.Subscribe(e =>
{
    e.StaysHere = true;                                        // e.Player alone is gone...
    e.Frames = 180;                                            // ...for three seconds,
    e.Health -= 8;                                             // and comes back with a heart less (one eighth at least)
});
```

Meanwhile `FellBelow` is true for them: out of sight, and nothing can touch them. Then `GettingUp` comes for them, with its own `FellBelow`, and they stand beside the nearest of the
others. `GetUp(health)` ends the waiting, `FallOn()` lets everybody fall after all. The last one who stands always falls, and everybody with them; a player alone never hears of it.

### A player the computer plays

Your mod can bring in a Link of its own among the players, and say which buttons he holds. He walks, fights and is hurt as any other:

```csharp
ComputerPlayer guest = null;
Game.Events.World.RoomEntered.Subscribe(_ => guest ??= Game.Players.AddComputer(PlayerColor.Purple, "Hortensia"));   // null: four play already
Game.Events.Game.Reset.Subscribe(_ => guest = null);           // (everybody leaves at the title)
Game.Events.Frame.Ended.Subscribe(_ =>
{
    if (guest?.Link is not { IsDown: false } him)
        return;
    var you = Game.Players.Links[0];                           // he walks up to the first player, and strikes now and then
    var held = Buttons.None;
    if (you.X - him.X > 24) held |= Buttons.Right;
    if (him.X - you.X > 24) held |= Buttons.Left;
    if (you.Y - him.Y > 24) held |= Buttons.Down;
    if (him.Y - you.Y > 24) held |= Buttons.Up;
    if (Game.World.FrameCounter % 64 < 2) held |= Buttons.B;
    guest.Held = held;
});
```

- `Link` is null until he is in the game: a frame after `AddComputer`, or as soon as the first player stands free. He leaves with `Leave()`.
- The picture, the HUD and the menus are those of the people who play: no view for him, no camera that stands back. He may walk out of the picture; keep him near.
- He takes one of the four places. Somebody who comes later takes a free one; with four, nobody can come.
- He is one of `Game.Players.Links`, with `IsComputer`. Your `GettingUp` and `FallingBelow` come for him too.
- His buttons go the way the others' do: a replay has them, and the other devices of the network get them from the one that has the game. There, what your mod says is not heard.
- A state has him: one loaded from before he came says `IsThere` false. `Game.Players.Computers` has those who are there now.

`Disguise` gives any Link another color for a while, a player alone too: `Game.Players.Links[0].Disguise = PlayerColor.Gold;`, and null is his own again.

### A scene for everybody

Each player has a view of their own, or one that stands back to have all in it. A scene your mod leads is for all of them at once:

```csharp
new Cutscene()
    .Do(() => Game.Players.ShareOnePicture = true)             // one picture, as near as with one player
    .CameraTo(Game.Link.X, Game.Link.Y - 160, speed: 2)
    .Wait(90)
    .CameraBack()
    .Do(() => Game.Players.ShareOnePicture = false)            // each has the view they had
    .Start();
```

Where the players chose one picture for all, it comes nearer by itself as the scene starts, and stands back again after it. Without a cutscene they go on playing meanwhile. `Game.Camera.ZoomTo(0.5)` stands back as far as it goes: nearly a whole room of 512 x 512 pixels. `Picture()` is each one's Link as the game drew him this frame, for a mod that draws them somewhere else.

### Whose corner is it

Where the players chose one picture for all of them (`InOnePicture`), each one's hearts, magic and item are in a corner of it: players 1 and 2 at the top left and right, 3 and 4 at the bottom left and right. What your mod
puts in a corner looks first whether it is free:

```csharp
var sign = context.LoadImage("sign.png");                      // 24 x 8
Game.Events.Frame.Ended.Subscribe(_ =>
{
    bool isTaken = Game.Players.InOnePicture && Game.Players.Links.Any(player => player.Number == 3 && !player.IsComputer);
    if (!isTaken)
        Game.Graphics.DrawScreen(sign, 0, 8, 208);             // the bottom left
});
```

On a split screen it is false: each view has the HUD of the one it follows, at its usual places.

### A view from farther away

On a split screen, `ViewZoom` lets one player's own picture stand back, down to 0.5, twice as much of the world each way. One who watches sees the whole room that way, and the others' views stay as they are:

```csharp
Game.Events.Frame.Ended.Subscribe(_ =>
{
    foreach (var player in Game.Players.Links)
        player.ViewZoom = player.IsSpectator ? 0.5f : 1;
});
```

It goes there in half a second, and no farther than the place shows. All that shows is awake, so set it by what happens in the game, never by the window or the clock. In one picture for everybody it does nothing.

### In one player's view only

What a mod draws shows in every view of a split screen. For one player alone, `Game.Graphics.DrawFor` takes the pictures in the game's own pixels, and `Game.Players.Viewer` says whose view
a drawing at the window's size is made for:

```csharp
using Triforge.Presentation.Ui;

var sign = ModImage.Load("sign.png");
Game.Events.Frame.Ended.Subscribe(_ =>
{
    foreach (var player in Game.Players.Links)
        if (player.IsSpectator)
            Game.Graphics.DrawFor(player, () => Game.Graphics.DrawHud(sign, 0, 128 - sign.Width / 2, 190));
});
Game.Ui.Hud.AddFixed(p =>
{
    if (Game.Players.Viewer is { IsSpectator: true })
        p.Text("You are the tower now", 20 * p.S, p.Height - 40 * p.S, UiTheme.Text);
});
```

With each on their own device it is the same: the one it is for sees it, the others do not. In one picture for everybody `Viewer` is null, and what `DrawFor` draws is there for all to see.

Nobody has to give a name: around one screen `Name` is empty, and the color says who is who. On several devices it is the name the player wrote, else
their device's. Two players may have the same one, and it may change at any time: for what you show, never for what the game does.

On several devices, the players talk with small pictures, phrases and a few words over their Links
([Controls](Controls#talking-to-the-other-players)): a mod has nothing to do for it.

`Input.Read` is about the first player's buttons. The others' come one after the other in `Input.ReadOther`, and `Held` tells what one of them holds
now. In both, `MapButton` is the button that opens the map for that player: X, or Select while X uses an item. The items (`Player.ItemUsing`) come for every player already:

```csharp
Game.Events.Input.ReadOther.Subscribe(e =>
{
    if ((e.Held & ~e.Previous & Buttons.L) != 0)
    {
        e.Player.Do(link => link.Damage(8));
        e.Held &= ~Buttons.L;                                  // the game does not see that button
    }
});
```

The game's maps show every player, in their color, and so do the maps the engine draws for a mod's world or dungeon. A map your mod draws itself
can do the same with `Head` (their head, 16 x 16) and `Room` (the room they are in; null outdoors):

```csharp
void DrawPlayers(int mapX, int mapY)                          // a map at 1 pixel for 16 of the world
{
    foreach (var player in Game.Players.Links)
        Game.Graphics.DrawScreen(player.Head, 0, mapX + player.X / 16 - 8, mapY + player.Y / 16 - 8);
}
```

With one screen for all, the camera stands back as the players spread out, up to about twice as far, and comes back as they gather. A mod has
nothing to do; `Game.Camera.Zoom` says how far it is.

What a mod draws in the world shows in each player's view, at its place there; what it puts on the HUD shows in each view too. Its cards and its
screens show once, over the whole window.

On the same network, every device runs the same game at the same time, mods too: a mod must do the same thing everywhere. Use `Game.Random`,
never the clock of the computer or a file of its own, to decide what happens in the game.

## Each in their own file

Triforge plays together in the manner of Minecraft: one game is the **server**, the others join it. Every mod has
two parts, and the engine makes them talk whether the player is alone, hosting or joined.

- The **server part** (`LoadServer`) decides the mod's world: what the weather is, where a treasure lies, who won.
- The **player part** (`Load`) runs on every player's PC: it shows what the server decided and asks it for things.

Playing alone, the game is its own server and messages arrive at once: a mod written this way works alone and
together with the same code.

### The two parts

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

### Messages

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

### The players

```csharp
foreach (var player in Game.Players.All)
    context.Log($"{player.Name} ({player.Color}), ping {player.Ping} ms, here: {player.IsHere}");
Game.Players.Joined.Subscribe(player => Game.Texts.Show($"{player.Name} is here!"));
Game.Players.ShowsLinks = true;          // the other players' Links drawn where they play the same place
```

`Game.Time` and `Game.Weather` are the server's: the same for everyone.

### The rules of playing together

- Nothing but messages goes over the network: never a file. Each player has the game and the mods themselves.
- Joining needs the same game and exactly the same mods at the same versions; a difference is refused, with a
  line for each.
- A player speaks only for themselves; the server checks. Never trust what a player part sends: check it in the
  server part.
- A dedicated server loads the same mods and runs their server parts with no player of its
  own: a server part must never need `Game.Link` or the screen. `server.IsDedicated` says so; `server.Command`
  adds a command to its console.

### Lower down

`Game.Net` is the session itself, for the mods that need more: typed messages between players, actors shared with
their look ([NetSession](NetSession)), the games heard on the local network, a transport of one's own.

## Good to know

- Test alone first: the two parts run in the same game and talk at once.
