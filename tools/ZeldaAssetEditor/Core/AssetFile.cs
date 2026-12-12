using System;
using System.IO;

namespace ZeldaAssetEditor.Core
{
    public struct AssetEntry
    {
        public int Offset;
        public int Size;

        public byte[] GetData(byte[] rawData)
        {
            byte[] data = new byte[Size];
            Array.Copy(rawData, Offset, data, 0, Size);
            return data;
        }
    }

    public class AssetFile
    {
        public const int AssetCount = 165;
        public const int SignatureSize = 48;
        public const int ReservedSize = 32; // offsets 48-79
        public const int HeaderFixedSize = SignatureSize + ReservedSize; // 80 bytes

        private static readonly byte[] Signature = new byte[SignatureSize]
        {
            90, 101, 108, 100, 97, 51, 95, 118, 48, 32, 32, 32, 32, 32, 10, 0,
            27, 174, 233, 45, 74, 174, 252, 50, 49, 27, 153, 197, 27, 43, 216, 197,
            132, 101, 173, 169, 36, 108, 15, 155, 176, 169, 57, 131, 174, 101, 51, 207
        };

        public byte[] RawData { get; private set; }
        public AssetEntry[] Entries { get; private set; }
        public bool IsLoaded { get; private set; }
        public string FilePath { get; private set; }

        // Stores modified asset data by index; null means use original from RawData
        private byte[][] _modifiedAssets;

        public AssetFile()
        {
            Entries = new AssetEntry[AssetCount];
            _modifiedAssets = new byte[AssetCount][];
            IsLoaded = false;
            FilePath = string.Empty;
        }

        public void Load(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Asset file not found.", path);

            RawData = File.ReadAllBytes(path);
            FilePath = path;

            // Validate signature
            for (int i = 0; i < SignatureSize; i++)
            {
                if (RawData[i] != Signature[i])
                    throw new InvalidDataException("Invalid asset file signature.");
            }

            // Read number of assets at offset 80
            uint numAssets = BitConverter.ToUInt32(RawData, HeaderFixedSize);
            if (numAssets != AssetCount)
                throw new InvalidDataException(
                    $"Expected {AssetCount} assets but file header says {numAssets}.");

            // Read extra data size at offset 84
            uint extraDataSize = BitConverter.ToUInt32(RawData, HeaderFixedSize + 4);

            // Read asset sizes starting at offset 88
            int sizesOffset = HeaderFixedSize + 8; // 88
            int[] sizes = new int[AssetCount];
            for (int i = 0; i < AssetCount; i++)
            {
                sizes[i] = (int)BitConverter.ToUInt32(RawData, sizesOffset + i * 4);
            }

            // Asset data starts after: header (88) + sizes (165*4) + extra data
            int dataStart = sizesOffset + AssetCount * 4 + (int)extraDataSize;

            // Parse entries with 4-byte alignment (align BEFORE each asset, like the C reference)
            uint currentOffset = (uint)dataStart;
            for (int i = 0; i < AssetCount; i++)
            {
                currentOffset = (currentOffset + 3) & ~3u; // align to 4-byte boundary BEFORE
                Entries[i].Offset = (int)currentOffset;
                Entries[i].Size = sizes[i];
                currentOffset += (uint)sizes[i];
            }

            // Reset any pending modifications
            _modifiedAssets = new byte[AssetCount][];
            IsLoaded = true;
        }

