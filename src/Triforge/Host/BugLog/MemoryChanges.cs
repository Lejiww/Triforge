using System;
using System.Collections.Generic;
using System.Text;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// What the game's code did, frame by frame: every value of its RAM that a frame changed, by its name in the code, what
/// it was and what it is ("orange_blue_barrier_state 0>1"). A value that changes all the time (a timer, a place) is told
/// a few times, then left out until it rests: its value then is told ("link_x_coord =1234"). The maps' tables are
/// counted, not listed. Read only: the game's RAM is compared with a copy.
/// </summary>
internal sealed class MemoryChanges
{
    // The parts where the game keeps its state, one value after the other (not the pictures', the colors', the tile maps' nor a
    // message's letters)
    private static readonly (int From, int To)[] kValues =
    {
        (0x0000, 0x0800), (0x0AA0, 0x1000), (0x1800, 0x1B00), (0x1CC0, 0x2000), (0xC100, 0xC230), (0xC2F8, 0xC300), (0xF000, 0xF500), (0x1DF80, 0x1F800), (0x1F9C2, 0x1FA5C),
    };
    private const int kBlocks = 0x500, kBlocksEnd = 0x5A0;   // a room's blocks to push; outdoors, a place to put tiles together
    private static readonly (int From, int To, string Name)[] kMaps =
    {
        (0x2000, 0x4000, "tiles of the lower map"), (0x4000, 0x6000, "tiles of the upper map"), (0x12000, 0x14000, "tiles' behavior"),
    };

    private const int kChange = 16, kMuted = 40;   // a change heats a value, a frame cools it by one: 3 changes at once, or one every 16 frames
    private const int kMost = 60;                  // values told of one frame (a room loaded changes them all)

    private readonly byte[] _was = new byte[0x20000];
    private readonly int[] _heat = new int[0x20000], _at = new int[0x20000];
    private readonly bool[] _muted = new bool[0x20000];
    private readonly List<int> _resting = new();
    private readonly byte[,] _more = new byte[4, 256];   // the sprites of the slots past the game's 16
    private readonly StringBuilder _text = new();
    private int _frame, _told, _left;
    private bool _known;

    /// <summary>Forgets what was: the next frame only looks.</summary>
    public void Restart() => _known = false;

    /// <summary>After a frame: what it changed, null when nothing worth telling did.</summary>
    public string Take()
    {
        byte[] now = Ram.g_ram;
        if (!_known)
        {
            Keep(now);
            _known = true;
            return null;
        }
        _frame++;
        _told = _left = 0;
        _text.Clear();
        foreach (var (from, to) in kValues)
            Values(now, from, to);
        MoreSprites();
        foreach (var (from, to, name) in kMaps)
        {
            int n = 0;
            if (!now.AsSpan(from, to - from).SequenceEqual(_was.AsSpan(from, to - from)))
                for (int a = from; a < to; a++)
                    if (now[a] != _was[a])
                        n++;
            if (n != 0)
                Say($"{name}: {n} bytes");
        }
        Rested(now);
        if (_left != 0)
            _text.Append(", and ").Append(_left).Append(" more");
        Keep(now);
        return _text.Length == 0 ? null : _text.ToString();
    }

    private void Keep(byte[] now) => Buffer.BlockCopy(now, 0, _was, 0, _was.Length);

    private void Values(byte[] now, int from, int to)
    {
        for (int a = from; a < to; a += 8)
        {
            if (a + 8 <= to && BitConverter.ToUInt64(now, a) == BitConverter.ToUInt64(_was, a))
                continue;
            for (int b = a; b < Math.Min(a + 8, to); b++)
                if (now[b] != _was[b])
                {
                    var (at, size, name) = MemoryNames.Of(b);
                    if (!Drawing(name) && (at is < kBlocks or >= kBlocksEnd || Ram.player_is_indoors != 0))
                        Value(now, at, size, name);
                    b = Math.Max(b, at + size - 1);
                }
        }
    }

    // What only serves to draw, or says again what another value says: it would hide the rest.
    private static bool Drawing(string name)
    {
        if (!s_drawing.TryGetValue(name, out bool drawing))
            s_drawing[name] = drawing = Array.Exists(kDrawing, d => name.StartsWith(d, StringComparison.Ordinal));
        return drawing;
    }

    private static readonly Dictionary<string, bool> s_drawing = new();
    private static readonly string[] kDrawing =
    {
        "dma_", "oam_", "scratch_", "joypad1", "filtered_joypad", "value_computed_for_player_oam", "link_dma_", "player_oam_", "link_direction_mask_",
        "link_x_coord_prev", "link_y_coord_prev", "link_x_coord_safe", "link_y_coord_safe", "link_subpixel", "link_num_orthogonal", "attract_",
        "BG1", "BG2", "BG3", "camera_", "link_x_coord_copy", "link_y_coord_copy", "link_direction_facing_mirror",
        "vwf_", "text_", "dialogue_msg_", "dialogue_text_", "byte_7E1CDF", "map16_load_",
    };

