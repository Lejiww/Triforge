using System;
using System.IO;

namespace Triforge.Snes
{
    public enum DspReg
    {
        V0VOLL = 0x00, V0VOLR = 0x01, V0PITCHL = 0x02, V0PITCHH = 0x03,
        V0SRCN = 0x04, V0ADSR1 = 0x05, V0ADSR2 = 0x06, V0GAIN = 0x07,
        V0ENVX = 0x08, V0OUTX = 0x09,
        MVOLL = 0x0C, EFB = 0x0D, FIR0 = 0x0F,

        V1VOLL = 0x10, V1VOLR = 0x11, V1PL = 0x12, V1PH = 0x13,
        V1SRCN = 0x14, V1ADSR1 = 0x15, V1ADSR2 = 0x16, V1GAIN = 0x17,
        V1ENVX = 0x18, V1OUTX = 0x19,
        MVOLR = 0x1C, FIR1 = 0x1F,

        V2VOLL = 0x20, V2VOLR = 0x21, V2PL = 0x22, V2PH = 0x23,
        V2SRCN = 0x24, V2ADSR1 = 0x25, V2ADSR2 = 0x26, V2GAIN = 0x27,
        V2ENVX = 0x28, V2OUTX = 0x29,
        EVOLL = 0x2C, PMON = 0x2D, FIR2 = 0x2F,

        V3VOLL = 0x30, V3VOLR = 0x31, V3PL = 0x32, V3PH = 0x33,
        V3SRCN = 0x34, V3ADSR1 = 0x35, V3ADSR2 = 0x36, V3GAIN = 0x37,
        V3ENVX = 0x38, V3OUTX = 0x39,
        EVOLR = 0x3C, NON = 0x3D, FIR3 = 0x3F,

        V4VOLL = 0x40, V4VOLR = 0x41, V4PL = 0x42, V4PH = 0x43,
        V4SRCN = 0x44, V4ADSR1 = 0x45, V4ADSR2 = 0x46, V4GAIN = 0x47,
        V4ENVX = 0x48, V4OUTX = 0x49,
        KON = 0x4C, EON = 0x4D, FIR4 = 0x4F,

        V5VOLL = 0x50, V5VOLR = 0x51, V5PL = 0x52, V5PH = 0x53,
        V5SRCN = 0x54, V5ADSR1 = 0x55, V5ADSR2 = 0x56, V5GAIN = 0x57,
        V5ENVX = 0x58, V5OUTX = 0x59,
        KOF = 0x5C, DIR = 0x5D, FIR5 = 0x5F,

        V6VOLL = 0x60, V6VOLR = 0x61, V6PL = 0x62, V6PH = 0x63,
        V6SRCN = 0x64, V6ADSR1 = 0x65, V6ADSR2 = 0x66, V6GAIN = 0x67,
        V6ENVX = 0x68, V6OUTX = 0x69,
        FLG = 0x6C, ESA = 0x6D, FIR6 = 0x6F,

        V7VOLL = 0x70, V7VOLR = 0x71, V7PL = 0x72, V7PH = 0x73,
        V7SRCN = 0x74, V7ADSR1 = 0x75, V7ADSR2 = 0x76, V7GAIN = 0x77,
        V7ENVX = 0x78, V7OUTX = 0x79,
        ENDX = 0x7C, EDL = 0x7D, FIR7 = 0x7F
    }

    public class DspChannel
    {
        // pitch
        public ushort Pitch;
        public ushort PitchCounter;
        public bool PitchModulation;
        // brr decoding
        public short[] DecodeBuffer = new short[19]; // 16 samples per brr-block, +3 for interpolation
        public byte Srcn;
        public ushort DecodeOffset;
        public byte PreviousFlags; // from last sample
        public short Old;
        public short Older;
        public bool UseNoise;
        // adsr, envelope, gain
        public ushort[] AdsrRates = new ushort[4]; // attack, decay, sustain, gain
        public ushort RateCounter;
        public byte AdsrState; // 0: attack, 1: decay, 2: sustain, 3: gain, 4: release
        public ushort SustainLevel;
        public bool UseGain;
        public byte GainMode;
        public bool DirectGain;
        public ushort GainValue; // for direct gain
        public ushort Gain;
        // keyon/off
        public bool KeyOn;
        public bool KeyOff;
        // output
        public short SampleOut; // final sample, to be multiplied by channel volume
        public sbyte VolumeL;
        public sbyte VolumeR;
        public bool EchoEnable;
    }

    public class DspRegWriteHistory
    {
        public uint Count;
        public byte[] Addr = new byte[256];
        public byte[] Val = new byte[256];
    }

    public class Dsp
    {
        private static readonly int[] RateValues = new int[32]
        {
            0, 2048, 1536, 1280, 1024, 768, 640, 512,
            384, 320, 256, 192, 160, 128, 96, 80,
            64, 48, 40, 32, 24, 20, 16, 12,
            10, 8, 6, 5, 4, 3, 2, 1
        };

