using System;
using System.IO;
using Microsoft.Xna.Framework.Audio;
using Triforge.ZeldaGame;
using Triforge.Diagnostics;

namespace Triforge.Host;

/// <summary>
/// The game's sound to the sound card: a block of samples rendered after each game frame (the turbo's frames squeezed
/// together, higher pitched), or on its own while a screen that keeps the sound pauses the game.
/// <see cref="Lock"/> keeps the game frame, the sound rendering and the saves apart.
/// Tests: --TF_AUDIOWAV=&lt;file&gt; renders the sound as usual but writes it to that WAV file, never to the sound card
/// (with --TF_NOAUDIO too: the hidden runs hear nothing).
/// </summary>
public sealed class AudioOutput : IDisposable
{
    public readonly object Lock = new();

    // Blocks kept waiting at the sound card (four: 67 ms). Fewer, and a game frame a little late, or a screen a little
    // under 60 pictures a second (59.94: the game follows it, the sound card does not), leaves it with nothing to play.
    private const int kAhead = 4;

    private DynamicSoundEffectInstance _instance;
    private int _framesPerBlock;
    private byte _channels;
    private short[] _turboAudio = new short[0];
    private int _turboAudioFrames;
    private FileStream _wav;
    private int _wavRate;

    private bool Running => _instance != null || _wav != null;
    private int Pending => _instance?.PendingBufferCount ?? 0;

    /// <summary>Per the settings' audio; none at all with TF_NOAUDIO (the hidden test runs, tools/run-hidden.ps1).</summary>
    public void Start(Config cfg)
    {
        string wav = Triforge.LaunchArgs.Get("TF_AUDIOWAV");
        if (wav == null && (!cfg.EnableAudio || Triforge.LaunchArgs.Get("TF_NOAUDIO") != null))
            return;
        int freq = cfg.AudioFreq;
        if (freq < 11025 || freq > 48000) freq = 44100;
        _channels = cfg.AudioChannels;
        if (_channels < 1 || _channels > 2) _channels = 2;
        _framesPerBlock = (534 * freq) / 32000;
        if (wav != null)
        {
            _wav = new FileStream(wav, FileMode.Create, FileAccess.Write);
            _wavRate = freq;
            _wav.Write(new byte[44]);   // the header, written at the end
            return;
        }

        _instance = new DynamicSoundEffectInstance(freq, _channels == 2 ? AudioChannels.Stereo : AudioChannels.Mono);
        _instance.Play();
    }

    /// <summary>After a game frame run unseen (the editor's test getting ready): its sound made and thrown away.</summary>
    public void SilentFrame()
    {
        if (!Running)
            return;
        lock (Lock)
        {
            var block = new short[_framesPerBlock * _channels];
            ZeldaRtl.RenderAudio(block, _framesPerBlock, _channels);
            Audio.DiscardUnusedAudioFrames();
        }
    }

    /// <summary>After a game frame: its sound, `speed` frames into one block in turbo.</summary>
    public void AfterGameFrame(int speed)
    {
        if (!Running)
            return;
        try
        {
            lock (Lock)
            {
                if (speed == 1)
                {
                    _turboAudioFrames = 0;
                    RenderAhead();
                }
                else
                {
                    // Turbo: the sound of every game frame, played `speed` times faster (higher pitched, like a
                    // fast-forward) so one block of sound still covers one block of real time.
                    int n = _framesPerBlock * _channels;
                    if (_turboAudio.Length < n * speed)
                        _turboAudio = new short[n * 8];
                    var block = new short[n];
                    ZeldaRtl.RenderAudio(block, _framesPerBlock, _channels);
                    Audio.DiscardUnusedAudioFrames();
                    Array.Copy(block, 0, _turboAudio, _turboAudioFrames * n, n);
                    if (++_turboAudioFrames >= speed)
                    {
                        _turboAudioFrames = 0;
                        if (Pending < 3)
                            Submit(Compress(_turboAudio, n, speed));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("audio_err", $"Audio error: {ex.Message}");
        }
    }

    /// <summary>The sound with no game frame (a screen that keeps it): blocks rendered as the sound card takes them.</summary>
    public void RenderWhilePaused(bool menuSounds)
    {
        if (!Running)
            return;
        lock (Lock)
        {
            if (menuSounds)
                Audio.PausedEffects();   // a menu's sounds (the ring menu's turns)
            RenderAhead();
        }
    }

    // The blocks the sound card is short of (lock held): one a game frame as a rule, more after a late one.
    private void RenderAhead()
    {
        if (_instance != null)
            Microsoft.Xna.Framework.FrameworkDispatcher.Update();   // (the count is of the last update: before a late frame)
        for (int n = 0; _instance != null ? Pending < kAhead : n < 1; n++)   // to a file: one block a call
        {
            short[] audioBuffer = new short[_framesPerBlock * _channels];
            ZeldaRtl.RenderAudio(audioBuffer, _framesPerBlock, _channels);
            Audio.DiscardUnusedAudioFrames();
            Submit(audioBuffer);
        }
    }

    private void Submit(short[] samples)
    {
        if (_wav != null)
        {
            var bytes = new byte[samples.Length * 2];
            Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            _wav.Write(bytes);
            return;
        }
        _instance.Volume = Math.Clamp(Triforge.Engine.Settings.SettingsStore.General.Audio.Volume, 0, 100) / 100f;   // the options' Volume, live
        byte[] byteBuffer = new byte[samples.Length * 2];
        Buffer.BlockCopy(samples, 0, byteBuffer, 0, byteBuffer.Length);
        _instance.SubmitBuffer(byteBuffer);
    }

    // `speed` blocks of n interleaved samples squeezed into one block: each output sample averages `speed` inputs.
    private short[] Compress(short[] src, int n, int speed)
    {
        int ch = _channels, frames = n / ch;
        var dst = new short[n];
        for (int f = 0; f < frames; f++)
            for (int c = 0; c < ch; c++)
            {
                int sum = 0;
                for (int k = 0; k < speed; k++)
                    sum += src[(f * speed + k) * ch + c];
                dst[f * ch + c] = (short)(sum / speed);
            }
        return dst;
    }

    public void Dispose()
    {
        _instance?.Stop();
        _instance?.Dispose();
        if (_wav != null)
        {
            lock (Lock)
            {
                // the RIFF header: 16-bit PCM
                int data = (int)_wav.Length - 44, align = _channels * 2;
                var h = new BinaryWriter(_wav);
                _wav.Position = 0;
                h.Write("RIFF"u8); h.Write(36 + data); h.Write("WAVEfmt "u8); h.Write(16); h.Write((short)1);
                h.Write((short)_channels); h.Write(_wavRate); h.Write(_wavRate * align); h.Write((short)align);
                h.Write((short)16); h.Write("data"u8); h.Write(data);
                h.Flush();
                _wav.Dispose();
                _wav = null;
            }
        }
    }
}
