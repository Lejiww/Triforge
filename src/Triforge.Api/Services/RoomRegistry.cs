using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Triforge.ZeldaGame;
using A = Triforge.ZeldaGame.Assets;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The dungeon rooms: read any of the game's, change them, and add new ones. The game's rooms have names
/// (<see cref="RoomId"/>: <c>Game.World.Rooms[RoomId.LinksHouse]</c>). Rooms come in banks of 256, each a grid 16
/// rooms wide: the room right of one is <c>id + 1</c>, the room below <c>id + 16</c>, and moving between rooms keeps
/// the bank. A mod's new rooms take a bank of their own (<see cref="NewId"/>: banks 2-15 and 17-127); they connect to each other by
/// their doors, stairs, holes and teleport edges like the game's (stairs and holes may lead to another bank, see
/// <see cref="RoomDefinition.SetStairDestination"/>), and leaving them outdoors brings Link back to the overworld
/// door he came in by. Changes apply from the next time a room is loaded.
/// <para>The room Link is in as the engine keeps it, for a mod's own checks and logs: its door slots, its frame (bounds,
/// arrival quadrant, portals), Link put at an arrival, its shutters opened.</para>
/// </summary>
public sealed partial class RoomRegistry
{
    /// <summary>The one RoomRegistry (<c>Game</c> gives it).</summary>
    internal static readonly RoomRegistry Instance = new();

    private RoomRegistry() { }

    /// <summary>The first id a mod's new room may take.</summary>
    public RoomId FirstFreeRoom => (RoomId)FirstFree;
    /// <summary>The last id a room may take.</summary>
    public RoomId LastRoom => (RoomId)Last;
    internal const int FirstFree = 0x128;
    internal int Last => RoomStore.MaxRooms - 1;

    /// <summary>
    /// The id of a room of a mod's own: rooms come in banks of 256, each a grid 16 rooms wide and 16 high, and a mod
    /// takes a bank (2-15 or 17-127) for its rooms, the same at every run (the game file keeps what Link did in a room
    /// by its id). The room right of one is <c>id + 1</c>, the room below <c>id + 16</c>. Throws when the id is not
    /// free for mods (<see cref="IsNewRoomId"/>).
    /// </summary>
    public RoomId NewId(int bank, int column = 0, int row = 0)
    {
        int id = bank << 8 | (row & 15) << 4 | (column & 15);
        if ((uint)column > 15 || (uint)row > 15 || !IsNewRoomId(id))
            throw new ArgumentOutOfRangeException(nameof(bank), $"no room for mods at bank {bank}, column {column}, row {row}");
        return (RoomId)id;
    }

    /// <summary>
    /// How much is seen of a dark room without a torch lit nor the lamp's light: 0 nothing (the game) .. 1 as in any other
    /// room. It holds from the next room Link comes into, or the next torch lit or gone out in this one.
    /// </summary>
    public double DarkRoomLight
    {
        get => ModHost.World.DarkRoomLight;
        set => ModHost.World.DarkRoomLight = (float)Math.Clamp(value, 0, 1);
    }

    /// <summary>World X of the pixel x (0-511) of a room (what Game.Link.X, Sprite.X... use indoors).</summary>
    public int WorldX(RoomId room, int x) => WorldX(RoomStore.Played((int)room), x);
    internal int WorldX(int room, int x) => (room & 15) * 512 + x;
    /// <summary>World Y of the pixel y (0-511) of a room.</summary>
    public int WorldY(RoomId room, int y) => WorldY(RoomStore.Played((int)room), y);
    internal int WorldY(int room, int y) => (RoomStore.Grid(room) >> 4) * 512 + y;

    /// <summary>True for an id a mod can use for a new room (0x128-0x17F, 0x200-0xFFF, 0x1100-0x7FFF).</summary>
    public bool IsNewRoomId(RoomId room) => IsNewRoomId((int)room);
    internal bool IsNewRoomId(int room) => room >= FirstFree && room <= Last && !RoomStore.IsGameRoom(room);

    private readonly Dictionary<int, RoomDefinition> s_rooms = new();
    private (byte[] data, byte[] hdr, byte[] spr, byte[] sec, byte[] chests, byte[] pits) s_game;

    /// <summary>The room as the game will load it now (a copy: change it, then <see cref="Room.Set"/> it).</summary>
    internal RoomDefinition Get(int room)
    {
        CheckId(room);
        if (s_rooms.TryGetValue(room, out var d))
            return d.Clone();
        if (room >= RoomStore.GameRooms)
            return Empty();
        GameTables();
        var g = Decode(room);
        return g;
    }

    /// <summary>A game room as the game has it, whatever the mods set for its id (a copy).</summary>
    internal RoomDefinition Original(int room)
    {
        CheckId(room);
        if (room >= RoomStore.GameRooms)
            return Empty();
        GameTables();
        return Decode(room);
    }

    /// <summary>Makes the game load this room for that id (a game room replaced, or a new one).</summary>
    internal void Set(int room, RoomDefinition definition)
    {
        CheckId(room);
        ArgumentNullException.ThrowIfNull(definition);
        if (definition.Blocks.Count + definition.Torches.Count > ObjectSlots.Max)
            throw new ArgumentException($"A room holds {ObjectSlots.Max} blocks, torches and pots together");
        GameTables();
        s_rooms[room] = definition.Clone();
        SetFrame(room, definition);
        TileRegistry.Instance.PiecesChanged(room, definition.HasLooks);
        Rebuild();
    }

