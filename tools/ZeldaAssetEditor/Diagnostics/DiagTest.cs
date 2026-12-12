using System;
using System.IO;
using ZeldaAssetEditor.Core;

namespace ZeldaAssetEditor;

public static class DiagTest
{
    public static void Run()
    {
        string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "diag.log");
        try
        {
            using var log = new StreamWriter(logPath, false);
            log.WriteLine($"[{DateTime.Now}] DiagTest starting...");
            log.Flush();

            // Test 1: Load asset file
            string assetPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "zelda3_assets.dat");
            log.WriteLine($"Asset path: {assetPath}");
            log.WriteLine($"Exists: {File.Exists(assetPath)}");
            log.Flush();

            var af = new AssetFile();
            af.Load(assetPath);
            log.WriteLine($"Loaded OK: {af.Entries.Length} entries");
            log.Flush();

            // Test 2: Read a few assets
            for (int i = 0; i < 5; i++)
            {
                var data = af.GetAssetData(i);
                log.WriteLine($"  Asset {i}: offset=0x{af.Entries[i].Offset:X}, size={af.Entries[i].Size}, data.Length={data.Length}");
            }
            log.Flush();

            // Test 3: Asset 57 (Link graphics)
            var linkData = af.GetAssetData(57);
            log.WriteLine($"Asset 57 (Link): size={linkData.Length}");
            log.Flush();

            // Test 4: Decode tile
            var tile = SnesGraphics.DecodeTile4bpp(linkData, 0);
            log.WriteLine($"Decoded tile: {tile.Length} pixels, first={tile[0]},{tile[1]},{tile[2]}");
            log.Flush();

            // Test 5: Asset 64 (SprGfx) - indexed
            var sprData = af.GetAssetData(64);
            log.WriteLine($"Asset 64 (SprGfx): size={sprData.Length}");
            ushort mx = BitConverter.ToUInt16(sprData, sprData.Length - 2);
            bool use32 = mx >= 8192;
            if (use32) mx -= 8192;
            log.WriteLine($"  Sub-assets: {mx}, use32={use32}");
            log.Flush();

            // Test 6: Extract sub-asset 0
            int end = sprData.Length - 2;
            int leftOff, rightOff;
            if (use32)
            {
                leftOff = mx * 4;
                rightOff = mx * 4 + (int)BitConverter.ToUInt32(sprData, 0);
            }
            else
            {
                leftOff = mx * 2;
                rightOff = mx * 2 + BitConverter.ToUInt16(sprData, 0);
            }
            log.WriteLine($"  Sub 0: leftOff={leftOff}, rightOff={rightOff}, size={rightOff - leftOff}");
            log.Flush();

            if (rightOff > leftOff && rightOff <= end)
            {
                var subData = new byte[rightOff - leftOff];
                Array.Copy(sprData, leftOff, subData, 0, subData.Length);
                log.WriteLine($"  Sub 0 data: {subData.Length} bytes, first 4: {subData[0]:X2} {subData[1]:X2} {subData[2]:X2} {subData[3]:X2}");

                // Decode 3bpp tile
                if (subData.Length >= 24)
                {
                    var stile = SnesGraphics.DecodeTile3bpp(subData, 0);
                    log.WriteLine($"  Decoded 3bpp tile: first pixels: {stile[0]},{stile[1]},{stile[2]},{stile[3]}");
                }
            }
            log.Flush();

            // Test 7: Palette
            var palData = af.GetAssetData(81); // ArmorAndGloves
            log.WriteLine($"Asset 81 (ArmorGloves): size={palData.Length}");
            if (palData.Length >= 32)
            {
                var pal = SnesPalette.DecodePalette(palData, 0);
                for (int c = 0; c < pal.Length; c++)
                    log.Write($" ({pal[c].R},{pal[c].G},{pal[c].B})");
                log.WriteLine();
            }
            log.Flush();

            // Test 8: AssetDatabase
            log.WriteLine($"AssetDatabase: {AssetDatabase.AllAssets.Length} entries");
            log.WriteLine($"  Categories: {AssetDatabase.ByCategory.Count}");
            foreach (var cat in AssetDatabase.ByCategory)
                log.WriteLine($"    {cat.Key}: {cat.Value.Count} assets");
            log.Flush();

            log.WriteLine("ALL TESTS PASSED");
        }
        catch (Exception ex)
        {
            File.AppendAllText(logPath, $"\nEXCEPTION: {ex}\n");
        }
    }
}
