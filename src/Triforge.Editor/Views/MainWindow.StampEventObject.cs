using Avalonia;
using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using System.Runtime.CompilerServices;
using System.Globalization;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // The scratch brush can also be kept without painting it anywhere on the map.
    private Control StampEventObjectButton()
    {
        var button = Ui.IconButton(Ui.Marquee, "Keep for events", "Keep the chosen ground tiles so that an event can put them on the map later: an opened gate, a bridge, a dried-up lake.", () => _ = KeepStampForEvent());
        button.Name = "StampEventObject";
        return button;
    }

    private async Task KeepStampForEvent()
    {
        if (!CanPaint || !OpenPaints || EventsOn || UpperPainting || _after || _openPicture == null || _painting || Shapes != null)
        { _state.Text = "Open an outside map on its ground layer to keep tiles for events."; return; }
        var map = _open;
        int look = _openPicture.Look;
        int[,] stamp = _selTiles is { } r ? BrushWindow.Crop(Painted, r) : (int[,])_brush.Clone();
        var item = new EventTileStamp("", look, DecorBook.Item.Rows(stamp));
        if (!item.Valid(_tiles.GameCount))
        { _state.Text = "An object for events needs 1 to 16 of this area's own ground tiles per side (no tiles of your own or of other areas)."; return; }
        string name = await Dialogs.AskText(this, "Keep for events", "Name this group of ground tiles. In Events choose “Change map area with object” to use it.", $"Map object {_decor.Objects.Count + 1}", "Keep");
        if (string.IsNullOrWhiteSpace(name) || _open != map) return;
        KeepEventObject(item with { Name = name.Trim() });
    }

    internal bool KeepEventObject(EventTileStamp stamp)
    {
        if (stamp?.Valid(_tiles.GameCount) != true || string.IsNullOrWhiteSpace(stamp.Name)) return false;
        DecorStep("Keep tiles for events", () => _decor.Objects.Insert(0, new DecorBook.Item { Name = stamp.Name, Look = stamp.Look, Tiles = stamp.Tiles.Select(r => r.ToArray()).ToArray() }));
        _state.Text = $"{stamp.Name} is in My objects. In an event, add the command Change map area with object.";
        return true;
    }

    private (int key,int width,int height,int look)? StampDestination(string map)
    {
        if (map == null || !int.TryParse(map[(map.IndexOf(':') + 1)..],NumberStyles.HexNumber,null,out int id)) return null;
        if (map.StartsWith("map:") && _project.Map(id) is { } field && field.Width <= 64 && field.Height <= 64 && field.Look >= 0 && field.Look < _areaLooks.Length)
            return (FieldKey(id),field.Width,field.Height,_areaLooks[field.Look]);
        if (map.StartsWith("area:") && id >= 0 && id < _areaLooks.Length)
        { int size = MapCatalog.IsLarge(id) ? 64 : 32; return (id,size,size,_areaLooks[id]); }
        return null;
    }
    private string StampProblem(string map, EventTileStamp stamp, int x, int y)
    {
        if (StampDestination(map) is not { } destination) return "Choose an outdoor map at most 64 × 64 tiles.";
        if (stamp?.Valid(_tiles.GameCount) != true) return "Choose an object made of game tiles first.";
        if (stamp.Look != destination.look) return "The object and the place must use the same area's tiles.";
        if (x < 0 || y < 0 || x + stamp.Width > destination.width || y + stamp.Height > destination.height) return "The entire object must fit inside the map.";
        var ground = _work.TryGetValue(destination.key,out var work) ? work : LoadTiles(destination.key);
        var upper = UpperOf(destination.key);
        for (int j = 0; j < stamp.Height; j++) for (int i = 0; i < stamp.Width; i++)
            if (stamp.Tiles[j][i] >= 0 && (ground[y+j,x+i] < 0 || ground[y+j,x+i] >= _tiles.GameCount || upper[y+j,x+i] >= 0))
                return "There are tiles of your own, of another area or of the upper layer there. Choose plain ground.";
        return null;
    }

    private void StampCommandSettings(EventWindow w, StackPanel panel, ScriptEvent ev, List<int> n, StrongBox<string> text)
    {
        var map = ev?.Map ?? OpenMapKey;
        var destination = StampDestination(map);
        var previous = EventTileStamp.Decode(text.Value);
        var options = new List<EventTileStamp>();
        if (previous != null) options.Add(previous);
        options.AddRange(_decor.Objects.Select(it => new EventTileStamp(it.Name,it.Look,it.Tiles)).Where(s => s.Valid(_tiles.GameCount) && s.Look == destination?.look));
        var combo = new ComboBox { Name = "StampEventObjectChoice", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            ItemsSource = new[] { "Choose an object…" }.Concat(options.Select((s,i) => $"{s.Name} · {s.Width} × {s.Height}" + (i == 0 && previous != null ? " (saved snapshot)" : ""))).ToArray(),
            SelectedIndex = previous != null ? 1 : 0 };
        combo.SelectionChanged += (_,_) =>
        {
            text.Value = combo.SelectedIndex > 0 ? options[combo.SelectedIndex - 1].Encode() : "";
        };
        panel.Children.Add(EventWindow.Head("Object to put down"));
        panel.Children.Add(combo);
        panel.Children.Add(EventWindow.Note("Choose an object from My objects. The event keeps its tiles, even if the object is renamed or deleted later."));
        int maxX = Math.Max(0,(destination?.width ?? 1)-1), maxY = Math.Max(0,(destination?.height ?? 1)-1);
        panel.Children.Add(EventWindow.Head("Destination top-left"));
        var choose = EventWindow.Action("Choose on the map…", async () =>
        {
            var pic = await MapPictureOf(map);
            if (pic == null) return;
            var pick = new PlacePickWindow("Top left corner of the object",pic,16,new PixelPoint(n[0],n[1]));
            if (TestPlacePick != null) TestPlacePick(pick); else await pick.ShowDialog(w);
            if (pick.Chosen is { } point) { n[0] = Math.Clamp(point.X,0,maxX); n[1] = Math.Clamp(point.Y,0,maxY); w.Rebuild(); }
        }, "Click the top-left tile of the new object's footprint.");
        panel.Children.Add(EventWindow.Row("X",w.Number(n[0],0,maxX,v=>n[0]=v),null,choose));
        panel.Children.Add(EventWindow.Row("Y",w.Number(n[1],0,maxY,v=>n[1]=v)));
        panel.Children.Add(EventWindow.Note("Changes how the ground looks and where Link can walk. Empty places leave the map as it is. The player's save keeps the change. Put down another object later to change it back. Only the ground layer of outside maps."));
        w.OkCheck = () => StampProblem(map,EventTileStamp.Decode(text.Value),n[0],n[1]);
    }

    internal string TestStampProblem(string map,EventTileStamp stamp,int x,int y) => StampProblem(map,stamp,x,y);
}
