using Triforge.Api;
using System.IO.Compression;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.RomData;

namespace Triforge.Editor;

/// <summary>
/// <c>--phase7</c> (GD Editor 2, phase 7): the Resources page on an empty project made from another game data (a ROM's:
/// roms/ROOT) - a music, a sound, an own item's icon, a title picture, a tileset and a sheet painted over listed with
/// where each is used, one exported, one replaced, one put back, all exported - then Share my game: a .tfgame without
/// the game's data, rebuilt from the ROM's data into the author's byte for byte (and a data grown in the middle of an
/// asset, the same).
/// </summary>
internal static partial class SelfTest
{
    private static void Phase7(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"phase7 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        Settle(40);

        string res = Path.Combine(folder, "phase7_files");
        Directory.CreateDirectory(res);
        uint Rgb(int r, int g, int b) => (uint)(r | g << 8 | b << 16 | 0xff << 24);
        string Wav(string name, int hz)
        {
            string p = Path.Combine(res, name);
            int rate = 22050, count = rate / 2;
            using var bw = new BinaryWriter(File.Create(p));
            bw.Write("RIFF"u8); bw.Write(36 + count * 2); bw.Write("WAVEfmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)1);
            bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16); bw.Write("data"u8); bw.Write(count * 2);
            for (int i = 0; i < count; i++) bw.Write((short)(Math.Sin(i * 2 * Math.PI * hz / rate) * 8000));
            return p;
        }
        string music = Wav("theme.wav", 440), music2 = Wav("theme2.wav", 330), sound = Wav("ding.wav", 880);
        string iconPng = Path.Combine(res, "gem.png"); Png.Write(iconPng, Enumerable.Repeat(Rgb(60, 220, 200), 256).ToArray(), 16, 16);
        string titlePng = Path.Combine(res, "title.png"); Png.Write(titlePng, Enumerable.Range(0, 256 * 224).Select(i => Rgb(i % 256, 30, 120)).ToArray(), 256, 224);
        string setPng = Path.Combine(res, "tiles.png"); Png.Write(setPng, Enumerable.Range(0, 32 * 16).Select(i => i % 32 < 16 ? Rgb(200, 180, 40) : Rgb(90, 60, 30)).ToArray(), 32, 16);

        string exported = Path.Combine(folder, "phase7_exported");
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);
            win.ShowCategory("Resources"); Settle(20);
            Check("Resources: a page of the database, empty at first", win.TabShown == "Resources" && win.TestResourceCount("All") == 0, $"{win.TestResourceCount("All")}");
            Snap(win, Path.Combine(folder, "phase7_empty.png"));
            // the author's files, each put where it is used
            win.TestMusicFile((int)Triforge.Api.MusicTrack.LightWorld, music);
            win.SpritesModel.Sounds[(int)Triforge.Api.SoundEffect.Secret] = sound;
            win.ShowCategory("Items"); Settle(10);
            win.TestNewOwnItem("Gem", "blast", 0, iconPng); Settle(10);
            win.ShowCategory("System"); Settle(10);
            Pump(win.TestChooseTitlePicture(titlePng)); Settle(10);
            win.ShowCategory("Tilesets"); Settle(10);
            Pump(win.TestImportTileset(setPng)); Settle(10);
            // a sheet of the game's painted over (the game data itself changed: Share must carry it)
            var sheet = win.SheetsModel.Sprites.First(s => s.Index == 0x5E);
            win.Open(sheet);
            var px = new uint[sheet.Width * sheet.Height];
            for (int y = 0; y < sheet.Height; y++) for (int x = 0; x < sheet.Width; x++) px[y * sheet.Width + x] = (x / 8 + y / 8) % 2 == 0 ? Rgb(255, 255, 255) : 0;
            string sheetPng = Path.Combine(res, "sheet.png"); Png.Write(sheetPng, px, sheet.Width, sheet.Height);
            win.TestImportPath = sheetPng;
            Pump(win.Import()); Settle(10);
            win.Checkpoint();
            win.ShowCategory("Resources"); Settle(20);
            int all = win.TestResourceCount("All");
            Check("listed: the music, the sound, the icon, the title, the tileset, the sheet", all == 6 && win.TestResourceCount("Music") == 1 && win.TestResourceCount("Sounds") == 1
                && win.TestResourceCount("Pictures") == 2 && win.TestResourceCount("Tilesets") == 1 && win.TestResourceCount("Sheets") == 1, $"{all}");
            Snap(win, Path.Combine(folder, "phase7_resources.png"));
            // exported, replaced, put back
            win.TestResourceFolder = exported;
            win.TestResourceChoose("Music", 0); Settle(10);
            Snap(win, Path.Combine(folder, "phase7_music.png"));
            Pump(win.TestResourceExport()); Settle(5);
            Check("the music exported (a copy)", File.Exists(Path.Combine(exported, "theme.wav")));
            win.TestResourceFile = music2;
            Pump(win.TestResourceReplace()); Settle(10);
            Check("the music replaced by another file", win.SpritesModel.Music[(int)Triforge.Api.MusicTrack.LightWorld].File == music2);
            win.TestResourceChoose("Sounds", 0); Settle(10);
            win.TestResourceRemove(); Settle(10);
            Check("the sound put back (the game's)", !win.SpritesModel.Sounds.ContainsKey((int)Triforge.Api.SoundEffect.Secret) && win.TestResourceCount("All") == 5);
            win.TestResourceChoose("Tilesets", 0); Settle(10);
            Snap(win, Path.Combine(folder, "phase7_tileset.png"));
            win.TestResourceChoose("All", 0); Settle(10);
            Pump(win.TestResourceExportAll()); Settle(5);
            Check("all exported, by kind", File.Exists(Path.Combine(exported, "Music", "theme2.wav")) && File.Exists(Path.Combine(exported, "Pictures", "gem.png")) && Directory.Exists(Path.Combine(exported, "Tilesets")) && Directory.EnumerateFiles(Path.Combine(exported, "Tilesets")).Any(),
                string.Join(", ", Directory.Exists(exported) ? Directory.EnumerateFiles(exported, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(exported, f)) : Array.Empty<string>()));
            win.Accept();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        Check("saved", w.Save());
        string dir = Path.GetDirectoryName(assets);
        Check("the files beside the game data: the music, the icon, the title, the tileset", File.Exists(Path.Combine(dir, "zelda3_database", "music", $"{(int)Triforge.Api.MusicTrack.LightWorld:X2}.wav"))
            && File.Exists(Path.Combine(dir, "zelda3_database", "items", "own_1.png")) && File.Exists(Path.Combine(dir, "zelda3_database", "system", "title.png")) && File.Exists(Path.Combine(dir, "zelda3_tilesets", "1.png")));

