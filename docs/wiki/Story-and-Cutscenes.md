# Story and cutscenes

`Game.Story` ([GameStory](GameStory)) holds the main story's rules: where it stands, how a new game file starts,
what each step of it allows, and how it ends.

## Where the story stands

```csharp
if (Game.Story.Progress >= StoryProgress.ZeldaRescued)
    context.Log("Zelda is safe");
Game.Story.Progress = StoryProgress.AgahnimBeaten;
```

## A new game file

`Game.Story.NewFile` ([NewGameFile](NewGameFile)) is what a new file begins with.

```csharp
var start = Game.Story.NewFile;
start.Hearts = 5;
start.Rupees = 100;
start.SetEquipment(Equipment.Sword, 1);
start.SetEquipment(Equipment.Shield, 1);
start.SetItem(ItemId.Lamp, 1);
start.SetBottle(0, BottleContent.Fairy);
start.Progress = StoryProgress.UncleGaveSword;     // past the rainy night
```

A file can begin outdoors in a world of the mod (`StartOutdoors`, see [The world](The-World)), or at one of the
game's starting points.

## The story's rules

Each rule of the story ([StoryRule](StoryRule)) is a condition a mod may replace: when it rains, when the Master
Sword can be pulled, when Ganon's Tower opens.

```csharp
Game.Story.SetRule(StoryRule.Rain, () => false);                              // never the rainy night
Game.Story.SetRule(StoryRule.GanonsTower, () => Game.Items.Crystals.Count(c => c.Has) >= 5);
bool raining = Game.Story.RuleHolds(StoryRule.Rain);
```

Scenes of the story can be taken over (`TakeOver`: the game no longer plays them, the mod does) and the story's
people hidden (`HideNpc`).

## The ending

```csharp
Game.Story.EndGame();                    // the ending, now
```

`Game.Story.Ending` replaces the game's ending with a screen of the mod's own
([Screens and menus](Screens-and-Menus)); `Game.Story.Credits` changes the game's credits, scene by scene.

```csharp
Game.Story.Credits.SkipScene(CreditsScene.BugCatchingKid);
Game.Story.Credits.SetStaffLine(0, "A MOD BY ME", CreditsStyle.Big);
```

## Cutscenes

A [Cutscene](Cutscene) is a list of steps played one after the other, Link led by the mod: walk, face, speak,
wait, move the camera, do anything.

```csharp
var done = Game.Texts.Add("So this is where it was hidden...");
Game.Events.World.RoomEntered.Subscribe(e =>
{
    if (e.Room.Id != RoomId.LinksHouse || context.FileData.Get("seen", false)) return;
    context.FileData.Set("seen", true);
    new Cutscene()
        .Wait(30)
        .WalkBy(0, -32)
        .Face(Facing.Left)
        .CameraTo(Game.Link.X - 96, Game.Link.Y, speed: 2)
        .Say("So this is where it was hidden...")
        .CameraBack()
        .Do(() => Game.Sound.PlayEffect(SoundEffect.Secret))
        .Start();
});
```

While a cutscene runs, the player's buttons are ignored, except to read texts (`Game.Cutscenes.IsRunning`).

## The camera

```csharp
Game.Camera.PanTo(Game.Link.X + 128, Game.Link.Y, speed: 3);      // led by the mod
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (Game.Camera.IsLed && Game.Camera.Arrived)
        Game.Camera.Follow();                                      // back on Link
});
```

## Good to know

- Stories written as lists of commands, with switches and variables, are in
  [Events with commands](Events-with-Commands).
- `Game.Story.Reset()` gives the game's own story back.
