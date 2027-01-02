namespace Triforge.Api;

internal static partial class EventCombat
{
    private static CommandKind[] PlanCommands() => new[]
    {
        new CommandKind("enemyplan", "Give an enemy an attack plan", Group, "Slashes, shots, moves and rests, one after the other, put together in the attack planner. The enemy does them on top of its own moves, or in place of them.", new[] { Target(), new CommandParam("Wait until the plan is done", ParamKind.YesNo) }),
        new CommandKind("enemyplanstop", "Stop an enemy's attack plan", Group, "Its plan ends, its shots are gone, and it moves and looks as it did before.", new[] { Target() }),
    };
}
