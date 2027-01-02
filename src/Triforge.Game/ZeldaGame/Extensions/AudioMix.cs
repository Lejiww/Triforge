
namespace Triforge.ZeldaGame;

/// <summary>
/// The options' Music and Sound effects switches. The N-SPC sound driver lends voices to sound effects
/// (SpcPlayer.IsChanOn bit set) and plays music on the others, so muting is done per voice at mixing time. The files
/// played over the chip follow them too: the music ones (MSU-1, packs, a mod's) by <see cref="MusicOff"/>, the others
/// (the mods' effects and loops, the storm's thunder, an achievement's sound) by <see cref="EffectsOff"/>; they go on
/// unheard, so that turned on again they are where they should be.
/// </summary>
public static class AudioMix
{
    /// <summary>The game is not heard, only the mods' files are (the game goes back: its sound would be in pieces).</summary>
    public static bool GameOff { get => s_gameOff || GameHost.PortAdditions && GameHost.Sound.GameOff; set => s_gameOff = value; }
    private static bool s_gameOff;

    public static bool MusicOff => GameHost.PortAdditions && (!Config.Instance.Music || GameHost.Sound.MusicOff || GameOff);
    /// <summary>A mod's own music (<see cref="Audio.PlayModMusic"/>) is not heard: heard where only the game is silent (a mod that is a game of its own).</summary>
    internal static bool ModMusicOff => MusicOff && (!Config.Instance.Music || GameHost.Sound.MusicOff || s_gameOff);
    public static bool EffectsOff => GameHost.PortAdditions && !Config.Instance.SoundEffects;

    /// <summary>The level of the sound files played over the chip (0: the sound effects are off).</summary>
    public static float EffectsLevel => EffectsOff ? 0 : Config.Instance.MsuVolume / 100f;

    /// <summary>
    /// Where a sound effect plays (10: the middle; the sound driver's volume table) for the side the game asked: 0x80
    /// left, 0x40 right, 0 the middle. The game's own sides leave one speaker with almost nothing, which on headphones
    /// makes a sound at the side of the screen seem faint: the options' Effects to the sides brings them closer.
    /// </summary>
    public static int EffectPan(byte side)
    {
        int away = !GameHost.PortAdditions ? 6 : Config.Instance.EffectSides switch { 1 => 2, 2 => 0, _ => 6 };
        if (Partners.Persons > 1 && !Partners.OneScreen && !Partners.SharesPicture)
            away = 0;   // (each looks at a part of the world of his own: a side of the screen is not the same for all)
        if (MirrorWorld.World)
            away = -away;   // (what is on the left is heard there)
        return (side & 0x80) != 0 ? 10 + away : (side & 0x40) != 0 ? 10 - away : 10;
    }

    // ---- a sound effect of the game played lower, for a card beside the game (an achievement)

    private const int kSoft = FullLevel * 11 / 20;
    private static (int Port, byte Effect, int Samples) s_soft;   // the next one to start so, waited for a short time only

    /// <summary>That effect of the game (channel 1 or 2), asked for now, is played a little lower than the game's own.</summary>
    public static void Soften(int channel, int effect) => s_soft = (channel + 1, (byte)effect, 32000 / 4);

    /// <summary>An effect starts on a voice: its level. The voices one effect takes come one after the other, each with the next one's number.</summary>
    internal static int EffectLevel(int port, byte effect, byte next)
    {
        if (s_soft.Samples <= 0 || s_soft.Port != port || s_soft.Effect != (effect & 0x3f) || !GameHost.PortAdditions)
            return FullLevel;
        s_soft = (next & 0x3f) == 0 ? default : s_soft with { Effect = (byte)(next & 0x3f) };
        return kSoft;
    }

    // ---- a song that comes up from silence (the open world, where no change of picture hides its first notes)

    /// <summary>The music's level at its full volume.</summary>
    public const int FullLevel = 4096;
    private const int kRise = 32000 * 3 / 2;   // a second and a half, in samples of the sound chip
    private static int s_rise;                 // the samples left before the music is at its full volume
    private static byte s_raised;              // the song to come up so as it starts (0: none)

    /// <summary>That song, asked for now, comes up from silence as it starts.</summary>
    public static void RaiseSong(byte song) => s_raised = song;

    /// <summary>The game's music is sent a command: a song starts, at its full volume unless it was to come up.</summary>
    internal static void OnMusicControl(byte control)
    {
        if (control >= 0xf0)
            return;
        s_rise = control == s_raised && GameHost.PortAdditions ? kRise : 0;
        s_raised = 0;
    }

    /// <summary>A moment of the game was put back: its music as it was.</summary>
    internal static void OnStateLoaded() => (s_rise, s_raised) = (0, 0);

    /// <summary>The music's level now (0-<see cref="FullLevel"/>).</summary>
    internal static int MusicLevel => s_rise == 0 ? FullLevel : (int)((long)(kRise - s_rise) * FullLevel / kRise);

    /// <summary>The level of the game's own music, played by the sound chip: lower where the player chose so.</summary>
    internal static int ChipMusicLevel => GameHost.PortAdditions ? MusicLevel * Config.Instance.MusicVolume / 100 : MusicLevel;

    /// <summary>The music files of one picture (stereo) as they come up: from level <paramref name="from"/> to the level now.</summary>
    internal static void Rise(short[] music, int samples, int from)
    {
        int to = MusicLevel;
        for (int i = 0; i < samples; i++)
        {
            int level = from + (to - from) * i / samples;
            music[i * 2] = (short)(music[i * 2] * level / FullLevel);
            music[i * 2 + 1] = (short)(music[i * 2 + 1] * level / FullLevel);
        }
    }

    /// <summary>That many samples of the sound chip went by.</summary>
    internal static void Played(int samples)
    {
        if (s_rise > 0)
            s_rise = System.Math.Max(0, s_rise - samples);
        if (s_soft.Samples > 0)
            s_soft.Samples -= samples;
    }

    public static byte MuteMask(byte sfxVoices)
    {
        if (GameOff) return 0xff;
        byte mask = 0;
        if (MusicOff) mask |= (byte)~sfxVoices;
        if (EffectsOff) mask |= sfxVoices;
        return mask;
    }
}
