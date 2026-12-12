using Triforge.Editor.Engine;
using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The world map (X), from the menu (the plan's phase 4): its marks for each step of the story and its places' names,
/// in their window; kept in the database (world.mapMarks, world.mapNames: null while they are the game's), one step.
/// </summary>
public sealed partial class MainWindow
{
    private WorldMapPictures _worldMap;

    /// <summary>A test sees the window instead of it being shown (null: shown).</summary>
    internal Action<WorldMapWindow> TestWorldMapWindow;

    private static int[][][] GameMapMarks() => Triforge.ZeldaGame.Messaging.GameMapMarks();
    private static List<(int, int, int, string)> GameMapNames() =>
        Enumerable.Range(0, 2).SelectMany(w => Triforge.Presentation.Hd.MapPlaceNames.Game[w].Select(n => (w, n.X, n.Y, n.Name))).ToList();

    public async Task EditWorldMap()
    {
        _sprites ??= await GameSprites.Load(_data.DataPath);
        _state.Text = "The world map: the game opens it...";
        _worldMap ??= await GameEngine.WorldMap();
        var marks = _sprites.World?.MapMarks ?? GameMapMarks();
        var names = _sprites.World?.MapNames?.Select(n => (n.World, n.X, n.Y, n.Name)).ToList() ?? GameMapNames();
        var w = new WorldMapWindow(_worldMap, marks, names, GameMapMarks(), GameMapNames());
        if (TestWorldMapWindow != null) TestWorldMapWindow(w); else await w.ShowDialog(this);
        _state.Text = "";
        if (!w.Ok) return;
        var newMarks = SameMarks(w.Marks, GameMapMarks()) ? null : w.Marks;
        var newNames = w.Names.SequenceEqual(GameMapNames()) ? null : w.Names.Select(n => new GameDatabase.MapName { World = n.World, X = n.X, Y = n.Y, Name = n.Name }).ToList();
        bool sameMarks = newMarks == null ? _sprites.World?.MapMarks == null : _sprites.World?.MapMarks != null && SameMarks(newMarks, _sprites.World.MapMarks);
        bool sameNames = newNames == null ? _sprites.World?.MapNames == null : _sprites.World?.MapNames != null && w.Names.SequenceEqual(_sprites.World.MapNames.Select(n => (n.World, n.X, n.Y, n.Name)));
        if (sameMarks && sameNames) return;
        var step = Begin("Change the world map", new[] { "db" }, MapNode.None);
        SetWorld(x => { x.MapMarks = newMarks; x.MapNames = newNames; });
        End(step);
        Changed();
        _state.Text = "World map changed: Test play shows it (X). Undo: Ctrl+Z.";
    }

    private static bool SameMarks(int[][][] a, int[][][] b) =>
        a.Length == b.Length && a.Zip(b).All(s => s.First.Length == s.Second.Length && s.First.Zip(s.Second).All(m => m.First.SequenceEqual(m.Second)));

    // ---- the self test's hands
    internal WorldMapPictures WorldMapModel => _worldMap;
    internal int[][][] TestMapMarks => _sprites?.World?.MapMarks;
    internal List<GameDatabase.MapName> TestMapNames => _sprites?.World?.MapNames;
}
