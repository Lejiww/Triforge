using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Triforge.Api;
using Triforge.Engine.Achievements;
using Triforge.Engine.Settings;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;

namespace Triforge.Host;

// What the game and its mods are doing, as the log tells it.
internal static partial class BugLog
{
    // ---- what the game is doing (read on its thread)

    private static JsonArray Mods() => new(Modding.ModLoader.Entries.Select(e =>
    {
        var o = new JsonObject { ["id"] = e.Mod?.Id ?? Path.GetFileName(e.Folder), ["name"] = e.Mod?.Name, ["version"] = e.Mod?.Version?.ToString(), ["running"] = e.Loaded };
        if (!e.Loaded)
            o["problem"] = e.Problem;
        string settings = Path.Combine(e.Folder ?? "", "settings.json");
        if (e.Folder != null && File.Exists(settings))
            o["settings"] = Told(settings);
        return (JsonNode)o;
    }).ToArray());

    // What a mod keeps with the game file (a randomizer's seed...), to read: the small values, those not told yet or changed.
    // All of them are in the states.
    private static void ModsGameFiles()
    {
        foreach (var store in Modding.ModLoader.FileStores)
        {
            var kept = new JsonObject();
            foreach (var (name, value) in store.Export())
            {
                string raw = value.GetRawText(), key = store.Id + "\n" + name;
                if (s_told.TryGetValue(key, out string was) && was == raw)
                    continue;
                s_told[key] = raw;
                kept[name] = Small(JsonNode.Parse(raw), 0);
            }
            Mask(kept);
            if (kept.Count != 0)
                Tell("gameFile", o => { o["mod"] = store.Id; o["values"] = kept; });
        }
    }

    private static readonly Dictionary<string, string> s_told = new();

    // A mod's settings: as they are, but for what is the player's alone.
    private static JsonNode Told(string file)
    {
        JsonNode settings;
        try { settings = JsonNode.Parse(File.ReadAllText(file)); }
        catch (JsonException) { return "not read"; }
        Mask(settings);
        return settings?.ToJsonString().Length > kLongestSettings ? Small(settings, 0) : settings;
    }

    // A password, a key of the player's, the server he plays on: never in a file made to be shown.
    private static void Mask(JsonNode n)
    {
        if (n is JsonArray list)
            foreach (var item in list)
                Mask(item);
        if (n is not JsonObject o)
            return;
        foreach (string name in o.Select(kv => kv.Key).ToArray())
            if (kPrivate.Any(p => name.Contains(p, StringComparison.OrdinalIgnoreCase)) || name.EndsWith("Key", StringComparison.OrdinalIgnoreCase) && o[name]?.ToJsonString().Length > 14)
                o[name] = "(left out)";
            else
                Mask(o[name]);
    }

    private static readonly string[] kPrivate = { "password", "secret", "token", "server", "account", "email", "playername", "username", "slotname", "nickname" };

    // Its long texts and lists only counted, from the second level on.
    private static JsonNode Small(JsonNode n, int depth)
    {
        if (n is JsonValue && n.GetValueKind() == JsonValueKind.String && n.GetValue<string>() is { Length: > 300 } text)
            return $"({text.Length} characters)";
        if (n is JsonArray list && list.ToJsonString().Length > 400)
            return $"({list.Count} values)";
        if (n is not JsonObject o)
            return n?.DeepClone();
        if (depth > 0 && o.ToJsonString().Length > (depth == 1 ? 1_000_000 : 1500))
            return $"({o.Count} values)";
        var small = new JsonObject();
        foreach (var (name, value) in o)
            small[name] = Small(value, depth + 1);
        return small;
    }

    // The settings, but the files the player chose: their names only.
    private static JsonNode Options()
    {
        var o = JsonSerializer.SerializeToNode(SettingsStore.General, Json).AsObject();
        o.Remove(nameof(EngineSettings.NewGameDefaults));
        FileOnly(o[nameof(EngineSettings.Audio)], nameof(AudioSettings.MsuPath));
        FileOnly(o[nameof(EngineSettings.System)], nameof(SystemSettings.LinkGraphics));
        return o;
    }

