using System;
using Triforge.Music;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): the music pack a mod chooses (Api.Sound.UseMusicPack), played by a player of its own that
/// works like the game's MSU player: the game's track requests start the pack's file of that track (else the game's
/// own music plays), 0xF1-0xF3 fade its volume, the tracks the game plays once (fanfares) play once, the overworld
/// track resumes where it was, and an MSU Deluxe pack (it has tracks past 61) gets its per-area / per-dungeon tracks. Any
/// format of Music.MusicSource (.pcm .opuz .ogg .opus .mp3 .wav .flac), any rate: resampled to the output, streamed.
/// A mod may choose how one track gives way to the next (SetPackTransition): a cut as the game does, or a fade.
/// Without a mod's pack nothing here runs (the game's MSU player is as zelda3.ini set it).
/// </summary>
public static partial class Audio
{
    /// <summary>How the pack's music goes from one track to the next.</summary>
    public enum PackTransition { Cut, Crossfade, FadeOutIn, FadeIn }
    private static PackTransition s_transition = PackTransition.Cut;
    private static double s_transitionSeconds = 1.0;

    /// <summary>The change of track: a cut (the game's way), a crossfade, a fade out then in, or a fade in.</summary>
    public static void SetPackTransition(PackTransition kind, double seconds)
    {
        ZeldaApuLock();
        s_transition = kind;
        s_transitionSeconds = Math.Clamp(seconds, 0.05, 10);
        ZeldaApuUnlock();
    }

    // A file playing: its source, read buffer and resampling position, and its own gain (transitions).
    private sealed class PackVoice
    {
        public MusicSource Src;
        public string File;
        public bool Repeat;
        public readonly float[] Buf = new float[4096 * 8];
        public int Frames;                 // frames in Buf
        public double Pos;                 // read position in Buf (fraction: resampling)
        public float PrevL, PrevR;         // the frame before Buf
        public float Gain = 1, GainStep;   // per output sample: up to 1, or down to 0 (then it ends)
        public int Delay;                  // output samples of silence before it starts (fade out, then in)
    }

    private static Func<int, string> s_packTrack;   // track -> file (null: the game's music for it)
    private static bool s_packDeluxe;
    // The randomizer's extended packs go up to 61, with other numbers for the same places (43: the Tower of Hera there, Kakariko
    // in a Deluxe pack); some others have a 35. Only an MSU Deluxe pack goes further (62: its houses).
    private const int kFirstDeluxeOnlyTrack = 62;
    private static readonly MsuPlayer s_deluxeRemap = new() { enabled = kMsuEnabled_MsuDeluxe };   // for RemapMsuDeluxeTrack

    private static PackVoice s_pack;                 // the track playing
    private static PackVoice s_packOut;              // the track before it, fading out (a transition)
    private static int s_packActual = -1;            // the track of the file playing (finished included), -1: none
    private static bool s_packFinished;
    private static float s_packVolume = 1, s_packTarget = 1, s_packStep;
    private static int s_fadeOutWait;                // output samples: a fade out (0xF1) held, the next track may follow
    private static int s_resumeTrack = -1;
    private static long s_resumeFrame;

    /// <summary>The loudest sample the pack added to the output since the last read (tests: is it heard?).</summary>
    public static float PackPeak { get { float p = s_packPeak; s_packPeak = 0; return p; } }
    private static float s_packPeak;

    private static int OutRate => Math.Max(8000, (int)Config.Instance.AudioFreq);

    // The fades of the game's MSU player (kVolumeTransitionTarget / Step), computed here: the MSU player's own
    // tables are only filled when zelda3.ini enables it. Volume 0-1 (MSUVolume is applied when mixing).
    private static float FadeTarget(int i) => kVolumeTransitionTarget[i] / 255f;
    private static float FadeStep(int i) => kVolumeTransitionStep[i] * (60f / 256) / OutRate;

    /// <summary>A music file plays as a preview (<see cref="PreviewMusic"/>).</summary>
    public static bool PreviewPlaying => s_packActual == -2;

