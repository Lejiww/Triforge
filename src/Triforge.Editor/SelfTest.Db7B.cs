using Triforge.Api;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--db7b</c> (the plan's phase 7.B, everything in the database): an enemy's weaknesses (the game data's own
/// kEnemyDamageData), its name, its own colours; each weapon's damage by kind of enemy; what Link carries at most; each
/// shop's own wares and prices - each changed, undone, done again, put back by Cancel, then kept and saved: the
/// database file and the tables file read back as the editor had them.
/// </summary>
internal static partial class SelfTest
{
    private static void Db7B(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"db7b {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }

        var props = w.PropsModel;
        GameSprites model = null;
        SpriteEntry octo = null;
        int weak0 = 0, arrow0 = 0, dmg0 = 0;
        bool keep = false;
        (int Room, int Area, int[] Wares) shop = default;

        void Changes(DatabaseWindow win)
        {
            // ---------------------------------------------------------------- the Octorok: weak to, name, colours
            win.ShowCategory("Enemies"); Settle();
            Pump(win.ChooseSprite(octo)); Settle(20);
            win.TestDetailTab("Stats"); Settle(20);
            var boxes = win.GetVisualDescendants().OfType<ComboBox>().Where(c => ToolTip.GetTip(c) is string t && t.StartsWith("What the")).ToList();
            var arrows = boxes.FirstOrDefault(c => (string)ToolTip.GetTip(c) == "What the arrows does to it");
            Check("Weak to: a box for each weapon (the game's effects for it)", boxes.Count >= 8 && arrows != null, $"{boxes.Count} boxes");
            if (arrows != null)
            {
                int other = Enumerable.Range(0, arrows.ItemCount).First(i => i != arrows.SelectedIndex);
                arrows.SelectedIndex = other;
                Settle(20); win.Checkpoint();
            }
            Check("an arrow's effect changed: the game data's kEnemyDamageData (class 6 of the Octorok)", props.Weakness(0x08, 6) != weak0, $"row {weak0} -> {props.Weakness(0x08, 6)}");
            win.TestName("Rock spitter"); win.Checkpoint();
            Check("its name: the game data's own", octo.Name == "Rock spitter" && octo.Changed, octo.Name);
            win.TestDetailTab("Look"); Settle(20);
            win.TestOwnColour(3, 0x001F); Settle(); win.Checkpoint();
            Check("its own colours: colour 3 red, the others the palette's", octo.Colors is { Length: 15 } c && c[2] == 0x001F && c.Count(x => x >= 0) == 1, octo.Colors == null ? "none" : string.Join(",", octo.Colors));
            Snap(win, Path.Combine(folder, "db7b_colours.png"));

            // ---------------------------------------------------------------- Items: a weapon's damage, what Link carries
            win.ShowCategory("Items"); Settle();
            win.TestItem(6 + 6); Settle();   // (the arrows' class)
            Snap(win, Path.Combine(folder, "db7b_arrows.png"));
            win.TestWeaponDamage(6, 1, 8); win.Checkpoint();
            Check("the arrows: 8 hit points on kind 2", model.WeaponDamages[6 * 8 + 1] == 8, $"was {dmg0}");
            win.TestItem(6 + 16); Settle();
            model.Limits.Bombs = 30; model.Limits.Hearts = 25; win.Checkpoint();
            Snap(win, Path.Combine(folder, "db7b_limits.png"));
            Check("what Link carries: 30 bombs, 25 hearts", model.Limits.Bombs == 30 && model.Limits.Hearts == 25);

            // ---------------------------------------------------------------- a shop of its own
            win.ShowCategory("Shops"); Settle();
            var shops = win.TestShops;
            Check("the shops read from the game's doors (room, area): several, each with three wares", shops.Count >= 5 && shops.All(s => s.Wares.Length == 3),
                string.Join("; ", shops.Select(s => $"{s.Room:X}/{s.Area:X2}")));
            shop = shops[0];
            win.TestShop(1); Settle();
            var picks = win.GetVisualDescendants().OfType<ComboBox>().ToList();
            Check("a shop's page: its three places", picks.Count == 3, $"{picks.Count} boxes");
            if (picks.Count == 3)
            {
                picks[1].SelectedIndex = 7;   // the bee in the middle
                Settle(); win.Checkpoint();
                picks = win.GetVisualDescendants().OfType<ComboBox>().ToList();
                picks[2].SelectedIndex = 0;   // nothing at the right
                Settle(); win.Checkpoint();
                var nums = win.GetVisualDescendants().OfType<NumericUpDown>().ToList();
                nums[0].Value = 5;   // the left ware for 5 rupees here
                Settle(); win.Checkpoint();
            }
            Snap(win, Path.Combine(folder, "db7b_shop.png"));
            var d = model.Shops.FirstOrDefault(s => s.Room == shop.Room && s.Area == shop.Area);
            Check("its own wares and price: the bee in the middle, the right empty, the left for 5", d != null && d.Wares[1] == 13 && d.Wares[2] == -1 && d.Prices[0] == 5,
                d == null ? "none" : $"{string.Join(",", d.Wares)} | {string.Join(",", d.Prices)}");
        }

        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);
            model = win.SpritesModel;
            octo = model.All.First(s => s.Id == 0x08);
            weak0 = props.Weakness(0x08, 6);
            arrow0 = model.WeaponDamages[6 * 8 + 1];
            dmg0 = arrow0;
            Changes(win);

            // ---------------------------------------------------------------- Undo all, Redo all
            int steps = win.UndoSteps;
            for (int i = 0; i < steps; i++) { Pump(win.Undo()); Settle(4); }
            bool undone = props.Weakness(0x08, 6) == weak0 && octo.Name == octo.OriginalName && octo.Colors == null && model.WeaponDamages[49] == arrow0
                && model.Limits.Empty && (model.Shops.FirstOrDefault(s => s.Room == shop.Room && s.Area == shop.Area)?.Empty ?? true);
            Check("Undo: every change taken back, one by one", undone && steps >= 7, $"{steps} steps; weak {props.Weakness(0x08, 6)}, name {octo.Name}, colours {octo.Colors != null}, damage {model.WeaponDamages[49]}, limits {model.Limits.Empty}");
            for (int i = 0; i < steps; i++) { Pump(win.Redo()); Settle(4); }
            bool redone = props.Weakness(0x08, 6) != weak0 && octo.Name == "Rock spitter" && octo.Colors != null && model.WeaponDamages[49] == 8 && model.Limits.Bombs == 30
                && model.Shops.Any(s => s.Room == shop.Room && s.Area == shop.Area && s.Wares[1] == 13);
            Check("Redo: every change again", redone);
            if (keep) win.Accept(); else win.Close();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        bool back = props.Weakness(0x08, 6) == weak0 && octo.Name == octo.OriginalName && octo.Colors == null && model.WeaponDamages[49] == arrow0
            && model.Limits.Empty && !model.Shops.Any(s => !s.Empty);
        Check("Cancel: everything as before", back);

        // ---------------------------------------------------------------- again, kept and saved
        keep = true;
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        bool saved = w.Save();
        string dbFile = Path.Combine(Path.GetDirectoryName(assets), "zelda3_database.json");
        string json = File.Exists(dbFile) ? File.ReadAllText(dbFile) : "";
        using var doc = JsonDocument.Parse(json.Length > 0 ? json : "{}");
        var r = doc.RootElement;
        bool hasName = json.Contains("\"Rock spitter\"");
        bool hasColours = json.Contains("\"colors\"");
        bool hasDamage = r.TryGetProperty("weaponDamages", out var wd) && wd.GetArrayLength() == 128 && wd[49].GetInt32() == 8 && wd[0].GetInt32() == -1;
        bool hasLimits = r.TryGetProperty("limits", out var li) && li.GetProperty("bombs").GetInt32() == 30 && li.GetProperty("hearts").GetInt32() == 25;
        bool hasShop = r.TryGetProperty("shops", out var sh) && sh.GetArrayLength() == 1 && sh[0].GetProperty("wares")[1].GetInt32() == 13 && sh[0].GetProperty("prices")[0].GetInt32() == 5;
        Check("saved: the database file has the name, the colours, the damage, the limits, the shop", saved && hasName && hasColours && hasDamage && hasLimits && hasShop,
            $"saved {saved}, name {hasName}, colours {hasColours}, damage {hasDamage}, limits {hasLimits}, shop {hasShop}");
        var t = new GameDataFile(assets).Get("kEnemyDamageData");
        int ix = 0x08 * 16 + 6, rowSaved = ix % 2 == 0 ? t[ix / 2] >> 4 : t[ix / 2] & 15;
        Check("saved: the game data's kEnemyDamageData has the Octorok's new arrow row", rowSaved == props.Weakness(0x08, 6) && rowSaved != weak0, $"row {rowSaved} (was {weak0})");

        // read back as the game does: the database's own reading
        var back2 = Triforge.Modding.GameDatabase.FromJson(json);
        var o2 = back2.Sprites?.GetValueOrDefault(Triforge.Modding.GameDatabase.Key(0x08));
        Check("read back as the game reads it: name, colours, damage, limits, shop", o2?.Name == "Rock spitter" && o2.Colors?[2] == 0x001F && back2.WeaponDamages?[49] == 8 && back2.Limits?.Bombs == 30 && back2.Shops?.Count == 1,
            back2.Sprites == null ? "no sprites" : string.Join(",", back2.Sprites.Keys.Take(5)));
        Log($"db7b: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
