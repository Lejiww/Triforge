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

A `Toggle` shows Off and On side by side, a `Choice` opens a list, a `Slider` is a bar with a cursor to drag.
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

Left as it is, the screen is drawn small: between two columns of the controller's buttons, or above the buttons when the
phone is held upright. `p.Width` and `p.Height` are what it has there. Say that it is made for the fingers and it has the
whole phone, everything bigger, with a Back button at the bottom left:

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

`ScreenInput` has the mouse too, or the finger that is down: `PointerX` and `PointerY` in the canvas' own pixels, `Left`, `Right` and `Middle`, `Wheel`; and in
`Text` what was typed. `ShowsPointer` shows the system's pointer over the screen. While `TakesKeyboard` is true the keys that write are no buttons: the arrows,
Enter (Start) and Escape (it closes) still are.

```csharp
public sealed class Sign : ModScreen                // a field to write in, and a word to click
{
    string _text = "";
    bool _over;

    public override bool ShowsPointer => true;
    public override bool TakesKeyboard => true;

    public override void Update(ScreenInput input)
    {
        foreach (char c in input.Text)
            _text = c != '\b' ? _text + c : _text.Length > 0 ? _text[..^1] : "";
        _over = input.PointerIsOver && input.PointerX is >= 40 and < 88 && input.PointerY is >= 80 and < 96;
        if (_over && input.Left.IsPressed || input.IsPressed(Buttons.Start))
            Close();
    }

    public override void Draw(Canvas canvas)
    {
        canvas.DrawText(40, 56, _text, Canvas.White);
        canvas.DrawText(40, 84, "DONE", _over ? Canvas.Gold : Canvas.Grey);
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

The player can move all of it (the options' Video tab: HUD layout, Spread the HUD, Move the HUD), a mod's drawings like the game's own, and
the mod has nothing to do: it draws at the same place as ever. A picture drawn with `DrawHud` on a part of the game's HUD goes
with that part; the others, those that touch taken together, and each drawing given to `Game.Ui.Hud.Add` are parts of their own
under the mod's name. A drawing that covers the picture, or that follows something in the world, is not one.

What a mod may add: a name for each of its parts, one drawing for each thing to be moved apart, and `AddFixed` for what is no
part of the HUD.

```csharp
using Triforge.Presentation.Ui;

// pictures in the game's pixels: the box they are drawn in
var clock = Game.Ui.Hud.AddPart("MyMod.Clock", "Clock", x: 72, y: 34, width: 48, height: 12);
var time = ModImage.Text("12:40", 0xfff8f8f8, false);
Game.Events.Frame.Ended.Subscribe(_ =>
{
    clock.Shown = Game.Graphics.IsHudShown;
    if (clock.Shown)
        Game.Graphics.DrawHud(time, 0, 72, 34);      // shown where the player put the clock
});

// a drawing in HD: its box is known by itself
Game.Ui.Hud.Add("MyMod.Shield", "Shield", p =>
{
    var life = Game.Ui.Hud.PlaceOf(HudPart.Life);    // where the hearts show now, the game's pixels
    var under = p.GamePoint(life.X, life.Bottom);    // the window's
    p.Text("Shielded", under.X, under.Y, UiTheme.Gold, UiTextSize.Small);
});

// a mark over Link: it stays on him
Game.Ui.Hud.AddFixed(p =>
{
    var (x, y) = Game.Link.ShownAt;
    var over = Game.World.PointOn(p, x + 8, y - 12);
    p.TextCentered("!", over.X, over.Y, UiTheme.Gold);
});
```

`ShownAt` is where the picture being drawn has an actor, and `Game.World.PointOn` where a point of the world is in the window. On a
screen faster than the game (motion smoothing), pictures are drawn between two of its frames, everything part of the way: a mark placed
by `X` and `Y` would tremble around what it marks.

The player also chooses the HUD's size, and all this follows it: the clock and the drawing are bigger or smaller with the game's
own hearts, `PlaceOf` is where they are at that size. `Game.Ui.Hud.Under(62)` is how low the foot of the magic's bar is now, for what
starts just under it; `Game.Ui.Hud.Size` is the size itself, 1 as the game has it.

In a drawing, `p.Moved` tells that the player put it elsewhere (nothing to make way for any more), and `p.WhereShown(box)` where
one of its boxes is in the window, for what is tapped or clicked.

## In the place, under the HUD

`AddFixed` draws over everything, the hearts and the texts too. What belongs to the place Link is in goes under them, with `AddUnder`: a
darkness, a fog, a light, a mark on the ground. It is over the world and all its HD effects, and it fades with the game's picture at the
doors. Nothing is drawn over a map: a dungeon's, or the world's, which it leaves softly as the map opens.

`p.Veil` lays many colors at once, smooth from one to the next: a small field of them (one for 8 to 16 pixels of the window is plenty),
spread over the picture. `Color.Black * 0.6f` darkens; a color with no alpha adds light.

```csharp
using Microsoft.Xna.Framework;