    /// <summary>The pack's file playing now, null: none (the game's own music).</summary>
    public static string MsuFilePlaying => s_pack?.File;

    /// <summary>The mod's music pack: the file of each track (null for a track: the game's own music). Null: no pack.</summary>
    public static void UseMusicPack(Func<int, string> trackFile)
    {
        bool deluxe = false;
        if (trackFile != null)
            for (int t = kFirstDeluxeOnlyTrack; t < 0xf0 && !deluxe; t++)
                deluxe = trackFile(t) != null;
        ZeldaApuLock();
        StopPack(fade: true);
        s_packTrack = trackFile;
        s_packDeluxe = deluxe;
        s_resumeTrack = -1;
        ZeldaApuUnlock();
        // the track playing now, from the new pack (or the game's again)
        byte track = Ram.music_unk1;
        if (track is > 0 and < 0xf0)
            ZeldaPlayMsuAudioTrack(track);
    }

    /// <summary>
    /// Plays a music file now (any format), looping, over the paused game (a pack's track heard in a menu); null
    /// stops it and the game's music (or the pack's track) comes back.
    /// </summary>
    public static bool PreviewMusic(string file)
    {
        if (file == null)
        {
            if (s_packActual != -2)
                return true;
            ZeldaApuLock();
            StopPack();
            ZeldaApuUnlock();
            byte track = Ram.music_unk1;
            if (track is > 0 and < 0xf0)
            {
                if (!PackTrack(track))
                    zelda_apu_write(Snes.SnesRegs.APUI00, track);   // the game's music again
            }
            return true;
        }
        if (!StartPack(-2, file))
            return false;
        zelda_apu_write(Snes.SnesRegs.APUI00, 0xf0);   // pause the game's music
        return true;
    }

    // The pack's music stops (lock held); fade: it fades out as the transition says (a cut or a fade in: at once).
    private static void StopPack(bool fade = false)
    {
        var old = s_pack;
        s_pack = null;
        s_fadeOutWait = 0;
        s_packActual = -1;
        s_packFinished = false;
        if (old == null)
            return;
        if (fade && s_transition is PackTransition.Crossfade or PackTransition.FadeOutIn)
            FadeOut(old);
        else
            old.Src.Dispose();
    }

    // The voice fades out (one at a time: the one fading before is dropped).
    private static void FadeOut(PackVoice v)
    {
        s_packOut?.Src.Dispose();
        double secs = s_transition == PackTransition.FadeOutIn ? s_transitionSeconds / 2 : s_transitionSeconds;
        v.GainStep = -(float)(v.Gain / Math.Max(1, secs * OutRate));
        s_packOut = v;
    }

    private static bool PackDeluxePlaying => s_packDeluxe && s_packActual >= 0;

    // ZeldaIsPlayingMusicTrack(WithBug) with a Deluxe pack: the track is playing and heard. Faded out (0xF1, or held
    // after one), it is not: the game asks for it again as it does with its own music (leaving a house, the same
    // track outside), and it goes on.
    private static bool PackPlayingTrack(byte track) =>
        RemapMsuDeluxeTrack(s_deluxeRemap, track) == s_packActual && s_fadeOutWait == 0 && s_packTarget > 0;

