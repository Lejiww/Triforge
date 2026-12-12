using System.Collections.Generic;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The sprites' colors. A game sprite draws in the 8 sprite palettes (its type's, <see cref="Of"/>, or
/// others its code picks); three of them change with the place (0, 5 and 6, their left halves:
/// <see cref="OfRoomPalette"/>, <see cref="OfAreaPalette"/>), so an enemy moved elsewhere shows in that place's
/// colors. A sprite may carry colors of its own instead, for one of its palettes: its type everywhere
/// (<see cref="SetColors(SpriteId, int, IReadOnlyList{int})"/>), in a room or an area (<see cref="SetRoomColors"/>,
/// <see cref="SetAreaColors"/>), or one sprite only (<see cref="SetColors(Sprite, int, IReadOnlyList{int})"/>): the
/// tiles it draws in that palette are drawn in those (colors 1-15, BGR555; -1 keeps the palette's). Drawn by the PC
/// (the Super Nintendo's 8 palettes are not used up); nothing in the original game.
/// </summary>
public sealed partial class SpritePalettes
{
    /// <summary>The one SpritePalettes (<c>Game</c> gives it).</summary>
    internal static readonly SpritePalettes Instance = new();

    private SpritePalettes() { }

    // the colors, by sprite palette: a type's everywhere, by place (a room; outdoors 0x10000 + the area), one sprite's
    private readonly Dictionary<int, ushort[][]> s_types = new();
    private readonly Dictionary<int, Dictionary<int, ushort[][]>> s_places = new();
    private readonly ushort[][][] s_slots = new ushort[16][][];
    private readonly int[] s_slotTypes = new int[16];

    /// <summary>BGR555 (the Super Nintendo's colors) of an RGB color (0-255 each).</summary>
    public int Bgr555(int r, int g, int b) => (r >> 3 & 31) | (g >> 3 & 31) << 5 | (b >> 3 & 31) << 10;

    /// <summary>Sprites of type <paramref name="type"/> drawing in sprite palette <paramref name="palette"/> (0-7;
    /// -1: their type's) in colors of their own everywhere (null: the palette's).</summary>
    public void SetColors(SpriteId type, int palette, IReadOnlyList<int> colors)
    {
        int spriteType = (int)type;
        Put(s_types, spriteType, palette < 0 ? Of(type) : palette, colors);
        Hook();
    }

    /// <summary>One sprite (while it lives) drawing in sprite palette <paramref name="palette"/> (-1: its type's) in
    /// colors of its own (null: the palette's).</summary>
    public void SetColors(Sprite sprite, int palette, IReadOnlyList<int> colors) => SetSlotColors(sprite.Slot, palette, colors);

    internal void ClearSlot(int k)
    {
        if (k < 0 || k >= 16 || s_slots[k] == null) return;
        s_slots[k] = null;
        Hook();
    }

    internal void SetSlotColors(int k, int palette, IReadOnlyList<int> colors)
    {
        if (k < 0 || k >= 16)
            return;
        if (s_slots[k] == null || s_slotTypes[k] != Ram.sprite_type[k])
            s_slots[k] = new ushort[8][];
        s_slotTypes[k] = Ram.sprite_type[k];
        s_slots[k][(palette < 0 ? Of((SpriteId)Ram.sprite_type[k]) : palette) & 7] = colors == null ? null : Make(colors);
        Hook();
    }

    /// <summary>In room <paramref name="room"/>, sprites of type <paramref name="type"/> drawing in sprite palette
    /// <paramref name="palette"/> (-1: their type's) in colors of their own.</summary>
    public void SetRoomColors(Room room, SpriteId type, int palette, IReadOnlyList<int> colors) =>
        SetPlace(room.Number, (int)type, palette, colors);

    /// <summary>The same in an overworld area.</summary>
    public void SetAreaColors(Area area, SpriteId type, int palette, IReadOnlyList<int> colors) =>
        SetPlace(0x10000 + (int)area.Id, (int)type, palette, colors);

    /// <summary>Every sprite's own colors taken away.</summary>
    public void Clear()
    {
        s_types.Clear();
        s_places.Clear();
        System.Array.Clear(s_slots);
        Hook();
    }

    private void SetPlace(int place, int spriteType, int palette, IReadOnlyList<int> colors)
    {
        if (!s_places.TryGetValue(place, out var types))
            s_places[place] = types = new();
        Put(types, spriteType, palette < 0 ? Of((SpriteId)spriteType) : palette, colors);
        Hook();
    }

    private void Put(Dictionary<int, ushort[][]> types, int type, int palette, IReadOnlyList<int> colors)
    {
        if (!types.TryGetValue(type, out var byPalette))
            types[type] = byPalette = new ushort[8][];
        byPalette[palette & 7] = colors == null ? null : Make(colors);
    }

