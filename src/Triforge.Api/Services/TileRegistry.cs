using System;
using System.Collections.Generic;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>How the game treats a tile (its tile attribute): Link, enemies and shots all follow it.</summary>
public enum TileBehavior : byte
{
    /// <summary>Plain ground: nothing special.</summary>
    Floor = 0x00,
    /// <summary>A wall: nothing walks or flies through.</summary>
    Solid = 0x01,
    /// <summary>Tall grass, walked through.</summary>
    ThickGrass = 0x04,
    /// <summary>Deep water: Link swims in it once he has the flippers.</summary>
    DeepWater = 0x08,
    /// <summary>Shallow water, walked through.</summary>
    ShallowWater = 0x09,
    /// <summary>A floor that moves and carries Link along.</summary>
    MovingFloor = 0x0c,
    /// <summary>Spikes: they hurt Link.</summary>
    Spikes = 0x0d,
    /// <summary>Ice: Link slides on it.</summary>
    Ice = 0x0e,
    /// <summary>A pit: Link falls into it.</summary>
    Pit = 0x20,
}

/// <summary>The game's layer a mod's tile picture goes on (see <see cref="TileRegistry.SetPicture"/>).</summary>
public enum TileLayer
{
    /// <summary>The background (BG2: the overworld's ground, a room's floor and walls), under Link.</summary>
    Ground,
    /// <summary>The background with its high priority (over the sprites the game draws low, like the game's high walls).</summary>
    GroundHigh,
    /// <summary>The foreground (BG1: a room's upper layer, the overworld's overlays), under Link.</summary>
    Upper,
    /// <summary>The foreground with its high priority: over Link (roofs, tree tops, arches).</summary>
    Top,
}

/// <summary>
/// Tiles of the mods: behaviors and pictures, per 8-pixel tile, beyond the game's graphics and tile set.
/// - Behaviors, whatever the tile looks like: give tiles the behavior that matches a picture (a wall, water, a
///   pit, ice...). Outdoors they hold in the game's overworld or in a mod's world; in a room they are written into
///   the room's behavior table each time Link comes in. Any of the game's attribute values may be given.
/// - Pictures (<see cref="SetPicture"/>, <see cref="SetPictureInRoom"/>): any picture in true colors (no palette,
///   no video memory: any number of new tiles) made part of the game's background or foreground layer at a world
///   place, replacing the game's tile there: it scrolls, hides behind or over Link as the layer does.
/// </summary>
public sealed partial class TileRegistry
{
    /// <summary>The one TileRegistry (<c>Game</c> gives it).</summary>
    internal static readonly TileRegistry Instance = new();

    private TileRegistry() { }

    private readonly Dictionary<(ModWorld world, int x, int y), byte> s_outdoors = new();
    private readonly Dictionary<int, Dictionary<(int x, int y, bool upper), byte>> s_rooms = new();

    /// <summary>
    /// Outdoors: the 8-pixel tile at world pixel (x, y) (as Game.Link.X / Y) of a world (null: the game's overworld)
    /// behaves as <paramref name="behavior"/>; null puts the game's back.
    /// </summary>
    public void SetOutdoors(ModWorld world, int x, int y, TileBehavior? behavior)
    {
        var key = (world, x >> 3, y >> 3);
        if (behavior is TileBehavior b) s_outdoors[key] = (byte)b; else s_outdoors.Remove(key);
        UpdateOutdoorProbe();
    }

    // A plain field can have a road puzzle without a single custom tile.
    // Keep its dynamic collision installed for the lifetime of that map.
    private bool _roadCollisions;
    internal void RoadCollisions(bool enabled)
    {
        _roadCollisions=enabled;
        UpdateOutdoorProbe();
    }
    private void UpdateOutdoorProbe()
    {
        ModHost.World.OverworldTileAttr = s_outdoors.Count == 0 && !_roadCollisions && s_mapEdits.Count == 0 ? null : OutdoorsAttr;
    }

