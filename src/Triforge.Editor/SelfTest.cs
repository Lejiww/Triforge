using System.Diagnostics;
using Avalonia;
using Avalonia.VisualTree;
using Triforge.ZeldaGame;
using Triforge.Api;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// The editor's own test, off screen (nothing shown, nothing heard): the editor's window made with the game data given,
/// maps opened one after the other, for each a picture of the whole window (win_*.png) and of the map alone as the game
/// drew it (map_*.png), and selftest.txt: the tree (how many maps in each folder), each map's size and time to draw.
/// <c>--maps a:2c,r:104,f:1</c>: which maps (a: area, r: room, f: custom field; hexadecimal), else a few of each kind.
/// Always: the editor's reading of every overworld area compared with the game's own (the engine's map of the data it
/// loaded). <c>--paint</c>: on a copy of the game data (roms/TEST/ in the folder, as the launcher keeps one), Link's
/// House's area painted with the pencil, a rectangle and a fill, undone and done again, saved and read back from the
/// file, then saved as a new game data (paint_*.png; the saved file's path in the log, to open it again).
/// </summary>
internal static partial class SelfTest
{
    private const string kOneField = "{ \"Version\": 1, \"Kind\": \"KIND\", \"Name\": \"My game\", \"Maps\": [ { \"Id\": 1, \"Name\": \"Field\", \"Folder\": 0, \"Width\": 30, \"Height\": 30, \"Look\": 44 } ], \"Start\": { \"Map\": 1, \"X\": 15, \"Y\": 15 }, \"NextMapId\": 2, \"NextFolderId\": 1 }";

