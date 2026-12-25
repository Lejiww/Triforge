using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The self test's part about the news, the versions, the catalogue and what protects the player: a catalogue read
/// from a file, its packages served by this program on 127.0.0.1 (never the internet), a download with the right
/// SHA-256 and others the launcher must refuse, the mods a mod needs, an older version kept, a package the game
/// refuses (the profile gets back what it had), a .tfmod added by hand (asked once), a shared profile's mods shown.
/// </summary>
internal static class SelfTestCatalog
{
    public static void Run(Action<string, bool> check, Profile p, string tfmod, string tfmod2)
    {
        Rules(check);
        NewsChecks(check);
        CrashChecks(check, p);
        UpdateChecks(check);
        if (string.IsNullOrEmpty(tfmod))
            return;
        string work = Path.Combine(Path.GetTempPath(), $"tf_selftest_catalog_{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        using var server = new LocalFiles();
        string catalogBefore = LaunchArgs.Get("CATALOG"), localBefore = LaunchArgs.Get("ALLOW_LOCAL");
        // (the copy of the catalogue this game folder had is put back at the end)
        string kept = Path.Combine(ProfileStore.LauncherFolder, "catalog.json");
        byte[] keptBefore = File.Exists(kept) ? File.ReadAllBytes(kept) : null;
        try
        {
            Packages(check, p, tfmod, tfmod2, work, server);
        }
        finally
        {
            LaunchArgs.Set("CATALOG", catalogBefore);
            LaunchArgs.Set("ALLOW_LOCAL", localBefore);
            Catalog.Forget();
            if (keptBefore != null)
                File.WriteAllBytes(kept, keptBefore);
            else
                File.Delete(kept);
            try { Directory.Delete(work, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    // ------------------------------------------------------------------ Triforge updated by the launcher
    private static void UpdateChecks(Action<string, bool> check)
    {
        string hash = new('a', 64);
        check("update: a file's SHA-256 found in the release's list; one not there, a line cut short: nothing",
            ProgramUpdate.Listed($"{new string('B', 64)}  other.zip\n{hash.ToUpperInvariant()}  Triforge-1.0.2-win-x64.zip\r\n", "Triforge-1.0.2-win-x64.zip") == hash
            && ProgramUpdate.Listed($"{hash}  Triforge-1.0.2-win-x64.zip", "Triforge-1.0.2-win-x86.zip") == null
            && ProgramUpdate.Listed("abc  a.zip", "a.zip") == null);

        string work = Path.Combine(Path.GetTempPath(), $"tf_selftest_update_{Guid.NewGuid():N}");
        string now = Path.Combine(work, "now"), next = Path.Combine(work, "next"), old = Path.Combine(work, "old");
        void Put(string folder, string name, string text)
        {
            string f = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(f)!);
            File.WriteAllText(f, text);
        }
        string All(string folder) => string.Join("|", Directory.GetFiles(folder, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/') + "=" + File.ReadAllText(f)));
        try
        {
            Put(now, "Triforge.exe", "1"); Put(now, "Gone.dll", "1"); Put(now, "Launcher/a.dll", "1"); Put(now, "Launcher/gone.txt", "1"); Put(now, "Content/x/y", "1");
            Put(now, "saves/sram.dat", "mine"); Put(now, "Profiles/my-game/profile.json", "mine"); Put(now, "settings.json", "mine"); Put(now, "my notes.txt", "mine");
            Put(next, "Triforge.exe", "2"); Put(next, "Launcher/a.dll", "2"); Put(next, "Launcher/new/b.dll", "2"); Put(next, "Content/x/y", "2"); Put(next, "New.dll", "2");
            string before = All(now), wanted = "Content/x/y=2|Launcher/a.dll=2|Launcher/new/b.dll=2|New.dll=2|Profiles/my-game/profile.json=mine|Triforge.exe=2|my notes.txt=mine|saves/sram.dat=mine|settings.json=mine";

            // a file of the new version that cannot be moved (Windows: held open): everything goes back
            if (OperatingSystem.IsWindows())
            {
                bool refused = false;
                using (new FileStream(Path.Combine(next, "Triforge.exe"), FileMode.Open, FileAccess.Read, FileShare.Read))
                    try { ProgramUpdate.Swap(next, now, old); }
                    catch (IOException) { refused = true; }
                check("update: stopped half way, the version before is whole again, the player's files untouched", refused && All(now) == before);
            }
            // a library in use, as the launcher's own while it updates itself: moved all the same
            using (new FileStream(Path.Combine(now, "Launcher", "a.dll"), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                ProgramUpdate.Swap(next, now, old);
            check("update: the program's files changed for the new ones, those it no longer has gone, the player's all there", All(now) == wanted);

            Put(next, "saves/sram.dat", "not yours");
            bool no = false;
            try { ProgramUpdate.Swap(next, now, old + "2"); }
            catch (InvalidDataException) { no = true; }
            check("update: a version that would write over the player's files is refused, nothing changed", no && All(now) == wanted);
        }
        finally
        {
            try { Directory.Delete(work, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    // ------------------------------------------------------------------ versions, the API rule, the game's answer
    private static void Rules(Action<string, bool> check)
    {
        var game = new Version(14, 2);
        check("API rule: the same major and a minor the game has loads; a newer minor, another major do not; not said: not known",
            GameApi.Loads("14.0", game) == true && GameApi.Loads("14.2", game) == true && GameApi.Loads("14.3", game) == false
            && GameApi.Loads("13.9", game) == false && GameApi.Loads("15.0", game) == false
            && GameApi.Loads(null, game) == null && GameApi.Loads("soon", game) == null && GameApi.Loads("14.0", null) == null);
        check("a library never given the API's version (1.0.0.0) is not known: no warning; 14.0.0.0 is API 14.0",
            GameApi.Known(new Version(1, 0, 0, 0)) == null && GameApi.Known(new Version(14, 0, 0, 0)) == new Version(14, 0));
        check("versions compared by their numbers", Versions.Compare("1.10.0", "1.9.0") > 0 && Versions.Same("1.2", "1.2.0") && Versions.Compare("0.9", "1.0.0") < 0);

        var ok = Library.Outcome(0, "OK A-1.0.0.tfmod: installed A 1.0.0 into Mods/A\n");
        var refused = Library.Outcome(1, "OK A-1.0.0.tfmod: installed already\r\nERROR B-2.0.0.tfmod: made for a newer Triforge (API 15.0)\r\n");
        var crashed = Library.Outcome(-1073741819, "");
        var silent = Library.Outcome(1, "");
        check("the game's install read: all in; one refused, named with its reason; a crash and an end with no word are failures",
            ok.Errors.Count == 0 && !ok.Stopped
            && refused.Errors.Count == 1 && !refused.Stopped && refused.Errors[0].File == "B-2.0.0.tfmod" && refused.Errors[0].Why.StartsWith("made for a newer Triforge")
            && crashed.Stopped && silent.Stopped);
    }

    // ------------------------------------------------------------------ the news and the version they announce
    private static void NewsChecks(Action<string, bool> check)
    {
        const string items = "\"items\": [ { \"date\": \"2026-12-24\", \"kind\": \"Update\", \"title\": \"T\", \"text\": \"t\" } ]";
        JsonNode With(string latest) => News.Parse("{ " + (latest == null ? "" : $"\"latest\": {latest}, ") + items + " }");
        var newer = News.UpdateOf(With("{ \"version\": \"1.1.0\", \"date\": \"2027-01-10\", \"url\": \"https://example.org/release\", \"notes\": \"n\" }"), "1.0.0");
        check("news: a newer version announced is offered, with its address", newer is { Version: "1.1.0", Url: "https://example.org/release", Notes: "n" });
        check("news: the same version, an older one, no \"latest\", or an address that is not of the web: nothing offered",
            News.UpdateOf(With("{ \"version\": \"1.0.0\", \"url\": \"https://example.org/\" }"), "1.0.0") == null
            && News.UpdateOf(With("{ \"version\": \"0.9.0\", \"url\": \"https://example.org/\" }"), "1.0.0") == null
            && News.UpdateOf(With(null), "1.0.0") == null
            && News.UpdateOf(With("{ \"version\": \"2.0.0\", \"url\": \"file:///C:/x.exe\" }"), "1.0.0") == null
            && News.UpdateOf(With("{ \"version\": 2, \"url\": 5 }"), "1.0.0") == null);
        var old = News.Parse("{ \"items\": [ { \"date\": \"2026-12-24\", \"title\": \"with a mistake\" } ] }");
        var fresh = News.Parse("{ \"items\": [ { \"date\": \"2026-12-24\", \"title\": \"corrected\" } ] }");
        var stale = News.Parse("{ \"items\": [ { \"date\": \"2026-11-01\", \"title\": \"old\" } ] }");
        check("news: on the same date the copy read last wins (a correction shows); an older copy does not",
            ReferenceEquals(News.Prefer(old, fresh), fresh) && ReferenceEquals(News.Prefer(fresh, stale), fresh) && ReferenceEquals(News.Prefer(null, stale), stale));
        check("news: a text that is no news file is left", News.Parse("[]") == null && News.Parse("{ \"items\": 3 }") == null && News.Parse("not json") == null);

        // --NEWS: the news read from a file, the version it announces
        string file = Path.Combine(Path.GetTempPath(), $"tf_selftest_news_{Guid.NewGuid():N}.json");
        string before = LaunchArgs.Get("NEWS");
        try
        {
            File.WriteAllText(file, "{ \"latest\": { \"version\": \"99.0.0\", \"date\": \"2099-01-01\", \"url\": \"https://example.org/99\" }, \"items\": [ { \"date\": \"2099-01-01\", \"kind\": \"Update\", \"title\": \"Self test\", \"text\": \"t\" } ] }");
            LaunchArgs.Set("NEWS", file);
            var read = News.Read();
            check("news: read from the file given (--NEWS), its item first, its version offered",
                read.Update is { Version: "99.0.0" } && (string)read.Items.AsArray()[0]!["title"] == "Self test");
        }
        finally
        {
            LaunchArgs.Set("NEWS", before);
            File.Delete(file);
        }
    }

    // ------------------------------------------------------------------ the game ended on an error: its report
    private static void CrashChecks(Action<string, bool> check, Profile p)
    {
        check("an end that is an error: Windows' error codes, not a closed console; elsewhere the signals of an error, not a program told to stop",
            CrashReports.Crashed(unchecked((int)0xC0000005), true) && !CrashReports.Crashed(0, true) && !CrashReports.Crashed(124, true)
            && !CrashReports.Crashed(unchecked((int)0xC000013A), true)
            && CrashReports.Crashed(134, false) && CrashReports.Crashed(139, false) && !CrashReports.Crashed(0, false) && !CrashReports.Crashed(137, false) && !CrashReports.Crashed(143, false));

        string file = Path.Combine(p.Folder, CrashReports.FileName);
        byte[] before = File.Exists(file) ? File.ReadAllBytes(file) : null;
        var told = LauncherSettings.Current.CrashTold;
        int error = OperatingSystem.IsWindows() ? unchecked((int)0xC0000005) : 134;
        try
        {
            LauncherSettings.Current.CrashTold = DateTime.UtcNow.AddSeconds(-1);
            File.Delete(file);
            CrashReports.GameOver(p, DateTime.UtcNow, 0);
            check("a game ended well: no report", !File.Exists(file) && CrashReports.Next() == null);
            CrashReports.GameOver(p, DateTime.UtcNow, error);
            var first = CrashReports.Next();
            check("a game stopped by the system: a report made, told once", first != null && first.Profile.Id == p.Id && first.Text.Contains(error.ToString()) && CrashReports.Next() == null);
            File.WriteAllText(file, "the game's own");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(1));   // (a file's time may be told to a few milliseconds only)
            CrashReports.GameOver(p, DateTime.UtcNow.AddSeconds(-5), error);
            check("the game's own report is kept", CrashReports.Next()?.Text == "the game's own");
        }
        finally
        {
            LauncherSettings.Current.CrashTold = told;
            LauncherSettings.Current.Save();
            if (before != null)
                File.WriteAllBytes(file, before);
            else
                File.Delete(file);
        }
    }

    // ------------------------------------------------------------------ the catalogue, its packages, the player's protection
    private static void Packages(Action<string, bool> check, Profile p, string tfmod, string tfmod2, string work, LocalFiles server)
    {
        var real = ModInfo.OfPackage(tfmod);
        string realSha = Net.Sha256(tfmod);
        long realSize = new FileInfo(tfmod).Length;
        server.Add("real.tfmod", tfmod);

        // packages made here: one that needs the real mod, the same in an older version, one that is not what it says
        string needs2 = MakePackage(work, "SelfTestNeeds", "2.0.0", new[] { real.Id });
        string needs1 = MakePackage(work, "SelfTestNeeds", "1.0.0", Array.Empty<string>());
        string lost = MakePackage(work, "SelfTestLost", "1.0.0", new[] { "SelfTestNowhere>=3.0" });
        foreach (string f in new[] { needs2, needs1, lost })
            server.Add(Path.GetFileName(f), f);
        string V(string version, string file, string sha, long size, string api = "14.0", string deps = "") =>
            $"{{ \"version\": \"{version}\", \"api\": \"{api}\", \"dependencies\": [{deps}], \"url\": \"{server.Url}{file}\", \"sha256\": \"{sha}\", \"size\": {size}, \"date\": \"2026-12-20\", \"changes\": \"c\" }}";
        string Of(string file) => V(ModInfo.OfPackage(file).Version, Path.GetFileName(file), Net.Sha256(file), new FileInfo(file).Length,
            deps: string.Join(",", ModInfo.OfPackage(file).Dependencies.Select(d => $"\"{d}\"")));
        string M(string id, string versions, string extra = "") => $"{{ \"id\": \"{id}\", \"name\": \"{id} name\", \"author\": \"A\", \"description\": \"d\", \"license\": \"MIT\", \"tags\": [\"test\"], {extra} \"versions\": [ {versions} ] }}";
        string index = "{ \"format\": 1, \"updated\": \"2026-12-20T00:00:00Z\", \"mods\": [ "
            + M(real.Id, V(real.Version, "real.tfmod", realSha, realSize, real.Api ?? "14.0"), $"\"icon\": \"{server.Url}icon.png\", \"website\": \"https://example.org/\",") + ", "
            + M("SelfTestBadSha", V("1.0.0", "real.tfmod", new string('a', 64), realSize)) + ", "
            + M("SelfTestOtherId", V(real.Version, "real.tfmod", realSha, realSize)) + ", "
            + M("SelfTestSmaller", V("1.0.0", "real.tfmod", realSha, realSize - 1)) + ", "
            + M("SelfTestNeeds", Of(needs2) + ", " + Of(needs1)) + ", "
            + M("SelfTestLost", Of(lost)) + ", "
            + M("SelfTestGone", V("1.0.0", "nothing-there.tfmod", new string('b', 64), 10)) + ", "
            // entries a launcher must leave out: an address that is not https, an id that is no id, no version
            + M("SelfTestHttp", V("1.0.0", "x.tfmod", new string('c', 64), 10).Replace(server.Url, "http://example.org/")) + ", "
            + M("9 bad id", V("1.0.0", "real.tfmod", realSha, realSize)) + ", "
            + M("SelfTestEmpty", "") + " ] }";
        string indexFile = Path.Combine(work, "index.json");
        File.WriteAllText(indexFile, index);

        // without --ALLOW_LOCAL an address of this computer is refused like any other that is not https
        LaunchArgs.Set("ALLOW_LOCAL", null);
        LaunchArgs.Set("CATALOG", indexFile);
        Catalog.Forget();
        Catalog.Refresh(now: true);
        check("catalogue: an http address is refused, on this computer too (only the tests allow 127.0.0.1)", Catalog.Current != null && Catalog.Current.Mods.Count == 0);

        LaunchArgs.Set("ALLOW_LOCAL", "1");
        Catalog.Forget();
        bool changed = Catalog.Refresh(now: true);
        var listed = Catalog.Current?.Mods.Select(m => m.Id).OrderBy(x => x).ToArray() ?? Array.Empty<string>();
        check($"catalogue: read from a file (--CATALOG), the entries that are not well formed left out ({listed.Length} kept)",
            changed && !Catalog.Offline && listed.Length == 7 && !listed.Contains("SelfTestHttp") && !listed.Contains("9 bad id") && !listed.Contains("SelfTestEmpty"));
        check("catalogue: kept for the next time without the internet", File.Exists(Path.Combine(ProfileStore.LauncherFolder, "catalog.json")));

        // the real mod: downloaded, checked, in the library, known as the catalogue's
        if (Library.VersionsOf(real.Id).Count > 0)
            Library.Remove(real.Id);
        double seen = -1;
        var got = Catalog.Fetch(Catalog.Find(real.Id), Catalog.Find(real.Id).Latest(), f => seen = f);
        check($"catalogue: {real.Name} {real.Version} downloaded with the right SHA-256, in the library, its progress told",
            got.Id == real.Id && Library.Find(real.Id, real.Version) != null && seen == 1 && Net.Sha256(Library.Find(real.Id).Source) == realSha);
        check("catalogue: the library's copy is known as coming from the catalogue", Library.OriginOf(Library.Find(real.Id).Source) == "catalogue");
        check("catalogue: nothing left in the downloads folder", !Directory.EnumerateFiles(Path.Combine(ProfileStore.LauncherFolder, "downloads"), "*.tfmod").Any());

        string Refused(string id)
        {
            try
            {
                var m = Catalog.Find(id);
                Catalog.Fetch(m, m.Latest());
                return null;
            }
            catch (InvalidDataException ex) { return ex.Message; }
        }
        string badSha = Refused("SelfTestBadSha");
        check("catalogue: a file with another SHA-256 than the index says is refused, nothing added: " + badSha,
            badSha != null && badSha.Contains("not the one the catalogue lists") && Library.VersionsOf("SelfTestBadSha").Count == 0);
        string otherId = Refused("SelfTestOtherId");
        check("catalogue: a file that says it is another mod is refused: " + otherId, otherId != null && otherId.Contains(real.Id) && Library.VersionsOf("SelfTestOtherId").Count == 0);
        string smaller = Refused("SelfTestSmaller");
        check("catalogue: a file bigger than the index says is refused: " + smaller, smaller != null && Library.VersionsOf("SelfTestSmaller").Count == 0);
        string gone = Refused("SelfTestGone");
        check("catalogue: a file that is not there: said in plain words: " + gone, gone != null && gone.Contains("could not be downloaded"));

        // what a mod needs comes from the catalogue too
        Library.Remove(real.Id);
        var needs = Catalog.Find("SelfTestNeeds");
        var plan = Catalog.Plan(needs, needs.Latest(), out var missing);
        check("catalogue: a mod's plan holds itself and the mod it needs, nothing missing",
            plan.Count == 2 && plan.Any(x => x.Mod.Id == real.Id) && plan.Any(x => x.Mod.Id == "SelfTestNeeds" && x.Version.Version == "2.0.0") && missing.Count == 0);
        Catalog.Plan(Catalog.Find("SelfTestLost"), Catalog.Find("SelfTestLost").Latest(), out var lostMissing);
        check("catalogue: a mod needed that the catalogue does not list is named: " + string.Join(", ", lostMissing), lostMissing.Count == 1 && lostMissing[0].StartsWith("SelfTestNowhere 3.0"));
        var told = new List<string>();
        ModsBridge.Fetch("SelfTestNeeds", "2.0.0", (evt, data) => told.Add(evt));
        check("catalogue: installing it downloads both, the page told as it goes",
            Library.Find("SelfTestNeeds", "2.0.0") != null && Library.Find(real.Id) != null && told.Count >= 3 && told.All(t => t == "download"));
        Catalog.Plan(needs, needs.Latest(), out _);
        check("catalogue: once in the library nothing more is to download", Catalog.Plan(needs, needs.Latest(), out _).Count == 0);

        // an older version asked by its number is kept beside the newer one
        Catalog.Fetch(needs, needs.Find("1.0.0"));
        check("library: an older version asked by its number is kept beside the newer one, the newest still the mod's",
            Library.VersionsOf("SelfTestNeeds").Count == 2 && Library.Find("SelfTestNeeds").Version == "2.0.0" && Library.Find("SelfTestNeeds", "1.0.0") != null);
        Library.Remove("SelfTestNeeds");
        check("library: a mod removed leaves with every version of it", Library.VersionsOf("SelfTestNeeds").Count == 0);

        // the catalogue not reached: what was read last stays, and it is said
        LaunchArgs.Set("CATALOG", Path.Combine(work, "nothing-there.json"));
        Catalog.Refresh(now: true);
        check("catalogue: not reached: said, the last list still shown", Catalog.Offline && Catalog.Find(real.Id) != null);
        Catalog.Forget();
        check("catalogue: not reached at the first read of a start: the copy kept on this computer is shown", Catalog.Current?.Mods.Count == 7);
        File.WriteAllText(Path.Combine(work, "newer.json"), "{ \"format\": 2, \"mods\": [] }");
        LaunchArgs.Set("CATALOG", Path.Combine(work, "newer.json"));
        Catalog.Refresh(now: true);
        check("catalogue: one made for a newer launcher is not used: " + Catalog.Problem, Catalog.Problem != null && Catalog.Problem.Contains("newer Triforge") && Catalog.Find(real.Id) != null);
        LaunchArgs.Set("CATALOG", indexFile);
        Catalog.Forget();
        Catalog.Refresh(now: true);

        // pictures: only pictures, only from inside the mod; the catalogue's read by the program
        server.Add("icon.png", new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, 0, 0, 0, 0, 0 });
        server.Add("page.html", Encoding.ASCII.GetBytes("<html><body>not a picture</body></html>"));
        check("pictures: the catalogue's icon read by the program, as a picture for the page; kept for the next time",
            ModsBridge.Picture(real.Id, "icon", 0)?.StartsWith("data:image/png;base64,") == true && Catalog.Picture(server.Url + "icon.png", keptOnly: true) != null);
        check("pictures: an address that gives no picture gives nothing", Catalog.Picture(server.Url + "page.html") == null && Net.Picture("http://example.org/x.png") == null);
        string folder = Path.Combine(work, "installed");
        Directory.CreateDirectory(Path.Combine(folder, "package"));
        File.WriteAllBytes(Path.Combine(folder, "package", "icon.png"), new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, 0, 0, 0, 0, 0 });
        File.WriteAllText(Path.Combine(folder, "secret.txt"), "not for the page");
        File.WriteAllText(Path.Combine(work, "outside.png"), "outside the mod");
        var inFolder = new ModInfo { Id = "X", Source = folder };
        string system = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "win.ini");
        check("pictures: a mod's mod.json cannot make the launcher read a file outside the mod, nor a file that is no picture",
            inFolder.Picture("package/icon.png") != null && inFolder.Picture("secret.txt") == null && inFolder.Picture("../outside.png") == null
            && inFolder.Picture(Path.Combine(work, "outside.png")) == null && inFolder.Picture(system) == null && inFolder.Picture("/etc/passwd") == null
            && inFolder.Picture("package\\..\\..\\outside.png") == null);

        // a .tfmod added by hand: asked once when the catalogue does not list it
        string hand = MakePackage(work, "SelfTestByHand", "1.0.0", Array.Empty<string>());
        var offered = JsonSerializer.SerializeToNode(ModsBridge.Offer(new[] { hand }, temp: false), State.Json)!;
        check("by hand: a .tfmod the catalogue does not list waits for the player's answer", offered["asked"]!.AsArray().Count == 1 && offered["added"]!.AsArray().Count == 0 && Library.Find("SelfTestByHand") == null);
        var no = JsonSerializer.SerializeToNode(ModsBridge.Confirm((string)offered["asked"]![0]!["token"], false), State.Json)!;
        check("by hand: answered no: not added", no["added"]!.AsArray().Count == 0 && Library.Find("SelfTestByHand") == null);
        offered = JsonSerializer.SerializeToNode(ModsBridge.Offer(new[] { hand }, temp: false), State.Json)!;
        var yes = JsonSerializer.SerializeToNode(ModsBridge.Confirm((string)offered["asked"]![0]!["token"], true), State.Json)!;
        check("by hand: answered yes: added, known as added by the player", yes["added"]!.AsArray().Count == 1 && Library.Find("SelfTestByHand") != null && Library.OriginOf(Library.Find("SelfTestByHand").Source) == "hand");
        Library.Remove("SelfTestByHand");
        offered = JsonSerializer.SerializeToNode(ModsBridge.Offer(new[] { hand }, temp: false), State.Json)!;
        check("by hand: the same file again is not asked about twice", offered["asked"]!.AsArray().Count == 0 && offered["added"]!.AsArray().Count == 1);
        Library.Remove("SelfTestByHand");
        Library.Remove(real.Id);
        offered = JsonSerializer.SerializeToNode(ModsBridge.Offer(new[] { tfmod }, temp: false), State.Json)!;
        check("by hand: the very file the catalogue lists is added without a question", offered["asked"]!.AsArray().Count == 0 && offered["added"]!.AsArray().Count == 1);
        string notMod = Path.Combine(work, "notes.tfmod");
        File.WriteAllText(notMod, "no zip");
        offered = JsonSerializer.SerializeToNode(ModsBridge.Offer(new[] { notMod }, temp: false), State.Json)!;
        check("by hand: a file that is no mod is said so, nothing asked", offered["problems"]!.AsArray().Count == 1 && offered["asked"]!.AsArray().Count == 0);

        // a piece of a dropped file that is not base64, a file past the size a mod may have: answered, nothing kept
        bool dropRefused = false;
        try { ModsBridge.Drop(new JsonObject { ["token"] = "selftest", ["name"] = "x.tfmod", ["data"] = "***", ["last"] = true }); }
        catch (InvalidDataException) { dropRefused = true; }
        check("dropped file: a piece that cannot be read is refused", dropRefused);

        // into a profile through the game; a package the game refuses: the profile gets back what it had
        var lib = Library.Find(real.Id);
        string problem = Library.InstallInto(p, lib);
        check($"profile: the catalogue's mod installed by the game ({problem ?? "no problem"})", problem == null && p.Mods.Any(x => x.Id == real.Id && x.Version == real.Version));
        string broken = BrokenCopy(work, tfmod, "99.0.0");
        var brokenInfo = ModInfo.OfPackage(broken);
        string refusedWhy = Library.InstallInto(p, brokenInfo);
        var after = p.Mods.FirstOrDefault(x => x.Id == real.Id);
        var packages = p.PackagesOf(real.Id).Select(Path.GetFileName).ToList();
        check("profile: a package the game refuses is said in plain words: " + refusedWhy, refusedWhy != null && refusedWhy.Contains("could not be installed"));
        check($"profile: it keeps the version it had and its .tfmod ({string.Join(", ", packages)}), the refused one is not left there",
            after != null && after.Version == real.Version && packages.Count == 1 && packages[0] == Path.GetFileName(lib.Source));
        check("profile: what went wrong is kept in the launcher's install.log", File.Exists(Path.Combine(ProfileStore.LauncherFolder, "install.log")));
        var fresh = ProfileStore.Create(ProfileStore.FreeName("Self test refused"));
        string refusedNew = Library.InstallInto(fresh, brokenInfo);
        check("profile: refused in a profile that did not have the mod: nothing of it left", refusedNew != null && !fresh.PackagesOf(real.Id).Any() && !fresh.Mods.Any());
        ProfileStore.Delete(fresh);
        ProfileStore.Reload();

        // a shared profile: its mods shown before it is imported, the catalogue's told from the others
        string zip = Path.Combine(work, "shared.zip");
        using (var fs = File.Create(zip))
            ProfileStore.Export(p, fs);
        ProfileStore.Shared shared;
        using (var fs = File.OpenRead(zip))
            shared = ProfileStore.Inspect(fs);
        var sharedReal = shared.Mods.FirstOrDefault(m => m.Id == real.Id);
        check($"shared profile: its mods listed before anything is made ({string.Join(", ", shared.Mods.Select(m => $"{m.Name}{(m.FromCatalogue ? " [catalogue]" : "")}"))})",
            sharedReal != null && sharedReal.FromCatalogue && sharedReal.Version == real.Version);
        // the same profile with the mod's library changed: no longer the catalogue's
        string changedZip = Path.Combine(work, "shared-changed.zip");
        File.Copy(zip, changedZip);
        using (var z = ZipFile.Open(changedZip, ZipArchiveMode.Update))
        {
            var dll = z.Entries.First(e => e.FullName.StartsWith($"Mods/{real.Id}/", StringComparison.Ordinal) && e.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase));
            string name = dll.FullName;
            dll.Delete();
            using var s = z.CreateEntry(name).Open();
            s.Write(Encoding.ASCII.GetBytes("another program"));
        }
        using (var fs = File.OpenRead(changedZip))
            shared = ProfileStore.Inspect(fs);
        check("shared profile: a mod whose program was changed is not shown as the catalogue's", shared.Mods.First(m => m.Id == real.Id).FromCatalogue == false);
        using (var z = ZipFile.Open(changedZip, ZipArchiveMode.Update))
            z.CreateEntry("../outside.txt");
        bool outside = false;
        using (var fs = File.OpenRead(changedZip))
        {
            try { ProfileStore.Import(fs); }
            catch (InvalidDataException) { outside = true; }
        }
        ProfileStore.Reload();
        check("shared profile: a file outside the profile: refused, no half-made profile left", outside && !ProfileStore.All.Any(x => x.Name.StartsWith(p.Name + " ", StringComparison.Ordinal) && x.Id != p.Id && x.Mods.Count == 0 && !File.Exists(Path.Combine(x.Folder, Profile.FileName))));

        // updates from the catalogue (--TF_TFMOD2: a newer version of the same mod), a version kept
        if (!string.IsNullOrEmpty(tfmod2))
        {
            var newer = ModInfo.OfPackage(tfmod2);
            server.Add("newer.tfmod", tfmod2);
            File.WriteAllText(indexFile, "{ \"format\": 1, \"mods\": [ " + M(real.Id,
                V(newer.Version, "newer.tfmod", Net.Sha256(tfmod2), new FileInfo(tfmod2).Length, newer.Api ?? "14.0") + ", " + V(real.Version, "real.tfmod", realSha, realSize, real.Api ?? "14.0")) + " ] }");
            Catalog.Refresh(now: true);
            var installed = p.Mods.First(x => x.Id == real.Id);
            var update = ModsBridge.UpdateFor(p, installed, Library.All());
            // (a game whose API is known refuses a mod made for another: no update is offered then)
            bool loadable = GameApi.Loads(newer.Api) != false;
            check($"updates: a newer version in the catalogue is offered to the profile ({update?.Version ?? "none"})",
                loadable ? update is { FromCatalogue: true } && update.Value.Version == newer.Version : update == null);
            if (loadable)
            {
                p.Keep(real.Id, real.Version);
                check("updates: a mod kept at its version is offered none, \"Update all\" leaves it",
                    ModsBridge.UpdateFor(p, installed, Library.All()) == null
                    && JsonSerializer.SerializeToNode(ModsBridge.UpdateAll(p, null), State.Json)!["done"]!.AsArray().Count == 0 && p.Mods.First(x => x.Id == real.Id).Version == real.Version);
                p.Keep(real.Id, null);
                var all = JsonSerializer.SerializeToNode(ModsBridge.UpdateAll(p, null), State.Json)!;
                check($"updates: \"Update all\" downloads it from the catalogue and the game installs it ({all["problems"]!.ToJsonString()})",
                    all["done"]!.AsArray().Count == 1 && p.Mods.First(x => x.Id == real.Id).Version == newer.Version && Library.Find(real.Id).Version == newer.Version);
                var state = JsonSerializer.SerializeToNode(ModsBridge.Install(real.Id, real.Version, new[] { p.Id }, false, keep: true), State.Json)!;
                // (the older version is no longer in the library after the update: asked from the catalogue again)
                if (state["done"]!.AsArray().Count == 0)
                {
                    ModsBridge.Fetch(real.Id, real.Version, null);
                    state = JsonSerializer.SerializeToNode(ModsBridge.Install(real.Id, real.Version, new[] { p.Id }, false, keep: true), State.Json)!;
                }
                check("versions: the older one installed by its number, the profile kept at it",
                    state["done"]!.AsArray().Count == 1 && p.Mods.First(x => x.Id == real.Id).Version == real.Version && ProfileStore.Find(p.Id).KeptAt(real.Id) == real.Version);
            }
        }

        var there = p.Mods.FirstOrDefault(x => x.Id == real.Id);
        if (there != null)
            p.Remove(there);
        if (Library.VersionsOf(real.Id).Count > 0)
            Library.Remove(real.Id);
    }

    // A package made here: a zip with only a mod.json (enough for the launcher, which never installs it itself).
    private static string MakePackage(string folder, string id, string version, string[] dependencies)
    {
        string file = Path.Combine(folder, $"{id}-{version}.tfmod");
        using var zip = ZipFile.Open(file, ZipArchiveMode.Create);
        using var s = zip.CreateEntry("mod.json").Open();
        s.Write(JsonSerializer.SerializeToUtf8Bytes(new { format = 1, id, name = id, version, author = "Self test", api = "14.0", dependencies, files = new Dictionary<string, string>() }));
        return file;
    }

    // A copy of a real package given another version, one of its files changed: the launcher reads it, the game refuses it.
    private static string BrokenCopy(string folder, string tfmod, string version)
    {
        var info = ModInfo.OfPackage(tfmod);
        string file = Path.Combine(folder, $"{info.Id}-{version}.tfmod");
        File.Copy(tfmod, file, true);
        using var zip = ZipFile.Open(file, ZipArchiveMode.Update);
        var manifest = zip.GetEntry("mod.json")!;
        JsonNode json;
        using (var s = manifest.Open())
            json = JsonNode.Parse(s)!;
        json["version"] = version;
        manifest.Delete();
        using (var s = zip.CreateEntry("mod.json").Open())
            s.Write(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var changed = zip.Entries.First(e => e.FullName != "mod.json" && !e.FullName.EndsWith('/'));
        string name = changed.FullName;
        changed.Delete();
        using (var s = zip.CreateEntry(name).Open())
            s.Write(Encoding.ASCII.GetBytes("not the file listed"));
        return file;
    }

    /// <summary>A few files served on 127.0.0.1 by this program, for the time of the test (GET only).</summary>
    private sealed class LocalFiles : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly Dictionary<string, Func<byte[]>> _files = new();
        private volatile bool _closed;

        public string Url { get; }

        public LocalFiles()
        {
            _listener.Start();
            Url = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/";
            new Thread(Serve) { IsBackground = true }.Start();
        }

        public void Add(string name, string file) { lock (_files) _files[name] = () => File.ReadAllBytes(file); }
        public void Add(string name, byte[] bytes) { lock (_files) _files[name] = () => bytes; }

        private void Serve()
        {
            while (!_closed)
            {
                try
                {
                    using var client = _listener.AcceptTcpClient();
                    using var stream = client.GetStream();
                    var reader = new StreamReader(stream, Encoding.ASCII);
                    string first = reader.ReadLine() ?? "";
                    while (!string.IsNullOrEmpty(reader.ReadLine())) { }
                    string[] parts = first.Split(' ');
                    Func<byte[]> body = null;
                    if (parts.Length >= 2 && parts[0] == "GET")
                        lock (_files)
                            _files.TryGetValue(parts[1].TrimStart('/'), out body);
                    byte[] bytes = body?.Invoke() ?? Array.Empty<byte>();
                    byte[] head = Encoding.ASCII.GetBytes($"HTTP/1.1 {(body != null ? "200 OK" : "404 Not Found")}\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
                    stream.Write(head);
                    stream.Write(bytes);
                }
                catch (Exception ex) when (ex is SocketException or IOException or ObjectDisposedException or InvalidOperationException) { }
            }
        }

        public void Dispose()
        {
            _closed = true;
            _listener.Stop();
        }
    }
}
