using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// A mod's sound playing on in a loop (<see cref="GameSound.PlayLoop"/>): crickets in the night, a stream, a wind.
/// Change its <see cref="Volume"/> and <see cref="Pan"/> at any time (smoothed, nothing clicks); <see cref="Stop"/> fades
/// it out. Heard at the game's mod sounds' volume (the player's music pack volume), over the game's sound.
/// <code>
/// var crickets = Game.Sound.PlayLoop(ctx, "Content/crickets.ogg", volume: 0);
/// crickets.Volume = Game.Time.IsNight ? 0.5f : 0f;   // each frame
/// </code>
/// </summary>
public sealed class SoundLoop
{
    private readonly Audio.ModLoop _loop;

    internal SoundLoop(Audio.ModLoop loop) => _loop = loop;

    /// <summary>How loud, 0 (silent, still playing) .. 1.</summary>
    public float Volume { get => _loop.TargetVolume; set => _loop.TargetVolume = value; }

    /// <summary>Where it is heard, -1 left .. 1 right.</summary>
    public float Pan { get => _loop.TargetPan; set => _loop.TargetPan = value; }

    /// <summary>It still plays (false once stopped, or at its end for one played once).</summary>
    public bool IsPlaying => _loop.Playing;

    /// <summary>Fades it out over <paramref name="seconds"/>, then it stops for good.</summary>
    public void Stop(double seconds = 0.5) => _loop.Stop(seconds);
}