        private static readonly int[] GaussValues = new int[512]
        {
            0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000, 0x000,
            0x001, 0x001, 0x001, 0x001, 0x001, 0x001, 0x001, 0x001, 0x001, 0x001, 0x001, 0x002, 0x002, 0x002, 0x002, 0x002,
            0x002, 0x002, 0x003, 0x003, 0x003, 0x003, 0x003, 0x004, 0x004, 0x004, 0x004, 0x004, 0x005, 0x005, 0x005, 0x005,
            0x006, 0x006, 0x006, 0x006, 0x007, 0x007, 0x007, 0x008, 0x008, 0x008, 0x009, 0x009, 0x009, 0x00A, 0x00A, 0x00A,
            0x00B, 0x00B, 0x00B, 0x00C, 0x00C, 0x00D, 0x00D, 0x00E, 0x00E, 0x00F, 0x00F, 0x00F, 0x010, 0x010, 0x011, 0x011,
            0x012, 0x013, 0x013, 0x014, 0x014, 0x015, 0x015, 0x016, 0x017, 0x017, 0x018, 0x018, 0x019, 0x01A, 0x01B, 0x01B,
            0x01C, 0x01D, 0x01D, 0x01E, 0x01F, 0x020, 0x020, 0x021, 0x022, 0x023, 0x024, 0x024, 0x025, 0x026, 0x027, 0x028,
            0x029, 0x02A, 0x02B, 0x02C, 0x02D, 0x02E, 0x02F, 0x030, 0x031, 0x032, 0x033, 0x034, 0x035, 0x036, 0x037, 0x038,
            0x03A, 0x03B, 0x03C, 0x03D, 0x03E, 0x040, 0x041, 0x042, 0x043, 0x045, 0x046, 0x047, 0x049, 0x04A, 0x04C, 0x04D,
            0x04E, 0x050, 0x051, 0x053, 0x054, 0x056, 0x057, 0x059, 0x05A, 0x05C, 0x05E, 0x05F, 0x061, 0x063, 0x064, 0x066,
            0x068, 0x06A, 0x06B, 0x06D, 0x06F, 0x071, 0x073, 0x075, 0x076, 0x078, 0x07A, 0x07C, 0x07E, 0x080, 0x082, 0x084,
            0x086, 0x089, 0x08B, 0x08D, 0x08F, 0x091, 0x093, 0x096, 0x098, 0x09A, 0x09C, 0x09F, 0x0A1, 0x0A3, 0x0A6, 0x0A8,
            0x0AB, 0x0AD, 0x0AF, 0x0B2, 0x0B4, 0x0B7, 0x0BA, 0x0BC, 0x0BF, 0x0C1, 0x0C4, 0x0C7, 0x0C9, 0x0CC, 0x0CF, 0x0D2,
            0x0D4, 0x0D7, 0x0DA, 0x0DD, 0x0E0, 0x0E3, 0x0E6, 0x0E9, 0x0EC, 0x0EF, 0x0F2, 0x0F5, 0x0F8, 0x0FB, 0x0FE, 0x101,
            0x104, 0x107, 0x10B, 0x10E, 0x111, 0x114, 0x118, 0x11B, 0x11E, 0x122, 0x125, 0x129, 0x12C, 0x130, 0x133, 0x137,
            0x13A, 0x13E, 0x141, 0x145, 0x148, 0x14C, 0x150, 0x153, 0x157, 0x15B, 0x15F, 0x162, 0x166, 0x16A, 0x16E, 0x172,
            0x176, 0x17A, 0x17D, 0x181, 0x185, 0x189, 0x18D, 0x191, 0x195, 0x19A, 0x19E, 0x1A2, 0x1A6, 0x1AA, 0x1AE, 0x1B2,
            0x1B7, 0x1BB, 0x1BF, 0x1C3, 0x1C8, 0x1CC, 0x1D0, 0x1D5, 0x1D9, 0x1DD, 0x1E2, 0x1E6, 0x1EB, 0x1EF, 0x1F3, 0x1F8,
            0x1FC, 0x201, 0x205, 0x20A, 0x20F, 0x213, 0x218, 0x21C, 0x221, 0x226, 0x22A, 0x22F, 0x233, 0x238, 0x23D, 0x241,
            0x246, 0x24B, 0x250, 0x254, 0x259, 0x25E, 0x263, 0x267, 0x26C, 0x271, 0x276, 0x27B, 0x280, 0x284, 0x289, 0x28E,
            0x293, 0x298, 0x29D, 0x2A2, 0x2A6, 0x2AB, 0x2B0, 0x2B5, 0x2BA, 0x2BF, 0x2C4, 0x2C9, 0x2CE, 0x2D3, 0x2D8, 0x2DC,
            0x2E1, 0x2E6, 0x2EB, 0x2F0, 0x2F5, 0x2FA, 0x2FF, 0x304, 0x309, 0x30E, 0x313, 0x318, 0x31D, 0x322, 0x326, 0x32B,
            0x330, 0x335, 0x33A, 0x33F, 0x344, 0x349, 0x34E, 0x353, 0x357, 0x35C, 0x361, 0x366, 0x36B, 0x370, 0x374, 0x379,
            0x37E, 0x383, 0x388, 0x38C, 0x391, 0x396, 0x39B, 0x39F, 0x3A4, 0x3A9, 0x3AD, 0x3B2, 0x3B7, 0x3BB, 0x3C0, 0x3C5,
            0x3C9, 0x3CE, 0x3D2, 0x3D7, 0x3DC, 0x3E0, 0x3E5, 0x3E9, 0x3ED, 0x3F2, 0x3F6, 0x3FB, 0x3FF, 0x403, 0x408, 0x40C,
            0x410, 0x415, 0x419, 0x41D, 0x421, 0x425, 0x42A, 0x42E, 0x432, 0x436, 0x43A, 0x43E, 0x442, 0x446, 0x44A, 0x44E,
            0x452, 0x455, 0x459, 0x45D, 0x461, 0x465, 0x468, 0x46C, 0x470, 0x473, 0x477, 0x47A, 0x47E, 0x481, 0x485, 0x488,
            0x48C, 0x48F, 0x492, 0x496, 0x499, 0x49C, 0x49F, 0x4A2, 0x4A6, 0x4A9, 0x4AC, 0x4AF, 0x4B2, 0x4B5, 0x4B7, 0x4BA,
            0x4BD, 0x4C0, 0x4C3, 0x4C5, 0x4C8, 0x4CB, 0x4CD, 0x4D0, 0x4D2, 0x4D5, 0x4D7, 0x4D9, 0x4DC, 0x4DE, 0x4E0, 0x4E3,
            0x4E5, 0x4E7, 0x4E9, 0x4EB, 0x4ED, 0x4EF, 0x4F1, 0x4F3, 0x4F5, 0x4F6, 0x4F8, 0x4FA, 0x4FB, 0x4FD, 0x4FF, 0x500,
            0x502, 0x503, 0x504, 0x506, 0x507, 0x508, 0x50A, 0x50B, 0x50C, 0x50D, 0x50E, 0x50F, 0x510, 0x511, 0x511, 0x512,
            0x513, 0x514, 0x514, 0x515, 0x516, 0x516, 0x517, 0x517, 0x517, 0x518, 0x518, 0x518, 0x518, 0x518, 0x519, 0x519
        };

