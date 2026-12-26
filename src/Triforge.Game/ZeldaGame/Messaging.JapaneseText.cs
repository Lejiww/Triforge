using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

public static partial class Messaging
{
    /// <summary>
    /// After loading a state saved by another version of the game (a test's reference save): the text's tables this
    /// version builds in RAM at boot, built again (Japan 1.0: its message pointers and glyph offsets, $7F71C0 and
    /// $7F5B00; another version: its message pointers, its own text's places).
    /// </summary>
    public static void RebuildTextTablesAfterForeignState()
    {
        if (JapaneseText.On)
            JapaneseText.Intro_CreateTextPointers();
        else
            Ending.Text_GenerateMessagePointers();
    }

    /// <summary>
    /// CodeDifference.JapaneseText: the Japanese version's text engine (Japan 1.0, jpdasm bank 0E:EE10-0E:FD7D,
    /// 1C:F37A), routine by routine and named after jpdasm's labels. The game's data holds, for it (language "ja",
    /// dialogue flags 4): dialogue_blk index 0 = bank 1C's message bytes from 1C:8000 to 1C:F356 exactly, index 1 =
    /// for each of the C's (USA) message numbers its Japanese number (0xFFFF: none); dialogue_font_blk index 0 =
    /// TextGFX (0E:8000), index 1 = TextCharMasks (0E:B844, 5 bytes per glyph).
    /// <para>RAM, as the Japanese code keeps it: $7F71C0 the message pointers (bank 1C addresses), $7F5B00 the glyph
    /// offsets into TextGFX, $7F1200 the parsed message, $7F0000-$7F077F the text area's pixels (20x6 2bpp tiles,
    /// 0x140 bytes a tile row), $7EBFC0 the decompressed glyph, $7F1F80 the glyph's right columns made a tile,
    /// $7E2000-$7E5FFF the menus' 8-pixel font sheet; $1CD9 the parse buffer's index, $1CDD both the message's read
    /// index (while parsing) and the drawing position in tiles, $1CE6 the pixel offset in that tile. The direct page
    /// scratch ($00-$0F) the routines use is not written.</para>
    /// <para>The message number: the game's code (the C) writes the USA's numbers into dialogue_message_index ($1CF0)
    /// and reads them back (Fairy_CheckIfTouchable, the sprites that show it again), so $1CF0 keeps the C's number and
    /// RenderText_ParseMessage turns it into the Japanese one as it reads ($1CF0 differs from the Japanese RAM there).
    /// The numbers the Japanese code writes itself (the death menu's 3, the choices' 1/2, 6-8, 9/10) are the same in
    /// both lists. Mods' messages (IStoryRules.CustomMessageText) are written in the USA's codes: here a message the
    /// Japanese list has shows its own text, any other shows an empty box.</para>
    /// </summary>
    internal static class JapaneseText
    {
        /// <summary>The Japanese engine plays: the code has the difference and the data holds the Japanese text
        /// (its format; --TF_CODEVERSION=jp10 on other data keeps the C's engine).</summary>
        public static bool On => GameCode.Has(CodeDifference.JapaneseText) && (ZeldaRtl.Env.dialogue_flags & 4) != 0;

        private const int kMessagePointers = 0x171c0;  // $7F71C0
        private const int kGlyphOffsets = 0x15b00;     // $7F5B00
        private const int kParseBuffer = 0x11200;      // $7F1200
        private const int kPixels = 0x10000;           // $7F0000
        private const int kGlyph = 0xbfc0;             // $7EBFC0
        private const int kRightTile = 0x11f80;        // $7F1F80
        private const int kFontSheet = 0x2000;         // $7E2000
        private const int kMessageData = 0x8000;       // Message_Data, 1C:8000
        private const int kMessageDataEnd = 0xf356;    // MessageDataEnd, 1C:F356

        private static ushort W(int a) => (ushort)(g_ram[a] | g_ram[a + 1] << 8);
        private static void SetW(int a, int v) { g_ram[a] = (byte)v; g_ram[a + 1] = (byte)(v >> 8); }

        /// <summary>$1CE6 written as a word (the routines that write it 16-bit clear $1CE7 too).</summary>
        private static void SetPixelOffsetW(int v) => SetW(0x1ce6, v);

        /// <summary>Where a mod's text is read from (port: past bank 1C, the parser's source when a mod gives the message).</summary>
        private const int kCustomMessage = 0x1000000;
        private static byte[] s_customMessage;

        /// <summary>A byte of bank 1C's messages (1C:8000 on); past them the ROM's free space (0xFF). A mod's text (its
        /// bytes in this format, JapaneseMessages.Encode) at kCustomMessage.</summary>
        private static byte MessageByte(int addr)
        {
            if (addr >= kCustomMessage)
                return addr - kCustomMessage < s_customMessage?.Length ? s_customMessage[addr - kCustomMessage] : (byte)0xfb;
            MemBlk m = FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 0);
            int i = addr - kMessageData;
            return i >= 0 && i < m.size ? m.ptr[m.offset + i] : (byte)0xff;
        }

        private static ushort MessageWord(int addr) => (ushort)(MessageByte(addr) | MessageByte(addr + 1) << 8);

        // ---- Tables (bank 0E / 1C) ----

        /// <summary>TextCommandLengths (1C:F356), by byte - 0xF5.</summary>
        private static readonly byte[] kTextCommandLengths = { 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 1 };

        /// <summary>ExtendedTextCommandLengths (1C:F361), by xx - 0x68; 0xFF: a parameter follows. CreateMessagePointers
        /// reads it as a word and tests its high byte, the entry of xx - 0x67: so 6B-6E and 77-7A, as the parser.</summary>
        private static readonly byte[] kExtendedTextCommandLengths = {
            0x00, 0x00, 0x00, 0x00, 0xff, 0xff, 0xff, 0xff, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0xff, 0xff, 0xff, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00,
        };

        /// <summary>RenderText_TextPosition (0E:FD3E) and the words after it (ClearStripeDRILL, ClearTileFill,
        /// LinePositions), which a position past 1 would read.</summary>
        private static readonly ushort[] kTextPosition = { 0x6125, 0x6244, 0x2e42, 0x387f, 0x0000, 0x0028, 0x0050 };

        /// <summary>RenderText_LinePositions (0E:FD46) and Command7CTiles' first word after it.</summary>
        private static readonly ushort[] kLinePositions = { 0x0000, 0x0028, 0x0050, 0x24b8 };