        public void Save(string path)
        {
            if (!IsLoaded)
                throw new InvalidOperationException("No asset file is loaded.");

            // Gather the current data for each asset
            byte[][] assetDataBlocks = new byte[AssetCount][];
            for (int i = 0; i < AssetCount; i++)
            {
                assetDataBlocks[i] = _modifiedAssets[i] ?? Entries[i].GetData(RawData);
            }

            // Compute sizes
            int[] sizes = new int[AssetCount];
            for (int i = 0; i < AssetCount; i++)
            {
                sizes[i] = assetDataBlocks[i].Length;
            }

            // Read extra data from original file
            int originalSizesOffset = HeaderFixedSize + 8;
            uint originalExtraDataSize = BitConverter.ToUInt32(RawData, HeaderFixedSize + 4);
            int extraDataStart = originalSizesOffset + AssetCount * 4;
            byte[] extraData = new byte[originalExtraDataSize];
            if (originalExtraDataSize > 0)
            {
                Array.Copy(RawData, extraDataStart, extraData, 0, (int)originalExtraDataSize);
            }

            // Calculate total file size
            int headerAndSizes = HeaderFixedSize + 8 + AssetCount * 4 + (int)originalExtraDataSize;
            int totalDataSize = 0;
            for (int i = 0; i < AssetCount; i++)
            {
                totalDataSize += sizes[i];
                // Add alignment padding (except possibly after the last asset)
                int remainder = (headerAndSizes + totalDataSize) % 4;
                if (remainder != 0 && i < AssetCount - 1)
                    totalDataSize += 4 - remainder;
            }
            // Also align the last asset for consistency
            {
                int remainder = (headerAndSizes + totalDataSize) % 4;
                if (remainder != 0)
                    totalDataSize += 4 - remainder;
            }

            byte[] output = new byte[headerAndSizes + totalDataSize];

            // Write signature
            Array.Copy(Signature, 0, output, 0, SignatureSize);

            // Offsets 48-79 are reserved zeros (already zero in new array)

            // Write number of assets at offset 80
            WriteUInt32(output, HeaderFixedSize, (uint)AssetCount);

            // Write extra data size at offset 84
            WriteUInt32(output, HeaderFixedSize + 4, originalExtraDataSize);

            // Write asset sizes at offset 88
            int sizesWriteOffset = HeaderFixedSize + 8;
            for (int i = 0; i < AssetCount; i++)
            {
                WriteUInt32(output, sizesWriteOffset + i * 4, (uint)sizes[i]);
            }

            // Write extra data
            if (originalExtraDataSize > 0)
            {
                Array.Copy(extraData, 0, output, extraDataStart, (int)originalExtraDataSize);
            }

            // Write asset data with 4-byte alignment
            int writePos = headerAndSizes;
            AssetEntry[] newEntries = new AssetEntry[AssetCount];
            for (int i = 0; i < AssetCount; i++)
            {
                newEntries[i].Offset = writePos;
                newEntries[i].Size = sizes[i];
                Array.Copy(assetDataBlocks[i], 0, output, writePos, sizes[i]);
                writePos += sizes[i];
                // Align to 4-byte boundary
                int remainder = writePos % 4;
                if (remainder != 0)
                    writePos += 4 - remainder;
            }

            // Write the file
            File.WriteAllBytes(path, output);

            // Update internal state to reflect the saved file
            RawData = output;
            Entries = newEntries;
            FilePath = path;
            _modifiedAssets = new byte[AssetCount][];
        }

        public byte[] GetAssetData(int index)
        {
            ValidateIndex(index);
            if (_modifiedAssets[index] != null)
            {
                byte[] copy = new byte[_modifiedAssets[index].Length];
                Array.Copy(_modifiedAssets[index], copy, copy.Length);
                return copy;
            }
            return Entries[index].GetData(RawData);
        }

        public void SetAssetData(int index, byte[] data)
        {
            ValidateIndex(index);
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            byte[] copy = new byte[data.Length];
            Array.Copy(data, copy, data.Length);
            _modifiedAssets[index] = copy;
        }

        private void ValidateIndex(int index)
        {
            if (!IsLoaded)
                throw new InvalidOperationException("No asset file is loaded.");
            if (index < 0 || index >= AssetCount)
                throw new ArgumentOutOfRangeException(nameof(index),
                    $"Asset index must be between 0 and {AssetCount - 1}.");
        }

        private static void WriteUInt32(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)(value & 0xFF);
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
            buffer[offset + 2] = (byte)((value >> 16) & 0xFF);
            buffer[offset + 3] = (byte)((value >> 24) & 0xFF);
        }
    }
}
