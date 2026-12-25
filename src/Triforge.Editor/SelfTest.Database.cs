using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

/// <summary>
/// --database: the database's Graphics tab. Sprite sheet 0x5E: a pencil stroke, a tile filled, undone and done again,
/// a picture saved and one brought into a tile; a HUD sheet (2 bits) and a scenery sheet changed; Cancel puts a change
/// back; OK, saved, and the saved file read back: the changed sheets' bytes as the game decompresses them are the
/// editor's, the others untouched. Pictures of the window.
/// </summary>
internal static partial class SelfTest
{
    /// <summary>
    /// --dumpsprites: each sprite's first picture as the game draws it (spr/XX.png, names in spr/names.txt), for
    /// pictures of the database's cards.
    /// </summary>
    private static void DumpSprites(MainWindow w, string folder, Action<string> Log)
    {
        string dir = Path.Combine(folder, "spr");
        Directory.CreateDirectory(dir);
        w.TestDatabaseWindow = win =>
        {
            win.Show();
            var model = win.SpritesModel;
            var names = new List<string>();
            foreach (var s in model.All)
            {
                List<FramePicture> frames;
                try { var t = model.Frames(s.Id); Pump(t); frames = t.Result; } catch (Exception e) { Log($"spr {s.Id:X2}: {e.Message}"); continue; }
                var f = frames.FirstOrDefault(x => x.Width > 0);
                if (f == null) continue;
                var bgra = new byte[f.Width * f.Height * 4];
                for (int i = 0; i < f.Pixels.Length; i++)
                {
                    uint p = f.Pixels[i];
                    bgra[i * 4] = (byte)(p >> 16); bgra[i * 4 + 1] = (byte)(p >> 8); bgra[i * 4 + 2] = (byte)p; bgra[i * 4 + 3] = (byte)(p >> 24);
                }
                SavePng(Triforge.Editor.Controls.Bitmaps.From(bgra, f.Width, f.Height), Path.Combine(dir, $"{(int)s.Kind}_{s.Id:X2}.png"));
                names.Add($"{(int)s.Kind}_{s.Id:X2}\t{s.Kind}\t{s.Name}\t{s.OriginalHealth}\t{string.Join(" ", frames.Select(x => $"{x.Graphics:X}:{x.Direction:X}"))}");
                // its card's picture (card_*.png), and all its pictures side by side (all_*.png)
                var ct = Engine.GameEngine.Run(() => Views.DatabaseWindow.CardPixels(s.Id)); Pump(ct);
                if (ct.Result is var (cw, ch, cpx) && cw > 0) SavePng(Rgba(cpx, cw, ch), Path.Combine(dir, $"card_{s.Id:X2}.png"));
                else if (Views.DatabaseWindow.CardFrame(s.Id, frames) is { } cf) SavePng(Rgba(cf.Pixels, cf.Width, cf.Height), Path.Combine(dir, $"card_{s.Id:X2}.png"));
                int aw = frames.Sum(x => x.Width + 4), ah = frames.Max(x => x.Height);
                var all = new uint[aw * ah];
                int ax = 0;
                foreach (var x in frames)
                {
                    for (int yy = 0; yy < x.Height; yy++) Array.Copy(x.Pixels, yy * x.Width, all, yy * aw + ax, x.Width);
                    ax += x.Width + 4;
                }
                SavePng(Rgba(all, aw, ah), Path.Combine(dir, $"all_{s.Id:X2}.png"));
            }
            File.WriteAllLines(Path.Combine(dir, "names.txt"), names);
            Log($"dumpsprites: {names.Count} sprites");
            win.Close();
        };
        Pump(w.EditDatabase());
    }

    private static Avalonia.Media.Imaging.Bitmap Rgba(uint[] px, int w, int h)
    {
        var bgra = new byte[w * h * 4];
        for (int i = 0; i < px.Length; i++) { uint p = px[i]; bgra[i * 4] = (byte)(p >> 16); bgra[i * 4 + 1] = (byte)(p >> 8); bgra[i * 4 + 2] = (byte)p; bgra[i * 4 + 3] = (byte)(p >> 24); }
        return Triforge.Editor.Controls.Bitmaps.From(bgra, w, h);
    }

