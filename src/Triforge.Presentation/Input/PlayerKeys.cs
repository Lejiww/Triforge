using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework.Input;

namespace Triforge.Presentation.Input;

/// <summary>
/// The keyboard as the player uses it. A system may type keys of its own for a controller's buttons while the game reads
/// that controller too (Steam's desktop layout: Escape for B, Enter for A, the arrows for the cross): each button would then
/// do two things at once. A key that comes with a controller's button is such an echo: it is not seen until it is released.
/// While the controller is what the player uses, a key waits a moment for its button; the function keys never do.
/// Everything that reads the keyboard takes <see cref="State"/>.
/// </summary>
internal static class PlayerKeys
{
    private const double kTogether = 0.060;   // seconds between a button and the key typed for it, one way or the other

    private enum Is { Waiting, Pressed, Echo }

    private struct Press
    {
        public Is What;
        public double At;
    }

    private static readonly Dictionary<Keys, Press> s_presses = new();
    private static readonly List<Keys> s_released = new(), s_seen = new();
    private static readonly ulong[] s_pads = new ulong[4];
    private static KeyboardState s_state;
    private static bool s_updated;
    private static bool s_padLast = true;   // the controller was used last (a player's first key pays the wait once)
    private static double s_padAt = double.NegativeInfinity;

    /// <summary>The keys held, without a controller's echoes (a tool without the game's window: the keyboard as it is).</summary>
    public static KeyboardState State => s_updated ? s_state : Keyboard.GetState();

    /// <summary>The keys a test run holds now (TF_KEYS), in the keyboard's place; null: no such run.</summary>
    public static Keys[] Scripted { get; set; }

    /// <summary>Reads the keyboard and the controllers: once at the start of each update.</summary>
    public static void Update()
    {
        s_updated = true;
        if (Scripted != null)
        {
            s_state = new KeyboardState(Scripted);
            return;
        }
        double now = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        bool connected = false;
        for (int p = 0; p < s_pads.Length; p++)
        {
            var gp = GamePad.GetState(p);
            ulong held = gp.IsConnected ? HeldOn(gp) : 0;
            connected |= gp.IsConnected;
            if ((held & ~s_pads[p]) != 0)
            {
                s_padAt = now;
                s_padLast = true;
            }
            s_pads[p] = held;
        }
        s_state = Without(Keyboard.GetState(), connected, now);
    }

    private static KeyboardState Without(KeyboardState keys, bool connected, double now)
    {
        if (!connected)
        {
            s_presses.Clear();
            return keys;
        }
        var down = keys.GetPressedKeys();
        s_seen.Clear();
        bool hidden = false;
        foreach (var k in down)
        {
            if (!s_presses.TryGetValue(k, out var press))
                press = new Press { What = Is.Waiting, At = now };
            press.What = Judge(k, press, now);
            s_presses[k] = press;
            if (press.What == Is.Pressed)
                s_seen.Add(k);
            else
                hidden = true;
        }
        // the keys released: one that was still waiting is seen once its wait is over, for one update
        s_released.Clear();
        foreach (var k in s_presses.Keys)
            if (!keys.IsKeyDown(k))
                s_released.Add(k);
        foreach (var k in s_released)
        {
            var press = s_presses[k];
            var what = press.What == Is.Waiting ? Judge(k, press, now) : Is.Echo;
            if (what == Is.Waiting)
                continue;
            s_presses.Remove(k);
            if (what == Is.Pressed)
            {
                s_seen.Add(k);
                hidden = true;
            }
        }
        return hidden ? new KeyboardState(s_seen.ToArray(), keys.CapsLock, keys.NumLock) : keys;
    }

    private static Is Judge(Keys k, Press press, double now)
    {
        if (press.What != Is.Waiting)
            return press.What;
        if (k is >= Keys.F1 and <= Keys.F24)
            return Is.Pressed;
        if (Math.Abs(press.At - s_padAt) <= kTogether)
            return Is.Echo;
        if (s_padLast && now - press.At <= kTogether)
            return Is.Waiting;
        s_padLast = false;   // a key of its own: the player is on the keyboard
        return Is.Pressed;
    }

    // everything a controller can have held, one bit each (its sticks and triggers from the least push a layout may take)
    private static ulong HeldOn(GamePadState gp)
    {
        const float kPush = 0.3f;
        ulong held = 0;
        int bit = 0;
        void Add(bool on)
        {
            if (on)
                held |= 1ul << bit;
            bit++;
        }
        void Button(ButtonState b) => Add(b == ButtonState.Pressed);
        void Stick(Microsoft.Xna.Framework.Vector2 s)
        {
            Add(s.X > kPush);
            Add(s.X < -kPush);
            Add(s.Y > kPush);
            Add(s.Y < -kPush);
        }
        var b = gp.Buttons;
        Button(b.A);
        Button(b.B);
        Button(b.X);
        Button(b.Y);
        Button(b.Start);
        Button(b.Back);
        Button(b.BigButton);
        Button(b.LeftShoulder);
        Button(b.RightShoulder);
        Button(b.LeftStick);
        Button(b.RightStick);
        Button(gp.DPad.Up);
        Button(gp.DPad.Down);
        Button(gp.DPad.Left);
        Button(gp.DPad.Right);
        Add(gp.Triggers.Left > kPush);
        Add(gp.Triggers.Right > kPush);
        Stick(gp.ThumbSticks.Left);
        Stick(gp.ThumbSticks.Right);
        return held;
    }
}
