using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Api;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void StoryArtTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            log("PASS " + name);
        }
        void Settle() => Pump(Task.Delay(180));
        var original = GameDataFile.Unpack(new GameDataFile(assets).Get("kSprGfx"));
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle();
            win.ShowCategory("People"); Settle();
            Pump(win.ChooseSprite(win.SpritesModel.All.Single(s => s.Id == 0x73))); Settle();
            void Click(string name)
            {
                var b = win.GetVisualDescendants().OfType<Button>().Single(b => b.Name == name);
                b.BringIntoView(); Settle();
                var pos = b.TranslatePoint(new Point(b.Bounds.Width/2,b.Bounds.Height/2),win).Value;
                win.MouseDown(pos,MouseButton.Left); win.MouseUp(pos,MouseButton.Left); Settle();
            }
            foreach (bool uncle in new[]{true,false})
            {
                string role = uncle ? "Uncle" : "Priest";
                int id = uncle ? 81 : 71, other = uncle ? 71 : 81;
                Click("Art" + role);
                var frames = win.FramesShown;
                Check(frames.Count >= 5 && frames.All(f => f.Pieces.All(piece => f.BlockSheets[piece.Char >> 6] == id)),role + " isolated frames");
                Snap(win,Path.Combine(folder,role+".png"));
                var before = w.Sheets.Sprites[id].Indexes.ToArray();
                var untouched = w.Sheets.Sprites[other].Indexes.ToArray();
                var f = frames.First();
                int n = Array.FindIndex(win.TestFrameDrawn(f), c => c != 0);
                var pt = new PixelPoint(n%f.Width,n/f.Width);
                var src = f.Source(pt.X,pt.Y).Value;
                int at = src.SheetY * 128 + src.SheetX;
                Click("PaintSprite");
                var studio = win.StudioShown;
                studio.TestTool(0);studio.TestColour(before[at] == 2 ? 3 : 2);
                studio.Canvas.TestPress(pt);studio.Canvas.TestRelease();Settle();
                Pump(studio.TestFinish(true));Settle();win.Checkpoint();
                Check(w.Sheets.Sprites[id].Indexes[at] != before[at] && w.Sheets.Sprites[other].Indexes.SequenceEqual(untouched),role+" stroke isolated");
                Pump(win.TestFrameUndo());Settle();
                Check(w.Sheets.Sprites[id].Indexes.SequenceEqual(before),role+" undo");
                Pump(win.TestFrameRedo());Settle();
                Check(w.Sheets.Sprites[id].Indexes[at] != before[at] && w.Sheets.Sprites[other].Indexes.SequenceEqual(untouched),role+" redo isolated");
            }
            win.Accept();
        };
        Pump(w.EditDatabase());w.TestDatabaseWindow=null;
        Check(w.Save(),"Save isolated edits");
        var reopened = GameDataFile.Unpack(new GameDataFile(assets).Get("kSprGfx"));
        foreach (int id in new[]{71,81})
            Check(!original[id].SequenceEqual(reopened[id]) && Decomp(reopened[id],w.Sheets.Sprites[id]).SequenceEqual(w.Sheets.Sprites[id].Raw),"Reopen sheet "+id);
        Check(Enumerable.Range(0, original.Count).Where(i=>i!=71 && i!=81).All(i=>original[i].SequenceEqual(reopened[i])),"All other sheets identical");
    }
}
