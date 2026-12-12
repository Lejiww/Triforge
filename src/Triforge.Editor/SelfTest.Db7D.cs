using Triforge.Api;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--db7d</c> (the plan's phase 7.B, the database's last parts): a person's page - what it says (the game's
/// messages, each opened on the Texts page, the Texts page saying who says it) and what it gives (another item) -
/// changed, undone, done again, put back by Cancel, then kept, saved and read back as the game reads it, the game
/// giving the new item.
/// </summary>
internal static partial class SelfTest
{
    private static void Db7D(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"db7d {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }

        GameSprites model = null;
        bool keep = false;
        string Snapshot() => model == null ? "" : string.Join(",", model.More.Gifts.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}={kv.Value}"))
            + $"|speed {model.All.First(x => x.Id == 0x08).Speed}|arrghi {model.All.First(x => x.Id == 0x8d).Health}|own " + string.Join(";", model.Variants.Select(v => $"{v.Variant}:{v.Id}:{v.Name}:{v.Health}:{v.Speed}"));
        string before = null;

        void Changes(DatabaseWindow win)
        {
            // ---------------------------------------------------------------- a person: says, gives
            win.ShowCategory("People"); Settle();
            var witch = model.All.First(s => s.Id == 0x36);
            var catfish = model.All.First(s => s.Id == 0xC0);
            Pump(win.ChooseSprite(witch)); Settle(20);
            win.TestDetailTab("Says"); Settle(20);
            var edits = win.GetVisualDescendants().OfType<Button>().Where(b => b.Content as string == "Edit").ToList();
            Check("its messages: the game's three, each with Edit", edits.Count == 3, $"{edits.Count}");
            var gift = win.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(c => ToolTip.GetTip(c) is string t && t.StartsWith("What it gives"));
            Check("what it gives: nothing (its Cane of Byrna the game never reaches)", gift == null);
            Snap(win, Path.Combine(folder, "db7d_says.png"));
            Pump(win.ChooseSprite(catfish)); Settle(20);
            win.TestDetailTab("Says"); Settle(20);
            var gifts = win.GetVisualDescendants().OfType<ComboBox>().Where(c => ToolTip.GetTip(c) is string t && t.StartsWith("What it gives")).ToList();
            Check("the catfish gives Quake and King Zora's flippers", gifts.Count == 2 && gifts[0].SelectedIndex == 0x11 && gifts[1].SelectedIndex == 0x1e, string.Join(",", gifts.Select(g => g.SelectedIndex)));
            if (gifts.Count == 2) { gifts[0].SelectedIndex = 0x2a; Settle(); win.Checkpoint(); }
            Snap(win, Path.Combine(folder, "db7d_gives.png"));
            Check("Quake is the magic boomerang now", model.More.Gifts.GetValueOrDefault("C0:11") == 0x2a, Snapshot());
            win.TestGift(0x75, 0x16, 0x3d); win.Checkpoint();
            Check("the bottle vendor a bottle with a fairy", model.More.Gifts.GetValueOrDefault("75:16") == 0x3d, Snapshot());
            if (edits.Count > 0)
            {
                edits[0].RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                Settle(20);
            }
            Snap(win, Path.Combine(folder, "db7d_text.png"));
            Check("Edit: the Texts page", win.TestCategory == "Texts", win.TestCategory);
            string who = w.UsedBy(0x04A);
            Check("the Texts page says who says it", who.Contains(witch.Name), who);

            // ---------------------------------------------------------------- an enemy's speed, a boss's parts
            win.ShowCategory("Enemies"); Settle();
            var octo = model.All.First(x => x.Id == 0x08);
            Pump(win.ChooseSprite(octo)); Settle(20);
            win.TestDetailTab("Stats"); Settle(20);
            var speed = win.GetVisualDescendants().OfType<Slider>().FirstOrDefault(x => ToolTip.GetTip(x) as string == "Its speed");
            Check("the Octorok's speed: the game's", speed?.Value == 100, speed == null ? "no slider" : $"{speed.Value}");
            if (speed != null) { speed.Value = 150; Settle(); win.Checkpoint(); }
            Snap(win, Path.Combine(folder, "db7d_speed.png"));
            Check("its speed 150 %", octo.Speed == 150 && octo.Changed, $"{octo.Speed}");
            win.ShowCategory("Bosses"); Settle();
            var arrghus = model.All.First(x => x.Id == 0x8c);
            Pump(win.ChooseSprite(arrghus)); Settle(20);
            win.TestDetailTab("Stats"); Settle(20);
            var parts = win.GetVisualDescendants().OfType<NumericUpDown>().Where(x => ToolTip.GetTip(x) is string t && t.StartsWith("The hit points of")).ToList();
            Check("Arrghus's parts: Arrghus and its puffs, each with its hit points", parts.Count == 2, $"{parts.Count}");
            if (parts.Count == 2) { parts[1].Value = 10; Settle(); win.Checkpoint(); }
            Snap(win, Path.Combine(folder, "db7d_parts.png"));
            Check("the puffs' hit points 10", model.All.First(x => x.Id == 0x8d).Health == 10);

            // ---------------------------------------------------------------- a sprite of its own: Duplicate
            win.ShowCategory("Enemies"); Settle();
            Pump(win.ChooseSprite(octo)); Settle(20);
            var dup = win.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Content as string == "Duplicate");
            Check("the Octorok's card: Duplicate", dup != null);
            dup?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle(20);
            var own = model.Variants.FirstOrDefault();
            Check("a new one: Octorok 2, made from the Octorok, its speed", model.Variants.Count == 1 && own?.Id == 0x08 && own.Name == "Octorok 2" && own.Speed == 150, string.Join(",", model.Variants.Select(v => v.Name)));
            if (own != null)
            {
                win.TestName("Red Rocker"); own.Health = 20; win.TestDetailTab("Look"); Settle(20);
                win.TestOwnColour(3, 0x001F); Settle(); win.Checkpoint();
                win.TestDetailTab("Stats"); Settle(20);
            }
            Snap(win, Path.Combine(folder, "db7d_own.png"));
            Check("its name, hit points, colours its own; the Octorok's as they were", own?.Name == "Red Rocker" && own.Health == 20 && own.Colors?[2] == 0x001F && octo.Name != "Red Rocker" && octo.Colors == null && octo.Health != 20);
            Check("its card among the enemies", win.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Red Rocker"));
        }

        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);
            model = win.SpritesModel;
            before ??= Snapshot();
            Changes(win);
            int steps = win.UndoSteps;
            for (int i = 0; i < steps; i++) { Pump(win.Undo()); Settle(4); }
            Check("Undo: every change taken back", Snapshot() == before && steps >= 2, $"{steps} steps; {Snapshot()}");
            for (int i = 0; i < steps; i++) { Pump(win.Redo()); Settle(4); }
            Check("Redo: every change again", model.More.Gifts.Count == 2 && model.All.First(x => x.Id == 0x08).Speed == 150 && model.All.First(x => x.Id == 0x8d).Health == 10 && model.Variants.Count == 1 && model.Variants[0].Name == "Red Rocker", Snapshot());
            if (keep) win.Accept(); else win.Close();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        Check("Cancel: everything as before", Snapshot() == before, Snapshot());

