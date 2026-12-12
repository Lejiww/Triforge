using System;

namespace ZeldaAssetEditor.Core
{
    /// <summary>
    /// Handles SNES tile format decoding/encoding and Zelda 3 decompression.
    /// All tiles are 8x8 pixels. Supported formats: 2bpp, 3bpp, 4bpp.
    /// </summary>
    public static class SnesGraphics
    {
        /// <summary>
        /// Returns the number of bytes per 8x8 tile for a given bit depth.
        /// </summary>
        public static int BytesPerTile(int bpp)
        {
            switch (bpp)
            {
                case 2: return 16;
                case 3: return 24;
                case 4: return 32;
                default: throw new ArgumentException($"Unsupported bpp: {bpp}. Must be 2, 3, or 4.");
            }
        }

        /// <summary>
        /// Returns how many complete 8x8 tiles fit in the given data size.
        /// </summary>
        public static int TileCount(int dataSize, int bpp)
        {
            return dataSize / BytesPerTile(bpp);
        }

        /// <summary>
        /// Decode a single 2bpp tile (16 bytes) into 64 pixel values (0-3).
        /// Bit 7 of each bitplane byte corresponds to the leftmost pixel.
        /// </summary>
        public static byte[] DecodeTile2bpp(byte[] data, int offset)
        {
            var pixels = new byte[64];

            for (int row = 0; row < 8; row++)
            {
                byte bp0 = data[offset + row * 2];
                byte bp1 = data[offset + row * 2 + 1];

                for (int col = 0; col < 8; col++)
                {
                    int shift = 7 - col;
                    int val = ((bp0 >> shift) & 1)
                            | (((bp1 >> shift) & 1) << 1);
                    pixels[row * 8 + col] = (byte)val;
                }
            }

            return pixels;
        }

        /// <summary>
        /// Decode a single 3bpp tile (24 bytes) into 64 pixel values (0-7).
        /// First 16 bytes: bitplanes 0,1 interleaved. Next 8 bytes: bitplane 2.
        /// </summary>
        public static byte[] DecodeTile3bpp(byte[] data, int offset)
        {
            var pixels = new byte[64];

            for (int row = 0; row < 8; row++)
            {
                byte bp0 = data[offset + row * 2];
                byte bp1 = data[offset + row * 2 + 1];
                byte bp2 = data[offset + 16 + row];

                for (int col = 0; col < 8; col++)
                {
                    int shift = 7 - col;
                    int val = ((bp0 >> shift) & 1)
                            | (((bp1 >> shift) & 1) << 1)
                            | (((bp2 >> shift) & 1) << 2);
                    pixels[row * 8 + col] = (byte)val;
                }
            }

            return pixels;
        }

        /// <summary>
        /// Decode a single 4bpp tile (32 bytes) into 64 pixel values (0-15).
        /// First 16 bytes: bitplanes 0,1 interleaved. Next 16 bytes: bitplanes 2,3 interleaved.
        /// </summary>
        public static byte[] DecodeTile4bpp(byte[] data, int offset)
        {
            var pixels = new byte[64];

            for (int row = 0; row < 8; row++)
            {
                byte bp0 = data[offset + row * 2];
                byte bp1 = data[offset + row * 2 + 1];
                byte bp2 = data[offset + 16 + row * 2];
                byte bp3 = data[offset + 16 + row * 2 + 1];

                for (int col = 0; col < 8; col++)
                {
                    int shift = 7 - col;
                    int val = ((bp0 >> shift) & 1)
                            | (((bp1 >> shift) & 1) << 1)
                            | (((bp2 >> shift) & 1) << 2)
                            | (((bp3 >> shift) & 1) << 3);
                    pixels[row * 8 + col] = (byte)val;
                }
            }

            return pixels;
        }

        /// <summary>
        /// Encode 64 pixel values (0-3) into a 16-byte 2bpp tile.
        /// </summary>
        public static byte[] EncodeTile2bpp(byte[] pixels)
        {
            if (pixels.Length != 64)
                throw new ArgumentException("Pixel array must be exactly 64 bytes.");

            var data = new byte[16];

            for (int row = 0; row < 8; row++)
            {
                byte bp0 = 0;
                byte bp1 = 0;

                for (int col = 0; col < 8; col++)
                {
                    int val = pixels[row * 8 + col];
                    int shift = 7 - col;
                    bp0 |= (byte)(((val >> 0) & 1) << shift);
                    bp1 |= (byte)(((val >> 1) & 1) << shift);
                }

                data[row * 2] = bp0;
                data[row * 2 + 1] = bp1;
            }

            return data;
        }

