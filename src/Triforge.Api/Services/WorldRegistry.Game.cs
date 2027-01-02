using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// Where the game is.
public sealed partial class WorldRegistry
{
    /// <summary>What the game runs now (the title, the overworld, a dungeon, a menu...).</summary>
    public GameModule Module => (GameModule)main_module_index;
    /// <summary>Link walks around (overworld or a room), no menu, text or transition.</summary>
    public bool IsPlaying => (main_module_index == 0x07 || main_module_index == 0x09 || main_module_index == 0x0b) && submodule_index == 0;
    /// <summary>Link is in a room (a house, a cave, a dungeon).</summary>
    public bool IsIndoors => player_is_indoors != 0;
    /// <summary>Link is in the dark world (the game file's side, kept for the next start). Set: the side the game
    /// takes from the next place it loads (as an entrance shuffle sets it for the area Link comes out in).</summary>
    public bool IsDarkWorld { get => savegame_is_darkworld != 0; set => savegame_is_darkworld = (byte)(value ? 0x40 : 0); }
    /// <summary>The mod's world Link is in (see Game.World.ModWorlds), null in the game's own overworld.</summary>
    public ModWorld ModWorld => ModWorldRegistry.Instance.Current;

    /// <summary>The world Link is in: the game's light or dark world, or a mod's (<see cref="ModWorld"/>).</summary>
    public WorldKind Kind => ModWorld != null ? WorldKind.ModWorld : IsDarkWorld ? WorldKind.DarkWorld : WorldKind.LightWorld;

    /// <summary>The world's name: "Light World", "Dark World" or the mod's world's name.</summary>
    public string Name => Kind switch
    {
        WorldKind.ModWorld => string.IsNullOrEmpty(ModWorld.Name) ? ModWorld.Id : ModWorld.Name,
        WorldKind.DarkWorld => "Dark World",
        _ => "Light World",
    };
    /// <summary>The overworld area Link is in (a large one's top left), null indoors.</summary>
    public AreaId? Area => IsIndoors ? null : (AreaId)overworld_area_index;