        public byte[] ApuRam;
        // mirror ram
        public byte[] Ram = new byte[0x80];
        // 8 channels
        public DspChannel[] Channel;
        // overarching
        public ushort DirPage;
        public bool EvenCycle;
        public bool Mute;
        public bool Reset;
        public sbyte MasterVolumeL;
        public sbyte MasterVolumeR;
        // noise
        public short NoiseSample;
        public ushort NoiseRate;
        public ushort NoiseCounter;
        // echo
        public bool EchoWrites;
        public sbyte EchoVolumeL;
        public sbyte EchoVolumeR;
        public sbyte FeedbackVolume;
        public ushort EchoBufferAdr;
        public ushort EchoDelay;
        public ushort EchoRemain;
        public ushort EchoBufferIndex;
        public byte FirBufferIndex;
        public sbyte[] FirValues = new sbyte[8];
        public short[] FirBufferL = new short[8];
        public short[] FirBufferR = new short[8];
        // sample buffer (1 frame at 32040 Hz: 534 samples, *2 for stereo)
        public short[] SampleBuffer = new short[534 * 2];
        public ushort SampleOffset; // current offset in samplebuffer

        public Dsp(byte[] apuRam)
        {
            ApuRam = apuRam;
            Channel = new DspChannel[8];
            for (int i = 0; i < 8; i++)
                Channel[i] = new DspChannel();
        }

        public void DspReset()
        {
            Array.Clear(Ram, 0, Ram.Length);
            Ram[(int)DspReg.ENDX] = 0xff; // set ENDX bit for all channels
            for (int i = 0; i < 8; i++)
            {
                Channel[i].Pitch = 0;
                Channel[i].PitchCounter = 0;
                Channel[i].PitchModulation = false;
                Array.Clear(Channel[i].DecodeBuffer, 0, Channel[i].DecodeBuffer.Length);
                Channel[i].Srcn = 0;
                Channel[i].DecodeOffset = 0;
                Channel[i].PreviousFlags = 0;
                Channel[i].Old = 0;
                Channel[i].Older = 0;
                Channel[i].UseNoise = false;
                Array.Clear(Channel[i].AdsrRates, 0, Channel[i].AdsrRates.Length);
                Channel[i].RateCounter = 0;
                Channel[i].AdsrState = 0;
                Channel[i].SustainLevel = 0;
                Channel[i].UseGain = false;
                Channel[i].GainMode = 0;
                Channel[i].DirectGain = false;
                Channel[i].GainValue = 0;
                Channel[i].Gain = 0;
                Channel[i].KeyOn = false;
                Channel[i].KeyOff = false;
                Channel[i].SampleOut = 0;
                Channel[i].VolumeL = 0;
                Channel[i].VolumeR = 0;
                Channel[i].EchoEnable = false;
            }
            DirPage = 0;
            EvenCycle = false;
            Mute = true;
            Reset = true;
            MasterVolumeL = 0;
            MasterVolumeR = 0;
            NoiseSample = unchecked((short)-0x4000);
            NoiseRate = 0;
            NoiseCounter = 0;
            EchoWrites = false;
            EchoVolumeL = 0;
            EchoVolumeR = 0;
            FeedbackVolume = 0;
            EchoBufferAdr = 0;
            EchoDelay = 1;
            EchoRemain = 1;
            EchoBufferIndex = 0;
            FirBufferIndex = 0;
            Array.Clear(FirValues, 0, FirValues.Length);
            Array.Clear(FirBufferL, 0, FirBufferL.Length);
            Array.Clear(FirBufferR, 0, FirBufferR.Length);
            Array.Clear(SampleBuffer, 0, SampleBuffer.Length);
            SampleOffset = 0;
        }

        /// <summary>
        /// Port addition: voices silenced at mixing time (bit i = voice i), used to mute the music or the
        /// sound effects separately. Voices keep running, so the sound driver and the game are unaffected.
        /// </summary>
        public byte MuteVoices;

        private int VoiceOut(int i) => ((MuteVoices >> i) & 1) != 0 ? 0 : Channel[i].SampleOut;

        /// <summary>Port addition (modding): the auxiliary sound buses a voice can be sent to (AudioBus).</summary>
        public const int BusSlots = 4;
        /// <summary>
        /// Port addition (modding): buses capturing now (0: none, nothing computed). Each takes, every sample, each
        /// voice as it goes into the mix (its volume and pan, the master volume) times its send level
        /// <see cref="BusSend"/>[bus * 8 + voice], into <see cref="BusRaw"/> (stereo, -1..1, 534 a frame). The voices,
        /// the echo and the mix itself are unchanged.
        /// </summary>
        public int BusCount;
        public readonly float[] BusSend = new float[BusSlots * 8];
        public readonly float[][] BusRaw = { new float[534 * 2], new float[534 * 2], new float[534 * 2], new float[534 * 2] };
        private readonly float[] _busL = new float[BusSlots], _busR = new float[BusSlots];

        public void Cycle()
        {
            int totalL = 0;
            int totalR = 0;
            for (int i = 0; i < 8; i++)
            {
                CycleChannel(i);
                int outSample = VoiceOut(i);
                int voiceL = (outSample * Channel[i].VolumeL) >> 6;
                int voiceR = (outSample * Channel[i].VolumeR) >> 6;
                totalL += voiceL;
                totalR += voiceR;
                totalL = Clamp16(totalL);
                totalR = Clamp16(totalR);
                if (BusCount != 0)
                    for (int b = 0; b < BusSlots; b++)
                    {
                        float send = BusSend[b * 8 + i];
                        if (send != 0)
                        {
                            _busL[b] += voiceL * send;
                            _busR[b] += voiceR * send;
                        }
                    }
            }
            totalL = (totalL * MasterVolumeL) >> 7;
            totalR = (totalR * MasterVolumeR) >> 7;
            totalL = Clamp16(totalL);
            totalR = Clamp16(totalR);
            HandleEcho(ref totalL, ref totalR);
            if (Mute)
            {
                totalL = 0;
                totalR = 0;
            }
            HandleNoise();
            if (BusCount != 0)
                BusStore();
            // put it in the samplebuffer, if space
            if (SampleOffset < 534)
            {
                SampleBuffer[SampleOffset * 2] = (short)totalL;
                SampleBuffer[SampleOffset * 2 + 1] = (short)totalR;
                SampleOffset++;
            }
            EvenCycle = !EvenCycle;
        }

