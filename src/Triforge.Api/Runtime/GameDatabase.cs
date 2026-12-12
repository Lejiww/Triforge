using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The map editor's database's part that the game keeps in its code, not in its data (the sprites' health and touch
/// damage...): a file of the game data beside its zelda3_assets.dat (<see cref="FileName"/>), written by the editor,
/// applied by the program as the game data is opened, through the objects' API. A game data without it plays the
/// original game.
/// </summary>
internal sealed class GameDatabase
{
    public const string FileName = "zelda3_database.json";

    /// <summary>Each sprite type changed, by its number ("0x08"): only what differs from the game.</summary>
    [JsonPropertyName("sprites")] public SortedDictionary<string, SpriteNumbers> Sprites { get; set; } = new();

    /// <summary>The effects (ancilla types: Link's items' shots, explosions, sparkles...) given their own look, by number.</summary>
    [JsonPropertyName("effects")] public SortedDictionary<string, EffectLook> Effects { get; set; } = new();

    /// <summary>Link's colours the game keeps in its code: the gloves' (the power glove's, the titan's mitt's: Super Nintendo words).</summary>
    [JsonPropertyName("link"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LinkData Link { get; set; }

    internal sealed class LinkData
    {
        [JsonPropertyName("gloves"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Gloves { get; set; }
        /// <summary>Link's speeds by the game's speed setting (kSpeedMod: 1/16 pixel a frame; -1 the version's).</summary>
        [JsonPropertyName("speeds"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Speeds { get; set; }
        /// <summary>The first sword with a beam (0 none, 1-4; null: the game's, the Master Sword).</summary>
        [JsonPropertyName("beamFrom"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? BeamFrom { get; set; }
        /// <summary>The beam whatever Link's hearts.</summary>
        [JsonPropertyName("beamAnyHealth"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool BeamAnyHealth { get; set; }
        [JsonIgnore] public bool Empty => Gloves == null && Speeds == null && BeamFrom == null && !BeamAnyHealth;
    }

    /// <summary>The folder of the looks' pictures, beside zelda3_assets.dat.</summary>
    public const string PicturesFolder = "zelda3_database";

    /// <summary>
    /// A look of the database's own (free colours): its pictures (one PNG, the frames side by side, each FrameWidth x
    /// FrameHeight), the sprite's place in a frame (OriginX, OriginY: where the game's sprite x, y is), its animations (frames
    /// and each one's time in 60ths of a second), which animation each of the game's pictures is shown as ("graphics:direction"
    /// as the game's sprite_graphics and sprite_D), and the one shown otherwise ("" : the game's own picture).
    /// </summary>
    internal sealed class LookData
    {
        [JsonPropertyName("picture")] public string Picture { get; set; } = "";
        [JsonPropertyName("frameWidth")] public int FrameWidth { get; set; } = 16;
        [JsonPropertyName("frameHeight")] public int FrameHeight { get; set; } = 16;
        [JsonPropertyName("originX")] public int OriginX { get; set; }
        [JsonPropertyName("originY")] public int OriginY { get; set; }
        [JsonPropertyName("animations")] public List<Animation> Animations { get; set; } = new();
        [JsonPropertyName("shows")] public SortedDictionary<string, string> Shows { get; set; } = new();
        [JsonPropertyName("otherwise")] public string Otherwise { get; set; } = "";
    }

    internal sealed class Animation
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("frames")] public List<int> Frames { get; set; } = new();
        [JsonPropertyName("times")] public List<int> Times { get; set; } = new();
    }

    internal sealed class EffectLook
    {
        [JsonPropertyName("look"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LookData Look { get; set; }
    }

    internal sealed class SpriteNumbers
    {
        [JsonPropertyName("health"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Health { get; set; }
        [JsonPropertyName("damage"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Damage { get; set; }
        [JsonPropertyName("look"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LookData Look { get; set; }
        /// <summary>Its prize pack (what it drops: 0 none, 1-7).</summary>
        [JsonPropertyName("prize"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Prize { get; set; }
        /// <summary>The name the game data gives it (the editor's, the mods' lists; the game shows no names).</summary>
        [JsonPropertyName("name"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string Name { get; set; }
        /// <summary>Colours of its own: its sprite palette's colours 1-15 (BGR555; -1 the palette's), everywhere.</summary>
        [JsonPropertyName("colors"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Colors { get; set; }
        /// <summary>How fast it moves, in percent of the game's (null: the game's).</summary>
        [JsonPropertyName("speed"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Speed { get; set; }
        [JsonIgnore] public bool Empty => Health == null && Damage == null && Look == null && Prize == null && Name == null && Colors == null && Speed == null;
    }

    /// <summary>The prize packs' things (7 packs of 8 sprite types: what defeated enemies drop), when changed.</summary>
    [JsonPropertyName("prizePacks"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] PrizePacks { get; set; }

    /// <summary>The game's music tracks played from a file instead, by track number ("2"): the file (beside the game data, in the database's folder) and where it loops back to.</summary>
    [JsonPropertyName("music"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, MusicFile> Music { get; set; }

    /// <summary>The game's sound effects played from a file instead, by effect ("0x101"): the file.</summary>
    [JsonPropertyName("sounds"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, string> Sounds { get; set; }

    internal sealed class MusicFile
    {
        [JsonPropertyName("file")] public string File { get; set; } = "";
        /// <summary>Seconds it loops back to (null: the file's loop point, or its start; negative: plays once).</summary>
        [JsonPropertyName("loop"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? Loop { get; set; }
        /// <summary>Its volume in percent (0-200), null as the file is.</summary>
        [JsonPropertyName("volume"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Volume { get; set; }
    }

    /// <summary>The sound files' volumes in percent (0-200) by effect ("0x105"), as the file is when not there.</summary>
    [JsonPropertyName("soundVolumes"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, int> SoundVolumes { get; set; }

    /// <summary>The HUD's parts moved or hidden, by part ("Rupees"): tiles to move by, hidden.</summary>
    [JsonPropertyName("hud"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, HudPartData> Hud { get; set; }

    internal sealed class HudPartData
    {
        [JsonPropertyName("dx")] public int Dx { get; set; }
        [JsonPropertyName("dy")] public int Dy { get; set; }
        [JsonPropertyName("hidden"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Hidden { get; set; }
    }

    /// <summary>The shops' prices by ware (7: red potion, fighter's shield, fire shield, heart, arrows, bombs, bee; 0: the game's, -1: free).</summary>
    [JsonPropertyName("shopPrices"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] ShopPrices { get; set; }

    /// <summary>Each shop's own wares and prices (a shop: its room and the overworld area Link comes in from).</summary>
    [JsonPropertyName("shops"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<ShopData> Shops { get; set; }

    internal sealed class ShopData
    {
        [JsonPropertyName("room")] public int Room { get; set; }
        [JsonPropertyName("area")] public int Area { get; set; }
        /// <summary>Each place's ware, left to right (0 the game's, -1 empty, 7-13 the game's wares: red potion, fighter's shield, fire shield, heart, arrows, bombs, bee).</summary>
        [JsonPropertyName("wares")] public int[] Wares { get; set; } = new int[3];
        /// <summary>Each place's price (0 the game's, -1 free).</summary>
        [JsonPropertyName("prices")] public int[] Prices { get; set; } = new int[3];
        [JsonIgnore] public bool Empty => Wares.All(w => w == 0) && Prices.All(p => p == 0);
    }

    /// <summary>What each weapon's damage class does to each row of enemies (128: class * 8 + row; -1 the game's).</summary>
    [JsonPropertyName("weaponDamages"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] WeaponDamages { get; set; }

    /// <summary>Link's counters' limits (null each: the game's).</summary>
    [JsonPropertyName("limits"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LimitsData Limits { get; set; }

    internal sealed class LimitsData
    {
        [JsonPropertyName("hearts"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Hearts { get; set; }
        [JsonPropertyName("magic"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Magic { get; set; }
        [JsonPropertyName("rupees"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Rupees { get; set; }
        [JsonPropertyName("bombs"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Bombs { get; set; }
        [JsonPropertyName("arrows"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Arrows { get; set; }
        [JsonIgnore] public bool Empty => Hearts == null && Magic == null && Rupees == null && Bombs == null && Arrows == null;
    }

    /// <summary>The items' magic costs by the game's rows (9; 0: the game's): Game.Items.Functions.MagicCosts.</summary>
    [JsonPropertyName("magicCosts"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] MagicCosts { get; set; }

    /// <summary>The dungeons' rewards changed, by dungeon number: "pendant 1".."pendant 3", "crystal 1".."crystal 7".</summary>
    /// <summary>The overworld areas' own names (by area, "0x2C"): the editor's lists.</summary>
    [JsonPropertyName("areaNames"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, string> AreaNames { get; set; }

    /// <summary>The game data's own sprites made from the game's (by number, 1...): their type and their own numbers.</summary>
    [JsonPropertyName("variants"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, VariantData> Variants { get; set; }

    /// <summary>Where the variants are put: "r:C8:12:7" (a room's tile) or "a:18:10:20" (an area's tile) to a variant's number.</summary>
    [JsonPropertyName("placed"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, int> Placed { get; set; }

    internal sealed class VariantData
    {
        /// <summary>The game's sprite type it is made from (its behavior, its pictures).</summary>
        [JsonPropertyName("base")] public int Base { get; set; }
        [JsonPropertyName("name"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string Name { get; set; }
        [JsonPropertyName("health"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Health { get; set; }
        [JsonPropertyName("damage"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Damage { get; set; }
        [JsonPropertyName("prize"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Prize { get; set; }
        [JsonPropertyName("speed"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Speed { get; set; }
        [JsonPropertyName("colors"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Colors { get; set; }
        /// <summary>Its own look (pictures and animations, as a sprite's), else its type's.</summary>
        [JsonPropertyName("look"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LookData Look { get; set; }
    }

    /// <summary>The ending's credits: scenes skipped, captions of one's own, the whole staff roll (StoryCredits' notation).</summary>
    [JsonPropertyName("credits"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CreditsData Credits { get; set; }

    internal sealed class CreditsData
    {
        /// <summary>The scenes skipped (0-15, the game's order).</summary>
        [JsonPropertyName("skip"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Skip { get; set; }
        /// <summary>A scene's own caption ("3": title in small letters, name in big letters).</summary>
        [JsonPropertyName("captions"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, CaptionData> Captions { get; set; }
        /// <summary>The whole staff roll (394 lines: "" none, "~" / "^" other small letters, "#" big ones), null the game's.</summary>
        [JsonPropertyName("staff"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[] Staff { get; set; }
        [JsonIgnore] public bool Empty => (Skip == null || Skip.Length == 0) && (Captions == null || Captions.Count == 0) && Staff == null;
    }

    internal sealed class CaptionData
    {
        [JsonPropertyName("title")] public string Title { get; set; } = "";
        [JsonPropertyName("name"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string Name { get; set; }
    }

    /// <summary>The drops' chances and what comes out of bushes, pots and the digging game.</summary>
    [JsonPropertyName("drops"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DropsData Drops { get; set; }

    internal sealed class DropsData
    {
        /// <summary>Each enemies' pack's chance: the random number's mask (0 each time, 1 half the time, 3 a quarter, 7 an eighth; 255 never; -1 the game's).</summary>
        [JsonPropertyName("chances"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Chances { get; set; }
        /// <summary>What each secret code (1-22) gives: a sprite type, 0 nothing, -1 the game's.</summary>
        [JsonPropertyName("secrets"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Secrets { get; set; }
        /// <summary>Outdoors, the mask a secret comes out with (the game's 8: half the time; 0 each time; -1 never); null the game's.</summary>
        [JsonPropertyName("outdoor"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Outdoor { get; set; }
        /// <summary>The digging game's four prizes (sprite types; -1 the game's).</summary>
        [JsonPropertyName("dig"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Dig { get; set; }
        [JsonIgnore] public bool Empty => (Chances == null || Chances.All(c => c < 0)) && (Secrets == null || Secrets.All(c => c < 0)) && Outdoor == null && (Dig == null || Dig.All(c => c < 0));
    }

    /// <summary>The items' own names ("0x1A": a receipt id; the editor's and the mods' lists).</summary>
    [JsonPropertyName("itemNames"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, string> ItemNames { get; set; }

    /// <summary>The items' own pictures held up as Link gets them ("0x1A" to a PNG beside the database: "items/1A.png").</summary>
    [JsonPropertyName("itemPictures"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, string> ItemPictures { get; set; }

    /// <summary>What people give: the item a sprite type gives instead of one of its own ("36:18" - the witch's powder - to a receipt id).</summary>
    [JsonPropertyName("gifts"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, int> Gifts { get; set; }

    /// <summary>The dungeons' own names by DungeonId ("2": the Eastern Palace).</summary>
    [JsonPropertyName("dungeonNames"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, string> DungeonNames { get; set; }

    [JsonPropertyName("dungeonPrizes"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, string> DungeonPrizes { get; set; }

    /// <summary>What a new game file begins with, when changed (Game.Story.NewFile).</summary>
    [JsonPropertyName("start"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public StartData Start { get; set; }

    /// <summary>The overworld's things the game keeps in its code (the GD Editor's): what an area shows after its event.</summary>
    [JsonPropertyName("world"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public WorldData World { get; set; }

    internal sealed class WorldData
    {
        /// <summary>By area ("0x02"): its tiles once its event happened, [x, y, map16 tile] each (none: nothing changes).</summary>
        [JsonPropertyName("eventOverlays"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, int[][]> EventOverlays { get; set; }
        /// <summary>The gravestones Link moves, [x, y, kind] each (the stone's top left in the world, pixels; kind 0 pushed, 1 dashed into - it opens its area's event -, 2 pushed with the secret's sound); null: the game's.</summary>
        [JsonPropertyName("graves"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[][] Graves { get; set; }
        /// <summary>The flute map's 8 places, [x, y] each (world pixels); null: the game's.</summary>
        [JsonPropertyName("fluteIcons"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[][] FluteIcons { get; set; }
        /// <summary>The places where the mirror cannot put Link, [x, y] each (16-pixel world cells: Link's feet).</summary>
        [JsonPropertyName("mirrorBlocks"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[][] MirrorBlocks { get; set; }
        /// <summary>The world map's marks, for each step of the story (0-8) its 7 marks, [x, y, icon] each (x -1: none); null: the game's.</summary>
        [JsonPropertyName("mapMarks"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[][][] MapMarks { get; set; }
        /// <summary>The places' names on the world map (Effects: Place names); null: Triforge's.</summary>
        [JsonPropertyName("mapNames"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<MapName> MapNames { get; set; }
        [JsonIgnore] public bool Empty => (EventOverlays == null || EventOverlays.Count == 0) && Graves == null && FluteIcons == null && (MirrorBlocks == null || MirrorBlocks.Length == 0) && MapMarks == null && MapNames == null;
    }

    /// <summary>A place's name on the world map: its world (0 Light, 1 Dark), where its middle is (world pixels).</summary>
    internal sealed class MapName
    {
        [JsonPropertyName("world")] public int World { get; set; }
        [JsonPropertyName("x")] public int X { get; set; }
        [JsonPropertyName("y")] public int Y { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = "";
    }

    internal sealed class StartData
    {
        [JsonPropertyName("hearts"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Hearts { get; set; }
        [JsonPropertyName("magic"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Magic { get; set; }
        [JsonPropertyName("rupees"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Rupees { get; set; }
        [JsonPropertyName("bombs"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Bombs { get; set; }
        [JsonPropertyName("arrows"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Arrows { get; set; }
        /// <summary>Items of the Y button by name (ItemId) and their level.</summary>
        [JsonPropertyName("items"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, int> Items { get; set; }
        /// <summary>Equipment by name (Equipment) and its level.</summary>
        [JsonPropertyName("equipment"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<string, int> Equipment { get; set; }
        /// <summary>The four bottles' contents (BottleContent: 0 no bottle, 2 empty, 3 red potion...).</summary>
        [JsonPropertyName("bottles"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[] Bottles { get; set; }
        /// <summary>The story's step (StoryProgress 1-3; null: the start).</summary>
        [JsonPropertyName("progress"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Progress { get; set; }
        /// <summary>Where it starts: a starting point (null: Link's bed and the intro, or the house past the start).</summary>
        [JsonPropertyName("startingPoint"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? StartingPoint { get; set; }
        [JsonIgnore] public bool Empty => Hearts == null && Magic == null && Rupees == null && Bombs == null && Arrows == null && (Items == null || Items.Count == 0) && (Equipment == null || Equipment.Count == 0)
            && (Bottles == null || Bottles.All(b => b == 0)) && Progress == null && StartingPoint == null;
    }

    [JsonIgnore] public bool Empty => Sprites.Values.All(s => s.Empty) && Effects.Values.All(e => e.Look == null) && (Link == null || Link.Empty) && PrizePacks == null && (Start == null || Start.Empty)
        && ShopPrices == null && (Shops == null || Shops.Count == 0) && MagicCosts == null && WeaponDamages == null && (Limits == null || Limits.Empty) && (DungeonPrizes == null || DungeonPrizes.Count == 0) && (DungeonNames == null || DungeonNames.Count == 0) && (AreaNames == null || AreaNames.Count == 0) && (Gifts == null || Gifts.Count == 0) && (Variants == null || Variants.Count == 0) && (Drops == null || Drops.Empty) && (Credits == null || Credits.Empty) && (ItemNames == null || ItemNames.Count == 0) && (ItemPictures == null || ItemPictures.Count == 0)
        && (Music == null || Music.Count == 0) && (Sounds == null || Sounds.Count == 0) && (Hud == null || Hud.Count == 0)
        && (World == null || World.Empty) && Project == null && (OwnItems == null || OwnItems.Count == 0);

    /// <summary>The project's system (GD Editor 2, phase 6): its title screen.</summary>
    [JsonPropertyName("system"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SystemData Project { get; set; }

    /// <summary>The project's own items (GD Editor 2, phase 6), used on Y as a mod's.</summary>
    [JsonPropertyName("ownItems"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<OwnItemData> OwnItems { get; set; }

    internal sealed class OwnItemData
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        /// <summary>Its 16 x 16 icon, in the database's folder ("items/own_1.png").</summary>
        [JsonPropertyName("icon"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string Icon { get; set; }
        /// <summary>What it does: "arrow", "bomb", "firerod", "icerod", "somaria", "blast", "common" (<see cref="Common"/>).</summary>
        [JsonPropertyName("does")] public string Does { get; set; } = "";
        [JsonPropertyName("common"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Common { get; set; }
        [JsonPropertyName("magic"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Magic { get; set; }
    }

    internal sealed class SystemData
    {
        /// <summary>"game": the game's own title; "simple": the project's name on a plain screen; "picture": a picture of the project's (<see cref="TitlePicture"/>).</summary>
        [JsonPropertyName("title")] public string Title { get; set; } = "";
        /// <summary>The title's picture, in the database's folder ("system/title.png").</summary>
        [JsonPropertyName("titlePicture"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string TitlePicture { get; set; }
    }

    public static string Key(int sprite) => $"0x{sprite:X2}";

    public static int? Number(string key) =>
        key.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && int.TryParse(key[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v) ? v : null;

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    public static GameDatabase FromJson(string json) => JsonSerializer.Deserialize<GameDatabase>(json, Options) ?? new GameDatabase();

    /// <summary>The file beside a game data's zelda3_assets.dat, or an empty database.</summary>
    public static GameDatabase Read(string assetsFile)
    {
        string path = PathBeside(assetsFile);
        if (path == null || !File.Exists(path)) return new GameDatabase();
        try { return FromJson(File.ReadAllText(path)); }
        catch (Exception e) { Game.Log.Write("database", $"{path}: not read ({e.Message})"); return new GameDatabase(); }
    }

    /// <summary>Written beside the game data (an empty database: no file).</summary>
    public void Write(string assetsFile)
    {
        string path = PathBeside(assetsFile);
        if (path == null) return;
        foreach (var k in Sprites.Where(p => p.Value.Empty).Select(p => p.Key).ToList()) Sprites.Remove(k);
        foreach (var k in Effects.Where(p => p.Value.Look == null).Select(p => p.Key).ToList()) Effects.Remove(k);
        if (Empty) { if (File.Exists(path)) File.Delete(path); return; }
        File.WriteAllText(path, ToJson());
    }

    public static string PathBeside(string assetsFile) =>
        string.IsNullOrEmpty(assetsFile) ? null : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "", FileName);

    /// <summary>
    /// The game data's database applied to the game (the program, as the game data is opened): the sprites' numbers, and
    /// the looks of its own. True when it has looks: they are drawn by the hooks, which must run.
    /// </summary>
    public static bool Apply(string assetsFile)
    {
        var db = Read(assetsFile);
        string folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "", PicturesFolder);
        int n = 0, looks = 0, prizes = 0;
        foreach (var (key, s) in db.Sprites)
        {
            if (Number(key) is not int id || id < 0 || id > 0xF2) continue;
            var type = Game.Sprites[(SpriteId)id];
            if (s.Health is int h) { type.Health = h; n++; }
            if (s.Damage is int d) { type.ContactDamage = d; n++; }
            if (s.Prize is int pz) { type.PrizePack = pz; n++; prizes++; }
            if (s.Speed is int spd) { type.Speed = spd; n++; }
            if (s.Colors is { Length: 15 } cols) { Game.Graphics.SpritePalettes.SetColors((SpriteId)id, -1, cols); n++; prizes++; }   // (the hooks draw them)
            if (s.Look != null && DatabaseLook.Make(s.Look, folder, id) is { } look) { type.Look = look; looks++; }
        }
        foreach (var (key, e) in db.Effects)
        {
            if (Number(key) is not int id || id < 1 || id > 0x43 || e.Look == null) continue;
            if (DatabaseLook.Make(e.Look, folder, -1) is { } look) { Game.Ancillas[(AncillaId)id].Look = look; looks++; }
        }
        if (db.PrizePacks is { Length: 56 } packs)
        {
            Game.Items.Functions.PrizePacks = packs.Select(b => (byte)b).ToArray();
            n++; prizes++;
        }
        // music and sounds from files (the game's audio replaces them itself: no hooks)
        foreach (var (key, m) in db.Music ?? new())
            if (int.TryParse(key, out int track) && Game.Sound.ReplaceMusic((MusicTrack)track, Path.Combine(folder, m.File), m.Loop, (m.Volume ?? 100) / 100f))
                n++;
            else Game.Log.Write("database", $"music {key}: {m.File} not played (no such file or format)");
        foreach (var (key, f) in db.Sounds ?? new())
        {
            if (Number(key) is not int v || v >> 8 is not (1 or 2)) continue;
            if (v is not (>= 0x101 and <= 0x13f or >= 0x201 and <= 0x23f)) continue;
            if (Game.Sound.ReplaceEffect((SoundEffect)v, Path.Combine(folder, f), (db.SoundVolumes?.GetValueOrDefault(key) ?? 100) / 100f))
                n++;
            else Game.Log.Write("database", $"sound {key}: {f} not played (no such file or format)");
        }
        foreach (var (key, h) in db.Hud ?? new())
            if (Enum.TryParse<HudPart>(key, out var part)) { Game.Ui.Hud.SetPart(part, h.Dx, h.Dy, h.Hidden); n++; prizes++; }
        if (db.ShopPrices is { Length: 7 } sp) { Game.Shops.Prices = sp; n++; prizes++; }
        if (db.Shops is { Count: > 0 } shops)
        {
            static ShopSlot Slot(int ware, int price) => ware < 0 ? ShopSlot.None : new ShopSlot(ware is >= 7 and <= 13 ? (ShopWareKind)ware : null, price);
            foreach (var s in shops.Where(s => s.Wares is { Length: 3 } && s.Prices is { Length: 3 }))
                Game.Shops.SetStock((RoomId)s.Room, (AreaId)s.Area, Slot(s.Wares[0], s.Prices[0]), Slot(s.Wares[1], s.Prices[1]), Slot(s.Wares[2], s.Prices[2]));
            n++; prizes++;
        }
        if (db.MagicCosts is { Length: 9 } mc) { Game.Items.Functions.MagicCosts = mc; n++; prizes++; }
        if (db.WeaponDamages is { Length: 128 } wd) { Game.Items.Functions.WeaponDamages = wd; n++; prizes++; }
        if (db.Limits is { Empty: false } li)
        {
            var lim = Game.Link.Limits;
            if (li.Hearts is int lh) lim.MaxHearts = lh;
            if (li.Magic is int lm) lim.MaxMagic = lm;
            if (li.Rupees is int lr) lim.MaxRupees = lr;
            if (li.Bombs is int lb) lim.MaxBombs = lb;
            if (li.Arrows is int la) lim.MaxArrows = la;
            n++; prizes++;
        }
        if (db.Credits is { Empty: false } cr)
        {
            foreach (int sc in cr.Skip ?? Array.Empty<int>()) if (sc is >= 0 and < 16) Game.Story.Credits.SkipScene((CreditsScene)sc);
            foreach (var (key, c) in cr.Captions ?? new()) if (int.TryParse(key, out int sc) && sc is >= 0 and < 16) Game.Story.Credits.SetCaption((CreditsScene)sc, c.Title, c.Name);
            if (cr.Staff is { Length: > 0 } staff) Game.Story.Credits.SetStaffRoll(staff);
            n++;
        }
        if (db.Drops is { Empty: false } dr)
        {
            static byte[] Merge(int[] own, Func<int, byte> game, int count) =>
                own == null || own.All(v => v < 0) ? null : Enumerable.Range(0, count).Select(i => i < own.Length && own[i] >= 0 ? (byte)own[i] : game(i)).ToArray();
            var fn = Game.Items.Functions;
            fn.DropChances = Merge(dr.Chances, fn.OriginalDropChance, 7);
            fn.SecretItems = Merge(dr.Secrets, i => fn.OriginalSecretItem(i + 1), 22);
            fn.DigPrizes = Merge(dr.Dig, fn.OriginalDigPrize, 4);
            if (dr.Outdoor is int od) fn.OutdoorSecretChance = od;
            n++; prizes++;
        }
        if (db.ItemPictures is { Count: > 0 } ip)
        {
            foreach (var (key, f) in ip)
                if (Number(key) is int r && r is >= 0 and <= 0x4b && File.Exists(Path.Combine(folder, f)))
                    Game.Items.SetHeldPicture((ReceiptId)r, Path.Combine(folder, f));
            n++;
        }
        if (db.Variants is { Count: > 0 } vs)
        {
            SpriteVariant.ClearAll();
            var own = new Dictionary<int, SpriteVariant>();
            foreach (var (key, v) in vs)
                if (int.TryParse(key, out int id) && v.Base is >= 0 and <= 0xF2)
                {
                    var made = own[id] = new SpriteVariant((SpriteId)v.Base) { Health = v.Health, ContactDamage = v.Damage, PrizePack = v.Prize, Speed = v.Speed, Colors = v.Colors };
                    if (v.Look != null && DatabaseLook.Make(v.Look, folder, v.Base) is { } vl) { made.Look = vl; looks++; }
                }
            foreach (var (place, id) in db.Placed ?? new())
            {
                var p = place.Split(':');
                if (p.Length != 4 || !own.TryGetValue(id, out var variant) || !int.TryParse(p[1], System.Globalization.NumberStyles.HexNumber, null, out int at)
                    || !int.TryParse(p[2], out int px) || !int.TryParse(p[3], out int py)) continue;
                if (p[0] == "r") variant.PlaceInRoom((RoomId)at, px, py);
                else if (p[0] == "a") variant.PlaceInArea((AreaId)at, px, py);
            }
            n++;
        }
        if (db.Gifts is { Count: > 0 } gifts)
        {
            foreach (var (key, v) in gifts)
            {
                var parts = key.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[0], System.Globalization.NumberStyles.HexNumber, null, out int t) && int.TryParse(parts[1], System.Globalization.NumberStyles.HexNumber, null, out int it)
                    && t is >= 0 and < 0x100 && it is >= 0 and <= 0x4b && v is >= 0 and <= 0x4b)
                    Game.Items.SetGift((SpriteId)t, (ReceiptId)it, (ReceiptId)v);
            }
            n++;
        }
        if (db.DungeonNames is { Count: > 0 } dn)
        {
            foreach (var (key, v) in dn) if (int.TryParse(key, out int d) && d is >= 0 and < 14 && !string.IsNullOrWhiteSpace(v)) Game.World.Dungeons[(DungeonId)d].Name = v;
            n++;
        }
        foreach (var (key, v) in db.DungeonPrizes ?? new())
        {
            var parts = v.Split(' ');
            if (!int.TryParse(key, out int d) || parts.Length != 2 || !int.TryParse(parts[1], out int num)) continue;
            Game.World.Dungeons[(DungeonId)d].Prize = parts[0] == "pendant" ? DungeonPrize.Pendant(num) : DungeonPrize.Crystal(num);
            n++; prizes++;
        }
        if (db.Start is { Empty: false } st)
        {
            var nf = Game.Story.NewFile;
            nf.Hearts = st.Hearts; nf.Magic = st.Magic; nf.Rupees = st.Rupees; nf.Bombs = st.Bombs; nf.Arrows = st.Arrows;
            foreach (var (k, v) in st.Items ?? new()) if (Enum.TryParse<ItemId>(k, out var it)) nf.SetItem(it, v);
            foreach (var (k, v) in st.Equipment ?? new()) if (Enum.TryParse<Equipment>(k, out var eq)) nf.SetEquipment(eq, v);
            for (int i = 0; st.Bottles != null && i < 4 && i < st.Bottles.Length; i++) nf.SetBottle(i, (BottleContent)Math.Clamp(st.Bottles[i], 0, 8));
            if (st.Progress is int pr) nf.Progress = (StoryProgress)pr;
            if (st.StartingPoint is int stp && stp >= 0 && stp < Game.Story.StartingPointCount)
            {
                if (st.Progress is > 0) nf.StartingPoint = stp;
                else if (stp > 0) Game.Story.FirstStart = stp;
            }
            n++; prizes++;   // (the hooks give it to the game)
        }
        if (db.Link?.Gloves is { Length: 2 } g)
        {
            static uint Rgb(int c) => (uint)((c & 31) << 19 | (c >> 5 & 31) << 11 | (c >> 10 & 31) << 3);
            Game.Graphics.Link.SetGloveColors(Rgb(g[0]), Rgb(g[1]));
            n++;
        }
        if (db.Link?.Speeds is { Length: > 0 } speeds) { Game.Link.Speeds.Table = speeds; n++; }
        if (db.Link is { } lk && (lk.BeamFrom != null || lk.BeamAnyHealth))
        {
            Game.Items.Functions.SwordBeamFrom = lk.BeamFrom;
            Game.Items.Functions.SwordBeamAtAnyHealth = lk.BeamAnyHealth;
            n++; prizes++;
        }
        // the areas' tiles after their event (the game reads them itself: no hooks)
        if (db.World?.EventOverlays is { Count: > 0 } ov)
        {
            foreach (var (key, cells) in ov)
                if (Number(key) is int a && a is >= 0 and < 0x80 && cells != null)
                    Game.World.Areas[(AreaId)a].EventTiles = cells.Where(c => c is { Length: 3 } && c[0] is >= 0 and < 64 && c[1] is >= 0 and < 64).Select(c => (c[0], c[1], c[2])).ToList();
            n++;
        }
        if (db.World?.Graves is { } graves)
        {
            Game.World.Graves.Set(graves.Where(g => g is { Length: 3 }).Select(g => new Grave(g[0], g[1], (GraveKind)Math.Clamp(g[2], 0, 2))));
            n++;
        }
        if (db.World?.FluteIcons is { Length: 8 } icons && icons.All(i => i is { Length: 2 }))
        {
            for (int i = 0; i < 8; i++) Game.World.Map.SetFluteIcon(i, icons[i][0], icons[i][1]);
            n++;
        }
        if (db.World?.MapMarks is { Length: 9 } marks)
        {
            for (int step = 0; step < 9; step++)
                Game.World.Map.SetMarks(step, (marks[step] ?? Array.Empty<int[]>()).Where(m => m is { Length: 3 } && m[0] >= 0).Select(m => new MapMark(m[0], m[1], m[2])));
            n++;
        }
        if (db.World?.MapNames is { } names)
        {
            foreach (int w in new[] { 0, 1 })
                Game.World.Map.SetPlaceNames(w == 1, names.Where(m => m.World == w).Select(m => new MapPlaceName(m.X, m.Y, m.Name ?? "")));
            n++;
        }
        if (db.World?.MirrorBlocks is { Length: > 0 } blocks)
        {
            foreach (var b in blocks.Where(b => b is { Length: 2 })) Game.Rules.World.BlockMirror(b[0], b[1]);
            n++; prizes++;   // (the hooks answer the game)
        }
        if (n + looks > 0) Game.Log.Write("database", $"{FileName}: {n} numbers, {looks} looks");
        if (db.OwnItems is { Count: > 0 } ownItems)
            n += ProjectItems.Use(ownItems.Where(o => o.Id > 0).Select(o => new ProjectItems.Item
            {
                Number = o.Id, Label = o.Name, Does = o.Does ?? "", Common = o.Common, Magic = Math.Clamp(o.Magic, 0, 128),
                IconFile = string.IsNullOrEmpty(o.Icon) ? null : Path.Combine(folder, o.Icon),
            }).ToList());
        // the title screen: the database's choice, else the project's (an empty project: its name; the real game: the game's)
        var project = WorldBook.Beside(assetsFile);
        string title = db.Project?.Title is { Length: > 0 } chosen ? chosen : project.Kind == ProjectKind.Empty && !project.IsEmpty ? "simple" : "game";
        ProjectTitle.Use(title, string.IsNullOrWhiteSpace(project.Name) ? "My game" : project.Name, db.Project?.TitlePicture is { Length: > 0 } tp ? Path.Combine(folder, tp) : null);
        // a game data changed by the editor (rom.json's edited): its sprites may be anywhere, each brings what it needs
        bool edited = Edited(assetsFile);
        if (edited || looks > 0) Game.Graphics.FitSprites(OriginalData(assetsFile));
        return looks > 0 || prizes > 0 || edited;   // (a prize pack is given to each new sprite by the hooks)
    }

    /// <summary>The original game data an edited one was made from (rom.json's base, followed back), or null.</summary>
    public static string OriginalData(string assetsFile)
    {
        string dir = Path.GetDirectoryName(Path.GetFullPath(assetsFile));
        for (int depth = 0; depth < 16 && dir != null; depth++)
        {
            string json = Path.Combine(dir, "rom.json");
            if (!File.Exists(json)) return null;
            string next = null; bool edited = false;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(json));
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    if (string.Equals(p.Name, "edited", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.True) edited = true;
                    if (string.Equals(p.Name, "base", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String) next = p.Value.GetString();
                }
            }
            catch { return null; }
            if (!edited) return Path.Combine(dir, "zelda3_assets.dat");
            if (string.IsNullOrEmpty(next)) return null;
            dir = Path.Combine(Path.GetDirectoryName(dir) ?? "", next);
        }
        return null;
    }

    /// <summary>The game data was changed by the editor (its rom.json says edited).</summary>
    public static bool Edited(string assetsFile)
    {
        try
        {
            string path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "", "rom.json");
            if (!File.Exists(path)) return false;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            foreach (var p in doc.RootElement.EnumerateObject())
                if (string.Equals(p.Name, "edited", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.True) return true;
        }
        catch { }
        return false;
    }
}
