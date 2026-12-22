using System;
using System.IO;
using Android.App;
using Android.Content.Res;
using Android.Runtime;

namespace Triforge.Droid;

/// <summary>
/// The app, in each of its two processes (the launcher's, and the game's: made anew for each game, as on a computer).
/// The app's own folder is "the game's folder" (AppContext.BaseDirectory): the profiles, the saves, the mods and the
/// launcher's data are there, as beside the program on a computer; the files the game opens as files are put there
/// from the app (<see cref="PutFiles"/>).
/// </summary>
[Application]
public sealed class TriforgeApp : Application
{
    public TriforgeApp(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer) { }

    public static string Folder { get; private set; }

    public override void OnCreate()
    {
        base.OnCreate();
        Folder = FilesDir!.AbsolutePath + "/";
        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", Folder);
        Directory.SetCurrentDirectory(Folder);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Note(e.ExceptionObject);
    }

    /// <summary>What stopped the app, kept in its folder (crash.log) and in the system's log.</summary>
    public static void Note(object what)
    {
        Android.Util.Log.Error("Triforge", what?.ToString() ?? "");
        try { File.AppendAllText(Folder + "crash.log", $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {what}\n"); }
        catch (Exception) { }
    }

    /// <summary>The app's files (its assets' files/) put in its folder: at the first start of each installed version.</summary>
    public void PutFiles()
    {
        string mark = Folder + "files.version", version = PackageManager!.GetPackageInfo(PackageName!, 0)!.LastUpdateTime.ToString();
        if (File.Exists(mark) && File.ReadAllText(mark) == version)
            return;
        Put(Assets!, "files", Folder);
        File.WriteAllText(mark, version);
    }

    private static void Put(AssetManager assets, string from, string to)
    {
        foreach (string name in assets.List(from)!)
        {
            string source = from + "/" + name, target = Path.Combine(to, name);
            if (assets.List(source)!.Length > 0)
            {
                Directory.CreateDirectory(target);
                Put(assets, source, target);
                continue;
            }
            using var s = assets.Open(source);
            using var f = File.Create(target);
            s.CopyTo(f);
        }
    }

    /// <summary>A build made to be looked into (never a published one): it takes the tests' settings from its intent.</summary>
    public static bool Debuggable => (Context.ApplicationInfo!.Flags & Android.Content.PM.ApplicationInfoFlags.Debuggable) != 0;
}