        /// <summary>
        /// Encode 64 pixel values (0-7) into a 24-byte 3bpp tile.
        /// </summary>
        public static byte[] EncodeTile3bpp(byte[] pixels)
        {
            if (pixels.Length != 64)
                throw new ArgumentException("Pixel array must be exactly 64 bytes.");

            var data = new byte[24];

            for (int row = 0; row < 8; row++)
            {
                byte bp0 = 0;
                byte bp1 = 0;
                byte bp2 = 0;

                for (int col = 0; col < 8; col++)
                {
                    int val = pixels[row * 8 + col];
                    int shift = 7 - col;
                    bp0 |= (byte)(((val >> 0) & 1) << shift);
                    bp1 |= (byte)(((val >> 1) & 1) << shift);
                    bp2 |= (byte)(((val >> 2) & 1) << shift);
                }

                data[row * 2] = bp0;
                data[row * 2 + 1] = bp1;
                data[16 + row] = bp2;
            }

            return data;
        }

        /// <summary>
        /// Encode 64 pixel values (0-15) into a 32-byte 4bpp tile.
        /// </summary>
        public static byte[] EncodeTile4bpp(byte[] pixels)
        {
            if (pixels.Length != 64)
                throw new ArgumentException("Pixel array must be exactly 64 bytes.");

            var data = new byte[32];

            for (int row = 0; row < 8; row++)
            {
                byte bp0 = 0;
                byte bp1 = 0;
                byte bp2 = 0;
                byte bp3 = 0;

                for (int col = 0; col < 8; col++)
                {
                    int val = pixels[row * 8 + col];
                    int shift = 7 - col;
                    bp0 |= (byte)(((val >> 0) & 1) << shift);
                    bp1 |= (byte)(((val >> 1) & 1) << shift);
                    bp2 |= (byte)(((val >> 2) & 1) << shift);
                    bp3 |= (byte)(((val >> 3) & 1) << shift);
                }

                data[row * 2] = bp0;
                data[row * 2 + 1] = bp1;
                data[16 + row * 2] = bp2;
                data[16 + row * 2 + 1] = bp3;
            }

            return data;
        }

        /// <summary>
        /// Decode a sheet of tiles into a 2D pixel array.
        /// Returns byte[width, height] where width = tilesWide * 8, height = tilesHigh * 8.
        /// Tiles are arranged left-to-right, top-to-bottom.
        /// </summary>
        public static byte[,] DecodeSheet(byte[] data, int offset, int bpp, int tilesWide, int tilesHigh)
        {
            int tileSize = BytesPerTile(bpp);
            int width = tilesWide * 8;
            int height = tilesHigh * 8;
            var pixels = new byte[width, height];

            for (int ty = 0; ty < tilesHigh; ty++)
            {
                for (int tx = 0; tx < tilesWide; tx++)
                {
                    int tileIndex = ty * tilesWide + tx;
                    int tileOffset = offset + tileIndex * tileSize;

                    byte[] tilePixels;
                    switch (bpp)
                    {
                        case 2: tilePixels = DecodeTile2bpp(data, tileOffset); break;
                        case 3: tilePixels = DecodeTile3bpp(data, tileOffset); break;
                        case 4: tilePixels = DecodeTile4bpp(data, tileOffset); break;
                        default: throw new ArgumentException($"Unsupported bpp: {bpp}");
                    }

                    int baseX = tx * 8;
                    int baseY = ty * 8;

                    for (int row = 0; row < 8; row++)
                    {
                        for (int col = 0; col < 8; col++)
                        {
                            pixels[baseX + col, baseY + row] = tilePixels[row * 8 + col];
                        }
                    }
                }
            }

            return pixels;
        }

        /// <summary>
        /// Encode a 2D pixel array back into SNES tile data.
        /// Tiles are arranged left-to-right, top-to-bottom.
        /// </summary>
        public static byte[] EncodeSheet(byte[,] pixels, int bpp, int tilesWide, int tilesHigh)
        {
            int tileSize = BytesPerTile(bpp);
            int totalTiles = tilesWide * tilesHigh;
            var data = new byte[totalTiles * tileSize];

            for (int ty = 0; ty < tilesHigh; ty++)
            {
                for (int tx = 0; tx < tilesWide; tx++)
                {
                    int tileIndex = ty * tilesWide + tx;
                    int baseX = tx * 8;
                    int baseY = ty * 8;

                    var tilePixels = new byte[64];
                    for (int row = 0; row < 8; row++)
                    {
                        for (int col = 0; col < 8; col++)
                        {
                            tilePixels[row * 8 + col] = pixels[baseX + col, baseY + row];
                        }
                    }

                    byte[] encoded;
                    switch (bpp)
                    {
                        case 2: encoded = EncodeTile2bpp(tilePixels); break;
                        case 3: encoded = EncodeTile3bpp(tilePixels); break;
                        case 4: encoded = EncodeTile4bpp(tilePixels); break;
                        default: throw new ArgumentException($"Unsupported bpp: {bpp}");
                    }

                    Array.Copy(encoded, 0, data, tileIndex * tileSize, tileSize);
                }
            }

            return data;
        }