    internal int OpenSidesOf(int room) => s_openSides.TryGetValue(room, out int open) ? open : 0;

    // the engine's view of a room's bounds, portals and doorways (ZeldaGame.RoomFrame)
    private void SetFrame(int room, RoomDefinition d)
    {
        RoomFrame.EntranceInto ??= EntranceInto;
        if (d == null || d.Bounds == null && d.Portals.Count == 0 && d.Doorways.Count == 0 && d.ArrivalQuadrant == null)
        { RoomFrame.Rooms.Remove(room); return; }
        RoomFrame.Rooms[room] = new RoomFrame.Shape
        {
            Bounds = d.Bounds is RoomArea b ? (b.X, b.Y, b.Width, b.Height) : null,
            Portals = d.Portals.Select(p => new RoomFrame.Portal(p.Area.X, p.Area.Y, p.Area.Width, p.Area.Height, (int)p.Out << 1,
                                                                  (int)p.ToRoom, p.ToX, p.ToY, (int)p.Facing << 1)).ToArray(),
            Doorways = d.Doorways.Select(w => ((int)w.Side, w.TileX, w.TileY)).ToArray(),
            ArrivalQuadrant = d.ArrivalQuadrant,
        };
    }

    // an entrance into a room for the portals (made once a room and dungeon: as entrance 9, the music kept)
    private readonly Dictionary<(int, int), int> s_portalEntrances = new();
    private int EntranceInto(int room)
    {
        int palace = Ram.g_ram[0x40C];
        if (!s_portalEntrances.TryGetValue((room, palace), out int e))
            s_portalEntrances[(room, palace)] = e = (int)EntranceRegistry.Instance.AddLike(EntranceId.DesertPalaceMain, room, palace == 0xff ? DungeonId.None : (DungeonId)(palace >> 1), music: MusicTrack.FullVolume);
        return e;
    }

    /// <summary>
    /// Forgets what the game file keeps of a new room (doors and chests opened, keys taken, pots lifted,
    /// visited for the map): for rooms a mod builds again (a floor made anew each visit).
    /// </summary>
    internal void ForgetState(int room)
    {
        if (!IsNewRoomId(room)) return;
        Ram.Set_save_dung_info(room, 0);
        RoomStore.ExtDoors.Remove(room);
        if (RoomStore.ExtPots != null) RoomStore.SetExt(RoomStore.ExtPots, room, 0);
        RoomStore.MorePots.Remove(room);
        RoomStore.ExtChestsOpen.Remove(room);
        Ram.sprite_where_in_room[room] = 0;
        RoomStore.ForgetObjects(room);
        if (Ram.player_is_indoors != 0 && room == Ram.dungeon_room_index)
            _forgottenHere = true;
    }

    // the room Link is in was forgotten since he came: a mod that sends him out of it keeps nothing of it
    private bool _forgottenHere;

    internal bool TakeForgotten()
    {
        bool forgotten = _forgottenHere;
        _forgottenHere = false;
        return forgotten;
    }

    /// <summary>Puts back the game's own room (or no room) for that id.</summary>
    internal void Reset(int room)
    {
        RoomFrame.Rooms.Remove(room);
        RoomStore.StandFor.Remove(room);
        RoomLinks.Set(room, null);
        TileRegistry.Instance.PiecesChanged(room, false);
        if (s_rooms.Remove(room))
            Rebuild();
    }

    private readonly Dictionary<int, int> s_exits = new();

    internal int? ExitOf(int room) => s_exits.TryGetValue(room, out int e) ? e : null;
    // Big rooms' parts with their inner sides opened by the engine (SetBigRoom openSeams): room -> sides.
    private readonly Dictionary<int, int> s_openSides = new();

    /// <summary>
    /// Where leaving a new room outdoors puts Link: exit <paramref name="exit"/> (the game's exits 0-78, or one made
    /// with <see cref="WorldRegistry.Exits"/>), instead of the overworld door he came in by. -1 puts that back.
    /// </summary>
    internal void SetExit(int room, int exit)
    {
        if (!IsNewRoomId(room))
            throw new ArgumentOutOfRangeException(nameof(room), "Only a new room's exit can be set");
        if (exit < 0)
            s_exits.Remove(room);
        else if (exit >= ExitRegistry.Instance.Count)
            throw new ArgumentOutOfRangeException(nameof(exit));
        else
            s_exits[room] = exit;
        ModHost.Doors.RoomExit = s_exits.Count == 0 ? null : r => s_exits.TryGetValue(r, out int e) ? e : null;
    }

    // The room's mods' sprites, when Link comes in (ModHooks, with Game.Events.World.RoomEntered); in a big room, those of
    // every part (Link entering the big room).
    // the graphics copies of the rooms (CopyGraphics)
    private readonly Dictionary<int, List<(int From, int Address, int Words)>> s_graphicsCopies = new();

