using Triforge.Presentation.Ui;
using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A question the game asks of its main story. Each rule has the game's own answer (given with it); a mod may answer
/// it otherwise with <see cref="GameStory.SetRule"/>.
/// </summary>
public enum StoryRule
{
    /// <summary>The Master Sword can be drawn from its pedestal. The game's: Link has the three pendants.</summary>
    MasterSword = GameHost.kStoryMasterSword,
    /// <summary>Ganon's Tower opens (the crystals' cutscene on the mountain's top). The game's: Link has the seven crystals.</summary>
    GanonsTower = GameHost.kStoryGanonsTower,
    /// <summary>
    /// A game file loaded in the light world offers the spawn menu (house, sanctuary, mountain cave). The game's:
    /// once Zelda is at the sanctuary (step 2), unless the file was saved at the old man's cave.
    /// </summary>
    SpawnMenu = GameHost.kStorySpawnMenu,
    /// <summary>
    /// After a game over or a save and quit, Link stays in the dark world (else he is sent back to the light world).
    /// The game's: once Agahnim is beaten (step 3).
    /// </summary>
    DarkWorldRespawn = GameHost.kStoryDarkWorldRespawn,
    /// <summary>
    /// Link's sword (its cooldown, the dash's spin), his shield drawn and the Select menu work. The game's: once the
    /// story has begun (step 1, the uncle's sword).
    /// </summary>
    Equipment = GameHost.kStoryEquipment,
    /// <summary>
    /// A game over or a save and quit saves the game file (else, before the story begins, the file is loaded again as
    /// it was). The game's: once the story has begun (step 1).
    /// </summary>
    SaveOnDeath = GameHost.kStorySaveOnDeath,
    /// <summary>
    /// Entering a room tucks Link into his bed for the game's intro (Link's house dark, Zelda's call); without it the house is lit
    /// and Link stands at the starting point (take the uncle away too: <see cref="GameStory.HideNpc"/>). The game's:
    /// before the story begins (step 0) and until the uncle has left the house. Never with a <see cref="GameStory.FirstStart"/>
    /// of a mod's unless the mod answers this rule itself.
    /// </summary>
    Intro = GameHost.kStoryIntro,
    /// <summary>
    /// The rainy night: rain over the light world (and its sound indoors), the dark tint, the rain's music on the
    /// way to the castle. The game's: before Zelda is at the sanctuary (<see cref="GameStory.WorldStep"/> 0-1; Misery
    /// Mire's rain is its own).
    /// </summary>
    Rain = GameHost.kStoryRain,
    /// <summary>
    /// Link keeps his form in the dark world (else he is a bunny there, and after the mirror); the game's: he has the
    /// moon pearl. Answer it with another item, a mod's own state, or true for no bunny at all.
    /// </summary>
    MoonPearl = GameHost.kStoryMoonPearl,
    /// <summary>
    /// The barrier at the castle's tower lets Link through (still drawn, it no longer shocks nor pushes him back). The
    /// game's: Link has the Master Sword (he cuts it down); answered false, the game's barrier (the Master Sword still cuts it).
    /// </summary>
    CastleBarrier = GameHost.kStoryCastleBarrier,
}

/// <summary>
/// The main story's rules, starting points and ending: what the game decides from its story step today, a mod may
/// decide otherwise. Everything stays the game's own until a mod sets it (for every game file, until <see cref="Reset"/>);
/// a mod's own story state lives in its <see cref="ModFileData"/>.
/// <para>Starting points: where Link begins when a game file is loaded (the game's 0 Link's house, 1 the sanctuary,
/// 2 Zelda's cell, 3 the secret passage, 4 behind the castle's mantle, 5 the old man's cave, 6 the dark world's
/// mountain); mods add theirs after, made from an entrance (<see cref="AddStartingPoint"/>).</para>
/// </summary>
public sealed partial class GameStory
{
    /// <summary>The one GameStory (<c>Game</c> gives it).</summary>
    internal static readonly GameStory Instance = new();

