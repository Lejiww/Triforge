using System;
using System.IO;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

/// <summary>
/// Audio system - handles SPC music, sound effects, and MSU-1 support.
/// Ported from zelda3-reference/src/audio.c
/// </summary>
public static partial class Audio
{
    // This needs to hold a lot more things than with just PCM
    // C layout (sizeof == 32, memcpy'd to/from msu_resume_info / msu_resume_info_alt in WRAM).
    private class MsuPlayerResumeInfo
    {
        public uint tag;
        public uint offset;
        public uint samples_until_repeat;
        public ushort range_cur, range_repeat;
        public ulong initial_packet_bytes;  // To verify we seeked right
        public byte orig_track;        // Using the old zelda track numbers
        public byte actual_track;      // The MSU track index we're playing (Different if using msu deluxe)

        public const int kSize = 32;
        public const int kOffs_orig_track = 24;
        public const int kOffs_actual_track = 25;

        public void Clear()
        {
            tag = 0; offset = 0; samples_until_repeat = 0;
            range_cur = 0; range_repeat = 0; initial_packet_bytes = 0;
            orig_track = 0; actual_track = 0;
        }

        public void CopyFrom(MsuPlayerResumeInfo o)
        {
            tag = o.tag; offset = o.offset; samples_until_repeat = o.samples_until_repeat;
            range_cur = o.range_cur; range_repeat = o.range_repeat;
            initial_packet_bytes = o.initial_packet_bytes;
            orig_track = o.orig_track; actual_track = o.actual_track;
        }

        public void ReadFrom(byte[] m, int p)
        {
            tag = BitConverter.ToUInt32(m, p + 0);
            offset = BitConverter.ToUInt32(m, p + 4);
            samples_until_repeat = BitConverter.ToUInt32(m, p + 8);
            range_cur = BitConverter.ToUInt16(m, p + 12);
            range_repeat = BitConverter.ToUInt16(m, p + 14);
            initial_packet_bytes = BitConverter.ToUInt64(m, p + 16);
            orig_track = m[p + 24];
            actual_track = m[p + 25];
        }

        // Padding bytes (26..31) are always zero in the C (static storage / memset).
        public void WriteTo(byte[] m, int p)
        {
            BitConverter.GetBytes(tag).CopyTo(m, p + 0);
            BitConverter.GetBytes(offset).CopyTo(m, p + 4);
            BitConverter.GetBytes(samples_until_repeat).CopyTo(m, p + 8);
            BitConverter.GetBytes(range_cur).CopyTo(m, p + 12);
            BitConverter.GetBytes(range_repeat).CopyTo(m, p + 14);
            BitConverter.GetBytes(initial_packet_bytes).CopyTo(m, p + 16);
            m[p + 24] = orig_track;
            m[p + 25] = actual_track;
            Array.Clear(m, p + 26, 6);
        }
    }

    private const byte kMsuState_Idle = 0;
    private const byte kMsuState_FinishedPlaying = 1;
    private const byte kMsuState_Resuming = 2;
    private const byte kMsuState_Playing = 3;

    private class MsuPlayer
    {
        public FileStream f;
        public uint buffer_size, buffer_pos;
        public uint preskip, samples_until_repeat;
        public uint total_samples_in_file, repeat_position;
        public uint cur_file_offs;
        public MsuPlayerResumeInfo resume_info = new MsuPlayerResumeInfo();
        public byte enabled;
        public byte state;
        public float volume, volume_step, volume_target;
        public ushort range_cur, range_repeat;
        public Concentus.IOpusDecoder opus;  // OpusDecoder* (Concentus: a managed Opus decoder)
        public short[] buffer = new short[960 * 2];
        public readonly byte[] file_data = new byte[8 + 2 + 1275];   // the C reads a packet into buffer's bytes
    }

    // config.h
    private const byte kMsuEnabled_Msu = 1;
    private const byte kMsuEnabled_MsuDeluxe = 2;
    private const byte kMsuEnabled_Opuz = 4;

    private static MsuPlayer g_msu_player = new MsuPlayer();

    private static readonly byte[] kMsuTracksWithRepeat = {
        1,0,1,1,1,1,1,1,0,1,0,1,1,1,1,0,
        1,1,1,0,1,1,1,1,1,1,1,1,1,0,1,1,
        1,0,0,1,1,1,1,1,1,1,1,1,1,1,1,1,
    };

