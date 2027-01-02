using Avalonia.Controls;
using System.Runtime.CompilerServices;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

// The event's command "attack plan": the same planner as in the database, with who does it and whether the event waits.
public sealed partial class MainWindow
{
    private async Task<bool> EditEnemyAttackPlan(Window owner, EventCommand command)
    {
        if (!EnemyAttackPlan.Read(command.T, out var plan, out var why))
        {
            await Dialogs.Ask(owner, "Attack planner", why, "Close");
            return false;
        }
        var numbers = CommandNumbers(command, EventCommands.Kind(command.Op));
        var (type, variant) = PlannedEnemy(numbers[0]);
        var sprite = _sprites?.Variants.FirstOrDefault(s => variant > 0 && s.Variant == variant) ?? _sprites?.All.FirstOrDefault(s => s.Id == type);
        var setup = new AttackPlannerSetup
        {
            Numbers = numbers, Targets = EnemyChoices(ParamKind.EnemyTarget), Type = type, Colors = sprite?.Colors, Health = sprite?.Health ?? 0, EnemyName = sprite?.Name,
            Try = (p, _) => TryEnemy(type, variant, new EnemyCombatSettings { Plan = p }),
            Others = () => _sprites == null ? new() : ProjectPlans(_sprites, _book),
        };
        if (await EnemyAttackPlanDialog.Edit(owner, plan, setup, TestCommandWindow, "It begins when the event comes to this command.") is not { } edited) return false;
        command.N = numbers.Take(2).ToArray(); command.T = edited.ToJson();
        return true;
    }

    // the enemy an event's command is for, as far as one can tell from here: another event's, this one's, the one chosen or made before it
    private (int Type, int Variant) PlannedEnemy(int target)
    {
        bool Enemy(int type) => type >= 0 && type < SpriteCatalog.Types.Length && SpriteCatalog.Types[type].Kind is ActorKind.Enemy or ActorKind.Boss;
        var ev = target > 0 ? _book.Events.FirstOrDefault(e => e.Id == target) : null;
        if (ev?.Pages.FirstOrDefault(p => Enemy(p.Sprite)) is { } page) return (page.Sprite, page.EnemyVariant);
        return ((int)SpriteId.GreenSwordSoldier, 0);
    }

    private void EnemyPlanCommandSettings(EventWindow win, StackPanel page, List<int> n, StrongBox<string> text)
    {
        page.Children.Add(EventWindow.Row("Who does it", win.Choice(EnemyChoices(ParamKind.EnemyTarget), n[0], v => n[0] = v)));
        page.Children.Add(EventWindow.Note(EnemyAttackPlan.Read(text.Value, out var plan, out _) ? $"{plan.Name}: {EnemyCombatSettingsEditor.InWords(plan)}" : "This plan cannot be read any more. Open it to begin a new one."));
        var open = new Button { Name = "OpenEnemyAttackPlanner", Content = "Open the attack planner…", Classes = { "gold" } };
        open.Click += async (_, _) =>
        {
            var draft = new EventCommand("enemyplan", text.Value, n.Take(2).ToArray());
            if (!await EditEnemyAttackPlan(win, draft)) return;
            text.Value = draft.T; n[0] = draft.Arg(0, -2); n[1] = draft.Arg(1);
            win.Rebuild();
        };
        page.Children.Add(open);
    }
}