    /// <summary>What the overworld holds at each step of the story.</summary>
    public StoryWorld World => StoryWorld.Instance;

    /// <summary>The ending's credits, piece by piece.</summary>
    public StoryCredits Credits => StoryCredits.Instance;

    private GameStory() { }

    /// <summary>The story's step in the game file: 0 the start, 1 the sword from the uncle, 2 Zelda rescued, 3 Agahnim beaten.</summary>
    public StoryProgress Progress { get => (StoryProgress)Ram.sram_progress_indicator; set => Ram.sram_progress_indicator = (byte)value; }

    private readonly Func<bool>[] s_rules = new Func<bool>[GameHost.kStoryRules];

    // The starting point tables (kStartingPoint_*) and the entrance tables they are made from, field by field.
    private readonly (string point, string entrance)[] kFields =
    {
        ("rooms", "rooms"), ("relativeCoords", "relativeCoords"), ("scrollX", "scrollX"), ("scrollY", "scrollY"),
        ("playerX", "playerX"), ("playerY", "playerY"), ("cameraX", "cameraX"), ("cameraY", "cameraY"),
        ("blockset", "blockset"), ("floor", "floor"), ("palace", "palace"), ("doorwayOrientation", "doorwayOrientation"),
        ("startingBg", "startingBg"), ("quadrant1", "quadrant1"), ("quadrant2", "quadrant2"),
        ("doorSettings", "doorSettings"), ("musicTrack", "musicTrack"),
    };

    // ---------------------------------------------------------------- rules

    /// <summary>
    /// Answers a story rule with the mod's own condition, asked each time the game needs it (keep it quick);
    /// null gives it back to the game.
    /// </summary>
    public void SetRule(StoryRule rule, Func<bool> condition)
    {
        s_rules[(int)rule] = condition;
        Refresh();
    }

    internal void Refresh() =>
        ModHost.Story.StoryRule = Array.Exists(s_rules, r => r != null) || ModHost.Story.FirstStartingPoint >= 0 || TitleScreen.Instance.StraightToFile != null ? Ask : null;

    /// <summary>The rule's answer now (the mod's condition, else the game's).</summary>
    public bool RuleHolds(StoryRule rule) => GameHost.StoryAnswer((int)rule, OriginalRuleHolds(rule));

    /// <summary>The game's own answer to a rule now.</summary>
    public bool OriginalRuleHolds(StoryRule rule) => rule switch
    {
        StoryRule.MasterSword => (link_which_pendants & 7) == 7,
        StoryRule.GanonsTower => (link_has_crystals & 0x7f) == 0x7f,
        StoryRule.SpawnMenu => !(sram_progress_indicator < 2 || which_starting_point == 5),
        StoryRule.DarkWorldRespawn => sram_progress_indicator >= 3,
        StoryRule.Equipment => Triforge.ZeldaGame.GearStory.CanFight,
        StoryRule.SaveOnDeath => sram_progress_indicator != 0,
        StoryRule.Intro => sram_progress_indicator == 0 && (sram_progress_flags & 0x10) == 0,
        StoryRule.Rain => GameHost.Story.WorldStep() < 2,
        StoryRule.MoonPearl => link_item_moon_pearl != 0,
        StoryRule.CastleBarrier => Triforge.ZeldaGame.GearStory.StorySword is >= 2 and < 0x80,
        _ => throw new ArgumentOutOfRangeException(nameof(rule)),
    };

    private int Ask(int rule)
    {
        var r = s_rules[rule];
        if (r == null)
            return rule == GameHost.kStoryIntro && ModHost.Story.FirstStartingPoint >= 0
                || rule == GameHost.kStorySpawnMenu && TitleScreen.Instance.StraightToFile != null ? 0 : -1;
        try { return r() ? 1 : 0; }
        catch (Exception e) { ModLog.Error(null, $"Story rule {(StoryRule)rule} failed", e); return -1; }
    }

