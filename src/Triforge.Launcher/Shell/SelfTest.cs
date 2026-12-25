using System;
using System.IO;
using System.Linq;
using System.Text;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The tests' check of what the profiles' buttons do, with no window (--TF_SELFTEST=&lt;log&gt;, on a test copy given by
/// --GAME): a ROM refused or read (--TF_ROM), new, rename, notes, duplicate, turn a mod off and on, remove it, backups (make, bring back), game files
/// exported and imported, a profile shared and imported, delete; then the news, the catalogue and the mods' protections
/// (SelfTestCatalog; --TF_TFMOD2: a newer version of --TF_TFMOD's mod, for the updates). Each step logged OK or FAIL.
/// </summary>
internal static class SelfTest
{
    public static int Run(string logPath)
    {
        var log = new StringBuilder();
        int fails = 0;
        void Check(string what, bool ok)
        {
            log.AppendLine($"{(ok ? "OK  " : "FAIL")} {what}");
            if (!ok)
                fails++;
        }
        try
        {
            // the game's data: a file that is not a ROM refused; the ROM given (--TF_ROM) read, its data the game's own
            bool refused = false;
            try { GameData.Add(File.ReadAllBytes(Path.Combine(GameInstall.Folder, "Triforge.deps.json")), null); }
            catch (InvalidDataException) { refused = true; }
            Check("a file that is not a ROM: refused", refused);
            string romFile = LaunchArgs.Get("TF_ROM");
            if (!string.IsNullOrEmpty(romFile))
            {
                double seen = -1;
                var e = GameData.Add(File.ReadAllBytes(romFile), (f, what) => seen = f);
                Check($"the ROM read: {e.Label}", e.Label == "USA" && seen == 1);
                string ownDat = Path.Combine(GameInstall.Folder, "Assets", "zelda3_assets.dat");
                if (File.Exists(ownDat))
                    Check("its data: the game's own zelda3_assets.dat, byte for byte", File.ReadAllBytes(e.DataPath).AsSpan().SequenceEqual(File.ReadAllBytes(ownDat)));
                Check("the ROM listed", GameData.Find(e.Sha1) != null);
                Check("the USA data: its tables beside it (its name screen's bank)", File.Exists(Path.Combine(e.Folder, Triforge.RomData.GameDataBuilder.TablesFileName)));
            }
            // another version's ROM (--TF_ROM2, the France one): added beside the first, its tables beside its data
            string rom2 = LaunchArgs.Get("TF_ROM2");
            if (!string.IsNullOrEmpty(rom2))
            {
                var e2 = GameData.Add(File.ReadAllBytes(rom2), null, out bool existed2);
                Check($"a second ROM added: {e2.Label}", !existed2 || GameData.All().Count >= 2);
                Check("its tables beside its data", File.Exists(Path.Combine(e2.Folder, Triforge.RomData.GameDataBuilder.TablesFileName)));
                GameData.Add(File.ReadAllBytes(rom2), null, out bool again);
                Check("the same ROM again: seen as there", again);
            }
            Check("SteamOS known by its name, a Steam Deck by its machine, another Linux not",
                GameSystem.OnSteamOS("NAME=\"SteamOS\"\nID=steamos\nID_LIKE=arch\n", "") && GameSystem.OnSteamOS("ID=\"steamos\"", "") && GameSystem.OnSteamOS("ID=bazzite", "Galileo\n")
                && !GameSystem.OnSteamOS("ID=arch\nVARIANT_ID=steamos-like\n", "20XX") && !GameSystem.OnSteamOS("", ""));
            Check("a profile at least", ProfileStore.All.Count > 0);
            var first = ProfileStore.All.FirstOrDefault(x => File.Exists(Path.Combine(x.SavesFolder, "sram.dat")) && x.Mods.Any(m => !m.Off)) ?? ProfileStore.All[0];
            Check($"first profile '{first.Name}' has its saves", File.Exists(Path.Combine(first.SavesFolder, "sram.dat")));

            var p = ProfileStore.Create(ProfileStore.FreeName("Self test"));
            ProfileStore.Reload();
            Check("new profile listed", ProfileStore.Find(p.Id) != null);
            p = ProfileStore.Find(p.Id);
            // a file opened with Triforge: only for a profile whose mods say they open it, left where the game looks
            {
                string opener = Path.Combine(p.ModsFolder, "Opener"), file = Path.Combine(Path.GetTempPath(), "tf_selftest.aplttp");
                Directory.CreateDirectory(opener);
                File.WriteAllText(Path.Combine(opener, "mod.json"), """{"id":"Opener","name":"Opener","version":"1.0.0","opens":[".aplttp",".yaml"]}""");
                File.WriteAllText(file, "a seed");
                Check("a kind of file a mod opens", OpenedFiles.Mods(p, "x.APLTTP").SequenceEqual(new[] { "Opener" }) && OpenedFiles.Mods(p, "x.png").Length == 0 && OpenedFiles.Mods(p, "x").Length == 0);
                for (int i = 0; i < 2; i++)
                    OpenedFiles.Give(OpenedFiles.Add(file, false), p);
                var given = Directory.GetFiles(Path.Combine(p.Folder, OpenedFiles.Folder)).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
                Check("given to the profile, one of the same name beside it: " + string.Join(", ", given), given.SequenceEqual(new[] { "tf_selftest (2).aplttp", "tf_selftest.aplttp" }) && File.Exists(file) && OpenedFiles.All.Length == 0);
                Directory.Delete(Path.Combine(p.Folder, OpenedFiles.Folder), true);
                Check("the first launcher keeps its files", !OpenedFiles.LeftToTheOther(new[] { file }) && OpenedFiles.All.Length == 1);
                OpenedFiles.Forget(OpenedFiles.All[0]);
                Check("a second one leaves them to it", OpenedFiles.LeftToTheOther(new[] { file }) && !OpenedFiles.LeftToTheOther(Array.Empty<string>()));
                Check("the first one finds them", OpenedFiles.Look() == 1 && OpenedFiles.All is [{ Name: "tf_selftest.aplttp" }] && OpenedFiles.Look() == 0);
                OpenedFiles.Forget(OpenedFiles.All[0]);
                File.Delete(file);
                Directory.Delete(opener, true);
            }
            Check("a new profile has no ROM: no game started", GameData.DataFor(p) == null && GameInstall.Play(p, out string noRom) == null && noRom.Contains("ROM"));
            if (GameData.All().FirstOrDefault() is { } rom)
            {
                p.Rom = rom.Sha1;
                p.Save();
                ProfileStore.Reload();
                p = ProfileStore.Find(p.Id);
                Check("its ROM chosen: kept in profile.json, its data found", p.Rom == rom.Sha1 && GameData.DataFor(p) == rom.DataPath);
                // the GD Editor's New project: an empty game (one map of the size asked, Link in its middle), the real game
                var empty = GameData.CreateProject(rom.Sha1, "Self test project", true, 40, 20);
                var world = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(empty.Folder, GameData.WorldFile)))!;
                Check("New project, empty: a copy with its project file, one 40 x 20 map, Link in its middle",
                    File.Exists(empty.DataPath) && (string)world["Kind"]! == "Empty" && (int)world["Maps"]![0]!["Width"]! == 40 && (int)world["Maps"]![0]!["Height"]! == 20
                    && (int)world["Start"]!["X"]! == 20 && (int)world["Start"]!["Y"]! == 10 && GameData.ProjectKind(empty) == "Empty");
                var real = GameData.CreateProject(rom.Sha1, "Self test real", false, 30, 30);
                Check("New project, the real game: its kind, no map of its own", GameData.ProjectKind(real) == "Game" && GameData.ProjectKind(rom) == null);
                var copyOf = GameData.CreateFrom(empty.Sha1, "Self test copy");
                Check("a copy of a project keeps its project file", GameData.ProjectKind(copyOf) == "Empty");
                // a game shared with the GD Editor (Share my game): made from the empty project changed, added back from the ROM
                {
                    byte[] dat = File.ReadAllBytes(empty.DataPath);
                    dat[^1] ^= 0x5a;   // (the last asset's last byte: the game data changed, as the editor would)
                    File.WriteAllBytes(empty.DataPath, dat);
                    string tf = Path.Combine(Path.GetTempPath(), "tf_selftest_shared" + Triforge.RomData.SharedGame.Extension);
                    var info = new Triforge.RomData.SharedGame.Info { Name = "Self test shared", Kind = "Empty", Rom = rom.Sha1, RomLabel = rom.Label, Language = rom.Language };
                    Triforge.RomData.SharedGame.Make(tf, info, empty.DataPath, GameData.DataOf(rom), null, null, empty.Folder, new[] { GameData.WorldFile });
                    var added = GameData.AddShared(tf);
                    Check("a shared game added: rebuilt from the ROM, the author's data byte for byte, its project file",
                        File.ReadAllBytes(added.DataPath).AsSpan().SequenceEqual(dat) && GameData.ProjectKind(added) == "Empty" && added.Shown == "Self test shared" && added.Edited && added.Base == rom.Sha1);
                    var bad = new Triforge.RomData.SharedGame.Info { Name = "No ROM", Rom = new string('0', 40), RomLabel = "Japan 1.0" };
                    Triforge.RomData.SharedGame.Make(tf, bad, empty.DataPath, GameData.DataOf(rom), null, null, empty.Folder, Array.Empty<string>());
                    string said = null;
                    try { GameData.AddShared(tf); } catch (InvalidDataException ex) { said = ex.Message; }
                    Check("a shared game of a ROM not added: refused, the version named: " + said, said != null && said.Contains("Japan 1.0"));
                    File.Delete(tf);
                    GameData.Remove(added.Sha1);
                }
                var example = GameData.CreateExample(rom.Sha1, "Self test example");
                var ew = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(example.Folder, GameData.WorldFile)))!;
                Check("New project, the example: its two maps, its events, its tileset and item icon, the name given",
                    (string)ew["Name"]! == "Self test example" && ew["Maps"]!.AsArray().Count == 2 && File.Exists(Path.Combine(example.Folder, "zelda3_events.json"))
                    && File.Exists(Path.Combine(example.Folder, "zelda3_tilesets", "1.png")) && File.Exists(Path.Combine(example.Folder, "zelda3_database", "items", "own_1.png")) && GameData.ProjectKind(example) == "Empty");
                GameData.Remove(example.Sha1);
                foreach (var x in new[] { empty, real, copyOf }) GameData.Remove(x.Sha1);
                Check("the projects removed", GameData.Find(empty.Sha1) == null && GameData.Find(real.Sha1) == null);
            }
            // a new profile's game options, through the game: the defaults (60 pictures a second), then one changed
            var opts = GameOptions.Read(p);
            var fps = opts["tabs"]!.AsArray().First(t => (string)t!["tab"] == "VIDEO")!["settings"]!.AsArray().First(x => (string)x!["key"] == "FpsLimit")!;
            Check($"new profile's FPS limit: {fps["choices"]![(int)fps["current"]!]} (60 expected)", (string)fps["choices"]![(int)fps["current"]!] == "60");
            opts = GameOptions.Write(p, new[] { "AUDIO/Volume=5" });
            var vol = opts["tabs"]!.AsArray().First(t => (string)t!["tab"] == "AUDIO")!["settings"]!.AsArray().First(x => (string)x!["key"] == "Volume")!;
            Check("an option stored in the profile's settings.json", (int)vol["current"]! == 5 && File.Exists(Path.Combine(p.Folder, "settings.json")));
            p.Name = "Self test renamed";
            p.Notes = "line one\nline two";
            p.Save();
            ProfileStore.Reload();
            p = ProfileStore.Find(p.Id);
            Check("renamed and notes kept", p.Name == "Self test renamed" && p.Notes == "line one\nline two");

            // a mod and game files from the first profile
            var mod = first.Mods.FirstOrDefault(m => !m.Off);
            Check("first profile has a mod", mod != null);
            ProfileStore.CopyFolder(mod.Folder, Path.Combine(p.ModsFolder, Path.GetFileName(mod.Folder)));
            ProfileStore.CopyFolder(first.SavesFolder, p.SavesFolder);
            var m = p.Mods.Single();
            p.SetOn(m, false);
            Check("mod turned off (in Mods.off)", p.Mods.Single().Off && Directory.Exists(Path.Combine(p.OffFolder, Path.GetFileName(mod.Folder))));
            p.SetOn(p.Mods.Single(), true);
            Check("mod turned on again", !p.Mods.Single().Off);

            var files = p.Files.Count(f => f != null);
            Check("game files read", files > 0);
            var copy = Backups.Make(p);
            Check("backup made", copy != null && File.Exists(copy.Path));
            File.Delete(Path.Combine(p.SavesFolder, "sram.dat"));
            Check("game files gone", p.Files.All(f => f == null));
            using (var fs = File.OpenRead(copy.Path))
                Backups.Restore(p, fs);
            Check("backup brought back", p.Files.Count(f => f != null) == files);
            Check("a copy of the files there was made first", Backups.Of(p).Count == 2);

            string zip = Path.Combine(Path.GetTempPath(), "tf_selftest_saves.zip");
            using (var fs = File.Create(zip))
                Backups.Write(p, fs);
            using (var fs = File.OpenRead(zip))
                Backups.Restore(p, fs);
            Check("game files exported and imported", p.Files.Count(f => f != null) == files);
            File.Delete(zip);

            var dup = ProfileStore.Duplicate(p);
            ProfileStore.Reload();
            Check("duplicated with its mod, files and notes", dup.Mods.Count == 1 && dup.Files.Count(f => f != null) == files && dup.Notes == p.Notes && !Directory.Exists(Path.Combine(dup.Folder, "backups")));

            string shared = Path.Combine(Path.GetTempPath(), "tf_selftest_profile.zip");
            using (var fs = File.Create(shared))
                ProfileStore.Export(p, fs);
            Profile imported;
            using (var fs = File.OpenRead(shared))
                imported = ProfileStore.Import(fs);
            ProfileStore.Reload();
            Check("shared profile imported: its mod, no game file", imported.Mods.Count == 1 && imported.Files.All(f => f == null) && imported.Name != p.Name);
            File.Delete(shared);

            p.Remove(p.Mods.Single());
            Check("mod removed (put away)", p.Mods.Count == 0);

            // a .tfmod (--TF_TFMOD): into the library, into the profile through the game, off, on, removed
            if (LaunchArgs.Get("TF_TFMOD") is { Length: > 0 } tfmod)
            {
                var (added, _) = Library.Add(tfmod);
                Check($"library: {added.Name} {added.Version} added", Library.Find(added.Id) != null);
                string problem = Library.InstallInto(p, added);
                var inst = p.Mods.FirstOrDefault(x => x.Id == added.Id);
                Check($"installed by the game ({problem ?? "no problem"})", problem == null && inst != null && inst.Version == added.Version);
                p.SetOn(inst, false);
                Check("turned off: folder and .tfmod in Mods.off", p.Mods.Single(x => x.Id == added.Id).Off && !p.PackagesOf(added.Id).Any()
                      && p.PackagesOf(added.Id, p.OffFolder).Any());
                Check("installing again turns it on", Library.InstallInto(p, added) == null && !p.Mods.Single(x => x.Id == added.Id).Off);
                p.Remove(p.Mods.Single(x => x.Id == added.Id));
                Check("removed: no folder, no .tfmod left", !p.Mods.Any(x => x.Id == added.Id) && !p.PackagesOf(added.Id).Any());
                Library.Remove(added.Id);
                Check("library: removed", Library.Find(added.Id) == null);
            }

            // the news, the catalogue (read from a file, its packages served by this program), what protects the player
            SelfTestCatalog.Run(Check, p, LaunchArgs.Get("TF_TFMOD"), LaunchArgs.Get("TF_TFMOD2"));

            foreach (var x in new[] { p, dup, imported })
                ProfileStore.Delete(x);
            ProfileStore.Reload();
            Check("profiles deleted (put away)", ProfileStore.Find(p.Id) == null && ProfileStore.Find(dup.Id) == null && ProfileStore.Find(imported.Id) == null);
            Check("the deleted things kept", Directory.GetDirectories(Path.Combine(ProfileStore.LauncherFolder, "deleted")).Length >= 4);
        }
        catch (Exception ex)
        {
            log.AppendLine("FAIL exception: " + ex);
            fails++;
        }
        log.AppendLine(fails == 0 ? "ALL OK" : $"{fails} FAILED");
        File.WriteAllText(logPath, log.ToString());
        return fails == 0 ? 0 : 1;
    }
}
