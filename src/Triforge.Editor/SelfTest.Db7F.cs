using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--db7f</c> (the plan's phase 7.C, the database's comfort): the search over everything (characters, items, music,
/// sounds, dungeons, places, messages), each found a click away from its page.
/// </summary>
internal static partial class SelfTest
{
    private static void Db7F(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"db7f {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        string Hits(DatabaseWindow win) => string.Join("; ", win.TestHits.Take(8).Select(h => $"{h.Title} ({h.Where})"));

        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);

            // ---------------------------------------------------------------- the search over everything
            win.TestSearch("sword"); Settle(20);
            var hits = win.TestHits;
            Check("\"sword\": the weapons, the items Link gets", hits.Any(h => h.Where == "Items: its damage" && h.Title.Contains("Master Sword")) && hits.Any(h => h.Where == "Items Link gets"), $"{hits.Count}: {Hits(win)}");
            win.TestSearch("zelda"); Settle(20);
            hits = win.TestHits;
            Check("\"zelda\": the messages, their words around it", hits.Count(h => h.Where.StartsWith("Texts")) >= 3, $"{hits.Count}: {Hits(win)}");
            Snap(win, Path.Combine(folder, "db7f_search.png"));
            int msg = hits.ToList().FindIndex(h => h.Where.StartsWith("Texts") && h.Title.StartsWith("“"));
            if (msg >= 0) { win.TestGo(msg); Settle(20); }
            Check("a message found: the Texts page", msg >= 0 && win.TabShown == "Texts" && win.CategoryShown == "Texts", $"{win.TabShown} / {win.CategoryShown}");

            win.TestSearch("eastern"); Settle(20);
            int d = win.TestHits.ToList().FindIndex(h => h.Where == "Dungeons");
            Check("\"eastern\": the Eastern Palace among the dungeons", d >= 0, Hits(win));
            if (d >= 0) { win.TestGo(d); Settle(20); }
            Check("a dungeon found: its page, the rail's Dungeons lit", win.TabShown == "Dungeons" && win.CategoryShown == "Dungeons", $"{win.TabShown} / {win.CategoryShown}");

            win.TestSearch("kakariko"); Settle(20);
            Check("\"kakariko\": a place", win.TestHits.Any(h => h.Where == "Places"), Hits(win));
            win.TestSearch("castle"); Settle(20);
            Check("\"castle\": a music", win.TestHits.Any(h => h.Where == "Music"), Hits(win));
            win.TestSearch("octorok"); Settle(20);
            Check("\"octorok\": the characters as cards", win.CardCount >= 1, $"{win.CardCount} cards");
            win.TestSearch(""); Settle(10);

            // ---------------------------------------------------------------- a card's preview: the game's animation of it
            win.ShowCategory("Enemies"); Settle(20);
            var octo = win.SpritesModel.All.First(x => x.Id == 0x08);
            Pump(win.ChooseSprite(octo)); Settle(30);
            var tl = win.SpritesModel.Timeline(0x08);
            int changes = tl.Zip(tl.Skip(1)).Count(p => p.First != p.Second);
            Check("the Octorok's preview plays the game's animation (its pictures as the game shows them in time)", win.PreviewPlaysTheGame && tl.Length >= 100 && changes >= 4,
                $"{tl.Length} frames, {changes} changes, {tl.Distinct().Count()} pictures: {string.Join(",", tl.Take(40))}");

            // ---------------------------------------------------------------- a colour slider dragged: smooth, the last value kept
            win.SetAdvanced(true); win.ShowCategory("Colours"); Settle(20);
            var drag = Enumerable.Range(0, 32).Concat(Enumerable.Range(0, 20).Reverse()).ToList();
            win.TestDragRed(drag);
            var during = win.TestRed;
            Settle(40);
            var after = win.TestRed;
            Check("a colour slider dragged fast: it stays where it is let go, the game gets that value", during.Slider == drag[^1] && after.Slider == drag[^1] && after.Game == drag[^1], $"during {during}, after {after}");
            win.SetAdvanced(false); Settle(10);

            // ---------------------------------------------------------------- every card a picture (no initial letter)
            foreach (var cat in new[] { "Enemies", "Bosses", "People", "Traps", "Drops" }) { win.ShowCategory(cat); Settle(20); for (int k = 0; k < 600 && win.PicturesWaiting > 0; k++) Settle(2); }
            var missing = win.MissingIds.OrderBy(x => x).Select(x => $"{x:X2} {win.SpritesModel.All.FirstOrDefault(s => s.Id == x)?.Name}").ToList();
            Check("the cards: a picture each but those the game draws with the scenery (at most 12, shown by an icon)", missing.Count <= 12, $"{missing.Count}: {string.Join(", ", missing)}");
            win.ShowCategory("Bosses"); Settle(30);
            Snap(win, Path.Combine(folder, "db7f_bosses.png"));
            win.ShowCategory("Enemies"); Settle(30);
            Snap(win, Path.Combine(folder, "db7f_enemies.png"));
            win.ShowCategory("Drops"); Settle(30);
            Snap(win, Path.Combine(folder, "db7f_drops.png"));

            if (Environment.GetCommandLineArgs().Contains("--pages"))
            {
                // every page in simple mode, for the eye
                foreach (var cat in new[] { "Link", "Enemies", "Bosses", "People", "Traps", "Items", "Drops", "Shops", "Dungeons", "Places", "Game start", "Music", "Sounds", "HUD", "Menus & title", "Texts" })
                {
                    win.ShowCategory(cat); Settle(40);
                    Snap(win, Path.Combine(folder, "page_" + cat.Replace(" ", "").Replace("&", "") + ".png"));
                }
                win.ShowCategory("Enemies"); Settle(30);
                foreach (var tab in new[] { "Says", "Stats", "Drops", "Where" }) { win.TestDetailTab(tab); Settle(30); Snap(win, Path.Combine(folder, "page_Enemy" + tab + ".png")); }
            }

            win.Close();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        Log($"db7f: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