        // Port addition (modding): this sample of each bus, through the master volume as the mix (silent when muted).
        private void BusStore()
        {
            float gl = Mute ? 0 : MasterVolumeL / (128f * 32768f), gr = Mute ? 0 : MasterVolumeR / (128f * 32768f);
            for (int b = 0; b < BusSlots; b++)
            {
                if (SampleOffset < 534)
                {
                    BusRaw[b][SampleOffset * 2] = _busL[b] * gl;
                    BusRaw[b][SampleOffset * 2 + 1] = _busR[b] * gr;
                }
                _busL[b] = 0;
                _busR[b] = 0;
            }
        }

        /// <summary>
        /// Port addition (modding): bus <paramref name="bus"/>'s frame resampled as <see cref="GetSamples"/> does the
        /// mix, stereo interleaved into <paramref name="dst"/>. After the frame, before the next one is made.
        /// </summary>
        public void GetBusSamples(int bus, float[] dst, int samplesPerFrame)
        {
            float adder = 534.0f / samplesPerFrame;
            float location = 0.0f;
            float[] raw = BusRaw[bus];
            for (int i = 0; i < samplesPerFrame; i++)
            {
                int at = (int)location * 2;
                dst[i * 2] = raw[at];
                dst[i * 2 + 1] = raw[at + 1];
                location += adder;
            }
        }

        private void HandleEcho(ref int outputL, ref int outputR)
        {
            // get value out of ram
            ushort adr = (ushort)(EchoBufferAdr + EchoBufferIndex * 4);
            FirBufferL[FirBufferIndex] = (short)(
                ApuRam[adr] + (ApuRam[(adr + 1) & 0xffff] << 8)
            );
            FirBufferL[FirBufferIndex] >>= 1;
            FirBufferR[FirBufferIndex] = (short)(
                ApuRam[(adr + 2) & 0xffff] + (ApuRam[(adr + 3) & 0xffff] << 8)
            );
            FirBufferR[FirBufferIndex] >>= 1;
            // calculate FIR-sum
            int sumL = 0, sumR = 0;
            for (int i = 0; i < 8; i++)
            {
                sumL += (FirBufferL[(FirBufferIndex + i + 1) & 0x7] * FirValues[i]) >> 6;
                sumR += (FirBufferR[(FirBufferIndex + i + 1) & 0x7] * FirValues[i]) >> 6;
                if (i == 6)
                {
                    // clip to 16-bit before last addition
                    sumL = (short)(sumL & 0xffff);
                    sumR = (short)(sumR & 0xffff);
                }
            }
            sumL = Clamp16(sumL);
            sumR = Clamp16(sumR);
            // modify output with sum
            int outL = outputL + ((sumL * EchoVolumeL) >> 7);
            int outR = outputR + ((sumR * EchoVolumeR) >> 7);
            outputL = Clamp16(outL);
            outputR = Clamp16(outR);
            // get echo input
            int inL = 0, inR = 0;
            for (int i = 0; i < 8; i++)
            {
                if (Channel[i].EchoEnable)
                {
                    inL += (VoiceOut(i) * Channel[i].VolumeL) >> 6;
                    inR += (VoiceOut(i) * Channel[i].VolumeR) >> 6;
                    inL = Clamp16(inL);
                    inR = Clamp16(inR);
                }
            }
            // write this to ram
            inL += (sumL * FeedbackVolume) >> 7;
            inR += (sumR * FeedbackVolume) >> 7;
            inL = Clamp16(inL);
            inR = Clamp16(inR);
            inL &= 0xfffe;
            inR &= 0xfffe;
            if (EchoWrites)
            {
                ApuRam[adr] = (byte)(inL & 0xff);
                ApuRam[(adr + 1) & 0xffff] = (byte)(inL >> 8);
                ApuRam[(adr + 2) & 0xffff] = (byte)(inR & 0xff);
                ApuRam[(adr + 3) & 0xffff] = (byte)(inR >> 8);
            }
            // handle indexes
            FirBufferIndex++;
            FirBufferIndex &= 7;
            EchoBufferIndex++;
            EchoRemain--;
            if (EchoRemain == 0)
            {
                EchoRemain = EchoDelay;
                EchoBufferIndex = 0;
            }
        }

        private void CycleChannel(int ch)
        {
            // handle pitch counter
            ushort pitch = Channel[ch].Pitch;
            if (ch > 0 && Channel[ch].PitchModulation)
            {
                int factor = (Channel[ch - 1].SampleOut >> 4) + 0x400;
                pitch = (ushort)((pitch * factor) >> 10);
                if (pitch > 0x3fff) pitch = 0x3fff;
            }
            int newCounter = Channel[ch].PitchCounter + pitch;
            if (newCounter > 0xffff)
            {
                // next sample
                DecodeBrr(ch);
            }
            Channel[ch].PitchCounter = (ushort)newCounter;
            short sample = 0;
            if (Channel[ch].UseNoise)
            {
                sample = NoiseSample;
            }
            else
            {
                sample = GetSample(ch, Channel[ch].PitchCounter >> 12, (Channel[ch].PitchCounter >> 4) & 0xff);
            }
            // handle reset
            if (Reset)
            {
                Channel[ch].AdsrState = 4;
                Channel[ch].Gain = 0;
            }
            // handle envelope/adsr
            bool doingDirectGain = Channel[ch].AdsrState != 4 && Channel[ch].UseGain && Channel[ch].DirectGain;
            ushort rate = Channel[ch].AdsrState == 4 ? (ushort)0 : Channel[ch].AdsrRates[Channel[ch].AdsrState];
            if (Channel[ch].AdsrState != 4 && !doingDirectGain && rate != 0)
            {
                Channel[ch].RateCounter++;
            }
            if (Channel[ch].AdsrState == 4 || (!doingDirectGain && Channel[ch].RateCounter >= rate && rate != 0))
            {
                if (Channel[ch].AdsrState != 4) Channel[ch].RateCounter = 0;
                HandleGain(ch);
            }
            if (doingDirectGain) Channel[ch].Gain = Channel[ch].GainValue;
            // set outputs
            Ram[(ch << 4) | 8] = (byte)(Channel[ch].Gain >> 4);
            sample = (short)((sample * Channel[ch].Gain) >> 11);
            Ram[(ch << 4) | 9] = (byte)(sample >> 7);
            Channel[ch].SampleOut = sample;
        }