    /// <summary>
    /// Each time Link comes into <paramref name="room"/>, its video memory from word
    /// <paramref name="wordAddress"/> (<paramref name="words"/> long) takes what game room <paramref name="fromRoom"/>
    /// loads there (its tile set's background graphics): an object of that room shown here in its own tiles (a boss's
    /// shell). Several copies may be given; ClearGraphicsCopies takes them away.
    /// </summary>
    internal void CopyGraphics(int room, int fromRoom, int wordAddress, int words)
    {
        if (!s_graphicsCopies.TryGetValue(room, out var list))
            s_graphicsCopies[room] = list = new();
        list.Add((fromRoom, wordAddress & 0x7fff, Math.Clamp(words, 0, 0x8000 - (wordAddress & 0x7fff))));
    }

    internal void ClearGraphicsCopies(int room) => s_graphicsCopies.Remove(room);

    // the object tiles shown in another room's graphics (ShowObjectFrom): each room's copies (8-px tiles), the tiles taken
    // in each room, what the object's tile data was before: the table changed, where, its words there. A mod may have put a
    // table of its own in the game's place since (Game.Data.Assets.Replace), made from this one: both are put back
    private readonly Dictionary<int, List<(int From, int Tile, int To)>> s_tileCopies = new();
    private readonly Dictionary<int, HashSet<int>> s_tilesTaken = new();
    private readonly List<(byte[] Table, int At, int Place, byte[] Words)> s_wordsBefore = new();
    private const int kObjectWords = 80;   // 10 x 8 tiles
    // and their colors: each room's palette rows copied (from the room's row to this one's), the rows taken
    private readonly Dictionary<int, List<(int From, int Row, int To)>> s_rowCopies = new();
    private readonly HashSet<int> s_rowsTaken = new();

    /// <summary>
    /// Object <paramref name="obj"/>, a boss's shell (Kholdstare's, <see cref="RoomSpecialObject.BG2"/>, or Trinexx's,
    /// <see cref="RoomSpecialObject.TrinexxShellBossGooShellBG2"/>), in every room whose objects have it now (call after
    /// <see cref="Room.Set"/>), shown in the background graphics game room <paramref name="fromRoom"/> loads: only its own
    /// tiles copied there as Link comes in, those the room uses for something else of its own (its floor, its walls)
    /// moved to tiles it does not use, the object's tile data changed to them (for every room: the rooms having it
    /// all counted). The main tile set's tiles (shared by the rooms) are left. Its colors too: its palette rows
    /// (2-7) copied from that room's, onto a row no room having it uses when one does (the game's effects on the
    /// shell's colors following: Trinexx's flashes, Kholdstare's fading); none free: a room's own colors left where it
    /// uses that row. <see cref="ClearObjectsFrom"/> puts it all
    /// back.
    /// </summary>
    public void ShowObjectFrom(RoomSpecialObject obj, RoomId fromRoom) => ShowObjectFrom(obj, (int)fromRoom);
    internal void ShowObjectFrom(RoomSpecialObject obj, int fromRoom)
    {
        int objectId = 0xf80 | (int)obj;   // (as the rooms' data says it)
        int src = Triforge.ZeldaGame.Dungeon.Subtype3TileData(objectId & 0x7f);
        if (src < 0)
            throw new ArgumentOutOfRangeException(nameof(obj), "Kholdstare's shell or Trinexx's");
        int place = (src >> 1) * 2, at = Assets.kPredefinedTileData_Offset + place;
        var data = Assets.kPredefinedTileData_Ptr;
        byte[] words = s_wordsBefore.Find(b => b.Place == place).Words ?? data[at..(at + kObjectWords * 2)];
        if (!s_wordsBefore.Exists(b => b.Table == data && b.At == at))
            s_wordsBefore.Add((data, at, place, words));
        // its tiles of the room's own graphics (tile set's sheets 0x2C00-0x3AFF; the animated ones after left)
        static bool Own(int t) => t >= 0x0c0 && t < 0x1b0;
        var tiles = new SortedSet<int>();
        for (int i = 0; i < kObjectWords; i++)
            if (Own(BitConverter.ToUInt16(words, i * 2) & 0x3ff))
                tiles.Add(BitConverter.ToUInt16(words, i * 2) & 0x3ff);
        // the rooms having it, and the tiles each of them uses without it
        var rooms = new List<int>();
        var used = new HashSet<int>();
        var usedRows = new HashSet<int>(s_rowsTaken);
        var roomRows = new Dictionary<int, HashSet<int>>();
        for (int r = 0; r < 0x128; r++)
        {
            var d = Get(r);
            if (!d.Objects.Any(l => l.Any(o => o.B2 >= 0xf8 && (0xf00 | (o.B2 & 0x0f) << 4 | (o.B1 & 3) << 2 | o.B0 & 3) == objectId)))
                continue;
            rooms.Add(r);
            foreach (var l in d.Objects)
                l.RemoveAll(o => o.B2 >= 0xf8 && (0xf00 | (o.B2 & 0x0f) << 4 | (o.B1 & 3) << 2 | o.B0 & 3) == objectId);
            var (main, upper, _) = Triforge.ZeldaGame.Dungeon.DrawRoomApart(d.EncodeData(out _), d.TileSet);
            var own = roomRows[r] = new HashSet<int>();
            foreach (var w in main) { used.Add(w & 0x3ff); own.Add(w >> 10 & 7); }
            foreach (var w in upper) { used.Add(w & 0x3ff); own.Add(w >> 10 & 7); }
            usedRows.UnionWith(own);
            if (s_tilesTaken.TryGetValue(r, out var taken))
                used.UnionWith(taken);
        }
        if (rooms.Count == 0)
            return;
        // each tile kept where the rooms leave it, else moved to one no room uses
        var to = new Dictionary<int, int>();
        int next = 0x0c0;
        foreach (int t in tiles)
        {
            if (!used.Contains(t)) { to[t] = t; continue; }
            while (next < 0x1b0 && (used.Contains(next) || tiles.Contains(next) || to.ContainsValue(next))) next++;
            to[t] = next < 0x1b0 ? next : t;   // no tile left: over the room's own (as the Enemizer has it)
        }
        // each palette row (2-7; 0-1 the status bar's) kept where the rooms leave it, else moved to one none uses
        var rows = new Dictionary<int, int>();
        for (int i = 0; i < kObjectWords; i++)
        {
            int row = BitConverter.ToUInt16(words, i * 2) >> 10 & 7;
            if (row < 2 || rows.ContainsKey(row)) continue;
            int nr = row;
            if (usedRows.Contains(row))
                nr = Enumerable.Range(2, 6).Where(c => !usedRows.Contains(c) && !rows.ContainsValue(c)).DefaultIfEmpty(row).First();
            rows[row] = nr;
            s_rowsTaken.Add(nr);
        }
        for (int i = 0; i < kObjectWords; i++)
        {
            ushort w = BitConverter.ToUInt16(words, i * 2);
            if (to.TryGetValue(w & 0x3ff, out int n))
                w = (ushort)(w & ~0x3ff | n);
            if (rows.TryGetValue(w >> 10 & 7, out int nr))
                w = (ushort)(w & ~0x1c00 | nr << 10);
            BitConverter.GetBytes(w).CopyTo(data, at + i * 2);
        }
        // the game's effects on the shells' colors on their rows
        if (objectId == 0xff2 && rows.TryGetValue(4, out int tr) && tr != 4)
            ModHost.Enemies.TrinexxShellRow = tr;
        if (objectId == 0xf95 && rows.TryGetValue(5, out int kr) && kr != 5)
            ModHost.Enemies.KholdstareShellRow = kr;
        foreach (int r in rooms)
        {
            if (!s_rowCopies.TryGetValue(r, out var rowList))
                s_rowCopies[r] = rowList = new();
            foreach (var (row, nr) in rows)
                if (!roomRows[r].Contains(nr))   // (no row free: the room's own colors left there)
                    rowList.Add((fromRoom, row, nr));
            if (!s_tileCopies.TryGetValue(r, out var list))
                s_tileCopies[r] = list = new();
            if (!s_tilesTaken.TryGetValue(r, out var taken))
                s_tilesTaken[r] = taken = new();
            foreach (var (t, n) in to)
            {
                list.Add((fromRoom, t, n));
                taken.Add(n);
            }
        }
        ModLog.Write("game", $"object {objectId:x3} in rooms {string.Join(" ", rooms.Select(r => r.ToString("x")))} in room {fromRoom:x}'s tiles ({to.Count(p => p.Key != p.Value)} of {to.Count} moved), colors {string.Join(" ", rows.Select(p => p.Key + ">" + p.Value))}");
    }

