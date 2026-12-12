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
}
