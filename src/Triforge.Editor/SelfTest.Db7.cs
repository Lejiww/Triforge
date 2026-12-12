using System.Diagnostics;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--db7</c> (the plan's phase 7.A, the database's bugs): a sheet painted elsewhere not overwritten by an old copy;
/// one Undo for every page (a pack, an import, the Pixel Studio's Done, an own look taken away); pixels drawn while the
/// game answers kept; a sprite chosen then Own looks asked at once; Escape and Enter in a text box; a free shop price;
/// an enemy's drops as the game data has them; each of the tunic's colours; the cards' pictures after a colour; a text
/// refused said, typing never waiting for the game; the game's look back asked first; Cancel puts everything back, the
/// window's timers stopped.
/// </summary>
internal static partial class SelfTest
{
    private static void Db7(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"db7 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        void Click(Window win, string text)
        {
            var b = win.GetVisualDescendants().OfType<Button>().First(x => x.Content as string == text);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
        }

        GameSprites model = null;
        GameSheets sheets = null;
        int[] packs0 = null, prices0 = null;
        List<byte[]> raws0 = null;
        uint[] mails0 = null;
        string text0 = null;
        Func<string> textNow = null;
        SpriteEntry octo = null;
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);
            model = win.SpritesModel;
            sheets = win.Sheets;
            packs0 = model.PrizePacks.ToArray();
            prices0 = model.ShopPrices.ToArray();
            raws0 = sheets.Sprites.Select(s => s.Raw.ToArray()).ToList();
            mails0 = sheets.Palettes.First(p => p.Name == "kPalette_ArmorAndGloves").Colors.ToArray();
            text0 = win.TextsModel?.Get(0);
            textNow = () => win.TextsModel?.Get(0);
            octo = model.All.First(s => s.Id == 0x08);

            // ---------------------------------------------------------------- a sheet painted elsewhere, then a picture brought in
            win.ShowCategory("Sheets"); Settle();
            var sh = win.Sheet;
            int at = 30 * 128 + 100;
            var painted = sh.Indexes.ToArray();
            painted[at] = (byte)(painted[at] == 3 ? 4 : 3);
            byte want = painted[at];
            Pump(sheets.Set(sh, painted)); Settle();   // (painted from Places or Menus while the page keeps its sheet)
            win.TestMode(1); win.TestPart(0, 0);
            var cols = win.Colours();
            string tile = Path.Combine(folder, "db7_tile.png");
            Controls.Png.Write(tile, Enumerable.Repeat(cols[2] | 0xFF000000u, 64).ToArray(), 8, 8);
            win.TestImportPath = tile;
            Pump(win.Import()); Settle();
            var afterImport = sh.Indexes.ToArray();
            Check("a sheet painted elsewhere: a picture brought into one tile keeps the rest as it is now", sh.Indexes[at] == want && !afterImport.AsSpan().SequenceEqual(painted), $"pixel {sh.Indexes[at]} (want {want})");

            // ---------------------------------------------------------------- one Undo, whatever page
            win.ShowCategory("Drops"); Settle();
            int was = model.PrizePacks[0];
            int other = model.All.First(s => s.Kind == Triforge.Api.ActorKind.Pickup && s.Id != was).Id;
            win.TestPackPlace(0, 0, other);
            Pump(win.Undo()); Settle();
            Check("Undo on Drops: the pack's change undone, the sheet's picture kept", model.PrizePacks[0] == was && sh.Indexes.AsSpan().SequenceEqual(afterImport));
            Pump(win.Undo()); Settle();
            Check("Undo again: the picture brought in undone (on Drops)", sh.Raw.AsSpan().SequenceEqual(raws0[sheets.Sprites.IndexOf(sh)]));
            Pump(win.Redo()); Settle(); Pump(win.Redo()); Settle();
            Check("Redo twice: the picture and the pack again", sh.Indexes.AsSpan().SequenceEqual(afterImport) && model.PrizePacks[0] == other);

