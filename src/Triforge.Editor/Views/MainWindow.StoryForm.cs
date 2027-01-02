using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Modding;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private Control _storyDraft;

    private void PlaceStoryDraft(int x, int y, int kind)
    {
        ShowStory(0);
        if (_storyView == null) return;
        var e = new ScriptEvent { Map = OpenMapKey, Name = "New event", X = x, Y = y };
        if (kind is -2 or -3)
        {
            e.Name = kind == -3 ? "Shopkeeper" : "Villager";
            e.Pages[0].Sprite = (int)SpriteId.KakarikoAdult;
            e.Pages[0].Commands.Add(kind == -3 ? new EventCommand("shop", "", (int)ReceiptId.ThreeBombs, 30,
                (int)ReceiptId.TenArrows, 20) : EventCommand.Say("Welcome!"));
        }
        StoryForm(e, true);
    }

    private void NewSharedStory() => StoryForm(new ScriptEvent
    {
        Id = -1, Map = "Common", Name = "New common event",
        Pages = new() { new EventPage { Trigger = EventTrigger.Call } }
    }, true);

    private void StoryForm(ScriptEvent source, bool fresh = false, EventCommand guard = null, int guardPage = 0,
        int predecessor = 0, int predecessorPage = 0, int expandedCommand = -1)
    {
        if (_storyDraft != null || _storyView == null || source == null || source.Pages.Count == 0) return;
        bool shared = source.Id < 0;
        var pages = source.Pages.Select(p => PageFrom(PageJson(p))).ToList();
        var extraActors = new List<ScriptEvent>();
        var editedActors = new Dictionary<int,ScriptEvent>();
        var directorDraft = new ScriptEvent { Id = source.Id == 0 ? int.MaxValue : source.Id, Name = source.Name,
            Map = source.Map, X = source.X, Y = source.Y, Pages = pages };
        Func<Task> refreshDirector = null;
        Func<SceneSetup> previewSetup = () => new SceneSetup();
        var refreshTimer = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        refreshTimer.Tick += (_, _) => { refreshTimer.Stop(); if (refreshDirector != null) _ = refreshDirector(); };
        void QueueStage() { refreshTimer.Stop(); refreshTimer.Start(); }
        var voice = VoiceOf(source);
        var voicePage = pages.FirstOrDefault(p => p.Commands.Any(c => ReadVoice(c) != null));
        voicePage?.Commands.RemoveAll(c => ReadVoice(c) != null);
        var profile = new TextBlock { Foreground = Ui.Gold, FontSize = 13, TextWrapping = TextWrapping.Wrap };
        void Profile(Voice v)
        {
            voice = v;
            profile.IsVisible = v != null;
            profile.Text = v == null ? "" : $"{v.Name}  /  {v.Habit}";
        }
        Profile(voice);
        int index = guardPage;
        if (guard!=null)
        {
            // This is a private copy until Apply. Preserve existing nested branches.
            pages[index].Commands.Insert(0,guard);
            pages[index].Commands.Add(new EventCommand("end"));
        }
        var name = new TextBox { Name = "DraftName", Text = source.Name, PlaceholderText = "Event name" };
        var body = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 10, 0) };
        var scroll = new ScrollViewer { Content = body };
        var problem = Label("", Ui.Bad);
        var header = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 0, 10) };
        var footer = new StackPanel { Spacing = 5, Margin = new Thickness(0, 8, 0, 0) };
        var actions = new WrapPanel();
        var apply = ButtonFor("Apply changes", "DraftApply", () => _ = Apply());
        apply.Classes.Add("gold");
        actions.Children.Add(apply);
        if (!shared) actions.Children.Add(ButtonFor(FixedScene(source) ? "Apply & play game" : "Apply & test in game", "DraftTest", () => _ = Apply(true)));
        ToolTip.SetTip(apply, "Update the project. Use Save to keep the changes on disk.");
        actions.Children.Add(ButtonFor("Cancel edits", "DraftCancel", () => Finish(_storyId)));
        footer.Children.Add(problem);
        footer.Children.Add(actions);
        var draftLocation = Label(shared ? "Common event  ·  available everywhere" :
            $"{StoryMap(source.Map)?.Name ?? source.Map}  ·  tile {source.X}, {source.Y}", Ui.Gold);
        header.Children.Add(draftLocation);
        header.Children.Add(name);
        if (guard!=null) header.Children.Add(Label("Review condition · "+EventCommands.Describe(guard,_book),Ui.Gold));
        header.Children.Add(profile);
        if (predecessor != 0)
            header.Children.Add(Label($"Continues after {EventTitle(StoryNodes().First(e => e.Id == predecessor))} · page {predecessorPage + 1}. A saved switch enables this scene on its destination map; it runs when its trigger fires.", Ui.Gold));
        var tabs = new WrapPanel();
        if (!shared) header.Children.Add(new ScrollViewer { Content = tabs, MaxHeight = 90 });
        static TextBlock Label(string text, IBrush brush) => new()
        { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = brush, FontSize = 13 };
        static Button ButtonFor(string title, string key, Action click)
        {
            var button = new Button { Content = title, Name = key, Margin = new Thickness(0, 0, 4, 2) };
            button.Click += (_, _) => click();
            return button;
        }
        void Finish(int key)
        {
            _pages.Children.Remove(_storyDraft);
            _storyDraft = null;
            _editorTab.IsEnabled = OverviewTab.IsEnabled = _storyTab.IsEnabled = true;
            ShowStory(key);
        }
        async Task Apply(bool play = false)
        {
            problem.Text = "";
            if (string.IsNullOrWhiteSpace(name.Text)) { problem.Text = "Give this event a name."; return; }
            foreach (var p in pages)
            {
                if (shared && p.Trigger is EventTrigger.Parallel or EventTrigger.Autorun && p.Switch1 < 1)
                { problem.Text = "Choose a switch to start this event."; return; }
                if (p.Trigger == EventTrigger.Scene && !GameScenes.AtOnce(p.Commands) &&
                    PageJson(p) != PageJson(source.Pages[pages.IndexOf(p)]))
                { problem.Text = "This scene has delayed actions. Review the timing in Advanced."; return; }
                if (Problems(p.Commands, $"Page {pages.IndexOf(p) + 1}", p.Trigger) is string issue)
                { problem.Text = issue; return; }
                if (p.Commands.Any(c => c.Op == "text" && string.IsNullOrWhiteSpace(c.T)))
                { problem.Text = "Write the dialogue or remove the empty line."; return; }
            }
            var playSetup = previewSetup();
            if(play && !FixedScene(source) && playSetup.Variables.Keys.Any(n=>GameState.Variable(n)?.ReadOnly==true))
            { problem.Text="This setup changes a derived game value. Use the related item or prize switches for game playback.";return; }
            if (play && !FixedScene(source) && playSetup.Active(directorDraft) < 0)
            { problem.Text="No page is active in the preview setup. Choose Starting state and enable its requirements."; return; }
            int bridge = 0;
            ScriptEvent previous = null;
            if (fresh && !shared)
            {
                var map = StoryMap(source.Map);
                if (!StoryWritable(map)) { problem.Text = "Choose an editable map."; return; }
                int side = map.Kind == MapKind.Area && MapCatalog.IsLarge(map.Id) ? 64 : 32;
                var field = map.Kind == MapKind.Field ? _project.Map(map.Id) : null;
                if (source.X < 0 || source.Y < 0 || source.X >= (field?.Width ?? side) || source.Y >= (field?.Height ?? side))
                { problem.Text = "Choose a tile inside the destination map."; return; }
            }
            if (predecessor != 0)
            {
                previous = StoryNodes().FirstOrDefault(e => e.Id == predecessor);
                var target = new ScriptEvent { Id = Math.Max(1, _book.Events.Select(e => e.Id).DefaultIfEmpty().Max() + 1), Pages = pages };
                string error = StoryGateProblem(previous, predecessorPage, target, 0);
                if (error != null) { problem.Text = error; return; }
                bridge = _book.Switches.Count + 1;
                while (bridge <= 5000 && (UsesOf(false, bridge).Count != 0 ||
                    _book.Gates?.Any(g => g.Kind == GateKind.Switch && g.A == bridge) == true)) bridge++;
                if (bridge > 5000) { problem.Text = "No unused story switch is available."; return; }
            }
            foreach (var actor in extraActors)
            {
                var map = StoryMap(source.Map);
                int side = map.Kind == MapKind.Area && MapCatalog.IsLarge(map.Id) ? 64 : 32;
                var field = map.Kind == MapKind.Field ? _project.Map(map.Id) : null;
                if (actor.X < 0 || actor.Y < 0 || actor.X >= (field?.Width ?? side) || actor.Y >= (field?.Height ?? side))
                { problem.Text = "Place every new actor inside the map."; return; }
            }
            int id = source.Id;
            var step = Begin(fresh ? "Create story event" : "Edit story event", new[] { "book" }, MapNode.None);
            if (shared)
            {
                var c = fresh ? new CommonEvent { Id = _book.NewCommonId() } : _book.Common.Single(c => c.Id == -id);
                if (fresh) _book.Common.Add(c);
                id = -c.Id;
                c.Name = name.Text.Trim();
                c.Trigger = pages[0].Trigger;
                if (c.Trigger is EventTrigger.Parallel or EventTrigger.Autorun) c.Switch = pages[0].Switch1;
                c.Commands = pages[0].Commands;
            }
            else
            {
                if (fresh) { source.Id = id = _book.NewEventId(); _book.Events.Add(source); }
                source.Name = name.Text.Trim();
                source.X = directorDraft.X; source.Y = directorDraft.Y;
                if (voice != null) RememberVoice(voicePage ?? pages[0], voice);
                source.Pages = pages;
            }
            var actorIds = new Dictionary<int,int>();
            foreach (var actor in extraActors)
            {
                int temporary = actor.Id; actor.Id = _book.NewEventId(); actorIds[temporary] = actor.Id;
                actor.Map = source.Map; _book.Events.Add(actor);
            }
            foreach(var actor in editedActors.Values)
            {
                int actorIndex=_book.Events.FindIndex(e=>e.Id==actor.Id);
                if(actorIndex>=0)_book.Events[actorIndex]=actor;
            }
            foreach (var command in pages.SelectMany(p => p.Commands))
                if (command.Op is "route" or "look" or "balloon" or "callevent" && actorIds.TryGetValue(command.Arg(0), out int realId)) command.N[0] = realId;
            if (previous != null)
            {
                while (_book.Switches.Count < bridge - 1) _book.Switches.Add("");
                _book.Switches.Add($"After {EventTitle(previous)} {StoryKey(previous.Id)}");
                previous.Pages[predecessorPage].Commands.Add(EventCommand.SetSwitch(bridge, true));
                if (pages[0].Switch1 == 0) pages[0].Switch1 = bridge; else pages[0].Switch2 = bridge;
            }
            End(step);
            _storyDraft.IsEnabled = false;
            try { if (_open != null) await LoadEvents(_open); }
            finally { Finish(id); }
            if (play) { if (bridge>0) playSetup.Switches.Add(bridge); await TestStoryScene(id, playSetup); }
        }

        ComboBox Pick(string key, IEnumerable<(int, string)> items, int value, Action<int> set)
        {
            var options = items.ToList();
            if (!options.Any(c => c.Item1 == value)) options.Insert(0, (value, $"Current value {value}"));
            var box = new ComboBox { Name = key, ItemsSource = options.Select(c => c.Item2).ToArray(),
                SelectedIndex = options.FindIndex(c => c.Item1 == value), HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) { set(options[box.SelectedIndex].Item1); QueueStage(); } };
            return box;
        }
        NumericUpDown Number(string key, int min, int max, int value, Action<int> set)
        {
            var field = new NumericUpDown { Name = key, Minimum = Math.Min(min, value), Maximum = Math.Max(max, value),
                Value = value, Increment = 1, FormatString = "0", HorizontalAlignment = HorizontalAlignment.Stretch };
            field.ValueChanged += (_, _) => { if (field.Value is decimal v) { set((int)v); QueueStage(); } };
            return field;
        }
        static void Field(Panel panel, string title, Control control)
        {
            panel.Children.Add(Label(title, Ui.Muted));
            panel.Children.Add(control);
        }

        void Draw(int expanded = -1, bool top = false)
        {
            problem.Text = "";
            QueueStage();
            tabs.Children.Clear();
            body.Children.Clear();
            if (top) scroll.Offset = default;
            for (int i = 0; i < pages.Count; i++)
            {
                int pos = i;
                var tab = ButtonFor($"Page {i + 1}", $"DraftPage{i}", () => { index = pos; Draw(top: true); });
                if (index == i) tab.Classes.Add("gold");
                tabs.Children.Add(tab);
            }
            if (!pages.Any(q => q.Trigger == EventTrigger.Scene))
                tabs.Children.Add(ButtonFor("+ Page", "DraftNewPage", () =>
                {
                    pages.Add(new EventPage()); index = pages.Count - 1; Draw(top: true);
                }));
            var p = pages[index];
            bool scene = p.Trigger == EventTrigger.Scene;
            if (shared && !scene) body.Children.Add(Label("Common event · A change counts wherever this event is called.", Ui.Gold));
            if (scene)
            {
                body.Children.Add(Label(GameScenes.Of(p.Scene)?.Words ?? p.Scene, Ui.Gold));
                body.Children.Add(Label("The game controls this scene. Only immediate actions can be added here.", Ui.Muted));
                if (GameScenes.Of(p.Scene) is {} original)
                    body.Children.Add(ButtonFor("Restore original story updates", "DraftRestoreOriginal", () =>
                    {
                        p.Commands = original.Commands(); Draw();
                    }));
            }
            else
            {
                var triggers = shared ? new[] { ((int)EventTrigger.Call, "Called by another event"), ((int)EventTrigger.Parallel, "While a switch is on"), ((int)EventTrigger.Autorun, "Autorun while a switch is on") } :
                    kTriggers.Where(t => t.Item1 != (int)EventTrigger.Scene).ToArray();
                var trigger = Pick("DraftTrigger", triggers, (int)p.Trigger, n => { p.Trigger = (EventTrigger)n; Draw(); });
                trigger.ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<string>((text,_) =>
                    new DockPanel { Children = {
                        Docked(new TriggerTile((EventTrigger)triggers.FirstOrDefault(x=>x.Item2==text).Item1), Dock.Left),
                        new TextBlock { Text=text, VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center }
                    } });
                Field(body, "When it happens", trigger);
                if (p.Trigger == EventTrigger.Hit)
                    Field(body, "Respond to", Pick("DraftHitBy", HitChoices, (int)(p.HitBy ?? BlowKind.Any), n=>p.HitBy=(BlowKind)n));
                if (shared && p.Trigger != EventTrigger.Call)
                    Field(body, "Start switch", Pick("DraftStart", SwitchChoices(true), p.Switch1, v => p.Switch1 = v));
            }
            if (!shared)
            {
                var who = new StackPanel { Spacing = 5 };
                if (!scene && !p.GameBehavior)
                {
                    var picture = new Image { Width = 48, Height = 48 };
                    if (p.Sprite >= 0) _ = ShowSprite(picture, p.Sprite);
                    body.Children.Add(Label("Character", Ui.Muted));
                    var actor = Pick("DraftActor", new[] { (-1, "Invisible trigger") }.Concat(Choices(ParamKind.Sprite)), p.Sprite, v =>
                    {
                        p.Sprite = v;
                        picture.Source = null;
                        if (v >= 0) _ = ShowSprite(picture, v);
                    });
                    body.Children.Add(new DockPanel { Children = { Docked(picture, Dock.Left), actor } });
                    var movement = new[] { (0,"Stay here"), (1,"Wander"), (2,"Approach player") };
                    Field(who, "Movement", Pick("DraftMove", movement, (int)p.Move, v => p.Move = (EventMove)v));
                    Field(who, "Speed", Number("DraftSpeed", 1, 4, p.Speed, v => p.Speed = v));
                    Field(who, "Layer", Pick("DraftLayer", new[] { (0,"Same as player"), (1,"Below"), (2,"Above") }, (int)p.Priority, v => p.Priority = (EventPriority)v));
                    body.Children.Add(new Expander { Header = "Movement and layer", Content = who });
                }
                else if (p.GameBehavior) body.Children.Add(Label("Uses the game's character behavior.", Ui.Muted));
                var req = new StackPanel { Spacing = 5 };
                Field(req, "Switch on", Pick("DraftSwitch", SwitchChoices(true), p.Switch1, v => p.Switch1 = v));
                Field(req, "Second switch on", Pick("DraftSwitch2", SwitchChoices(true), p.Switch2, v => p.Switch2 = v));
                Field(req, "Required item", Pick("DraftItem", GameItemChoices(true), p.Item, v => p.Item = v));
                Field(req, "Self switch on", Pick("DraftSelf", new[] { (0,"None"), (1,"A"), (2,"B"), (3,"C"), (4,"D") },
                    " ABCD".IndexOf(string.IsNullOrEmpty(p.SelfSwitch) ? ' ' : p.SelfSwitch[0]), v => p.SelfSwitch = v == 0 ? "" : " ABCD"[v].ToString()));
                Field(req, "Variable", Pick("DraftVar", VariableChoices(true), p.Variable, v => p.Variable = v));
                Field(req, "Minimum value", Number("DraftMin", -999999, 999999, p.VariableAtLeast, v => p.VariableAtLeast = v));
                var active = p.Switch1 > 0 || p.Switch2 > 0 || p.Variable > 0 || p.Item >= 0 || !string.IsNullOrEmpty(p.SelfSwitch);
                if (active) body.Children.Add(Label("Requires · " + string.Join(" · ", new[] {
                    p.Switch1 > 0 ? _book.SwitchName(p.Switch1) + " on" : null,
                    p.Switch2 > 0 ? _book.SwitchName(p.Switch2) + " on" : null,
                    p.Variable > 0 ? _book.VariableName(p.Variable) + " ≥ " + p.VariableAtLeast : null,
                    p.Item >= 0 ? "Item " + p.Item : null,
                    !string.IsNullOrEmpty(p.SelfSwitch) ? "Self switch " + p.SelfSwitch : null }.Where(t => t != null)), Ui.Gold));
                body.Children.Add(new Expander { Header = active ? "Edit requirements" : "Add requirements", Content = req });
                if (pages.Count > 1) body.Children.Add(Label("The last matching page runs. Set requirements on later pages.", Ui.Muted));
            }

            bool focusAction = !_npcStudio && !shared && expanded>=0;
            if (focusAction)
            {
                var settings=new StackPanel {Spacing=8};
                var controls=body.Children.ToList();body.Children.Clear();
                foreach(var control in controls)settings.Children.Add(control);
                body.Children.Add(new Expander {Header="Scene settings · trigger, character, requirements",Content=settings});
            }
            body.Children.Add(Label(focusAction ? "Edit selected action" : "What happens  ·  in order", Ui.Gold));
            var commands = p.Commands;
            var supported = "route waitroutes common callevent if text message shop inn transfer wait switch variable selfswitch item equip follower rupees hearts fullheal maxhearts magic bombs arrows keys doors story sprite waitenemies erase sound music flash musicvolume memorizemusic resumemusic shake weather camera fade savemenu gameover endgame title comment".Split(' ').Concat(EventCombat.Commands.Select(k => k.Op)).ToArray();
            bool CanEdit(EventCommand c) => (c.Op != "if" || c.Arg(0) == 0) && supported.Contains(c.Op) && (!scene || GameScenes.AtOnce(new[] { c })) &&
                (c.Op != "variable" || c.Arg(3) == 0) && (c.Op is not ("switch" or "variable") || c.Arg(0) == c.Arg(1));
            bool Plain(EventCommand c) => CanEdit(c) && !EventCommands.Kind(c.Op).OpensBlock;
            int depth = 0;
            for (int i = 0; i < commands.Count; i++)
            {
                int at = i;
                var c = commands[i];
                var k = EventCommands.Kind(c.Op);
                if (c.Op == "end") depth = Math.Max(0, depth - 1);
                if(focusAction && i!=expanded) {if(k?.OpensBlock==true)depth++;continue;}
                var card = new StackPanel { Spacing = 5 };
                var border = new Border { Child = card, Background = Ui.Island, Padding = new Thickness(8),
                    CornerRadius = new CornerRadius(8), Margin = new Thickness(Math.Min(depth, 4) * 9, 0, 0, 0) };
                body.Children.Add(border);
                if (k?.OpensBlock == true) depth++;
                var summary = Label($"{i + 1}.  {EventCommands.Describe(c, _book, Word)}", Ui.Cream);
                if (!CanEdit(c))
                {
                    card.Children.Add(summary);
                    card.Children.Add(Label(k?.SceneOnly == true ? "Game reference" : "Preserved · Advanced", Ui.Muted));
                    continue;
                }
                var toggle = ButtonFor("", $"DraftAction{i}", () => Draw(expanded == at ? -1 : at));
                toggle.Content = expanded == at ? Label($"{i + 1}.  {k.Name}   −", Ui.Gold) : summary;
                toggle.HorizontalAlignment = HorizontalAlignment.Stretch;
                toggle.HorizontalContentAlignment = HorizontalAlignment.Left;
                card.Children.Add(toggle);
                if (expanded != i) continue;
                if (c.Op != "shop") card.Children.Add(Label(k.Help, Ui.Muted));
                if (c.Op == "enemyanimation") card.Children.Add(EnemyAnimationField(c.T, v => c.T = v));
                else if (k.TextLabel != null)
                {
                    var line = new TextBox { Name = $"DraftText{i}", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                        MinHeight = c.Op is "shop" or "inn" ? 42 : 80, Text = c.T, PlaceholderText = c.Op == "route" ? "Drag an actor on the stage, or enter one route step per line…" : c.Op == "shop" ? "What will you buy?" : c.Op == "inn" ? "Rest here?" : "Write dialogue…" };
                    line.TextChanged += (_, _) => { c.T = line.Text ?? ""; QueueStage(); };
                    if (c.Op is "shop" or "inn") card.Children.Add(Label("Customer greeting", Ui.Muted));
                    card.Children.Add(line);
                    if (!scene && !shared && (c.Op == "shop" || c.Op == "text" && (p.Sprite >= 0 || NpcRole(source) != null)))
                        card.Children.Add(VoicePicker(c, line, voice, Profile));
                }
                void Set(int j, int value)
                {
                    if (c.N.Length <= j) c.N = CommandNumbers(c, k).Take(k.Params.Length).ToArray();
                    c.N[j] = value;
                    if (j == 0 && c.Op is "switch" or "variable") c.N[1] = value;
                    QueueStage();
                }
                if (c.Op == "if")
                {
                    Field(card, "Required switch", Pick("DraftConditionSwitch", SwitchChoices(false), c.Arg(1), v => Set(1,v)));
                    Field(card, "Is", Pick("DraftConditionValue", new[] { (1,"On"), (0,"Off") }, c.Arg(2), v => Set(2,v)));
                    card.Children.Add(Label("Select this condition on the left, then add actions inside it.", Ui.Gold));
                }
                if (c.Op == "shop") ShopFields(card, c, Set);
                if (c.Op == "transfer")
                {
                    var destinations = new List<(int, string)> { (0,"Overworld"), (1,"Entrance"), (2,"Room") };
                    if (FieldChoices.Count > 0) destinations.Add((3, "Project map"));
                    List<(int, string)> Places(int kind) => kind switch
                    {
                        1 => EntranceChoicesNow,
                        2 => RoomChoices.Concat(OwnRoomChoices).DistinctBy(x => x.Item1).ToList(),
                        3 => FieldChoices,
                        _ => AreaChoices
                    };
                    void ChangePlace(int destination)
                    {
                        Set(1, destination);
                        if (c.Arg(0) == 3 && _project.Map(destination) is { } field)
                        {
                            Set(2, Math.Clamp(c.Arg(2), 0, field.Width - 1));
                            Set(3, Math.Clamp(c.Arg(3), 0, field.Height - 1));
                        }
                        Draw(at);
                    }
                    Field(card, "Travel to", Pick("DraftDestination", destinations, c.Arg(0), kind =>
                    {
                        Set(0, kind);
                        Set(2, kind == 2 ? 8 : 16);
                        Set(3, c.Arg(2));
                        ChangePlace(Places(kind).FirstOrDefault().Item1);
                    }));
                    Field(card, "Destination", Pick("DraftPlace", Places(c.Arg(0)), c.Arg(1), ChangePlace));
                    if (c.Arg(0) != 1)
                    {
                        int maxX = c.Arg(0) == 2 ? 31 : 63, maxY = maxX;
                        if (c.Arg(0) == 3 && _project.Map(c.Arg(1)) is { } field)
                        { maxX = field.Width - 1; maxY = field.Height - 1; }
                        var locate = ButtonFor("Choose arrival on map", "DraftArrival", () => _ = Arrival());
                        async Task Arrival()
                        {
                            var picture = await MapPictureOf(c.Arg(0) == 3 ? EventBook.FieldKey(c.Arg(1)) : EventBook.MapKey(c.Arg(0) == 2, c.Arg(1)));
                            if (picture == null || TopLevel.GetTopLevel(card) == null) return;
                            var picker = new PlacePickWindow("Where the player arrives", picture, 16, new PixelPoint(c.Arg(2), c.Arg(3)));
                            await picker.ShowDialog(this);
                            if (picker.Chosen is { } pos)
                            {
                                Set(2, Math.Clamp(pos.X, 0, maxX));
                                Set(3, Math.Clamp(pos.Y, 0, maxY));
                                Draw(at);
                            }
                        }
                        card.Children.Add(locate);
                        Field(card, "Tile X", Number("DraftX", 0, maxX, c.Arg(2), v => Set(2, v)));
                        Field(card, "Tile Y", Number("DraftY", 0, maxY, c.Arg(3), v => Set(3, v)));
                    }
                    Field(card, "Facing", Pick("DraftFace", new[] { "Keep direction" }.Concat(EventCommands.Ways).Select((s,n) => (n,s)), c.Arg(4), v => Set(4,v)));
                    Field(card, "Transition", Pick("DraftFade", new[] { (0,"Normal"), (1,"Fade") }, c.Arg(5), v => Set(5,v)));
                }
                for (int j = 0; c.Op is not ("transfer" or "shop" or "if") && j < k.Params.Length; j++)
                {
                    int field = j;
                    var param = k.Params[j];
                    if (c.Op is "switch" or "variable" && j == 1 || c.Op == "variable" && j is 3 or 5) continue;
                    string caption = param.Label;
                    if (c.Op is "switch" or "variable" && j == 0) caption = c.Op == "switch" ? "Switch" : "Variable";
                    if (c.Op == "variable" && j == 4) caption = "Amount";
                    var items = Choices(param.Kind);
                    if (param.Kind == ParamKind.Target) { items=RouteTargets(shared ? null : source); items.AddRange(extraActors.Select(e => (e.Id,e.Name))); }
                    if (param.Kind == ParamKind.Variable) items.RemoveAll(x => GameState.Variable(x.Item1)?.ReadOnly == true);
                    var options = (c.Op, j) switch
                    {
                        ("variable", 2) => new[] { "Set", "Add", "Subtract", "Multiply", "Divide", "Remainder" },
                        ("doors", 0) => new[] { "Open", "Close" },
                        ("fade", 0) => new[] { "Fade out", "Fade in" },
                        ("camera", 0) => new[] { "Go to tile", "Return to player" },
                        ("story", 0) => new[] { "Beginning", "Uncle's sword", "Zelda rescued", "Agahnim beaten" },
                        ("route", 1) => new[] { "Play once", "Repeat" },
                        ("route", 2) => new[] { "Stop when blocked", "Skip blocked steps" },
                        ("route", 3) => new[] { "Continue during movement", "Wait for movement to finish" },
                        _ => null
                    };
                    if (options != null) items = options.Select((label, n) => (n, label)).ToList();
                    string key = $"DraftArg{i}_{j}";
                    Field(card, caption, items == null
                        ? Number(key, param.Min, param.Max, c.Arg(j), v => Set(field, v))
                        : Pick(key, items, c.Arg(j), v => Set(field, v)));
                }
                var tools = new WrapPanel();
                void Move(int to)
                {
                    commands.RemoveAt(at);
                    commands.Insert(to, c);
                    Draw(to);
                }
                if (Plain(c) && i > 0 && Plain(commands[i - 1])) tools.Children.Add(ButtonFor("↑", "Up", () => Move(at - 1)));
                if (Plain(c) && i + 1 < commands.Count && Plain(commands[i + 1])) tools.Children.Add(ButtonFor("↓", "Down", () => Move(at + 1)));
                tools.Children.Add(ButtonFor("Remove", "DraftRemove", () => { commands.RemoveRange(at, SceneRehearsal.BlockEnd(commands,at)-at+1); Draw(); }));
                tools.Children.Add(ButtonFor("Done", "DraftDone", () => Draw()));
                card.Children.Add(tools);
            }
            var library = supported.Where(op => !shared || op is not ("selfswitch" or "erase"))
                .Where(op => !scene || GameScenes.AtOnce(new[] { new EventCommand(op) }))
                .Select(EventCommands.Kind).OrderBy(k => k.Group).ThenBy(k => k.Name).ToList();
            var choose = new ComboBox { Name = "DraftLibrary", ItemsSource = library.Select(k => $"{k.Group} · {k.Name}").ToArray(),
                HorizontalAlignment = HorizontalAlignment.Stretch, PlaceholderText = "Choose an action…" };
            void Append(CommandKind kind)
            {
                var cmd = new EventCommand(kind.Op, "", kind.Params.Select(x => x.Default).ToArray());
                if (kind.Op == "transfer") cmd.N[1] = 0x2c;
                if (kind.Op == "if") cmd.N = new[] {0,1,1};
                int insert=guard!=null && index==guardPage && commands.LastOrDefault()?.Op=="end"
                    ? commands.Count-1 : commands.Count;
                commands.Insert(insert,cmd);
                if (kind.OpensBlock) commands.Insert(insert+1,new EventCommand("end"));
                Draw(insert);
                Avalonia.Threading.Dispatcher.UIThread.Post(() => scroll.ScrollToEnd(), Avalonia.Threading.DispatcherPriority.Loaded);
            }
            choose.SelectionChanged += (_, _) => { if (choose.SelectedIndex >= 0) Append(library[choose.SelectedIndex]); };
            var quick = new WrapPanel();
            if (!shared && !scene && pages.Count == 1 && p.SelfSwitch == "" &&
                !commands.Any(c => c.Op is "selfswitch" or "if" or "loop" or "choices" or "exit" or "jump" or "transfer" or "endgame" or "gameover" or "title"))
            {
                var once = ButtonFor("Run once", "DraftOnce", () =>
                {
                    commands.Add(new EventCommand("selfswitch", null, 0, 1));
                    pages.Add(new EventPage { SelfSwitch = "A", Through = true });
                    Draw();
                });
                ToolTip.SetTip(once, "After running, switch to an empty second page. Edit that page to add follow-up dialogue.");
                quick.Children.Add(once);
            }
            foreach (var (op, text) in new[] { ("text", "Dialogue"), ("shop", "Shop"), ("item", "Item"), ("switch", "Switch"), ("rupees", "Rupees") })
                if (library.Any(k => k.Op == op))
                    quick.Children.Add(ButtonFor("+ " + text, "DraftAdd" + op, () => Append(EventCommands.Kind(op))));
            body.Children.Add(quick);
            body.Children.Add(choose);
        }
        int initial = expandedCommand >= 0 ? expandedCommand : guard!=null && fresh ? 1 : _npcStudio ? pages[0].Commands.FindIndex(c => c.Op is "shop" or "inn" or "text") : -1;
        Draw(initial, true);
        if (initial >= 0 && pages[index].Commands[initial].Op == "shop")
            Avalonia.Threading.Dispatcher.UIThread.Post(() => scroll.Offset = new Vector(0, 148), Avalonia.Threading.DispatcherPriority.Loaded);
        var context = new StackPanel { Spacing = 8, Margin = new Thickness(12) };
        var mapPreview = new Image { Height = 230, Stretch = Stretch.Uniform };
        var location = Label("", Ui.Gold);
        var previewStatus = Label("", Ui.Muted);
        var contextBody = new StackPanel { Spacing = 8 };
        int previewVersion = 0;
        async Task Context()
        {
            int version = ++previewVersion;
            directorDraft.Map = source.Map;
            QueueStage();
            location.Text = shared ? "Shared across the project" : $"{StoryMap(source.Map)?.Path ?? source.Map} · tile {source.X}, {source.Y}";
            draftLocation.Text = location.Text;
            contextBody.Children.Clear();
            var related = _storyContext?.Entries.Where(e => e.Key == source.Map || GameRelation(e, source) != null).ToList() ?? new();
            contextBody.Children.Add(Label(shared ? "Called from other events. Changes affect every caller." : "Map and story context", Ui.Gold));
            foreach (var ev in StoryNodes().Where(e => e.Id != source.Id && (e.Map == source.Map || e.Id == predecessor || source.Id != 0 && e.Pages.SelectMany(p => p.Commands).Any(c => StoryCall(c) == source.Id))))
                contextBody.Children.Add(Label($"{EventTitle(ev)} · {ev.Map}\n" + string.Join("\n", ev.Pages.SelectMany(p => p.Commands).Select(c => EventCommands.Describe(c, _book, Word))), Ui.Cream));
            foreach (var entry in related)
            {
                var detail = new StackPanel { Spacing = 6 };
                detail.Children.Add(Label(entry.Detail, Ui.Cream));
                foreach (int line in entry.Words.Where(n => n >= 0 && n < (_texts?.Count ?? 0)))
                    detail.Children.Add(Label($"Shared message 0x{line:X3}\n{_texts.Get(line)}", Ui.Cream));
                contextBody.Children.Add(new Expander { Header = entry.Title + entry.Steps, Content = detail,
                    IsExpanded = GameRelation(entry, source) != null || entry.Quest });
            }
            if (related.Count == 0) contextBody.Children.Add(Label("No base-game references on this map. Write this scene's dialogue and actions on the right.", Ui.Muted));
            (mapPreview.Source as IDisposable)?.Dispose();
            mapPreview.Source = null;
            if (shared) return;
            previewStatus.Text = "Loading map artwork…";
            try
            {
                var art = await StoryPicture(source.Map);
                if (version != previewVersion || _storyDraft == null) return;
                mapPreview.Source = art == null ? null : Triforge.Editor.Controls.Bitmaps.From(art);
                previewStatus.Text = art == null ? "Map artwork unavailable." : "Map preview · Choose position to place this draft precisely.";
            }
            catch (Exception ex) { if (version == previewVersion) previewStatus.Text = "Preview unavailable · " + ex.Message; }
        }
        context.Children.Add(Label(fresh ? "Create a scene" : "Edit story event", Ui.Gold));
        context.Children.Add(location);
        context.Children.Add(mapPreview);
        context.Children.Add(previewStatus);
        if (fresh && !shared)
        {
            var maps = StoryMaps(Maps).Where(StoryWritable).ToList();
            var chooseMap = new ComboBox { Name = "DraftMap", ItemsSource = maps.Select(m => $"{m.Path} · {StoryAddress(m)}").ToArray(),
                SelectedIndex = maps.FindIndex(m => StoryAddress(m) == source.Map), HorizontalAlignment = HorizontalAlignment.Stretch };
            chooseMap.SelectionChanged += (_, _) =>
            {
                if (chooseMap.SelectedIndex < 0) return;
                source.Map = StoryAddress(maps[chooseMap.SelectedIndex]); source.X = source.Y = directorDraft.X = directorDraft.Y = 0; _ = Context();
            };
            Field(context, "Scene map", chooseMap);
            context.Children.Add(ButtonFor("Choose position on map", "DraftPosition", () => _ = Position()));
            async Task Position()
            {
                var picture = await StoryPicture(source.Map);
                if (picture == null || _storyDraft == null) return;
                var picker = new PlacePickWindow("Where this scene starts", picture, 16, new PixelPoint(source.X, source.Y));
                await picker.ShowDialog(this);
                if (picker.Chosen is {} tile) { source.X = directorDraft.X = tile.X; source.Y = directorDraft.Y = tile.Y; _ = Context(); }
            }
            var template = new ComboBox { Name = "DraftTemplate", ItemsSource = new[] { "Custom event", "Arrival scene (once)", "Talk / interact", "Step-on scene (once)" },
                SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
            string templateDraft = string.Join("\n", pages.Select(PageJson));
            int templateKind = 0;
            bool resettingTemplate = false;
            var templateSeed = PageJson(pages[0]);
            template.IsEnabled = guard == null && pages.Count == 1 && pages[0].Commands.All(c => c.Op == "text" && string.IsNullOrWhiteSpace(c.T));
            template.SelectionChanged += (_, _) =>
            {
                if (resettingTemplate || template.SelectedIndex <= 0) return;
                if (templateDraft != string.Join("\n", pages.Select(PageJson)))
                {
                    problem.Text = "Your edited actions were kept. Change the trigger or actions directly to adapt this scene.";
                    resettingTemplate = true; template.SelectedIndex = templateKind; resettingTemplate = false; return;
                }
                pages.Clear(); pages.Add(PageFrom(templateSeed));
                var p = pages[0];
                p.Trigger = template.SelectedIndex == 2 ? EventTrigger.Action : template.SelectedIndex == 3 ? EventTrigger.Touch : EventTrigger.Enter;
                p.Through = template.SelectedIndex != 2;
                if (p.Commands.Count == 0) p.Commands.Add(EventCommand.Say(""));
                if (template.SelectedIndex != 2)
                {
                    p.Commands.Add(new EventCommand("selfswitch", null, 0, 1));
                    pages.Add(new EventPage { SelfSwitch = "A", Through = true });
                }
                templateKind = template.SelectedIndex;
                templateDraft = string.Join("\n", pages.Select(PageJson));
                index = 0; Draw(0);
            };
            Field(context, "Start with", template);
            if (source.Name is "New scene" or "Next scene") template.SelectedIndex = 1;
        }
        context.Children.Add(contextBody);
        var workspace = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,350") };
        var visual = SceneDirector(directorDraft, extraActors, editedActors, () => index,
            (page, command) => { index=page; Draw(command); }, QueueStage,
            tile => { location.Text=$"{StoryMap(source.Map)?.Name} · tile {tile.X}, {tile.Y}"; draftLocation.Text=location.Text; },
            text=>name.Text=text,
            refresh => refreshDirector=refresh, getSetup => previewSetup=getSetup);
        var views = new TabControl { Name="SceneWorkspaceTabs", Items = {
            new TabItem { Header="Scene", Content=visual },
            new TabItem { Header="Map & game context", Content=new ScrollViewer { Content=context, HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled } }
        } };
        workspace.Children.Add(views);
        var editor = new DockPanel { Margin = new Thickness(10), Children = { Docked(header, Dock.Top), Docked(footer, Dock.Bottom), scroll } };
        Grid.SetColumn(editor, 2); workspace.Children.Add(editor);
        var guide=new StackPanel {Spacing=4,Margin=new Thickness(14,10),Children={
            Label("SCENE EDITOR  /  "+source.Name,Ui.Gold),
            Label("1  Add or select an actor     →     2  Drag a movement path or add dialogue     →     3  Play scene     →     Apply changes",Ui.Cream)
        }};
        _storyDraft = new Border { Name = "StoryDraftWorkspace", Background = Ui.Bg, Margin = new Thickness(10),
            BorderBrush = Ui.Line, BorderThickness = new Thickness(1), Child = new DockPanel {Children={Docked(guide,Dock.Top),workspace}} };
        _storyDraft.DetachedFromVisualTree += (_, _) => { refreshTimer.Stop(); previewVersion++; (mapPreview.Source as IDisposable)?.Dispose(); };
        _editorTab.IsEnabled = OverviewTab.IsEnabled = _storyTab.IsEnabled = _storyView.IsEnabled = false;
        _pages.Children.Add(_storyDraft);
        _ = Context();
    }
}
