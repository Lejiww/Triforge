using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Triforge.Engine.Play;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The game as it is played, kept beside the bug log as a replay (<see cref="ReplayFile"/>) so that any frame of it can be
/// had again: every frame's buttons, and the whole game's state every half minute, from which those buttons give every
/// state after it (the game is deterministic: <see cref="Replay"/>). What changed the game between two frames (a state
/// loaded, a value set in the inspector, an option) has a state too. It only reads the game.
/// A state is told by what differs from the one before, and whole every ten.
/// </summary>
internal sealed class SessionReplay
{
    private const int kState = 30 * 60, kShortest = 5 * 60, kWhole = 10;

    // one session's: the files it had to begin make one recording (ReplayFile.Tail)
    private static readonly byte[] s_salt = RandomNumberGenerator.GetBytes(ReplayFile.SaltSize);

    private readonly SessionFile _file;
    private readonly byte[] _ram = new byte[0x20000], _sram = new byte[0x2000];   // as the last frame left them
    private readonly List<FrameInput> _frames = new();   // since the last piece
    private readonly List<ulong> _hashes = new();
    private bool _playing;
    private int _since;     // the frames since the last state
    private int _states;
    private byte[] _last;   // the last state written (the file's thread)
    private readonly StringBuilder _lines = new();   // the log's, not written yet (the file's thread)

    public SessionReplay(string path, ReplayAbout about)
    {
        _file = new SessionFile(path);
        _file.Add(() => ReplayFile.Begin(s_salt, about));
    }

    public long Size => _file.Size;

    /// <summary>What the frames after this are played with.</summary>
    public void Setup(ReplaySetup setup)
    {
        Stop();   // (the frames before it were played with the last one)
        byte[] piece = ReplayFile.Setup(setup);
        _file.Add(() => piece);
    }

    /// <summary>A line of the bug log, kept with the game.</summary>
    public void Tell(Lazy<string> line) => _file.Add(() =>
    {
        try { _lines.Append(line.Value).Append('\n'); }
        catch (Exception) { }   // (the log itself says it)
        return null;
    });

    /// <summary>A frame is about to be played with those buttons (the player's, before the mods see them).</summary>
    public void Before(long frame, int buttons)
    {
        // The title and the file select are not kept: a game file chosen there is read from this player's disk (its save,
        // what the mods keep with it: a randomizer's seed). Once it is read, all of it is in the state.
        if (Ram.main_module_index < 5 || Ram.main_module_index == 0x14)
        {
            Stop();
            return;
        }
        if (!_playing || _since >= kState || _since >= kShortest && !Same())
        {
            Write();
            var state = ZeldaRtl.CaptureState();
            bool whole = _states++ % kWhole == 0, goesOn = _playing && Same();
            (_playing, _since) = (true, 0);
            _file.Add(() =>
            {
                byte[] now = state.ToBytes(), piece = ReplayFile.State(s_salt, frame, now, whole ? null : _last, goesOn);
                _last = now;
                return piece;
            });
        }
        bool music = ZeldaRtl.MusicPlayingGiven >= 0 ? ZeldaRtl.MusicPlayingGiven != 0 : ZeldaRtl.MusicPlayingHeard;
        ZeldaRtl.MusicPlayingGiven = music ? 1 : 0;   // the frame takes what was kept (the sound goes on beside it)
        _frames.Add(new FrameInput((ushort)buttons, music));
        _since++;
    }

    /// <summary>That frame was played.</summary>
    public void After()
    {
        if (!_playing)
            return;
        Buffer.BlockCopy(Ram.g_ram, 0, _ram, 0, _ram.Length);
        Buffer.BlockCopy(Ram.sram, 0, _sram, 0, _sram.Length);
        if (_since % ReplayFile.HashEvery == 0)
            _hashes.Add(Hash());
    }

    private bool Same() => Ram.g_ram.AsSpan(0, _ram.Length).SequenceEqual(_ram) && Ram.sram.AsSpan(0, _sram.Length).SequenceEqual(_sram);

    /// <summary>The player's game is no longer played: what comes after it has a state of its own.</summary>
    public void Stop()
    {
        if (_playing)
            Write();
        _playing = false;
    }

    /// <summary>The frames played and the lines told since the last time go to the file.</summary>
    public void Write()
    {
        if (_frames.Count != 0)
        {
            byte[] piece = ReplayFile.Inputs(_frames, _hashes);
            _frames.Clear();
            _hashes.Clear();
            _file.Add(() => piece);
        }
        _file.Add(() =>
        {
            if (_lines.Length == 0)
                return null;
            byte[] piece = ReplayFile.Lines(_lines.ToString());
            _lines.Clear();
            return piece;
        });
    }

    public bool Flush(int milliseconds) => _file.Flush(milliseconds);

    public void Close()
    {
        Stop();
        _file.Flush(2000);
        _file.Close();
    }

    /// <summary>ZeldaRtl.StateHash, but for the one value that the drawing changes: a frame not drawn leaves it.</summary>
    public static ulong Hash()
    {
        byte irq = Ram.irq_flag;
        Ram.irq_flag = 0;
        ulong h = ZeldaRtl.StateHash();
        Ram.irq_flag = irq;
        return h;
    }
}
