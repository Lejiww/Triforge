using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Engine.Settings;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Settings;

/// <summary>One line of the options menu: a choice among <see cref="Choices"/>, or an action (<see cref="Run"/>).</summary>
internal sealed class Setting
{
    public string Label;          // shown in the list (game font: no accents, no ':')
    public string Help;           // shown under the list, word-wrapped
    public string[] ChoiceHelp;   // optional: help of each choice, shown instead of Help for the current one
    public Func<string> HelpNote; // optional: a line added under the help (whose options these are)
    public string HelpText => (ChoiceHelp != null ? ChoiceHelp[Current] : Help) + (HelpNote != null ? " " + HelpNote() : "");
    public string Key;            // a name for the line (its place in the tab, the original choices)
    public string[] Choices;      // displayed values
    public Func<int> Get;         // current choice
    public Action<int> Set;       // store a choice
    public bool NeedsRestart;     // stored now, taken by the game at its next start
    public int AtStart = -1;      // a NeedsRestart setting's choice when the game started
    public bool WaitsForRestart => NeedsRestart && AtStart >= 0 && AtStart != Current;
    public bool IsExit;
    public string Tab;            // the options menu's tab
    public string Group;          // a header of its own in the tab, after the engine's (a mod's line: the mod's name)
    // Depends on the original game's content (rooms, items... hard-coded by the setting's code) rather than on
    // the engine alone: hidden and forced off when the maker plays a modified game. None of the current ones.
    public bool OriginalGameOnly;
    public uint FeatureBit;       // the game's Features0 bit of a game file's option
    public int Original = -1;     // choice matching the original Super Nintendo game (-1: a display preference, kept)
    public Action Run;            // an action line (reset, open a mod's screen): A / left / right runs it
    public Func<int, Question> AskBefore;   // optional: a question before going to that choice (null: none)
    public Func<int> Swatch;      // optional: a color shown on the line (BGR555, -1: none)
    public Func<string> Value;    // optional: a line that only shows something (no choice, no action)
    public string IconFile;       // optional: a picture shown before the label (a mod's icon; "" : the engine's Triforce)
    public Func<bool> Applies;    // optional: false while the line has no effect (another line it works with is off)
    public Func<string> Needs;    // what it works with (the help's note while it does not apply)
    public bool InDebugMenu;      // shown with the debug menu only
    public bool IsDependent;      // drawn under the line it works with
    public bool Cards;            // its choices all shown, side by side, across the list (the picture's presets)
    public bool Bar;              // its choices are the notches of a bar, from the least to the most
    public Func<int, bool> Has;   // optional: a choice that is there now (null: all of them)
    public Func<bool> Kept;       // optional: true while a reset leaves it as it is
    public bool Changed => Run == null && Value == null && Kept?.Invoke() != true && Original >= 0 && Original < (Choices?.Length ?? 0) && Current != Original;
    public bool Available => Applies?.Invoke() != false;

    public int Current => Get();

    /// <summary>The choice after (or before) the one in use, among those there now.</summary>
    public int Next(int dir)
    {
        int n = Choices.Length, v = Current;
        for (int i = 0; i < n; i++)
        {
            v = ((v + dir) % n + n) % n;
            if (Has?.Invoke(v) != false)
                break;
        }
        return v;
    }
}

/// <summary>
/// The options menu's settings: the engine's general ones (<see cref="SettingsStore.General"/>, settings.json) and
/// the options of the game file being played (<see cref="SettingsStore.Current"/>, saves/fileN.json; the new games'
/// defaults while none is). A change goes to the game at once (<see cref="SettingsStore.ApplyLive"/>, then
/// <see cref="Changed"/>), except the picture's shape, taken at the next start.
/// </summary>
internal static class GameSettings
{
    /// <summary>
    /// True while the original A Link to the Past content is played; false once a mod runs. Settings flagged
    /// <see cref="Setting.OriginalGameOnly"/> (code tied to the original content rather than to the engine) are then
    /// hidden and forced off.
    /// </summary>
    public static bool OriginalGame = true;

    /// <summary>Raised after a setting changed (the host applies render flags, features, window size).</summary>
    public static event Action Changed;

    private static readonly string[] kOnOff = { "Off", "On" };
    private static readonly int[] kOpacities = { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 }, kSizes = { 70, 80, 90, 100, 110, 120, 130 },
        kHudSizes = { 50, 60, 75, 90, 100, 110, 125, 150, 175 }, kBrightness = Steps(50, 150, 10), kLight = { 25, 50, 75, 100 }, kVolumes = Steps(0, 100, 5),
        kDeadzones = { 10, 20, 30, 40, 50 };

    public const string GameFileTab = "GAME FILE";

    /// <summary>Menu tabs; MODS only shows when there are mods in the Mods folder.</summary>
    public static string[] Tabs => s_modLines.Count != 0 ? kTabsWithMods : kTabs;
    private static readonly string[] kTabs = Input.TouchPad.Exists
        ? new[] { GameFileTab, "TOUCH", "VIDEO", "HD EFFECTS", "AUDIO", "CONTROLS", "SYSTEM" }
        : new[] { GameFileTab, "VIDEO", "HD EFFECTS", "AUDIO", "CONTROLS", "SYSTEM" };
    private static readonly string[] kTabsWithMods = kTabs.Append("MODS").ToArray();

    // What a phone or a tablet has not: a window, video modes, a keyboard's turbo key, the mod makers' tools (its touch
    // buttons, where a player has them, are the TOUCH tab's)
    private static readonly string[] kNotOnTouch = { "WindowSize", "Fullscreen", "VSync", "TurboKey", "ControllerInBackground", "DebugMode" };
    private static readonly string[] kOnlyOnTouch = { "TouchButtons", "TouchOpacity", "TouchSize", "TouchLayout", "TouchMoves", "TouchFollow", "TouchVibration", "TouchFast", "Orientation", "SecondScreen", "HudOnPanel" };

    private static bool OnThisSystem(Setting s) => !(Input.TouchPad.Exists ? kNotOnTouch : kOnlyOnTouch).Contains(s.Key);

    // MODS tab: one line per mod found, opening its page (information and the mod's own screens).
    private static readonly List<Setting> s_modLines = new();

    private static readonly List<string> s_sizes = new();   // the window's, as the settings write them (Resolution)
    private static Setting s_resolution;

    public static readonly List<Setting> All = Build();

    /// <summary>Settings of a tab; OriginalGameOnly ones are hidden while a modified game is played, the
    /// debug menu's while it is off (<paramref name="hidden"/>: with them, for their texts).</summary>
    public static List<Setting> InTab(int tab, bool hidden = false)
    {
        string name = Tabs[tab];
        if (name == "MODS")
            return new List<Setting>(s_modLines);
        var l = All.Concat(s_modOptions).Where(s => s.Tab == name && (OriginalGame || !s.OriginalGameOnly) && (hidden || DebugMenu || !s.InDebugMenu)).ToList();
        if (name != "TOUCH")   // (the original game had none of it)
            l.Add(ResetLine(tab));
        return l;
    }