        private void HandleGain(int ch)
        {
            switch (Channel[ch].AdsrState)
            {
                case 0: // attack
                {
                    ushort rate = Channel[ch].AdsrRates[Channel[ch].AdsrState];
                    Channel[ch].Gain = (ushort)(Channel[ch].Gain + (rate == 1 ? 1024 : 32));
                    if (Channel[ch].Gain >= 0x7e0) Channel[ch].AdsrState = 1;
                    if (Channel[ch].Gain > 0x7ff) Channel[ch].Gain = 0x7ff;
                    break;
                }
                case 1: // decay
                {
                    Channel[ch].Gain = (ushort)(Channel[ch].Gain - (((Channel[ch].Gain - 1) >> 8) + 1));
                    if (Channel[ch].Gain < Channel[ch].SustainLevel) Channel[ch].AdsrState = 2;
                    break;
                }
                case 2: // sustain
                {
                    Channel[ch].Gain = (ushort)(Channel[ch].Gain - (((Channel[ch].Gain - 1) >> 8) + 1));
                    break;
                }
                case 3: // gain
                {
                    switch (Channel[ch].GainMode)
                    {
                        case 0: // linear decrease
                            Channel[ch].Gain = (ushort)(Channel[ch].Gain - 32);
                            // decreasing below 0 will underflow to above 0x7ff
                            if (Channel[ch].Gain > 0x7ff) Channel[ch].Gain = 0;
                            break;
                        case 1: // exponential decrease
                            Channel[ch].Gain = (ushort)(Channel[ch].Gain - (((Channel[ch].Gain - 1) >> 8) + 1));
                            break;
                        case 2: // linear increase
                            Channel[ch].Gain = (ushort)(Channel[ch].Gain + 32);
                            if (Channel[ch].Gain > 0x7ff) Channel[ch].Gain = 0;
                            break;
                        case 3: // bent increase
                            Channel[ch].Gain = (ushort)(Channel[ch].Gain + (Channel[ch].Gain < 0x600 ? 32 : 8));
                            if (Channel[ch].Gain > 0x7ff) Channel[ch].Gain = 0;
                            break;
                    }
                    break;
                }
                case 4: // release
                {
                    Channel[ch].Gain = (ushort)(Channel[ch].Gain - 8);
                    // decreasing below 0 will underflow to above 0x7ff
                    if (Channel[ch].Gain > 0x7ff) Channel[ch].Gain = 0;
                    break;
                }
            }
        }

        private short GetSample(int ch, int sampleNum, int offset)
        {
            short news = Channel[ch].DecodeBuffer[sampleNum + 3];
            short olds = Channel[ch].DecodeBuffer[sampleNum + 2];
            short olders = Channel[ch].DecodeBuffer[sampleNum + 1];
            short oldests = Channel[ch].DecodeBuffer[sampleNum];
            int outVal = (GaussValues[0xff - offset] * oldests) >> 10;
            outVal += (GaussValues[0x1ff - offset] * olders) >> 10;
            outVal += (GaussValues[0x100 + offset] * olds) >> 10;
            outVal = (short)(outVal & 0xffff); // clip 16-bit
            outVal += (GaussValues[offset] * news) >> 10;
            outVal = Clamp16(outVal);
            return (short)(outVal >> 1);
        }

        private void DecodeBrr(int ch)
        {
            // copy last 3 samples (16-18) to first 3 for interpolation
            Channel[ch].DecodeBuffer[0] = Channel[ch].DecodeBuffer[16];
            Channel[ch].DecodeBuffer[1] = Channel[ch].DecodeBuffer[17];
            Channel[ch].DecodeBuffer[2] = Channel[ch].DecodeBuffer[18];
            // handle flags from previous block
            if (Channel[ch].PreviousFlags == 1 || Channel[ch].PreviousFlags == 3)
            {
                // loop sample
                ushort samplePointer = (ushort)(DirPage + 4 * Channel[ch].Srcn);
                Channel[ch].DecodeOffset = ApuRam[(samplePointer + 2) & 0xffff];
                Channel[ch].DecodeOffset |= (ushort)(ApuRam[(samplePointer + 3) & 0xffff] << 8);
                if (Channel[ch].PreviousFlags == 1)
                {
                    // also release and clear gain
                    Channel[ch].AdsrState = 4;
                    Channel[ch].Gain = 0;
                }
                Ram[(int)DspReg.ENDX] |= (byte)(1 << ch); // set ENDX bit for channel
            }
            byte header = ApuRam[Channel[ch].DecodeOffset++];
            int shift = header >> 4;
            int filter = (header & 0xc) >> 2;
            Channel[ch].PreviousFlags = (byte)(header & 0x3);
            byte curByte = 0;
            int old = Channel[ch].Old;
            int older = Channel[ch].Older;
            for (int i = 0; i < 16; i++)
            {
                int s;
                if ((i & 1) != 0)
                {
                    s = curByte & 0xf;
                }
                else
                {
                    curByte = ApuRam[Channel[ch].DecodeOffset++];
                    s = curByte >> 4;
                }
                if (s > 7) s -= 16;
                if (shift <= 0xc)
                {
                    s = (s << shift) >> 1;
                }
                else
                {
                    s = (s >> 3) << 12;
                }
                switch (filter)
                {
                    case 1: s += old + (-old >> 4); break;
                    case 2: s += 2 * old + ((3 * -old) >> 5) - older + (older >> 4); break;
                    case 3: s += 2 * old + ((13 * -old) >> 6) - older + ((3 * older) >> 4); break;
                }
                s = Clamp16(s);
                s = (short)(((s & 0x7fff) << 1)) >> 1; // clip 15-bit
                older = old;
                old = s;
                Channel[ch].DecodeBuffer[i + 3] = (short)s;
            }
            Channel[ch].Older = (short)older;
            Channel[ch].Old = (short)old;
        }

