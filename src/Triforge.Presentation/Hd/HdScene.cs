using System.Collections.Generic;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using Triforge.Engine;

namespace Triforge.Presentation.Hd;

/// <summary>
/// What the HD passes need to know of the game for the picture the PPU just drew, and nothing they can work out from
/// its pixels: where the picture is (outdoors, a dark room, the rain...), the world's 8 x 8 tiles around it (water,
/// chests), each row's world position, Link's lantern, the characters that get a contact shadow or a reflection, and
/// the colors seen often on the water. Read from the game's RAM and the PPU's captures, never written; a few
/// thousand steps at most (no loop over every pixel). The GPU makes the maps from it (Host/Rendering/HdPrep.cs).
/// </summary>
internal static class HdScene
{
    // ---- where the picture is

    public static bool DarkRoom, Outdoors, Indoors, DarkWorld, LostWoods, Raining;
    /// <summary>Link is inside (player_is_indoors, also while a house's spotlight closes): a chest's gold is no fire.</summary>
    public static bool Chests;
    /// <summary>Under the bridge (special area 0x80, x 0x100 and up): outdoors, but no rain falls there.</summary>
    public static bool Sheltered => overworld_area_index == 0x80 && link_x_coord >= 0x100;
    /// <summary>The picture in Super Nintendo pixels (256 + the side space, 224 or 240 lines).</summary>
    public static int Width, Height;
    /// <summary>World position (Super Nintendo pixels) of the picture's top-left pixel (the picture's camera).</summary>
    public static float WorldLeft, WorldTop;
    /// <summary>The game frame of the scene, and the place it shows (a room, or 0x10000 + an area): the flames' light is
    /// smoothed from one frame to the next in the same place (HdPrep), started afresh in another.</summary>
    public static int Frame, Place;

    /// <summary>
    /// The module of the place the picture shows: under a menu, the one it opened on; while the game's spotlight closes
    /// on a door or opens past it (modules 0x0F and 0x10), the room's (7) or the overworld's (9): the light, the night
    /// and the weather there stay as they are until the picture is black, and are there as it opens.
    /// </summary>
    private static int ShownModule()
    {
        int mod = main_module_index == 14 ? saved_module_for_menu : main_module_index;
        return mod is 0x0f or 0x10 ? player_is_indoors != 0 ? 7 : 9 : mod;
    }

    /// <summary>The game's spotlight closes on a door or opens past it (its window over every layer: SpotlightInternal).</summary>
    public static bool Spotlight => W12SEL_copy == 0x33 && TMW_copy != 0;

    // (the world map's screen: not the overworld's picture)
    private static bool OnMapScreen => ZeldaRtl.XMapShown || ZeldaRtl.FluteMapShown;

    /// <summary>A dark room is being played (the game would draw its lantern cone).</summary>
    public static bool InDarkRoom()
    {
        bool live = InDarkRoomLive();
        UpdateHold(live);
        return s_hold ? s_heldDark : live;
    }

    // Port (HD lights): a room's light kept through a transition until the screen is black. The game clears its lit
    // torches and its darkness on a transition's first frame (ResetTransitionPropsAndAdvanceSubmodule) while the room
    // left is still shown, its own colors fading slowly: read live, the next room's light fell on it at once.
    private static bool s_hold, s_released, s_heldDark;
    private static int s_heldTorches;

    // Between two lit rooms nothing gets black: the light of the one left becomes the next one's little by little, from the
    // moment the next room is loaded, as the picture scrolls (at once, the whole room flashed when the scroll ended).
    private const int kLightFrames = 40;
    private static int s_lightFrom, s_lightAt;     // the torches more (or fewer) than the room's, and since which frame

    // The lit torches the light is made of (the held room's through a transition, then on the way to the next one's).
    private static float LitTorches => s_hold ? s_heldTorches
        : dung_num_lit_torches + (s_lightFrom != 0 && Frame - s_lightAt is >= 0 and < kLightFrames and var since ? s_lightFrom * (1f - since / (float)kLightFrames) : 0f);

    // The held light let go: the next room's is reached little by little.
    private static void LetLightGo()
    {
        s_lightFrom = s_heldTorches - dung_num_lit_torches;
        s_lightAt = Frame;
    }

    private static void UpdateHold(bool dark)
    {
        if (main_module_index == 7 && submodule_index is 0 or 0x0a)
        {
            // played (a torch lit or burning out: 0x0A): the light as it is
            if (s_hold)
                LetLightGo();
            s_hold = s_released = false;
            s_heldDark = dark;
            s_heldTorches = dung_num_lit_torches;
            return;
        }
        if (main_module_index != 7)
        {
            s_hold = false;   // (the menus show the room as it was; another module, its own light)
            if (main_module_index != 14)
                s_released = true;   // a room entered from outside is lit as it is from its first frame, not as the last one was
            return;
        }
        if (!s_hold && !s_released)
            s_hold = true;   // a transition's first frame
        // black: the brightness down (stairs, falls), or a door's palette fade done (Module07_02_FadedFilter, rooms
        // asking for darkness); a transition with neither keeps the light until it ends
        var ppu = ZeldaRtl.Env.ppu;
        bool black = ppu != null && ppu.enhFade <= 0f ||
                     submodule_index == 2 && subsubmodule_index >= 3 && (dung_want_lights_out | dung_want_lights_out_copy) != 0;
        if (s_hold && black)
        {
            s_hold = false;
            s_released = true;
            s_lightFrom = 0;
        }
        else if (s_hold && submodule_index == 2 && subsubmodule_index >= 3)
        {
            LetLightGo();   // the next room is loaded, both lit: it scrolls in
            s_hold = false;
            s_released = true;
        }
    }

    private static bool InDarkRoomLive()
    {
        if (ShownModule() != 7)
            return false;
        if (hdr_dungeon_dark_with_lantern != 0)
        {
            s_wasDark = true;
            return true;
        }
        if (main_module_index != 7 || submodule_index == 0)
        {
            s_wasDark = false;   // played as the game shows it: not dark
            return false;
        }
        // between two rooms (a door, stairs), the lantern on, the room left dark: the game keeps its darkness and cone
        // through the transition (hdr_dungeon_dark_with_lantern cleared as the next room loads), so the HD light too. A
        // room the game shows lit (its header asking for darkness or not) stays lit through it.
        return s_wasDark && GameHost.World.LampLights(link_item_torch != 0) && (dung_want_lights_out | dung_want_lights_out_copy) != 0;
    }

    // The room was dark when last played (the game's hdr_dungeon_dark_with_lantern).
    private static bool s_wasDark;