    private static readonly byte[] kIsMusicOwOrDungeon = {
        0, 0, 1, 0, 0, 1, 0, 1, 0, 1, 0, 0, 0, 1, 0, 0,
        2, 2, 2, 0, 0, 0, 2, 2, 0, 0, 0, 2, 0, 0, 0, 0,
    };

    private static readonly byte[] kMsuDeluxe_OW_Songs = {
        37, 37, 42, 38, 38, 38, 38, 39, 37, 37, 42, 38, 38, 38, 38, 41,
        42, 42, 42, 42, 42, 42, 40, 40, 43, 43, 42, 47, 47, 42, 45, 45,
        43, 43, 43, 47, 47, 42, 45, 45, 112, 112, 48, 42, 42, 42, 42, 45,
        44, 44, 48, 48, 48, 46, 46, 46, 44, 44, 44, 48, 48, 46, 46, 46,
        49, 49, 51, 50, 50, 50, 50, 50, 49, 49, 51, 50, 50, 50, 50, 51,
        51, 51, 51, 51, 51, 51, 51, 51, 52, 52, 51, 56, 56, 51, 54, 54,
        52, 52, 52, 56, 56, 51, 54, 54, 58, 52, 57, 51, 51, 51, 51, 54,
        53, 53, 57, 57, 57, 55, 55, 110, 53, 53, 57, 57, 57, 55, 55, 110,
        37, 41, 41, 42, 42, 42, 42, 42, 42, 41, 41, 42, 42, 42, 42, 42,
        42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42,
    };

    private static readonly byte[] kMsuDeluxe_Entrance_Songs = {
         59,  59,  60,  61,  61,  61,  62,  62,  63,  64,  64,  64, 105,  65,  65,  66,
         66,  62,  67,  62,  62,  68,  62,  62,  68,  68,  62,  62,  62,  62,  62,  62,
         62,  62,  62,  62,  69,  70,  71,  72,  73,  73,  73, 106, 102,  74,  62,  62,
         75,  75,  76,  77,  78,  68,  79,  80,  81,  62,  62,  62,  82,  75, 242,  59,
         59,  76, 242, 242, 242,  96,  83,  99,  59, 242, 242, 242,  84,  95, 104,  62,
         85,  62,  62,  86, 242,  67, 103,  83,  83,  87,  76,  88,  81,  98,  81,  88,
         83,  89,  75,  97,  90,  91,  91, 100,  92,  93,  92, 242,  93, 107,  62,  75,
         62,  67,  62, 242, 242, 242,  73,  73,  73,  73, 102, 114,  81,  76,  62,  67,
         62,  61,  94,  62, 103,
    };

    // ------ Private implementation ------

    // ZeldaApuLock / ZeldaApuUnlock (main.c: SDL mutex around the audio thread).
    private static readonly object g_audio_mutex = new object();
    public static void ZeldaApuLock() { System.Threading.Monitor.Enter(g_audio_mutex); }
    public static void ZeldaApuUnlock() { System.Threading.Monitor.Exit(g_audio_mutex); }

    // Remap an track number into a potentially different track number (used for msu deluxe)
    private static byte RemapMsuDeluxeTrack(MsuPlayer mp, byte track)
    {
        if ((mp.enabled & kMsuEnabled_MsuDeluxe) == 0 || track >= kIsMusicOwOrDungeon.Length)
            return track;
        switch (kIsMusicOwOrDungeon[track])
        {
            case 1:
                return (byte)Ram.overworld_area_index < kMsuDeluxe_OW_Songs.Length ? kMsuDeluxe_OW_Songs[(byte)Ram.overworld_area_index] : track;
            case 2:
                if (RoomStore.Entrance >= kMsuDeluxe_Entrance_Songs.Length || kMsuDeluxe_Entrance_Songs[Ram.which_entrance] == 242)   // port: entrance ids past 255 (mods)
                    return track;
                return kMsuDeluxe_Entrance_Songs[Ram.which_entrance];
            default:
                return track;
        }
    }

    public static bool ZeldaIsPlayingMusicTrack(byte track)
    {
        MsuPlayer mp = g_msu_player;
        if (PackDeluxePlaying)
            return PackPlayingTrack(track);   // port: a mod's MSU Deluxe pack
        if (mp.state != kMsuState_Idle && (mp.enabled & kMsuEnabled_MsuDeluxe) != 0)
            return RemapMsuDeluxeTrack(mp, track) == mp.resume_info.actual_track;
        else
            return track == Ram.music_unk1;
    }