        // ---------------------------------------------------------------- again, kept and saved
        keep = true;
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        bool saved = w.Save();
        string json = File.ReadAllText(Path.Combine(Path.GetDirectoryName(assets), "zelda3_database.json"));
        var db = Triforge.Modding.GameDatabase.FromJson(json);
        Check("saved: the database file has the gifts, the speed, the puffs' hit points", saved && db.Gifts?.GetValueOrDefault("C0:11") == 0x2a && db.Gifts?.GetValueOrDefault("75:16") == 0x3d
            && db.Sprites.GetValueOrDefault(Triforge.Modding.GameDatabase.Key(0x08))?.Speed == 150 && db.Sprites.GetValueOrDefault(Triforge.Modding.GameDatabase.Key(0x8d))?.Health == 10, json.Length > 400 ? json[..400] : json);
        Check("saved: its own Octorok (variant 1: the Octorok's, its name, hit points, speed, colours)", db.Variants?.GetValueOrDefault("1") is { Base: 0x08, Name: "Red Rocker", Health: 20, Speed: 150 } vd && vd.Colors?[2] == 0x001F);

        // put on the maps: in the sanctuary (room 0x12) and Kakariko (area 0x18), saved, read back on opening
        w.TestPlaceVariant(0x12, 10, 9, 1);
        w.TestPlaceVariantOutside(0x18, 20, 22, 1);
        saved = w.Save();
        db = Triforge.Modding.GameDatabase.FromJson(File.ReadAllText(Path.Combine(Path.GetDirectoryName(assets), "zelda3_database.json")));
        Check("saved: where it is put", saved && db.Placed?.GetValueOrDefault("r:12:10:9") == 1 && db.Placed?.GetValueOrDefault("a:18:20:22") == 1, db.Placed == null ? "none" : string.Join(",", db.Placed.Select(kv => kv.Key + "=" + kv.Value)));
        {
            var file = new GameDataFile(assets);
            var rm2 = new RoomEvents(file);
            var ow2 = new OverworldPlaces(file);
            rm2.TagVariants((room, s) => db.Placed.TryGetValue(Triforge.Modding.SpriteVariants.RoomKey(room, s.X, s.Y), out int v) ? v : 0);
            ow2.TagVariants((area, s) => db.Placed.TryGetValue(Triforge.Modding.SpriteVariants.AreaKey(area, s.X, s.Y), out int v) ? v : 0);
            Check("opened again: the sprites put are its own, an Octorok in the game's lists", rm2.Sprites(0x12).Any(s => s.X == 10 && s.Y == 9 && s.Type == 0x08 && s.Variant == 1)
                && ow2.Sprites(0x18, 1).Any(s => s.X == 20 && s.Y == 22 && s.Type == 0x08 && s.Variant == 1) && !rm2.Changed && !ow2.Changed);
        }