            // the Pixel Studio's Done: one step
            win.ShowCategory("Enemies"); Settle();
            Pump(win.ChooseSprite(octo)); Settle();
            var f0 = win.FramesShown[0];
            (int x, int y, (int Piece, int Sheet, int SheetX, int SheetY) s) pick = (-1, -1, default);
            for (int y = 0; y < f0.Height && pick.x < 0; y++)
                for (int x = 0; x < f0.Width; x++)
                    if ((f0.Pixels[y * f0.Width + x] >> 24) != 0 && f0.Source(x, y) is { Sheet: >= 0 } s0) { pick = (x, y, s0); break; }
            var fsheet = sheets.Sprites[pick.s.Sheet];
            int fat = pick.s.SheetY * 128 + pick.s.SheetX;
            byte fbefore = fsheet.Indexes[fat];
            win.TestStudioFrames(0); Settle();
            var st = win.StudioShown;
            st.TestTool(0); st.TestColour(fbefore == 1 ? 2 : 1);
            st.Canvas.TestPress(new Avalonia.PixelPoint(pick.x, pick.y)); st.Canvas.TestRelease(); Settle();
            Pump(st.TestFinish(true)); Settle();
            bool studioDrew = fsheet.Indexes[fat] != fbefore;
            Pump(win.Undo()); Settle();
            Check("the Pixel Studio's Done, then Undo on the page: its painting undone", studioDrew && fsheet.Indexes[fat] == fbefore && win.StudioShown == null);

            // ---------------------------------------------------------------- pixels drawn while the game answers
            {
                int p1 = fat, p2 = fat == 0 ? 1 : fat - 1;
                var work = win.TestWork(pick.s.Sheet);
                byte v1 = (byte)(work[p1] == 5 ? 6 : 5), v2 = (byte)(work[p2] == 7 ? 6 : 7);
                work[p1] = v1;
                var t = win.TestFrameEnd();
                bool waiting = !t.IsCompleted;
                win.TestWork(pick.s.Sheet)[p2] = v2;   // (drawn while the game makes the sheet's bytes)
                Pump(t); Settle();
                bool kept = win.FrameWorkKept(pick.s.Sheet) && fsheet.Indexes[p1] == v1;
                Pump(win.TestFrameEnd()); Settle();
                Check("pixels drawn while the game answers: kept for the next stroke's end, then given", waiting && kept && fsheet.Indexes[p2] == v2 && !win.FrameWorkKept(pick.s.Sheet),
                    $"waiting {waiting}, kept {kept}, second {fsheet.Indexes[p2]} (want {v2})");
                Pump(win.Undo()); Settle();
            }

            // ---------------------------------------------------------------- a card chosen, Own looks at once
            {
                var soldier = model.All.First(s => s.Id == 0x41);
                var t = win.ChooseSprite(soldier);
                win.SetAdvanced(true);
                win.ShowCategory("Own looks");
                Pump(t); Settle();
                Check("a card chosen then Own looks before its pictures came: the page keeps its parts", win.OwnLooksHome && win.CategoryShown == "Own looks");
                win.SetAdvanced(false); Settle();
            }

            // ---------------------------------------------------------------- Escape and Enter in a text box
            {
                win.ShowCategory("Enemies"); Settle();
                var search = win.GetVisualDescendants().OfType<TextBox>().First(b => b.IsVisible);
                search.Focus(); Settle();
                win.KeyPress(Avalonia.Input.Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null); win.KeyRelease(Avalonia.Input.Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null); Settle();
                win.KeyPress(Avalonia.Input.Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r"); win.KeyRelease(Avalonia.Input.Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r"); Settle();
                Check("Escape and Enter in a text box: the window stays open", win.IsVisible && !win.Ok, $"focused: {win.FocusManager?.GetFocusedElement()?.GetType().Name}");
            }

