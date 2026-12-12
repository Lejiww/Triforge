using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--dbui</c>: the database's window (made over), a picture of each state (dbui_*.png): the enemies' cards and the
/// Octorok's page (Look, Stats), Advanced (the numbers, the technical pages), a search, Link, the bosses, the sheets.
/// Nothing kept (Cancel).
/// </summary>
internal static partial class SelfTest
{
    private static void DbUi(MainWindow w, string folder, Action<string> Log)
    {
        void Settle() { for (int i = 0; i < 40; i++) Pump(Task.Delay(25)); }
        string P(string n) => Path.Combine(folder, $"dbui_{n}.png");
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(); Settle(); Settle();
            Snap(win, P("enemies"));
            Log($"dbui: {win.CategoryShown}: {win.CardCount} cards, {win.SpriteShown?.Name} shown");
            win.TestDetailTab("Stats"); Settle(); Settle(); Settle(); Snap(win, P("stats"));
            win.TestDetailTab("Drops"); Settle(); Settle(); Snap(win, P("drops"));
            var octo = win.SpriteShown;
            int pack = octo.Prize;
            win.TestPrize(4); Settle(); Snap(win, P("drops_changed"));
            string tmp = Path.Combine(folder, "dbtest", "zelda3_assets.dat");
            Directory.CreateDirectory(Path.GetDirectoryName(tmp));
            win.SpritesModel.WriteTo(tmp, copy: true);
            string json = File.ReadAllText(Path.Combine(Path.GetDirectoryName(tmp), "zelda3_database.json"));
            Log($"dbui: the Octorok's prize pack {pack} -> {octo.Prize}, in the database file: {json.Contains("\"prize\": 4")}");
            win.TestPrize(pack);
            win.TestDetailTab("Where"); Settle(); Snap(win, P("where"));
            win.TestWorld("Dark World"); Settle(); Settle(); Snap(win, P("filter_dark"));
            Log($"dbui: enemies in the Dark World's maps: {win.CardCount}");
            win.TestWorld("All"); Settle();
            win.TestDetailTab("Look");
            win.SetAdvanced(true); Settle(); Snap(win, P("advanced"));
            win.TestSearch("soldier"); Settle(); Settle(); Snap(win, P("search"));
            Log($"dbui: search \"soldier\": {win.CardCount} cards");
            win.TestSearch("");
            foreach (var c in new[] { "Bosses", "People", "Traps", "Items", "Drops", "Shops", "Dungeons", "Places", "Game start", "Music", "Sounds", "HUD", "Menus & title", "Texts", "Link", "Sheets", "Colours", "Graphics sets", "Own looks", "Other sprites" })
            {
                win.ShowCategory(c); Settle(); Settle();
                Snap(win, P(c.Replace(' ', '_').ToLowerInvariant()));
                Log($"dbui: {c}: {(c is "Bosses" or "People" or "Traps" or "Other sprites" ? win.CardCount + " cards" : "shown")}");
            }
            // the Pixel Studio: the Octorok's pictures (into the sheets), mirrored, undone, Cancel puts them back
            win.ShowCategory("Enemies"); Settle();
            Pump(win.ChooseSprite(win.SpritesData.All.First(x => x.Id == 0x08))); Settle();
            byte[] Sheets() => win.FramesShown.SelectMany(f => f.BlockSheets).Where(x => x >= 0).Distinct().SelectMany(x => win.SheetsData.Sprites[x].Indexes).ToArray();
            var before = Sheets();
            win.TestStudioFrames(0); Settle();
            var st = win.StudioShown;
            st.TestColour(3); st.TestTool(0); st.TestMirror(true);
            st.Canvas.TestPress(new Avalonia.PixelPoint(4, 6)); st.Canvas.TestDrag(new Avalonia.PixelPoint(5, 6)); st.Canvas.TestRelease(); Settle();
            Snap(win, P("studio_frames"));
            bool changed = !Sheets().SequenceEqual(before);
            Pump(st.TestUndo()); Settle();
            bool undone = Sheets().SequenceEqual(before);
            st.Canvas.TestPress(new Avalonia.PixelPoint(4, 6)); st.Canvas.TestRelease(); Settle();
            Pump(st.TestFinish(false)); Settle();
            Log($"dbui: studio, the Octorok: drawn into the sheets {changed}, undone {undone}, Cancel put back {Sheets().SequenceEqual(before)}, studio closed {win.StudioShown == null}");
            // an own look: made, a picture added and painted, kept (Done), then the game's look back
            win.MakeLook(); Settle();
            int pics = win.LookShown.Pictures.Count;
            win.TestStudioLook(); Settle();
            st = win.StudioShown;
            st.TestColour(0xFF2050F0); st.TestTool(0);
            st.Canvas.TestPress(new Avalonia.PixelPoint(3, 3)); st.Canvas.TestRelease(); Settle();
            Snap(win, P("studio_look"));
            Pump(st.TestFinish(true)); Settle();
            Log($"dbui: studio, the Octorok's own look: {pics} pictures, a pixel painted: {win.LookShown.Pictures[0][3 * win.LookShown.FrameWidth + 3] == 0xFF2050F0}");
            // a sheet, Link
            win.ShowCategory("Sheets"); Settle();
            win.TestStudioSheet(); Settle(); Snap(win, P("studio_sheet")); Pump(win.StudioShown.TestFinish(false)); Settle();
            win.ShowCategory("Link"); Settle(); Settle(); Settle();
            win.TestStudioLink(); Settle(); Snap(win, P("studio_link")); Pump(win.StudioShown.TestFinish(false)); Settle();
            Log("dbui: studio, a sheet and Link: opened and closed");
            // a pack's place changed, kept in the database file; Cancel puts it back
            int was = win.SpritesData.PrizePacks[3];
            win.TestPackPlace(0, 3, 0xdf);
            string tmp2 = Path.Combine(folder, "dbtest2", "zelda3_assets.dat");
            Directory.CreateDirectory(Path.GetDirectoryName(tmp2));
            win.SpritesData.WriteTo(tmp2, copy: true);
            Log($"dbui: pack 1, place 4: 0x{was:X2} -> 0x{win.SpritesData.PrizePacks[3]:X2}, prizePacks in the file: {File.ReadAllText(Path.Combine(Path.GetDirectoryName(tmp2), "zelda3_database.json")).Contains("prizePacks")}");
            // a music track from a file: copied beside the game data, in the database file
            string tone = Path.Combine(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(folder)) ?? folder, "tone.wav");
            if (File.Exists(tone))
            {
                win.TestMusicFile(2, tone);
                string tmp3 = Path.Combine(folder, "dbtest3", "zelda3_assets.dat");
                Directory.CreateDirectory(Path.GetDirectoryName(tmp3));
                win.SpritesData.WriteTo(tmp3, copy: true);
                string d3 = Path.GetDirectoryName(tmp3);
                Log($"dbui: music 2 from a file: copied {File.Exists(Path.Combine(d3, "zelda3_database", "music", "02.wav"))}, in the file {File.ReadAllText(Path.Combine(d3, "zelda3_database.json")).Contains("music/02.wav")}");
                win.ShowCategory("Music"); Settle(); Snap(win, P("music_file"));
            }
            win.ShowCategory("Enemies"); Settle();
            win.Close();
        };
        Pump(w.EditDatabase());
        w.TestDatabaseWindow = null;
    }
}