    private static void Database(MainWindow w, string folder, string assets, Action<string> Log)
    {
        void Settle() { for (int i = 0; i < 10; i++) Pump(Task.Delay(20)); }
        Triforge.Modding.ModLog.Written += (src, _, msg, _) => { if (src == "pictures") Log("log: " + msg); };
        var before = new GameDataFile(assets);
        GameSheets sheets = null;
        SheetPicture spr = null, hud = null, bg = null;
        PaletteColours pal = null;
        byte[] afterStroke = null;

        // 1. changes, kept
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle();
            spr = win.Sheet;
            Snap(win, Path.Combine(folder, "db_open.png"));
            var c = win.EditCanvas;
            win.TestTool(0); win.TestColour(3);
            c.TestPress(new PixelPoint(2, 2)); for (int x = 3; x <= 10; x++) c.TestDrag(new PixelPoint(x, 2)); c.TestRelease(); Settle();
            afterStroke = spr.Indexes.ToArray();
            Log($"database: {spr.Name}, a stroke: pixels (2..10, 2) = {string.Join("", Enumerable.Range(2, 9).Select(x => spr.Indexes[2 * 128 + x]))}, changed {spr.Changed}");
            // (a colour the pixel has not: a fill that changes nothing is no step of Undo)
            int fill = spr.Indexes[9 * 128 + 17] == 5 ? 6 : 5;
            win.TestMode(1); win.TestPart(16, 8); win.TestTool(1); win.TestColour(fill);
            c.TestPress(new PixelPoint(1, 1)); Settle();
            int fives = Enumerable.Range(0, 64).Count(i => spr.Indexes[(8 + i / 8) * 128 + 16 + i % 8] == fill);
            Log($"database: tile at (16, 8) filled from (1, 1): {fives} of its 64 pixels colour {fill}");
            Snap(win, Path.Combine(folder, "db_tile.png"));
            Pump(win.Undo()); Settle();
            Log($"database: undone: the sheet as after the stroke {spr.Indexes.AsSpan().SequenceEqual(afterStroke)}");
            Pump(win.Redo()); Settle();
            Log($"database: done again: colour {fill} back {spr.Indexes[(8 + 1) * 128 + 16 + 1] == fill}");
            // a picture saved, then an 8 x 8 picture brought into the tile at (24, 0)
            win.TestExportPath = Path.Combine(folder, "db_sheet.png");
            Pump(win.Export());
            var cols = win.Colours();
            string tile = Path.Combine(folder, "db_tile_in.png");
            var bmp = new WriteableBitmap(new PixelSize(8, 8), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
            using (var fb = bmp.Lock())
                for (int y = 0; y < 8; y++)
                {
                    var row = new byte[fb.RowBytes];
                    for (int x = 0; x < 8; x++)
                    {
                        uint col = cols[((x + y) & 1) == 0 ? 1 : 7];
                        row[x * 4] = (byte)(col >> 16); row[x * 4 + 1] = (byte)(col >> 8); row[x * 4 + 2] = (byte)col; row[x * 4 + 3] = (byte)(y == 7 ? 0 : 255);
                    }
                    System.Runtime.InteropServices.Marshal.Copy(row, 0, fb.Address + y * fb.RowBytes, fb.RowBytes);
                }
            bmp.Save(tile);
            win.TestPart(24, 0);
            win.TestImportPath = tile;
            string said = null;
            var t = win.Import(); Pump(t); said = t.Result; Settle();
            bool checker = Enumerable.Range(0, 56).All(i => spr.Indexes[(i / 8) * 128 + 24 + i % 8] == (((i % 8 + i / 8) & 1) == 0 ? 1 : 7));
            bool clear = Enumerable.Range(0, 8).All(x => spr.Indexes[7 * 128 + 24 + x] == 0);
            Log($"database: picture saved {File.Exists(win.TestExportPath)}; brought into the tile at (24, 0): \"{said}\" checker {checker}, its transparent row colour 0 {clear}");
            // a sprite sheet of 2 bits a pixel (the HUD's) and a scenery sheet
            hud = SheetOf(win, SheetKind.Sprite, 0x6A);
            win.Open(hud); win.TestMode(0); win.TestTool(0); win.TestColour(2);
            c.TestPress(new PixelPoint(0, 0)); c.TestRelease(); Settle();
            bg = SheetOf(win, SheetKind.Background, 0x20);
            win.Open(bg); win.TestColour(6);
            c.TestPress(new PixelPoint(5, 5)); c.TestRelease(); Settle();
            Log($"database: {hud.Name} ({hud.Bits} bits) pixel (0,0) = {hud.Indexes[0]}; {bg.Name} pixel (5,5) = {bg.Indexes[5 * 128 + 5]}");
            win.Open(spr); Settle();
            Snap(win, Path.Combine(folder, "db_after.png"));
            // the Palettes tab: colour 3 of the main sprites' palette typed red; the palette saved as a picture, its square 5
            // made green, brought back in
            win.ShowTab("Palettes"); win.TestPalette("kPalette_MainSpr"); Settle();
            pal = win.Palette;
            win.TestColourIndex(3); win.TestTypeHex("#FF0000"); Settle();
            Log($"palettes: {pal.Name} colour 3 typed #FF0000: {pal.Colors[3]:X8}, changed {pal.Changed}");
            win.TestPaletteExportPath = Path.Combine(folder, "db_palette.png");
            Pump(win.ExportPalette());
            var (ppx, pw, ph) = DatabaseWindow.ReadPng(win.TestPaletteExportPath);
            int prow = DatabaseWindow.RowLength(pal.Colors.Length);
            var pb = new WriteableBitmap(new PixelSize(pw, ph), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
            using (var fb = pb.Lock())
                for (int y = 0; y < ph; y++)
                {
                    var line = new byte[fb.RowBytes];
                    for (int x = 0; x < pw; x++)
                    {
                        uint pc = (y / 16 * prow + x / 16) == 5 ? 0xFF00FF00u : ppx[y * pw + x];
                        line[x * 4] = (byte)(pc >> 16); line[x * 4 + 1] = (byte)(pc >> 8); line[x * 4 + 2] = (byte)pc; line[x * 4 + 3] = (byte)(pc >> 24);
                    }
                    System.Runtime.InteropServices.Marshal.Copy(line, 0, fb.Address + y * fb.RowBytes, fb.RowBytes);
                }
            string pin = Path.Combine(folder, "db_palette_in.png");
            pb.Save(pin);
            win.TestPaletteImportPath = pin;
            var pt = win.ImportPalette(); Pump(pt); Settle();
            Log($"palettes: picture {pw} x {ph} saved; brought back with square 5 green: \"{pt.Result}\" colour 5 {pal.Colors[5]:X8}, colour 3 still {pal.Colors[3]:X8}");
            Snap(win, Path.Combine(folder, "db_palettes.png"));
            win.ShowTab("Graphics"); Settle();
            Sprites(win, folder, Log, Settle);
            Animations(win, folder, Log, Settle);
            LinkTab(win, folder, Log, Settle);
            SetsTab(win, folder, Log, Settle);
            win.Accept();
        };
        Pump(w.EditDatabase());
        sheets = SheetsOf(w);
        Log($"database: OK, unsaved {w.Unsaved}");
        Log($"journal: {w.JournalCount} steps, sessions open: [{w.OpenSessions}]");

        // 2. Cancel puts a change back
        byte[] kept = spr.Indexes.ToArray();
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle();
            win.Open(spr); win.TestMode(0); win.TestTool(0); win.TestColour(4);
            win.EditCanvas.TestPress(new PixelPoint(100, 20)); win.EditCanvas.TestRelease(); Settle();
            Log($"database: cancel: pixel (100,20) was changed {spr.Indexes[20 * 128 + 100] == 4}");
            win.Close(); Settle();
        };
        Pump(w.EditDatabase()); Settle();
        Log($"database: after Cancel the sheet as kept {spr.Indexes.AsSpan().SequenceEqual(kept)}");
        var palKept = pal.Colors.ToArray();
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle();
            win.ShowTab("Palettes"); win.TestPalette(pal.Name); win.TestColourIndex(7); win.TestTypeHex("#0000FF"); Settle();
            Log($"palettes: cancel: colour 7 was changed {pal.Colors[7] != palKept[7]}");
            win.Close(); Settle();
        };
        Pump(w.EditDatabase()); Settle();
        Log($"palettes: after Cancel the palette as kept {pal.Colors.AsSpan().SequenceEqual(palKept)}");
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle();
            win.ShowTab("Sprites"); Pump(win.TestSprite(0x08)); Settle();
            win.TestNumbers(99, 9); Settle();
            Log($"sprites: cancel: Octorok's health was {win.SpriteShown.Health}");
            win.Close(); Settle();
        };
        Pump(w.EditDatabase()); Settle();
        Log($"sprites: after Cancel Octorok's health {w.SpritesModel.All.First(x => x.Id == 0x08).Health} (kept 12)");
        w.TestDatabaseWindow = null;

        // 3. saved and read back
        var changedSprites = sheets.Sprites.Where(x => x.Changed).ToDictionary(x => x.Index, x => x.Raw.ToArray());
        var linkKept = w.LinkModelShown?.Indexes.ToArray();
        bool saved = w.Save();
        var after = new GameDataFile(assets);
        var sprB = GameDataFile.Unpack(before.Get("kSprGfx"));
        var sprA = GameDataFile.Unpack(after.Get("kSprGfx"));
        var bgB = GameDataFile.Unpack(before.Get("kBgGfx"));
        var bgA = GameDataFile.Unpack(after.Get("kBgGfx"));
        bool othersSame = Enumerable.Range(0, sprA.Count).Where(i => !changedSprites.ContainsKey(i)).All(i => sprA[i].AsSpan().SequenceEqual(sprB[i]))
            && Enumerable.Range(0, bgA.Count).Where(i => i != bg.Index).All(i => bgA[i].AsSpan().SequenceEqual(bgB[i]));
        bool sprOk = Decomp(sprA[spr.Index], spr).AsSpan().SequenceEqual(spr.Raw);
        bool hudOk = Decomp(sprA[hud.Index], hud).AsSpan().SequenceEqual(hud.Raw);
        bool bgOk = Decomp(bgA[bg.Index], bg).AsSpan().SequenceEqual(bg.Raw);
        var pB = before.Get(pal.Name); var pA = after.Get(pal.Name);
        int w3 = pA[6] | pA[7] << 8, w5 = pA[10] | pA[11] << 8;
        bool restSame = Enumerable.Range(0, pA.Length / 2).Where(i => i != 3 && i != 5).All(i => pA[i * 2] == pB[i * 2] && pA[i * 2 + 1] == pB[i * 2 + 1]);
        Log($"palettes: saved: {pal.Name} colour 3 word {w3:X4} (red 001F), colour 5 word {w5:X4} (green 03E0), every other colour's bytes the same {restSame}, the other palettes the same {sheets.Palettes.Where(p => p != pal).All(p => after.Get(p.Name).AsSpan().SequenceEqual(before.Get(p.Name)))}");
        string dbFile = Path.Combine(Path.GetDirectoryName(assets), "zelda3_database.json");
        Log($"sprites: saved: {Path.GetFileName(dbFile)} {(File.Exists(dbFile) ? string.Join(" ", File.ReadAllLines(dbFile).Select(l => l.Trim())) : "missing")}");
        Log($"database: sprite sheets changed {string.Join(", ", changedSprites.Keys.Select(k => $"0x{k:X2}"))}: each read back as the editor's {changedSprites.All(kv => Decomp(sprA[kv.Key], sheets.Sprites[kv.Key]).AsSpan().SequenceEqual(kv.Value))}");
        string pics = Path.Combine(Path.GetDirectoryName(assets), "zelda3_database");
        Log($"animations: saved: pictures {(Directory.Exists(pics) ? string.Join(", ", Directory.GetFiles(pics).Select(f => { var (_, pw, ph) = Triforge.Editor.Controls.Png.Read(f); return $"{Path.GetFileName(f)} {pw}x{ph}"; })) : "none")}");
        if (linkKept != null)
        {
            var lb = Triforge.Editor.Engine.LinkModel.Decode(before.Get("kLinkGraphics")); var la = Triforge.Editor.Engine.LinkModel.Decode(after.Get("kLinkGraphics"));
            int diff = Enumerable.Range(0, la.Length).Count(i => la[i] != lb[i]);
            Log($"link: saved: kLinkGraphics {after.Get("kLinkGraphics").Length} bytes, read back as the editor's {la.AsSpan().SequenceEqual(linkKept)}, {diff} pixels differ from before");
        }
        if (w.SetsModelShown is { } sm)
        {
            var tf = Triforge.Editor.Engine.TablesFile.Read(Path.ChangeExtension(assets, ".tables"));
            bool same = tf.Tables.TryGetValue("kSpriteTilesets", out var tb) && Enumerable.Range(0, 144).All(i => Enumerable.Range(0, 4).All(k => tb[i * 4 + k] == sm.Sets[i][k]));
            Log($"sets: saved: zelda3_assets.tables {(File.Exists(Path.ChangeExtension(assets, ".tables")) ? "written" : "missing")}, language {tf.Language}, code {tf.Code}, its kSpriteTilesets = the editor's {same}");
        }
        Log($"database: saved {saved}; read back: {spr.Name} {sprOk} ({sprA[spr.Index].Length} bytes), {hud.Name} {hudOk} ({sprA[hud.Index].Length} bytes, compressed), {bg.Name} {bgOk} ({bgA[bg.Index].Length} bytes, compressed); the other sheets untouched {othersSame}");
    }

    // a sheet's bytes as the game reads them from the game data: a sprite sheet of 0x600 bytes as it is, else decompressed
    private static byte[] Decomp(byte[] stored, SheetPicture s)
    {
        if (s.Kind == SheetKind.Sprite && s.Index < 103 && stored.Length == 0x600) return stored;
        var dst = new byte[0x2000];
        int n = LoadGfx.Decompress(dst, 0, stored, 0);
        return dst.AsSpan(0, n).ToArray();
    }

    // the Sprites tab: the Octorok's frames drawn again from the sheets = the game's; a pixel drawn, undone, done again;
    // a frame saved as a picture, a pixel of it changed, brought back; its numbers changed
    private static void Sprites(DatabaseWindow win, string folder, Action<string> Log, Action Settle)
    {
        win.ShowTab("Sprites"); Pump(win.TestSprite(0x08)); Settle();
        var frames = win.FramesShown;
        int same = frames.Count(f => win.TestFrameDrawn(f).AsSpan().SequenceEqual(f.Pixels));
        Log($"sprites: {win.SpriteShown.Name}: {frames.Count} pictures, drawn again from the sheets as the game draws them: {same} of {frames.Count}");
        if (frames.Count == 0) return;
        win.TestFrame(0); Settle();
        var f0 = win.Frame;
        (int x, int y, (int Piece, int Sheet, int SheetX, int SheetY) src) pick = default;
        for (int y = 0; y < f0.Height && pick.src.Sheet == 0 && pick.x == 0; y++)
            for (int x = 0; x < f0.Width; x++)
                if ((f0.Pixels[y * f0.Width + x] >> 24) != 0 && f0.Source(x, y) is { } s && s.Sheet >= 0) { pick = (x, y, s); break; }
        var sheet = win.Sheets.Sprites[pick.src.Sheet];
        int before = sheet.Indexes[pick.src.SheetY * 128 + pick.src.SheetX];
        int colour = before == 1 ? 2 : 1;
        // painted in the Pixel Studio (the database's one drawing place), kept with Done
        win.TestStudioFrames(0); Settle();
        var studio = win.StudioShown;
        studio.TestTool(0); studio.TestColour(colour);
        studio.Canvas.TestPress(new PixelPoint(pick.x, pick.y)); studio.Canvas.TestRelease(); Settle();
        Pump(studio.TestFinish(true)); Settle();
        int after = sheet.Indexes[pick.src.SheetY * 128 + pick.src.SheetX];
        bool shows = win.FrameDrawn()[pick.y * f0.Width + pick.x] == f0.PieceColours(pick.src.Piece)[colour];
        Log($"sprites: frame pixel ({pick.x}, {pick.y}) -> {sheet.Name} pixel ({pick.src.SheetX}, {pick.src.SheetY}): {before} -> {after}, the frame shows it {shows}");
        Snap(win, Path.Combine(folder, "db_sprites.png"));
        Pump(win.TestFrameUndo()); Settle();
        Log($"sprites: undone {sheet.Indexes[pick.src.SheetY * 128 + pick.src.SheetX] == before}");
        Pump(win.TestFrameRedo()); Settle();
        Log($"sprites: done again {sheet.Indexes[pick.src.SheetY * 128 + pick.src.SheetX] == colour}");
        // a picture of the frame, its pixel back to the first colour of the piece... brought in
        win.TestFrameExportPath = Path.Combine(folder, "db_frame.png");
        Pump(win.ExportFrame());
        var (px, w, h) = DatabaseWindow.ReadPng(win.TestFrameExportPath);
        px[pick.y * w + pick.x] = f0.PieceColours(pick.src.Piece)[before == 0 ? 3 : before] | 0xFF000000u;
        if (before == 0) px[pick.y * w + pick.x] = 0;
        var bmp = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using (var fb = bmp.Lock())
            for (int y = 0; y < h; y++)
            {
                var line = new byte[fb.RowBytes];
                for (int x = 0; x < w; x++) { uint c = px[y * w + x]; line[x * 4] = (byte)(c >> 16); line[x * 4 + 1] = (byte)(c >> 8); line[x * 4 + 2] = (byte)c; line[x * 4 + 3] = (byte)(c >> 24); }
                System.Runtime.InteropServices.Marshal.Copy(line, 0, fb.Address + y * fb.RowBytes, fb.RowBytes);
            }
        string fin = Path.Combine(folder, "db_frame_in.png");
        bmp.Save(fin);
        win.TestFrameImportPath = fin;
        var t = win.ImportFrame(); Pump(t); Settle();
        Log($"sprites: frame saved as a picture, its pixel put back, brought in: \"{t.Result}\" the sheet pixel {sheet.Indexes[pick.src.SheetY * 128 + pick.src.SheetX]} (was {before}), the frame as the game's {win.FrameDrawn().AsSpan().SequenceEqual(f0.Pixels)}");
        win.TestNumbers(12, 3); Settle();
        Log($"sprites: numbers: health {win.SpriteShown.Health} (game {win.SpriteShown.OriginalHealth}), touch damage {win.SpriteShown.Damage} (game {win.SpriteShown.OriginalDamage})");
    }

    // the Animations tab: the Octorok's own look made from the game's pictures (each placed as the game draws it), a pixel
    // drawn, undone, done again; a picture copied and added to an animation; the pictures saved and brought back; an
    // effect's own look
    private static void Animations(DatabaseWindow win, string folder, Action<string> Log, Action Settle)
    {
        var octo = win.SpritesData.All.First(x => x.Id == 0x08);
        win.ShowTab("Animations"); Pump(win.TestLookOf(octo)); Settle();
        win.MakeLook(); Settle();
        var look = win.LookShown;
        var game = win.LookGame;
        int placed = 0;
        for (int i = 0; i < game.Count; i++)
        {
            var f = game[i]; bool ok = true;
            for (int y = 0; y < f.Height && ok; y++)
                for (int x = 0; x < f.Width && ok; x++)
                    ok = look.Pictures[i][(look.OriginY - f.OriginY + y) * look.FrameWidth + look.OriginX - f.OriginX + x] == f.Pixels[y * f.Width + x];
            if (ok) placed++;
            else
            {
                int diff = 0, fx = -1, fy = -1; uint pa = 0, pb = 0;
                for (int y = 0; y < f.Height; y++)
                    for (int x = 0; x < f.Width; x++)
                    {
                        uint a = look.Pictures[i][(look.OriginY - f.OriginY + y) * look.FrameWidth + look.OriginX - f.OriginX + x], b = f.Pixels[y * f.Width + x];
                        if (a != b) { diff++; if (fx < 0) { fx = x; fy = y; pa = a; pb = b; } }
                    }
                Log($"animations: picture {i} ({f.Label}, {f.Width}x{f.Height} at {f.OriginX},{f.OriginY}): {diff} pixels differ, first ({fx}, {fy}) {pa:X8} vs the game's {pb:X8}");
            }
        }
        Log($"animations: {octo.Name}'s own look: {look.Pictures.Count} pictures {look.FrameWidth}x{look.FrameHeight}, its place ({look.OriginX}, {look.OriginY}), each as the game draws it {placed} of {game.Count}; {look.Animations.Count} animations, {look.Shows.Count} of the game's pictures shown as them");
        win.TestLookPicture(0); win.TestLookTool(0); win.TestLookColour(0xFF0000FFu);
        win.LookCanvas.TestPress(new PixelPoint(1, 1)); win.LookCanvas.TestRelease(); Settle();
        bool drawn = look.Pictures[0][1 * look.FrameWidth + 1] == 0xFF0000FFu;
        Pump(win.TestLookUndo()); Settle();
        var undone = win.LookShown;
        Log($"animations: a pixel drawn red {drawn}; undone {undone.Pictures[0][1 * undone.FrameWidth + 1] != 0xFF0000FFu}");
        win.LookCanvas.TestPress(new PixelPoint(1, 1)); win.LookCanvas.TestRelease(); Settle();
        look = win.LookShown;
        win.TestAnimation(0); win.TestLookPicture(1); win.TestAddStep(); Settle();
        Log($"animations: \"{look.Animations[0].Name}\" now pictures {string.Join(",", look.Animations[0].Frames)}, times {string.Join(",", look.Animations[0].Times)}");
        Snap(win, Path.Combine(folder, "db_animations.png"));
        win.TestLookExportPath = Path.Combine(folder, "db_look.png");
        Pump(win.ExportLook());
        int before = look.Pictures.Count;
        win.TestLookImportPath = win.TestLookExportPath;
        var t = win.ImportLookPictures(); Pump(t); Settle();
        Log($"animations: pictures saved and brought back: \"{t.Result}\" {before} -> {win.LookShown.Pictures.Count}, the copies the same {Enumerable.Range(0, before).All(i => win.LookShown.Pictures[i].AsSpan().SequenceEqual(win.LookShown.Pictures[before + i]))}");
        var arrow = win.SpritesData.Effects.First(e => e.Id == 0x09);
        Pump(win.TestLookOf(arrow)); Settle();
        win.MakeLook(); Settle();
        Log($"animations: effect {arrow.Name}: its own look {win.LookShown.Pictures.Count} picture, always \"{win.LookShown.Otherwise}\"");
        Pump(win.TestLookOf(octo)); Settle();
    }

    // the Link tab: his poses captured and drawn again from his sheet as the game draws them; a pixel of the sheet and one of
    // a pose drawn and undone; the sheet saved as a picture and brought back; a .zspr saved and brought back; the gloves; a
    // pixel kept for the save
    private static void LinkTab(DatabaseWindow win, string folder, Action<string> Log, Action Settle)
    {
        win.ShowTab("Link"); Settle();
        Pump(win.LoadPoses()); Settle();
        var link = win.LinkData;
        var poses = link.Poses ?? new();
        int frames = poses.Sum(p => p.Frames.Count), same = 0;
        foreach (var p in poses)
            foreach (var f in p.Frames)
                if (f.Draw(link.Indexes, pal => Enumerable.Range(0, 16).Select(i => i == 0 ? 0u : Triforge.Editor.Engine.GameSheets.FromSnes(f.Colours[pal * 16 + i])).ToArray()).AsSpan().SequenceEqual(f.Pixels)) same++;
        Log($"link: {poses.Count} poses ({string.Join(", ", poses.Select(p => $"{p.Name} {p.Frames.Count}"))}); {frames} pictures, drawn again from his sheet as the game draws them: {same} of {frames}; {Triforge.Editor.Engine.GameEngine.LastInfo}");
        // a pixel of the sheet
        win.TestLinkPose(0); Settle();
        win.TestLinkPart(0, 0, 8); win.TestLinkTool(0); win.TestLinkColour(5);
        byte was = link.Indexes[1 * 128 + 1];
        win.LinkCanvas.TestPress(new PixelPoint(1, 1)); win.LinkCanvas.TestRelease(); Settle();
        bool sheetDrawn = link.Indexes[1 * 128 + 1] == 5;
        Pump(win.TestLinkUndo()); Settle();
        Log($"link: sheet pixel (1, 1) {was} -> 5 {sheetDrawn}, undone {link.Indexes[1 * 128 + 1] == was}");
        // a pixel of a pose
        if (poses.Count > 0)
        {
            win.TestLinkPose(1); Settle();
            var f = win.LinkFrameShown;
            (int x, int y, int sx, int sy) at = (-1, -1, -1, -1);
            for (int y = 0; y < f.Height && at.x < 0; y++)
                for (int x = 0; x < f.Width; x++)
                    if ((f.Pixels[y * f.Width + x] >> 24) != 0 && f.Source(x, y) is { SheetX: >= 0 } s) { at = (x, y, s.SheetX, s.SheetY); break; }
            if (at.x >= 0)
            {
                byte before = link.Indexes[at.sy * 128 + at.sx];
                win.TestLinkColour(before == 2 ? 3 : 2);
                win.LinkCanvas.TestPress(new PixelPoint(at.x, at.y)); win.LinkCanvas.TestRelease(); Settle();
                Log($"link: {poses[0].Name}: picture pixel ({at.x}, {at.y}) -> sheet ({at.sx}, {at.sy}): {before} -> {link.Indexes[at.sy * 128 + at.sx]}");
                Snap(win, Path.Combine(folder, "db_link.png"));
                Pump(win.TestLinkUndo()); Settle();
                Log($"link: undone {link.Indexes[at.sy * 128 + at.sx] == before}");
            }
        }
        // the sheet as a picture, brought back
        win.TestLinkPose(0); Settle();
        var keep = link.Indexes.ToArray();
        win.TestLinkExportPath = Path.Combine(folder, "db_link_sheet.png");
        Pump(win.LkExport());
        win.TestLinkImportPath = win.TestLinkExportPath;
        var t = win.LkImport(); Pump(t); Settle();
        Log($"link: sheet saved as a picture and brought back: \"{t.Result}\" the same {link.Indexes.AsSpan().SequenceEqual(keep)}");
        // a .zspr saved, the sheet changed, the .zspr brought back
        win.TestZsprSavePath = Path.Combine(folder, "db_link.zspr");
        Pump(win.LkSaveZspr());
        link.Indexes[0] = (byte)(link.Indexes[0] == 1 ? 2 : 1);
        win.TestZsprPath = win.TestZsprSavePath;
        var z = win.LkImportZspr(); Pump(z); Settle();
        Log($"link: .zspr saved ({new FileInfo(win.TestZsprSavePath).Length} bytes) and brought back: \"{z.Result}\" the sheet as before {link.Indexes.AsSpan().SequenceEqual(keep)}");
        // a pixel kept (saved later)
        win.TestLinkPart(0, 0, 8); win.TestLinkTool(0); win.TestLinkColour(3);
        win.LinkCanvas.TestPress(new PixelPoint(2, 2)); win.LinkCanvas.TestRelease(); Settle();
        Log($"link: sheet pixel (2, 2) kept as 3 {link.Indexes[2 * 128 + 2] == 3}");
    }

    // the Graphics sets tab: the places loading each set; the Octorok's needs; an unused set given them
    private static void SetsTab(DatabaseWindow win, string folder, Action<string> Log, Action Settle)
    {
        win.ShowTab("Graphics sets"); Settle();
        var sets = win.SetsData;
        int used = Enumerable.Range(0, 144).Count(i => sets.UsedBy[i].Count > 0);
        Log($"sets: {used} of 144 sets loaded by a place; set 0x0B: sheets {string.Join(",", sets.Sets[0x0B].Select(x => $"0x{x:X2}"))}, loaded by {sets.UsedBy[0x0B].Count} places ({string.Join("; ", sets.UsedBy[0x0B].Take(3))}...)");
        var octo = win.SpritesData.All.First(x => x.Id == 0x08);
        Pump(win.SetSprite(octo)); Settle();
        Log($"sets: {octo.Name} needs {string.Join(", ", win.Needs.Select(n => $"slot {n.Slot + 1} = 0x{n.Sheet:X2}"))}");
        int free = Enumerable.Range(64, 80).First(i => sets.UsedBy[i].Count == 0);
        win.TestSet(free); Settle();
        var before = sets.Sets[free].ToArray();
        Pump(win.GiveNeeds()); Settle();
        Log($"sets: unused set 0x{free:X2} {string.Join(",", before.Select(x => $"0x{x:X2}"))} given them: {string.Join(",", sets.Sets[free].Select(x => $"0x{x:X2}"))}, has all {win.Needs.All(n => sets.Sets[free][n.Slot] == n.Sheet)}");
        Snap(win, Path.Combine(folder, "db_sets.png"));
    }

    private static SheetPicture SheetOf(DatabaseWindow win, SheetKind kind, int index) =>
        (SheetsOf(win)).Sprites.Concat(SheetsOf(win).Scenery).First(s => s.Kind == kind && s.Index == index);

    private static GameSheets SheetsOf(DatabaseWindow win) => win.Sheets;
    private static GameSheets SheetsOf(MainWindow w) => w.Sheets;
}
