using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Views;

/// <summary>
/// Changing the overworld's events, in the event layer (RPG Maker's way): a click chooses a place, the left panel shows
/// its events and what each is (a sprite's type, a secret's content, the entrance a door or hole takes) to change, Go
/// there, Delete; Add here puts a new one; a mark dragged moves it; Del deletes the chosen one. Each change can be
/// undone (per area). Written into the game data on Save (OverworldPlaces). A room's sprites, chests' contents and pots'
/// secrets too (RoomEvents); its chests and pots themselves are its objects (the Rooms tool, MainWindow.Rooms).
/// </summary>
public sealed partial class MainWindow
{
    private OverworldPlaces _ow;
    private RoomEvents _rm;
    private int _spriteStep = Events.SpriteStep;
    private PixelPoint? _evCell, _dragFrom;
    private MapEvent _dragEvent, _chosenEvent;
    private int _lastSpriteType = (int)SpriteId.GreenSwordSoldier;

    private static readonly string[] kSteps = { "Beginning", "Middle", "End" };

    // the sprite types offered (the game's named ones), the entrances (with the room each leads to)
    private static List<(int Type, string Name)> s_spriteChoices;
    private static List<(int Type, string Name)> SpriteChoices => s_spriteChoices ??= Enumerable.Range(0, 0xf3)
        .Where(t => Enum.IsDefined((SpriteId)t) && !((SpriteId)t).ToString().StartsWith("Unused", StringComparison.Ordinal))
        .Select(t => (t, Events.SpriteName(t))).OrderBy(c => c.Item2, StringComparer.OrdinalIgnoreCase).ToList();
    private static List<(int Entrance, string Name)> EntranceChoices => Enumerable.Range(0, GameNames.Entrances.Length)
        .Select(e => (e, $"{Events.EntranceName(e)}  →  {MapCatalog.Title(Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, e))}")).ToList();

    private bool CanEditEvents => _open?.Kind == MapKind.Area && _ow != null || _open?.Kind == MapKind.Field && _project.Map(_open.Id) != null || _open?.Kind == MapKind.Room && _rm != null && _ro.Has(_open.Id);

    // the undo of a map's events: areas and rooms apart

    // the items a chest can hold (the game's receipts, named)
    private static List<(int Item, string Name)> s_items;
    private static List<(int Item, string Name)> ItemChoices => s_items ??= Enum.GetValues<ReceiptId>().Distinct()
        .Select(r => (Item: (int)r, Name: Events.ItemName(r))).Where(c => c.Item < 0x100).OrderBy(c => c.Item).ToList();

    // ---------------------------------------------------------------- the left panel in the event layer

