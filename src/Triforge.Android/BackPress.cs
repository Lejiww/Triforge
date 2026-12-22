using System;
using Android.App;
using Android.Window;

namespace Triforge.Droid;

/// <summary>The system's Back (its button, its gesture) for an activity: Android 13 and later tell it here, no longer as a key.</summary>
internal sealed class BackPress : Java.Lang.Object, IOnBackInvokedCallback
{
    private readonly Action _then;

    private BackPress(Action then) => _then = then;

    public void OnBackInvoked() => _then();

    /// <summary>False before Android 13: Back is a key there (<see cref="Activity.OnKeyDown"/>).</summary>
    public static bool Listen(Activity a, Action then)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
            return false;
        a.OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(IOnBackInvokedDispatcher.PriorityDefault, new BackPress(then));
        return true;
    }
}