        // ---- Share my game
        string root = Path.Combine(Path.GetDirectoryName(dir)!, "ROOT");
        string shared = Path.Combine(folder, "phase7_game.tfgame");
        w.TestShareGamePath = shared;
        Pump(w.ShareMyGame()); Settle(10);
        var info = w.LastShared;
        Check("shared: a .tfgame, the ROM it needs named", info != null && File.Exists(shared) && info.Rom == "ROOT" && info.Kind == "Empty" && info.Name == "My game", $"{info?.Rom} {info?.Kind} {info?.Name}");
        long dataSize = new FileInfo(assets).Length, shareSize = File.Exists(shared) ? new FileInfo(shared).Length : 0;
        List<string> entries;
        using (var z = ZipFile.OpenRead(shared)) entries = z.Entries.Select(e => e.FullName).ToList();
        Check("nothing of the game's data in it: no data file, its changes only", !entries.Any(e => e.EndsWith(".dat")) && entries.Contains("data.patch") && info.Assets >= 1 && info.OwnBytes < dataSize / 10,
            $"{info?.Assets} assets, own {info?.OwnBytes} of {dataSize}, file {shareSize}; {string.Join(" ", entries.Take(12))}");
        Check("the project's files in it", entries.Contains("files/zelda3_world.json") && entries.Contains("files/zelda3_database.json") && entries.Contains("files/zelda3_tilesets/1.png") && entries.Contains("files/zelda3_database/items/own_1.png"));

