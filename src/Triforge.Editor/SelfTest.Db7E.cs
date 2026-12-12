using Avalonia.Controls;
using Triforge.Api;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--db7e</c> (the plan's phase 7.B, the database's last parts): the items Link gets (a name, a picture held up of
/// one's own) - changed, undone, done again, put back by Cancel, then kept, saved and read back as the game reads them.
/// </summary>
internal static partial class SelfTest
{
    private static void Db7E(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"db7e {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }

        GameSprites model = null;
        GameTexts texts = null;
        bool keep = false;
        string png = Path.Combine(folder, "db7e_mirror.png");
        Controls.Png.Write(png, Enumerable.Range(0, 16 * 16).Select(i => i % 16 < 8 ? 0xff2020e0u : 0xffe0e0e0u).ToArray(), 16, 16);
        string Snapshot() => model == null ? "" : (texts?.Count ?? 0) + "|" + string.Join(",", model.More.CreditsSkip) + (model.More.Staff == null ? "" : "S") + "|" + string.Join(",", model.Hud.Keys) + "|" + string.Join(",", model.More.ItemNames.Select(kv => $"{kv.Key}={kv.Value}")) + "|" + string.Join(",", model.More.ItemPictures.Keys)
            + "|" + string.Join(",", model.More.MusicVolumes) + string.Join(",", model.More.SoundVolumes) + model.Music.Count + model.Sounds.Count
            + "|" + string.Join(",", model.More.DropChances) + "/" + string.Join(",", model.More.Secrets.Take(3)) + "/" + model.More.SecretsOutdoor + "/" + string.Join(",", model.More.DigPrizes);
        string before = null;
        int textsBefore = 0;
        string wav = Path.Combine(folder, "db7e_tone.wav");
        SoundPreview.Wav(wav, Enumerable.Range(0, 32000 * 2).Select(i => (short)(16000 * Math.Sin(i / 2 * 2 * Math.PI * 440 / 32000))).ToArray());

        void Changes(DatabaseWindow win)
        {
            // ---------------------------------------------------------------- the items Link gets
            win.ShowCategory("Items"); Settle();
            win.TestItem(9 + 16 + 1); Settle(30);   // (the magic items, the 16 weapons, what Link carries, then these)
            var names = win.GetVisualDescendants().OfType<TextBox>().Where(t => ToolTip.GetTip(t) is string s && s.StartsWith("Its name")).ToList();
            Check("every item Link gets: a name each", names.Count == 0x4c, $"{names.Count}");
            Snap(win, Path.Combine(folder, "db7e_items.png"));
            win.TestItemName(0x1a, "Truth glass");
            win.TestItemPicture(0x1a, png); Settle(20);
            Check("the mirror named Truth glass, a picture of its own", model.More.ItemNames.GetValueOrDefault(0x1a) == "Truth glass" && model.More.ItemPictures.GetValueOrDefault(0x1a) == png && People.ItemName(0x1a) == "Truth glass", Snapshot());
            var text = win.GetVisualDescendants().OfType<Button>().Where(b => b.Content as string == "Text").ToList();
            Check("its text on the Texts page", text.Count == 0x4c && text.Count(b => b.IsEnabled) > 40);
            Snap(win, Path.Combine(folder, "db7e_items2.png"));

            // ---------------------------------------------------------------- drops: a chance, a secret, outdoors, digging
            win.ShowCategory("Drops"); Settle();
            win.TestDrops(0, 0x79, 0, 0xd8); Settle(20);
            Check("pack 1 each time, secret 1 a bee, outdoors each time, the first dig prize a heart", model.More.DropChances[0] == 0 && model.More.Secrets[0] == 0x79
                && model.More.SecretsOutdoor == 0 && model.More.DigPrizes[0] == 0xd8 && OverworldPlaces.SecretSprite(1) == 0x79, Snapshot());
            var cards = win.GetVisualDescendants().OfType<TextBlock>().Count(t => t.Text is "Bushes, pots and rocks  ●" or "The digging game  ●");
            Check("the Drops page: bushes and digging cards, marked changed", cards == 2, $"{cards}");
            Snap(win, Path.Combine(folder, "db7e_drops.png"));

            // ---------------------------------------------------------------- music and sounds: listen, volume
            win.ShowCategory("Music"); Settle();
            win.TestShowSound(true, 2); Settle();
            short[] Heard()
            {
                win.TestHeard = null;
                var b = win.GetVisualDescendants().OfType<Button>().First(x => x.Content as string == "▶ Listen");
                b.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                for (int i = 0; i < 400 && win.TestHeard == null; i++) Settle(1);
                return win.TestHeard;
            }
            var game = Heard();
            Check("Listen: the game's own music, made apart", SoundPreview.Loud(game), $"{game?.Length}");
            win.TestMusicFile(2, wav); win.Checkpoint(); win.TestShowSound(true, 2); Settle();
            var vol = win.GetVisualDescendants().OfType<Slider>().FirstOrDefault(x => ToolTip.GetTip(x) is string t && t.StartsWith("Its volume"));
            if (vol != null) vol.Value = 50;
            win.Checkpoint(); Settle();
            var own = Heard();
            int peak = own == null ? 0 : own.Max(v => Math.Abs((int)v));
            Check("Listen: the file at half its volume", vol != null && model.More.MusicVolumes.GetValueOrDefault(2) == 50 && peak is > 7000 and < 9500, $"peak {peak}");
            win.ShowCategory("Sounds"); Settle();
            win.TestSoundFile(0x105, wav); win.TestShowSound(false, 0x105); Settle();
            vol = win.GetVisualDescendants().OfType<Slider>().FirstOrDefault(x => ToolTip.GetTip(x) is string t && t.StartsWith("Its volume"));
            if (vol != null) vol.Value = 150;
            win.Checkpoint(); Settle();
            Check("a sound file's volume: 150 %", model.More.SoundVolumes.GetValueOrDefault(0x105) == 150);
            Snap(win, Path.Combine(folder, "db7e_sound.png"));

            // ---------------------------------------------------------------- the HUD: the game's own drawing, numbers, pictures
            win.ShowCategory("HUD"); Settle();
            for (int i = 0; i < 400 && win.TestHudPicture == null; i++) Settle(1);
            win.ShowCategory("HUD"); Settle(10);
            var hud = win.TestHudPicture;
            int drawn = 0;
            if (hud != null) for (int i = 3; i < hud.Bgra.Length; i += 4) if (hud.Bgra[i] != 0) drawn++;
            Check("the HUD as the game draws it (its tiles in its colours)", hud != null && drawn > 1500, $"{drawn} pixels");
            var imgs = win.GetVisualDescendants().OfType<Image>().Count(im => im.Source != null && im.Width >= 22);
            Check("each part drawn in its box, the numbers and the pictures to paint", imgs >= 8
                && win.GetVisualDescendants().OfType<NumericUpDown>().Count() == 7
                && win.GetVisualDescendants().OfType<Button>().Count(b => b.Content is string t && t.StartsWith("Paint its pictures")) == 2, $"{imgs} images");
            var rupees = win.GetVisualDescendants().OfType<NumericUpDown>().First(b => ToolTip.GetTip(b) as string == "His rupees");
            rupees.Value = 999;
            for (int i = 0; i < 400 && (win.TestHudPicture == hud || win.TestHudPicture == null); i++) Settle(1);
            var hud2 = win.TestHudPicture;
            bool differs = hud2 != null && hud2 != hud && !hud2.Bgra.SequenceEqual(hud.Bgra);
            Check("other numbers: the game draws them (999 rupees)", differs);
            win.TestHud(HudPart.Rupees, 2, 0, false); win.Checkpoint(); win.ShowCategory("HUD"); Settle(20);
            Snap(win, Path.Combine(folder, "db7e_hud.png"));

            // ---------------------------------------------------------------- Menus & title: the screens as the game draws them
            win.ShowCategory("Menus"); Settle();
            int Lit(Engine.Picture p) { int c = 0; if (p != null) for (int i = 0; i < p.Bgra.Length; i += 4) if (p.Bgra[i] + p.Bgra[i + 1] + p.Bgra[i + 2] > 60) c++; return c; }
            foreach (var sc in new[] { Engine.GameScreen.Title, Engine.GameScreen.GameOver, Engine.GameScreen.Menu })
            {
                win.TestScreen(sc);
                for (int i = 0; i < 1200 && !win.TestScreens.ContainsKey(sc); i++) Settle(1);
                Settle(10);
                Check($"{sc}: drawn by the game", Lit(win.TestScreens.GetValueOrDefault(sc)) > 3000, $"{Lit(win.TestScreens.GetValueOrDefault(sc))} pixels lit");
                Snap(win, Path.Combine(folder, $"db7e_screen_{sc}.png"));
            }
            // ---------------------------------------------------------------- Texts: a line too wide, a new message
            win.ShowCategory("Texts"); Settle(20);
            textsBefore = win.TextsModel.Count;
            int made = win.TestTextAdd(); Settle(10);
            win.TestTypeLive("A sign of my own,[2]with a line much too long for the box of the game[3]its end."); Settle(40);
            for (int i = 0; i < 200 && string.IsNullOrEmpty(win.TestTextWide); i++) Settle(1);
            Check("a new message after the game's", made == textsBefore && win.TextsModel.Count == textsBefore + 1 && win.TextsModel.IsNew(made), $"{made} / {textsBefore}");
            Check("its line too wide for the game's box: said", (win.TestTextWide ?? "").StartsWith("Too wide"), win.TestTextWide ?? "");
            win.TestTypeLive("A sign of my own."); Settle(40);
            for (int i = 0; i < 200 && !string.IsNullOrEmpty(win.TestTextWide); i++) Settle(1);
            Check("a line that fits: nothing said", string.IsNullOrEmpty(win.TestTextWide), win.TestTextWide ?? "");
            win.Checkpoint();
            Snap(win, Path.Combine(folder, "db7e_texts.png"));

            // ---------------------------------------------------------------- the end's credits: read from the game data, changed
            win.ShowCategory("Menus"); win.TestScreen(Engine.GameScreen.Credits); Settle(10);
            var (caps, staffLines) = win.GameCredits;
            Check("the game's credits read: 16 captions, the staff roll", caps?.Length == 16 && caps.Count(c => c.Title.Length > 0) >= 12 && staffLines?.Count(l => l.Length > 0) > 60 && staffLines.Any(l => l.Contains("PRODUC")),
                caps == null ? "none" : $"{caps.Count(c => c.Title.Length > 0)} titles, {caps[0].Title} / {caps[0].Name}; {staffLines?.Count(l => l.Length > 0)} lines: {string.Join(" | ", staffLines?.Where(l => l.Length > 0).Take(4) ?? Array.Empty<string>())}");
            {
                // the letters encoded as the game's own: the same tilemap words as its lines (no word added to its table)
                var file = new GameDataFile(assets);
                var map = file.Get("kEnding_MapData").ToList();
                int size = map.Count;
                var offs = file.Get("kEnding_Credits_Offs"); var txt = file.Get("kEnding_Credits_Text");
                bool same = true; string seen = "";
                foreach (int line in Enumerable.Range(0, 394).Where(i => staffLines[i].Length > 0 && !staffLines[i].Contains('{')).Take(12))
                {
                    string t = staffLines[line];
                    var style = t[0] switch { '~' => CreditsStyle.Small2, '^' => CreditsStyle.Small3, '#' => CreditsStyle.Big, _ => CreditsStyle.Small1 };
                    var mine = StoryCredits.EncodeWith(map, style == CreditsStyle.Small1 ? t : t[1..], style, false);
                    int o = offs[line * 2] | offs[line * 2 + 1] << 8, len = (txt[o + 1] + 1) >> 1;
                    var theirs = txt.Skip(o + 2).Take(len).ToArray();
                    int W(byte b) => map[b * 2] | map[b * 2 + 1] << 8;
                    bool eq = mine.Length == theirs.Length && mine.Zip(theirs).All(p => W(p.First) == W(p.Second));
                    same &= eq; seen += (eq ? "" : "!") + t + "; ";
                }
                Check("letters encoded with the game's own tilemap words (its table unchanged)", same && map.Count == size, seen);
            }
            win.TestCredits(4, 0, "THE KING OF THIS GAME", "MY KING", 2, "#MY OWN NAME");
            Check("a scene skipped, a caption, a staff line of one's own", model.More.CreditsSkip.Contains(4) && model.More.Captions[0][1] == "MY KING" && model.More.Staff?[2] == "#MY OWN NAME");
            Snap(win, Path.Combine(folder, "db7e_credits.png"));

            // ---------------------------------------------------------------- Advanced: as in the original game
            var orig = win.TestToOriginal(); Pump(orig); Settle(10);
            Check("as in the original game: a sheet painted, a palette's colour, a set's slot, each put back", orig.Result.Sheet && orig.Result.Palette && orig.Result.Set,
                $"sheet {orig.Result.Sheet}, palette {orig.Result.Palette}, set {orig.Result.Set}; {orig.Result.Detail}");
            Check("each one step to undo (the journal)", win.UndoSteps >= 6, $"{win.UndoSteps} steps");

            var room = Engine.GameEngine.Room(0x12); Pump(room);
            Check("the maps still drawn after (the game file as at the start)", room.Result?.Picture != null && room.Result.ByTheGame);
        }

        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);
            model = win.SpritesModel;
            texts = win.TextsModel;
            before ??= Snapshot();
            Changes(win);
            int steps = win.UndoSteps;
            for (int i = 0; i < steps; i++) { Pump(win.Undo()); Settle(4); }
            Check("Undo: every change taken back", Snapshot() == before && steps >= 2, $"{steps} steps; {Snapshot()}");
            for (int i = 0; i < steps; i++) { Pump(win.Redo()); Settle(4); }
            Check("Redo: every change again", model.Hud.ContainsKey("Rupees") && model.More.ItemNames.Count == 1 && model.More.ItemPictures.Count == 1 && model.More.Secrets[0] == 0x79 && model.More.DigPrizes[0] == 0xd8, Snapshot());
            if (keep) win.Accept(); else win.Close();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        Check("Cancel: everything as before", Snapshot() == before && People.ItemName(0x1a) != "Truth glass", Snapshot());

        // ---------------------------------------------------------------- again, kept and saved
        keep = true;
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        bool saved = w.Save();
        string dir = Path.GetDirectoryName(assets);
        string json = File.ReadAllText(Path.Combine(dir, "zelda3_database.json"));
        var db = Triforge.Modding.GameDatabase.FromJson(json);
        Check("saved: the item's name and picture (copied beside the game data)", saved && db.ItemNames?.GetValueOrDefault("0x1A") == "Truth glass" && db.ItemPictures?.GetValueOrDefault("0x1A") == "items/1A.png"
            && File.Exists(Path.Combine(dir, Triforge.Modding.GameDatabase.PicturesFolder, "items", "1A.png")), json.Length > 300 ? json[..300] : json);
        var dialogues = GameDataFile.Unpack(new GameDataFile(assets).Get("kDialogue"));
        Check("saved: the new message after the game's", dialogues.Any(d => GameDataFile.Unpack(d) is { Count: > 1 } parts && GameDataFile.Unpack(parts[1]).Count == textsBefore + 1), $"{textsBefore}");
        Check("saved: the credits (a scene skipped, a caption, the staff roll)", db.Credits is { } cr && cr.Skip?.Contains(4) == true && cr.Captions?["0"].Name == "MY KING" && cr.Staff?.Length == 394 && cr.Staff[2] == "#MY OWN NAME");
        Check("saved: the volumes (music 50 %, sound 150 %)", db.Music?.GetValueOrDefault("2")?.Volume == 50 && db.SoundVolumes?.GetValueOrDefault("0x105") == 150);
        Check("saved: the drops (chance, secret, outdoors, dig)", db.Drops is { } dr && dr.Chances?[0] == 0 && dr.Chances[1] == -1 && dr.Secrets?[0] == 0x79 && dr.Outdoor == 0 && dr.Dig?[0] == 0xd8);
        Log($"db7e: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
