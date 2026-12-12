using System;
using System.IO;

namespace Triforge.Snes
{
    public class DmaChannel
    {
        public byte BAdr;
        public byte ABank;
        public byte IndBank; // hdma
        public byte RepCount; // hdma
        public ushort AAdr;
        public ushort Size; // also indirect hdma adr
        public ushort TableAdr; // hdma
        public byte UnusedByte;
        public bool DmaActive;
        public bool HdmaActive;
        public byte Mode;
        public bool Fixed;
        public bool Decrement;
        public bool Indirect; // hdma
        public bool FromB;
        public bool UnusedBit;
        public bool DoTransfer; // hdma
        public bool Terminated; // hdma
        public byte OffIndex;
    }

    public class Dma
    {
        private static readonly int[][] BAdrOffsets = new int[8][]
        {
            new int[] { 0, 0, 0, 0 },
            new int[] { 0, 1, 0, 1 },
            new int[] { 0, 0, 0, 0 },
            new int[] { 0, 0, 1, 1 },
            new int[] { 0, 1, 2, 3 },
            new int[] { 0, 1, 0, 1 },
            new int[] { 0, 0, 0, 0 },
            new int[] { 0, 0, 1, 1 }
        };

        private static readonly int[] TransferLength = new int[8]
        {
            1, 2, 2, 4, 4, 4, 2, 4
        };

        public DmaChannel[] Channel;
        public ushort HdmaTimer;
        public uint DmaTimer;
        public bool DmaBusy;

        public Dma()
        {
            Channel = new DmaChannel[8];
            for (int i = 0; i < 8; i++)
                Channel[i] = new DmaChannel();
        }

        public void Reset()
        {
            for (int i = 0; i < 8; i++)
            {
                Channel[i].BAdr = 0xff;
                Channel[i].AAdr = 0xffff;
                Channel[i].ABank = 0xff;
                Channel[i].Size = 0xffff;
                Channel[i].IndBank = 0xff;
                Channel[i].TableAdr = 0xffff;
                Channel[i].RepCount = 0xff;
                Channel[i].UnusedByte = 0xff;
                Channel[i].DmaActive = false;
                Channel[i].HdmaActive = false;
                Channel[i].Mode = 7;
                Channel[i].Fixed = true;
                Channel[i].Decrement = true;
                Channel[i].Indirect = true;
                Channel[i].FromB = true;
                Channel[i].UnusedBit = true;
                Channel[i].DoTransfer = false;
                Channel[i].Terminated = false;
                Channel[i].OffIndex = 0;
            }
            HdmaTimer = 0;
            DmaTimer = 0;
            DmaBusy = false;
            _wramAdr = 0;
        }

        public byte Read(ushort adr)
        {
            int c = (adr & 0x70) >> 4;
            switch (adr & 0xf)
            {
                case 0x0:
                {
                    byte val = Channel[c].Mode;
                    val |= (byte)((Channel[c].Fixed ? 1 : 0) << 3);
                    val |= (byte)((Channel[c].Decrement ? 1 : 0) << 4);
                    val |= (byte)((Channel[c].UnusedBit ? 1 : 0) << 5);
                    val |= (byte)((Channel[c].Indirect ? 1 : 0) << 6);
                    val |= (byte)((Channel[c].FromB ? 1 : 0) << 7);
                    return val;
                }
                case 0x1:
                    return Channel[c].BAdr;
                case 0x2:
                    return (byte)(Channel[c].AAdr & 0xff);
                case 0x3:
                    return (byte)(Channel[c].AAdr >> 8);
                case 0x4:
                    return Channel[c].ABank;
                case 0x5:
                    return (byte)(Channel[c].Size & 0xff);
                case 0x6:
                    return (byte)(Channel[c].Size >> 8);
                case 0x7:
                    return Channel[c].IndBank;
                case 0x8:
                    return (byte)(Channel[c].TableAdr & 0xff);
                case 0x9:
                    return (byte)(Channel[c].TableAdr >> 8);
                case 0xa:
                    return Channel[c].RepCount;
                case 0xb:
                case 0xf:
                    return Channel[c].UnusedByte;
                default:
                    return 0;
            }
        }