    /// <summary>Every <see cref="ShowObjectFrom"/> undone (the game's tile data back).</summary>
    public void ClearObjectsFrom()
    {
        foreach (var (table, at, place, words) in s_wordsBefore)
        {
            words.CopyTo(table, at);
            if (place + words.Length <= Assets.g_asset_sizes[Assets.kPredefinedTileData_idx])
                words.CopyTo(Assets.kPredefinedTileData_Ptr, Assets.kPredefinedTileData_Offset + place);
        }
        s_wordsBefore.Clear();
        s_tileCopies.Clear();
        s_tilesTaken.Clear();
        s_rowCopies.Clear();
        s_rowsTaken.Clear();
        ModHost.Enemies.TrinexxShellRow = 4;
        ModHost.Enemies.KholdstareShellRow = -1;
    }

    // Each frame in a room (ModHooks): the objects' colors (ShowObjectFrom) put back whenever the game loads the room's
    // palette over them (a door, a load); the game's own effects change only the shown colors (main buffer), those
    // loaded (aux buffer) left as they were.
    internal void Frame(int room)
    {
        if (!s_rowCopies.TryGetValue(room, out var rowCopies))
            return;
        foreach (var (from, row, to) in rowCopies)
        {
            var cg = GraphicsRegistry.Instance.BackgroundCgram(from);
            bool same = true;
            for (int i = 1; i < 16 && same; i++)
                same = Ram.Get_aux_palette_buffer(to * 16 + i) == cg[row * 16 + i];
            if (same) continue;
            for (int i = 1; i < 16; i++)
            {
                Ram.main_palette_buffer[to * 16 + i] = cg[row * 16 + i];
                Ram.Set_aux_palette_buffer(to * 16 + i, cg[row * 16 + i]);
            }
            Ram.flag_update_cgram_in_nmi++;
        }
    }

