# Screens and menus

A mod has its own menus and screens, its drawings on the HUD, its notices, its page in Link's item menu, and can
replace the title screen. Everything works with the keyboard, a controller and the mouse.

## A menu

The mod describes its menu; the engine draws and runs it, in its own look. `context.AddMenu` adds a line under
Options > Mods that opens it.

```csharp
bool hard = context.Settings.Get("Hard", false);
int hearts = 3;

context.AddMenu("Settings", () => new ModMenu("My mod", "What it changes")
    .Header("Gameplay")
    .Toggle("Hard mode", () => hard, v => { hard = v; context.Settings.Set("Hard", v); },
            help: "Enemies hit twice as hard.")
    .Slider("Extra hearts", 0, 20, () => hearts, v => hearts = v, format: v => $"{v} hearts")
    .Choice("Weather", new[] { "Sun", "Rain" }, () => 0, v => { })
    .Button("Heal Link", () => Game.Link.Heal(160), enabled: () => Game.World.IsPlaying)
    .Submenu("About", () => new ModMenu("About").Text("Made with Triforge."))
    .Text(() => $"Link has {Game.Link.Health / 8} hearts"));
```

Every line that can be chosen takes a `help` text and an `enabled` function. `context.Settings` keeps the mod's
settings from one run to the next. A menu is also opened from code:

```csharp
Game.Ui.Screens.Open(new ModMenu("Paused by the mod").Button("Go on", () => Game.Ui.CloseMenus()));
```

## A screen in the engine's look

A [ModHdScreen](ModHdScreen) draws itself with the engine's painter ([UiPainter](UiPainter)): texts in any size,
panels, pictures, at the window's own resolution.

```csharp
using Triforge.Presentation.Ui;

public sealed class EndingScreen : ModHdScreen
{
    private static readonly string[] Lines = { "THE END", "", "The valley sleeps in peace.", "Thank you for playing." };
    private float _top = 1;

    public override void Update(UiInput input)
    {
        _top = Math.Max(0.25f, _top - 0.002f);
        if (_top <= 0.25f && (input.Confirm || input.Back))
            Close();
    }

    public override void Draw(UiPainter p)
    {
        p.Background();
        for (int i = 0; i < Lines.Length; i++)
            p.TextCentered(Lines[i], p.Width / 2f, _top * p.Height + i * 40 * p.S,
                           i == 0 ? UiTheme.Gold : UiTheme.Text, i == 0 ? UiTextSize.Title : UiTextSize.Normal);
    }
}
```

```csharp
Game.Story.Ending = () => new EndingScreen();      // in place of the game's ending
Game.Ui.Screens.Open(new EndingScreen());          // or now
```

`p.S` is the scale of the window: multiply sizes by it so that the screen looks the same at every resolution.

## A screen in the game's look

A [ModScreen](ModScreen) draws on a canvas of the game's size (256 x 224), in the game's pixels and letters.

```csharp
public sealed class Scores : ModScreen
{
    public override bool RunsGame => false;         // the game waits under it

    public override void Update(ScreenInput input)
    {
        if (input.IsPressed(Buttons.B) || input.IsPressed(Buttons.Start))
            Close();
    }

    public override void Draw(Canvas canvas)
    {
        canvas.DrawBox(4, 4, 24, 12, Canvas.Gold);
        canvas.DrawText(48, 48, "BEST TIMES", Canvas.White);
        canvas.DrawText(48, 64, "1. 12:40", Canvas.Green);
    }
}
```

## On the HUD

```csharp
using Triforge.Presentation.Ui;

Game.Ui.Hud.Add(p =>
{
    if (Game.World.IsPlaying)
        p.TextRight($"Wave {3}", p.Width - 24 * p.S, 24 * p.S, UiTheme.Gold);
});
Game.Ui.Hud.SetPart(HudPart.Rupees, dx: 0, dy: 0, hidden: true);     // the game's rupee counter hidden
```

Pictures in the game's pixels are drawn with `Game.Graphics.DrawHud` ([Graphics](Graphics)).

## Notices

A notice slides in at the right edge of the game's picture, stays three seconds and fades.

```csharp
var star = context.LoadImage("Content/star.png");
Game.Ui.Notifications.Show(star, 0, "Secret found", "3 of 12");
```

## The title screen

```csharp
Game.Ui.Title.ReplaceWithName("Small Quest");                     // the name alone, in the engine's look
Game.Ui.Title.ReplaceWithPicture(context.PathOf("Content/title.png"));
```

`Game.Ui.Title.Replace(draw)` draws it all. A mod can also show a screen of its own before the title
(`context.AddStartupScreen`).

## A page of the item menu

An [InventoryPage](InventoryPage) is a page of the mod's beside the game's item menu, reached with L and R.

```csharp
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

public sealed class QuestPage : InventoryPage
{
    public override string Title => "QUESTS";
    public override void Draw(UiPainter p, Rectangle area)
        => p.Text("Find the old bell.", area.X + 16 * p.S, area.Y + 16 * p.S, UiTheme.Text);
}
```

```csharp
Game.Items.Inventory.AddPage(new QuestPage());
```

## The buttons

`Game.Controls` reads the game's buttons as the player set them.

```csharp
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (Game.World.IsPlaying && Game.Controls.IsHeld(Buttons.L) && Game.Controls.IsHeld(Buttons.R))
        Game.Ui.ShowSelectMenu();
});
```

## Good to know

- A function of a menu or a screen that throws is written to `Mods/mods.log`; the screen closes, the game goes on.
- The texts of the engine's own screens can be changed: [Texts](Texts).
