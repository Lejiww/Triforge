using System.Text.Json;
using System.Text.Json.Serialization;

namespace Triforge.Editor.Views.Docking;

/// <summary>A layout by its name: as it is now, and as it was kept ("Back to how it was").</summary>
internal sealed class DockWorkspace
{
    public string Name { get; set; }
    /// <summary>One of the editor's own (<see cref="DockPanels.Ready"/>); null: made by the user.</summary>
    public string Ready { get; set; }
    public DockLayout Now { get; set; }
    /// <summary>The user's own ones: as they were saved. The editor's own are in the code, so a later version may better them.</summary>
    public DockLayout Kept { get; set; }

    [JsonIgnore] internal DockLayout Start => (Ready == null ? Kept?.Copy() : DockPanels.Ready.First(r => r.Id == Ready).Make()) ?? DockPanels.Usual();
    [JsonIgnore] internal bool Changed => Now.Text() != Start.Text();
}

/// <summary>
/// The layouts of one person, in a file with the editor's other settings (not in a project). Every change is read, changed and
/// written in one go, so that two editors open at once do not lose each other's layouts. A file that cannot be read is put
/// aside, never written over, and the editor starts with its usual layout.
/// </summary>
internal sealed class DockStore
{
    public int Version { get; set; } = 1;
    /// <summary>The name of the layout last used.</summary>
    public string Last { get; set; }
    public List<DockWorkspace> Layouts { get; set; } = new();

    public const int LongestName = 40;
    private static readonly JsonSerializerOptions kJson = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [JsonIgnore] internal DockWorkspace Current => Find(Last) ?? Layouts[0];
    internal DockWorkspace Find(string name) => name == null ? null : Layouts.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));
    internal IEnumerable<DockWorkspace> Own => Layouts.Where(l => l.Ready == null);

    /// <summary>Only the editor's own layouts.</summary>
    internal static DockStore Fresh() => new DockStore().Repair();

    // the editor's own first, in their order; what the file says of them; then the user's
    private DockStore Repair()
    {
        var read = (Layouts ?? new()).Where(l => l != null).ToList();
        foreach (var l in read.Where(l => l.Ready != null && DockPanels.Ready.All(r => r.Id != l.Ready))) l.Ready = null;   // (one of a later version's: kept as the user's own)
        var all = new List<DockWorkspace>();
        foreach (var (id, name, _, make) in DockPanels.Ready)
            all.Add(new DockWorkspace { Ready = id, Name = name, Now = (read.FirstOrDefault(l => l.Ready == id)?.Now ?? make()).Repair() });
        foreach (var l in read.Where(l => l.Ready == null && (l.Now ?? l.Kept) != null))
        {
            string name = Tidy(l.Name) ?? "My layout";
            if (all.Any(o => Same(o.Name, name))) name = Free(name, all);
            l.Name = name;
            l.Kept = (l.Kept ?? l.Now).Repair();
            l.Now = (l.Now ?? l.Kept.Copy()).Repair();
            all.Add(l);
        }
        Layouts = all;
        if (Find(Last) == null) Last = all[0].Name;
        return this;
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static string Free(string name, List<DockWorkspace> all)
    {
        string root = name.Length > LongestName - 4 ? name[..(LongestName - 4)] : name;
        for (int i = 2; ; i++) if (!all.Any(o => Same(o.Name, $"{root} {i}"))) return $"{root} {i}";
    }
    /// <summary>A name as it is kept: no spaces round it, not too long; null: none.</summary>
    internal static string Tidy(string name)
    {
        name = new string((name ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        return name.Length == 0 ? null : name.Length > LongestName ? name[..LongestName].Trim() : name;
    }

    // ---------------------------------------------------------------- what the user does

    /// <summary>The layout in use kept under a name. Null when done, else why not.</summary>
    internal string SaveAs(string name, DockLayout layout)
    {
        name = Tidy(name);
        if (name == null) return "A layout needs a name.";
        var there = Find(name);
        if (there?.Ready != null) return $"\"{there.Name}\" comes with the editor. Choose another name.";
        if (there == null) Layouts.Add(there = new DockWorkspace());
        there.Name = name;
        there.Now = layout.Copy();
        there.Kept = layout.Copy();
        Last = name;
        return null;
    }

    internal string Rename(string from, string to)
    {
        to = Tidy(to);
        if (to == null) return "A layout needs a name.";
        if (Find(from) is not { Ready: null } l) return "Only your own layouts can be renamed.";
        if (Find(to) is { } other && other != l) return $"There is a layout \"{other.Name}\" already.";
        bool last = Same(Last, l.Name);
        l.Name = to;
        if (last) Last = to;
        return null;
    }

    internal string Delete(string name)
    {
        if (Find(name) is not { Ready: null } l) return "Only your own layouts can be deleted.";
        Layouts.Remove(l);
        if (Find(Last) == null) Last = Layouts[0].Name;
        return null;
    }

    // ---------------------------------------------------------------- the file

    /// <summary>The layouts of the file; none: the usual ones, with what the older settings said (<paramref name="old"/>).</summary>
    /// <param name="said">What the user is told, or null.</param>
    internal static DockStore Load(string file, Func<DockLayout> old, out string said)
    {
        said = null;
        if (file == null || !File.Exists(file))
        {
            var fresh = Fresh();
            if (old?.Invoke() is { } before) fresh.Layouts[0].Now = before.Repair();
            return fresh;
        }
        try { return Read(File.ReadAllText(file)); }
        catch (Exception e) when (e is JsonException or NotSupportedException or InvalidOperationException or ArgumentException)
        {
            said = "Your saved layouts could not be read. The usual layout is shown; the old file is kept beside it.";
            try { File.Copy(file, file + ".unreadable", true); File.Delete(file); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { said = "Your saved layouts could not be read: " + e.Message; }
        return Fresh();
    }

    internal static DockStore Read(string json) => (JsonSerializer.Deserialize<DockStore>(json) ?? throw new JsonException("empty")).Repair();
    /// <summary>The file's text: the user's layouts, and of the editor's own those that were changed.</summary>
    internal string Write() => JsonSerializer.Serialize(new DockStore { Version = Version, Last = Last, Layouts = Layouts.Where(l => l.Ready == null || l.Changed).ToList() }, kJson);

    internal void Save(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string next = file + ".new";
        File.WriteAllText(next, Write());
        File.Move(next, file, true);
    }

    /// <summary>The older switches ("Dock right", the tiles' layout, "Bar below", auto-hide and the widths) as a layout.</summary>
    internal static DockLayout FromOldSettings(bool right, int width, int inspector, string tiles, bool barBelow, bool autoHide)
    {
        var l = DockPanels.Usual();
        l.LeftSize = width is 0 or 312 ? 0 : width;
        l.RightSize = inspector;
        l.BrushBar = barBelow;
        if (tiles == "Side") l.Move(DockPanels.Tiles, new DockSpot(DockSide.Left, DockPanels.Maps, DockWhere.Before));
        if (tiles == "Bottom") l.GroupOf(DockPanels.Tiles).BesideWhenSmall = false;
        if (autoHide) l.GroupOf(DockPanels.Tiles).Pinned = l.GroupOf(DockPanels.Maps).Pinned = false;
        if (right) l.SwapSides();
        return l;
    }
}
