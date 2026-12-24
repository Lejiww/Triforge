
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

    public static byte MuteMask(byte sfxVoices)
    {
        byte mask = 0;
        if (MusicOff) mask |= (byte)~sfxVoices;
        if (EffectsOff) mask |= sfxVoices;
        return mask;
    }
}