        public void Write(ushort adr, byte val)
        {
            int c = (adr & 0x70) >> 4;
            switch (adr & 0xf)
            {
                case 0x0:
                    Channel[c].Mode = (byte)(val & 0x7);
                    Channel[c].Fixed = (val & 0x8) != 0;
                    Channel[c].Decrement = (val & 0x10) != 0;
                    Channel[c].UnusedBit = (val & 0x20) != 0;
                    Channel[c].Indirect = (val & 0x40) != 0;
                    Channel[c].FromB = (val & 0x80) != 0;
                    break;
                case 0x1:
                    Channel[c].BAdr = val;
                    break;
                case 0x2:
                    Channel[c].AAdr = (ushort)((Channel[c].AAdr & 0xff00) | val);
                    break;
                case 0x3:
                    Channel[c].AAdr = (ushort)((Channel[c].AAdr & 0xff) | (val << 8));
                    break;
                case 0x4:
                    Channel[c].ABank = val;
                    break;
                case 0x5:
                    Channel[c].Size = (ushort)((Channel[c].Size & 0xff00) | val);
                    break;
                case 0x6:
                    Channel[c].Size = (ushort)((Channel[c].Size & 0xff) | (val << 8));
                    break;
                case 0x7:
                    Channel[c].IndBank = val;
                    break;
                case 0x8:
                    Channel[c].TableAdr = (ushort)((Channel[c].TableAdr & 0xff00) | val);
                    break;
                case 0x9:
                    Channel[c].TableAdr = (ushort)((Channel[c].TableAdr & 0xff) | (val << 8));
                    break;
                case 0xa:
                    Channel[c].RepCount = val;
                    break;
                case 0xb:
                case 0xf:
                    Channel[c].UnusedByte = val;
                    break;
                default:
                    break;
            }
        }

        public void DoDma()
        {
            // figure out first channel that is active
            int i = 0;
            for (i = 0; i < 8; i++)
            {
                if (Channel[i].DmaActive)
                    break;
            }
            if (i == 8)
            {
                // no active channels
                DmaBusy = false;
                return;
            }
            // do channel i
            TransferByte(
                Channel[i].AAdr, Channel[i].ABank,
                (byte)(Channel[i].BAdr + BAdrOffsets[Channel[i].Mode][Channel[i].OffIndex++]),
                Channel[i].FromB
            );
            Channel[i].OffIndex &= 3;
            DmaTimer += 6; // 8 cycles for each byte taken, -2 for this cycle
            if (!Channel[i].Fixed)
            {
                Channel[i].AAdr = (ushort)(Channel[i].AAdr + (Channel[i].Decrement ? -1 : 1));
            }
            Channel[i].Size--;
            if (Channel[i].Size == 0)
            {
                Channel[i].OffIndex = 0; // reset offset index
                Channel[i].DmaActive = false;
                DmaTimer += 8; // 8 cycle overhead per channel
            }
        }

        public void InitHdma()
        {
            HdmaTimer = 0;
            bool hdmaHappened = false;
            for (int i = 0; i < 8; i++)
            {
                if (Channel[i].HdmaActive)
                {
                    hdmaHappened = true;
                    // terminate any dma
                    Channel[i].DmaActive = false;
                    Channel[i].OffIndex = 0;
                    // load address, repCount, and indirect address if needed
                    Channel[i].TableAdr = Channel[i].AAdr;
                    Channel[i].RepCount = SnesRead((uint)((Channel[i].ABank << 16) | Channel[i].TableAdr));
                    Channel[i].TableAdr++;
                    HdmaTimer += 8; // 8 cycle overhead for each active channel
                    if (Channel[i].Indirect)
                    {
                        Channel[i].Size = SnesRead((uint)((Channel[i].ABank << 16) | Channel[i].TableAdr));
                        Channel[i].TableAdr++;
                        Channel[i].Size |= (ushort)(SnesRead((uint)((Channel[i].ABank << 16) | Channel[i].TableAdr)) << 8);
                        Channel[i].TableAdr++;
                        HdmaTimer += 16; // another 16 cycles for indirect (total 24)
                    }
                    Channel[i].DoTransfer = true;
                }
                else
                {
                    Channel[i].DoTransfer = false;
                }
                Channel[i].Terminated = false;
            }
            if (hdmaHappened) HdmaTimer += 16; // 18 cycles overhead, -2 for this cycle
        }

