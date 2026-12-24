using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A mod's mod.json: what the game and the tools know of it without loading its library. Written by the packer
/// (<see cref="ModPackages.Pack"/>) from the mod's own code (its <see cref="Mod"/> class), never by hand; read when a
/// .tfmod is installed. Kept in the mod's folder once installed.
/// </summary>
internal sealed class ModManifest
{
    /// <summary>This file's own format (1 now): a newer one the game cannot read is refused.</summary>
    public const int CurrentFormat = 1;

    public int Format { get; set; } = CurrentFormat;
    public string Id { get; set; }
    public string Name { get; set; }
    public string Version { get; set; }
    public string Author { get; set; }
    public string Description { get; set; }
    public string Website { get; set; }
    /// <summary>The modding API it was built for ("7.5").</summary>
    public string Api { get; set; }
    /// <summary>The mods it needs, as its code gives them ("ExtendedPlus", "ExtendedPlus>=1.2").</summary>
    public string[] Dependencies { get; set; } = Array.Empty<string>();
    /// <summary>The kinds of files it opens (".aplttp"), as its code gives them.</summary>
    public string[] Opens { get; set; }
    /// <summary>Its library (the file with its Mod class); null: a pack with no code.</summary>
    public string Entry { get; set; }
    // for the players and the catalog
    public string Icon { get; set; }
    public string Banner { get; set; }
    public string[] Screenshots { get; set; } = Array.Empty<string>();
    public string[] Tags { get; set; } = Array.Empty<string>();
    public string License { get; set; }
    /// <summary>What changed in this version (the project's Package/changes.md).</summary>
    public string Changes { get; set; }
    /// <summary>Every file of the package (paths with '/') and its SHA-256, lower-case hex.</summary>
    public Dictionary<string, string> Files { get; set; } = new();
    public BuildInfo Built { get; set; }

    public sealed class BuildInfo
    {
        /// <summary>When the package was made (UTC, ISO 8601).</summary>
        public string Date { get; set; }
        /// <summary>The game's modding API that made it.</summary>
        public string GameApi { get; set; }
        /// <summary>The library built in Release (false: Debug, slower).</summary>
        public bool Optimized { get; set; }
    }

    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static ModManifest Read(Stream s) => JsonSerializer.Deserialize<ModManifest>(s, Json);
    public static ModManifest ReadFile(string path)
    {
        try
        {
            using var f = File.OpenRead(path);
            return Read(f);
        }
        catch (Exception) { return null; }
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);
}

/// <summary>A dependency as a mod gives it: "Id" or "Id>=1.2" (that version or a newer one).</summary>
internal readonly record struct ModDependency(string Id, Version Minimum)
{
    /// <summary>Its parts, or null when the text is not one ("Id", "Id>=major.minor[.patch]").</summary>
    public static ModDependency? Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        text = text.Trim();
        int ge = text.IndexOf(">=", StringComparison.Ordinal);
        string id = (ge < 0 ? text : text[..ge]).Trim();
        if (!Mod.IsValidId(id))
            return null;
        if (ge < 0)
            return new ModDependency(id, null);
        return System.Version.TryParse(text[(ge + 2)..].Trim(), out var v) ? new ModDependency(id, v) : null;
    }

    /// <summary>True when <paramref name="version"/> is enough.</summary>
    public bool Accepts(Version version) => Minimum == null || version != null && Normal(version) >= Normal(Minimum);

    private static Version Normal(Version v) => new(v.Major, Math.Max(v.Minor, 0), Math.Max(v.Build, 0));

    public override string ToString() => Minimum == null ? Id : $"{Id}>={Minimum}";
}

/// <summary>
/// Mods in one file: a .tfmod is a zip with the mod's mod.json (<see cref="ModManifest"/>) and its files. The game
/// installs those put in its Mods folder when it starts (each into Mods/&lt;its id&gt;, checked file by file against
/// mod.json; an older version is replaced, the mod's settings and the files it made are kept), then loads the mods as
/// ever. The mod template's Publish makes one (<see cref="Pack"/>, the program's --pack).
/// </summary>
internal static class ModPackages
{
    public const string Extension = ".tfmod";
    public const string ManifestName = "mod.json";
    /// <summary>The package's own pictures and notes, beside the mod's files.</summary>
    public const string PackageFolder = "package";