    // ---------------------------------------------------------------- the world's step

    private Func<StoryProgress> s_worldStep;

    /// <summary>
    /// The step whose world the game shows, 0-3: the light and dark worlds' sprites (soldiers by day, none in the
    /// rain...), their sprite graphics and music (<see cref="GameStory.World"/>'s sets), the rain (unless
    /// <see cref="StoryRule.Rain"/> says otherwise), the signs' rain text, the guards' chase music. The game's: the
    /// story's step (0 start, 1 the uncle's sword, 2 Zelda at the sanctuary, 3 Agahnim beaten). Null gives it back.
    /// Asked whenever an area loads (keep it quick).
    /// </summary>
    public Func<StoryProgress> WorldStepRule
    {
        get => s_worldStep;
        set
        {
            s_worldStep = value;
            ModHost.Story.WorldStepOf = value == null ? null : AskWorldStep;
        }
    }

    /// <summary>The step whose world the game shows now (<see cref="WorldStepRule"/>'s, else the story's).</summary>
    public StoryProgress WorldStep => (StoryProgress)GameHost.Story.WorldStep();

    private int AskWorldStep()
    {
        try { return Math.Clamp((int)s_worldStep(), 0, 3); }
        catch (Exception e) { ModLog.Error(null, "Story.WorldStep failed", e); return sram_progress_indicator; }
    }

    // ---------------------------------------------------------------- starting points

    /// <summary>Number of starting points (the game's 7 and the mods').</summary>
    public int StartingPointCount => (int)Assets.GetAssetSize(Assets.kStartingPoint_rooms_idx) / 2;

    /// <summary>
    /// Adds a starting point made from an entrance (the game's or a mod's, <see cref="WorldRegistry.Entrances"/>): Link begins
    /// in its room, at its place, with its camera, floor, music and dungeon. Returns its id (7 and on, up to 255).
    /// </summary>
    public int AddStartingPoint(EntranceId entrance)
    {
        if ((int)entrance < 0 || (int)entrance >= EntranceRegistry.Instance.Count)
            throw new ArgumentOutOfRangeException(nameof(entrance));
        int n = StartingPointCount;
        if (n > 255)
            throw new InvalidOperationException("256 starting points at most");
        foreach (var (point, from) in kFields)
        {
            var src = GameData.Instance.Assets.Get("kEntranceData_" + from);
            var a = GameData.Instance.Assets.Get("kStartingPoint_" + point);
            int size = a.Length / n;
            var b = new byte[a.Length + size];
            a.CopyTo(b, 0);
            Array.Copy(src, (int)entrance * size, b, n * size, size);
            GameData.Instance.Assets.Replace("kStartingPoint_" + point, b);
        }
        var e = GameData.Instance.Assets.Get("kStartingPoint_entrance");
        var eb = new byte[e.Length + 1];
        e.CopyTo(eb, 0);
        eb[n] = (byte)(int)entrance;
        GameData.Instance.Assets.Replace("kStartingPoint_entrance", eb);
        if ((int)entrance >> 8 != 0)
            RoomStore.StartingPointEntranceHi[n] = (int)entrance >> 8;
        return n;
    }

    /// <summary>
    /// The current game file's starting point: where Link begins next time the file is loaded (as the game moves it:
    /// the sanctuary once Zelda is there...). Saved with the file.
    /// </summary>
    public int StartingPoint
    {
        get => which_starting_point;
        set => which_starting_point = (byte)CheckPoint(value);
    }

