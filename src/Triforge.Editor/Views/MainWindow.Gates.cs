using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The story's gates on the map (GD Editor 2, phase 3): the Master Sword's pedestal, the castle's barrier, Ganon's
/// Tower's door show a gold G; chosen, it says when it opens (the game's, or the project's condition: the database's
/// Story page, where it is changed).
/// </summary>
public partial class MainWindow
{
    // where each gate stands: the area, and what marks it there (a sprite of the area, or the door into a room)
    private static readonly (StoryRule Rule, int Area, int Sprite, int Room)[] kGatePlaces =
    {
        (StoryRule.MasterSword, 0x80, 0xB3, -1),   // the pedestal's plaque
        (StoryRule.CastleBarrier, 0x1b, 0x40, -1), // the barrier
        (StoryRule.GanonsTower, 0x43, -1, 0x0c),   // the door into the tower
    };

    private List<MapEvent> GateMarks(MapNode n, List<MapEvent> events)
    {
        var list = new List<MapEvent>();
        if (n.Kind != MapKind.Area) return list;
        foreach (var (rule, area, sprite, room) in kGatePlaces)
        {
            if (area != n.Id) continue;
            var at = sprite >= 0 ? events.FirstOrDefault(e => e.Source is OverworldSprite s && s.Type == sprite)
                : events.FirstOrDefault(e => e.Kind == EventKind.Entrance && e.ToKind == MapKind.Room && e.To == room);
            if (at == null) continue;
            var (_, name, _) = GameState.Gates.First(g => g.Rule == rule);
            list.Add(new MapEvent(EventKind.Gate, at.Px, at.Py, name, GateWords(rule)) { Source = new GateRef(rule) });
        }
        return list;
    }

    /// <summary>When a gate opens, in words (the project's condition, else the game's).</summary>
    internal string GateWords(StoryRule rule)
    {
        var (_, _, game) = GameState.Gates.First(g => g.Rule == rule);
        var g = _book.Gates?.FirstOrDefault(x => x.Rule == rule.ToString());
        return (g?.Kind ?? GateKind.Game) switch
        {
            GateKind.Always => "Always open, from the start.",
            GateKind.Never => "Never opens.",
            GateKind.Switch => $"Opens when the switch [{g.A:D4}: {_book.SwitchName(g.A)}] is on.",
            GateKind.Variable => $"Opens when the variable [{g.A:D4}: {_book.VariableName(g.A)}] is at least {g.B}.",
            GateKind.Item => $"Opens when Link has {Events.Words(((ItemId)g.A).ToString())}.",
            _ => $"The game's: opens when {game}.",
        };
    }

    private void GateEdit(MapEvent ev, GateRef g)
    {
        _editHost.Children.Add(Rows(("When", Wrap(GateWords(g.Rule)))));
        var change = new Button { Content = "Change it (Database › Story)…", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        ToolTip.SetTip(change, "When the gate opens: the game's, always, never, a switch, a variable, an item");
        change.Click += async (_, _) => { await EditDatabase("Story", 0); await LoadEvents(_open); BuildEventPanel(); };
        _editHost.Children.Add(change);
    }
}
