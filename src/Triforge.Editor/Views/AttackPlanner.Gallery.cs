using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

// The gallery: single attacks, whole plans, and what the maker kept or other enemies have; each as a small fight that runs.
internal sealed partial class AttackPlanner
{
    private readonly ScrollViewer _galleryPage = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    private readonly List<ToggleButton> _galleryTabs = new();
    private int _galleryTab = -1;

    private Control BuildGallery()
    {
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Margin = new Thickness(0, 0, 0, 6) };
        foreach (var (i, text, name, tip) in new[] { (0, "Attacks", "AttackGalleryAttacks", "Single attacks: a click puts one into the plan"), (1, "Plans", "AttackGalleryPlans", "Whole plans, ready to play"), (2, "Mine", "AttackGalleryMine", "Your own attacks and plans, and those of this project's other enemies") })
        {
            var b = new ToggleButton { Content = text, Name = name, Classes = { "pill" } }; ToolTip.SetTip(b, tip);
            b.Click += (_, _) => OpenGallery(i); _galleryTabs.Add(b); tabs.Children.Add(b);
        }
        var dock = new DockPanel(); DockPanel.SetDock(tabs, Dock.Top); dock.Children.Add(tabs); dock.Children.Add(_galleryPage);
        OpenGallery(0);
        return new Border { Background = Ui.Island, CornerRadius = new CornerRadius(10), Padding = new Thickness(8, 8, 4, 6), Child = dock };
    }

    internal void OpenGallery(int tab)
    {
        _galleryTab = tab;
        for (int i = 0; i < _galleryTabs.Count; i++) _galleryTabs[i].IsChecked = i == tab;
        var page = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 8, 4) };
        static TextBlock Title(string t) => new() { Text = t, Classes = { "head" }, FontSize = 12.5, Margin = new Thickness(2, 6, 0, 0) };
        static TextBlock Words(string t) => new() { Text = t, FontSize = 12, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 0, 0, 2) };
        static WrapPanel Cards() => new() { ItemSpacing = 4, LineSpacing = 4 };
        if (tab == 0)
            foreach (var (group, choices) in AttackGallery.Groups)
            {
                page.Children.Add(Title(group)); var cards = Cards(); page.Children.Add(cards);
                foreach (var c in choices) cards.Children.Add(AttackCard(c.Name, c.Tip, c.Phase));
            }
        else if (tab == 1)
        {
            page.Children.Add(Words("A click puts a plan in place of this one. With the plus its attacks come behind the ones here."));
            var cards = Cards(); page.Children.Add(cards);
            for (int i = 0; i < EnemyAttackPlan.PresetNames.Length; i++)
            {
                var plan = EnemyAttackPlan.Preset(i); plan.Name = AttackGallery.PlanNames[i]; plan.ReachesGround = AttackPlanCheck.Flyers.Contains((SpriteId)_setup.Type);
                cards.Children.Add(PlanCard(plan, AttackGallery.PlanTips[i], "AttackPlanUse" + i, "AttackPlanAdd" + i));
            }
        }
        else
        {
            var own = OwnAttacks.Read();
            page.Children.Add(new StackPanel { Spacing = 4, Children = { Small("Keep the chosen attack", "AttackKeep", "For every enemy of every project, on this computer", KeepAttack), Small("Keep the whole plan", "AttackPlanKeep", "For every enemy of every project, on this computer", KeepPlan) } });
            page.Children.Add(Title("My attacks")); var attacks = Cards(); page.Children.Add(attacks);
            if (own.Attacks.Count == 0) page.Children.Add(Words("None kept yet."));
            for (int i = 0; i < own.Attacks.Count; i++) { int at = i; attacks.Children.Add(AttackCard(own.Attacks[i].Phases[0].Name, "Kept by you", own.Attacks[i].Phases[0], () => Forget(o => o.Attacks.RemoveAt(at)))); }
            page.Children.Add(Title("My plans")); var plans = Cards(); page.Children.Add(plans);
            if (own.Plans.Count == 0) page.Children.Add(Words("None kept yet."));
            for (int i = 0; i < own.Plans.Count; i++) { int at = i; plans.Children.Add(PlanCard(own.Plans[i], "Kept by you", "AttackOwnPlan" + i, "AttackOwnPlanAdd" + i, () => Forget(o => o.Plans.RemoveAt(at)))); }
            var others = _setup.Others?.Invoke() ?? new();
            page.Children.Add(Title("In this project")); var shared = Cards(); page.Children.Add(shared);
            if (others.Count == 0) page.Children.Add(Words("No other enemy has a plan yet."));
            foreach (var ((from, plan), i) in others.Select((o, i) => (o, i))) shared.Children.Add(PlanCard(plan, from, "AttackOtherPlan" + i, "AttackOtherPlanAdd" + i, null, from));
        }
        _galleryPage.Content = page; _galleryPage.Offset = default;
    }

    private static Control Face(Control picture, string name, string small = null)
    {
        var face = new StackPanel { Spacing = 2, Width = 98, Children = { new Border { CornerRadius = new CornerRadius(6), ClipToBounds = true, Child = picture }, new TextBlock { Text = name, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 98 } } };
        if (small != null) face.Children.Add(new TextBlock { Text = small, FontSize = 11, Foreground = Ui.Muted, FontWeight = FontWeight.Normal, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 98 });
        return face;
    }
    private static Control WithCorner(Button card, string text, string name, string tip, Action click)
    {
        var b = new Button { Content = text, Name = name, Padding = new Thickness(0), Width = 20, Height = 20, FontSize = 13, CornerRadius = new CornerRadius(6), HorizontalContentAlignment = HorizontalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 4, 0) };
        ToolTip.SetTip(b, tip); b.Click += (_, _) => click();
        return new Panel { Children = { card, b } };
    }

    private Control AttackCard(string name, string tip, EnemyAttackPhase attack, Action forget = null)
    {
        var alone = AttackPlanCheck.Alone(new EnemyAttackPlan { ControlsActor = true }, attack);
        var card = new Button { Name = "AttackAdd" + string.Concat(name.Where(char.IsLetterOrDigit)), Content = Face(new AttackThumb(alone, _art), name), Padding = new Thickness(2, 2, 2, 3), CornerRadius = new CornerRadius(8) };
        ToolTip.SetTip(card, tip + "\nA click puts it after the chosen attack.");
        card.Click += (_, _) => Add(attack);
        return forget == null ? card : WithCorner(card, "×", "AttackForget", "No longer keep it", forget);
    }

    private Control PlanCard(EnemyAttackPlan plan, string tip, string use, string add, Action forget = null, string small = null)
    {
        var shown = plan.Copy(); shown.Range = 0; shown.Loops = 0;
        var card = new Button { Name = use, Content = Face(new AttackThumb(shown, _art), plan.Name, small), Padding = new Thickness(2, 2, 2, 3), CornerRadius = new CornerRadius(8) };
        int stages = AttackStages.Of(plan).Count;
        ToolTip.SetTip(card, $"{plan.Name}: {tip}\n{plan.Phases.Count} {(plan.Phases.Count == 1 ? "attack" : "attacks")}{(stages > 1 ? $" in {stages} stages" : "")}. A click puts it in place of this plan.");
        card.Click += (_, _) => UsePlan(plan);
        var all = (Panel)WithCorner(card, "+", add, "Put its attacks behind the ones here", () => AddPlan(plan));
        if (forget != null)
        {
            var b = new Button { Content = "×", Name = "AttackForget", Padding = new Thickness(0), Width = 20, Height = 20, FontSize = 13, CornerRadius = new CornerRadius(6), HorizontalContentAlignment = HorizontalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(4, 4, 0, 0) };
            ToolTip.SetTip(b, "No longer keep it"); b.Click += (_, _) => forget(); all.Children.Add(b);
        }
        return all;
    }

    private void Keep(Action<OwnAttacks> change, string done)
    {
        var own = OwnAttacks.Read(); change(own);
        string why = own.Write(); Tell(why ?? done, why != null);
        OpenGallery(2);
    }
    internal void KeepAttack()
    {
        if (Attack.Problem() is { } wrong) { Tell(wrong, true); return; }
        var p = AttackPlanCheck.Alone(Plan, Attack); p.Name = Attack.Name;
        Keep(o => { o.Attacks.RemoveAll(a => a.Name == p.Name); o.Attacks.Add(p); }, $"“{p.Name}” is kept. You find it under Mine, at every enemy.");
    }
    internal void KeepPlan()
    {
        if (Plan.Problem() is { } wrong) { Tell(wrong, true); return; }
        var p = Plan.Copy();
        Keep(o => { o.Plans.RemoveAll(a => a.Name == p.Name); o.Plans.Add(p); }, $"“{p.Name}” is kept. You find it under Mine, at every enemy.");
    }
    private void Forget(Action<OwnAttacks> change) => Keep(change, "It is no longer kept. Plans that use it keep it.");
}