Color[] field = [];

Game.Ui.Hud.AddUnder(p =>
{
    if (!Game.World.IsIndoors) return;
    int w = p.GameView.Width / 16, h = p.GameView.Height / 16;
    if (field.Length != w * h) field = new Color[w * h];
    var (x, y) = Game.Link.ShownAt;
    var light = Game.World.PointOn(p, x + 8, y + 12);
    for (int i = 0; i < field.Length; i++)
    {
        var at = new Vector2(i % w + 0.5f, i / w + 0.5f) * 16;                       // this color's place in the picture
        float far = Vector2.Distance(at, light) / (60 * p.GameScale);                // 1: 60 of the game's pixels from Link
        field[i] = Color.Black * Math.Clamp(far - 0.3f, 0, 0.8f);
    }
    p.Veil(w, h, field, p.GameView);
});
```

## Notices

A notice slides in at the right edge of the game's picture, stays three seconds and fades.

```csharp
var star = context.LoadImage("Content/star.png");
Game.Ui.Notifications.Show(star, 0, "Secret found", "3 of 12");
```

## Around the game's picture

A [PictureScene](PictureScene) says where the game's picture goes in the window and draws what is around it. `Turn` hangs it crooked, by some degrees, as often and as long as it likes:

```csharp
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

public sealed class Struck : PictureScene           // the picture swings, and comes to rest
{
    readonly Stopwatch _since = Stopwatch.StartNew();

    public override Rectangle GamePlace(int width, int height) => new(0, 0, width, height);
    public override void Draw(UiPainter p) { }

    public override float Turn(int width, int height)
    {
        float t = (float)_since.Elapsed.TotalSeconds;
        return 6 * MathF.Exp(-t) * MathF.Cos(5 * t);
    }
}
```

`Game.Ui.Stage.Show(new Struck())` shows it, `Game.Ui.Stage.Hide()` ends it. The HUD turns with the picture; the menus and what mods draw over it stay straight. `p.GamePoint`
and `Game.Mouse` know about it.

On a computer a mod can have a window of its own beside the game's ([ModWindows](ModWindows)). One the player asks for is opened with `Open`; one that opens by itself
while they play, with `OpenQuietly`, so that the game keeps the keyboard:

```csharp
using Microsoft.Xna.Framework;

var windows = Game.Ui.Windows;
if (windows.AreSupported && !windows.IsGameExclusive)
{
    var game = windows.GameWindow;                  // where the game's window is on the desktop
    var window = windows.OpenQuietly("My tracker", 200, 300, new Point(game.Right + 8, game.Y));
    var pixels = new uint[200 * 300];
    Array.Fill(pixels, 0xff302018);                 // 0xAABBGGRR
    window?.Show(pixels, 200, 300);
}
```

- On Windows such a window never becomes the active one, not with a click either. On Linux and Mac the game is made the active one again at once: it may come to lie
  over your window (`onTop: true` keeps yours over the others), and it misses the buttons for a moment.
- `IsGameExclusive`: the game has an exclusive full screen, where no other window can show. Leave it then. In the usual full screen a window with `onTop: true` shows.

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

### A key and a button of the mod's own

A [control](ModControl) is a key, and an input of the controller, that the game does not use. `AddControl` gives it a name, a line
of help and what it is on until the player says otherwise.

```csharp
using Microsoft.Xna.Framework.Input;

var journal = context.AddControl("journal", "Open the journal", "What happened in Hyrule today.",
    ControlInput.OfKey(Keys.J), ControlInput.OfController("L2"));
