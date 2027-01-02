using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Triforge.Presentation.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Any text there is, the game's or the engine's: its name, the text it was made with, the text shown now (set:
/// another, everywhere it shows).
/// </summary>
public interface IText
{
    /// <summary>Its name: a message's number, an engine text's key.</summary>
    string Name { get; }

    /// <summary>The text it was made with.</summary>
    string Original { get; }

    /// <summary>The text shown now; set it to show another (null: the original back).</summary>
    string Text { get; set; }

    /// <summary>A mod changed it.</summary>
    bool IsChanged { get; }

    /// <summary>The original back.</summary>
    void Reset();
}

/// <summary>
/// One text of the engine's own screens (the options, the pause menu, the mods' pages, the loading screen...): its
/// key, the text it was made with, the text shown now: in the player's language, or a mod's (which may change it). A text with {0}, {1}... has parts filled
/// in when shown (<see cref="Format"/>).
/// </summary>
public sealed class EngineText : IText
{
    private string _set;
    private readonly string _spoken;   // in the player's language (Triforge.Language)

    internal EngineText(string key, string original, string where)
    {
        Key = key;
        Original = original ?? "";
        _spoken = Language.Of(Original) ?? Original;
        Where = where;
    }

    /// <summary>Its name, by screen and use ("pause.continue", "options.VIDEO.Filter.label", "hints.back").</summary>
    public string Key { get; }

    /// <summary>Its <see cref="Key"/>.</summary>
    public string Name => Key;

    /// <summary>Where it shows, in words.</summary>
    public string Where { get; }

    /// <summary>The text it was made with, in English.</summary>
    public string Original { get; }

    /// <summary>The text shown now, in the player's language when it is translated; set it to show another (null: that one back).</summary>
    public string Text
    {
        get => _set ?? _spoken;
        set => _set = value;
    }

    /// <inheritdoc/>
    public bool IsChanged => _set != null;

    /// <inheritdoc/>
    public void Reset() => _set = null;

    /// <summary>The text with its {0}, {1}... filled in (a changed text that does not fit them: the original's).</summary>
    public string Format(params object[] parts)
    {
        try { return string.Format(CultureInfo.InvariantCulture, Text, parts); }
        catch (FormatException) { return string.Format(CultureInfo.InvariantCulture, Original, parts); }
    }

    /// <summary>The text shown now (<see cref="Text"/>).</summary>
    public override string ToString() => Text;

    /// <summary>The text shown now, so that an engine text goes wherever a string does; null for a null text.</summary>
    public static implicit operator string(EngineText t) => t?.Text;
}

/// <summary>
/// Every text of the engine's own screens, by key: the ones written in the screens' code (declared here, all of them
/// known from the start) and the options' (each setting's label, help, choices and choices' help, the tabs), made
/// from the settings when asked. Mods read and change them (Triforge.Api's Game.Texts.Engine).
/// </summary>
internal static class EngineTexts
{
    private static readonly Dictionary<string, EngineText> s_byKey = new(StringComparer.Ordinal);
    private static readonly List<EngineText> s_all = new();
    private static readonly List<(string Text, string Where)> s_bySystem = new();

    static EngineTexts() { }   // every declared text made at the first use of the class

    private static EngineText Add(string key, string original, string where)
    {
        var t = new EngineText(key, original, where);
        s_byKey[key] = t;
        s_all.Add(t);
        return t;
    }

    // a text that is not the same on a phone, on Linux and elsewhere
    private static EngineText BySystem(string key, string phone, string linux, string elsewhere, string where)
    {
        s_bySystem.AddRange(new[] { (phone, where), (linux, where), (elsewhere, where) });
        return Add(key, OperatingSystem.IsAndroid() ? phone : OperatingSystem.IsLinux() ? linux : elsewhere, where);
    }

    /// <summary>The texts that change with the system, as every system says them (for the translators' list, made on one of them).</summary>
    internal static IReadOnlyList<(string Text, string Where)> OnOtherSystems => s_bySystem;

    /// <summary>A text by key, or null.</summary>
    public static EngineText Find(string key)
    {
        if (s_byKey.TryGetValue(key, out var t))
            return t;
        MakeSettings();
        return s_byKey.TryGetValue(key, out t) ? t : null;
    }

    /// <summary>Every text: the declared ones, then the options' (every setting, every tab, the reset lines).</summary>
    public static IReadOnlyList<EngineText> All
    {
        get
        {
            MakeSettings();
            return s_all.ToList();
        }
    }

    // ---- the options' texts, from the settings ----

    /// <summary>A tab's name as shown.</summary>
    public static string Tab(string tab) => Of($"options.tab.{tab}", tab, "the options' tabs").Text;

    /// <summary>A setting's label as shown.</summary>
    public static string Label(Setting s) => IsReset(s) ? OptionsResetLine.Text : Of($"{Base(s)}.label", s.Label, Where(s)).Text;

    /// <summary>A setting's help as shown (the current choice's when each has its own), with its note.</summary>
    public static string Help(Setting s) => Help(s, s.Current);

    /// <summary>The same with one of its choices in use.</summary>
    public static string Help(Setting s, int choice)
    {
        if (IsReset(s))
            return (s.Tab == "VIDEO" ? OptionsResetHelpVideo : OptionsResetHelp).Text;
        string help = s.ChoiceHelp != null
            ? Of($"{Base(s)}.choicehelp.{choice}", s.ChoiceHelp[choice], Where(s)).Text
            : Of($"{Base(s)}.help", s.Help, Where(s)).Text;
        return s.HelpNote != null ? help + " " + s.HelpNote() : help;
    }

    /// <summary>One of a setting's choices as shown.</summary>
    public static string Choice(Setting s, int i) => IsReset(s) ? OptionsResetOk.Text : Of($"{Base(s)}.choice.{i}", s.Choices[i], Where(s)).Text;

    // each tab's last line, the same texts for all (declared below)
    private static bool IsReset(Setting s) => s.Key == "Reset" && s.Run != null;

    private static string Base(Setting s) => $"options.{s.Tab}.{s.Key ?? s.Label}";

    private static string Where(Setting s) => $"the options, tab {s.Tab}, \"{s.Label}\"";

    private static EngineText Of(string key, string original, string where) =>
        s_byKey.TryGetValue(key, out var t) ? t : Add(key, original, where);

    private static void MakeSettings()
    {
        foreach (var tab in GameSettings.Tabs.Append("MODS"))
            Tab(tab);
        for (int i = 0; i < GameSettings.Tabs.Length; i++)
            foreach (var s in GameSettings.InTab(i, hidden: true))
            {
                if (IsReset(s))
                    continue;
                Label(s);
                if (s.Help != null) Of($"{Base(s)}.help", s.Help, Where(s));
                for (int c = 0; c < (s.Choices?.Length ?? 0); c++)
                    Choice(s, c);
                for (int c = 0; c < (s.ChoiceHelp?.Length ?? 0); c++)
                    Of($"{Base(s)}.choicehelp.{c}", s.ChoiceHelp[c], Where(s));
            }
    }

    // ---- the texts written in the screens' code ----

    // the keys' help at the foot of the screens
    public static readonly EngineText HintChoose = Add("hints.choose", "Navigate", "the keys' help");
    public static readonly EngineText HintChange = Add("hints.change", "Adjust", "the keys' help");
    public static readonly EngineText HintSelect = Add("hints.select", "Confirm", "the keys' help");
    public static readonly EngineText HintOpen = Add("hints.open", "Open", "the keys' help");
    public static readonly EngineText HintTab = Add("hints.tab", "Tab", "the keys' help");
    public static readonly EngineText HintBack = Add("hints.back", "Back", "the keys' help");
    public static readonly EngineText KeysUpDown = Add("keys.updown", "↑ ↓", "the keys' help");
    public static readonly EngineText KeysLeftRight = Add("keys.leftright", "← →", "the keys' help");
    public static readonly EngineText KeysConfirm = Add("keys.confirm", "Enter / A", "the keys' help");
    public static readonly EngineText KeysBack = Add("keys.back", "Esc / B", "the keys' help");
    public static readonly EngineText KeysTab = Add("keys.tab", "Q E / L R", "the keys' help");
    public static readonly EngineText KeysArrows = Add("keys.arrows", "← → ↑ ↓", "the keys' help");
    public static readonly EngineText KeysClear = Add("keys.clear", "Del / Y", "the keys' help");
    public static readonly EngineText HintClear = Add("hints.clear", "Clear", "the keys' help");
    public static readonly EngineText HintFilter = Add("hints.filter", "Filter", "the keys' help");
    public static readonly EngineText HintPage = Add("hints.page", "Page", "the keys' help");
    public static readonly EngineText KeysPages = Add("keys.pages", "Page / X Y", "the keys' help");
    public static readonly EngineText KeysPageUp = Add("keys.pageup", "PgUp / Y", "the keys' help");
    public static readonly EngineText KeysPageDown = Add("keys.pagedown", "PgDn / X", "the keys' help");

    // the achievements (the pause menu's Achievements, the card of one unlocked)
    public static readonly EngineText HintScroll = Add("hints.scroll", "Scroll", "the keys' help");
    public static readonly EngineText PauseAchievements = Add("pause.achievements", "Achievements", "the pause menu");
    public static readonly EngineText AchTitle = Add("ach.title", "Achievements", "the achievements' title");
    public static readonly EngineText AchGameSet = Add("ach.gameset", "A Link to the Past", "the achievements: the original game's set");
    public static readonly EngineText AchUnlocked = Add("ach.unlocked", "Achievement unlocked", "the card of an achievement unlocked");
    public static readonly EngineText AchFoundTitle = Add("ach.found.title", "Achievements", "the card when a game file opens with achievements already done");
    public static readonly EngineText AchFoundText = Add("ach.found.text", "{0} already earned in this game file", "the card when a game file opens ({0}: how many)");
    public static readonly EngineText AchSecretName = Add("ach.secret.name", "???", "the achievements: a hidden one's name");
    public static readonly EngineText AchSecretText = Add("ach.secret.text", "A hidden achievement. Keep playing to find it.", "the achievements: a hidden one's text");
    public static readonly EngineText AchLocked = Add("ach.locked", "Locked", "the achievements: one not unlocked yet");
    public static readonly EngineText AchNoFile = Add("ach.nofile", "Start or load a game file to earn achievements.", "the achievements: no game file played");
    public static readonly EngineText AchOff = Add("ach.off", "Achievements are off for this game file (Options, Game file).", "the achievements: turned off");
    public static readonly EngineText AchCleanNote = Add("ach.clean", "Earned clean: no state loaded, no faster game, no debug mode", "the achievements: what the small Triforce means");
    public static readonly EngineText AchFilterAll = Add("ach.filter.all", "All", "the achievements' filter");
    public static readonly EngineText AchFilterEarned = Add("ach.filter.earned", "Earned", "the achievements' filter");
    public static readonly EngineText AchFilterLocked = Add("ach.filter.locked", "Locked", "the achievements' filter");
    public static readonly EngineText AchNone = Add("ach.none", "None here.", "the achievements: a filter with nothing in it");
    public static readonly EngineText AchEarned = Add("ach.earned", "Earned", "the achievements: one unlocked");
    // RetroAchievements in the place of Triforge's own (the profile's choice, in the launcher)
    public static readonly EngineText RetroCount = Add("retro.count", "{0} of {1} achievements earned", "RetroAchievements: the card as the game starts");
    public static readonly EngineText RetroPoints = Add("retro.points", "{0} points", "RetroAchievements: what an achievement gives");
    public static readonly EngineText RetroUnlocked = Add("retro.unlocked", "Achievement unlocked: {0} points", "RetroAchievements: the card of an achievement unlocked");
    public static readonly EngineText RetroCompleted = Add("retro.completed", "All the achievements earned!", "RetroAchievements: the card when none is left");
    public static readonly EngineText RetroLost = Add("retro.lost", "No connection. Keep playing: it is sent when it is back.", "RetroAchievements: the card when an achievement cannot be sent");
    public static readonly EngineText RetroBack = Add("retro.back", "Connection back: everything is sent", "RetroAchievements: the card when what waited is sent");
    public static readonly EngineText RetroConnecting = Add("retro.connecting", "Connecting...", "RetroAchievements: how it goes");
    public static readonly EngineText RetroNoGame = Add("retro.nogame", "None for this version of the game. The American one has them.", "RetroAchievements: how it goes");
    public static readonly EngineText RetroLogIn = Add("retro.login", "Log in again: the launcher, this profile, Achievements.", "RetroAchievements: how it goes");
    public static readonly EngineText RetroNoConnection = Add("retro.noconnection", "No connection. It tries again by itself.", "RetroAchievements: how it goes");
    public static readonly EngineText RetroMods = Add("retro.mods", "Not counted: this profile has mods.", "RetroAchievements: how it goes");
    public static readonly EngineText RetroEdited = Add("retro.edited", "Not counted: this game was changed in the GD Editor.", "RetroAchievements: how it goes");
    public static readonly EngineText RetroBroken = Add("retro.broken", "It could not start on this device.", "RetroAchievements: how it goes");
    public static readonly EngineText RetroPaused = Add("retro.paused", "Not counted for now: this is not your own game, or the debug mode is on.", "RetroAchievements: how it goes");
    public static readonly EngineText RetroInstead = Add("retro.instead", "This profile has RetroAchievements in their place. Choose again in the launcher, on its Achievements tab.", "RetroAchievements: the option Achievements, why it cannot be used");
    public static readonly EngineText RetroCasual = Add("retro.casual", "Casual mode, as {0}", "RetroAchievements: whose they are ({0}: the player's name there)");
    public static readonly EngineText AchEarnedOn = Add("ach.earnedon", "Earned {0}", "the achievements: one unlocked ({0}: the day)");

    // the color picker (the options' Hair color)
    public static readonly EngineText HintShade = Add("hints.shade", "Shade", "the color picker's keys");
    public static readonly EngineText HintHue = Add("hints.hue", "Hue", "the color picker's keys");
    public static readonly EngineText HintReady = Add("hints.ready", "Ready colors", "the color picker's keys");
    public static readonly EngineText ColorKeep = Add("color.keep", "OK", "the color picker's buttons");
    public static readonly EngineText ColorOriginal = Add("color.original", "Original", "the color picker's buttons");
    public static readonly EngineText ColorDefault = Add("color.default", "Restore default", "the color picker's buttons: the game's own color put back");
    public static readonly EngineText ColorCancel = Add("color.cancel", "Cancel", "the color picker's buttons");
    public static readonly EngineText HairTitle = Add("hair.title", "Link's hair", "the hair color picker's title");
    public static readonly EngineText HairHelp = Add("hair.help", "Only the colors the Super Nintendo can show.", "the hair color picker");
    public static readonly EngineText HairOtherLook = Add("hair.otherlook", "Link's graphics in use have their own colors: his hair keeps them.", "the hair color picker");

    public static readonly EngineText HeartsTitle = Add("hearts.title", "Heart color", "the heart color picker's title");

    // Link's look (the options' Link's look): his clothes, his swords, his shields, and the picture on the Mirror Shield
    public static readonly EngineText LookTitle = Add("look.title", "Link's look", "Link's look, the page of his colors: the title");
    public static readonly EngineText LookClothes = Add("look.clothes", "Clothes", "Link's look, the page of his colors: a tab");
    public static readonly EngineText LookSwords = Add("look.swords", "Swords", "Link's look, the page of his colors: a tab");
    public static readonly EngineText LookShields = Add("look.shields", "Shields", "Link's look, the page of his colors: a tab");
    public static readonly EngineText LookClothesHelp = Add("look.clothes.help", "Choose a color to change it. The tunics Link is given in the game have it too.", "Link's look, the page of his colors");
    public static readonly EngineText LookSwordsHelp = Add("look.swords.help", "Choose a color to change it. The sword Link is given and the item menu have it too.", "Link's look, the page of his colors");
    public static readonly EngineText LookShieldsHelp = Add("look.shields.help", "Choose a color to change it. Each shield can also have a picture of yours.", "Link's look, the page of his colors");
    public static readonly EngineText LookOtherGear = Add("look.othergear", "The graphics in use have their own colors: they are kept.", "Link's look, the page of his colors");
    public static readonly EngineText LookFighterSword = Add("look.sword1", "Fighter's Sword", "Link's look, the page of his colors: the first sword");
    public static readonly EngineText LookMasterSword = Add("look.sword2", "Master Sword", "Link's look, the page of his colors: the second sword");
    public static readonly EngineText LookTemperedSword = Add("look.sword3", "Tempered Sword", "Link's look, the page of his colors: the third sword");
    public static readonly EngineText LookGoldenSword = Add("look.sword4", "Golden Sword", "Link's look, the page of his colors: the fourth sword");
    public static readonly EngineText LookFighterShield = Add("look.shield1", "Fighter's Shield", "Link's look, the page of his colors: the first shield");
    public static readonly EngineText LookRedShield = Add("look.shield2", "Red Shield", "Link's look, the page of his colors: the second shield");
    public static readonly EngineText LookMirrorShield = Add("look.shield3", "Mirror Shield", "Link's look, the page of his colors: the third shield");
    public static readonly EngineText LookBlade = Add("look.blade", "Blade", "Link's look, the page of his colors: a part of a sword");
    public static readonly EngineText LookShine = Add("look.shine", "Shine", "Link's look, the page of his colors: the light on a blade");
    public static readonly EngineText LookHilt = Add("look.hilt", "Hilt", "Link's look, the page of his colors: a part of a sword");
    public static readonly EngineText LookEdge = Add("look.edge", "Edge", "Link's look, the page of his colors: a part of a shield");
    public static readonly EngineText LookFace = Add("look.face", "Face", "Link's look, the page of his colors: the middle of a shield");
    public static readonly EngineText LookPattern = Add("look.pattern", "Pattern", "Link's look, the page of his colors: what is drawn on a shield");
    public static readonly EngineText LookDraw = Add("look.draw", "Draw or import", "Link's look, the page of his colors: a button under a shield, to draw on it or to put a picture on it");
    public static readonly EngineText LookDrawAgain = Add("look.drawagain", "Change it", "Link's look, the page of his colors: a button under a shield that has the player's picture");
    public static readonly EngineText LookPicture = Add("look.picture", "Picture", "Link's look, the page of his colors: the name of the line of the player's pictures on the shields");
    public static readonly EngineText LookAllRandom = Add("look.allrandom", "All random", "Link's look, the page of his colors: a button, draws all the page's colors at random");
    public static readonly EngineText LookPutBack = Add("look.putback", "Put mine back", "Link's look, the page of his colors: the button \"All original\" once pressed, gives the colors taken away back");
    public static readonly EngineText PaintTitle = Add("paint.title", "{0}: your picture", "the screen where the player draws on a shield: the title, {0} the shield's name");
    public static readonly EngineText PaintHelp = Add("paint.help", "Draw on the shield, or import a picture. The eraser gives the shield back.", "the screen where the player draws on a shield");
    public static readonly EngineText PaintPencil = Add("paint.pencil", "Pencil", "the screen where the player draws on a shield: a tool");
    public static readonly EngineText PaintFill = Add("paint.fill", "Fill", "the screen where the player draws on a shield: a tool");
    public static readonly EngineText PaintEraser = Add("paint.eraser", "Eraser", "the screen where the player draws on a shield: a tool");
    public static readonly EngineText PaintUndo = Add("paint.undo", "Undo", "the screen where the player draws on a shield: a button");
    public static readonly EngineText PaintMoreColors = Add("paint.morecolors", "More colors", "the screen where the player draws on a shield: a button");
    public static readonly EngineText PaintColor = Add("paint.color", "A color to draw with", "the screen where the player draws on a shield: the title of the color picker");
    public static readonly EngineText PaintImport = Add("paint.import", "Import a picture", "the screen where the player draws on a shield: a button, and the title of the choice of a file");
    public static readonly EngineText PaintRandom = Add("paint.random", "Random", "the screen where the player draws on a shield: a button, draws something at random");
    public static readonly EngineText PaintSave = Add("paint.save", "Save as a PNG", "the screen where the player draws on a shield: a button");
    public static readonly EngineText PaintClear = Add("paint.clear", "Start again", "the screen where the player draws on a shield: a button, takes the whole drawing away");
    public static readonly EngineText PaintNotAPicture = Add("paint.notapicture", "This file cannot be read as a picture.", "the screen where the player draws on a shield");
    public static readonly EngineText PaintSaved = Add("paint.saved", "Saved as {0}.", "the screen where the player draws on a shield: {0} the name of the file");
    public static readonly EngineText PaintFit = Add("paint.fit", "Where should it go?", "the screen where the player draws on a shield: a picture was imported, the two ways to lay it are shown");
    public static readonly EngineText PaintInside = Add("paint.inside", "Inside the frame", "the screen where the player draws on a shield: a way to lay a picture");
    public static readonly EngineText PaintWhole = Add("paint.whole", "On the whole shield", "the screen where the player draws on a shield: a way to lay a picture");
    public static readonly EngineText PaintHintDraw = Add("paint.hint.draw", "Draw", "the keys' help, the screen where the player draws on a shield");
    public static readonly EngineText PaintHintColor = Add("paint.hint.color", "Color", "the keys' help, the screen where the player draws on a shield");
    public static readonly EngineText PaintHintTake = Add("paint.hint.take", "Take this color", "the keys' help, the screen where the player draws on a shield");
    public static readonly EngineText ClothesGreenMail = Add("clothes.green", "Green mail", "the colors of Link's clothes: his first tunic");
    public static readonly EngineText ClothesBlueMail = Add("clothes.blue", "Blue mail", "the colors of Link's clothes: his second tunic");
    public static readonly EngineText ClothesRedMail = Add("clothes.red", "Red mail", "the colors of Link's clothes: his third tunic");
    public static readonly EngineText ClothesTunic = Add("clothes.tunic", "Tunic", "the colors of Link's clothes");
    public static readonly EngineText ClothesCap = Add("clothes.cap", "Cap", "the colors of Link's clothes");
    public static readonly EngineText ClothesSleeves = Add("clothes.sleeves", "Sleeves", "the colors of Link's clothes");
    public static readonly EngineText ClothesPowerGlove = Add("clothes.powerglove", "Power Glove", "the colors of Link's clothes: the item");
    public static readonly EngineText ClothesTitansMitt = Add("clothes.titansmitt", "Titan's Mitt", "the colors of Link's clothes: the item");
    public static readonly EngineText ClothesRandom = Add("clothes.random", "Random", "the colors of Link's clothes: a button under each tunic, gives it, its cap and its sleeves colors drawn at random");
    public static readonly EngineText ClothesAllOriginal = Add("clothes.original", "All original", "the colors of Link's clothes: a button, puts all the game's colors back");
    public static readonly EngineText ClothesDone = Add("clothes.done", "Done", "the colors of Link's clothes: the button that closes them");
    public static readonly EngineText ClothesOtherLook = Add("clothes.otherlook", "Link's graphics in use have their own colors: his clothes keep them.", "the colors of Link's clothes");

    // the pause menu
    // several players on this computer (the pause menu's Players)
    public static readonly EngineText PausePlayers = Add("pause.players", "Players", "the pause menu: several players on this computer");
    public static readonly EngineText PlayersTitle = Add("players.title", "Who's playing?", "several players on this computer: the screen's title");
    public static readonly EngineText PlayersEach = Add("players.each", "Everyone presses a button on their own controller", "who's playing: under the title");
    public static readonly EngineText PlayersFull = Add("players.full", "Four players: everybody is here", "who's playing: no place left");
    public static readonly EngineText PlayersPlayer = Add("players.player", "Player {0}", "a player's number ({0}: 1 to 4)");
    public static readonly EngineText PlayersPress = Add("players.press", "Press a button on your controller", "who's playing: a place nobody has");
    public static readonly EngineText PlayersPressAny = Add("players.pressany", "Press a button on your controller, or a key on the keyboard", "who's playing: a place nobody has");
    public static readonly EngineText PlayersFree = Add("players.free", "Free", "who's playing: a place nobody has");
    public static readonly EngineText PlayersLeave = Add("players.leave", "Leave", "who's playing: a player's way out");
    public static readonly EngineText PlayersMyColor = Add("players.mycolor", "My color", "who's playing: the keys' help");
    public static readonly EngineText PlayersPlay = Add("players.play", "Play with {0} players", "who's playing: the button ({0}: 2 to 4)");
    public static readonly EngineText PlayersAlone = Add("players.alone", "Play alone again", "who's playing: the button, the others gone");
    public static readonly EngineText PlayersNeedTwo = Add("players.needtwo", "Two players at least", "who's playing: the button, before a second player is there");
    public static readonly EngineText PlayersScreen = Add("players.screen", "The screen", "who's playing: each player their own part of the screen, or everybody in the same picture");
    public static readonly EngineText PlayersSplit = Add("players.split", "A part for each", "who's playing: each player their own part of the screen");
    public static readonly EngineText PlayersTogether = Add("players.together", "The same for all", "who's playing: everybody in the same picture");
    public static readonly EngineText PlayersViews = Add("players.views", "The two views", "who's playing: how the screen is cut");
    public static readonly EngineText PlayersBeside = Add("players.beside", "Side by side", "who's playing: how the screen is cut");
    public static readonly EngineText PlayersAbove = Add("players.above", "One above the other", "who's playing: how the screen is cut");
    public static readonly EngineText PlayersShared = Add("players.shared", "Two on the same keyboard", "who's playing");
    public static readonly EngineText PlayersHurt = Add("players.hurt", "Players can hurt each other", "who's playing");
    public static readonly EngineText PlayersPad = Add("players.pad", "Controller", "what a player plays with");
    public static readonly EngineText PlayersPadOf = Add("players.padof", "{0} controller", "what a player plays with ({0}: Xbox, PlayStation...)");
    public static readonly EngineText PlayersKeyboard = Add("players.keyboard", "Keyboard", "what a player plays with");
    public static readonly EngineText PlayersRemote = Add("players.remote", "Remote", "what a player plays with: a TV's remote");
    public static readonly EngineText PlayersKeysLeft = Add("players.keysleft", "Keyboard, left side", "what a player plays with");
    public static readonly EngineText PlayersKeysRight = Add("players.keysright", "Keyboard, right side", "what a player plays with");
    public static readonly EngineText PlayersTouch = Add("players.touch", "Touch screen", "what a player plays with");
    public static readonly EngineText PlayersJoined = Add("players.joined", "Player {0} joins the game", "said over the game");
    public static readonly EngineText PlayersTakes = Add("players.takes", "This controller is player {0}'s", "said over the game: the player who had the keyboard plays with this controller now");
    public static readonly EngineText PlayersEnter = Add("players.enter", "Press a button on your controller to join", "in the empty quarter of the screen, with three players");
    public static readonly EngineText PlayersNetwork = Add("players.network", "The others play on their own device", "who's playing: on or off; each on a phone, a console, a computer of the same network");
    public static readonly EngineText PlayersJoin = Add("players.join", "Join a game on the network", "who's playing: a button");
    public static readonly EngineText PlayersPressNet = Add("players.pressnet", "Here: a button on your controller. On another device: the pause menu, Players, Join a game on the network", "who's playing: a place nobody has, the game open to the network");
    public static readonly EngineText PlayersPlayOpen = Add("players.playopen", "Play: the others come in when they want", "who's playing: the button, the game open to the network");
    public static readonly EngineText PlayersOwnDevice = Add("players.owndevice", "{0}", "who's playing: a player on another device ({0}: the name they chose, or their device's)");
    public static readonly EngineText PlayersComputer = Add("players.computer", "Computer", "what a player plays with: a mod's player, whom the computer plays");
    public static readonly EngineText PlayersThisDevice = Add("players.thisdevice", "This device", "what a player plays with: the one this is shown on");
    public static readonly EngineText NetMyName = Add("net.myname", "My name on the network", "who's playing: a button, and the title of the screen it opens");
    public static readonly EngineText NetMyNameHelp = Add("net.myname.help", "What the others see. Empty: the name of this device.", "above the name the player writes");
    public static readonly EngineText NetTitle = Add("net.title", "Join a game", "the games found on the network: the screen's title");
    public static readonly EngineText NetLooking = Add("net.looking", "Looking for games on your network...", "the games found on the network");
    public static readonly EngineText NetHow = Add("net.how", "On the device that has the game: the pause menu, Players, then turn on \"{0}\".", "the games found on the network: how to have one there ({0}: the name of that line)");
    public static readonly EngineText NetSame = Add("net.same", "Both devices must be on the same network: the same Wi-Fi, or the same box.", "the games found on the network");
    public static readonly EngineText NetOwnWaits = Add("net.ownwaits", "The game is played on that device's saves. Yours waits here, as it is now.", "the games found on the network");
    public static readonly EngineText NetGame = Add("net.game", "{0}'s game", "a game found on the network ({0}: the name the player chose, or their device's; in every net. text)");
    public static readonly EngineText NetPlayers = Add("net.players", "{0} of 4 players", "a game found on the network ({0}: 1 to 4)");
    public static readonly EngineText NetOtherVersion = Add("net.otherversion", "Triforge {0}, not the same as here", "a game found on the network, of another version");
    public static readonly EngineText NetJoining = Add("net.joining", "Joining {0}'s game...", "a game of the network is being joined");
    public static readonly EngineText NetLetIn = Add("net.letin", "You are in. It begins as soon as {0} goes back to the game.", "a game of the network is being joined: a menu is open there");
    public static readonly EngineText NetRefused = Add("net.refused", "You cannot join {0}'s game", "a game of the network was not joined: why, under it");
    public static readonly EngineText NetNoAnswer = Add("net.noanswer", "{0} does not answer. Are both devices still on the same network?", "a game of the network was not joined");
    public static readonly EngineText NetCannotOpen = Add("net.cannotopen", "The network cannot be used on this device", "who's playing: the game cannot be opened to the network");
    public static readonly EngineText NetYouAre = Add("net.youare", "You are player {0}", "said over the game joined ({0}: 2 to 4)");
    public static readonly EngineText NetBackIn = Add("net.backin", "You are back in the game", "said over the game joined");
    public static readonly EngineText NetSomeoneJoins = Add("net.joins", "{0} joins the game", "said over the game ({0}: the name of the device a player joins with)");
    public static readonly EngineText NetSomeoneBack = Add("net.back", "{0} is back in the game", "said over the game");
    public static readonly EngineText NetSomeoneLeft = Add("net.left", "{0} left the game", "said over the game");
    public static readonly EngineText NetSomeoneLost = Add("net.lost", "{0} lost the network: the game goes on without that player", "said over the game");
    public static readonly EngineText NetWeak = Add("net.weak", "{0}: the network is weak", "said over the game while nothing is heard of a player's device");
    public static readonly EngineText NetWaiting = Add("net.waiting", "Waiting for {0}...", "said over the game joined while nothing comes from the device that has it");
    public static readonly EngineText NetOwnLost = Add("net.ownlost", "This device lost the network: the others are out. They come back in once it is there.", "said over the game");
    public static readonly EngineText NetLostTitle = Add("net.lost.title", "The network is lost", "on the device that lost it, over the game joined");
    public static readonly EngineText NetLostText = Add("net.lost.text", "You are out of {0}'s game. The others play on. As soon as the network is there again, you are back in.", "on the device that lost it, over the game joined");
    public static readonly EngineText NetTrying = Add("net.trying", "Trying again...", "on the device that lost the network");
    public static readonly EngineText NetOverTitle = Add("net.over.title", "You are out of the game", "on a device that had joined a game of the network");
    public static readonly EngineText NetClosed = Add("net.closed", "{0} closed the game.", "on a device that had joined a game of the network");
    public static readonly EngineText NetHome = Add("net.home", "Back to my own game", "the button, on a device that had joined a game of the network");
    public static readonly EngineText NetMenu = Add("net.menu", "Menu", "the pause menu's title while others play on other devices: nothing is paused");
    public static readonly EngineText NetHere = Add("net.here", "In {0}'s game", "in the pause menu, in a game of the network");
    public static readonly EngineText NetGoesOn = Add("net.goeson", "The game goes on for everybody", "in the pause menu, others playing on other devices");
    public static readonly EngineText NetLeave = Add("net.leave", "Leave this game", "in the pause menu, in a game of the network");
    public static readonly EngineText NetAskLeave = Add("net.askleave", "Leave this game?", "in the pause menu, in a game of the network: the question");
    public static readonly EngineText NetAskLeaveText = Add("net.askleave.text", "The others play on. You are back in your own game.", "in the pause menu, under the question");
    public static readonly EngineText PlayersOnMap = Add("players.onmap", "Everyone on the map", "who's playing: opens a map of the dungeon, the Light World and the Dark World with all the players");
    public static readonly EngineText MapDungeon = Add("playersmap.dungeon", "Dungeon", "the players' map: the page of the dungeon Link is in");
    public static readonly EngineText MapLight = Add("playersmap.light", "Light World", "the players' map: a page");
    public static readonly EngineText MapDark = Add("playersmap.dark", "Dark World", "the players' map: a page");
    public static readonly EngineText MapIndoors = Add("playersmap.indoors", "Indoors", "the players' map: a player in a house or a cave");
    public static readonly EngineText MapHere = Add("playersmap.here", "Here", "the players' map: a player in the same place");
    public static readonly EngineText MapGoThere = Add("playersmap.go", "Go to them", "the players' map: the keys' help: this player's Link is taken to the player chosen");
    public static readonly EngineText PlayersGoTo = Add("players.goto", "Go to a player", "who's playing: a line with the other players' names: this player's Link is taken to the one chosen, wherever they are");
    public static readonly EngineText SpectatorTitle = Add("spectator.title", "Spectator", "over the view of a player who is out of the game and watches the others");
    public static readonly EngineText SpectatorWith = Add("spectator.with", "You watch {0}", "over the view of a player who is out ({0}: the name of the one they see, or \"Player 2\")");
    public static readonly EngineText SpectatorLooks = Add("spectator.looks", "You look around", "over the view of a player who is out, when they move the view by themselves");
    public static readonly EngineText SpectatorOther = Add("spectator.other", "Another player", "a player who is out: what L and R do (the view goes to another one)");
    public static readonly EngineText SpectatorLook = Add("spectator.look", "Look around", "a player who is out: what the cross does");
    public static readonly EngineText SpectatorBack = Add("spectator.back", "Back to {0}", "a player who is out and looks around: what A does ({0}: the name of a player)");
    public static readonly EngineText SpectatorPoint = Add("spectator.point", "Show this place", "a player who is out: what Y does (a sign for the others)");
    public static readonly EngineText NetNotNow = Add("net.notnow", "{0} cannot be reached just now", "over the game: the player chosen was busy for too long ({0}: their name)");
    public static readonly EngineText NetBackToGame = Add("net.backtogame", "Back to the game", "who's playing, in a game of the network: the button");
    public static readonly EngineText TalkMenu = Add("talk.menu", "Talk", "in the pause menu, others playing on other devices: the pictures and phrases to send them");
    public static readonly EngineText TalkTitle = Add("talk.title", "Say something", "a few words written to the other players");
    public static readonly EngineText TalkOwn = Add("talk.own", "Write", "the ring of pictures and phrases: the button to write a few words; short");
    public static readonly EngineText TalkOwnHelp = Add("talk.own.help", "Shown over your Link, {0} letters at most", "a few words written to the other players ({0}: 40)");
    public static readonly EngineText TalkSend = Add("talk.send", "Send", "a few words, a picture or a phrase to the other players");
    public static readonly EngineText TalkHello = Add("talk.hello", "Hello!", "said to the other players, over one's Link; short");
    public static readonly EngineText TalkFollow = Add("talk.follow", "Follow me!", "said to the other players, over one's Link; short");
    public static readonly EngineText TalkHere = Add("talk.here", "Come here!", "said to the other players, over one's Link; short");
    public static readonly EngineText TalkThanks = Add("talk.thanks", "Thank you!", "said to the other players, over one's Link; short");
    public static readonly EngineText TalkHelp = Add("talk.help", "Help!", "said to the other players, over one's Link; short");
    public static readonly EngineText TalkSorry = Add("talk.sorry", "Sorry!", "said to the other players, over one's Link; short");
    public static readonly EngineText TalkWait = Add("talk.wait", "Wait for me!", "said to the other players, over one's Link; short");
    public static readonly EngineText TalkWellDone = Add("talk.welldone", "Well done!", "said to the other players, over one's Link; short");
    public static readonly EngineText NetNotHere = Add("net.nothere", "Not in a game played together", "said when a saved state, for example, is asked for in another device's game");
    public static readonly EngineText PlayersLostTitle = Add("players.lost.title", "Player {0}, your controller?", "a controller was unplugged");
    public static readonly EngineText PlayersLostText = Add("players.lost.text", "It is not there any more. Plug it in again, or press a button on another one: it becomes yours.", "a controller was unplugged");
    public static readonly EngineText PlayersWithout = Add("players.without", "Go on without player {0}", "a controller was unplugged");
    public static readonly EngineText PlayersSword = Add("players.sword", "Sword", "on a key, two players on one keyboard: short");
    public static readonly EngineText PlayersAction = Add("players.action", "Action", "on a key, two players on one keyboard: short");
    public static readonly EngineText PlayersItem = Add("players.item", "Item", "on a key, two players on one keyboard: short");
    public static readonly EngineText PlayersMap = Add("players.map", "Map", "on a key, two players on one keyboard: short");
    public static readonly EngineText PlayersMenu = Add("players.menu", "Menu", "on a key, two players on one keyboard: short");
    public static readonly EngineText HalfHow = Add("half.how", "Choose a key to change it.", "two players on one keyboard, under the drawing of it");
    public static readonly EngineText HalfPress = Add("half.press", "{0} ({1}): press the new key. Escape cancels.", "two players on one keyboard, a key to change ({0}: Sword, Action..., {1}: Keyboard, left side)");
    public static readonly EngineText HalfKept = Add("half.kept", "{0} keeps its own work: choose another key.", "two players on one keyboard: a function key was pressed ({0}: F1...)");
    public static readonly EngineText HalfRestore = Add("half.restore", "The keys as they came", "two players on one keyboard: the button that puts every key back");
    public static readonly EngineText HalfRestored = Add("half.restored", "Every key is back as it came.", "two players on one keyboard");
    public static readonly EngineText[] PlayersColors =
    {
        Add("players.green", "Green", "a player's color"), Add("players.blue", "Blue", "a player's color"), Add("players.red", "Red", "a player's color"),
        Add("players.gold", "Gold", "a player's color"), Add("players.purple", "Purple", "a player's color"), Add("players.pink", "Pink", "a player's color"),
        Add("players.teal", "Teal", "a player's color"), Add("players.white", "White", "a player's color"),
    };

    public static readonly EngineText PauseContinue = Add("pause.continue", "Continue", "the pause menu");
    public static readonly EngineText PauseOptions = Add("pause.options", "Options", "the pause menu");
    public static readonly EngineText PauseSave = Add("pause.save", "Save", "the pause menu");
    public static readonly EngineText PauseReset = Add("pause.reset", "Return to title screen", "the pause menu");
    public static readonly EngineText PauseQuit = BySystem("pause.quit", "Quit to the launcher", "Quit the game", "Quit to desktop", "the pause menu");
    public static readonly EngineText PauseSaved = Add("pause.saved", "Saved", "the pause menu, once saved");
    public static readonly EngineText PauseSaveAndReset = Add("pause.saveandreset", "Save and return to title", "the pause menu's question");
    public static readonly EngineText PauseSaveAndQuit = Add("pause.saveandquit", "Save and quit", "the pause menu's question");
    public static readonly EngineText PauseResetNoSave = Add("pause.resetnosave", "Return without saving", "the pause menu's question");
    public static readonly EngineText PauseQuitNoSave = Add("pause.quitnosave", "Quit without saving", "the pause menu's question");
    public static readonly EngineText PauseYesReset = Add("pause.yesreset", "Yes, return to title", "the pause menu's question");
    public static readonly EngineText PauseYesQuit = Add("pause.yesquit", "Yes, quit", "the pause menu's question");
    public static readonly EngineText PauseBack = Add("pause.back", "Back", "the pause menu's question");
    public static readonly EngineText PauseUnsaved = Add("pause.unsaved", "Your progress since the last save is not saved yet.", "the pause menu's question");
    public static readonly EngineText PauseAskReset = Add("pause.askreset", "Return to the title screen?", "the pause menu's question");
    public static readonly EngineText PauseAskQuit = BySystem("pause.askquit", "Quit to the launcher?", "Quit the game?", "Quit to desktop?", "the pause menu's question");
    public static readonly EngineText PauseTitle = Add("pause.title", "Paused", "the pause menu: its title");
    public static readonly EngineText PauseFile = Add("pause.file", "Game file {0}", "the pause menu: the game file played ({0}: 1, 2 or 3)");
    public static readonly EngineText PauseNoFile = Add("pause.nofile", "No game file is played", "the pause menu: on the title and the file select");
    public static readonly EngineText PauseNotSaved = Add("pause.notsaved", "Progress not saved yet", "the pause menu: the game file changed since it was saved");
    public static readonly EngineText PauseReport = Add("pause.report", "Mark this moment for bug report", "the pause menu");
    public static readonly EngineText ReportTitle = Add("report.title", "Your bug report is saved", "a bug reported from the pause menu");
    public static readonly EngineText ReportText = Add("report.text", "Post it on Discord with your report.", "a bug reported from the pause menu");
    public static readonly EngineText ReportTitleMany = Add("report.title.many", "Your {0} bug reports are saved", "the marked moments reported, closing the game ({0}: how many)");
    public static readonly EngineText ReportTextMany = Add("report.text.many", "Post them on Discord.", "the marked moments reported, closing the game");
    public static readonly EngineText ReportMarked = Add("report.marked", "Marked for a bug report", "a moment marked while playing");
    public static readonly EngineText ReportMarkedText = Add("report.marked.text", "Keep playing and report it when you close the game, or report it now.", "a moment marked from the pause menu");
    public static readonly EngineText ReportNow = Add("report.now", "Report now", "a moment marked from the pause menu: a button");
    public static readonly EngineText ReportPlayOn = Add("report.playon", "Keep playing", "a moment marked from the pause menu: a button");
    public static readonly EngineText ReportAskOne = Add("report.ask.one", "You marked 1 moment as a bug. Report it?", "closing the game with a moment marked");
    public static readonly EngineText ReportAskMany = Add("report.ask.many", "You marked {0} moments as bugs. Report them?", "closing the game with moments marked ({0}: how many)");
    public static readonly EngineText ReportAskText = Add("report.ask.text", "A replay of your session will load. Please move to the exact moment the bug happened, and click '{0}'.", "closing the game with a moment marked ({0}: the button)");
    public static readonly EngineText ReportShow = Add("report.show", "Show me", "closing the game with a moment marked: a button");
    public static readonly EngineText ReportQuit = Add("report.quit", "Abandon bug report and quit game", "closing the game with a moment marked: a button");
    public static readonly EngineText ReportThis = Add("report.this", "Create the bug log", "a marked moment shown before it is reported: a button");
    public static readonly EngineText ReportNext = Add("report.next", "Next mark", "a marked moment shown before it is reported: a button");
    public static readonly EngineText ReportMove = Add("report.move", "Move to the exact moment the bug happened, then choose '{0}'", "a marked moment shown before it is reported ({0}: the button)");
    public static readonly EngineText ReportCount = Add("report.count", "Report {0}/{1}", "a marked moment shown before it is reported ({0}: which one, {1}: how many)");
    public static readonly EngineText ReportMoveNext = Add("report.move.next", "Report saved. Next mark: move to the exact moment, then choose '{0}'", "the next marked moment, shown once a report is saved ({0}: the button)");
    public static readonly EngineText ReportFirst = Add("report.first", "Found a bug?", "told once, the first time a game is played");
    public static readonly EngineText ReportFirstText = Add("report.first.text", "Mark the moment you see it, then keep playing. You can report it when you close the game. Nothing is sent automatically.", "told once, the first time a game is played");
    public static readonly EngineText ReportFirstHow = Add("report.first.how", "To mark a moment for a bug report:", "told once, the first time a game is played");
    public static readonly EngineText ReportFirstBoth = Add("report.first.both", "Press {0} on keyboard or {1} on controller to mark the moment while playing, or in the {2} pause menu, choose '{3}'.", "told once, the first time a game is played ({0}, {1}: the buttons, {2}: what opens the pause menu, {3}: its line)");
    public static readonly EngineText ReportFirstOne = Add("report.first.one", "Press {0} to mark the moment while playing, or in the pause menu, choose '{1}'.", "told once, the first time a game is played ({0}: the button, {1}: the pause menu's line)");
    public static readonly EngineText ReportFirstMenu = Add("report.first.menu", "In the pause menu, choose '{0}'.", "told once, the first time a game is played ({0}: the pause menu's line)");
    public static readonly EngineText ReportFirstRemote = Add("report.first.remote", "Press Menu on the remote, then choose '{0}'.", "told once, the first time a game is played, on a TV ({0}: the pause menu's line)");
    public static readonly EngineText RemoteOnly = Add("remote.only", "Connect a controller to play", "said on a TV when a game begins and there is only its remote");
    public static readonly EngineText RemoteOnlyText = Add("remote.only.text", "The remote works in the menus, but it has no buttons for the sword and the items. Connect a controller to the TV, by Bluetooth or with a cable: you can play at once.", "said on a TV when a game begins and there is only its remote");
    public static readonly EngineText ReportFirstTouch = Add("report.first.touch", "Touch the menu at the top right of the screen, then choose '{0}'.", "told once, the first time a game is played, on a touch screen ({0}: the pause menu's line)");
    public static readonly EngineText DescribeTitle = Add("report.describe.title", "Describe the bug", "what the player says of a bug");
    public static readonly EngineText DescribeName = Add("report.describe.name", "Name of the report (optional)", "what the player says of a bug");
    public static readonly EngineText DescribeWhat = Add("report.describe.what", "What happened?", "what the player says of a bug");
    public static readonly EngineText DescribeMissing = Add("report.describe.missing", "What happened? Write a short description first", "what the player says of a bug");
    public static readonly EngineText DescribeShift = Add("report.describe.shift", "Shift", "what the player says of a bug");
    public static readonly EngineText DescribeSpace = Add("report.describe.space", "Space", "what the player says of a bug");
    public static readonly EngineText DescribeDelete = Add("report.describe.delete", "Delete", "what the player says of a bug");
    public static readonly EngineText ReportOpened = Add("report.opened", "The invite opens in your browser. If it does not, paste it there: the link is copied.", "a bug reported from the pause menu, once Discord was opened");
    public static readonly EngineText ReportJoin = Add("report.join", "Join the Discord: {0}", "a bug reported from the pause menu ({0}: the invite's link)");
    public static readonly EngineText ReportWrite = Add("report.write", "In {0}, make a new thread with a short description of the bug as the title.", "a bug reported from the pause menu ({0}: the Discord channel)");
    public static readonly EngineText ReportAttach = Add("report.attach", "Attach the files to that thread: {0}", "a bug reported from the pause menu ({0}: the files)");
    public static readonly EngineText ReportOpen = Add("report.open", "Open Discord", "a bug reported from the pause menu: a button");
    public static readonly EngineText ReportWriteMany = Add("report.write.many", "In {0}, make a new thread for each report, with what you wrote: it is at the top of its .txt file.", "the marked moments reported, closing the game ({0}: the Discord channel)");
    public static readonly EngineText ReportAttachMany = Add("report.attach.many", "Attach the two files of each report (.txt and .tfreplay) to its own thread. They are in: {0}", "the marked moments reported, closing the game ({0}: the folder)");
    public static readonly EngineText ReportDone = Add("report.done", "Done", "a bug reported from the pause menu: a button");
    public static readonly EngineText ReportNone = Add("report.none", "No bug report to save", "a bug reported from the pause menu");
    public static readonly EngineText ReportForeign = Add("report.foreign", "A replay is being played: this is not your session.", "a bug reported from the pause menu");
    public static readonly EngineText ReportOff = Add("report.off", "The bug log is off. Turn it on in the options (SYSTEM), then report the bug when you see it again.", "a bug reported from the pause menu");
    public static readonly EngineText ReportStopped = Add("report.stopped", "The bug log could not be written. Look in zelda_debug.log for the reason.", "a bug reported from the pause menu");
    public static readonly EngineText SpeedTitle = Add("speed.title", "Speed test", "the speed test");
    public static readonly EngineText SpeedAsk = Add("speed.ask", "The game plays by itself in full screen for about two minutes, to see how well this device runs it. Your own game waits and comes back as it was. Leave it in front, and the device plugged in if you can. Nothing is sent anywhere.", "the speed test, before it starts");
    public static readonly EngineText SpeedStart = Add("speed.start", "Start", "the speed test: a button");
    public static readonly EngineText SpeedReady = Add("speed.ready", "Getting ready...", "the speed test, while a place is loaded");
    public static readonly EngineText SpeedStep = Add("speed.step", "Speed test {0}/{1}: {2}", "the speed test ({0}: which part, {1}: of how many, {2}: the options tried)");
    public static readonly EngineText SpeedFailed = Add("speed.failed", "The speed test could not run", "the speed test");
    public static readonly EngineText SpeedFailedText = Add("speed.failed.text", "Your game is as it was. The reason is in zelda_debug.log.", "the speed test");
    public static readonly EngineText SpeedFailedSaved = Add("speed.failed.saved", "Your game is as it was. The reason is in the game's log: \"Save the game's log\", in the launcher's Settings.", "the speed test and the benchmark, on Android");
    public static readonly EngineText SpeedFast = Add("speed.fast", "Fast", "the speed test: the picture quality tried");
    public static readonly EngineText SpeedBalanced = Add("speed.balanced", "Balanced", "the speed test: the picture quality tried");
    public static readonly EngineText SpeedBeautiful = Add("speed.beautiful", "Beautiful", "the speed test: the picture quality tried");
    public static readonly EngineText SpeedWide = Add("speed.wide", "Beautiful, 21:9", "the speed test: the picture quality tried");
    public static readonly EngineText SpeedGood = Add("speed.good", "Full speed", "the speed test: a result");
    public static readonly EngineText SpeedFair = Add("speed.fair", "Playable, with slowdowns", "the speed test: a result");
    public static readonly EngineText SpeedPoor = Add("speed.poor", "Too slow", "the speed test: a result");
    public static readonly EngineText SpeedLine = Add("speed.line", "{0}: {1} of 60 pictures a second at worst, {2} long pauses", "the speed test: a result ({0}: in a word, {1}: pictures a second, {2}: how many long pauses)");
    public static readonly EngineText SpeedLineOne = Add("speed.line.one", "{0}: {1} of 60 pictures a second at worst, 1 long pause", "the speed test: a result with one long pause ({0}: in a word, {1}: pictures a second)");
    public static readonly EngineText SpeedLeftOut = Add("speed.leftout", "Too slow, as {0} is already", "the speed test: a result, a picture quality that was not tried ({0}: the lighter one that was too slow)");
    public static readonly EngineText SpeedCopy = Add("speed.copy", "Copy the details", "the speed test's results: a button");
    public static readonly EngineText SpeedCopied = Add("speed.copied", "The details are copied: paste them where you want.", "the speed test's results");
    public static readonly EngineText SpeedDone = Add("speed.done", "Done", "the speed test's results: a button");

    // the benchmarks: their list, one played, its results
    public static readonly EngineText BenchTitle = Add("bench.title", "Benchmark", "the benchmarks");
    public static readonly EngineText BenchSubtitle = Add("bench.subtitle", "How fast this device draws a recorded walk", "the benchmarks, under the title");
    public static readonly EngineText BenchMine = Add("bench.mine", "Your own", "the benchmarks: those the player made or was given");
    public static readonly EngineText BenchNone = Add("bench.none", "There is no benchmark yet. Mods can bring their own, and you can make one from what you just played.", "the benchmarks, when there are none");
    public static readonly EngineText BenchNew = Add("bench.new", "Make one", "the benchmarks: the title over what makes one");
    public static readonly EngineText BenchMakeHere = Add("bench.make.here", "Record one from here", "the benchmarks: a button");
    public static readonly EngineText BenchMakeHereHelp = Add("bench.make.here.help", "Go where a section should begin, then come here: the game makes a new game with your items in that place, and you play it. The file holds only the place, the items and the buttons, so this is the kind a mod can bring.", "the benchmarks: a button's help");
    public static readonly EngineText BenchMakeNow = Add("bench.make.now", "From what you just played", "the benchmarks: a button");
    public static readonly EngineText BenchMakeNowHelp = Add("bench.make.now.help", "All that you played since you opened the game is there: play the places to measure, then come here. The benchmark editor opens: mark the sections to play, cut out what is not needed, save. It is for yourself: moments of the game are in the file.", "the benchmarks: a button's help");
    public static readonly EngineText BenchMake = Add("bench.make", "From a replay file…", "the benchmarks: a button");
    public static readonly EngineText BenchMakeHelp = Add("bench.make.help", "Opens a replay (.tfreplay) in the benchmark editor, one sent with a bug report for example.", "the benchmarks: a button's help");
    public static readonly EngineText BenchForMods = Add("bench.formods", "For mod makers", "the benchmarks: a button");
    public static readonly EngineText BenchForModsHelp = Add("bench.formods.help", "For a mod you are making: choose its settings that benchmarks weigh, and the benchmarks that come with it. No code is needed. Mods installed from a file are their makers' and are not in it.", "the benchmarks: a button's help");
    public static readonly EngineText BenchEdit = Add("bench.edit", "Edit…", "a benchmark: a button");
    public static readonly EngineText BenchEditHelp = Add("bench.edit.help", "Opens it in the benchmark editor, to change its sections or to make it again with this version of the game.", "a benchmark: a button's help");
    public static readonly EngineText BenchPast = Add("bench.past", "Past results", "a benchmark: its results kept");
    public static readonly EngineText BenchPastNone = Add("bench.past.none", "Not played yet.", "a benchmark: no result kept");
    public static readonly EngineText BenchPicture = Add("bench.picture", "Picture quality", "a benchmark: how it is played");
    public static readonly EngineText BenchPictureHelp = Add("bench.picture.help", "Mine plays it with your own settings. The others try a ready picture without touching yours.", "a benchmark: how it is played");
    public static readonly EngineText BenchPictureMine = Add("bench.picture.mine", "Mine", "a benchmark: the player's own picture settings");
    public static readonly EngineText BenchRate = Add("bench.rate", "Frame rate", "a benchmark: how it is played");
    public static readonly EngineText BenchRateFree = Add("bench.rate.free", "Unlimited", "a benchmark: no FPS limit");
    public static readonly EngineText BenchRateOwn = Add("bench.rate.own", "As I play", "a benchmark: the player's own FPS limit");
    public static readonly EngineText BenchRateHelp = Add("bench.rate.help", "Unlimited draws as many frames as this device can: the way to compare settings, mods and devices. As I play keeps your FPS limit and VSync: the way to see if your settings are held.", "a benchmark: how it is played");
    public static readonly EngineText BenchPasses = Add("bench.passes", "Passes", "a benchmark: how many times it is played");
    public static readonly EngineText BenchPassesHelp = Add("bench.passes.help", "How many times it is played. Several make a surer result.", "a benchmark: how many times it is played");
    public static readonly EngineText BenchWeigh = Add("bench.weigh", "Weigh each setting", "a benchmark: how it is played");
    public static readonly EngineText BenchWeighHelp = Add("bench.weigh.help", "After the last pass, a few moments are drawn with each effect on, then off, to tell what it costs by itself. The settings advised are then more exact. The mods' settings too, those they allow. Takes a minute or two more.", "a benchmark: how it is played");
    public static readonly EngineText BenchWeighing = Add("bench.weighing", "Weighing each setting", "a benchmark played: each effect is turned off in turn (its name follows)");
    public static readonly EngineText BenchWeightSettings = Add("bench.weight.settings", "Set in: all that one setting costs, drawn with and without it. Work they share is counted in each.", "a benchmark's results: the render weight, under the list");
    public static readonly EngineText BenchStart = Add("bench.start", "Start", "a benchmark: a button");
    public static readonly EngineText BenchStartHelp = Add("bench.start.help", "Your own game waits and comes back as it was. Leave the game's window in front, and the device plugged in if you can. Back stops it. Nothing is sent anywhere.", "a benchmark: a button's help");
    public static readonly EngineText BenchAbout = Add("bench.about", "{0} sections, {1} of play", "a benchmark ({0}: how many, {1}: minutes and seconds)");
    public static readonly EngineText BenchAboutOne = Add("bench.about.one", "1 section, {0} of play", "a benchmark of a single section ({0}: minutes and seconds)");
    public static readonly EngineText BenchFrom = Add("bench.from", "Comes with {0}.", "a benchmark ({0}: a mod's name)");
    public static readonly EngineText BenchCannot = Add("bench.cannot", "This benchmark cannot be played", "a benchmark");
    public static readonly EngineText BenchReady = Add("bench.ready", "Getting ready...", "a benchmark, while it is loaded");
    public static readonly EngineText BenchWarming = Add("bench.warming", "Warming up...", "a benchmark played, before anything is measured");
    public static readonly EngineText BenchStep = Add("bench.step", "{0}/{1}  {2}", "a benchmark played ({0}: which section, {1}: of how many, {2}: its name)");
    public static readonly EngineText BenchStepPass = Add("bench.step.pass", "Pass {0}/{1}", "a benchmark played ({0}: which time, {1}: of how many)");
    public static readonly EngineText BenchStopHint = Add("bench.stop", "Stop", "a benchmark played: the keys' help");
    public static readonly EngineText BenchFailed = Add("bench.failed", "The benchmark could not run", "a benchmark");
    public static readonly EngineText BenchTabMain = Add("bench.tab.main", "Results", "a benchmark's results: a tab");
    public static readonly EngineText BenchTabWeight = Add("bench.tab.weight", "Render weight", "a benchmark's results: a tab");
    public static readonly EngineText BenchTabAdvice = Add("bench.tab.advice", "Settings", "a benchmark's results: a tab");
    public static readonly EngineText BenchTabMods = Add("bench.tab.mods", "Mods", "a benchmark's results: a tab");
    public static readonly EngineText BenchTabMore = Add("bench.tab.more", "Details", "a benchmark's results: a tab");
    public static readonly EngineText BenchAverage = Add("bench.average", "Average FPS", "a benchmark's results");
    public static readonly EngineText BenchLow1 = Add("bench.low1", "1% low", "a benchmark's results");
    public static readonly EngineText BenchLow01 = Add("bench.low01", "0.1% low", "a benchmark's results");
    public static readonly EngineText BenchStutters = Add("bench.stutters", "Stutters", "a benchmark's results");
    public static readonly EngineText BenchSpeed = Add("bench.speed", "Game speed", "a benchmark's results");
    public static readonly EngineText BenchBefore = Add("bench.before", "{0} last time", "a benchmark's results ({0}: the figure of the one before)");
    public static readonly EngineText BenchGraph = Add("bench.graph", "Time of each frame, in milliseconds", "a benchmark's results: the graph");
    public static readonly EngineText BenchGraphGoal = Add("bench.graph.goal", "{0} FPS", "a benchmark's results: a line of the graph ({0}: pictures a second)");
    public static readonly EngineText BenchSection = Add("bench.section", "Section", "a benchmark's results: a column");
    public static readonly EngineText BenchWorst = Add("bench.worst", "Longest frame", "a benchmark's results: a column");
    public static readonly EngineText BenchLimited = Add("bench.limited", "Held back by", "a benchmark's results: a column");
    public static readonly EngineText BenchByProcessor = Add("bench.by.processor", "Processor", "a benchmark's results");
    public static readonly EngineText BenchByCard = Add("bench.by.card", "Graphics card", "a benchmark's results");
    public static readonly EngineText BenchByLimit = Add("bench.by.limit", "FPS limit", "a benchmark's results");
    public static readonly EngineText BenchAll = Add("bench.all", "All sections", "a benchmark's results");
    public static readonly EngineText BenchAstray = Add("bench.astray", "Link left the recorded path for {0}% of the time: another version of the game or of a mod plays it differently. These figures do not compare with others.", "a benchmark's results ({0}: percent)");
    public static readonly EngineText BenchOtherConditions = Add("bench.other", "Last time was not the same: {0}.", "a benchmark's results ({0}: what changed)");
    public static readonly EngineText BenchWeight = Add("bench.weight", "Milliseconds a frame, heaviest first", "a benchmark's results: the render weight");
    public static readonly EngineText BenchWeightMods = Add("bench.weight.mods", "A mod's own time is also in the steps that run it, so the lines add up to more than a frame.", "a benchmark's results: the render weight");
    public static readonly EngineText BenchNoCard = Add("bench.nocard", "This device does not tell the graphics card's times.", "a benchmark's results: the render weight");
    public static readonly EngineText BenchAdviceGood = Add("bench.advice.good", "This device holds {0} FPS with these settings: nothing to change.", "a benchmark's results: the settings advised ({0}: pictures a second)");
    public static readonly EngineText BenchTarget = Add("bench.target", "Target", "a benchmark's results: the keys' help, for the frame rate the settings are advised for");
    public static readonly EngineText BenchTargetHeld = Add("bench.target.held", "Held", "a benchmark's results: under a frame rate, the device holds it now");
    public static readonly EngineText BenchTargetWith = Add("bench.target.with", "With changes", "a benchmark's results: under a frame rate, held if some settings are changed");
    public static readonly EngineText BenchTargetNot = Add("bench.target.not", "Out of reach", "a benchmark's results: under a frame rate the device cannot hold");
    public static readonly EngineText BenchAdviceHeld = Add("bench.advice.held", "This device holds {0} FPS with these settings.", "a benchmark's results: the settings advised ({0}: pictures a second)");
    public static readonly EngineText BenchAdviceNone = Add("bench.advice.none", "It does not hold {0} FPS, but no setting would change much. See Render weight and Mods for what takes the time.", "a benchmark's results: the settings advised ({0}: pictures a second)");
    public static readonly EngineText BenchAdviceSome = Add("bench.advice.some", "To hold {0} FPS in the slowest moments:", "a benchmark's results: the settings advised ({0}: pictures a second)");
    public static readonly EngineText BenchAdviceLess = Add("bench.advice.less", "{0} FPS is out of reach in the slowest moments, but this would make it smoother:", "a benchmark's results: the settings advised ({0}: pictures a second)");
    public static readonly EngineText BenchAdviceSaves = Add("bench.advice.saves", "about {0} ms less", "a benchmark's results: a setting advised ({0}: milliseconds)");
    public static readonly EngineText BenchAdviceGuess = Add("bench.advice.guess", "The 1% low should go from {0} to about {1} FPS. That is an estimate: try them, the benchmark is played again with them and nothing is changed until you keep them.", "a benchmark's results: the settings advised");
    public static readonly EngineText BenchAdviceTried = Add("bench.advice.tried", "Tried this time: {0}. The 1% low went from {1} to {2} FPS.", "a benchmark's results: the settings tried");
    public static readonly EngineText BenchAdviceRoom = Add("bench.advice.room", "There is room to spare: a higher picture quality may hold it too.", "a benchmark's results: the settings advised");
    public static readonly EngineText BenchTry = Add("bench.try", "Try these settings", "a benchmark's results: a button");
    public static readonly EngineText BenchKeep = Add("bench.keep", "Keep these settings", "a benchmark's results: a button");
    public static readonly EngineText BenchKept = Add("bench.kept", "These settings are yours now.", "a benchmark's results");
    public static readonly EngineText BenchAgain = Add("bench.again", "Play again", "a benchmark's results: a button");
    public static readonly EngineText BenchCopy = Add("bench.copy", "Copy", "a benchmark's results: a button");
    public static readonly EngineText BenchCopied = Add("bench.copied", "Copied: paste it where you want.", "a benchmark's results");
    public static readonly EngineText BenchDone = Add("bench.done", "Done", "a benchmark's results: a button");
    public static readonly EngineText BenchModTime = Add("bench.mod.time", "Each mod's code and drawing, in milliseconds a frame", "a benchmark's results: the mods");
    public static readonly EngineText BenchModNone = Add("bench.mod.none", "No mod took any time.", "a benchmark's results: the mods");
    public static readonly EngineText BenchModOwn = Add("bench.mod.own", "Measured by the mods themselves", "a benchmark's results: the mods");
    public static readonly EngineText BenchModAverage = Add("bench.mod.average", "Average", "a benchmark's results: a column");
    public static readonly EngineText BenchModMost = Add("bench.mod.most", "Most", "a benchmark's results: a column");
    // the steps of a picture, in the render weight
    public static readonly EngineText BenchStepGame = Add("bench.step.game", "The game itself", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepMods = Add("bench.step.mods", "The mods, at each frame", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepPpu = Add("bench.step.ppu", "The console's picture", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepHdscene = Add("bench.step.hdscene", "HD effects: the scene read", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepMapWater = Add("bench.step.map.water", "HD water: its shores and depth", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepMapLight = Add("bench.step.map.light", "HD light: flames and shadows", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepUpload = Add("bench.step.upload", "The picture sent to the card", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepOver = Add("bench.step.over", "Over the picture", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepLog = Add("bench.step.log", "The bug log", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepWater = Add("bench.step.water", "HD water", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepLights = Add("bench.step.lights", "Torches and lamps light", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepIce = Add("bench.step.ice", "Shining ice", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepGlow = Add("bench.step.glow", "Soft glow", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepAtmosphere = Add("bench.step.atmosphere", "Atmosphere and shadows", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepGrade = Add("bench.step.grade", "Colors of the hour and weather", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepUnder = Add("bench.step.under", "Mods, under the HUD", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepInWorld = Add("bench.step.inworld", "Mods, pictures in the world", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepShader = Add("bench.step.shader", "Shader: {0}", "a benchmark's results, the render weight: a mod's own shader ({0}: its name)");
    public static readonly EngineText BenchStepFilter = Add("bench.step.filter", "Filter", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepEffect = Add("bench.step.effect", "Screen effect", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepHud = Add("bench.step.hud", "HUD", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepBrightness = Add("bench.step.brightness", "Brightness", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepWindow = Add("bench.step.window", "To the window", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepAsis = Add("bench.step.asis", "The picture as it is", "a benchmark's results, the render weight: a step of a frame or of its picture");
    public static readonly EngineText BenchStepMap = Add("bench.step.map", "World map", "a benchmark's results, the render weight: a step of a frame or of its picture");

    public static readonly EngineText PauseBand = Add("pause.band", "PAUSE", "the band over the game while a screen pauses it");

    // the options
    public static readonly EngineText OptionsTitle = Add("options.title", "Options", "the options' title");
    public static readonly EngineText OptionsOn = Add("options.on", "On", "the options' switches");
    public static readonly EngineText OptionsOff = Add("options.off", "Off", "the options' switches");
    public static readonly EngineText OptionsRestart = Add("options.restart", "restart", "the options: a setting waiting for the next start");
    public static readonly EngineText OptionsAtOnce = Add("options.atonce", "Applies at once.", "the options' help");
    public static readonly EngineText OptionsNextStart = Add("options.nextstart", "Applies at the next start.", "the options' help");
    public static readonly EngineText OptionsOriginal = Add("options.original", "Original game: {0}", "the options' help ({0}: the choice)");
    public static readonly EngineText OptionsResetLine = Add("options.reset", "Original game settings", "the options: each tab's last line");
    public static readonly EngineText OptionsResetOk = Add("options.reset.ok", "Restore…", "the options: each tab's last line");
    public static readonly EngineText OptionsResetHelp = Add("options.reset.help", "Puts every setting of this tab back as in the original Super Nintendo game.", "the options: each tab's last line");
    public static readonly EngineText OptionsResetHelpVideo = Add("options.reset.help.video", "Puts every setting of this tab back as in the original Super Nintendo game. No filter no effect and a four by three picture. The window and screen settings are kept.", "the options: the VIDEO tab's last line");
    public static readonly EngineText OptionsResetCount = Add("options.reset.count", "Restore {0}…", "the options: each tab's last line ({0}: how many settings differ)");
    public static readonly EngineText OptionsResetNone = Add("options.reset.none", "As the original", "the options: each tab's last line, nothing to restore");
    public static readonly EngineText OptionsResetTitle = Add("options.reset.title", "Restore the original game?", "the options: the reset line's question");
    public static readonly EngineText OptionsResetAskOne = Add("options.reset.ask.one", "This setting of the tab goes back as in the original Super Nintendo game:", "the options: the reset line's question");
    public static readonly EngineText OptionsResetAskMany = Add("options.reset.ask.many", "These {0} settings of the tab go back as in the original Super Nintendo game:", "the options: the reset line's question ({0}: how many)");
    public static readonly EngineText OptionsResetYes = Add("options.reset.yes", "Restore", "the options: the reset line's question");
    public static readonly EngineText OptionsResetNo = Add("options.reset.no", "Cancel", "the options: the reset line's question");
    public static readonly EngineText OptionsNeedsLine = Add("options.needs.line", "Works only with {0} on.", "the options' help: a line that works with another ({0}: its name)");
    public static readonly EngineText OptionsNeedsFps = Add("options.needs.fps", "Works only with an FPS limit above 60.", "the options' help: Motion smoothing");
    public static readonly EngineText OptionsNeedsMap = Add("options.needs.map", "Works only with the Real world or the Parchment map.", "the options' help: Place names");
    public static readonly EngineText OptionsAlwaysSo = Add("options.needs.alwaysso", "Parallel Worlds always does this.", "the options' help: a line for what Parallel Worlds does by itself");
    public static readonly EngineText OptionsNeedsOriginalHud = Add("options.needs.hud", "Parallel Worlds has its own.", "the options' help: HUD layout, that Parallel Worlds does not take from there");
    public static readonly EngineText OptionsNeedsNewMenus = Add("options.needs.newmenus", "Not with the Classic menu style.", "the options' help: Menu letters");
    public static readonly EngineText OptionsNeedsWide = Add("options.needs.wide", "Works only with a wide or taller screen.", "the options' help: Wide camera");
    public static readonly EngineText OptionsNeedsWideOnly = Add("options.needs.wideonly", "Works only with a wide screen: see Aspect ratio.", "the options' help: Spread the HUD");
    public static readonly EngineText OptionsChangedNote = Add("options.changed", "Changed: the original game has {0}", "the options' help: a setting not as in the original game ({0}: its choice)");
    public static readonly EngineText OptionsPendingOne = Add("options.pending.one", "1 change waits for the next start", "the options: settings taken at the next start");
    public static readonly EngineText OptionsPendingMany = Add("options.pending.many", "{0} changes wait for the next start", "the options: settings taken at the next start ({0}: how many)");
    public static readonly EngineText DisplayKeepTitle = Add("display.keep.title", "Keep this display?", "the options: after a change of the window or the screen");
    public static readonly EngineText DisplayKeepText = Add("display.keep.text", "The previous display comes back by itself in {0} s.", "the options: after a change of the window or the screen ({0}: seconds left)");
    public static readonly EngineText DisplayKeepYes = Add("display.keep.yes", "Keep", "the options: after a change of the window or the screen");
    public static readonly EngineText DisplayKeepNo = Add("display.keep.no", "Go back", "the options: after a change of the window or the screen");
    public static readonly EngineText OptionsWhoseFile = Add("options.whose.file", "These options belong to game file {0}.", "the options: GAME FILE's help ({0}: the file)");
    public static readonly EngineText OptionsModsLauncher = Add("options.mods.launcher", "To add, update, turn off or remove mods: the launcher (My mods, and each profile's page).", "the options: a mod's line in MODS, its help");
    public static readonly EngineText OptionsWhoseNone = Add("options.whose.none", "No game file is played: these are the options a new game file starts with.", "the options: GAME FILE's help");

    public static readonly EngineText TouchLayoutTitle = Add("touch.layout.title", "Your buttons", "the touch screen's buttons moved (options, Touch)");
    public static readonly EngineText TouchLayoutText = Add("touch.layout.text", "Drag each group where your thumbs want it. Tap a button to choose what it does.", "the touch screen's buttons moved (options, Touch)");
    public static readonly EngineText TouchLayoutReset = Add("touch.layout.reset", "Reset", "the touch screen's buttons moved (options, Touch)");
    public static readonly EngineText TouchLayoutDone = Add("touch.layout.done", "Done", "the touch screen's buttons moved (options, Touch)");
    public static readonly EngineText TouchLayoutAdd = Add("touch.layout.add", "Add a button", "the touch screen's buttons (options, Touch)");
    public static readonly EngineText TouchLayoutHide = Add("touch.layout.hide", "Not shown", "the touch screen's buttons (options, Touch)");
    public static readonly EngineText TouchLayoutTakeAway = Add("touch.layout.takeaway", "Take this button away", "the touch screen's buttons (options, Touch)");
    public static readonly EngineText TouchSaveState = Add("touch.savestate", "Save", "a button of the touch screen, very short: saves a state");
    public static readonly EngineText TouchLoadState = Add("touch.loadstate", "Load", "a button of the touch screen, very short: loads the state saved");
    public static readonly EngineText TouchPicture = Add("touch.picture", "Photo", "a button of the touch screen, very short: a picture of the screen");
    public static readonly EngineText TouchQuit = Add("touch.quit", "Quit", "a button of the touch screen, very short: saves the game and quits");
    public static readonly EngineText TouchMark = Add("touch.mark", "Bug", "a button of the touch screen, very short: marks a moment for a bug report");

    // the picture's presets, a few words under each name (PicturePreset's order)
    public static readonly EngineText[] PresetWords =
    {
        Add("options.preset.fast", "As on the console", "the options, Video: the picture's presets"),
        Add("options.preset.balanced", "Light HD effects", "the options, Video: the picture's presets"),
        Add("options.preset.beautiful", "Every HD effect", "the options, Video: the picture's presets"),
        Add("options.preset.custom", "Your own choices", "the options, Video: the picture's presets"),
    };
    public static readonly EngineText PanelItems = Add("panel.items", "Items", "the lower screen (or the part under the game on a phone held upright): its page of items");
    public static readonly EngineText PanelMap = Add("panel.map", "Map", "the lower screen: its page of the map");
    public static readonly EngineText StartMenu = Add("start.menu", "Start menu", "the lower screen: the page with the menu the game opens with Start");
    public static readonly EngineText StartItems = Add("start.items", "Items", "the lower screen: the game's item menu there");
    public static readonly EngineText StartActions = Add("start.actions", "Do", "the lower screen: the game's item menu there");
    public static readonly EngineText StartPendants = Add("start.pendants", "Pendants", "the lower screen: the game's item menu there");
    public static readonly EngineText StartCrystals = Add("start.crystals", "Crystals", "the lower screen: the game's item menu there");
    public static readonly EngineText StartBottles = Add("start.bottles", "Bottles", "the lower screen: the game's item menu there");
    public static readonly EngineText StartEquipment = Add("start.equipment", "Equipment", "the lower screen: the game's item menu there");
    public static readonly EngineText StartDungeon = Add("start.dungeon", "Dungeon", "the lower screen: the game's item menu there");
    public static readonly EngineText StartHearts = Add("start.hearts", "Pieces of heart", "the lower screen: the game's item menu there");
    public static readonly EngineText StartNothing = Add("start.nothing", "Nothing", "the lower screen: the game's item menu there");
    private static readonly EngineText[] s_startCan =
    {
        Add("start.lift", "Lift", "the lower screen: the game's item menu there: what Link can do"),
        Add("start.read", "Read", "the lower screen: the game's item menu there: what Link can do"),
        Add("start.talk", "Talk", "the lower screen: the game's item menu there: what Link can do"),
        Add("start.pull", "Pull", "the lower screen: the game's item menu there: what Link can do"),
        Add("start.run", "Dash", "the lower screen: the game's item menu there: what Link can do"),
        Add("start.swim", "Swim", "the lower screen: the game's item menu there: what Link can do"),
    };
    /// <summary>What Link can do, in the order of the game's bits.</summary>
    public static string StartCan(int i) => s_startCan[i];
    public static readonly EngineText PanelChoose = Add("panel.choose", "Which menu to show here?", "the lower screen: the list of the mods' menus");
    public static readonly EngineText HudLayoutTitle = Add("hud.layout.title", "Move the HUD", "the HUD's pieces moved (options, Video)");
    public static readonly EngineText HudLayoutText = Add("hud.layout.text", "Hearts, items, counters, what your mods add: put each one where you want it.", "the HUD's pieces moved (options, Video)");
    public static readonly EngineText HudLayoutTextTouch = Add("hud.layout.text.touch", "Drag each piece where you want it.", "the HUD's pieces moved with the fingers (options, Video)");
    public static readonly EngineText HudLayoutPickUp = Add("hud.layout.pickup", "Pick up", "the HUD's pieces moved: the keys' help");
    public static readonly EngineText HudLayoutMove = Add("hud.layout.move", "Move", "the HUD's pieces moved: the keys' help, a piece picked up");
    public static readonly EngineText HudLayoutPutDown = Add("hud.layout.putdown", "Put down", "the HUD's pieces moved: the keys' help, a piece picked up");
    public static readonly EngineText HudLayoutCancel = Add("hud.layout.cancel", "Cancel", "the HUD's pieces moved: the keys' help, a piece picked up");
    public static readonly EngineText HudLayoutOneBack = Add("hud.layout.oneback", "Put back", "the HUD's pieces moved: the keys' help, one piece to its usual place");
    public static readonly EngineText HudLayoutReset = Add("hud.layout.reset", "Put all back", "the HUD's pieces moved: every piece to its usual place");
    public static readonly EngineText HudLayoutDone = Add("hud.layout.done", "Done", "the HUD's pieces moved (options, Video)");
    public static readonly EngineText HudMagic = Add("hud.magic", "Magic", "a piece of the HUD, its name (options, Video, Move the HUD)");
    public static readonly EngineText HudItemBox = Add("hud.itembox", "Item", "a piece of the HUD, its name (options, Video, Move the HUD)");
    public static readonly EngineText HudRupees = Add("hud.rupees", "Rupees", "a piece of the HUD, its name (options, Video, Move the HUD)");
    public static readonly EngineText HudBombs = Add("hud.bombs", "Bombs", "a piece of the HUD, its name (options, Video, Move the HUD)");
    public static readonly EngineText HudArrows = Add("hud.arrows", "Arrows", "a piece of the HUD, its name (options, Video, Move the HUD)");
    public static readonly EngineText HudKeys = Add("hud.keys", "Keys", "a piece of the HUD, its name (options, Video, Move the HUD)");
    public static readonly EngineText HudLife = Add("hud.life", "Life", "a piece of the HUD, its name (options, Video, Move the HUD)");
    public static readonly EngineText HudFloor = Add("hud.floor", "Floor, big bomb", "a piece of the HUD, its name: a dungeon's floor, the big bomb's countdown (options, Video, Move the HUD)");
    public static readonly EngineText HudPlaceName = Add("hud.placename", "Name of the place", "a piece of the HUD, its name: Parallel Worlds writes there where Link is (options, Video, Move the HUD)");
    public static readonly EngineText HudNotifications = Add("hud.notifications", "Messages of what is found", "a piece of the HUD, its name: the mods' cards at the right (options, Video, Move the HUD)");
    public static readonly EngineText HudItemLine = Add("hud.itemline", "Line of items", "a piece of the HUD, its name: the items in a line while L or R is held");
    public static readonly EngineText HudButtonItems = Add("hud.buttonitems", "Items on L, R and X", "a piece of the HUD, its name (options, Video, Move the HUD)");

    public static readonly EngineText ButtonsTitle = Add("buttons.title", "Buttons", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsNoPad = Add("buttons.nopad", "No controller connected", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsPads = Add("buttons.pads", "Connected: {0}", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsKeyboard = Add("buttons.keyboard", "Keyboard", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsController = Add("buttons.controller", "Controller", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsRestore = Add("buttons.restore", "Restore every button…", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsRestoreTitle = Add("buttons.restore.title", "Restore every button?", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsRestoreText = Add("buttons.restore.text", "Every line of this page gets back the keys and controller buttons the game came with.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsRestoreYes = Add("buttons.restore.yes", "Restore", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsRestoreNo = Add("buttons.restore.no", "Cancel", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsRestored = Add("buttons.restored", "Every button has its first key and controller button back.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsRestoreHelp = Add("buttons.restore.help", "Puts back the keys and controller buttons the game came with, for every line.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsPressKey = Add("buttons.presskey", "Press the new key. Escape cancels.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsPressPad = Add("buttons.presspad", "Press the new controller button. Escape cancels.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsWaitKey = Add("buttons.waitkey", "Press a key…  {0}", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsWaitPad = Add("buttons.waitpad", "Press a button…  {0}", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsCleared = Add("buttons.cleared", "{0}: nothing bound now.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsCancelled = Add("buttons.cancelled", "Nothing changed.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsTaken = Add("buttons.taken", "{0} is the Super Nintendo {1}: choose another input.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsReserved = Add("buttons.reserved", "{0} is kept for {1}: choose another input.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsSet = Add("buttons.set", "{0}: {1}.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsSwapped = Add("buttons.swapped", "{0}: {1}. {2} gets {3} instead.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText WonTitle = Add("won.title", "New game with what you won", "a new game file made from the one played: its window's title");
    public static readonly EngineText SeriesNamesNeeds = Add("seriesnames.needs", "Only for the game in English.", "the option Names of the later games: why it cannot be used with this game");
    public static readonly EngineText WonNeeds = Add("won.needs", "Open the options while you play a game file.", "the option New game with what you won: why it cannot be used now");
    public static readonly EngineText WonStory = Add("won.story", "The story", "a new game file made from the one played: a line");
    public static readonly EngineText WonGoesOn = Add("won.goeson", "Goes on", "a new game file made from the one played: the story goes on from the same point (one of two choices)");
    public static readonly EngineText WonFromStart = Add("won.fromstart", "Begins again", "a new game file made from the one played: the story begins again (one of two choices)");
    public static readonly EngineText WonGoesOnText = Add("won.goeson.text", "The same adventure at the same point: your items, your hearts, the story, and every place as it is now. Only the mods begin as in a new game file: for a mod that asks for one.", "a new game file made from the one played: what Goes on does");
    public static readonly EngineText WonFromStartText = Add("won.fromstart.text", "Link wakes up in his house with your items, your hearts, your upgrades and your rupees. The story, the dungeons, the world and the mods begin again. The option Keep the better item is turned on.", "a new game file made from the one played: what Begins again does");
    public static readonly EngineText WonFile = Add("won.file", "Written in", "a new game file made from the one played: the line of the game file it is written in");
    public static readonly EngineText WonFileEmpty = Add("won.file.empty", "Game file {0} (empty)", "a new game file made from the one played: {0} its number");
    public static readonly EngineText WonFileUsed = Add("won.file.used", "Game file {0}", "a new game file made from the one played: {0} its number");
    public static readonly EngineText WonFilePlayed = Add("won.file.played", "Game file {0}: {1} played", "a new game file made from the one played: {0} its number, {1} the time played on it");
    public static readonly EngineText WonNote = Add("won.note", "The game file you are playing stays as it is. Your achievements and your options come along.", "a new game file made from the one played");
    public static readonly EngineText WonMake = Add("won.make", "Make this new game", "a new game file made from the one played: its button");
    public static readonly EngineText WonReplaceTitle = Add("won.replace.title", "Replace game file {0}?", "a new game file made from the one played: {0} the number of a game file that has a game");
    public static readonly EngineText WonReplaceText = Add("won.replace.text", "There is a game in this file: it will be erased for good, with its achievements.", "a new game file made from the one played: the file chosen has a game");
    public static readonly EngineText WonReplaceYes = Add("won.replace.yes", "Replace it", "a new game file made from the one played: the answer that erases the game there");
    public static readonly EngineText WonDoneTitle = Add("won.done.title", "Game file {0} is ready", "a new game file made from the one played: done, {0} its number");
    public static readonly EngineText WonDoneText = Add("won.done.text", "To play it: save, return to the title screen, then choose file {0}.", "a new game file made from the one played: done, {0} its number");
    public static readonly EngineText PadLayoutTitle = Add("padlayout.title", "Your controller's buttons", "the question where the controller's buttons are");
    public static readonly EngineText PadLayoutWhy = Add("padlayout.why", "A, B, X and Y are not at the same places on every controller. Two presses, and the game knows where yours are.", "the question where the controller's buttons are");
    public static readonly EngineText PadLayoutRight = Add("padlayout.right", "Press the button on the right", "the question where the controller's buttons are");
    public static readonly EngineText PadLayoutBottom = Add("padlayout.bottom", "Now the one at the bottom", "the question where the controller's buttons are");
    public static readonly EngineText PadLayoutRightAgain = Add("padlayout.right.again", "That was another one. Press the button on the right", "the question where the controller's buttons are");
    public static readonly EngineText PadLayoutDone = Add("padlayout.done", "Done! This is where the game's buttons are", "the question where the controller's buttons are");
    public static readonly EngineText PadLayoutLater = Add("padlayout.later", "Not now", "the question where the controller's buttons are");
    public static readonly EngineText PadLayoutWhere = Add("padlayout.where", "It can be done later in the options, Controls: Find the button layout.", "the question where the controller's buttons are");
    public static readonly EngineText ButtonsUp = Add("buttons.up", "Up", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsDown = Add("buttons.down", "Down", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsLeft = Add("buttons.left", "Left", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsRight = Add("buttons.right", "Right", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsMenu = Add("buttons.menu", "Pause menu", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsQuit = Add("buttons.quit", "Save and quit", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsTurbo = Add("buttons.turbo", "Turbo", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsSaveState = Add("buttons.savestate", "Save state", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsLoadState = Add("buttons.loadstate", "Load state", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsPicture = Add("buttons.picture", "Screenshot", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsTurboWhat = Add("buttons.what.turbo", "Faster while held", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsSaveStateWhat = Add("buttons.what.savestate", "Keeps this exact moment", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsLoadStateWhat = Add("buttons.what.loadstate", "Goes back to it", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsPictureWhat = Add("buttons.what.picture", "A picture of the screen", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsTurboHelp = Add("buttons.turbo.help", "The game runs faster while it is held: one, or several together. How fast: Turbo speed, in Controls.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsSaveStateHelp = Add("buttons.savestate.help", "Keeps the exact moment you are at, in a place of its own: the states of F1 to F10 stay as they are.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsLoadStateHelp = Add("buttons.loadstate.help", "Goes back to the moment kept with Save state. The achievements earned after it are not marked clean.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsPictureHelp = Add("buttons.picture.help", "Saves what you see on the screen as a picture.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsTalk = Add("buttons.talk", "Talk", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsTalkWhat = Add("buttons.what.talk", "To the other players", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsTalkHelp = Add("buttons.talk.help", "Playing on several devices: small pictures and phrases around your Link, sent to the others.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsFourthItem = Add("buttons.fourthitem", "Fourth item", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsFourthItemWhat = Add("buttons.what.fourthitem", "The item you put on X", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsFourthItemHelp = Add("buttons.fourthitem.help", "With Items on L and R on: a button of its own for the item you put on X. X then opens the map again.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText TouchFourthItem = Add("touch.fourthitem", "Item 4", "a button of the touch controls");
    public static readonly EngineText ButtonsLeftOfOne = Add("buttons.leftofone", "Left of 1", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText StateSaved = Add("shortcut.statesaved", "State saved", "a shortcut's line at the bottom of the picture");
    public static readonly EngineText StateLoaded = Add("shortcut.stateloaded", "State loaded", "a shortcut's line at the bottom of the picture");
    public static readonly EngineText StateNone = Add("shortcut.statenone", "No state saved yet", "a shortcut's line at the bottom of the picture");
    public static readonly EngineText PictureSaved = Add("shortcut.picture", "Picture saved: {0}", "a shortcut's line at the bottom of the picture");
    public static readonly EngineText PictureInProfile = Add("shortcut.picture.profile", "your profile's Screenshots folder", "a shortcut's line at the bottom of the picture");
    public static readonly EngineText PictureOnMac = Add("shortcut.picture.mac", "Pictures, Triforge folder", "a shortcut's line at the bottom of the picture");
    public static readonly EngineText PictureFailed = Add("shortcut.picture.failed", "The picture could not be saved", "a shortcut's line at the bottom of the picture");
    public static readonly EngineText ButtonsConfirm = Add("buttons.confirm", "Confirm", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsBack = Add("buttons.back", "Go back", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsNone = Add("buttons.none", "-", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsMoveWhat = Add("buttons.what.move", "Move", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsAWhat = Add("buttons.what.a", "Lift, talk, read, dash", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsBWhat = Add("buttons.what.b", "Sword", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsXWhat = Add("buttons.what.x", "Map", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsYWhat = Add("buttons.what.y", "Use the item", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsLRWhat = Add("buttons.what.lr", "Switch items (Game file option)", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsStartWhat = Add("buttons.what.start", "Item menu", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsSelectWhat = Add("buttons.what.select", "Options", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsMark = Add("buttons.mark", "Mark a bug", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsMarkHelp = Add("buttons.mark.help", "Marks this moment for a bug report while you play: one button, or several held together.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsModsHelp = Add("buttons.mods.help", "A control of the mod {0}: one button, or several held together.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsMenuWhat = Add("buttons.what.menu", "One, or more together", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsQuitWhat = Add("buttons.what.quit", "Held together", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsInMenusWhat = Add("buttons.what.inmenus", "In the menus only", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsHelp = Add("buttons.help", (Input.TouchPad.Exists ? "Choose a line, then press the new key or button. An input another button had moves to it." : "Confirm, then press the new input. An input another button had moves to it."), "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsMenuHelp = Add("buttons.menu.help", "What opens the pause menu: one button, or several held together. Escape always opens it too.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsQuitHelp = Add("buttons.quit.help", "Held while playing: saves the game, then back to the game files.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsConfirmHelp = Add("buttons.confirm.help", "What confirms in the menus. The game itself keeps its own buttons. Enter always confirms too.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsBackHelp = Add("buttons.back.help", "What goes back in the menus. The game itself keeps its own buttons. Escape always goes back too.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsPressTogether = Add("buttons.presstogether", "Press one, or hold several together, then let go. Escape cancels.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsPressSeveral = Add("buttons.pressseveral", "Hold two to four together, then let go. Escape cancels.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsWaitTogether = Add("buttons.waittogether", "Hold them…  {0}", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsNeedsMore = Add("buttons.needsmore", "{0} alone is not enough: hold another one with it.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsAloneIs = Add("buttons.aloneis", "{0} alone is the Super Nintendo {1}: hold another one with it.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsOfMenus = Add("buttons.ofmenus", "{0} already has its own work in the menus: choose another key.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText ButtonsAsInGame = Add("buttons.asingame", "In the menus, Confirm and Go back are the game's own buttons again.", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText HintColumn = Add("hints.column", "Keyboard / controller", "the buttons (options, Controls, Change buttons)");
    public static readonly EngineText HintRebind = Add("hints.rebind", "Change", "the buttons (options, Controls, Change buttons)");

    // the debug mode, asked before it is turned on
    public static readonly EngineText DebugTitle = Add("debug.title", "Debug mode", "the options: turning the debug mode on");
    public static readonly EngineText DebugText = Add("debug.text", "The debug mode is for those who make mods: it turns on their tools. The inspector opens beside the game, paused or running: the actors (chosen with the mouse, right in the game), Link, the place, every text, the graphics, the mods' data files and the network, with actions on them. The debug overlay writes over the game what it is doing, as Minecraft's F3. It changes nothing in the game itself. Made for a window of at least 1280 x 720 (720p). Turn it on?", "the options: turning the debug mode on");
    public static readonly EngineText DebugKeyInspector = Add("debug.key.inspector", "Ctrl + I", "the options: the debug mode's keys");
    public static readonly EngineText DebugKeyInspectorWhat = Add("debug.key.inspector.what", "opens and closes the inspector (mouse and keyboard)", "the options: the debug mode's keys");
    public static readonly EngineText DebugKeyOverlay = Add("debug.key.overlay", "F3", "the options: the debug mode's keys");
    public static readonly EngineText DebugKeyOverlayWhat = Add("debug.key.overlay.what", "the debug overlay on or off; F3+B: the hitboxes", "the options: the debug mode's keys");
    public static readonly EngineText DebugYes = Add("debug.yes", "Turn on", "the options: turning the debug mode on");
    public static readonly EngineText DebugNo = Add("debug.no", "Cancel", "the options: turning the debug mode on");
    public static readonly EngineText DebugSmall = Add("debug.small", "The window is {0} x {1}: the debug mode's tools need at least 1280 x 720 (720p). The window is made 1280 x 720 to turn it on.", "the options: turning the debug mode on in a small window ({0} x {1}: its size)");
    public static readonly EngineText DebugEnlarge = Add("debug.enlarge", "Enlarge and turn on", "the options: turning the debug mode on in a small window");
    public static readonly EngineText DebugTooSmall = Add("debug.toosmall", "This screen is {0} x {1}: the debug mode's tools need at least 1280 x 720 (720p), so it cannot be turned on here.", "the options: the debug mode refused on a small screen ({0} x {1}: its size)");
    public static readonly EngineText DebugOk = Add("debug.ok", "OK", "the options: the debug mode refused on a small screen");

    // the inspector (the debug mode's Ctrl+I): its tabs, buttons, actions
    public static readonly EngineText InspTitle = Add("inspector.title", "Inspector", "the inspector");
    public static readonly EngineText InspActors = Add("inspector.tab.actors", "Actors", "the inspector");
    public static readonly EngineText InspLink = Add("inspector.tab.link", "Link", "the inspector");
    public static readonly EngineText InspPlace = Add("inspector.tab.place", "Place", "the inspector");
    public static readonly EngineText InspTexts = Add("inspector.tab.texts", "Texts", "the inspector");
    public static readonly EngineText InspGraphics = Add("inspector.tab.graphics", "Graphics", "the inspector");
    public static readonly EngineText InspData = Add("inspector.tab.data", "Data", "the inspector");
    public static readonly EngineText InspNetwork = Add("inspector.tab.network", "Network", "the inspector");
    public static readonly EngineText InspRun = Add("inspector.run", "Run", "the inspector");
    public static readonly EngineText InspPause = Add("inspector.pause", "Pause", "the inspector");
    public static readonly EngineText InspStep = Add("inspector.step", "Step", "the inspector");
    public static readonly EngineText InspHitboxes = Add("inspector.hitboxes", "Hitboxes", "the inspector");
    public static readonly EngineText InspClose = Add("inspector.close", "Close", "the inspector");
    public static readonly EngineText InspRunning = Add("inspector.running", "the game runs", "the inspector");
    public static readonly EngineText InspPaused = Add("inspector.paused", "the game is paused", "the inspector");
    public static readonly EngineText InspSearch = Add("inspector.search", "Type to search", "the inspector");
    public static readonly EngineText InspNothing = Add("inspector.nothing", "Nothing here.", "the inspector");
    public static readonly EngineText InspChoose = Add("inspector.choose", "Choose a line (or an actor in the game) to see it here.", "the inspector");
    public static readonly EngineText InspHints = Add("inspector.hints", "Tab: tab | Up, Down: line | Enter: action | F5: run, pause | F10: one frame | Ctrl+H: hitboxes | Esc: close", "the inspector");
    public static readonly EngineText InspHeal = Add("inspector.action.heal", "Heal", "the inspector");
    public static readonly EngineText InspHurt = Add("inspector.action.hurt", "Hurt", "the inspector");
    public static readonly EngineText InspKill = Add("inspector.action.kill", "Kill", "the inspector");
    public static readonly EngineText InspRemove = Add("inspector.action.remove", "Remove", "the inspector");
    public static readonly EngineText InspLinkHere = Add("inspector.action.linkhere", "Link goes there", "the inspector");
    public static readonly EngineText InspBringHere = Add("inspector.action.bringhere", "Bring it to Link", "the inspector");
    public static readonly EngineText InspRefill = Add("inspector.action.refill", "Refill", "the inspector");
    public static readonly EngineText InspEmpty = Add("inspector.action.empty", "Empty", "the inspector");
    public static readonly EngineText InspMoreHearts = Add("inspector.action.moreheart", "+1 heart", "the inspector");
    public static readonly EngineText InspLessHearts = Add("inspector.action.lessheart", "-1 heart", "the inspector");
    public static readonly EngineText InspPlus100 = Add("inspector.action.plus100", "+100", "the inspector");
    public static readonly EngineText InspPlus10 = Add("inspector.action.plus10", "+10", "the inspector");
    public static readonly EngineText InspZero = Add("inspector.action.zero", "Zero", "the inspector");
    public static readonly EngineText InspGive = Add("inspector.action.give", "Level +1", "the inspector");
    public static readonly EngineText InspLower = Add("inspector.action.lower", "Level -1", "the inspector");
    public static readonly EngineText InspTake = Add("inspector.action.take", "Take", "the inspector");
    public static readonly EngineText InspKeyPlus = Add("inspector.action.keyplus", "+1 key", "the inspector");
    public static readonly EngineText InspKeyMinus = Add("inspector.action.keyminus", "-1 key", "the inspector");
    public static readonly EngineText InspBigKey = Add("inspector.action.bigkey", "Big key", "the inspector");
    public static readonly EngineText InspMap = Add("inspector.action.map", "Map", "the inspector");
    public static readonly EngineText InspCompass = Add("inspector.action.compass", "Compass", "the inspector");
    public static readonly EngineText InspShowText = Add("inspector.action.showtext", "Show in the game", "the inspector");
    public static readonly EngineText InspPrevPalette = Add("inspector.action.prevpalette", "Previous palette", "the inspector");
    public static readonly EngineText InspNextPalette = Add("inspector.action.nextpalette", "Next palette", "the inspector");
    public static readonly EngineText InspSpriteSheets = Add("inspector.sprites", "Sprite sheets", "the inspector");
    public static readonly EngineText InspSceneSheets = Add("inspector.scenery", "Scenery sheets", "the inspector");
    public static readonly EngineText InspApplyData = Add("inspector.action.applydata", "Apply every data file again", "the inspector");

    // the mods' pages and menus
    public static readonly EngineText OptionsPreview = Add("options.preview", "PREVIEW", "the options' help: the badge on an effect's picture");
    public static readonly EngineText OptionsPreviewLive = Add("options.preview.live", "LIVE", "the options' help: the badge on an effect's scene drawn live with the settings");
    public static readonly EngineText OptionsPreviewMaking = Add("options.preview.making", "Getting the preview ready...", "the options' help: an effect's scene being made");
    public static readonly EngineText ModsTitle = Add("mods.title", "Mods", "a mod's page: the title");
    public static readonly EngineText ModsMetaShort = Add("mods.meta.short", "Version {0}   •   by {1}", "a mod's page, no room for its id ({0} version, {1} author)");
    public static readonly EngineText ModsMeta = Add("mods.meta", "Version {0}   •   by {1}   •   id {2}", "a mod's page ({0} version, {1} author, {2} id)");
    public static readonly EngineText ModsRunning = Add("mods.running", "Running", "a mod's page");
    public static readonly EngineText ModsCannotRun = Add("mods.cannotrun", "Cannot run", "a mod's page");
    public static readonly EngineText ModsNoScreen = Add("mods.noscreen", "This mod has no screen of its own.", "a mod's page");
    public static readonly EngineText ModsScreens = Add("mods.screens", "Screens", "a mod's page");
    public static readonly EngineText ModsSettings = Add("mods.settings", "SETTINGS", "a mod's page: the title of its settings");
    public static readonly EngineText ModsOpenSettings = Add("mods.settings.open", "Open", "a mod's page: a settings button");
    public static readonly EngineText ModsNoSettings = Add("mods.settings.none", "No settings: this mod works as it is, there is nothing to set.", "a mod's page");
    public static readonly EngineText ModsSettingsNotRunning = Add("mods.settings.notrunning", "Its settings show once it can run.", "a mod's page: a mod that cannot run");
    public static readonly EngineText ModsAbout = Add("mods.about", "ABOUT", "a mod's page: what its package says");
    public static readonly EngineText ModsLicense = Add("mods.license", "License", "a mod's page");
    public static readonly EngineText ModsNeeds = Add("mods.needs", "Needs", "a mod's page: the mods it needs");
    public static readonly EngineText ModsNeedsNone = Add("mods.needs.none", "No other mod", "a mod's page");
    public static readonly EngineText ModsTags = Add("mods.tags", "Tags", "a mod's page");
    public static readonly EngineText ModsApi = Add("mods.api", "Modding API", "a mod's page");
    public static readonly EngineText ModsChanges = Add("mods.changes", "What changed", "a mod's page");
    public static readonly EngineText ModMenuEmpty = Add("modmenu.empty", "This menu is empty.", "a mod's menu");
    public static readonly EngineText ModMenuOk = Add("modmenu.ok", "OK", "a mod's menu: an action line");

    // the player's files: one to choose, one to keep somewhere
    public static readonly EngineText FilesHome = Add("files.home", "Home", "the player's files: their own folder");
    public static readonly EngineText FilesDownloads = Add("files.downloads", "Downloads", "the player's files: a folder");
    public static readonly EngineText FilesDesktop = Add("files.desktop", "Desktop", "the player's files: a folder");
    public static readonly EngineText FilesDocuments = Add("files.documents", "Documents", "the player's files: a folder");
    public static readonly EngineText FilesPlaces = Add("files.places", "Places", "the player's files: the list of folders to start from");
    public static readonly EngineText FilesUp = Add("files.up", "The folder above", "the player's files: a row");
    public static readonly EngineText FilesSaveHere = Add("files.savehere", "Save here", "the player's files: the row that keeps the file in this folder");
    public static readonly EngineText FilesNone = Add("files.none", "No {0} file here.", "the player's files ({0}: the kinds asked for)");
    public static readonly EngineText FilesClosed = Add("files.closed", "This folder cannot be opened.", "the player's files");
    public static readonly EngineText FilesTooBig = Add("files.toobig", "This file is too big.", "the player's files");
    public static readonly EngineText FilesNotKept = Add("files.notkept", "The file could not be written here.", "the player's files");
    public static readonly EngineText FilesReadOnly = Add("files.readonly", "Triforge can read this folder, not write in it.", "the player's files: a folder where no file can be kept");
    public static readonly EngineText FilesNoTaker = Add("files.notaker", "No mod opens this file", "a file given to the game that no mod takes: the card's title");
    public static readonly EngineText FilesUnread = Add("files.unread", "This file could not be read", "a file given to the game: the card's title");
    public static readonly EngineText FilesNoneWithFolder = Add("files.nonewithfolder", "No {0} file here. Open the folder that holds the files: it can be chosen too.", "the player's files ({0}: the kinds asked for)");
    public static readonly EngineText FilesTakeFolder = Add("files.takefolder", "Use this folder", "the player's files: the row that chooses the folder open");
    public static readonly EngineText FilesCount = Add("files.count", "{0} files", "the player's files: beside Use this folder ({0}: how many files it holds)");
    public static readonly EngineText FilesAFile = Add("files.afile", "A file ({0})", "a phone: what to choose, a file or a folder ({0}: the kinds of files)");
    public static readonly EngineText FilesAFolder = Add("files.afolder", "A folder", "a phone: what to choose, a file or a folder");
    public static readonly EngineText FilesNoRoom = Add("files.noroom", "There is not enough room on this device: it needs {0}.", "a file being unpacked ({0}: a size)");
    public static readonly EngineText FilesLocked = Add("files.locked", "This file has a password. Unpack it yourself, then choose its folder.", "a file being unpacked");
    public static readonly EngineText FilesInParts = Add("files.inparts", "This file is one part of several. Unpack them yourself, then choose the folder.", "a file being unpacked");
    public static readonly EngineText FilesDamaged = Add("files.damaged", "This file cannot be unpacked: it is damaged, or of another kind.", "a file being unpacked");
    public static readonly EngineText FilesNotUnpacked = Add("files.notunpacked", "It could not be unpacked: {0}", "a file being unpacked ({0}: what the system says)");
    public static readonly EngineText HintAbove = Add("hints.above", "Folder above", "the keys' help");
    public static readonly EngineText HintPlaces = Add("hints.places", "Places", "the keys' help");

    // a game file saved with other mods
    public static readonly EngineText SaveModsTitle = Add("savemods.title", "Game file {0}: other mods", "a game file saved with other mods ({0}: the file)");
    public static readonly EngineText SaveModsIntro = Add("savemods.intro", "This game file was saved with other mods than the ones installed now.", "a game file saved with other mods");
    public static readonly EngineText SaveModsMissing = Add("savemods.missing", "Missing mods ({0})", "a game file saved with other mods ({0}: how many)");
    public static readonly EngineText SaveModsMissingHelp = Add("savemods.missing.help", "What they keep for this file is not lost: it stays saved and comes back as soon as they are installed again. Until then what they add is not in the game: their items are not in the inventory, their places and characters are not there, their rules do not apply. If Link was in one of their worlds, he starts from the game's own places.", "a game file saved with other mods");
    public static readonly EngineText SaveModsMissingSave = Add("savemods.missing.save", "Saving the file without them keeps their data as it is, and writes this list again without them.", "a game file saved with other mods");
    public static readonly EngineText SaveModsChanged = Add("savemods.changed", "Other versions ({0})", "a game file saved with other mods ({0}: how many)");
    public static readonly EngineText SaveModsChangedHelp = Add("savemods.changed.help", "Each mod reads its data of this file again with its new version; most work on as before, a mod much changed may have reset some of what it kept.", "a game file saved with other mods");
    public static readonly EngineText SaveModsAdded = Add("savemods.added", "Installed since ({0})", "a game file saved with other mods ({0}: how many)");
    public static readonly EngineText SaveModsAddedHelp = Add("savemods.added.help", "They start with this file as with a new one.", "a game file saved with other mods");
    public static readonly EngineText SaveModsMod = Add("savemods.mod", "•  {0}  ({1}, version {2})", "a game file saved with other mods: a mod ({0} name, {1} id, {2} version)");
    public static readonly EngineText SaveModsChangedMod = Add("savemods.changedmod", "•  {0}  ({1}): saved with {2}, installed {3}", "a game file saved with other mods: a mod in another version ({0} name, {1} id, {2} saved, {3} installed)");
    public static readonly EngineText SaveModsPlay = Add("savemods.play", "Play anyway", "a game file saved with other mods");
    public static readonly EngineText SaveModsBack = Add("savemods.back", "Back", "a game file saved with other mods");

    // the pictures the engine draws in the game's own style
    public static readonly EngineText DungeonMapKeys = Add("dungeonmap.keys", "KEYS {0}", "a mod's dungeon map ({0}: how many)");
    public static readonly EngineText DungeonMapBigKey = Add("dungeonmap.bigkey", "BIG KEY", "a mod's dungeon map");
    public static readonly EngineText DungeonMapMap = Add("dungeonmap.map", "MAP", "a mod's dungeon map");
    public static readonly EngineText DungeonMapCompass = Add("dungeonmap.compass", "COMPASS", "a mod's dungeon map");
    public static readonly EngineText DungeonMapFloor = Add("dungeonmap.floor", "{0}F", "a mod's dungeon map: a floor above ground ({0}: 1, 2...)");
    public static readonly EngineText DungeonMapBasement = Add("dungeonmap.basement", "B{0}", "a mod's dungeon map: a floor under ground ({0}: 1, 2...)");
    public static readonly EngineText ItemPagesL = Add("items.pages.l", "L", "the item menu's pages: the button to the page before");
    public static readonly EngineText ItemPagesR = Add("items.pages.r", "R", "the item menu's pages: the button to the next page");
    public static readonly EngineText SpawnHouse = Add("spawn.house", "Link's house", "the four-place start menu (Story.SpawnMenuNames left null)");
    public static readonly EngineText SpawnSanctuary = Add("spawn.sanctuary", "Sanctuary", "the four-place start menu (Story.SpawnMenuNames left null)");
    public static readonly EngineText SpawnMountain = Add("spawn.mountain", "Mountain cave", "the four-place start menu (Story.SpawnMenuNames left null)");

    // the loading screen
    public static readonly EngineText LoadingAuthor = Add("loading.author", "by Lejiww", "the loading screen");
    public static readonly EngineText LoadingSign = Add("loading.sign", "LEJIWW  •  TRIFORGE", "the loading screen");
    public static readonly EngineText LoadingModsTitle = Add("loading.modstitle", "Mods", "the loading screen");
    public static readonly EngineText LoadingNoMods = Add("loading.nomods", "No mods: the original game", "the loading screen");
    public static readonly EngineText LoadingCount = Add("loading.count", "{0} / {1} mods {2}", "the loading screen ({0} ready, {1} in all, {2} how far)");
    public static readonly EngineText LoadingInitialized = Add("loading.count.initialized", "initialized", "the loading screen: how far the mods are");
    public static readonly EngineText LoadingContent = Add("loading.count.content", "with their content", "the loading screen: how far the mods are");
    public static readonly EngineText LoadingFinished = Add("loading.count.finished", "finished", "the loading screen: how far the mods are");
    public static readonly EngineText LoadingReady = Add("loading.count.ready", "ready", "the loading screen: how far the mods are");
    public static readonly EngineText LoadingCouldNotLoad = Add("loading.couldnotload", "  •  {0} could not load", "the loading screen ({0}: how many)");
    public static readonly EngineText LoadingErrorCount = Add("loading.errors.one", "  •  {0} error", "the loading screen ({0}: 1)");
    public static readonly EngineText LoadingErrorsCount = Add("loading.errors.many", "  •  {0} errors", "the loading screen ({0}: how many)");
    public static readonly EngineText LoadingWarningCount = Add("loading.warnings.one", "  •  {0} warning", "the loading screen ({0}: 1)");
    public static readonly EngineText LoadingWarningsCount = Add("loading.warnings.many", "  •  {0} warnings", "the loading screen ({0}: how many)");
    public static readonly EngineText LoadingModError = Add("loading.mod.error.one", "  ({0} error)", "the loading screen, a mod's line ({0}: 1)");
    public static readonly EngineText LoadingModErrors = Add("loading.mod.error.many", "  ({0} errors)", "the loading screen, a mod's line ({0}: how many)");
    public static readonly EngineText LoadingModWarning = Add("loading.mod.warning.one", "  ({0} warning)", "the loading screen, a mod's line ({0}: 1)");
    public static readonly EngineText LoadingModWarnings = Add("loading.mod.warning.many", "  ({0} warnings)", "the loading screen, a mod's line ({0}: how many)");
    public static readonly EngineText LoadingStartingIn = Add("loading.startingin", "  •  starting in {0:0.0} s", "the loading screen ({0}: seconds)");
    public static readonly EngineText LoadingApi = Add("loading.api", "Modding API {0}", "the loading screen ({0}: the version)");
    public static readonly EngineText LoadingProblems = Add("loading.problems", "Some mods had problems", "the loading screen");
    public static readonly EngineText LoadingMore = Add("loading.more", "+ {0} more in the log ({1})", "the loading screen ({0}: how many, {1}: the log's file)");
    public static readonly EngineText LoadingPrompt = Add("loading.prompt", "Enter / A: continue without them      L / Y: open the log      Esc: quit", "the loading screen");
    public static readonly EngineText LoadingPromptPhone = Add("loading.prompt.phone", "A: continue without them      Select: quit", "the loading screen, on a phone");
    public static readonly EngineText LoadingDone = Add("loading.phase.done", "Done", "the loading screen: the step");
    public static readonly EngineText LoadingDoneErrors = Add("loading.phase.doneerrors", "Done, with errors", "the loading screen: the step");
    public static readonly EngineText LoadingDoneFailedOne = Add("loading.phase.donefailed.one", "Done: {0} mod could not load", "the loading screen: the step ({0}: 1)");
    public static readonly EngineText LoadingDoneFailedMany = Add("loading.phase.donefailed.many", "Done: {0} mods could not load", "the loading screen: the step ({0}: how many)");

    // the loading's steps and each mod's (the loader's words, shown through these)
    private static readonly EngineText[] kLoadingWords =
    {
        Add("loading.phase.starting", "Starting", "the loading screen: the step"),
        Add("loading.phase.building", "Building the mods", "the loading screen: the step (mods being made, built first)"),
        Add("loading.phase.looking", "Looking for mods", "the loading screen: the step"),
        Add("loading.phase.checking", "Checking mods", "the loading screen: the step"),
        Add("loading.phase.initializing", "Initializing mods", "the loading screen: the step"),
        Add("loading.phase.content", "Loading mods' content", "the loading screen: the step"),
        Add("loading.phase.finishing", "Finishing", "the loading screen: the step, and a mod's"),
        Add("loading.step.waiting", "Waiting", "the loading screen: a mod's step"),
        Add("loading.step.initializing", "Initializing", "the loading screen: a mod's step"),
        Add("loading.step.initialized", "Initialized", "the loading screen: a mod's step"),
        Add("loading.step.content", "Loading content", "the loading screen: a mod's step"),
        Add("loading.step.contentloaded", "Content loaded", "the loading screen: a mod's step"),
        Add("loading.step.finished", "Finished", "the loading screen: a mod's step"),
        Add("loading.step.ready", "Ready", "the loading screen: a mod's step"),
    };

    /// <summary>One of the loader's words (a step) as shown; any other text (a mod's own step, a problem) as it is.</summary>
    public static string LoadingWord(string english)
    {
        foreach (var t in kLoadingWords)
            if (t.Original == english)
                return t.Text;
        return english;
    }
}
