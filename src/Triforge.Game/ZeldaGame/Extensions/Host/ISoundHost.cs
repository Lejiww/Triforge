namespace Triforge.ZeldaGame;

/// <summary>What the game's sound asks of the layers above.</summary>
public interface ISoundHost
{
    /// <summary>
    /// The sound of a render is made and the sound buses that process (<see cref="AudioBus"/>) hold their input
    /// (<c>samples</c> stereo frames at <c>sampleRate</c>): each bus's processor fills its Output, the wet sound mixed in
    /// next. Audio lock held. The original game has no buses: nothing.
    /// </summary>
    void ProcessBuses(int samples, int sampleRate);
    /// <summary>
    /// The recording of the player's music pack (its number, <paramref name="isThere"/> telling the ones it has) to play for a
    /// track. The original game: the track's own number.
    /// </summary>
    int RecordingFor(int track, System.Func<int, bool> isThere);
    /// <summary>The music is not heard, whatever the options say.</summary>
    bool MusicOff { get; }
    /// <summary>The game does not wait for the end of the music of a pendant or a crystal.</summary>
    bool FanfaresAreShort { get; }
    /// <summary>The sound effects in another order (<see cref="EffectTables"/>), null: the game's.</summary>
    EffectTables Effects { get; }
}
