using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// Where a switch or a variable is used (the plan's phase 6.C): every event's pages - their conditions, their commands
/// (Control switches / variables, a conditional branch, Wait for a button, Input a number, a text's [Var n]) - and the
/// common events, a line each: where, and what.
/// </summary>
public sealed partial class MainWindow
{
    internal IReadOnlyList<string> UsesOf(bool variable, int n)
    {
        var l = new List<string>();
        string varCode = $"[Var {n}]";
        void Commands(string where, List<EventCommand> cmds)
        {
            for (int i = 0; i < cmds.Count; i++)
            {
                var c = cmds[i];
                bool hit = variable switch
                {
                    false => c.Op == "switch" && n >= c.Arg(0) && n <= Math.Max(c.Arg(0), c.Arg(1))
                        || c.Op == "if" && c.Arg(0) == 0 && c.Arg(1) == n,
                    true => c.Op == "variable" && (n >= c.Arg(0) && n <= Math.Max(c.Arg(0), c.Arg(1)) || c.Arg(3) == 1 && c.Arg(4) == n)
                        || c.Op == "if" && c.Arg(0) == 1 && (c.Arg(1) == n || c.Arg(4) != 0 && c.Arg(3) == n)
                        || c.Op is "waitkey" or "inputnumber" && c.Arg(0) == n
                        || c.Op is "text" or "choices" && (c.T ?? "").Contains(varCode),
                };
                if (hit) l.Add($"{where}, line {i + 1}: {EventCommands.Describe(c, _book, Word)}");
            }
        }
        foreach (var e in _book.Events.OrderBy(e => e.Map).ThenBy(e => e.Id))
        {
            for (int p = 0; p < e.Pages.Count; p++)
            {
                var pg = e.Pages[p];
                string where = $"{e.Map} - {EventTitle(e)}, page {p + 1}";
                if (!variable && (pg.Switch1 == n || pg.Switch2 == n)) l.Add($"{where}: its condition");
                if (variable && pg.Variable == n) l.Add($"{where}: its condition (at least {pg.VariableAtLeast})");
                Commands(where, pg.Commands);
            }
        }
        foreach (var c in _book.Common)
        {
            string where = $"Common event {c.Id:D3}: {c.Name}";
            if (!variable && c.Switch == n && c.Trigger != EventTrigger.Call) l.Add($"{where}: runs while it is on");
            Commands(where, c.Commands);
        }
        return l;
    }
}
