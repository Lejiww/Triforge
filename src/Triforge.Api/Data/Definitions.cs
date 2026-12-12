using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Content described in JSON, with no C#: every loaded mod's <c>Data/*.json</c> files are read once every mod is
/// loaded, applied through the API, and read again whenever one changes while the game runs (or a picture of the mod's
/// Content folder): what a file applied is undone first, so a file always gives what it says now.
/// <code>
/// {
///   "types":   { "Octorok": { "health": 12, "contactDamage": 3, "look": { "image": "Content/slime.png", "frameWidth": 16 },
///                             "behavior": { "chase": { "speed": 16 } } },
///                "Arrow":   { "look": { "image": "Content/bolt.png", "frameWidth": 8, "offsetX": -4 } } },
///   "enemies": { "Slime": { "health": 5, "contactDamage": 1, "look": { "image": "Content/slime.png", "frameWidth": 16 },
///                           "behavior": { "wander": { "speed": 8, "radius": 48 } } } },
///   "spawns":  [ { "room": "LinksHouse", "type": "Slime", "x": 120, "y": 140 }, { "area": "LinksHouse", "type": "Octorok", "x": 300, "y": 200 } ],
///   "texts":   { "SignLostWoods": "Ah, [Name]!" },
///   "engineTexts": { "pause.continue": "Back to it" },
///   "palettes": { "MainSprites": { "3": "#FF0000" } },
///   "sheets":  { "sprite Moldorm": { "image": "Content/sheet.png", "colors": ["#000000", "#202020", "..."] } }
/// }
/// </code>
/// See the modding reference ("JSON definitions") for every key.
/// </summary>
internal static class Definitions
{
    private sealed class FileState
    {
        public ModContext Context;
        public string Path;
        public readonly List<Action> Undo = new();
        public readonly List<string> Problems = new();
    }

    private static readonly Dictionary<string, FileState> s_files = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<(string Mod, string Id), JsonEnemyType> s_enemies = new();
    private static readonly List<FileSystemWatcher> s_watchers = new();
    private static readonly ConcurrentDictionary<string, ModContext> s_changed = new(StringComparer.OrdinalIgnoreCase);
    private static bool s_started;

    internal static readonly GameEvent<DefinitionsArgs> Applied = new("Data.Definitions.Applied");

    /// <summary>The files applied, by path.</summary>
    public static IReadOnlyCollection<string> Files => s_files.Keys;

    /// <summary>The problems a file had the last time it was applied (empty: none).</summary>
    public static IReadOnlyList<string> ProblemsOf(string path) => s_files.TryGetValue(path, out var f) ? f.Problems.ToList() : new List<string>();

    /// <summary>Every mod's definitions read again and applied now.</summary>
    public static void ReloadAll()
    {
        foreach (var f in s_files.Values.ToList())
            Apply(f.Context, f.Path);
    }

    /// <summary>The engine's start, once every mod is loaded: the files applied and watched.</summary>
    internal static void Start()
    {
        if (s_started)
            return;
        s_started = true;
        foreach (var ctx in ModLoader.Contexts)
        {
            string dir = ctx.PathOf("Data");
            if (!Directory.Exists(dir))
                continue;
            foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                Apply(ctx, file);
            Watch(ctx, dir, "*.json");
            if (Directory.Exists(ctx.PathOf("Content")))
                Watch(ctx, ctx.PathOf("Content"), "*.*");
        }
        EventHub.Instance.Frame.Ended.Subscribe(_ => ApplyChanged());
    }

    // ---- hot reload: the watchers note, the next frame applies (on the game's thread) ----

