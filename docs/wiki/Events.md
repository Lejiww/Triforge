# Events

An event is a [GameEvent](GameEvent-T): `Subscribe` a handler and the game calls it each time the thing happens.
The whole list, with what each one gives: [Every event](Events-Index).

## Where they are

By subject, under `Game.Events` ([EventHub](EventHub)):

| Group | What happens there |
|---|---|
| `Game.Events.Frame` | A frame starts, a frame ended. |
| `Game.Events.Input` | The buttons are read (a mod may change them). |
| `Game.Events.Game` | A game file is started, saved, a save state loaded, the game reset, its module changed. |
| `Game.Events.World` | An area or a room entered, a room ready, a door taken, a chest opened, a dungeon entered or left. |
| `Game.Events.Player` | Link hurt, healed, dead; an item given or used; rupees, magic, gear changed. |
| `Game.Events.Sprites` | A sprite appeared, was hurt, died, was removed. |
| `Game.Events.Bosses` | A boss beaten. |
| `Game.Events.Text` | A text about to show. |
| `Game.Events.Story`, `Title`, `FileSelect`, `Menus`, `Program` | The story's steps, the title screen, the file select, the menus, the program itself. |
| `Game.Events.Time`, `Game.Events.Weather` | The hour, the day, the season, the weather changed. |

And on the objects themselves: a type's events are for all its actors, an actor's for that one.

```csharp
Game.Events.World.RoomEntered.Subscribe(e => context.Log($"Link is in {e.Room.Id}"));
Game.Enemies[EnemyId.Octorok].Died.Subscribe(e => Game.Link.Rupees += 5);     // any Octorok
Game.Link.Damaged.Subscribe(e => context.Log($"Link lost {e.Amount}"));        // Link himself
```

## Stopping what is about to happen

Events named as something about to happen (`BeforeDamage`, `ItemGiving`, `ItemUsing`, `EntranceEntering`...) let a
handler change it, or stop it with `Cancel`.

```csharp
// Link takes half the damage, and none at all from a hammer
Game.Events.Player.BeforeDamage.Subscribe(e =>
{
    if (e.ByHammer) e.Cancel = true;
    else e.Amount = Math.Max(1, e.Amount / 2);
});
```

## The buttons

`Game.Events.Input.Read` is raised as the game reads the buttons of the frame, before its logic. It is the one
place to read them: it gives the buttons the game plays with, those of a replay too. A mod may change `Held`.

```csharp
Game.Events.Input.Read.Subscribe(e =>
{
    if ((e.Pressed & Buttons.Select) != 0)
        context.Log("Select was pressed this frame");
    e.Held &= ~Buttons.Y;            // Y does nothing while this mod runs
});
```

## Every frame

```csharp
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (e.Frame % 60 == 0 && Game.World.IsPlaying)
        Game.Link.Magic = Math.Min(128, Game.Link.Magic + 1);   // a little magic back every second
});
```

## Stop listening

`Subscribe` gives back what ends the subscription.

```csharp
IDisposable listening = null;
listening = Game.Events.World.AreaEntered.Subscribe(e =>
{
    context.Log("The first area entered");
    listening.Dispose();
});
```

## Good to know

- Handlers run on the game's thread, at the end of the frame (`Input.Read` apart). No lock is needed.
- A handler that throws is written once to `Mods/mods.log`; the game goes on.
- An event raised by a save state loaded (`Game.Events.Game.StateLoaded`) tells a mod its own fields may be stale:
  read them again from its `FileData`.
