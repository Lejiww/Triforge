using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace Triforge.Api;

/// <summary>
/// A main story written as data: a JSON file (in the mod's folder, usually Content/scenario.json) that sets the
/// <see cref="Game.Story"/>, <see cref="GameStory.World"/> and <see cref="GameStory.Credits"/> APIs and reacts to the game's events with
/// triggers, keeping its own flags and counters with each game file. What the data cannot say stays C#: the mod
/// gets the loaded <see cref="Scenario"/> back (its flags, counters, conditions) and goes on in code.
/// <code>
/// public override void Load(ModContext ctx) => Scenario.Load(ctx);   // Content/scenario.json
/// </code>
/// The keys (all optional) are in the modding reference (docs/MODDING-API.md, "Scenario files").
/// </summary>
public sealed class Scenario
{
    private const string kStateKey = "scenario";

    private readonly ModContext _ctx;
    private readonly Dictionary<string, int> _initial = new(StringComparer.Ordinal);
    private Dictionary<string, int> _values = new(StringComparer.Ordinal);
    private readonly List<Trigger> _triggers = new();
    private readonly Queue<Func<bool>> _later = new();   // items and texts, one at a time once Link is free (true: done)

    private sealed record Trigger(string When, int Arg, Func<IReadOnlyDictionary<string, int>, bool> If, bool Once, int Index, List<Action> Do);

    private Scenario(ModContext ctx) => _ctx = ctx;

    // ---------------------------------------------------------------- state

    /// <summary>A flag of the current game file (false when never set).</summary>
    public bool Flag(string name) => Counter(name) != 0;

    /// <summary>A counter of the current game file (0 when never set).</summary>
    public int Counter(string name) => _values.TryGetValue(name, out int v) ? v : 0;

    /// <summary>Sets a flag of the scenario.</summary>
    public void SetFlag(string name, bool on = true) => SetCounter(name, on ? 1 : 0);

    /// <summary>Adds to a counter of the scenario.</summary>
    public void AddCounter(string name, int by = 1) => SetCounter(name, Counter(name) + by);

    /// <summary>Sets a counter of the scenario.</summary>
    public void SetCounter(string name, int value)
    {
        _values[name] = value;
        _ctx.FileData.Set(kStateKey, _values);   // saved with the game file
    }

    /// <summary>The flags and counters of game file 1-3 as last saved (for the file select).</summary>
    public IReadOnlyDictionary<string, int> StateOf(int file) =>
        _ctx.FileData.GetOf<Dictionary<string, int>>(file, kStateKey) ?? new Dictionary<string, int>();

    /// <summary>A condition of the scenario's grammar (see docs/MODDING-API.md), true / false now.</summary>
    public bool Check(string condition) => ParseCondition(condition)(_values);

    private void LoadState()
    {
        var saved = _ctx.FileData.Get<Dictionary<string, int>>(kStateKey);
        _values = saved != null ? new Dictionary<string, int>(saved, StringComparer.Ordinal)
            : new Dictionary<string, int>(_initial, StringComparer.Ordinal);
    }

    // ---------------------------------------------------------------- loading