        private void HandleNoise()
        {
            if (NoiseRate != 0)
            {
                NoiseCounter++;
            }
            if (NoiseCounter >= NoiseRate && NoiseRate != 0)
            {
                int bit = (NoiseSample & 1) ^ ((NoiseSample >> 1) & 1);
                NoiseSample = (short)(((NoiseSample >> 1) & 0x3fff) | (bit << 14));
                NoiseSample = (short)((short)((NoiseSample & 0x7fff) << 1) >> 1);
                NoiseCounter = 0;
            }
        }

        public byte Read(byte adr)
        {
            return Ram[adr];
        }

        public void Write(byte adr, byte val)
        {
            int ch = adr >> 4;
            switch ((DspReg)adr)
            {
                case DspReg.V0VOLL:
                case DspReg.V1VOLL:
                case DspReg.V2VOLL:
                case DspReg.V3VOLL:
                case DspReg.V4VOLL:
                case DspReg.V5VOLL:
                case DspReg.V6VOLL:
                case DspReg.V7VOLL:
                    Channel[ch].VolumeL = (sbyte)val;
                    break;

                case DspReg.V0VOLR:
                case DspReg.V1VOLR:
                case DspReg.V2VOLR:
                case DspReg.V3VOLR:
                case DspReg.V4VOLR:
                case DspReg.V5VOLR:
                case DspReg.V6VOLR:
                case DspReg.V7VOLR:
                    Channel[ch].VolumeR = (sbyte)val;
                    break;

                case DspReg.V0PITCHL:
                case DspReg.V1PL:
                case DspReg.V2PL:
                case DspReg.V3PL:
                case DspReg.V4PL:
                case DspReg.V5PL:
                case DspReg.V6PL:
                case DspReg.V7PL:
                    Channel[ch].Pitch = (ushort)((Channel[ch].Pitch & 0x3f00) | val);
                    break;

                case DspReg.V0PITCHH:
                case DspReg.V1PH:
                case DspReg.V2PH:
                case DspReg.V3PH:
                case DspReg.V4PH:
                case DspReg.V5PH:
                case DspReg.V6PH:
                case DspReg.V7PH:
                    Channel[ch].Pitch = (ushort)(((Channel[ch].Pitch & 0x00ff) | (val << 8)) & 0x3fff);
                    break;

                case DspReg.V0SRCN:
                case DspReg.V1SRCN:
                case DspReg.V2SRCN:
                case DspReg.V3SRCN:
                case DspReg.V4SRCN:
                case DspReg.V5SRCN:
                case DspReg.V6SRCN:
                case DspReg.V7SRCN:
                    Channel[ch].Srcn = val;
                    break;

                case DspReg.V0ADSR1:
                case DspReg.V1ADSR1:
                case DspReg.V2ADSR1:
                case DspReg.V3ADSR1:
                case DspReg.V4ADSR1:
                case DspReg.V5ADSR1:
                case DspReg.V6ADSR1:
                case DspReg.V7ADSR1:
                    Channel[ch].AdsrRates[0] = (ushort)RateValues[(val & 0xf) * 2 + 1];
                    Channel[ch].AdsrRates[1] = (ushort)RateValues[((val & 0x70) >> 4) * 2 + 16];
                    Channel[ch].UseGain = (val & 0x80) == 0;
                    break;

                case DspReg.V0ADSR2:
                case DspReg.V1ADSR2:
                case DspReg.V2ADSR2:
                case DspReg.V3ADSR2:
                case DspReg.V4ADSR2:
                case DspReg.V5ADSR2:
                case DspReg.V6ADSR2:
                case DspReg.V7ADSR2:
                    Channel[ch].AdsrRates[2] = (ushort)RateValues[val & 0x1f];
                    Channel[ch].SustainLevel = (ushort)((((val & 0xe0) >> 5) + 1) * 0x100);
                    break;

                case DspReg.V0GAIN:
                case DspReg.V1GAIN:
                case DspReg.V2GAIN:
                case DspReg.V3GAIN:
                case DspReg.V4GAIN:
                case DspReg.V5GAIN:
                case DspReg.V6GAIN:
                case DspReg.V7GAIN:
                    Channel[ch].DirectGain = (val & 0x80) == 0;
                    if ((val & 0x80) != 0)
                    {
                        Channel[ch].GainMode = (byte)((val & 0x60) >> 5);
                        Channel[ch].AdsrRates[3] = (ushort)RateValues[val & 0x1f];
                    }
                    else
                    {
                        Channel[ch].GainValue = (ushort)((val & 0x7f) * 16);
                    }
                    break;

                case DspReg.MVOLL:
                    MasterVolumeL = (sbyte)val;
                    break;

                case DspReg.MVOLR:
                    MasterVolumeR = (sbyte)val;
                    break;

                case DspReg.EVOLL:
                    EchoVolumeL = (sbyte)val;
                    break;

                case DspReg.EVOLR:
                    EchoVolumeR = (sbyte)val;
                    break;

                case DspReg.KON:
                    for (int c = 0; c < 8; c++)
                    {
                        Channel[c].KeyOn = (val & (1 << c)) != 0;
                        if (Channel[c].KeyOn)
                        {
                            Channel[c].KeyOn = false;
                            // restart current sample
                            Channel[c].PreviousFlags = 0;
                            ushort samplePointer = (ushort)(DirPage + 4 * Channel[c].Srcn);
                            Channel[c].DecodeOffset = ApuRam[samplePointer];
                            Channel[c].DecodeOffset |= (ushort)(ApuRam[(samplePointer + 1) & 0xffff] << 8);
                            Array.Clear(Channel[c].DecodeBuffer, 0, Channel[c].DecodeBuffer.Length);
                            Channel[c].Gain = 0;
                            Channel[c].AdsrState = (byte)(Channel[c].UseGain ? 3 : 0);
                        }
                    }
                    break;

                case DspReg.KOF:
                    for (int c = 0; c < 8; c++)
                    {
                        Channel[c].KeyOff = (val & (1 << c)) != 0;
                        if (Channel[c].KeyOff)
                        {
                            // go to release
                            Channel[c].AdsrState = 4;
                        }
                    }
                    break;

                case DspReg.FLG:
                    Reset = (val & 0x80) != 0;
                    Mute = (val & 0x40) != 0;
                    EchoWrites = (val & 0x20) == 0;
                    NoiseRate = (ushort)RateValues[val & 0x1f];
                    break;

                case DspReg.ENDX:
                    val = 0; // any write clears ENDx
                    break;

                case DspReg.EFB:
                    FeedbackVolume = (sbyte)val;
                    break;

                case DspReg.PMON:
                    for (int i = 0; i < 8; i++)
                    {
                        Channel[i].PitchModulation = (val & (1 << i)) != 0;
                    }
                    break;

                case DspReg.NON:
                    for (int i = 0; i < 8; i++)
                    {
                        Channel[i].UseNoise = (val & (1 << i)) != 0;
                    }
                    break;

                case DspReg.EON:
                    for (int i = 0; i < 8; i++)
                    {
                        Channel[i].EchoEnable = (val & (1 << i)) != 0;
                    }
                    break;

                case DspReg.DIR:
                    DirPage = (ushort)(val << 8);
                    break;

                case DspReg.ESA:
                    EchoBufferAdr = (ushort)(val << 8);
                    break;

                case DspReg.EDL:
                    EchoDelay = (ushort)((val & 0xf) * 512); // 2048-byte steps, stereo sample is 4 bytes
                    if (EchoDelay == 0) EchoDelay = 1;
                    break;

                case DspReg.FIR0:
                case DspReg.FIR1:
                case DspReg.FIR2:
                case DspReg.FIR3:
                case DspReg.FIR4:
                case DspReg.FIR5:
                case DspReg.FIR6:
                case DspReg.FIR7:
                    FirValues[ch] = (sbyte)val;
                    break;
            }
            Ram[adr] = val;
        }