        /// <summary>
        /// Decompress Zelda 3 compressed graphics data.
        /// Supports commands: literal copy (0x00), backref copy (0x80),
        /// byte fill (0x20), alternating fill (0x40), incrementing fill (0x60).
        /// </summary>
        public static byte[] Decompress(byte[] src, int srcOffset)
        {
            var output = new byte[65536];
            int outPos = 0;
            int pos = srcOffset;

            while (pos < src.Length)
            {
                byte cmdByte = src[pos++];

                // End marker
                if (cmdByte == 0xFF)
                    break;

                int cmd;
                int length;

                if ((cmdByte & 0xE0) != 0xE0)
                {
                    // Short form: high 3 bits encode command type, low 5 bits + 1 = length
                    length = (cmdByte & 0x1F) + 1;
                    cmd = cmdByte & 0xE0;
                }
                else
                {
                    // Long form: all 3 high bits set (0xE0-0xFF except 0xFF)
                    // Actual command is extracted from bits 2-4 shifted left
                    if (pos >= src.Length) break;
                    byte next = src[pos++];
                    length = ((cmdByte & 0x03) << 8 | next) + 1;
                    cmd = (cmdByte << 3) & 0xE0;
                }

                // Ensure output buffer is large enough
                if (outPos + length > output.Length)
                {
                    int newSize = Math.Max(output.Length * 2, outPos + length);
                    var newOutput = new byte[newSize];
                    Array.Copy(output, newOutput, outPos);
                    output = newOutput;
                }

                // Command dispatch matching the original zelda3 Decompress exactly
                if (cmd == 0)
                {
                    // Literal copy from source
                    int copyLen = Math.Min(length, src.Length - pos);
                    Array.Copy(src, pos, output, outPos, copyLen);
                    pos += copyLen; outPos += copyLen;
                }
                else if ((cmd & 0x80) != 0)
                {
                    // Copy from already-decompressed output at a 16-bit offset
                    int refOffset = 0;
                    if (pos + 1 < src.Length)
                    {
                        refOffset = src[pos] | (src[pos + 1] << 8);
                        pos += 2;
                    }
                    for (int i = 0; i < length; i++)
                        output[outPos++] = output[refOffset++];
                }
                else if ((cmd & 0x40) == 0)
                {
                    // Fill with single byte (cmd == 0x20)
                    byte fill = (pos < src.Length) ? src[pos++] : (byte)0;
                    for (int i = 0; i < length; i++)
                        output[outPos++] = fill;
                }
                else if ((cmd & 0x20) == 0)
                {
                    // Alternate two bytes (cmd == 0x40)
                    byte lo = (pos < src.Length) ? src[pos++] : (byte)0;
                    byte hi = (pos < src.Length) ? src[pos++] : (byte)0;
                    for (;;)
                    {
                        output[outPos++] = lo;
                        if (--length == 0) break;
                        output[outPos++] = hi;
                        if (--length == 0) break;
                    }
                }
                else
                {
                    // Incrementing byte fill (cmd == 0x60)
                    byte val = (pos < src.Length) ? src[pos++] : (byte)0;
                    for (int i = 0; i < length; i++)
                        output[outPos++] = val++;
                }
            }

            var result = new byte[outPos];
            Array.Copy(output, result, outPos);
            return result;
        }

        /// <summary>
        /// Decompress a Zelda 3 sprite sheet. If the data size is not 0x600 (the raw
        /// size of 64 tiles at 3bpp = 24 * 64 = 1536 = 0x600), it is assumed compressed
        /// and will be decompressed. Returns exactly 0x600 bytes.
        /// </summary>
        public static byte[] DecompressSpriteSheet(byte[] assetData, int offset, int size)
        {
            const int RawSheetSize = 0x600; // 64 tiles * 24 bytes per 3bpp tile

            if (size == RawSheetSize)
            {
                var raw = new byte[RawSheetSize];
                Array.Copy(assetData, offset, raw, 0, RawSheetSize);
                return raw;
            }

            byte[] decompressed = Decompress(assetData, offset);

            if (decompressed.Length >= RawSheetSize)
            {
                var result = new byte[RawSheetSize];
                Array.Copy(decompressed, result, RawSheetSize);
                return result;
            }

            // Pad with zeros if decompressed data is shorter than expected
            var padded = new byte[RawSheetSize];
            Array.Copy(decompressed, padded, decompressed.Length);
            return padded;
        }

        public static byte[] DecodeTile(byte[] data, int offset, int bpp)
        {
            return bpp switch
            {
                2 => DecodeTile2bpp(data, offset),
                3 => DecodeTile3bpp(data, offset),
                4 => DecodeTile4bpp(data, offset),
                _ => DecodeTile3bpp(data, offset),
            };
        }

        public static byte[] EncodeTile(byte[] pixels, int bpp)
        {
            return bpp switch
            {
                2 => EncodeTile2bpp(pixels),
                3 => EncodeTile3bpp(pixels),
                4 => EncodeTile4bpp(pixels),
                _ => EncodeTile3bpp(pixels),
            };
        }
    }
}