    // Trinexx (sprite k) has lost its shell in a room a mod made or changed: the shell's tiles are taken off the upper layer (what
    // the room has there without it is back) and the layer, which followed Trinexx, goes back to its place. The game's way, the
    // whole layer moved 256 pixels up, showed the shell again on the rest of the room: over the three chests above the Armos
    // Knights' arena of Ganon's Tower, at the bottom of the Tower of Hera's. False: a room of the game's own, or no shell there.
    internal bool TakeShellOff(int k)
    {
        int room = DungBigRoom.SlotRoom(k, Ram.dungeon_room_index);
        static bool IsShell(RoomObject o) => o.SpecialId == RoomSpecialObject.TrinexxShellBossGooShellBG2;
        if (!s_rooms.TryGetValue(room, out var d) || !d.Objects[1].Exists(IsShell))
            return false;
        var bare = d.Clone();
        bare.Objects[1].RemoveAll(IsShell);
        var (_, upper, _) = Triforge.ZeldaGame.Dungeon.DrawRoomApart(bare.EncodeData(out _), bare.TileSet);
        foreach (var shell in d.Objects[1].FindAll(IsShell))
            for (int i = 0; i < 80; i++)   // (10 x 8 tiles)
            {
                int at = (shell.Y + i / 10) * 64 + shell.X + i % 10 & 0xfff;
                if (!DungBigRoom.PutUpper(room, at, upper[at]))
                    continue;
                ZeldaRtl.Env.ppu.vram[Triforge.ZeldaGame.Dungeon.Dungeon_MapVramAddrNoSwap((ushort)(0x1000 + at))] = upper[at];
                Ram.dung_floor_x_offs = Ram.dung_floor_y_offs = 0;
            }
        return true;
    }

    internal void RoomEntered(int room)
    {
        if (s_graphicsCopies.TryGetValue(room, out var copies))
            foreach (var (from, address, words) in copies)
                Array.Copy(GraphicsRegistry.Instance.BackgroundVram(from), address, ZeldaRtl.Env.ppu.vram, address, words);
        if (s_tileCopies.TryGetValue(room, out var tileCopies))
            foreach (var (from, tile, to) in tileCopies)
                Array.Copy(GraphicsRegistry.Instance.BackgroundVram(from), 0x2000 + tile * 16, ZeldaRtl.Env.ppu.vram, 0x2000 + to * 16, 16);
        _spritesPending = room;   // (put once the room is ready: AfterFrame)
        _forgottenHere = false;
    }

    // The room whose mods' sprites wait for the room to be ready: a door's way between two rooms changes the room
    // first and puts the game's sprites at its end, clearing every slot, the mods' too.
    private int _spritesPending = -1;

    /// <summary>That room, kept with a state (-1: none waits).</summary>
    internal int SpritesPending { get => _spritesPending; set => _spritesPending = value; }

    internal void AfterFrame()
    {
        if (_spritesPending < 0) return;
        if (Ram.player_is_indoors == 0) { _spritesPending = -1; return; }   // (gone out before: the next entering puts them)
        if (Ram.main_module_index != 7 || Ram.submodule_index != 0) return;   // (a text, a menu, the way in: after them)
        int room = _spritesPending;
        _spritesPending = -1;
        if (DungBigRoom.Of(room) is { } big)
        {
            for (int dy = 0; dy < big.h; dy++)
                for (int dx = 0; dx < big.w; dx++)
                    SpawnModSprites(big.head + dx + dy * 16);
        }
        else
            SpawnModSprites(room);
        EventHub.Instance.World.RoomReady.Raise(new RoomArgs(WorldRegistry.Instance.Rooms[RoomStore.PlayedAs(room)]));
        ModHooks.SpritesAreBack = false;
    }

    private void SpawnModSprites(int room)
    {
        if (ModHooks.SpritesAreBack || !s_rooms.TryGetValue(room, out var d) || d.ModSprites.Count == 0)
            return;
        foreach (var s in d.ModSprites)
            ModSpriteRunner.Instance.Spawn(s.Type, WorldX(room, s.X), WorldY(room, s.Y));
    }

    /// <summary>
    /// Makes a rectangle of new rooms one big room: <paramref name="widthRooms"/> x <paramref name="heightRooms"/>
    /// rooms from <paramref name="topLeftRoom"/> (+1 across, +16 down, inside its bank's 16 x 16 grid), played as one
    /// room: the camera scrolls over all of it, Link, sprites and shots cross between them with no transition, the
    /// doors and edges on its outside lead out as usual. Each part is an ordinary room (its objects, doors, sprites,
    /// chests, blocks, torches): give them the same header look (Bg2Mode, Palette, TileSet, SpriteGraphics, lights
    /// out) and open their walls on the inner sides (floor objects over the layout's walls, or doorways). 1 x 1 takes
    /// a big room off those rooms.
    /// </summary>
    public void SetBigRoom(RoomId topLeftRoom, int widthRooms, int heightRooms) => SetBigRoom((int)topLeftRoom, widthRooms, heightRooms);
    internal void SetBigRoom(int topLeftRoom, int widthRooms, int heightRooms) => SetBigRoom(topLeftRoom, widthRooms, heightRooms, false);