    // ---- the groups of a tab's settings (their headers in the list), in their order; a setting not named here goes
    // under its tab's last group, the reset line under none
    private static readonly (string Tab, string Group, string[] Keys)[] kGroups =
    {
        (GameFileTab, "This game file", new[] { "PlayTime", "Achievements" }),
        (GameFileTab, "Items and buttons", new[] { "ItemSwitchLR", "ItemLine", "ItemSwitchLRLimit", "ShowLRItems", "TurnWhileDashing", "CollectItemsWithSword",
            "BreakPotsWithSword", "BreakPotsWithFirstSword", "LeftHanded", "MoreActiveBombs", "CarryMoreRupees", "CancelBirdTravel", "AutomaticTranslation" }),
        (GameFileTab, "The world", new[] { "OpenWorld", "MapFog", "MirrorToDarkworld", "MushroomOnce", "PondBigGifts" }),
        (GameFileTab, "On the screen", new[] { "ShowMaxItemsInYellow", "CarriedObjectsOnTop", "DisableLowHealthBeep" }),
        (GameFileTab, "Bug fixes", new[] { "MiscBugFixes", "GameChangingBugFixes" }),
        ("TOUCH", "On the screen", new[] { "TouchButtons", "TouchOpacity", "TouchSize", "TouchLayout" }),
        ("TOUCH", "Playing", new[] { "TouchMoves", "TouchFollow", "TouchVibration", "TouchFast" }),
        ("VIDEO", "", new[] { "Quality" }),
        ("VIDEO", "The screen", new[] { "Fullscreen", "WindowSize", "Orientation", "SecondScreen", "HudOnPanel", "FillScreen", "RenderLines", "FpsLimit", "MotionSmoothing", "VSync" }),
        ("VIDEO", "How much you see", new[] { "ExtendedAspectRatio", "ExtendY", "WideCamera", "ConsoleEnemies" }),
        ("VIDEO", "The picture", new[] { "Filter", "ScreenEffect", "Brightness", "LinkHairColor" }),
        ("VIDEO", "The HUD and the menus", new[] { "HudSize", "LargeNumbers", "HudAtEdges", "HudLayout", "MenuTextSize" }),
        ("VIDEO", "Counters", new[] { "ShowPlayTime", "ShowFps", "ShowUps" }),
        ("HD EFFECTS", "The map", new[] { "WorldMap", "MapNames", "EnhancedMode7" }),
        ("HD EFFECTS", "Water", new[] { "EnhWater", "EnhWaterSurface", "EnhWaterStyle", "EnhWaterFoam", "EnhWaterMist", "EnhReflections",
            "EnhSkyReflection", "EnhWaterGlints", "EnhCaustics" }),
        ("HD EFFECTS", "Light and sky", new[] { "EnhLights", "LightStrength", "EnhAmbience", "EnhCloudShadows", "EnhAtmosphere", "EnhShadows", "EnhDarkMiasma" }),
        ("HD EFFECTS", "Sprites", new[] { "NoSpriteLimits" }),
        ("AUDIO", "Sound", new[] { "Volume", "MusicPackVolume", "Music", "SoundEffects", "EffectSides" }),
        ("AUDIO", "Quality", new[] { "AudioFrequency" }),
        ("CONTROLS", "Buttons", new[] { "Buttons" }),
        ("CONTROLS", "Speed", new[] { "GameSpeed", "TurboKey", "TurboSpeed" }),
        ("CONTROLS", "Controller", new[] { "PadLayout", "SwapButtons", "StickAsDpad", "Deadzone", "ControllerInBackground", "Vibration" }),
        ("SYSTEM", "The game", new[] { "Autosave", "SkipIntroOnKeypress", "BugLog", "DebugMenu" }),
        ("SYSTEM", "Comfort", new[] { "DimFlashes" }),
        ("SYSTEM", "This device", new[] { "SpeedTest", "Benchmark" }),
        ("SYSTEM", "Debug", new[] { "DebugMode", "OpenReplay" }),
    };

    /// <summary>
    /// The headers there are.
    /// </summary>
    public static IEnumerable<string> Groups => kGroups.Select(g => g.Group).Distinct();

    /// <summary>
    /// A tab's settings in their groups' order, each with its group's name (null: the reset line, under no group).
    /// </summary>
    public static List<(string Group, Setting Setting)> Grouped(int tab)
    {
        string name = Tabs[tab];
        var items = InTab(tab);
        var groups = kGroups.Where(g => g.Tab == name).ToList();
        var result = new List<(string, Setting)>();
        if (groups.Count == 0)
        {
            foreach (var st in items)
                result.Add((st.Key == "Reset" ? null : "", st));
            return result;
        }
        var placed = new HashSet<Setting>();
        foreach (var g in groups)
            foreach (var key in g.Keys)
                foreach (var st in items.Where(i => i.Key == key && !placed.Contains(i)))
                {
                    result.Add((g.Group, st));
                    placed.Add(st);
                }
        string last = groups[^1].Group;
        foreach (var st in items.Where(i => !placed.Contains(i) && i.Key != "Reset").OrderBy(i => i.Group != null))
            result.Add((st.Group ?? last, st));
        foreach (var st in items.Where(i => i.Key == "Reset"))
            result.Add((null, st));
        return result;
    }

    private static readonly Dictionary<string, Setting> s_reset = new();

    private static Setting ResetLine(int tab)
    {
        string t = Tabs[tab];
        if (!s_reset.TryGetValue(t, out var r))
            s_reset[t] = r = new Setting
            {
                Key = "Reset", Label = EngineTexts.OptionsResetLine.Original, Choices = new[] { EngineTexts.OptionsResetOk.Original },
                Tab = t, Get = () => 0, Set = v => { },
                Run = () => AskReset(Array.IndexOf(Tabs, t)),
                Help = t == "VIDEO" ? EngineTexts.OptionsResetHelpVideo.Original : EngineTexts.OptionsResetHelp.Original,
            };
        return r;
    }

    // The mods' own lines in the engine's tabs, under the mod's name.
    private static readonly List<Setting> s_modOptions = new();

    /// <summary>A line of a mod's in one of the engine's tabs (its <see cref="Setting.Tab"/>), under a header of its own.</summary>
    public static void AddModOption(Setting line) => s_modOptions.Add(line);

    /// <summary>The MODS tab's lines (Modding.ModsTab: a line per mod, opening its page).</summary>
    public static void SetModLines(IEnumerable<Setting> lines)
    {
        s_modLines.Clear();
        s_modLines.AddRange(lines);
    }

    /// <summary>The settings of a tab not as in the original game (those the reset line puts back).</summary>
    public static List<Setting> ChangedIn(int tab) => Tabs[tab] == "MODS" ? new List<Setting>() : InTab(tab).FindAll(s => s.Key != "Reset" && s.Changed);

    // The reset line: asked first, with what it puts back (nothing to put back: it does nothing).
    private static void AskReset(int tab)
    {
        var changed = ChangedIn(tab);
        if (changed.Count == 0)
            return;
        var names = changed.Take(6).Select(EngineTexts.Label).ToList();
        string list = string.Join(", ", names) + (changed.Count > names.Count ? ", …" : "");
        var q = new Question(EngineTexts.OptionsResetTitle,
            (changed.Count == 1 ? EngineTexts.OptionsResetAskOne.Text : EngineTexts.OptionsResetAskMany.Format(changed.Count)) + "\n" + list,
            Array.Empty<(string, string)>(), EngineTexts.OptionsResetYes, EngineTexts.OptionsResetNo);
        UiScreens.Open(new ConfirmScreen(q, () => ResetTab(tab)));
    }

    /// <summary>Reset line chosen (and confirmed): every setting of the tab back to its original game choice.</summary>
    public static void ResetTab(int tab)
    {
        foreach (var s in InTab(tab))
            if (s.Original >= 0 && s.Current != s.Original && s.Kept?.Invoke() != true)
                s.Set(s.Original);
        ApplyChanged();
    }

    /// <summary>Choice changed in the menu: stored, then given to the game.</summary>
    public static void Choose(Setting s, int choice)
    {
        s.Set(choice);
        ApplyChanged();
    }

    /// <summary>A setting changed outside <see cref="Choose"/> (a screen of its own): given to the game.</summary>
    public static void ApplyChanged()
    {
        Unsaved = true;
        SettingsStore.ApplyLive();
        Changed?.Invoke();
    }

    /// <summary>A setting was changed and is not written yet.</summary>
    public static bool Unsaved { get; private set; }

    /// <summary>
    /// The window or the screen as it was, while the player tries another (before "keep it?" is answered): this is what is
    /// written meanwhile, so that a screen that shows nothing never comes back at the next start.
    /// </summary>
    internal static (string Resolution, bool Fullscreen)? DisplayBefore;

    /// <summary>settings.json and the game file's options written: a moment after a change, as the menu closes, as the game ends.</summary>
    public static void Save()
    {
        var d = G.Display;
        var tried = (d.Resolution, d.Fullscreen);
        if (DisplayBefore is { } was)
            (d.Resolution, d.Fullscreen) = was;
        SettingsStore.Save();
        (d.Resolution, d.Fullscreen) = tried;
        Unsaved = false;
    }

    /// <summary>The game ends (its window closed with the menu open, too): what was changed is written.</summary>
    public static void SaveIfChanged()
    {
        if (Unsaved)
            Save();
    }

    private static EngineSettings G => SettingsStore.General;
    private static GameFileOptions F => SettingsStore.Current;

    /// <summary>Whose options the GAME FILE tab shows.</summary>
    private static string WhoseOptions() => SettingsStore.CurrentFile != 0
        ? EngineTexts.OptionsWhoseFile.Format(SettingsStore.CurrentFile)
        : EngineTexts.OptionsWhoseNone.Text;

    // original: the choice of the Super Nintendo game (0 off, 1 on), -1 for a display preference that a reset keeps
    private static Setting Toggle(string tab, string key, string label, Func<bool> get, Action<bool> set, string help,
                                  int original = 0) => new Setting
    {
        Tab = tab, Key = key, Label = label, Help = help, Choices = kOnOff,
        Get = () => get() ? 1 : 0, Set = v => set(v != 0), Original = original,
    };

    private static Setting FileOption(string key, string label, uint bit, Func<GameFileOptions, bool> get,
                                      Action<GameFileOptions, bool> set, string help)
    {
        var s = Toggle(GameFileTab, key, label, () => get(F), v => set(F, v), help);
        s.FeatureBit = bit;
        s.HelpNote = WhoseOptions;
        return s;
    }

