using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private EventPage CueTargetPage(ScriptEvent owner, EventPage page, int target) => target switch
    {
        EventCombat.ThisEvent => page ?? owner?.Pages.FirstOrDefault(),
        > 0 => Script(target)?.Pages.FirstOrDefault(p => p.Sprite >= 0),
        _ => null,
    };

    private string CueTargetProblem(EventCommand command, ScriptEvent owner = null, EventPage page = null)
    {
        int target = command.Arg(0, command.Op == "enemyanimation" ? EventCombat.Selected : EventCombat.ThisEvent);
        if (target > 0)
        {
            var source = Script(target);
            if (source == null || owner != null && source.Map != owner.Map || !source.Pages.Any(p => p.Sprite >= 0))
                return "Choose an event on this map that has a visible actor";
        }
        if (target == EventCombat.ThisEvent && page is { Sprite: < 0 } && command.Op != "visualeffect")
            return "Give this event an appearance or choose another actor";
        if (command.Op == "visualeffect" && command.Arg(1) >= EventCues.CustomEffect && _sprites != null)
        {
            var look = _sprites.Effects.FirstOrDefault(e => e.Id + EventCues.CustomEffect == command.Arg(1))?.Look;
            if (!CueAnimations(look).Any(a => a.Name == command.T)) return "Choose an available animation from this effect";
        }
        return null;
    }

    private Control CueActorChoice(EventWindow window, ScriptEvent owner, List<int> args, bool effects)
    {
        var choices = new List<(int, string)>
        {
            (EventCombat.ThisEvent, effects ? "This event’s actor or tile" : "This event’s actor"),
            (EventCombat.Selected, "Selected or spawned enemy"),
        };
        if (effects) choices.Insert(1, (0, "Link"));
        choices.AddRange(_book.Events.Where(e => e.Id != owner?.Id && (owner == null || e.Map == owner.Map) && e.Pages.Any(p => p.Sprite >= 0))
            .OrderBy(e => e.Map != OpenMapKey).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            .Select(e => (e.Id, owner == null ? $"{EventTitle(e)} · {e.Map}" : EventTitle(e))));
        if (choices.All(x => x.Item1 != args[0])) choices.Add((args[0], $"Event {args[0]} · unavailable"));
        var actor = window.Choice(choices, args[0], v => args[0] = v, rebuild: true);
        actor.Name = "CueActor";
        return EventWindow.Row(effects ? "At" : "Actor", actor);
    }

    private static SpriteEntry CueArt(GameSprites model, int sprite, int variant)
    {
        var original = model.All.FirstOrDefault(s => s.Id == sprite);
        return model.Variants.FirstOrDefault(s => variant > 0 && s.Variant == variant && s.Id == sprite) ?? original;
    }

    private LookModel CueLookForPage(EventPage page) => _sprites == null || page == null ? null
        : CueArt(_sprites, page.Sprite, page.EnemyVariant)?.Look ?? CueArt(_sprites, page.Sprite, 0)?.Look;

    // The deferred Story editor still opens existing named commands in its compact editor.
    private Control EnemyAnimationField(string value, Action<string> changed)
    {
        var panel = new StackPanel { Spacing = 6 };
        var name = new TextBox { Text = value ?? "", Watermark = "Animation name" };
        name.TextChanged += (_, _) => changed(name.Text ?? "");
        panel.Children.Add(name);
        var names = _sprites?.All.Concat(_sprites.Variants).SelectMany(s => CueAnimations(s.Look))
            .Select(a => a.Name).Distinct().OrderBy(s => s).ToArray() ?? [];
        if (names.Length > 0)
        {
            var list = new ComboBox { ItemsSource = names, SelectedItem = names.Contains(value) ? value : null };
            list.SelectionChanged += (_, _) => { if (list.SelectedItem is string selected) name.Text = selected; };
            panel.Children.Add(list);
        }
        return panel;
    }

    internal Task<bool> TestEditActorCue(EventCommand command, ScriptEvent owner, EventPage page) =>
        EditCommand(this, command, owner, activePage: page);

    private static AnimationModel[] CueAnimations(LookModel look) => look == null ? [] : look.Animations
        .Where(a => !string.IsNullOrWhiteSpace(a.Name) && a.Frames.Count > 0 && a.Frames.All(i => i >= 0 && i < look.Pictures.Count))
        .GroupBy(a => a.Name, StringComparer.Ordinal).Select(g => g.Last()).OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToArray();

    private static void ShowNamedCue(CuePreview preview, LookModel look, AnimationModel animation)
    {
        if (animation == null) { preview.Set([], "Choose an animation to preview it."); return; }
        var bitmaps = animation.Frames.Distinct().ToDictionary(i => i, i => (IImage)PreviewBitmap(look.Pictures[i], look.FrameWidth, look.FrameHeight, 100));
        preview.Set(animation.Frames.Select((frame, i) => (bitmaps[frame], i < animation.Times.Count ? Math.Max(1, animation.Times[i]) : 8)));
    }

    private static void NamedCueList(Panel host, CuePreview preview, LookModel look, StrongBox<string> text, bool allowName)
    {
        var options = CueAnimations(look);
        var list = new ListBox { Name = "CueAnimationList", MaxHeight = 190, MinHeight = 52, ItemsSource = options.Select(a => a.Name).ToArray() };
        var name = new TextBox { Name = "EnemyAnimationName", Text = text.Value, Watermark = "Animation name" };
        void SelectName(string value)
        {
            text.Value = value;
            list.SelectedIndex = Array.FindIndex(options, a => a.Name == value);
            ShowNamedCue(preview, look, options.FirstOrDefault(a => a.Name == value));
        }
        name.TextChanged += (_, _) => SelectName(name.Text ?? "");
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is not string selected || selected == text.Value) return;
            if (allowName) name.Text = selected;
            else SelectName(selected);
        };
        if (options.Length > 0) host.Children.Add(list);
        else host.Children.Add(EventWindow.Note("This appearance has no named animations. Choose captured native motion or add an animation in Database → Look."));
        if (allowName)
            host.Children.Add(EventWindow.Row("Name", name, "Use a name from the look the actor will have when this command runs."));
        SelectName(text.Value);
    }

    // The capture knows the native frame numbers, not the intent of every AI state.
    // Name the known sequences, otherwise use stable pose identifiers instead of inventing attacks.
    private static string PoseName(int graphics, int direction) => $"Pose {graphics} · direction {direction}";

    private Control StandingAnimationField(EventPage page)
    {
        var host = new StackPanel { Spacing = 5, IsVisible = page.Stepping && !page.GameBehavior && page.Sprite >= 0 };
        if (!host.IsVisible) return host;
        var chooser = new ComboBox { Name = "StandingAnimation", HorizontalAlignment = HorizontalAlignment.Stretch };
        var preview = new CuePreview();
        host.Children.Add(EventWindow.Row("Standing animation", chooser, "Loops while this event stands; moving actors still use their locomotion animation."));
        host.Children.Add(preview);
        _ = Load();
        return host;

        async Task Load()
        {
            try
            {
                var model = await CombatModel();
                var look = CueArt(model, page.Sprite, page.EnemyVariant)?.Look ?? CueArt(model, page.Sprite, 0)?.Look;
                var frames = await model.Frames(page.Sprite);
                var images = frames.Select(f => (IImage)PreviewBitmap(f.Pixels, f.Width, f.Height, 100)).ToArray();
                var timeline = model.Timeline(page.Sprite);
                var options = new List<(string Id, string Label, Action Show)>();
                var walking = await model.DirectionalFrames(page.Sprite, Facing.Down);
                void Add(string id, string label, Action show) => options.Add((id, label, show));
                Add("", "Directional stepping (automatic)", () => preview.Set(walking.Select(f => ((IImage)PreviewBitmap(f.Pixels, f.Width, f.Height, 100), 16))));
                foreach (var animation in CueAnimations(look))
                    Add("custom:" + animation.Name, animation.Name, () => ShowNamedCue(preview, look, animation));
                if (timeline.Any(i => i >= 0))
                    Add("native:motion", "Captured native motion", () => preview.Set(timeline.Select(i => (i < 0 ? null : images[i], 1))));
                foreach (var (key, index) in frames.Select((f,i) => (f.Graphics << 8 | f.Direction,i)).GroupBy(x=>x.Item1).Select(g=>g.First()))
                    Add("native:pose:" + key, PoseName(frames[index].Graphics, frames[index].Direction), () => preview.Set([(images[index], 30)]));
                string current = page.StandingAnimation ?? "";
                if (!options.Any(x => x.Id == current)) Add(current, "Unavailable clip (uses automatic stepping)", () => preview.Set([]));
                chooser.ItemsSource = options.Select(o => o.Label).ToArray();
                chooser.SelectedIndex = options.FindIndex(o => o.Id == current);
                options[chooser.SelectedIndex].Show();
                chooser.SelectionChanged += (_, _) =>
                {
                    if (chooser.SelectedIndex < 0) return;
                    var selected = options[chooser.SelectedIndex];
                    page.StandingAnimation = selected.Id.Length == 0 ? null : selected.Id;
                    selected.Show();
                };
            }
            catch (Exception e) { preview.Set([], "Could not load this appearance. " + e.Message); }
        }
    }

    private async Task LoadActorAnimation(EventWindow window, Panel host, CuePreview preview, EventPage page, List<int> args, StrongBox<string> text, Action<bool> poseReady)
    {
        int mode = args[3];
        try
        {
            var model = await CombatModel();
            var source = new StackPanel { Spacing = 6 };
            var choices = new StackPanel { Spacing = 6 };
            host.Children.Add(source);
            host.Children.Add(choices);
            var previewSource = CueArt(model, page?.Sprite ?? -1, page?.EnemyVariant ?? 0);
            bool dynamicActor = args[0] != EventCombat.ThisEvent || previewSource == null;
            int request = 0;
            if (dynamicActor)
            {
                var catalog = model.Variants.Concat(model.All).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToArray();
                var entries = new[] { (-1, "Choose an appearance…") }
                    .Concat(catalog.Select((s, i) => (i, s.Name + (s.Variant > 0 ? " · variant" : ""))));
                var picker = window.Choice(entries, Array.IndexOf(catalog, previewSource), i =>
                {
                    if (i >= 0 && i < catalog.Length) _ = DrawChoices(catalog[i]);
                });
                picker.Name = "CueAnimationSource";
                source.Children.Add(EventWindow.Row("Browse appearance", picker, "Choose the artwork to preview. The command still uses its selected actor at runtime."));
            }
            else source.Children.Add(EventWindow.Note($"Previewing {previewSource.Name} on this page."));
            await DrawChoices(previewSource);

            async Task DrawChoices(SpriteEntry entry)
            {
                int current = ++request;
                poseReady(false);
                choices.Children.Clear();
                preview.Set([], "Choose an appearance to preview its pictures.");
                if (mode == EventCues.Named)
                {
                    var look = entry?.Look ?? model.All.FirstOrDefault(s => s.Id == entry?.Id)?.Look;
                    NamedCueList(choices, preview, look, text, allowName: true);
                    return;
                }
                if (entry == null) return;
                choices.Children.Add(EventWindow.Note("Loading captured pictures…"));
                var frames = await model.Frames(entry.Id);
                if (request != current) return;
                choices.Children.Clear();
                if (frames.Count == 0) { preview.Set([], "The game did not capture a standalone picture for this sprite."); return; }
                IImage ImageOf(FramePicture frame) => PreviewBitmap(frame.Pixels, frame.Width, frame.Height, 100);
                if (mode == EventCues.NativeMotion)
                {
                    var images = frames.Select(ImageOf).ToArray();
                    var timeline = model.Timeline(entry.Id);
                    var clips = new List<(int Id, string Name, (IImage Image, int Frames)[] Frames)>();
                    clips.Add((0, "Captured native motion", timeline.Any(i => i >= 0) ? timeline.Select(i => (i < 0 ? null : images[i], 1)).ToArray() : [(images[0], 30)]));
                    foreach (var way in Enum.GetValues<Facing>())
                    {
                        var step = await model.DirectionalFrames(entry.Id, way);
                        if (request != current) return;
                        if (step.Count > 0) clips.Add(((int)way + 1, $"Directional stepping · {way}", step.Select(f => (ImageOf(f), 8)).ToArray()));
                    }
                    var picker = new ListBox { Name = "CueNativeClip", MaxHeight = 165, ItemsSource = clips.Select(c => c.Name).ToArray() };
                    picker.SelectedIndex = Math.Max(0, clips.FindIndex(c => c.Id == args[4]));
                    preview.Set(clips[picker.SelectedIndex].Frames);
                    picker.SelectionChanged += (_, _) => { if (picker.SelectedIndex < 0) return; var clip = clips[picker.SelectedIndex]; args[4] = clip.Id; preview.Set(clip.Frames); };
                    choices.Children.Add(EventWindow.Row("Native animation", picker));
                    choices.Children.Add(EventWindow.Note("This plays the game's captured picture sequence at the actor's position. Use the commands for moving and for enemies to say what it does."));
                }
                else
                {
                    var poses = frames.GroupBy(f => f.Graphics << 8 | f.Direction).ToDictionary(g => g.Key, g => g.First());
                    var images = poses.ToDictionary(p => p.Key, p => ImageOf(p.Value));
                    var picker = new ListBox { Name = "CuePose", MaxHeight = 188 };
                    foreach (var (key, pose) in poses)
                    {
                        var picture = new Image { Source = images[key], Width = 42, Height = 36, Stretch = Stretch.Uniform };
                        RenderOptions.SetBitmapInterpolationMode(picture, BitmapInterpolationMode.None);
                        picker.Items.Add(new ListBoxItem { Tag = key, Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
                            Children = { picture, new TextBlock { Text = PoseName(pose.Graphics, pose.Direction), VerticalAlignment = VerticalAlignment.Center } } } });
                    }
                    picker.SelectedItem = picker.Items.Cast<ListBoxItem>().FirstOrDefault(item => Equals(item.Tag, args[4]));
                    picker.SelectionChanged += (_, _) => { if (picker.SelectedItem is ListBoxItem { Tag: int pose }) { args[4] = pose; ShowPose(); } };
                    var duration = window.Number(args[5], 1, 600, v => { args[5] = v; ShowPose(); });
                    duration.Name = "CuePoseDuration";
                    choices.Children.Add(EventWindow.Row("Native pose", picker));
                    choices.Children.Add(EventWindow.Row("Hold (frames)", duration));
                    void ShowPose()
                    {
                        bool available = images.TryGetValue(args[4], out var image);
                        poseReady(available);
                        if (available) preview.Set([(image, args[5])]);
                        else preview.Set([], "Choose one of this sprite's captured poses.");
                    }
                    ShowPose();
                }
            }
        }
        catch (Exception e) { preview.Set([], "Could not load this appearance. " + e.Message); }
    }

    private static bool TryCueColor(TextBox box, out int rgb)
    {
        string text = box.Text?.Trim().TrimStart('#') ?? "";
        rgb = 0;
        return text.Length == 6 && int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb);
    }

    private static Control CueColorField(int current, string name, Action<int> change, out TextBox field)
    {
        var text = field = new TextBox { Name = name, Text = $"#{current:X6}", Width = 100, MaxLength = 7 };
        var swatch = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(5), VerticalAlignment = VerticalAlignment.Center };
        var presets = new WrapPanel();
        foreach (var (label, rgb) in new[] { ("Orange", 0xff7838), ("Cyan", 0x60d8ff), ("Red", 0xe94563), ("Green", 0x68e0a3), ("Purple", 0xb26dff), ("Gold", 0xf5d562) })
        {
            var button = new Button { Background = new SolidColorBrush(Color.FromUInt32(0xff000000u | (uint)rgb)), Width = 22, Height = 22,
                MinWidth = 0, MinHeight = 0, Padding = new Thickness(0), Margin = new Thickness(3), Content = "" };
            ToolTip.SetTip(button, label);
            button.Click += (_, _) => text.Text = $"#{rgb:X6}";
            presets.Children.Add(button);
        }
        void Update()
        {
            bool valid = TryCueColor(text, out int value);
            text.Foreground = valid ? Ui.Cream : Ui.Bad;
            if (!valid) return;
            swatch.Background = new SolidColorBrush(Color.FromUInt32(0xff000000u | (uint)value));
            change(value);
        }
        swatch.Background = new SolidColorBrush(Color.FromUInt32(0xff000000u | (uint)current));
        text.TextChanged += (_, _) => Update();
        return new StackPanel { Spacing = 4, Children = { new StackPanel { Spacing = 6, Orientation = Orientation.Horizontal, Children = { swatch, text } }, presets } };
    }

    private static WriteableBitmap TintCuePreview(WriteableBitmap source, int rgb)
    {
        int width = source.PixelSize.Width, height = source.PixelSize.Height;
        var pixels = new uint[width * height];
        var row = new byte[width * 4];
        var tint = EventCues.Tint(rgb);
        using var locked = source.Lock();
        for (int y = 0; y < height; y++)
        {
            Marshal.Copy(locked.Address + y * locked.RowBytes, row, 0, row.Length);
            for (int x = 0; x < width; x++)
            {
                int i = x * 4;
                uint color = (uint)row[i + 3] << 24 | (uint)row[i] << 16 | (uint)row[i + 1] << 8 | row[i + 2];
                pixels[y * width + x] = (color & 0xff000000u) | (tint(color) & 0x00ffffffu);
            }
        }
        return PreviewBitmap(pixels, width, height, 100);
    }

    private Func<string> ActorCueSettings(EventWindow window, Panel panel, EventCommand command, ScriptEvent owner, EventPage page, List<int> args, StrongBox<string> text)
    {
        panel.Children.Add(CueActorChoice(window, owner, args, command.Op == "visualeffect"));
        var targetPage = CueTargetPage(owner, page, args[0]);
        Control Wait(int index) => window.Check("Wait until finished", args[index] != 0, v => args[index] = v ? 1 : 0);
        if (command.Op == "actorexplode")
        {
            panel.Children.Add(EventWindow.Row("After the explosion", window.Choice([(1, "Remove actor for this visit"), (0, "Keep the actor")], args[1], v => args[1] = v)));
            panel.Children.Add(EventWindow.Note("For a one-time encounter across visits, set a self switch after the explosion and use an empty page that requires that switch."));
            return null;
        }

        var preview = new CuePreview();
        window.Page("Preview").Children.Add(preview);
        switch (command.Op)
        {
            case "enemyanimation":
                panel.Children.Add(EventWindow.Row("Animation", window.Choice([(EventCues.Named, "Named animation"), (EventCues.NativeMotion, "Captured native motion"),
                    (EventCues.NativePose, "Hold a native pose"), (EventCues.Restore, "Restore the normal look")], args[3], v => { if (args[3] != v) args[4] = 0; args[3] = v; }, rebuild: true)));
                if (args[3] == EventCues.Restore)
                {
                    preview.Set([], "Returns to the actor’s current appearance and normal animation.");
                    return null;
                }
                var content = new StackPanel { Spacing = 6 };
                panel.Children.Add(content);
                panel.Children.Add(window.Check("Loop", args[1] != 0, loop => { args[1] = loop ? 1 : 0; if (loop) args[2] = 0; window.Rebuild(); }));
                if (args[1] == 0) panel.Children.Add(Wait(2));
                bool poseReady = false;
                _ = LoadActorAnimation(window, content, preview, targetPage, args, text, ready => poseReady = ready);
                return () => args[3] switch
                {
                    EventCues.Named when string.IsNullOrWhiteSpace(text.Value) => "Choose a named animation or select Restore the normal look",
                    EventCues.NativePose when !poseReady => "Choose an available captured pose",
                    _ => null,
                };
            case "actorflash":
                WriteableBitmap source = null;
                void UpdatePreview()
                {
                    if (source != null) preview.Set([(TintCuePreview(source, args[1]), args[3]), (TintCuePreview(source, args[2]), args[3])]);
                }
                panel.Children.Add(EventWindow.Row("First color", CueColorField(args[1], "CueFirstColor", rgb => { args[1] = rgb; UpdatePreview(); }, out var first)));
                panel.Children.Add(EventWindow.Row("Second color", CueColorField(args[2], "CueSecondColor", rgb => { args[2] = rgb; UpdatePreview(); }, out var second)));
                panel.Children.Add(EventWindow.Row("Frames per color", window.Number(args[3], 3, 60, v => { args[3] = v; UpdatePreview(); }), "60 frames is one second."));
                panel.Children.Add(EventWindow.Row("Repeats", window.Number(args[4], 1, 30, v => args[4] = v), "One repeat shows both colors."));
                panel.Children.Add(Wait(5));
                _ = ReadArt();
                async Task ReadArt()
                {
                    if (targetPage?.Sprite >= 0) source = await SpritePreview(targetPage.Sprite, targetPage.EnemyVariant);
                    if (source == null) preview.Set([], "Test draft shows the colors on the actor chosen at runtime.");
                    else UpdatePreview();
                }
                return () => TryCueColor(first, out _) && TryCueColor(second, out _) ? null : "Enter both colors as six hexadecimal digits, or choose a swatch";
            case "visualeffect":
                var effects = new StackPanel { Spacing = 6 };
                panel.Children.Add(effects);
                panel.Children.Add(Wait(2));
                _ = LoadEffects(window, effects, preview, args, text);
                return null;
            default: return null;
        }
    }

    private async Task LoadEffects(EventWindow window, Panel panel, CuePreview preview, List<int> args, StrongBox<string> text)
    {
        try
        {
            var model = await CombatModel();
            var art = model.Effects.Where(e => CueAnimations(e.Look).Length > 0).ToDictionary(e => e.Id + EventCues.CustomEffect);
            var choices = EventCues.EffectNames.Select((name, i) => (i, name)).Concat(art.Select(e => (e.Key, e.Value.Name + " · custom"))).ToList();
            if (choices.All(c => c.Item1 != args[1])) choices.Add((args[1], "Unavailable effect"));
            var names = new StackPanel { Spacing = 6 };
            var picker = window.Choice(choices, args[1], value => { args[1] = value; text.Value = ""; ShowEffect(); });
            picker.Name = "CueEffect";
            panel.Children.Add(EventWindow.Row("Effect", picker));
            panel.Children.Add(names);
            ShowEffect();

            void ShowEffect()
            {
                names.Children.Clear();
                if (art.TryGetValue(args[1], out var chosen)) NamedCueList(names, preview, chosen.Look, text, allowName: false);
                else preview.Set([], "Use Test draft to see the particles at the chosen location.");
            }
        }
        catch (Exception e) { preview.Set([], "Could not load the effects. " + e.Message); }
    }
}
