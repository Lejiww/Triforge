namespace Triforge.Engine.Achievements;

/// <summary>
/// What plays when an achievement's card shows: one of the game's own sound effects (as the game plays them: channel
/// 1 or 2, 0x01-0x3F), a sound file (a mod's, its full path), or nothing.
/// </summary>
public sealed class UnlockSound
{
    /// <summary>1 or 2 for a game's effect, 0 for a file or nothing.</summary>
    public int Channel { get; }
    /// <summary>The game's effect (0x01-0x3F), 0 for a file or nothing.</summary>
    public int Effect { get; }
    /// <summary>A sound file's full path, null for a game's effect or nothing.</summary>
    public string File { get; }

    private UnlockSound(int channel, int effect, string file)
    {
        Channel = channel;
        Effect = effect;
        File = file;
    }

    /// <summary>No sound.</summary>
    public static readonly UnlockSound None = new(0, 0, null);

    /// <summary>One of the game's sound effects.</summary>
    public static UnlockSound GameEffect(int effect, int channel = 2) =>
        effect is >= 1 and <= 0x3f && channel is 1 or 2
            ? new UnlockSound(channel, effect, null)
            : throw new System.ArgumentOutOfRangeException(nameof(effect), "a game's sound effect: 0x01-0x3F, channel 1 or 2");

    /// <summary>A sound file (.wav, .ogg, .mp3: its full path).</summary>
    public static UnlockSound FromFile(string path) =>
        string.IsNullOrEmpty(path) ? throw new System.ArgumentException("a sound file's path", nameof(path)) : new UnlockSound(0, 0, path);

    public bool IsNone => Effect == 0 && File == null;

    /// <summary>
    /// Plays it now: a file over the game's sound; a game's effect as the game asks for one (its channel's value, sent
    /// to the sound chip by the next frame's NMI), when the game asks for nothing else on it this frame. False: that
    /// channel is taken this frame (try again at the next).
    /// </summary>
    public bool Play()
    {
        if (File != null)
        {
            Triforge.ZeldaGame.Audio.PlayEffect(File);
            return true;
        }
        if (Effect == 0)
            return true;
        if (Channel == 1)
        {
            if (Triforge.ZeldaGame.Ram.sound_effect_1 != 0) return false;
            Triforge.ZeldaGame.Ram.sound_effect_1 = (byte)Effect;
        }
        else
        {
            if (Triforge.ZeldaGame.Ram.sound_effect_2 != 0) return false;
            Triforge.ZeldaGame.Ram.sound_effect_2 = (byte)Effect;
        }
        return true;
    }

    public override string ToString() => File ?? (Effect != 0 ? $"game:{Channel}:0x{Effect:X2}" : "none");
}
