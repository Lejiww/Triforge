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
    /// <summary>The room Link is in (a building's, a cave's, a dungeon's); null outdoors.</summary>
    public RoomId? Room => IsIndoors ? (RoomId)dungeon_room_index : null;
    /// <summary>The room's number, -1 outdoors (the engine's own use).</summary>
    internal int RoomNumber => IsIndoors ? dungeon_room_index : -1;
    /// <summary>The part of the world on the screen now (world pixels), the wide sides included.</summary>
    public (int X, int Y, int Width, int Height) View
    {
        get
        {
            var ppu = ZeldaRtl.Env.ppu;
            return (BG2HOFS_copy2 + ppu.viewShiftX - ppu.extraLeftRight, BG2VOFS_copy2 - ppu.viewShiftY,
                    256 + 2 * ppu.extraLeftRight, Config.Instance.ExtendY ? 240 : 224);
        }
    }
    /// <summary>Whether a rectangle of the world (world pixels) shows on the screen now, even in part.</summary>
    public bool IsOnScreen(int x, int y, int width, int height)
    {
        var v = View;
        return x + width > v.X && x < v.X + v.Width && y + height > v.Y && y < v.Y + v.Height;
    }
    /// <summary>Game frames since start (wraps at 256 like the game's counter: use Events for long timings).</summary>
    public int FrameCounter => frame_counter;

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
