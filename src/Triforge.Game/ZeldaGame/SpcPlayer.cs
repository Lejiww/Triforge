using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Triforge.Snes;

namespace Triforge.ZeldaGame
{
    public class Channel
    {
        public ushort PatternOrderPtrForChan;
        public byte NoteTicksLeft;
        public byte NoteKeyoffTicksLeft;
        public byte SubroutineNumLoops;
        public byte VolumeFadeTicks;
        public byte PanNumTicks;
        public byte PitchSlideLength;
        public byte PitchSlideDelayLeft;
        public byte VibratoHoldCount;
        public byte VibDepth;
        public byte TremoloHoldCount;
        public byte TremoloDepth;
        public byte VibratoChangeCount;
        public byte NoteLength;
        public byte NoteGateOffFixedpt;
        public byte ChannelVolumeMaster;
        public byte InstrumentId;
        public ushort InstrumentPitchBase;
        public ushort SavedPatternPtr;
        public ushort PatternStartPtr;
        public byte PitchEnvelopeNumTicks;
        public byte PitchEnvelopeDelay;
        public byte PitchEnvelopeDirection;
        public byte PitchEnvelopeSlideValue;
        public byte VibratoCount;
        public byte VibratoRate;
        public byte VibratoDelayTicks;
        public byte VibratoFadeNumTicks;
        public byte VibratoFadeAddPerTick;
        public byte VibratoDepthTarget;
        public byte TremoloCount;
        public byte TremoloRate;
        public byte TremoloDelayTicks;
        public byte ChannelTransposition;
        public ushort ChannelVolume;
        public ushort VolumeFadeAddPerTick;
        public byte VolumeFadeTarget;
        public byte FinalVolume;
        public ushort PanValue;
        public ushort PanAddPerTick;
        public byte PanTargetValue;
        public byte PanFlagWithPhaseInvert;
        public ushort Pitch;
        public ushort PitchAddPerTick;
        public byte PitchTarget;
        public byte FineTune;
        public ushort SfxSoundPtr;
        public byte SfxWhichSound;
        public byte SfxArrCountdown;
        public byte SfxNoteLengthLeft;
        public byte SfxNoteLength;
        public byte SfxPan;
        public byte Index;
    }

    // Memory mapping entries for serialization between Channel fields and SPC RAM
    internal struct MemMap
    {
        public int FieldOffset; // index into the accessor table
        public ushort OrgOff;

        public MemMap(int fieldOffset, ushort orgOff)
        {
            FieldOffset = fieldOffset;
            OrgOff = orgOff;
        }
    }

    internal struct MemMapSized
    {
        public int FieldOffset;
        public ushort OrgOff;
        public ushort Size;

        public MemMapSized(int fieldOffset, ushort orgOff, ushort size)
        {
            FieldOffset = fieldOffset;
            OrgOff = orgOff;
            Size = size;
        }
    }

    public class SpcPlayer
    {
        public Snes.DspRegWriteHistory RegWriteHistory;
        public byte TimerCycles;
        public Dsp Dsp;
        public byte[] NewValueFromSnes = new byte[4];
        public byte[] PortToSnes = new byte[4];
        public byte[] LastValueFromSnes = new byte[4];
        public byte CounterSf0c;
        public ushort AlwaysZero;
        public ushort TempAccum;
        public byte Ttt;
        public byte DidAffectVolumePitchFlag;
        public ushort Addr0;
        public ushort Addr1;
        public ushort LfsrValue;
        public byte IsChanOn;
        public byte FastForward;
        public byte SfxStartArgPan;
        public ushort SfxSoundPtrCur;
        public ushort MusicPtrToplevel;
        public byte BlockCount;
        public byte SfxTimerAccum;
        public byte Chn;
        public byte KeyOn;
        public byte KeyOff;
        public byte CurChanBit;
        public byte RegFLG;
        public byte RegNON;
        public byte RegEON;
        public byte RegPMON;
        public byte EchoStoredTime;
        public byte EchoParameterEDL;
        public byte RegEFB;
        public byte GlobalTransposition;
        public byte MainTempoAccum;
        public ushort Tempo;
        public byte TempoFadeNumTicks;
        public byte TempoFadeFinal;
        public ushort TempoFadeAdd;
        public ushort MasterVolume;
        public byte MasterVolumeFadeTicks;
        public byte MasterVolumeFadeTarget;
        public ushort MasterVolumeFadeAddPerTick;
        public byte VolDirty;
        public byte PercussionBaseId;
        public ushort EchoVolumeLeft;
        public ushort EchoVolumeRight;
        public ushort EchoVolumeFadeAddLeft;
        public ushort EchoVolumeFadeAddRight;
        public byte EchoVolumeFadeTicks;
        public byte EchoVolumeFadeTargetLeft;
        public byte EchoVolumeFadeTargetRight;
        public byte SfxChannelIndex;
        public byte CurrentBit;
        public byte DspRegisterIndex;
        public byte EchoChannels;
        public byte Byte3C4;
        public byte Byte3C5;
        public byte EchoFractIncr;
        public byte SfxChannelIndex2;
        public byte SfxChannelBit;
        public byte PauseMusicCtr;
        public byte Port2Active;
        public byte Port2CurrentBit;
        public byte Port3Active;
        public byte Port3CurrentBit;
        public byte Port1Active;
        public byte Port1CurrentBit;
        public byte Byte3E1;
        public byte SfxPlayEchoFlag;
        public byte SfxChannelsEchoMask2;
        public byte Port1Counter;
        public byte Channel67Volume;
        public byte CutkAlwaysZero;
        public byte LastWrittenEdl;
        public byte[] InputPorts = new byte[4];
        public Channel[] Channels = new Channel[8];
        public byte[] Ram = new byte[65536];

        public SpcPlayer()
        {
            for (int i = 0; i < 8; i++)
            {
                Channels[i] = new Channel();
                Channels[i].Index = (byte)i;
            }
            Dsp = new Dsp(Ram);
        }

        // DSP register constants
        private const byte V0VOLL = 0x00;
        private const byte V0VOLR = 0x01;
        private const byte V0PITCHL = 0x02;
        private const byte V0PITCHH = 0x03;
        private const byte V0SRCN = 0x04;
        private const byte V0ADSR1 = 0x05;
        private const byte V0ADSR2 = 0x06;
        private const byte V0GAIN = 0x07;
        private const byte MVOLL = 0x0C;
        private const byte EFB = 0x0D;
        private const byte FIR0 = 0x0F;
        private const byte MVOLR = 0x1C;
        private const byte EVOLL = 0x2C;
        private const byte PMON = 0x2D;
        private const byte EVOLR = 0x3C;
        private const byte NON = 0x3D;
        private const byte KON = 0x4C;
        private const byte EON = 0x4D;
        private const byte KOF = 0x5C;
        private const byte DIR = 0x5D;
        private const byte FLG = 0x6C;
        private const byte ESA = 0x6D;
        private const byte EDL = 0x7D;

        // V6/V7 specific registers
        private const byte V6VOLL = 0x60;
        private const byte V6VOLR = 0x61;
        private const byte V7VOLL = 0x70;
        private const byte V7VOLR = 0x71;

        private static readonly byte[] kEffectByteLength = { 1, 1, 2, 3, 0, 1, 2, 1, 2, 1, 1, 3, 0, 1, 2, 3, 1, 3, 3, 0, 1, 3, 0, 3, 3, 3, 1 };

        private static readonly byte[] kVolumeTable = { 0, 1, 3, 7, 13, 21, 30, 41, 52, 66, 81, 94, 103, 110, 115, 119, 122, 124, 125, 126, 127, 127 };

        private static readonly ushort[] kBaseNoteFreqs = { 2143, 2270, 2405, 2548, 2700, 2860, 3030, 3211, 3402, 3604, 3818, 4045, 4286 };

        private static readonly byte[] kNoteVol = { 25, 50, 76, 101, 114, 127, 140, 152, 165, 178, 191, 203, 216, 229, 242, 252 };
        private static readonly byte[] kNoteGateOffPct = { 50, 101, 127, 152, 178, 203, 229, 252 };

        private static readonly sbyte[] kEchoFirParameters = {
            127, 0, 0, 0, 0, 0, 0, 0,
            88, -65, -37, -16, -2, 7, 12, 12,
            12, 33, 43, 43, 19, -2, -13, -7,
            52, 51, 0, -39, -27, 1, -4, -21,
        };

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte HiByte(ushort val) => (byte)(val >> 8);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ushort SetHiByte(ushort val, byte hi) => (ushort)((hi << 8) | (val & 0xFF));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool Sign8(int val) => (val & 0x80) != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ushort ReadWord(byte[] ram, int offset)
        {
            offset &= 0xffff; // wrap to 64KB SPC RAM
            return (ushort)(ram[offset] | (ram[(offset + 1) & 0xffff] << 8));
        }

        public static SpcPlayer SpcPlayer_Create()
        {
            var p = new SpcPlayer();
            p.Dsp = new Dsp(p.Ram);
            p.RegWriteHistory = null;
            return p;
        }

        /// <summary>
        /// Convenience method used by the game code to write to APU input ports.
        /// </summary>
        public void ApuWrite(int port, byte val)
        {
            InputPorts[port & 3] = val;
        }

        /// <summary>
        /// Convenience method used by the game code to read APU output ports.
        /// </summary>
        public byte ApuRead(int port)
        {
            return PortToSnes[port & 3];
        }

        /// <summary>
        /// Generate audio samples and write them to the output buffer.
        /// This calls GenerateSamples() internally and then copies from the DSP.
        /// </summary>
        public void GenerateSamples(short[] sampleData, int samplesPerFrame, int numChannels)
        {
            SpcPlayer_GenerateSamples();
            Dsp.GetSamples(sampleData, samplesPerFrame, numChannels);
        }

        private void Dsp_Write(byte reg, byte value)
        {
            if (RegWriteHistory != null)
            {
                if (RegWriteHistory.Count < 256)
                {
                    RegWriteHistory.Addr[RegWriteHistory.Count] = reg;
                    RegWriteHistory.Val[RegWriteHistory.Count] = value;
                    RegWriteHistory.Count++;
                }
            }
            if (Dsp != null)
                Dsp.Write(reg, value);
        }