    /// <summary>
    /// <see cref="SetBigRoom(int, int, int)"/>; with <paramref name="openSeams"/> the parts' walls on the inner sides
    /// are taken away for the mod (the lower layer's floor drawn over the layout there, 64 pixels deep, before each
    /// room's own objects), so the parts join with no wall or gap. Without it the parts stay as made: open their
    /// inner sides yourself (floor objects over the walls) or put doorways there (walls and doors show).
    /// </summary>
    public void SetBigRoom(RoomId topLeftRoom, int widthRooms, int heightRooms, bool openSeams) => SetBigRoom((int)topLeftRoom, widthRooms, heightRooms, openSeams);
    internal void SetBigRoom(int topLeftRoom, int widthRooms, int heightRooms, bool openSeams)
    {
        if (widthRooms < 1 || heightRooms < 1 || (topLeftRoom & 15) + widthRooms > 16 || (topLeftRoom >> 4 & 15) + heightRooms > 16)
            throw new ArgumentOutOfRangeException(nameof(widthRooms), "A big room stays inside its bank's 16 x 16 grid of rooms");
        for (int dy = 0; dy < heightRooms; dy++)
            for (int dx = 0; dx < widthRooms; dx++)
                if (!IsNewRoomId(topLeftRoom + dx + dy * 16))
                    throw new ArgumentOutOfRangeException(nameof(topLeftRoom), $"Room {topLeftRoom + dx + dy * 16:x} is not a new room id");
        DungBigRoom.Define(topLeftRoom, widthRooms, heightRooms, openSeams);
        DungBigRoom.SetRules(topLeftRoom, DungBigRoom.Rules.None);
        BossesAway.Start(anywhere: false);   // (the boss of a part Link did not come in by)
        for (int dy = 0; dy < heightRooms; dy++)
            for (int dx = 0; dx < widthRooms; dx++)
            {
                int r = topLeftRoom + dx + dy * 16;
                int open = (dx > 0 ? 1 : 0) | (dx < widthRooms - 1 ? 2 : 0) | (dy > 0 ? 4 : 0) | (dy < heightRooms - 1 ? 8 : 0);
                if (openSeams && open != 0)
                    s_openSides[r] = open;
                else
                    s_openSides.Remove(r);
            }
        if (s_rooms.Count != 0)
            Rebuild();
        DungBigRoom.AllocExtSlot ??= ModSpriteRunner.Instance.AllocGameSlot;
        DungBigRoom.AttributesLoaded ??= TileRegistry.Instance.ApplyRoomAttributes;
    }

    /// <summary>
    /// <see cref="SetBigRoom(RoomId, int, int, bool)"/>, its rooms doing by themselves what <paramref name="rules"/> say as Link walks from one to
    /// another (<see cref="BigRoomRules.RoomByRoom"/>: each as if it were loaded by itself).
    /// </summary>
    public void SetBigRoom(RoomId topLeftRoom, int widthRooms, int heightRooms, bool openSeams, BigRoomRules rules)
    {
        SetBigRoom((int)topLeftRoom, widthRooms, heightRooms, openSeams);
        DungBigRoom.SetRules((int)topLeftRoom, (DungBigRoom.Rules)rules);
    }

    /// <summary>The big room a room is part of (its top left room and size in rooms), null when none.</summary>
    internal (int TopLeftRoom, int WidthRooms, int HeightRooms)? BigRoomOf(int room) => DungBigRoom.Of(room);

    /// <summary>Room ids changed or added by mods.</summary>
    public IEnumerable<Room> Changed => s_rooms.Keys.Select(r => this[r]).ToList();

    /// <summary>An empty room: no object, door, sprite or secret (layout 0).</summary>
    internal RoomDefinition Empty() => new();

    private void CheckId(int room)
    {
        if (room < 0 || room > Last || room >= RoomStore.GameRooms && RoomStore.IsGameRoom(room))
            throw new ArgumentOutOfRangeException(nameof(room), $"Room ids: the game's 0x000-0x127, new ones 0x128-0x17F, 0x200-0xFFF and 0x1100-0x{LastRoom:X4}");
    }

    // The game's own tables, kept before any change (the assets are replaced by extended copies).
    // Editor sessions can load another asset file in the same process. Its offsets
    // must never be used against the previous project's room data.
    internal void ForgetEditorTables() => s_game = default;

    private void GameTables()
    {
        if (s_game.data != null)
            return;
        s_game = (GameData.Instance.Assets.Get("kDungeonRoom"), GameData.Instance.Assets.Get("kDungeonRoomHeaders"),
                  GameData.Instance.Assets.Get("kDungeonSprites"), GameData.Instance.Assets.Get("kDungeonSecrets"),
                  GameData.Instance.Assets.Get("kDungeonRoomChests"), GameData.Instance.Assets.Get("kDungeonPitsHurtPlayer"));
    }

    private ushort U16(int asset, int i) => A.GetAssetU16(asset, i);