    private static Setting Pick<T>(string tab, string key, string label, string[] choices, T[] values, Func<T> get,
                                   Action<T> set, string help, int original = -1) => new Setting
    {
        Tab = tab, Key = key, Label = label, Help = help, Choices = choices,
        Get = () => Math.Max(0, Array.IndexOf(values, get())), Set = v => set(values[v]), Original = original,
    };

    // The same, its choices a percentage: the notches of a bar.
    private static Setting Percent(string tab, string key, string label, int[] values, Func<int> get, Action<int> set, string help, int original = -1)
    {
        var s = Pick(tab, key, label, values.Select(v => v + "%").ToArray(), values, get, set, help, original);
        s.Bar = true;
        return s;
    }

    private static int[] Steps(int from, int to, int by) => Enumerable.Range(0, (to - from) / by + 1).Select(i => from + i * by).ToArray();

    // The value of a list nearest to one the player wrote by hand.
    private static int Nearest(int[] values, double v) => values.MinBy(o => Math.Abs(o - v));

    // A counter in the picture's corner, or in the window's title where there is a window.
    private static Setting Counter(string key, string label, Func<CounterPlace> get, Action<CounterPlace> set, string help) => Input.TouchPad.Exists
        ? Toggle("VIDEO", key, label, () => get() == CounterPlace.Screen, v => set(v ? CounterPlace.Screen : CounterPlace.Off), help + " It is in the top right corner.")
        : Pick("VIDEO", key, label, new[] { "Off", "Title", "Screen" }, new[] { CounterPlace.Off, CounterPlace.Title, CounterPlace.Screen }, get, set,
            help + " Title puts it in the window title and Screen in the top right corner.", original: 0);

