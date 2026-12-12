using System.Diagnostics;
using System.Runtime.InteropServices;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Engine;

/// <summary>
/// Hearing a game's sound or music in the editor (the editor's game is silent): rendered by a sound chip of its own -
/// the game's sound driver given the game data's song banks, the game's own chip left alone - then played by the
/// computer's own player (Windows: winmm; macOS: afplay; Linux: paplay or aplay) from a WAV file. The self tests stay
/// silent (<see cref="Silent"/>): the sound is made, never played.
/// </summary>
internal static class SoundPreview
{
    private const int Rate = 32000, PerFrame = 534;

    /// <summary>Nothing played (the self tests): the sound is still made, its file written.</summary>
    public static bool Silent { get; set; }

    /// <summary>The last sound made (the self tests read it).</summary>
    public static short[] Last { get; private set; }

    private static string _file;
    private static Process _player;

    static SoundPreview() => AppDomain.CurrentDomain.ProcessExit += (_, _) => { Stop(); try { if (_file != null) File.Delete(_file); } catch { } };

    /// <summary>
    /// A sound effect (its channel 1 or 2 and id, as SoundEffect holds them) or a music track (1-0x1F), made for so many
    /// seconds (stereo, 32 kHz); a track is looked for in the song banks the game loads (overworld, dungeons, ending).
    /// </summary>
    public static Task<short[]> Make(bool music, int value, double seconds) => GameEngine.RunFirst(() =>
    {
        int[][] banks = music
            ? new[] { new[] { Assets.kSoundBank_intro_idx }, new[] { Assets.kSoundBank_intro_idx, Assets.kSoundBank_indoor_idx }, new[] { Assets.kSoundBank_intro_idx, Assets.kSoundBank_ending_idx } }
            : new[] { new[] { Assets.kSoundBank_intro_idx } };
        short[] made = null;
        foreach (var load in banks)
        {
            made = Render(load, music, value, seconds);
            if (Loud(made)) break;
        }
        return made;
    });

    private static short[] Render(int[] banks, bool music, int value, double seconds)
    {
        var p = SpcPlayer.SpcPlayer_Create();
        p.SpcPlayer_Initialize();
        foreach (int b in banks) p.SpcPlayer_Upload(Assets.g_asset_ptrs[b], (int)Assets.g_asset_offsets[b]);
        int frames = (int)(seconds * 60);
        var all = new short[frames * PerFrame * 2];
        var one = new short[PerFrame * 2];
        for (int f = 0; f < frames; f++)
        {
            // as the game's frames send them (Nmi): the music's command stays, an effect is sent for one frame
            if (f == 2)
            {
                if (music) p.ApuWrite(0, (byte)value);
                else p.ApuWrite((value >> 8) == 1 ? 2 : 3, (byte)(value & 0xff));
            }
            else if (f == 3 && !music) { p.ApuWrite(2, 0); p.ApuWrite(3, 0); }
            p.GenerateSamples(one, PerFrame, 2);
            Array.Copy(one, 0, all, f * PerFrame * 2, PerFrame * 2);
        }
        return all;
    }

    /// <summary>A music or sound file as the game plays it, so many seconds at most, at a volume (1: as the file is).</summary>
    public static Task<short[]> MakeFile(string path, double seconds, double volume) => Task.Run(() =>
    {
        var all = Triforge.ZeldaGame.Audio.DecodeFile(path, Rate);
        if (all == null) return null;
        int n = Math.Min(all.Length, (int)(seconds * Rate) * 2);
        var s = new short[n];
        for (int i = 0; i < n; i++) s[i] = (short)Math.Clamp((int)(all[i] * volume), short.MinValue, short.MaxValue);
        return s;
    });

    /// <summary>Whether a sound is more than silence.</summary>
    public static bool Loud(short[] s) => s != null && s.Any(v => Math.Abs((int)v) > 64);

    /// <summary>Plays a sound made by <see cref="Make"/> (the one playing before stopped).</summary>
    public static void Play(short[] samples)
    {
        Stop();
        Last = samples;
        if (samples == null) return;
        _file = Path.Combine(Path.GetTempPath(), $"triforge_listen_{Environment.ProcessId}.wav");
        Wav(_file, samples);
        if (Silent) return;
        try
        {
            if (OperatingSystem.IsWindows()) PlaySound(_file, IntPtr.Zero, SND_FILENAME | SND_ASYNC | SND_NODEFAULT);
            else
            {
                string tool = OperatingSystem.IsMacOS() ? "afplay" : File.Exists("/usr/bin/paplay") ? "paplay" : "aplay";
                _player = Process.Start(new ProcessStartInfo(tool, $"\"{_file}\"") { UseShellExecute = false, CreateNoWindow = true });
            }
        }
        catch { }
    }

    /// <summary>The sound playing stopped.</summary>
    public static void Stop()
    {
        try
        {
            if (OperatingSystem.IsWindows() && !Silent) PlaySound(null, IntPtr.Zero, 0);
            if (_player is { HasExited: false }) _player.Kill();
        }
        catch { }
        _player = null;
    }

    internal static void Wav(string path, short[] s)
    {
        using var o = new BinaryWriter(File.Create(path));
        int bytes = s.Length * 2;
        o.Write("RIFF"u8.ToArray()); o.Write(36 + bytes); o.Write("WAVEfmt "u8.ToArray()); o.Write(16); o.Write((short)1); o.Write((short)2);
        o.Write(Rate); o.Write(Rate * 4); o.Write((short)4); o.Write((short)16);
        o.Write("data"u8.ToArray()); o.Write(bytes);
        foreach (var v in s) o.Write(v);
    }

    private const uint SND_ASYNC = 0x0001, SND_NODEFAULT = 0x0002, SND_FILENAME = 0x00020000;

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern bool PlaySound(string sound, IntPtr module, uint flags);
}