    /// <summary>
    /// The overworld area the game keeps while Link is indoors too: the one he comes out in (in
    /// <see cref="EventHub.WorldEvents.CameOutdoors"/>, before <see cref="Area"/> is set).
    /// </summary>
    public AreaId OverworldArea => (AreaId)overworld_screen_index;
    /// <summary>
    /// Outdoors but under cover, where no rain or snow falls: the under-bridge part of special area 0x80 (where the man
    /// under the bridge lives; its map's x 0x100 and up, the Master Sword's grove being the part left of it).
    /// </summary>
    public bool IsSheltered => !IsIndoors && Presentation.Hd.HdScene.Sheltered;
    /// <summary>The kind of land Link is in (<see cref="Api.Biome"/>: a forest, a lake, a village...); None indoors.</summary>
    public Biome Biome => IsIndoors ? Biome.None
        : ModWorldRegistry.Instance.Current is { } w ? w.BiomeOf(overworld_area_index & 0x3f)
        : Biomes.Of((AreaId)overworld_area_index);
    /// <summary>
    /// The world outdoors is on the screen, under its sky: Link outdoors, also while a text or a menu is open over it,
    /// the view scrolls to the next area, the circle closes on a door or opens out of one, Link falls into a hole or the
    /// mirror warps him. A mod's world counts when it says it is outdoors (<see cref="ModWorld.IsOutdoors"/>). What a
    /// mod draws on the sky (the hour, the weather) shows while this is true.
    /// </summary>
    public bool IsOutdoorsOnScreen =>
        player_is_indoors == 0 && (ModWorld == null || ModWorld.IsOutdoors)
        && main_module_index is 0x08 or 0x09 or 0x0a or 0x0b or 0x0e or 0x0f or 0x10 or 0x11 or 0x15;
    /// <summary>Link is in a safe zone (<see cref="WorldRegistry.SafeZones"/>: a village, a mod's town...): no fight should start here.</summary>
    public bool IsSafe => SafeZoneRegistry.Instance.IsSafeAt(PlayerCharacter.Instance.X, PlayerCharacter.Instance.Y);
    /// <summary>
    /// The room Link is in (a building's, a cave's, a dungeon's); null outdoors. In a mod's room that is one of the game's
    /// (<see cref="Api.Room.StandsFor"/>), that one: <see cref="LoadedRoom"/> tells the mod's.
    /// </summary>
    public RoomId? Room => IsIndoors ? (RoomId)RoomNumber : null;
    /// <summary>The room loaded where Link is: <see cref="Room"/>, or the mod's room that stands for it (<see cref="Api.Room.StandsFor"/>); null outdoors.</summary>
    public RoomId? LoadedRoom => IsIndoors ? (RoomId)LoadedRoomNumber : null;
    /// <summary>The floor Link is on indoors: 0 the ground floor (1F), 1 the one above it, -1 the first under it (B1). 0 outdoors.</summary>
    public int Floor => IsIndoors ? (sbyte)dung_cur_floor : 0;
    /// <summary>The room's number, -1 outdoors (the engine's own use).</summary>
    // (in a big room, still Link's part while a sprite of another part runs)
    internal int RoomNumber => RoomStore.PlayedAs(LoadedRoomNumber);
    internal int LoadedRoomNumber => !IsIndoors ? -1 : DungBigRoom.CurrentPart is >= 0 and int part ? part : dungeon_room_index;
    /// <summary>
    /// The part of the world on the screen now (world pixels), the wide sides included. With a mod's own zoom (<see cref="GameCamera.ZoomTo"/>)
    /// the part the game draws: more than shows when the camera is nearer, a little more when it is farther away.
    /// Several players on a split screen: while the game runs, all they see together (<see cref="IsOnScreen"/> asks each view); in a
    /// drawing made for each view (<see cref="HudDrawings.AddFixed"/>, <see cref="HudDrawings.AddUnder"/>), that one.
    /// </summary>
    public (int X, int Y, int Width, int Height) View
    {
        get
        {
            if (EachSees && Partners.Seen is { } all)
                return (all.Left - FarOffX, all.Top - FarOffY, all.Right - all.Left, all.Bottom - all.Top);
            return Drawn;
        }
    }
    // What the picture last drawn has of the world, or the view looked at now (Partners.Viewing).
    private static (int X, int Y, int Width, int Height) Drawn
    {
        get
        {
            var ppu = ZeldaRtl.Env.ppu;
            return (Triforge.ZeldaGame.FarObjects.ViewX + ppu.viewShiftX - ppu.extraLeftRight, Triforge.ZeldaGame.FarObjects.ViewY - ppu.viewShiftY,
                    256 + 2 * ppu.extraLeftRight, 224 + ppu.extraBottomMax);
        }
    }
    // The game runs and each player has a view of their own.
    private static bool EachSees => Partners.On && (Partners.Persons > 1 || Partners.Split) && !Partners.Together && Partners.Viewing < 0 && !Presentation.Hd.MotionSmoothing.Drawing && Partners.Seen != null;
    private static int FarOffX => (short)(BG2HOFS_copy2 - Triforge.ZeldaGame.FarObjects.ViewX);
    private static int FarOffY => (short)(BG2VOFS_copy2 - Triforge.ZeldaGame.FarObjects.ViewY);
    /// <summary>
    /// The same in the picture being drawn: with motion smoothing, a picture between two of the game's frames has the view part
    /// of the way. For a drawing at the window's size (<see cref="HudDrawings"/>); elsewhere the same as <see cref="View"/>.
    /// </summary>
    public (int X, int Y, int Width, int Height) ShownView
    {
        get
        {
            var v = View;
            return Presentation.Hd.MotionSmoothing.Drawing ? v with { X = v.X + Presentation.Hd.MotionSmoothing.CamDX, Y = v.Y + Presentation.Hd.MotionSmoothing.CamDY } : v;
        }
    }