    /// <summary>Reads a scenario file of the mod (a path in its folder, or a full path) and sets it up.</summary>
    public static Scenario Load(ModContext ctx, string path = "Content/scenario.json")
    {
        var s = new Scenario(ctx);
        string full = Path.IsPathRooted(path) ? path : ctx.PathOf(path);
        using var doc = JsonDocument.Parse(File.ReadAllText(full),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var root = doc.RootElement;
        try { s.Apply(root); }
        catch (Exception e) { throw new InvalidDataException($"{Path.GetFileName(full)}: {e.Message}", e); }
        s.LoadState();
        EventHub.Instance.Game.FileStarted.Subscribe(_ => { s._later.Clear(); s.LoadState(); s.Fire("fileStarted", 0); });
        EventHub.Instance.Game.StateLoaded.Subscribe(_ => s.LoadState());
        ctx.Log($"scenario {Path.GetFileName(full)}: {s._triggers.Count} triggers");
        return s;
    }

    private void Apply(JsonElement root)
    {
        if (Get(root, "state") is { } state)
            foreach (var p in state.EnumerateObject())
                _initial[p.Name] = p.Value.ValueKind switch
                {
                    JsonValueKind.True => 1, JsonValueKind.False => 0, _ => Num(p.Value),
                };
        if (Get(root, "start") is { } start)
        {
            if (Get(start, "entrance") is { } ent)
                GameStory.Instance.FirstStart = GameStory.Instance.AddStartingPoint(Id<EntranceId>(ent));
            if (Get(start, "startingPoint") is { } sp)
                GameStory.Instance.FirstStart = Num(sp);
        }
        if (Get(root, "rules") is { } rules)
            foreach (var p in rules.EnumerateObject())
            {
                var rule = Enum.Parse<StoryRule>(p.Name, true);
                var cond = Condition(p.Value);
                GameStory.Instance.SetRule(rule, () => cond(_values));
            }
        if (Get(root, "worldStep") is { } ws)
        {
            if (ws.ValueKind == JsonValueKind.Number)
            {
                int step = Num(ws);
                GameStory.Instance.WorldStepRule = () => (StoryProgress)step;
            }
            else
            {
                var cases = ws.EnumerateArray().Select(c => (If: Get(c, "if") is { } i ? Condition(i) : _ => true, Step: Num(Get(c, "step").Value))).ToList();
                GameStory.Instance.WorldStepRule = () => (StoryProgress)(cases.FirstOrDefault(c => c.If(_values)) is { If: not null } m ? m.Step : ZeldaGame.Ram.sram_progress_indicator);
            }
        }
        foreach (var n in Strings(root, "removeNpcs"))
            GameStory.Instance.HideNpc(Enum.Parse<StoryNpc>(n, true));
        foreach (var n in Strings(root, "takeOver"))
            GameStory.Instance.TakeOver(Enum.Parse<StoryEvent>(n, true));
        if (Get(root, "spawnMenu") is { } sm)
            GameStory.Instance.SpawnMenu = sm.EnumerateArray().Select(Num).ToArray();
        if (Get(root, "endingRoom") is { } er)
            GameStory.Instance.EndingRoom = er.ValueKind == JsonValueKind.Null ? null : (RoomId)Num(er);
        if (Get(root, "areas") is { } areas)
            foreach (var a in areas.EnumerateArray())
                ApplyArea(a);
        if (Get(root, "fileChapter") is { } fc)
        {
            var cases = fc.EnumerateArray().Select(c => (If: Get(c, "if") is { } i ? Condition(i) : _ => true, Text: Get(c, "text")?.GetString())).ToList();
            GameStory.Instance.FileChapter = file => { var st = StateOf(file); return cases.FirstOrDefault(c => c.If(st)).Text; };
        }
        if (Get(root, "fortune") is { } fo)
        {
            var cases = fo.EnumerateArray().Select(c => (If: Get(c, "if") is { } i ? Condition(i) : _ => true, Id: TextRegistry.Instance.Register(Get(c, "text").Value.GetString()))).ToList();
            GameStory.Instance.FortuneTeller = _ => cases.FirstOrDefault(c => c.If(_values)) is { If: not null } m ? m.Id : null;
        }
        if (Get(root, "credits") is { } cr)
            ApplyCredits(cr);
        if (Get(root, "triggers") is { } trs)
        {
            int i = 0;
            foreach (var t in trs.EnumerateArray())
                _triggers.Add(ParseTrigger(t, i++));
            Subscribe();
        }
    }

    private static void ApplyArea(JsonElement a)
    {
        var area = Id<AreaId>(Get(a, "area").Value);
        var setEl = Get(a, "set");
        int[] sets = setEl is { } se
            ? se.ValueKind == JsonValueKind.Array ? se.EnumerateArray().Select(Num).ToArray()
            : se.ValueKind == JsonValueKind.String && se.GetString() == "all" ? null : new[] { Num(se) }
            : null;
        if (Get(a, "sprites") is { } sp)
        {
            var list = sp.EnumerateArray().Select(e => new AreaSprite(Num(e[0]), Num(e[1]), Id<SpriteId>(e[2]))).ToList();
            foreach (int s in sets ?? Enumerable.Range(0, StoryWorld.Instance.SpriteSetCount).ToArray())
                StoryWorld.Instance.SetSprites(s, area, list);
        }
        if (Get(a, "music") is { } mu)
            foreach (int s in sets ?? Enumerable.Range(0, StoryWorld.Instance.MusicSetCount).ToArray())
                StoryWorld.Instance.SetMusic(s, area, Id<MusicTrack>(mu));
        if (Get(a, "graphics") is { } gr)
            foreach (int s in sets ?? Enumerable.Range(0, StoryWorld.Instance.SpriteSetCount).ToArray())
                StoryWorld.Instance.SetSpriteGraphics(s, area, Num(gr), Get(a, "palette") is { } pa ? Num(pa) : StoryWorld.Instance.SpriteGraphics(s, area).Palette);
    }

    private static void ApplyCredits(JsonElement cr)
    {
        foreach (var n in (Get(cr, "skip") is { } sk ? sk.EnumerateArray().Select(Id<CreditsScene>) : Enumerable.Empty<CreditsScene>()))
            StoryCredits.Instance.SkipScene(n);
        if (Get(cr, "captions") is { } caps)
            foreach (var c in caps.EnumerateArray())
                StoryCredits.Instance.SetCaption(Id<CreditsScene>(Get(c, "scene").Value), Get(c, "title")?.GetString(), Get(c, "name")?.GetString());
        if (Get(cr, "clearStaff") is { ValueKind: JsonValueKind.True })
            StoryCredits.Instance.ClearStaffRoll();
        if (Get(cr, "staff") is { } st)
            foreach (var l in st.EnumerateArray())
                StoryCredits.Instance.SetStaffLine(Num(Get(l, "line").Value), Get(l, "text")?.GetString(),
                    Get(l, "style") is { } sy ? Enum.Parse<CreditsStyle>(sy.GetString(), true) : CreditsStyle.Small1);
    }

    // ---------------------------------------------------------------- triggers

    private Trigger ParseTrigger(JsonElement t, int index)
    {
        string when = Get(t, "when").Value.GetString();
        string kind = when, arg = null;
        int colon = when.IndexOf(':');
        if (colon >= 0) { kind = when[..colon]; arg = when[(colon + 1)..]; }
        int argValue = kind switch
        {
            "story" => (int)Enum.Parse<StoryEvent>(arg, true),
            "fileStarted" => 0,
            "areaEntered" or "roomEntered" or "itemReceived" or "spriteKilled" => ParseNum(arg),
            _ => throw new FormatException($"trigger {index}: unknown \"when\" {when}"),
        };
        var actions = new List<Action>();
        if (Get(t, "do") is { } d)
            foreach (var a in d.EnumerateArray())
                actions.Add(ParseAction(a, index));
        return new Trigger(kind, argValue, Get(t, "if") is { } i ? Condition(i) : _ => true,
            Get(t, "once") is { ValueKind: JsonValueKind.True }, index, actions);
    }

    private void Subscribe()
    {
        EventHub.Instance.World.AreaEntered.Subscribe(e => Fire("areaEntered", (int)e.Area.Id & 0x3f));
        EventHub.Instance.World.RoomEntered.Subscribe(e => Fire("roomEntered", e.Room.Number));
        EventHub.Instance.Player.ItemReceived.Subscribe(e => Fire("itemReceived", (int)e.Item));
        EventHub.Instance.Sprites.Died.Subscribe(e => Fire("spriteKilled", (int)e.Sprite.GameType));
        EventHub.Instance.Story.Happened.Subscribe(e => Fire("story", (int)e.Event));
        EventHub.Instance.Frame.Ended.Subscribe(_ =>
        {
            if (_later.Count != 0 && LinkFree() && _later.Peek()())
                _later.Dequeue();
        });
    }

    private void Fire(string kind, int arg)
    {
        foreach (var t in _triggers)
        {
            if (t.When != kind || t.Arg != arg && kind != "fileStarted")
                continue;
            string once = "__once" + t.Index;
            if (t.Once && Flag(once) || !t.If(_values))
                continue;
            if (t.Once)
                SetFlag(once);
            _ctx.Log($"scenario: trigger {t.Index} ({kind}{(kind == "fileStarted" ? "" : $" {arg:x}")})");
            foreach (var a in t.Do)
            {
                try { a(); }
                catch (Exception e) { _ctx.LogError($"scenario trigger {t.Index} ({kind})", e); }
            }
        }
    }

    // Link walks around: no text, no item held up, nothing that takes him (the game's Sprite_CheckIfLinkIsBusy).
    private static bool LinkFree()
    {
        if (!WorldRegistry.Instance.IsPlaying || ZeldaGame.Sprite.Sprite_CheckIfLinkIsBusy())
            return false;
        for (int i = 0; i < 10; i++)
            if (ZeldaGame.Ram.ancilla_type[i] == 0x22)   // an item received, held up
                return false;
        return true;
    }

    private Action ParseAction(JsonElement a, int index)
    {
        if (Get(a, "setFlag") is { } sf) { string n = sf.GetString(); return () => SetFlag(n); }
        if (Get(a, "clearFlag") is { } cf) { string n = cf.GetString(); return () => SetFlag(n, false); }
        if (Get(a, "addCounter") is { } ac)
        {
            string n = ac.GetString();
            int by = Get(a, "by") is { } b ? Num(b) : 1;
            return () => AddCounter(n, by);
        }
        if (Get(a, "setCounter") is { } sc) { string n = sc.GetString(); int v = Num(Get(a, "value").Value); return () => SetCounter(n, v); }
        if (Get(a, "give") is { } g) { int item = Num(g); return () => _later.Enqueue(() => PlayerCharacter.Instance.Receive((ReceiptId)item)); }
        if (Get(a, "text") is { } tx) { int id = TextRegistry.Instance.Register(tx.GetString()); return () => _later.Enqueue(() => { _ctx.Log($"scenario: text {id}"); TextRegistry.Instance.Show(id); return true; }); }
        if (Get(a, "startingPoint") is { } sp) { int p = Num(sp); return () => GameStory.Instance.StartingPoint = p; }
        if (Get(a, "warp") is { } w)
        {
            int area = Num(Get(w, "area").Value), x = Num(Get(w, "x").Value), y = Num(Get(w, "y").Value);
            return () => ModWorldRegistry.Instance.Warp(null, area, x, y);
        }
        if (Get(a, "music") is { } mu) { var track = Id<MusicTrack>(mu); return () => GameSound.Instance.PlayMusic(track); }
        if (Get(a, "sound") is { } so) { var sfx = Sound(so); return () => GameSound.Instance.PlayEffect(sfx); }
        if (Get(a, "endGame") is { ValueKind: JsonValueKind.True }) return GameStory.Instance.EndGame;
        if (Get(a, "log") is { } lg) { string m = lg.GetString(); return () => _ctx.Log(m); }
        throw new FormatException($"trigger {index}: unknown action {a}");
    }

    // ---------------------------------------------------------------- conditions

    private static Func<IReadOnlyDictionary<string, int>, bool> Condition(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.True => _ => true,
        JsonValueKind.False => _ => false,
        JsonValueKind.String => ParseCondition(e.GetString()),
        JsonValueKind.Array => All(e.EnumerateArray().Select(Condition).ToList()),
        _ => throw new FormatException($"a condition: true, false, a string or a list, not {e}"),
    };

    private static Func<IReadOnlyDictionary<string, int>, bool> All(List<Func<IReadOnlyDictionary<string, int>, bool>> list) =>
        st => list.TrueForAll(c => c(st));

    private static readonly string[] kOps = { ">=", "<=", "==", "!=", ">", "<" };

    /// <summary>
    /// true, false, flag:NAME, counter:NAME OP N, pendants OP N, crystals OP N, step OP N, worldstep OP N, sword OP N
    /// (OP: &gt;= &lt;= == != &gt; &lt;); a leading ! negates.
    /// </summary>
    private static Func<IReadOnlyDictionary<string, int>, bool> ParseCondition(string s)
    {
        s = s.Trim();
        if (s.StartsWith('!'))
        {
            var inner = ParseCondition(s[1..]);
            return st => !inner(st);
        }
        if (s == "true") return _ => true;
        if (s == "false") return _ => false;
        if (s.StartsWith("flag:"))
        {
            string n = s[5..].Trim();
            return st => st.TryGetValue(n, out int v) && v != 0;
        }
        string op = kOps.FirstOrDefault(o => s.Contains(o))
            ?? throw new FormatException($"condition \"{s}\": flag:NAME, or a value with >= <= == != > <");
        int at = s.IndexOf(op, StringComparison.Ordinal);
        string left = s[..at].Trim();
        int right = ParseNum(s[(at + op.Length)..].Trim());
        Func<IReadOnlyDictionary<string, int>, int> value = left switch
        {
            "pendants" => _ => BitOperations.PopCount((uint)(ItemRegistry.Instance.PendantBits & 7)),
            "crystals" => _ => BitOperations.PopCount((uint)(ItemRegistry.Instance.CrystalBits & 0x7f)),
            "step" => _ => (int)GameStory.Instance.Progress,
            "worldstep" => _ => (int)GameStory.Instance.WorldStep,
            "sword" => _ => ZeldaGame.Ram.link_sword_type is 0xff ? 0 : ZeldaGame.Ram.link_sword_type,
            _ when left.StartsWith("counter:") => CounterOf(left[8..].Trim()),
            _ => throw new FormatException($"condition \"{s}\": unknown value {left}"),
        };
        return op switch
        {
            ">=" => st => value(st) >= right, "<=" => st => value(st) <= right, "==" => st => value(st) == right,
            "!=" => st => value(st) != right, ">" => st => value(st) > right, _ => st => value(st) < right,
        };
    }

    private static Func<IReadOnlyDictionary<string, int>, int> CounterOf(string n) => st => st.TryGetValue(n, out int v) ? v : 0;

    // ---------------------------------------------------------------- JSON helpers

    private static JsonElement? Get(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : null;

    private static IEnumerable<string> Strings(JsonElement e, string name) =>
        Get(e, name) is { } a ? a.EnumerateArray().Select(x => x.GetString()).ToList() : Enumerable.Empty<string>();

    /// <summary>A number: a JSON number, or a string "0x2C" / "44".</summary>
    private static int Num(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetInt32() : ParseNum(e.GetString());

    // A name of the API's (an enum's: "Kakariko", "Sanctuary") or a number.
    private static T Id<T>(JsonElement e) where T : struct, Enum =>
        e.ValueKind == JsonValueKind.String && Enum.TryParse<T>(e.GetString(), true, out var v) && !char.IsDigit(e.GetString().Trim()[0])
            ? v : (T)Enum.ToObject(typeof(T), Num(e));

    // A sound effect: its name ("Secret"), or a number (0x01-0x3F: channel 2's, as the game's sprites; 0x1NN / 0x2NN).
    private static SoundEffect Sound(JsonElement e)
    {
        var s = Id<SoundEffect>(e);
        return (int)s < 0x100 ? (SoundEffect)(0x200 | (int)s) : s;
    }

    private static int ParseNum(string s)
    {
        s = s.Trim();
        return s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? int.Parse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            : int.Parse(s, CultureInfo.InvariantCulture);
    }
}
