using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.Host.Panel;
using Triforge.Host.Rendering;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.Presentation;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The panel beside the game's picture: the hearts and the counters, the items (touched, they go on Y), the map, a menu of a mod's. On the
/// second screen of a device that has two (<see cref="SecondScreen"/>), else under the picture on a phone held upright
/// (<see cref="Upright"/>). It is drawn into a picture of its own a few times a second, and that picture shown.
/// </summary>
internal sealed class SidePanel
{
    private const int kEvery = 66;   // milliseconds between two drawings: nothing on it moves fast

    private readonly PanelPainter _painter = new();
    private RenderTarget2D _picture;
    private long _drawn;
    private bool _touched, _fresh;
    private Rectangle _under;        // its place in the window, under the picture (empty: not there)

    /// <summary>The game's HUD shows on the panel, and the player wants it there only.</summary>
    public static bool HasHud { get; private set; }

    private static Point Second => SettingsStore.General.Display.SecondScreen == SecondScreenMode.Never || SecondScreen.Show == null ? Point.Zero : SecondScreen.Size;

    /// <summary>Link is in the game (not the title, the choice of the game file, the ending), and the game is the player's (not the speed test's).</summary>
    private static bool Playing => SpeedTest.Running == null && SettingsStore.CurrentFile != 0 && Ram.main_module_index is >= 0x06 and < 0x19 and not 0x14;

    /// <summary>Once an update, after the fingers are read: where the panel is, and what is touched on it.</summary>
    public void Update(Viewport window, int gameWidth, int gameHeight)
    {
        var second = Second;
        _under = second == Point.Zero && Upright.Is(window.Width, window.Height)
            ? Upright.Parts(window.Width, window.Height, gameWidth, gameHeight).Panel : Rectangle.Empty;
        bool shown = second != Point.Zero || PanelPainter.Fits(_under.Size);
        WorldMapArt.OnPanel = shown;
        HasHud = shown && Playing && SettingsStore.General.Display.HudOnPanel && PanelPainter.HasStatus(second != Point.Zero ? second : _under.Size);

        _menuPlace = shown && Playing ? PanelPainter.MenuPlace(second != Point.Zero ? second : _under.Size) : Rectangle.Empty;
        if (_menuPlace.IsEmpty)
            _painter.Menus.Leave();

        // (a replay plays by itself: nothing to touch)
        bool free = Playing && !UiScreens.IsOpen && !Api.ModScreens.Instance.IsOpen && (!ReplayPlayer.Active || ReplayPlayer.Live);
        while (SecondScreen.TakeTouch(out var finger))
            if (free && second != Point.Zero)
                Finger(finger);
        if (free && TouchPad.Finger is { } on && (on.Down || on.Released) && _under.Contains(on.Start))
            Finger(on with { At = on.At - _under.Location.ToVector2(), Start = on.Start - _under.Location.ToVector2() });
        if (!free)
        {
            _fingers.Clear();
            _held = default;
        }
    }

    private Rectangle _menuPlace;   // the menu's, in the panel (empty: another page)
    private readonly List<TouchPad.FingerState> _fingers = new();   // on the menu, since the game's last frame
    private long _updated;

    // On the menu, it is the menu's (with the game's next frame); elsewhere what is under it as it comes down.
    private void Finger(TouchPad.FingerState finger)
    {
        if (_menuPlace.Contains(finger.Start))
        {
            var by = _menuPlace.Location.ToVector2();
            _fingers.Add(finger with { At = finger.At - by, Start = finger.Start - by });
        }
        else if (finger.Pressed)
            _touched |= _painter.Touch(finger.At.ToPoint());
    }

    /// <summary>
    /// After the game's frames, not only when a picture is due: the menu's update. A mod that opens its screen with a key sees
    /// the key in its own frame first, as without the panel.
    /// </summary>
    public void AfterFrames()
    {
        long now = Environment.TickCount64;
        double seconds = Math.Min(0.1, (now - _updated) / 1000.0);
        _updated = now;
        if (_menuPlace.IsEmpty || !Playing)
            return;
        var menus = _painter.Menus;
        float density = Second != Point.Zero ? SecondScreen.Density : TouchPad.Density;
        for (int i = 0; i < _fingers.Count - 1; i++)
            menus.Update(0, _fingers[i], density);
        menus.Update(seconds, _fingers.Count != 0 ? _fingers[^1] : _held, density);
        menus.TakeChosen();
        _touched |= _fingers.Count != 0 || UiScreens.BesideRuns;
        if (_fingers.Count != 0)
            _held = _fingers[^1] with { Pressed = false, Released = false };
        _fingers.Clear();
    }

    private TouchPad.FingerState _held;   // where the finger was left on the menu: it may be still

    /// <summary>Before the game's picture: the panel's own drawn again when it is time.</summary>
    public void Prepare(GraphicsDevice gd, SpriteBatch batch, ShaderPipeline shaders)
    {
        var second = Second;
        var size = second != Point.Zero ? second : _under.Size;
        if (size.X < 16 || size.Y < 16)
        {
            _picture?.Dispose();
            _picture = null;
            return;
        }
        long now = Environment.TickCount64;
        bool resized = _picture == null || _picture.Width != size.X || _picture.Height != size.Y || _picture.IsContentLost;
        if (!resized && !_touched && now - _drawn < kEvery)
            return;
        // Under an open screen the game waits, and the menu keeps its last picture: the same mod's screen may be the one open,
        // and the two share what they draw (the Randomizer's tracker: one picture of the world, made again for each size).
        if (!resized && !_menuPlace.IsEmpty && UiScreens.IsOpen)
            return;
        (_drawn, _touched, _fresh) = (now, false, true);
        if (resized)
        {
            _picture?.Dispose();
            _picture = new RenderTarget2D(gd, size.X, size.Y, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        try
        {
            var view = _painter.MapWanted(size, Playing);
            var ground = view is { } wanted ? shaders.PanelMap(wanted) : null;
            gd.SetRenderTarget(_picture);
            gd.Clear(UiTheme.Top);
            UiScreens.PaintPart(batch, gd, p => _painter.Draw(p, Playing, view, ground));
            if (Playing)
                UiScreens.DrawBeside(batch, gd, _menuPlace);
        }
        catch (Exception ex) { GameLog.LogOnce("panel", $"the panel beside the game: {ex.Message}\n{ex.StackTrace}"); }
        finally { WindowPicture.Set(gd); }
    }

    /// <summary>After the game's picture: the panel under it, or on the second screen.</summary>
    public void Show(GraphicsDevice gd, SpriteBatch batch)
    {
        if (_picture == null)
            return;
        if (Second != Point.Zero)
        {
            if (_fresh)
                _fresh = !SecondScreen.Show(gd, batch, _picture);
            return;
        }
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        batch.Draw(_picture, _under, Color.White);
        batch.End();
    }
}
