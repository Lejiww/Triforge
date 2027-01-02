using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EditorGuideTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("Editor guide: " + label);
            log($"PASS Editor guide {++count:00}: {label}");
        }
        void Settle() => Pump(Task.Delay(90));
        T Find<T>(string name) where T : Control => w.GuideWindow.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);
        string Title() => Find<TextBlock>("GuideTitle")?.Text;
        void Open() { w.TestKey(Avalonia.Input.Key.F1, KeyModifiers.Control); Settle(); }
        void Search(string text) { Find<TextBox>("GuideSearch").Text = text; Settle(); }
        void Press(string name) { Find<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        string book = w.BookModel.ToJson();
        try
        {
            Pump(w.EnterMapEvents()); Settle(); Open();
            Check(w.GuideWindow?.IsVisible == true && Title() == "Make your first map event", "Ctrl+F1 opens help for the active map-event workflow");
            var document = w.GuideDocument();
            string[] sections = ["Start", "Tiles", "Terrain", "Buildings", "Generate", "World", "Dungeons", "Events", "Story", "Enemies", "Attacks", "Art", "Database", "Testing", "Troubleshooting", "Save and share", "Command reference"];
            Check(sections.All(s => document.Contains("\n## " + s + "\n")) && !document.Contains("\n## Story overview\n"), "normal guide covers every authoring chapter without exposing the deferred Story workflow");
            var commands = EventCommands.All.Where(c => !c.SceneOnly && EventCommands.Groups.Contains(c.Group)).ToArray();
            var reference = document.Split("\n## Command reference\n")[1];
            int commandTopics = reference.Split("\n### ").Length - 1;
            Check(commandTopics == commands.Length && commands.All(c => reference.Contains("\n### " + c.Name + "\n")), "command reference covers every selectable command exactly once");
            File.WriteAllText(Path.Combine(folder, "EditorGuide.md"), document);
            log($"Guide coverage: {document.Split("\n### ").Length - 1} topics, {sections.Length} chapters, {commandTopics} commands.");

            Search("edge of a panel");
            Check(Title() == "Arrange your workspace", "existing terrain/workspace help remains discoverable by full-text search");
            Search("xyzdoesnotexist");
            Check(Title() == null && Find<TextBlock>("GuideResults").Text == "0 matching topics", "empty search clears the previous page and reports no results");
            Search("Import an enemy sprite sheet");
            Check(Title() == "Import an enemy sprite sheet", "exact topic search selects the recipe even when other pages mention it");
            Snap(w.GuideWindow, Path.Combine(folder, "guide-sprite-sheet.png"));
            string[] recipes = ["Make a treasure chest that opens once", "Track progress across maps", "Keep the way an enemy moves", "Aim at Link, or ahead of him", "Test an event draft without saving it first", "Size, colors or custom art do not match in game"];
            foreach (string recipe in recipes)
            {
                Search(recipe);
                Check(Title() == recipe, "recipe is reachable: " + recipe);
            }
            Search("Conditional branch");
            Check(Title() == "Conditional branch" && w.GuideWindow.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.StartsWith("Choose Condition first:") == true), "conditional reference explains the real controls instead of internal A/B/C fields");
            Search("Understand original colors and shared palettes");
            Snap(w.GuideWindow, Path.Combine(folder, "guide-original-colors.png"));
            w.GuideWindow.Width = 640; w.GuideWindow.Height = 480; Settle();
            var title = Find<TextBlock>("GuideTitle");
            var corner = title.TranslatePoint(new Avalonia.Point(title.Bounds.Width, 0), w.GuideWindow);
            Check(title.Bounds.Width > 180 && corner?.X <= w.GuideWindow.ClientSize.Width, "long topics wrap within the reading pane at the minimum width");
            Snap(w.GuideWindow, Path.Combine(folder, "guide-compact.png"));
            w.GuideWindow.Width = 1000; w.GuideWindow.Height = 760; Settle();
            bool databaseOpened = false;
            w.TestDatabaseWindow = win => { databaseOpened = true; win.Accept(); };
            Press("GuideOpenDatabase"); Settle();
            Check(databaseOpened && w.GuideWindow == null, "art guide opens the existing Database and closes its guide window");
            w.TestDatabaseWindow = null;
            Open(); Search("Track progress across maps"); Press("GuideCampaignGlobals");
            Check(w.CampaignShown && w.GuideWindow == null, "campaign guide opens the global-state index");
            Open();
            Check(Title() == "Build your story on the map", "reopened guide follows Campaign context");
            Press("GuideMapEvents"); Pump(w.CampaignAction); Settle();
            Check(!w.CampaignShown && w.GuideWindow == null, "guide returns directly to map-event authoring");
            Open(); Find<TextBox>("GuideSearch").Text = ""; Settle();
            Check(Find<TextBlock>("GuideResults").Text.EndsWith("topics · Ctrl+F to search"), "clearing search restores all chapters and the topic count");
            Check(w.BookModel.ToJson() == book, "reading and following guide links preserves authored events and campaign data");
        }
        finally
        {
            w.TestDatabaseWindow = null;
            w.GuideWindow?.Close();
        }
    }
}