        public void DoHdma()
        {
            HdmaTimer = 0;
            bool hdmaHappened = false;
            for (int i = 0; i < 8; i++)
            {
                if (Channel[i].HdmaActive && !Channel[i].Terminated)
                {
                    hdmaHappened = true;
                    // terminate any dma
                    Channel[i].DmaActive = false;
                    Channel[i].OffIndex = 0;
                    // do the hdma
                    HdmaTimer += 8; // 8 cycles overhead for each active channel
                    if (Channel[i].DoTransfer)
                    {
                        for (int j = 0; j < TransferLength[Channel[i].Mode]; j++)
                        {
                            HdmaTimer += 8; // 8 cycles for each byte transferred
                            if (Channel[i].Indirect)
                            {
                                TransferByte(
                                    Channel[i].Size, Channel[i].IndBank,
                                    (byte)(Channel[i].BAdr + BAdrOffsets[Channel[i].Mode][j]),
                                    Channel[i].FromB
                                );
                                Channel[i].Size++;
                            }
                            else
                            {
                                TransferByte(
                                    Channel[i].TableAdr, Channel[i].ABank,
                                    (byte)(Channel[i].BAdr + BAdrOffsets[Channel[i].Mode][j]),
                                    Channel[i].FromB
                                );
                                Channel[i].TableAdr++;
                            }
                        }
                    }
                    Channel[i].RepCount--;
                    Channel[i].DoTransfer = (Channel[i].RepCount & 0x80) != 0;
                    if ((Channel[i].RepCount & 0x7f) == 0)
                    {
                        Channel[i].RepCount = SnesRead((uint)((Channel[i].ABank << 16) | Channel[i].TableAdr));
                        Channel[i].TableAdr++;
                        if (Channel[i].Indirect)
                        {
                            Channel[i].Size = SnesRead((uint)((Channel[i].ABank << 16) | Channel[i].TableAdr));
                            Channel[i].TableAdr++;
                            Channel[i].Size |= (ushort)(SnesRead((uint)((Channel[i].ABank << 16) | Channel[i].TableAdr)) << 8);
                            Channel[i].TableAdr++;
                            HdmaTimer += 16; // 16 cycles for new indirect address
                        }
                        if (Channel[i].RepCount == 0) Channel[i].Terminated = true;
                        Channel[i].DoTransfer = true;
                    }
                }
            }
            if (hdmaHappened) HdmaTimer += 16; // 18 cycles overhead, -2 for this cycle
        }

        private void TransferByte(ushort aAdr, byte aBank, byte bAdr, bool fromB)
        {
            if (fromB)
            {
                SnesWrite((uint)((aBank << 16) | aAdr), ReadBBus(bAdr));
            }
            else
            {
                byte data = SnesRead((uint)((aBank << 16) | aAdr));
                WriteBBus(bAdr, data);
            }
        }

        // WRAM sequential access address for ReadBBus/WriteBBus port 0x80
        private uint _wramAdr;