    private static List<Setting> Build() => new List<Setting>
    {
        // ---- GAME FILE: how the game plays, each game file its own (the game's [Features]) ----
        PlayTime(),
        FileOption("ItemSwitchLR", "Items on L and R", Features.kFeatures0_SwitchLR, o => o.ItemsOnLR, (o, v) => o.ItemsOnLR = v,
            "L and R switch the equipped item. In the item menu, hold X, L or R to put the selected item on that button. B with it takes the item off again and gives the button its own work back. Y plus a direction reorders the items."),
        FileOption("ItemLine", "Hold L or R to choose", Features.kFeatures0_ItemLine, o => o.ItemLine, (o, v) => o.ItemLine = v,
            "With Items on L and R turned on, keep L or R down and your items show in a line, while the game waits. Left and right choose the one on Y. Hold Y with them to sort the line. Let go of L or R to play on."),
        FileOption("ItemSwitchLRLimit", "L and R: first four only", Features.kFeatures0_SwitchLRLimit, o => o.LRCycleLimit, (o, v) => o.LRCycleLimit = v,
            "With Items on L and R turned on, the L and R buttons only cycle through the first four items of the menu instead of all of them."),
        FileOption("ShowLRItems", "Show the items on L and R", 0, o => o.ShowLRItems, (o, v) => o.ShowLRItems = v,
            "With Items on L and R turned on, the items you put on L, R and X are shown at the top of the screen, under the one on Y."),
        FileOption("TurnWhileDashing", "Turn while dashing", Features.kFeatures0_TurnWhileDashing, o => o.TurnWhileDashing, (o, v) => o.TurnWhileDashing = v,
            "Lets Link change direction while dashing with the Pegasus Boots. In the original game, a dash always goes straight until it hits something or is stopped."),
        FileOption("MirrorToDarkworld", "Mirror to the Dark World", Features.kFeatures0_MirrorToDarkworld, o => o.MirrorToDarkWorld, (o, v) => o.MirrorToDarkWorld = v,
            "The Magic Mirror can also warp Link from the Light World to the Dark World. In the original game, it only works from the Dark World back to the Light World."),
        FileOption("CollectItemsWithSword", "Sword picks up items", Features.kFeatures0_CollectItemsWithSword, o => o.SwordCollectsItems, (o, v) => o.SwordCollectsItems = v,
            "A sword swing picks up hearts, rupees and other items lying on the ground, so you no longer have to walk over them."),
        FileOption("BreakPotsWithSword", "Sword breaks pots", Features.kFeatures0_BreakPotsWithSword, o => o.SwordBreaksPots, (o, v) => o.SwordBreaksPots = v,
            "With the Master Sword or a better sword, a swing breaks pots instead of only lifting them. The weakest sword keeps the original behavior."),
        FileOption("BreakPotsWithFirstSword", "The first sword too", Features.kFeatures0_PotsWithFirstSword, o => o.FirstSwordBreaksPots, (o, v) => o.FirstSwordBreaksPots = v,
            "With Sword breaks pots turned on, the first sword of the game breaks the pots too."),
        FileOption("DisableLowHealthBeep", "No low health beep", Features.kFeatures0_DisableLowHealthBeep, o => o.NoLowHealthBeep, (o, v) => o.NoLowHealthBeep = v,
            "Turns off the repeated warning beep that plays while Link has very little health left."),
        FileOption("ShowMaxItemsInYellow", "Full counters in yellow", Features.kFeatures0_ShowMaxItemsInYellow, o => o.MaxInYellow, (o, v) => o.MaxInYellow = v,
            "The rupee, bomb and arrow counters turn yellow when they reach their maximum, so you know you cannot carry more."),
        FileOption("MoreActiveBombs", "Four bombs at once", Features.kFeatures0_MoreActiveBombs, o => o.MoreBombs, (o, v) => o.MoreBombs = v,
            "Up to four bombs can be on screen at the same time. The original game only allows two."),
        FileOption("CarryMoreRupees", "Big wallet", Features.kFeatures0_CarryMoreRupees, o => o.BigWallet, (o, v) => o.BigWallet = v,
            "The wallet holds ten times more rupees than in the original game. The rupee counter grows to show the extra digit."),
        FileOption("CarriedObjectsOnTop", "Carried items in front", Features.kFeatures0_CarriedObjectsOnTop, o => o.CarriedObjectsOnTop, (o, v) => o.CarriedObjectsOnTop = v,
            "An item that Link carries over his head, such as a pot or a rock, stays visible in front of cell bars and wall tops. In the original game, part of it hides behind them."),
        FileOption("MushroomOnce", "Mushroom taken once", Features.kFeatures0_MushroomOnce, o => o.MushroomOnce, (o, v) => o.MushroomOnce = v,
            "The mushroom of the Lost Woods does not come back once Link took it. In the original game, it is there again until the witch's powder is ready."),
        FileOption("PondBigGifts", "Big gifts to the pond", Features.kFeatures0_PondBigGifts, o => o.PondBigGifts, (o, v) => o.PondBigGifts = v,
            "The fairy of the Pond of Happiness takes 100 rupees at once for one upgrade. Or enough for all the bomb or arrow upgrades you still miss: she gives them together and each one costs 100 rupees as before. In the original game, it is 5 to 50 rupees at a time."),
        FileOption("OpenWorld", "Open world", Features.kFeatures0_OpenWorld, o => o.OpenWorld, (o, v) => o.OpenWorld = v,
            "No screen change between the areas of the Light and the Dark World: the view follows Link from one to the next. Where the two areas do not look alike, the view fades out and in. Enemies move only while Link can see them."),
        FileOption("MapFog", "Map fog", 0, o => o.MapFog, (o, v) => o.MapFog = v,
            "The world map shows only the places Link has been to. The rest stays under the clouds on the Real world map, and is not drawn yet on the Parchment. The places count from the start of the game file."),
        FileOption("CancelBirdTravel", "Cancel the bird's flight", Features.kFeatures0_CancelBirdTravel, o => o.CancelBirdTravel, (o, v) => o.CancelBirdTravel = v,
            "While choosing where the bird flies Link with the flute, pressing X cancels the trip and leaves Link where he was."),
        FileOption("AutomaticTranslation", "Automatic translation", Features.kFeatures0_AutomaticTranslation, o => o.AutomaticTranslation, (o, v) => o.AutomaticTranslation = v,
            "Once Link has the Book of Mudora, press A to read the ancient Hylian texts, whatever item he has equipped. It works just as if he used the book: the Desert Palace opens, and the tablets of Ether and Bombos give their magic if he has the Master Sword. In the original game, the book must be equipped."),
        FileOption("LeftHanded", "Left-handed Link", Features.kFeatures0_LeftHanded, o => o.LeftHanded, (o, v) => o.LeftHanded = v,
            "Link always holds his sword and items in his left hand, and his shield on his right arm. In the original game, he swaps hands when he faces right. With the sword held out to the right, his shield now blocks from below instead of from above."),
        Kept(FileOption("Achievements", "Achievements", 0, o => o.Achievements, (o, v) => o.Achievements = v,
            "Achievements are unlocked as this game file is played: the game's own and those of the mods. Each game file has its own. Off, nothing is unlocked and nothing pops up. They are listed in the pause menu.")),
        FileOption("MiscBugFixes", "Bug fixes", Features.kFeatures0_MiscBugFixes, o => o.BugFixes, (o, v) => o.BugFixes = v,
            "Fixes various bugs and glitches of the original game. These fixes do not change how the game plays."),
        FileOption("GameChangingBugFixes", "Bug fixes that change play", Features.kFeatures0_GameChangingBugFixes, o => o.GameChangingBugFixes, (o, v) => o.GameChangingBugFixes = v,
            "Fixes deeper bugs of the original game. Some well-known tricks and glitches that speedrunners use will no longer work."),

        // ---- VIDEO ----
        new Setting
        {
            Tab = "VIDEO", Key = "Quality", Label = "Picture quality", Choices = new[] { "Fast", "Balanced", "Beautiful", "Custom" }, Cards = true,
            Get = () => (int)PicturePresets.Of(G), Set = v => PicturePresets.Choose(G, (PicturePreset)v),
            Has = v => v != (int)PicturePreset.Custom || PicturePresets.HasOwn(G),
        },
        Pick("VIDEO", "Orientation", "Screen orientation", new[] { "Landscape", "Auto", "Portrait" },
            new[] { ScreenTurn.Landscape, ScreenTurn.Auto, ScreenTurn.Portrait }, () => G.Display.Orientation, v => G.Display.Orientation = v,
            "Which way you hold the screen. Auto turns with it. Held upright, the game is at the top, the buttons at the bottom, and between them the hearts, the counters, the items (touch one to put it on Y) and the map."),
        Pick("VIDEO", "SecondScreen", "Lower screen", new[] { "Auto", "Always", "Never" },
            new[] { SecondScreenMode.Auto, SecondScreenMode.Always, SecondScreenMode.Never }, () => G.Display.SecondScreen, v => G.Display.SecondScreen = v,
            "Shows the hearts, the counters, the items (touch one to put it on Y) and the map on the lower screen, while the game has the upper one. Auto does it on the consoles with two screens. Always does it on any screen connected, a television too: it then shows this instead of a copy of the game."),
        Pick("VIDEO", "HudOnPanel", "Show the HUD on", new[] { "Upper screen", "Lower screen" }, new[] { false, true },
            () => G.Display.HudOnPanel, v => G.Display.HudOnPanel = v,
            "Where the hearts, the magic and the counters are: over the game on the upper screen, or on the lower screen. Never on both. With one screen held upright, the lower screen is the part under the game.", original: -1),
        Resolution(),
        Pick("VIDEO", "RenderLines", "Render resolution", new[] { "Full", "1440p", "1080p", "720p", "540p" }, new[] { 0, 1440, 1080, 720, 540 },
            () => G.Display.RenderLines, v => G.Display.RenderLines = v,
            "How finely the filters, the HD effects and the drawn world maps are made before the picture is enlarged to your screen. Full is the sharpest. Lower is faster" + (Input.TouchPad.Exists ? " and saves the battery" : "") + ". Without them it changes nothing. The menus stay sharp."),
        Toggle("VIDEO", "FillScreen", "Fill screen", () => G.Display.FillScreen, v => G.Display.FillScreen = v,
            (Input.TouchPad.Exists ? "Scales the picture to fill the screen." : "Scales the picture to fill the window or the screen.") + " Off keeps every pixel exactly the same size which can leave black borders around the picture.", original: -1),
        Toggle("VIDEO", "Fullscreen", "Fullscreen", () => G.Display.Fullscreen, v => G.Display.Fullscreen = v,
            "Shows the game on the whole screen instead of in a window.", original: -1),
        Pick("VIDEO", "Filter", "Filter", Shaders.FilterLabels, Shaders.FilterNames, () => G.Display.Filter ?? "", v => G.Display.Filter = v,
            null, original: 0),
        Pick("VIDEO", "ScreenEffect", "Screen effect", Shaders.EffectLabels, Shaders.EffectNames, () => G.Display.ScreenEffect ?? "", v => G.Display.ScreenEffect = v,
            null, original: 0),
        Percent("VIDEO", "Brightness", "Brightness", kBrightness, () => Nearest(kBrightness, G.Display.Brightness), v => G.Display.Brightness = v,
            "How bright the game's picture is. Above 100%, the dark places get lighter the most: black stays black and white is not washed out. Below 100%, the whole picture is dimmer. The menus drawn over the game do not change.", original: 5),
        Pick("VIDEO", "FpsLimit", "FPS limit", new[] { "30", "50", "60", "90", "120", "144", "160", "Max" }, new[] { 30, 50, 60, 90, 120, 144, 160, 0 },
            () => G.Display.FpsLimit, v => G.Display.FpsLimit = v,
            "Most pictures shown per second. The game always runs at its normal speed of sixty frames per second, whatever you pick. A limit above what your screen can show follows the screen. Max draws as fast as it can: with VSync it follows the screen too.", original: 2),
        Toggle("VIDEO", "VSync", "VSync", () => G.Display.VSync, v => G.Display.VSync = v,
            "Waits for the screen to refresh before showing a picture, so no tearing line appears (with Max too). With an FPS limit at or above your screen's refresh rate, the pictures always follow the screen.", original: -1),
        Toggle("VIDEO", "MotionSmoothing", "Motion smoothing", () => G.Display.MotionSmoothing, v => G.Display.MotionSmoothing = v,
            "With an FPS limit above 60, the pictures between two of the game's frames show the scrolling and the characters part of the way, so the motion looks as smooth as the screen allows. The game itself still runs at 60 frames per second; the picture shows about half a frame later."),
        AspectRatio(),
        Toggle("VIDEO", "ExtendY", "Taller screen", () => G.Display.TallerScreen, v => G.Display.TallerScreen = v,
            "Shows sixteen more lines at the bottom of the picture."),
        Toggle("VIDEO", "WideCamera", "Wide camera", () => G.Effects.WideCamera, v => G.Effects.WideCamera = v,
            "With a wide or taller screen, the view stays inside the current area at its edges, so no black band shows. Link is then off center near the edges."),
        Toggle("VIDEO", "ConsoleEnemies", "Enemies as on the console", () => G.Display.ConsoleEnemies, v => G.Display.ConsoleEnemies = v,
            "With a wide or taller screen, the enemies wake up and move only once they are where the original 4:3 picture would show them, for those who know the game's timing by heart. Some then appear inside the picture instead of walking in from its edge."),
        Percent("VIDEO", "HudSize", "HUD size", kHudSizes, () => Nearest(kHudSizes, G.Display.HudSize), v => { G.Display.HudSize = v; HudPlaces.Redraw(); },
            "How big the hearts, the magic, the item, the counters and what your mods add to them are. Above 100% they grow as far as they fit side by side in the picture: a little in the original 4:3 picture, much more in a wide one.", original: Array.IndexOf(kHudSizes, 100)),
        Toggle("VIDEO", "LargeNumbers", "Large counter numbers", () => G.Display.LargeNumbers, v => { G.Display.LargeNumbers = v; HudPlaces.Redraw(); },
            "The numbers of rupees, bombs, arrows and keys are taller, with a dark line around them, so they read well over any ground. The rest of the display keeps its size: HUD size makes all of it bigger."),
        Toggle("VIDEO", "HudAtEdges", "Spread the HUD", () => G.Display.HudAtEdges, v => G.Display.HudAtEdges = v,
            "With a wide screen, the magic and the item go to the left of the picture, the counters to its middle and the hearts to its right, with the same space between them, instead of staying where the 4:3 picture ends."),
        new Setting
        {
            Tab = "VIDEO", Key = "HudLayout", Label = "Move the HUD", Choices = new[] { "Open" }, Get = () => 0, Set = v => { },
            Run = () => UiScreens.Open(new HudLayoutScreen()),
            Help = "Put each part of the game's display where you want it: the hearts, the magic, the item, the counters, the keys, and what your mods add. With the controller, the keyboard, the mouse or a finger.",
        },
        HairColor(),
        Counter("ShowFps", "Show FPS",
            () => G.Display.ShowFps, v => G.Display.ShowFps = v,
            "Frames per second of the display. How many pictures your screen shows each second."),
        Counter("ShowPlayTime", "Show play time",
            () => G.Display.ShowPlayTime, v => G.Display.ShowPlayTime = v,
            "The time played on the game file, as the FPS are shown. It stops while the game is paused. A plus after it: the game file was begun before its time was counted."),
        Pick("VIDEO", "MenuTextSize", "Menu text size", new[] { "Normal", "Large", "Larger" }, new[] { 100, 115, 130 },
            () => G.Display.MenuTextSize >= 130 ? 130 : G.Display.MenuTextSize >= 115 ? 115 : 100, v => G.Display.MenuTextSize = v,
            "The size of the text in the engine's menus: the pause menu, the options, the achievements and the mods' pages. Larger reads better from a sofa or on a small screen. The game's own text keeps its size, and its display has an option of its own: HUD size."),
        ButtonsLine(),
        Counter("ShowUps", "Show UPS",
            () => G.Display.ShowUps, v => G.Display.ShowUps = v,
            "Updates per second of the game. How many game frames run each second. Sixty is the normal Super Nintendo speed."),

        // ---- TOUCH: the buttons over the game (a phone, a tablet) ----
        Pick("TOUCH", "TouchButtons", "Buttons on the screen", new[] { "Auto", "Always", "Never" },
            new[] { TouchButtons.Auto, TouchButtons.Always, TouchButtons.Never }, () => G.Touch.Buttons, v => G.Touch.Buttons = v,
            "The Super Nintendo's buttons drawn over the game. Auto hides them while a controller is connected. With Never, the system's Back opens the pause menu."),
        Percent("TOUCH", "TouchOpacity", "Opacity", kOpacities, () => Nearest(kOpacities, G.Touch.Opacity), v => G.Touch.Opacity = v,
            "How much the buttons hide the game under them: 10% lets almost everything through, 100% is solid."),
        Percent("TOUCH", "TouchSize", "Button size", kSizes, () => Nearest(kSizes, G.Touch.Size), v => G.Touch.Size = v,
            "How big the buttons are."),
        new Setting
        {
            Tab = "TOUCH", Key = "TouchLayout", Label = "Move the buttons", Choices = new[] { "Open" }, Get = () => 0, Set = v => { },
            Run = () => UiScreens.Open(new TouchLayoutScreen()),
            Help = "Drag the cross and each group of buttons where your thumbs want them.",
        },
        Pick("TOUCH", "TouchMoves", "Move Link with", new[] { "Cross", "Round stick" },
            new[] { TouchMoves.Cross, TouchMoves.Stick }, () => G.Touch.Moves, v => G.Touch.Moves = v,
            "The Super Nintendo's cross, or a round stick you push toward where Link should go. Link walks in the game's eight directions with both. With Cross under the thumb, the stick too comes wherever your thumb lands."),
        Toggle("TOUCH", "TouchFollow", "Cross under the thumb", () => G.Touch.FollowThumb, v => G.Touch.FollowThumb = v,
            "The cross comes under your thumb wherever it lands on the left of the screen, and follows it. Off, the cross stays in its place.", original: -1),
        Toggle("TOUCH", "TouchVibration", "Vibration", () => G.Touch.Vibration, v => G.Touch.Vibration = v,
            "A light tap under the finger for each button pressed. The phone's own vibration settings still apply.", original: -1),
        Toggle("TOUCH", "TouchFast", "Fast-forward button", () => G.Touch.FastForward, v => G.Touch.FastForward = v,
            "One more button: touch it and the game runs faster, touch it again and it is back to normal. Turbo speed (Controls) sets how fast. The achievements earned after using it are not marked clean until the game file is opened again.", original: -1),

        // ---- HD EFFECTS ----
        Pick("HD EFFECTS", "WorldMap", "World map", new[] { "Original", "Original HD", "Real world", "Parchment" },
            new[] { WorldMapStyle.Original, WorldMapStyle.OriginalHd, WorldMapStyle.RealWorld, WorldMapStyle.Parchment }, () => G.Effects.WorldMap, v => G.Effects.WorldMap = v,
            null, original: 0),
        Pick("HD EFFECTS", "MapNames", "Place names", new[] { "Off", "On parchment", "Always" },
            new[] { MapNamesMode.Off, MapNamesMode.Parchment, MapNamesMode.Always }, () => G.Effects.MapNames, v => G.Effects.MapNames = v,
            "The names of the places (Kakariko Village, Hyrule Castle, Lake Hylia...) written on the world map: in ink on the Parchment map, and if you want also as small labels on the Real world map. With the map fog, only the places Link has seen.", original: 0),
        Toggle("HD EFFECTS", "EnhancedMode7", "HD zoom effects", () => G.Effects.ZoomEffects, v => G.Effects.ZoomEffects = v,
            "Draws the game's other zoom and rotation effects (the title's Triforce, the ending...) at a much higher resolution than the Super Nintendo could. The world map has its own choice."),
        Toggle("HD EFFECTS", "EnhWater", "HD water", () => G.Effects.Water, v => G.Effects.Water = v,
            "Enhancement. Lakes, rivers and moats get smooth waves drawn at the full size of your screen. The water bends what lies under it, and rain makes rings on it. The game itself is not changed."),
        Toggle("HD EFFECTS", "EnhWaterSurface", "Water surface", () => G.Effects.WaterSurface, v => G.Effects.WaterSurface = v,
            "Enhancement. With HD water, the water is drawn anew at the full size of your screen in the color of each place, deeper and darker away from the shore, with fine moving waves. Off, the effects are laid over the game's own water."),
        Pick("HD EFFECTS", "EnhWaterStyle", "Water style", new[] { "Painted", "Realistic" },
            new[] { WaterStyle.Painted, WaterStyle.Realistic }, () => G.Effects.WaterStyle, v => G.Effects.WaterStyle = v,
            "Enhancement. The look of the HD water surface. Realistic has the waves of real water and keeps the shallow water you can walk in clearly apart from the deep water.", original: 0),
        Toggle("HD EFFECTS", "EnhWaterFoam", "Foam on the shores", () => G.Effects.WaterFoam, v => G.Effects.WaterFoam = v,
            "Enhancement. With the HD water surface, soft foam laps along the shores."),
        Toggle("HD EFFECTS", "EnhWaterMist", "Mist over lakes", () => G.Effects.WaterMist, v => G.Effects.WaterMist = v,
            "Enhancement. With HD water, now and then a thin veil of mist drifts low over lakes and rivers. Never in the rain."),
        Toggle("HD EFFECTS", "EnhReflections", "Reflections", () => G.Effects.Reflections, v => G.Effects.Reflections = v,
            "Enhancement. With HD water, Link, the enemies and the people standing by the water are mirrored in it, and the reflection ripples with the waves."),
        Toggle("HD EFFECTS", "EnhSkyReflection", "Sky in the water", () => G.Effects.SkyReflection, v => G.Effects.SkyReflection = v,
            "Enhancement. With HD water, the sky and the clouds passing over are mirrored in the water. The same clouds as their shadows. Grey in the rain. Indoors, the dim light of the room."),
        Toggle("HD EFFECTS", "EnhWaterGlints", "Sun glints", () => G.Effects.WaterGlints, v => G.Effects.WaterGlints = v,
            "Enhancement. With HD water, the sun shines softly on the waves. No glints under the shadow of a cloud. Indoors, the light of the room glints faintly."),
        Toggle("HD EFFECTS", "EnhCaustics", "Caustics", () => G.Effects.Caustics, v => G.Effects.Caustics = v,
            "Enhancement. With HD water, faint moving patterns of light play on the bottom of shallow water."),
        Toggle("HD EFFECTS", "EnhLights", "Torches and lamps light", () => G.Effects.Lights, v => G.Effects.Lights = v,
            "Enhancement. Torches, flames and fire glow softly. In dark rooms, the lantern casts a smooth flickering light around Link, toward where he looks, instead of the hard cone."),
        Percent("HD EFFECTS", "LightStrength", "Light strength", kLight, () => Nearest(kLight, G.Effects.LightStrength), v => G.Effects.LightStrength = v,
            "With HD lights, how strong the glow of the flames is and how much they color what is around them. Less keeps the room closer to its own colors."),
        Toggle("HD EFFECTS", "EnhAmbience", "Room ambience", () => G.Effects.Ambience, v => G.Effects.Ambience = v,
            "Enhancement. With HD lights, the lit rooms are in a dim light: their torches glow, Link's lamp lights around him, and the more torches burn, the brighter the room. The dark rooms stay as the game has them."),
        Toggle("HD EFFECTS", "EnhCloudShadows", "Cloud shadows", () => G.Effects.CloudShadows, v => G.Effects.CloudShadows = v,
            "Enhancement. The shadows of big soft clouds drift with the wind over the overworld, but not under the trees of the Lost Woods. More clouds in the rain and in the Dark World."),
        Toggle("HD EFFECTS", "EnhDarkMiasma", "Dark World miasma", () => G.Effects.DarkMiasma, v => G.Effects.DarkMiasma = v,
            "Enhancement. In the Dark World, a purple haze creeps over the ground, and dim sparks of dark magic drift up into the air."),
        Toggle("HD EFFECTS", "EnhAtmosphere", "Atmosphere", () => G.Effects.Atmosphere, v => G.Effects.Atmosphere = v,
            "Enhancement. Mist floats in the Lost Woods. Fine rain falls during the storm, and the Dark World looks colder."),
        Toggle("HD EFFECTS", "EnhShadows", "Soft shadows", () => G.Effects.SoftShadows, v => G.Effects.SoftShadows = v,
            "Enhancement. Enemies and people that have no shadow of their own get a soft shadow on the ground under their feet."),
        NoSpriteLimit(),

        // ---- AUDIO ----
        Toggle("AUDIO", "Music", "Music", () => G.Audio.Music, v => G.Audio.Music = v,
            "Plays the background music. Turn it off to keep only the sound effects while you play. The game itself is not changed, so music cues still happen silently.", original: 1),
        Toggle("AUDIO", "SoundEffects", "Sound effects", () => G.Audio.SoundEffects, v => G.Audio.SoundEffects = v,
            "Plays the sound effects, such as sword swings, menu sounds and enemy noises. Turn it off to keep only the music.", original: 1),
        Pick("AUDIO", "EffectSides", "Effects to the sides", new[] { "Original", "Softer", "Off" }, new[] { 0, 1, 2 }, () => (int)G.Audio.EffectSides,
            v => G.Audio.EffectSides = (EffectSidesMode)v,
            "The game plays a sound at the side of the screen almost only in the speaker of that side. On headphones, a sword swing or an enemy there can seem faint. Softer keeps the side, but plays more in the other speaker. Off plays every effect in both speakers alike.", original: 0),

        Percent("AUDIO", "Volume", "Volume", kVolumes, () => Nearest(kVolumes, G.Audio.Volume), v => G.Audio.Volume = v,
            "How loud the whole sound plays, music and sound effects together.", original: kVolumes.Length - 1),
        Percent("AUDIO", "MusicPackVolume", "Music pack volume", kVolumes, () => Nearest(kVolumes, G.Audio.MsuVolume), v => G.Audio.MsuVolume = v,
            "How loud a music pack plays beside the game's own sound. Turn it down if the pack covers the sword and the enemies. The music and sounds of other mods follow it too.", original: kVolumes.Length - 1),
        Restart(Pick("AUDIO", "AudioFrequency", "Sound quality", new[] { "32000 Hz", "44100 Hz", "48000 Hz" }, new[] { 32000, 44100, 48000 },
            () => G.Audio.Frequency <= 32000 ? 32000 : G.Audio.Frequency >= 48000 ? 48000 : 44100, v => G.Audio.Frequency = v,
            "How many sound samples are played per second. 32000 Hz is the Super Nintendo's own; 44100 Hz and 48000 Hz suit most sound cards. Taken at the next start.", original: 1)),

        // ---- CONTROLS ----
        Pick("CONTROLS", "GameSpeed", "Game speed", new[] { "Normal", "x2" }, new[] { 1, 2 }, () => G.Controls.GameSpeed >= 2 ? 2 : 1,
            v => G.Controls.GameSpeed = v,
            "Normal runs the game at the Super Nintendo speed. Two runs the whole game twice as fast all the time, with faster sound too. " + (Input.TouchPad.Exists ? "The fast-forward button" : "The turbo key") + " still goes faster. Playing faster than the console means the achievements earned after it are not marked clean until the game file is opened again.", original: 0),
        Toggle("CONTROLS", "TurboKey", "Turbo", () => G.Controls.TurboKey, v => G.Controls.TurboKey = v,
            "While the turbo key or button is held, the game runs faster, as set by Turbo speed. The key is the one left of the one key until you choose another under Change buttons, where a controller button can do it too. On a French keyboard, it is the square key under Escape. Holding it while a game file is played means the achievements earned after it are not marked clean until the game file is opened again."),
        Pick("CONTROLS", "TurboSpeed", "Turbo speed", new[] { "x2", "x4", "x8" }, new[] { 2, 4, 8 }, () => G.Controls.TurboSpeed, v => G.Controls.TurboSpeed = v,
            (Input.TouchPad.Exists ? "How much faster the game runs with the fast-forward button. Two four" : "How much faster the game runs while the turbo key is held. Two four") + " or eight times the normal speed. The sound plays faster too like a fast forward.", original: 1),
        PadLayoutLine(),
        Toggle("CONTROLS", "SwapButtons", "Swap A/B and X/Y", () => G.Controls.SwapButtons,
            v => { G.Controls.SwapButtons = v; G.Controls.LayoutAsked = true; Triforge.Presentation.Input.InputBindings.Told(); },
            "On your controller, A and B change places, and so do X and Y. Turn it on if they are the wrong way round, as they can be on a Nintendo or a Super Nintendo style controller.", original: -1),
        Toggle("CONTROLS", "StickAsDpad", "Stick moves Link", () => G.Controls.StickAsDpad,
            v => { G.Controls.StickAsDpad = v; Triforge.Presentation.Input.InputBindings.StickAsDpad = v; },
            "A controller's left stick moves Link as the cross does. Off: only the cross moves him.", original: 1),
        Percent("CONTROLS", "Deadzone", "Stick dead zone", kDeadzones, () => Nearest(kDeadzones, G.Controls.Deadzone * 100),
            v => { G.Controls.Deadzone = v / 100f; Triforge.Presentation.Input.InputBindings.Deadzone = v / 100f; },
            "How far a stick must be pushed before it counts. More if Link moves on his own with a worn stick; less for a light touch.", original: 2),
        Toggle("CONTROLS", "ControllerInBackground", "Controller in the background", () => G.Controls.InBackground, v => G.Controls.InBackground = v,
            "The controller still plays while another window is in front: a chat, a guide or the program that streams your game. The keyboard and the mouse only play while the game's own window is in front.", original: 0),
        Toggle("CONTROLS", "Vibration", "Vibration", () => G.Controls.Vibration, v => G.Controls.Vibration = v,
            Input.TouchPad.Exists ? "The controller or the phone shakes when a mod asks for it, such as a fish biting. The game itself has no vibration."
                : "The controller shakes when a mod asks for it, such as a fish biting. The game itself has no vibration.", original: -1),

        // ---- SYSTEM ----
        Toggle("SYSTEM", "Autosave", "Autosave", () => G.System.Autosave, v => G.System.Autosave = v,
            "When you quit, the exact moment you are at is kept apart from your game files (a save state), and the next start resumes right there. Your game files themselves are only written when you save in the game. Resuming this way counts as a loaded state: the achievements earned after it are not marked clean until the game file is opened again from the file select."),
        Toggle("SYSTEM", "SkipIntroOnKeypress", "Skip the intro", () => G.System.SkipIntro, v => G.System.SkipIntro = v,
            "Pressing a button during the opening story and the title sequence jumps straight to the file select screen instead of waiting."),
        Toggle("SYSTEM", "DimFlashes", "Dim flashes", () => G.System.DimFlashes, v => G.System.DimFlashes = v,
            "Softens the bright full-screen flashes, such as lightning, as in the Virtual Console releases. Easier on the eyes."),
        Toggle("SYSTEM", "BugLog", "Bug log", () => G.System.BugLog, v => G.System.BugLog = v,
            "Keeps what happens as you play, in this profile's folder, so that a moment you mark as a bug can be reported with all it takes to find it. Nothing is sent by itself. Turn it off if the game is slow on this device."),
        Toggle("SYSTEM", "DebugMenu", "Debug menu", () => DebugMenu, v => (G.System.DebugMenu, G.System.DebugMode) = (v, v && G.System.DebugMode),
            "Shows the Debug options under this page: the mod makers' tools, and the replays of bug reports, to watch or play again. Turning it off turns the debug mode off too. You do not need it to report a bug: use Mark this moment for bug report in the pause menu."),
        SpeedTestLine(),
        BenchmarkLine(),
        DebugLine(),
        ReplayLine(),
    }.Where(OnThisSystem).Select(WithChoiceHelp).Select(WithStartChoice).Select(WithNeeds).ToList();