    /// <summary>
    /// What the 8-pixel tile at world pixel (x, y) of the place Link is in does (the game's or a mod's): outdoors
    /// anywhere in the area loaded, indoors in the room or any room joined to it (either level: water and pits win; one level alone:
    /// <see cref="BehaviorAt(int, int, int)"/>). Null where nothing is
    /// known (outside the area). Read only: e.g. to find ground to spawn on.
    /// </summary>
    public TileBehavior? BehaviorAt(int x, int y)
    {
        if (WorldRegistry.Instance.IsIndoors)
        {
            int offs = (y & 0x1f8) * 8 + ((x >> 3) & 63);
            byte a = Triforge.ZeldaGame.Ram.g_ram[0x12000 + offs], b = Triforge.ZeldaGame.Ram.g_ram[0x13000 + offs];
            if (ZeldaGame.DungBigRoom.TryAttr(x, y, 0, out byte farA) && ZeldaGame.DungBigRoom.TryAttr(x, y, 0x1000, out byte farB))
                (a, b) = (farA, farB);   // (in another room of a joined floor)
            return (TileBehavior)(b is 0x08 or 0x09 or 0x20 ? b : a);
        }
        int attr = ZeldaGame.OwExtTilemap.TileAttr(x, y);
        if (attr < 0)
            return null;
        if (ModHost.World.OverworldTileAttr != null)
            attr = ModHost.World.OverworldTileAttr(x, y, (byte)attr);
        return (TileBehavior)attr;
    }

    /// <summary>
    /// The same on one level of a room with two (<see cref="Actor.Floor"/>: 0 the upper, 1 the lower): what is there for one who stands
    /// on that level. In every room of a joined floor (<see cref="BigRoom"/>), as its doors, blocks and holes are now, whichever Link is
    /// in. Null outside of the room or the joined floor. Outdoors the level does not count.
    /// <code>
    /// bool isWall = Game.World.Tiles.BehaviorAt(Game.Link.X + 8, Game.Link.Y + 28, Game.Link.Floor) == TileBehavior.Solid;
    /// </code>
    /// </summary>
    public TileBehavior? BehaviorAt(int x, int y, int floor)
    {
        if (!WorldRegistry.Instance.IsIndoors)
            return BehaviorAt(x, y);
        int level = floor >= 1 ? 0x1000 : 0;
        if (ZeldaGame.DungBigRoom.TryAttr(x, y, level, out byte far))
            return (TileBehavior)far;
        if (((x ^ Ram.link_x_coord + 8) & ~0x1ff) != 0 || ((y ^ Ram.link_y_coord + 12) & ~0x1ff) != 0)
            return null;
        return (TileBehavior)Ram.g_ram[0x12000 + level + (y & 0x1f8) * 8 + ((x >> 3) & 63)];
    }

    /// <summary>Outdoors: a rectangle of 8-pixel tiles from world pixel (x, y), w x h tiles.</summary>
    public void SetOutdoors(ModWorld world, int x, int y, int w, int h, TileBehavior? behavior)
    {
        for (int ty = 0; ty < h; ty++)
            for (int tx = 0; tx < w; tx++)
                SetOutdoors(world, x + tx * 8, y + ty * 8, behavior);
    }

    /// <summary>
    /// In a room: the 8-pixel tile (x, y) (0-63, room tiles like RoomObject) of the lower layer (or the upper one)
    /// behaves as <paramref name="behavior"/> from the next time Link enters it; null puts the game's back.
    /// </summary>
    public void SetInRoom(RoomId room, int x, int y, TileBehavior? behavior, bool upper = false)
    {
        foreach (int r in RoomLinks.All((int)room)) SetInRoom(r, x, y, behavior, upper);
    }
    internal void SetInRoom(int room, int x, int y, TileBehavior? behavior, bool upper = false)
    {
        if (!s_rooms.TryGetValue(room, out var d))
            s_rooms[room] = d = new();
        if (behavior is TileBehavior b) d[(x & 63, y & 63, upper)] = (byte)b; else d.Remove((x & 63, y & 63, upper));
    }

    // ---- Pictures in the game's layers ----

    // Outdoors by world (null: the game's) and side (Dark World), in rooms by room: the tiles of each layer (BG1, BG2)
    // by world tile, as the PPU takes them.
    private readonly Dictionary<(ModWorld world, bool dark), Dictionary<long, Ppu.ExtBgTile>[]> s_outPictures = new();
    private readonly Dictionary<int, Dictionary<long, Ppu.ExtBgTile>[]> s_roomPictures = new();
    private int s_roomShown = -1, s_roomBefore = -1;

