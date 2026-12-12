# Behaviors

A behavior makes an actor act, each frame it is active, **in place of** the game's own code. Put one on a type
(all its actors: a game type, a mod's type, an ancilla type) or on a single actor.

## Ready ones

[Behaviors](Behaviors) has the common moves, to use as they are or to put together.

```csharp
// wanders far from Link; near him, keeps its distance and shoots
Game.Enemies[EnemyId.Moblin].Behavior = Behaviors.Near(96,
    near: Behaviors.All(
        Behaviors.KeepDistance(48, 80, 12),
        Behaviors.Shoot(Game.Projectiles[ProjectileId.OctorokRock], every: 40, speed: 24)),
    far: Behaviors.Wander(8));

// one actor only: a patrol around three points
var guard = Game.Enemies[EnemyId.Octorok].Spawn(Game.Link.X + 48, Game.Link.Y);
if (guard != null)
{
    int x = guard.X, y = guard.Y;
    guard.Behavior = Behaviors.Patrol(16, loop: true, (x, y), (x + 64, y), (x + 64, y + 64));
}
```

| Behavior | What the actor does |
|---|---|
| `Still()` | Stays where it is. |
| `Chase(speed)`, `Flee(speed)` | Goes to Link, or away from him (or from another target). |
| `KeepDistance(min, max, speed)` | Stays between two distances. |
| `Wander(speed, radius, turnEvery)` | Walks around where it appeared. |
| `Patrol(speed, loop, points...)` | Walks from point to point. |
| `Shoot(projectile, every, speed)` | Shoots at Link every so many frames. |
| `All(parts...)` | Several at once. |
| `When(test, then, otherwise)`, `Near(range, near, far)` | One or the other. |
| `Original` | The game's own behavior. |

## The game's behavior, and yours

`RunOriginal()` runs the game's behavior for this frame (for a mod's sprite: its type's `Update`): before yours,
after it, or in place of it. `RunOriginal(move: false)` does the same and leaves the actor where it is. Without
it, a game sprite is neither drawn nor hurt by the game.

## States

[StateBehavior](StateBehavior) is a behavior made of named states: each a function run every frame, with the time
spent in the state and a way to go to another.

```csharp
Game.Enemies[EnemyId.Octorok].Behavior = new StateBehavior("watch")
    .On("watch", s =>
    {
        s.Actor.RunOriginal();                       // the game's Octorok
        if (s.Actor.DistanceTo(Game.Link) < 64) s.Go("charge");
    })
    .On("charge", s =>
    {
        s.Actor.RunOriginal(move: false);            // drawn, attacking and hurt by the game; moved by us
        s.Actor.SetVelocityToward(Game.Link, 24);
        s.Actor.Step();                              // moves, and stops at walls as the game's sprites do
        if (s.Time >= 60) s.Go("watch");
    })
    .WhenDamaged((s, damage) => s.Go("watch"));
```

## Your own

Derive from [Behavior](Behavior), or from `Behavior<Enemy>`, `Behavior<Ancilla>`... for one class of actor.
`Update` is the only method to write; `Start`, `Stop`, `Damaged` and `Died` are there when needed, and `Data<T>`
gives each actor its own data.

```csharp
public sealed class Orbit : Behavior<Enemy>
{
    private sealed class Turn { public double Angle; }

    public override void Update(Enemy enemy)
    {
        enemy.RunOriginal(move: false);
        var turn = Data<Turn>(enemy);
        turn.Angle += 0.05;
        enemy.X = Game.Link.X + (int)(Math.Cos(turn.Angle) * 48);
        enemy.Y = Game.Link.Y + (int)(Math.Sin(turn.Angle) * 48);
    }

    public override void Damaged(Enemy enemy, int amount) => Data<Turn>(enemy).Angle += Math.PI;
}
```

```csharp
Game.Enemies[EnemyId.Keese].Behavior = new Orbit();

// or with no class at all
Game.Enemies[EnemyId.Stalfos].Behavior = Behavior.From(actor =>
{
    actor.RunOriginal();
    if (actor.DistanceTo(Game.Link) < 24) actor.SetVelocityAwayFrom(Game.Link, 32);
});
```

## Taking a behavior away

```csharp
Game.Enemies[EnemyId.Octorok].Behavior = null;      // the game's own again
```

## Good to know

- An actor's own behavior comes before its type's. `ActiveBehavior` says which one runs.
- A behavior that throws is written to `Mods/mods.log` and stops; the game's behavior takes over.
- For anything that changes the game, take chance from `Game.Random`, never `System.Random`
  ([Rules and limits](Rules-and-Limits)).
