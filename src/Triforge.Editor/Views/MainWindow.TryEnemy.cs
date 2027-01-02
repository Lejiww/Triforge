using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

// "Try it in the game" of an enemy's attacks: the game started on a copy, this enemy alone before Link.
public sealed partial class MainWindow
{
    private string _enemyTrial;   // type:variant:health (--TF_TESTENEMY)
    /// <summary>Where the fight is: the open ground beside Link's house, in the morning.</summary>
    internal const string EnemyTrialPlace = "a:2C:13:24:1";
    // A boss is fought in its own room, where the game has it: most of them are nothing without it.
    private static readonly (string Place, int[] Types)[] s_bossPlaces =
    {
        ("r:C8:23:28:1", new[] { 0x53 }), ("r:33:7:28:1", new[] { 0x54 }), ("r:7:15:21:1", new[] { 0x09 }), ("r:20:7:27:1", new[] { 0x7a }), ("r:5A:23:28:1:d", new[] { 0x92 }),
        ("r:6:7:28:1:d", new[] { 0x8c, 0x8d }), ("r:29:24:28:1:d", new[] { 0x88 }), ("r:AC:23:28:1:d", new[] { 0xce }), ("r:DE:23:12:1:d", new[] { 0xa2, 0xa3, 0xa4 }),
        ("r:90:7:29:1:d", new[] { 0xbd, 0xbe }), ("r:A4:7:28:1:d", new[] { 0xcb, 0xcc, 0xcd }), ("r:0:23:12:1:d", new[] { 0xd6, 0xd7 }),
    };
    internal static string TrialPlaceOf(int type) => s_bossPlaces.FirstOrDefault(b => b.Types.Contains(type)).Place ?? EnemyTrialPlace;

    /// <summary>Plays this enemy with these attacks. Null: the game is starting; else why not.</summary>
    internal async Task<string> TryEnemy(int type, int variant, EnemyCombatSettings combat, double health = 100)
    {
        if (_testMaking) return "A test is being made. Try again in a moment.";
        if (type is < 0 or > 0xF2) return "Choose an enemy first.";
        _enemyTrial = $"{type}:{variant}:{(int)Math.Clamp(Math.Round(health), 1, 100)}";
        try { return await RunTest(null, false, editCopy: assets => EnemyTrialCopy(assets, type, variant, combat)) ? null : _state.Text; }
        finally { _enemyTrial = null; }
    }

    // (only the test's copy is changed)
    private static void EnemyTrialCopy(string assets, int type, int variant, EnemyCombatSettings combat)
    {
        var db = GameDatabase.Read(assets);
        if (combat.Plan == null && !string.IsNullOrEmpty(combat.PatternId) && db.AttackPatterns?.ContainsKey(combat.PatternId) != true) throw new InvalidDataException("The shared plan is missing.");
        if (variant > 0) (db.Variants?.FirstOrDefault(v => int.TryParse(v.Key, out int id) && id == variant).Value ?? throw new InvalidDataException("The test copy is missing this enemy.")).Combat = combat.Copy();
        else
        {
            string key = db.Sprites.Keys.FirstOrDefault(k => GameDatabase.Number(k) == type) ?? "0x" + type.ToString("X2");
            if (!db.Sprites.TryGetValue(key, out var sprite)) db.Sprites[key] = sprite = new();
            sprite.Combat = combat.Copy();
        }
        db.Write(assets);
    }

    /// <summary>The plans of the project: the shared ones, and those of enemies that have their own. <paramref name="but"/>: left out.</summary>
    internal static List<(string From, EnemyAttackPlan Plan)> ProjectPlans(GameSprites model, EventBook book, Func<SpriteEntry, bool> but = null)
    {
        var all = new List<(string, EnemyAttackPlan)>();
        foreach (var plan in model.AttackPatterns.Values.Where(p => p?.Problem() == null).OrderBy(p => p.Name)) all.Add(("shared", plan));
        foreach (var s in model.All.Concat(model.Variants)) if (s.Combat?.Plan is { } plan && plan.Problem() == null && but?.Invoke(s) != true) all.Add((s.Name, plan));
        foreach (var ev in book?.Events ?? new())
            foreach (var page in ev.Pages)
            {
                if (page.Combat?.Plan is { } own && own.Problem() == null) all.Add(("event " + ev.Name, own));
                foreach (var c in page.Commands.Where(c => c.Op == "enemyplan")) if (EnemyAttackPlan.Read(c.T, out var said, out _)) all.Add(("event " + ev.Name, said));
            }
        return all;
    }
}