        private static ushort SpcDivHelper(int a, byte b)
        {
            int orgA = a;
            if ((a & 0x100) != 0)
                a = -a;
            int q = b != 0 ? (a & 0xff) / b : 0xff;
            int r = b != 0 ? (a & 0xff) % b : (a & 0xff);
            int t = (q << 8) + (b != 0 ? (((r << 8) / b) & 0xff) : 0xff);
            return (ushort)((orgA & 0x100) != 0 ? -t : t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Not_Implemented()
        {
            // assert(0) is compiled out in the reference build (NDEBUG)
            System.Console.Write("Not Implemented\n");
        }

        private static void Chan_DoAnyFade(ref ushort p, ushort add, byte target, bool cont)
        {
            if (!cont)
                p = (ushort)(target << 8);
            else
                p += add;
        }

        private void SetupEchoParameter_EDL(byte a)
        {
            EchoParameterEDL = a;
            if (a != LastWrittenEdl)
            {
                a = (byte)((LastWrittenEdl & 0xf) ^ 0xff);
                if ((EchoStoredTime & 0x80) != 0)
                    a += EchoStoredTime;
                EchoStoredTime = a;

                Dsp_Write(EON, 0);
                Dsp_Write(EFB, 0);
                Dsp_Write(EVOLR, 0);
                Dsp_Write(EVOLL, 0);
                Dsp_Write(FLG, (byte)(RegFLG | 0x20));

                LastWrittenEdl = EchoParameterEDL;
                Dsp_Write(EDL, EchoParameterEDL);
            }
            Dsp_Write(ESA, (byte)((EchoParameterEDL * 8 ^ 0xff) + 0xd1));
        }

        private void WriteVolumeToDsp(Channel c, ushort volume)
        {
            if ((IsChanOn & CurChanBit) != 0)
                return;
            for (int i = 0; i < 2; i++)
            {
                int j = volume >> 8;
                byte t;
                if (j >= 21)
                {
                    t = (byte)(Ram[j + 0x1178] + ((Ram[j + 0x1179] - Ram[j + 0x1178]) * (byte)volume >> 8));
                }
                else
                {
                    t = (byte)(kVolumeTable[j] + ((kVolumeTable[j + 1] - kVolumeTable[j]) * (byte)volume >> 8));
                }
                t = (byte)(t * c.FinalVolume >> 8);
                if (((c.PanFlagWithPhaseInvert << i) & 0x80) != 0)
                    t = (byte)(-(sbyte)t);
                Dsp_Write((byte)(V0VOLL + i + c.Index * 16), t);
                volume = (ushort)(0x1400 - volume);
            }
        }

        private void WritePitch(Channel c, ushort pitch)
        {
            if ((pitch >> 8) >= 0x34)
            {
                pitch = (ushort)(pitch + (pitch >> 8) - 0x34);
            }
            else if ((pitch >> 8) < 0x13)
            {
                pitch = (ushort)(pitch + (byte)(((pitch >> 8) - 0x13) * 2) - 256);
            }

            byte pp = (byte)((pitch >> 8) & 0x7f);
            byte q = (byte)(pp / 12);
            byte r = (byte)(pp % 12);
            ushort t = (ushort)(kBaseNoteFreqs[r] + ((byte)(kBaseNoteFreqs[r + 1] - kBaseNoteFreqs[r]) * (byte)pitch >> 8));
            t *= 2;
            while (q != 6)
            {
                t >>= 1;
                q++;
            }

            t = (ushort)(c.InstrumentPitchBase * t >> 8);
            if ((CurChanBit & IsChanOn) == 0)
            {
                byte reg = (byte)(c.Index * 16);
                Dsp_Write((byte)(reg + V0PITCHL), (byte)(t & 0xff));
                Dsp_Write((byte)(reg + V0PITCHH), (byte)(t >> 8));
            }
        }

        private void Music_ResetChan()
        {
            int ci = 7;
            CurChanBit = 0x80;
            do
            {
                Channel c = Channels[ci];
                c.ChannelVolume = SetHiByte(c.ChannelVolume, 0xff);
                c.PanFlagWithPhaseInvert = 10;
                c.PanValue = (ushort)(10 << 8);
                c.InstrumentId = 0;
                c.FineTune = 0;
                c.ChannelTransposition = 0;
                c.PitchEnvelopeNumTicks = 0;
                c.VibDepth = 0;
                c.TremoloDepth = 0;
            } while (--ci >= -1 && (CurChanBit >>= 1) != 0); // C: while (c--, p->cur_chan_bit >>= 1)
            MasterVolumeFadeTicks = 0;
            EchoVolumeFadeTicks = 0;
            TempoFadeNumTicks = 0;
            GlobalTransposition = 0;
            BlockCount = 0;
            PercussionBaseId = 0;
            MasterVolume = SetHiByte(MasterVolume, 0xc0);
            Tempo = SetHiByte(Tempo, 0x20);
        }

        private void Channel_SetInstrument(Channel c, byte instrument)
        {
            c.InstrumentId = instrument;
            byte instIdx = instrument;
            if ((instrument & 0x80) != 0)
                instIdx = (byte)(instrument + 54 + PercussionBaseId);
            int ipBase = instIdx * 6 + 0x3d00;
            if ((IsChanOn & CurChanBit) != 0)
                return;
            byte reg = (byte)(c.Index * 16);
            if ((Ram[ipBase] & 0x80) != 0)
            {
                RegFLG = (byte)((RegFLG & 0x20) | (Ram[ipBase] & 0x1f));
                RegNON |= CurChanBit;
                Dsp_Write((byte)(reg + V0SRCN), 0);
            }
            else
            {
                Dsp_Write((byte)(reg + V0SRCN), Ram[ipBase]);
            }
            Dsp_Write((byte)(reg + V0ADSR1), Ram[ipBase + 1]);
            Dsp_Write((byte)(reg + V0ADSR2), Ram[ipBase + 2]);
            Dsp_Write((byte)(reg + V0GAIN), Ram[ipBase + 3]);
            c.InstrumentPitchBase = (ushort)(Ram[ipBase + 4] << 8 | Ram[ipBase + 5]);
        }

        private void ComputePitchAdd(Channel c, byte pitch)
        {
            c.PitchTarget = (byte)(pitch & 0x7f);
            c.PitchAddPerTick = SpcDivHelper(c.PitchTarget - (c.Pitch >> 8), c.PitchSlideLength);
        }

        private void PitchSlideToNote_Check(Channel c)
        {
            if (c.PitchSlideLength != 0 || Ram[c.PatternOrderPtrForChan] != 0xf9)
                return;

            if ((CurChanBit & IsChanOn) != 0)
            {
                c.PatternOrderPtrForChan += 4;
                return;
            }
            c.PatternOrderPtrForChan++;
            c.PitchSlideDelayLeft = Ram[c.PatternOrderPtrForChan++];
            c.PitchSlideLength = Ram[c.PatternOrderPtrForChan++];
            ComputePitchAdd(c, (byte)(Ram[c.PatternOrderPtrForChan++] + GlobalTransposition + c.ChannelTransposition));
        }

        private void HandleEffect(Channel c, byte effect)
        {
            int idx = effect - 0xe0;
            if (idx < 0 || idx >= kEffectByteLength.Length)
                return; // Out-of-range effect byte; ignore like C does via UB
            byte arg = kEffectByteLength[idx] != 0 ? Ram[c.PatternOrderPtrForChan++] : (byte)0;

            switch (effect)
            {
                case 0xe0:
                    Channel_SetInstrument(c, arg);
                    break;
                case 0xe1:
                    c.PanFlagWithPhaseInvert = arg;
                    c.PanValue = (ushort)((arg & 0x1f) << 8);
                    break;
                case 0xe2:
                    c.PanNumTicks = arg;
                    c.PanTargetValue = Ram[c.PatternOrderPtrForChan++];
                    c.PanAddPerTick = SpcDivHelper(c.PanTargetValue - (c.PanValue >> 8), arg);
                    break;
                case 0xe3: // vibrato on
                    c.VibratoDelayTicks = arg;
                    c.VibratoRate = Ram[c.PatternOrderPtrForChan++];
                    c.VibratoDepthTarget = c.VibDepth = Ram[c.PatternOrderPtrForChan++];
                    c.VibratoFadeNumTicks = 0;
                    break;
                case 0xe4: // vibrato off
                    c.VibratoDepthTarget = c.VibDepth = 0;
                    c.VibratoFadeNumTicks = 0;
                    break;
                case 0xe5:
                    if (PauseMusicCtr == 0 && Byte3E1 == 0)
                        MasterVolume = (ushort)(arg << 8);
                    break;
                case 0xe6:
                    MasterVolumeFadeTicks = arg;
                    MasterVolumeFadeTarget = Ram[c.PatternOrderPtrForChan++];
                    MasterVolumeFadeAddPerTick = SpcDivHelper(MasterVolumeFadeTarget - (MasterVolume >> 8), arg);
                    break;
                case 0xe7:
                    Tempo = (ushort)(arg << 8);
                    break;
                case 0xe8:
                    TempoFadeNumTicks = arg;
                    TempoFadeFinal = Ram[c.PatternOrderPtrForChan++];
                    TempoFadeAdd = SpcDivHelper(TempoFadeFinal - (Tempo >> 8), arg);
                    break;
                case 0xe9:
                    GlobalTransposition = arg;
                    break;
                case 0xea:
                    c.ChannelTransposition = arg;
                    break;
                case 0xeb:
                    c.TremoloDelayTicks = arg;
                    c.TremoloRate = Ram[c.PatternOrderPtrForChan++];
                    c.TremoloDepth = Ram[c.PatternOrderPtrForChan++];
                    break;
                case 0xec:
                    c.TremoloDepth = 0;
                    break;
                case 0xed:
                    c.ChannelVolume = (ushort)(arg << 8);
                    break;
                case 0xee:
                    c.VolumeFadeTicks = arg;
                    c.VolumeFadeTarget = Ram[c.PatternOrderPtrForChan++];
                    c.VolumeFadeAddPerTick = SpcDivHelper(c.VolumeFadeTarget - (c.ChannelVolume >> 8), arg);
                    break;
                case 0xef:
                    c.PatternStartPtr = (ushort)(Ram[c.PatternOrderPtrForChan++] << 8 | arg);
                    c.SubroutineNumLoops = Ram[c.PatternOrderPtrForChan++];
                    c.SavedPatternPtr = c.PatternOrderPtrForChan;
                    c.PatternOrderPtrForChan = c.PatternStartPtr;
                    break;
                case 0xf0:
                    c.VibratoFadeNumTicks = arg;
                    c.VibratoFadeAddPerTick = arg != 0 ? (byte)(c.VibDepth / arg) : (byte)0xff;
                    break;
                case 0xf4:
                    c.FineTune = arg;
                    break;
                case 0xf5:
                    RegEON = EchoChannels = arg;
                    EchoVolumeLeft = (ushort)(Ram[c.PatternOrderPtrForChan++] << 8);
                    EchoVolumeRight = (ushort)(Ram[c.PatternOrderPtrForChan++] << 8);
                    RegFLG &= unchecked((byte)~0x20);
                    break;
                case 0xf6: // echo off
                    EchoVolumeLeft = 0;
                    EchoVolumeRight = 0;
                    RegFLG |= 0x20;
                    break;
                case 0xf7:
                {
                    SetupEchoParameter_EDL(arg);
                    RegEFB = Ram[c.PatternOrderPtrForChan++];
                    int firIdx = Ram[c.PatternOrderPtrForChan++] * 8;
                    for (int i = 0; i < 8; i++)
                        Dsp_Write((byte)(FIR0 + i * 16), (byte)kEchoFirParameters[firIdx + i]);
                    break;
                }
                case 0xf8:
                    EchoVolumeFadeTicks = arg;
                    EchoVolumeFadeTargetLeft = Ram[c.PatternOrderPtrForChan++];
                    EchoVolumeFadeTargetRight = Ram[c.PatternOrderPtrForChan++];
                    EchoVolumeFadeAddLeft = SpcDivHelper(EchoVolumeFadeTargetLeft - (EchoVolumeLeft >> 8), arg);
                    EchoVolumeFadeAddRight = SpcDivHelper(EchoVolumeFadeTargetRight - (EchoVolumeRight >> 8), arg);
                    break;
                case 0xf9:
                    c.PitchSlideDelayLeft = arg;
                    c.PitchSlideLength = Ram[c.PatternOrderPtrForChan++];
                    ComputePitchAdd(c, (byte)(Ram[c.PatternOrderPtrForChan++] + GlobalTransposition + c.ChannelTransposition));
                    break;
                case 0xfa:
                    PercussionBaseId = arg;
                    break;
                default:
                    Not_Implemented();
                    break;
            }
        }

        private bool WantWriteKof(Channel c)
        {
            int loops = c.SubroutineNumLoops;
            int ptr = c.PatternOrderPtrForChan;

            for (;;)
            {
                byte cmd = Ram[ptr++];
                if (cmd == 0)
                {
                    if (loops == 0)
                        return true;
                    ptr = (--loops == 0) ? c.SavedPatternPtr : c.PatternStartPtr;
                }
                else
                {
                    while ((cmd & 0x80) == 0)
                        cmd = Ram[ptr++];
                    if (cmd == 0xc8)
                        return false;
                    if (cmd == 0xef)
                    {
                        ptr = Ram[ptr] | (Ram[ptr + 1] << 8);
                    }
                    else if (cmd >= 0xe0)
                    {
                        // cmd 0xfb..0xff reads past kEffectByteLength in the C; the reference DLL has 0 bytes there.
                        ptr += cmd - 0xe0 < kEffectByteLength.Length ? kEffectByteLength[cmd - 0xe0] : 0;
                    }
                    else
                    {
                        return true;
                    }
                }
            }
        }

        private void CalcVibratoAddPitch(Channel c, ushort pitch, byte value)
        {
            int t = value << 2;
            t ^= ((t & 0x100) != 0) ? 0xff : 0;
            int r;
            if (c.VibDepth >= 0xf1)
                r = (byte)t * (c.VibDepth & 0xf);
            else
                r = (byte)t * c.VibDepth >> 8;
            WritePitch(c, (ushort)(pitch + ((value & 0x80) != 0 ? -r : r)));
        }

        private void HandleTremolo(Channel c)
        {
            Not_Implemented();
        }

        private void HandlePanAndSweep(Channel c)
        {
            DidAffectVolumePitchFlag = 0;
            if (c.TremoloDepth != 0)
            {
                c.TremoloHoldCount = c.TremoloDelayTicks;
                HandleTremolo(c);
            }

            ushort volume = c.PanValue;

            if (c.PanNumTicks != 0)
            {
                DidAffectVolumePitchFlag = 0x80;
                volume = (ushort)(volume + MainTempoAccum * (short)c.PanAddPerTick / 256);
            }

            if (DidAffectVolumePitchFlag != 0)
                WriteVolumeToDsp(c, volume);

            DidAffectVolumePitchFlag = 0;
            ushort pitch = c.Pitch;
            if (c.PitchSlideLength != 0 && c.PitchSlideDelayLeft == 0)
            {
                DidAffectVolumePitchFlag |= 0x80;
                pitch = (ushort)(pitch + MainTempoAccum * (short)c.PitchAddPerTick / 256);
            }

            if (c.VibDepth != 0 && c.VibratoDelayTicks == c.VibratoHoldCount)
            {
                CalcVibratoAddPitch(c, pitch, (byte)((MainTempoAccum * c.VibratoRate >> 8) + c.VibratoCount));
                return;
            }

            if (DidAffectVolumePitchFlag != 0)
                WritePitch(c, pitch);
        }

        private void HandleNoteTick(Channel c)
        {
            if (c.NoteKeyoffTicksLeft != 0 && (--c.NoteKeyoffTicksLeft == 0 || c.NoteTicksLeft == 2))
            {
                if (WantWriteKof(c) && (CurChanBit & IsChanOn) == 0)
                    Dsp_Write(KOF, CurChanBit);
            }

            DidAffectVolumePitchFlag = 0;
            if (c.PitchSlideLength != 0)
            {
                if (c.PitchSlideDelayLeft != 0)
                {
                    c.PitchSlideDelayLeft--;
                }
                else if ((IsChanOn & CurChanBit) == 0)
                {
                    DidAffectVolumePitchFlag = 0x80;
                    Chan_DoAnyFade(ref c.Pitch, c.PitchAddPerTick, c.PitchTarget, --c.PitchSlideLength != 0);
                }
            }

            ushort pitch = c.Pitch;

            if (c.VibDepth != 0)
            {
                if (c.VibratoDelayTicks == c.VibratoHoldCount)
                {
                    if (c.VibratoChangeCount == c.VibratoFadeNumTicks)
                    {
                        c.VibDepth = c.VibratoDepthTarget;
                    }
                    else
                    {
                        c.VibDepth = (byte)((c.VibratoChangeCount++ == 0 ? 0 : c.VibDepth) + c.VibratoFadeAddPerTick);
                    }
                    c.VibratoCount += c.VibratoRate;
                    CalcVibratoAddPitch(c, pitch, c.VibratoCount);
                    return;
                }
                c.VibratoHoldCount++;
            }

            if (DidAffectVolumePitchFlag != 0)
                WritePitch(c, pitch);
        }

        private void CalcFinalVolume(Channel c, byte vol)
        {
            int t = (MasterVolume >> 8) * vol >> 8;
            t = t * c.ChannelVolumeMaster >> 8;
            t = t * (c.ChannelVolume >> 8) >> 8;
            c.FinalVolume = (byte)(t * t >> 8);
        }

        private void CalcTremolo(Channel c)
        {
            Not_Implemented();
        }

        private void Chan_HandleTick(Channel c)
        {
            if (c.VolumeFadeTicks != 0)
            {
                c.VolumeFadeTicks--;
                VolDirty |= CurChanBit;
                Chan_DoAnyFade(ref c.ChannelVolume, c.VolumeFadeAddPerTick, c.VolumeFadeTarget, true);
            }
            if (c.TremoloDepth != 0)
            {
                if (c.TremoloDelayTicks == c.TremoloHoldCount)
                {
                    VolDirty |= CurChanBit;
                    if ((c.TremoloCount & 0x80) != 0 && c.TremoloDepth == 0xff)
                    {
                        c.TremoloCount = 0x80;
                    }
                    else
                    {
                        c.TremoloCount += c.TremoloRate;
                    }
                    CalcTremolo(c);
                }
                else
                {
                    c.TremoloHoldCount++;
                    CalcFinalVolume(c, 0xff);
                }
            }
            else
            {
                CalcFinalVolume(c, 0xff);
            }

            if (c.PanNumTicks != 0)
            {
                c.PanNumTicks--;
                VolDirty |= CurChanBit;
                Chan_DoAnyFade(ref c.PanValue, c.PanAddPerTick, c.PanTargetValue, true);
            }

            if ((VolDirty & CurChanBit) != 0)
                WriteVolumeToDsp(c, c.PanValue);
        }

        private void PlayNote(Channel c, byte note)
        {
            if (note >= 0xca)
            {
                Channel_SetInstrument(c, note);
                note = 0xa4;
            }

            if (note >= 0xc8 || (IsChanOn & CurChanBit) != 0)
                return;

            c.Pitch = (ushort)(((note & 0x7f) + GlobalTransposition + c.ChannelTransposition) << 8 | c.FineTune);
            c.VibratoCount = (byte)(c.VibratoFadeNumTicks << 7);
            c.VibratoHoldCount = 0;
            c.VibratoChangeCount = 0;
            c.TremoloCount = 0;
            c.TremoloHoldCount = 0;
            VolDirty |= CurChanBit;
            KeyOn |= CurChanBit;
            c.PitchSlideLength = c.PitchEnvelopeNumTicks;
            if (c.PitchSlideLength != 0)
            {
                c.PitchSlideDelayLeft = c.PitchEnvelopeDelay;
                if (c.PitchEnvelopeDirection == 0)
                    c.Pitch -= (ushort)(c.PitchEnvelopeSlideValue << 8);
                ComputePitchAdd(c, (byte)((c.Pitch >> 8) + c.PitchEnvelopeSlideValue));
            }
            WritePitch(c, c.Pitch);
        }

        private static byte Asl(ref byte p)
        {
            byte old = p;
            p <<= 1;
            return (byte)(old >> 7);
        }

        private void Sfx_TurnOffChannel(Channel c)
        {
            c.SfxWhichSound = 0;
            IsChanOn &= (byte)~CurrentBit;
            Port1Active &= (byte)~CurrentBit;
            Port2Active &= (byte)~CurrentBit;
            Port3Active &= (byte)~CurrentBit;
            Channel_SetInstrument(c, c.InstrumentId);
            if ((EchoChannels & CurrentBit) != 0 && (RegEON & CurrentBit) == 0)
            {
                RegEON |= CurrentBit;
                Dsp_Write(EON, RegEON);
                SfxChannelsEchoMask2 &= (byte)~CurrentBit;
            }
        }

        private void Write_KeyOn(byte bit)
        {
            Dsp_Write(KOF, 0);
            Dsp_Write(KON, bit);
        }

        private void Sfx_MaybeDisableEcho()
        {
            if ((PortToSnes[0] & 0x10) == 0 || (CurrentBit & SfxChannelsEchoMask2) != 0)
            {
                if ((CurrentBit & RegEON) != 0)
                {
                    RegEON ^= CurrentBit;
                    Dsp_Write(EON, RegEON);
                }
            }
        }

        private void Sfx_ChannelTick(Channel c, bool isContinue)
        {
            byte cmd;

            if (isContinue)
            {
                Sfx_MaybeDisableEcho();
                SfxChannelIndex = (byte)(c.Index * 2);
                SfxSoundPtrCur = c.SfxSoundPtr;
                if (--c.SfxNoteLengthLeft != 0)
                    goto note_continue;
                SfxSoundPtrCur++;
            }

            for (;;)
            {
                DspRegisterIndex = (byte)(SfxChannelIndex * 8);

                cmd = Ram[SfxSoundPtrCur];
                if (cmd == 0)
                {
                    Sfx_TurnOffChannel(c);
                    return;
                }

                if ((cmd & 0x80) == 0)
                {
                    c.SfxNoteLength = cmd;
                    cmd = Ram[++SfxSoundPtrCur];
                    if ((cmd & 0x80) == 0)
                    {
                        if ((Port1Active & CurrentBit) != 0)
                        {
                            if (cmd == 0 || Channel67Volume == 0)
                            {
                                byte volume = cmd;
                                Dsp_Write((byte)(DspRegisterIndex + V0VOLL), cmd);
                                cmd = Ram[++SfxSoundPtrCur];
                                if ((cmd & 0x80) != 0)
                                {
                                    Dsp_Write((byte)(DspRegisterIndex + V0VOLR), volume);
                                }
                                else
                                {
                                    Dsp_Write((byte)(DspRegisterIndex + V0VOLR), cmd);
                                    cmd = Ram[++SfxSoundPtrCur];
                                }
                            }
                            else
                            {
                                cmd = Ram[++SfxSoundPtrCur];
                            }
                        }
                        else
                        {
                            c.FinalVolume = (byte)(cmd * 2);
                            c.PanFlagWithPhaseInvert = 10;
                            WriteVolumeToDsp(c, (ushort)(((SfxStartArgPan & 0x80) != 0 ? 16 : (SfxStartArgPan & 0x40) != 0 ? 4 : 10) << 8));
                            cmd = Ram[++SfxSoundPtrCur];
                        }
                    }
                }

                // cmd_parsed
                if (cmd == 0xe0)
                {
                    int ipBase = 0x3E00 + Ram[++SfxSoundPtrCur] * 9;
                    byte reg = (byte)(c.Index * 16);
                    Dsp_Write((byte)(reg + V0VOLL), Ram[ipBase]);
                    Dsp_Write((byte)(reg + V0VOLR), Ram[ipBase + 1]);
                    Dsp_Write((byte)(reg + V0PITCHL), Ram[ipBase + 2]);
                    Dsp_Write((byte)(reg + V0PITCHH), Ram[ipBase + 3]);
                    Dsp_Write((byte)(reg + V0SRCN), Ram[ipBase + 4]);
                    Dsp_Write((byte)(reg + V0ADSR1), Ram[ipBase + 5]);
                    Dsp_Write((byte)(reg + V0ADSR2), Ram[ipBase + 6]);
                    Dsp_Write((byte)(reg + V0GAIN), Ram[ipBase + 7]);
                    c.InstrumentPitchBase = (ushort)(Ram[ipBase + 8] << 8);
                    SfxSoundPtrCur++;
                }
                else if (cmd == 0xf9 || cmd == 0xf1)
                {
                    if (cmd == 0xf9)
                    {
                        PlayNote(c, Ram[++SfxSoundPtrCur]);
                        Write_KeyOn(CurrentBit);
                    }
                    c.PitchSlideDelayLeft = Ram[++SfxSoundPtrCur];
                    c.PitchSlideLength = Ram[++SfxSoundPtrCur];
                    ComputePitchAdd(c, Ram[++SfxSoundPtrCur]);
                    c.SfxNoteLengthLeft = c.SfxNoteLength;
                    goto note_continue;
                }
                else if (cmd == 0xff)
                {
                    SfxSoundPtrCur = c.SfxSoundPtr = ReadWord(Ram, 0x17C0 + (c.SfxWhichSound - 1) * 2);
                }
                else
                {
                    PlayNote(c, cmd);
                    Write_KeyOn(CurrentBit);
                    c.SfxNoteLengthLeft = c.SfxNoteLength;
                    goto note_continue;
                }
            }

            note_continue:
            DidAffectVolumePitchFlag = 0;
            if (c.PitchSlideLength != 0)
            {
                DidAffectVolumePitchFlag = 0x80;
                Chan_DoAnyFade(ref c.Pitch, c.PitchAddPerTick, c.PitchTarget, --c.PitchSlideLength != 0);
                CurChanBit = 0; // force change through
                WritePitch(c, c.Pitch);
            }
            else if (c.SfxNoteLengthLeft == 2)
            {
                Dsp_Write(KOF, CurrentBit);
            }

            c.SfxSoundPtr = SfxSoundPtrCur;
            return;
        }

        private void Port0_HandleMusic()
        {
            Channel c;
            int ci;
            byte a = NewValueFromSnes[0];
            int t;

            if (a == 0)
                goto handle_cmd_00;
            else if (a == 0xff)
            {
                // Load new music
                Not_Implemented();
                return;
            }
            else if (a == 0xf1)
            { // continue music
                MasterVolumeFadeTicks = 0x80;
                PauseMusicCtr = 0x80;
                MasterVolumeFadeTarget = 0;
                MasterVolumeFadeAddPerTick = SpcDivHelper(0 - (MasterVolume >> 8), 0x80);

                goto handle_cmd_00;
            }
            else if (a == 0xf2)
            {
                if (Byte3E1 != 0)
                    return;
                Byte3E1 = HiByte(MasterVolume);
                MasterVolume = SetHiByte(MasterVolume, 0x70);
                goto handle_cmd_00;
            }
            else if (a == 0xf3)
            {
                if (Byte3E1 == 0)
                    return;
                MasterVolume = SetHiByte(MasterVolume, Byte3E1);
                Byte3E1 = 0;
                goto handle_cmd_00;
            }
            else if (a == 0xf0)
                goto HandleCmd_0xf0_PauseMusic;
            else
            {
                PauseMusicCtr = 0;
                Byte3E1 = 0;
                PortToSnes[0] = a;
                MusicPtrToplevel = ReadWord(Ram, 0xD000 + (a - 1) * 2);
                CounterSf0c = 2;
                KeyOff |= (byte)(IsChanOn ^ 0xff);
                return;
            }

        HandleCmd_0xf0_PauseMusic:
            KeyOff = (byte)(IsChanOn ^ 0xff);
            PortToSnes[0] = 0;
            CurChanBit = 0;
            return;

        handle_cmd_00:
            if (PortToSnes[0] == 0)
                return;
            if (PauseMusicCtr != 0 && --PauseMusicCtr == 0)
                goto HandleCmd_0xf0_PauseMusic;
            if (CounterSf0c == 0)
                goto label_a;
            if (--CounterSf0c != 0)
            {
                Music_ResetChan();
                return;
            }
        next_phrase:
            for (;;)
            {
                t = ReadWord(Ram, MusicPtrToplevel);
                MusicPtrToplevel += 2;
                if ((t >> 8) != 0)
                    break;
                if (t == 0)
                    goto HandleCmd_0xf0_PauseMusic;
                if (t == 0x80)
                {
                    FastForward = 0x80;
                }
                else if (t == 0x81)
                {
                    FastForward = 0;
                }
                else
                {
                    if (Sign8(--BlockCount))
                        BlockCount = (byte)t;
                    t = ReadWord(Ram, MusicPtrToplevel);
                    MusicPtrToplevel += 2;
                    if (BlockCount != 0)
                        MusicPtrToplevel = (ushort)t;
                }
            }
            for (int i = 0; i < 8; i++)
            {
                Channels[i].PatternOrderPtrForChan = ReadWord(Ram, t);
                t += 2;
            }

            ci = 0; CurChanBit = 1;
            do
            {
                c = Channels[ci];
                if (HiByte(c.PatternOrderPtrForChan) != 0 && c.InstrumentId == 0)
                    Channel_SetInstrument(c, 0);
                c.SubroutineNumLoops = 0;
                c.VolumeFadeTicks = 0;
                c.PanNumTicks = 0;
                c.NoteTicksLeft = 1;
            } while (NextChan(ref ci));
        label_a:
            VolDirty = 0;
            ci = 0; CurChanBit = 1;
            do
            {
                c = Channels[ci];
                if (HiByte(c.PatternOrderPtrForChan) == 0)
                    continue;
                if (--c.NoteTicksLeft == 0)
                {
                    for (;;)
                    {
                        byte cmd = Ram[c.PatternOrderPtrForChan++];
                        if (cmd == 0)
                        {
                            if (c.SubroutineNumLoops == 0)
                                goto next_phrase;
                            c.PatternOrderPtrForChan = (--c.SubroutineNumLoops == 0) ? c.SavedPatternPtr : c.PatternStartPtr;
                            continue;
                        }
                        if ((cmd & 0x80) == 0)
                        {
                            c.NoteLength = cmd;
                            cmd = Ram[c.PatternOrderPtrForChan++];
                            if ((cmd & 0x80) == 0)
                            {
                                c.NoteGateOffFixedpt = kNoteGateOffPct[cmd >> 4 & 7];
                                c.ChannelVolumeMaster = kNoteVol[cmd & 0xf];
                                cmd = Ram[c.PatternOrderPtrForChan++];
                            }
                        }
                        if (cmd >= 0xe0)
                        {
                            HandleEffect(c, cmd);
                            continue;
                        }
                        if (FastForward == 0 && (IsChanOn & CurChanBit) == 0)
                            PlayNote(c, cmd);
                        c.NoteTicksLeft = c.NoteLength;
                        t = c.NoteTicksLeft * c.NoteGateOffFixedpt >> 8;
                        c.NoteKeyoffTicksLeft = (byte)((t != 0) ? t : 1);
                        PitchSlideToNote_Check(c);
                        break;
                    }
                }
                else if (FastForward == 0)
                {
                    HandleNoteTick(c);
                    PitchSlideToNote_Check(c);
                }
            } while (NextChan(ref ci));
            if (TempoFadeNumTicks != 0)
                Tempo = (--TempoFadeNumTicks == 0) ? (ushort)(TempoFadeFinal << 8) : (ushort)(Tempo + TempoFadeAdd);
            if (EchoVolumeFadeTicks != 0)
            {
                EchoVolumeLeft += EchoVolumeFadeAddLeft;
                EchoVolumeRight += EchoVolumeFadeAddRight;
                if (--EchoVolumeFadeTicks == 0)
                {
                    EchoVolumeLeft = (ushort)(EchoVolumeFadeTargetLeft << 8);
                    EchoVolumeRight = (ushort)(EchoVolumeFadeTargetRight << 8);
                }
            }
            if (MasterVolumeFadeTicks != 0)
            {
                MasterVolume = (--MasterVolumeFadeTicks == 0) ? (ushort)(MasterVolumeFadeTarget << 8) : (ushort)(MasterVolume + MasterVolumeFadeAddPerTick);
                VolDirty = 0xff;
            }
            ci = 0; CurChanBit = 1;
            do
            {
                c = Channels[ci];
                if (HiByte(c.PatternOrderPtrForChan) != 0)
                    Chan_HandleTick(c);
            } while (NextChan(ref ci));
        }

        // C: `while (c++, p->cur_chan_bit <<= 1)`
        private bool NextChan(ref int ci)
        {
            ci++;
            CurChanBit <<= 1;
            return CurChanBit != 0;
        }

        private void Port1_Play_Inner()
        {
            Port1Counter = 0;
            Channel c = Channels[7];
            c.SfxWhichSound = NewValueFromSnes[1];
            c.SfxArrCountdown = 3;
            c.PitchEnvelopeNumTicks = 0;
            Port1Active = 0x80;
            IsChanOn |= 0x80;
            Dsp_Write(KOF, 0x80);
            NewValueFromSnes[1] = Ram[0x1800 + NewValueFromSnes[1] - 1];
            if (NewValueFromSnes[1] == 0)
                return;
            c = Channels[6];
            c.SfxWhichSound = NewValueFromSnes[1];
            c.SfxArrCountdown = 3;
            c.PitchEnvelopeNumTicks = 0;
            Port1Active = 0x40;
            IsChanOn |= 0x40;
            Dsp_Write(KOF, 0x40);
            Port1Active = 0xc0;
            SfxChannelsEchoMask2 |= 0xc0;
            Port2Active &= 0x3f;
            Port3Active &= 0x3f;
        }

        private void Port1_StartNewSound()
        {
            if (Port1Counter != 0)
            {
                if (--Port1Counter == 0)
                {
                    NewValueFromSnes[1] = 5;
                    Port1_Play_Inner();
                    NewValueFromSnes[1] = 0;
                    return;
                }
                Channel67Volume = (byte)(Port1Counter >> 1);
                Dsp_Write(V7VOLL, Channel67Volume);
                Dsp_Write(V7VOLR, Channel67Volume);
                Dsp_Write(V6VOLL, Channel67Volume);
                Dsp_Write(V6VOLR, Channel67Volume);
            }
            Port1CurrentBit = Port1Active;
            if (Port1CurrentBit == 0)
                return;
            CurrentBit = 0x80;
            for (int i = 7; i >= 4; i--)
            {
                Channel c = Channels[i];
                if (Asl(ref Port1CurrentBit) != 0)
                {
                    SfxChannelIndex = (byte)(c.Index * 2);
                    DspRegisterIndex = (byte)(c.Index * 16);
                    SfxStartArgPan = c.SfxPan;
                    if (c.SfxArrCountdown == 0)
                    {
                        if (c.SfxWhichSound != 0)
                            Sfx_ChannelTick(c, true);
                    }
                    else
                    {
                        SfxChannelIndex = (byte)(c.Index * 2);
                        if (--c.SfxArrCountdown == 0)
                        {
                            SfxSoundPtrCur = c.SfxSoundPtr = ReadWord(Ram, 0x17C0 + (c.SfxWhichSound - 1) * 2);
                            Sfx_ChannelTick(c, false);
                        }
                    }
                }
                CurrentBit >>= 1;
                if (CurrentBit <= 0x10)
                    break;
            }
        }

        private void Port1_HandleCmd()
        {
            byte a = NewValueFromSnes[1];
            if ((a & 0x80) == 0)
            {
                if (a != 0)
                {
                    PortToSnes[1] = a;
                    if (a != 5 || Port1Active != 0)
                        Port1_Play_Inner();
                }
            }
            else
            {
                PortToSnes[1] = a;
                if (Port1Active != 0)
                    Port1Counter = 0x78;
            }
        }

        private void Port2_StartNewSound()
        {
            Port2CurrentBit = Port2Active;
            if (Port2CurrentBit == 0)
                return;
            CurrentBit = 0x80;
            for (int i = 7; i >= 0; i--)
            {
                Channel c = Channels[i];
                if (Asl(ref Port2CurrentBit) != 0)
                {
                    SfxChannelIndex = (byte)(c.Index * 2);
                    DspRegisterIndex = (byte)(c.Index * 16);
                    SfxStartArgPan = c.SfxPan;
                    if (c.SfxArrCountdown == 0)
                    {
                        if (c.SfxWhichSound != 0)
                            Sfx_ChannelTick(c, true);
                    }
                    else
                    {
                        SfxChannelIndex = (byte)(c.Index * 2);
                        if (--c.SfxArrCountdown == 0)
                        {
                            SfxSoundPtrCur = c.SfxSoundPtr = EffectTables.Sound(Ram, 2, c.SfxWhichSound);
                            Sfx_ChannelTick(c, false);
                        }
                    }
                }
                CurrentBit >>= 1;
            }
        }

        private Channel Port2_AllocateChan()
        {
            SfxPlayEchoFlag = Ram[0x18dd + (NewValueFromSnes[2] & 0x3f) - 1];
            CurrentBit = 0x80;
            for (int i = 7; i >= 0; i--)
            {
                Channel c = Channels[i];
                if ((Port2Active & CurrentBit) != 0 && c.SfxWhichSound + c.SfxPan == NewValueFromSnes[2])
                {
                    FinishAllocChan(c);
                    return c;
                }
                CurrentBit >>= 1;
            }
            CurrentBit = 0x80;
            for (int i = 7; i >= 0; i--)
            {
                Channel c = Channels[i];
                if ((IsChanOn & CurrentBit) == 0)
                {
                    FinishAllocChan(c);
                    return c;
                }
                CurrentBit >>= 1;
            }
            Debug.Assert(false, "Port2AllocateChan: unreachable");
            return Channels[0];
        }

        private void FinishAllocChan(Channel c)
        {
            SfxChannelIndex2 = SfxChannelIndex = (byte)(c.Index * 2);
            SfxChannelBit = CurrentBit;
            IsChanOn |= CurrentBit;
            if (SfxPlayEchoFlag != 0)
                SfxChannelsEchoMask2 |= CurrentBit;
            Sfx_MaybeDisableEcho();
        }

        private void Port2_HandleCmd()
        {
            while (NewValueFromSnes[2] != 0 && IsChanOn != 0xff)
            {
                Channel c = Port2_AllocateChan();
                c.SfxPan = (byte)(NewValueFromSnes[2] & 0xc0);
                c.SfxWhichSound = (byte)(NewValueFromSnes[2] & 0x3f);
                c.SfxArrCountdown = 3;
                c.PitchEnvelopeNumTicks = 0;
                Port2Active |= CurrentBit;
                Dsp_Write(KOF, CurrentBit);
                NewValueFromSnes[2] = EffectTables.Next(Ram, 2, c.SfxWhichSound);
            }
        }

        private void Port3_StartNewSound()
        {
            Port3CurrentBit = Port3Active;
            if (Port3CurrentBit == 0)
                return;
            CurrentBit = 0x80;
            for (int i = 7; i >= 0; i--)
            {
                Channel c = Channels[i];
                if (Asl(ref Port3CurrentBit) != 0)
                {
                    SfxChannelIndex = (byte)(c.Index * 2);
                    DspRegisterIndex = (byte)(c.Index * 16);
                    SfxStartArgPan = c.SfxPan;
                    if (c.SfxArrCountdown == 0)
                    {
                        if (c.SfxWhichSound != 0)
                            Sfx_ChannelTick(c, true);
                    }
                    else
                    {
                        SfxChannelIndex = (byte)(c.Index * 2);
                        if (--c.SfxArrCountdown == 0)
                        {
                            SfxSoundPtrCur = c.SfxSoundPtr = EffectTables.Sound(Ram, 3, c.SfxWhichSound);
                            Sfx_ChannelTick(c, false);
                        }
                    }
                }
                CurrentBit >>= 1;
            }
        }

        private Channel Port3_AllocateChan()
        {
            SfxPlayEchoFlag = Ram[0x19d8 + (NewValueFromSnes[3] & 0x3f)];
            CurrentBit = 0x80;
            for (int i = 7; i >= 0; i--)
            {
                Channel c = Channels[i];
                if ((Port3Active & CurrentBit) != 0 && c.SfxWhichSound + c.SfxPan == NewValueFromSnes[3])
                {
                    FinishAllocChan(c);
                    return c;
                }
                CurrentBit >>= 1;
            }
            CurrentBit = 0x80;
            for (int i = 7; i >= 0; i--)
            {
                Channel c = Channels[i];
                if ((IsChanOn & CurrentBit) == 0)
                {
                    FinishAllocChan(c);
                    return c;
                }
                CurrentBit >>= 1;
            }
            Debug.Assert(false, "Port3AllocateChan: unreachable");
            return Channels[0];
        }

        private void Port3_HandleCmd()
        {
            while (NewValueFromSnes[3] != 0 && IsChanOn != 0xff)
            {
                Channel c = Port3_AllocateChan();
                c.SfxPan = (byte)(NewValueFromSnes[3] & 0xc0);
                c.SfxWhichSound = (byte)(NewValueFromSnes[3] & 0x3f);
                c.SfxArrCountdown = 3;
                c.PitchEnvelopeNumTicks = 0;
                Port3Active |= CurrentBit;
                Dsp_Write(KOF, CurrentBit);
                NewValueFromSnes[3] = EffectTables.Next(Ram, 3, c.SfxWhichSound);
            }
        }

        private void ReadPortFromSnes(int port)
        {
            byte old = LastValueFromSnes[port];
            LastValueFromSnes[port] = InputPorts[port];
            if (InputPorts[port] != old)
                NewValueFromSnes[port] = InputPorts[port];
            else
                NewValueFromSnes[port] = 0;
        }

        private void Spc_Loop_Part1()
        {
            Dsp_Write(KOF, KeyOff);
            Dsp_Write(PMON, RegPMON);
            Dsp_Write(NON, RegNON);
            Dsp_Write(KOF, 0);
            Dsp_Write(KON, KeyOn);
            if ((EchoStoredTime & 0x80) == 0)
            {
                Dsp_Write(FLG, RegFLG);
                if (EchoStoredTime == EchoParameterEDL)
                {
                    Dsp_Write(EON, RegEON);
                    Dsp_Write(EFB, RegEFB);
                    Dsp_Write(EVOLR, (byte)(EchoVolumeRight >> 8));
                    Dsp_Write(EVOLL, (byte)(EchoVolumeLeft >> 8));
                }
            }
            KeyOff = KeyOn = 0;
        }

        private void Spc_Loop_Part2(byte ticks)
        {
            int t = SfxTimerAccum + (byte)(ticks * 0x38);
            SfxTimerAccum = (byte)t;
            if (t >= 256)
            {
                Port1_StartNewSound();
                Port1_HandleCmd();
                ReadPortFromSnes(1);

                Port2_StartNewSound();
                Port2_HandleCmd();
                ReadPortFromSnes(2);

                Port3_StartNewSound();
                Port3_HandleCmd();
                ReadPortFromSnes(3);

                if (EchoStoredTime != EchoParameterEDL && (++EchoFractIncr & 1) == 0)
                    EchoStoredTime++;
            }

            t = MainTempoAccum + (byte)(ticks * HiByte(Tempo));
            MainTempoAccum = (byte)t;
            if (t >= 256)
            {
                Port0_HandleMusic();
                ReadPortFromSnes(0);
            }
            else if (PortToSnes[0] != 0)
            {
                CurChanBit = 1;
                for (int i = 0; i < 8; i++)
                {
                    if (HiByte(Channels[i].PatternOrderPtrForChan) != 0)
                        HandlePanAndSweep(Channels[i]);
                    CurChanBit <<= 1;
                }
            }
        }

        private void Interrupt_Reset()
        {
            Dsp.DspReset();

            // memset(&p->new_value_from_snes, 0, sizeof(SpcPlayer) - offsetof(SpcPlayer, new_value_from_snes)):
            // clears every field from new_value_from_snes on, including channel[] and ram[].
            Array.Clear(Ram, 0, Ram.Length);
            Array.Clear(NewValueFromSnes, 0, NewValueFromSnes.Length);
            Array.Clear(PortToSnes, 0, PortToSnes.Length);
            Array.Clear(LastValueFromSnes, 0, LastValueFromSnes.Length);
            CounterSf0c = 0;
            AlwaysZero = 0;
            TempAccum = 0;
            Ttt = 0;
            DidAffectVolumePitchFlag = 0;
            Addr0 = 0;
            Addr1 = 0;
            LfsrValue = 0;
            IsChanOn = 0;
            FastForward = 0;
            SfxStartArgPan = 0;
            SfxSoundPtrCur = 0;
            MusicPtrToplevel = 0;
            BlockCount = 0;
            SfxTimerAccum = 0;
            Chn = 0;
            KeyOn = 0;
            KeyOff = 0;
            CurChanBit = 0;
            RegFLG = 0;
            RegNON = 0;
            RegEON = 0;
            RegPMON = 0;
            EchoStoredTime = 0;
            EchoParameterEDL = 0;
            RegEFB = 0;
            GlobalTransposition = 0;
            MainTempoAccum = 0;
            Tempo = 0;
            TempoFadeNumTicks = 0;
            TempoFadeFinal = 0;
            TempoFadeAdd = 0;
            MasterVolume = 0;
            MasterVolumeFadeTicks = 0;
            MasterVolumeFadeTarget = 0;
            MasterVolumeFadeAddPerTick = 0;
            VolDirty = 0;
            PercussionBaseId = 0;
            EchoVolumeLeft = 0;
            EchoVolumeRight = 0;
            EchoVolumeFadeAddLeft = 0;
            EchoVolumeFadeAddRight = 0;
            EchoVolumeFadeTicks = 0;
            EchoVolumeFadeTargetLeft = 0;
            EchoVolumeFadeTargetRight = 0;
            SfxChannelIndex = 0;
            CurrentBit = 0;
            DspRegisterIndex = 0;
            EchoChannels = 0;
            Byte3C4 = 0;
            Byte3C5 = 0;
            EchoFractIncr = 0;
            SfxChannelIndex2 = 0;
            SfxChannelBit = 0;
            PauseMusicCtr = 0;
            Port2Active = 0;
            Port2CurrentBit = 0;
            Port3Active = 0;
            Port3CurrentBit = 0;
            Port1Active = 0;
            Port1CurrentBit = 0;
            Byte3E1 = 0;
            SfxPlayEchoFlag = 0;
            SfxChannelsEchoMask2 = 0;
            Port1Counter = 0;
            Channel67Volume = 0;
            CutkAlwaysZero = 0;
            LastWrittenEdl = 0;
            Array.Clear(InputPorts, 0, InputPorts.Length);

            for (int i = 0; i < 8; i++)
            {
                Channels[i] = new Channel();
                Channels[i].Index = (byte)i;
            }

            SetupEchoParameter_EDL(1);
            RegFLG |= 0x20;
            Dsp_Write(MVOLL, 0x60);
            Dsp_Write(MVOLR, 0x60);
            Dsp_Write(DIR, 0x3c);
            Tempo = SetHiByte(Tempo, 16);
            TimerCycles = 0;
        }

        public void SpcPlayer_Initialize()
        {
            Interrupt_Reset();
            Spc_Loop_Part1();
        }

        public void SpcPlayer_GenerateSamples()
        {
            Debug.Assert(TimerCycles <= 64);
            Debug.Assert(Dsp.SampleOffset <= 534);

            for (;;)
            {
                if (TimerCycles >= 64)
                {
                    Spc_Loop_Part2((byte)(TimerCycles >> 6));
                    Spc_Loop_Part1();
                    TimerCycles &= 63;
                }

                // Sample rate 32000
                int n = 534 - Dsp.SampleOffset;
                if (n > (64 - TimerCycles))
                    n = 64 - TimerCycles;

                TimerCycles += (byte)n;

                // Port addition: IsChanOn = voices currently taken by sound effects, the others play music.
                Dsp.MuteVoices = AudioMix.MuteMask(IsChanOn);
                AudioBus.VoiceSends(this);   // port (modding): the voices' send levels to the mods' sound buses
                for (int i = 0; i < n; i++)
                    Dsp.Cycle();

                if (Dsp.SampleOffset == 534)
                    break;
            }
        }

        public void SpcPlayer_Upload(byte[] data, int dataOffset)
        {
            Dsp_Write(EVOLL, 0);
            Dsp_Write(EVOLR, 0);
            Dsp_Write(KOF, 0xff);

            for (;;)
            {
                int numbytes = data[dataOffset] | data[dataOffset + 1] << 8;
                if (numbytes == 0)
                    break;
                int target = data[dataOffset + 2] | data[dataOffset + 3] << 8;
                dataOffset += 4;
                do
                {
                    Ram[target++ & 0xffff] = data[dataOffset++];
                } while (--numbytes != 0);
            }
            PauseMusicCtr = 0;
            PortToSnes[0] = 0;
            Port1Active = 0;
            Port2Active = 0;
            Port3Active = 0;
            IsChanOn = 0;
            InputPorts[0] = InputPorts[1] = InputPorts[2] = InputPorts[3] = 0;
        }

        /// <summary>
        /// Copy SPC player state variables from structured fields into the flat RAM array for serialization.
        /// </summary>
        public void SpcPlayer_CopyVariablesToRam()
        {
            for (int i = 0; i < 8; i++)
            {
                Channel c = Channels[i];
                // 1-byte channel fields
                WriteChannelByte(Ram, i, 0x70, c.NoteTicksLeft);
                WriteChannelByte(Ram, i, 0x71, c.NoteKeyoffTicksLeft);
                WriteChannelByte(Ram, i, 0x80, c.SubroutineNumLoops);
                WriteChannelByte(Ram, i, 0x90, c.VolumeFadeTicks);
                WriteChannelByte(Ram, i, 0x91, c.PanNumTicks);
                WriteChannelByte(Ram, i, 0xa0, c.PitchSlideLength);
                WriteChannelByte(Ram, i, 0xa1, c.PitchSlideDelayLeft);
                WriteChannelByte(Ram, i, 0xb0, c.VibratoHoldCount);
                WriteChannelByte(Ram, i, 0xb1, c.VibDepth);
                WriteChannelByte(Ram, i, 0xc0, c.TremoloHoldCount);
                WriteChannelByte(Ram, i, 0xc1, c.TremoloDepth);
                WriteChannelByte(Ram, i, 0x100, c.VibratoChangeCount);
                WriteChannelByte(Ram, i, 0x200, c.NoteLength);
                WriteChannelByte(Ram, i, 0x201, c.NoteGateOffFixedpt);
                WriteChannelByte(Ram, i, 0x210, c.ChannelVolumeMaster);
                WriteChannelByte(Ram, i, 0x211, c.InstrumentId);
                WriteChannelByte(Ram, i, 0x280, c.PitchEnvelopeNumTicks);
                WriteChannelByte(Ram, i, 0x281, c.PitchEnvelopeDelay);
                WriteChannelByte(Ram, i, 0x290, c.PitchEnvelopeDirection);
                WriteChannelByte(Ram, i, 0x291, c.PitchEnvelopeSlideValue);
                WriteChannelByte(Ram, i, 0x2a0, c.VibratoCount);
                WriteChannelByte(Ram, i, 0x2a1, c.VibratoRate);
                WriteChannelByte(Ram, i, 0x2b0, c.VibratoDelayTicks);
                WriteChannelByte(Ram, i, 0x2b1, c.VibratoFadeNumTicks);
                WriteChannelByte(Ram, i, 0x2c0, c.VibratoFadeAddPerTick);
                WriteChannelByte(Ram, i, 0x2c1, c.VibratoDepthTarget);
                WriteChannelByte(Ram, i, 0x2d0, c.TremoloCount);
                WriteChannelByte(Ram, i, 0x2d1, c.TremoloRate);
                WriteChannelByte(Ram, i, 0x2e0, c.TremoloDelayTicks);
                WriteChannelByte(Ram, i, 0x2f0, c.ChannelTransposition);
                WriteChannelByte(Ram, i, 0x320, c.VolumeFadeTarget);
                WriteChannelByte(Ram, i, 0x321, c.FinalVolume);
                WriteChannelByte(Ram, i, 0x350, c.PanTargetValue);
                WriteChannelByte(Ram, i, 0x351, c.PanFlagWithPhaseInvert);
                WriteChannelByte(Ram, i, 0x380, c.PitchTarget);
                WriteChannelByte(Ram, i, 0x381, c.FineTune);
                WriteChannelByte(Ram, i, 0x3a0, c.SfxWhichSound);
                WriteChannelByte(Ram, i, 0x3a1, c.SfxArrCountdown);
                WriteChannelByte(Ram, i, 0x3b0, c.SfxNoteLengthLeft);
                WriteChannelByte(Ram, i, 0x3b1, c.SfxNoteLength);
                WriteChannelByte(Ram, i, 0x3d0, c.SfxPan);

                // 2-byte channel fields
                WriteChannelWord(Ram, i, 0x030, c.PatternOrderPtrForChan);
                WriteChannelWord(Ram, i, 0x220, c.InstrumentPitchBase);
                WriteChannelWord(Ram, i, 0x230, c.SavedPatternPtr);
                WriteChannelWord(Ram, i, 0x240, c.PatternStartPtr);
                WriteChannelWord(Ram, i, 0x300, c.ChannelVolume);
                WriteChannelWord(Ram, i, 0x310, c.VolumeFadeAddPerTick);
                WriteChannelWord(Ram, i, 0x330, c.PanValue);
                WriteChannelWord(Ram, i, 0x340, c.PanAddPerTick);
                WriteChannelWord(Ram, i, 0x360, c.Pitch);
                WriteChannelWord(Ram, i, 0x370, c.PitchAddPerTick);
                WriteChannelWord(Ram, i, 0x390, c.SfxSoundPtr);
            }

            // SpcPlayer fields
            WriteSpcBytes(Ram, 0x0, NewValueFromSnes, 4);
            WriteSpcBytes(Ram, 0x4, PortToSnes, 4);
            WriteSpcBytes(Ram, 0x8, LastValueFromSnes, 4);
            Ram[0xc] = CounterSf0c;
            Ram[0xe] = (byte)AlwaysZero; Ram[0xf] = (byte)(AlwaysZero >> 8);
            Ram[0x10] = (byte)TempAccum; Ram[0x11] = (byte)(TempAccum >> 8);
            Ram[0x12] = Ttt;
            Ram[0x13] = DidAffectVolumePitchFlag;
            Ram[0x14] = (byte)Addr0; Ram[0x15] = (byte)(Addr0 >> 8);
            Ram[0x16] = (byte)Addr1; Ram[0x17] = (byte)(Addr1 >> 8);
            Ram[0x18] = (byte)LfsrValue; Ram[0x19] = (byte)(LfsrValue >> 8);
            Ram[0x1a] = IsChanOn;
            Ram[0x1b] = FastForward;
            Ram[0x20] = SfxStartArgPan;
            Ram[0x2c] = (byte)SfxSoundPtrCur; Ram[0x2d] = (byte)(SfxSoundPtrCur >> 8);
            Ram[0x40] = (byte)MusicPtrToplevel; Ram[0x41] = (byte)(MusicPtrToplevel >> 8);
            Ram[0x42] = BlockCount;
            Ram[0x43] = SfxTimerAccum;
            Ram[0x44] = Chn;
            Ram[0x45] = KeyOn;
            Ram[0x46] = KeyOff;
            Ram[0x47] = CurChanBit;
            Ram[0x48] = RegFLG;
            Ram[0x49] = RegNON;
            Ram[0x4a] = RegEON;
            Ram[0x4b] = RegPMON;
            Ram[0x4c] = EchoStoredTime;
            Ram[0x4d] = EchoParameterEDL;
            Ram[0x4e] = RegEFB;
            Ram[0x50] = GlobalTransposition;
            Ram[0x51] = MainTempoAccum;
            Ram[0x52] = (byte)Tempo; Ram[0x53] = (byte)(Tempo >> 8);
            Ram[0x54] = TempoFadeNumTicks;
            Ram[0x55] = TempoFadeFinal;
            Ram[0x56] = (byte)TempoFadeAdd; Ram[0x57] = (byte)(TempoFadeAdd >> 8);
            Ram[0x58] = (byte)MasterVolume; Ram[0x59] = (byte)(MasterVolume >> 8);
            Ram[0x5a] = MasterVolumeFadeTicks;
            Ram[0x5b] = MasterVolumeFadeTarget;
            Ram[0x5c] = (byte)MasterVolumeFadeAddPerTick; Ram[0x5d] = (byte)(MasterVolumeFadeAddPerTick >> 8);
            Ram[0x5e] = VolDirty;
            Ram[0x5f] = PercussionBaseId;
            Ram[0x60] = (byte)EchoVolumeLeft; Ram[0x61] = (byte)(EchoVolumeLeft >> 8);
            Ram[0x62] = (byte)EchoVolumeRight; Ram[0x63] = (byte)(EchoVolumeRight >> 8);
            Ram[0x64] = (byte)EchoVolumeFadeAddLeft; Ram[0x65] = (byte)(EchoVolumeFadeAddLeft >> 8);
            Ram[0x66] = (byte)EchoVolumeFadeAddRight; Ram[0x67] = (byte)(EchoVolumeFadeAddRight >> 8);
            Ram[0x68] = EchoVolumeFadeTicks;
            Ram[0x69] = EchoVolumeFadeTargetLeft;
            Ram[0x6a] = EchoVolumeFadeTargetRight;
            Ram[0x3c0] = SfxChannelIndex;
            Ram[0x3c1] = CurrentBit;
            Ram[0x3c2] = DspRegisterIndex;
            Ram[0x3c3] = EchoChannels;
            Ram[0x3c4] = Byte3C4;
            Ram[0x3c5] = Byte3C5;
            Ram[0x3c7] = EchoFractIncr;
            Ram[0x3c8] = SfxChannelIndex2;
            Ram[0x3c9] = SfxChannelBit;
            Ram[0x3ca] = PauseMusicCtr;
            Ram[0x3cb] = Port2Active;
            Ram[0x3cc] = Port2CurrentBit;
            Ram[0x3cd] = Port3Active;
            Ram[0x3ce] = Port3CurrentBit;
            Ram[0x3cf] = Port1Active;
            Ram[0x3e0] = Port1CurrentBit;
            Ram[0x3e1] = Byte3E1;
            Ram[0x3e2] = SfxPlayEchoFlag;
            Ram[0x3e3] = SfxChannelsEchoMask2;
            Ram[0x3e4] = Port1Counter;
            Ram[0x3e5] = Channel67Volume;
            Ram[0x3ff] = CutkAlwaysZero;
        }

        /// <summary>
        /// Copy SPC player state variables from flat RAM array into structured fields for deserialization.
        /// </summary>
        public void SpcPlayer_CopyVariablesFromRam()
        {
            for (int i = 0; i < 8; i++)
            {
                Channel c = Channels[i];
                c.NoteTicksLeft = ReadChannelByte(Ram, i, 0x70);
                c.NoteKeyoffTicksLeft = ReadChannelByte(Ram, i, 0x71);
                c.SubroutineNumLoops = ReadChannelByte(Ram, i, 0x80);
                c.VolumeFadeTicks = ReadChannelByte(Ram, i, 0x90);
                c.PanNumTicks = ReadChannelByte(Ram, i, 0x91);
                c.PitchSlideLength = ReadChannelByte(Ram, i, 0xa0);
                c.PitchSlideDelayLeft = ReadChannelByte(Ram, i, 0xa1);
                c.VibratoHoldCount = ReadChannelByte(Ram, i, 0xb0);
                c.VibDepth = ReadChannelByte(Ram, i, 0xb1);
                c.TremoloHoldCount = ReadChannelByte(Ram, i, 0xc0);
                c.TremoloDepth = ReadChannelByte(Ram, i, 0xc1);
                c.VibratoChangeCount = ReadChannelByte(Ram, i, 0x100);
                c.NoteLength = ReadChannelByte(Ram, i, 0x200);
                c.NoteGateOffFixedpt = ReadChannelByte(Ram, i, 0x201);
                c.ChannelVolumeMaster = ReadChannelByte(Ram, i, 0x210);
                c.InstrumentId = ReadChannelByte(Ram, i, 0x211);
                c.PitchEnvelopeNumTicks = ReadChannelByte(Ram, i, 0x280);
                c.PitchEnvelopeDelay = ReadChannelByte(Ram, i, 0x281);
                c.PitchEnvelopeDirection = ReadChannelByte(Ram, i, 0x290);
                c.PitchEnvelopeSlideValue = ReadChannelByte(Ram, i, 0x291);
                c.VibratoCount = ReadChannelByte(Ram, i, 0x2a0);
                c.VibratoRate = ReadChannelByte(Ram, i, 0x2a1);
                c.VibratoDelayTicks = ReadChannelByte(Ram, i, 0x2b0);
                c.VibratoFadeNumTicks = ReadChannelByte(Ram, i, 0x2b1);
                c.VibratoFadeAddPerTick = ReadChannelByte(Ram, i, 0x2c0);
                c.VibratoDepthTarget = ReadChannelByte(Ram, i, 0x2c1);
                c.TremoloCount = ReadChannelByte(Ram, i, 0x2d0);
                c.TremoloRate = ReadChannelByte(Ram, i, 0x2d1);
                c.TremoloDelayTicks = ReadChannelByte(Ram, i, 0x2e0);
                c.ChannelTransposition = ReadChannelByte(Ram, i, 0x2f0);
                c.VolumeFadeTarget = ReadChannelByte(Ram, i, 0x320);
                c.FinalVolume = ReadChannelByte(Ram, i, 0x321);
                c.PanTargetValue = ReadChannelByte(Ram, i, 0x350);
                c.PanFlagWithPhaseInvert = ReadChannelByte(Ram, i, 0x351);
                c.PitchTarget = ReadChannelByte(Ram, i, 0x380);
                c.FineTune = ReadChannelByte(Ram, i, 0x381);
                c.SfxWhichSound = ReadChannelByte(Ram, i, 0x3a0);
                c.SfxArrCountdown = ReadChannelByte(Ram, i, 0x3a1);
                c.SfxNoteLengthLeft = ReadChannelByte(Ram, i, 0x3b0);
                c.SfxNoteLength = ReadChannelByte(Ram, i, 0x3b1);
                c.SfxPan = ReadChannelByte(Ram, i, 0x3d0);

                c.PatternOrderPtrForChan = ReadChannelWord(Ram, i, 0x030);
                c.InstrumentPitchBase = ReadChannelWord(Ram, i, 0x220);
                c.SavedPatternPtr = ReadChannelWord(Ram, i, 0x230);
                c.PatternStartPtr = ReadChannelWord(Ram, i, 0x240);
                c.ChannelVolume = ReadChannelWord(Ram, i, 0x300);
                c.VolumeFadeAddPerTick = ReadChannelWord(Ram, i, 0x310);
                c.PanValue = ReadChannelWord(Ram, i, 0x330);
                c.PanAddPerTick = ReadChannelWord(Ram, i, 0x340);
                c.Pitch = ReadChannelWord(Ram, i, 0x360);
                c.PitchAddPerTick = ReadChannelWord(Ram, i, 0x370);
                c.SfxSoundPtr = ReadChannelWord(Ram, i, 0x390);
            }

            // SpcPlayer fields
            Array.Copy(Ram, 0x0, NewValueFromSnes, 0, 4);
            Array.Copy(Ram, 0x4, PortToSnes, 0, 4);
            Array.Copy(Ram, 0x8, LastValueFromSnes, 0, 4);
            CounterSf0c = Ram[0xc];
            AlwaysZero = (ushort)(Ram[0xe] | (Ram[0xf] << 8));
            TempAccum = (ushort)(Ram[0x10] | (Ram[0x11] << 8));
            Ttt = Ram[0x12];
            DidAffectVolumePitchFlag = Ram[0x13];
            Addr0 = (ushort)(Ram[0x14] | (Ram[0x15] << 8));
            Addr1 = (ushort)(Ram[0x16] | (Ram[0x17] << 8));
            LfsrValue = (ushort)(Ram[0x18] | (Ram[0x19] << 8));
            IsChanOn = Ram[0x1a];
            FastForward = Ram[0x1b];
            SfxStartArgPan = Ram[0x20];
            SfxSoundPtrCur = (ushort)(Ram[0x2c] | (Ram[0x2d] << 8));
            MusicPtrToplevel = (ushort)(Ram[0x40] | (Ram[0x41] << 8));
            BlockCount = Ram[0x42];
            SfxTimerAccum = Ram[0x43];
            Chn = Ram[0x44];
            KeyOn = Ram[0x45];
            KeyOff = Ram[0x46];
            CurChanBit = Ram[0x47];
            RegFLG = Ram[0x48];
            RegNON = Ram[0x49];
            RegEON = Ram[0x4a];
            RegPMON = Ram[0x4b];
            EchoStoredTime = Ram[0x4c];
            EchoParameterEDL = Ram[0x4d];
            RegEFB = Ram[0x4e];
            GlobalTransposition = Ram[0x50];
            MainTempoAccum = Ram[0x51];
            Tempo = (ushort)(Ram[0x52] | (Ram[0x53] << 8));
            TempoFadeNumTicks = Ram[0x54];
            TempoFadeFinal = Ram[0x55];
            TempoFadeAdd = (ushort)(Ram[0x56] | (Ram[0x57] << 8));
            MasterVolume = (ushort)(Ram[0x58] | (Ram[0x59] << 8));
            MasterVolumeFadeTicks = Ram[0x5a];
            MasterVolumeFadeTarget = Ram[0x5b];
            MasterVolumeFadeAddPerTick = (ushort)(Ram[0x5c] | (Ram[0x5d] << 8));
            VolDirty = Ram[0x5e];
            PercussionBaseId = Ram[0x5f];
            EchoVolumeLeft = (ushort)(Ram[0x60] | (Ram[0x61] << 8));
            EchoVolumeRight = (ushort)(Ram[0x62] | (Ram[0x63] << 8));
            EchoVolumeFadeAddLeft = (ushort)(Ram[0x64] | (Ram[0x65] << 8));
            EchoVolumeFadeAddRight = (ushort)(Ram[0x66] | (Ram[0x67] << 8));
            EchoVolumeFadeTicks = Ram[0x68];
            EchoVolumeFadeTargetLeft = Ram[0x69];
            EchoVolumeFadeTargetRight = Ram[0x6a];
            SfxChannelIndex = Ram[0x3c0];
            CurrentBit = Ram[0x3c1];
            DspRegisterIndex = Ram[0x3c2];
            EchoChannels = Ram[0x3c3];
            Byte3C4 = Ram[0x3c4];
            Byte3C5 = Ram[0x3c5];
            EchoFractIncr = Ram[0x3c7];
            SfxChannelIndex2 = Ram[0x3c8];
            SfxChannelBit = Ram[0x3c9];
            PauseMusicCtr = Ram[0x3ca];
            Port2Active = Ram[0x3cb];
            Port2CurrentBit = Ram[0x3cc];
            Port3Active = Ram[0x3cd];
            Port3CurrentBit = Ram[0x3ce];
            Port1Active = Ram[0x3cf];
            Port1CurrentBit = Ram[0x3e0];
            Byte3E1 = Ram[0x3e1];
            SfxPlayEchoFlag = Ram[0x3e2];
            SfxChannelsEchoMask2 = Ram[0x3e3];
            Port1Counter = Ram[0x3e4];
            Channel67Volume = Ram[0x3e5];
            CutkAlwaysZero = Ram[0x3ff];
        }

        // Helper methods for channel RAM serialization
        // The original C code uses org_off addresses where the high bit (0x8000) indicates a 2-byte field.
        // For 1-byte fields, the address in RAM is (org_off + channel_index * 2).
        // For 2-byte fields, the address in RAM is ((org_off & 0x7fff) + channel_index * 2).

        private static void WriteChannelByte(byte[] ram, int chanIdx, int orgOff, byte value)
        {
            ram[orgOff + chanIdx * 2] = value;
        }

        private static void WriteChannelWord(byte[] ram, int chanIdx, int orgOff, ushort value)
        {
            int addr = orgOff + chanIdx * 2;
            ram[addr] = (byte)value;
            ram[addr + 1] = (byte)(value >> 8);
        }

        private static byte ReadChannelByte(byte[] ram, int chanIdx, int orgOff)
        {
            return ram[orgOff + chanIdx * 2];
        }

        private static ushort ReadChannelWord(byte[] ram, int chanIdx, int orgOff)
        {
            int addr = orgOff + chanIdx * 2;
            return (ushort)(ram[addr] | (ram[addr + 1] << 8));
        }

        private static void WriteSpcBytes(byte[] ram, int offset, byte[] src, int count)
        {
            Array.Copy(src, 0, ram, offset, count);
        }
    }
}