    /// <summary>
    /// Outdoors: a frame of a picture with its top left at world pixel (x, y) (multiples of 8, as Game.Link.X / Y) of a
    /// world (null: the game's overworld; <paramref name="darkWorld"/>: its Dark World side), on a layer of the
    /// game, replacing the game's tiles it covers (its transparent pixels show what is behind that layer). Any size
    /// (cut in 8 x 8 tiles). <paramref name="behavior"/>: the behavior of the tiles it covers (null: the game's).
    /// Placing another picture over it replaces those tiles; <see cref="ClearPicture"/> takes them away.
    /// </summary>
    public void SetPicture(ModWorld world, int x, int y, ModImage image, int frame = 0, TileLayer layer = TileLayer.Ground,
                                  TileBehavior? behavior = null, bool darkWorld = false)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!s_outPictures.TryGetValue((world, darkWorld), out var maps))
            s_outPictures[(world, darkWorld)] = maps = NewMaps();
        Place(maps, x, y, image, frame, layer);
        if (behavior != null)
            SetOutdoors(world, x, y, image.FrameWidth / 8, image.FrameHeight / 8, behavior);
    }

    /// <summary>
    /// In a room: a frame of a picture with its top left at room pixel (x, y) (multiples of 8; a room is 512 x 512),
    /// as <see cref="SetPicture"/>. <paramref name="behavior"/> goes to the tiles it covers in the layer's behavior
    /// table (the lower one for Ground, the upper one for Upper / Top) from the next time Link enters.
    /// </summary>
    public void SetPictureInRoom(RoomId room, int x, int y, ModImage image, int frame = 0, TileLayer layer = TileLayer.Ground,
                                        TileBehavior? behavior = null)
    {
        foreach (int r in RoomLinks.All((int)room)) SetPictureInRoom(r, x, y, image, frame, layer, behavior);
    }
    internal void SetPictureInRoom(int room, int x, int y, ModImage image, int frame = 0, TileLayer layer = TileLayer.Ground,
                                        TileBehavior? behavior = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!s_roomPictures.TryGetValue(room, out var maps))
            s_roomPictures[room] = maps = NewMaps();
        Place(maps, RoomRegistry.Instance.WorldX(room, x), RoomRegistry.Instance.WorldY(room, y), image, frame, layer);
        s_bigHead = -1;
        if (behavior != null)
            for (int ty = 0; ty < image.FrameHeight / 8; ty++)
                for (int tx = 0; tx < image.FrameWidth / 8; tx++)
                    SetInRoom(room, (x >> 3) + tx, (y >> 3) + ty, behavior, layer >= TileLayer.Upper);
    }

    /// <summary>Takes away the pictures' tiles of a w x h pixel rectangle outdoors (both layers): the game's show again.</summary>
    public void ClearPicture(ModWorld world, int x, int y, int w, int h, bool darkWorld = false)
    {
        if (s_outPictures.TryGetValue((world, darkWorld), out var maps))
            Clear(maps, x, y, w, h);
    }

    /// <summary>Takes away the pictures' tiles of a w x h pixel rectangle of a room (both layers).</summary>
    public void ClearPictureInRoom(RoomId room, int x, int y, int w, int h)
    {
        foreach (int r in RoomLinks.All((int)room)) ClearPictureInRoom(r, x, y, w, h);
    }
    internal void ClearPictureInRoom(int room, int x, int y, int w, int h)
    {
        if (s_roomPictures.TryGetValue(room, out var maps))
            Clear(maps, RoomRegistry.Instance.WorldX(room, x), RoomRegistry.Instance.WorldY(room, y), w, h);
        s_bigHead = -1;
    }

    // A big room's parts' pictures together (they are kept by world tile), made again when one changes.
    private Dictionary<long, Ppu.ExtBgTile>[] s_bigMaps;
    private int s_bigHead = -1;

    private Dictionary<long, Ppu.ExtBgTile>[] BigRoomPictures()
    {
        if (s_bigHead == DungBigRoom.Head)
            return s_bigMaps;
        Dictionary<long, Ppu.ExtBgTile>[] m = null;
        foreach (int r in DungBigRoom.ActiveParts)
            if (s_roomPictures.TryGetValue(r, out var p))
                m = m == null ? p : Merge(m, p);
        s_bigHead = DungBigRoom.Head;
        return s_bigMaps = m;
    }

    /// <summary>The tiles of BG1 and BG2 put in a room, to change (TiledPlace).</summary>
    internal Dictionary<long, Ppu.ExtBgTile>[] RoomTiles(int room)
    {
        s_bigHead = -1;
        return s_roomPictures.TryGetValue(room, out var maps) ? maps : s_roomPictures[room] = NewMaps();
    }

    /// <summary>The tiles of BG1 and BG2 put outdoors, to change (TiledPlace).</summary>
    internal Dictionary<long, Ppu.ExtBgTile>[] OutdoorTiles(ModWorld world, bool darkWorld) =>
        s_outPictures.TryGetValue((world, darkWorld), out var maps) ? maps : s_outPictures[(world, darkWorld)] = NewMaps();

    private Dictionary<long, Ppu.ExtBgTile>[] NewMaps() => [new(), new()];

    private void Place(Dictionary<long, Ppu.ExtBgTile>[] maps, int x, int y, ModImage image, int frame, TileLayer layer)
    {
        image.FrameOrigin(frame, out int sx, out int sy);
        var map = maps[layer >= TileLayer.Upper ? 0 : 1];
        bool high = layer == TileLayer.GroundHigh || layer == TileLayer.Top;
        var px = image.Pixels;
        for (int ty = 0; ty < image.FrameHeight / 8; ty++)
            for (int tx = 0; tx < image.FrameWidth / 8; tx++)
            {
                var t = new Ppu.ExtBgTile { Pixels = new ushort[64], High = high };
                for (int r = 0; r < 8; r++)
                    Array.Copy(px.Pixels, (sy + ty * 8 + r) * px.Width + sx + tx * 8, t.Pixels, r * 8, 8);
                map[Ppu.ExtBgKey((x >> 3) + tx, (y >> 3) + ty)] = t;
            }
    }

    // Reuse the four 8px buffers instead of allocating new ones every tick.
    internal void AdvanceBank(ModWorld world, int x, int y, ModImage image, int frame)
    {
        if (!s_outPictures.TryGetValue((world, false), out var maps)) return;
        for (int j=0;j<2;j++) for (int i=0;i<2;i++)
        {
            if (!maps[0].TryGetValue(Ppu.ExtBgKey((x>>3)+i,(y>>3)+j),out var tile) || tile.High) continue;
            for (int r=0;r<8;r++)
                Array.Copy(image.Pixels.Pixels,frame*256+(j*8+r)*16+i*8,tile.Pixels,r*8,8);
        }
    }

    private void Clear(Dictionary<long, Ppu.ExtBgTile>[] maps, int x, int y, int w, int h)
    {
        for (int ty = 0; ty < (h + 7) / 8; ty++)
            for (int tx = 0; tx < (w + 7) / 8; tx++)
                foreach (var m in maps)
                    m.Remove(Ppu.ExtBgKey((x >> 3) + tx, (y >> 3) + ty));
    }

    // Before the picture is drawn: the pictures of where Link is (in a room, also the one he leaves during the
    // scroll between them), with the world position of each layer's scroll.
    internal void ForDrawing(Ppu ppu)
    {
        Dictionary<long, Ppu.ExtBgTile>[] maps = null;
        if (WorldRegistry.Instance.IsIndoors)
        {
            int room = dungeon_room_index;
            if (room != s_roomShown)
            {
                s_roomBefore = s_roomShown;
                s_roomShown = room;
            }
            s_roomPictures.TryGetValue(room, out maps);
            if (DungBigRoom.Active)
                maps = BigRoomPictures();   // a big room: every part's pictures
            if (submodule_index != 0 && s_roomPictures.TryGetValue(s_roomBefore, out var before))
                maps = maps == null ? before : Merge(maps, before);
        }
        else
        {
            s_roomShown = -1;
            s_outPictures.TryGetValue((ModWorldRegistry.Instance.Current, savegame_is_darkworld != 0), out maps);
        }
        if(RegionScroll.Visible!=null && player_is_indoors==0)
        {
            if(maps==null)
                s_outPictures[(ModWorldRegistry.Instance.Current,false)]=maps=NewMaps();
            DrawNeighbors(maps);
        }
        else ClearNeighbors();
        ppu.extBgTiles = maps;
        if (maps == null)
            return;
        PlaceLayers(ppu);
    }

    private static void PlaceLayers(Ppu ppu)
    {
        ppu.extBgWorldX[0] = BG1HOFS_copy2;
        ppu.extBgWorldY[0] = BG1VOFS_copy2;
        ppu.extBgWorldX[1] = BG2HOFS_copy2;
        ppu.extBgWorldY[1] = BG2VOFS_copy2;
    }

    private Dictionary<long, Ppu.ExtBgTile>[] Merge(Dictionary<long, Ppu.ExtBgTile>[] a, Dictionary<long, Ppu.ExtBgTile>[] b)
    {
        var m = NewMaps();
        for (int i = 0; i < 2; i++)
        {
            foreach (var kv in b[i]) m[i][kv.Key] = kv.Value;
            foreach (var kv in a[i]) m[i][kv.Key] = kv.Value;
        }
        return m;
    }

    internal byte OutdoorTile(ModWorld world, int x, int y, byte fallback) =>
        s_outdoors.TryGetValue((world, x >> 3, y >> 3), out byte b) ? b : fallback;

    private byte OutdoorsAttr(int x, int y, byte attr) =>
        FieldTerrain.CrossingAttr(x,y,s_outdoors.TryGetValue((ModWorldRegistry.Instance.Current, x >> 3, y >> 3), out byte b) ? b
            : s_mapEdits.Count != 0 && EditOf(OwExtTilemap.Map16At(x, y), x, y, out var edit) && edit.Does is { } does ? (byte)does : attr);

    private int s_pendingRoom = -1;

    /// <summary>The room whose behaviors wait for it to be loaded, kept with a state (-1: none).</summary>
    internal int PendingRoom { get => s_pendingRoom; set => s_pendingRoom = value; }

    // ModHooks, when Link enters a room: its behaviors go over the game's once the room is fully loaded (the game
    // builds the room's behavior table during the transition).
    internal void RoomEntered(int room)
    {
        LooseEntered(room);
        s_pendingRoom = s_rooms.ContainsKey(room) || s_pieceLooks.ContainsKey(room) || s_roomEdits.Count != 0 ? room : -1;
    }

    // A part of a big room was loaded into WRAM (ZeldaGame/DungBigRoom.cs): its behaviors go over the game's.
    internal void ApplyRoomAttributes(int room)
    {
        ApplyEditedBehaviors(room);
        ApplyPieceBehaviors(room);
        if (s_rooms.TryGetValue(room, out var d))
            foreach (var ((x, y, upper), b) in d)
                if (!(s_ground.Contains((room, x, y, upper)) && RoomThings.StandsOn(y * 64 + x + (upper ? 0x1000 : 0))))   // (a block on a patch stays a block)
                    Set_dung_bg2_attr_table(y * 64 + x + (upper ? 0x1000 : 0), b);
        LooseGoneIn(room);
    }

    // What the ground of the patches does, in rooms (the rest of s_rooms is what a mod said of a tile itself).
    private readonly HashSet<(int Room, int X, int Y, bool Upper)> s_ground = new();

    // A block was pushed off its place there (world pixels): what a patch has there works.
    internal void BlockLeft(int x, int y)
    {
        int room = dungeon_room_index, at = RoomTileAt(room, x, y), floor = link_is_on_lower_level != 0 ? 0x1000 : 0;
        if (at < 0 || !s_rooms.TryGetValue(room, out var d)) return;
        foreach (int t in new[] { at, at + 1, at + 64, at + 65 })
            if ((t & 63) >= (at & 63) && t < 4096 && s_ground.Contains((room, t & 63, t >> 6, floor != 0)) && d.TryGetValue((t & 63, t >> 6, floor != 0), out byte b) && !RoomThings.StandsOn(t + floor))
                Set_dung_bg2_attr_table(t + floor, b);
    }

    internal void AfterFrame()
    {
        FollowBlocks();
        if (s_pendingRoom < 0 || !WorldRegistry.Instance.IsPlaying || !WorldRegistry.Instance.IsIndoors)
            return;
        if (dungeon_room_index == s_pendingRoom)
            ApplyRoomAttributes(s_pendingRoom);
        s_pendingRoom = -1;
    }
}
