using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// "The real game" made a project (GD Editor 2, phase 4): at its first opening, the game's story scenes become events
/// of the project (GameScenes) - on the map of the character that plays each (the uncle in the secret passage, Zelda
/// in her cell, the priest, Sahasrahla, the hobo...), on its tile, its page started by the scene, its commands writing
/// what the game writes there; the scenes of no one place (a pendant, a crystal, a maiden's words) common events.
/// Written beside the game data at once (the project as the launcher made it, now whole).
/// </summary>
public partial class MainWindow
{
    private void ConvertScenes()
    {
        if (_project == null || _worldBroken || _project.IsEmpty || _project.Kind != ProjectKind.Game) return;   // (a project only: a game data alone stays the game)
        if (_project.Scenes) { if (_project.ScenesLot < kLot) UpgradeScenes(); return; }
        int made = 0;
        foreach (var scene in GameScenes.All)
        {
            var page = new EventPage { Trigger = EventTrigger.Scene, Scene = scene.Event.ToString(), Commands = scene.Commands() };
            var at = scene.Sprite >= 0 ? PlaceOf(scene.Sprite, scene.Map) : null;
            if (at is { } p)
                _book.Events.Add(new ScriptEvent { Id = _book.NewEventId(), Name = scene.Name, Map = p.Map, X = p.X, Y = p.Y, Pages = new() { page } });
            else
                _book.Common.Add(new CommonEvent { Id = _book.NewCommonId(), Name = scene.Name, Trigger = EventTrigger.Scene, Scene = page.Scene, Commands = page.Commands });
            made++;
        }
        _project.Scenes = true;
        _project.ScenesLot = kLot;
        try
        {
            _book.WriteBeside(_data.DataPath);
            _bookSaved = _book.ToJson();
            WriteWorld(_data.DataPath);
            _state.Text = $"The game's story: {made} scenes made events of this project.";
        }
        catch (Exception e) { _state.Text = "The game's scenes could not be written: " + e.Message; }
    }

    private const int kLot = 2;

    // a project converted before: its scenes' people's words and gifts put at the top of their pages
    private void UpgradeScenes()
    {
        foreach (var scene in GameScenes.All)
        {
            var parts = scene.Commands().Where(c => c.Op is "gamewords" or "gamegift").ToList();
            if (parts.Count == 0) continue;
            string name = scene.Event.ToString();
            foreach (var p in _book.Events.SelectMany(e => e.Pages).Where(p => p.Trigger == EventTrigger.Scene && p.Scene == name && !p.Commands.Any(c => c.Op is "gamewords" or "gamegift")))
                p.Commands.InsertRange(0, parts.Select(c => c.Copy()));
            foreach (var c in _book.Common.Where(c => c.Trigger == EventTrigger.Scene && c.Scene == name && !c.Commands.Any(x => x.Op is "gamewords" or "gamegift")))
                c.Commands.InsertRange(0, parts.Select(x => x.Copy()));
        }
        _project.ScenesLot = kLot;
        try { _book.WriteBeside(_data.DataPath); _bookSaved = _book.ToJson(); WriteWorld(_data.DataPath); }
        catch (Exception e) { _state.Text = "The game's scenes could not be written: " + e.Message; }
    }

    // where the game puts a scene's character: the map asked first (the uncle at home, in the passage...), else the first map that has it
    private (string Map, int X, int Y)? PlaceOf(int type, string hint)
    {
        var all = new List<(string Map, int X, int Y)>();
        if (_rm != null)
            for (int r = 0; r < MapCatalog.RoomCount; r++)
                foreach (var s in _rm.Sprites(r))
                    if (!s.IsOverlord && !s.IsKeyDrop && s.Type == type) all.Add((EventBook.MapKey(true, r), s.X, s.Y));
        if (_ow != null)
            for (int a = 0; a < 0x90; a++)
                for (int st = 0; st < 3; st++)
                    foreach (var s in _ow.Sprites(a, st))
                        if (s.Type == type && !all.Contains((EventBook.MapKey(false, a), s.X, s.Y))) all.Add((EventBook.MapKey(false, a), s.X, s.Y));
        if (all.Count == 0) return null;
        return all.FirstOrDefault(x => x.Map == hint) is { Map: not null } h ? h : all[0];
    }

    internal int TestScenesMade => _book.Events.Count(e => e.Pages.Any(p => p.Trigger == EventTrigger.Scene)) + _book.Common.Count(c => c.Trigger == EventTrigger.Scene);
}
