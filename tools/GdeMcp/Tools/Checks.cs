using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace GdeMcp;

/// <summary>
/// The world's data held against the types the editor reads it with: a key it would drop, a name or a number that stands for nothing, a file
/// that is not there, an attack plan, a route or a command the game would skip. data_set refuses what is new of it, world_check tells all.
/// </summary>
internal static class Checks
{
    private static Triforge.Editor.Views.MainWindow W => WorldHost.W;
    private static readonly JsonSerializerOptions s_named = new() { Converters = { new JsonStringEnumConverter() } };
    internal const string PlanRanges = " Ranges: Loops 0-99, Range 0-4096; Windup, Recovery 0-600, Duration 1-1800, Interval 1-600, Life 1-900; Angle, Rotation -360 to 360, Arc 0-360, Count 1-64; Speed 1-127, Acceleration -8 to 8, Curve -12 to 12, Radius 1-12, Damage 0-64 (8 a heart), Color 0-4;"
        + " Reach 8-160, Width 2-64, Travel 0-192, SpeedVariation 0-126, OrbitRadius 8-160, OrbitSpeed -20 to 20. Tactic 0-11, its Speed 1-127, Distance 16-2048, Sight 0-4096. true or false: a phase's Off (left out), Shielded, MailHelps (less in a better mail), a plan's ControlsActor (it stops its own moves), ReachesGround (an enemy in the air strikes Link on the ground).";

    internal static Type Root(string part) => part switch { "world" => typeof(WorldBook), "events" => typeof(EventBook), "rooms" => typeof(RoomBook), "objects" => typeof(DecorBook), _ => typeof(GameDatabase) };

    // ---------------------------------------------------------------- the types

    internal sealed record Field(string Name, Type Type);
    private static readonly Dictionary<Type, List<Field>> s_fields = new();