    // ZeldaPlayMsuAudioTrack: a track of the pack plays its file (the game's music paused); true when handled here.
    private static bool PackTrack(byte music_ctrl)
    {
        if (s_packTrack == null)
            return false;
        if ((music_ctrl & 0xf0) == 0xf0)
        {
            if (s_pack == null)
                return false;
            if (music_ctrl == 0xf1 && s_transition != PackTransition.Cut)
            {
                // With a fade chosen, the music goes on through the change of place (the game fades out, then asks
                // for the next track): the next track's transition takes it over. Nothing follows: it fades out.
                s_fadeOutWait = (int)(kFadeOutWaitSeconds * OutRate);
            }
            else if (music_ctrl is >= 0xf1 and <= 0xf3)
            {
                s_fadeOutWait = 0;
                s_packTarget = FadeTarget(music_ctrl - 0xf1);
                s_packStep = FadeStep(music_ctrl - 0xf1);
            }
            zelda_apu_write(Snes.SnesRegs.APUI00, 0xf0);
            return true;
        }
        int actual = s_packDeluxe ? RemapMsuDeluxeTrack(s_deluxeRemap, music_ctrl)
            : GameHost.Sound.RecordingFor(music_ctrl, t => PackFile(t) != null);
        string file = PackFile(actual) ?? (actual != music_ctrl ? PackFile(music_ctrl) : null);
        if (file == null)
        {
            ZeldaApuLock();
            StopPack(fade: true);   // the game's music for this one
            ZeldaApuUnlock();
            return false;
        }
        if (PackFile(actual) == null)
            actual = music_ctrl;   // a Deluxe pack without this area's track: its base track
        if (s_pack != null && actual == s_packActual && file == s_pack.File)
        {
            // already playing: it goes on, at its full volume again (a fade out held, or done, is dropped)
            s_fadeOutWait = 0;
            s_packTarget = FadeTarget(3);
            s_packStep = FadeStep(3);
            zelda_apu_write(Snes.SnesRegs.APUI00, 0xf0);
            return true;
        }
        if (!StartPack(actual, file))
            return false;
        zelda_apu_write(Snes.SnesRegs.APUI00, 0xf0);   // pause the game's music
        return true;
    }

    private static string PackFile(int track)
    {
        try { return s_packTrack?.Invoke(track) is { } f && System.IO.File.Exists(f) ? f : null; }
        catch (Exception) { return null; }
    }

    private static bool StartPack(int actual, string file)
    {
        MusicSource src;
        try { src = MusicSource.Open(file); }   // opened outside the lock: a .flac is read whole
        catch (Exception ex)
        {
            Console.Error.Write($"Unable to read the music file {file}: {ex.Message}\n");
            return false;
        }
        // MsuPlayer_Open: the track playing is remembered; the overworld's comes back where it was
        if (Ram.main_module_index == 9 && actual == s_resumeTrack && Config.Instance.ResumeMsu)
            src.Seek(s_resumeFrame);
        var v = new PackVoice
        {
            Src = src, File = file,
            Repeat = actual < 0 || actual >= kMsuTracksWithRepeat.Length || kMsuTracksWithRepeat[actual] != 0,
        };
        ZeldaApuLock();
        var old = s_pack;
        if (old != null && s_packActual >= 0)
        {
            s_resumeTrack = s_packActual;
            s_resumeFrame = old.Src.Position;
        }
        // The transition. A fanfare (played once) comes in at once, as in the game; the track before it fades. Nothing
        // heard before (no track, or one the game faded out): it starts at once too.
        var kind = s_transition;
        if (old == null || s_packTarget == 0 && s_packVolume < 0.01f)
            kind = PackTransition.Cut;
        double secs = s_transitionSeconds * OutRate;
        if (old != null)
        {
            if (kind is PackTransition.Crossfade or PackTransition.FadeOutIn)
                FadeOut(old);
            else
                old.Src.Dispose();
        }
        if (v.Repeat && kind != PackTransition.Cut)
        {
            bool afterOut = kind == PackTransition.FadeOutIn && old != null;
            v.Gain = 0;
            v.GainStep = (float)(1 / Math.Max(1, kind == PackTransition.FadeOutIn ? secs / 2 : secs));
            v.Delay = afterOut ? (int)(secs / 2) : 0;
        }
        s_pack = v;
        s_fadeOutWait = 0;
        s_packActual = actual;
        s_packFinished = false;
        s_packTarget = FadeTarget(3);
        s_packStep = FadeStep(3);
        s_packVolume = s_packTarget;
        ZeldaApuUnlock();
        return true;
    }

    // ZeldaRestoreMusicAfterLoad_Locked: a save state's track, from the pack.
    private static void PackTrackAfterLoad()
    {
        if (s_packTrack == null)
            return;
        StopPack();
        s_packOut?.Src.Dispose();
        s_packOut = null;
        byte track = Ram.music_unk1;
        if (track is > 0 and < 0xf0)
            PackTrack(track);
    }