    private static void Watch(ModContext ctx, string dir, string filter)
    {
        try
        {
            var w = new FileSystemWatcher(dir, filter) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size };
            void Note(object _, FileSystemEventArgs e) => s_changed[e.FullPath] = ctx;
            w.Changed += Note;
            w.Created += Note;
            w.Renamed += (o, e) => Note(o, e);
            w.Deleted += Note;
            w.EnableRaisingEvents = true;
            s_watchers.Add(w);
        }
        catch (Exception ex) { ModLog.Error(ctx.Mod, $"api: watching {dir}", ex); }
    }

    private static int s_quiet;

    private static void ApplyChanged()
    {
        if (s_changed.IsEmpty)
            return;
        if (++s_quiet < 15)
            return;   // a quarter second after the last change: the editor has finished writing
        s_quiet = 0;
        var changed = s_changed.ToArray();
        s_changed.Clear();
        var mods = new HashSet<ModContext>();
        foreach (var (path, ctx) in changed)
        {
            if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetDirectoryName(path), ctx.PathOf("Data"), StringComparison.OrdinalIgnoreCase))
            {
                if (File.Exists(path))
                    Apply(ctx, path);
                else
                    Remove(path);
            }
            else
                mods.Add(ctx);   // a picture or another file of the mod: its definitions applied again
        }
        foreach (var ctx in mods)
            foreach (var f in s_files.Values.Where(f => f.Context == ctx).ToList())
                Apply(ctx, f.Path);
    }

    private static void Remove(string path)
    {
        if (!s_files.Remove(path, out var f))
            return;
        Undo(f);
        ModLog.Write(f.Context.Mod.Id, $"api: {Short(f)} gone: what it gave undone");
    }

    private static void Undo(FileState f)
    {
        for (int i = f.Undo.Count - 1; i >= 0; i--)
        {
            try { f.Undo[i](); }
            catch (Exception ex) { ModLog.Error(f.Context.Mod, $"api: undoing {Short(f)}", ex); }
        }
        f.Undo.Clear();
    }

    private static string Short(FileState f) => Path.GetRelativePath(f.Context.Folder, f.Path);

    // ---- applying a file ----

    private static void Apply(ModContext ctx, string path)
    {
        if (!s_files.TryGetValue(path, out var f))
            s_files[path] = f = new FileState { Context = ctx, Path = path };
        Undo(f);
        f.Problems.Clear();
        JsonObject root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(path), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })?.AsObject()
                ?? throw new FormatException("not a JSON object");
        }
        catch (Exception ex)
        {
            Problem(f, $"cannot be read: {ex.Message}");
            Done(f, 0);
            return;
        }
        int entries = 0;
        foreach (var (section, node) in root)
        {
            try
            {
                entries += section switch
                {
                    "enemies" => Each(f, node, "enemies", (k, v) => Enemy(f, k, v)),
                    "types" => Each(f, node, "types", (k, v) => TypeEntry(f, k, v)),
                    "spawns" => Spawns(f, node),
                    "texts" => Each(f, node, "texts", (k, v) => TextEntry(f, k, v)),
                    "engineTexts" => Each(f, node, "engineTexts", (k, v) => EngineTextEntry(f, k, v)),
                    "palettes" => Each(f, node, "palettes", (k, v) => PaletteEntry(f, k, v)),
                    "sheets" => Each(f, node, "sheets", (k, v) => SheetEntry(f, k, v)),
                    _ => throw new FormatException($"unknown section \"{section}\" (enemies, types, spawns, texts, engineTexts, palettes, sheets)"),
                };
            }
            catch (Exception ex) { Problem(f, $"{section}: {ex.Message}"); }
        }
        Done(f, entries);
    }

    private static void Done(FileState f, int entries)
    {
        if (f.Problems.Count == 0)
            ModLog.Write(f.Context.Mod.Id, $"api: {Short(f)} applied ({entries} entries)");
        try { Applied.Raise(new DefinitionsArgs(f.Path, f.Problems.ToList())); }
        catch (Exception ex) { ModLog.Error(f.Context.Mod, "api: Definitions.Applied", ex); }
    }

    private static void Problem(FileState f, string what)
    {
        f.Problems.Add(what);
        ModLog.Write(f.Context.Mod.Id, ModLogLevel.Error, $"api: {Short(f)}: {what}");
    }

    // An object's entries one by one: a bad one is told and skipped, the others applied.
    private static int Each(FileState f, JsonNode node, string section, Action<string, JsonNode> entry)
    {
        int n = 0;
        foreach (var (k, v) in node.AsObject())
        {
            try
            {
                entry(k, v);
                n++;
            }
            catch (Exception ex) { Problem(f, $"{section}.{k}: {ex.Message}"); }
        }
        return n;
    }

    // ---- enemies: a mod's new sprite types ----

    private static void Enemy(FileState f, string id, JsonNode v)
    {
        var o = v.AsObject();
        var key = (f.Context.Mod.Id, id);
        if (!s_enemies.TryGetValue(key, out var type))
        {
            s_enemies[key] = type = new JsonEnemyType(id);
            ModSpriteRunner.Instance.Register(f.Context.Mod, type);
        }
        type.HealthValue = Int(o["health"], 4);
        type.Damage = Int(o["contactDamage"], 1);
        type.Rules = o["rulesFrom"] == null ? (byte)0x8f : (byte)Id<SpriteId>(o["rulesFrom"]);
        type.Shape = o["hitBoxShape"] is { } shape ? Id<HitBoxShape>(shape) : (HitBoxShape?)null;
        type.Away = Bool(o["staysOffScreen"], false);
        var actorType = Game.ModTypes.Of(type);
        if (o["look"] is { } look)
            SetLook(f, actorType, Look(f, look));
        if (o["behavior"] is { } b)
            SetBehavior(f, actorType, Behavior(f, b));
    }

    /// <summary>A sprite type of a JSON file: its numbers from the file, its behavior and look the API's.</summary>
    private sealed class JsonEnemyType : ModSpriteType
    {
        private readonly string _id;
        public int HealthValue = 4, Damage = 1;
        public HitBoxShape? Shape;
        public byte Rules = 0x8f;
        public bool Away;

        public JsonEnemyType(string id) => _id = id;

        public override string Id => _id;
        public override int Health => HealthValue;
        public override int ContactDamage => Damage;
        public override SpriteId RulesFrom => (SpriteId)Rules;
        public override HitBoxShape? HitBoxShape => Shape;
        public override bool StaysOffScreen => Away;

        // with no behavior: it stays, it hurts and is hurt as the game's
        public override void Update(Sprite sprite) => sprite.CheckContactWithLink();
    }

    // ---- types: the game's (by name), the ancillas', the mods' ----

    private static void TypeEntry(FileState f, string name, JsonNode v)
    {
        var type = FindType(f, name);
        var o = v.AsObject();
        if (type is SpriteType st)
        {
            if (o["health"] is { } h)
            {
                int before = st.Health;
                st.Health = Int(h);
                f.Undo.Add(() => st.Health = before);
            }
            if (o["contactDamage"] is { } d)
            {
                int before = st.ContactDamage;
                st.ContactDamage = Int(d);
                f.Undo.Add(() => st.ContactDamage = before);
            }
        }
        else if (o["health"] != null || o["contactDamage"] != null)
            throw new FormatException("health and contactDamage are for the game's sprite types (a mod's: its \"enemies\" entry)");
        if (o["look"] is { } look)
            SetLook(f, type, Look(f, look));
        if (o["behavior"] is { } b)
            SetBehavior(f, type, Behavior(f, b));
    }

    private static ActorType FindType(FileState f, string name)
    {
        if (Game.Sprites.Find(name) is { } s)
            return s;
        if (Game.Ancillas.Find(name) is { } a)
            return a;
        if (Game.ModTypes.Find(name) is { } m || Game.ModTypes.Find($"{f.Context.Mod.Id}.{name}") is { } m2 && (m = m2) != null)
            return m;
        throw new FormatException($"no type \"{name}\" (a game sprite's or ancilla's name, a mod's full id, or this mod's enemy)");
    }

    private static void SetLook(FileState f, ActorType type, ILook look)
    {
        var before = type.Look;
        type.Look = look;
        f.Undo.Add(() => type.Look = before);
    }

    private static void SetBehavior(FileState f, ActorType type, IBehavior b)
    {
        var before = type.Behavior;
        type.Behavior = b;
        f.Undo.Add(() => type.Behavior = before);
    }

    private static Look Look(FileState f, JsonNode v)
    {
        var o = v.AsObject();
        string image = (string)o["image"] ?? throw new FormatException("a look needs \"image\"");
        string path = f.Context.PathOf(image);
        if (!File.Exists(path))
            throw new FormatException($"no picture {image}");
        int fw = Int(o["frameWidth"], 0), fh = Int(o["frameHeight"], fw);
        return new Look(ModImage.Load(path, fw, fh))
        {
            FrameTime = Int(o["frameTime"], 8),
            Frames = o["frames"] is JsonArray a ? a.Select(x => Int(x)).ToArray() : null,
            OffsetX = Int(o["offsetX"], 0),
            OffsetY = Int(o["offsetY"], 0),
            MirrorWhenFacingLeft = Bool(o["mirror"], false),
            Shadow = Bool(o["shadow"], false),
        };
    }

    // ---- behaviors: the ready ones by name ----

    private static IBehavior Behavior(FileState f, JsonNode v)
    {
        if (v is JsonValue s && s.TryGetValue<string>(out var name))
            return Behavior(f, new JsonObject { [name] = new JsonObject() });
        if (v is JsonArray all)
            return Behaviors.All(all.Select(x => Behavior(f, x)).ToArray());
        var o = v.AsObject();
        if (o.Count != 1)
            throw new FormatException("a behavior is one name with its numbers: { \"chase\": { \"speed\": 16 } }");
        var (kind, node) = o.First();
        var p = node as JsonObject ?? new JsonObject();
        MoveBehavior Look(MoveBehavior m) { m.GameLook = Bool(p["gameLook"], true); return m; }
        return kind switch
        {
            "original" => Behaviors.Original,
            "still" => Look(Behaviors.Still()),
            "chase" => Look(Behaviors.Chase(Int(p["speed"], 16))),
            "flee" => Look(Behaviors.Flee(Int(p["speed"], 16))),
            "keepDistance" => Look(Behaviors.KeepDistance(Int(p["min"], 48), Int(p["max"], 96), Int(p["speed"], 16))),
            "wander" => Look(Behaviors.Wander(Int(p["speed"], 8), Int(p["radius"], 64), Int(p["turnEvery"], 60))),
            "patrol" => Look(Behaviors.Patrol(Int(p["speed"], 16), Bool(p["loop"], true),
                (p["points"] as JsonArray ?? throw new FormatException("patrol needs \"points\": [[x, y], ...]"))
                    .Select(pt => (Int(pt.AsArray()[0]), Int(pt.AsArray()[1]))).ToArray())),
            "shoot" => Behaviors.Shoot(FindType(f, (string)p["type"] ?? throw new FormatException("shoot needs \"type\"")) as CreatureType
                    ?? throw new FormatException("shoot's type must be a sprite type"),
                Int(p["every"], 60), Int(p["speed"], 24), Int(p["range"], 0)),
            "all" => Behaviors.All((p["parts"] as JsonArray ?? throw new FormatException("all needs \"parts\": [ ... ]")).Select(x => Behavior(f, x)).ToArray()),
            "near" => Behaviors.Near(Int(p["range"], 64), Behavior(f, p["near"] ?? throw new FormatException("near needs \"near\"")),
                p["far"] is { } far ? Behavior(f, far) : null),
            _ => throw new FormatException($"no behavior \"{kind}\" (original, still, chase, flee, keepDistance, wander, patrol, shoot, all, near)"),
        };
    }

    // ---- spawns: actors put in a place each time Link comes in ----

    private static int Spawns(FileState f, JsonNode node)
    {
        var list = new List<(IPlace Place, ActorType Type, int X, int Y)>();
        int i = 0;
        foreach (var v in node.AsArray())
        {
            try
            {
                var o = v.AsObject();
                IPlace place = o["room"] is { } r ? Game.World.Rooms[Id<RoomId>(r)]
                    : o["area"] is { } a ? Game.World.Areas[Id<AreaId>(a)]
                    : throw new FormatException("a spawn needs \"room\" or \"area\"");
                var type = FindType(f, (string)o["type"] ?? throw new FormatException("a spawn needs \"type\""));
                if (type is not CreatureType)
                    throw new FormatException($"{type.Name} cannot be spawned (a sprite type)");
                list.Add((place, type, Int(o["x"]), Int(o["y"])));
            }
            catch (Exception ex) { Problem(f, $"spawns[{i}]: {ex.Message}"); }
            i++;
        }
        void Enter(IPlace here)
        {
            foreach (var (place, type, x, y) in list)
            {
                if (place != here)
                    continue;
                var (wx, wy) = place is Room room ? (room.WorldX(x), room.WorldY(y)) : AreaOrigin((Area)place, x, y);
                ((CreatureType)type).Spawn(wx, wy);
            }
        }
        var rooms = EventHub.Instance.World.RoomEntered.Subscribe(e => Enter(e.Room));
        var areas = EventHub.Instance.World.AreaEntered.Subscribe(e => Enter(e.Area));
        f.Undo.Add(() => { rooms.Dispose(); areas.Dispose(); });
        return list.Count;
    }

    // an area's pixel (x, y) in world pixels: the areas sit on a grid of 512-pixel cells, 8 a row
    private static (int, int) AreaOrigin(Area area, int x, int y) => (((int)area.Id & 7) * 512 + x, (((int)area.Id & 0x3f) >> 3) * 512 + y);

    // ---- texts, engine texts ----

    private static void TextEntry(FileState f, string id, JsonNode v)
    {
        var m = Game.Texts.Find((int)Id<MessageId>(JsonValue.Create(id))) ?? throw new FormatException($"no message {id}");
        string before = m.IsChanged ? m.Text : null;
        m.Text = (string)v;
        f.Undo.Add(() => { if (before == null) m.Reset(); else m.Text = before; });
    }

    private static void EngineTextEntry(FileState f, string key, JsonNode v)
    {
        var t = Game.Texts.Engine.Find(key) ?? throw new FormatException($"no engine text \"{key}\"");
        string before = t.IsChanged ? t.Text : null;
        t.Text = (string)v;
        f.Undo.Add(() => { if (before == null) t.Reset(); else t.Text = before; });
    }

    // ---- graphics ----

    private static void PaletteEntry(FileState f, string name, JsonNode v)
    {
        var p = Game.Graphics.Palettes.Find(name) ?? throw new FormatException($"no palette \"{name}\"");
        foreach (var (k, c) in v.AsObject())
        {
            int i = Int(JsonValue.Create(k));
            uint before = p[i];
            bool wasChanged = p.IsChanged;
            p[i] = Color(c);
            f.Undo.Add(() => { if (!wasChanged) p.Reset(); else p[i] = before; });
        }
    }

    private static void SheetEntry(FileState f, string name, JsonNode v)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || parts[0] is not ("sprite" or "background"))
            throw new FormatException("a sheet is named \"sprite Moldorm\" or \"background KakarikoArea1\"");
        IReadOnlyList<GraphicsSheet> list = parts[0] == "sprite" ? Game.Graphics.SpriteSheets : Game.Graphics.BackgroundSheets;
        int n = parts[0] == "sprite" ? (int)Id<SpriteSheetId>(JsonValue.Create(parts[1])) : (int)Id<BackgroundSheetId>(JsonValue.Create(parts[1]));
        if (n < 0 || n >= list.Count)
            throw new FormatException($"no {name}");
        var sheet = list[n];
        var o = v.AsObject();
        string image = (string)o["image"] ?? throw new FormatException("a sheet needs \"image\"");
        string path = f.Context.PathOf(image);
        if (!File.Exists(path))
            throw new FormatException($"no picture {image}");
        var colors = (o["colors"] as JsonArray ?? throw new FormatException("a sheet needs \"colors\": 8 (or 4) colors, the first unused"))
            .Select(Color).ToArray();
        byte[] before = sheet.IsChanged ? sheet.Raw : null;
        sheet.Replace(ModImage.Load(path), colors);
        f.Undo.Add(() => { if (before == null) sheet.Reset(); else sheet.ReplaceRaw(before); });
    }

    // ---- values ----

    private static int Int(JsonNode v, int otherwise) => v == null ? otherwise : Int(v);

    // One of the API's names ("LinksHouse", "Octorok") or a number.
    private static T Id<T>(JsonNode v) where T : struct, Enum =>
        v is JsonValue j && j.TryGetValue<string>(out var s) && s.Trim() is { Length: > 0 } t && !char.IsDigit(t[0]) && Enum.TryParse<T>(t, true, out var e)
            ? e : (T)Enum.ToObject(typeof(T), Int(v));

    private static int Int(JsonNode v)
    {
        if (v is JsonValue j)
        {
            if (j.TryGetValue<int>(out int i)) return i;
            if (j.TryGetValue<string>(out var s))
            {
                s = s.Trim();
                if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && int.TryParse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out i)) return i;
                if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) return i;
            }
        }
        throw new FormatException($"not a number: {v?.ToJsonString() ?? "nothing"}");
    }

    private static bool Bool(JsonNode v, bool otherwise) =>
        v == null ? otherwise : v is JsonValue j && j.TryGetValue<bool>(out bool b) ? b : throw new FormatException($"not true / false: {v.ToJsonString()}");

    // "#RRGGBB", "#RRGGBBAA", or a number (0xAABBGGRR)
    private static uint Color(JsonNode v)
    {
        if (v is JsonValue j && j.TryGetValue<string>(out var s) && s.StartsWith('#') && (s.Length == 7 || s.Length == 9)
            && uint.TryParse(s[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint c))
        {
            uint r = c >> (s.Length == 9 ? 24 : 16) & 0xff, g = c >> (s.Length == 9 ? 16 : 8) & 0xff, b = c >> (s.Length == 9 ? 8 : 0) & 0xff;
            uint a = s.Length == 9 ? c & 0xff : 0xff;
            return a << 24 | b << 16 | g << 8 | r;
        }
        return (uint)Int(v);
    }
}
