using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using Triforge.Launcher.Model;
using Triforge.Launcher.Shell;

namespace Triforge.Droid;

/// <summary>
/// "Open with" and "Share" of the other apps, for the files the mods open (a seed, settings...) and the mods themselves:
/// nothing of its own to see, it copies them in the app and leaves them to the launcher (<see cref="OpenedFiles"/>), brought in
/// front as it was - a game being played stays there, and takes them itself.
/// </summary>
[Activity(Label = "Triforge", Exported = true, NoHistory = true, ExcludeFromRecents = true, TaskAffinity = "", Theme = "@android:style/Theme.Translucent.NoTitleBar")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault }, DataSchemes = new[] { "content" },
    DataMimeTypes = new[] { "application/octet-stream", "application/json", "application/yaml", "application/x-yaml", "text/yaml", "text/x-yaml", "text/plain", "application/zip" })]
[IntentFilter(new[] { Intent.ActionSend, Intent.ActionSendMultiple }, Categories = new[] { Intent.CategoryDefault },
    DataMimeTypes = new[] { "application/octet-stream", "application/json", "application/yaml", "application/x-yaml", "text/yaml", "text/x-yaml", "application/zip" })]
public sealed class OpenActivity : Activity
{
    protected override void OnCreate(Bundle bundle)
    {
        base.OnCreate(bundle);
        var files = bundle == null ? Of(Intent) : new List<Android.Net.Uri>();
        if (files.Count == 0)
        {
            Finish();
            return;
        }
        // (read before this screen goes: the right to read them goes with it)
        Task.Run(() =>
        {
            string problem = null;
            foreach (var uri in files)
                try { Copy(uri); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Java.Lang.Exception) { problem = "This file could not be read."; }
            RunOnUiThread(() =>
            {
                if (problem != null)
                    Android.Widget.Toast.MakeText(this, problem, Android.Widget.ToastLength.Long)!.Show();
                if (OpenedFiles.All.Length > 0)
                {
                    // as the icon does: the app's screens as they are, the game's on top when there is one
                    StartActivity(PackageManager!.GetLaunchIntentForPackage(PackageName!));
                    LauncherActivity.Open?.FilesCame();
                }
                Finish();
            });
        });
    }

    private static List<Android.Net.Uri> Of(Intent what)
    {
        var all = new List<Android.Net.Uri>();
        if (what?.ClipData is { } clip)
            for (int i = 0; i < clip.ItemCount; i++)
                if (clip.GetItemAt(i)?.Uri is { } uri)
                    all.Add(uri);
        if (all.Count == 0 && what?.Data is { } one)
            all.Add(one);
        all.RemoveAll(u => u.Scheme != ContentResolver.SchemeContent);   // (never a path another app would choose in this one's folder)
        return all;
    }

    private void Copy(Android.Net.Uri uri)
    {
        string name = "file";
        using (var c = ContentResolver!.Query(uri, new[] { IOpenableColumns.DisplayName }, null, null, null))
            if (c != null && c.MoveToFirst())
                name = Path.GetFileName(c.GetString(0) ?? name);
        string folder = Path.Combine(CacheDir!.AbsolutePath, "opened"), file = Path.Combine(folder, ModsBridge.Temporary(name));
        Directory.CreateDirectory(folder);
        using (var from = ContentResolver!.OpenInputStream(uri) ?? throw new IOException(name))
        using (var to = File.Create(file))
            from.CopyTo(to);
        OpenedFiles.Add(file, true, name);
    }
}