    // The keyboard key and the controller input of each SNES button: a screen of its own.
    private static Setting ButtonsLine() => new Setting
    {
        Tab = "CONTROLS", Key = "Buttons", Label = "Change buttons", Choices = new[] { "Open" },
        Get = () => 0, Set = v => { },
        Run = ButtonsScreen.Show,
        Help = Input.TouchPad.Exists
            ? "The buttons of a controller or a keyboard connected to this device: which one does each Super Nintendo button, which open the pause menu, which save and quit at once, and which confirm in the menus. The buttons on the screen have their own tab, Touch."
            : "The keyboard key and the controller button of each Super Nintendo button. Also what opens the pause menu and what saves and quits at once (several held together), and what confirms and goes back in the menus only. Every connected controller uses the same buttons. In the menus the arrows, Enter, Escape, Q and E always work too.",
    };

    // Where the controller's four buttons are: two presses, and the line under it is set.
    private static Setting PadLayoutLine() => new Setting
    {
        Tab = "CONTROLS", Key = "PadLayout", Label = "Find the button layout", Choices = new[] { "Open" },
        Get = () => 0, Set = v => { },
        Run = PadLayoutScreen.Show,
        Help = "Asks for two buttons of your controller, by their place, and sets Swap A/B and X/Y for it. For when A and B, or X and Y, are not where the game says, or after a change of controller.",
    };

