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

### On a phone

Left as it is, the screen is drawn between two columns of the controller's buttons, small. Say that it is made for the
fingers and it has the whole phone, everything bigger, with a Back button at the bottom left:

```csharp
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

public sealed class PlacesScreen : ModHdScreen
{
    private readonly List<(Rectangle Place, string Name)> _rows = new();
    private float _scroll;

    public override bool MadeForTouch => true;

    public override void Update(UiInput input)
    {
        if (input.Back)
            Close();
        _scroll = Math.Max(0, _scroll - input.Drag - input.Wheel * 60);     // Drag: a finger, by the pixel
        if (input.Click && _rows.Find(r => r.Place.Contains(input.Mouse)) is { Name: { } name })
            Game.Ui.Notifications.Show(null, 0, name);
    }

    public override void Draw(UiPainter p)
    {
        p.Background();
        _rows.Clear();
        float high = (p.Touching ? 48 : 32) * p.S;                          // what is touched: 44 or more
        for (int i = 0; i < 20; i++)
        {
            var place = new Rectangle((int)(44 * p.S), (int)(20 * p.S + i * high - _scroll), (int)(400 * p.S), (int)high);
            if (place.Bottom > p.Height - 64 * p.S)                         // the Back button's place
                break;
            _rows.Add((place, "Place " + (i + 1)));
            p.Text("Place " + (i + 1), place.X, place.Y, UiTheme.Text);
        }
    }
}
```

A phone held sideways is about 1080 x 500 times `p.S`: check that everything fits.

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

### At the player's HUD size

The player can change the HUD's size and put it at the edges of a wide picture (the options' **HUD size** and **HUD
position**). What a mod adds follows when it says what it goes with, a [UiAnchor](UiAnchor). Its place is given on the game's
256 x 224 screen, whatever the aspect ratio:

```csharp
using Triforge.Presentation.Ui;

// a picture of the game's pixels, 24 pixels from the right and the bottom
var coin = context.LoadImage("Content/coin.png");
if (Game.Graphics.IsHudShown)
    Game.Graphics.DrawHud(coin, 0, 232, 200, UiAnchor.BottomRight);

// an HD bar in the bottom left corner: 70 x 12 pixels of the HUD
Game.Ui.Hud.Add(p =>
{
    if (!Game.Graphics.IsHudShown) return;
    var area = p.HudArea(UiAnchor.BottomLeft, x: 16, y: 196, width: 70, height: 12);
    p.Fill(area, UiTheme.Gold);
});
```

- `p.HudPoint` gives a point, `p.HudScale` the window pixels of one HUD pixel, `p.HudZoom` the size alone (to multiply `p.S` by).
- `Game.Ui.Hud.AnchorOf(HudPart.Rupees)` tells what a part of the game's HUD goes with, to draw beside it.
- A picture drawn on the game's HUD with `DrawHud` and no anchor follows the part it is on. Drawn elsewhere, it stays put.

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

## The mouse and the fingers

- A right click goes back, as B and Escape do: `input.Back` says it.
- The help of the keys drawn with `p.Hints` (or `p.Glyph`) can be clicked: the screen then sees the key, not the
  click. A screen that writes the words itself gives their place with `p.HintArea`.
- `input.Click` with `input.Mouse` is a click or a tap; `input.Wheel` and `input.Drag` scroll.
- On a phone or a tablet, `p.Touching` is true for a screen with `MadeForTouch`: make what is tapped 44 × `p.S`
  high or more.
- On the HUD, `p.FingerHeight` is the height a finger needs (0 when the game is not played by touch), and
  `Game.Controls.Fingers` gives the fingers that are on none of the game's buttons.

## Good to know

- A function of a menu or a screen that throws is written to `Mods/mods.log`; the screen closes, the game goes on.
- The texts of the engine's own screens can be changed: [Texts](Texts).
