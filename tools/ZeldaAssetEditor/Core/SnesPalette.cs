using System;
using System.Windows.Media;

namespace ZeldaAssetEditor.Core
{
    /// <summary>
    /// SNES palette format utilities.
    /// SNES colors are 16-bit little-endian, format: 0bbbbbgggggrrrrr (15-bit BGR).
    /// Each palette contains 16 colors. Color 0 is typically transparent.
    /// </summary>
    public static class SnesPalette
    {
        public const int ColorsPerPalette = 16;
        public const int BytesPerColor = 2;
        public const int BytesPerPalette = ColorsPerPalette * BytesPerColor;

        /// <summary>
        /// Converts a SNES 15-bit BGR color to a WPF Color.
        /// Format: 0bbbbbgggggrrrrr
        /// 5-bit components are scaled to 8-bit via: val * 255 / 31
        /// </summary>
        public static Color SnesColorToColor(ushort snesColor)
        {
            int r5 = snesColor & 0x1F;
            int g5 = (snesColor >> 5) & 0x1F;
            int b5 = (snesColor >> 10) & 0x1F;

            byte r = (byte)(r5 * 255 / 31);
            byte g = (byte)(g5 * 255 / 31);
            byte b = (byte)(b5 * 255 / 31);

            return Color.FromArgb(255, r, g, b);
        }

        /// <summary>
        /// Converts a WPF Color back to a SNES 15-bit BGR color.
        /// Format: 0bbbbbgggggrrrrr
        /// </summary>
        public static ushort ColorToSnesColor(Color color)
        {
            int r5 = color.R * 31 / 255;
            int g5 = color.G * 31 / 255;
            int b5 = color.B * 31 / 255;

            return (ushort)((b5 << 10) | (g5 << 5) | r5);
        }

        /// <summary>
        /// Decodes a palette from raw byte data at the given offset.
        /// Each color is 2 bytes little-endian.
        /// </summary>
        public static Color[] DecodePalette(byte[] data, int offset, int numColors = 16)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (offset < 0 || offset + numColors * BytesPerColor > data.Length)
                throw new ArgumentOutOfRangeException(nameof(offset),
                    "Not enough data to decode palette.");

            var colors = new Color[numColors];
            for (int i = 0; i < numColors; i++)
            {
                ushort raw = (ushort)(data[offset + i * 2] | (data[offset + i * 2 + 1] << 8));
                colors[i] = SnesColorToColor(raw);
            }
            return colors;
        }

        /// <summary>
        /// Encodes a palette back to raw bytes (little-endian 16-bit per color).
        /// </summary>
        public static byte[] EncodePalette(Color[] colors)
        {
            if (colors == null)
                throw new ArgumentNullException(nameof(colors));

            var data = new byte[colors.Length * BytesPerColor];
            for (int i = 0; i < colors.Length; i++)
            {
                ushort raw = ColorToSnesColor(colors[i]);
                data[i * 2] = (byte)(raw & 0xFF);
                data[i * 2 + 1] = (byte)((raw >> 8) & 0xFF);
            }
            return data;
        }

        /// <summary>
        /// Decodes multiple consecutive 16-color palettes from raw data.
        /// </summary>
        public static Color[][] DecodeMultiplePalettes(byte[] data, int offset, int numPalettes)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (offset < 0 || offset + numPalettes * BytesPerPalette > data.Length)
                throw new ArgumentOutOfRangeException(nameof(offset),
                    "Not enough data to decode multiple palettes.");

            var palettes = new Color[numPalettes][];
            for (int i = 0; i < numPalettes; i++)
            {
                palettes[i] = DecodePalette(data, offset + i * BytesPerPalette, ColorsPerPalette);
            }
            return palettes;
        }

        /// <summary>
        /// Encodes multiple 16-color palettes back to raw bytes.
        /// </summary>
        public static byte[] EncodeMultiplePalettes(Color[][] palettes)
        {
            if (palettes == null)
                throw new ArgumentNullException(nameof(palettes));

            var data = new byte[palettes.Length * BytesPerPalette];
            for (int i = 0; i < palettes.Length; i++)
            {
                if (palettes[i] == null || palettes[i].Length != ColorsPerPalette)
                    throw new ArgumentException(
                        $"Palette at index {i} must have exactly {ColorsPerPalette} colors.");

                byte[] encoded = EncodePalette(palettes[i]);
                Array.Copy(encoded, 0, data, i * BytesPerPalette, BytesPerPalette);
            }
            return data;
        }

        /// <summary>
        /// Returns a fallback grayscale 16-color palette (index 0 = black/transparent,
        /// index 15 = white, with even steps in between).
        /// </summary>
        public static Color[] GetDefaultPalette()
        {
            var colors = new Color[ColorsPerPalette];
            for (int i = 0; i < ColorsPerPalette; i++)
            {
                byte v = (byte)(i * 255 / 15);
                colors[i] = Color.FromArgb(255, v, v, v);
            }
            // Color 0 is typically transparent
            colors[0] = Color.FromArgb(0, 0, 0, 0);
            return colors;
        }
    }
}