    // The lines that only work with another one (or a choice of another): their parent's key, or a test of their own.
    private static Setting WithNeeds(Setting s)
    {
        Setting Line(string key) => All?.Find(x => x.Key == key);
        bool On(string key) => Line(key) is { } l && l.Current != 0;
        void Parent(params string[] keys)
        {
            s.IsDependent = true;
            s.Applies = () => keys.All(On);
            s.Needs = () => EngineTexts.OptionsNeedsLine.Format(EngineTexts.Label(Line(keys[^1])));
        }
        // (what Parallel Worlds does by itself, whatever the line says; Parallel Remodel only the last)
        if (ParallelWorlds.Of123 && s.Key is "CollectItemsWithSword" or "BreakPotsWithSword" or "BreakPotsWithFirstSword"
            || ParallelWorlds.On && s.Key == "CarryMoreRupees")
        {
            s.Applies = () => false;
            s.Needs = () => EngineTexts.OptionsAlwaysSo.Text;
            return s;
        }
        switch (s.Key)
        {
            case "ItemSwitchLRLimit" or "ShowLRItems" or "ItemLine": Parent("ItemSwitchLR"); break;
            case "BreakPotsWithFirstSword": Parent("BreakPotsWithSword"); break;
            case "EnhWaterSurface" or "EnhWaterMist" or "EnhReflections" or "EnhSkyReflection" or "EnhWaterGlints" or "EnhCaustics":
                Parent("EnhWater"); break;
            case "EnhWaterFoam" or "EnhWaterStyle": Parent("EnhWater", "EnhWaterSurface"); break;
            case "EnhAmbience" or "LightStrength": Parent("EnhLights"); break;
            case "TurboSpeed": Parent(Input.TouchPad.Exists ? "TouchFast" : "TurboKey"); break;
            case "MotionSmoothing":
                s.Applies = () => G.Display.FpsLimit == 0 || G.Display.FpsLimit > 60;
                s.Needs = () => EngineTexts.OptionsNeedsFps.Text;
                break;
            case "MapNames":
                s.Applies = () => G.Effects.WorldMap is WorldMapStyle.RealWorld or WorldMapStyle.Parchment;
                s.Needs = () => EngineTexts.OptionsNeedsMap.Text;
                break;
            case "HudAtEdges":
                s.Applies = () => !(G.Display.AspectRatio ?? "4:3").Split(',')[0].Trim().Equals("4:3", StringComparison.Ordinal);
                s.Needs = () => EngineTexts.OptionsNeedsWideOnly.Text;
                break;
            case "WideCamera" or "ConsoleEnemies":
                s.Applies = () => G.Display.TallerScreen || !(G.Display.AspectRatio ?? "4:3").Split(',')[0].Trim().Equals("4:3", StringComparison.Ordinal);
                s.Needs = () => EngineTexts.OptionsNeedsWide.Text;
                break;
        }
        return s;
    }

