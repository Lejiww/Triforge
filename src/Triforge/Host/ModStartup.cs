using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Triforge.Host.DevTools;
using Triforge.Modding;
using Triforge.Presentation.Settings;

namespace Triforge.Host;

/// <summary>
/// The mods (Mods/&lt;folder&gt;/*.dll), loaded once the window exists, on a thread of their own while the loading
/// screen shows their progress (the game does not run meanwhile). Every mod found runs; with a mod running the game is
/// no longer the original one. Pictures are decoded through the graphics device, which belongs to the drawing thread:
/// a mod loading on the loader's thread hands that work over and waits.
/// </summary>
public sealed class ModStartup
{
    private readonly GraphicsDevice _gd;
    private readonly ConcurrentQueue<Action> _mainThreadWork = new();
    private LoadingScreen _loading;
    private Task _task;
    private int _mainThreadId;

    public ModStartup(GraphicsDevice gd)
    {
        _gd = gd;
    }

    /// <summary>The loading screen is up.</summary>
    public bool Loading => _loading != null;

    /// <summary>The player closed the game on the loading screen.</summary>
    public bool QuitRequested { get; private set; }

    public void Start()
    {
        _mainThreadId = Environment.CurrentManagedThreadId;
        Api.ModImage.Decoder = stream => OnMainThread(() =>
        {
            using var tex = Texture2D.FromStream(_gd, stream);
            var px = new uint[tex.Width * tex.Height];
            tex.GetData(px);
            return (tex.Width, tex.Height, px);
        });
        _loading = new LoadingScreen(_gd, quick: TestRun.Requested || Triforge.LaunchArgs.Get("TF_TESTHERE") != null);   // (the editor's test: no wait, its own loading screen follows)
        _task = Task.Run(() =>
        {
            try { Modding.ModLoader.LoadAll(); }
            catch (Exception ex) { Modding.ModLog.Write("loader", $"loading stopped: {ex}"); }
            finally { if (!Modding.ModLoading.Finished) Modding.ModLoading.Finish(); }
        });
    }

    /// <summary>While loading: the work handed to this thread, the loading screen. True once it is done.</summary>
    public bool Update(GameTime gameTime, bool windowActive)
    {
        while (_mainThreadWork.TryDequeue(out var work))
            work();
        _loading.Update(gameTime.ElapsedGameTime.TotalSeconds, _task.IsCompleted,
                        windowActive ? Presentation.Input.PlayerKeys.State : default, !windowActive ? default : Presentation.Input.TouchPad.Shown ? Presentation.Input.TouchPad.AsController() : GamePad.GetState(PlayerIndex.One));
        if (_loading.QuitRequested)
        {
            QuitRequested = true;
            return false;
        }
        if (!_loading.Done)
            return false;
        _loading = null;
        Finish();
        return true;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        _loading.Draw(spriteBatch);
        Shot();
    }

    // --TF_LOADSHOT=<folder> (looking at the loading screen in a test): a picture of it every half second, loading_N.png
    private double _shotAt;
    private int _shots;
    private void Shot()
    {
        string dir = LaunchArgs.Get("TF_LOADSHOT");
        if (dir == null || _shots >= 40) return;
        double now = Environment.TickCount64 / 1000.0;
        if (now - _shotAt < 0.5) return;
        _shotAt = now;
        try
        {
            int w = _gd.PresentationParameters.BackBufferWidth, h = _gd.PresentationParameters.BackBufferHeight;
            var data = new Color[w * h];
            _gd.GetBackBufferData(data);
            using var tex = new Texture2D(_gd, w, h);
            tex.SetData(data);
            Directory.CreateDirectory(dir);
            using var f = File.Create(Path.Combine(dir, $"loading_{_shots++:D2}.png"));
            tex.SaveAsPng(f, w, h);
        }
        catch (Exception) { _shots = 40; }
    }

    /// <summary>The loading screen shows the mods' problems and waits for the player.</summary>
    public bool WaitingForPlayer => _loading?.Waiting == true;

    /// <summary>Starts the game anyway (the dev panel's Continue).</summary>
    public void Continue() => _loading?.Continue();

    // The mods' entries in the options menu; with a mod loaded, the original-game-only settings go, the hooks start and
    // the mods' JSON definitions (their Data folders) are applied and watched. A game data with events with commands
    // (the map editor's, beside its zelda3_assets.dat) starts the hooks too: its events run. Its database's numbers
    // (zelda3_database.json: the sprites' health and touch damage) are given to the game; its own looks (animations)
    // are drawn by the hooks, started for them.
    /// <summary>The mods loaded: what comes after (a dedicated server's too).</summary>
    public static void FinishMods() => Finish();

    private static void Finish()
    {
        Modding.ModsTab.Fill(Modding.ModLoader.Entries, Modding.ModLoader.MenuEntries);
        bool events = Modding.MapEventRunner.Instance.Load(Triforge.ZeldaGame.GameFolders.AssetsFile);
        bool looks = Modding.GameDatabase.Apply(Triforge.ZeldaGame.GameFolders.AssetsFile);   // the editor's database: numbers, looks
        bool rooms = Modding.RoomBook.Apply(Triforge.ZeldaGame.GameFolders.AssetsFile);   // the editor's rooms past the game's, its dungeons
        rooms |= Modding.WorldBook.Apply(Triforge.ZeldaGame.GameFolders.AssetsFile);   // a GD Editor project's own maps and start
        bool test = Modding.EditorTest.Start();   // the GD Editor's Test here (--TF_TESTHERE)
        if (Modding.ModLoader.AnyLoaded || events || looks || rooms || test)
        {
            GameSettings.OriginalGame = false;
            Modding.ModHooks.Start();
            if (Modding.ModLoader.AnyLoaded) Triforge.Api.Definitions.Start();
        }
    }

    private T OnMainThread<T>(Func<T> work)
    {
        if (Environment.CurrentManagedThreadId == _mainThreadId)
            return work();
        T result = default;
        Exception error = null;
        using var done = new ManualResetEventSlim();
        _mainThreadWork.Enqueue(() =>
        {
            try { result = work(); }
            catch (Exception ex) { error = ex; }
            finally { done.Set(); }
        });
        done.Wait();
        if (error != null)
            throw error;
        return result;
    }
}