    public static bool ZeldaIsPlayingMusicTrackWithBug(byte track)
    {
        MsuPlayer mp = g_msu_player;
        if (PackDeluxePlaying)
            return PackPlayingTrack(track);   // port: a mod's MSU Deluxe pack
        if (mp.state != kMsuState_Idle && (mp.enabled & kMsuEnabled_MsuDeluxe) != 0)
            return RemapMsuDeluxeTrack(mp, track) == mp.resume_info.actual_track;
        else
            return track == ((Features.enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 ? Ram.music_unk1 : Ram.last_music_control);
    }

    public static byte ZeldaGetEntranceMusicTrack(int i)
    {
        MsuPlayer mp = g_msu_player;
        byte rv = Assets.GetAssetU8(Assets.kEntranceData_musicTrack_idx, i);

        // For some entrances the original performs a fade out, while msu deluxe has new tracks.
        if (mp.state != kMsuState_Idle && (mp.enabled & kMsuEnabled_MsuDeluxe) != 0 || PackDeluxePlaying)   // port: a mod's Deluxe pack
        {
            // port: only when the mod's pack has this entrance's recording (many have a few of the tracks past 34); without
            // it, 16 would play the castle's music in every house
            if (rv == 242 && RoomStore.Entrance < kMsuDeluxe_Entrance_Songs.Length && kMsuDeluxe_Entrance_Songs[Ram.which_entrance] != 242
                && (!PackDeluxePlaying || PackFile(kMsuDeluxe_Entrance_Songs[Ram.which_entrance]) != null))
                rv = 16;
        }

        return rv;
    }

    private static readonly byte[] kVolumeTransitionTarget = { 0, 64, 255, 255 };
    private static readonly byte[] kVolumeTransitionStep = { 7, 3, 3, 24 };
    // These are precomputed in the config parse
    private static float[] kVolumeTransitionStepFloat = new float[4];
    private static float[] kVolumeTransitionTargetFloat = new float[4];

    public static void ZeldaPlayMsuAudioTrack(byte music_ctrl)
    {
        if (ModMusicHoldsTrack(music_ctrl) || ReplacedTrack(music_ctrl) || PackTrack(music_ctrl))
            return;   // port: a mod's music is playing, the mod replaced this track, or a mod's music pack has it
        MsuPlayer mp = g_msu_player;
        if (mp.enabled == 0)
        {
            mp.resume_info.tag = 0;
            zelda_apu_write(SnesRegs.APUI00, music_ctrl);
            return;
        }
        ZeldaApuLock();
        if ((music_ctrl & 0xf0) != 0xf0)
            MsuPlayer_Open(mp, music_ctrl, false);
        else if (music_ctrl >= 0xf1 && music_ctrl <= 0xf3)
        {
            mp.volume_target = kVolumeTransitionTargetFloat[music_ctrl - 0xf1];
            mp.volume_step = kVolumeTransitionStepFloat[music_ctrl - 0xf1];
        }

        if (mp.state == 0)
        {
            zelda_apu_write(SnesRegs.APUI00, music_ctrl);
        }
        else
        {
            zelda_apu_write(SnesRegs.APUI00, 0xf0);  // pause spc player
        }
        ZeldaApuUnlock();
    }

    public static void PlayMsuAudioTrack(byte musicCtrl) => ZeldaPlayMsuAudioTrack(musicCtrl);

    private static void MsuPlayer_CloseFile(MsuPlayer mp)
    {
        if (mp.f != null)
            mp.f.Close();
        mp.opus = null;  // opus_decoder_destroy
        mp.f = null;
        if (mp.state != kMsuState_FinishedPlaying)
            mp.state = kMsuState_Idle;
        mp.resume_info.Clear();
    }

    private static string MsuFileOf(MsuPlayer mp, int track) => $"{Config.Instance.MsuPath}{track}.{((mp.enabled & kMsuEnabled_Opuz) != 0 ? "opuz" : "pcm")}";

    /// <summary>Port: the music pack played (the player's MSU folder, or a mod's pack) has a recording of this number.</summary>
    public static bool HasRecording(int track) =>
        s_packTrack != null ? PackFile(track) != null : g_msu_player.enabled != 0 && File.Exists(MsuFileOf(g_msu_player, track));

    private static void MsuPlayer_Open(MsuPlayer mp, int orig_track, bool resume_from_snapshot)
    {
        MsuPlayerResumeInfo resume = new MsuPlayerResumeInfo();
        int actual_track = (mp.enabled & kMsuEnabled_MsuDeluxe) != 0 ? RemapMsuDeluxeTrack(mp, (byte)orig_track)
            : GameHost.Sound.RecordingFor(orig_track, t => File.Exists(MsuFileOf(mp, t)));   // port: mods

        if (!resume_from_snapshot)
        {
            resume.tag = 0;
            // Attempt to resume MSU playback when exiting back to the overworld.
            if (Ram.main_module_index == 9 &&
                actual_track == Ram.g_ram[Ram.msu_resume_info_alt_offset + MsuPlayerResumeInfo.kOffs_actual_track] && Config.Instance.ResumeMsu)
            {
                resume.ReadFrom(Ram.g_ram, Ram.msu_resume_info_alt_offset);
            }
            if (mp.state >= kMsuState_Resuming)
                mp.resume_info.WriteTo(Ram.g_ram, Ram.msu_resume_info_alt_offset);
        }
        else
        {
            resume.ReadFrom(Ram.g_ram, Ram.msu_resume_info_offset);
        }

        mp.volume_target = kVolumeTransitionTargetFloat[3];
        mp.volume_step = kVolumeTransitionStepFloat[3];

        mp.state = kMsuState_Idle;
        MsuPlayer_CloseFile(mp);
        if (actual_track == 0)
            return;
        byte[] buf = new byte[8];
        string fname = MsuFileOf(mp, actual_track);
        Console.Write($"Loading MSU {fname}\n");
        try { mp.f = new FileStream(fname, FileMode.Open, FileAccess.Read, FileShare.Read, 16384); } catch (Exception) { mp.f = null; }
        if (mp.f == null)
            goto READ_ERROR;
        if (mp.f.ReadAtLeast(buf, 8, false) != 8)
            goto READ_ERROR;
        uint file_tag = BitConverter.ToUInt32(buf, 0);
        mp.repeat_position = BitConverter.ToUInt32(buf, 4);
        mp.state = (resume.actual_track == actual_track && resume.tag == file_tag) ? kMsuState_Resuming : kMsuState_Playing;
        if (mp.state == kMsuState_Resuming)
        {
            mp.resume_info.CopyFrom(resume);
        }
        else
        {
            mp.resume_info.orig_track = (byte)orig_track;
            mp.resume_info.actual_track = (byte)actual_track;
            mp.resume_info.tag = file_tag;
            mp.resume_info.range_cur = 8;
        }
        mp.cur_file_offs = mp.resume_info.offset;
        mp.samples_until_repeat = mp.resume_info.samples_until_repeat;
        mp.range_cur = mp.resume_info.range_cur;
        mp.range_repeat = mp.resume_info.range_repeat;
        mp.buffer_size = mp.buffer_pos = 0;
        mp.preskip = 0;
        if (file_tag == (('Z' << 24) | ('U' << 16) | ('P' << 8) | 'O'))
        {
            Concentus.OpusCodecFactory.AttemptToUseNativeLibrary = false;
            mp.opus = Concentus.OpusCodecFactory.CreateDecoder(48000, 2);
            if (mp.opus == null)
                goto READ_ERROR;
            if (mp.state == kMsuState_Resuming)
                mp.f.Seek(mp.cur_file_offs, SeekOrigin.Begin);
        }
        else if (file_tag == (('1' << 24) | ('U' << 16) | ('S' << 8) | 'M'))
        {
            mp.f.Seek(0, SeekOrigin.End);
            mp.total_samples_in_file = (uint)((mp.f.Position - 8) / 4);
            mp.samples_until_repeat = mp.total_samples_in_file - mp.cur_file_offs;
            mp.f.Seek(mp.cur_file_offs * 4 + 8, SeekOrigin.Begin);
        }
        else
        {
            goto READ_ERROR;
        }
        return;
    READ_ERROR:
        Console.Error.Write($"Unable to read MSU file {fname}\n");
        MsuPlayer_CloseFile(mp);
    }

    private static void MixToBufferWithVolume(short[] dst, int dstOff, short[] src, int srcOff, int n, float volume)
    {
        if (volume == 1.0f)
        {
            for (int i = 0; i < n; i++)
            {
                dst[dstOff + i * 2 + 0] += src[srcOff + i * 2 + 0];
                dst[dstOff + i * 2 + 1] += src[srcOff + i * 2 + 1];
            }
        }
        else
        {
            uint vol = (uint)(int)(65536 * volume);
            for (int i = 0; i < n; i++)
            {
                dst[dstOff + i * 2 + 0] += (short)((uint)src[srcOff + i * 2 + 0] * vol >> 16);
                dst[dstOff + i * 2 + 1] += (short)((uint)src[srcOff + i * 2 + 1] * vol >> 16);
            }
        }
    }

    private static void MixToBufferWithVolumeRamp(short[] dst, int dstOff, short[] src, int srcOff, int n, float volume, float volume_step, float ideal_target)
    {
        long vol = (long)(volume * 281474976710656.0f);
        long step = (long)(volume_step * 281474976710656.0f);
        for (int i = 0; i < n; i++)
        {
            uint v = (uint)(vol >> 32);
            dst[dstOff + i * 2 + 0] += (short)((uint)src[srcOff + i * 2 + 0] * v >> 16);
            dst[dstOff + i * 2 + 1] += (short)((uint)src[srcOff + i * 2 + 1] * v >> 16);
            vol += step;
        }
    }

    private static void MixToBuffer(MsuPlayer mp, short[] dst, int dstOff, short[] src, int srcOff, uint n)
    {
        if (mp.volume != mp.volume_target)
        {
            float step = mp.volume < mp.volume_target ? mp.volume_step : -mp.volume_step;
            float new_vol = mp.volume + step * n;
            uint curn = n;
            if (step >= 0 ? new_vol >= mp.volume_target : new_vol < mp.volume_target)
            {
                uint maxn = (uint)((mp.volume_target - mp.volume) / step);
                curn = Math.Min(maxn, curn);
                new_vol = mp.volume_target;
            }
            float vol = mp.volume;
            mp.volume = new_vol;
            MixToBufferWithVolumeRamp(dst, dstOff, src, srcOff, (int)curn, vol, step, new_vol);
            dstOff += (int)curn * 2; srcOff += (int)curn * 2; n -= curn;
        }
        MixToBufferWithVolume(dst, dstOff, src, srcOff, (int)n, mp.volume);
    }

    // The opus branch of MsuPlayer_Mix is unreachable: mp->opus is never non-NULL in the C# port
    // (see MsuPlayer_Open), so only the PCM branch is present.
    private static void MsuPlayer_Mix(MsuPlayer mp, short[] audio_buffer, int audio_buffer_off, int audio_samples)
    {
        int r;

        do
        {
            if (mp.buffer_size - mp.buffer_pos == 0)
            {
                if (mp.opus != null)
                {
                    if (mp.samples_until_repeat == 0)
                    {
                        if (mp.range_cur == 0)
                            goto FINISHED_PLAYING;
                        mp.opus.ResetState();
                        mp.f.Seek(mp.range_cur, SeekOrigin.Begin);
                        byte[] e = mp.file_data;
                        if (mp.f.ReadAtLeast(e.AsSpan(0, 10), 10, false) != 10)
                            goto READ_ERROR;
                        uint file_offs = BitConverter.ToUInt32(e, 0);
                        uint samples_until_repeat = BitConverter.ToUInt32(e, 4);
                        ushort preskip = BitConverter.ToUInt16(e, 8);
                        mp.samples_until_repeat = samples_until_repeat;
                        mp.preskip = (uint)(preskip & 0x3fff);
                        if ((preskip & 0x4000) != 0)
                            mp.range_repeat = mp.range_cur;
                        mp.range_cur = (preskip & 0x8000) != 0 ? mp.range_repeat : (ushort)(mp.range_cur + 10);
                        mp.cur_file_offs = file_offs;
                        mp.resume_info.range_repeat = mp.range_repeat;
                        mp.resume_info.range_cur = mp.range_cur;
                        mp.f.Seek(file_offs, SeekOrigin.Begin);
                    }
                    for (;;)
                    {
                        byte[] file_data = mp.file_data;
                        Array.Clear(file_data, 0, 8);
                        if (mp.f.ReadAtLeast(file_data.AsSpan(0, 2), 2, false) != 2)
                            goto READ_ERROR;
                        int word = BitConverter.ToUInt16(file_data, 0);
                        int size = word & 0x7fff;
                        if (size > 1275)
                            goto READ_ERROR;
                        int n2 = word >> 15;
                        if (mp.f.ReadAtLeast(file_data.AsSpan(2, size), size, false) != size)
                            goto READ_ERROR;
                        // Verify if the snapshot matches the file on disk.
                        ulong initial_file_data = BitConverter.ToUInt64(file_data, 0);
                        if (mp.state == kMsuState_Resuming)
                        {
                            mp.state = kMsuState_Playing;
                            if (mp.resume_info.initial_packet_bytes != initial_file_data)
                                goto READ_ERROR;
                        }
                        mp.resume_info.initial_packet_bytes = initial_file_data;
                        mp.resume_info.samples_until_repeat = mp.samples_until_repeat + mp.preskip;
                        mp.resume_info.offset = mp.cur_file_offs;
                        mp.cur_file_offs += (uint)(2 + size);
                        file_data[1] = 0xfc;
                        r = mp.opus.Decode(file_data.AsSpan(2 - n2, size + n2), mp.buffer, 960, false);
                        if (r <= 0)
                            goto READ_ERROR;
                        if (r > mp.preskip)
                            break;
                        mp.preskip -= (uint)r;
                    }
                }
                else
                {
                    if (mp.samples_until_repeat == 0)
                    {
                        if (mp.resume_info.actual_track < kMsuTracksWithRepeat.Length && kMsuTracksWithRepeat[mp.resume_info.actual_track] == 0)
                            goto FINISHED_PLAYING;
                        mp.samples_until_repeat = mp.total_samples_in_file - mp.repeat_position;
                        if (mp.samples_until_repeat == 0)
                            goto READ_ERROR; // impossible to make progress
                        mp.cur_file_offs = mp.repeat_position;
                        mp.f.Seek(mp.cur_file_offs * 4 + 8, SeekOrigin.Begin);
                    }
                    r = (int)Math.Min(960u, mp.samples_until_repeat);
                    byte[] raw = new byte[r * 4];
                    if (mp.f.ReadAtLeast(raw, r * 4, false) / 4 != r)
                        goto READ_ERROR;
                    Buffer.BlockCopy(raw, 0, mp.buffer, 0, r * 4);
                    mp.resume_info.offset = mp.cur_file_offs;
                    mp.cur_file_offs += (uint)r;
                }
                uint n = Math.Min((uint)r - mp.preskip, mp.samples_until_repeat);
                mp.samples_until_repeat -= n;
                mp.buffer_pos = mp.preskip;
                mp.buffer_size = mp.buffer_pos + n;
                mp.preskip = 0;
            }
            int nr = Math.Min(audio_samples, (int)(mp.buffer_size - mp.buffer_pos));
            int buf = (int)mp.buffer_pos * 2;
            mp.buffer_pos += (uint)nr;

            MixToBuffer(mp, audio_buffer, audio_buffer_off, mp.buffer, buf, (uint)nr);

            audio_samples -= nr; audio_buffer_off += nr * 2;
        } while (audio_samples != 0);
        return;
    FINISHED_PLAYING:
        mp.state = kMsuState_FinishedPlaying;
        MsuPlayer_CloseFile(mp);
        return;
    READ_ERROR:
        Console.Error.Write("MSU read/decode error!\n");
        zelda_apu_write(SnesRegs.APUI00, mp.resume_info.orig_track);
        MsuPlayer_CloseFile(mp);
    }

    // Maintain a queue cause the snes and audio callback are not in sync.
    private static readonly byte[][] g_apu_write_ents = NewApuWriteEnts();
    private static readonly byte[] g_apu_write = new byte[4];
    private static byte g_apu_write_ent_pos, g_apu_write_count, g_apu_total_write;

    private static byte[][] NewApuWriteEnts()
    {
        var r = new byte[16][];
        for (int i = 0; i < 16; i++)
            r[i] = new byte[4];
        return r;
    }

    public static void zelda_apu_write(int adr, byte val)
    {
        if ((adr & 3) is 2 or 3)
            val = ReplacedEffect(adr & 3, val);   // port: a sound effect a mod replaced plays its file instead
        g_apu_write[adr & 0x3] = val;
    }

    public static void ApuWrite(int port, byte val) => zelda_apu_write(port, val);

    public static void ZeldaPushApuState()
    {
        ZeldaApuLock();
        Array.Copy(g_apu_write, g_apu_write_ents[g_apu_write_ent_pos++ & 0xf], 4);
        if (g_apu_write_count < 16)
            g_apu_write_count++;
        g_apu_total_write++;
        ZeldaApuUnlock();
    }

    private static void ZeldaPopApuState()
    {
        if (g_apu_write_count != 0)
            Array.Copy(g_apu_write_ents[(g_apu_write_ent_pos - g_apu_write_count--) & 0xf], ZeldaRtl.Env.player.InputPorts, 4);
    }

    public static void ZeldaDiscardUnusedAudioFrames()
    {
        if (g_apu_write_count != 0 && ApuEntEquals(ZeldaRtl.Env.player.InputPorts, g_apu_write_ents[(g_apu_write_ent_pos - g_apu_write_count) & 0xf]))
        {
            if (g_apu_total_write >= 16)
            {
                g_apu_total_write = 14;
                g_apu_write_count--;
            }
        }
        else
        {
            g_apu_total_write = 0;
        }
    }

    public static void DiscardUnusedAudioFrames() => ZeldaDiscardUnusedAudioFrames();

    // memcmp(a, b, 4) == 0
    private static bool ApuEntEquals(byte[] a, byte[] b) => a[0] == b[0] && a[1] == b[1] && a[2] == b[2] && a[3] == b[3];

    private static void ZeldaResetApuQueue()
    {
        g_apu_write_ent_pos = g_apu_total_write = g_apu_write_count = 0;
    }

    public static byte zelda_read_apui00()
    {
        // This needs to be here because the ancilla code reads
        // from the apu and we don't want to make the core code
        // dependent on the apu timings, so relocated this value
        // to 0x648.
        return Ram.g_ram[Ram.kRam_APUI00];
    }

    public static byte zelda_apu_read(int adr)
    {
        return ZeldaRtl.Env.player.PortToSnes[adr & 0x3];
    }

    public static byte ApuRead(int port) => zelda_apu_read(port);

    public static void ZeldaRenderAudio(short[] audio_buffer, int samples, int channels)
    {
        ZeldaApuLock();
        ZeldaPopApuState();
        AudioBus.BeforeRender(ZeldaRtl.Env.player);         // port (modding): the sound buses' send levels
        ZeldaRtl.Env.player.SpcPlayer_GenerateSamples();
        ZeldaRtl.Env.player.Dsp.GetSamples(audio_buffer, samples, channels);
        bool buses = AudioBus.Live != 0;
        if (buses)
            AudioBus.FromChip(ZeldaRtl.Env.player.Dsp, samples);
        // port (modding): with a bus taking the music, the music files are mixed apart first, then into both; with the
        // music off, apart and left there
        bool musicOff = AudioMix.MusicOff;
        bool musicApart = channels == 2 && (musicOff || buses && AudioBus.MusicSent());
        short[] music = musicApart ? AudioBus.MusicBuffer(samples, channels) : audio_buffer;
        if (g_msu_player.f != null && channels == 2)
            MsuPlayer_Mix(g_msu_player, music, 0, samples);
        if (s_modActive)
            ModMusicMix(music, samples, channels);   // port: a mod's music
        if (PackMixing)
            PackMix(music, samples, channels);       // port: a mod's music pack
        if (musicApart && !musicOff)
            AudioBus.AddMusic(audio_buffer, music, samples, channels);
        if (s_voices.Count != 0)
            EffectsMix(audio_buffer, samples, channels);    // port: mods' sound effects
        if (s_loops.Count != 0)
            LoopsMix(audio_buffer, samples, channels);      // port: mods' looping sounds
        if (buses)
        {
            GameHost.Sound.ProcessBuses(samples, AudioBus.RateOf(samples));   // port (modding): the mods' processors
            AudioBus.MixReturns(audio_buffer, samples, channels);
        }
        ZeldaApuUnlock();
    }

    public static void RenderAudio(short[] audioBuffer, int samples, int channels) => ZeldaRenderAudio(audioBuffer, samples, channels);

    public static bool ZeldaIsMusicPlaying()
    {
        if (s_packActual >= 0)
            return !s_packFinished;   // port: a mod's music pack
        if (g_msu_player.state != kMsuState_Idle)
        {
            return g_msu_player.state != kMsuState_FinishedPlaying;
        }
        else
        {
            return ZeldaRtl.Env.player.PortToSnes[0] != 0;
        }
    }

    public static void ZeldaRestoreMusicAfterLoad_Locked(bool is_reset)
    {
        // Restore spc variables from the ram dump.
        ZeldaRtl.Env.player.SpcPlayer_CopyVariablesFromRam();
        // This is not stored in the snapshot
        ZeldaRtl.Env.player.TimerCycles = 0;

        // Restore input ports state
        SpcPlayer spc_player = ZeldaRtl.Env.player;
        Array.Copy(spc_player.Ram, 0x410, spc_player.InputPorts, 0, 4);
        Array.Copy(spc_player.InputPorts, g_apu_write, 4);

        if (is_reset)
        {
            ZeldaRtl.Env.player.SpcPlayer_Initialize();
        }

        MsuPlayer mp = g_msu_player;
        if (mp.enabled != 0)
        {
            mp.volume = 0.0f;
            MsuPlayer_Open(mp, (Ram.music_unk1 == 0xf1) ? Ram.g_ram[Ram.msu_resume_info_offset + MsuPlayerResumeInfo.kOffs_orig_track] :
                           Ram.music_unk1, true);

            // If resuming in the middle of a transition, then override
            // the volume with that of the transition.
            if (Ram.last_music_control >= 0xf1 && Ram.last_music_control <= 0xf3)
            {
                byte target = kVolumeTransitionTarget[Ram.last_music_control - 0xf1];
                if (target != Features.msu_volume)
                {
                    float f = kVolumeTransitionTargetFloat[3] * (1.0f / 255);
                    mp.volume = Features.msu_volume * f;
                    mp.volume_target = target * f;
                    mp.volume_step = kVolumeTransitionStepFloat[Ram.last_music_control - 0xf1];
                }
            }

            if (g_msu_player.state != 0)
                zelda_apu_write(SnesRegs.APUI00, 0xf0);  // pause spc player
        }
        ZeldaResetApuQueue();
        ReplacedTrackAfterLoad();   // port: a track a mod replaced, now playing again
    }

    public static void ZeldaSaveMusicStateToRam_Locked()
    {
        ZeldaRtl.Env.player.SpcPlayer_CopyVariablesToRam();
        // SpcPlayer.input_ports is not saved to the SpcPlayer ram by SpcPlayer_CopyVariablesToRam,
        // in any case, we want to save the most recently written data, and that might still
        // be in the queue. 0x410 is a free memory location in the SPC ram, so store it there.
        SpcPlayer spc_player = ZeldaRtl.Env.player;
        Array.Copy(g_apu_write, 0, spc_player.Ram, 0x410, 4);

        Features.msu_volume = (byte)(int)(g_msu_player.volume * 255);
        g_msu_player.resume_info.WriteTo(Ram.g_ram, Ram.msu_resume_info_offset);
    }

    public static void ZeldaEnableMsu(byte enable)
    {
        g_msu_player.volume = 1.0f;
        g_msu_player.enabled = enable;
        if ((enable & kMsuEnabled_Opuz) != 0)
        {
            if (Config.Instance.AudioFreq != 48000)
                Console.Error.Write("Warning: MSU Opuz requires: AudioFreq = 48000\n");
        }
        else if (enable != 0)
        {
            if (Config.Instance.AudioFreq != 44100)
                Console.Error.Write("Warning: MSU requires: AudioFreq = 44100\n");
        }

        float volscale = Config.Instance.MsuVolume * (1.0f / 255 / 100);
        float stepscale = Config.Instance.MsuVolume * (60.0f / 256 / 100) / Config.Instance.AudioFreq;
        for (int i = 0; i != kVolumeTransitionStepFloat.Length; i++)
        {
            kVolumeTransitionStepFloat[i] = kVolumeTransitionStep[i] * stepscale;
            kVolumeTransitionTargetFloat[i] = kVolumeTransitionTarget[i] * volscale;
        }
    }

    public static void EnableMsu(byte enable) => ZeldaEnableMsu(enable);

    public static void LoadSongBank(byte[] p, int offset)
    {  // 808888
        ZeldaApuLock();
        ZeldaRtl.Env.player.SpcPlayer_Upload(p, offset);
        ZeldaApuUnlock();
    }
}