    // (a player whose debug mode was already on sees the line that turns it off)
    private static bool DebugMenu => G.System.DebugMenu || G.System.DebugMode;

    // The debug mode: the mod makers' tools. Turning it on is asked first: what it is for, its keys.
    private static Setting DebugLine()
    {
        var s = Toggle("SYSTEM", "DebugMode", "Debug mode", () => G.System.DebugMode, v => G.System.DebugMode = v,
            "The tools of the mod makers: the inspector over the game, live. Always on when the game is started from a mod's project in Visual Studio. While it is on, the achievements earned are not marked clean.");
        s.InDebugMenu = true;
        s.AskBefore = v => v != 1 ? null : DebugQuestion();
        return s;
    }

    /// <summary>Asks for a replay and opens it (the program sets it).</summary>
    public static Action OpenReplay;

    // A player's replay (.tfreplay: a bug report's, the bug log's own), played here.
    private static Setting ReplayLine() => new()
    {
        Tab = "SYSTEM", Key = "OpenReplay", InDebugMenu = true, Label = "Replay", Choices = new[] { "Open" }, Get = () => 0, Set = v => { },
        Run = () => OpenReplay?.Invoke(),
        Help = "Opens a replay (.tfreplay), from a bug report or from this profile's own bug log: go to any moment of it, at any speed, and play on from there. Your saves are not touched.",
    };

    /// <summary>Opens the list of the benchmarks (the program sets it).</summary>
    public static Action OpenBenchmarks;

    private static Setting BenchmarkLine() => new()
    {
        Tab = "SYSTEM", Key = "Benchmark", Label = "Benchmark", Choices = new[] { "Open" }, Get = () => 0, Set = v => { },
        Run = () => OpenBenchmarks?.Invoke(),
        Help = "Link follows a recorded walk by himself while this device draws as many pictures as it can. Tells the average and the lowest FPS, what each step of the picture and each mod takes, and which settings to change. Mods can bring their own. Your game waits and comes back as it was. Nothing is sent anywhere.",
    };

    /// <summary>Asks for the speed test and runs it (the program sets it).</summary>
    public static Action OpenSpeedTest;

    private static Setting SpeedTestLine() => new()
    {
        Tab = "SYSTEM", Key = "SpeedTest", Label = "Speed test", Choices = new[] { "Open" }, Get = () => 0, Set = v => { },
        Run = () => OpenSpeedTest?.Invoke(),
        Help = "Plays three busy places of the game by itself for about two minutes, with each picture quality (Fast, Balanced, Beautiful), then with Beautiful in a wide picture, and tells how well this device runs each: which one to choose. Your game waits and comes back as it was. Nothing is sent anywhere.",
    };

    // The debug mode's tools are made for 720p at least: a smaller window is made 1280 x 720 first (asked), a smaller
    // screen cannot have them.
    private static Question DebugQuestion()
    {
        const int MinW = 1280, MinH = 720;
        var keys = new[] { (EngineTexts.DebugKeyInspector.Text, EngineTexts.DebugKeyInspectorWhat.Text), (EngineTexts.DebugKeyOverlay.Text, EngineTexts.DebugKeyOverlayWhat.Text) };
        var window = UiScreens.WindowSize;
        if (window.X >= MinW && window.Y >= MinH || window.X == 0)
            return new Question(EngineTexts.DebugTitle, EngineTexts.DebugText, keys, EngineTexts.DebugYes, EngineTexts.DebugNo);
        int screenW = int.MaxValue, screenH = int.MaxValue;
        try
        {
            var mode = Microsoft.Xna.Framework.Graphics.GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            (screenW, screenH) = (mode.Width, mode.Height);
        }
        catch (Exception) { }
        if (screenW < MinW || screenH < MinH)
            return new Question(EngineTexts.DebugTitle, EngineTexts.DebugTooSmall.Format(screenW, screenH), Array.Empty<(string, string)>(), null, EngineTexts.DebugOk);
        return new Question(EngineTexts.DebugTitle, EngineTexts.DebugText + "\n\n" + EngineTexts.DebugSmall.Format(window.X, window.Y), keys,
            EngineTexts.DebugEnlarge, EngineTexts.DebugNo)
        {
            // a window of 1280 x 720 (in fullscreen, the screen at that size)
            Before = () => G.Display.Resolution = $"{MinW}x{MinH}",
        };
    }

