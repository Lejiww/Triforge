using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    /// <summary>--tilesfrom: tiles of other game areas on a project's map, each with its own area's picture.</summary>
    private static void TilesFromTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        int passed = 0;
        void Check(string name, bool ok, string more = "")
        {
            log($"tiles from: {(ok ? "OK" : "FAILED")} {name}{(more.Length > 0 ? $" ({more})" : "")}");
            if (ok) passed++;
        }
        void Settle() => Pump(Task.Delay(500));
        const int kakariko = 0x18, castle = 0x1b, pyramid = 0x5b;
        var vane = new PixelRect(29, 21, 4, 6);   // Kakariko's weathervane
        var drawn = GameEngine.Run(() => (Vane: Game.World.Overworld.GameAreaMap((AreaId)kakariko), Same: Game.Graphics.LooksSame(kakariko, kakariko, 0x100)));
        Pump(drawn);
        uint[] Of(int area, int tile) { var t = GameEngine.Run(() => Game.Graphics.TilePixels((AreaId)area, tile, false)); Pump(t); return t.Result; }

        var field = FindNode(w, MapKind.Field, 1);
        w.Select(field); Pump(w.Open(field)); Settle();
        w.SetLayer(EditLayer.Lower);
        var m = w.World.Map(1);
        int look = m.Look, ground = w.OpenTiles[0, 0];
        Check("the palette opens on the map's own look", w.TestTilesFrom == look && w.SourceReady);

        // the palette of the castle: its tiles, the map unchanged
        var before = (int[,])w.OpenTiles.Clone();
        w.ShowTilesFrom(castle); Settle();
        Check("another area's tiles in the palette, the map as it was", w.SourceReady && w.World.Map(1).Look == look && Same(before, w.OpenTiles));
        var ids = Enumerable.Range(0, w.SectionCount).SelectMany(i => w.SectionIds(i)).Where(t => t >= 0).Distinct().ToList();
        var kept = ids.Where(t => t >= BookMap.KeptBase).ToList();
        Check("they have a number of their own", kept.Count > 0 && kept.All(t => BookMap.KeptLook(t) == castle), $"{kept.Count} of {ids.Count}");
        Check("each with the castle's picture", kept.Take(40).All(t => w.OpenPicture.TilePictures[t].SequenceEqual(Of(castle, BookMap.GameTile(t)))));
        Check("but the plain grass, the map's own", ids.Count(t => t < BookMap.OwnBase) == 1 && Of(castle, ids.Find(t => t < BookMap.OwnBase)).SequenceEqual(Of(look, ground)), ground.ToString("x"));

        // painted: walls of the castle in a row
        int wall = kept.First(t => w.TilesModel.Types(t).All(b => b == 1));
        w.SetTool(PaintTool.Pencil); w.TestSetBrush(new[,] { { wall } });
        w.MapGrid.TestPress(new(3, 3), false); w.MapGrid.TestDrag(new(10, 3)); w.MapGrid.TestRelease(new(10, 3)); Settle();
        Check("painted with the pencil", w.OpenTiles[3, 3] == wall && w.OpenTiles[3, 10] == wall);
        Check("what Link meets there: the game's tile", w.TestTypesAt(3, 3) == 1);

        // the weathervane copied in Kakariko, pasted here
        var village = FindNode(w, MapKind.Area, kakariko);
        w.Select(village); Pump(w.Open(village)); Settle();
        w.SetLayer(EditLayer.Lower);
        w.TestChooseTiles(vane);
        Check("copied in Kakariko", w.CopySelection());
        w.Select(field); Pump(w.Open(field)); Settle();
        Check("the map opened again shows the palette it had", w.TestTilesFrom == castle);
        Pump(w.Paste(new PixelPoint(12, 8))); Settle();
        var here = w.OpenTiles;
        var want = drawn.Result.Vane;
        Check("pasted: the same tiles, the village's pictures", Enumerable.Range(0, vane.Height).All(y => Enumerable.Range(0, vane.Width).All(x =>
            BookMap.GameTile(here[8 + y, 12 + x]) == want[vane.Y + y, vane.X + x] && w.OpenPicture.TilePictures[here[8 + y, 12 + x]].SequenceEqual(Of(kakariko, want[vane.Y + y, vane.X + x])))));
        w.FitMap(); Settle();
        Snap(w, Path.Combine(folder, "tilesfrom-1-map.png"));

        // undo, redo
        var both = (int[,])w.OpenTiles.Clone();
        Pump(w.UndoStep(true)); Settle();
        Check("undone: the ground again", w.OpenTiles[8, 12] == ground && w.OpenTiles[3, 3] == wall);
        Pump(w.UndoStep(false)); Settle();
        Check("done again", Same(both, w.OpenTiles));

        // the upper layer too
        w.SetLayer(EditLayer.Upper); Settle();
        w.SetTool(PaintTool.Pencil); w.TestSetBrush(new[,] { { wall } });
        w.MapGrid.TestPress(new(20, 20), false); w.MapGrid.TestRelease(new(20, 20)); Settle();
        w.SetLayer(EditLayer.Lower);

        // saved, read again
        Check("saved", w.Save());
        var saved = WorldBook.Beside(assets).Map(1);
        Check("the project's file: the looks beside the game's tiles", saved.Looks != null && saved.GetTiles().SequenceEqual(both.Cast<int>())
            && BookUpper.Decode(saved.Upper, saved.Width * saved.Height)[20 * saved.Width + 20] == wall);
        w.TestSharePath = Path.Combine(folder, "Mixed.tfmap");
        Pump(w.TestExportMap());
        var alone = MainWindow.ReadShared(w.TestSharePath);
        w.TestSharePath = null;
        Check("the map's own file has them", alone?.Map?.Looks == saved.Looks);
        int maps = w.World.Maps.Count;
        Pump(w.Import(alone, MainWindow.ImportTo.New)); Settle();
        Check("imported as a new map: the same pictures", w.World.Maps.Count == maps + 1 && Same(both, w.OpenTiles));
        Pump(w.UndoStep(true)); Settle();

        // the whole map given another look, twice: its ground follows, what was taken elsewhere stays
        w.Select(field); Pump(w.Open(field)); Settle();
        void Look(int area) { var f = w.World.Map(1); w.ChangeField(1, f.Name, f.Folder, f.Width, f.Height, area, f.Music, f.Weather); Settle(); }
        bool AsTaken() => w.OpenTiles[3, 3] == wall && w.OpenPicture.TilePictures[wall].SequenceEqual(Of(castle, BookMap.GameTile(wall)))
            && Enumerable.Range(3, 2).All(y => Enumerable.Range(2, 2).All(x => w.OpenTiles[8 + y, 12 + x] == BookMap.Keep(kakariko, want[vane.Y + y, vane.X + x])));
        Look(castle);
        Check("given the castle's look: its walls and the weathervane as they were", w.TestTilesFrom == castle && AsTaken());
        Look(pyramid);
        w.FitMap(); Settle();
        Snap(w, Path.Combine(folder, "tilesfrom-2-dark.png"));
        Check("then the Dark World's: the same", w.OpenTiles[0, 0] == ground && !w.OpenPicture.TilePictures[ground].SequenceEqual(Of(look, ground)) && AsTaken());
        Pump(w.UndoStep(true)); Settle(); Pump(w.UndoStep(true)); Settle();
        Check("both undone", w.World.Map(1).Look == look && Same(both, w.OpenTiles));

        // onto a game area: plain tiles, as it only has the game's
        w.TestChooseTiles(new PixelRect(12, 8, 4, 6)); w.CopySelection();
        w.Select(village); Pump(w.Open(village)); Settle();
        w.SetLayer(EditLayer.Lower);
        Pump(w.Paste(new PixelPoint(2, 40))); Settle();
        Check("pasted on a game area: the game's tiles", Enumerable.Range(0, 6).All(y => Enumerable.Range(0, 4).All(x => w.OpenTiles[40 + y, 2 + x] == BookMap.GameTile(both[8 + y, 12 + x]))));
        Pump(w.UndoStep(true)); Settle();

        // some water of the Dark World moves on the map
        w.Select(field); Pump(w.Open(field)); Settle();
        int water = Enumerable.Range(0, w.TilesModel.GameCount).First(t => w.TilesModel.Types(t).All(b => b == 8) && GameEngine.Animated(t));
        int dark = BookMap.Keep(pyramid, water);
        w.SetTool(PaintTool.Rectangle); w.TestSetBrush(new[,] { { dark } });
        w.MapGrid.TestPress(new(3, 14), false); w.MapGrid.TestDrag(new(9, 18)); w.MapGrid.TestRelease(new(9, 18)); Settle();
        Check("water taken from the Dark World moves", w.OpenTiles[15, 5] == dark && w.AnimatedCells() >= 35 && w.OpenPicture.AnimTiles[dark].Any(f => !f.SequenceEqual(w.OpenPicture.TilePictures[dark])));
        w.FitMap(); Settle();
        Snap(w, Path.Combine(folder, "tilesfrom-3-water.png"));
        Check("saved again", w.Save());

        // a game area takes them too, on a tab of its own
        w.Select(village); Pump(w.Open(village)); Settle();
        w.SetLayer(EditLayer.Lower);
        w.AddArea(castle); Settle();
        Check("a game area: the castle's tiles on a tab", w.TestTab == "area:27" && w.SourceReady && w.TestTabs.Contains("area:27"), string.Join(" ", w.TestTabs));
        w.SetTool(PaintTool.Pencil); w.TestSetBrush(new[,] { { wall } });
        w.MapGrid.TestPress(new(2, 40), false); w.MapGrid.TestRelease(new(2, 40)); Settle();
        Check("painted there, and saved with its look", w.OpenTiles[40, 2] == wall && w.Save() && WorldBook.Beside(assets) is { } file && file.AreaLook(kakariko) != null && file.AreaPalettes?[kakariko].Contains(castle) == true);
        log($"tiles from: {passed} OK");

        bool Same(int[,] a, int[,] b) => a.Length == b.Length && a.Cast<int>().SequenceEqual(b.Cast<int>());
    }
}
