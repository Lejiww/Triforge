namespace Triforge.ZeldaGame;

/// <summary>
/// The sound chip's tables of the game's effects (its ports 2 and 3, 63 effects each): where each one's notes are, and the
/// effect that plays with it (0: none). <see cref="ISoundHost.Effects"/> gives others, made of the game's own.
/// </summary>
public sealed class EffectTables
{
    public const int Count = 63;
    private const int Sounds2 = 0x1820, Next2 = 0x189e, Sounds3 = 0x191c, Next3 = 0x199a;

    /// <summary>For port 2 then 3, by effect (0: not used): the port and the effect whose notes are played, the effect of its port played with it.</summary>
    public readonly (byte Port, byte Effect)[][] Plays = { new (byte, byte)[Count + 1], new (byte, byte)[Count + 1] };
    public readonly byte[][] With = { new byte[Count + 1], new byte[Count + 1] };

    internal static ushort Sound(byte[] ram, int port, int effect)
    {
        if (GameHost.Sound.Effects is { } tables && effect is > 0 and <= Count && tables.Plays[port - 2][effect] is { Effect: > 0 } played)
            (port, effect) = played;
        int at = (port == 2 ? Sounds2 : Sounds3) + (effect - 1) * 2;
        return (ushort)(ram[at] | ram[at + 1] << 8);
    }

    internal static byte Next(byte[] ram, int port, int effect) =>
        GameHost.Sound.Effects is { } tables && effect is > 0 and <= Count && tables.Plays[port - 2][effect].Effect > 0
            ? tables.With[port - 2][effect] : ram[(port == 2 ? Next2 : Next3) + effect - 1];
}