    private static void FileOnly(JsonNode group, string name) =>
        group[name] = ((string)group[name] ?? "").TrimEnd('/', '\\').Split('/', '\\')[^1];

    // The place, Link and the game's state: the line of each second, and the start of "now".
    private static JsonObject Play()
    {
        var o = new JsonObject
        {
            ["frame"] = s_frame,
            ["time"] = Time(),
            ["module"] = Enum.GetName((GameModule)Ram.main_module_index) ?? Ram.main_module_index.ToString(),
            ["sub"] = Ram.submodule_index,
        };
        if (SettingsStore.CurrentFile == 0)   // (the title, the game files: Link is nowhere)
        {
            o["buttons"] = JoypadButtons.Names(s_buttons);
            return o;
        }
        o["place"] = GamePlaces.Current() ?? RoomName();
        if (Ram.player_is_indoors != 0)
            o["room"] = Hex(Ram.dungeon_room_index);
        else
            o["area"] = Hex(Ram.overworld_screen_index);
        o["x"] = Ram.link_x_coord;
        o["y"] = Ram.link_y_coord;
        o["link"] = Enum.GetName((LinkState)Ram.link_player_handler_state) ?? Ram.link_player_handler_state.ToString();
        o["hearts"] = Ram.link_health_current / 8.0;
        o["buttons"] = JoypadButtons.Names(s_buttons);
        return o;
    }

    // A house or a cave: "Link's House", "Fairy Cave 1", from the API's name of the room.
    private static string RoomName() =>
        Ram.player_is_indoors != 0 && Enum.GetName((RoomId)Ram.dungeon_room_index) is { } name ? s_words.Replace(name, " ").Replace("Links ", "Link's ") : null;

    private static readonly Regex s_words = new("(?<=[a-z])(?=[A-Z0-9])|(?<=[A-Z0-9])(?=[A-Z][a-z])", RegexOptions.CultureInvariant);

    /// <summary>What the player holds: the device used last.</summary>
    private static string Device() => TouchPad.Touching ? "touch" : InputDevice.IsController ? $"controller ({InputDevice.Style})" : "keyboard";

    /// <summary>The options that are not on their default: "Display.AspectRatio", its value.</summary>
    internal static IEnumerable<(string Name, string Value)> Changed()
    {
        var usual = JsonSerializer.SerializeToNode(new EngineSettings(), Json).AsObject();
        foreach (var (group, values) in Options().AsObject())
            foreach (var (name, value) in values.AsObject())
                if (name != nameof(SystemSettings.BugReportsTold) && !JsonNode.DeepEquals(value, usual[group][name]))
                    yield return ($"{group}.{name}", value?.ToString());
        var usualFile = JsonSerializer.SerializeToNode(new GameFileOptions(), Json).AsObject();
        foreach (var (name, value) in JsonSerializer.SerializeToNode(SettingsStore.Current, Json).AsObject())
            if (!JsonNode.DeepEquals(value, usualFile[name]))
                yield return ($"GameFile.{name}", value?.ToString());
    }

    /// <summary>The seed a randomizer keeps with the game file, null without one: "7Rx7PlehMr (its name)".</summary>
    internal static string Seed()
    {
        foreach (var store in Modding.ModLoader.FileStores)
            foreach (var (name, value) in store.Export())
                if (name == "Seed")
                {
                    if (value.ValueKind != JsonValueKind.Object)
                        return value.ValueKind == JsonValueKind.Null ? null : value.ToString();
                    string Of(string part) => value.TryGetProperty(part, out var v) && v.ValueKind is JsonValueKind.String or JsonValueKind.Number ? v.ToString() : "";
                    string hash = Of("Hash"), called = Of("Name");
                    return hash == "" ? called == "" ? null : called : called == "" ? hash : $"{hash} ({called})";
                }
        return null;
    }