    // A game room from the game's own tables (offsets read from the untouched offset assets).
    private RoomDefinition Decode(int room)
    {
        var g = s_game;
        int secOff = BitConverter.ToUInt16(g.sec, room * 2);
        var d = RoomDefinition.Decode(g.data, U16(A.kDungeonRoomOffs_idx, room), g.hdr, U16(A.kDungeonRoomHeadersOffs_idx, room),
                                      g.spr, U16(A.kDungeonSpriteOffs_idx, room), g.sec, secOff);
        for (int i = 0; i + 2 < g.chests.Length; i += 3)
        {
            ushort r = BitConverter.ToUInt16(g.chests, i);
            if ((r & 0x7fff) == room)
                d.Chests.Add(new RoomChest((ReceiptId)g.chests[i + 2], (r & 0x8000) != 0));
        }
        for (int i = 0; i + 1 < g.pits.Length; i += 2)
            if (BitConverter.ToUInt16(g.pits, i) == room)
                d.PitsHurt = true;
        d.Telepathy = U16(A.kDungeonRoomTeleMsg_idx, room);
        d.Blocks.AddRange(GameBlocks(room));
        d.Torches.AddRange(GameTorches(room));
        return d;
    }

    // a room's blocks and torches in the game's own lists
    private static IEnumerable<RoomBlock> GameBlocks(int room)
    {
        int asset = A.kMovableBlockDataInit_idx, words = (int)A.g_asset_sizes[asset] / 2;
        for (int i = 0; i + 1 < words; i += 2)
            if (A.GetAssetU16(asset, i) == room)
                yield return RoomBlock.FromStored(A.GetAssetU16(asset, i + 1));
    }

    private static IEnumerable<RoomTorch> GameTorches(int room)
    {
        int asset = A.kTorchDataInit_idx, words = (int)A.g_asset_sizes[asset] / 2;
        for (int i = 0; i < words;)
        {
            int r = A.GetAssetU16(asset, i++);
            for (; i < words && A.GetAssetU16(asset, i) != 0xffff; i++)
                if (r == room)
                    yield return RoomTorch.FromStored(A.GetAssetU16(asset, i));
            i++;
        }
    }

    // The game's assets followed by the mods' rooms; RoomStore says where each changed room is.
    private void Rebuild()
    {
        var g = s_game;
        var data = new MemoryStream(); data.Write(g.data);
        var hdr = new MemoryStream(); hdr.Write(g.hdr);
        var spr = new MemoryStream(); spr.Write(g.spr);
        var sec = new MemoryStream(); sec.Write(g.sec);
        RoomStore.DataOffs.Clear(); RoomStore.DoorOffs.Clear(); RoomStore.HeaderOffs.Clear();
        RoomStore.SpriteOffs.Clear(); RoomStore.SecretOffs.Clear(); RoomStore.TeleMsg.Clear(); RoomStore.TravelHi.Clear();
        RoomStore.ModBlocks.Clear(); RoomStore.ModTorches.Clear();

        void Add(int room, RoomDefinition d)
        {
            byte[] bytes = d.EncodeData(out int doorOffs, s_openSides.TryGetValue(room, out int open) ? open : 0);
            RoomStore.DataOffs[room] = (int)data.Length;
            RoomStore.DoorOffs[room] = (int)data.Length + doorOffs;
            data.Write(bytes);
            RoomStore.HeaderOffs[room] = (int)hdr.Length;
            hdr.Write(d.Header);
            RoomStore.SpriteOffs[room] = (int)spr.Length;
            spr.Write(d.EncodeSprites());
            RoomStore.SecretOffs[room] = (int)sec.Length;
            sec.Write(d.EncodeSecrets());
            RoomStore.TeleMsg[room] = d.Telepathy;
            if (d.TravelHigh.Any(h => h >= 0))
                RoomStore.TravelHi[room] = d.TravelHigh.Select(h => (byte)(h >= 0 ? h : room >> 8)).ToArray();
            if (room >= 0)
            {
                // (a game room's stay in the game's tables, unless its mod gave it others)
                bool ofGame = RoomStore.IsGameRoom(room);
                var blocks = d.Blocks.Select(b => b.Tile).ToArray();
                var torches = d.Torches.Select(t => t.Tile).ToArray();
                if (ofGame ? !blocks.SequenceEqual(GameBlocks(room).Select(b => b.Tile)) : blocks.Length != 0) RoomStore.ModBlocks[room] = blocks;
                if (ofGame ? !torches.SequenceEqual(GameTorches(room).Select(t => t.Tile)) : torches.Length != 0) RoomStore.ModTorches[room] = torches;
            }
        }

        foreach (var (room, d) in s_rooms)
            Add(room, d);
        // Rooms past the game's tables that no mod made read as one empty room, so the game reading a neighbour's
        // doors (Dungeon_LoadAdjacentRoomDoors) finds a valid list.
        bool ext = s_rooms.Keys.Any(r => r >= RoomStore.GameRooms);
        RoomStore.Empty = null;
        if (ext)
        {
            const int kEmpty = -1;
            Add(kEmpty, Empty());
            RoomStore.Empty = (RoomStore.DataOffs[kEmpty], RoomStore.DoorOffs[kEmpty], RoomStore.HeaderOffs[kEmpty],
                               RoomStore.SpriteOffs[kEmpty], RoomStore.SecretOffs[kEmpty]);
            foreach (var dict in new[] { RoomStore.DataOffs, RoomStore.DoorOffs, RoomStore.HeaderOffs, RoomStore.SpriteOffs, RoomStore.SecretOffs })
                dict.Remove(kEmpty);
            RoomStore.TeleMsg.Remove(kEmpty);
        }

        // Chests and hurting pits: the game's lists without the changed rooms, then the changed rooms'.
        var chests = new List<byte>();
        for (int i = 0; i + 2 < g.chests.Length; i += 3)
            if (!s_rooms.ContainsKey(BitConverter.ToUInt16(g.chests, i) & 0x7fff))
                chests.AddRange(g.chests.Skip(i).Take(3));
        var pits = new List<byte>();
        for (int i = 0; i + 1 < g.pits.Length; i += 2)
            if (!s_rooms.ContainsKey(BitConverter.ToUInt16(g.pits, i)))
                pits.AddRange(g.pits.Skip(i).Take(2));
        ModItemRegistry.ChestItems.Clear();
        foreach (var (room, d) in s_rooms)
        {
            for (int ci = 0; ci < d.Chests.Count; ci++)
                if (d.Chests[ci].ModItem is { } mi) ModItemRegistry.ChestItems[(room, ci)] = mi;
            foreach (var c in d.Chests)
            {
                int r = room | (c.IsBig ? 0x8000 : 0);
                chests.Add((byte)r); chests.Add((byte)(r >> 8)); chests.Add((byte)c.Item);
            }
            if (d.PitsHurt) { pits.Add((byte)room); pits.Add((byte)(room >> 8)); }
        }

        GameData.Instance.Assets.Replace("kDungeonRoom", data.ToArray());
        GameData.Instance.Assets.Replace("kDungeonRoomHeaders", hdr.ToArray());
        GameData.Instance.Assets.Replace("kDungeonSprites", spr.ToArray());
        GameData.Instance.Assets.Replace("kDungeonSecrets", sec.ToArray());
        GameData.Instance.Assets.Replace("kDungeonRoomChests", chests.ToArray());
        GameData.Instance.Assets.Replace("kDungeonPitsHurtPlayer", pits.ToArray());

        if (ext && RoomStore.ExtFlags == null)
        {
            RoomStore.ExtFlags = new Dictionary<int, ushort>();
            RoomStore.ExtPots = new Dictionary<int, ushort>();
        }
        RoomStore.UpdateObjects();   // a room defined while Link is in a dungeon has its blocks and torches at once
    }

