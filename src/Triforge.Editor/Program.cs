using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>A game data the editor works on: its name for the player, its id in the launcher, its data file.</summary>
public sealed record GameDataChoice(string Name, string Id, string DataPath);

/// <summary>
/// The map editor. Only the launcher opens it (Tools > Map Editor): <c>--launcher --assets &lt;zelda3_assets.dat&gt;
/// --name &lt;the game data's name&gt; --id &lt;its id&gt;</c>, the game data chosen there, with the launcher's look
/// (<c>--look night|dark|forest|classic --moving 0|1 --letters triforge|plain</c>). Started alone, it only says to
/// use the launcher (as the game does). <c>--selftest &lt;folder&gt; [--assets ...] [--maps ...]</c> runs the editor's own
/// test off screen (no window shown).
/// </summary>
public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        SystemCulture.Settle(LaunchArgs.Get("TF_CULTURE"));   // (before anything is written or read)
        EditorLook.FromLauncher(Arg(args, "--look"), Arg(args, "--moving"), Arg(args, "--letters"));
        string assets = Arg(args, "--assets");
        string selftest = Arg(args, "--selftest");
        if (Arg(args, "--film") is { } film)
            return SelfTest.Film(film, assets, Arg(args, "--name"), args.Contains("--tour"), Arg(args, "--gd"));
        if (selftest != null)
        {
            Engine.SoundPreview.Silent = true;   // (the self tests are never heard)
            return SelfTest.Run(selftest, assets, Arg(args, "--maps"), args.Contains("--paint"), args.Contains("--events"), args.Contains("--editevents"), args.Contains("--props"), args.Contains("--lists"), args.Contains("--rooms"), args.Contains("--eventwin"), args.Contains("--texts"));
        }
        // any error: the work kept aside and told, the editor goes on (never closed with the changes lost)
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception x) try { MainWindow.Current?.KeepRecovery(); } catch { } };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            Avalonia.Threading.Dispatcher.UIThread.Post(() => MainWindow.Current?.OnError(e.Exception.InnerException ?? e.Exception));
        };
        string menus = Arg(args, "--menucheck");   // (the right click's menus, in the real windows: SelfTest.Menus.cs)
        var data = menus != null ? SelfTest.MenuCheckData(menus, assets) : args.Contains("--launcher") && assets != null && File.Exists(assets)
            ? new GameDataChoice(Arg(args, "--name") ?? "A Link to the Past", Arg(args, "--id") ?? "", assets)
            : null;
        return AppBuilder.Configure(() => new App(data)).UsePlatformDetect().WithInterFont().LogToTrace()
            .StartWithClassicDesktopLifetime(args);
    }

    public static string Arg(string[] args, string name)
    {
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }
}

public sealed class App : Application
{
    private readonly GameDataChoice _data;
    public App() { }
    public App(GameDataChoice data) => _data = data;

    public override void Initialize()
    {
        SystemKeys.Install();
        UiSize.Install();
        WholeMenus.Install();
        // Fluent's controls in the launcher's colours (its "Evening"), then the editor's own look (Theme.axaml)
        var fluent = new FluentTheme();
        fluent.Palettes[Avalonia.Styling.ThemeVariant.Dark] = new ColorPaletteResources
        {
            Accent = Color.Parse("#f2c17d"),
            RegionColor = Color.Parse("#150d12"),
            AltHigh = Color.Parse("#150d12"),
            AltMedium = Color.Parse("#2c1c27"),
            AltMediumLow = Color.Parse("#2c1c27"),
            AltLow = Color.Parse("#2c1c27"),
            AltMediumHigh = Color.Parse("#3a2734"),
            BaseHigh = Color.Parse("#f7ece2"),
            BaseMediumHigh = Color.Parse("#d9c9d0"),
            BaseMedium = Color.Parse("#b9a7b0"),
            BaseMediumLow = Color.Parse("#7a6e5c"),
            BaseLow = Color.Parse("#3a2734"),
            ChromeAltLow = Color.Parse("#f7ece2"),
            ChromeBlackHigh = Color.Parse("#000000"),
            ChromeBlackMedium = Color.Parse("#00000000"),
            ChromeBlackMediumLow = Color.Parse("#00000000"),
            ChromeBlackLow = Color.Parse("#2c1c27"),
            ChromeDisabledHigh = Color.Parse("#3a2734"),
            ChromeDisabledLow = Color.Parse("#7a6e5c"),
            ChromeGray = Color.Parse("#a08890"),
            ChromeHigh = Color.Parse("#4a3242"),
            ChromeLow = Color.Parse("#2c1c27"),
            ChromeMedium = Color.Parse("#3a2734"),
            ChromeMediumLow = Color.Parse("#2c1c27"),
            ChromeWhite = Color.Parse("#f7ece2"),
            ListLow = Color.Parse("#3a2734"),
            ListMedium = Color.Parse("#1affffff"),
        };
        var theme = new Theme();
        Styles.Add(fluent);
        Styles.Add(theme);
        EditorLook.Install(fluent, theme);
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Avalonia.Threading.Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            if (MainWindow.Current == null) return;
            e.Handled = true;
            MainWindow.Current.OnError(e.Exception);
        };
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnLastWindowClose;
            MainWindow.UseInterfaceSize();
            MainWindow.UseLook();
            MainWindow.UseOwnAttacks();
            desktop.MainWindow = _data != null ? new MainWindow(_data) : UseTheLauncher();
            if (desktop.MainWindow is MainWindow editor && desktop.Args?.Contains("--item-maker") == true)
                editor.Opened += async (_, _) => await editor.EditDatabase("Items", 0);
            if (desktop.MainWindow is MainWindow tried && Program.Arg(desktop.Args ?? Array.Empty<string>(), "--menucheck") is { } folder)
                tried.Opened += (_, _) => _ = SelfTest.MenuCheck(tried, folder);
        }
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Started alone: the editor opens from the launcher, which gives it the game data to change.</summary>
    private static Window UseTheLauncher()
    {
        var w = new Window
        {
            Title = "Triforge GD Editor", Width = 460, Height = 210, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        var ok = new Button { Content = "OK", MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, HorizontalContentAlignment = HorizontalAlignment.Center, IsDefault = true };
        ok.Click += (_, _) => w.Close();
        w.Content = new StackPanel
        {
            Margin = new Thickness(22), Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Open the GD Editor from Triforge's launcher", FontSize = 17, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = "In the launcher: Tools > GD Editor. There you choose the game data to change.", Opacity = 0.75, TextWrapping = TextWrapping.Wrap },
                ok,
            },
        };
        w.Height = 250;
        Views.TitleChrome.Dialog(w);
        return w;
    }
}
