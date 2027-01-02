using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The mods' part of a save state, in a file next to it (saveN.sav.mods): the mods' sprites (slots, types, ages,
/// data) and every mod's data of the game file at that moment. The game's own save state format is unchanged.
/// </summary>
internal static class ModStates
{
    private sealed record State(byte[] Slots, List<ModSpriteRunner.SlotState> Sprites, int File,
                                Dictionary<string, Dictionary<string, JsonElement>> FileData,
                                List<int[]> Blocks = null, Dictionary<string, ushort[]> Torches = null,
                                int EntranceHi = 0, byte[] Ancillae = null, byte[] Garnish = null, byte[] OwArea = null,
                                byte[] BigRoom = null, byte[] Doors = null, long Frame = -1, int PrevButtons = 0,
                                int[] Seen = null, string SeenWorld = null, Dictionary<string, byte[]> Entrance = null,
                                byte[] OpenWorldSprites = null, Dictionary<string, ushort[]> TorchHomes = null,
                                Dictionary<string, ushort> Pots = null, Dictionary<string, ushort> Beaten = null, Dictionary<string, ulong> MorePots = null,
                                ushort[] ChestPlaces = null, int[] Travel = null, LinkMoves.Kept Move = null,
                                List<TraitRunner.Kept> Traits = null, StatusRunner.KeptAll OnLink = null,
                                List<WaveRunner.Kept> Waves = null, RoomPlayRunner.Kept RoomPlay = null,
                                int[] PicturesFrom = null, List<ScoreRunner.Kept> Scores = null,
                                int[] MostHealth = null, List<ShopRunner.Kept> Bought = null, PerkRunner.KeptAll Perks = null,
                                Dictionary<string, int[]> Watches = null,
                                LootRunner.Kept[] Loot = null, WeaponRunner.Kept Weapons = null, CompanionRunner.KeptAll Companions = null, SpotRunner.Kept Spots = null, PuzzleRunner.Kept Puzzles = null, TileRegistry.LooseKept Loose = null,
                                List<FloorRunner.Kept> Floors = null, List<int[]> Ways = null, Dictionary<string, byte[]> Own = null,
                                int[] HeartsDue = null, Engine.Play.ComputerPlayers.One[] Computers = null, int[] Waits = null);

    private static string PathOf(string statePath) => statePath + ".mods";

    internal static void Save(string statePath)
    {
        try { File.WriteAllText(PathOf(statePath), JsonSerializer.Serialize(Build() with { Watches = PlayWatches.Keep() })); }
        catch (IOException ex) { ModLog.Write("states", $"cannot write {PathOf(statePath)}: {ex.Message}"); }
    }

    /// <summary>The mods' part of a state kept in memory (replays, network games): with the mods' frame count.</summary>
    internal static byte[] Capture()
    {
        var (seen, world) = ModHooks.SaveSeen();
        return JsonSerializer.SerializeToUtf8Bytes(Build() with { Frame = ModHooks.Frame, PrevButtons = ModHooks.PreviousButtons, Seen = seen, SeenWorld = world });
    }

    /// <summary>Puts back the mods' part of a state kept in memory; false when it has none.</summary>
    internal static bool Restore(byte[] part)
    {
        State state;
        DungBigRoom.LoadState(null);
        try { state = part == null ? null : JsonSerializer.Deserialize<State>(part); }
        catch (JsonException ex)
        {
            ModLog.Write("states", $"cannot read the mods' part of a state: {ex.Message}");
            return false;
        }
        if (state == null || !Apply(state, exact: true))
            return false;
        if (state.Frame >= 0)
            ModHooks.SetFrame(state.Frame, state.PrevButtons);
        ModHooks.RestoreSeen(state.Seen, state.SeenWorld);
        return true;
    }

    private static State Build()
    {
        // every mod's latest state of the game file into its data first, as when the game saves it (Mod.OnSaving); not between a
        // state loaded and Game.Events.Game.StateLoaded: the data is the state's, and the mods still hold what they had before it
        foreach (var c in ModHooks.StateLoadedWaits ? Array.Empty<ModContext>() : ModLoader.Contexts)
        {
            try { c.Mod.OnSaving(c.FileData); }
            catch (Exception ex) { ModLog.Error(c.Mod, "OnSaving", ex); }
        }
        RoomRegistry.Instance.FlagsToFileData();
        GameMap.Instance.ToFileData();
        LinkLimits.Instance.ToFileData();
        LinkBonusHealth.Instance.ToFileData();
        LinkWornGear.Instance.ToFileData();
        GameRandom.Instance.ToFileData();
        BottleHolds.Instance.ToFileData();
        PerkRunner.ToFileData();
        LootRunner.ToFileData();
        WeaponRunner.ToFileData();
        SpotRunner.ToFileData();
        QuestRunner.ToFileData();
        CompanionRunner.ToFileData();
        FloorRunner.ToFileData();
        var state = new State(ExtSpriteSlots.Snapshot(), ModSpriteRunner.Instance.SaveSlots(), ModLoader.CoreFileData.File,
                              ModLoader.FileStores.ToDictionary(d => d.Id, d => d.Export()),
                              RoomStore.SaveBlocks(), Hex(RoomStore.Torches),
                              RoomStore.EntranceHi, ExtAncillaSlots.Ancillae.Snapshot(), ExtAncillaSlots.Garnish.Snapshot(),
                              OwBigArea.SaveState(), DungBigRoom.SaveState(), ZeldaGame.DoorSlots.Snapshot(),
                              Entrance: EntranceRegistry.Instance.Record(RoomStore.Entrance),
                              OpenWorldSprites: ZeldaGame.OpenWorld.SaveSprites(), TorchHomes: Hex(RoomStore.TorchHomes),
                              Pots: Hex(RoomStore.ExtPots), Beaten: Hex(Ram.sprite_where_in_room.Ext), MorePots: Hex(RoomStore.MorePots),
                              ChestPlaces: RoomStore.ExtChestLocations.ToArray(), Travel: (int[])RoomStore.CurTravelHi.Clone(), Move: LinkMoves.Keep(), Traits: TraitRunner.Keep(),
                              OnLink: StatusRunner.KeepLink(), Waves: WaveRunner.Keep(), RoomPlay: RoomPlayRunner.Keep(),
                              PicturesFrom: ZeldaGame.RoomPictures.Save(), Scores: ScoreRunner.Keep(),
                              MostHealth: HealthRunner.Keep(), Bought: ShopRunner.Keep(), Perks: PerkRunner.Keep(),
                              Loot: LootRunner.Keep(), Weapons: WeaponRunner.Keep(), Companions: CompanionRunner.Keep(), Spots: SpotRunner.Keep(), Puzzles: PuzzleRunner.Keep(), Loose: TileRegistry.Instance.KeepLoose(), Floors: FloorRunner.Keep(), Ways: ZeldaGame.ExtWalk.Keep());
        return state with { Own = ModContext.KeptStates(), HeartsDue = HealthWatch.Keep(), Computers = Engine.Play.ComputerPlayers.Keep(), Waits = Waiting() };
    }

    // What waits for the room Link goes into, between two rooms: whose sprites are put there, whose tiles' behaviors; and that the sprites are
    // there already (a state loaded a moment before).
    private static int[] Waiting() => RoomRegistry.Instance.SpritesPending < 0 && TileRegistry.Instance.PendingRoom < 0 && !ModHooks.SpritesAreBack ? null
        : new[] { RoomRegistry.Instance.SpritesPending, TileRegistry.Instance.PendingRoom, ModHooks.SpritesAreBack ? 1 : 0 };

    /// <summary>The state's own, or nothing waits: never what waited in the game left (the next room's sprites came into the one loaded).</summary>
    internal static void PutBackWaiting(int[] waits)
    {
        (RoomRegistry.Instance.SpritesPending, TileRegistry.Instance.PendingRoom) = waits is { Length: >= 3 } ? (waits[0], waits[1]) : (-1, -1);
        ModHooks.SpritesAreBack = waits is { Length: >= 3 } && waits[2] != 0;
    }

    // by room, its number in hexadecimal in the file
    private static Dictionary<string, T> Hex<T>(IEnumerable<KeyValuePair<int, T>> of) => of?.ToDictionary(kv => kv.Key.ToString("x"), kv => kv.Value);
    private static Dictionary<int, T> Rooms<T>(Dictionary<string, T> of) => of?.ToDictionary(kv => Convert.ToInt32(kv.Key, 16), kv => kv.Value);
    private static void Put<T>(Dictionary<int, T> into, Dictionary<string, T> of)
    {
        into?.Clear();
        if (into != null && of != null)
            foreach (var (room, v) in Rooms(of))
                into[room] = v;
    }

    /// <summary>Puts back the mods' part of a state; false when the state has none (saved without mods).</summary>
    internal static bool Load(string statePath)
    {
        State state;
        DungBigRoom.LoadState(null);   // a mod's big room: none unless the state has one
        PlayWatches.Put(null);
        try
        {
            string p = PathOf(statePath);
            if (!File.Exists(p))
                return false;
            state = JsonSerializer.Deserialize<State>(File.ReadAllText(p));
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            ModLog.Write("states", $"cannot read the mods' part of {statePath}: {ex.Message}");
            return false;
        }
        PlayWatches.Put(state?.Watches);
        return state != null && Apply(state);
    }

    // exact: a state kept in memory, whose port additions' own state was put back as it was (PortState)
    private static bool Apply(State state, bool exact = false)
    {
        if (!ExtSpriteSlots.Restore(state.Slots))
            return false;
        ModSpriteRunner.Instance.RestoreSlots(state.Sprites ?? new());
        if (state.Ancillae == null || !ExtAncillaSlots.Ancillae.Restore(state.Ancillae))
            ExtAncillaSlots.Ancillae.Clear();
        if (state.Garnish == null || !ExtAncillaSlots.Garnish.Restore(state.Garnish))
            ExtAncillaSlots.Garnish.Clear();
        foreach (var d in ModLoader.FileStores)
            if (state.FileData != null && state.FileData.TryGetValue(d.Id, out var values))
                d.Import(state.File, values);
        FloorRunner.Remake(state.Floors);
        RoomRegistry.Instance.FlagsFromFileData();
        GameMap.Instance.FromState();
        RoomStore.RestoreObjects(state.Blocks, Rooms(state.Torches), Rooms(state.TorchHomes));
        // the mods' rooms since Link came into the dungeon: pots lifted, enemies beaten (none known in a state of before 1.0.6)
        Put(RoomStore.ExtPots, state.Pots);
        Put(RoomStore.MorePots, state.MorePots);
        Put(Ram.sprite_where_in_room.Ext, state.Beaten);
        // the room he is in: its chests past the game's 6, where its stairs and holes lead
        if (state.ChestPlaces != null)
        {
            RoomStore.ExtChestLocations.Clear();
            RoomStore.ExtChestLocations.AddRange(state.ChestPlaces);
        }
        if (state.Travel?.Length == RoomStore.CurTravelHi.Length)
            state.Travel.CopyTo(RoomStore.CurTravelHi, 0);
        else if (Ram.player_is_indoors != 0)
            RoomStore.LoadTravel(Ram.dungeon_room_index);
        ModWorldRegistry.Instance.Load();
        LinkLimits.Instance.FileStarted();
        LinkBonusHealth.Instance.FromFileData();
        LinkWornGear.Instance.FromFileData();
        BottleHolds.Instance.FromFileData();
        GameRandom.Instance.FileStarted();
        // the entrance Link came by (a death, the music of the way out): a mod's as this session has it
        int entrance = EntranceRegistry.Instance.Find(Ram.which_entrance | state.EntranceHi << 8, state.Entrance, Ram.dungeon_room_index);
        (Ram.which_entrance, RoomStore.EntranceHi) = ((byte)entrance, entrance >> 8);
        OwBigArea.LoadState(state.OwArea);   // a mod's area larger than 2 x 2: its whole map and window
        ZeldaGame.DoorSlots.Restore(state.Doors);   // a mod's room's door slots past the game's 16
        DungBigRoom.LoadState(state.BigRoom);   // a mod's big room: its parts' copies, its sprites' parts
        LinkMoves.PutBack(state.Move);
        TraitRunner.PutBack(state.Traits);
        StatusRunner.PutBackLink(state.OnLink);
        WaveRunner.PutBack(state.Waves);
        RoomPlayRunner.PutBack(state.RoomPlay);
        ScoreRunner.PutBack(state.Scores);
        HealthRunner.PutBack(state.MostHealth);
        HealthWatch.PutBack(state.HeartsDue);
        ShopRunner.PutBack(state.Bought);
        PerkRunner.PutBack(state.Perks);
        LootRunner.PutBack(state.Loot);
        WeaponRunner.PutBack(state.Weapons);
        ToolRunner.Clear();
        BlowRunner.Clear();
        SpotRunner.FromFileData();
        SpotRunner.PutBack(state.Spots);
        PuzzleRunner.PutBack(state.Puzzles);
        QuestRunner.FromFileData();
        FloorRunner.PutBack(state.Floors);
        CompanionRunner.PutBack(state.Companions);
        TileRegistry.Instance.PutBackLoose(state.Loose);
        PutBackWaiting(state.Waits);
        if (!exact || state.Ways != null)   // (an older state's are the port's own, put back already)
            ZeldaGame.ExtWalk.PutBack(state.Ways);
        ZeldaGame.RoomPictures.Restore(state.PicturesFrom);
        if (!exact)
            ZeldaGame.OpenWorld.AfterStateLoad(state.OpenWorldSprites);   // the open world: the whole world's map built again for the place loaded
        Engine.Play.ComputerPlayers.PutBack(state.Computers, owner => owner == "" || ModLoader.Contexts.Any(c => c.Mod.Id == owner));
        ModContext.PutBackStates(state.Own);   // (last: a mod may look at the game it is in)
        return true;
    }
}