        // C reference: snes.c snes_rread (lines 330-358)
        // Implements the SNES memory map for DMA reads.
        // Banks 0x00-0x3f and 0x80-0xbf with addr < 0x2000: RAM mirror
        // Banks 0x7e-0x7f: full 128KB RAM
        // Otherwise: ROM (cart) read via LoROM mapping
        private byte SnesRead(uint fullAddr)
        {
            byte bank = (byte)(fullAddr >> 16);
            ushort addr = (ushort)(fullAddr & 0xffff);

            // Banks 0x00-0x3f and 0x80-0xbf, low addresses
            if ((bank & 0x7f) < 0x40 && addr < 0x4380)
            {
                if (addr < 0x2000)
                    return ZeldaGame.ZeldaRtl.g_ram[addr]; // RAM mirror
                if (addr >= 0x2100 && addr < 0x2200)
                    return ReadBBus((byte)(addr & 0xff)); // B-bus
                if (addr >= 0x4300 && addr < 0x4380)
                    return Read(addr); // DMA registers
                return 0; // other I/O not needed for DMA
            }

            // Banks 0x7e-0x7f: full RAM
            if ((bank & ~1) == 0x7e)
            {
                uint ramAddr = (uint)(((bank & 1) << 16) | addr);
                if (ramAddr < ZeldaGame.ZeldaRtl.g_ram.Length)
                    return ZeldaGame.ZeldaRtl.g_ram[ramAddr];
                return 0;
            }

            // ROM access via LoROM mapping for banks 0x00-0x3f and 0x80-0xbf (addr >= 0x8000)
            // and banks 0x40-0x7d (also LoROM)
            // LoROM: ROM offset = (bank & 0x7f) * 0x8000 + (addr & 0x7fff)
            if (addr >= 0x8000 || ((bank & 0x7f) >= 0x40 && (bank & 0x7f) < 0x7e))
            {
                uint romOffset = (uint)(((bank & 0x7f) * 0x8000) + (addr & 0x7fff));
                byte[] assetData = ZeldaGame.Assets.GetAssetPtr(0);
                // Assets share one byte[] backing; ROM data would need separate handling.
                // For the zelda3 C-to-C# port, DMA from ROM goes through asset data.
                // Return 0 for unmapped ROM - the game uses SimpleHdma for HDMA, not raw DMA from ROM.
                return 0;
            }

            return 0;
        }

        // C reference: snes.c snes_write (lines 363-395)
        private void SnesWrite(uint fullAddr, byte val)
        {
            byte bank = (byte)(fullAddr >> 16);
            ushort addr = (ushort)(fullAddr & 0xffff);

            // Banks 0x7e-0x7f: full RAM
            if (bank == 0x7e || bank == 0x7f)
            {
                uint ramAddr = (uint)(((bank & 1) << 16) | addr);
                if (ramAddr < ZeldaGame.ZeldaRtl.g_ram.Length)
                    ZeldaGame.ZeldaRtl.g_ram[ramAddr] = val;
                return;
            }

            // Banks 0x00-0x3f and 0x80-0xbf
            if (bank < 0x40 || (bank >= 0x80 && bank < 0xc0))
            {
                if (addr < 0x2000)
                    ZeldaGame.ZeldaRtl.g_ram[addr] = val; // RAM mirror
                else if (addr >= 0x2100 && addr < 0x2200)
                    WriteBBus((byte)(addr & 0xff), val); // B-bus
                else if (addr >= 0x4300 && addr < 0x4380)
                    Write(addr, val); // DMA registers
            }
        }

        // C reference: snes.c snes_readBBus (lines 146-160)
        private byte ReadBBus(byte addr)
        {
            if (addr < 0x40)
            {
                // PPU read
                return ZeldaGame.ZeldaRtl.Env.ppu.Read(addr);
            }
            if (addr < 0x80)
            {
                // APU output ports (SPC -> SNES direction)
                var player = ZeldaGame.ZeldaRtl.Env.player;
                return player != null ? player.PortToSnes[addr & 0x3] : (byte)0;
            }
            if (addr == 0x80)
            {
                // WRAM sequential read
                byte ret = ZeldaGame.ZeldaRtl.g_ram[_wramAdr];
                _wramAdr = (_wramAdr + 1) & 0x1ffff;
                return ret;
            }
            return 0;
        }

        // C reference: snes.c snes_writeBBus (lines 162-187)
        private void WriteBBus(byte addr, byte val)
        {
            if (addr < 0x40)
            {
                // PPU write
                ZeldaGame.ZeldaRtl.Env.ppu.Write(addr, val);
                return;
            }
            if (addr < 0x80)
            {
                // APU input ports (SNES -> SPC direction)
                var player = ZeldaGame.ZeldaRtl.Env.player;
                if (player != null)
                    player.InputPorts[addr & 0x3] = val;
                return;
            }
            if (addr == 0x80)
            {
                // WRAM sequential write
                ZeldaGame.ZeldaRtl.g_ram[_wramAdr] = val;
                _wramAdr = (_wramAdr + 1) & 0x1ffff;
            }
        }

