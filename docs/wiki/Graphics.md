# Graphics

A mod draws its own pictures, in any colors and any number, and can read, replace and put back every graphic of
the game. Everything is under `Game.Graphics` ([GraphicsRegistry](GraphicsRegistry)).

## Your pictures

A [ModImage](ModImage) is a picture cut in frames of one size: a PNG of the mod's `Content` folder, or pixels made
in code.

```csharp
var coin = context.LoadImage("Content/coin.png", 16, 16);          // frames of 16 x 16, left to right, top to bottom
var red = new ModImage(8, 8, Enumerable.Repeat(0xFF0000FFu, 64).ToArray());   // 8 x 8, colors as 0xAABBGGRR
var grey = coin.Recolor(c => c & 0xFF808080);
var left = coin.Crop(0, 0, 8, 16);
```

## Drawing

What a mod draws lasts one frame: draw each frame, from `Game.Events.Frame.Ended` or from a sprite type's `Draw`.

```csharp
var coin = context.LoadImage("Content/coin.png", 16, 16);
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (!Game.World.IsPlaying) return;
    int frame = (int)(e.Frame / 6 % coin.FrameCount);
    Game.Graphics.DrawWorld(coin, frame, Game.Link.X, Game.Link.Y - 20);   // in the world: it scrolls with it
    Game.Graphics.DrawScreen(coin, 0, 8, 8);                               // on the screen: it stays there
    if (Game.Graphics.IsHudShown)
        Game.Graphics.DrawHud(coin, 0, 120, 20);                           // with the game's HUD
});
```

| Method | Where it draws |
|---|---|
| `DrawWorld` | At a world position, among the game's sprites. `priority` puts it under or over them. |
| `DrawWorldStanding` | The same, sorted as something standing on the ground: Link walks behind it and in front of it. |
| `DrawWorldInFront` | At a world position, over everything of the world. |
| `DrawScreen`, `DrawScreenInFront` | At a screen position. |
| `DrawHud` | With the game's HUD. With a [UiAnchor](UiAnchor), at the size and the place the player gives the HUD ([Screens and Menus](Screens-and-Menus)). |
| `DrawBackdrop`, `DrawBackdropTiled`, `DrawBackdropWorld` | Behind the game's picture. |
| `DrawShadow` | The game's small shadow, at a world position. |

## The look of an actor

A [Look](Look) is a picture drawn in place of the game's, on a type or on one actor. The game still makes it act,
touch and hurt.

```csharp
var slime = context.LoadImage("Content/slime.png", 16, 16);
Game.Enemies[EnemyId.Octorok].Look = new Look(slime) { FrameTime = 10, MirrorWhenFacingLeft = true };
Game.Ancillas[AncillaId.Arrow].Look = new Look(context.LoadImage("Content/dart.png", 8, 8));
Game.Enemies[EnemyId.Octorok].Look = null;       // the game's own again
```

## The game's sprites, by name

A bird, a bee, a soldier drawn by a mod anywhere, made by the game's own code from the player's data. No sheet,
tile or palette number in the mod: it works with every version of the game. Ask for them between two frames of
the game (an event, a mod's update), never in `Load`.

```csharp
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (!Game.World.IsPlaying) return;
    var bird = Game.Sprites[SpriteId.LostWoodsBird].Pictures;
    bird.Frame(1).Draw(Game.Link.X + 24, Game.Link.Y, z: 12, flipX: true);   // 12 pixels above the ground
});
```

## The game's graphics

The tile sheets of the sprites and the scenery, the palettes, the colors on the screen, the font, the buttons'
pictures: each can be read, replaced and reset. The sheets and the palettes have names
([SpriteSheetId](SpriteSheetId), [BackgroundSheetId](BackgroundSheetId), [PaletteId](PaletteId)).

```csharp
var sheet = Game.Graphics.SpriteSheets[SpriteSheetId.Moldorm];
ModImage picture = sheet.Picture();                                   // in greys, or in the colors given
context.Log($"{sheet.Name}: {picture.Width} x {picture.Height}, {sheet.Bits} bits");

Game.Graphics.Palettes[PaletteId.MainSprites][3] = Colors.Rgb(255, 0, 0);
Game.Graphics.ScreenColors[0] = Colors.Rgb(0, 0, 64);                 // on the screen at once
Game.Graphics.Palettes[PaletteId.MainSprites].Reset();
```

Sheets and palettes changed show the next time a place loads (a room, an area). The words drawn as pictures (the
item names of the menu, PENDANTS, CRYSTALS) are in the sprite sheets 0x67 to 0x6B.

## Link's look

`Game.Graphics.Link` ([LinkGraphics](LinkGraphics)) takes the community's `.zspr` files, or recolors.

```csharp
Game.Graphics.Link.Load(context.PathOf("Content/hero.zspr"));
Game.Graphics.Link.SetGloveColors(Colors.Rgb(200, 160, 40), null);
Game.Graphics.Link.Reset();
```

A `.zspr` holding the original game's sheet is the original game's data: never put one in a mod
([Rules and limits](Rules-and-Limits)).

## Sky, colors and light

`Game.Graphics.Sky` and `Game.Graphics.Grade` change the whole picture of the game, never the HUD or the text box.
They stay as set until changed.

```csharp
var sky = Game.Graphics.Sky;
sky.CloudCover = 0.9f;                          // 0 clear, 1 overcast
sky.SetFall(Precipitation.Rain, 0.6f);
sky.Flash();                                    // lightning

var grade = Game.Graphics.Grade;
grade.Darkness = 0.7f;                          // the night, with a light around Link
grade.LightRadius = 56;
grade.Saturation = 0.8f;
grade.Fog = 0.3f;
```

Lights placed in the world light the night around them ([LightRegistry](LightRegistry)):

```csharp
var lamp = Game.World.Lights.Outdoors(1200, 900, 44, LightColor.Lantern, flicker: 0.4f);
Game.Events.Frame.Ended.Subscribe(e => lamp.On = Game.Time.IsNight);
Game.World.Lights.GameFires = true;             // the game's own fires light the night too
```

`Sky.Reset()` and `Grade.Reset()` give the engine's own back.

## Good to know

- Colors are RGBA as `0xAABBGGRR`; [Colors](Colors) converts from red, green, blue and from the game's 15-bit
  colors.
- A mod cannot add its own rendering passes (shaders): it draws pictures and changes colors and light.
- Never ship graphics taken out of the game: make them at run time from the game the player has.
