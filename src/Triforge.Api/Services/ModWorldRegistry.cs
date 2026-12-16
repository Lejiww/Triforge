using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using A = Triforge.ZeldaGame.Assets;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The mods' worlds: creating them, warps from the game's overworld, which world Link is in. Link is in the
/// game's own overworld (null) at the start of a game file; flute, mirror and whirlpools bring him back to it.
/// </summary>
public sealed partial class ModWorldRegistry
{
    /// <summary>The one ModWorldRegistry (<c>Game</c> gives it).</summary>
    internal static readonly ModWorldRegistry Instance = new();

    private ModWorldRegistry() { }

    private readonly List<ModWorld> s_worlds = new();
    private readonly List<ModWorld.Warp> s_gameWarps = new();
    private readonly Host s_host = new();
    private ModWorld s_current;
    private (ModWorld world, int exit)? s_pending;


    /// <summary>Creates a world (call in Load). Its id is unique inside the mod.</summary>
    internal ModWorld Create(Mod mod, string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"Invalid world id '{id}'");
        if (s_worlds.Any(w => w.Mod == mod && w.Id == id))
            throw new ArgumentException($"World '{mod.Id}.{id}' already exists");
        var w = new ModWorld(mod, id, s_worlds.Count + 1);
        s_worlds.Add(w);
        ModHost.World.ModWorld = s_host;
        ModHost.World.OverworldDecoded ??= OverworldMap.Instance.OnDecoded;
        return w;
    }

    /// <summary>A world of the game data's own, of no mod (a map made in the GD Editor; a mod makes its own with ModContext.CreateWorld).</summary>
    public ModWorld CreateForData(string id, string name)
    {
        var w = new ModWorld(null, id, s_worlds.Count + 1) { Name = name };
        s_worlds.Add(w);
        ModHost.World.ModWorld = s_host;
        ModHost.World.OverworldDecoded ??= OverworldMap.Instance.OnDecoded;
        return w;
    }

    /// <summary>
    /// The way to tile (x, y) of an area of a world made ready without going (the game loading a file goes there:
    /// Module05_LoadFile then the overworld's load at the exit); Link arrives facing down, free at once.
    /// </summary>
    internal void Pend(ModWorld to, int area, int tileX, int tileY)
    {
        s_pending = (to, to != null ? to.AddExitNumber(area, tileX, tileY) : ExitRegistry.Instance.Add((AreaId)area, tileX, tileY).Number);
        s_arrivalFacing = (int)Facing.Down << 1;
        ModHost.World.ModWorld ??= s_host;
    }

    /// <summary>Every mod's world.</summary>
    public IReadOnlyList<ModWorld> All => s_worlds;

    /// <summary>The world Link is in, null for the game's own overworld.</summary>
    public ModWorld Current => s_current;

    /// <summary>Takes away the game overworld's warps (AddWarp) whose rectangle holds tile (x, y) of an area.</summary>
    public void RemoveWarp(AreaId area, int x, int y) =>
        s_gameWarps.RemoveAll(w => w.Area == (int)area && x >= w.X && x < w.X + w.Width && y >= w.Y && y < w.Y + w.Height);

    /// <summary>
    /// A warp in the game's own overworld: stepping into the rectangle (tiles) of a game area takes Link to a
    /// world (null: stays in the game's), arriving where exit <paramref name="exit"/> puts him.
    /// <paramref name="when"/>: the warp only works while it returns true.
    /// </summary>
    public void AddWarp(AreaId area, int x, int y, int width, int height, ModWorld to, Exit exit, Func<bool> when = null) => AddWarp(area, x, y, width, height, to, exit.Number, when);
    internal void AddWarp(AreaId area, int x, int y, int width, int height, ModWorld to, int exit, Func<bool> when = null)
    {
        s_gameWarps.Add(new ModWorld.Warp((int)area, x, y, width, height, to, exit, when));
        ModHost.World.ModWorld ??= s_host;
    }

    /// <summary>Takes Link to a world (null: the game's) at an exit, now (he must be walking around outdoors).</summary>
    public void Warp(ModWorld to, Exit exit) => Warp(to, exit.Number);
    internal void Warp(ModWorld to, int exit)
    {
        if (exit < 0 || exit >= ExitCount)
            throw new ArgumentOutOfRangeException(nameof(exit));
        s_pending = (to, exit);
        s_arrivalFacing = null;
        ModHost.World.ModWorld ??= s_host;
        // As the game leaves a dungeon: the iris closes, then the overworld loads (Module08) at the exit.
        saved_module_for_menu = 8;
        main_module_index = 15;
        submodule_index = 0;
        subsubmodule_index = 0;
        GameSound.Instance.PlayEffect(SoundEffect.Poof);
    }

    /// <summary>
    /// As <see cref="Warp(ModWorld, int)"/>, Link arriving facing <paramref name="facing"/> and free at
    /// once, as at the edge of an area, instead of walking out of a door (e.g. a gate or a passage between worlds).
    /// </summary>
    public void Warp(ModWorld to, Exit exit, Facing facing) => Warp(to, exit.Number, facing);
    internal void Warp(ModWorld to, int exit, Facing facing)
    {
        Warp(to, exit);
        s_arrivalFacing = (int)facing << 1;   // the game's 0 up, 2 down, 4 left, 6 right
    }

    private int? s_arrivalFacing;

    // A warp with the screen already black (a door's iris closed: DoorChoices): the area loads at once.
    internal void WarpNow(ModWorld to, int exit, Facing? facing)
    {
        if (facing is Facing f) Warp(to, exit, f);
        else Warp(to, exit);
        main_module_index = 8;
        submodule_index = 0;
        subsubmodule_index = 0;
    }

    /// <summary>Takes Link to tile (x, y) of an area of a mod's world (or of the game's overworld: to = null), now.</summary>
    public void Warp(ModWorld to, WorldCell area, int tileX, int tileY) =>
        Warp(to, to != null ? to.AddExitNumber(area, tileX, tileY) : ExitRegistry.Instance.Add((AreaId)area.Index, tileX, tileY).Number);

    /// <summary>Number of exits (the game's and the mods').</summary>
    public int ExitCount => (int)A.GetAssetSize(A.kExitDataRooms_idx) / 2;

    /// <summary>The game's exits: where each puts Link (to choose where warps arrive).</summary>
    public IEnumerable<WorldExit> Exits
    {
        get
        {
            var baseX = GameData.Instance.Tables.Get<ushort>("kOverworld_OffsetBaseX");
            var baseY = GameData.Instance.Tables.Get<ushort>("kOverworld_OffsetBaseY");
            for (int k = 0; k < ExitCount; k++)
            {
                int area = A.GetAssetU8(A.kExitData_ScreenIndex_idx, k);
                if ((area & 0x80) != 0)
                    continue;
                int a = area & 0x3f;
                yield return new WorldExit(k, area, (A.GetAssetU16(A.kExitData_XCoord_idx, k) - baseX[a]) / 16,
                                      (A.GetAssetU16(A.kExitData_YCoord_idx, k) - baseY[a]) / 16);
            }
        }
    }

    /// <summary>A game area (the Light World's layout) is large.</summary>
    internal bool IsLarge(int area) => A.GetAssetU8(A.kOverworldMapIsSmall_idx, area & 0x3f) == 0;

    // Warps: Link's feet in a warp's rectangle of the area he walks in.
    internal void AfterFrame()
    {
        if (s_pending != null || !WorldRegistry.Instance.IsPlaying || WorldRegistry.Instance.IsIndoors || main_module_index != 0x09)
            return;
        var warps = s_current != null ? s_current.Warps : s_gameWarps;
        if (warps.Count == 0)
            return;
        int area = overworld_screen_index & (s_current != null ? 0x3f : 0xff);
        // The area's top left (in a mod's area larger than 2 x 2 the map's base is its window's, see OwBigArea).
        int baseX = s_current != null ? ModWorld.AreaX(area) : overworld_offset_base_x << 3;
        int baseY = s_current != null ? ModWorld.AreaY(area) : overworld_offset_base_y;
        int tx = (link_x_coord + 8 - baseX) / 16, ty = (link_y_coord + 12 - baseY) / 16;
        foreach (var w in warps)
            if (w.Area == area && tx >= w.X && tx < w.X + w.Width && ty >= w.Y && ty < w.Y + w.Height && (w.When?.Invoke() ?? true))
            {
                Warp(w.To, w.Exit);
                return;
            }
    }

    // ModHooks: an area of a world was shown (for its map screen).
    internal void AreaEntered(int area)
    {
        if (s_current != null)
            s_current.Visited.Add(s_current.Head[area & 0x3f]);
    }

    // Which world Link is in and the areas he has seen go with the game file and save states.
    internal void Save()
    {
        ModLoader.CoreFileData.Set("World", s_current?.FullId);
        if (s_worlds.Any(w => w.Visited.Count != 0) || ModLoader.CoreFileData.Has("Worlds.Visited"))
            ModLoader.CoreFileData.Set("Worlds.Visited", s_worlds.ToDictionary(w => w.FullId, w => w.Visited.Order().ToArray()));
    }

    internal void Load()
    {
        string id = ModLoader.CoreFileData.Get<string>("World");
        s_current = id == null ? null : s_worlds.FirstOrDefault(w => w.FullId == id);
        s_pending = null;
        var visited = ModLoader.CoreFileData.Get<Dictionary<string, int[]>>("Worlds.Visited");
        foreach (var w in s_worlds)
        {
            w.Visited.Clear();
            if (visited != null && visited.TryGetValue(w.FullId, out var v))
                w.Visited.UnionWith(v);
        }
    }

    internal void NewFile()
    {
        s_current = null;
        s_pending = null;
        foreach (var w in s_worlds)
            w.Visited.Clear();
        Save();
    }

    // Link walks out of a world's edge toward a cell it does not have: to the world joined there, else he stays.
    private bool LeaveByEdge(int cell, int dir)
    {
        var w = s_current;
        int area = w.Head[overworld_screen_index & 0x3f];
        var side = dir switch { 0 => Facing.Right, 1 => Facing.Left, 2 => Facing.Down, _ => Facing.Up };
        int baseX = ModWorld.AreaX(area), baseY = ModWorld.AreaY(area);
        if (w.Joins.TryGetValue((area, side), out var j) && s_pending == null)
        {
            // The same place along the edge, on the other side of the joined area.
            var (toW, toH) = j.to != null ? j.to.AreaSize(j.area) : IsLarge(j.area) ? (2, 2) : (1, 1);
            int tilesX = toW * 32, tilesY = toH * 32;
            int along = dir < 2 ? (link_y_coord + 12 - baseY) / 16 : (link_x_coord + 8 - baseX) / 16;
            along = Math.Clamp(along, 1, (dir < 2 ? tilesY : tilesX) - 2);
            int tx = dir == 0 ? 1 : dir == 1 ? tilesX - 2 : along, ty = dir == 2 ? 1 : dir == 3 ? tilesY - 3 : along;
            Warp(j.to, j.area, tx, ty);
            return false;
        }
        // The edge holds: Link stays just inside it (where the game would have started the transition).
        int bound = overworld_right_bottom_bound_for_scroll;
        switch (dir)
        {
            case 0: link_x_coord = (ushort)(baseX + OwBigArea.BoundX((ushort)bound) + 3); break;   // the X bound: the area's width
            case 1: link_x_coord = (ushort)(baseX + 6); break;
            case 2: link_y_coord = (ushort)(baseY + bound - 1); break;
            default: link_y_coord = (ushort)(baseY + 4); break;
        }
        return false;
    }

    private readonly ushort[] s_filtered = new ushort[128];   // colors written by the last filter pass | 0x8000

    private sealed class Host : IModWorldHost
    {
        public bool Active => Instance.s_current != null;
        public int PropsArea(int area) => Instance.s_current.LookFrom[Instance.s_current.Head[area & 0x3f]];
        public int MapArea(int cell) => Instance.s_current.MapFrom[cell & 0x3f];
        public int AreaKey(int area) => Instance.s_current.Head[area & 0x3f] + Instance.s_current.Number * 0x100;
        public byte IsSmall(int area) => (byte)(Instance.s_current.IsLarge(area & 0x3f) ? 0 : 1);
        public int AreaHead(int cell) => Instance.s_current.Head[cell & 0x3f];
        public int AreaWidth(int cell) => Instance.s_current.AreaW[Instance.s_current.Head[cell & 0x3f]];
        public int AreaHeight(int cell) => Instance.s_current.AreaH[Instance.s_current.Head[cell & 0x3f]];
        public int AreaPixelWidth(int cell) => Instance.s_current.PixelWidth(cell);
        public int AreaPixelHeight(int cell) => Instance.s_current.PixelHeight(cell);
        public int MusicOf(int area) =>
            Instance.s_current.Music.TryGetValue(Instance.s_current.Head[area & 0x3f], out var t) ? (int)t : -1;

        public int SecretAt(int head, int x, int y) =>
            Instance.s_current.Secrets.TryGetValue((Instance.s_current.Head[head & 0x3f], x, y), out var k) ? (int)k : -1;

        public IReadOnlyList<(int X, int Y, byte Type)> AreaSprites(int head) => Instance.s_current.Sprites[Instance.s_current.Head[head & 0x3f]];

        public int SwitchAreaOffset(int dir, int cell)
        {
            // kSwitchAreaTab1 made from the layout: where the map loading starts in the area entered, by the place
            // of the cell in it (a large area's lower half, right half).
            var w = Instance.s_current;
            int c = cell & 0x3f, h = w.Head[c];
            bool large = w.IsLarge(h), lower = large && (c >> 3) != (h >> 3), right = large && (c & 7) != (h & 7);
            return dir switch
            {
                0 => 0x60 + (lower ? 0x1000 : 0),
                1 => (large ? 0x80 : 0x40) + (lower ? 0x1000 : 0),
                2 => 0x1800 + (right ? 0x40 : 0),
                _ => (large ? 0x2000 : 0x1000) + (right ? 0x40 : 0),
            };
        }

        public bool EnterCell(int cell, int dir)
        {
            var w = Instance.s_current;
            // The cell must be the neighbour of Link's on that side (the game's arithmetic wraps rows and columns
            // at the grid's edges).
            int from = (current_area_of_player >> 1) & 0x3f;
            int fx = from & 7, fy = from >> 3, cx = cell & 7, cy = cell >> 3;
            bool neighbour = dir switch
            {
                0 => cx == fx + 1 && cy == fy,
                1 => cx == fx - 1 && cy == fy,
                2 => cy == fy + 1 && cx == fx,
                _ => cy == fy - 1 && cx == fx,
            };
            if (neighbour && w.InWorld(cell))
                return true;
            return Instance.LeaveByEdge(cell, dir);
        }

        public void Palette()
        {
            var w = Instance.s_current;
            int area = w.Head[overworld_screen_index & 0x3f];
            // The game loads an area's colors in two steps (base, then the area's own): a color filtered already (the
            // value the last pass wrote) is not filtered again.
            if (w.Filters.TryGetValue(area, out var f) || w.Filters.TryGetValue(-1, out f))
                for (int i = 0; i < 128; i = i == 0 ? 32 : i + 1)
                {
                    ushort c = Get_aux_palette_buffer(i);
                    if (Instance.s_filtered[i] == (c | 0x8000))
                        continue;
                    uint rgba = 0xff000000u | (uint)(c >> 10 & 31) << 19 | (uint)(c >> 5 & 31) << 11 | (uint)(c & 31) << 3;
                    uint o = f(i, rgba);
                    ushort n = (ushort)((o >> 3 & 31) | (o >> 11 & 31) << 5 | (o >> 19 & 31) << 10);
                    Set_aux_palette_buffer(i, n);
                    Instance.s_filtered[i] = (ushort)(n | 0x8000);
                }
            foreach (int key in new[] { -1, area })
                if (w.Colors.TryGetValue(key, out var d))
                    foreach (var (i, c) in d)
                        Set_aux_palette_buffer(i, c);
        }

        public (int x, int y, bool dark)? GameMapPoint() => Instance.s_current?.GameMapAt;

        public void OpenMap()
        {
            if (!ModScreens.Instance.IsOpen)
                ModScreens.Instance.Open(new WorldMapScreen(Instance.s_current));
        }

        public int? PeekArrivalFacing() => Instance.s_arrivalFacing;

        public int? TakeArrivalFacing()
        {
            int? f = Instance.s_arrivalFacing;
            Instance.s_arrivalFacing = null;
            return f;
        }

        public int? TakePendingExit()
        {
            if (Instance.s_pending is not var (world, exit))
                return null;
            Instance.s_pending = null;
            Instance.s_current = world;
            // The game's worlds keep their light / dark side; a mod's world is on the Light World's side.
            int area = A.GetAssetU8(A.kExitData_ScreenIndex_idx, exit);
            savegame_is_darkworld = (byte)(world == null ? area & 0x40 : 0);
            Instance.Save();
            return exit;
        }

        public bool PlayFlute()
        {
            var w = Instance.s_current;
            if (w == null || w.FluteSpots.Count == 0) return false;
            w.ChooseFluteSpot();
            return true;
        }

        public bool UseMirror()
        {
            var w = Instance.s_current;
            if (w?.MirrorSide is not { } other) return false;
            int cell = overworld_area_index & 0x3f, head = w.Head[cell];
            var link = PlayerCharacter.Instance;
            int tx = (link.X - ModWorld.AreaX(head)) / 16, ty = (link.Y + 8 - ModWorld.AreaY(head)) / 16;
            if (!other.IsArea(other.Head[head])) return false;
            Instance.Warp(other, other.Head[head], tx, ty);
            return true;
        }

        public void Leave()
        {
            if (Instance.s_current == null)
                return;
            Instance.s_current = null;
            Instance.Save();
        }
    }
}
