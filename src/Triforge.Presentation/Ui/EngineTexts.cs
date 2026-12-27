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
/// key, the text it was made with, the text shown now (a mod may change it). A text with {0}, {1}... has parts filled
/// in when shown (<see cref="Format"/>).
/// </summary>
public sealed class EngineText : IText
{
    private string _set;

    internal EngineText(string key, string original, string where)
    {
        Key = key;
        Original = original ?? "";
        Where = where;
    }

    /// <summary>Its name, by screen and use ("pause.continue", "options.VIDEO.Filter.label", "hints.back").</summary>
    public string Key { get; }

    /// <summary>Its <see cref="Key"/>.</summary>
    public string Name => Key;

    /// <summary>Where it shows, in words.</summary>
    public string Where { get; }

    /// <summary>The text it was made with.</summary>
    public string Original { get; }

    /// <summary>The text shown now; set it to show another (null: the original back).</summary>
    public string Text
    {
        get => _set ?? Original;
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

    static EngineTexts() { }   // every declared text made at the first use of the class

    private static EngineText Add(string key, string original, string where)
    {
        var t = new EngineText(key, original, where);
        s_byKey[key] = t;
        s_all.Add(t);
        return t;
    }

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
    public static string Help(Setting s)
    {
        if (IsReset(s))
            return (s.Tab == "VIDEO" ? OptionsResetHelpVideo : OptionsResetHelp).Text;
        string help = s.ChoiceHelp != null
            ? Of($"{Base(s)}.choicehelp.{s.Current}", s.ChoiceHelp[s.Current], Where(s)).Text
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
        foreach (var tab in GameSettings.Tabs)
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
    public static readonly EngineText AchEarnedOn = Add("ach.earnedon", "Earned {0}", "the achievements: one unlocked ({0}: the day)");

    // the color picker (the options' Hair color)
    public static readonly EngineText HintShade = Add("hints.shade", "Shade", "the color picker's keys");
    public static readonly EngineText HintHue = Add("hints.hue", "Hue", "the color picker's keys");
    public static readonly EngineText HintReady = Add("hints.ready", "Ready colors", "the color picker's keys");
    public static readonly EngineText ColorKeep = Add("color.keep", "OK", "the color picker's buttons");
    public static readonly EngineText ColorOriginal = Add("color.original", "Original", "the color picker's buttons");
    public static readonly EngineText ColorCancel = Add("color.cancel", "Cancel", "the color picker's buttons");
    public static readonly EngineText HairTitle = Add("hair.title", "Link's hair", "the hair color picker's title");
    public static readonly EngineText HairHelp = Add("hair.help", "Only the colors the Super Nintendo can show.", "the hair color picker");
    public static readonly EngineText HairOtherLook = Add("hair.otherlook", "Link's graphics in use have their own colors: his hair keeps them.", "the hair color picker");

    // the pause menu
    public static readonly EngineText PauseContinue = Add("pause.continue", "Continue", "the pause menu");
    public static readonly EngineText PauseOptions = Add("pause.options", "Options", "the pause menu");
    public static readonly EngineText PauseSave = Add("pause.save", "Save", "the pause menu");
    public static readonly EngineText PauseReset = Add("pause.reset", "Return to title screen", "the pause menu");
    public static readonly EngineText PauseQuit = Add("pause.quit", OperatingSystem.IsAndroid() ? "Quit to the launcher" : OperatingSystem.IsLinux() ? "Quit the game" : "Quit to desktop", "the pause menu");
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
    public static readonly EngineText PauseAskQuit = Add("pause.askquit", OperatingSystem.IsAndroid() ? "Quit to the launcher?" : OperatingSystem.IsLinux() ? "Quit the game?" : "Quit to desktop?", "the pause menu's question");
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
    public static readonly EngineText SpeedFast = Add("speed.fast", "Fast", "the speed test: the picture quality tried");
    public static readonly EngineText SpeedBalanced = Add("speed.balanced", "Balanced", "the speed test: the picture quality tried");
    public static readonly EngineText SpeedBeautiful = Add("speed.beautiful", "Beautiful", "the speed test: the picture quality tried");
    public static readonly EngineText SpeedWide = Add("speed.wide", "Beautiful, 21:9", "the speed test: the picture quality tried");
    public static readonly EngineText SpeedGood = Add("speed.good", "Full speed", "the speed test: a result");
    public static readonly EngineText SpeedFair = Add("speed.fair", "Playable, with slowdowns", "the speed test: a result");
    public static readonly EngineText SpeedPoor = Add("speed.poor", "Too slow", "the speed test: a result");
    public static readonly EngineText SpeedLine = Add("speed.line", "{0}: {1} of 60 pictures a second at worst, {2} long pauses", "the speed test: a result ({0}: in a word, {1}: pictures a second, {2}: how many long pauses)");
    public static readonly EngineText SpeedCopy = Add("speed.copy", "Copy the details", "the speed test's results: a button");
    public static readonly EngineText SpeedCopied = Add("speed.copied", "The details are copied: paste them where you want.", "the speed test's results");
    public static readonly EngineText SpeedDone = Add("speed.done", "Done", "the speed test's results: a button");
    public static readonly EngineText PauseBand = Add("pause.band", "PAUSE", "the band over the game while a screen pauses it");

    // the options
    public static readonly EngineText OptionsTitle = Add("options.title", "Options", "the options' title");
    public static readonly EngineText OptionsOn = Add("options.on", "On", "the options' switches");
    public static readonly EngineText OptionsOff = Add("options.off", "Off", "the options' switches");
    public static readonly EngineText OptionsRestart = Add("options.restart", "restart", "the options: a setting waiting for the next start");
    public static readonly EngineText OptionsAtOnce = Add("options.atonce", "Applies at once.", "the options' help");
    public static readonly EngineText OptionsNextStart = Add("options.nextstart", "Applies the next time the game starts.", "the options' help");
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

    public static readonly EngineText TouchLayoutTitle = Add("touch.layout.title", "Move the buttons", "the touch screen's buttons moved (options, Touch)");
    public static readonly EngineText TouchLayoutText = Add("touch.layout.text", "Drag each group where your thumbs want it.", "the touch screen's buttons moved (options, Touch)");
    public static readonly EngineText TouchLayoutReset = Add("touch.layout.reset", "Reset", "the touch screen's buttons moved (options, Touch)");
    public static readonly EngineText TouchLayoutDone = Add("touch.layout.done", "Done", "the touch screen's buttons moved (options, Touch)");

    // the picture's presets, a few words under each name (PicturePreset's order)
    public static readonly EngineText[] PresetWords =
    {
        Add("options.preset.fast", "As on the console", "the options, Video: the picture's presets"),
        Add("options.preset.balanced", "Light HD effects", "the options, Video: the picture's presets"),
        Add("options.preset.beautiful", "Every HD effect", "the options, Video: the picture's presets"),
        Add("options.preset.custom", "Your own choices", "the options, Video: the picture's presets"),
    };
    public static readonly EngineText PanelItems = Add("panel.items", "Items", "the panel beside the game (a second screen, a phone held upright): its page of items");
    public static readonly EngineText PanelMap = Add("panel.map", "Map", "the panel beside the game: its page of the map");
    public static readonly EngineText PanelMenus = Add("panel.menus", "Menus", "the panel beside the game: its page of the mods' menus, while none is chosen");
    public static readonly EngineText PanelChoose = Add("panel.choose", "Which menu to show here?", "the panel beside the game: the list of the mods' menus");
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
    public static readonly EngineText HudNotifications = Add("hud.notifications", "Messages of what is found", "a piece of the HUD, its name: the mods' cards at the right (options, Video, Move the HUD)");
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
    public static readonly EngineText FilesNoTaker = Add("files.notaker", "No mod opens this file", "a file given to the game that no mod takes: the card's title");
    public static readonly EngineText FilesUnread = Add("files.unread", "This file could not be read", "a file given to the game: the card's title");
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
