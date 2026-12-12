using Triforge.ZeldaGame;

namespace Triforge.Api;

public sealed partial class GameSound
{
    /// <summary>
    /// Plays a music file anywhere (a full path: a game data's own music...), as <see cref="PlayMusicFile"/> does a
    /// mod's: .ogg, .mp3, .wav or MSU-1 .pcm, looping from <paramref name="loopSeconds"/>; false if it cannot be played.
    /// </summary>
    public bool PlayMusicAt(string path, double? loopSeconds = null) => Audio.PlayModMusic(path, loopSeconds);

    /// <summary>Plays a sound effect file anywhere (a full path), <paramref name="pan"/> -1 left to 1 right, at a volume 0-1.</summary>
    public bool PlayEffectAt(string path, float pan = 0, float volume = 1) => Audio.PlayEffect(path, pan, volume: volume);
}