            // ---------------------------------------------------------------- a free price
            {
                win.TestShopPrice(0, 0);
                string tmp = Path.Combine(folder, "db7", "zelda3_assets.dat");
                Directory.CreateDirectory(Path.GetDirectoryName(tmp));
                model.WriteTo(tmp, copy: true);
                using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(tmp), "zelda3_database.json")));
                var sp = json.RootElement.GetProperty("shopPrices");
                var keep = Triforge.Modding.ModHost.Menus.WarePrices;
                Triforge.Modding.ModHost.Menus.WarePrices = sp.EnumerateArray().Select(e => e.GetInt32()).ToArray();
                int free = Triforge.Modding.ModHost.Menus.WarePrice(7, 150), shield = Triforge.Modding.ModHost.Menus.WarePrice(8, 50);
                Triforge.Modding.ModHost.Menus.WarePrices = keep;
                Check("a price of 0: written -1 (free), the game takes 0; the others the game's", sp[0].GetInt32() == -1 && sp[1].GetInt32() == 0 && free == 0 && shield == 50, $"{sp[0]} {sp[1]} -> {free} {shield}");
            }

            // ---------------------------------------------------------------- an enemy's drops: the game data's packs
            {
                win.ShowCategory("Enemies"); Settle();
                Pump(win.ChooseSprite(octo)); Settle();
                if (octo.Prize == 0) win.TestPrize(1);
                int pk = octo.Prize - 1;
                var pack = Enumerable.Range(0, 8).Select(i => model.PrizePacks[pk * 8 + i]).ToList();
                var put = model.All.First(s => s.Kind == Triforge.Api.ActorKind.Pickup && !pack.Contains(s.Id) && s.Name.Length > 2);
                win.TestPackPlace(pk, 0, put.Id);
                win.TestDetailTab("Drops"); Settle();
                bool shown = win.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == put.Name);
                Check("an enemy's Drops: its pack as the game data has it", shown, put.Name);
            }

            // ---------------------------------------------------------------- each of the tunic's colours; the cards' pictures after
            {
                win.ShowCategory("Enemies"); Settle(20);
                int pictures = win.CardPictures;
                win.ShowCategory("Link"); Settle(20);
                uint c5 = win.MailColour(5), c9 = win.MailColour(9);
                Pump(win.TestMailColour(5, "#F80000")); Settle();
                Pump(win.TestMailColour(9, "#00F800")); Settle();
                Check("the tunic's colours 5 and 9 changed (not only colour 1)", win.MailColour(5) != c5 && win.MailColour(9) != c9, $"{c5:X8} -> {win.MailColour(5):X8}, {c9:X8} -> {win.MailColour(9):X8}");
                Check("a colour changed: the cards' pictures made again", pictures > 0 && win.CardPictures == 0, $"{pictures} before");
            }

            // ---------------------------------------------------------------- texts
            if (win.TextsModel != null)
            {
                win.ShowCategory("Texts"); Settle();
                win.TestTypeText(text0 + "[Nonsense]");
                Check("a text refused: said not kept, the game keeps the one before", (win.TestTextError ?? "").StartsWith("Not kept") && textNow() == text0, win.TestTextError);
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < 6; i++) win.TestTypeLive(text0 + "!".PadRight(i + 1, '!'));
                long typed = sw.ElapsedMilliseconds;
                Settle(30);
                Check("typing never waits for the game: checked once it pauses, kept", textNow() == text0 + "!!!!!!" && (win.TestTextError ?? "") == "", $"{typed} ms for 6 keys");
            }

            // ---------------------------------------------------------------- the game's look back: asked first
            {
                win.ShowCategory("Enemies"); Settle();
                Pump(win.ChooseSprite(octo)); Settle();
                win.TestDetailTab("Look"); Settle();
                win.MakeLook(); Settle();
                string asked = null;
                win.TestConfirm = q => { asked = q; return false; };
                Click(win, "Back to the game's look");
                bool keptLook = win.LookShown != null;
                win.TestConfirm = _ => true;
                Click(win, "Back to the game's look");
                bool gone = win.LookShown == null;
                Pump(win.Undo()); Settle();
                Check("Back to the game's look: asked first (No keeps it), Yes takes it away, Undo brings it back", asked != null && keptLook && gone && win.LookShown != null, asked ?? "not asked");
                win.TestConfirm = null;
            }

            Snap(win, Path.Combine(folder, "db7_end.png"));
            win.Close(); Settle();
            Check("the window closed: its timers stopped", !win.TimersRunning);
        };
        Pump(w.EditDatabase());
        w.TestDatabaseWindow = null;

        // ---------------------------------------------------------------- Cancel: everything back
        bool sheetsBack = sheets.Sprites.Select((s, i) => s.Raw.AsSpan().SequenceEqual(raws0[i])).All(b => b);
        bool back = sheetsBack && model.PrizePacks.SequenceEqual(packs0) && model.ShopPrices.SequenceEqual(prices0)
            && sheets.Palettes.First(p => p.Name == "kPalette_ArmorAndGloves").Colors.SequenceEqual(mails0) && octo.Look == null && textNow() == text0;
        Check("Cancel: the sheets, packs, prices, tunic colours, own look and texts as before", back,
            $"sheets {sheetsBack}, packs {model.PrizePacks.SequenceEqual(packs0)}, prices {model.ShopPrices.SequenceEqual(prices0)}, look {octo.Look == null}, text {textNow() == text0}");
        Log($"db7: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