        // ---- rebuilt from the ROM's data: the author's, byte for byte
        string into = Path.Combine(folder, "phase7_installed");
        if (Directory.Exists(into)) Directory.Delete(into, true);
        try
        {
            SharedGame.Install(shared, Path.Combine(root, "zelda3_assets.dat"), Path.Combine(root, "zelda3_assets.tables"), into, "zelda3_assets.dat", "zelda3_assets.tables");
            Check("rebuilt: the game data the same, byte for byte", File.ReadAllBytes(Path.Combine(into, "zelda3_assets.dat")).AsSpan().SequenceEqual(File.ReadAllBytes(assets)));
            bool same = new[] { "zelda3_world.json", "zelda3_database.json", "zelda3_tilesets/1.png", "zelda3_database/system/title.png" }
                .All(f => File.Exists(Path.Combine(into, f)) && File.ReadAllBytes(Path.Combine(into, f)).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(dir, f))));
            Check("rebuilt: the project's files the same", same);
        }
        catch (Exception e) { Check("rebuilt", false, e.Message); }

        // ---- an asset grown in its middle, one shrunk: still rebuilt the same
        try
        {
            var file = new GameDataFile(assets);
            var names = file.Names.Where(x => file.Get(x).Length > 4096).Take(2).ToList();
            var a0 = file.Get(names[0]).ToList(); a0.InsertRange(a0.Count / 2, Enumerable.Range(0, 300).Select(i => (byte)(i * 7)));
            file.Set(names[0], a0.ToArray());
            var a1 = file.Get(names[1]).ToList(); a1.RemoveRange(a1.Count / 3, 500);
            file.Set(names[1], a1.ToArray());
            string grown = Path.Combine(folder, "phase7_grown.dat");
            File.WriteAllBytes(grown, file.Bytes());
            string shared2 = Path.Combine(folder, "phase7_grown.tfgame");
            var i2 = new SharedGame.Info { Name = "Grown", Rom = "ROOT" };
            SharedGame.Make(shared2, i2, grown, Path.Combine(root, "zelda3_assets.dat"), null, null, dir, Array.Empty<string>());
            string into2 = Path.Combine(folder, "phase7_installed2");
            if (Directory.Exists(into2)) Directory.Delete(into2, true);
            SharedGame.Install(shared2, Path.Combine(root, "zelda3_assets.dat"), null, into2, "zelda3_assets.dat", "zelda3_assets.tables");
            Check("an asset grown in its middle, another shrunk: rebuilt the same, little of its own", File.ReadAllBytes(Path.Combine(into2, "zelda3_assets.dat")).AsSpan().SequenceEqual(File.ReadAllBytes(grown)) && i2.OwnBytes < 6000,
                $"{names[0]}, {names[1]}: own {i2.OwnBytes}");
            // and made from another data: refused
            var other = new GameDataFile(Path.Combine(root, "zelda3_assets.dat"));
            other.Set(names[0], other.Get(names[0]).Select(b => (byte)(b ^ 1)).ToArray());
            string otherPath = Path.Combine(folder, "phase7_other.dat");
            File.WriteAllBytes(otherPath, other.Bytes());
            bool refused = false;
            try { SharedGame.Install(shared2, otherPath, null, Path.Combine(folder, "phase7_installed3"), "zelda3_assets.dat", "zelda3_assets.tables"); }
            catch (InvalidDataException) { refused = true; }
            Check("rebuilt from another data: refused, said why", refused);
        }
        catch (Exception e) { Check("an asset grown", false, e.ToString()); }
        Log($"phase7: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