    /// <summary>
    /// Link begins again from his starting point, as when he goes on after a fall: the spawn menu if it is offered, else <see cref="StartingPoint"/>,
    /// its room loaded anew with the story as it is now. What he has and his health stay as they are, no fall is counted, nothing is saved. For a mod that
    /// changes the story once a game file has begun (after a choice on its screen), or that sends Link home. An achievement of the game's that the
    /// change alone fulfills (<see cref="Progress"/> set to Zelda's rescue...) is not given to the player.
    /// </summary>
    public void StartAgain()
    {
        Engine.Achievements.AchievementBook.StoryMoved();
        if (player_is_indoors != 0)
        {
            ZeldaGame.Dungeon.SaveDungeonKeys();
            ZeldaGame.Dungeon.Dungeon_FlagRoomData_Quadrants();
        }
        if (!GameHost.StoryAnswer(GameHost.kStoryDarkWorldRespawn, OriginalRuleHolds(StoryRule.DarkWorldRespawn)))
            savegame_is_darkworld = 0;
        music_control = 0xf1;   // (the music fades, as in the game's own ways back there)
        sound_effect_ambient = 5;
        ZeldaGame.Player.ResetSomeThingsAfterDeath((byte)dungeon_room_index);
        ZeldaGame.Sprite.Sprite_ResetAll();
        player_is_indoors = 0;
        mosaic_level = 0;
        death_var5 = 0;
        death_var4 = Math.Max((byte)1, link_health_current);   // (from a starting point, not from a door)
        nmi_load_bg_from_vram = 0;
        (main_module_index, submodule_index, subsubmodule_index) = (5, 0, 0);
    }

    /// <summary>What a new game file begins with: hearts, magic, rupees, Link's items and equipment (the game's own: null).</summary>
    public NewGameFile NewFile => NewGameFile.Instance;

    /// <summary>
    /// Where a game file whose story has not begun (step 0, starting point 0) starts: null, Link's bed and the game's
    /// intro; else a starting point (no intro: see <see cref="StoryRule.Intro"/>).
    /// </summary>
    public int? FirstStart
    {
        get => ModHost.Story.FirstStartingPoint < 0 ? null : ModHost.Story.FirstStartingPoint;
        set { ModHost.Story.FirstStartingPoint = value is int v ? CheckPoint(v) : -1; Refresh(); }
    }

    /// <summary>
    /// The spawn menu's starting points, top to bottom (the game's three: 0 house, 1 sanctuary, then the mountain
    /// cave). Its text (messages 0x184, 0x185 with the mirror) names them: change it with <see cref="TextRegistry"/>.
    /// Set three or four (null: the game's); four, with <see cref="SpawnMenuNames"/>: the menu becomes a taller box of
    /// four lines in the text box's look (the game's box holds three).
    /// </summary>
    public IReadOnlyList<int> SpawnMenu
    {
        get => Array.ConvertAll(ModHost.Story.SpawnMenu ?? kGameSpawnMenu, b => (int)b);
        set => SetSpawnMenu(value?.ToArray());
    }

    private void SetSpawnMenu(int[] points)
    {
        if (points == null || points.Length == 0) { ModHost.Story.SpawnMenu = null; ModHost.Story.SpawnMenuChoose = null; return; }
        if (points.Length is not (3 or 4))
            throw new ArgumentException("the spawn menu has three or four places", nameof(points));
        ModHost.Story.SpawnMenu = Array.ConvertAll(points, p => (byte)CheckPoint(p));
        ModHost.Story.SpawnMenuChoose = points.Length == 4 ? ChooseSpawn : null;
    }

    /// <summary>
    /// The four places' names in a four-place spawn menu, top to bottom; a null name: the engine's text
    /// (spawn.house, spawn.sanctuary, spawn.mountain; the fourth: none).
    /// </summary>
    public string[] SpawnMenuNames { get; set; } = { null, null, null, "" };

    private string SpawnMenuName(int i) =>
        SpawnMenuNames is { } n && i < n.Length && n[i] != null ? n[i]
        : i switch { 0 => EngineTexts.SpawnHouse, 1 => EngineTexts.SpawnSanctuary, 2 => EngineTexts.SpawnMountain, _ => "" };

    private int s_spawnChoice, s_spawnWait = -1;
    private ModImage s_spawnBox;
    private ModImage[] s_spawnLines;

