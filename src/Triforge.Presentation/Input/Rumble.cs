using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework.Input;

namespace Triforge.Presentation.Input;

/// <summary>
/// The controller's vibration (the game itself has none: the mods ask for it, Game.Controls.Vibrate). Short pushes that add
/// up: at any moment the controller the player holds gets the strongest of those still running. Nothing with the setting off,
/// with the keyboard in use, in the hidden test runs (--TF_NOAUDIO), nor while the game is paused or behind another window.
/// </summary>
internal static class Rumble
{
    private struct Push { public float Strong, Weak; public long End; }

    private static readonly List<Push> s_pushes = new();
    private static int s_pad = -1;      // the controller shaking now (-1: none)
    private static float s_strong, s_weak;
    private static bool s_used;         // asked for once in this run: before, nothing is read or sent

    /// <summary>A phone's own motor (the program sets it): how hard (0-1) and how long, milliseconds. Used while its buttons on the screen are.</summary>
    public static Action<float, int> Phone;

    public static bool Enabled => Triforge.Engine.Settings.SettingsStore.General.Controls.Vibration;

    /// <summary>The last push asked for (the tests' log).</summary>
    public static (float Strong, float Weak, int Ms) Last { get; private set; }

    public static void Play(float strong, float weak, int ms)
    {
        strong = Math.Clamp(strong, 0, 1);
        weak = Math.Clamp(weak, 0, 1);
        ms = Math.Clamp(ms, 0, 5000);
        s_used = true;
        Last = (strong, weak, ms);
        if (ms == 0 || strong + weak == 0 || !Enabled || Triforge.LaunchArgs.Get("TF_NOAUDIO") != null)
            return;
        if (TouchPad.Shown)
        {
            Phone?.Invoke(Math.Max(strong, weak * 0.6f), ms);
            return;
        }
        s_pushes.Add(new Push { Strong = strong, Weak = weak, End = Stopwatch.GetTimestamp() + ms * Stopwatch.Frequency / 1000 });
    }

    public static void Stop()
    {
        s_pushes.Clear();
        Send(0, 0);
    }

    /// <summary>Once per update of the program. Not <paramref name="playing"/> (paused, a menu open, the window not in front): silent.</summary>
    public static void Update(bool playing)
    {
        if (!s_used)
            return;
        InputDevice.Poll(playing, 0);   // (which device is in hand: no screen reads it while the game runs)
        if (!playing || !InputDevice.IsController || !Enabled)
        {
            if (s_pushes.Count != 0 || s_pad >= 0)
                Stop();
            return;
        }
        long now = Stopwatch.GetTimestamp();
        float strong = 0, weak = 0;
        for (int i = s_pushes.Count - 1; i >= 0; i--)
        {
            if (s_pushes[i].End <= now)
            {
                s_pushes.RemoveAt(i);
                continue;
            }
            strong = Math.Max(strong, s_pushes[i].Strong);
            weak = Math.Max(weak, s_pushes[i].Weak);
        }
        Send(strong, weak);
    }

    private static void Send(float strong, float weak)
    {
        if (strong == s_strong && weak == s_weak)
            return;
        s_strong = strong;
        s_weak = weak;
        int pad = InputDevice.PadInUse;
        try
        {
            if (s_pad >= 0 && s_pad != pad)
                GamePad.SetVibration(s_pad, 0, 0);
            GamePad.SetVibration(pad, strong, weak);
        }
        catch (Exception) { }   // a controller without motors, or gone
        s_pad = strong + weak > 0 ? pad : -1;
    }
}