journal.Pressed.Subscribe(() => Game.Ui.Notifications.Show(null, 0, "Journal", "Nothing new today"));
```

- The player finds it in the options, Controls, « Change buttons », under the mod's name, with the game's own: they change it, or
  leave it on nothing. The game keeps their choice.
- An input that already does something is never taken: the control starts without it, and the player gives it one. Free on a
  controller as the game comes: `L2`, `R2` (the triggers) and the right stick's ways (`RsUp`...).
- `IsHeld`, `IsPressed` and `IsReleased` are for the frame of the game: a replay gives back what was held when it was recorded.
  `IsHeldNow` reads the devices themselves, for a screen of the mod's while the game stands still.
- `KeyboardText` and `ControllerText` say what it is on now, to write on the screen: `$"Press {journal.KeyboardText}"`.
- Two or three inputs held together: the same function with a list for each, `new[] { ControlInput.OfKey(Keys.LeftShift), ... }`.

### The mouse over the game

`Game.Mouse` says where the player points while the game goes on: `X` and `Y` in the world, as an actor's own, and `PictureX` and
`PictureY` in the picture. Here Link walks toward the pointer while the right button is held:

```csharp
Game.Mouse.ShowsPointer = true;            // the system's pointer, else hidden over the game
Game.Events.Input.Read.Subscribe(e =>
{
    if (Game.Mouse.Right.IsHeld)
        e.Held |= Game.Mouse.WayFrom(Game.Link);
});
```

- `WayFrom` gives the directions among the game's eight, `FacingFrom` the way to look among its four, `AngleFrom` the exact angle.
  Link himself walks in eight directions and looks in four.
- `Left`, `Right` and `Middle` have `IsHeld`, `IsPressed` and `IsReleased`; `Wheel` counts the steps turned.
- `X` and `Y` are right in a picture from far away or nearer too (`Game.Camera.ZoomTo`, `ViewZoom`), and on a split screen: `Over` is then the player whose view
  the mouse is over. To draw where it points, in that view as well: `Game.World.PointOn(p, Game.Mouse.X, Game.Mouse.Y)` in a drawing of `Game.Ui.Hud.AddFixed`.
- `IsOver` is false when the mouse is out of the picture or another window is in front: its place is then the last one.
- They are for the frame of the game, and a replay gives them back. In a menu of the mod's own, see [the mouse and the fingers](#the-mouse-and-the-fingers).
- Most players have a controller in their hands, some a phone: let buttons do the same thing.

### What A would do

`Game.Link.ActionOfA` is what the A button would do where Link stands, as the game itself chooses: lift, read, open, talk, buy, dash.
`ActionTarget` is the one it is about.

```csharp
using Triforge.Presentation.Ui;

Game.Ui.Hud.Add("MyMod.Action", "What A does", p =>
{
    string says = Game.Link.ActionOfA switch
    {
        LinkAction.Talk => "Talk", LinkAction.Read => "Read", LinkAction.Open => "Open", LinkAction.Lift => "Lift", _ => null,
    };
    if (says == null) return;
    var over = p.GamePoint(Game.Link.ScreenX + 8, Game.Link.ScreenY - 12);
    p.TextCentered(says, over.X, over.Y, UiTheme.Gold, UiTextSize.Small);
});
```

A mod that waits for A itself (a board of its own to read) says so with `Game.Link.TellAction(LinkAction.Read)` at each frame it does.

### The shortcuts

The pause menu, the turbo, the save states and the others are [GameShortcut](GameShortcut)s: `Game.Controls.Shortcut(what, keyboard)` is
what one is on, `SetShortcut` changes it, `KeptFor(input)` tells what an input already does. `Game.Controls.Turbo` runs the game
faster until it is set to false. `Game.Controls.ChangeScreen` puts a screen of the mod's in place of « Change buttons »;
`OfMods` gives it every control the mods added.

## A line in the options

`AddOption` puts a line of the mod's at the end of one of the options' tabs, under the mod's name: a choice, on and off, a menu or a
screen. The options of a mod that has several stay on its own page (`AddMenu`).

```csharp
bool shown = context.Settings.Get("clock", true);
context.AddOption(OptionsPage.Video, "Show the clock", "The hour of Hyrule beside the hearts.",
    () => shown, on => { shown = on; context.Settings.Set("clock", on); });
```

## A screen and a recording

A replay, a bug report's for one, plays the buttons again, and there is nobody to answer a screen. A screen a mod opens during the
game is not shown then: it opens and closes at once, and what was chosen on it is put back from the recording. A mod's screen that must
be seen in a replay says `OpensInReplays`.

## The mouse and the fingers

- A right click goes back, as B and Escape do: `input.Back` says it.
- The help of the keys drawn with `p.Hints` (or `p.Glyph`) can be clicked: the screen then sees the key, not the
  click. A screen that writes the words itself gives their place with `p.HintArea`.
- `input.Click` with `input.Mouse` is a click or a tap; `input.Wheel` and `input.Drag` scroll.
- On a phone or a tablet, `p.Touching` is true for a screen with `MadeForTouch`: make what is tapped 44 × `p.S`
  high or more.
- A small screen over the game that is played with the game's buttons says `KeepsGameButtons`: a phone's buttons then stay
  as the player has them, and the screen draws beside them.
- On the HUD, `p.FingerHeight` is the height a finger needs (0 when the game is not played by touch), and
  `Game.Controls.Fingers` gives the fingers that are on none of the game's buttons.

## Good to know

- A function of a menu or a screen that throws is written to `Mods/mods.log`; the screen closes, the game goes on.
- The texts of the engine's own screens can be changed: [Texts](Texts).