    // Module 1B with four places (ModHost.Story.SpawnMenuChoose): the box drawn on the HUD layer (the only one shown
    // then), Up / Down move the arrow, A / B / X / Y / Start pick (as the game's three-line choice); -1 while choosing.
    private int ChooseSpawn()
    {
        if (s_spawnWait < 0)
        {
            s_spawnChoice = 0;
            s_spawnWait = 16;   // the press that closed the game over screen is not a choice
            s_spawnLines = new[] { 0, 1, 2, 3 }.Select(i => TextRegistry.Instance.Picture(SpawnMenuName(i))).ToArray();
            s_spawnBox = Box(Math.Max(132, 24 + s_spawnLines.Max(l => l.Width) + 12), 4 * 16 + 16);
        }
        byte y = (byte)(filtered_joypad_L & 0xc0 | filtered_joypad_H);
        if (s_spawnWait > 0) s_spawnWait--;
        else if ((y & 0xd0) != 0)
        {
            sound_effect_1 = 43;
            s_spawnWait = -1;
            return s_spawnChoice;
        }
        else if ((y & 12) != 0)
        {
            s_spawnChoice = (s_spawnChoice + ((y & 8) != 0 ? 3 : 1)) % 4;
            sound_effect_2 = 32;
        }
        int bx = (256 - s_spawnBox.Width) / 2, by = 64;
        GraphicsRegistry.Instance.DrawHud(s_spawnBox, 0, bx, by);
        for (int i = 0; i < 4; i++)
            GraphicsRegistry.Instance.DrawHud(s_spawnLines[i], 0, bx + 24, by + 8 + i * 16);
        if ((frame_counter & 16) == 0 || s_spawnWait > 0)
            GraphicsRegistry.Instance.DrawHud(s_arrow ??= TextRegistry.Instance.Picture(">"), 0, bx + 10, by + 8 + s_spawnChoice * 16);
        return -1;
    }

    private ModImage s_arrow;

    // The text box's look: a dark blue-black inside, a light double frame with rounded corners.
    private ModImage Box(int w, int h)
    {
        var px = new uint[w * h];
        uint fill = 0xff281010, light = 0xffe8e8e8, mid = 0xff9a9a9a;   // (0xAABBGGRR)
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int e = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
                bool corner = (x < 2 || x > w - 3) && (y < 2 || y > h - 3);
                if (corner) continue;
                px[y * w + x] = e == 0 ? mid : e == 1 ? light : e == 2 ? mid : fill;
            }
        return new ModImage(w, h, px);
    }

    private readonly byte[] kGameSpawnMenu = { 0, 1, 6 };

    private int CheckPoint(int p) =>
        p >= 0 && p < StartingPointCount ? p : throw new ArgumentOutOfRangeException(nameof(p), "a starting point");

    // ---------------------------------------------------------------- ending

    /// <summary>
    /// The room whose hole ends the game (Link falls into it: the Triforce room and the credits). The game's: room 0,
    /// where Ganon is beaten; null: no hole ends it.
    /// </summary>
    public RoomId? EndingRoom
    {
        get => ModHost.Story.EndingRoom < 0 ? null : (RoomId)ModHost.Story.EndingRoom;
        set => ModHost.Story.EndingRoom = value is RoomId id ? ((int)id >= 0 && (int)id <= RoomRegistry.Instance.Last ? (int)id : throw new ArgumentOutOfRangeException(nameof(value))) : -1;
    }

    /// <summary>Back to the game's rules, world step, events, characters, readings, spawn menu, first start, ending and file select (mods' starting points stay).</summary>
    public void Reset()
    {
        WorldStepRule = null;
        ResetEvents();
        Ending = null;
        FileChapter = null;
        Array.Clear(s_rules);
        ModHost.Story.StoryRule = null;
        ModHost.Story.SpawnMenu = null;
        ModHost.Story.FirstStartingPoint = -1;
        ModHost.Story.EndingRoom = 0;
    }
}