        /// <summary>Command7CTiles (0E:FD4C), Command7BTiles (0E:FD54), then what follows them in the ROM
        /// (RenderText_WaitTimers, RenderText_MaskerThing, free space).</summary>
        private static readonly ushort[] kCommandTiles = {
            0x24b8, 0x24ba, 0x24bc, 0x24be, 0x24b8, 0x24ba, 0x24bc, 0x24be,
            0x001f, 0x003f, 0x005e, 0x007d, 0x009c, 0x00bc, 0x00db, 0x00fa,
            0x0119, 0x0139, 0x0158, 0x0177, 0x0196, 0x01b6, 0x01d5, 0x01f4, 0x0308,
        };

        private static ushort CommandTile(int byteOffset) =>
            byteOffset >> 1 < kCommandTiles.Length ? kCommandTiles[byteOffset >> 1] : (ushort)0xffff;

        /// <summary>RenderText_WaitTimers (0E:FD5C).</summary>
        private static readonly ushort[] kWaitTimers = {
            0x001f, 0x003f, 0x005e, 0x007d, 0x009c, 0x00bc, 0x00db, 0x00fa,
            0x0119, 0x0139, 0x0158, 0x0177, 0x0196, 0x01b6, 0x01d5, 0x01f4,
        };

        /// <summary>RenderText_MaskerThing (0E:FD7C): a glyph's left part is 8 pixels wide, its right part 3.</summary>
        private static readonly byte[] kMaskerThing = { 8, 3 };

        /// <summary>RenderText_DrawSingleChar's masks (0E:F479), by width.</summary>
        private static readonly byte[] kDrawMasks = { 0xff, 0x7f, 0x3f, 0x1f, 0x0f, 0x07, 0x03, 0x01, 0x00 };

        /// <summary>RenderText_Choose2LowOr3's arrow messages (0E:F700).</summary>
        private static readonly ushort[] kChoose2ArrowMessages = { 1, 2 };
        /// <summary>Choose3_ArrowMessageID (0E:F867).</summary>
        private static readonly ushort[] kChoose3ArrowMessages = { 6, 7, 8 };
        /// <summary>RenderText_Choose1or2's messages (0E:F8E1).</summary>
        private static readonly ushort[] kChoose1or2Messages = { 9, 10 };

        /// <summary>SaveFileOffsets (00:848A) read at the save slot ($701FFE): its word and the next ones.</summary>
        private static readonly ushort[] kSaveFileOffsets = { 0x0000, 0x0000, 0x0500, 0x0a00 };

        // ==================== At boot ====================

        /// <summary>Intro_CreateTextPointers (02:8022) without the palettes it falls into.</summary>
        public static void Intro_CreateTextPointers()
        {
            BuildSomeTextMasks();
            CreateMessagePointers();
        }

        /// <summary>BuildSomeTextMasks (0E:FCB2): each glyph's offset in TextGFX, $7F5B00 (0x201 words): the sum of
        /// the bits of the masks before it.</summary>
        public static void BuildSomeTextMasks()
        {
            MemBlk masks = FindIndexInMemblk(ZeldaRtl.Env.dialogue_font_blk, 1);
            SetW(kGlyphOffsets, 0);
            for (int c = 0, x = 0; c < 0x200; c++, x += 5)
            {
                int n = W(kGlyphOffsets + c * 2);
                for (int i = 0; i < 5; i++)
                {
                    int m = x + i < masks.size ? masks.ptr[masks.offset + x + i] : 0;
                    for (; m != 0; m &= m - 1)
                        n++;
                }
                SetW(kGlyphOffsets + c * 2 + 2, n);
            }
        }