        public void GetSamples(short[] sampleData, int samplesPerFrame, int numChannels)
        {
            // resample from 534 samples per frame to wanted value
            float adder = 534.0f / samplesPerFrame;
            float location = 0.0f;

            if (numChannels == 1)
            {
                for (int i = 0; i < samplesPerFrame; i++)
                {
                    int sampleL = SampleBuffer[((int)location) * 2];
                    int sampleR = SampleBuffer[((int)location) * 2 + 1];
                    sampleData[i] = (short)((sampleL + sampleR) >> 1);
                    location += adder;
                }
            }
            else
            {
                for (int i = 0; i < samplesPerFrame; i++)
                {
                    int sampleL = SampleBuffer[((int)location) * 2];
                    int sampleR = SampleBuffer[((int)location) * 2 + 1];
                    sampleData[i * 2] = (short)sampleL;
                    sampleData[i * 2 + 1] = (short)sampleR;
                    location += adder;
                }
            }
            SampleOffset = 0;
        }



        // dsp_saveload dumps the C struct from &dsp->ram to its end as raw memory (MSVC x64 layout, padding
        // included): ram[0x80], 8 x 86-byte DspChannel, then the globals; 3024 bytes.
        private const int kSaveSize = 3024;

        public void SaveLoad(BinaryWriter writer)
        {
            byte[] b = new byte[kSaveSize];
            Array.Copy(Ram, 0, b, 0, 0x80);
            for (int i = 0; i < 8; i++)
            {
                var c = Channel[i]; int o = 128 + i * 86;
                BitConverter.TryWriteBytes(b.AsSpan(o + 0), c.Pitch);
                BitConverter.TryWriteBytes(b.AsSpan(o + 2), c.PitchCounter);
                b[o + 4] = c.PitchModulation ? (byte)1 : (byte)0;
                for (int j = 0; j < 19; j++) BitConverter.TryWriteBytes(b.AsSpan(o + 6 + j * 2), c.DecodeBuffer[j]);
                b[o + 44] = (byte)c.Srcn;
                BitConverter.TryWriteBytes(b.AsSpan(o + 46), c.DecodeOffset);
                b[o + 48] = (byte)c.PreviousFlags;
                BitConverter.TryWriteBytes(b.AsSpan(o + 50), c.Old);
                BitConverter.TryWriteBytes(b.AsSpan(o + 52), c.Older);
                b[o + 54] = c.UseNoise ? (byte)1 : (byte)0;
                for (int j = 0; j < 4; j++) BitConverter.TryWriteBytes(b.AsSpan(o + 56 + j * 2), c.AdsrRates[j]);
                BitConverter.TryWriteBytes(b.AsSpan(o + 64), c.RateCounter);
                b[o + 66] = (byte)c.AdsrState;
                BitConverter.TryWriteBytes(b.AsSpan(o + 68), c.SustainLevel);
                b[o + 70] = c.UseGain ? (byte)1 : (byte)0;
                b[o + 71] = (byte)c.GainMode;
                b[o + 72] = c.DirectGain ? (byte)1 : (byte)0;
                BitConverter.TryWriteBytes(b.AsSpan(o + 74), c.GainValue);
                BitConverter.TryWriteBytes(b.AsSpan(o + 76), c.Gain);
                b[o + 78] = c.KeyOn ? (byte)1 : (byte)0;
                b[o + 79] = c.KeyOff ? (byte)1 : (byte)0;
                BitConverter.TryWriteBytes(b.AsSpan(o + 80), c.SampleOut);
                b[o + 82] = (byte)c.VolumeL;
                b[o + 83] = (byte)c.VolumeR;
                b[o + 84] = c.EchoEnable ? (byte)1 : (byte)0;
            }
            BitConverter.TryWriteBytes(b.AsSpan(816), DirPage);
            b[818] = EvenCycle ? (byte)1 : (byte)0;
            b[819] = Mute ? (byte)1 : (byte)0;
            b[820] = Reset ? (byte)1 : (byte)0;
            b[821] = (byte)MasterVolumeL;
            b[822] = (byte)MasterVolumeR;
            BitConverter.TryWriteBytes(b.AsSpan(824), NoiseSample);
            BitConverter.TryWriteBytes(b.AsSpan(826), NoiseRate);
            BitConverter.TryWriteBytes(b.AsSpan(828), NoiseCounter);
            b[830] = EchoWrites ? (byte)1 : (byte)0;
            b[831] = (byte)EchoVolumeL;
            b[832] = (byte)EchoVolumeR;
            b[833] = (byte)FeedbackVolume;
            BitConverter.TryWriteBytes(b.AsSpan(834), EchoBufferAdr);
            BitConverter.TryWriteBytes(b.AsSpan(836), EchoDelay);
            BitConverter.TryWriteBytes(b.AsSpan(838), EchoRemain);
            BitConverter.TryWriteBytes(b.AsSpan(840), EchoBufferIndex);
            b[842] = (byte)FirBufferIndex;
            for (int j = 0; j < 8; j++) b[843 + j] = (byte)FirValues[j];
            for (int j = 0; j < 8; j++) BitConverter.TryWriteBytes(b.AsSpan(852 + j * 2), FirBufferL[j]);
            for (int j = 0; j < 8; j++) BitConverter.TryWriteBytes(b.AsSpan(868 + j * 2), FirBufferR[j]);
            for (int j = 0; j < 1068; j++) BitConverter.TryWriteBytes(b.AsSpan(884 + j * 2), SampleBuffer[j]);
            BitConverter.TryWriteBytes(b.AsSpan(3020), SampleOffset);
            writer.Write(b);
        }

