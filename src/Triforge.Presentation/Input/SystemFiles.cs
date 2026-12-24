using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Triforge.Presentation.Input;

/// <summary>
/// The system's own screens to choose a file and to keep one, where the game may not look at the folders itself (Android's
/// activity sets them; null elsewhere: the game has its own). They answer from any thread: the answers wait here until the
/// game's thread takes them.
/// </summary>
public static class SystemFiles
{
    /// <summary>Asks for a file of these kinds (".json"); given its name and its bytes, null when the player changed their mind.</summary>
    public static Action<IReadOnlyList<string>, Action<string, byte[]>> Choose;

    /// <summary>Asks where to keep a file of that name with these bytes; told the name it was given, null when it is not kept.</summary>
    public static Action<string, byte[], Action<string>> Keep;

    /// <summary>What is to be done by the game's thread.</summary>
    public static readonly ConcurrentQueue<Action> Answers = new();
}
