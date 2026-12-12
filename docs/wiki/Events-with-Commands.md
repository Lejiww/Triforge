# Events with commands

`Game.Scripts` ([GameScripts](GameScripts)) runs lists of commands: show a text, give an item, set a switch, wait,
branch. They are the events the GD Editor writes, in the manner of RPG Maker; a mod runs them from code, or loads
a whole book of them.

The API comes first: everything the GD Editor does, a mod does too. The editor is the same thing for those who do
not write code.

## Running commands

```csharp
Game.Scripts.Run(new[]
{
    new EventCommand("text", "Thank you, [Name]."),
    new EventCommand("rupees", null, 50),          // fifty rupees more
    new EventCommand("fullheal"),
});
```

An [EventCommand](EventCommand) is an operation, a text for those that have one, and numbers. `Game.Scripts.Commands`
lists every kind with its name, its group and what its numbers mean; `Describe` writes one in words.

```csharp
foreach (var kind in Game.Scripts.Commands)
    context.Log($"{kind.Op}: {kind.Name}");
context.Log(Game.Scripts.Describe(new EventCommand("text", "Hello")));
```

| Group | Commands |
|---|---|
| Messages | `text`, `message`, `gamewords`, `choices`, `shop`, `inn` |
| Flow | `if`, `loop`, `break`, `label`, `jump`, `wait`, `waitkey`, `inputnumber`, `timer`, `callevent`, `common`, `exit`, `comment`, `savemenu`, `title`, `gameover`, `endgame` |
| Game progress | `switch`, `variable`, `selfswitch` |
| Link | `item`, `itemlevel`, `equip`, `ownitem`, `gamegift`, `follower`, `rupees`, `hearts`, `fullheal`, `maxhearts`, `magic`, `bombs`, `arrows`, `keys` |
| The world | `doors`, `tile`, `chest`, `boss`, `story`, `dungeonitem`, `prize` |
| Places and sprites | `transfer`, `memorize`, `recall`, `sprite`, `waitenemies`, `erase`, `balloon`, `look` |
| Movement | `route`, `waitroutes` |
| Sound and screen | `sound`, `soundfile`, `music`, `musicfile`, `musicvolume`, `memorizemusic`, `resumemusic`, `flash`, `tint`, `shake`, `fade`, `weather`, `picture`, `movepicture`, `erasepicture`, `camera` |

## Switches and variables

Switches (on or off) and variables (numbers) are the story's memory. They are kept in the game file.

```csharp
const int BridgeBuilt = 1, Visits = 1;

if (!Game.Scripts.Switch(BridgeBuilt))
{
    Game.Scripts.SetSwitch(BridgeBuilt, true);
    Game.Scripts.SetVariable(Visits, Game.Scripts.Variable(Visits) + 1);
}
```

## A person who tells the story

```csharp
const int WardenBeaten = 1;
var elder = Game.Actors.Spawn(PersonId.Sahasrahla, Game.Link.X + 32, Game.Link.Y);
if (elder != null)
{
    elder.LooksAtLink = true;
    elder.Talked.Subscribe(() =>
    {
        if (!Game.Scripts.Switch(WardenBeaten))
            Game.Scripts.Run(new[]
            {
                new EventCommand("text", "A Warden has taken the Hollow, [Name]."),
                new EventCommand("text", "It fears the old Bell."),
            });
        else
            Game.Scripts.Run(new[]
            {
                new EventCommand("text", "The Hollow is quiet again. Thank you."),
                new EventCommand("endgame"),
            });
    });
}
```

## A whole book of events

An [EventBook](EventBook) holds the events of the maps and the common events (called by a command, or run on their
own while a switch is on). The GD Editor writes one beside its game data; a mod loads its own from a file of its
folder.

```csharp
Game.Scripts.UseFile(context.PathOf("Data/events.json"));
Game.Scripts.CallCommon("Open the gate");  // the common event of that name, now (or by its number: CallCommon(3))
```

## Good to know

- Commands run one after the other over several frames: a text waits for the player. `Game.Scripts.IsRunning` says
  whether a list is running.
- For a scene led step by step in code, a [Cutscene](Story-and-Cutscenes) is often simpler.
