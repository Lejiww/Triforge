using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>The cutscenes running (one at a time, in the order they were started).</summary>
public sealed partial class GameCutscenes
{
    /// <summary>The one GameCutscenes (<c>Game</c> gives it).</summary>
    internal static readonly GameCutscenes Instance = new();

    private GameCutscenes() { }

    private readonly Queue<Cutscene> s_queue = new();
    private Cutscene s_current;

    /// <summary>The cutscene running, or null.</summary>
    public Cutscene Current => s_current;
    /// <summary>A cutscene is running (Link's buttons are its).</summary>
    public bool IsRunning => s_current != null;

    /// <summary>Ends the cutscene running and drops the queued ones; the camera goes back to Link.</summary>
    public void StopAll()
    {
        s_queue.Clear();
        s_current = null;
        GameCamera.Instance.Follow(4);
    }

    internal void Queue(Cutscene c)
    {
        s_queue.Enqueue(c);
        s_current ??= s_queue.Dequeue();
    }

    // Before a frame: Link's buttons are the cutscene's (the player's own only to read a text).
    internal int Inputs(int inputs)
    {
        if (s_current == null || s_current.PassButtons)
            return inputs;
        return (inputs & ~0xfff) | ((int)s_current.Held & 0xfff);
    }

    // After a frame: the cutscene goes on while Link is in the game (menus and transitions wait).
    internal void AfterFrame()
    {
        if (s_current == null)
            return;
        int m = main_module_index;
        if (m != 0x07 && m != 0x09 && m != 0x0b && m != 0x0e)
            return;
        if (s_current.Advance())
            return;
        s_current = s_queue.Count != 0 ? s_queue.Dequeue() : null;
    }

    internal void Reset()
    {
        s_queue.Clear();
        s_current = null;
        GameCamera.Instance.Reset();
    }
}