    /// <summary>The game's values that are not 0 now (not the tables', nor the saved game's), by name.</summary>
    public static IEnumerable<(string Name, int Value)> NotZero()
    {
        byte[] now = Ram.g_ram;
        foreach (var (from, to) in kValues)
            for (int a = from; a < to && a < kSaved; a++)
            {
                var (at, size, name) = MemoryNames.Of(a);
                if (at != a || name.EndsWith(']') || name.EndsWith("_cached", StringComparison.Ordinal) || name.EndsWith("_exit", StringComparison.Ordinal) || IsScratch(name) || name.StartsWith("0x", StringComparison.Ordinal) || Drawing(name) || Array.Exists(kPicture, d => name.StartsWith(d, StringComparison.Ordinal)))
                    continue;
                if (Read(now, at, size) is var value and not 0)
                    yield return (name, value);
            }
    }

    // R0 to R20: what the game writes down for a moment, in the middle of a sum
    private static bool IsScratch(string name) => name.Length is 2 or 3 && name[0] == 'R' && char.IsAsciiDigit(name[1]);

    private const int kSaved = 0xF000;
    private static readonly string[] kPicture = { "frame_counter", "nmi_", "INIDISP", "TM_", "TS_", "TMW_", "TSW_", "W12SEL", "W34SEL", "WOBJSEL", "CGWSEL", "CGADSUB", "COLDATA", "MOSAIC", "HDMAEN", "BGMODE", "flag_update_", "palette_", "overworld_palette", "ow_pal", "irq_", "virq_",
        "poly_", "intro_", "spotlight_", "thread_", "byte_", "word_", "dung_line_ptrs", "dung_draw_", "dung_load", "tilemap_location", "aux_bg_", "sprite_gfx_", "main_tile_", "aux_tile_", "animated_tile", "sprite_graphics", "misc_sprites_graphics", "sprcoll_", "link_palette", "sort_sprites" };

    private void Value(byte[] now, int at, int size, string name)
    {
        _heat[at] = Math.Max(0, _heat[at] - (_frame - _at[at])) + kChange;
        _at[at] = _frame;
        if (_muted[at])
            return;
        if (_heat[at] > kMuted)
        {
            _muted[at] = true;
            _resting.Add(at);
            return;
        }
        Say($"{Whose(name)} {Read(_was, at, size):X}>{Read(now, at, size):X}");
    }

    // The values left out for changing all the time that no longer do
    private void Rested(byte[] now)
    {
        for (int i = _resting.Count - 1; i >= 0; i--)
        {
            int at = _resting[i];
            if (_frame - _at[at] < kMuted)
                continue;
            _resting.RemoveAt(i);
            _muted[at] = false;
            _heat[at] = 0;
            var (_, size, name) = MemoryNames.Of(at);
            Say($"{Whose(name)} ={Read(now, at, size):X}");
        }
    }

    private void MoreSprites()
    {
        for (int k = ExtSpriteSlots.First; k <= Math.Min(ExtSpriteSlots.Last, 255); k++)
        {
            One(0, k, Ram.sprite_type[k], "sprite_type");
            One(1, k, Ram.sprite_state[k], "sprite_state");
            One(2, k, Ram.sprite_ai_state[k], "sprite_ai_state");
            One(3, k, Ram.sprite_health[k], "sprite_health");
        }
    }

    private void One(int what, int k, byte now, string name)
    {
        if (_more[what, k] == now)
            return;
        Say($"{Whose($"{name}[{k}]")} {_more[what, k]:X}>{now:X}");
        _more[what, k] = now;
    }

    // "sprite_D[13]" as "sprite_D[13 RunningMan]": who is in that slot.
    private static string Whose(string name)
    {
        if (!name.StartsWith("sprite_", StringComparison.Ordinal) || !name.EndsWith(']'))
            return name;
        int open = name.IndexOf('[') + 1;
        int k = int.Parse(name.AsSpan(open, name.Length - open - 1));
        if (k > ExtSpriteSlots.Last || Ram.sprite_state[k] == 0)
            return name;
        return Enum.GetName((SpriteId)Ram.sprite_type[k]) is { } who ? $"{name[..^1]} {who}]" : name;
    }

    private void Say(string what)
    {
        if (_told++ >= kMost)
        {
            _left++;
            return;
        }
        if (_text.Length != 0)
            _text.Append(", ");
        _text.Append(what);
    }

    private static int Read(byte[] ram, int at, int size) => size == 2 ? BitConverter.ToUInt16(ram, at) : ram[at];
}
