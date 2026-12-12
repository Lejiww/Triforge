using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Views;

/// <summary>
/// A map's properties (RPG Maker's map properties), in the event window's tabs, everything the game data keeps for a
/// map:
/// <list type="bullet">
/// <item>an area: its size (one screen, or 2 x 2: the four areas made one, their events with it, the Dark World's
/// the same - the worlds share their layout -; or a large one made four), the message its signs show; its music and
/// ambient sound at each step of the story; its tile graphics and colours, its sprites' graphics and colours;</item>
/// <item>a room: its layout (which parts of it the screen shows together), its floors, the quarter it starts in; its
/// colours, graphics, sprites' graphics; its effect, tags, second layer, collision, darkness; where its hole and its
/// four stairs lead and on which layer Link arrives; whether its pits hurt; its telepathic tile's message; the music
/// each entrance into it starts.</item>
/// </list>
/// The settings change the editor's model at once; Cancel puts it back, OK keeps it (and the map is drawn again).
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>The open map's properties window; OK: the changes kept (written on Save), the map drawn again.</summary>
    public async Task EditProperties()
    {
        if (_open == null || _props == null) return;
        if (_open.Kind == MapKind.Field) { await FieldProperties(_open.Id); return; }
        var n = _open;
        string[] parts = n.Kind == MapKind.Room ? new[] { "props", "tables", "texts", $"ro:{n.Id}" } : new[] { "props", "tables", "texts" };
        var before = Begin("Change the properties of " + n.Name, parts);
        bool? large = null;
        var w = n.Kind == MapKind.Area ? AreaProperties(n, v => large = v) : RoomProperties(n);
        // Apply: the map drawn again with the changes so far (an area's size waits for OK), the window left open
        w.Apply = () =>
        {
            End(before);
            before = Begin("Change the properties of " + n.Name, parts);
            _ = PropertiesApplied(n);
        };
        if (TestPropertiesWindow != null) TestPropertiesWindow(w); else await w.ShowDialog(this);
        if (!w.Ok)
        {
            await Revert(before);
            return;
        }
        End(before);
        if (large is bool l && l != MapCatalog.IsLarge(n.Id))
        {
            await ResizeArea(n.Id & 0x3f, l);
            return;
        }
        await PropertiesApplied(n);
    }

    /// <summary>The self test's hand: the window given to it instead of shown.</summary>
    internal Action<EventWindow> TestPropertiesWindow;

    // the map drawn again (the engine was given the changes with the step)
    private async Task PropertiesApplied(MapNode n)
    {
        _drawn.Remove((n.Kind, n.Id));
        _open = null;
        await Open(n);
        _state.Text = "Properties changed (written on Save).";
    }

    // the values a table holds for the game's areas, each with the areas that use it ("like Kakariko, Link's House")
    private List<(int, string)> UsedByAreas(string table, IEnumerable<(int Index, int Area)> places, string what) =>
        places.GroupBy(p => (int)_props.Get(table, p.Index)).OrderBy(g => g.Key)
            .Select(g => (g.Key, ChoiceWords.Like(g.Select(p => MapCatalog.AreaName(p.Area)).Distinct().Take(3)))).ToList() is var l ? ChoiceWords.Apart(l) : null;

    private static List<(int, string)> Named<T>(int max) where T : struct, Enum =>
        Enum.GetValues<T>().Select(v => (Convert.ToInt32(v), Events.Words(v.ToString()))).Where(v => v.Item1 >= 0 && v.Item1 < max).Distinct().OrderBy(v => v.Item1).ToList();

    private List<(int, string)> MessageChoices => ChoiceWords.Apart(Enumerable.Range(0, _texts.Count).Select(i => (i, _texts.Short(i) is { Length: > 0 } t ? $"“{t}”" : "(an empty message)")));

    // ---------------------------------------------------------------- an area

    private EventWindow AreaProperties(MapNode n, Action<bool> size)
    {
        int a = n.Id;
        bool wasLarge = MapCatalog.IsLarge(a);
        bool large = wasLarge;
        return new EventWindow("Properties - " + n.Name, n.Path, w =>
        {
            var g = w.Page("General");
            if (a < 0x80)
            {
                g.Children.Add(EventWindow.Row("Size", w.Choice(new[] { (0, "Small: one screen (512 x 512)"), (1, "Large: 2 x 2 screens (1024 x 1024)") }, large ? 1 : 0, v => { large = v == 1; size(large); }, true),
                    "A large area is four screens shown as one (the game's areas are one or the other)"));
                if (ResizeProblem(a & 0x3f, !wasLarge) == null || wasLarge) g.Children.Add(ScreensPreview(a));
                string why = ResizeProblem(a & 0x3f, large);
                if (large != wasLarge)
                    g.Children.Add(EventWindow.Note(why ?? (large
                        ? $"The areas {string.Join(", ", Cells(a & 0x3f).Skip(1).Select(c => MapCatalog.AreaName(c | (a & 0x40))))} become part of this one, with their events (and those with commands; the transfers onto them follow); the Dark World's (Light World's) the same: the two worlds share their layout. Their music, graphics and colours are this area's from now on."
                        : "The four screens become four areas, each with the events on it (and those with commands; the transfers onto them follow; the ways out keep Link's place); the Dark World's (Light World's) the same. One step to undo.")));
                w.OkCheck = () => large != wasLarge ? ResizeProblem(a & 0x3f, large) : null;
            }
            if (a < 0x80 && a < _tables.Signs.Count)
            {
                g.Children.Add(EventWindow.Head("Signs"));
                int msg = _tables.Signs.Get("kOverworld_SignText", a & 0x7f);
                g.Children.Add(EventWindow.Row("The signs say", w.Choice(MessageChoices, msg, v => _tables.Signs.Set("kOverworld_SignText", a & 0x7f, v), true),
                    "The message every sign of this area shows when Link reads it", EventWindow.Action("Edit the text...", async () => { await EditTexts(_tables.Signs.Get("kOverworld_SignText", a & 0x7f)); w.Rebuild(); })));
            }
            var music = MapProperties.MusicPlaces(a);
            if (music.Length > 0)
            {
                var m = w.Page("Music");
                m.Children.Add(EventWindow.Note("The music and the ambient sound at each step of the story (the Light World's four, one for the rest)."));
                foreach (var (table, index, step) in music)
                {
                    byte now = _props.Get(table, index);
                    m.Children.Add(EventWindow.Head(step));
                    m.Children.Add(EventWindow.Row("Music", w.Choice(Named<MusicTrack>(16), now & 0xf, v => _props.Set(table, index, (byte)(_props.Get(table, index) & 0xf0 | v)))));
                    m.Children.Add(EventWindow.Row("Ambient sound", w.Choice(Named<AmbientSound>(16), now >> 4, v => _props.Set(table, index, (byte)(_props.Get(table, index) & 0x0f | v << 4)))));
                }
            }
            var areas = Enumerable.Range(0, 0x80).ToList();
            var look = w.Page("Look");
            if (a < 0x80)
            {
                look.Children.Add(EventWindow.Row("Tile graphics", w.Choice(UsedByAreas("kOverworldAuxTileThemeIndexes", areas.Select(x => (x, x)), "Graphics"),
                    _props.Get("kOverworldAuxTileThemeIndexes", a), v => _props.Set("kOverworldAuxTileThemeIndexes", a, (byte)v))));
                look.Children.Add(EventWindow.Row("Colours", w.Choice(UsedByAreas("kOverworldBgPalettes", areas.Select(x => (x, x)), "Colours"),
                    _props.Get("kOverworldBgPalettes", a), v => _props.Set("kOverworldBgPalettes", a, (byte)v))));
                look.Children.Add(EventWindow.Note("The map's tiles were drawn for its graphics: other graphics show them differently."));
            }
            var sprites = MapProperties.SpritePlaces(a);
            if (sprites.Length > 0)
            {
                look.Children.Add(EventWindow.Head("Sprites' graphics and colours"));
                foreach (var (index, step) in sprites)
                {
                    IEnumerable<(int, int)> Places() => a < 0x40 ? Enumerable.Range(0, 0x40).Select(x => (index - a + x, x)) : Enumerable.Range(0x40, 0x40).Select(x => (0xc0 + x - 0x40, x));
                    look.Children.Add(EventWindow.Row(step + ": graphics", w.Choice(UsedByAreas("kOverworldSpriteGfx", Places(), "Graphics"), _props.Get("kOverworldSpriteGfx", index), v => _props.Set("kOverworldSpriteGfx", index, (byte)v))));
                    look.Children.Add(EventWindow.Row(step + ": colours", w.Choice(UsedByAreas("kOverworldSpritePalettes", Places(), "Colours"), _props.Get("kOverworldSpritePalettes", index), v => _props.Set("kOverworldSpritePalettes", index, (byte)v))));
                }
                look.Children.Add(EventWindow.Note("A sprite shows only where the graphics hold it."));
            }
        });
    }

    // ---------------------------------------------------------------- an area's size

    /// <summary>The four screens a size change touches, as the game draws them, named (the area's own when large).</summary>
    private Control ScreensPreview(int a)
    {
        int world = a & 0x40, head = a & 0x3f;
        var grid = new Avalonia.Controls.Primitives.UniformGrid { Columns = 2, Width = 300, Margin = new Thickness(0, 4, 0, 8), HorizontalAlignment = HorizontalAlignment.Left };
        var cells = Cells(head);
        bool large = MapCatalog.IsLarge(a);
        var imgs = new Image[4];
        for (int k = 0; k < 4; k++)
        {
            var img = imgs[k] = new Image { Stretch = Stretch.Uniform, Width = 148, Height = 148 };
            RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            var cell = new Panel { Margin = new Thickness(1) };
            cell.Children.Add(new Border { Background = Ui.MapBack, CornerRadius = new CornerRadius(4), ClipToBounds = true, Child = img });
            cell.Children.Add(new Border { Classes = { "chip" }, Padding = new Thickness(6, 2), Margin = new Thickness(4), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock { Text = large ? $"Screen {k + 1}" : MapCatalog.AreaName(cells[k] | world), FontSize = 11 } });
            grid.Children.Add(cell);
        }
        // (drawn by the game one after the other, then shown)
        async Task Load()
        {
            for (int k = 0; k < 4; k++)
            {
                if (large && k > 0) break;
                int id = large ? a : cells[k] | world;
                MapPicture mp;
                try { mp = _drawn.TryGetValue((MapKind.Area, id), out var d) ? d : await GameEngine.Area(id); }
                catch { continue; }
                if (large) for (int q = 0; q < 4; q++) imgs[q].Source = Bitmaps.Crop(mp.Picture, q % 2 * 512, q / 2 * 512, 512, 512);
                else imgs[k].Source = Bitmaps.From(mp.Picture);
            }
        }
        _ = Load();
        return grid;
    }

    // a large area's four cells from its top left (the top left first)
    private static int[] Cells(int head) => new[] { head, head + 1, head + 8, head + 9 };

    private bool IsSmallCell(int c) => _tables.Layout.Get("kOverworldMapIsSmall", c) != 0;

    private int HeadOf(int c) => OwLayout.Make(x => (byte)_tables.Layout.Get("kOverworldMapIsSmall", x))[c & 0x3f];

    /// <summary>Why the area cannot be made large (or small), or null.</summary>
    private string ResizeProblem(int a, bool large)
    {
        if (!large) return HeadOf(a) == a && !IsSmallCell(a) ? null : "This area is not a large one.";
        if ((a & 7) == 7 || a >= 56) return "A large area takes the screen at its right and the one under it: this one is on the world's edge.";
        foreach (int c in Cells(a))
            if (HeadOf(c) != c || !IsSmallCell(c))
                return $"{MapCatalog.AreaName(c)} is part of a large area: make it small first.";
        return null;
    }

    /// <summary>
    /// An area made large (its three neighbours, right, under, under right, made part of it) or small (its four
    /// screens made four areas), in both worlds: the layout (kOverworldMapIsSmall), the areas' events moved to the area
    /// they are in now (sprites of the story's three steps, secrets, entrances, holes: their places from its top left),
    /// the ways out onto them made again (their view: the area's size changed); the map tree made again.
    /// </summary>
    internal async Task ResizeArea(int head, bool large)
    {
        if (ResizeProblem(head, large) != null) return;
        LeaveAfter();
        int[] cells = Cells(head);
        var step = Begin(large ? "Make the area large" : "Make the area four areas",
            new[] { "tables", "doors", "book" }.Concat(cells.SelectMany(c => new[] { $"ow:{c}", $"ow:{c | 0x40}" })), Find(Maps, MapKind.Area, head), session: false);
        foreach (int c in cells) { step.Maps.Add((MapKind.Area, c)); step.Maps.Add((MapKind.Area, c | 0x40)); }
        (int Dx, int Dy)[] offs = { (0, 0), (32, 0), (0, 32), (32, 32) };
        _ow.MovePlaces(head, large);
        foreach (int world in new[] { 0, 0x40 })
        {
            int top = head | world;
            foreach (int c in cells) _tables.Layout.Set("kOverworldMapIsSmall", c | world, large ? 0 : 1);
            // the events with commands on these screens, and the transfers that lead onto them, follow their tile
            (int Area, int X, int Y) Moved(int area, int x, int y)
            {
                int k = Array.IndexOf(cells, area & 0x3f);
                if ((area & 0x40) != world || area >= 0x80 || k < 0) return (area, x, y);
                if (large) return (top, x + offs[k].Dx, y + offs[k].Dy);
                if (k != 0) return (area, x, y);   // (small already: only the top left screen held the whole area)
                int q = (x >= 32 ? 1 : 0) + (y >= 32 ? 2 : 0);
                return (cells[q] | world, x - offs[q].Dx, y - offs[q].Dy);
            }
            foreach (var ev in _book.Events)
            {
                if (!ev.Map.StartsWith("area:")) continue;
                int area = Convert.ToInt32(ev.Map[5..], 16);
                var (na, nx, ny) = Moved(area, ev.X, ev.Y);
                (ev.Map, ev.X, ev.Y) = (Triforge.Api.EventBook.MapKey(false, na), nx, ny);
            }
            foreach (var cmd in _book.Events.SelectMany(e => e.Pages).SelectMany(pg => pg.Commands).Concat(_book.Common.SelectMany(c => c.Commands)))
            {
                if (cmd.Op != "transfer" || cmd.Arg(0) != 0 || cmd.N.Length < 4) continue;
                var (na, nx, ny) = Moved(cmd.N[1], cmd.N[2], cmd.N[3]);
                (cmd.N[1], cmd.N[2], cmd.N[3]) = (na, nx, ny);
            }
        }
        // the engine given the new layout (its drawing, the editor's catalog read it)
        foreach (int world in new[] { 0, 0x40 })
            foreach (int c in cells) await GameEngine.Patch("kOverworldMapIsSmall", c | world, (byte)(large ? 0 : 1));
        // the ways out onto these screens: Link's place kept, the view made for the area's new size (in the step)
        for (int row = 0; row < _tables.Exits.Count; row++)
        {
            int s = _tables.Exits.Get(X + "ScreenIndex", row);
            if (s >= 0x80 || !cells.Contains(s & 0x3f)) continue;
            int world = s & 0x40;
            int area = (large ? head : s & 0x3f) | world;
            _tables.KeepExit(row, large ? s & 0x3f | world : head | world, area, large);
        }
        End(step);
        // the areas' work forgotten (their tiles are kept in the game data's maps, by screen)
        foreach (int world in new[] { 0, 0x40 })
            foreach (int c in cells)
            {
                int id = c | world;
                _work.Remove(id); _drawn.Remove((MapKind.Area, id));
            }
        // the tree made again (the changed maps still marked), the area open again
        await BuildMaps();
        _world = null;
        Changed();
        if (Find(Maps, MapKind.Area, head) is { } node) Select(node);
        _state.Text = large ? "The area is large now (written on Save)." : "The area is four areas now (written on Save).";
    }

    // ---------------------------------------------------------------- a room

    private static readonly string[] kLayoutWords = RoomTemplates.LayoutNames;

    private EventWindow RoomProperties(MapNode n)
    {
        int r = n.Id;
        return new EventWindow("Properties - " + n.Name, n.Path, w =>
        {
            var h = _props.Header(r);
            void SetHeader(Func<byte[], bool> f) { var x = _props.Header(r); if (f(x)) _props.SetHeader(r, x); }
            List<(int, string)> UsedByRooms(int b, string what) => Enumerable.Range(0, MapCatalog.RoomCount).GroupBy(x => (int)_props.Header(x)[b]).OrderBy(gr => gr.Key)
                .Select(gr => (gr.Key, ChoiceWords.Like(gr.Select(MapCatalog.Title).Where(t => !t.StartsWith("Room ")).Take(2)))).ToList() is var l ? ChoiceWords.Apart(l) : null;

            var g = w.Page("General");
            if (r < _ro.Count)
            {
                var shape = _ro.Get(r);
                void SetShape(Action<RoomShape> f) { var s = _ro.Get(r); f(s); _ro.Set(r, s); }
                List<(int, string)> UsedShapes(Func<RoomShape, int> v, string what) => Enumerable.Range(0, _ro.Count).GroupBy(x => v(_ro.Get(x))).OrderBy(gr => gr.Key)
                    .Select(gr => (gr.Key, ChoiceWords.Like(gr.Select(MapCatalog.Title).Where(t => !t.StartsWith("Room ")).Take(2)))).ToList() is var l ? ChoiceWords.Apart(l) : null;
                g.Children.Add(EventWindow.Row("Layout", w.Choice(ChoiceWords.Apart(Enumerable.Range(0, 8).Select(i => (i, kLayoutWords[i]))), shape.LayoutByte >> 2,
                    v => SetShape(s => s.LayoutByte = (byte)(v << 2 | s.LayoutByte & 3))), "The room's frame of walls and which of its parts the screen shows together (a room is 512 x 512, the game's rooms all)"));
                g.Children.Add(EventWindow.Row("Floor", w.Choice(UsedShapes(s => s.FloorByte & 15, "Floor"), shape.FloorByte & 15, v => SetShape(s => s.FloorByte = (byte)(s.FloorByte & 0xf0 | v))), "The main layer's floor pattern"));
                g.Children.Add(EventWindow.Row("Second layer's floor", w.Choice(UsedShapes(s => s.FloorByte >> 4, "Floor"), shape.FloorByte >> 4, v => SetShape(s => s.FloorByte = (byte)(s.FloorByte & 0x0f | v << 4))), "The second layer's floor pattern"));
                g.Children.Add(EventWindow.Row("Starts in the quarter", w.Choice(new[] { (0, "Top left"), (1, "Top right"), (2, "Bottom left"), (3, "Bottom right") }, shape.LayoutByte & 3,
                    v => SetShape(s => s.LayoutByte = (byte)(s.LayoutByte & 0xfc | v))), "The quarter the room's own data names (the game's layout byte's low bits)"));
            }
            g.Children.Add(EventWindow.Row("Second layer", w.Choice(Named<RoomBackground>(8), h[0] >> 5, v => SetHeader(x => { x[0] = (byte)(x[0] & 0x1f | v << 5); return true; }))));
            g.Children.Add(EventWindow.Row("Collision", w.Choice(Named<RoomCollision>(8), h[0] >> 2 & 7, v => SetHeader(x => { x[0] = (byte)(x[0] & ~0x1c | v << 2); return true; }))));
            g.Children.Add(w.Check("Dark (Link needs the lamp)", (h[0] & 1) != 0, v => SetHeader(x => { x[0] = (byte)(x[0] & ~1 | (v ? 1 : 0)); return true; })));

            var look = w.Page("Look");
            look.Children.Add(EventWindow.Row("Colours", w.Choice(UsedByRooms(1, "Colours"), h[1], v => SetHeader(x => { x[1] = (byte)v; return true; }))));
            look.Children.Add(EventWindow.Row("Graphics", w.Choice(UsedByRooms(2, "Graphics"), h[2], v => SetHeader(x => { x[2] = (byte)v; return true; }))));
            look.Children.Add(EventWindow.Row("Sprites' graphics", w.Choice(UsedByRooms(3, "Graphics"), h[3], v => SetHeader(x => { x[3] = (byte)v; return true; }))));

            var e = w.Page("What happens");
            e.Children.Add(EventWindow.Row("Effect", w.Choice(Named<RoomEffect>(256), h[4], v => SetHeader(x => { x[4] = (byte)v; return true; }))));
            e.Children.Add(EventWindow.Row("Tag 1", w.Choice(Named<RoomTag>(256), h[5], v => SetHeader(x => { x[5] = (byte)v; return true; })), "What the room does (shutters opened by defeating its enemies, a switch, water...)"));
            e.Children.Add(EventWindow.Row("Tag 2", w.Choice(Named<RoomTag>(256), h[6], v => SetHeader(x => { x[6] = (byte)v; return true; }))));
            e.Children.Add(w.Check("Its pits hurt Link and put him back (else he falls to the room under the hole)", _tables.PitsHurt(r), v => _tables.SetPitsHurt(r, v)));
            if (r < _tables.Telepathy.Count)
            {
                int msg = _tables.Telepathy.Get("kDungeonRoomTeleMsg", r);
                e.Children.Add(EventWindow.Row("Telepathic tile says", w.Choice(MessageChoices, msg, v => _tables.Telepathy.Set("kDungeonRoomTeleMsg", r, v), true),
                    "The message the room's telepathic tile (a stone face, Sahasrahla's voice) shows", EventWindow.Action("Edit the text...", async () => { await EditTexts(_tables.Telepathy.Get("kDungeonRoomTeleMsg", r)); w.Rebuild(); })));
            }

            var st = w.Page("Stairs & hole");
            st.Children.Add(EventWindow.Note("Where the room's hole (its pits, a falling floor) and its stairs lead: a room of the same half of the game's rooms (0-FF or 100-127), and the layer Link arrives on."));
            var bank = Enumerable.Range(r & 0x100, 0x100).Where(x => x < MapCatalog.RoomCount).Select(x => (x & 0xff, $"{MapCatalog.Title(x)}  ({x:X3})")).ToList();
            (int, string)[] planes = { (0, "Layer 1"), (1, "Layer 2"), (2, "Layer 3"), (3, "Layer 4") };
            string[] names = { "Hole", "Stairs 1", "Stairs 2", "Stairs 3", "Stairs 4" };
            for (int k = 0; k < 5; k++)
            {
                int kk = k;
                st.Children.Add(EventWindow.Head(names[k]));
                st.Children.Add(EventWindow.Row("Leads to", w.Choice(bank, h[9 + k], v => SetHeader(x => { x[9 + kk] = (byte)v; return true; }))));
                int plane = k == 0 ? h[7] & 3 : k < 4 ? h[7] >> (2 * k) & 3 : h[8] & 3;
                st.Children.Add(EventWindow.Row("Link arrives on", w.Choice(planes, plane, v => SetHeader(x =>
                {
                    if (kk == 0) x[7] = (byte)(x[7] & ~3 | v);
                    else if (kk < 4) x[7] = (byte)(x[7] & ~(3 << 2 * kk) | v << 2 * kk);
                    else x[8] = (byte)(x[8] & ~3 | v);
                    return true;
                }))));
            }

            var entrances = Enumerable.Range(0, _tables.Entrances.Count).Where(x => _tables.Entrances.Get(E + "rooms", x) == r).ToList();
            if (entrances.Count > 0)
            {
                var mu = w.Page("Music");
                mu.Children.Add(EventWindow.Note("The music each entrance into the room starts."));
                foreach (int x in entrances)
                    mu.Children.Add(EventWindow.Row(Events.EntranceName(x), w.Choice(MusicChoices, _tables.Entrances.Get(E + "musicTrack", x), v => _tables.Entrances.Set(E + "musicTrack", x, v))));
            }
        });
    }
}