    // ------------------------------------------------------------------ installing

    /// <summary>Installs every .tfmod of the Mods folder that is not installed yet (a problem: in the log and on the loading screen).</summary>
    public static void InstallAll(string root)
    {
        if (!Directory.Exists(root))
            return;
        foreach (string file in Directory.GetFiles(root, "*" + Extension).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                string done = Install(file, root);
                if (done != null)
                    ModLog.Write("packages", $"{Path.GetFileName(file)}: {done}");
            }
            catch (Exception ex)
            {
                ModLog.Write("packages", ModLogLevel.Error, $"{Path.GetFileName(file)} cannot be installed: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// The launcher's --install-mods: every .tfmod of the profile's Mods folder installed now, as at the game's start,
    /// with no game (a line a package on the output: "OK file: what was done" or "ERROR file: why"). 0 when all went in.
    /// </summary>
    public static int InstallCommand(string root)
    {
        int errors = 0;
        if (!Directory.Exists(root))
            return 0;
        foreach (string file in Directory.GetFiles(root, "*" + Extension).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                Console.WriteLine($"OK {Path.GetFileName(file)}: {Install(file, root) ?? "installed already"}");
            }
            catch (Exception ex)   // whatever a broken package throws: the others still go in
            {
                errors++;
                Console.WriteLine($"ERROR {Path.GetFileName(file)}: {ex.Message}");
            }
        }
        return errors == 0 ? 0 : 1;
    }

    /// <summary>The most a package may unpack to: more is refused before anything is written.</summary>
    public const long MaxUnpackedBytes = 4L << 30;

    /// <summary>
    /// Installs one package into root/&lt;its id&gt;: what was done ("installed ..."), null when that version is there
    /// already. Throws (with the reason) when the package is broken: nothing of it is installed then.
    /// </summary>
    public static string Install(string file, string root)
    {
        ZipArchive opened;
        try { opened = ZipFile.OpenRead(file); }
        catch (InvalidDataException) { throw new InvalidDataException("it is damaged, or not a Triforge mod package"); }
        using var zip = opened;
        var manifestEntry = zip.GetEntry(ManifestName) ?? throw new InvalidDataException($"no {ManifestName} in it");
        ModManifest m;
        using (var s = manifestEntry.Open())
            m = ModManifest.Read(s) ?? throw new InvalidDataException($"{ManifestName} is empty");
        if (m.Format > ModManifest.CurrentFormat)
            throw new InvalidDataException($"made for a newer Triforge (package format {m.Format}): update the game");
        if (!Mod.IsValidId(m.Id))
            throw new InvalidDataException($"invalid mod id '{m.Id}'");
        if (Mod.IsReservedId(m.Id))
            throw new InvalidDataException($"the id '{m.Id}' is kept by the game");
        // made for this game's modding API (the version its library was built with, written when it was packed)
        if (!string.IsNullOrWhiteSpace(m.Api) && Version.TryParse(m.Api, out var builtFor) && !ModApi.IsCompatible(builtFor))
            throw new InvalidDataException(ModApi.WhyNot(builtFor));
        if (m.Files == null || m.Files.Count == 0)
            throw new InvalidDataException("it lists no file");
        // the version installed: the same one, nothing more is read (its files are neither checked nor unpacked again);
        // another one, newer or older, takes its place
        string target = Path.Combine(root, m.Id);
        var installed = ModManifest.ReadFile(Path.Combine(target, ManifestName));
        if (installed != null && SameVersion(installed.Version, m.Version))
            return null;
        // every file listed is there and as listed; nothing else in it; no path out of the mod's folder
        var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
        long unpacked = 0;
        foreach (var e in zip.Entries.Where(e => e.FullName != ManifestName && !e.FullName.EndsWith('/')))
        {
            if (!entries.TryAdd(e.FullName, e))
                throw new InvalidDataException($"{e.FullName} is in it twice");
            if ((unpacked += e.Length) > MaxUnpackedBytes)
                throw new InvalidDataException($"it unpacks to more than {MaxUnpackedBytes >> 30} GB");
        }
        foreach (var (path, hash) in m.Files)
        {
            if (!SafePath(path))
                throw new InvalidDataException($"a file outside the mod's folder: {path}");
            if (!entries.TryGetValue(path, out var e))
                throw new InvalidDataException($"{path} is missing");
            using var s = e.Open();
            if (!string.Equals(Sha256(s), hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"{path} is damaged or was changed (its SHA-256 differs from mod.json's)");
        }
        if (entries.Keys.FirstOrDefault(k => !m.Files.ContainsKey(k)) is { } extra)
            throw new InvalidDataException($"{extra} is not listed in mod.json");
        if (m.Entry != null && !m.Files.ContainsKey(m.Entry))
            throw new InvalidDataException($"its library {m.Entry} is not in it");


        // into a folder of its own first, then over the mod's folder: the files of the version before that this one
        // has no more go, the others (its settings.json, what the mod wrote) stay
        string temp = Path.Combine(root, $".installing-{m.Id}");
        if (Directory.Exists(temp))
            Directory.Delete(temp, true);
        Directory.CreateDirectory(temp);
        try
        {
            foreach (var path in m.Files.Keys)
            {
                string to = Path.Combine(temp, path.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                entries[path].ExtractToFile(to, overwrite: true);
            }
            Directory.CreateDirectory(target);
            if (installed?.Files != null)
                foreach (var old in installed.Files.Keys.Where(k => !m.Files.ContainsKey(k) && SafePath(k)))
                {
                    string f = Path.Combine(target, old.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(f))
                        File.Delete(f);
                }
            foreach (var path in m.Files.Keys)
            {
                string to = Path.Combine(target, path.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(Path.Combine(temp, path.Replace('/', Path.DirectorySeparatorChar)), to, overwrite: true);
            }
            File.WriteAllText(Path.Combine(target, ManifestName), m.ToJson());
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch (IOException) { }
        }
        return installed == null
            ? $"installed {m.Name} {m.Version} into Mods/{m.Id}"
            : $"{(Older(m.Version, installed.Version) ? "went back" : "updated")} {m.Name} {installed.Version} -> {m.Version} (Mods/{m.Id}; its settings kept)";
    }

    // Versions compared as numbers ("1.2" is "1.2.0"); text that is no version compared as it is.
    private static bool SameVersion(string a, string b) =>
        System.Version.TryParse(a, out var va) && System.Version.TryParse(b, out var vb)
            ? Normal(va) == Normal(vb) : string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool Older(string a, string b) =>
        System.Version.TryParse(a, out var va) && System.Version.TryParse(b, out var vb) && Normal(va) < Normal(vb);

    private static Version Normal(Version v) => new(v.Major, Math.Max(v.Minor, 0), Math.Max(v.Build, 0));

    // A relative path inside the mod's folder ('/' between folders, no "..", no drive, no root).
    private static bool SafePath(string path) =>
        !string.IsNullOrEmpty(path) && !path.StartsWith('/') && !path.Contains('\\') && !path.Contains(':')
        && path.Split('/').All(p => p.Length > 0 && p != "." && p != "..");

    private static string Sha256(Stream s) => Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();

    // ------------------------------------------------------------------ making one

    /// <summary>What the packer did: the mod's mod.json, the file made, the problems (errors stop it) and the remarks.</summary>
    internal sealed class PackReport
    {
        public bool Ok { get; set; }
        public string Package { get; set; }
        public ModManifest Manifest { get; set; }
        /// <summary>The icon's file on disk (for the window), null without one.</summary>
        public string IconFile { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        /// <summary>What was done that is no problem (the game's own files left out...).</summary>
        public List<string> Notes { get; set; } = new();
        /// <summary>The mod's own website (its code's Website), the one the package's settings may replace.</summary>
        public string CodeWebsite { get; set; }
    }

    /// <summary>
    /// What a mod's package says beside its code (Package/package.json, written by the publish panel): where to find
    /// it, its license, its tags and what changed in this version. Its pictures are files beside it (icon.png,
    /// banner.png, screenshots/).
    /// </summary>
    internal sealed class PackageInfo
    {
        public const string FileName = "package.json";
        /// <summary>Its website; null: the code's (the mod's Website).</summary>
        public string Website { get; set; }
        public string License { get; set; }
        public string[] Tags { get; set; } = Array.Empty<string>();
        public string Changes { get; set; }

        public static PackageInfo Read(string dir)
        {
            string f = dir == null ? null : Path.Combine(dir, FileName);
            if (f == null || !File.Exists(f))
                return new PackageInfo();
            try { return JsonSerializer.Deserialize<PackageInfo>(File.ReadAllText(f), ModManifest.Json) ?? new PackageInfo(); }
            catch (Exception) { return new PackageInfo(); }
        }
    }

    /// <summary>
    /// Makes a mod's .tfmod (<paramref name="outPath"/>: the file, or a folder for &lt;Id&gt;-&lt;Version&gt;.tfmod) from the
    /// mod built (<paramref name="buildDir"/>: its library and files, as the mod's project publishes them) and its
    /// package folder (<paramref name="assetsDir"/>: package.json, icon.png, banner.png, screenshots/; may be missing).
    /// The mod's information is read from its own Mod class, checked as the game checks it when it loads mods: a
    /// package made is a mod the game takes. <paramref name="dry"/>: only the checks and mod.json, no file made (the
    /// publish panel's view). <paramref name="tags"/> and <paramref name="license"/>, when given, replace package.json's.
    /// </summary>
    public static PackReport Pack(string buildDir, string assetsDir, string outPath, bool dry, string[] tags = null, string license = null)
    {
        var r = new PackReport();
        if (!Directory.Exists(buildDir))
        {
            r.Errors.Add($"the mod's build folder is not there: {buildDir}");
            return r;
        }
        // the mod, as the loader finds it
        var found = ModLoader.Describe(buildDir);
        var mods = found.Where(e => e.Mod != null).ToList();
        foreach (var bad in found.Where(e => e.Mod == null))
            r.Errors.Add(bad.Problem);
        if (mods.Count == 0)
        {
            r.Errors.Add("no class deriving from Mod in the build (is the project built?)");
            return r;
        }
        if (mods.Count > 1)
        {
            r.Errors.Add($"one mod per package: the build has {mods.Count} ({string.Join(", ", mods.Select(e => e.Mod.GetType().Name))})");
            return r;
        }
        var entry = mods[0];
        var mod = entry.Mod;
        if (entry.Problem.Length > 0)
            r.Errors.Add(entry.Problem);
        if (ModLoader.CheckInfo(mod) is { Length: > 0 } missing)
            r.Errors.Add(missing);
        string Get(Func<string> f) { try { return f()?.Trim(); } catch (Exception ex) { r.Errors.Add(ex.Message); return null; } }
        Version GetV(Func<Version> f) { try { return f(); } catch (Exception ex) { r.Errors.Add(ex.Message); return null; } }
        string id = Get(() => mod.Id);
        if (id != null && !Mod.IsValidId(id))
            r.Errors.Add($"invalid id '{id}' (letters, digits and '_', starting with a letter, 64 at most)");
        var version = GetV(() => mod.Version);
        var api = GetV(() => mod.ApiVersion);
        if (api == null || !ModApi.IsCompatible(api))
            r.Errors.Add(ModApi.WhyNot(api));
        if (ModApi.ReachesBeneath(entry.Assembly) is { Count: > 0 } beneath)
            r.Errors.Add($"its library references {string.Join(", ", beneath)}: a mod reaches the game through Triforge.Api only (what is missing there is asked for, not taken from the game's own code)");
        if (id != null && Mod.IsReservedId(id))
            r.Errors.Add($"the id '{id}' is kept by the game: choose another");
        string[] deps;
        try { deps = mod.Dependencies ?? Array.Empty<string>(); }
        catch (Exception ex) { r.Errors.Add(ex.Message); deps = Array.Empty<string>(); }
        foreach (var d in deps)
            if (ModDependency.Parse(d) == null)
                r.Errors.Add($"dependency '{d}': write a mod's id, or id>=version (\"ExtendedPlus>=1.2\")");
            else if (string.Equals(ModDependency.Parse(d)!.Value.Id, id, StringComparison.OrdinalIgnoreCase))
                r.Errors.Add("the mod depends on itself");

        string[] opens;
        try { opens = (mod.Opens ?? Array.Empty<string>()).Select(k => k.Trim().ToLowerInvariant()).Distinct().ToArray(); }
        catch (Exception ex) { r.Errors.Add(ex.Message); opens = Array.Empty<string>(); }
        foreach (string k in opens.Where(k => k.Length < 2 || k[0] != '.' || !k.Skip(1).All(char.IsAsciiLetterOrDigit)))
            r.Errors.Add($"a kind of file it opens, '{k}': write its ending (\".json\")");

        var info = PackageInfo.Read(assetsDir);
        if (tags is { Length: > 0 }) info.Tags = tags;
        if (!string.IsNullOrWhiteSpace(license)) info.License = license;
        r.CodeWebsite = NullIfEmpty(Get(() => mod.Website));
        var m = new ModManifest
        {
            Id = id,
            Name = Get(() => mod.Name),
            Version = version == null ? null : $"{version.Major}.{Math.Max(version.Minor, 0)}.{Math.Max(version.Build, 0)}",
            Author = Get(() => mod.Author),
            Description = Get(() => mod.Description),
            Website = NullIfEmpty(info.Website?.Trim()) ?? r.CodeWebsite,
            Api = api == null ? null : $"{api.Major}.{api.Minor}",
            Dependencies = deps.Select(d => d.Trim()).ToArray(),
            Opens = opens.Length == 0 ? null : opens,
            Entry = Path.GetFileName(entry.Assembly.Location),
            Tags = (info.Tags ?? Array.Empty<string>()).Select(t => t.Trim().ToLowerInvariant()).Where(t => t.Length > 0).Distinct().ToArray(),
            License = NullIfEmpty(info.License?.Trim()),
            Changes = NullIfEmpty(info.Changes?.Trim()),
            Built = new ModManifest.BuildInfo
            {
                Date = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                GameApi = $"{ModApi.Version.Major}.{ModApi.Version.Minor}",
                Optimized = IsOptimized(entry.Assembly),
            },
        };
        r.Manifest = m;

        // the files: the build's (no mod.json, package or debug leftovers of an older run), then the package folder's
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);   // path in the package -> file on disk
        int gameOwn = 0;
        foreach (string f in Directory.GetFiles(buildDir, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(buildDir, f).Replace('\\', '/');
            string name = Path.GetFileName(f);
            if (name.Equals(ManifestName, StringComparison.OrdinalIgnoreCase) || name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".deps.json", StringComparison.OrdinalIgnoreCase) || rel.StartsWith(PackageFolder + "/", StringComparison.OrdinalIgnoreCase))
                continue;
            // a file of the original game (its ROM, the data made from it): never in a package - players bring their own game
            if (GameFile(f) is { } what)
            {
                r.Errors.Add($"{rel} is {what}: a mod never holds the original game's files (players bring their own game). Take it out of the mod.");
                continue;
            }
            if (GameHasIt(rel, buildDir))
            {
                gameOwn++;   // the game's own library (MonoGame, its sound decoders...) or native file: the game has it
                continue;
            }
            files[rel] = f;
        }
        if (gameOwn > 0)
            r.Notes.Add($"{gameOwn} file(s) of the game's own (its libraries, MonoGame's native files) left out: the game has them");
        // a debugging file (.pdb) holding this PC's folders (the source files' full paths): never in the package
        foreach (var pdb in files.Keys.Where(k => k.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase)).ToList())
            if (PdbShowsFolders(files[pdb]) is { } shown)
            {
                files.Remove(pdb);
                r.Warnings.Add($"{pdb} left out: it shows this PC's folders ({shown}); publish with the mod's Publish (Release: the paths are replaced)");
            }
        if (assetsDir != null && Directory.Exists(assetsDir))
        {
            void Asset(string name, Action<string> set)
            {
                string f = Path.Combine(assetsDir, name);
                if (!File.Exists(f))
                    return;
                files[$"{PackageFolder}/{name}"] = f;
                set($"{PackageFolder}/{name}");
            }
            Asset("icon.png", p => { m.Icon = p; r.IconFile = Path.Combine(assetsDir, "icon.png"); });
            Asset("banner.png", p => m.Banner = p);
            string shots = Path.Combine(assetsDir, "screenshots");
            if (Directory.Exists(shots))
            {
                var list = new List<string>();
                foreach (string f in Directory.GetFiles(shots).Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                             .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    string p = $"{PackageFolder}/screenshots/{Path.GetFileName(f)}";
                    files[p] = f;
                    list.Add(p);
                }
                m.Screenshots = list.ToArray();
            }
            string changes = Path.Combine(assetsDir, "changes.md");
            if (m.Changes == null && File.Exists(changes))
                m.Changes = NullIfEmpty(File.ReadAllText(changes).Trim());
            CheckPicture(r, assetsDir, "icon.png", square: true);
            CheckPicture(r, assetsDir, "banner.png", square: false);
        }
        foreach (var bad in files.Keys.Where(k => !SafePath(k)))
            r.Errors.Add($"a file name the package cannot hold: {bad}");

        // remarks: nothing that stops it, what a player or the catalog will miss
        if (m.Icon == null) r.Warnings.Add("no icon: choose a square picture (256 x 256 is good)");
        if (m.Banner == null) r.Warnings.Add("no banner: choose a wide picture (about 3.5 : 1, 800 pixels wide or more)");
        if (m.Screenshots.Length == 0) r.Warnings.Add("no screenshots: add a few pictures of the mod in the game");
        if (m.Changes == null) r.Warnings.Add("no notes for this version: write what changed");
        if (m.Website == null) r.Warnings.Add("no website: where the players find the mod and report problems");
        if (m.License == null) r.Warnings.Add("no license: say how others may use the mod (MIT, CC BY 4.0...)");
        if (m.Tags.Length == 0) r.Warnings.Add("no tags: a few words for the list of mods (gameplay, graphics, quest...)");
        if (!m.Built.Optimized) r.Warnings.Add("the library is built in Debug: publish in Release for the players (the mod's Publish does)");

        if (r.Errors.Count > 0)
            return r;
        if (dry)
        {
            r.Ok = true;   // nothing stops it
            return r;
        }
        foreach (var (rel, f) in files)
        {
            using var s = File.OpenRead(f);
            m.Files[rel] = Sha256(s);
        }
        string package = outPath.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? outPath : Path.Combine(outPath, $"{m.Id}-{m.Version}{Extension}");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(package)));
        string tmp = package + ".tmp";
        if (File.Exists(tmp))
            File.Delete(tmp);
        using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
        {
            var me = zip.CreateEntry(ManifestName, CompressionLevel.Optimal);
            using (var w = new StreamWriter(me.Open()))
                w.Write(m.ToJson());
            foreach (var (rel, f) in files)
                zip.CreateEntryFromFile(f, rel, CompressionLevel.Optimal);
        }
        File.Move(tmp, package, overwrite: true);
        r.Package = package;
        r.Ok = true;
        return r;
    }

    /// <summary>
    /// The program's --pack: <c>Triforge.exe --pack BUILD [--pack-assets DIR] [--pack-out DIR or FILE.tfmod]
    /// [--pack-dry] [--pack-tags "a;b"] [--pack-license NAME] [--pack-copy DIR] [--pack-report FILE]</c>. Makes the
    /// package (--pack-dry: only its checks, for the publish panel), says what it did (lines a build shows: its errors as
    /// errors), writes the report (JSON, for the publish panel) and gives the exit code (0 made or fine, 1 not).
    /// </summary>
    public static int PackCommand(string[] args)
    {
        string Arg(string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
        string build = Arg("--pack");
        string assets = Arg("--pack-assets");
        string outDir = Arg("--pack-out") ?? Path.Combine(build ?? ".", "..");
        string reportFile = Arg("--pack-report");
        string copyTo = Arg("--pack-copy");
        var tags = (Arg("--pack-tags") ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries);
        PackReport r;
        bool dry = Array.IndexOf(args, "--pack-dry") >= 0;
        try { r = build == null ? new PackReport { Errors = { "--pack needs the mod's build folder" } } : Pack(Path.GetFullPath(build), assets, Path.GetFullPath(outDir), dry, tags, Arg("--pack-license")); }
        catch (Exception ex) { r = new PackReport { Errors = { $"{ex.GetType().Name}: {ex.Message}" } }; }
        if (r.Ok && !string.IsNullOrWhiteSpace(copyTo))
        {
            try
            {
                Directory.CreateDirectory(copyTo);
                string to = Path.Combine(copyTo, Path.GetFileName(r.Package));
                File.Copy(r.Package, to, overwrite: true);
                Console.WriteLine($"{r.Manifest.Id}: copied to {to}");
            }
            catch (Exception ex) { r.Warnings.Add($"not copied to {copyTo}: {ex.Message}"); }
        }
        string who = r.Manifest?.Id ?? "Triforge";
        foreach (var w in r.Warnings)
            Console.WriteLine($"{who}: warning TFPACK: {w}");
        foreach (var e in r.Errors)
            Console.WriteLine($"{who}: error TFPACK: {e}");
        foreach (var n in r.Notes)
            Console.WriteLine($"{who}: {n}");
        Console.WriteLine(!r.Ok ? $"{who}: no package made ({r.Errors.Count} error(s))" : dry ? $"{who}: ready to publish" : $"{who}: package made: {r.Package}");
        if (reportFile != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportFile)));
            File.WriteAllText(reportFile, JsonSerializer.Serialize(r, ModManifest.Json));
        }
        return r.Ok ? 0 : 1;
    }