    internal static JsonNode Now()
    {
        var o = Play();
        if (SettingsStore.CurrentFile == 0)
            return o;
        o["subsub"] = Ram.subsubmodule_index;
        o["entrance"] = Hex(Ram.which_entrance);
        o["facing"] = Ram.link_direction_facing switch { 0 => "Up", 2 => "Down", 4 => "Left", 6 => "Right", var d => d.ToString() };
        o["z"] = (short)Ram.link_z_coord;
        o["lowerLevel"] = Ram.link_is_on_lower_level != 0;
        o["held"] = Ram.flag_is_link_immobilized != 0;
        o["bunny"] = Ram.link_is_bunny != 0;
        o["message"] = Ram.dialogue_message_index;
        o["gameFile"] = SettingsStore.CurrentFile;
        o["heartsMost"] = Ram.link_health_capacity / 8.0;
        o["magic"] = Ram.link_magic_power;
        o["rupees"] = Ram.link_rupees_goal;
        o["keys"] = Ram.link_num_keys == 0xff ? null : Ram.link_num_keys;
        o["follower"] = Ram.follower_indicator;
        o["story"] = new JsonObject
        {
            ["progress"] = Ram.sram_progress_indicator, ["flags"] = Hex(Ram.sram_progress_flags), ["mapIcons"] = Ram.savegame_map_icons_indicator,
            ["darkWorld"] = Ram.savegame_is_darkworld != 0, ["pendants"] = Hex(Ram.link_which_pendants), ["crystals"] = Hex(Ram.link_has_crystals),
        };
        o["items"] = Items();
        o["sprites"] = Sprites();
        return o;
    }

    private static JsonObject Items() => new()
    {
        ["inHand"] = Ram.hud_cur_item,
        ["sword"] = Ram.link_sword_type, ["shield"] = Ram.link_shield_type, ["armor"] = Ram.link_armor,
        ["bow"] = Ram.link_item_bow, ["boomerang"] = Ram.link_item_boomerang, ["hookshot"] = Ram.link_item_hookshot,
        ["bombs"] = Ram.link_item_bombs, ["mushroom"] = Ram.link_item_mushroom, ["fireRod"] = Ram.link_item_fire_rod,
        ["iceRod"] = Ram.link_item_ice_rod, ["bombos"] = Ram.link_item_bombos_medallion, ["ether"] = Ram.link_item_ether_medallion,
        ["quake"] = Ram.link_item_quake_medallion, ["lamp"] = Ram.link_item_torch, ["hammer"] = Ram.link_item_hammer,
        ["flute"] = Ram.link_item_flute, ["net"] = Ram.link_item_bug_net, ["book"] = Ram.link_item_book_of_mudora,
        ["bottle"] = Ram.link_item_bottle_index, ["somaria"] = Ram.link_item_cane_somaria, ["byrna"] = Ram.link_item_cane_byrna,
        ["cape"] = Ram.link_item_cape, ["mirror"] = Ram.link_item_mirror, ["gloves"] = Ram.link_item_gloves,
        ["boots"] = Ram.link_item_boots, ["flippers"] = Ram.link_item_flippers, ["pearl"] = Ram.link_item_moon_pearl,
    };

    private static JsonArray Sprites()
    {
        var list = new JsonArray();
        for (int k = 0; k < 16; k++)
            if (Ram.sprite_state[k] != 0)
                list.Add(new JsonObject
                {
                    ["slot"] = k, ["type"] = Hex(Ram.sprite_type[k]), ["name"] = Enum.GetName((SpriteId)Ram.sprite_type[k]),
                    ["state"] = Ram.sprite_state[k], ["ai"] = Ram.sprite_ai_state[k], ["health"] = Ram.sprite_health[k],
                    ["x"] = Ram.sprite_x_lo[k] | Ram.sprite_x_hi[k] << 8, ["y"] = Ram.sprite_y_lo[k] | Ram.sprite_y_hi[k] << 8,
                });
        return list;
    }

    private static string Hex(int n) => "0x" + n.ToString("X2");
}