    // How long a fade out (0xF1) is held, waiting for the next track (a change of place takes about a second).
    private const double kFadeOutWaitSeconds = 2.5;

    private static bool PackMixing => s_pack != null || s_packOut != null;

    // ZeldaRenderAudio (audio lock held): the pack's music, resampled from the file's rate to the output's, and the
    // track before it while it fades out.
    private static void PackMix(short[] audio_buffer, int samples, int channels)
    {
        if (channels != 2)
            return;
        if (s_fadeOutWait > 0 && (s_fadeOutWait -= samples) <= 0)
        {
            // no next track came: the fade out, over the transition's length
            s_packTarget = 0;
            s_packStep = (float)(1 / Math.Max(1, s_transitionSeconds * OutRate));
        }
        if (s_packOut != null && !MixVoice(s_packOut, audio_buffer, samples, false))
        {
            s_packOut.Src.Dispose();
            s_packOut = null;
        }
        if (s_pack != null && !MixVoice(s_pack, audio_buffer, samples, true))
        {
            // over (a fanfare): the actual track is kept, the game still sees it as its music
            s_pack.Src.Dispose();
            s_pack = null;
            s_packFinished = true;
        }
    }

    // One voice into the output (current: the track playing, with the game's volume fades); false when it is over
    // (its end without repeat, or faded out).
    private static bool MixVoice(PackVoice p, short[] audio_buffer, int samples, bool current)
    {
        var src = p.Src;
        double step = src.SampleRate / (double)OutRate;
        int ch = src.Channels, maxFrames = p.Buf.Length / ch, side = ch > 1 ? 1 : 0;
        float master = Config.Instance.MsuVolume / 100f;
        for (int i = 0; i < samples; i++)
        {
            if (p.Delay > 0)
            {
                p.Delay--;
                continue;
            }
            while ((int)Math.Floor(p.Pos) + 1 >= p.Frames)
            {
                if (p.Frames > 0)
                {
                    int last = (p.Frames - 1) * ch;
                    p.PrevL = p.Buf[last];
                    p.PrevR = p.Buf[last + side];
                    p.Pos -= p.Frames;
                }
                p.Frames = src.Read(p.Buf, maxFrames);
                if (p.Frames == 0)
                {
                    // the end: back to the loop point (the start when the file has none), or over (a fanfare)
                    if (src.LoopsItself || !p.Repeat)
                        return false;
                    src.Seek(Math.Max(0, src.LoopStart));
                    p.Frames = src.Read(p.Buf, maxFrames);
                    if (p.Frames == 0)
                        return false;
                }
            }
            int a = (int)Math.Floor(p.Pos);
            float f = (float)(p.Pos - a);
            float l0 = a < 0 ? p.PrevL : p.Buf[a * ch], r0 = a < 0 ? p.PrevR : p.Buf[a * ch + side];
            float l1 = p.Buf[(a + 1) * ch], r1 = p.Buf[(a + 1) * ch + side];
            if (current && s_packVolume != s_packTarget)
                s_packVolume = s_packVolume < s_packTarget ? Math.Min(s_packTarget, s_packVolume + s_packStep)
                                                           : Math.Max(s_packTarget, s_packVolume - s_packStep);
            if (p.GainStep != 0)
            {
                p.Gain += p.GainStep;
                if (p.Gain >= 1) { p.Gain = 1; p.GainStep = 0; }
                else if (p.Gain <= 0) return false;   // faded out
            }
            float v = (current ? s_packVolume : 1) * p.Gain * master * 32767f;
            float left = (l0 + (l1 - l0) * f) * v, right = (r0 + (r1 - r0) * f) * v;
            int o = i * 2;
            audio_buffer[o] = Clip(audio_buffer[o] + left);
            audio_buffer[o + 1] = Clip(audio_buffer[o + 1] + right);
            s_packPeak = Math.Max(s_packPeak, Math.Max(Math.Abs(left), Math.Abs(right)));
            p.Pos += step;
        }
        return true;
    }
}
