# Modding Triforge

Triforge lets you change *The Legend of Zelda: A Link to the Past* with **mods**. A mod is a small C# library. The game loads it when it starts and gives it one entry point, `Game`, with
everything in the game under it as objects: Link, the enemies, the rooms, the texts, the graphics, the sound, the
story.

```csharp
using Triforge.Api;

public sealed class HealAtHome : Mod
{
    public override string Id => "HealAtHome";
    public override string Name => "Heal at home";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Me";
    public override string Description => "Link's house heals three hearts.";

    public override void LoadServer(ModServer server) { }   // nothing here is decided by the server

    public override void Load(ModContext context)
    {
        Game.Events.World.RoomEntered.Subscribe(e =>
        {
            if (e.Room.Id == RoomId.LinksHouse)
                Game.Link.Heal(8 * 3);
        });
    }
}
```

With no mod, the game plays as the original does. What mods add exists only for them.

## Start here

1. [Getting started](Getting-Started): install the mod kit, create a mod, press Play.
2. [Your first mod](Your-First-Mod): the mod's class, events, settings, saved values, a text, a picture.
3. [How a mod works](How-a-Mod-Works): when its code runs, what it may reach, the rules that keep the game sound.

## Guides

| Guide | What it covers |
|---|---|
| [Events](Events) | Listening to the game, stopping what is about to happen. |
| [Actors](Actors) | Link, enemies, bosses, people, shots: reading them, changing them, making them appear. |
| [Behaviors](Writing-Behaviors) | How actors act: the ready ones, states, your own. |
| [New enemies and bosses](New-Enemies-and-Bosses) | A sprite type of your own, drawn and driven by the mod. |
| [Texts](Texts) | The game's messages, your own, the engine's screens. |
| [Graphics](Graphics) | Pictures, the game's sheets and palettes, looks, Link's look, sky and light. |
| [Sound](Sound) | Effects, music, loops, files, send buses. |
| [The world](The-World) | Rooms, areas, tiles, entrances, dungeons, worlds of your own. |
| [Items and the game file](Items-and-the-Game-File) | Link's items, new items, the saved game's values, shops. |
| [Story and cutscenes](Story-and-Cutscenes) | The main story's rules, starting points, the ending, cutscenes, the camera. |
| [Events with commands](Events-with-Commands) | Switches, variables and command lists, as the GD Editor writes them. |
| [Screens and menus](Screens-and-Menus) | Settings pages, your own screens, the player's controls. |
| [Data files](Data-Files) | Content written as JSON, read again while the game runs. |
| [Multiplayer](Multiplayer) | The server part of a mod, messages, shared values, staying deterministic. |
| [A complete game](A-Complete-Game) | Small Quest: a whole game written with the API alone. |
| [Debug tools](Debug-Tools) | The debug mode, the inspector, the overlay, the dev panel, launch settings. |
| [Bug reports and replays](Bug-Reports-and-Replays) | Loading a player's report, finding the bug, checking the fix on the same replay. |
| [Publishing a mod](Publishing-a-Mod) | The `.tfmod` file, the catalogue step by step, updates, sharing outside the catalogue. |
| [Compatibility and versioning](Compatibility-and-Versioning) | Which mods a game loads, what the API promises, a mod's own versions. |
| [Rules and limits](Rules-and-Limits) | What every mod must respect, and what the engine cannot do yet. |

## Reference

- [API reference](API-Reference): every type and member, written from the game's libraries.
- [Every event](Events-Index) and [every enum](Enums-Index).
- [Game](Game): the entry point.
