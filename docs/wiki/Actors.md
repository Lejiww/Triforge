# Actors

Everything alive in the game is an **actor**: Link, the enemies, the bosses, the people, the things to pick up, the
shots, and what Link's items put in the world (arrows, bombs, the boomerang: the *ancillas*).

There are two things to tell apart:

- a **type** is what a kind of actor is, the same for all of them: every Octorok. Types are in the registries
  (`Game.Enemies`, `Game.Bosses`...);
- an **actor** is one of them, there now. Actors are in `Game.Actors`, and Link is `Game.Link`.

## Types

| Registry | Its types | Named by |
|---|---|---|
| `Game.Sprites` | Every sprite type of the game, whatever its kind | [SpriteId](SpriteId) |
| `Game.Enemies`, `Game.Bosses` | Enemies, bosses | [EnemyId](EnemyId), [BossId](BossId) |
| `Game.Npcs` | People and animals | [NpcId](NpcId) |
| `Game.Pickups`, `Game.Props`, `Game.Hazards`, `Game.Projectiles` | Things to pick up, objects, traps, shots | [PickupId](PickupId), [PropId](PropId), [HazardId](HazardId), [ProjectileId](ProjectileId) |
| `Game.Ancillas` | What Link's items and the scenes put in the world | [AncillaId](AncillaId) |
| `Game.ModTypes` | The mods' own sprite types | their full name, `"MyMod.Slime"` |

```csharp
var octorok = Game.Enemies[EnemyId.Octorok];
octorok.Health = 12;                                   // their health as they appear
octorok.ContactDamage = 3;                             // what their touch does
Game.Enemies["green sword soldier"].Health = 8;        // by name too
octorok.Reset();                                       // the game's own numbers again

octorok.Spawned.Subscribe(e => context.Log($"{e.Actor.Name} appeared"));
Game.Bosses[BossId.Moldorm].Died.Subscribe(e => Game.Link.Heal(8 * 4));
```

A type's events (`Spawned`, `Removed`, and for what has health `Damaged` and `Died`) are for all its actors.
`Spawned` comes once the game has set the actor up: a health changed there stays.

## The actors there now

`Game.Actors` is a query, read anew each time it is walked. Its members narrow it down and can be chained in any
order.

```csharp
foreach (var enemy in Game.Actors.Enemies.Alive.Near(Game.Link, 64))
    enemy.Damage(2);

var nearest = Game.Actors.Npcs.NearestTo(Game.Link);
if (nearest != null)
    context.Log($"{nearest.Name} is {nearest.DistanceTo(Game.Link)} pixels away");

int rocks = Game.Actors.Projectiles.OfType(SpriteId.OctorokRock).Count();
bool bombOut = Game.Actors.Ancillas.OfType(AncillaId.Bomb).Any();
```

An actor is one object for one life. Once it is gone, or its slot was taken by something else (an enemy turned into
its prize), `Exists` is false and whatever comes next is another object. Check `Exists` before using an actor kept
from an earlier frame.

## What every actor has

[Actor](Actor): its place (`X`, `Y`, `Z` its height, `Floor`), its speed (`VelocityX`, `VelocityY`, `VelocityZ`),
`Facing`, `HitBox`, `Type`, `Properties` for a mod's data, and what helps to move it:

```csharp
foreach (var enemy in Game.Actors.Enemies.Alive)
{
    if (enemy.DistanceTo(Game.Link) < 40)
        enemy.SetVelocityAwayFrom(Game.Link, 16);
    else if (enemy.Touches(Game.Link))
        enemy.Kill();
}
```

- What has health ([Creature](Creature): every sprite, Link) adds `Health`, `Damage`, `Kill`, and the events
  `Damaged` and `Died`.
- A [Sprite](Sprite) adds the game's own state: `State`, `AiState`, the timers, `Frame`, `Palette`, the flags
  (`Invincible`, `Harmless`, `IsFrozen`...), `Remove`.
- An [Ancilla](Ancilla) adds `Timer`, `Step`, `Remove`.

## Link

`Game.Link` is a [PlayerCharacter](PlayerCharacter): where he is, what he is doing, his health and counters, his
items.

```csharp
var link = Game.Link;
link.Heal(8);                        // one heart: health counts in eighths of a heart
link.MaxHealth += 8;                 // one more heart container
link.Rupees = 500;
link.Magic = 128;                    // a full meter
if (link.IsBunny) link.ForceNotBunny();
context.Log($"{link.State}, facing {link.Facing}, at {link.X},{link.Y}");
```

`Damage` and `Kill` on Link go through the game: he flashes, the sound plays, the game is over when he is out of
health. His items are in [Items and the game file](Items-and-the-Game-File).

## Making actors appear

```csharp
var guard = Game.Enemies[EnemyId.Octorok].Spawn(Game.Link.X + 32, Game.Link.Y);
if (guard != null)
    guard.Health = 20;

var bomb = Game.Ancillas[AncillaId.Bomb].LaunchFromLink();      // as Link places one
var arrow = Game.Effects.ShootArrowWithoutBow();                // the game's own effects, started for a mod
```

`Spawn` gives null when the game has no free slot. `LaunchFromLink` exists for what Link's items launch (bombs,
arrows, the boomerang, the rods' shots, the lantern's fire, the Somaria block, the powder): `CanLaunch` says so.

## People

A person put in the world by a mod is a [Person](Person): he looks and walks as the game draws him, stands in
Link's way, and can be talked to.

```csharp
var hello = Game.Texts.Add("Lovely day, [Name].");
Person lady = null;
Game.Events.World.AreaEntered.Subscribe(e =>
{
    if (e.Area.Id != AreaId.LinksHouse) return;
    lady = Game.Actors.Spawn(PersonId.YoungLady, Game.Link.X + 24, Game.Link.Y + 40);
    lady.LooksAtLink = true;
    lady.Wander(32);
    lady.Talked.Subscribe(() => hello.Show());
});
```

## Next

- [Behaviors](Writing-Behaviors): how actors act.
- [New enemies and bosses](New-Enemies-and-Bosses): a sprite type of your own.
- [Graphics](Graphics): an actor's look.
