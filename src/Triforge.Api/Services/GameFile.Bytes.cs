using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <remarks>
/// The game file being played as the game keeps it (WRAM 0x7EF000-0x7EF4FF, written to SRAM when the game saves):
/// what Link has and what he did. For the values the properties do not cover: by name (<see cref="FileField"/>) or by offset. Some offsets:
/// 0x340-0x35B the items (bow, boomerang, hookshot, bombs, mushroom / powder, fire rod, ice rod, Bombos, Ether, Quake,
/// lamp, hammer, shovel / flute, net, book, bottle, Somaria, Byrna, cape, mirror, gloves, boots, flippers, pearl, -,
/// sword, shield, armor), 0x35C-0x35F the bottles, 0x360 rupees (word), 0x364 / 0x366 / 0x368 compasses, big keys,
/// maps (words, a bit per dungeon), 0x36B heart pieces, 0x36C health capacity, 0x36F keys, 0x370 / 0x371 bomb and
/// arrow capacity upgrades, 0x374 pendants, 0x37A crystals, 0x37B magic use (0 normal, 1 half, 2 quarter), 0x3C5 story
/// progress (0 start, 1 sword from the uncle, 2 Zelda rescued, 3 Agahnim beaten), 0x3C6 progress flags, 0x3C7 map
/// marker, 0x3C8 start places, 0x3CC follower.
/// </remarks>
public sealed partial class GameFile
{
    /// <summary>The file's size: 0x500 bytes.</summary>
    public int Size => 0x500;

    /// <summary>
    /// Game file 1-3 holds a save (the cartridge's check: the file select shows it). For the file select, where no
    /// file is played yet: show something of each file with <see cref="ModFileData.GetOf{T}"/>.
    /// </summary>
    public bool HasSave(int file) =>
        file >= 1 && file <= 3 && System.BitConverter.ToUInt16(ZeldaRtl.Env.sram, (file - 1) * Size + 0x3E5) == 0x55AA;

    /// <summary>A field of the file by its name.</summary>
    public int this[FileField field]
    {
        get => this[(int)field];
        set => this[(int)field] = value;
    }

    /// <summary>A byte of the file by its offset (0x000-0x4FF), for what has no name (<see cref="FileField"/>) and the API's objects do not cover.</summary>
    public int this[int offset]
    {
        get => Ram.g_ram[0xF000 + Check(offset)];
        set => Ram.g_ram[0xF000 + Check(offset)] = (byte)value;
    }

    /// <summary>The file's words (two bytes, the low one first): <c>Game.File.Words[FileField.Rupees]</c>.</summary>
    public FileWords Words { get; } = new();

    internal int Byte(int offset) => this[offset];
    internal void SetByte(int offset, int value) => this[offset] = value;
    internal int Word(int offset) => Byte(offset) | Byte(offset + 1) << 8;
    internal void SetWord(int offset, int value)
    {
        SetByte(offset, value);
        SetByte(offset + 1, value >> 8);
    }

    private int Check(int offset) =>
        (uint)offset < Size ? offset : throw new System.ArgumentOutOfRangeException(nameof(offset), "0x000-0x4FF");
}

/// <summary>The game file's words by offset (<see cref="GameFile.Words"/>).</summary>
public sealed class FileWords
{
    internal FileWords() { }

    /// <summary>The word of a field by its name.</summary>
    public int this[FileField field]
    {
        get => GameFile.Instance.Word((int)field);
        set => GameFile.Instance.SetWord((int)field, value);
    }

    /// <summary>The word at an offset (0x000-0x4FE).</summary>
    public int this[int offset]
    {
        get => GameFile.Instance.Word(offset);
        set => GameFile.Instance.SetWord(offset, value);
    }
}
