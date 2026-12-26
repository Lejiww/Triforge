using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Presentation.Ui;

namespace Triforge.Host;

/// <summary>
/// The player's pictures (F11, or the key or button chosen): the window as it is shown, the HD effects and the wide view
/// included, as a PNG. In the profile's Screenshots folder; on a Mac in Pictures, since the profiles are in a folder the
/// system hides.
/// </summary>
internal static class ScreenPicture
{
    public static string Folder => OperatingSystem.IsMacOS()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Triforge")
        : Path.Combine(ZeldaGame.GameFolders.Profile, "Screenshots");

    private static string Where => OperatingSystem.IsMacOS() ? EngineTexts.PictureOnMac : EngineTexts.PictureInProfile;

    /// <summary>The picture just drawn, before it is shown: read here, written on another thread (the game does not wait for the file).</summary>
    public static void Take(GraphicsDevice gd)
    {
        try
        {
            int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
            var pixels = new Color[w * h];
            gd.GetBackBufferData(pixels);
            string path = Path.Combine(Folder, $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
            Task.Run(() =>
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (var f = File.Create(path))
                        ImageFiles.WritePng(f, pixels, w, h);
                    GameLog.Log($"[SCREENSHOT] Saved to {path}");
                    QuickNote.Show(EngineTexts.PictureSaved.Format(Where));
                }
                catch (Exception ex) { Failed(ex); }
            });
        }
        catch (Exception ex) { Failed(ex); }
    }

    private static void Failed(Exception ex)
    {
        GameLog.Log($"[SCREENSHOT] Error: {ex.Message}");
        QuickNote.Show(EngineTexts.PictureFailed);
    }
}