    // Link's hair: the game's own, or a color picked (the color picker, its preview Link's heads).
    private static Setting HairColor()
    {
        var s = new Setting
        {
            Tab = "VIDEO", Key = "LinkHairColor", Label = "Hair color", Choices = new[] { "Original", "Custom" },
            Help = "The color of Link's hair, picked among the colors the Super Nintendo can show. Original is the game's own pink. Link drawn from other graphics keeps his own colors.",
            Get = () => string.IsNullOrEmpty(G.System.LinkHairColor) ? 0 : 1,
            Set = v => { if (v == 0) G.System.LinkHairColor = ""; },
            Original = 0,
            Swatch = () => Config.Instance?.LinkHairColor is int c && c >= 0 ? c : LinkHair.Original(LinkHeads.Mail),
        };
        s.Run = () =>
        {
            int mail = LinkHeads.Mail;
            string help = LinkHair.IsGameLook(mail) ? EngineTexts.HairHelp : EngineTexts.HairOtherLook;
            UiScreens.Open(new ColorPickerScreen(EngineTexts.HairTitle, help, Config.Instance?.LinkHairColor ?? -1,
                LinkHair.Original(mail), kHairColors, c =>
                {
                    G.System.LinkHairColor = c < 0 ? "" : Hex(c);
                    ApplyChanged();
                }, (p, box, c) => DrawHeads(p, box, mail, c)));
        };
        return s;
    }

    // Ready hair colors (BGR555): blond, light brown, brown, black, grey, white, red, orange, green, blue, purple.
    private static readonly int[] kHairColors =
    {
        Bgr(30, 26, 12), Bgr(22, 15, 8), Bgr(14, 8, 4), Bgr(5, 5, 6), Bgr(17, 17, 18), Bgr(30, 30, 30),
        Bgr(27, 5, 4), Bgr(30, 15, 3), Bgr(6, 22, 8), Bgr(6, 12, 28), Bgr(18, 8, 26),
    };

    private static int Bgr(int r, int g, int b) => r | g << 5 | b << 10;

    // #RRGGBB of a BGR555 color, each channel as the screen shows it (read back as the same 5 bits)
    private static string Hex(int c)
    {
        uint rgba = LinkHeads.Rgba(c);
        return $"#{rgba & 0xff:X2}{rgba >> 8 & 0xff:X2}{rgba >> 16 & 0xff:X2}";
    }

    // The preview: Link's heads (down, side) with that hair, as big as the box allows in whole pixels.
    private static void DrawHeads(UiPainter p, Microsoft.Xna.Framework.Rectangle box, int mail, int hair)
    {
        int n = LinkHeads.Shown.Length;
        int scale = Math.Max(1, Math.Min((box.Width - 16) / (n * 16 + (n - 1) * 4), (box.Height - 16) / 16));
        int w = (n * 16 + (n - 1) * 4) * scale, x = box.X + (box.Width - w) / 2, y = box.Y + (box.Height - 16 * scale) / 2;
        for (int i = 0; i < n; i++)
            p.Pixels(16, 16, LinkHeads.Head(LinkHeads.Shown[i], mail, hair),
                new Microsoft.Xna.Framework.Rectangle(x + i * 20 * scale, y, 16 * scale, 16 * scale));
    }

    // The time played on the game file (counted with its achievements): only shown.
    private static Setting PlayTime() => new Setting
    {
        Tab = GameFileTab, Key = "PlayTime", Label = "Play time", Choices = new[] { "" },
        Get = () => 0, Set = v => { },
        Value = () =>
        {
            var (frames, fromStart) = Engine.Achievements.AchievementBook.PlayTimeOf(SettingsStore.CurrentFile);
            return frames < 0 ? "-" : Engine.Achievements.AchievementBook.FormatTime(frames) + (fromStart ? "" : "+");
        },
        Help = "The time played on this game file. It stops while the game is paused: the pause menu, the item menu and the maps. A game file begun before its time was counted shows the time since, with a plus. Shown while a game file is played.",
    };

    // A choice the original game has no say in (not a way of playing): a reset to the original keeps it.
    private static Setting Kept(Setting s)
    {
        s.Original = -1;
        return s;
    }

    private static Setting WithStartChoice(Setting s)
    {
        if (s.NeedsRestart)
            s.AtStart = s.Current;
        return s;
    }

    // The filters', effects' and maps' help is per choice.
    private static Setting WithChoiceHelp(Setting s)
    {
        s.ChoiceHelp = s.Key switch
        {
            "Filter" => Shaders.FilterHelp,
            "ScreenEffect" => Shaders.EffectHelp,
            "Quality" => new[]
            {
                "The game as the Super Nintendo shows it, with nothing added. For a small phone, an old computer or a long battery life.",
                "The HD effects that ask little: the water and its reflections, the light of the torches, the shadows of the clouds, the mist and the rain. For most devices.",
                "Every HD effect, as sharp as your screen allows: the sky and the sun in the water, the light on its bottom, rooms lit by their torches alone, the haze of the Dark World. For a good graphics card.",
                "Your own choices, made in this tab and in HD effects. They are kept when you try another one: come back here to find them again.",
            },
            "WorldMap" => new[]
            {
                "The map of the Light and the Dark World (the X button, the flute) as the Super Nintendo shows it.",
                "The game's own map drawn at a much higher resolution than the Super Nintendo could: the same picture, sharp.",
                "Enhancement. The map shows the real world, drawn with the game's own tiles and colors, every screen as Link sees it, as sharp as the screen allows, seen slightly tilted, its edges a shore that goes round every tree and hill, clouds drifting over it and casting their shadows; Link, the dungeons and every mark stay where they are. The game itself is not changed.",
                "Enhancement. The real world, drawn with the game's own tiles and colors, inked on an old parchment lying on a wooden table: its edges worn and browned, an ink frame around the world, a compass rose in its corner; Link, the dungeons and every mark stay where they are. The game itself is not changed.",
            },
            _ => s.ChoiceHelp,
        };
        return s;
    }

    private static Setting Restart(Setting s)
    {
        s.NeedsRestart = true;
        return s;
    }

    /// <summary>Features0 bits of OriginalGameOnly settings (forced off when a modified game is played).</summary>
    public static uint OriginalGameFeatureMask
    {
        get
        {
            uint m = 0;
            foreach (var s in All)
                if (s.OriginalGameOnly)
                    m |= s.FeatureBit;
            return m;
        }
    }

    // On by itself with a wide picture: the choice is only kept when it is not what the picture has by itself.
    private static Setting NoSpriteLimit()
    {
        static bool Wide() => Config.Instance.ExtendedAspectRatio != 0;
        var s = Toggle("HD EFFECTS", "NoSpriteLimits", "No sprite limit", () => G.Effects.UnlimitedSprites ?? Wide(),
            v => G.Effects.UnlimitedSprites = v == Wide() ? null : v,
            "Removes the console's limits of sprites. Objects no longer flicker or vanish when many are on screen at the same time. On by itself with a wide picture, which shows more enemies than the original.");
        s.Kept = Wide;
        return s;
    }

    private static Setting AspectRatio() => Pick("VIDEO", "ExtendedAspectRatio", "Aspect ratio",
        new[] { "Auto", "4:3", "16:9", "16:10", "18:9", "21:9", "32:9" }, new[] { "auto", "4:3", "16:9", "16:10", "18:9", "21:9", "32:9" },
        () => (G.Display.AspectRatio ?? "4:3").Split(',')[0].Trim(), v => G.Display.AspectRatio = v,
        "Shows more of the world on the sides. Auto matches the shape of your screen or of the chosen resolution. Rooms stay dark past their walls.",
        original: 1);

    /// <summary>
    /// The resolution: "Auto" or one of the display modes of the main screen. In a window it sets the window's size; in
    /// fullscreen it switches the screen to that video mode.
    /// </summary>
    private static Setting Resolution()
    {
        foreach (var (w, h) in ScreenModes.All())
            if (w >= 640 && h >= 480)
                AddSize($"{w}x{h}");
        AddSize("1280x720");   // (the debug mode's: DebugQuestion)
        AddSize(G.Display.Resolution);   // (a size set by hand)
        s_resolution = new Setting
        {
            Tab = "VIDEO", Key = "WindowSize", Label = "Resolution", Choices = s_sizes.Prepend("Auto").ToArray(),
            Get = () => s_sizes.IndexOf(G.Display.Resolution) + 1, Set = v => G.Display.Resolution = v == 0 ? "auto" : s_sizes[v - 1],
            Help = "The size of the game's window. Auto makes it as large as your screen comfortably allows. In fullscreen Auto keeps your screen as it is and a resolution switches the screen to it.",
        };
        return s_resolution;
    }

    /// <summary>A size of the window ("1024x896") the list has to show too: one set by hand, or an older version's.</summary>
    public static void AddSize(string size)
    {
        if (string.IsNullOrEmpty(size) || s_sizes.Contains(size) || size.Split('x') is not { Length: 2 } n || !n.All(x => int.TryParse(x, out _)))
            return;
        static (int, int) Of(string s) => (int.Parse(s.Split('x')[0]), int.Parse(s.Split('x')[1]));
        s_sizes.Insert(s_sizes.TakeWhile(x => Of(x).CompareTo(Of(size)) < 0).Count(), size);
        if (s_resolution != null)
            s_resolution.Choices = s_sizes.Prepend("Auto").ToArray();
    }
}