    private static TextBlock Muted(string text) => new() { Text = text, Classes = { "muted" }, TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 2, 0, 4) };

    // (long words go on to the next line, in the box and in its list, never cut)
    private static ComboBox Combo(IEnumerable<string> items, int selected) => new()
    {
        ItemsSource = items.ToList(), SelectedIndex = selected, HorizontalAlignment = HorizontalAlignment.Stretch, MaxDropDownHeight = 420, FontSize = 13,
        ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<string>((t, _) => new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap }),
    };

    // ---------------------------------------------------------------- the mouse in the event layer

    private void EventPressed(PixelPoint c, bool right = false)
    {
        if (right)
        {
            _evCell = c;
            _map.MarkedCell = c;
            _chosenEvent = _events.FirstOrDefault(e => e.X == c.X && e.Y == c.Y && e.Source != null) ?? _events.FirstOrDefault(e => e.X == c.X && e.Y == c.Y);
            _dragEvent = null;
            BuildEventPanel();
            return;
        }
        _evCell = c;
        _map.MarkedCell = c;
        ShowEventsAt(c);
        var here = _events.Where(e => e.X == c.X && e.Y == c.Y).ToList();
        _chosenEvent = here.Contains(_chosenEvent) ? _chosenEvent : here.FirstOrDefault(e => e.Source != null) ?? here.FirstOrDefault();
        _dragEvent = CanEditEvents && _chosenEvent?.Source is OverworldSprite or OverworldSecret or OverworldDoor or RmSprite or ExitRef or EntranceRef or StartRef or ScriptRef or BirdRef or GraveRef or FieldStartRef ? _chosenEvent : null;
        _dragFrom = c;
        BuildEventPanel();
    }

    private void EventDragged(PixelPoint c)
    {
        if (_dragEvent != null) _map.MarkedCell = c;
    }

    private void EventReleased(PixelPoint c)
    {
        var ev = _dragEvent;
        _dragEvent = null;
        if (ev == null || _dragFrom is not { } from || from == c) return;
        _evCell = c;
        Move(ev, c);
    }

    // ---------------------------------------------------------------- changes

    /// <summary>The chosen event moved to a cell.</summary>
    public void Move(MapEvent ev, PixelPoint c) => Change(() => MoveNow(ev, c));

    /// <summary>An event moved to a cell (inside a change begun); what it is now (its new source), null if it cannot move.</summary>
    private object MoveNow(MapEvent ev, PixelPoint c)
    {
        var size = _map.Bitmap == null ? new PixelSize(64, 64) : new PixelSize(_map.Bitmap.PixelSize.Width / 16, _map.Bitmap.PixelSize.Height / 16);
        c = new PixelPoint(Math.Clamp(c.X, 0, size.Width - 1), Math.Clamp(c.Y, 0, size.Height - 1));
        switch (ev.Source)
        {
            case OverworldSprite s: { var n = s with { X = c.X, Y = c.Y }; SetSpritesOf(l => Replace(l, s, n)); return n; }
            case OverworldSecret s: { var n = s with { X = c.X, Y = c.Y }; SetSecretsOf(l => Replace(l, s, n)); return n; }
            case OverworldDoor d: { var n = d with { X = c.X - 1, Y = c.Y - 1 }; SetDoorsOf(ev.Kind == EventKind.Hole, l => Replace(l, d, n)); return n; }   // (its middle on the cell)
            case RmSprite s: { var n = s.At(c.X, c.Y); SetRoomSpritesOf(l => Replace(l, s, n)); return n; }
            case ScriptRef s: if (Script(s.Id) is { } se) { se.X = c.X; se.Y = c.Y; } return s;
            case FieldStartRef f: if (_project.Start is { } fs) { fs.X = c.X; fs.Y = c.Y; } return f;   // (Link's start on the project's map)
            case ExitRef x:   // Link's place: his feet on the cell
            {
                int a = _open.Id;
                _tables.PlaceExit(x.Index, ExitScreen(a, c.X, c.Y), c.X, Math.Max(0, c.Y - 1), MapCatalog.IsLarge(a));
                return x;
            }
            case BirdRef b: MoveBird(b.Row, _open.Id, c); return b;
            case GraveRef g: return MoveGrave(g, c);
            case EntranceRef e:
                if (_autoView) _tables.PlaceLink(_tables.Entrances, E, e.Entrance, _open.Id, Math.Clamp(c.X * 16, 0, 495), Math.Clamp(c.Y * 16 - 12, 0, 487), LayoutOf(_open.Id)); else MoveArrival(_tables.Entrances, E, e.Entrance, c);
                return e;
            case StartRef st:
                if (_autoView) _tables.PlaceLink(_tables.Starts, S, st.Index, _open.Id, Math.Clamp(c.X * 16, 0, 495), Math.Clamp(c.Y * 16 - 12, 0, 487), LayoutOf(_open.Id)); else MoveArrival(_tables.Starts, S, st.Index, c);
                return st;
        }
        return null;
    }

    private void MoveArrival(ColumnTable t, string p, int row, PixelPoint c)
    {
        int room = _open.Id;
        t.Set(p + "playerX", row, (room & 15) * 512 + Math.Clamp(c.X * 16, 0, 495));
        t.Set(p + "playerY", row, (room >> 4) * 512 + Math.Clamp(c.Y * 16 - 12, 0, 487));
    }

    /// <summary>An event deleted.</summary>
    public void Delete(MapEvent ev)
    {
        if (ev.Source is not (OverworldSprite or OverworldSecret or OverworldDoor or RmSprite or GraveRef)) return;
        Change(() => DeleteNow(ev));
        _chosenEvent = null;
    }

    /// <summary>An event deleted (inside a change begun): a sprite, a secret, a door, a way out, an event with commands.</summary>
    private void DeleteNow(MapEvent ev)
    {
        if (!CanEditEvents) return;
        static void Drop<T>(List<T> l, T x) where T : class { int i = l.FindIndex(y => Equals(y, x)); if (i >= 0) l.RemoveAt(i); }
        switch (ev.Source)
        {
            case OverworldSprite s: SetSpritesOf(l => Drop(l, s)); break;
            case OverworldSecret s: SetSecretsOf(l => Drop(l, s)); break;
            case OverworldDoor d: SetDoorsOf(ev.Kind == EventKind.Hole, l => Drop(l, d)); break;
            case RmSprite s:
                // the sprite, and the key it drops (the marker after it)
                SetRoomSpritesOf(l =>
                {
                    int i = l.FindIndex(x => Equals(x, s));
                    if (i < 0) return;
                    l.RemoveAt(i);
                    if (i < l.Count && l[i].IsKeyDrop) l.RemoveAt(i);
                });
                break;
            case ExitRef x: _tables.Exits.Set("kExitDataRooms", x.Index, 0xfffe); break;
            case GraveRef g: DeleteGrave(g); break;
            case ScriptRef sr: _book.Events.RemoveAll(e => e.Id == sr.Id); break;
        }
    }

    private void DeleteChosen()
    {
        if (!HasSelection && _chosenEvent != null) ChooseOnly(_chosenEvent);
        if (!HasSelection && _chosenItem != null) ChooseOnly(item: _chosenItem);
        DeleteSelection();
    }

    private static void Replace<T>(List<T> l, T old, T now) where T : class
    {
        int i = l.FindIndex(x => ReferenceEquals(x, old));
        if (i < 0) i = l.FindIndex(x => Equals(x, old));
        if (i >= 0) l[i] = now;
    }

    private void SetSpritesOf(Action<List<OverworldSprite>> f)
    {
        var l = _ow.Sprites(_open.Id, _spriteStep).ToList();
        f(l);
        _ow.SetSprites(_open.Id, _spriteStep, l);
    }

    private void SetSecretsOf(Action<List<OverworldSecret>> f)
    {
        var l = _ow.Secrets(_open.Id).ToList();
        f(l);
        _ow.SetSecrets(_open.Id, l);
    }

    private void SetDoorsOf(bool holes, Action<List<OverworldDoor>> f)
    {
        var l = (holes ? _ow.Holes : _ow.Entrances).Where(d => d.Area == _open.Id).ToList();
        f(l);
        _ow.SetDoors(holes, _open.Id, l);
    }

    private void SetRoomSpritesOf(Action<List<RmSprite>> f) { var l = _rm.Sprites(_open.Id).ToList(); f(l); _rm.SetSprites(_open.Id, l); }
    private void SetRoomSecretsOf(Action<List<RmSecret>> f) { var l = _rm.Secrets(_open.Id).ToList(); f(l); _rm.SetSecrets(_open.Id, l); }
    private void SetRoomChestsOf(Action<List<RmChest>> f) { var l = _rm.ChestsOf(_open.Id); f(l); _rm.SetChests(_open.Id, l); }

    /// <summary>A change of the open map's events begun (its events, the game's tables, the commands' book, as they are).</summary>
    private Step Snapshot(int area, string label = null) => Begin(label ?? "Change the events of " + _open.Name, EventParts(_open));

    /// <summary>A change of the open area's events: undoable, the events shown again.</summary>
    private async void Change(Action change)
    {
        if (!CanEditEvents) return;
        await _gate.WaitAsync();
        try
        {
            var s = Snapshot(_open.Id);
            change();
            End(s);
            await EventsChanged();
        }
        finally { _gate.Release(); }
    }

    private Task EventsChanged() => RefreshEvents(true);

    // ---- the self test's hands
    internal void TestChooseCell(PixelPoint c) => EventPressed(c);
    internal void TestAdd(EventKind kind, PixelPoint c)
    {
        _evCell = c;
        switch (kind)
        {
            case EventKind.Sprite: Change(() => SetSpritesOf(l => l.Add(new OverworldSprite(c.X, c.Y, _lastSpriteType)))); break;
            case EventKind.Secret: Change(() => SetSecretsOf(l => l.Add(new OverworldSecret(c.X, c.Y, (SecretKind)1)))); break;
            case EventKind.Entrance: Change(() => SetDoorsOf(false, l => l.Add(new OverworldDoor(_open.Id, c.X - 1, c.Y - 1, 1)))); break;
            case EventKind.Hole: Change(() => SetDoorsOf(true, l => l.Add(new OverworldDoor(_open.Id, c.X - 1, c.Y - 1, 1)))); break;
        }
    }
    internal OverworldPlaces EventsModel => _ow;
    internal RoomEvents RoomEventsModel => _rm;
    internal void TestAddRoomSprite(PixelPoint c) { _evCell = c; Change(() => SetRoomSpritesOf(l => l.Add(new RmSprite((byte)(c.Y & 31), (byte)(c.X & 31), (byte)_lastSpriteType)))); }
    internal void TestSetChest(int index, int item) => Change(() => SetRoomChestsOf(l => l[index] = l[index] with { Item = item }));
    internal void TestSetPot(int index, int code) => Change(() => SetRoomSecretsOf(l => l[index] = l[index] with { Data = (byte)code }));
    internal int SpriteStep { get => _spriteStep; set => _spriteStep = value; }
}