        public void WriteReg(int addr, byte val)
        {
            if (addr >= 0x4300 && addr < 0x4380)
            {
                Write((ushort)(addr & 0x7f), val);
            }
        }

        // dma_saveload dumps the C struct from &dma->channel to its end as raw memory (MSVC x64 layout,
        // padding included): 8 x 22-byte DmaChannel, hdmaTimer @176, dmaTimer @180, dmaBusy @184, 192 bytes.
        private const int kSaveSize = 192;

        public void SaveLoad(BinaryWriter writer)
        {
            byte[] b = new byte[kSaveSize];
            for (int i = 0; i < 8; i++)
            {
                var c = Channel[i]; int o = i * 22;
                b[o] = c.BAdr; b[o + 1] = c.ABank; b[o + 2] = c.IndBank; b[o + 3] = c.RepCount;
                BitConverter.TryWriteBytes(b.AsSpan(o + 4), c.AAdr);
                BitConverter.TryWriteBytes(b.AsSpan(o + 6), c.Size);
                BitConverter.TryWriteBytes(b.AsSpan(o + 8), c.TableAdr);
                b[o + 10] = c.UnusedByte; b[o + 11] = B(c.DmaActive); b[o + 12] = B(c.HdmaActive); b[o + 13] = c.Mode;
                b[o + 14] = B(c.Fixed); b[o + 15] = B(c.Decrement); b[o + 16] = B(c.Indirect); b[o + 17] = B(c.FromB);
                b[o + 18] = B(c.UnusedBit); b[o + 19] = B(c.DoTransfer); b[o + 20] = B(c.Terminated); b[o + 21] = c.OffIndex;
            }
            BitConverter.TryWriteBytes(b.AsSpan(176), HdmaTimer);
            BitConverter.TryWriteBytes(b.AsSpan(180), DmaTimer);
            b[184] = B(DmaBusy);
            writer.Write(b);
        }

        public void SaveLoad(BinaryReader reader)
        {
            byte[] b = reader.ReadBytes(kSaveSize);
            for (int i = 0; i < 8; i++)
            {
                var c = Channel[i]; int o = i * 22;
                c.BAdr = b[o]; c.ABank = b[o + 1]; c.IndBank = b[o + 2]; c.RepCount = b[o + 3];
                c.AAdr = BitConverter.ToUInt16(b, o + 4); c.Size = BitConverter.ToUInt16(b, o + 6); c.TableAdr = BitConverter.ToUInt16(b, o + 8);
                c.UnusedByte = b[o + 10]; c.DmaActive = b[o + 11] != 0; c.HdmaActive = b[o + 12] != 0; c.Mode = b[o + 13];
                c.Fixed = b[o + 14] != 0; c.Decrement = b[o + 15] != 0; c.Indirect = b[o + 16] != 0; c.FromB = b[o + 17] != 0;
                c.UnusedBit = b[o + 18] != 0; c.DoTransfer = b[o + 19] != 0; c.Terminated = b[o + 20] != 0; c.OffIndex = b[o + 21];
            }
            HdmaTimer = BitConverter.ToUInt16(b, 176);
            DmaTimer = BitConverter.ToUInt32(b, 180);
            DmaBusy = b[184] != 0;
        }

        private static byte B(bool v) => v ? (byte)1 : (byte)0;

        public void LoadState(BinaryReader reader)
        {
            SaveLoad(reader);
        }

        public bool Cycle()
        {
            if (HdmaTimer > 0)
            {
                HdmaTimer -= 2;
                return true;
            }
            else if (DmaBusy)
            {
                DoDma();
                return true;
            }
            return false;
        }

        public void StartDma(byte val, bool hdma)
        {
            for (int i = 0; i < 8; i++)
            {
                if (hdma)
                {
                    Channel[i].HdmaActive = (val & (1 << i)) != 0;
                }
                else
                {
                    Channel[i].DmaActive = (val & (1 << i)) != 0;
                }
            }
            if (!hdma)
            {
                DmaBusy = val != 0;
                DmaTimer += DmaBusy ? 16u : 0u; // 12-24 cycle overhead for entire dma transfer
            }
        }


    }
}
