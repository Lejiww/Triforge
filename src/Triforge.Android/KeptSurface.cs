using Android.Opengl;
using Android.OS;
using Android.Views;
using Triforge.Diagnostics;

namespace Triforge.Droid;

/// <summary>
/// The game's picture kept on the screen when the phone turns. MonoGame makes its surface again each time and, when the
/// system refuses it once, draws on nothing from then on: the game goes on, the screen black. Looked at a few times a
/// second, on the system's thread (the one the game draws on): a surface missing, or not of its view's size, is asked for again.
/// </summary>
internal sealed class KeptSurface(ISurfaceHolderCallback game, SurfaceView view)
{
    private const int kEvery = 250;   // milliseconds
    private const int kSeen = 2;      // looks in a row: a turn under way is let finish

    private readonly Handler _ui = new(Looper.MainLooper!);
    private bool _drawn, _watching;
    private int _wrong;

    /// <summary>The game is in front, or no more (another app in front takes the surface: nothing is wrong then).</summary>
    public void Watch(bool front)
    {
        _wrong = 0;
        if (front == _watching)
            return;
        _watching = front;
        if (front)
            _ui.PostDelayed(Look, kEvery);
    }

    private void Look()
    {
        if (!_watching)
            return;
        _ui.PostDelayed(Look, kEvery);
        string wrong = Wrong();
        _drawn |= wrong == null;
        if (wrong == null || !_drawn || view is not { Width: > 0, Height: > 0 } || view.Holder?.Surface?.IsValid != true)   // (not drawn yet: the game is starting)
        {
            _wrong = 0;
            return;
        }
        if (++_wrong < kSeen)
            return;
        _wrong = 0;
        GameLog.Log($"The screen's surface is made again: {wrong}");
        game.SurfaceChanged(view.Holder, Android.Graphics.Format.Rgba8888, view.Width, view.Height);
    }

    // What is wrong with the surface the game draws on (null: nothing).
    private string Wrong()
    {
        var surface = EGL14.EglGetCurrentSurface(EGL14.EglDraw);
        if (surface == null || surface.Equals(EGL14.EglNoSurface))
            return "there is none";
        var display = EGL14.EglGetCurrentDisplay();
        int[] w = new int[1], h = new int[1];
        if (!EGL14.EglQuerySurface(display, surface, EGL14.EglWidth, w, 0) || !EGL14.EglQuerySurface(display, surface, EGL14.EglHeight, h, 0))
            return $"it is lost (EGL error 0x{EGL14.EglGetError():x})";
        return w[0] == view.Width && h[0] == view.Height ? null : $"{w[0]} x {h[0]} in a view of {view.Width} x {view.Height}";
    }
}