    // colors 1-15 given (-1: the palette's) -> by color index, BGR555 | 0x8000 where replaced
    private ushort[] Make(IReadOnlyList<int> colors)
    {
        var c = new ushort[16];
        for (int i = 0; i < colors.Count && i < 15; i++)
            if (colors[i] >= 0)
                c[i + 1] = (ushort)(colors[i] & 0x7fff | 0x8000);
        return c;
    }

    private void Hook()
    {
        bool any = s_types.Count > 0 || s_places.Count > 0 || System.Array.Exists(s_slots, x => x != null);
        ModHost.Enemies.SpriteColors = any ? ColorsOf : null;
    }

    // the colors sprite k draws in now, by palette (one sprite's over its place's over its type's)
    private ushort[][] ColorsOf(int k)
    {
        int type = Ram.sprite_type[k];
        ushort[][] slot = null, place = null, all = null;
        if (s_slots[k] != null)
        {
            if (Ram.sprite_state[k] != 0 && s_slotTypes[k] == type) slot = s_slots[k];
            else s_slots[k] = null;   // (gone: the slot taken by another sprite)
        }
        int at = Ram.player_is_indoors != 0 ? Ram.dungeon_room_index : 0x10000 + Ram.overworld_screen_index;
        if (s_places.TryGetValue(at, out var types)) types.TryGetValue(type, out place);
        s_types.TryGetValue(type, out all);
        if (slot == null && place == null && all == null)
            return null;
        if (place == null && all == null) return slot;
        if (slot == null && all == null) return place;
        if (slot == null && place == null) return all;
        var r = new ushort[8][];
        for (int p = 0; p < 8; p++)
            r[p] = slot?[p] ?? place?[p] ?? all?[p];
        return r;
    }

    /// <summary>The sprite palette (0-7) a game sprite type takes.</summary>
    public int Of(SpriteId type) => (int)type is int spriteType and >= 0 and < 0xF3 ? ZeldaGame.Sprite.kSpriteInit_Flags3[spriteType] >> 1 & 7 : 0;

    /// <summary>The three changing sprite palettes (palette 0's, 5's, 6's left half) of a room palette (header byte 1).</summary>
    public (int Sp0, int Sp5, int Sp6) OfRoomPalette(int palette) => Triforge.ZeldaGame.Dungeon.SpritePalettesOf(palette);

    /// <summary>The three changing sprite palettes of an overworld area's sprite palette number (its byte of
    /// kOverworldSpritePalettes; -1: the area keeps the one shown before) in a world.</summary>
    public (int Sp0, int Sp5, int Sp6) OfAreaPalette(int palette, bool darkWorld) =>
        (darkWorld ? 3 : 1, LoadGfx.kOwSprPalInfo[palette * 2], LoadGfx.kOwSprPalInfo[palette * 2 + 1]);

    /// <summary>The 7 colors (1-7) of changing sprite palette <paramref name="row"/> (0, 5 or 6) number <paramref name="set"/>
    /// (as <see cref="OfRoomPalette"/> gives them), read as the game reads them (past its table, on into the next ones
    /// of the ROM); null past those.</summary>
    public int[] Colors(int row, int set)
    {
        // the ROM's order: the palette 0 sets (12), the misc sprites' (11), the palette 5 / 6 sets (24)
        var words = new List<ushort>();
        foreach (var name in new[] { "kPalette_SpriteAux3", "kPalette_MiscSprite_Indoors", "kPalette_SpriteAux1" })
        {
            var t = GameData.Instance.Assets.Get(name);
            for (int i = 0; i + 1 < t.Length; i += 2)
                words.Add(System.BitConverter.ToUInt16(t, i));
        }
        int at = (row == 0 ? 0 : 84 + 77) + set * 7;
        if (set < 0 || at + 7 > words.Count)
            return null;
        var c = new int[7];
        for (int i = 0; i < 7; i++)
            c[i] = words[at + i];
        return c;
    }

    // The palettes the game loaded with the last entrance (its room's palette's): the game keeps them from room to
    // room; a room whose sprites take another room's (a boss moved: Game.Rules.Bosses) has those loaded as Link comes in, the
    // others those again.
    private (int, int, int) s_entrance;

    internal void RoomEntered(int room, bool loaded)
    {
        if (loaded)
            s_entrance = Triforge.ZeldaGame.Dungeon.SpritePalettesOf(RoomRegistry.Instance.Get(room).Palette);
        (int, int, int) want = s_entrance;
        if (ModHost.Enemies.SpritePalettesFrom?.Invoke(room) is int from and >= 0)
            want = Triforge.ZeldaGame.Dungeon.SpritePalettesOf(from);
        if (want == (Ram.palette_sp0l, Ram.palette_sp5l, Ram.palette_sp6l))
            return;
        (Ram.palette_sp0l, Ram.palette_sp5l, Ram.palette_sp6l) = ((byte)want.Item1, (byte)want.Item2, (byte)want.Item3);
        LoadGfx.ReloadSpriteAuxPalettes();
        ModLog.Write("game", $"room {room:x}: sprite palettes {want.Item1} {want.Item2} {want.Item3}");
    }
}