        public void SaveLoad(BinaryReader reader)
        {
            byte[] b = reader.ReadBytes(kSaveSize);
            Array.Copy(b, 0, Ram, 0, 0x80);
            for (int i = 0; i < 8; i++)
            {
                var c = Channel[i]; int o = 128 + i * 86;
                c.Pitch = BitConverter.ToUInt16(b, o + 0);
                c.PitchCounter = BitConverter.ToUInt16(b, o + 2);
                c.PitchModulation = b[o + 4] != 0;
                for (int j = 0; j < 19; j++) c.DecodeBuffer[j] = BitConverter.ToInt16(b, o + 6 + j * 2);
                c.Srcn = b[o + 44];
                c.DecodeOffset = BitConverter.ToUInt16(b, o + 46);
                c.PreviousFlags = b[o + 48];
                c.Old = BitConverter.ToInt16(b, o + 50);
                c.Older = BitConverter.ToInt16(b, o + 52);
                c.UseNoise = b[o + 54] != 0;
                for (int j = 0; j < 4; j++) c.AdsrRates[j] = BitConverter.ToUInt16(b, o + 56 + j * 2);
                c.RateCounter = BitConverter.ToUInt16(b, o + 64);
                c.AdsrState = b[o + 66];
                c.SustainLevel = BitConverter.ToUInt16(b, o + 68);
                c.UseGain = b[o + 70] != 0;
                c.GainMode = b[o + 71];
                c.DirectGain = b[o + 72] != 0;
                c.GainValue = BitConverter.ToUInt16(b, o + 74);
                c.Gain = BitConverter.ToUInt16(b, o + 76);
                c.KeyOn = b[o + 78] != 0;
                c.KeyOff = b[o + 79] != 0;
                c.SampleOut = BitConverter.ToInt16(b, o + 80);
                c.VolumeL = (sbyte)b[o + 82];
                c.VolumeR = (sbyte)b[o + 83];
                c.EchoEnable = b[o + 84] != 0;
            }
            DirPage = BitConverter.ToUInt16(b, 816);
            EvenCycle = b[818] != 0;
            Mute = b[819] != 0;
            Reset = b[820] != 0;
            MasterVolumeL = (sbyte)b[821];
            MasterVolumeR = (sbyte)b[822];
            NoiseSample = BitConverter.ToInt16(b, 824);
            NoiseRate = BitConverter.ToUInt16(b, 826);
            NoiseCounter = BitConverter.ToUInt16(b, 828);
            EchoWrites = b[830] != 0;
            EchoVolumeL = (sbyte)b[831];
            EchoVolumeR = (sbyte)b[832];
            FeedbackVolume = (sbyte)b[833];
            EchoBufferAdr = BitConverter.ToUInt16(b, 834);
            EchoDelay = BitConverter.ToUInt16(b, 836);
            EchoRemain = BitConverter.ToUInt16(b, 838);
            EchoBufferIndex = BitConverter.ToUInt16(b, 840);
            FirBufferIndex = b[842];
            for (int j = 0; j < 8; j++) FirValues[j] = (sbyte)b[843 + j * 1];
            for (int j = 0; j < 8; j++) FirBufferL[j] = BitConverter.ToInt16(b, 852 + j * 2);
            for (int j = 0; j < 8; j++) FirBufferR[j] = BitConverter.ToInt16(b, 868 + j * 2);
            for (int j = 0; j < 1068; j++) SampleBuffer[j] = BitConverter.ToInt16(b, 884 + j * 2);
            SampleOffset = BitConverter.ToUInt16(b, 3020);
        }

        public void LoadState(BinaryReader reader)
        {
            SaveLoad(reader);
        }

        private static int Clamp16(int val)
        {
            return val < -0x8000 ? -0x8000 : (val > 0x7fff ? 0x7fff : val);
        }
    }
}
