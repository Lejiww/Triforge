
namespace Triforge.ZeldaGame;

/// <summary>
/// Separate music / sound effect volume switches. The N-SPC sound driver lends voices to sound effects
/// (SpcPlayer.IsChanOn bit set) and plays music on the others, so muting is done per voice at mixing time.
/// </summary>
public static class AudioMix
{
    public static byte MuteMask(byte sfxVoices)
    {
        if (!GameHost.PortAdditions)
            return 0;
        var cfg = Config.Instance;
        byte mask = 0;
        if (!cfg.Music) mask |= (byte)~sfxVoices;
        if (!cfg.SoundEffects) mask |= sfxVoices;
        return mask;
    }
}
