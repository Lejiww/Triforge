using System;
using Microsoft.Xna.Framework;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>The mods' screens: the one shown (one at a time), opening one.</summary>
public sealed partial class ModScreens
{
    /// <summary>The one ModScreens (<c>Game</c> gives it).</summary>
    internal static readonly ModScreens Instance = new();

    private ModScreens() { }

    /// <summary>The retro screen open now, or null.</summary>
    public ModScreen Current { get; private set; }

    /// <summary>A retro screen is open.</summary>
    public bool IsOpen => Current != null;

    /// <summary>The open screen lets the game run under it (<see cref="ModScreen.RunsGame"/>).</summary>
    internal bool RunsGame => Current?.RunsGame == true;

    /// <summary>The open screen dims the game under it (<see cref="ModScreen.DimsGame"/>).</summary>
    internal bool DimsGame => Current?.DimsGame != false;

    private readonly ScreenInput s_input = new();
    private Buttons s_prev;
    private double s_heldFor;   // seconds the same buttons have been held (repeat in real time)

    /// <summary>Opens a screen (replacing the one open, if any). The game pauses until it closes.</summary>
    public void Open(ModScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        Current = screen;
        s_input.Frame = 0;
        s_input.Seconds = 0;
        s_prev = (Buttons)~0;   // buttons already held (the one that opened it) do not count as pressed
        s_heldFor = 0;
    }

    /// <summary>Opens an HD screen (over the options, the game paused).</summary>
    public void Open(ModHdScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        Presentation.Ui.UiScreens.Open(screen);
    }

    /// <summary>Opens a menu the mod described (drawn and run by the engine, over the paused game).</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public void Open(ModMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        Presentation.Ui.UiScreens.Open(new ModMenuScreen(menu, ModLoader.OwnerOf(System.Reflection.Assembly.GetCallingAssembly())));
    }

    /// <summary>Opens an entry of a mod's page (from the options) or a startup screen; false if the mod's code threw.</summary>
    internal bool Open(ModMenuEntry entry)
    {
        try
        {
            if (entry.Build != null)
                Presentation.Ui.UiScreens.Open(new ModMenuScreen(entry.Build(), entry.Mod));
            else if (entry.OpenHd != null)
                Open(entry.OpenHd());
            else
                Open(entry.Open());
            return true;
        }
        catch (Exception ex)
        {
            ModLog.Error(entry.Mod, $"menu '{entry.Label}'", ex);
            return false;
        }
    }

    /// <summary>One frame of the open screen (host, once per picture); seconds: time since the last one.</summary>
    internal void Update(int buttons, double seconds)
    {
        var screen = Current;
        if (screen == null)
            return;
        var held = (Buttons)(buttons & 0xfff);
        s_input.Held = held;
        s_input.Pressed = held & ~s_prev;
        double before = held == s_prev ? s_heldFor : 0;
        s_heldFor = held == s_prev ? s_heldFor + seconds : 0;
        const double delay = Presentation.Ui.UiScreens.RepeatDelay, every = Presentation.Ui.UiScreens.RepeatEvery;
        s_input.RepeatTick = s_heldFor >= delay && Math.Floor((s_heldFor - delay) / every) != Math.Floor((before - delay) / every);
        s_prev = held;
        s_input.Frame++;
        s_input.Seconds += seconds;
        try { screen.Update(s_input); }
        catch (Exception ex) { Fail(screen, "Update", ex); }
        if (screen.IsClosed && Current == screen)
        {
            Current = null;
            try { screen.OnClose(); }
            catch (Exception ex) { Fail(screen, "OnClose", ex); }
        }
    }

    /// <summary>Draws the open screen onto a canvas of the game picture's size (host).</summary>
    internal bool Draw(Canvas canvas)
    {
        var screen = Current;
        if (screen == null)
            return false;
        canvas.Clear();
        try { screen.Draw(canvas); }
        catch (Exception ex) { Fail(screen, "Draw", ex); }
        return true;
    }

    internal Canvas NewCanvas(int w, int h) => new(w, h);
    internal Color[] PixelsOf(Canvas c) => c.Pixels;

    private void Fail(ModScreen screen, string where, Exception ex)
    {
        ModLog.Error(ModLoader.OwnerOf(screen.GetType().Assembly), $"{screen.GetType().Name}.{where}", ex);
        if (Current == screen)
            Current = null;   // a broken screen closes so the game does not stay paused
    }
}