    // A portable .pdb's first source path that is a real folder of this PC (C:\..., /home/...), null when it has
    // none (its paths replaced, /_/..., as the Release build does) or cannot be read.
    private static string PdbShowsFolders(string file)
    {
        try
        {
            using var f = File.OpenRead(file);
            using var provider = System.Reflection.Metadata.MetadataReaderProvider.FromPortablePdbStream(f);
            var reader = provider.GetMetadataReader();
            foreach (var h in reader.Documents)
            {
                string name = reader.GetString(reader.GetDocument(h).Name);
                if (name.Length > 2 && name[1] == ':' || name.StartsWith('/') && !name.StartsWith("/_/", StringComparison.Ordinal) || name.StartsWith(@"\"))
                    return name.Length > 2 && name[1] == ':' ? name[..3] + "..." : "/...";
            }
            // its other records (SourceLink's: the git repository's folder and address...)
            foreach (var h in reader.CustomDebugInformation)
            {
                string text = System.Text.Encoding.UTF8.GetString(reader.GetBlobBytes(reader.GetCustomDebugInformation(h).Value));
                var folder = System.Text.RegularExpressions.Regex.Match(text, @"[A-Za-z]:\\|/(home|Users)/");
                if (folder.Success)
                    return folder.Value + "...";
            }
            return null;
        }
        catch (Exception) { return "a .pdb that cannot be read"; }
    }

    /// <summary>
    /// What a file of the original game is ("a ROM of the game", "the game's data"), null for any other file: a ROM
    /// by its name (.sfc, .smc) or by what it holds (the game's title in a ROM's header, with or without a copier's
    /// header), the game's data by its name (zelda3_assets...) or its signature. A mod never holds one.
    /// </summary>
    internal static string GameFile(string file)
    {
        string name = Path.GetFileName(file);
        if (name.EndsWith(".sfc", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".smc", StringComparison.OrdinalIgnoreCase))
            return "a ROM of the game";
        if (name.StartsWith("zelda3_assets", StringComparison.OrdinalIgnoreCase))
            return "the game's data";
        try
        {
            var head = new byte[0x81c0 + 21];
            int n;
            using (var s = File.OpenRead(file))
                n = s.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
            bool At(int at, string text) => at + text.Length <= n && System.Text.Encoding.ASCII.GetString(head, at, text.Length) == text;
            if (At(0, "Zelda3_v0"))
                return "the game's data";
            foreach (int at in new[] { 0x7fc0, 0x81c0 })
                if (At(at, "THE LEGEND OF ZELDA") || At(at, "ZELDANODENSETSU"))
                    return "a ROM of the game";
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return null;
    }

    /// <summary>
    /// The program's --check-files DIR (a mod's build folder; the mod template's build runs it): a warning for each
    /// file of the original game found there (lines a build shows as warnings). Always 0: the build goes on, the
    /// package is what refuses them.
    /// </summary>
    public static int CheckFilesCommand(string[] args)
    {
        int i = Array.IndexOf(args, "--check-files");
        string dir = i >= 0 && i + 1 < args.Length ? Path.GetFullPath(args[i + 1]) : null;
        if (dir == null || !Directory.Exists(dir))
            return 0;
        string who = Path.GetFileName(dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            if (GameFile(f) is { } what)
                Console.WriteLine($"{who}: warning TFGAME: {Path.GetRelativePath(dir, f)} is {what}: a mod never holds the original game's files (players bring their own game). Take it out of the mod: its package (.tfmod) refuses it.");
        return 0;
    }

    // A library or native file the game has itself: not packed (the loader uses the game's anyway).
    private static bool GameHasIt(string rel, string buildDir)
    {
        bool library = rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || rel.EndsWith(".so", StringComparison.OrdinalIgnoreCase)
                       || rel.EndsWith(".dylib", StringComparison.OrdinalIgnoreCase) || rel.StartsWith("runtimes/", StringComparison.OrdinalIgnoreCase);
        if (!library)
            return false;
        string game = AppContext.BaseDirectory;
        if (File.Exists(Path.Combine(game, rel.Replace('/', Path.DirectorySeparatorChar))))
            return true;
        // MonoGame's native files for every platform (the game has its own, for the platform it runs on)
        if (rel.StartsWith("runtimes/", StringComparison.OrdinalIgnoreCase))
            return true;
        // a library the game runs with
        string asm = Path.GetFileNameWithoutExtension(rel);
        string mine = Path.GetFullPath(buildDir);
        return !rel.Contains('/') && AppDomain.CurrentDomain.GetAssemblies().Any(a => string.Equals(a.GetName().Name, asm, StringComparison.OrdinalIgnoreCase)
            && !a.IsDynamic && a.Location.Length > 0 && !Path.GetFullPath(a.Location).StartsWith(mine, StringComparison.OrdinalIgnoreCase));   // (not the mod's own, loaded to read it)
    }

    private static string NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;

    private static bool IsOptimized(Assembly asm)
    {
        var d = asm.GetCustomAttribute<DebuggableAttribute>();
        return d == null || !d.IsJITOptimizerDisabled;
    }

    // A picture's size from its PNG header (no image library here).
    private static void CheckPicture(PackReport r, string dir, string name, bool square)
    {
        string f = Path.Combine(dir, name);
        if (!File.Exists(f))
            return;
        try
        {
            var b = new byte[24];
            using (var s = File.OpenRead(f))
                if (s.Read(b, 0, 24) < 24 || b[1] != 'P' || b[2] != 'N' || b[3] != 'G')
                {
                    r.Errors.Add($"Package/{name} is not a PNG picture");
                    return;
                }
            int w = b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19], h = b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23];
            if (square && w != h)
                r.Warnings.Add($"Package/{name} is {w} x {h}: an icon should be square");
            if (!square && (w < 800 || w < h * 2))
                r.Warnings.Add($"Package/{name} is {w} x {h}: a banner should be wide (about 3.5 : 1) and 800 pixels wide or more");
        }
        catch (IOException ex) { r.Errors.Add($"Package/{name}: {ex.Message}"); }
    }
}
