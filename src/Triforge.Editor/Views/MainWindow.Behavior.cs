using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// A placed sprite's behaviour (the Edit tab): the game's own by default - its code, as in the game: it moves, animates,
/// fights as it does where the game puts it (a villager who stands, a soldier who walks his round) -, or the editor's,
/// RPG Maker's: it stays, walks about, comes toward Link or follows a route, drawn with its own graphics, never fighting.
/// Choosing the editor's makes it an event with commands (one page, its sprite, its movement: the event's window then
/// has the rest), at its place, in one step to undo; "The game's" on the event's page gives the game's code back.
/// A boss away from its own room: the game gives it what its room gives it (Triforge.Modding.BossesAway: its slot, the
/// other sprites kept, its room's state), and its own graphics (SpriteFit); the editor says what still differs (its
/// room's floor, water or light). Trinexx is drawn in its room's background: it goes in its room only.
/// </summary>
public sealed partial class MainWindow
{
    private static readonly (EventMove? Move, string Name)[] kBehaviors =
    {
        (null, "The game's"), (EventMove.Fixed, "Stays"), (EventMove.Random, "Walks about"), (EventMove.TowardLink, "Comes to Link"), (EventMove.Route, "Follows a route"),
    };

    /// <summary>The behaviour row of a placed sprite: <paramref name="remove"/> takes the sprite away (for its event).</summary>
    private Control BehaviorRow(int type, int x, int y, Action remove)
    {
        var box = Combo(kBehaviors.Select(b => b.Name), 0);
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex <= 0) return;
            var move = kBehaviors[box.SelectedIndex].Move!.Value;
            _ = MakeFigure(type, x, y, move, remove);
        };
        ToolTip.SetTip(box, "The game's: it acts as in the game (its own code). The others: it moves as you choose, drawn with its own graphics, and does not fight (it becomes an event: its window has the rest).");
        return box;
    }

    // the sprite made an event with commands of one page: the same sprite, its movement chosen, where it was
    private async Task MakeFigure(int type, int x, int y, EventMove move, Action remove)
    {
        if (!CanEditEvents) return;
        object made = null;
        var before = Snapshot(_open.Id, $"{Engine.Events.SpriteName(type)}: moves as chosen");
        remove();
        var r = (ScriptRef)NewScript(x, y);
        var ev = Script(r.Id);
        ev.Name = Engine.Events.SpriteName(type);
        if (ev.Pages.Count == 0) ev.Pages.Add(new EventPage());
        var page = ev.Pages[0];
        (page.Sprite, page.GameBehavior, page.Move, page.Trigger) = (type, false, move, EventTrigger.Action);
        made = r;
        End(before);
        await RefreshEvents(true);
        var me = _events.FirstOrDefault(e => Equals(e.Source, made));
        _state.Text = $"{ev.Name} is an event now: it {kBehaviors.First(b => b.Move == move).Name.ToLowerInvariant()} (its window: double click). Undo: Ctrl+Z.";
        if (me != null)
        {
            _chosenEvent = me;
            _selEvents.Clear();
            _selEvents.Add(me);
            BuildEditPanel();
        }
    }

    /// <summary>A boss away from the room the game puts it in: what differs from its room (null: it is at home).</summary>
    private string BossAway(int type)
    {
        if (!s_spriteKinds.TryGetValue(type, out var kind) || kind != ActorKind.Boss) return null;
        if (_open?.Kind == MapKind.Room && RoomsWithSprite(type).Contains(_open.Id)) return null;
        return "A boss away from its room fights as there, with its own graphics; only its room's tricks are not here (a floor that moves, water, torches to light: Ganon fights lit, Kholdstare without its shell). Vitreous's 13 eyes take most sprite places: two other sprites at most stay near it. Test it here (F5).";
    }

    // Trinexx's parts (its shell and body are drawn in its room's background): in its room only
    private static readonly int[] kHomeOnly = { 0xCB, 0xCC, 0xCD };

    /// <summary>Why this sprite cannot go here (null: it can).</summary>
    private string BossOnlyHome(int type)
    {
        if (!kHomeOnly.Contains(type)) return null;
        if (_open?.Kind == MapKind.Room && RoomsWithSprite(type).Contains(_open.Id)) return null;
        return $"{Engine.Events.SpriteName(type)} cannot go here: Trinexx's shell and body are drawn in its own room's background (Turtle Rock's), so it can only be in that room.";
    }

    // the game's rooms that have this sprite (the game data's)
    private HashSet<int> RoomsWithSprite(int type)
    {
        var set = new HashSet<int>();
        for (int r = 0; r < MapCatalog.RoomCount; r++)
            if (_rm.Sprites(r).Any(s => !s.IsOverlord && !s.IsKeyDrop && s.Type == type)) set.Add(r);
        return set;
    }

    // ---- the self test's hands
    internal Task TestMakeFigure(OverworldSprite s, EventMove move) => MakeFigure(s.Type, s.X, s.Y, move, () =>
    {
        for (int st = 0; st < 3; st++) { var l = _ow.Sprites(_open.Id, st).ToList(); if (l.Remove(s)) _ow.SetSprites(_open.Id, st, l); }
    });
    internal EventPage TestScriptPage(MapEvent e) => e.Source is ScriptRef r ? Script(r.Id)?.Pages.FirstOrDefault() : null;
    internal string TestBossAway(int type) => BossAway(type);
    internal string TestBossOnlyHome(int type) => BossOnlyHome(type);
}
