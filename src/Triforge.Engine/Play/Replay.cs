using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>What one game frame is given: the joypad's buttons and whether music plays (APUI00, which the game waits on).</summary>
public readonly record struct FrameInput(ushort Buttons, bool Music);

/// <summary>
/// A replay: the whole game at its start (a state in memory) and every frame's buttons after it, with the game's
/// fingerprint. The same game (code, data, options, mods) plays it again frame for frame: the game is deterministic.
/// File: "TFREPLAY", then compressed: version, fingerprint, start state, frames (buttons, music, how many frames).
/// </summary>
public sealed class ReplayData
{
    public SessionFingerprint Fingerprint { get; init; }
    public ZeldaRtl.GameSnapshot Start { get; init; }
    public List<FrameInput> Frames { get; init; } = new();

    private static readonly byte[] kMagic = Encoding.ASCII.GetBytes("TFREPLAY");

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        using var f = File.Create(path);
        f.Write(kMagic);
        using var z = new GZipStream(f, CompressionLevel.Optimal);
        var w = new BinaryWriter(z);
        w.Write(1);
        w.Write(Fingerprint.ToJson());
        byte[] start = Start.ToBytes();
        w.Write(start.Length);
        w.Write(start);
        w.Write(Frames.Count);
        for (int i = 0; i < Frames.Count;)
        {
            int run = 1;
            while (i + run < Frames.Count && Frames[i + run] == Frames[i])
                run++;
            w.Write(Frames[i].Buttons);
            w.Write(Frames[i].Music);
            w.Write7BitEncodedInt(run);
            i += run;
        }
        w.Flush();
    }

    public static ReplayData Load(string path)
    {
        using var f = File.OpenRead(path);
        var magic = new byte[kMagic.Length];
        if (f.ReadAtLeast(magic, magic.Length, false) != magic.Length || !magic.AsSpan().SequenceEqual(kMagic))
            throw new InvalidDataException("not a replay");
        using var z = new GZipStream(f, CompressionMode.Decompress);
        var r = new BinaryReader(z);
        if (r.ReadInt32() != 1)
            throw new InvalidDataException("a replay of a newer version of the game");
        var fp = SessionFingerprint.FromJson(r.ReadString());
        var start = ZeldaRtl.GameSnapshot.FromBytes(r.ReadBytes(r.ReadInt32()));
        int count = r.ReadInt32();
        var frames = new List<FrameInput>(count);
        while (frames.Count < count)
        {
            var fi = new FrameInput(r.ReadUInt16(), r.ReadBoolean());
            for (int run = r.Read7BitEncodedInt(); run > 0; run--)
                frames.Add(fi);
        }
        return new ReplayData { Fingerprint = fp, Start = start, Frames = frames };
    }
}

/// <summary>
/// The replay recorded or played now: every game frame's input goes through <see cref="Frame"/> before the mods and
/// the game see it. Recording keeps the player's buttons and the music heard; playing gives the recorded ones instead.
/// </summary>
public static class Replay
{
    private static ReplayData s_rec, s_play;
    private static int s_pos;

    public static bool Recording => s_rec != null;
    public static bool Playing => s_play != null;
    /// <summary>The frames recorded so far, or the frame played of the replay's.</summary>
    public static int Position => s_rec?.Frames.Count ?? s_pos;
    /// <summary>The replay's frames (0 when none is played).</summary>
    public static int Length => s_play?.Frames.Count ?? 0;

    /// <summary>The replay played came to its end (the player has the game from there).</summary>
    public static event Action Ended;

    /// <summary>Starts recording from now (a replay played stops).</summary>
    public static void Record()
    {
        StopPlaying(false);
        s_rec = new ReplayData { Fingerprint = SessionFingerprint.Current(), Start = ZeldaRtl.CaptureState() };
    }

    /// <summary>Stops recording; the replay, or null when none was recorded.</summary>
    public static ReplayData StopRecording()
    {
        var r = s_rec;
        s_rec = null;
        ZeldaRtl.MusicPlayingGiven = -1;
        return r;
    }

    /// <summary>Plays a replay from its start: the reasons it cannot (another game), or an empty list.</summary>
    public static List<string> Play(ReplayData replay)
    {
        // compared once at the replay's start: its game file's options are this profile's for that file
        StopRecording();
        var before = ZeldaRtl.CaptureState();
        bool wasForeign = ZeldaRtl.ForeignGame;
        ZeldaRtl.BeginForeignGame();   // (its saves are not the player's: not written)
        ZeldaRtl.RestoreState(replay.Start);
        var problems = SessionFingerprint.Current().Differences(replay.Fingerprint, "the replay");
        if (problems.Count != 0)
        {
            ZeldaRtl.RestoreState(before);   // not played: the game as it was
            if (!wasForeign)
                ZeldaRtl.EndForeignGame();
            return problems;
        }
        (s_play, s_pos) = (replay, 0);
        if (replay.Frames.Count == 0)
            StopPlaying(true);
        return problems;
    }

    /// <summary>Stops the replay played (the player has the game from here).</summary>
    public static void StopPlaying() => StopPlaying(false);

    private static void StopPlaying(bool ended)
    {
        if (s_play == null)
            return;
        s_play = null;
        ZeldaRtl.MusicPlayingGiven = -1;
        if (ended)
            Ended?.Invoke();
    }

    /// <summary>A game frame's input: the recorded one when playing; when recording, the player's, kept.</summary>
    public static int Frame(int inputs)
    {
        if (s_play != null)
        {
            var f = s_play.Frames[s_pos++];
            ZeldaRtl.MusicPlayingGiven = f.Music ? 1 : 0;
            if (s_pos >= s_play.Frames.Count)
            {
                s_play = null;   // the last frame is still given; the next one is the player's
                Ended?.Invoke();
            }
            return f.Buttons;
        }
        if (s_rec != null)
        {
            bool music = ZeldaRtl.MusicPlayingHeard;
            ZeldaRtl.MusicPlayingGiven = music ? 1 : 0;   // the frame takes what was kept
            s_rec.Frames.Add(new FrameInput((ushort)(inputs & 0xffff), music));
        }
        return inputs;
    }

    /// <summary>After a frame played from a replay: the music is the sound's again unless the next frame gives it.</summary>
    public static void AfterFrame()
    {
        if (s_play == null && s_rec == null)
            ZeldaRtl.MusicPlayingGiven = -1;
        // back on the title, a replay or another's game over: the player's own saves again
        if (ZeldaRtl.ForeignGame && s_play == null && Ram.main_module_index == 0)
            ZeldaRtl.EndForeignGame();
    }
}