        // the game moving the Octorok: 1.5 pixels a frame for the game's 1
        {
            var en = Triforge.Modding.ModHost.Enemies;
            var keepSpeeds = en.SpriteSpeeds;
            var t = new byte[256]; t[0x08] = 150; en.SpriteSpeeds = t;
            int k = 3;
            byte type0 = Triforge.ZeldaGame.Ram.sprite_type[k], vel0 = Triforge.ZeldaGame.Ram.sprite_x_vel[k], lo0 = Triforge.ZeldaGame.Ram.sprite_x_lo[k], hi0 = Triforge.ZeldaGame.Ram.sprite_x_hi[k], sub0 = Triforge.ZeldaGame.Ram.sprite_x_subpixel[k];
            Triforge.ZeldaGame.Ram.sprite_type[k] = 0x08; Triforge.ZeldaGame.Ram.sprite_x_vel[k] = 16; Triforge.ZeldaGame.Ram.sprite_x_lo[k] = 0; Triforge.ZeldaGame.Ram.sprite_x_hi[k] = 0; Triforge.ZeldaGame.Ram.sprite_x_subpixel[k] = 0;
            Triforge.ZeldaGame.Sprite.Sprite_MoveX(k);
            int fast = Triforge.ZeldaGame.Ram.sprite_x_lo[k] * 256 + Triforge.ZeldaGame.Ram.sprite_x_subpixel[k];
            en.SpriteSpeeds = null;
            Triforge.ZeldaGame.Ram.sprite_x_lo[k] = 0; Triforge.ZeldaGame.Ram.sprite_x_subpixel[k] = 0;
            Triforge.ZeldaGame.Sprite.Sprite_MoveX(k);
            int game = Triforge.ZeldaGame.Ram.sprite_x_lo[k] * 256 + Triforge.ZeldaGame.Ram.sprite_x_subpixel[k];
            Triforge.ZeldaGame.Ram.sprite_type[k] = type0; Triforge.ZeldaGame.Ram.sprite_x_vel[k] = vel0; Triforge.ZeldaGame.Ram.sprite_x_lo[k] = lo0; Triforge.ZeldaGame.Ram.sprite_x_hi[k] = hi0; Triforge.ZeldaGame.Ram.sprite_x_subpixel[k] = sub0;
            en.SpriteSpeeds = keepSpeeds;
            Check("the game: the Octorok moves 1.5 pixels where the game's moves 1", fast == 384 && game == 256, $"{fast} / {game} (1/256 pixel)");
        }

        // the game giving: the witch's Byrna is the magic boomerang, the chests and others the game's
        {
            var flow = Triforge.Modding.ModHost.ItemFlow;
            var keepGifts = flow.PersonGifts;
            flow.PersonGifts = new() { [(0xC0, 0x11)] = 0x2a };
            int k = 3;
            byte type0 = Triforge.ZeldaGame.Ram.sprite_type[k];
            Triforge.ZeldaGame.Ram.sprite_type[k] = 0xC0;
            Triforge.ZeldaGame.ItemOrigin.RunningSprite = k;
            byte given = flow.ItemToGive(0x11), other = flow.ItemToGive(0x1e);
            Triforge.ZeldaGame.ItemOrigin.RunningSprite = -1;
            byte noSprite = flow.ItemToGive(0x11);
            Triforge.ZeldaGame.Ram.sprite_type[k] = type0;
            flow.PersonGifts = keepGifts;
            Check("the game: the catfish gives the magic boomerang for Quake, the flippers and no sprite the game's", given == 0x2a && other == 0x1e && noSprite == 0x11, $"{given}, {other}, {noSprite}");
        }
        Log($"db7d: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