    /// <summary>A type's keys as its JSON has them.</summary>
    internal static List<Field> Fields(Type t)
    {
        if (s_fields.TryGetValue(t, out var l)) return l;
        return s_fields[t] = t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0 && (p.GetMethod?.IsPublic == true || p.GetCustomAttribute<JsonIncludeAttribute>() != null) && p.GetCustomAttribute<JsonIgnoreAttribute>() is not { Condition: JsonIgnoreCondition.Always } && p.Name != "EqualityContract")
            .Select(p => new Field(p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? p.Name, p.PropertyType)).ToList();
    }

    internal static Type Map(Type t) => t == null ? null : t.GetInterfaces().Prepend(t).FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDictionary<,>))?.GetGenericArguments()[1];
    internal static Type List(Type t) => t == null || t == typeof(string) || t == typeof(byte[]) || Map(t) != null ? null : t.IsArray ? t.GetElementType() : t.GetInterfaces().Prepend(t).FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];
    private static bool Any(Type t) => t == null || t == typeof(object) || t == typeof(JsonElement) || typeof(JsonNode).IsAssignableFrom(t);
    internal static bool Leaf(Type t) => (Nullable.GetUnderlyingType(t) ?? t) is var u && (u.IsPrimitive || u.IsEnum || u == typeof(string) || u == typeof(byte[]) || u == typeof(decimal));

    /// <summary>What a place of the data holds, in a few words.</summary>
    internal static string Shape(Type t) => Any(t) ? "anything" : Leaf(t) ? Kind(t) : Map(t) is { } v ? $"entries by key, each {(Leaf(v) ? Kind(v) : "{" + string.Join(", ", Fields(v).Select(f => f.Name)) + "}")}" : List(t) is { } e ? $"a list, each {(Leaf(e) || List(e) != null ? Kind(e) : "{" + string.Join(", ", Fields(e).Select(f => f.Name)) + "}")}" : "{" + string.Join(", ", Fields(t).Select(f => f.Name)) + "}";
    private static string Kind(Type t) => (Nullable.GetUnderlyingType(t) ?? t) is var u && u.IsEnum ? string.Join("/", Enum.GetNames(u)) : u == typeof(bool) ? "true/false" : u == typeof(string) || u == typeof(byte[]) ? "a text" : List(u) != null ? "a list" : "a number";

    /// <summary>A key as its type writes it.</summary>
    internal static Field Key(Type t, string key, string at)
    {
        var all = Fields(t);
        if (all.FirstOrDefault(f => f.Name.Equals(key, StringComparison.OrdinalIgnoreCase)) is { } there) return there;
        string here = at == "" ? "" : at + "/";
        var near = Choices.Near(key, all.Select(f => f.Name), 2);
        string other = at != "" ? null : new[] { "world", "events", "rooms", "objects", "database" }.FirstOrDefault(p => Root(p) != t && Fields(Root(p)).Any(f => f.Name.Equals(key, StringComparison.OrdinalIgnoreCase)));
        throw new ToolException($"{(at == "" ? "This part" : at)} has no \"{key}\"" + (near.Count > 0 ? $": did you mean {string.Join(" or ", near.Select(n => $"{here}{n}{(List(all.First(f => f.Name == n).Type) != null ? $" (a list: {here}{n}/0)" : "")}"))}?" : other != null ? $": it is in the part \"{other}\"." : ".") + $" There are: {string.Join(", ", all.Select(f => f.Name))}.");
    }

    // ---------------------------------------------------------------- what stands for something

    private static Choices.Names Numbers(Type of, string key) => (of?.Name, key) switch
    {
        ("EnemyAttackPhase", "Shot") => Choices.PlanShots, ("EnemyCombatSettings", "Tactic") => Choices.Tactics, ("ShopData", "wares") => Choices.Wares, ("VariantData", "base") => Choices.Sprites, ("SpriteNumbers" or "VariantData", "damage") => Choices.Hurts,
        ("EventPage", "Item") => new(Choices.Items.All.Prepend((-1, "no condition"))), ("EventPage", "Sprite") => new(Choices.Sprites.All.Prepend((-1, "none"))), ("EventPage", "EnemyVariant") => Choices.Looks,
        ("BookMap" or "BookRoom", "Music") => Choices.Music, ("BookMap", "Weather") => Choices.Weathers, ("StartData", "progress") => Choices.Progress, ("StartData", "bottles") => Choices.Bottles, ("GameDatabase", "gifts") => Choices.Receipts,
        ("DropsData", "secrets" or "dig") or ("GameDatabase", "prizePacks") => new(Choices.Sprites.All, false), ("CreditsData", "skip") => Choices.Scenes, _ => null,
    };

    private static string[] Words(Type of, string key) => (of?.Name, key) switch
    {
        ("VariantData", "traits") => EventCombat.Traits, ("OwnItemData", "does") => new[] { "", "effect", "arrow", "bomb", "firerod", "icerod", "somaria", "blast", "common" }, ("ItemEffect", "Element") => ItemEffectArt.All.Select(m => m.Id).ToArray(),
        ("ItemEffect", "Status") => new[] { "burning", "frozen", "slowed", "shocked", "poisoned" }, ("SystemData", "title") => new[] { "", "game", "simple", "picture" }, ("EventPage", "SelfSwitch") => new[] { "", "A", "B", "C", "D" }, ("StoryGate", "Rule") => Enum.GetNames<StoryRule>(),
        ("GameDatabase", "dungeonPrizes") => Enumerable.Range(1, 3).Select(i => $"pendant {i}").Concat(Enumerable.Range(1, 7).Select(i => $"crystal {i}")).ToArray(), _ => null,
    };

    // the keys of the entries: by number ("2", "0x08") or by name
    private static (Choices.Names All, string Write)? Keys(Type of, string key) => (of?.Name, key) switch
    {
        ("GameDatabase", "hud") => (Choices.Hud, null), ("StartData", "items") => (Choices.Items, null), ("StartData", "equipment") => (Choices.Gear, null), ("GameDatabase", "music") => (Choices.Music, "0"), ("GameDatabase", "sounds" or "soundVolumes") => (Choices.Sounds, "0x{0:X3}"),
        ("GameDatabase", "sprites") => (Choices.Sprites, "0x{0:X2}"), ("GameDatabase", "effects") => (Choices.Effects, "0x{0:X2}"), ("GameDatabase", "itemNames" or "itemPictures") => (Choices.Receipts, "0x{0:X2}"), ("GameDatabase", "dungeonNames" or "dungeonPrizes") => (Choices.Dungeons, "0"), ("CreditsData", "captions") => (Choices.Scenes, "0"), _ => null,
    };

    /// <summary>An entry's key as the data has it; one that stands for nothing is refused.</summary>
    internal static string Entry(Type of, string prop, string key, string at)
    {
        if (Keys(of, prop) is not { } k) return key;
        if (k.Write == null) return k.All.Find(key) is { } n ? k.All.Name(n) : throw new ToolException($"{at}: there is no \"{key}\"{Choices.Meant(key, k.All.All.Select(x => x.Name))} There are: {string.Join(", ", k.All.All.Select(x => x.Name))}.");
        if (Choices.Number(key) is { } m && (k.All.Has(m) || !k.All.Closed) || (k.All.Find(key) is { } f && (m = f) == f)) return k.Write == "0" ? m.ToString() : string.Format(k.Write, m);
        throw new ToolException($"{at}: there is no \"{key}\"{Choices.Meant(key, k.All.All.Select(x => x.Name))} A key is a number, written {(k.Write == "0" ? "\"2\"" : "\"" + string.Format(k.Write, k.All.All[^1].N) + "\"")}, or its name (game_list has them).");
    }

    // ---------------------------------------------------------------- files

    private static readonly string[] kSound = { ".ogg", ".mp3", ".wav" }, kPicture = { ".png" };
    private static string[] File_(Type of, string key) => (of?.Name, key) switch { ("MusicFile", "file") or ("GameDatabase", "sounds") => kSound, ("GameDatabase", "itemPictures") or ("OwnItemData", "icon") or ("SystemData", "titlePicture") or ("LookData", "picture") => kPicture, _ => null };

    /// <summary>A file of one's own, given by its path from the server's root (or whole).</summary>
    internal static string Own(string path) { try { return Project.InsideRoot(path) is var p && File.Exists(p) ? p : null; } catch (Exception e) when (e is ToolException or ArgumentException or NotSupportedException or IOException) { return null; } }

    /// <summary>The database's files: what the editor holds them as, saved or not.</summary>
    internal static HashSet<string> Files()
    {
        var g = WorldHost.Run(() => W.RemoteDatabase());
        var d = g.Database();
        var l = new List<(string Name, string From)>();
        foreach (var (k, m) in d.Music ?? new()) l.Add((m.File, g.Music.GetValueOrDefault(int.Parse(k)).File));
        foreach (var (k, f) in d.Sounds ?? new()) l.Add((f, g.Sounds.GetValueOrDefault(GameDatabase.Number(k) ?? -1)));
        foreach (var (k, f) in d.ItemPictures ?? new()) l.Add((f, g.More.ItemPictures.GetValueOrDefault(GameDatabase.Number(k) ?? -1)));
        foreach (var o in d.OwnItems ?? new()) if (o.Icon != null) l.Add((o.Icon, g.More.OwnItems.First(x => x.Id == o.Id).Icon));
        if (d.Project?.TitlePicture != null) l.Add((d.Project.TitlePicture, g.More.TitlePicture));
        return l.Where(f => f.Name != null && File.Exists(f.From)).Select(f => f.Name).Concat(Looks(d)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    // (an own look's pictures are in the editor's memory: always there)
    private static IEnumerable<string> Looks(GameDatabase d) => d.Sprites.Values.Select(s => s.Look).Concat(d.Effects.Values.Select(e => e.Look)).Concat((d.Variants ?? new()).Values.Select(v => v.Look)).Where(l => l != null).Select(l => l.Picture);

    // ---------------------------------------------------------------- the walk

    /// <summary>What is wrong at a place. Lost: a key no type has, which the next save drops.</summary>
    internal sealed record Wrong(string At, string Text, bool Lost = false);

    internal sealed class Walk(string part, HashSet<string> files, IReadOnlyDictionary<string, EnemyAttackPlan> patterns, bool look = false)
    {
        public readonly List<Wrong> Bad = new();
        /// <summary>What is well, but worth a word; null when only looked at (nothing is taken in, nothing put right then).</summary>
        public readonly List<string> Notes = look ? null : new();
        private void Say(string at, string text) => Bad.Add(new(at, text));
        // (the database and the objects write an enum as its number, the others by its name)
        private bool ByNumber => part is "database" or "objects";

        /// <summary>A value as the data has it: keys and names in their right spelling, names of numbers as the numbers.</summary>
        public JsonNode Go(JsonNode v, Type t, string at, Type of, string key)
        {
            if (v == null || Any(t)) return v?.DeepClone();
            t = Nullable.GetUnderlyingType(t) ?? t;
            if (Leaf(t)) return One(v, t, at, of, key);
            if (Map(t) is { } each)
            {
                if (v is not JsonObject d) { Say(at, $"entries by key are wanted: {Shape(t)}"); return v.DeepClone(); }
                var r = new JsonObject();
                foreach (var (k, x) in d)
                {
                    string name = k;
                    try { name = Entry(of, key, k, at); } catch (ToolException e) { Bad.Add(new($"{at}/{k}", e.Message, true)); }
                    r[name] = Go(x, each, $"{at}/{name}", of, key);
                }
                return r;
            }
            if (List(t) is { } item)
            {
                if (v is not JsonArray l) { Say(at, $"a list is wanted: {Shape(t)}"); return v.DeepClone(); }
                if (item == typeof(EventCommand)) return EventTools.CommandList(l, "", Notes, (n, text) => Say($"{at}/{n - 1}", text));
                if ((of?.Name, key) == ("EventPage", "Route"))
                    try { return new JsonArray(EventTools.Route(l.Select(x => (string)x), false, "Route", look).Select(x => (JsonNode)x).ToArray()); } catch (Exception e) when (e is ToolException or InvalidOperationException) { Say(at, e.Message); return v.DeepClone(); }
                return new JsonArray(l.Select((x, i) => Go(x, item, $"{at}/{i}", of, key)).ToArray());
            }
            if (v is not JsonObject o) { Say(at, $"an object is wanted: {Shape(t)}"); return v.DeepClone(); }
            if (t == typeof(EventCommand)) { var c = EventTools.CommandList(new JsonArray(v.DeepClone()), "", Notes, (_, text) => Say(at, text), false); return c.Count == 1 ? c[0].DeepClone() : v.DeepClone(); }
            var made = new JsonObject();
            foreach (var (k, x) in o)
            {
                Field f;
                try { f = Key(t, k, at); } catch (ToolException e) { Bad.Add(new(at == "" ? k : $"{at}/{k}", e.Message, true)); made[k] = x?.DeepClone(); continue; }
                made[f.Name] = Go(x, f.Type, at == "" ? f.Name : $"{at}/{f.Name}", t, f.Name);
            }
            try
            {
                if (t == typeof(EnemyCombatSettings) && made.Deserialize<EnemyCombatSettings>(s_named).Problem(patterns) is { } p) Say(at, p.TrimEnd('.') + "." + (p.Contains("range") ? PlanRanges : p.Contains("reusable") ? $" There are: {string.Join(", ", patterns.Keys.DefaultIfEmpty("none"))}." : ""));
                if (t == typeof(EnemyAttackPlan) && of != typeof(EnemyCombatSettings) && made.Deserialize<EnemyAttackPlan>(s_named).Problem() is { } q) Say(at, q.TrimEnd('.') + "." + (q.Contains("range") ? PlanRanges : q.Contains("phases") ? $" A phase: {Shape(typeof(EnemyAttackPhase))}." : ""));
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException) { if (Bad.Count == 0) Say(at, e.Message); }
            return made;
        }

        private JsonNode One(JsonNode v, Type t, string at, Type of, string key)
        {
            var kind = v.GetValueKind();
            string s = kind == JsonValueKind.String ? (string)v : null;
            if (kind is JsonValueKind.Object or JsonValueKind.Array) { Say(at, $"{Kind(t)} is wanted"); return v.DeepClone(); }
            if (t.IsEnum)
            {
                bool flags = t.GetCustomAttribute<FlagsAttribute>() != null;
                string names = string.Join(", ", Enum.GetNames(t));
                if (s == null) { if (kind != JsonValueKind.Number || !flags && !(Choices.Number(v) is { } d && Enum.GetValues(t).Cast<object>().Any(x => Convert.ToDouble(x) == d))) Say(at, $"{v.ToJsonString()} is none of them: {names}"); return v.DeepClone(); }
                if (Choices.Number(s) == null && Enum.TryParse(t, flags ? s : s.Replace(" ", "").Replace("-", ""), true, out object e)) return ByNumber ? Convert.ToInt64(e) : e.ToString();
                Say(at, $"\"{s}\" is none of them{Choices.Meant(s, Enum.GetNames(t))} {names}");
                return v.DeepClone();
            }
            if (t == typeof(string) || t == typeof(byte[]))
            {
                if (s == null) { Say(at, "a text is wanted"); return v.DeepClone(); }
                if (Words(of, key) is { } words && !s.Contains('.'))
                    if (words.FirstOrDefault(w => Choices.Plain(w) == Choices.Plain(s)) is { } w) return w; else Say(at, $"there is no \"{s}\"{Choices.Meant(s, words)} There are: {string.Join(", ", words.Where(x => x != ""))}");
                if ((of?.Name, key) == ("ScriptEvent", "Map") && s != "") try { return WorldTools.EventKey(v); } catch (ToolException e) { Say(at, e.Message); }
                if (File_(of, key) is { } ends && s != "")
                {
                    if (!ends.Contains(Path.GetExtension(s).ToLowerInvariant())) Say(at, $"\"{s}\": {string.Join(", ", ends)} is wanted");
                    else if (!files.Contains(s.Replace('\\', '/')) && !File.Exists(Path.Combine(W.RemoteFolder, GameDatabase.PicturesFolder, s))) { if (!look && Own(s) is { } own) return own; if (Path.IsPathRooted(s) && File.Exists(s)) return s; Say(at, $"there is no file \"{s}\". Give the path of a file of your own from the server's root ({Settings.Root}): it is taken in"); }
                }
                return v.DeepClone();
            }
            if (t == typeof(bool)) { if (kind is not (JsonValueKind.True or JsonValueKind.False)) Say(at, "true or false is wanted"); return v.DeepClone(); }
            var all = Numbers(of, key);
            if (s != null)
            {
                if (all?.Find(s) is { } n) return n;
                if (Choices.Number(s) is { } m) { v = JsonValue.Create(m); kind = JsonValueKind.Number; }
                else if ((of?.Name, key) == ("EnemyAttackPhase", "Damage") && Choices.Hearts(s) is { } h) return (int)Math.Round(h * 8);
                else if (key is "room" or "Room" or "area" && (s.StartsWith("room:") || s.StartsWith("area:"))) try { return WorldTools.MapOf(v).Id; } catch (ToolException e) { Say(at, e.Message); return v.DeepClone(); }
                else { Say(at, all != null ? $"there is no \"{s}\"{Choices.Meant(s, all.All.Select(x => x.Name))} {(all.All.Count > 130 ? "game_list has the names." : $"There are: {all.Tell()}")}" : $"a number is wanted, not \"{s}\""); return v.DeepClone(); }
            }
            if (kind != JsonValueKind.Number) { Say(at, "a number is wanted"); return v.DeepClone(); }
            if (all is { Closed: true } && Choices.Number(v) is { } i && !all.Has((int)i)) Say(at, $"{v.ToJsonString()} stands for nothing. {(all.All.Count > 130 ? "game_list has the numbers." : $"There are: {all.Tell()}")}");
            return v.DeepClone();
        }
    }

    internal static Dictionary<string, EnemyAttackPlan> Patterns(JsonNode database)
    {
        var r = new Dictionary<string, EnemyAttackPlan>();
        foreach (var (k, v) in database?["attackPatterns"] as JsonObject ?? new()) try { r[k] = v.Deserialize<EnemyAttackPlan>(s_named); } catch (Exception e) when (e is JsonException or InvalidOperationException) { r[k] = null; }
        return r;
    }

    /// <summary>All that is wrong in a part of the world's data.</summary>
    internal static List<Wrong> Part(string part, JsonNode root, HashSet<string> files, JsonNode database)
    {
        var w = new Walk(part, files, Patterns(database), true);
        w.Go(root, Root(part), "", null, null);
        return w.Bad;
    }

    /// <summary>A door that stands where no outer or middle wall of its room is (null: it is well).</summary>
    internal static string Door(RoomShape s, RoomDoor d)
    {
        if (d.Position > 11) return $"position {d.Position}: 0 to 11";
        int side = (int)d.Side & 3, layout = s.LayoutByte >> 2 & 7, at = RoomLook.DoorPlaces[side][d.Position] / 2, x = at % 64, y = at / 64;
        bool outer = side is 0 or 2 ? d.Position < 6 : d.Position > 5;
        // the walls in the middle: of the whole room, or of one half of it
        bool middle = side < 2 ? layout is 0 or 4 or 5 or 6 || layout == 2 && x < 32 || layout == 3 && x >= 32 : layout is 0 or 1 or 2 or 3 || layout == 5 && y < 32 || layout == 6 && y >= 32;
        return outer || middle ? null : $"a door of side {d.Side} at position {d.Position} stands in the middle of the room, where the layout \"{RoomTemplates.LayoutNames[layout]}\" has no wall: on the outer wall it is {(side is 0 or 2 ? "0 to 2" : "6 to 8")} (the middle one {(side is 0 or 2 ? 1 : 7)})";
    }

    /// <summary>The whole world, for world_check: each with its place in words.</summary>
    internal static List<string> World()
    {
        string data = WorldHost.Run(() => W.RemoteDatabaseJson());
        var database = JsonNode.Parse(data);
        var files = Files();
        var said = new List<string>();
        foreach (string part in new[] { "world", "events", "rooms", "objects", "database" })
        {
            var root = part == "database" ? database : JsonNode.Parse(DataTools.Json(part));
            var bad = Part(part, root, files, database);
            // written by hand: keys the editor left out as it read the file
            string file = Path.Combine(W.RemoteFolder, part switch { "world" => WorldBook.FileName, "events" => EventBook.FileName, "rooms" => RoomBook.FileName, "database" => GameDatabase.FileName, _ => DecorBook.FileName });
            if (File.Exists(file) && !W.RemoteUnsaved)
                try { bad.AddRange(Part(part, JsonNode.Parse(File.ReadAllText(file)), files, database).Where(b => b.Lost && !bad.Any(x => x.Text == b.Text)).ToList().Select(b => b with { Text = $"{b.Text} It does nothing, and the next save drops it" })); } catch (JsonException) { }
            said.AddRange(bad.Select(b => $"Data: {part}, {b.At}{Called(root, b.At)}: {Short(b.Text)}"));
        }
        foreach (var r in W.RemotePlaces.Rooms) foreach (var d in W.RemoteRooms.Get(r.Id).Doors.SelectMany(l => l)) if (Door(W.RemoteRooms.Get(r.Id), d) is { } p) said.Add($"Rooms: room {r.Id:X}{(string.IsNullOrEmpty(r.Name) ? "" : $" \"{r.Name}\"")}: {p} (room_set)");
        return said;
    }

    // (the whole world's list: what there is instead, only where it is short)
    private static string Short(string s)
    {
        int i = s.IndexOf(" There are: "), j = s.IndexOf(" It does nothing"), phase = s.IndexOf(" A phase: ");
        if (phase >= 0) return s[..phase];
        return i < 0 || s.Length - i < 200 ? s : s[..i] + (j > i ? s[j..] : "");
    }

    // (the names on the way to it: an event's, a map's)
    private static string Called(JsonNode o, string at)
    {
        var l = new List<string>();
        foreach (string s in at.Split('/'))
        {
            o = DataTools.Child(o, s);
            if (o is JsonObject d && (d["Name"] ?? d["name"]) is JsonValue n && n.TryGetValue(out string name) && name != "") l.Add((int?)(d["Id"] as JsonValue) is { } id ? $"{id} \"{name}\"" : $"\"{name}\"");
        }
        return l.Count == 0 ? "" : $" ({string.Join(", ", l)})";
    }
}
