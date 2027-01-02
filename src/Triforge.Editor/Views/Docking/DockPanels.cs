namespace Triforge.Editor.Views.Docking;

/// <summary>A panel round the map: its name and its usual sizes.</summary>
/// <param name="Width">Its usual width at a side.</param>
/// <param name="Height">Its usual height under the map.</param>
/// <param name="Least">The narrowest it can be drawn.</param>
/// <param name="Share">Its usual part of a side it shares.</param>
internal sealed record DockPanelInfo(string Id, string Name, double Width, double Height, double Least, double Share);

/// <summary>
/// The panels round the map and the layouts that come with the editor. Their names are here and nowhere else: a panel renamed
/// here has its new name in the menus, on its tab and where it slides away.
/// </summary>
internal static class DockPanels
{
    public const string Maps = "maps", Tiles = "tiles", Events = "events", Tools = "tools", Inspector = "inspector", Scratch = "scratch";

    public static readonly IReadOnlyList<DockPanelInfo> All = new DockPanelInfo[]
    {
        new(Maps, "Maps", 312, 260, 200, 2),
        new(Tiles, "Tiles", 312, 310, 290, 4),
        new(Events, "Events", 312, 310, 290, 3),
        new(Tools, "Brushes", 312, 245, 300, 3),
        new(Inspector, "Inspector", 350, 300, 300, 3),
        new(Scratch, "Scratchpad", 420, 300, 235, 3),
    };

    public static DockPanelInfo Find(string id) => All.FirstOrDefault(p => p.Id == id);
    public static string NameOf(string id) => Find(id)?.Name ?? id;

    private static DockGroup Group(double share, bool pinned, params string[] panels) => new() { Panels = panels.ToList(), Active = panels[0], Share = share, Pinned = pinned };

    /// <summary>The editor as it always was: the maps at the left, the tiles under the map (at the side in a small window), the inspector at the right.</summary>
    public static DockLayout Usual() => new()
    {
        Left = { Group(3, true, Events), Group(3, true, Tools), Group(2, true, Maps) },
        Bottom = { new DockGroup { Panels = { Tiles }, Active = Tiles, Share = 4, BesideWhenSmall = true } },
        Right = { Group(3, true, Inspector, Scratch) },
    };

    /// <summary>The layouts that come with the editor, by the name they are kept under.</summary>
    public static readonly IReadOnlyList<(string Id, string Name, string Tip, Func<DockLayout> Make)> Ready = new (string, string, string, Func<DockLayout>)[]
    {
        ("default", "Default", "The maps at the left, the tiles under the map, the inspector at the right", Usual),
        ("painting", "Painting", "Tiles and brushes down the whole right side; the maps and the inspector slide out from the edges", () => new DockLayout
        {
            Left = { Group(2, false, Maps) },
            Right = { Group(4, true, Tiles, Events, Tools), Group(3, false, Inspector, Scratch) },
        }),
        ("events", "Events", "The list of events down the whole left side, the inspector over the maps at the right", () => new DockLayout
        {
            Left = { Group(3, true, Events, Tiles, Tools) },
            Right = { Group(3, true, Inspector, Scratch), Group(2, true, Maps) },
        }),
        ("small", "Small screen", "Everything in one place at the left, as tabs; the inspector slides in from the right", () => new DockLayout
        {
            Left = { Group(3, true, Tiles, Events, Tools, Maps) },
            Right = { Group(3, false, Inspector, Scratch) },
        }),
    };
}
