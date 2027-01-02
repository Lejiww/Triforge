using Avalonia.Controls;
using Triforge.Api;

namespace Triforge.Editor.Views;

/// <summary>The window of the attack planner: for an enemy's own plan, a shared one, or an event's command.</summary>
internal static class EnemyAttackPlanDialog
{
    /// <summary>The plan as it was left with OK; null: cancelled.</summary>
    internal static async Task<EnemyAttackPlan> Edit(Window owner, EnemyAttackPlan plan, AttackPlannerSetup setup, Action<EventWindow> test = null, string word = null)
    {
        if (plan?.Problem() is { } why) { await Dialogs.Ask(owner, "Attack planner", why, "Close"); return null; }
        AttackPlanner planner = null;
        var copy = (plan ?? Engine.AttackGallery.Beginning(setup.EnemyName, setup.Type)).Copy();
        var window = new EventWindow(string.IsNullOrEmpty(setup.EnemyName) ? "Attack planner" : "Attack planner · " + setup.EnemyName, null, win =>
        {
            planner = new AttackPlanner(win, copy, setup);
            win.OkCheck = () => setup.Numbers != null ? EventCombat.Problem(new EventCommand("enemyplan", planner.Plan.ToJson(), setup.Numbers.ToArray())) : planner.Plan.Problem();
            return planner;
        }) { Width = 1320, Height = 900, MinWidth = 1040, MinHeight = 620 };
        window.AllForTheMiddle(word);
        if (test != null) test(window); else await window.ShowDialog(owner);
        return window.Ok ? planner.Plan.Copy() : null;
    }
}