    // ---- Save flags of rooms 0x140+ (opened doors, chests, keys...), kept with the game file ----

    internal void FlagsToFileData()
    {
        DungeonRegistry.Instance.ToFileData();
        if (RoomStore.ExtFlags != null)
            ModLoader.CoreFileData.Set("Rooms.Flags2", RoomStore.ExtFlags.ToDictionary(kv => kv.Key.ToString("x"), kv => kv.Value));
        if (RoomStore.ExtDoors.Count != 0 || ModLoader.CoreFileData.Has("Rooms.Doors"))
            ModLoader.CoreFileData.Set("Rooms.Doors", RoomStore.ExtDoors.ToDictionary(kv => kv.Key.ToString("x"), kv => kv.Value));
        if (RoomStore.ExtChestsOpen.Count != 0 || ModLoader.CoreFileData.Has("Rooms.Chests"))
            ModLoader.CoreFileData.Set("Rooms.Chests", RoomStore.ExtChestsOpen.ToDictionary(kv => kv.Key.ToString("x"), kv => kv.Value.Order().ToArray()));
    }

    internal void FlagsFromFileData()
    {
        DungeonRegistry.Instance.FromFileData();
        RoomStore.ExtChestsOpen.Clear();
        if (ModLoader.CoreFileData.Get<Dictionary<string, int[]>>("Rooms.Chests") is { } chests)
            foreach (var (k, v) in chests)
                RoomStore.ExtChestsOpen[Convert.ToInt32(k, 16)] = new HashSet<int>(v);
        RoomStore.ExtDoors.Clear();
        if (ModLoader.CoreFileData.Get<Dictionary<string, ulong>>("Rooms.Doors") is { } doors)
            foreach (var (k, v) in doors)
                RoomStore.ExtDoors[Convert.ToInt32(k, 16)] = v;   // (files saved before: the first 4 in save_dung_info)
        if (RoomStore.ExtFlags == null)
        {
            if (!ModLoader.CoreFileData.Has("Rooms.Flags2"))
                return;
            // (rooms made later, a mod's while Link plays: what is known of them is kept for them)
            RoomStore.ExtFlags = new Dictionary<int, ushort>();
            RoomStore.ExtPots = new Dictionary<int, ushort>();
        }
        RoomStore.ExtFlags.Clear();
        var f = ModLoader.CoreFileData.Get<Dictionary<string, ushort>>("Rooms.Flags2");
        if (f != null)
            foreach (var (k, v) in f)
                RoomStore.ExtFlags[Convert.ToInt32(k, 16)] = v;
        else if (ModLoader.CoreFileData.Get<ushort[]>("Rooms.Flags") is ushort[] old)   // files saved before the 0x200+ rooms
            for (int i = 0; i < old.Length; i++)
                if (old[i] != 0)
                    RoomStore.ExtFlags[RoomStore.GameRooms + i] = old[i];
        RoomStore.ClearExtPots();
    }
}
