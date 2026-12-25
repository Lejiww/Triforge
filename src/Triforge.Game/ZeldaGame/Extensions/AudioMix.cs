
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
    public static bool MusicOff => GameHost.PortAdditions && (!Config.Instance.Music || GameHost.Sound.MusicOff);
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
        return (side & 0x80) != 0 ? 10 + away : (side & 0x40) != 0 ? 10 - away : 10;
    }

    public static byte MuteMask(byte sfxVoices)
    {
        byte mask = 0;
        if (MusicOff) mask |= (byte)~sfxVoices;
        if (EffectsOff) mask |= sfxVoices;
        return mask;
    }
}