        /// <summary>CreateMessagePointers (1C:F37A): the bank 1C address of each message, $7F71C0, walking the bytes
        /// by their lengths up to MessageDataEnd.</summary>
        public static void CreateMessagePointers()
        {
            int p = kMessageData;
            SetW(kMessagePointers, p);
            int n = 0;
            for (;;)
            {
                int start = p;
                int b = MessageByte(p);
                int y = b >= 0xf6 ? b : 0xf5;
                p = (ushort)(p + kTextCommandLengths[y - 0xf5]);
                if (y == 0xfe)
                {
                    y = MessageByte(start + 1);
                    int e = y - 0x67;
                    if (e >= 0 && e < kExtendedTextCommandLengths.Length && (kExtendedTextCommandLengths[e] & 0x80) != 0)
                        p = (ushort)(p + 1);
                }
                if (y != 0xfb)
                {
                    if (p - kMessageData < FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 0).size)
                        continue;
                    p = kMessageDataEnd;   // port: past the data (another data's bytes): stop there
                }
                n += 2;
                SetW(kMessagePointers + n, p);
                if (p == kMessageDataEnd || n >= 0x400)
                    break;
            }
        }

        // ==================== RenderText (0E:EE10) ====================

        /// <summary>RenderText's three states on $1CD8.</summary>
        public static void RenderText()
        {
            switch (messaging_module)
            {
                case 0: RenderText_Initialize(); break;
                case 1: RenderText_Draw(); break;
                case 2: RenderText_PostDeathSaveOptions(); break;
            }
        }

        /// <summary>RenderText_PostDeathSaveOptions (0E:EE25): message 3 drawn at once at 0x61E8.</summary>
        public static void RenderText_PostDeathSaveOptions()
        {
            dialogue_message_index = 3;
            RenderText_Initialize_IgnoreAttract();
            text_msgbox_topleft = 0x61e8;
            text_render_state = 2;
            for (int i = 0; i < 5; i++)
                RenderText_Draw();
        }

        /// <summary>RenderText_Initialize (0E:EE53).</summary>
        private static void RenderText_Initialize()
        {
            if (main_module_index == 0x14)
                ResetHUDPalettes4and5();
            Attract_DecompressStoryGFX();
            RenderText_Initialize_IgnoreAttract();
        }

        /// <summary>RenderText_Initialize_IgnoreAttract (0E:EE63): RenderText_InitialSettings (0E:FD07, the same 32
        /// bytes as the C's) to $1CD0, the window's place, the message parsed, the pixels cleared.</summary>
        private static void RenderText_Initialize_IgnoreAttract()
        {
            for (int i = 0; i < 32; i++)
                g_ram[0x1cd0 + i] = (byte)kText_InitializationData[i];
            RenderText_SetDefaultWindowPosition();
            RenderText_ParseMessage();
            RenderText_EmptyBuffer();
            dialogue_msg_read_pos = 0;
            nmi_subroutine_index = 2;
            nmi_disable_core_updates = 2;
        }

        // ---- The parser (0E:EE86) ----

        /// <summary>The Japanese number of the C's message number $1CF0, or -1 (none: a mod's own message).</summary>
        private static int JapaneseMessageNumber(int us)
        {
            MemBlk numbers = FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 1);
            if (us * 2 + 1 >= numbers.size)
                return -1;
            int n = numbers.ptr[numbers.offset + us * 2] | numbers.ptr[numbers.offset + us * 2 + 1] << 8;
            return n == 0xffff ? -1 : n;
        }

        /// <summary>RenderText_ParseMessage (0E:EE86): the message's bytes into $7F1200 - a character as the word
        /// [0x00, code], a kanji (FD nn) as [0x01, nn], F6-FA as the commands 73-76 and 7E, FC nn as [7A, nn], FE xx
        /// as below - ended by the word 0x7F7F (written first too).</summary>
        private static void RenderText_ParseMessage()
        {
            int msg = JapaneseMessageNumber(dialogue_message_index);
            SetW(kParseBuffer, 0x7f7f);
            int y = 0, x = 0;
            dialogue_msg_read_pos = 0;
            dialogue_msg_src_offs = 0;
            s_customMessage = GameHost.Story.CustomMessageText(dialogue_message_index);   // port: a mod's text first
            if (s_customMessage == null && msg < 0)
                return;   // port: no Japanese text for that number: an empty message
            int src = s_customMessage != null ? kCustomMessage : W(kMessagePointers + msg * 2);
            for (;;)
            {
                int b = MessageByte(src + y);
                if (b < 0xf6 || b == 0xff)
                {
                    SetW(kParseBuffer + x, b << 8);
                    dialogue_msg_src_offs = (ushort)++y;
                    x += 2;
                    dialogue_msg_read_pos = (ushort)x;
                    continue;
                }
                switch (b)
                {
                    case 0xfd:   // kanji
                        SetW(kParseBuffer + x, MessageWord(src + y) & 0xff01);
                        y += 2;
                        dialogue_msg_src_offs = (ushort)y;
                        x += 2;
                        dialogue_msg_read_pos = (ushort)x;
                        break;
                    case 0xfb:   // end of message
                        SetW(kParseBuffer + x, 0x7f7f);
                        return;
                    case 0xf6: case 0xf7: case 0xf8: case 0xf9: case 0xfa:
                        g_ram[kParseBuffer + x] = (byte)(b == 0xfa ? 0x7e : b - 0xf6 + 0x73);
                        dialogue_msg_src_offs = (ushort)++y;
                        dialogue_msg_read_pos = (ushort)++x;
                        break;
                    case 0xfc:   // text speed
                        SetW(kParseBuffer + x, MessageWord(src + y) & 0xff00 | 0x7a);
                        y += 2;
                        x += 2;
                        dialogue_msg_read_pos = (ushort)x;
                        dialogue_msg_src_offs = (ushort)y;
                        break;
                    default:     // FE: extended command
                        dialogue_msg_src_offs = (ushort)++y;
                        ParseText_ExtendedCommand(src, MessageByte(src + y));
                        x = dialogue_msg_read_pos;
                        y = dialogue_msg_src_offs;
                        break;
                }
            }
        }

        /// <summary>ParseText_ExtendedCommand (0E:EF7D): FE xx by xx (0x67-0x7F).</summary>
        private static void ParseText_ExtendedCommand(int src, int xx)
        {
            switch (xx)
            {
                case 0x6a: ParseText_WritePlayerName(); break;
                case 0x6b: ParseText_SetWindowType(src); break;
                case 0x6c: ParseText_WriteBCD(src); break;
                case 0x6d: ParseText_SetWindowPosition(src); break;
                case 0x6e: case 0x77: case 0x78: case 0x79: case 0x7a: ParseText_IgnoreParameter(src); break;
                default: ParseText_IgnoreCommand(src); break;   // 67-69, 6F-76, 7B-7F (port: others too)
            }
        }

        /// <summary>ParseText_IgnoreCommand (0E:EFB7): the command byte alone.</summary>
        private static void ParseText_IgnoreCommand(int src)
        {
            int x = dialogue_msg_read_pos, y = dialogue_msg_src_offs;
            g_ram[kParseBuffer + x] = MessageByte(src + y);
            dialogue_msg_read_pos = (ushort)(x + 1);
            dialogue_msg_src_offs = (ushort)(y + 1);
        }

        /// <summary>ParseText_IgnoreParameter (0E:EFD0): the command and its parameter.</summary>
        private static void ParseText_IgnoreParameter(int src)
        {
            int x = dialogue_msg_read_pos, y = dialogue_msg_src_offs;
            SetW(kParseBuffer + x, MessageWord(src + y));
            dialogue_msg_read_pos = (ushort)(x + 2);
            dialogue_msg_src_offs = (ushort)(y + 2);
        }

        /// <summary>ParseText_WritePlayerName (0E:EFE9): the save's 4 name words (SRAM $3D9, the slot's offset),
        /// each tile number made a font code ((a &amp; 0x0F) | (a &gt;&gt; 1 &amp; 0xFFF0), 0xCC a space), written as
        /// characters; the spaces at the end taken back.</summary>
        private static void ParseText_WritePlayerName()
        {
            int slot = srm_var1;
            int offs = (slot & 1) == 0 && slot >> 1 < kSaveFileOffsets.Length ? kSaveFileOffsets[slot >> 1] : 0;
            var v = new ushort[4];
            for (int i = 0; i < 4; i++)
            {
                int a = BitConverter.ToUInt16(sram, 0x3d9 + offs + i * 2);
                ushort c = swap16((ushort)(a & 0x000f | a >> 1 & 0xfff0));
                v[i] = c == 0xcc00 ? (ushort)0xff00 : c;
            }
            int x = dialogue_msg_read_pos + 8;
            dialogue_msg_src_offs++;
            for (int i = 0; i < 4; i++)
                SetW(kParseBuffer + x - 8 + i * 2, v[i]);
            for (int i = 3; i >= 0 && v[i] == 0xff00; i--)
                x -= 2;
            dialogue_msg_read_pos = (ushort)x;
        }

        /// <summary>ParseText_SetWindowType (0E:F09D): $1CD4 = the parameter; no entry.</summary>
        private static void ParseText_SetWindowType(int src)
        {
            int y = dialogue_msg_src_offs + 1;
            text_render_state = MessageByte(src + y);
            dialogue_msg_src_offs = (ushort)(y + 1);
        }

        /// <summary>ParseText_WriteBCD (0E:F0AF): the digit nn of $1CF2 (nn / 2, an odd nn its high nibble) as the
        /// character 0xA0 + digit.</summary>
        private static void ParseText_WriteBCD(int src)
        {
            int x = dialogue_msg_read_pos, y = dialogue_msg_src_offs;
            int nn = MessageByte(src + y + 1);
            dialogue_msg_src_offs = (ushort)(y + 2);
            if ((nn & 1) != 0 && PondGifts.Hundreds(nn >> 1) is > 0 and var h)   // port: the pond's big gifts, three digits
            {
                SetW(kParseBuffer + x, (h | 0xa0) << 8);
                x += 2;
            }
            int v = W(0x1cf2 + (nn >> 1));
            if ((nn & 1) != 0)
                v >>= 4;
            SetW(kParseBuffer + x, (v & 0x0f | 0xa0) << 8);
            dialogue_msg_read_pos = (ushort)(x + 2);
        }

        /// <summary>ParseText_SetWindowPosition (0E:F0E0): $1CD2 = RenderText_TextPosition[nn]; no entry.</summary>
        private static void ParseText_SetWindowPosition(int src)
        {
            int y = dialogue_msg_src_offs + 1;
            int nn = MessageByte(src + y);
            text_msgbox_topleft = nn < kTextPosition.Length ? kTextPosition[nn] : kTextPosition[0];
            dialogue_msg_src_offs = (ushort)(y + 1);
        }

        // ---- The window (0E:F0F8) ----

        /// <summary>RenderText_Draw (0E:F0F8): the window's five states on $1CD4.</summary>
        private static void RenderText_Draw()
        {
            switch (text_render_state)
            {
                case 0: RenderText_InitializeWindow(); break;
                case 1: RenderText_DrawBorderEdges(); break;
                case 2: RenderText_DrawCharacterTilemap(); break;
                case 3: RenderText_DrawMessageCharacters(); break;
                case 4: RenderText_FinalizeWindow(); break;
            }
        }

        /// <summary>RenderText_SetDrawParameters (0EFBE8): $1CD0 = $1CD2.</summary>
        private static void RenderText_SetDrawParameters() => text_msgbox_topleft_copy = text_msgbox_topleft;

        /// <summary>RenderText_DrawBorderRow (0E:FBF7): one row of the border as a stripe at $1002+x: 23 tiles
        /// (header 0x2D00; the C's 24), a corner, 21 middles, a corner (RenderText_BorderTiles from byte y).</summary>
        private static int RenderText_DrawBorderRow(int x, int y)
        {
            int a = text_msgbox_topleft_copy;
            SetW(0x1002 + x, swap16((ushort)a)); x += 2;
            text_msgbox_topleft_copy = (ushort)(a + 0x20);
            SetW(0x1002 + x, 0x2d00); x += 2;
            SetW(0x1002 + x, kText_BorderTiles[y >> 1]); x += 2;
            y += 2;
            for (int i = 0; i < 0x15; i++)
            {
                SetW(0x1002 + x, kText_BorderTiles[y >> 1]); x += 2;
            }
            y += 2;
            SetW(0x1002 + x, kText_BorderTiles[y >> 1]); x += 2;
            return x;
        }

        /// <summary>RenderText_InitializeWindow (0E:F109): the whole border at once.</summary>
        private static void RenderText_InitializeWindow()
        {
            RenderText_SetDrawParameters();
            int x = RenderText_DrawBorderRow(0, 0);
            for (int i = 0; i < 6; i++)
                x = RenderText_DrawBorderRow(x, 6);
            x = RenderText_DrawBorderRow(x, 12);
            SetW(0x1002 + x, 0xffff);
            nmi_load_bg_from_vram = 1;
            text_render_state = 2;
        }

        /// <summary>RenderText_DrawBorderEdges (0E:F138): the border one row a frame ($1CD7).</summary>
        private static void RenderText_DrawBorderEdges()
        {
            nmi_load_bg_from_vram = 1;
            byte a = text_incremental_state;
            if (a != 0)
                a = (byte)(a < 7 ? 1 : 2);
            int x;
            switch (a)
            {
                case 0:   // RenderText_DrawBorderEdgeTop
                    RenderText_SetDrawParameters();
                    x = RenderText_DrawBorderRow(0, 0);
                    SetW(0x1002 + x, 0xffff);
                    text_incremental_state++;
                    break;
                case 1:   // RenderText_DrawBorderEdgeMiddle
                    x = RenderText_DrawBorderRow(0, 6);
                    SetW(0x1002 + x, 0xffff);
                    text_incremental_state++;
                    break;
                default:  // RenderText_DrawBorderEdgeBottom
                    x = RenderText_DrawBorderRow(0, 12);
                    SetW(0x1002 + x, 0xffff);
                    text_incremental_state++;
                    text_render_state = 2;
                    break;
            }
        }

        /// <summary>RenderText_DrawCharacterTilemap (0E:F19C).</summary>
        private static void RenderText_DrawCharacterTilemap()
        {
            RenderText_BuildCharacterTilemap();
            text_render_state++;
        }

        /// <summary>RenderText_BuildCharacterTilemap (0E:FC38): the text area's 120 tiles (0x3980 on) into $1300,
        /// counted in $1CE2.</summary>
        private static void RenderText_BuildCharacterTilemap()
        {
            text_tilemap_cur = (ushort)(0x387f & 0xff00 | 0x0180);
            for (int x = 0; x < 0xf0; x += 2)
                SetW(0x1300 + x, text_tilemap_cur++);
            RenderText_DrawACharacter();
        }

        /// <summary>RenderText_DrawACharacter (0E:FC5F): the text area's tilemap ($1300) as 6 stripes of 20 tiles
        /// at the window's place + 0x22.</summary>
        private static void RenderText_DrawACharacter()
        {
            RenderText_SetDrawParameters();
            text_msgbox_topleft_copy += 0x22;
            int x = 0, y = 0;
            for (int row = 0; row < 6; row++)
            {
                SetW(0x1002 + x, swap16(text_msgbox_topleft_copy)); x += 2;
                text_msgbox_topleft_copy += 0x20;
                SetW(0x1002 + x, 0x2700); x += 2;
                for (int i = 0; i < 0x14; i++, x += 2, y += 2)
                    SetW(0x1002 + x, W(0x1300 + y));
            }
            SetW(0x1002 + x, 0xffff);
            nmi_load_bg_from_vram = 1;
        }

        /// <summary>RenderText_FinalizeWindow (0E:F254): the window taken away, the module given back.</summary>
        private static void RenderText_FinalizeWindow()
        {
            RenderText_SetDrawParameters();
            SetW(0x1002, swap16(text_msgbox_topleft_copy));
            SetW(0x1004, 0x2e42);   // RenderText_ClearStripeDRILL
            SetW(0x1006, 0x387f);   // RenderText_ClearTileFill
            SetW(0x1008, 0xffff);
            nmi_load_bg_from_vram = 1;
            messaging_module = 0;
            submodule_index = 0;
            main_module_index = saved_module_for_menu;
        }

        // ---- Drawing the message (0E:F1A3) ----

        /// <summary>RenderText_DrawMessageCharacters (0E:F1A3): the position $1CDD kept inside a line (lines at
        /// 0x00, 0x28, 0x50; a glyph that would pass 160 pixels goes to the next one), then the entry at $1CD9 by
        /// RenderText_HandleNextDraw. The routines that jump back to it loop here.</summary>
        private static void RenderText_DrawMessageCharacters()
        {
            for (;;)
            {
                int a = dialogue_msg_src_offs;
                if (a >= 0x63)
                {
                    a = 0;
                    SetPixelOffsetW(0);
                }
                else if (a >= 0x3b && a < 0x50)
                {
                    a = 0x50;
                    SetPixelOffsetW(0);
                }
                else if (a >= 0x13 && a < 0x28)
                {
                    a = 0x28;
                    SetPixelOffsetW(0);
                }
                dialogue_msg_src_offs = (ushort)a;
                if ((a == 0x12 || a == 0x3a || a == 0x62) && (text_next_position & 7) >= 6)
                {
                    dialogue_msg_src_offs++;
                    continue;
                }
                int k = (g_ram[kParseBuffer + dialogue_msg_read_pos] & 0x7f) - 0x66;
                if (k < 0)
                    k = 0;
                if (RenderText_HandleNextDraw(k))
                    continue;
                nmi_subroutine_index = 2;
                nmi_disable_core_updates = 2;
                return;
            }
        }

        /// <summary>RenderText_HandleNextDraw (0E:F21C): 0 a character, then the commands 67-7F. True: the routine
        /// jumps back to RenderText_DrawMessageCharacters.</summary>
        private static bool RenderText_HandleNextDraw(int k)
        {
            switch (k)
            {
                case 0x00: return RenderText_DrawCharacter();
                case 0x01: RenderText_NextImage(); break;
                case 0x02: RenderText_Choose2LowOr3(); break;
                case 0x03: RenderText_ChooseItem(); break;
                case 0x04: case 0x05: case 0x06: case 0x07: case 0x08: RenderText_IgnoreThis(); break;
                case 0x09: break;   // RenderText_Choose2HighOr3: RTS
                case 0x0a: break;   // 0x70 points into Choose3_ArrowMessageID's data; no message has it
                case 0x0b: RenderText_Choose3(); break;
                case 0x0c: RenderText_Choose1or2(); break;
                case 0x0d: RenderText_ScrollText(); break;
                case 0x0e: case 0x0f: case 0x10: RenderText_SetLine(); break;
                case 0x11: RenderText_SetColor(); break;
                case 0x12: RenderText_Wait(); break;
                case 0x13: RenderText_PlaySFX(); break;
                case 0x14: RenderText_SetSpeed(); break;
                case 0x15: RenderText_Command7B(); return true;
                case 0x16: RenderText_Command7C(); return true;
                case 0x17: RenderText_EmptyBuffer(); break;
                case 0x18: RenderText_PauseForInput(); break;
                case 0x19: RenderText_Terminate(); break;
            }
            return false;
        }

        /// <summary>RenderText_DrawCharacter (0E:F28B): by the speed counter $1CD5: 0 the whole line this frame,
        /// 1 one glyph, more one frame less to wait.</summary>
        private static bool RenderText_DrawCharacter()
        {
            switch (vwf_line_speed_cur)
            {
                case 0: return RenderText_DrawAllCharacters();
                case 1: RenderText_DrawSingleCharacter(); return false;
                default: vwf_line_speed_cur--; return false;   // RenderText_TickDownDrawDelay
            }
        }

        /// <summary>RenderText_DrawAllCharacters (0E:F2B8): one glyph, again until the end of a line.</summary>
        private static bool RenderText_DrawAllCharacters()
        {
            RenderText_DrawSingleCharacter();
            int a = dialogue_msg_src_offs;
            return !(a == 0x13 || a == 0x3b || a == 0x63);
        }

        /// <summary>RenderText_DrawSingleCharacter (0E:F2D7): the sound (not for a space), the colour into the
        /// tilemap of the 3x2 tiles the glyph covers, the glyph decompressed and pasted: its left 8 columns, then its
        /// right 3, each top and bottom; the position moved on 11 pixels.</summary>
        private static void RenderText_DrawSingleCharacter()
        {
            if (W(kParseBuffer + dialogue_msg_read_pos) != 0xff00)
                sound_effect_2 = 0x0c;
            int t = 0x1300 + dialogue_msg_src_offs * 2;
            byte color = dialogue_text_color;
            g_ram[t + 0x01] = g_ram[t + 0x03] = g_ram[t + 0x05] = color;
            g_ram[t + 0x29] = g_ram[t + 0x2b] = g_ram[t + 0x2d] = color;
            RenderText_DrawACharacter();
            RenderText_DecompressAndDrawSingle();

            RenderText_DrawSingleChar(kGlyph, 0x00, dialogue_msg_src_offs * 16, 0);
            RenderText_DrawSingleChar(kGlyph, 0x16, dialogue_msg_src_offs * 16 + 0x140, 0);
            RenderText_Advance(0);
            RenderText_UnwindAndDrawSingleChar(0x10, dialogue_msg_src_offs * 16);
            RenderText_UnwindAndDrawSingleChar(0x26, dialogue_msg_src_offs * 16 + 0x140);
            RenderText_Advance(1);
            dialogue_msg_read_pos += 2;
            vwf_line_speed_cur = vwf_line_speed;
        }

        /// <summary>The position moved on by RenderText_MaskerThing[part] pixels (0E:F350, 0E:F3B4).</summary>
        private static void RenderText_Advance(int part)
        {
            int p = kMaskerThing[part] + W(0x1ce6);
            SetPixelOffsetW(p & 7);
            dialogue_msg_src_offs = (ushort)(dialogue_msg_src_offs + ((p & 0xff) >> 3));
        }

        /// <summary>RenderText_DrawSingleChar (0E:F482): 16 bytes of a tile (8 rows, 2 planes) pasted at pixel
        /// offset $1CE6 into the pixels at dst and the tile after (+16): cleared by the part's mask, then OR-ed.</summary>
        private static void RenderText_DrawSingleChar(int src, int srcOff, int dst, int part)
        {
            int mask = kDrawMasks[kMaskerThing[part]] << 8 | 0xff;
            int s = text_next_position & 7;
            for (int i = 0; i < 16; i++)
            {
                int m = mask, d = g_ram[src + srcOff + i] << 8;
                for (int j = 0; j < s; j++)
                {
                    m = m >> 1 | 0x8000;
                    d >>= 1;
                }
                int a = kPixels + dst + i;
                g_ram[a] = (byte)(g_ram[a] & m >> 8 | d >> 8);
                g_ram[a + 16] = (byte)(g_ram[a + 16] & m | d);
            }
        }

        /// <summary>RenderText_UnwindAndDrawSingleChar (0E:F3E5): the glyph's 3 right columns (column-major, from
        /// byte y) turned into a tile at $7F1F80 (columns in bits 7-5), pasted 3 pixels wide.</summary>
        private static void RenderText_UnwindAndDrawSingleChar(int y, int dst)
        {
            Array.Clear(g_ram, kRightTile, 16);
            y += 5;
            for (int col = 2; col >= 0; col--)
            {
                for (int plane = 1; plane >= 0; plane--)
                {
                    int a = g_ram[kGlyph + y];
                    for (int row = 7; row >= 0; row--)
                    {
                        int at = kRightTile + row * 2 + plane;
                        g_ram[at] = (byte)(g_ram[at] >> 1 | (a & 1) << 7);
                        a >>= 1;
                    }
                    y--;
                }
            }
            RenderText_DrawSingleChar(kRightTile, 0, dst, 1);
        }

        /// <summary>RenderText_DecompressAndDrawSingle (0E:F4FB): the glyph of the entry at $1CD9 into $7EBFC0 (44
        /// bytes): for each 1 bit of its 40-bit mask (TextCharMasks, the first byte's high bit first) the next byte of
        /// its data (TextGFX + $7F5B00[code]) at 4 + the bit's number, 0 elsewhere.</summary>
        private static void RenderText_DecompressAndDrawSingle()
        {
            Array.Clear(g_ram, kGlyph, 0x32);
            int code = swap16(W(kParseBuffer + dialogue_msg_read_pos)) & 0x1ff;
            MemBlk gfx = FindIndexInMemblk(ZeldaRtl.Env.dialogue_font_blk, 0);
            MemBlk masks = FindIndexInMemblk(ZeldaRtl.Env.dialogue_font_blk, 1);
            int data = W(kGlyphOffsets + code * 2);
            long bits = 0;
            for (int i = 0; i < 5; i++)
            {
                int at = code * 5 + i;
                bits = bits << 8 | (uint)(at < masks.size ? masks.ptr[masks.offset + at] : 0);
            }
            int x = 3, y = 0;
            while ((bits & 0xff_ffff_ffffL) != 0)
            {
                x++;
                bool one = (bits & 0x80_0000_0000L) != 0;
                bits = bits << 1 & 0xff_ffff_ffffL;
                if (!one)
                    continue;
                int at = (data + y) & 0xffff;
                g_ram[kGlyph + x] = at < gfx.size ? gfx.ptr[gfx.offset + at] : (byte)0xff;
                g_ram[kGlyph + x + 1] = 0;
                y++;
            }
        }

        // ---- The commands ----

        /// <summary>RenderText_NextImage (0E:F6E8): in the attract mode, the next picture's palette until its fade
        /// is over.</summary>
        private static void RenderText_NextImage()
        {
            if (main_module_index == 0x14)
            {
                LoadGfx.PaletteFilterHistory();   // PaletteFilter_AttractPlaque
                if (g_ram[0xc007] != 0)
                    return;
            }
            dialogue_msg_read_pos++;
        }

        /// <summary>The wait before a choice answers, its sound at 1 (shared by the choices, 7E and 7F).</summary>
        private static bool RenderText_ChoiceDelay()
        {
            if (text_wait_countdown2 == 0)
                return false;
            if (--text_wait_countdown2 == 1)
                sound_effect_2 = 0x24;
            return true;
        }

        /// <summary>A new message for the choice: parsed, drawn from the start.</summary>
        private static void RenderText_ParseChoice(ushort message)
        {
            sound_effect_2 = 0x20;
            dialogue_message_index = message;
            RenderText_ParseMessage();
            text_next_position = 0;
            dialogue_msg_read_pos = 0;
        }

        /// <summary>RenderText_Choose2LowOr3 (0E:F704): two choices, messages 1/2.</summary>
        private static void RenderText_Choose2LowOr3()
        {
            if (RenderText_ChoiceDelay())
                return;
            byte y = filtered_joypad_H;
            if (((y | filtered_joypad_L) & 0xc0) != 0)
            {
                sound_effect_1 = 0x2b;
                text_render_state = 4;
                return;
            }
            if ((y & 8) != 0)
            {
                if (choice_in_multiselect_box == 0)
                    return;
                choice_in_multiselect_box = 0;
            }
            else if ((y & 4) != 0)
            {
                if (choice_in_multiselect_box == 1)
                    return;
                choice_in_multiselect_box = 1;
            }
            else
                return;
            RenderText_ParseChoice(kChoose2ArrowMessages[choice_in_multiselect_box]);
        }

        /// <summary>RenderText_ChooseItem (0E:F76F): the Y item choice.</summary>
        private static void RenderText_ChooseItem()
        {
            if (text_wait_countdown2 != 0)
            {
                if (--text_wait_countdown2 == 1)
                    RenderText_FindNextItem();
                return;
            }
            if (((filtered_joypad_H | filtered_joypad_L) & 0xc0) != 0)
            {
                text_render_state = 4;
                return;
            }
            if ((filtered_joypad_H & 5) != 0)
                choice_in_multiselect_box++;
            else if ((filtered_joypad_H & 10) != 0)
            {
                choice_in_multiselect_box--;
                RenderText_FindPreviousItem();
                RenderText_DrawACharacter();
                return;
            }
            RenderText_FindNextItem();
            RenderText_DrawACharacter();
        }

        /// <summary>An item the choice stops at (0E:F7B9): not the bottle slot 0x0F, its byte above 0 and below 0x80
        /// (or, for 0x20, the next one's).</summary>
        private static bool RenderText_ItemPresent(int x)
        {
            if (x == 0x0f)
                return false;
            byte v = g_ram[0xf340 + x];
            if (v != 0 && v < 0x80)
                return true;
            return x == 0x20 && g_ram[0xf341 + x] != 0;
        }

        /// <summary>RenderText_FindPreviousItem (0E:F7AF).</summary>
        private static void RenderText_FindPreviousItem()
        {
            for (;;)
            {
                int x = choice_in_multiselect_box;
                if ((x & 0x80) != 0)
                    choice_in_multiselect_box = (byte)(x = 0x1f);
                if (RenderText_ItemPresent(x))
                {
                    RenderText_DrawSelectedItem(x);
                    return;
                }
                choice_in_multiselect_box--;
            }
        }

        /// <summary>RenderText_FindNextItem (0E:F7D4).</summary>
        private static void RenderText_FindNextItem()
        {
            for (;;)
            {
                int x = choice_in_multiselect_box;
                if (x >= 0x20)
                    choice_in_multiselect_box = (byte)(x = 0);
                if (RenderText_ItemPresent(x))
                {
                    RenderText_DrawSelectedItem(x);
                    return;
                }
                choice_in_multiselect_box++;
            }
        }

        /// <summary>RenderText_DrawSelectedItem (0E:F7FB): the item's 2x2 icon (ItemIconPointers) into the text
        /// area's tilemap at row 2-3, column 16-17 ($1370, $1398).</summary>
        private static void RenderText_DrawSelectedItem(int x)
        {
            ushort[] p = Hud.Hud_GetItemBoxPtr(x);
            int v = x == 0x20 || x == 3 ? 1 : g_ram[0xf340 + x];
            int i = (v << 3 & 0xff) >> 1;
            SetW(0x1370, p[i]);
            SetW(0x1372, p[i + 1]);
            SetW(0x1398, p[i + 2]);
            SetW(0x139a, p[i + 3]);
        }

        /// <summary>RenderText_IgnoreThis (0E:F852): the commands 6A-6E at drawing: their parameter into $1CEA (the
        /// scroll speed; only 6E reaches here).</summary>
        private static void RenderText_IgnoreThis()
        {
            int x = dialogue_msg_read_pos + 1;
            dialogue_scroll_speed = g_ram[kParseBuffer + x];
            dialogue_msg_read_pos = (ushort)(x + 1);
        }

        /// <summary>RenderText_Choose3 (0E:F86D): three choices, messages 6/7/8.</summary>
        private static void RenderText_Choose3()
        {
            if (RenderText_ChoiceDelay())
                return;
            byte y = (byte)(filtered_joypad_L & 0xc0 | filtered_joypad_H);
            if ((y & 0xd0) != 0)
            {
                sound_effect_1 = 0x2b;
                text_render_state = 4;
                return;
            }
            if ((y & 8) != 0)
            {
                byte c = (byte)(choice_in_multiselect_box - 1);
                choice_in_multiselect_box = c == 0xff ? (byte)2 : c;
            }
            else if ((y & 4) != 0)
            {
                byte c = (byte)(choice_in_multiselect_box + 1);
                choice_in_multiselect_box = c == 3 ? (byte)0 : c;
            }
            else
                return;
            RenderText_ParseChoice(kChoose3ArrowMessages[choice_in_multiselect_box % 3]);
        }

        /// <summary>RenderText_Choose1or2 (0E:F8E5): two choices, messages 9/10.</summary>
        private static void RenderText_Choose1or2()
        {
            if (RenderText_ChoiceDelay())
                return;
            byte y = (byte)(filtered_joypad_L & 0xc0 | filtered_joypad_H);
            if ((y & 0xd0) != 0)
            {
                sound_effect_1 = 0x2b;
                text_render_state = 4;
                return;
            }
            if ((y & 8) != 0)
            {
                if (choice_in_multiselect_box == 0)
                    return;
                choice_in_multiselect_box = 0;
            }
            else if ((y & 4) != 0)
            {
                if (choice_in_multiselect_box == 1)
                    return;
                choice_in_multiselect_box = 1;
            }
            else
                return;
            RenderText_ParseChoice(kChoose1or2Messages[choice_in_multiselect_box]);
        }

        /// <summary>RenderText_ScrollText (0E:F952): $1CEA + 1 passes a frame, each moving every tile one pixel row
        /// up (its last row from the tile below) and clearing the bottom tile row's last pixel row; after 16 rows,
        /// the next entry, drawing at the third line.</summary>
        private static void RenderText_ScrollText()
        {
            byte passes = dialogue_scroll_speed;
            for (;;)
            {
                for (int x = 0; x < 0x780; x += 0x10)
                {
                    int t = kPixels + x;
                    for (int j = 0; j < 14; j += 2)
                        SetW(t + j, W(t + j + 2));
                    SetW(t + 0x0e, W(t + 0x140));
                }
                for (int a = 0x64e; a <= 0x77e; a += 0x10)
                    SetW(kPixels + a, 0);
                if ((++byte_7E1CDF & 0x0f) == 0)
                {
                    dialogue_msg_read_pos++;
                    dialogue_msg_src_offs = 0x50;
                    text_next_position = 0;
                    passes = 0;
                }
                passes--;
                if ((passes & 0x80) != 0)
                    return;
            }
        }

        /// <summary>RenderText_SetLine (0E:FA21): lines 1-3 (74-76).</summary>
        private static void RenderText_SetLine()
        {
            dialogue_msg_src_offs = kLinePositions[W(kParseBuffer + dialogue_msg_read_pos) & 3];
            dialogue_msg_read_pos++;
            text_next_position = 0;
        }

        /// <summary>RenderText_SetColor (0E:FA3E): the palette bits of $1CDC.</summary>
        private static void RenderText_SetColor()
        {
            dialogue_text_color &= 0xe3;
            int x = dialogue_msg_read_pos + 1;
            dialogue_text_color |= (byte)((g_ram[kParseBuffer + x] & 7) << 2);
            dialogue_msg_read_pos = (ushort)(x + 1);
        }

        /// <summary>RenderText_Wait (0E:FA61): RenderText_WaitTimers[nn] frames; A held ends it.</summary>
        private static void RenderText_Wait()
        {
            int idx = (joypad1L_last & 0x80) != 0 ? 1 : Math.Min((int)text_wait_countdown, 2);
            switch (idx)
            {
                case 0:   // RenderText_InitializeWait, then the tick
                    text_wait_countdown = kWaitTimers[g_ram[kParseBuffer + dialogue_msg_read_pos + 1] & 0x0f];
                    text_wait_countdown--;
                    break;
                case 1:   // RenderText_TerminateWait
                    dialogue_msg_read_pos += 2;
                    g_ram[0x1ce0] = 0;
                    break;
                default:  // RenderText_TickWaitClock
                    text_wait_countdown--;
                    break;
            }
        }

        /// <summary>RenderText_PlaySFX (0E:FAAE).</summary>
        private static void RenderText_PlaySFX()
        {
            int x = dialogue_msg_read_pos + 1;
            sound_effect_2 = g_ram[kParseBuffer + x];
            dialogue_msg_read_pos = (ushort)(x + 1);
        }

        /// <summary>RenderText_SetSpeed (0E:FAC2).</summary>
        private static void RenderText_SetSpeed()
        {
            int x = dialogue_msg_read_pos + 1;
            vwf_line_speed = vwf_line_speed_cur = g_ram[kParseBuffer + x];
            dialogue_msg_read_pos = (ushort)(x + 1);
        }

        /// <summary>RenderText_Command7B (0E:FAD9): tiles 0x24B8-0x24BE into the tilemap buffer; no message has it
        /// (the parser gives it no parameter, this reads one).</summary>
        private static void RenderText_Command7B()
        {
            dialogue_msg_read_pos++;
            int a = (W(kParseBuffer + dialogue_msg_read_pos) & 0x7f) << 2;
            int y = dialogue_msg_src_offs;
            SetW(0x12d8 + y, CommandTile(8 + a));
            SetW(0x1300 + y, CommandTile(8 + a + 2));
            dialogue_msg_src_offs = (ushort)(y + 2);
            dialogue_msg_read_pos++;
        }

        /// <summary>RenderText_Command7C (0E:FB09): as 7B, two tiles wide; no message has it.</summary>
        private static void RenderText_Command7C()
        {
            dialogue_msg_read_pos++;
            int a = (W(kParseBuffer + dialogue_msg_read_pos) & 0x7f) << 3;
            int y = dialogue_msg_src_offs;
            for (int i = 0; i < 2; i++)
            {
                SetW(0x12d8 + y, CommandTile(a));
                SetW(0x1300 + y, CommandTile(a + 2));
                a += 4;
                y += 2;
            }
            dialogue_msg_src_offs = (ushort)y;
            dialogue_msg_read_pos++;
        }

        /// <summary>RenderText_EmptyBuffer (0E:FB45): the text area's pixels cleared, drawing from the start.</summary>
        private static void RenderText_EmptyBuffer()
        {
            Array.Clear(g_ram, kPixels, 0x780);
            dialogue_msg_src_offs = 0;
            dialogue_msg_read_pos++;
            text_next_position = 0;
        }

        /// <summary>RenderText_PauseForInput (0E:FB7C): wait for A/B/X/Y.</summary>
        private static void RenderText_PauseForInput()
        {
            if (RenderText_ChoiceDelay())
                return;
            if (((filtered_joypad_H | filtered_joypad_L) & 0xc0) == 0)
                return;
            dialogue_msg_read_pos++;
            text_wait_countdown2 = 0x1c;
        }

        /// <summary>RenderText_Terminate (0E:FBA7): any key closes the window.</summary>
        private static void RenderText_Terminate()
        {
            if (RenderText_ChoiceDelay())
                return;
            if ((filtered_joypad_H | filtered_joypad_L) == 0)
                return;
            text_render_state = 4;
            text_wait_countdown2 = 0x1c;
        }

        // ==================== The menus' font sheet ====================

        /// <summary>DecompressFontGFX (0E:F572): the 8-pixel font of the menus, $7E2000-$7E5FFF, from the 0x200
        /// glyphs (each through $7F1200, $7EBFC0 and $7F0000; code 0xCC, the blank, left empty): 16 codes a tile row,
        /// the top halves then the bottom halves 0x100 bytes below, so a code's tile is (c &amp; 0xF0) * 2 +
        /// (c &amp; 0x0F).</summary>
        public static void DecompressFontGFX()
        {
            int x = 0;
            dialogue_msg_read_pos = 0;
            for (int y = 0; y < 0x200; y++)
            {
                SetW(kParseBuffer, swap16((ushort)y));
                RenderText_DecompressAndDrawSingle();
                CopyDecompressedCharToTransferBuffer();
                if (y == 0xcc)
                    Array.Clear(g_ram, kPixels, 0x40);
                CopyDecompressedToFullBuffer(x);
                x++;
                if ((x & 0x0f) == 0)
                    x += 0x10;
            }
        }

        /// <summary>CopyDecompressedCharToTransferBuffer (0E:F5BC): the glyph made two 8x8 tiles ($7F0000 top,
        /// $7F0020 bottom): its left 8 columns, the 3 right ones turned into the tiles after ($7F0010, $7F0030), then
        /// everything one pixel to the left (the sheet's glyph is columns 1-8).</summary>
        private static void CopyDecompressedCharToTransferBuffer()
        {
            for (int i = 0; i < 0x10; i += 2)
            {
                SetW(kPixels + i, W(kGlyph + i));
                SetW(kPixels + 0x20 + i, W(kGlyph + 0x16 + i));
            }
            Array.Clear(g_ram, kPixels + 0x10, 0x10);
            Array.Clear(g_ram, kPixels + 0x30, 0x10);
            RotateRightColumns(kGlyph + 0x15, kPixels + 0x10);
            RotateRightColumns(kGlyph + 0x16 + 0x15, kPixels + 0x30);
            for (int x = 0x0f; x >= 0; x--)
            {
                g_ram[kPixels + x] = (byte)(g_ram[kPixels + x] << 1 | g_ram[kPixels + 0x10 + x] >> 7);
                g_ram[kPixels + 0x20 + x] = (byte)(g_ram[kPixels + 0x20 + x] << 1 | g_ram[kPixels + 0x30 + x] >> 7);
            }
        }

        /// <summary>The glyph's 3 right columns (column-major, the last plane-1 byte at src) rotated into the tile
        /// at dst, column 8 in bit 7 (0E:F615, 0E:F651).</summary>
        private static void RotateRightColumns(int src, int dst)
        {
            for (int col = 0; col < 3; col++)
            {
                for (int plane = 1; plane >= 0; plane--)
                {
                    int a = g_ram[src];
                    for (int x = 0x0e; x >= 0; x -= 2)
                    {
                        int at = dst + plane + x;
                        g_ram[at] = (byte)(g_ram[at] >> 1 | (a & 1) << 7);
                        a >>= 1;
                    }
                    src--;
                }
            }
        }

        /// <summary>CopyDecompressedToFullBuffer (0E:F6A8): the two tiles into the sheet at tile x (top) and
        /// x + 0x10 (bottom).</summary>
        private static void CopyDecompressedToFullBuffer(int x)
        {
            int d = x * 16;
            for (int i = 0; i < 0x10; i += 2)
            {
                SetW(kFontSheet + d + i, W(kPixels + i));
                SetW(kFontSheet + 0x100 + d + i, W(kPixels + 0x20 + i));
            }
        }

        /// <summary>TransferFontToVRAM (00:E596): the sheet's 0x1000 words (codes 00-FF) to VRAM 0x7000.</summary>
        public static void TransferFontToVRAM()
        {
            var vram = ZeldaRtl.Env.vram;
            for (int i = 0; i < 0x1000; i++)
                vram[0x7000 + i] = W(kFontSheet + i * 2);
        }

        /// <summary>LoadFileSelectGraphics (00:E529) after its two sprite sheets: the sheet's first 0xD00 words
        /// (codes 00-CF) to VRAM 0x7000, then sheet 0x6B's 0x300 words right after them (0x7D00).</summary>
        public static void LoadFileSelectGraphics_Font()
        {
            var vram = ZeldaRtl.Env.vram;
            for (int i = 0; i < 0xd00; i++)
                vram[0x7000 + i] = W(kFontSheet + i * 2);
            LoadGfx.Decomp_spr(g_ram, 0x14000, 0x6b);
            for (int i = 0; i < 0x300; i++)
                vram[0x7d00 + i] = W(0x14000 + i * 2);
        }
    }
}