    /// <summary>A mod draws the story's rainy night itself (<see cref="SkyFx.HideGameRain"/>) and Link is outdoors
    /// under it (as OverworldOverlay_HandleRain decides, Misery Mire's rain aside): the game's overlay not drawn.</summary>
    public static bool GameRainHidden()
    {
        // (without the HD passes nothing would draw it: a mod's sky, or the HD atmosphere's own rain)
        if (!(SkyFx.HideGameRain || Config.Instance.EnhAtmosphere) || !GameHost.PortAdditions) return false;
        return OwExtTilemap.IsOverworld(ShownModule()) && !OnMapScreen
            && (byte)overworld_screen_index != 0x70 && GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2);
    }

    /// <summary>
    /// The story's stormy night outdoors drawn by the HD atmosphere alone (no mod's sky): the game's rain overlay not
    /// drawn (<see cref="GameRainHidden"/>), the HD rain falling, a real night over the world and the lightning at the
    /// game's own moments (its thunder heard as it is).
    /// </summary>
    public static bool StormOutside() => !SkyFx.HideGameRain && GameRainHidden();

    private static int s_outdoors;   // the game's frames since Link came out

    /// <summary>The night of <see cref="StormOutside"/>: how dark (GradeFx.Darkness's scale).</summary>
    public const float kStormDarkness = 1.5f;

    /// <summary>
    /// The lightning of <see cref="StormOutside"/> this game frame, from the last one's: at the moments the game's
    /// overlay flashes (OverworldOverlay_HandleRain: frames 3-4, 36-43 with its thunder, 88-89 of its counter), a
    /// strike's flicker; between them, dying away. None in the first moments outdoors: as Link comes out it would pass for
    /// the day.
    /// </summary>
    public static float StormLightning(float last)
    {
        if (main_module_index is not (9 or 14))
            s_outdoors = 0;
        if (!StormOutside() || main_module_index != 9)
            return 0f;
        if (++s_outdoors < 120)
            return 0f;
        int f = frame_counter;
        float now = f is 3 or 4 ? 0.30f
                  : f is >= 36 and <= 43 ? (f is 36 or 37 ? 0.55f : f is 38 or 39 ? 0.25f : f is 40 or 41 ? 0.45f : 0.30f)
                  : f is 88 or 89 ? 0.28f : 0f;
        return System.Math.Max(now * SkyFx.FlashScale, last * 0.82f);
    }

    /// <summary>
    /// A mod's sky is overcast (<see cref="SkyFx.CloudCover"/> 0.95 or more: rain, storm, snow) and Link is in the
    /// Lost Woods under their sunlit canopy (overlay 0x9E, the sun's patches through the leaves, made by the color
    /// math): no sun, the overlay not drawn (the woods' HD mist stays).
    /// </summary>
    public static bool SunHidden()
    {
        if (SkyFx.CloudCover is not float cc || cc < 0.95f) return false;
        return OwExtTilemap.IsOverworld(ShownModule()) && !OnMapScreen && (byte)overlay_index == 0x9e;
    }

    // ---- the world around the picture

    /// <summary>Each picture row's world position: x of the picture's column 0, y (BG2's scroll on that line).</summary>
    public static float[] Rows = new float[0];
    /// <summary>
    /// The world's 8 x 8 tiles under the picture, <see cref="TileColumns"/> x <see cref="TileRows"/> from world tile
    /// (<see cref="TileLeft"/>, <see cref="TileTop"/>): byte 0 = water (1 shallow, 2 deep), byte 1 = 255 a chest.
    /// </summary>
    public static uint[] Tiles = new uint[0];
    public static int TileLeft, TileTop, TileColumns, TileRows;
    private const int kMaxTileColumns = 128, kMaxTileRows = 64;
    /// <summary>The columns the PPU drew (past the room's or the area's edge the side space stays black).</summary>
    public static int DrawnFrom, DrawnTo;

    // ---- lights

    /// <summary>Link's lantern on the picture: its middle, the way he faces, r1, r2, strength, the ambient light and flicker.</summary>
    public static float LightX, LightY, FaceX, FaceY, LightR1, LightR2, LightStrength, Ambient, Flicker;

    /// <summary>The sun's light, 0 night .. 1 day (Game.Time's sun: the mod that makes time pass sets it; 1 without one).</summary>
    public static float SunLight = 1;
    /// <summary>
    /// A house during the story's stormy night (Link's house as the game starts, until the rain stops): no sun at its
    /// windows but the moon's cold light on the floor by them, the rain running down their panes, and now and
    /// then the lightning pouring in, the thunder heard a moment later, muffled by the walls. With the HD lights and the
    /// room ambience only.
    /// </summary>
    public static bool StormNight;
    /// <summary>The lightning's light on this picture: 0 none, up to about 1.5 at a strike's first flash.</summary>
    public static float Lightning;
    /// <summary>What the house's windows let in (HdPrep's SunLight): the sun by day; the moon and the lightning in the storm.</summary>
    public static float WindowLight = 1;

    /// <summary>
    /// The windows of the house Link is in (its wall decor: [N] 0x3A/0x3B on the walls above and below, [W] 0x76/0x77 on
    /// the walls left and right), each in the picture: x, y where the daylight comes in, and the way it goes (dx, dy).
    /// </summary>
    public static readonly List<(float X, float Y, float Dx, float Dy)> Windows = new();
    public const int kMaxWindows = 12;
    /// <summary>The glass of each of <see cref="Windows"/> in the stormy night: its color's place in CGRAM (-1: not seen yet).</summary>
    public static readonly List<int> Glass = new();
    private static readonly List<(int Seen, int Color)> s_glass = new();   // of the room's windows: from the picture that showed the most of it
    private static int s_windowsRoom = -1;
    private static readonly List<(int X, int Y, int Dx, int Dy)> s_roomWindows = new();   // world pixels
    private static readonly HashSet<int> s_roomChests = new();   // the room's tiles (y * 64 + x) its chests are on, open or not

    /// <summary>A lit room in the dim light of the option Room ambience (Config.EnhAmbience): lit as a dark room is, softer.</summary>
    public static bool Ambience;

    /// <summary>The lights pass lights the picture itself (a dark room, or a lit one under the ambience).</summary>
    public static bool Lit => DarkRoom || Ambience;
    /// <summary>The contact shadows: the oval's middle on the picture and the character's level (4p + 2).</summary>
    public static readonly List<(float X, float Y, int Level)> Shadows = new();

    // ---- water

    /// <summary>The picture shows water tiles: <see cref="WaterPixels"/> of its pixels (the shore tiles' aside).</summary>
    public static bool HasWater;

    /// <summary>
    /// In a room, the water is drawn on BG1 (some rooms) rather than BG2: the layer with the more pixels on the water's
    /// tiles. Only that layer's pixels are water: the other's drawn over the water's tiles (a pool's rim, a wall) stay
    /// as they are.
    /// </summary>
    public static bool WaterOnBg1;
    public static int WaterPixels;
    /// <summary>The colors seen often on the water tiles (RGB), the shore tiles' pixels that show water are of them.</summary>
    public static readonly List<(byte R, byte G, byte B)> WaterColors = new();
    public const int kMaxWaterColors = 32;
    /// <summary>The characters mirrored under their feet: columns left .. right, the feet's row, the height mirrored.</summary>
    /// <summary>The characters mirrored on the water: their box, the row of the water under them (Feet), the height
    /// mirrored, and the rows above Feet left out (Gap: a character floating, its shadow on the water not mirrored).</summary>
    public static readonly List<(int Left, int Right, int Feet, int Height, int Gap)> Mirrors = new();
    public const int kMaxMirrors = 18, kMaxShadows = 16;

    /// <summary>
    /// The scene of the picture just drawn. <paramref name="pixels"/>: the picture (BGRA bytes, <paramref name="scale"/>
    /// times the Super Nintendo size), read only on the water tiles.
    /// </summary>
    public static void Update(Ppu ppu, int height, int frame, byte[] pixels, int pitch, int scale,
                              bool water, bool lights, bool shadows, bool reflections)
    {
        int e = ppu.extraLeftRight;
        Width = 256 + 2 * e;
        Height = height;
        DarkRoom = InDarkRoom();
        int mod = ShownModule();
        // a room shown while it is entered (a hole fallen down: 0x11, a door's fade in: 0x06) is a room already: its
        // water and lights from the first picture, not once Link lands
        Indoors = mod == 7 || mod is 0x06 or 0x11 && player_is_indoors != 0;
        Ambience = !DarkRoom && Indoors && Config.Instance.EnhAmbience && GameHost.PortAdditions;
        Outdoors = OwExtTilemap.IsOverworld(mod) && !OnMapScreen;
        int area = overworld_screen_index & 0xff;
        DarkWorld = Outdoors && (area & 0x40) != 0;
        LostWoods = Outdoors && (area & 0x3f) == 0x00;
        // As OverworldOverlay_HandleRain decides it (the story's rain rule: mods may turn it off or on).
        Raining = Outdoors && (area == 0x70 || GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2)) && (Get_save_ow_event_info(0x70) & 0x20) == 0
            && !(SkyFx.HideGameRain && GameRainHidden());   // a mod's rain instead (the HD atmosphere's: its own drops)
        Frame = frame;
        StormNight = Ambience && Indoors && cur_palace_index_x2 == 0xff && lights
            && GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2) && (Get_save_ow_event_info(0x70) & 0x20) == 0;
        UpdateStorm(frame);
        Place = Indoors ? dungeon_room_index : 0x10000 | overworld_screen_index;
        WorldLeft = BG2HOFS_copy2 + MotionSmoothing.CamDX + ppu.viewShiftX - e;
        WorldTop = BG2VOFS_copy2 + MotionSmoothing.CamDY - ppu.viewShiftY + 1;
        Chests = lights && player_is_indoors != 0;
        DrawnFrom = e - ppu.extraLeftCur;
        DrawnTo = e + 256 + ppu.extraRightCur;

        // the water is read on the overworld's map and in rooms only
        bool waterHere = water && (Indoors || Outdoors && OwExtTilemap.Active);
        UpdateRows(ppu, waterHere);
        if (waterHere && Indoors)
            WaterLevel.Update(ppu);
        if (Indoors && RoomTiles.Update())
        {
            s_chestsLeft.Clear();
            s_chestsLeft.UnionWith(s_chestTiles);
        }
        UpdateTiles(waterHere, Chests);
        HasWater = false;
        WaterPixels = 0;
        WaterColors.Clear();
        Mirrors.Clear();
        if (waterHere)
        {
            FindWaterColors(ppu, pixels, pitch, scale);
            if (HasWater)
                FindShoresBeyond(ppu);
            if (HasWater && reflections)
                FindMirrors(ppu);
            if (HasWater)
                FindRipples();
        }
        Shadows.Clear();
        if (lights)
        {
            UpdateLantern(ppu, frame);
            FiresBeyond.Find(ppu);
            if (shadows)
                FindShadows(ppu);
        }
    }

    // Each row's world position, as the PPU drew it (the water is read where the background was drawn on each line).
    private static void UpdateRows(Ppu ppu, bool water)
    {
        if (Rows.Length != Height * 2)
            Rows = new float[Height * 2];
        int e = ppu.extraLeftRight, sx = ppu.viewShiftX, sy = ppu.viewShiftY;
        for (int row = 0; row < Height; row++)
        {
            int camX = (Indoors ? BG2HOFS_copy2 : ppu.extWorldX) + MotionSmoothing.CamDX, camY = (Indoors ? BG2VOFS_copy2 : ppu.extWorldY) + MotionSmoothing.CamDY;
            int wx0 = camX + (((ppu.enhBg2H[row] - camX) << 22) >> 22);
            int wy0 = camY + (((ppu.enhBg2V[row] - camY) << 22) >> 22);
            Rows[row * 2] = wx0 - e + sx;
            Rows[row * 2 + 1] = wy0 + row + 1 - sy;
        }
    }

    // The tiles under the picture: those the rows show (water) and the picture's own place (chests).
    private static void UpdateTiles(bool water, bool chests)
    {
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        void Cover(float x0, float x1, float y0, float y1)
        {
            left = System.Math.Min(left, (int)System.Math.Floor(x0 / 8));
            right = System.Math.Max(right, (int)System.Math.Floor(x1 / 8));
            top = System.Math.Min(top, (int)System.Math.Floor(y0 / 8));
            bottom = System.Math.Max(bottom, (int)System.Math.Floor(y1 / 8));
        }
        if (water)
            for (int row = 0; row < Height; row++)
                Cover(Rows[row * 2] + DrawnFrom, Rows[row * 2] + DrawnTo - 1, Rows[row * 2 + 1], Rows[row * 2 + 1]);
        if (chests)
            Cover((int)WorldLeft, (int)WorldLeft + Width - 1, (int)WorldTop - 1, (int)WorldTop - 2 + Height);
        if (left > right)
        {
            TileColumns = TileRows = 0;
            return;
        }
        TileLeft = left;
        TileTop = top;
        TileColumns = System.Math.Min(right - left + 1, kMaxTileColumns);
        TileRows = System.Math.Min(bottom - top + 1, kMaxTileRows);
        if (right - left + 1 > kMaxTileColumns || bottom - top + 1 > kMaxTileRows)
            Diagnostics.GameLog.LogOnce("hdtiles", $"HD scene: the picture's rows span {right - left + 1} x {bottom - top + 1} tiles, more than the {kMaxTileColumns} x {kMaxTileRows} kept");
        if (Tiles.Length < TileColumns * TileRows)
            Tiles = new uint[kMaxTileColumns * kMaxTileRows];
        if (chests)
            FindChests();
        for (int ty = 0; ty < TileRows; ty++)
            for (int tx = 0; tx < TileColumns; tx++)
            {
                int wx = (TileLeft + tx) * 8, wy = (TileTop + ty) * 8;
                uint t = 0;
                if (water)
                {
                    int attr = Indoors ? RoomTileAttr(wx, wy) : OwExtTilemap.TileAttr(wx, wy);
                    t = attr == 0x08 ? 2u : attr == 0x09 ? 1u : 0u;
                }
                if (chests && IsChest(wx, wy))
                    t |= 0xff00;
                Tiles[ty * TileColumns + tx] = t;
            }
    }

    // A water tile next to a tile that is not water, on its sides or at its corners (a pool's inner corner has some of the
    // wall in it: its black taught as the water's put the shore up on the walls).
    private static bool EdgeTile(float wx, float wy)
    {
        for (int dy = -8; dy <= 8; dy += 8)
            for (int dx = -8; dx <= 8; dx += 8)
                if ((TileAt(wx + dx, wy + dy) & 0xff) == 0)
                    return true;
        return false;
    }

    private static int TileAt(float wx, float wy)
    {
        int tx = (int)System.Math.Floor(wx / 8) - TileLeft, ty = (int)System.Math.Floor(wy / 8) - TileTop;
        return (uint)tx < (uint)TileColumns && (uint)ty < (uint)TileRows ? (int)Tiles[ty * TileColumns + tx] : 0;
    }

    // Room tile attribute at a world position: water on either level counts (TileDetection_Execute's table).
    private static int RoomTileAttr(int wx, int wy)
    {
        int a = RoomTiles.Attr(wx, wy, 0);
        if (a is 0x08 or 0x09)
            return a;
        int b = RoomTiles.Attr(wx, wy, 0x1000);
        return b is 0x08 or 0x09 && WaterLevel.Shows(wx, wy) ? b : a;
    }

    // The room's chests' 8-px tiles (closed or opened, big ones too: 4 x 3 tiles from each chest's place), from the
    // game's list (dung_chest_locations), read only.
    private static readonly HashSet<int> s_chestTiles = new(), s_chestsLeft = new();   // (those of the room being left, as the picture slides)

    private static void FindChests()
    {
        s_chestTiles.Clear();
        // the room's own chests: one already open when Link comes in has no place in the game's list
        ReadRoom();
        s_chestTiles.UnionWith(s_roomChests);
        int n = System.Math.Max(dung_num_chests_x2, dung_num_bigkey_locks_x2) >> 1;
        for (int i = 0; i < n && i < 64; i++)
        {
            int k = Get_dung_chest_locations(i);
            if (k == 0)
                continue;
            int j = ((k & 0x7fff) >> 1) & 0xfff;
            for (int dy = 0; dy < 3; dy++)
                for (int dx = 0; dx < 4; dx++)
                    s_chestTiles.Add((j + dy * 64 + dx) & 0xfff);
        }
    }

    // A chest or a pot there (their gold and orange give no light): one of the room's chests' places (opened ones too), a
    // closed chest's tile (attributes 0x58-0x5F) or a pot's (0x70-0x7F, the room's liftables), either level. (Not 0x27:
    // the attribute of many solid things, the castle's lamps among them.)
    internal static bool IsChest(int wx, int wy)
    {
        int t = ((wy & 0x1f8) << 3) + ((wx & 0x1f8) >> 3);
        if ((RoomTiles.InRoomLeft(wx, wy) ? s_chestsLeft : s_chestTiles).Contains(t))
            return true;
        for (int lower = 0; lower <= 0x1000; lower += 0x1000)
        {
            int attr = RoomTiles.Attr(wx, wy, lower);
            if (attr >= 0x58 && attr <= 0x5f || (attr & 0xf0) == 0x70)
                return true;
        }
        return false;
    }

    // ---- water

    private static readonly Dictionary<int, int> s_colorCount = new();
    private static readonly List<(int Color, int Count)> s_colorList = new();

    // The colors of the water tiles' pixels and how often each is seen (the pixels the background drew on a water
    // tile: the GPU's water mask, counted here on the water tiles alone). The shore tiles' pixels of a color seen at
    // least max(16, all / 1000) times are water too, and for a while after: the waves' crests are some 3 pixels in 1000,
    // more or fewer as they move and as the view does, and the shore's line must not be water in one picture and not in
    // the next.
    private static void FindWaterColors(Ppu ppu, byte[] pixels, int pitch, int scale)
    {
        s_colorCount.Clear();
        System.Array.Clear(s_indexCount);
        int e = ppu.extraLeftRight, total = 0;
        const int k = Ppu.kPpuExtraLeftRight;
        // in a room: which of BG1 and BG2 the water is drawn on (the other's pixels on its tiles are not water)
        WaterOnBg1 = false;
        if (Indoors)
        {
            int bg1 = 0, bg2 = 0;
            for (int row = 0; row < Height; row++)
            {
                float rx = Rows[row * 2], ry = Rows[row * 2 + 1];
                int src = row * Ppu.kPpuXPixels + k - e;
                for (int x = DrawnFrom; x < DrawnTo; x++)
                    if ((TileAt((int)rx + x, ry) & 0xff) != 0)
                    {
                        int layer = ppu.EnhLayer(src + x);
                        if (layer == 0) bg1++;
                        else if (layer == 1) bg2++;
                    }
            }
            WaterOnBg1 = bg1 > bg2;
        }
        for (int row = 0; row < Height; row++)
        {
            float rx = Rows[row * 2], ry = Rows[row * 2 + 1];
            int src = row * Ppu.kPpuXPixels + k - e;
            for (int x = DrawnFrom; x < DrawnTo;)
            {
                // a tile's run of pixels on this row
                int wx = (int)rx + x;
                int runEnd = System.Math.Min(DrawnTo, x + (8 - (wx & 7)));
                // (in a room: a tile at the water's edge - a pool's rim drawn on it - teaches no color)
                if ((TileAt(wx, ry) & 0xff) != 0 && !(Indoors && EdgeTile(wx, ry)))
                    for (int i = x; i < runEnd; i++)
                    {
                        int layer = ppu.EnhLayer(src + i);
                        if (!(layer == 5 || (WaterOnBg1 ? layer == 0 : layer == 1)))
                            continue;
                        int o = row * scale * pitch + i * scale * 4;
                        int c = pixels[o + 2] | pixels[o + 1] << 8 | pixels[o] << 16;   // (BGRA bytes)
                        s_colorCount[c] = s_colorCount.TryGetValue(c, out int n) ? n + 1 : 1;
                        s_indexCount[ppu.enhInfo[src + i] >> 16 & 0xff]++;
                        total++;
                    }
                x = runEnd;
            }
        }
        HasWater = total != 0;
        WaterPixels = total;
        int min = System.Math.Max(16, total / 1000);
        if (Indoors != s_seenIndoors || Frame < s_seenFrame)
        {
            s_seenColors.Clear();
            s_seenRaw.Clear();
        }
        s_seenIndoors = Indoors;
        s_seenFrame = Frame;
        for (int i = 1; i < 256; i++)   // (0: a neighbour area's own colors, not the console's)
            if (s_indexCount[i] >= min)
                s_seenRaw[ppu.cgram[i] & 0x7fff] = Frame;
        foreach (var (c, n) in s_colorCount)
            if (n >= min)
                s_seenColors[c] = Frame;
        Forget(s_seenColors);
        Forget(s_seenRaw);
        s_colorList.Clear();
        foreach (int c in s_seenColors.Keys)
            s_colorList.Add((c, s_colorCount.TryGetValue(c, out int n) ? n : 0));
        if (s_colorList.Count > kMaxWaterColors)
        {
            s_colorList.Sort((a, b) => b.Count.CompareTo(a.Count));
            Diagnostics.GameLog.LogOnce("hdwatercolors", $"HD scene: {s_colorList.Count} colors seen often on the water, the {kMaxWaterColors} most seen kept");
        }
        for (int i = 0; i < s_colorList.Count && i < kMaxWaterColors; i++)
        {
            int c = s_colorList[i].Color;
            WaterColors.Add(((byte)c, (byte)(c >> 8), (byte)(c >> 16)));
        }
    }

    // The water's colors seen often, and the last frame each was: as the picture shows them, and as the console holds them
    // (before any color math). Kept a while once rare, far longer than the waves take to come round.
    private static readonly Dictionary<int, int> s_seenColors = new(), s_seenRaw = new();
    private static bool s_seenIndoors;
    private static int s_seenFrame;
    private const int kColorFrames = 600;
    private static readonly List<int> s_forgotten = new();

    private static void Forget(Dictionary<int, int> seen)
    {
        s_forgotten.Clear();
        foreach (var (c, frame) in seen)
            if (Frame - frame > kColorFrames)
                s_forgotten.Add(c);
        foreach (int c in s_forgotten)
            seen.Remove(c);
    }

    // ---- the shores past the picture's edges

    /// <summary>
    /// How far the shore is from the picture's first and last rows and columns, past them: 4 numbers a place, the row
    /// above column x, the row below it, the column left of row y, the one right of it (<see cref="kShoreReach"/> + 1:
    /// none so near). Without them the light water by a shore came and went with the waves of its last row in sight.
    /// Then 4 more a place: how far straight out the water's tiles begin where the water goes on to them (0: it does
    /// not), <see cref="kShallowBeyond"/> more when shallow: the shore's water in sight is still water when they are not.
    /// </summary>
    public static float[] ShoreBeyond = new float[0];
    /// <summary>How far from a shore its light water goes (HdPrep.fx's DEEP).</summary>
    public const int kShoreReach = 48;
    /// <summary>How far from the water's tiles the shore's own pixels are looked for (HdPrep's ShoreSteps).</summary>
    public const int kShoreSteps = 16;
    public const int kShallowBeyond = 64;

    private const int kShoreFrames = 8;
    private static int s_shoreFrame, s_shorePlace = -1;
    private static (int, int, int, int, bool) s_shoreView;
    private static float[] s_shoreRows = new float[0];
    // the tiles past the picture's edges: a bit a pixel, water; how deep a water tile is (2, 1 shallow; 0: another tile)
    private static readonly Dictionary<long, (ulong Water, int Depth)> s_waterPixels = new();
    private static long s_lastTile;
    private static (ulong Water, int Depth) s_last;
    private static readonly int[] s_indexCount = new int[256];
    private static readonly ushort[] s_tileColors = new ushort[64];
    private static float[] s_shore = new float[0];

    private static void FindShoresBeyond(Ppu ppu)
    {
        // the tiles read a few frames ago still stand (their waves move by a pixel or two), and all of it when the view
        // has not moved
        int n = System.Math.Max(Width, Height);
        bool fresh = Place != s_shorePlace || Frame < s_shoreFrame || Frame - s_shoreFrame >= kShoreFrames;
        var view = (Width, Height, DrawnFrom, DrawnTo, WaterOnBg1);
        if (!fresh && view == s_shoreView && ShoreBeyond.Length == n * 8 && System.MemoryExtensions.SequenceEqual<float>(Rows, s_shoreRows))
            return;
        if (fresh)
        {
            s_waterPixels.Clear();
            s_shorePlace = Place;
            s_shoreFrame = Frame;
        }
        s_shoreView = view;
        if (s_shoreRows.Length != Rows.Length)
            s_shoreRows = new float[Rows.Length];
        Rows.CopyTo(s_shoreRows, 0);
        if (ShoreBeyond.Length != n * 8)
            ShoreBeyond = new float[n * 8];
        System.Array.Fill(ShoreBeyond, kShoreReach + 1, 0, n * 4);
        System.Array.Clear(ShoreBeyond, n * 4, n * 4);
        s_lastTile = long.MinValue;
        const int r = kShoreReach;
        // above and below, the corners with them; left and right (where the picture goes to its edge: black columns are no water)
        int from = DrawnFrom == 0 ? -r : DrawnFrom, to = DrawnTo == Width ? Width + r : DrawnTo;
        int last = (Height - 1) * 2;
        ShoreAlong(ppu, 0, from, to, Width, (int)Rows[0], (int)Rows[1], 1, 0, 0, -1);
        ShoreAlong(ppu, 1, from, to, Width, (int)Rows[last], (int)Rows[last + 1], 1, 0, 0, 1);
        if (DrawnFrom == 0)
            ShoreAlong(ppu, 2, 0, Height, Height, 0, 0, 0, 1, -1, 0);
        if (DrawnTo == Width)
            ShoreAlong(ppu, 3, 0, Height, Height, Width - 1, 0, 0, 1, 1, 0);
    }

    // One edge: from each of its places, straight out to the first pixel that is not water; then the nearest of all of
    // them, one more for each place along the edge (the city-block distance the picture's own water is measured with).
    private static void ShoreAlong(Ppu ppu, int side, int from, int to, int shown, int x0, int y0, int alongX, int alongY, int outX, int outY)
    {
        int n = to - from;
        if (s_shore.Length < n)
            s_shore = new float[n];
        for (int i = 0; i < n; i++)
        {
            int at = from + i, x = x0 + at * alongX, y = y0 + at * alongY;
            if (alongY != 0)
            {
                x += (int)Rows[at * 2];   // (each row where the background drew it)
                y = (int)Rows[at * 2 + 1];
            }
            int d = 1;
            while (d <= kShoreReach)
            {
                int px = x + outX * d, py = y + outY * d;
                if (WaterTile(ppu, px, py).Water == ulong.MaxValue)
                {
                    // (all water: on to the next tile)
                    int into = outX != 0 ? px & 7 : py & 7;
                    d += outX + outY > 0 ? 8 - into : into + 1;
                }
                else if (WaterPixel(ppu, px, py) || Crest(ppu, px, py))
                    d++;
                else
                    break;
            }
            d = System.Math.Min(d, kShoreReach + 1);
            s_shore[i] = d;
            if (at < 0 || at >= shown)
                continue;
            for (int k = 1; k <= kShoreSteps && k < d; k++)
            {
                var (water, depth) = WaterTile(ppu, x + outX * k, y + outY * k);
                if (depth == 0 || !Shows(water, x + outX * k, y + outY * k))
                    continue;   // (the shore's own water, a crest)
                ShoreBeyond[ShoreBeyond.Length / 2 + at * 4 + side] = k + (depth == 1 ? kShallowBeyond : 0);
                break;
            }
        }
        for (int i = 1; i < n; i++)
            s_shore[i] = System.Math.Min(s_shore[i], s_shore[i - 1] + 1);
        for (int i = n - 2; i >= 0; i--)
            s_shore[i] = System.Math.Min(s_shore[i], s_shore[i + 1] + 1);
        for (int i = System.Math.Max(0, from); i < System.Math.Min(shown, to); i++)
            ShoreBeyond[i * 4 + side] = s_shore[i - from];
    }

    // A wave's crest on a shore's tile, water a few pixels away on every side: no shore (HdPrep.fx's WaterBehind).
    private static bool Crest(Ppu ppu, int wx, int wy) =>
        WaterTowards(ppu, wx, wy, 1, 0) && WaterTowards(ppu, wx, wy, -1, 0) && WaterTowards(ppu, wx, wy, 0, 1) && WaterTowards(ppu, wx, wy, 0, -1);

    private static bool WaterTowards(Ppu ppu, int wx, int wy, int dx, int dy) =>
        WaterPixel(ppu, wx + dx, wy + dy) || WaterPixel(ppu, wx + dx * 2, wy + dy * 2) || WaterPixel(ppu, wx + dx * 3, wy + dy * 3);

    private static bool WaterPixel(Ppu ppu, int wx, int wy) => Shows(WaterTile(ppu, wx, wy).Water, wx, wy);

    private static bool Shows(ulong water, int wx, int wy) => (water >> ((wy & 7) * 8 + (wx & 7)) & 1) != 0;

    private static (ulong Water, int Depth) WaterTile(Ppu ppu, int wx, int wy)
    {
        long key = (long)(wy >> 3) << 32 | (uint)(wx >> 3);
        if (key == s_lastTile)
            return s_last;   // (the pixels of a tile are asked for one after the other)
        if (!s_waterPixels.TryGetValue(key, out var tile))
        {
            int attr = !Indoors ? OwExtTilemap.TileAttr(wx, wy) : InThisRoom(wx, wy) ? RoomTileAttr(wx, wy) : -1;
            s_waterPixels[key] = tile = (WaterPixels8x8(ppu, wx, wy, attr), attr == 0x08 ? 2 : attr == 0x09 ? 1 : 0);
        }
        s_lastTile = key;
        s_last = tile;
        return tile;
    }

    // (the room's map wraps round at its edges)
    private static bool InThisRoom(int wx, int wy) =>
        wx >> 9 == (dungeon_room_index & 15) && wy >> 9 == dungeon_room_index >> 4 || RoomTiles.InRoomLeft(wx, wy);

    // A tile past the picture's edges, as HdPrep.fx reads those on it: a water tile is all water, another where it shows
    // the water's colors. Where nothing is known the water goes on.
    private static ulong WaterPixels8x8(Ppu ppu, int wx, int wy, int attr)
    {
        if (attr == -1)
            return ulong.MaxValue;
        // (in a room, a tile at the water's edge holds the pool's rim too)
        if (attr is 0x08 or 0x09 && !(Indoors && RoomEdge(wx, wy)))
            return ulong.MaxValue;
        if (!ppu.TileColorsAt(Indoors && WaterOnBg1 ? 0 : 1, wx, wy, s_tileColors))
            return ulong.MaxValue;
        ulong water = 0;
        for (int i = 0; i < 64; i++)
            if (s_tileColors[i] != 0 && WaterColor(ppu, s_tileColors[i] & 0x7fff))
                water |= 1ul << i;
        return water;
    }

    // (as EdgeTile, past the picture's edges)
    private static bool RoomEdge(int wx, int wy)
    {
        for (int dy = -8; dy <= 8; dy += 8)
            for (int dx = -8; dx <= 8; dx += 8)
                if (RoomTileAttr(wx + dx, wy + dy) is not (0x08 or 0x09))
                    return true;
        return false;
    }

    private static bool WaterColor(Ppu ppu, int color) =>
        s_seenRaw.ContainsKey(color)
        || s_seenColors.ContainsKey(ppu.brightnessMult[color & 31] | ppu.brightnessMult[color >> 5 & 31] << 8 | ppu.brightnessMult[color >> 10 & 31] << 16);

    // Link, the follower and the sprites in play, each mirrored under its feet (the lowest row its box shows a sprite
    // pixel on), unless swimming (feet in deep water: in the water, not above it).
    private static void FindMirrors(Ppu ppu)
    {
        // (Link's swimming asked of the game, not of the tile: pushing against a rock, the lowest row of his stroke lies on it)
        if (link_is_in_deep_water == 0)
            Mirror(ppu, link_x_coord + MotionSmoothing.LinkDX - BG2HOFS_copy2 - MotionSmoothing.CamDX, link_y_coord + MotionSmoothing.LinkDY - BG2VOFS_copy2 - MotionSmoothing.CamDY, -4, 20, -12, 30);
        // The follower (Zelda, the old man, the maiden...): drawn where the trail's point tagalong_var2 is.
        if (follower_indicator != 0)
        {
            int t = tagalong_var2;
            int fx = Get_tagalong_x_hi(t) << 8 | Get_tagalong_x_lo(t), fy = Get_tagalong_y_hi(t) << 8 | Get_tagalong_y_lo(t);
            // (her own 16 pixels across only: Link, often right by her, would lend her his feet and his pixels)
            Mirror(ppu, fx - BG2HOFS_copy2 - MotionSmoothing.CamDX, fy - BG2VOFS_copy2 - MotionSmoothing.CamDY, 0, 16, -12, 30);
        }
        for (int i = 0; i < 16; i++)
        {
            if (sprite_state[i] == 0)
                continue;
            int x = Sprite.Sprite_GetX(i) + MotionSmoothing.ObjDX[1 + i] - BG2HOFS_copy2 - MotionSmoothing.CamDX;
            int z = sprite_z[i];
            int y = Sprite.Sprite_GetY(i) + MotionSmoothing.ObjDY[1 + i] - BG2VOFS_copy2 - MotionSmoothing.CamDY - z;
            // floating (a great fairy over her pond): the water under it is where its shadow lies, z further down (its
            // place on the ground); its body mirrored from there, the shadow and the air under the body left out
            Mirror(ppu, x, y, -8, 24, -16, 24, z > 0 ? y + z + 8 : int.MinValue, y + 24);
        }
    }

    // The Realistic water: rings spread from Link and the creatures in it, one every few steps and now and then while they
    // stay. In the world's pixels: they stay where they began.
    public const int kMaxRipples = 20, kRippleFrames = 100;
    public static readonly List<(float X, float Y, int Born, float Strength)> Ripples = new();
    private static readonly (int X, int Y, int Frame)[] s_rippleLast = new (int, int, int)[17];

    private static void FindRipples()
    {
        Ripples.RemoveAll(r => Frame - r.Born is < 0 or >= kRippleFrames);
        if (Config.Instance.EnhWaterStyle != 1)
            return;
        if (link_z_coord is 0 or >= 0xff00)
            Ripple(0, link_x_coord + 8, link_y_coord + 20, 1f);
        for (int i = 0; i < 16; i++)
            if (sprite_state[i] != 0 && sprite_z[i] == 0)
                Ripple(1 + i, Sprite.Sprite_GetX(i) + 8, Sprite.Sprite_GetY(i) + 12, 0.7f);
    }

    private static void Ripple(int who, int x, int y, float strength)
    {
        var last = s_rippleLast[who];
        int went = System.Math.Abs(x - last.X) + System.Math.Abs(y - last.Y), since = Frame - last.Frame;
        if (since is >= 0 && since < (went >= 12 ? 6 : 70))
            return;
        s_rippleLast[who] = (x, y, Frame);
        if (since is > 90 or < 0 || went > 64 || (Indoors ? RoomTileAttr(x, y) : OwExtTilemap.TileAttr(x, y)) is not (0x08 or 0x09))
            return;   // (just come, or not in the water)
        if (Ripples.Count >= kMaxRipples)
            Ripples.RemoveAt(0);
        Ripples.Add((x, y, Frame, strength * (went >= 12 ? 1f : 0.55f)));
    }

    private static void Mirror(Ppu ppu, int relX, int relY, int x0, int x1, int y0, int y1, int ground = int.MinValue, int bodyBottom = 0)
    {
        if (Mirrors.Count >= kMaxMirrors)
            return;
        int e = ppu.extraLeftRight;
        const int k = Ppu.kPpuExtraLeftRight;
        int left = System.Math.Max(relX - ppu.viewShiftX + e + x0, 0);
        int right = System.Math.Min(relX - ppu.viewShiftX + e + x1, Width);
        int top = System.Math.Max(relY + ppu.viewShiftY + y0, 0);
        int bottom = System.Math.Min(relY + ppu.viewShiftY + y1, Height);
        if (left >= right || top >= bottom)
            return;
        int feet = -1;
        if (ground != int.MinValue)
        {
            // floating: the water's surface at its ground, whatever is drawn below its body (its shadow, sparkles)
            feet = ground + ppu.viewShiftY;
            if (feet >= Height || feet <= top)
                return;
            bottom = feet + 1;
        }
        for (int row = bottom - 1; row >= top && feet < 0; row--)
            for (int x = left; x < right; x++)
                if (ppu.enhObj[row * Ppu.kPpuXPixels + k - e + x] != 0) { feet = row; break; }
        if (feet < 0)
            return;
        int cx = (int)WorldLeft + (left + right) / 2, cy = (int)WorldTop + feet - 2;
        if ((Indoors ? RoomTileAttr(cx, cy) : OwExtTilemap.TileAttr(cx, cy)) == 0x08)
            return;
        // a floating body: its shadow and the air under it are not mirrored, only the body above them
        int gap = ground == int.MinValue ? 0 : System.Math.Clamp(feet - (bodyBottom + ppu.viewShiftY), 0, feet - top);
        Mirrors.Add((left, right, feet, feet - top + 1, gap));
    }

    // ---- lights

    private static void UpdateLantern(Ppu ppu, int frame)
    {
        int e = ppu.extraLeftRight;
        Ambient = System.Math.Min(System.Math.Max(0.06f + 0.22f * LitTorches, GameHost.World.DarkRoomLight), 0.95f);
        bool lamp = GameHost.World.LampLights(link_item_torch != 0);
        Flicker = 1f + 0.04f * (float)System.Math.Sin(frame * 0.21) + 0.03f * (float)System.Math.Sin(frame * 0.123 + 1.7);
        LightX = link_x_coord + MotionSmoothing.LinkDX - BG2HOFS_copy2 - MotionSmoothing.CamDX - ppu.viewShiftX + e + 8;
        LightY = link_y_coord + MotionSmoothing.LinkDY - BG2VOFS_copy2 - MotionSmoothing.CamDY + ppu.viewShiftY + 12;
        int face = (link_direction_facing >> 1) & 3;   // 0 up, 1 down, 2 left, 3 right
        FaceX = face == 2 ? -1 : face == 3 ? 1 : 0;
        FaceY = face == 0 ? -1 : face == 1 ? 1 : 0;
        // Link's light is his lamp's cone only: none without the lamp (LightR2 its length), and only where it is dark
        LightR1 = 0;
        LightR2 = lamp ? 88 : 0;
        LightStrength = lamp ? 1f : 0f;
        Windows.Clear();
        Glass.Clear();
        WindowLight = SunLight;
        if (Ambience && StormNight)
        {
            // the stormy night: dim and cold, the moonlight at the windows; a strike lights the whole room for a
            // moment, pouring in by them
            Ambient = System.Math.Min(0.46f + 0.08f * LitTorches + 0.34f * Lightning, 1f);
            // the game's own dark, as Link sleeps (a color taken off the picture, less and less as he wakes up): not one on the other
            if ((CGADSUB_copy & 0x80) != 0)
                Ambient = System.Math.Max(Ambient, 0.46f + 0.44f * System.Math.Min((COLDATA_copy0 & 0x1f) / 16f, 1f));
            LightStrength = 0;
            LightR2 = 0;
            WindowLight = 0.46f + 1.3f * Lightning;
            ReadRoom();
            foreach (var w in s_roomWindows)
                if (Windows.Count < kMaxWindows)
                    Windows.Add((w.X - WorldLeft, w.Y - WorldTop, w.Dx, w.Dy));
            FindGlass(ppu);
        }
        else if (Ambience)
        {
            // a lit room: a dim light rather than the dark, brighter with each torch that burns; no lamp (it is lit)
            Ambient = System.Math.Min(0.58f + 0.08f * LitTorches, 0.95f);
            LightStrength = 0;
            LightR2 = 0;
            // a house by day: the sun comes in by its windows, and the room is brighter for it
            if (SunLight > 0.01f && cur_palace_index_x2 == 0xff)
            {
                ReadRoom();
                foreach (var w in s_roomWindows)
                    if (Windows.Count < kMaxWindows)
                        Windows.Add((w.X - WorldLeft, w.Y - WorldTop, w.Dx, w.Dy));
                if (Windows.Count > 0)
                    Ambient = System.Math.Min(Ambient + 0.08f * SunLight, 0.9f);
            }
        }
    }

    // ---- the stormy night's lightning and thunder

    private static readonly System.Random s_storm = new();
    private static int s_stormFrame = -1;          // the last game frame the storm advanced to (-1: not in a storm)
    private static int s_nextStrike, s_strikeAt = -1, s_thunderAt = -1, s_lastThunder;
    private static float s_strength, s_thunderVolume, s_thunderPan;
    private static readonly (int At, float Peak)[] s_pulses = new (int, float)[3];
    private static int s_pulseCount;

    // The storm advanced to this game frame (it stops with the game: a pause, the menus): a strike every 8 to 25
    // seconds, two or three flashes close together, its thunder later the further it fell (sound at 340 m/s: a
    // second or two for a near one, several for a far one) and softer.
    private static void UpdateStorm(int frame)
    {
        if (!StormNight)
        {
            s_stormFrame = -1;
            s_thunderAt = -1;
            Lightning = 0;
            return;
        }
        if (s_stormFrame < 0 || frame < s_stormFrame || frame - s_stormFrame > 600)
        {
            // the storm starts (a house entered, a game loaded): the first strike soon
            s_stormFrame = frame;
            s_strikeAt = -1;
            s_thunderAt = -1;
            s_nextStrike = frame + s_storm.Next(150, 360);
        }
        s_stormFrame = frame;
        if (frame >= s_nextStrike)
        {
            s_strikeAt = frame;
            s_strength = 0.45f + 0.55f * (float)s_storm.NextDouble();
            s_pulseCount = 1 + s_storm.Next(0, 3);
            int at = 0;
            for (int i = 0; i < s_pulseCount; i++)
            {
                s_pulses[i] = (at, s_strength * (i == 0 ? 1f : 0.45f + 0.4f * (float)s_storm.NextDouble()));
                at += s_storm.Next(4, 10);
            }
            s_thunderAt = frame + 20 + (int)((1 - s_strength) * 200) + s_storm.Next(0, 30);
            s_thunderVolume = 0.35f + 0.65f * s_strength;
            s_thunderPan = (float)(s_storm.NextDouble() * 0.6 - 0.3);
            s_nextStrike = frame + s_storm.Next(480, 1500);
        }
        Lightning = 0;
        if (s_strikeAt >= 0)
        {
            int d = frame - s_strikeAt;
            for (int i = 0; i < s_pulseCount; i++)
            {
                int t = d - s_pulses[i].At;
                if (t >= 0)
                    Lightning += s_pulses[i].Peak * (t < 2 ? 1f : (float)System.Math.Exp(-(t - 2) / 4.0));
            }
            Lightning = System.Math.Min(Lightning, 1.5f) * SkyFx.FlashScale;
            if (d > 90)
                s_strikeAt = -1;
        }
        if (s_thunderAt >= 0 && frame >= s_thunderAt)
        {
            s_thunderAt = -1;
            int n = 1 + s_storm.Next(0, 4);
            if (n == s_lastThunder)
                n = n % 4 + 1;
            s_lastThunder = n;
            string file = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Content", "Sounds", $"thunder{n}.ogg");
            Audio.PlayEffect(file, s_thunderPan, volume: s_thunderVolume);
        }
    }

    // Each window's glass, told from its wood: the darkest of the colors drawn where the panes are (HdPrep.fx's Pane), by the
    // room's full colors, whatever the game darkens or fades them to on the picture. Seen where nothing hides the window.
    private static void FindGlass(Ppu ppu)
    {
        while (s_glass.Count < Windows.Count)
            s_glass.Add((0, -1));
        int column = Ppu.kPpuExtraLeftRight - ppu.extraLeftRight;
        for (int i = 0; i < Windows.Count; i++)
        {
            var (wx, wy, dx, dy) = Windows[i];
            int x0 = (int)System.Math.Floor(wx), y0 = (int)System.Math.Floor(wy), seen = 0, glass = -1, dark = int.MaxValue;
            for (int behind = 7; behind < 16; behind++)
                for (int side = -14; side < 14; side++)
                {
                    int x = dy != 0 ? x0 + side : dx > 0 ? x0 - behind - 1 : x0 + behind;
                    int y = dx != 0 ? y0 + side : dy > 0 ? y0 - behind - 1 : y0 + behind;
                    if (x < 0 || y < 0 || x >= Width || y >= Height)
                        continue;
                    uint info = ppu.enhInfo[y * Ppu.kPpuXPixels + x + column];
                    int color = (int)(info >> 16) & 0xff;
                    if ((info & 0xf) > 1 || color == 0)
                        continue;
                    seen++;
                    int c = aux_palette_buffer[color], light = (c & 31) * 3 + (c >> 5 & 31) * 6 + (c >> 10 & 31);
                    if (light < dark)
                        (dark, glass) = (light, color);
                }
            if (seen > 0 && seen >= s_glass[i].Seen)
                s_glass[i] = (seen, glass);
            Glass.Add(s_glass[i].Color);
        }
    }

    // The room's windows and chests (once per room): its objects read from the game's room data as the game draws them
    // (Dungeon_LoadRoom: three lists of 3-byte objects, each ended by 0xFFFF, its doors after 0xFFF0).
    private static void ReadRoom()
    {
        int room = dungeon_room_index;
        if (room == s_windowsRoom)
            return;
        s_windowsRoom = room;
        s_roomWindows.Clear();
        s_roomChests.Clear();
        s_glass.Clear();
        var doorsAt = new List<(int X, int Y)>();   // tiles, in the room
        int x0 = (room & 0xf) * 512, y0 = (room >> 4) * 512;
        try
        {
            byte[] data = Assets.g_asset_ptrs[Assets.kDungeonRoom_idx];
            int at = Assets.g_asset_offsets[Assets.kDungeonRoom_idx] + RoomStore.RoomData(room) + 2;   // (its floors, its layout)
            for (int layer = 0; layer < 3; layer++)
            {
                bool doors = false;
                for (int guard = 0; guard < 600 && at + 1 < data.Length; guard++)
                {
                    int d = data[at] | data[at + 1] << 8;
                    if (d == 0xffff) { at += 2; break; }
                    if (d == 0xfff0) { doors = true; at += 2; continue; }
                    if (doors)
                    {
                        int place = Dungeon.DoorPlace(d & 3, (d & 0xf0) >> 4) / 2;
                        doorsAt.Add((place & 63, place >> 6 & 63));
                        at += 2;
                        continue;
                    }
                    int b0 = data[at], b1 = data[at + 1], id = data[at + 2];
                    at += 3;
                    if ((b0 & 0xfc) == 0xfc)
                        continue;
                    if (id >= 0xf8)
                    {
                        // a chest (0xF99, opened 0xF9A: 2 x 2 tiles) or a big one (0xFB1, opened 0xFB2: 4 x 3)
                        int kind = (id << 4 | (b1 & 3) << 2 | b0 & 3) & 0xfff;
                        var (cw, ch) = kind is 0xf99 or 0xf9a ? (2, 2) : kind is 0xfb1 or 0xfb2 ? (4, 3) : (0, 0);
                        for (int dy = 0; dy < ch; dy++)
                            for (int dx = 0; dx < cw; dx++)
                                s_roomChests.Add(((b1 >> 2) + dy) * 64 + (b0 >> 2) + dx & 0xfff);
                        continue;
                    }
                    if (id is not (0x3a or 0x3b or 0x76 or 0x77))
                        continue;
                    int x = b0 >> 2, y = b1 >> 2, n = ((b0 & 3) << 2 | (b1 & 3)) + 1;
                    for (int k = 0; k < n; k++)
                        if (id is 0x3a or 0x3b)
                        {
                            // above or below: 4 tiles wide, every 8; the light goes down from the wall above, up from below
                            bool top = (y & 31) < 16;
                            s_roomWindows.Add((x0 + (x + 8 * k + 2) * 8, y0 + (y + (top ? 3 : 0)) * 8, 0, top ? 1 : -1));
                        }
                        else
                        {
                            // left or right: 4 tiles high, every 8; the light goes right from the left wall, left from the right
                            bool left = (x & 31) < 16;
                            s_roomWindows.Add((x0 + (x + (left ? 3 : 0)) * 8, y0 + (y + 8 * k + 2) * 8, left ? 1 : -1, 0));
                        }
                }
            }
        }
        catch (System.Exception) { s_roomWindows.Clear(); s_roomChests.Clear(); }
        // a row of windows goes on behind a door drawn over it: no light comes in there
        s_roomWindows.RemoveAll(w => doorsAt.Exists(o => System.Math.Abs(w.X - x0 - (o.X + 2) * 8) < 24 && System.Math.Abs(w.Y - y0 - (o.Y + 2) * 8) < 24));
        Diagnostics.GameLog.LogOnce($"windows{room:x}", $"HD daylight: room {room:x4}, {s_roomWindows.Count} window(s): " + string.Join(" ", s_roomWindows.ConvertAll(w => $"({w.X & 511},{w.Y & 511} {w.Dx},{w.Dy})")));
    }

    // The game's own shadows in the OAM drawn this frame (SpriteDraw_Shadow_custom: tile 0x6C, or 0x38 for the
    // small one, palette 4), at OAM coordinates (relative to the camera, before the wide camera's shift).
    private static readonly List<(int x, int y)> s_gameShadows = new();

    // The characters in play on the ground with no shadow of their own, and drawn (some sprites are in play but draw
    // nothing: hidden, waiting): a soft oval where the game puts its own shadows (SpriteDraw_Shadow: under the
    // character's position, not its drawing, which a sword or a neighbour can stretch).
    private static void FindShadows(Ppu ppu)
    {
        GameShadows(ppu);
        FindDrawn(ppu);
        int e = ppu.extraLeftRight;
        const int k = Ppu.kPpuExtraLeftRight;
        for (int i = 0; i < 16 && Shadows.Count < kMaxShadows; i++)
        {
            if (sprite_state[i] != 9 || sprite_z[i] != 0)
                continue;   // not in play, or in the air
            int relX = Sprite.Sprite_GetX(i) + MotionSmoothing.ObjDX[1 + i] - BG2HOFS_copy2 - MotionSmoothing.CamDX;
            int relY = Sprite.Sprite_GetY(i) + MotionSmoothing.ObjDY[1 + i] - BG2VOFS_copy2 - MotionSmoothing.CamDY;
            if (sprite_type[i] == 0x41 && sprite_C[i] != 0)
                continue;   // a guard's probe (Sprite_SpawnProbeAlways): invisible, flying ahead of him to look for Link
            if (sprite_type[i] == 0xbb && sprite_subtype2[i] == 0 && GameHost.Menus.IsShopKeeperHidden())
                continue;   // a shopkeeper a mod hides (Api.Shops.KeeperHidden): its person has its own shadow
            if (HasGameShadow(relX, relY))
                continue;   // the game draws its own (sprite_flags3 & 0x10 is only one of the ways it does)
            int bx = relX - ppu.viewShiftX + e, by = relY + ppu.viewShiftY;
            if (bx < -16 || bx >= Width || by < -16 || by >= Height)
                continue;   // not on the screen
            if (!s_drew[i] && !HasPicture(ppu, relX, relY))
                continue;   // draws nothing: what is in its box is Link's or another's
            bool drawn = false;
            for (int y = System.Math.Max(by, 0); y < System.Math.Min(by + 16, Height) && !drawn; y++)
                for (int x = System.Math.Max(bx, 0); x < System.Math.Min(bx + 16, Width); x++)
                    if (ppu.enhObj[y * Ppu.kPpuXPixels + k - e + x] != 0) { drawn = true; break; }
            if (!drawn)
                continue;
            // its OAM priority (Sprite_PrepOamCoord: sprite_oam_flags ^ sprite_obj_prio) as a level, 4p + 2
            int level = (((sprite_oam_flags[i] ^ sprite_obj_prio[i]) >> 4) & 3) * 4 + 2;
            Shadows.Add((bx + 8, by + 15, level));
        }
    }

    // Whether each of the game's sprites has a piece in this picture's OAM (a mod's look for it is in extObjs instead).
    private static readonly bool[] s_drew = new bool[16];
    private static readonly byte[] s_owners = new byte[128];

    private static void FindDrawn(Ppu ppu)
    {
        System.Array.Clear(s_drew);
        System.Array.Copy(OamOwners.Of, s_owners, 128);
        OamOverflow.ShownOwners(s_owners);
        for (int e = 0; e < 128; e++)
            if (s_owners[e] is >= 2 and <= 17 && ppu.oam[e * 2] >> 8 != 0xf0)   // (object + 1: Link's 1, then the slots)
                s_drew[s_owners[e] - 2] = true;
        foreach (int slot in ExtSpriteSlots.OamSlot)   // (and those of a full region, past the 128)
            if (slot is >= 0 and < 16)
                s_drew[slot] = true;
    }

    // A mod's picture in the 16 x 16 box at (relX, relY).
    private static bool HasPicture(Ppu ppu, int relX, int relY)
    {
        foreach (var o in ppu.extObjs)
            if (!o.Shadow && !o.Screen && o.X < relX + 16 && o.X + o.Width > relX && o.Y < relY + 16 && o.Y + o.Height > relY)
                return true;
        return false;
    }

    private static void GameShadows(Ppu ppu)
    {
        s_gameShadows.Clear();
        for (int index = 0; index < 0x100; index += 2)
        {
            int y = ppu.oam[index] >> 8;
            if (y == 0xf0)
                continue;
            int tile = ppu.oam[index + 1] & 0x1ff, attr = ppu.oam[index + 1] >> 8;
            if ((tile != 0x6c && tile != 0x38) || (attr & 0x0e) != 0x08)
                continue;
            int high = ppu.oam[0x100 + (index >> 4)] >> (index & 15);
            s_gameShadows.Add(((ppu.oam[index] & 0xff) + (high & 1) * 256, y));
        }
        foreach (var (entry, high) in ppu.extOam)   // (and those past the 128)
            if ((entry >> 16 & 0x1ff) is 0x6c or 0x38 && (entry >> 24 & 0x0e) == 0x08)
                s_gameShadows.Add(((int)(entry & 0xff) + (high & 1) * 256, (int)(entry >> 8 & 0xff)));
        foreach (var o in ppu.extObjs)   // (and those drawn as pictures, under an item shown as another)
            if (o.Shadow)
                s_gameShadows.Add((o.X, o.Y));
    }

    // A game shadow under the character at (relX, relY): the game puts it at its X, 2 to 11 pixels below its Y.
    private static bool HasGameShadow(int relX, int relY)
    {
        foreach (var (x, y) in s_gameShadows)
        {
            int dx = ((x - relX) & 0x1ff) is var d && d >= 256 ? d - 512 : d;
            int dy = ((y - relY) & 0xff) is var v && v >= 128 ? v - 256 : v;
            if (System.Math.Abs(dx) <= 8 && dy >= -4 && dy <= 24)
                return true;
        }
        return false;
    }
}
