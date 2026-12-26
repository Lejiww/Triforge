using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using Triforge.Diagnostics;

namespace Triforge.Host.DevTools;

/// <summary>
/// The PPU's raw pictures saved as BMP: F11 (Cmd+G on a Mac too, whose system keeps F11 for itself) in the profile's
/// Screenshots folder - the game's own may be read only, or replaced by an update -, a count of the lit pixels in the log at a
/// few frames, and TF_SMOOTHDUMP="FRAME,FRAME...": every in-between picture of those game frames (motion smoothing).
/// </summary>
public sealed class Screenshots
{
    private static readonly int[] s_smoothDump = Triforge.LaunchArgs.Get("TF_SMOOTHDUMP")?.Split(',').Select(int.Parse).ToArray() ?? Array.Empty<int>();
    private bool _held;

    /// <summary>TF_SMOOTHDUMP: this frame's pictures at 0, 1/4 ... of the way, drawn by <paramref name="draw"/> (into the buffer, at that part).</summary>
    public static void SmoothDump(uint frame, int picturesThisFrame, int w, int h, Action<byte[], double> draw)
    {
        if (Array.IndexOf(s_smoothDump, (int)frame) < 0 || picturesThisFrame != 1)
            return;
        var dir = AppDomain.CurrentDomain.BaseDirectory;
        var tmp = new byte[w * h * 4];
        foreach (double tt in new[] { 0.0, 0.25, 0.5, 0.75, 1.0 })
        {
            Array.Clear(tmp);
            draw(tmp, tt);
            SaveBmp(Path.Combine(dir, $"smooth_{frame}_{(int)(tt * 100):d3}.bmp"), tmp, w, h);
        }
    }

    /// <summary>The PPU's picture of this frame (BGR0), before it goes to the screen.</summary>
    public void OnPicture(byte[] pixels, int w, int h, uint frame)
    {
        if (frame <= 5 || frame % 300 == 0 || frame == 780 || frame == 870)
        {
            int nonBlack = 0;
            for (int px = 0; px < pixels.Length; px += 4)
                if (pixels[px] != 0 || pixels[px + 1] != 0 || pixels[px + 2] != 0)
                    nonBlack++;
            GameLog.Log($"[RENDER] F{frame} pixels={w}x{h} nonBlack={nonBlack}/{w * h} ({100.0 * nonBlack / (w * h):F1}%)");
        }

        var keys = Presentation.Input.PlayerKeys.State;
        bool wanted = keys.IsKeyDown(Keys.F11)
            || OperatingSystem.IsMacOS() && keys.IsKeyDown(Keys.G) && (keys.IsKeyDown(Keys.LeftWindows) || keys.IsKeyDown(Keys.RightWindows));
        if (wanted && !_held)
            try
            {
                string path = Path.Combine(ZeldaGame.GameFolders.Profile, "Screenshots", $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss_fff}.bmp");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                SaveBmp(path, pixels, w, h);
                GameLog.Log($"[SCREENSHOT] Saved to {path}");
            }
            catch (Exception ex) { GameLog.Log($"[SCREENSHOT] Error: {ex.Message}"); }
        _held = wanted;
    }

    /// <summary>A 24-bit BMP of a BGR0 picture.</summary>
    public static void SaveBmp(string path, byte[] bgr0, int w, int h)
    {
        int rowSize = ((w * 3 + 3) / 4) * 4;
        int dataSize = rowSize * h;
        var bmp = new byte[54 + dataSize];
        bmp[0] = 0x42; bmp[1] = 0x4D;   // BM
        BitConverter.GetBytes(54 + dataSize).CopyTo(bmp, 2);
        bmp[10] = 54;   // data offset
        BitConverter.GetBytes(40).CopyTo(bmp, 14);   // DIB header
        BitConverter.GetBytes(w).CopyTo(bmp, 18);
        BitConverter.GetBytes(h).CopyTo(bmp, 22);
        bmp[26] = 1;   // planes
        bmp[28] = 24;   // bits per pixel
        BitConverter.GetBytes(dataSize).CopyTo(bmp, 34);
        // bottom-up rows, BGR
        for (int y = 0; y < h; y++)
        {
            int srcRow = (h - 1 - y) * w * 4;
            int dstRow = 54 + y * rowSize;
            for (int x = 0; x < w; x++)
            {
                bmp[dstRow + x * 3 + 0] = bgr0[srcRow + x * 4 + 0];
                bmp[dstRow + x * 3 + 1] = bgr0[srcRow + x * 4 + 1];
                bmp[dstRow + x * 3 + 2] = bgr0[srcRow + x * 4 + 2];
            }
        }
        File.WriteAllBytes(path, bmp);
    }
}