    public static int Run(string folder, string assets, string maps, bool paint, bool events = false, bool editEvents = false, bool props = false, bool lists = false, bool rooms = false, bool eventWindows = false, bool texts = false)
    {
        Directory.CreateDirectory(folder);
        MainWindow.SelfTesting = true;
        string logPath = Path.Combine(folder, "selftest.txt");
        File.WriteAllText(logPath, "");
        void Log(string s) { File.AppendAllText(logPath, s + "\n"); }
        try
        {
            AppBuilder.Configure<App>().UseSkia().WithInterFont()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithoutStarting();
            EditorLook.Choose(LaunchArgs.Get("TF_LOOK") ?? "classic", false);
            if (assets == null || !File.Exists(assets))
                assets = OwnData();
            if (assets == null) { Log("ERROR no game data (--assets)"); return 1; }
            {
                // a copy of the game data, as the launcher keeps one (its folder, its rom.json)
                string dir = Path.Combine(folder, "roms", "TEST");
                Directory.CreateDirectory(dir);
                File.Copy(assets, Path.Combine(dir, "zelda3_assets.dat"), true);
                string tables = Path.Combine(Path.GetDirectoryName(assets), "zelda3_assets.tables");
                if (File.Exists(tables)) File.Copy(tables, Path.Combine(dir, "zelda3_assets.tables"), true);
                File.WriteAllText(Path.Combine(dir, "rom.json"), "{ \"sha1\": \"TEST\", \"name\": \"Test data\", \"label\": \"USA\", \"language\": \"us\", \"builder\": 20 }");
                assets = Path.Combine(dir, "zelda3_assets.dat");
                // (--tools9: a second language, its dialogue a copy of the first's, to edit and write apart)
                if (Environment.GetCommandLineArgs().Contains("--tools9")) TwoLanguages(assets);
                // (--projects: an empty project, as the launcher's New project makes it)
                // (--phase7: the data made from another, a ROM's - roms/ROOT -, as a project of the launcher's is)
                if (Environment.GetCommandLineArgs().Contains("--phase7") || Environment.GetCommandLineArgs().Contains("--blend") || Environment.GetCommandLineArgs().Contains("--surfaceblends") || Environment.GetCommandLineArgs().Contains("--biomematerials"))
                {
                    string rootDir = Path.Combine(folder, "roms", "ROOT");
                    Directory.CreateDirectory(rootDir);
                    File.Copy(assets, Path.Combine(rootDir, "zelda3_assets.dat"), true);
                    if (File.Exists(Path.Combine(dir, "zelda3_assets.tables"))) File.Copy(Path.Combine(dir, "zelda3_assets.tables"), Path.Combine(rootDir, "zelda3_assets.tables"), true);
                    File.WriteAllText(Path.Combine(rootDir, "rom.json"), "{ \"sha1\": \"ROOT\", \"name\": \"A Link to the Past (USA)\", \"label\": \"USA\", \"language\": \"us\", \"builder\": 20 }");
                    File.WriteAllText(Path.Combine(dir, "rom.json"), "{ \"sha1\": \"TEST\", \"name\": \"My game\", \"label\": \"USA\", \"language\": \"us\", \"builder\": 20, \"edited\": true, \"base\": \"ROOT\" }");
                }
                if (Environment.GetCommandLineArgs().Contains("--biomematerials") || Environment.GetCommandLineArgs().Contains("--surfaceblends") || Environment.GetCommandLineArgs().Contains("--projects") || Environment.GetCommandLineArgs().Contains("--phase6") || Environment.GetCommandLineArgs().Contains("--phase7") || Environment.GetCommandLineArgs().Contains("--example8") || Environment.GetCommandLineArgs().Contains("--brushfield") || Environment.GetCommandLineArgs().Contains("--storyblank") || Environment.GetCommandLineArgs().Contains("--numberedlayers") || Environment.GetCommandLineArgs().Contains("--ocean") || Environment.GetCommandLineArgs().Contains("--moretilesets"))
                    File.WriteAllText(Path.Combine(dir, Modding.WorldBook.FileName), kOneField.Replace("KIND", "Empty"));
                if (Environment.GetCommandLineArgs().Contains("--tilesfrom") || Environment.GetCommandLineArgs().Contains("--tiletools") || Environment.GetCommandLineArgs().Contains("--findtool") || Environment.GetCommandLineArgs().Contains("--secrets"))   // (beside the game's maps)
                    File.WriteAllText(Path.Combine(dir, Modding.WorldBook.FileName), kOneField.Replace("KIND", "Game"));
                if (Environment.GetCommandLineArgs().Any(a => a is "--learning-gallery-blank" or "--arrange" or "--corrections" or "--campaignstudio" or "--eventworkflow" or "--eventdraft" or "--inventorydungeon-blank" or "--placementtools-blank" or "--itemeffects-blank" or "--roompaint-blank" or "--roomfinish-blank"))
                    File.WriteAllText(Path.Combine(dir, Modding.WorldBook.FileName), kOneField.Replace("KIND", "Empty"));
            }
            if (Environment.GetCommandLineArgs().Contains("--layers"))
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(assets), Modding.WorldBook.FileName), LayersWorld(Path.GetDirectoryName(assets)));
            if (Environment.GetCommandLineArgs().Contains("--creator-feedback"))
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(assets), Modding.WorldBook.FileName), kOneField.Replace("KIND", "Game"));
            Log("data: " + assets);
            var sw = Stopwatch.StartNew();
            var w = new MainWindow(new GameDataChoice("A Link to the Past", "", assets)) { Width = 1400, Height = 860 };
            w.Show();
            Pump(w.Ready);
            if (Environment.GetCommandLineArgs().Any(a=>a is "--learning-gallery" or "--learning-gallery-blank")) { LearningLabTest(w,folder,Log);w.Close();return 0; }
            if (Environment.GetCommandLineArgs().Contains("--findtool")) { FindToolTest(w, folder, Log); w.Close(); return 0; }
            if (Environment.GetCommandLineArgs().Contains("--tiletools")) { TileToolsTest(w, folder, Log); w.Close(); return 0; }
            if (Environment.GetCommandLineArgs().Contains("--moretilesets")) { MoreTilesetsTest(w, folder, assets, Log); w.Close(); return 0; }
            if (Environment.GetCommandLineArgs().Contains("--compact-stamp")) { CompactStampTest(w,folder,Log); w.Close(); return 0; }
            if (Environment.GetCommandLineArgs().Contains("--docks")) { DocksTest(w,folder,Log); w.Close(); return 0; }
            if (Environment.GetCommandLineArgs().Contains("--stamp-scratch")) { StampScratchTest(w,folder,Log); w.Close(); return 0; }
            if (Environment.GetCommandLineArgs().Contains("--clipboard"))
            {
                ClipboardTests(w, folder, assets, Log);
                w.Close();
                return 0;
            }
            if (Environment.GetCommandLineArgs().Contains("--pagescroll")) { PageScroll(w, folder, Log); w.Close(); return 0; }
            if (Environment.GetCommandLineArgs().Contains("--full-neighbors")) { FullNeighborTest(w,folder,assets,Log); w.Close(); return 0; }
            Log($"game up in {sw.ElapsedMilliseconds} ms");
            foreach (var root in w.Maps[0].Children)
            {
                int n = Count(root);
                Log($"tree: {root.Name}: {root.Children.Count} entries, {n} maps");
                foreach (var c in root.Children.Take(4)) Log($"   {c.Name}" + (c.Children.Count > 0 ? $" ({string.Join(", ", c.Children.Take(6).Select(x => x.Name))})" : ""));
            }
            Snap(w, Path.Combine(folder, "win_start.png"));
            if(Environment.GetCommandLineArgs().Contains("--interior-navigation"))
            {
                InteriorNavigationTest(w,folder,Log);w.Close();return 0;
            }
            if (Environment.GetCommandLineArgs().Contains("--creator-feedback"))
            {
                CreatorFeedbackTest(w, folder, assets, Log);
                w.Close(); return 0;
            }
            if(Environment.GetCommandLineArgs().Contains("--stamp-event-object"))
            {
                StampEventObjectTest(w,folder,Log);
                w.Close(); return 0;
            }
            if (Environment.GetCommandLineArgs().Contains("--ownworlds"))
            {
                OwnWorldsTest(w, folder, assets, Log);
                w.Close(); return 0;
            }
            if(Environment.GetCommandLineArgs().Contains("--overview-direct"))
            {
                OverviewDirectTest(w,folder,assets,Log);
                w.Close(); return 0;
            }
            if(Environment.GetCommandLineArgs().Contains("--world-field-cache"))
            {
                WorldFieldCacheTest(w,Log);
                w.Close();
                return 0;
            }
            if(Environment.GetCommandLineArgs().Contains("--overview-native"))
            {
                Pump(w.Open(w.Maps[0].Children[0].Children.First(m=>m.Kind==MapKind.Area)));
                w.OverviewTab.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
                var overview=w._overview;
                for(int world=0;world<2;world++)
                {
                    overview.Picker.SelectedIndex=world;
                    Pump(overview.Pending);Pump(Task.Delay(120));
                    var sheets=overview.View.World.Maps;
                    Snap(w,Path.Combine(folder,"native-"+world+".png"));
                    Log(overview.View.World.Name+" rendered "+sheets.Count(m=>m.Image!=null)+" / "+sheets.Count);
                    foreach(var m in sheets.Where(m=>m.Image==null))Log(m.Title+" "+string.Join(" ",m.Warnings));
                    if(sheets.Any(m=>m.Image==null) || sheets.Sum(m=>m.Box.Width*m.Box.Height)!=256*256)throw new Exception("Missing native artwork");
                }
                w.ShowEditor();
            }

            // the editor's reading of the overworld = the game's (the engine's, of the file it loaded)
            {
                var file = new GameDataFile(assets);
                var own = new OverworldMaps(file);
                var t = GameEngine.Run(() =>
                {
                    int bad = 0, areas = 0;
                    foreach (int a in Enumerable.Range(0, 0x80).Concat(MapCatalog.SpecialAreas))
                    {
                        areas++;
                        var g = GameEngine.AreaMap(a);
                        var e = own.Tiles(a, MapCatalog.IsLarge(a));
                        if (g.GetLength(0) != e.GetLength(0)) { bad++; continue; }
                        for (int y = 0; y < g.GetLength(0); y++)
                            for (int x = 0; x < g.GetLength(1); x++)
                                if (g[y, x] != e[y, x]) { bad++; y = 999; break; }
                    }
                    return $"{areas} areas, {bad} different";
                });
                Pump(t);
                Log("maps read as the game reads them: " + t.Result);
                // written back unchanged: the same bytes
                own.WriteTo(file);
                Log("written back unchanged: " + (file.Bytes().AsSpan().SequenceEqual(File.ReadAllBytes(assets)) ? "same bytes" : "DIFFERENT"));
            }
            // the areas asked, as the game itself decodes them in its memory when Link is there
            foreach (var (kind, id) in (maps ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => (s[0], Convert.ToInt32(s[2..], 16))).Where(m => m.Item1 == 'a'))
            {
                var own = new OverworldMaps(new GameDataFile(assets)).Tiles(id, MapCatalog.IsLarge(id));
                var t = GameEngine.MapInTheGame(id);
                Pump(t);
                int diff = 0;
                if (t.Result != null)
                    for (int y = 0; y < own.GetLength(0); y++)
                        for (int x = 0; x < own.GetLength(1); x++)
                            if (t.Result[y, x] != own[y, x]) diff++;
                Log($"area {id:x2} in the game's memory: " + (t.Result == null ? "not reached" : diff == 0 ? "the same tiles as the file" : $"{diff} tiles DIFFERENT"));
            }
            if (Environment.GetCommandLineArgs().Contains("--chambers"))
            {
                if(!Environment.GetCommandLineArgs().Contains("--brushfield"))throw new InvalidOperationException("Use --brushfield for chambers.");
                ChamberTest(w,folder,assets,Log);
            }
            else if (Environment.GetCommandLineArgs().Contains("--keys"))
            {
                if(!Environment.GetCommandLineArgs().Contains("--brushfield"))throw new InvalidOperationException("Use --brushfield for keys.");
                KeyTest(w,folder,assets,Log);
            }
            else if (Environment.GetCommandLineArgs().Contains("--cavegrowth"))
            {
                if(!Environment.GetCommandLineArgs().Contains("--brushfield"))throw new InvalidOperationException("Run --cavegrowth with --brushfield on a test copy.");
                GrowthTest(w,folder,assets,Log);
            }
            else if (Environment.GetCommandLineArgs().Contains("--caves"))
            {
                if (!Environment.GetCommandLineArgs().Contains("--brushfield")) throw new InvalidOperationException("Use --brushfield for cave tests.");
                CaveTest(w, folder, assets, Log);
            }
            else if (Environment.GetCommandLineArgs().Contains("--drawdungeon"))
            {
                if(!Environment.GetCommandLineArgs().Contains("--brushfield") &&
                    !(Environment.GetCommandLineArgs().Contains("--brushes") && Environment.GetCommandLineArgs().Contains("--connections")))
                    throw new InvalidOperationException("Run --drawdungeon with --brushfield on a test copy.");
                if(Environment.GetCommandLineArgs().Contains("--connections"))DungeonConnectionTest(w,folder,assets,Log);
                else DrawDungeonTest(w,folder,assets,Log);
            }
            else if (Environment.GetCommandLineArgs().Contains("--brushes") || Environment.GetCommandLineArgs().Contains("--brushfield")) BrushTest(w, folder, assets, Log);
            if (paint) Paint(w, folder, Log);
            if (events) Events(w, folder, Log);
            // the overworld's events: the editor's reading = the game's, for every area and the world's three steps
            {
                var model = new OverworldPlaces(new GameDataFile(assets));
                var t = GameEngine.Run(() => CompareEvents(model));
                Pump(t);
                Log("overworld events read as the game reads them: " + t.Result);
                // every list written again (as changed): the same events read back
                var file = new GameDataFile(assets);
                var all = new OverworldPlaces(file);
                foreach (int a in Enumerable.Range(0, 0x80).Concat(MapCatalog.SpecialAreas))
                {
                    if (a < 0x90) for (int st = 0; st < 3; st++) all.SetSprites(a, st, all.Sprites(a, st).ToList());
                    if (a < 0x80) all.SetSecrets(a, all.Secrets(a).ToList());
                    all.SetDoors(false, a, all.Entrances.Where(d => d.Area == a).ToList());
                    all.SetDoors(true, a, all.Holes.Where(d => d.Area == a).ToList());
                }
                all.WriteTo(file);
                var again = new OverworldPlaces(file);
                Pump(t = GameEngine.Run(() => CompareModels(model, again)));
                Log("all written again and read back: " + t.Result);
            }
            // the rooms' events: the editor's reading = the game's; all written again: the same
            {
                var model = new RoomEvents(new GameDataFile(assets));
                var t = GameEngine.Run(() => CompareRooms(model, null));
                Pump(t);
                Log("room events read as the game reads them: " + t.Result);
                var file = new GameDataFile(assets);
                var all = new RoomEvents(file);
                for (int r = 0; r < MapCatalog.RoomCount; r++)
                {
                    all.SetSprites(r, all.Sprites(r).ToList());
                    all.SetSecrets(r, all.Secrets(r).ToList());
                    all.SetChests(r, all.ChestsOf(r));
                }
                all.WriteTo(file);
                var again = new RoomEvents(file);
                Pump(t = GameEngine.Run(() => CompareRooms(model, again)));
                Log("room events all written again and read back: " + t.Result);
            }
            if (editEvents) EditEvents(w, folder, Log);
            if (editEvents) EditRoomEvents(w, folder, Log);
            // the maps' properties: the editor's = the game's (the tables and every room's header)
            {
                var model = new MapProperties(new GameDataFile(assets));
                var t = GameEngine.Run(() =>
                {
                    int bad = 0;
                    foreach (var (name, idx) in new[] { ("kOwMusicSets", Assets.kOwMusicSets_idx), ("kOwMusicSets2", Assets.kOwMusicSets2_idx),
                        ("kOverworldAuxTileThemeIndexes", Assets.kOverworldAuxTileThemeIndexes_idx), ("kOverworldBgPalettes", Assets.kOverworldBgPalettes_idx),
                        ("kOverworldSpriteGfx", Assets.kOverworldSpriteGfx_idx), ("kOverworldSpritePalettes", Assets.kOverworldSpritePalettes_idx) })
                        for (int i = 0; i < Math.Min(Assets.GetAssetSize(idx), model.Size(name)); i++)   // (the editor's engine adds an entrance of its own to show rooms)
                            if (model.Get(name, i) != Assets.GetAssetU8(idx, i)) bad++;
                    for (int r = 0; r < MapCatalog.RoomCount; r++)
                        if (!model.Header(r).AsSpan().SequenceEqual(Triforge.Api.Game.World.Rooms[r].Original.Header)) bad++;
                    return bad == 0 ? "the same" : $"{bad} DIFFERENT";
                });
                Pump(t);
                Log("map properties read as the game reads them: " + t.Result);
            }
            if (props) Properties(w, folder, Log);
            RoomsRead(assets, Log);
            if (rooms) Rooms(w, folder, Log);
            if (eventWindows) EventWindows(w, folder, Log);
            if (texts) Texts(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--dumptexts")) DumpTexts(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--walk")) Walk(Log);
            if (Environment.GetCommandLineArgs().Contains("--arrange")) ArrangeTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--scripts")) Scripts(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--demo")) Demo(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--database")) Database(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--dumpsprites")) DumpSprites(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--ui")) UiStates(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--safety")) Safety(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--journal")) JournalTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--mouse")) MouseTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--surfaceblends")) SurfaceBlendTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--biomematerials")) BiomeMaterialTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--tilesfrom")) TilesFromTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--secrets")) SecretsTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--terrainbrush")) TerrainBrushTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--terrainbrushdemo")) TerrainBrushDemo(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--eventbugs")) EventBugs(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--events6")) Events6(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--mockrooms")) MockRooms(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--mockdoors")) MockDoors(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--rooms3")) Rooms3(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--rooms3b")) Rooms3B(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--rooms3c")) Rooms3C(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--rooms3d")) Rooms3D(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--dungeon3d")) Dungeon3D(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--links5")) Links5(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--mockow")) MockOw(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--mockrm")) MockRm(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--rm")) Rm(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--ow4")) Ow4(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--ow4play")) Ow4Play(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--dbui")) DbUi(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--dbtime")) DbTime(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--imported-hurt-art")) ImportedHurtArtTest(folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--story-follower-art")) StoryFollowerArtTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--npcpair")) StoryArtTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--db7")) Db7(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--db7b")) Db7B(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--db7c")) Db7C(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--storystudio")) StoryStudioTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--storyblank")) StoryBlankTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--enemystudio")) EnemyStudioTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--spritesheet")) SpriteSheetTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--editorguide")) EditorGuideTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--enemyactions")) EnemyActionsTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--enemyplans")) EnemyAttackPlansTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--attackparity")) AttackParityTest(folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--plannershots")) PlannerShotsTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--attackplanner")) AttackPlannerTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--enemywalking")) EnemyWalkingTest(folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--quickmaterial")) QuickNativeMaterialTest(w,folder,Log);
            if (Environment.GetCommandLineArgs().Contains("--enemycombatlibrary")) EnemyCombatLibraryTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--enemyintegration")) EnemyIntegrationTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--spritepreviews")) SpritePreviewsTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--dungeonart")) DungeonArtTest(assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--mapspriteart")) MapSpriteArtTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--actorcues")) ActorCuesTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Any(a => a is "--inventorydungeon" or "--inventorydungeon-blank")) InventoryDungeonTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Any(a => a is "--itemeffects" or "--itemeffects-blank")) ElementalItemsTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--db7d")) Db7D(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--db7e")) Db7E(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--db7f")) Db7F(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--tools9")) Tools9(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--finish10")) Finish10(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--uisize")) UiSizes(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--menus")) Menus(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--sheetnames")) SheetNames(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--fix11")) Fix11(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--bosses")) Bosses(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--projects")) Projects(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--story")) Story(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--scenes")) Scenes(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--commands5")) Commands5(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--phase6")) Phase6(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--phase7")) Phase7(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--example8")) Example8(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--layers")) Layers(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--layersgame")) LayersGame(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Contains("--numberedlayers")) NumberedLayersTest(w,folder,assets,Log);
            if (Environment.GetCommandLineArgs().Contains("--ocean")) OceanTest(w,folder,Log);
            if (Environment.GetCommandLineArgs().Contains("--layersgamecheck")) LayersGameCheck(w, folder, Log);
            if (lists) Lists(w, folder, Log);
            if (Environment.GetCommandLineArgs().Any(a => a is "--campaignstudio" or "--campaign-native"))
                CampaignTest(w, folder, assets, Log);
            if (Environment.GetCommandLineArgs().Any(a => a is "--eventworkflow" or "--eventworkflow-native"))
                EventWorkflowTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Any(a => a is "--eventdraft" or "--eventdraft-native"))
                EventDraftTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--hill-edges") && !Environment.GetCommandLineArgs().Contains("--brushfield"))
                HillEdgesTest(w, folder, assets, Log);

            var list = maps != null
                ? maps.Split(',').Select(s => (Kind: s[0] switch { 'a' => MapKind.Area, 'f' => MapKind.Field, _ => MapKind.Room }, Id: Convert.ToInt32(s[2..], 16))).ToList()
                : new List<(MapKind Kind, int Id)> { (MapKind.Area, 0x2c), (MapKind.Area, 0x18), (MapKind.Area, 0x00), (MapKind.Area, 0x5b), (MapKind.Area, 0x80), (MapKind.Area, 0x81), (MapKind.Room, 0xc9), (MapKind.Room, 0x104), (MapKind.Room, 0x12), (MapKind.Room, 0x07) };
            foreach (var (kind, id) in list)
            {
                var node = Find(w.Maps, kind, id) ?? new MapNode { Name = $"{kind} {id:X}", Kind = kind, Id = id };
                sw.Restart();
                w.Select(node);
                var t = w.Open(node);
                Pump(t);
                string tag = $"{(kind == MapKind.Area ? "a" : kind == MapKind.Field ? "f" : "r")}{id:x}";
                Log($"{tag} {node.Path}: {sw.ElapsedMilliseconds} ms; {GameEngine.LastInfo} {GameEngine.LastError}");
                Snap(w, Path.Combine(folder, $"win_{tag}.png"));
                var mp = kind == MapKind.Field ? Task.FromResult(w.OpenPicture) : kind == MapKind.Area ? GameEngine.Area(id) : GameEngine.Room(id);
                Pump(mp);
                Log($"   {mp.Result.Picture.Width}x{mp.Result.Picture.Height}, by the game: {mp.Result.ByTheGame}, palette {mp.Result.PaletteTiles.Count}");
                SavePng(Bitmaps.From(mp.Result.Picture), Path.Combine(folder, $"map_{tag}.png"));
            }
            w.SetZoom(1);
            w.SetGrid(true);
            Pump(Task.Delay(50));
            Snap(w, Path.Combine(folder, "win_zoom1_grid.png"));
            if (Environment.GetCommandLineArgs().Contains("--map-ux")) MapUxTest(w,folder,Log);
            if (Environment.GetCommandLineArgs().Contains("--eventroutes")) EventRouteEditorTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--eventtransfers")) EventTransferEditorTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--corrections")) CorrectionsTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Any(a => a is "--placementtools" or "--placementtools-blank")) PlacementToolsTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Any(a => a is "--roompaint" or "--roompaint-blank")) RoomPaintTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--nativecarve")) RoomPaintTest(w, folder, Log, originals:true);
            if (Environment.GetCommandLineArgs().Any(a=>a is "--roomfinish" or "--roomfinish-blank")) RoomPaintTest(w,folder,Log,finish:true);
            if (Environment.GetCommandLineArgs().Contains("--decorationart")) DecorationArtTest(w, folder, Log);
            if (Environment.GetCommandLineArgs().Contains("--eventmusic")) EventMusicTest(w, folder, Log);
            Log("OK");
            return 0;
        }
        catch (Exception e)
        {
            Log("ERROR " + e);
            return 1;
        }
    }

    private static void SavePng(Avalonia.Media.Imaging.Bitmap b, string path)
    {
        using var f = File.Create(path);
        b.Save(f, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    }

    private static string Key(MapEvent e) => $"{e.Kind} {e.X},{e.Y} {e.Title}";

    private static string CompareEvents(OverworldPlaces model)
    {
        int areas = 0, bad = 0;
        foreach (int a in Enumerable.Range(0, 0x80).Concat(MapCatalog.SpecialAreas))
            for (int st = 0; st < 3; st++)
            {
                areas++;
                var mine = Engine.Events.OfArea(a, MapCatalog.Title, model, st).Select(Key).OrderBy(x => x).ToList();
                var game = Engine.Events.OfAreaInTheGame(a, MapCatalog.Title, st).Select(Key).OrderBy(x => x).ToList();
                if (!mine.SequenceEqual(game)) bad++;
            }
        return $"{areas} area steps, {bad} different";
    }

    private static string CompareModels(OverworldPlaces a, OverworldPlaces b)
    {
        int bad = 0;
        foreach (int area in Enumerable.Range(0, 0x80).Concat(MapCatalog.SpecialAreas))
            for (int st = 0; st < 3; st++)
            {
                var x = Engine.Events.OfArea(area, MapCatalog.Title, a, st).Select(Key).OrderBy(k => k);
                var y = Engine.Events.OfArea(area, MapCatalog.Title, b, st).Select(Key).OrderBy(k => k);
                if (!x.SequenceEqual(y)) bad++;
            }
        return bad == 0 ? "the same events" : $"{bad} area steps DIFFERENT";
    }

    // a real click (the mouse, off screen) on a list of the Events panel and of the Properties window: it opens
    private static void Lists(MainWindow w, string folder, Action<string> Log)
    {
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area);
        Pump(w.Open(area));
        w.SetEventMode(true);
        var sprite = w.OpenEvents.First(e => e.Kind == EventKind.Sprite);
        w.TestChooseCell(new PixelPoint(sprite.X, sprite.Y));
        Pump(Task.Delay(100));
        bool Click(Window win, ComboBox box, string name)
        {
            if (box == null) { Log($"lists: {name}: no list found"); return false; }
            var p = box.TranslatePoint(new Point(box.Bounds.Width / 2, box.Bounds.Height / 2), win) ?? default;
            win.MouseDown(p, Avalonia.Input.MouseButton.Left);
            win.MouseUp(p, Avalonia.Input.MouseButton.Left);
            for (int i = 0; i < 10; i++) Pump(Task.Delay(30));
            Log($"lists: {name}: a click at ({p.X:F0},{p.Y:F0}) - open: {box.IsDropDownOpen}");
            return box.IsDropDownOpen;
        }
        var combo = w.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(c => c.IsEffectivelyVisible);
        Click(w, combo, "the Events panel's sprite type");
        Snap(w, Path.Combine(folder, "lists_events.png"));
        if (combo != null) combo.IsDropDownOpen = false;
        w.TestPropertiesWindow = pw =>
        {
            pw.Show();
            pw.ShowTab(1);   // Music
            Pump(Task.Delay(100));
            Click(pw, pw.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(c => c.IsEffectivelyVisible), "the Properties window's music");
            Snap(pw, Path.Combine(folder, "lists_props.png"));
            pw.Close();
        };
        Pump(w.EditProperties());
        w.TestPropertiesWindow = null;
    }

    // the properties window and changes: an area's colours and music, a room's colours and darkness; saved, read back
    private static void Properties(MainWindow w, string folder, Action<string> Log)
    {
        void Settle() { for (int i = 0; i < 30; i++) Pump(Task.Delay(20)); }
        void Pick(EventWindow win, string label, Func<string, bool> item, int nth = 0, int? value = null)
        {
            var l = win.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Text == label && t.Parent is Grid).ElementAt(nth);
            var box = ((Grid)l.Parent).Children.OfType<ComboBox>().First();
            var items = box.ItemsSource.Cast<string>().ToList();
            int pick=value is int id && win.TestChoiceIds.TryGetValue(box,out var ids)
                ? Array.IndexOf(ids,id) : items.FindIndex(x=>item(x));
            if(pick<0)throw new InvalidOperationException("Missing property choice: "+label);
            box.SelectedIndex=pick;
            Dispatcher.UIThread.RunJobs();
        }
        var t = w.Tables;
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area);
        Pump(w.Open(area));
        var file = Path.Combine(folder, "roms", "TEST", "zelda3_assets.dat");
        var model = new MapProperties(new GameDataFile(file));
        byte darkColours = model.Get("kOverworldBgPalettes", 0x5b), oldColours = model.Get("kOverworldBgPalettes", 0x2c);
        // cancelled: nothing changes
        w.TestPropertiesWindow = win => { win.Show(); win.ShowTab(2); Dispatcher.UIThread.RunJobs(); Pick(win, "Colours", null,value:darkColours); win.Close(); };
        Pump(w.EditProperties());
        Log($"properties: cancelled: colours {(w.PropsModel.Get("kOverworldBgPalettes", 0x2c) == oldColours ? "the same" : "CHANGED")}");
        SavePng(Bitmaps.From(w.OpenPicture.Picture), Path.Combine(folder, "props_area_before.png"));
        w.TestPropertiesWindow = win =>
        {
            win.Show();
            for (int i = 0; i < win.TabCount; i++) { win.ShowTab(i); Snap(win, Path.Combine(folder, $"props_area_{i}.png")); }
            win.ShowTab(0); Dispatcher.UIThread.RunJobs();
            Pick(win, "The signs say", null,value:0x20);
            win.ShowTab(1); Dispatcher.UIThread.RunJobs();
            Pick(win, "Music", x => x == Engine.Events.Words(MusicTrack.Kakariko.ToString()));
            win.ShowTab(2); Dispatcher.UIThread.RunJobs();
            Pick(win, "Colours", null,value:darkColours);
            win.TestOk();
        };
        Pump(w.EditProperties());
        Settle();
        SavePng(Bitmaps.From(w.OpenPicture.Picture), Path.Combine(folder, "props_area_after.png"));
        Snap(w, Path.Combine(folder, "props_area_window.png"));
        var room = Find(w.Maps, MapKind.Room, 0x104);
        w.Select(room);
        Pump(w.Open(room));
        byte[] h = null;
        w.TestPropertiesWindow = win =>
        {
            win.Show();
            for (int i = 0; i < win.TabCount; i++) { win.ShowTab(i); Snap(win, Path.Combine(folder, $"props_room_{i}.png")); }
            win.ShowTab(0); Dispatcher.UIThread.RunJobs();
            Checks(win).First(c => (c.Content as string)?.StartsWith("Dark") == true).IsChecked = true;
            Pick(win, "Floor", null,value:3);
            win.ShowTab(1); Dispatcher.UIThread.RunJobs();
            Pick(win, "Colours", null,value:w.PropsModel.Header(0xc9)[1]);
            win.ShowTab(2); Dispatcher.UIThread.RunJobs();
            Checks(win).First().IsChecked = true;
            Pick(win, "Telepathic tile says", null,value:0x20);
            win.ShowTab(3); Dispatcher.UIThread.RunJobs();
            Pick(win, "Leads to", null,value:5);
            win.TestOk();
            h = w.PropsModel.Header(0x104);
        };
        Pump(w.EditProperties());
        Settle();
        SavePng(Bitmaps.From(w.OpenPicture.Picture), Path.Combine(folder, "props_room_after.png"));
        Log($"properties: room: dark {(h[0] & 1) != 0}, colours {h[1]}, hole to {h[9]:X2}, floor {w.RoomModel.Get(0x104).FloorByte & 15}, pits hurt {t.PitsHurt(0x104)}, telepathy {t.Telepathy.Get("kDungeonRoomTeleMsg", 0x104):X3}");

        // an area's size: 2A, 2B, 32, 33 made one (the Dark World's too); small again; large again
        int Events4() => new[] { 0x2a, 0x2b, 0x32, 0x33 }.Sum(a => w.EventsModel.Sprites(a, 1).Count + w.EventsModel.Secrets(a).Count + w.EventsModel.Entrances.Count(d => d.Area == a) + w.EventsModel.Holes.Count(d => d.Area == a));
        string Places() => string.Join(";", new[] { 0x2a, 0x2b, 0x32, 0x33 }.SelectMany(a => w.EventsModel.Secrets(a).Select(s => $"{a:X2}:{s.X},{s.Y}")));
        string why = null;
        w.Select(area); Pump(w.Open(area));
        w.TestPropertiesWindow = win => { win.Show(); Pick(win, "Size", x => x.StartsWith("Large")); why = win.TestOk(); win.Close(); };
        Pump(w.EditProperties());
        Log($"properties: the house's area made large: refused: {why}");
        var a2a = Find(w.Maps, MapKind.Area, 0x2a);
        w.Select(a2a); Pump(w.Open(a2a));
        int before = Events4();
        string placesBefore = Places();
        w.TestPropertiesWindow = win => { win.Show(); Pick(win, "Size", x => x.StartsWith("Large")); Snap(win, Path.Combine(folder, "props_size.png")); win.TestOk(); };
        Pump(w.EditProperties());
        Settle();
        Log($"properties: 2A made large: layout {string.Join(",", new[] { 0x2a, 0x2b, 0x32, 0x33, 0x6a }.Select(c => t.Layout.Get("kOverworldMapIsSmall", c)))}; its events {Events4()} (were {before}, all in 2A now: {new[] { 0x2b, 0x32, 0x33 }.All(a => w.EventsModel.Secrets(a).Count == 0)}); the map {w.OpenPicture?.Picture.Width}x{w.OpenPicture?.Picture.Height} drawn by the game: {w.OpenPicture?.ByTheGame}; 2B gone from the tree: {Find(w.Maps, MapKind.Area, 0x2b) == null}");
        SavePng(Bitmaps.From(w.OpenPicture.Picture), Path.Combine(folder, "props_large_2a.png"));
        Pump(w.ResizeArea(0x2a, false));
        Settle();
        Log($"properties: small again: events {Events4()}, the same places: {Places() == placesBefore}");
        Pump(w.ResizeArea(0x2a, true));
        Settle();
        bool saved = w.Save();
        var back = new MapProperties(new GameDataFile(file));
        var backT = new EventTables(new GameDataFile(file));
        if(!saved || back.Get("kOverworldBgPalettes",0x2c)!=darkColours)throw new Exception("Palette did not survive save and resize");
        Log($"properties: saved {saved}; read back: colours {back.Get("kOverworldBgPalettes", 0x2c) == darkColours}, music {(back.Get("kOwMusicSets", 0x2c) & 0xf) == (int)MusicTrack.Kakariko}, room header {back.Header(0x104).AsSpan().SequenceEqual(h)}, sign {backT.Signs.Get("kOverworld_SignText", 0x2c):X3}, layout of 2B {backT.Layout.Get("kOverworldMapIsSmall", 0x2b)}; open the saved file with --maps a:2a to see the game draw it");
    }

    // the rooms' objects: the editor's reading = the game's (objects, doors, floors, layout, blocks, torches); each
    // room's bytes made again = the file's; all set again unchanged: the file the same bytes
    private static void RoomsRead(string assets, Action<string> Log)
    {
        var file = new GameDataFile(assets);
        var model = new RoomObjects(file);
        var t = GameEngine.Run(() =>
        {
            int bad = 0, bytesBad = 0;
            var data = file.Get("kDungeonRoom");
            var offs = file.Get("kDungeonRoomOffs");
            var doorOffs = file.Get("kDungeonRoomDoorOffs");
            for (int r = 0; r < model.Count; r++)
            {
                var g = Triforge.Api.Game.World.Rooms[r].Original;
                var s = model.Get(r);
                var e = Triforge.Api.Game.World.Rooms[r].Original;
                GameEngine.ShapeInto(e, s);
                bool same = g.Floor1 == e.Floor1 && g.Floor2 == e.Floor2 && g.Layout == e.Layout && g.StartQuadrant == e.StartQuadrant
                    && Enumerable.Range(0, 3).All(l => g.Objects[l].SequenceEqual(e.Objects[l]) && g.Doors[l].SequenceEqual(e.Doors[l]))
                    && g.Blocks.SequenceEqual(e.Blocks) && g.Torches.SequenceEqual(e.Torches);
                if (!same) bad++;
                int at = offs[r * 2] | offs[r * 2 + 1] << 8;
                var bytes = s.Encode(out int d);
                if (!data.AsSpan(at, bytes.Length).SequenceEqual(bytes) || (doorOffs[r * 2] | doorOffs[r * 2 + 1] << 8) != at + d) bytesBad++;
            }
            return $"{model.Count} rooms, {(bad == 0 ? "the same" : $"{bad} DIFFERENT")}; made again: {(bytesBad == 0 ? "the same bytes and door places" : $"{bytesBad} rooms DIFFERENT")}";
        });
        Pump(t);
        Log("room objects read as the game reads them: " + t.Result);
        for (int r = 0; r < model.Count; r++) model.Set(r, model.Get(r));
        model.WriteTo(file);
        Log("room objects all set again unchanged: " + (file.Bytes().AsSpan().SequenceEqual(File.ReadAllBytes(assets)) ? "same bytes" : "DIFFERENT") + $"; free: {model.FreeBlocks} blocks, {model.FreeTorches} torches");
    }

    // the Rooms tool on a copy of the game data: objects put, moved, sized, layered, deleted; a door; blocks and
    // torches; undone, saved, read back (rooms_*.png; open the saved file again with --maps r:104 to compare)
    private static void Rooms(MainWindow w, string folder, Action<string> Log)
    {
        void Settle() { for (int i = 0; i < 400 && (i < 4 || w.RoomBusy); i++) Pump(Task.Delay(30)); }
        var sw = Stopwatch.StartNew();
        var node = Find(w.Maps, MapKind.Room, 0x104);
        w.Select(node);
        Pump(w.Open(node));
        w.SetEventMode(false);
        Log($"rooms: {node.Path} opened in {sw.ElapsedMilliseconds} ms: palette {w.RoomPieces.Count} objects ({string.Join(", ", w.RoomPieces.GroupBy(p => p.Kind).Select(g => $"{g.Count()} {g.Key}"))}), {w.RoomItems.Count} things");
        Snap(w, Path.Combine(folder, "rooms_open.png"));
        w.TestScrollPalette(420);
        Snap(w, Path.Combine(folder, "rooms_palette.png"));
        w.TestScrollPalette(0);
        string Things() => string.Join(", ", w.RoomItems.GroupBy(i => i.Kind).Select(g => $"{g.Count()} {g.Key}"));
        string Chests() => string.Join("; ", w.OpenEvents.Where(e => e.Kind is EventKind.Chest or EventKind.Secret).Select(e => $"{e.Title} @{e.Px},{e.Py}"));
        var model = w.RoomModel;
        var before = model.Get(0x104);
        Log("rooms: before: " + Things() + " | " + Chests());

        // a pot put from the palette into the main layer
        var pot = w.RoomPieces.First(p => p.Family == 3 && p.Id == 0x2f);
        sw.Restart();
        w.TestPut(pot, new PixelPoint(20, 30), 0); Settle();
        Log($"rooms: a pot put ({sw.ElapsedMilliseconds} ms, drawn again by the game): {Things()}; chosen: {w.ChosenRoomItem?.Name}");
        // the first chest moved 4 tiles right: its content goes with it
        var chest = w.RoomItems.First(i => i.Kind == RoomItemKind.Object && RoomObjectBytes.IsChest(model.Get(0x104).Objects[i.Layer][i.Index]));
        string chestBefore = w.OpenEvents.First(e => e.Kind == EventKind.Chest).Title;
        w.TestMove(chest, 4, 0); Settle();
        var chestEv = w.OpenEvents.First(e => e.Kind == EventKind.Chest);
        Log($"rooms: the chest moved: {chestBefore} -> {chestEv.Title} @{chestEv.Px},{chestEv.Py}");
        // a pot with a secret moved: its secret goes with it
        var secret = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.Secret);
        var potWithSecret = secret == null ? null : w.RoomItems.FirstOrDefault(i => i.Kind == RoomItemKind.Object
            && RoomObjectBytes.IsPot(model.Get(0x104).Objects[i.Layer][i.Index]) && i.Contains(secret.Px, secret.Py));
        if (potWithSecret != null)
        {
            w.TestMove(potWithSecret, 0, 2); Settle();
            var moved = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.Secret && e.Title == secret.Title);
            Log($"rooms: a pot with a secret moved down 2: secret {secret.Px},{secret.Py} -> {moved?.Px},{moved?.Py}");
        }
        else Log("rooms: no pot with a secret here");
        // a stretchable object sized, one put into layer 3
        var wall = w.RoomItems.First(i => i.Kind == RoomItemKind.Object && RoomObjectBytes.Family(model.Get(0x104).Objects[i.Layer][i.Index]) == 1 && i.W < 200);
        var o = model.Get(0x104).Objects[wall.Layer][wall.Index];
        w.TestResize(wall, (RoomObjectBytes.SizeX(o) + 1) & 3, RoomObjectBytes.SizeY(o)); Settle();
        var sized = w.RoomItems.First(i => i.Kind == wall.Kind && i.Layer == wall.Layer && i.Index == wall.Index);
        Log($"rooms: {wall.Name} sized: {wall.W}x{wall.H} -> {sized.W}x{sized.H}");
        w.TestToLayer(w.RoomItems.First(i => i.Kind == RoomItemKind.Object && i.Layer == 0 && i.Index == 0), 2); Settle();
        Log($"rooms: layer 3 now has {model.Get(0x104).Objects[2].Count} objects (was {before.Objects[2].Count})");
        // a door added, put in the left wall, made a key door
        w.TestAddDoor(); Settle();
        var door = w.RoomItems.Last(i => i.Kind == RoomItemKind.Door);
        w.TestDoor(door, 2, 1, (byte)RoomDoorType.SmallKey); Settle();
        Log("rooms: doors: " + string.Join("; ", w.OpenEvents.Where(e => e.Kind == EventKind.Door).Select(e => e.Title + " @" + e.Px + "," + e.Py)));
        Snap(w, Path.Combine(folder, "rooms_changed.png"));
        // undone and done again
        var now = model.Get(0x104);
        w.Undo(); Settle();
        bool undone = !model.Get(0x104).SameAs(now);
        w.Redo(); Settle();
        Log($"rooms: undo changes the room: {undone}; redo gives it back: {model.Get(0x104).SameAs(now)}");

        // blocks and torches: a torch deleted frees a place for one put again; a block deleted frees a line for a
        // block in another room
        var torchRoom = Find(w.Maps, MapKind.Room, 0x43);
        w.Select(torchRoom); Pump(w.Open(torchRoom)); w.SetEventMode(false);
        int torches = model.Get(0x43).Torches.Count;
        w.TestDelete(w.RoomItems.First(i => i.Kind == RoomItemKind.Torch)); Settle();
        int free = model.FreeTorches;
        w.TestAddBlockOrTorch(true, new PixelPoint(30, 30)); Settle();
        Log($"rooms: torches of 43: {torches} -> one deleted (free {free}) -> one added: {model.Get(0x43).Torches.Count}, free {model.FreeTorches}");
        var blockRoom = Find(w.Maps, MapKind.Room, 0x04);
        w.Select(blockRoom); Pump(w.Open(blockRoom)); w.SetEventMode(false);
        int blocks = model.Get(0x04).Blocks.Count;
        w.TestDelete(w.RoomItems.First(i => i.Kind == RoomItemKind.Block)); Settle();
        int freeB = model.FreeBlocks;
        w.Select(node); Pump(w.Open(node)); w.SetEventMode(false);
        w.TestAddBlockOrTorch(false, new PixelPoint(16, 40)); Settle();
        Log($"rooms: blocks of 04: {blocks} -> {model.Get(0x04).Blocks.Count} (free {freeB}); room 104: {model.Get(0x104).Blocks.Count} blocks, free {model.FreeBlocks}");
        SavePng(Bitmaps.From(w.OpenPicture.Picture), Path.Combine(folder, "rooms_after_r104.png"));
        Snap(w, Path.Combine(folder, "rooms_block.png"));

        // saved and read back from the file
        var expected = new[] { 0x104, 0x43, 0x04 }.ToDictionary(r => r, r => model.Get(r));
        bool saved = w.Save();
        var path = Path.Combine(folder, "roms", "TEST", "zelda3_assets.dat");
        var file = new GameDataFile(path);
        var back = new RoomObjects(file);
        var backEvents = new RoomEvents(file);
        bool same = expected.All(kv => back.Get(kv.Key).SameAs(kv.Value));
        var backTables = new EventTables(file);
        var t = GameEngine.Run(() => Engine.Events.OfRoom(0x104, MapCatalog.Title, backEvents, back.Get(0x104), backTables).Select(Key).OrderBy(x => x).ToList());
        Pump(t);
        var shown = w.OpenEvents.Select(Key).OrderBy(x => x).ToList();
        Log($"rooms: saved {saved}; read back from the file: rooms {(same ? "the same" : "DIFFERENT")}, events of 104 {(t.Result.SequenceEqual(shown) ? "the same" : "DIFFERENT")}; sizes kDungeonRoom {file.Get("kDungeonRoom").Length}, torches {file.Get("kTorchDataInit").Length}, blocks {file.Get("kMovableBlockDataInit").Length}");
        Log("saved file (rooms): " + path);
    }

    // a room's events from two models (b null: the game data loaded)
    private static string CompareRooms(RoomEvents a, RoomEvents b)
    {
        int bad = 0;
        for (int r = 0; r < MapCatalog.RoomCount; r++)
        {
            var x = Engine.Events.OfRoom(r, MapCatalog.Title, a).Select(Key).OrderBy(k => k);
            var y = Engine.Events.OfRoom(r, MapCatalog.Title, b).Select(Key).OrderBy(k => k);
            if (!x.SequenceEqual(y)) bad++;
        }
        return bad == 0 ? $"{MapCatalog.RoomCount} rooms, the same" : $"{bad} rooms DIFFERENT";
    }

    private static void EditRoomEvents(MainWindow w, string folder, Action<string> Log)
    {
        var node = Find(w.Maps, MapKind.Room, 0x104);
        w.Select(node);
        Pump(w.Open(node));
        w.SetEventMode(true);
        void Settle() { for (int i = 0; i < 20; i++) Pump(Task.Delay(30)); }
        string Count() => string.Join(", ", w.OpenEvents.GroupBy(e => e.Kind).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key}"));
        Log("room events: before: " + Count() + " | " + string.Join("; ", w.OpenEvents.Where(e => e.Kind is EventKind.Chest or EventKind.Secret).Select(e => e.Title)));
        w.TestAddRoomSprite(new PixelPoint(20, 20)); Settle();
        var added = w.OpenEvents.First(e => e.Kind == EventKind.Sprite && e.X == 20 && e.Y == 20);
        w.Move(added, new PixelPoint(22, 21)); Settle();
        w.TestSetChest(0, (int)ReceiptId.Bow); Settle();
        w.TestSetPot(0, 0x88); Settle();
        Log("room events: after: " + Count() + " | " + string.Join("; ", w.OpenEvents.Where(e => e.Kind is EventKind.Chest or EventKind.Secret).Select(e => e.Title))
            + $" | sprite at (22,21): {w.OpenEvents.Any(e => e.Kind == EventKind.Sprite && e.X == 22 && e.Y == 21)}");
        w.TestChooseCell(new PixelPoint(22, 21));
        Snap(w, Path.Combine(folder, "roomevents_window.png"));
        w.Undo(); Settle();
        Log("room events: undo: the pot back: " + w.OpenEvents.Where(e => e.Kind == EventKind.Secret).Select(e => e.Title).FirstOrDefault());
        w.Redo(); Settle();
        var expected = w.OpenEvents.Select(Key).OrderBy(x => x).ToList();
        bool saved = w.Save();
        var backFile = new GameDataFile(Path.Combine(folder, "roms", "TEST", "zelda3_assets.dat"));
        var back = new RoomEvents(backFile);
        var t = GameEngine.Run(() => Engine.Events.OfRoom(0x104, MapCatalog.Title, back, new RoomObjects(backFile).Get(0x104), new EventTables(backFile)).Select(Key).OrderBy(x => x).ToList());
        Pump(t);
        Log($"room events: saved {saved}; read back from the file: " + (t.Result.SequenceEqual(expected) ? "the same events" : "DIFFERENT"));
    }

    // the event layer changed on a copy of the game data: added, moved, changed, deleted, undone, saved, read back
    private static void EditEvents(MainWindow w, string folder, Action<string> Log)
    {
        var node = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(node);
        Pump(w.Open(node));
        w.SetEventMode(true);
        void Settle() { for (int i = 0; i < 20; i++) Pump(Task.Delay(30)); }
        string Count() => string.Join(", ", w.OpenEvents.GroupBy(e => e.Kind).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key}"));
        Log("edit events: before: " + Count());
        w.TestAdd(EventKind.Sprite, new PixelPoint(5, 5)); Settle();
        w.TestAdd(EventKind.Secret, new PixelPoint(6, 5)); Settle();
        w.TestAdd(EventKind.Entrance, new PixelPoint(7, 5)); Settle();
        w.TestAdd(EventKind.Hole, new PixelPoint(8, 5)); Settle();
        Log("edit events: four added: " + Count());
        var sprite = w.OpenEvents.First(e => e.Kind == EventKind.Sprite && e.X == 5 && e.Y == 5);
        w.Move(sprite, new PixelPoint(10, 9)); Settle();
        var secret = w.OpenEvents.First(e => e.Kind == EventKind.Secret && e.X == 6 && e.Y == 5);
        w.Delete(secret); Settle();
        Log("edit events: the sprite moved to (10,9): " + w.OpenEvents.Any(e => e.Kind == EventKind.Sprite && e.X == 10 && e.Y == 9) + "; the new secret deleted: " + !w.OpenEvents.Any(e => e.Kind == EventKind.Secret && e.X == 6 && e.Y == 5));
        w.TestChooseCell(new PixelPoint(10, 9));
        Snap(w, Path.Combine(folder, "editevents_window.png"));
        w.Undo(); Settle();
        Log("edit events: undo: the secret back: " + w.OpenEvents.Any(e => e.Kind == EventKind.Secret && e.X == 6 && e.Y == 5));
        w.Redo(); Settle();
        Log("edit events: redo: gone again: " + !w.OpenEvents.Any(e => e.Kind == EventKind.Secret && e.X == 6 && e.Y == 5));
        var expected = w.OpenEvents.Where(e => e.Kind is not (EventKind.Exit or EventKind.Travel or EventKind.Grave)).Select(Key).OrderBy(x => x).ToList();   // (the bird's places, the gravestones: other tables)
        bool saved = w.Save();
        var back = new OverworldPlaces(new GameDataFile(Path.Combine(folder, "roms", "TEST", "zelda3_assets.dat")));
        var t = GameEngine.Run(() => Engine.Events.OfArea(0x2c, MapCatalog.Title, back, w.SpriteStep).Where(e => e.Kind != EventKind.Exit).Select(Key).OrderBy(x => x).ToList());
        Pump(t);
        Log($"edit events: saved {saved}; read back from the file: " + (t.Result.SequenceEqual(expected) ? "the same events" : "DIFFERENT"));
    }

    // the event layer: a few maps' events, a double click on an entrance (its room opens), every room's name
    private static void Events(MainWindow w, string folder, Action<string> Log)
    {
        foreach (var (kind, id) in new[] { (MapKind.Area, 0x2c), (MapKind.Area, 0x18), (MapKind.Area, 0x5b), (MapKind.Room, 0xc9), (MapKind.Room, 0x104), (MapKind.Room, 0x12) })
        {
            var node = Find(w.Maps, kind, id);
            w.Select(node);
            Pump(w.Open(node));
            w.SetEventMode(true);
            var ev = w.OpenEvents;
            Log($"events of {node.Path}: " + string.Join(", ", ev.GroupBy(e => e.Kind).Select(g => $"{g.Count()} {g.Key}")));
            foreach (var e in ev.Where(e => e.Kind is not Engine.EventKind.Sprite).Take(8)) Log($"   {e.Kind} ({e.X},{e.Y}): {e.Title} - {e.Detail}");
            foreach (var e in ev.Where(e => e.Kind is Engine.EventKind.Sprite).Take(4)) Log($"   {e.Kind} ({e.X},{e.Y}): {e.Title}");
            Snap(w, Path.Combine(folder, $"events_{(kind == MapKind.Area ? "a" : "r")}{id:x}.png"));
        }
        // a double click on Link's House's door: its room opens
        var house = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(house);
        Pump(w.Open(house));
        w.SetEventMode(true);
        var door = w.OpenEvents.FirstOrDefault(e => e.Kind == Engine.EventKind.Entrance);
        if (door != null)
        {
            w.TestGoTo(new PixelPoint(door.X, door.Y));
            Pump(Task.Delay(300));
            for (int i = 0; i < 50 && w.OpenNode?.Id != door.To; i++) Pump(Task.Delay(50));
            Log($"double click on \"{door.Title}\": opened {w.OpenNode?.Path} (room {w.OpenNode?.Id}, expected {door.To})");
            Snap(w, Path.Combine(folder, "events_went.png"));
        }
        // every room's name, folder by folder
        var lines = new List<string>();
        void Walk(MapNode n, string indent)
        {
            if (n.Kind == MapKind.Area) return;
            lines.Add(indent + n.Name + (n.Kind == MapKind.Room ? $"  [{n.Id}]" : ""));
            foreach (var c in n.Children) Walk(c, indent + "  ");
        }
        foreach (var r in w.Maps[0].Children.Skip(3)) Walk(r, "");
        File.WriteAllLines(Path.Combine(folder, "room_names.txt"), lines);
        Log($"room names: {lines.Count} lines in room_names.txt; still \"Room n\": {lines.Count(l => l.TrimStart().StartsWith("Room "))}");
    }

    private static void Paint(MainWindow w, string folder, Action<string> Log)
    {
        var node = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(node);
        Pump(w.Open(node));
        var g = w.MapGrid;
        int[,] Copy() => (int[,])w.OpenTiles.Clone();
        var start = Copy();
        // pencil: a 2 x 2 brush from the palette
        Snap(w, Path.Combine(folder, "palette_objects.png"));
        Log($"palette: {w.ObjectCount} objects shown");
        w.ShowPalette(false);
        Snap(w, Path.Combine(folder, "palette_tiles.png"));
        Log($"palette: {w.SectionCount} headings of tiles");
        w.ChooseTiles(0, new PixelRect(0, 0, 2, 2));
        w.SetTool(PaintTool.Pencil);
        g.TestPress(new PixelPoint(4, 4), false); g.TestDrag(new PixelPoint(6, 4)); g.TestDrag(new PixelPoint(8, 4)); g.TestRelease(new PixelPoint(8, 4));
        // rectangle: one tile repeated
        w.ChooseTiles(0, new PixelRect(1, 0, 1, 1));
        w.SetTool(PaintTool.Rectangle);
        g.TestPress(new PixelPoint(12, 10), false); g.TestDrag(new PixelPoint(20, 16)); g.TestDrag(new PixelPoint(17, 14)); g.TestRelease(new PixelPoint(17, 14));
        var afterRect = Copy();
        // right click: the brush taken from the map, then a fill with it
        g.TestButton(Avalonia.Input.MouseButton.Left, new PixelPoint(4, 4), Avalonia.Input.KeyModifiers.Alt); g.TestUp(new PixelPoint(4, 4));   // (Alt+click: the pipette)
        w.SetTool(PaintTool.Fill);
        g.TestPress(new PixelPoint(14, 12), false); g.TestRelease(new PixelPoint(14, 12));
        var afterFill = Copy();
        int Diff(int[,] a, int[,] b) { int n = 0; for (int y = 0; y < a.GetLength(0); y++) for (int x = 0; x < a.GetLength(1); x++) if (a[y, x] != b[y, x]) n++; return n; }
        Log($"paint: pencil+rectangle changed {Diff(start, afterRect)} tiles, the fill {Diff(afterRect, afterFill)} more; brush taken from the map = tile {w.OpenTiles[4, 4]}");
        // an object of the palette put down whole (its ground kept)
        w.ShowPalette(true);
        w.ChooseObject(0);
        w.SetTool(PaintTool.Pencil);
        var beforeObject = Copy();
        g.TestPress(new PixelPoint(22, 22), false); g.TestRelease(new PixelPoint(22, 22));
        Log($"object put down: {Diff(beforeObject, Copy())} tiles changed");
        afterRect = beforeObject;
        afterFill = Copy();
        Snap(w, Path.Combine(folder, "paint_window.png"));
        w.Undo();
        Log("undo: " + (Diff(Copy(), afterRect) == 0 ? "back to before the last stroke" : "WRONG"));
        w.Redo();
        Log("redo: " + (Diff(Copy(), afterFill) == 0 ? "the last stroke again" : "WRONG"));
        Log("unsaved: " + w.Unsaved + ", the map's dot: " + node.Changed);
        SavePng(Bitmaps.From(w.OpenPicture.Picture), Path.Combine(folder, "paint_map.png"));
        bool saved = w.Save();
        var back = new OverworldMaps(new GameDataFile(Path.Combine(folder, "roms", "TEST", "zelda3_assets.dat"))).Tiles(0x2c, false);
        Log($"save: {saved}; read back from the file: " + (Diff(back, afterFill) == 0 ? "the same tiles" : "DIFFERENT") + $"; unsaved after: {w.Unsaved}, dot: {node.Changed}");
        g.TestPress(new PixelPoint(0, 0), false); g.TestRelease(new PixelPoint(0, 0));
        bool asNew = w.SaveAs("Test Hyrule");
        var made = Directory.GetDirectories(Path.Combine(folder, "roms")).Where(d => Path.GetFileName(d) != "TEST").ToList();
        Log($"save as: {asNew}; new game data: {made.Count} ({string.Join(", ", made.Select(d => File.ReadAllText(Path.Combine(d, "rom.json")).Replace("\n", " ").Replace("  ", "")))})");
        Log("saved file: " + Path.Combine(folder, "roms", "TEST", "zelda3_assets.dat"));
    }

    /// <summary>The game's own data: the game's folder above the editor's, else the repository's.</summary>
    private static string OwnData()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            foreach (var a in new[] { Path.Combine(d.FullName, "Assets", "zelda3_assets.dat"), Path.Combine(d.FullName, "src", "Triforge", "Assets", "zelda3_assets.dat") })
                if (File.Exists(a)) return a;
        return null;
    }

    private static int Count(MapNode n) => n.Kind != MapKind.Folder ? 1 : n.Children.Sum(Count);

    private static MapNode Find(IEnumerable<MapNode> nodes, MapKind kind, int id)
    {
        foreach (var n in nodes)
        {
            if (n.Kind == kind && n.Id == id) return n;
            if (Find(n.Children, kind, id) is { } f) return f;
        }
        return null;
    }

    private static void Pump(Task t)
    {
        var sw = Stopwatch.StartNew();
        while (!t.IsCompleted && sw.ElapsedMilliseconds < 120_000)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }
        Dispatcher.UIThread.RunJobs();
        if (t.IsFaulted) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(t.Exception!.InnerException ?? t.Exception).Throw();   // (its own stack kept)
    }

    private static void Snap(Window w, string path)
    {
        for (int i = 0; i < 5; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
        if (w.CaptureRenderedFrame() is { } b) SavePng(b, path);
    }
}