    /// <summary>
    /// Where a point of the world (world pixels) is in the window, on the picture <paramref name="painter"/> draws over: the wide
    /// camera, motion smoothing and a mod's own zoom (<see cref="GameCamera.ZoomTo"/>) counted. Off the view, it is out of the game's picture. An actor's point: <see cref="Actor.ShownAt"/>;
    /// sizes: <see cref="Presentation.Ui.UiPainter.GameScale"/>. On the game's map: <see cref="GameMap.PointOn"/>.
    /// <code>
    /// using Triforge.Presentation.Ui;
    ///
    /// Game.Ui.Hud.AddFixed(p =&gt;
    /// {
    ///     foreach (var enemy in Game.Actors.Enemies)   // a glow on each enemy
    ///     {
    ///         var (x, y) = enemy.ShownAt;
    ///         p.Glow(Game.World.PointOn(p, x + 8, y + 8), 20 * p.GameScale, 20 * p.GameScale, UiTheme.Gold * 0.5f);
    ///     }
    /// });
    /// </code>
    /// </summary>
    public Microsoft.Xna.Framework.Vector2 PointOn(Presentation.Ui.UiPainter painter, float x, float y)
    {
        ArgumentNullException.ThrowIfNull(painter);
        var v = ShownView;
        bool isLarger = ZeldaRtl.Env.ppu.Grown;
        var at = new Microsoft.Xna.Framework.Vector2((x - v.X) / (isLarger ? v.Width : painter.GameWidth), (y - v.Y) / (isLarger ? v.Height : painter.GameHeight));
        return painter.PicturePoint(painter.Under ? at : Presentation.Hd.Lens.Through(at));
    }

    /// <summary>The point of the world seen at a place of that picture (0 to 1 each way), its size as it shows in game pixels: <see cref="PointOn"/> the other way.</summary>
    internal static Microsoft.Xna.Framework.Vector2 SeenAt(Microsoft.Xna.Framework.Vector2 at, int width, int height)
    {
        var (v, isLarger) = (Drawn, ZeldaRtl.Env.ppu.Grown);
        at = Presentation.Hd.Lens.Behind(at);
        return new(v.X + at.X * (isLarger ? v.Width : width), v.Y + at.Y * (isLarger ? v.Height : height));
    }

    /// <summary>Whether a rectangle of the world (world pixels) shows on the screen now, even in part.</summary>
    public bool IsOnScreen(int x, int y, int width, int height)
    {
        if (EachSees)
        {
            (x, y) = (x + FarOffX, y + FarOffY);
            for (int i = 0; i < Partners.Count; i++)
                if (!Partners.IsComputer(i) && Partners.Sees(i) is var one && x + width > one.Left && x < one.Right && y + height > one.Top && y < one.Bottom)
                    return true;
            return false;
        }
        var v = View;
        return x + width > v.X && x < v.X + v.Width && y + height > v.Y && y < v.Y + v.Height;
    }
    /// <summary>Game frames since start (wraps at 256 like the game's counter: use Events for long timings).</summary>
    public int FrameCounter => frame_counter;

    // Link taken out of a room by a mod: the dungeon's keys and what was done in that room are kept, as when a hand takes him
    // back to the door (Misc.WallMaster_SendPlayerToLastEntrance)
    internal static void KeepRoom()
    {
        ZeldaGame.Dungeon.SaveDungeonKeys();
        if (!RoomRegistry.Instance.TakeForgotten())
            ZeldaGame.Dungeon.Dungeon_FlagRoomData_Quadrants();
    }

    /// <summary>
    /// Takes Link through entrance <paramref name="entrance"/> (the game's 0-132 or one from Game.World.Entrances) as if he
    /// stepped into its door, now: the view closes and he arrives in its room. He must be walking around outdoors
    /// (<see cref="IsPlaying"/>, not <see cref="IsIndoors"/>); leaving the room outdoors brings him back here.
    /// </summary>
    public void EnterEntrance(EntranceId entrance)
    {
        if ((int)entrance < 0 || (int)entrance >= EntranceRegistry.Instance.Count)
            throw new ArgumentOutOfRangeException(nameof(entrance));
        if (!IsPlaying)
            throw new InvalidOperationException("Link must be walking around");
        if (IsIndoors)
        {
            // From a room too (a mod's stairs, a warp): the room loads at once (module 06), best with
            // the screen dark already (a fade)
            KeepRoom();
            which_entrance = (byte)(int)entrance;
            RoomStore.EntranceHi = (int)entrance >> 8;
            link_auxiliary_state = 0;
            link_incapacitated_timer = 0;
            main_module_index = 6;
            submodule_index = 0;
            subsubmodule_index = 0;
            return;
        }
        // As Overworld_UseEntrance does for a door: the iris closes (module 0F), then the room loads (module 06).
        which_entrance = (byte)(int)entrance;
        RoomStore.EntranceHi = (int)entrance >> 8;
        link_auxiliary_state = 0;
        link_incapacitated_timer = 0;
        main_module_index = 15;
        saved_module_for_menu = 6;
        submodule_index = 0;
        subsubmodule_index = 0;
    }
}
