using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>A part of the fight: the enemy has at most <see cref="To"/> percent of its health and more than <see cref="Above"/>.</summary>
internal readonly record struct AttackStage(int To, int Above)
{
    internal bool Plays(EnemyAttackPhase p) => p.HealthAbove <= Above && (p.HealthAtMost == 0 || p.HealthAtMost >= To);
    /// <summary>It is played in this stage and in no other.</summary>
    internal bool Owns(EnemyAttackPhase p) => p.HealthAbove == Above && (p.HealthAtMost == 0 ? 100 : p.HealthAtMost) == To;
    internal string Words => To >= 100 && Above == 0 ? "the whole fight" : To >= 100 ? $"from full health down to {Above} %" : Above == 0 ? $"from {To} % to the end" : $"from {To} % down to {Above} %";
}

/// <summary>
/// The stages of a fight, read from what each attack of a plan says about the enemy's health and written back there: the plan itself has no list
/// of stages. Every number any attack names is a border between two of them.
/// </summary>
internal static class AttackStages
{
    internal const int Most = 8;

    internal static List<AttackStage> Of(EnemyAttackPlan plan)
    {
        var borders = plan.Phases.SelectMany(p => new[] { p.HealthAtMost, p.HealthAbove }).Where(b => b is > 0 and < 100).Distinct().OrderByDescending(b => b).ToList();
        borders.Insert(0, 100); borders.Add(0);
        return borders.Zip(borders.Skip(1), (to, above) => new AttackStage(to, above)).ToList();
    }

    /// <summary>The attacks of a stage, by their place in the plan, in the order they are played; the ones switched off too.</summary>
    internal static List<int> In(EnemyAttackPlan plan, AttackStage stage) => Enumerable.Range(0, plan.Phases.Count).Where(i => stage.Plays(plan.Phases[i])).ToList();

    internal static int Shared(EnemyAttackPlan plan, EnemyAttackPhase p) => Of(plan).Count(s => s.Plays(p));

    internal static void Put(EnemyAttackPhase p, AttackStage stage) => (p.HealthAtMost, p.HealthAbove) = (stage.To >= 100 ? 0 : stage.To, stage.Above);

    /// <summary>A stage cut in two at that health: the new one begins with the same attacks, or with none. Null: done, else why not.</summary>
    internal static string Cut(EnemyAttackPlan plan, AttackStage stage, int at, bool same)
    {
        if (at <= stage.Above || at >= stage.To) return "There is no room for another stage there.";
        if (Of(plan).Count >= Most) return $"A fight has at most {Most} stages.";
        var here = In(plan, stage).Select(i => plan.Phases[i]).ToList();
        if (here.Count == 0) return "Give this stage an attack first.";
        if (plan.Phases.Count + here.Count(p => same || p.HealthAbove < stage.Above) > 32) return "A plan holds 32 attacks: there is no room to copy this stage's.";
        foreach (var p in here)
        {
            // (an attack that the stages below play too goes on there as before, in its old place)
            if (same || p.HealthAbove < stage.Above)
            {
                var low = p.Copy(); low.HealthAtMost = same ? at : stage.Above;
                plan.Phases.Insert(plan.Phases.IndexOf(p) + 1, low);
            }
            p.HealthAbove = at;
        }
        return null;
    }

    /// <summary>The border between a stage and the next one moved.</summary>
    internal static int MoveBorder(EnemyAttackPlan plan, int border, int to)
    {
        var stages = Of(plan); int upper = stages.FindIndex(s => s.Above == border);
        if (upper < 0 || upper == stages.Count - 1) return border;
        to = Math.Clamp(to, stages[upper + 1].Above + 1, stages[upper].To - 1);
        foreach (var p in plan.Phases)
        {
            if (p.HealthAtMost == border) p.HealthAtMost = to;
            if (p.HealthAbove == border) p.HealthAbove = to;
        }
        return to;
    }

    /// <summary>A stage taken out, with the attacks that are its own: the one before it goes on instead (the first: the one after it begins).</summary>
    internal static string Remove(EnemyAttackPlan plan, AttackStage stage)
    {
        var stages = Of(plan);
        if (stages.Count < 2) return "This is the only stage.";
        if (plan.Phases.All(stage.Owns)) return "The other stages have no attack: give them one first.";
        plan.Phases.RemoveAll(stage.Owns);
        bool first = stage.To >= 100;
        int gone = first ? stage.Above : stage.To, now = first ? 100 : stage.Above;
        foreach (var p in plan.Phases)
        {
            if (p.HealthAtMost == gone) p.HealthAtMost = now >= 100 ? 0 : now;
            if (p.HealthAbove == gone) p.HealthAbove = now >= 100 ? 0 : now;
        }
        return null;
    }

    /// <summary>An attack several stages share made this stage's own: the others keep theirs. Its place in the plan now.</summary>
    internal static int MakeOwn(EnemyAttackPlan plan, int index, AttackStage stage)
    {
        var p = plan.Phases[index];
        if (stage.Owns(p)) return index;
        int to = p.HealthAtMost == 0 ? 100 : p.HealthAtMost, above = p.HealthAbove;
        int parts = (to > stage.To ? 1 : 0) + (above < stage.Above ? 1 : 0);
        if (plan.Phases.Count + parts > 32) return -1;
        if (to > stage.To) { var q = p.Copy(); q.HealthAbove = stage.To; plan.Phases.Insert(index++, q); }
        if (above < stage.Above) { var q = p.Copy(); q.HealthAtMost = stage.Above; plan.Phases.Insert(index + 1, q); }
        Put(p, stage);
        return index;
    }

    /// <summary>An attack put at a place of a stage's row (0: the first). Its place in the plan now.</summary>
    internal static int Move(EnemyAttackPlan plan, int index, AttackStage stage, int place)
    {
        var p = plan.Phases[index];
        bool inside = stage.Plays(p);
        var row = In(plan, stage).Where(i => i != index).Select(i => plan.Phases[i]).ToList();
        plan.Phases.RemoveAt(index);
        if (!inside) Put(p, stage);
        place = Math.Clamp(place, 0, row.Count);
        int to = place < row.Count ? plan.Phases.IndexOf(row[place]) : row.Count > 0 ? plan.Phases.IndexOf(row[^1]) + 1 : Math.Min(index, plan.Phases.Count);
        plan.Phases.Insert(to, p);
        return to;
    }
}
