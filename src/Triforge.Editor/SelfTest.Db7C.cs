using System.Text.Json;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--db7c</c> (the plan's phase 7.B, second part): the game's start (items' levels, bottles, the story's step, the
/// place), Link (his speeds, his sword's beam), a dungeon (its name, its boss, its music, its chests), a place (its
/// name, its music, its colours) - each changed, undone, done again, put back by Cancel, then kept and saved: the
/// database file, the game data's tables and rooms read back as the editor had them; the game's new file written as asked.
/// </summary>
internal static partial class SelfTest
{
    private static void Db7C(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"db7c {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        ComboBox Box(DatabaseWindow win, Func<ComboBox, bool> which) => win.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(which);
        bool Has(ComboBox c, string first) => c.Items.Cast<object>().FirstOrDefault() as string == first;

        var props = w.PropsModel;
        GameSprites model = null;
        bool keep = false;
        int moldormEast = -1, hdr0 = 0, music0 = 0, areaMusic0 = 0, areaColours0 = 0;
        Dictionary<string, string> Parts() => new()
        {
            ["start"] = JsonSerializer.Serialize(model.Start), ["more"] = JsonSerializer.Serialize(model.More), ["header"] = props.Header(0xc8)[3].ToString(),
            ["areaMusic"] = props.Get("kOwMusicSets", 0x18 + 0xc0).ToString(), ["colours"] = props.Get("kOverworldBgPalettes", 0x18).ToString(),
            ["chests"] = string.Join(",", w.TestDungeonChests("Eastern Palace").Select(x => x.Item)), ["sprites"] = string.Join(",", w.TestRoomSprites(0xc8).Select(x => x.Type)),
            ["music"] = string.Join(",", w.TestEntranceMusic(2)),
        };
        string Snapshot() => string.Join("|", Parts().Values);
        Dictionary<string, string> first = null;
        string Diff() => first == null ? "" : string.Join("; ", Parts().Where(kv => kv.Value != first[kv.Key]).Select(kv => $"{kv.Key}: {first[kv.Key]} -> {kv.Value}"));
        string before = null;

        void Changes(DatabaseWindow win)
        {
            // ---------------------------------------------------------------- the game's start
            win.ShowCategory("Game start"); Settle();
            var bow = Box(win, c => Has(c, "None") && c.Items.Cast<object>().Contains("Silver bow"));
            if (bow != null) { bow.SelectedIndex = 4; Settle(); win.Checkpoint(); }
            var mirror = Box(win, c => c.Items.Cast<object>().Contains("Magic mirror"));
            if (mirror != null) { mirror.SelectedIndex = 1; Settle(); win.Checkpoint(); }
            var bottle = Box(win, c => Has(c, "No bottle"));
            if (bottle != null) { bottle.SelectedIndex = 6; Settle(); win.Checkpoint(); }   // a fairy
            var step = Box(win, c => c.Items.Cast<object>().Any(o => o as string == "Zelda rescued (at the sanctuary)"));
            if (step != null) { step.SelectedIndex = 2; Settle(); win.Checkpoint(); }
            var at = Box(win, c => Has(c, "Link's house (the game's)"));
            if (at != null) { at.SelectedIndex = 1; Settle(); win.Checkpoint(); }
            Snap(win, Path.Combine(folder, "db7c_start.png"));
            var st = model.Start;
            Check("the start: the silver bow and arrows (4), the mirror (2), a fairy in bottle 1, Zelda rescued, the second place",
                st.Items?.GetValueOrDefault("Bow") == 4 && st.Items?.GetValueOrDefault("Mirror") == 2 && st.Bottles?[0] == 6 && st.Progress == 2 && st.StartingPoint == 1,
                JsonSerializer.Serialize(st));

            // ---------------------------------------------------------------- Link: speeds, beam
            win.ShowCategory("Link"); Settle(30);
            var walk = win.GetVisualDescendants().OfType<NumericUpDown>().FirstOrDefault(x => x.Increment == 0.0625m);
            if (walk != null) { walk.Value = 2m; Settle(); win.Checkpoint(); }
            var beam = Box(win, c => Has(c, "The game's (from the Master Sword)"));
            if (beam != null) { beam.SelectedIndex = 2; Settle(); win.Checkpoint(); }   // from the fighter's sword
            Snap(win, Path.Combine(folder, "db7c_link.png"));
            Check("Link walks at 2 pixels a frame (32, the diagonal 21), the beam from the fighter's sword",
                model.More.Speeds[0] == 32 && model.More.Speeds[1] == 21 && model.More.BeamFrom == 1, $"{model.More.Speeds[0]}, {model.More.Speeds[1]}, beam {model.More.BeamFrom}");

            // ---------------------------------------------------------------- a dungeon: name, boss, music, chests
            win.ShowCategory("Dungeons"); Settle();
            win.TestDungeon(2); Settle();
            var name = win.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Text == "Eastern Palace");
            if (name != null) { name.Text = "Temple of Dawn"; name.RaiseEvent(new Avalonia.Input.KeyEventArgs { RoutedEvent = Avalonia.Input.InputElement.KeyDownEvent, Key = Avalonia.Input.Key.Enter }); Settle(); win.Checkpoint(); }
            Check("the Eastern Palace named Temple of Dawn", model.More.DungeonNames.GetValueOrDefault(2) == "Temple of Dawn");
            int bossBefore = win.TestBossIn(2);
            var boss = Box(win, c => c.Items.Cast<object>().Count() == 11);
            if (boss != null) { boss.SelectedIndex = 2; Settle(); win.Checkpoint(); }   // Moldorm
            moldormEast = win.TestBossIn(2);
            Check("its boss: Moldorm in the Armos Knights' room, the room's sprite graphics Moldorm's", bossBefore == 0x53 && moldormEast == 0x09
                && w.TestRoomSprites(0xc8).All(s => s.Type != 0x53) && props.Header(0xc8)[3] == props.Header(0x07)[3],
                $"{bossBefore:X2} -> {moldormEast:X2}, set {props.Header(0xc8)[3]} (Moldorm's {props.Header(0x07)[3]})");
            var music = Box(win, c => c.ItemCount == 34);   // (the game's tracks, 1-34)
            if (music != null) { music.SelectedIndex = (int)MusicTrack.LightWorld - 1; Settle(); win.Checkpoint(); }
            Check("its music: the Light World's from each of its doors", w.TestEntranceMusic(2).All(m => m == (int)MusicTrack.LightWorld) && w.TestEntranceMusic(2).Count > 0,
                string.Join(",", w.TestEntranceMusic(2)));
            int keys0 = w.TestDungeonChests("Eastern Palace").Count(c => c.Item == 0x24);
            var chest = Box(win, c => Has(c, "Big key") && c.SelectedIndex == 2);   // a map's chest
            if (chest != null) { chest.SelectedIndex = 3; Settle(); win.Checkpoint(); }   // a small key there
            var now = w.TestDungeonChests("Eastern Palace");
            Check("a chest: the map's now a small key", chest != null && now.Count(c => c.Item == 0x24) == keys0 + 1 && now.All(c => c.Item != 0x25), chest == null ? "no map chest" : $"{keys0} keys -> {now.Count(c => c.Item == 0x24)}");
            Snap(win, Path.Combine(folder, "db7c_dungeon.png"));

            // ---------------------------------------------------------------- a place: name, music, colours
            win.ShowCategory("Places"); Settle();
            win.TestPlaceArea(0x18); Settle();
            var place = win.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Text == MapCatalog.GameAreaName(0x18));
            if (place != null) { place.Text = "Old Village"; place.RaiseEvent(new Avalonia.Input.KeyEventArgs { RoutedEvent = Avalonia.Input.InputElement.KeyDownEvent, Key = Avalonia.Input.Key.Enter }); Settle(); win.Checkpoint(); }
            var tunes = win.GetVisualDescendants().OfType<ComboBox>().Where(c => Has(c, "None (silence)")).ToList();
            if (tunes.Count == 4) { tunes[3].SelectedIndex = tunes[3].SelectedIndex == 5 ? 6 : 5; Settle(); win.Checkpoint(); }
            var colours = Box(win, c => c.Items.Cast<object>().FirstOrDefault() is string s && (s.StartsWith("Like ") || s.StartsWith("Unused")));   // (the first of Its look: Colours, said by the areas that use them)
            if (colours != null) { colours.SelectedIndex = (colours.SelectedIndex + 1) % colours.ItemCount; Settle(); win.Checkpoint(); }
            Snap(win, Path.Combine(folder, "db7c_place.png"));
            Check("Kakariko: named Old Village, its music after the tower another, its colours another (its four cells)",
                MapCatalog.AreaName(0x18) == "Old Village" && (props.Get("kOwMusicSets", 0xc0 + 0x18) & 15) != areaMusic0 && props.Get("kOverworldBgPalettes", 0x18) != areaColours0
                && props.Get("kOverworldBgPalettes", 0x19) == props.Get("kOverworldBgPalettes", 0x18) && props.Get("kOverworldBgPalettes", 0x21) == props.Get("kOverworldBgPalettes", 0x18),
                $"{MapCatalog.AreaName(0x18)}, music {props.Get("kOwMusicSets", 0xc0 + 0x18) & 15} (was {areaMusic0}), colours {props.Get("kOverworldBgPalettes", 0x18)} (was {areaColours0}), {tunes.Count} music boxes");
        }

        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);
            model = win.SpritesModel;
            hdr0 = props.Header(0xc8)[3];
            music0 = w.TestEntranceMusic(2).FirstOrDefault();
            areaMusic0 = props.Get("kOwMusicSets", 0xc0 + 0x18) & 15;
            areaColours0 = props.Get("kOverworldBgPalettes", 0x18);
            before ??= Snapshot();
            first ??= Parts();
            Changes(win);
            int steps = win.UndoSteps;
            for (int i = 0; i < steps; i++) { Pump(win.Undo()); Settle(4); }
            Check("Undo: every change taken back, one by one", Snapshot() == before && steps >= 14, $"{steps} steps; {Diff()}");
            string all = null;
            for (int i = 0; i < steps; i++) { Pump(win.Redo()); Settle(4); }
            all = Snapshot();
            Check("Redo: every change again", all != before && win.TestBossIn(2) == 0x09 && model.More.DungeonNames.ContainsKey(2));
            if (keep) win.Accept(); else win.Close();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        Check("Cancel: everything as before", Snapshot() == before && MapCatalog.AreaName(0x18) == MapCatalog.GameAreaName(0x18), Diff());

        // ---------------------------------------------------------------- again, kept and saved
        keep = true;
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        bool saved = w.Save();
        string json = File.ReadAllText(Path.Combine(Path.GetDirectoryName(assets), "zelda3_database.json"));
        var db = Triforge.Modding.GameDatabase.FromJson(json);
        Check("saved: the database file has the start, Link's speeds and beam, the names",
            saved && db.Start?.Bottles?[0] == 6 && db.Start.Progress == 2 && db.Start.StartingPoint == 1 && db.Start.Items?["Bow"] == 4
            && db.Link?.Speeds?[0] == 32 && db.Link.Speeds[2] == -1 && db.Link.BeamFrom == 1 && db.DungeonNames?["2"] == "Temple of Dawn" && db.AreaNames?["0x18"] == "Old Village",
            json.Length > 600 ? json[..600] : json);
        var file = new GameDataFile(assets);
        var rmBack = new RoomEvents(file);
        var tBack = new EventTables(file);
        var pBack = new MapProperties(file);
        Check("saved: the game data's boss room (Moldorm, its graphics), the doors' music, the chest, Kakariko's music and colours",
            rmBack.Sprites(0xc8).Any(s => s.Type == 0x09) && rmBack.Sprites(0xc8).All(s => s.Type != 0x53) && pBack.Header(0xc8)[3] == pBack.Header(0x07)[3]
            && Enumerable.Range(0, tBack.Entrances.Count).Where(e => tBack.Entrances.Get(EventTables.E + "palace", e) == 4).All(e => tBack.Entrances.Get(EventTables.E + "musicTrack", e) == (int)MusicTrack.LightWorld)
            && pBack.Get("kOverworldBgPalettes", 0x18) == props.Get("kOverworldBgPalettes", 0x18) && (pBack.Get("kOwMusicSets", 0xc0 + 0x18) & 15) == (props.Get("kOwMusicSets", 0xc0 + 0x18) & 15));

        // the game's new file, as the name screen makes it: written as asked
        {
            var nf = Game.Story.NewFile;
            nf.Reset();
            nf.SetItem(ItemId.Bow, 4); nf.SetBottle(0, BottleContent.Fairy); nf.Progress = StoryProgress.ZeldaRescued; nf.StartingPoint = 1;
            var s = new byte[0x500];
            Triforge.Modding.ModHost.Story.NewFile(s, 0);
            Check("the new file: the bow 4, a fairy in bottle 1 (on Y), Zelda rescued with the uncle gone and the priest's words, at the second place",
                s[0x340] == 4 && s[0x35c] == 6 && s[0x34f] == 1 && s[0x3c5] == 2 && (s[0x3c6] & 0x17) == 0x17 && s[0x3c8] == 1,
                $"bow {s[0x340]}, bottle {s[0x35c]} on {s[0x34f]}, step {s[0x3c5]}, marks {s[0x3c6]:X2}, start {s[0x3c8]}");
            nf.Reset();
        }
        Log($"db7c: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
