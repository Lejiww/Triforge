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
                                int[] Seen = null, string SeenWorld = null, Dictionary<string, byte[]> Entrance = null);

    private static string PathOf(string statePath) => statePath + ".mods";

    internal static void Save(string statePath)
    {
        try { File.WriteAllText(PathOf(statePath), JsonSerializer.Serialize(Build())); }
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
        // every mod's latest state of the game file into its data first, as when the game saves it (Mod.OnSaving)
        foreach (var c in ModLoader.Contexts)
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
        var state = new State(ExtSpriteSlots.Snapshot(), ModSpriteRunner.Instance.SaveSlots(), ModLoader.CoreFileData.File,
                              ModLoader.FileStores.ToDictionary(d => d.Id, d => d.Export()),
                              RoomStore.Blocks.Select(b => new int[] { b.room, b.tile }).ToList(),
                              RoomStore.Torches.ToDictionary(kv => kv.Key.ToString("x"), kv => kv.Value),
                              RoomStore.EntranceHi, ExtAncillaSlots.Ancillae.Snapshot(), ExtAncillaSlots.Garnish.Snapshot(),
                              OwBigArea.SaveState(), DungBigRoom.SaveState(), ZeldaGame.DoorSlots.Snapshot(),
                              Entrance: EntranceRegistry.Instance.Record(RoomStore.Entrance));
        return state;
    }

    /// <summary>Puts back the mods' part of a state; false when the state has none (saved without mods).</summary>
    internal static bool Load(string statePath)
    {
        State state;
        DungBigRoom.LoadState(null);   // a mod's big room: none unless the state has one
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
        RoomRegistry.Instance.FlagsFromFileData();
        GameMap.Instance.FromFileData();
        RoomStore.ResetObjects();
        if (state.Blocks != null)
        {
            RoomStore.Blocks.Clear();
            foreach (var b in state.Blocks)
                RoomStore.Blocks.Add(((ushort)b[0], (ushort)b[1]));
        }
        if (state.Torches != null)
        {
            RoomStore.Torches.Clear();
            foreach (var (k, v) in state.Torches)
                RoomStore.Torches[Convert.ToInt32(k, 16)] = v;
        }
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
        if (!exact)
            ZeldaGame.OpenWorld.AfterStateLoad();   // the open world: the whole world's map built again for the place loaded
        return true;
    }
}
