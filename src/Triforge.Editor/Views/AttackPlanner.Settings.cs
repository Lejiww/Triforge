using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

// The settings of the chosen attack and of the whole plan: the few that matter for its kind first, the rest under More.
internal sealed partial class AttackPlanner
{
    private readonly StackPanel _fields = new() { Spacing = 5, Margin = new Thickness(0, 0, 10, 8) };
    private readonly List<Action> _numbers = new();   // (each number shown again after something was pulled)
    private readonly List<ToggleButton> _pages = new();
    private ScrollViewer _settingsPage;
    private int _page; private static bool s_more;

    private Control BuildRight()
    {
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Margin = new Thickness(0, 0, 0, 6) };
        foreach (var (i, text, name) in new[] { (0, "This attack", "AttackPageAttack"), (1, "The whole plan", "AttackPagePlan") })
        {
            var b = new ToggleButton { Content = text, Name = name, Classes = { "pill" }, IsChecked = i == 0 };
            b.Click += (_, _) => OpenPage(i); _pages.Add(b); tabs.Children.Add(b);
        }
        _settingsPage = new ScrollViewer { Content = _fields, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var dock = new DockPanel(); DockPanel.SetDock(tabs, Dock.Top); dock.Children.Add(tabs); dock.Children.Add(_settingsPage);
        return new Border { Background = Ui.Island, CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 8, 4, 6), Child = dock };
    }
    internal void OpenPage(int page)
    {
        _page = page; for (int i = 0; i < _pages.Count; i++) _pages[i].IsChecked = i == page;
        _preview.ShowRange = page == 1; _preview.ShowShape = page == 0; BuildSettings(); _settingsPage.Offset = default;
    }

    // ---- the kinds of line
    private Panel _into;
    private void Put(Control c) => _into.Children.Add(c);
    private void Words(string text) => Put(new TextBlock { Text = text, FontSize = 12, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 2) });
    private void Title(string text) => Put(new TextBlock { Text = text, Classes = { "head" }, FontSize = 12.5, Margin = new Thickness(0, 7, 0, 0) });
    private void Number(string label, string name, string tip, Func<int> get, int min, int max, int usual, AttackUnit unit, Action<int> set)
    {
        var n = new AttackNumber(label, name, tip, get(), min, max, usual, unit, v => { Edit(name + Selected, () => set(v), Redo.Nothing); foreach (var show in _numbers) show(); });
        _numbers.Add(() => n.Show(get())); Put(n);
    }
    private void Line(string label, string tip, Control c)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("92,*"), ColumnSpacing = 8, MinHeight = 32 };
        var t = new TextBlock { Text = label, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        if (tip != null) { ToolTip.SetTip(t, tip); ToolTip.SetTip(c, tip); }
        g.Children.Add(t); Grid.SetColumn(c, 1); g.Children.Add(c); Put(g);
    }
    private void Choice(string label, string name, string tip, (int, string)[] values, int now, Action<int> set)
    {
        var box = _window.Choice(values, now, v => Edit(null, () => set(v))); box.Name = name; box.FontSize = 12.5; Line(label, tip, box);
    }
    private static (int, string)[] Names(params string[] names) => names.Select((n, i) => (i, n)).ToArray();
    private void Check(string text, string name, string tip, bool now, Action<bool> set)
    {
        var c = new CheckBox { Content = new TextBlock { Text = text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap }, Name = name, IsChecked = now, MinHeight = 28 };
        if (tip != null) ToolTip.SetTip(c, tip);
        c.IsCheckedChanged += (_, _) => Edit(null, () => set(c.IsChecked == true)); Put(c);
    }

    private void BuildSettings()
    {
        if (_settingsPage == null) return;
        var offset = _settingsPage.Offset; _fields.Children.Clear(); _numbers.Clear(); _into = _fields;
        if (_page == 1) PlanSettings(); else if (AttackStages.In(Plan, Stages[Stage]).Count == 0) Words($"Stage {Stage + 1} has no attack yet. Choose one in the gallery at the left."); else AttackSettings();
        _settingsPage.Offset = offset;
    }

    // ---------------------------------------------------------------- the chosen attack
    private static readonly string[] s_arts = { "What fits", "Stroke of a blade", "Jaws", "Claw marks", "Blow", "Spark", "Flame", "Ice", "Ball of light", "Blade", "Rock", "Seed", "Arrow", "Bone", "Beam", "Boomerang", "Dust" };
    private sealed record ArtChoice(int Art, string Name, Bitmap Picture);

    private void AttackSettings()
    {
        var p = Attack; int at = Selected;
        var name = new TextBox { Name = "AttackPhaseName", Text = p.Name, FontSize = 13.5, FontWeight = FontWeight.SemiBold, MaxLength = 80 };
        name.TextChanged += (_, _) => { if (p.Name != (name.Text ?? "")) Edit("attack name " + at, () => p.Name = name.Text ?? "", Redo.Nothing); };
        Put(name);
        var acts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        acts.Children.Add(Tool(s_power, p.Off ? "Switched off" : null, "AttackOff", p.Off ? "It is switched off and passed over. Click: on again (O)" : "Switch it off without losing it (O)", SwitchChosen));
        acts.Children.Add(Tool(s_twice, null, "AttackPhaseDuplicate", "Duplicate (Ctrl+D)", DuplicateChosen));
        acts.Children.Add(Tool(s_copy, null, "AttackPhaseCopy", "Copy, for another stage or another enemy (Ctrl+C)", CopyChosen));
        acts.Children.Add(Tool(Ui.Star, null, "AttackPhaseKeep", "Keep it in Mine, for every enemy", KeepAttack));
        acts.Children.Add(Tool(s_bin, null, "AttackPhaseRemove", "Take it out (Delete)", RemoveChosen));
        Put(acts);
        int shared = AttackStages.Shared(Plan, p);
        if (shared > 1)
        {
            var own = Small("Only in this stage", "AttackMakeOwn", "The other stages keep it as it is; changes here are for this stage alone", MakeOwn);
            var line = new DockPanel { Margin = new Thickness(0, 2, 0, 0) }; DockPanel.SetDock(own, Dock.Right); line.Children.Add(own);
            line.Children.Add(new TextBlock { Text = $"Played in {shared} stages: a change counts for all.", FontSize = 12, Foreground = Ui.Gold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }); Put(line);
        }
        Choice("What it does", "AttackPhaseKind", null, new[] { (1, "It strikes"), (0, "It shoots"), (3, "It moves"), (2, "It rests") }, (int)p.Kind, v => Become(p, (AttackPhaseKind)v));
        switch (p.Kind) { case AttackPhaseKind.Melee: Strike(p); break; case AttackPhaseKind.Projectiles: Shots(p); break; case AttackPhaseKind.Maneuver: Move(p); break; default: Rest(p); break; }
    }

    // another kind: its usual times and figures, or a slash would last as long as a barrage
    private static void Become(EnemyAttackPhase p, AttackPhaseKind kind)
    {
        var usual = AttackGallery.Groups.SelectMany(g => g.Choices).First(c => c.Phase.Kind == kind).Phase;
        bool named = !Known(p.Name);
        p.Kind = kind; (p.Windup, p.Duration, p.Recovery) = (usual.Windup, usual.Duration, usual.Recovery);
        (p.Art, p.Cue) = (usual.Art, AttackCue.Auto); if (kind == AttackPhaseKind.Maneuver) (p.Speed, p.SpeedVariation) = (usual.Speed, usual.SpeedVariation);
        if (kind == AttackPhaseKind.Projectiles) (p.Formation, p.Count, p.Interval, p.Speed, p.Color) = (usual.Formation, usual.Count, usual.Interval, usual.Speed, usual.Color);
        if (!named) p.Name = usual.Name;
    }
    private static bool Known(string name) => AttackGallery.Groups.Any(g => g.Choices.Any(c => c.Name == name));
    // a name from the gallery follows the pattern; one of the maker's own stays
    private static void Rename(EnemyAttackPhase p, Func<EnemyAttackPhase, bool> like)
    {
        if (Known(p.Name) && AttackGallery.Groups.SelectMany(g => g.Choices).FirstOrDefault(c => c.Phase.Kind == p.Kind && like(c.Phase)) is { } c) p.Name = c.Name;
    }

    private void Times(EnemyAttackPhase p, string lasts, string lastsTip)
    {
        Title("When");
        Number("Warning", "AttackWindup", "How long one sees it coming before it can hurt", () => p.Windup, 0, 600, 120, AttackUnit.Time, v => p.Windup = v);
        Number(lasts, "AttackDuration", lastsTip, () => p.Duration, 1, 1800, 180, AttackUnit.Time, v => p.Duration = v);
        Number("Rest after", "AttackRecovery", "How long the enemy does nothing after it: the time to strike back", () => p.Recovery, 0, 600, 120, AttackUnit.Time, v => p.Recovery = v);
    }

    private void Strike(EnemyAttackPhase p)
    {
        bool wide = p.Melee is MeleePattern.Sweep or MeleePattern.Claw;
        Choice("Kind of strike", "AttackMelee", null, Names("Slash, a wide stroke", "Thrust, straight ahead", "Lunge, it jumps forward", "Slam, all around it", "Bite, close in front", "Claws, close in front"), (int)p.Melee, v => { p.Melee = (MeleePattern)v; Rename(p, c => c.Melee == p.Melee); });
        Number("Reach", "AttackReach", "From the enemy's middle to the tip", () => p.Reach, 8, 160, 96, AttackUnit.Length, v => p.Reach = v);
        if (wide) Number("Swing", "AttackArc", "How far around it goes", () => p.Arc, 0, 360, 360, AttackUnit.Turn, v => p.Arc = v);
        if (p.Melee == MeleePattern.Lunge) Number("Jumps", "AttackTravel", "How far the enemy itself goes with it", () => p.Travel, 0, 192, 128, AttackUnit.Length, v => p.Travel = v);
        Number("Takes", "AttackDamage", "What a hit takes from Link", () => p.Damage, 0, 64, 32, AttackUnit.Hearts, v => p.Damage = v);
        Times(p, "Strike", "How long the strike itself lasts. It hurts once.");
        More(() =>
        {
            if (p.Melee != MeleePattern.Slam) { Number("Thickness", "AttackWidth", "How wide the strike is across", () => p.Width, 2, 64, 40, AttackUnit.Length, v => p.Width = v); Aim(p); }
            Looks(p); Always(p);
        });
    }

    private void Shots(EnemyAttackPhase p)
    {
        bool own = p.Shot == -3; var f = p.Formation;
        Choice("Pattern", "AttackFormation", null, Names("One after the other", "Fan", "Ring, all around", "Spiral", "Circling the enemy", "Cross", "Two fans in turn", "Ring with a gap"), (int)f, v =>
        {
            p.Formation = (AttackFormation)v;
            if (p.Formation == AttackFormation.Spiral && p.Rotation == 0) p.Rotation = 15;
            if (p.Formation == AttackFormation.Orbit) p.Shot = -3;
            Rename(p, c => c.Formation == p.Formation && c.Flight == p.Flight);
        });
        if (f != AttackFormation.Stream) Number(f == AttackFormation.Spiral ? "Arms" : "Shots", "AttackCount", "How many leave at the same time", () => p.Count, 1, own ? 64 : 16, own ? 32 : 16, AttackUnit.Count, v => p.Count = v);
        if (f is AttackFormation.Fan or AttackFormation.AlternatingFan) Number("Spread", "AttackArc", "From the first shot of the fan to the last", () => p.Arc, 0, 360, 180, AttackUnit.Turn, v => p.Arc = v);
        if (f == AttackFormation.GapRing) Number("Gap", "AttackArc", "How wide the way through is", () => p.Arc, 0, 360, 180, AttackUnit.Turn, v => p.Arc = v);
        if (f == AttackFormation.Orbit)
        {
            Number("Distance", "AttackOrbitRadius", "How far from the enemy they turn", () => p.OrbitRadius, 8, 160, 96, AttackUnit.Length, v => p.OrbitRadius = v);
            Number("Turns", "AttackOrbitSpeed", "How fast they turn; below 0 the other way", () => p.OrbitSpeed, -20, 20, 20, AttackUnit.TurnEach, v => p.OrbitSpeed = v);
        }
        else Number("Speed", "AttackSpeed", "Link walks 5.6 tiles in a second", () => p.Speed, 1, 127, 96, AttackUnit.Speed, v => p.Speed = v);
        if (own) Number("Takes", "AttackDamage", "What a hit takes from Link", () => p.Damage, 0, 64, 32, AttackUnit.Hearts, v => p.Damage = v);
        if (f == AttackFormation.Orbit) Times(p, "Shooting", "How long it goes on sending them");
        else
        {
            // (what it does in a row, not how many frames it goes on: that is in the timeline, and under More)
            int Rounds() => 1 + (p.Duration - 1) / p.Interval;
            Title("When");
            Number("Warning", "AttackWindup", "How long one sees it coming before it can hurt", () => p.Windup, 0, 600, 120, AttackUnit.Time, v => p.Windup = v);
            Number("It shoots", "AttackRounds", "How often in a row", Rounds, 1, Math.Max(1, 1 + 1799 / p.Interval), Math.Max(12, Rounds()), AttackUnit.Rounds, v => p.Duration = Math.Clamp((v - 1) * p.Interval + 1, 1, 1800));
            Number("Again after", "AttackInterval", "The time from one round of shots to the next", () => p.Interval, 1, 600, 90, AttackUnit.Time, v => { int rounds = Rounds(); p.Interval = v; p.Duration = Math.Clamp((rounds - 1) * v + 1, 1, 1800); });
            OnlyInARow(p);
            Number("Rest after", "AttackRecovery", "How long the enemy does nothing after it: the time to strike back", () => p.Recovery, 0, 600, 120, AttackUnit.Time, v => p.Recovery = v);
        }
        if (own) Color(p);
        More(() =>
        {
            Title("The shots");
            var shots = new[] { (-3, "Triforge's shots") }.Concat(EventCombat.Shots.Select(s => (s.Id, "The game's: " + s.Name))).ToArray();
            Choice("What flies", "AttackProjectile", "Triforge's own shots do exactly what is set here. The game's fly, hurt and break on a shield as they always do.", shots, p.Shot, v => { p.Shot = v; if (v == -3) return; p.Count = Math.Min(16, p.Count); if (p.Formation == AttackFormation.Orbit) p.Formation = AttackFormation.Ring; });
            if (!own) Words(AttackRehearsal.Known.TryGetValue(p.Shot, out var native) ? $"The game takes {AttackPlanCheck.Hearts(native.Green)} with it, {AttackPlanCheck.Hearts(native.Blue)} in the blue mail, {AttackPlanCheck.Hearts(native.Red)} in the red one. Link's shield may stop it." : "Its damage and its flight are the game's.");
            if (own && f != AttackFormation.Orbit)
            {
                Choice("Flight", "AttackFlight", null, Names("Straight on", "Turns toward Link", "Comes back", "From side to side", "Straight, then toward Link"), (int)p.Flight, v => { p.Flight = (AttackFlight)v; Rename(p, c => c.Flight == p.Flight && (p.Flight != AttackFlight.Ballistic || c.Formation == p.Formation)); });
                if (p.Flight is AttackFlight.Homing or AttackFlight.Returning or AttackFlight.DelayedHoming) Number("Turns", "AttackTurnRate", "How sharply it can turn. 2° a frame can still be dodged", () => p.TurnRate, 1, 24, 12, AttackUnit.TurnEach, v => p.TurnRate = v);
                if (p.Flight == AttackFlight.DelayedHoming) Number("Turns after", "AttackSeekDelay", "How long it flies straight on first", () => p.SeekDelay, 0, 600, 90, AttackUnit.Time, v => p.SeekDelay = v);
            }
            if (f != AttackFormation.Orbit) Number("Goes on for", "AttackDuration", "From its first round of shots to its last", () => p.Duration, 1, 1800, 180, AttackUnit.Time, v => p.Duration = v);
            Number("In the air", "AttackLife", "How long a shot is there before it is gone", () => p.Life, 1, 900, 300, AttackUnit.Time, v => p.Life = v);
            if (f != AttackFormation.Orbit) Number("Starts", "AttackLaunchOffset", "How far before the enemy's middle a shot appears", () => p.LaunchOffset, 0, 48, 48, AttackUnit.Length, v => p.LaunchOffset = v);
            if (f != AttackFormation.Orbit) { Number("Next one turned", "AttackRotation", "How much further around the next round of shots leaves", () => p.Rotation, -360, 360, 90, AttackUnit.Turn, v => p.Rotation = v); OnlyInARow(p); }
            if (own)
            {
                Number("Size", "AttackRadius", "From the middle of a shot to its edge: what has to touch Link", () => p.Radius, 1, 12, 12, AttackUnit.Length, v => p.Radius = v);
                if (f != AttackFormation.Orbit)
                {
                    Number("Gets faster", "AttackAcceleration", "More speed in each frame; below 0 slower", () => p.Acceleration, -8, 8, 8, AttackUnit.More, v => p.Acceleration = v);
                    Number("Bends", "AttackCurve", "How much its way bends in each frame", () => p.Curve, -12, 12, 12, AttackUnit.TurnEach, v => p.Curve = v);
                }
            }
            Aim(p); if (own) Looks(p, false); Always(p);
        });
        if (own) Words("These shots fly over walls and trees.");
    }

    private void Move(EnemyAttackPhase p)
    {
        Choice("Where to", "AttackManeuver", null, Names("Straight at Link", "To his side", "Away from him", "Around him", "Ahead, the way it looks", "A step to the side", "Back, then at him"), (int)p.Maneuver, v => { p.Maneuver = (AttackManeuver)v; Rename(p, c => c.Maneuver == p.Maneuver); });
        Number("Speed", "AttackSpeed", "Link walks 5.6 tiles in a second", () => p.Speed, 1, 127, 96, AttackUnit.Speed, v => p.Speed = v);
        Times(p, "Moves", "How long it moves");
        More(() => { Number("Up to faster", "AttackSpeedVariation", "Each time by another amount up to this much faster, so that it cannot be learned by heart", () => p.SpeedVariation, 0, 126, 48, AttackUnit.Speed, v => p.SpeedVariation = v); Always(p, hurts: false); });
        Words("Walls stop it, in the game.");
    }

    private void Rest(EnemyAttackPhase p)
    {
        Number("Rests", "AttackDuration", "How long it does nothing: the time to strike it", () => p.Duration, 1, 1800, 180, AttackUnit.Time, v => p.Duration = v);
        More(() => Always(p, hurts: false));
    }

    private void Aim(EnemyAttackPhase p)
    {
        Title("Aim");
        Choice("At", "AttackAim", "At its warning: where Link stands then, so he can step aside. All the time: it goes on turning with him, while it strikes too. Ahead of him: where he is walking to.", Names("Link, at its warning", "Link, all the time", "Where the enemy looks", "Always the same way", "Ahead of Link", "First one way, then another"), (int)p.Aim, v => p.Aim = (AttackAim)v);
        if (p.Aim == AttackAim.LeadPlayer) Number("Looks ahead", "AttackLead", "100 %: where Link will be when the shot arrives, if he keeps going", () => p.LeadStrength, 0, 150, 150, AttackUnit.Percent, v => p.LeadStrength = v);
        Number(p.Aim == AttackAim.Fixed ? "Direction" : "Turned by", "AttackAngle", p.Aim == AttackAim.Fixed ? "0° right, 90° down, 180° left, −90° up" : "How far beside its aim", () => p.Angle, -360, 360, 180, AttackUnit.Turn, v => p.Angle = v);
    }

    private static Bitmap ArtPicture(int art, EnemyAttackPhase p)
    {
        var stamp = new AttackPixelArt.Stamp((AttackArt)art, 0, 0, 0, 1, p.Color, 1); var px = AttackPixelArt.Pixels(stamp); var bytes = new byte[px.Length * 4];
        for (int i = 0; i < px.Length; i++) { bytes[i * 4] = (byte)(px[i] >> 16); bytes[i * 4 + 1] = (byte)(px[i] >> 8); bytes[i * 4 + 2] = (byte)px[i]; bytes[i * 4 + 3] = (byte)(px[i] >> 24); }
        return Controls.Bitmaps.From(bytes, AttackPixelArt.Size, AttackPixelArt.Size);
    }
    private void Color(EnemyAttackPhase p)
    {
        Title("Look");
        Art(p);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
        string[] names = { "Blue", "Pink", "Gold", "Green", "White" }, colors = { "#58a9ff", "#ff8ae7", "#ffcb6b", "#6ee89f", "#ffe6ed" };
        for (int i = 0; i < 5; i++)
        {
            int v = i; var b = new Button { Name = "AttackColor" + i, Width = 30, Height = 24, Padding = new Thickness(0), CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(p.Color == i ? 2.5 : 0), BorderBrush = Ui.Cream, Background = Brushes.Transparent, Content = new Border { Width = p.Color == i ? 24 : 30, Height = p.Color == i ? 18 : 24, CornerRadius = new CornerRadius(p.Color == i ? 3 : 6), Background = Ui.Brush(colors[i]) } };
            ToolTip.SetTip(b, names[i]); b.Click += (_, _) => Edit(null, () => p.Color = v); row.Children.Add(b);
        }
        Line("Color", null, row);
    }
    private void Art(EnemyAttackPhase p)
    {
        var items = s_arts.Select((n, i) => new ArtChoice(i, n, i == 0 ? null : ArtPicture(i, p))).ToList();
        var box = new ComboBox { Name = "AttackArt", ItemsSource = items, SelectedIndex = (int)p.Art, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = 12.5, MaxDropDownHeight = 420,
            ItemTemplate = new FuncDataTemplate<ArtChoice>((a, _) =>
            {
                var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                if (a?.Picture != null) { var image = new Image { Source = a.Picture, Width = 20, Height = 20 }; RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None); line.Children.Add(image); }
                line.Children.Add(new TextBlock { Text = a?.Name, VerticalAlignment = VerticalAlignment.Center }); return line;
            }) };
        box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0 && box.SelectedIndex != (int)p.Art) Edit(null, () => p.Art = (AttackArt)box.SelectedIndex); };
        Line("Looks like", null, box);
    }
    private void Looks(EnemyAttackPhase p, bool art = true)
    {
        Title(art ? "Look and sound" : "Sound");
        if (art) Art(p);
        Choice("Sound", "AttackCue", "Heard as it strikes or shoots", Names("What fits", "None", "Sword", "Hammer", "Bow", "Fire rod", "Ice rod"), (int)p.Cue, v => p.Cue = (AttackCue)v);
    }
    private void Always(EnemyAttackPhase p, bool hurts = true)
    {
        Title("Besides");
        if (p.Kind != AttackPhaseKind.Rest) Check("Nothing hurts the enemy meanwhile", "AttackShielded", "While it strikes, shoots or moves; crystals around it show it. In the warning and the rest it can be hurt.", p.Shielded, v => p.Shielded = v);
        if (hurts && (p.Kind == AttackPhaseKind.Melee || p.Shot == -3)) Check("A better mail helps Link", "AttackMailHelps", "Half the damage in the blue mail, a quarter in the red one. Without it a hit takes the same whatever he wears.", p.MailHelps, v => p.MailHelps = v);
        Number("Once health is", "AttackHealthAtMost", "It begins only when the enemy has this much of its health or less. 0: whatever it has. The stages below set this too.", () => p.HealthAtMost, 0, 100, 100, AttackUnit.HealthFrom, v => { p.HealthAtMost = v; Stray(); });
        Number("and still above", "AttackHealthAbove", "It begins only while the enemy has more than this. 0: to the end.", () => p.HealthAbove, 0, 99, 99, AttackUnit.Percent, v => { p.HealthAbove = v; Stray(); });
    }
    // the row put in last counts only for an attack that shoots more than once
    private void OnlyInARow(EnemyAttackPhase p)
    {
        var row = (Control)_into.Children[^1];
        void See() => row.IsEnabled = p.Duration > p.Interval;
        See(); _numbers.Add(See);
    }
    // an attack given to other stages by its numbers: the timeline goes with it
    private void Stray()
    {
        if (Plan.Problem() != null) return;
        var stages = Stages; if (Stage < stages.Count && stages[Stage].Plays(Attack)) return;
        int s = stages.FindIndex(x => x.Plays(Attack)); if (s >= 0) Stage = s;
    }

    private void More(Action fill)
    {
        var inside = new StackPanel { Spacing = 5 }; var before = _into; _into = inside; fill(); _into = before;
        var more = new Expander { Name = "AttackMore", Header = "More", Content = inside, IsExpanded = s_more, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 6, 0, 0), Padding = new Thickness(8, 2, 8, 8) };
        more.PropertyChanged += (_, e) => { if (e.Property == Expander.IsExpandedProperty) s_more = more.IsExpanded; };
        Put(more);
    }

    // ---------------------------------------------------------------- the whole plan
    private void PlanSettings()
    {
        if (_setup.Numbers != null)
        {
            Title("In this event");
            var who = _window.Choice(_setup.Targets, _setup.Numbers[0], v => Edit(null, () => _setup.Numbers[0] = v, Redo.Nothing)); who.Name = "AttackPlanEnemy"; who.FontSize = 12.5; Line("Who does it", null, who);
            Check("The event waits until the plan is over", "AttackPlanWait", "The next command comes after it. The plan has to end: say how often it is played.", _setup.Numbers[1] != 0, v => { _setup.Numbers[1] = v ? 1 : 0; if (v && Plan.Loops == 0) Plan.Loops = 1; });
        }
        Title("The plan");
        Number("Played", "AttackPlanLoops", "How often it goes through all its attacks", () => Plan.Loops, 0, 99, 10, AttackUnit.Times, v => Plan.Loops = v);
        Number("Begins within", "AttackPlanRange", "How near Link must be. Farther away the enemy only does what the game made it do; what is in the air flies on.", () => Plan.Range, 0, 4096, 480, AttackUnit.Distance, v => Plan.Range = v);
        Words("The dashed ring in the picture shows it: pull its point.");
        Title("Meanwhile");
        Check("The enemy stops its own moves", "AttackPlanControlsActor", null, Plan.ControlsActor, v => Plan.ControlsActor = v);
        Put(new TextBlock { Name = "AttackPlanMovementHint", FontSize = 12, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, Text = Plan.ControlsActor
            ? "It stands, and moves only by what this plan says: a lunge, a rush." : "It walks and fights as the game made it; this plan comes on top." });
        Check("Reaches Link from the air", "AttackPlanReachesGround", "For an enemy that flies or jumps: what it does hits Link on the ground, however high it is. Without it, everything passes over him while it is up.", Plan.ReachesGround, v => Plan.ReachesGround = v);
        Title("All of it at once");
        var pace = new WrapPanel { ItemSpacing = 6, LineSpacing = 4, Children = { Small("Faster", "AttackFaster", "Every warning, attack and rest a fifth shorter", () => Tempo(.8)), Small("Slower", "AttackSlower", "Every warning, attack and rest a quarter longer", () => Tempo(1.25)) } };
        Line("Pace", null, pace);
        var harm = new WrapPanel { ItemSpacing = 6, LineSpacing = 4, Children = { Small("Weaker", "AttackWeaker", "Every attack takes a quarter of a heart less, but not less than that", () => Harm(-2)), Small("Stronger", "AttackStronger", "Every attack takes a quarter of a heart more", () => Harm(2)) } };
        Line("Damage", null, harm);
    }
    private void Tempo(double factor) => Edit(null, () =>
    {
        foreach (var p in Plan.Phases)
        {
            p.Windup = Math.Clamp((int)Math.Round(p.Windup * factor), 0, 600); p.Duration = Math.Clamp((int)Math.Round(p.Duration * factor), 1, 1800);
            p.Recovery = Math.Clamp((int)Math.Round(p.Recovery * factor), 0, 600); p.Interval = Math.Clamp((int)Math.Round(p.Interval * factor), 1, 600);
        }
    });
    private void Harm(int by) => Edit(null, () => { foreach (var p in Plan.Phases.Where(p => p.Damage > 0 && p.Kind is AttackPhaseKind.Melee or AttackPhaseKind.Projectiles && p.Damage > 0)) p.Damage = Math.Clamp(p.Damage + by, Math.Min(2, p.Damage), 64); });
}
