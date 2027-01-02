using Avalonia;
using Triforge.Editor.Engine;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Keep the reference with the editor, including in standalone/offline builds.
    private sealed record Lesson(string Section, string Title, string Intro, params string[] Steps)
    {
        internal string CommandOp { get; init; }
    }
    private static readonly Lesson[] Lessons =
    [
        new("Start", "Your first map", "Start on an outside map you can throw away. The practice prompts follow the editor as you work. They never press buttons for you.",
            "Choose Map → New map → Outside, or open an outside map in the map list. Use F5 for ground.",
            "Draw some tiles, pick others from the map with a right-drag, place an enemy, draw a path, build a house, then preview a generated landscape. Each chapter offers practice on your own map.",
            "If a tab is gray, turn on Tools → Terrain, Buildings and Generate. Cannot find something? Press Ctrl+K and type what you look for. Help → Guided tour shows the screen."),
        new("Start", "Arrange your workspace", "Keep this guide open beside the editor. Ctrl+F1 brings it back to your current task. F1 opens the list of keys.",
            "Every panel has a bar with its name. Drag the panel by that bar and the places it can go to light up: a side, under the map, above or below another panel, as a tab beside it, or outside the editor as a window of its own. The ··· button in the bar does the same by menu.",
            "Drag the edge of a panel for more room. A double click on the edge gives the usual size. Click the pin and the panel slides away to the edge: point at its name there and it comes out.",
            "Layout, above the map, has ready ones to try: Default, Painting, Events and Small screen. Save this layout as... keeps your own under a name. A closed panel is opened again in the same menu.",
            "Press S to select, F4 to hide or show the inspector, Tab to see the map alone. Terrain and Generate also offer Bar below. Pin favorite brushes in Terrain. Return to Side panel for the full list.",
            "Layout → Back to how it was undoes your changes to the layout you use. Help → Reset workspace layout goes back to Default. Your own layouts, pinned brushes and map edits stay."),
        new("Start", "Move around the map", "The same controls stay above the map in every tab.",
            "Use − and + to zoom, F or Ctrl+0 to fit the map. Ctrl+1 through Ctrl+8 select exact zoom levels. The grid button or Ctrl+G toggles tile lines. Events always show the grid.",
            "Hold Space and drag to pan. Click the map to return keyboard focus after editing a setting.",
            "Use View → Interface size to change the size of the editor itself. This is separate from map zoom."),
        new("Stamp", "Inspect before editing", "Find out what is at a place before you change it. A click with Select changes nothing.",
            "Choose Tiles and press S (Select). Click a tile to see what it is. Drag to select an area. S also stops placing things.",
            "Press F7 for Events and select a door, character or chest. The inspector changes with the selection. Double-click to open the event editor.",
            "Press M for map details or F4 to hide the inspector. F5 goes back to ground."),
        new("Stamp", "Tiles, layers and sampling", "The Tiles tab shows the map's tileset. What you choose there is drawn on the chosen layer, and every stroke can be undone.",
            "F5 selects the ground. F6 selects the upper layer where available, useful for roofs and arches. F7 selects events.",
            "Choose a tile in the palette, press B and drag. Shift-click extends a straight line. To pick a tile from the map, press I and click it, or right-click it; a right-drag picks several. Ctrl or Shift+right-click opens the menu of that place. View can switch the plain right-click back to the menu.",
            "A map can use several tilesets: + Add tileset above the tiles gives it one more tab, from your own pictures or from any area of the game. Recent holds the tiles you used last.",
            "Several tiles chosen at once are a stamp: they are put down as one. Mirror it with the buttons above the map (X, Y), or keep it in My objects with Make a stamp (J)."),
        new("Stamp", "The tile palette and the scratchpad", "The tiles can be below the map or at its side. Choose it above the map; Automatic fits your screen.",
            "Type a word such as tree or water into the search, or use Jump to a group. Scroll sideways for more groups. Drag the edge of the panel for more room.",
            "Scratchpad opens a free place beside an outside map to try tiles out and put a stamp together. Draw there with the chosen tiles, right-drag to erase, or select and copy a shape. From map takes the area selected on the map. Nothing there changes the map, and it has its own Undo.",
            "Draw with it makes the selection your stamp. Keep puts it into My objects with a name. Random tiles puts down one of the chosen tiles by chance, good for grass and flowers; turn it off for ordinary stamps.",
            "Should an event change the map, such as an opened gate? Select the tiles and choose Keep for events. In the event add the command Change map area with object and choose the place. The player's save keeps the change; another object can replace it later. Only game tiles of the same area work here."),
        new("Stamp", "Grow a sampled terrain patch", "The auto-edge brush draws an area of any size from a few tiles and sets its edges and corners. Other editors call this an autotile.",
            "Choose Tiles and press F5. Find a 3 × 3 patch with a middle, edges and corners. Choose the Auto-edge brush, then right-drag over the patch. A 5 × 3 patch also holds the inner corners.",
            "Drag on open ground to draw. It joins what is already there; Ctrl+Z undoes the whole stroke.",
            "Paths, lakes, cliffs and hills need no patch: choose Terrain. Set Allowed to Vanilla at the top when only the game's own tiles may be used."),
        new("Stamp", "Place and select sprites", "Enemies, people, chests and everything else that is not a tile are put on the map in Events.",
            "Choose Events (F7), then click Enemies, People, Traps or Everything. Search for a name and choose a picture. The game's own and yours are shown together; what cannot be placed here says why.",
            "Click an empty map tile once. Then you are back at Select. Turn Keep placing on to put down several.",
            "Right-click a clear tile and choose Place here to open the same pictures for that place.",
            "S or Esc cancels placement. Click an existing object to select it; drag to move it, double-click to edit it, Ctrl+Z to undo."),
        new("Stamp", "Right-click actions and map selection", "The click and the drag have different purposes.",
            "While you draw tiles, Ctrl or Shift + right-click opens the menu of that place. In Select or Events a plain right-click does. Open an event, place a sprite, copy, paste, inspect a door or play from here.",
            "While you draw tiles, a right-drag picks a block of tiles and a right-click picks one. In Terrain and Buildings a right-drag takes away.",
            "Select (S) never puts anything down. Drag from an empty tile to select a region or drag an existing selection to move it."),
        new("Paint", "Paint a path", "Press T or choose Terrain on an outside map of your own. The bar above the map shows the chosen brush.",
            "Choose Path. Pick Freehand (B), Rectangle (R) or Ellipse (O). Use [ and ] to adjust stroke width when available.",
            "With Apply at once on, the map changes when you let go, and Ctrl+Z takes it back. Turn it off to draw several strokes in a preview first.",
            "In a preview, right-drag to take away, or undo one stroke. Enter applies. Esc leaves the tool and asks about unapplied work. In a text box, Esc first returns focus to the map."),
        new("Paint", "Which tiles may be used", "Allowed at the top says which tiles this project may use. Choose it before you draw.",
            "Vanilla: only the game's own tiles. Vanilla+: also corners the game lacks, put together from its own pictures. All tiles: also your own tilesets, tiles of other areas and new ones the editor mixes.",
            "Choose Terrain. Point at a brush to read what it does. Choose Freehand, Rectangle or Ellipse.",
            "Shape, width and details are set beside the brushes. Leave room for shores and cliffs. Where an event or a building is in the way, the line above the map says so.",
            "With Apply at once every stroke counts when you let go. Without it you see a preview: change it, then Apply. Done leaves the brush. Ctrl+Z takes a stroke back."),
        new("Paint", "Hills, cliffs and ramps", "In Terrain choose Hills / ramps. Start with Rectangle on a broad patch of open ground.",
            "Choose a level from 1 to 7. A single stroke makes a sheer cliff. Draw a smaller, higher shape inside it for each terrace. Leave two or three tiles between edges for a grassy shelf.",
            "For a quick mountain, choose Terraced hill and select the highest level. A 28 by 28 square can fit seven tiers. Smaller shapes make fewer.",
            "Raise one level and Lower one level preserve the differences between selected heights. Continue cliff off map opens selected raised boundary tiles; Close cliff at map edge closes them again. Match neighboring heights yourself.",
            "In Generate → Whole map increase Mountain ridges for irregular ridges and open edges, or set it to zero for conventional closed hills. Height is the maximum tier, not a guarantee of a peak.",
            "With Open ramp, drag from the base all the way onto the summit. Show ledges and crossings marks solid rock in red and ramps in gold. Flatten to ground restores the soil.",
            "In World Overview, paint Height or Mountain ridge. Enable Sheer sides for a continuous wall. Leave it off for stepped terrain."),
        new("Paint", "Biomes and vegetation", "Search the brush library for a material, or choose Nature to browse plants and regional ground.",
            "Try Grove for trees or Saplings, Ferns and Flowers for smaller details. Adjust density where offered. Start on walkable ground with space for the whole plant.",
            "Use the biome brush to pick a species or collection. On Dark World maps start with Classic. Extended offers alternate looks.",
            "Use Regions for soft edges between two kinds of ground. Check shores, ramps and doors before applying changes near paths."),
        new("Paint", "Repair a patch", "Adjust a small part of a landscape without rerolling the world.",
            "Choose Erase plants to remove vegetation. Use Reset ground for a larger repair and check the selected floor first.",
            "Soften edges helps with rough borders. Shuffle plants gives other plants in the same places. Use Original to compare, then switch back to the preview to apply. Reroll and Previous are available for shuffling.",
            "If nothing changes, check which cells the tool can edit. Try a wider area and read the message above Apply. Protected cells may be skipped."),
        new("Build", "Place a building", "Buildings are placed on outside maps of your own. The ground layer is chosen for you.",
            "Choose Kakariko house or Kakariko shop. Move over open ground. Click for a building of the usual size, or drag to choose the size.",
            "Leave space at the entrance and avoid water, existing doors and blocked ground. Read the notice above Apply if placement fails.",
            "Inspect the roof, finish and height. Right-click to remove a placement from the draft. Apply when ready and try the doorway in Test play."),
        new("Build", "Pieces and crossings", "Use individual parts for custom architecture or place a crossing as a single feature.",
            "Open Parts. Drag to draw a wall or roof, then add details. Right-drag to remove pieces from the draft.",
            "In Parts choose a region: Castle, Village, Eastern Ruins, Death Mountain, Lost Woods, Desert, Lake & Wetlands or Dark World. Paint streets, repeat wall sections and place whole objects. Right-drag a panel to lift the complete object.",
            "Castle includes North, South, East and West wall faces, wide wall sections, and directional corners. Castle wall turns and joins by itself; Rectangle makes a closed wall, and a right-drag opens a gate in it. Whole buildings has castle fronts, Parts lets you draw a fortress by hand. Balconies and cliff fronts are only for looks. Use Terrain → Hills / ramps for real height and Events for doors that lead somewhere.",
            "Under Whole buildings choose Bridge for a water crossing or Tunnel for a passage through high ground. Leave clear walkable land at each end.",
            "Apply and walk the route from both sides. Inspect the approaches as well as the crossing itself."),
        new("Generate", "Preview a landscape", "Pick a generator by how much of the project you want to change.",
            "Part of the map works inside a shape you draw. Choose Rectangle and drag on an outside map. Review the result and change the settings before applying.",
            "Whole map makes all of the open map. Choose a preset and seed, then adjust terrain and detail. Lock the parts you want to keep before rerolling.",
            "Clean up edges draws the edges of shores, paths and cliffs again so that they fit together. It is gray until there are some on the map."),
        new("Generate", "Preview native terrain and change the seed", "Generate makes a whole landscape at once.",
            "Choose Generate → Whole map, or Part of the map for a shape you draw. With Allowed set to Vanilla only the game's own tiles are used; Vanilla+ adds the corners they lack.",
            "Choose a preset and seed. Change the mountain ridge height, water, paths, vegetation or structures in the available controls. Lock the features to keep when rerolling.",
            "Inspect the boundaries, slopes and walkability. Apply commits the result; Cancel discards only this preview."),
        new("Generate", "Villages and encounters", "Add a settlement or place enemies in a selected area.",
            "Open Village on an outside map of your own. Allow room for houses and doorsteps. Check the preview and the option for interiors before applying.",
            "Use Enemies and people to fill the map. Set the count above zero to populate the area. Review routes and keep spawn points clear.",
            "Choose Events to see and change single people or enemies. Test the map before saving."),
        new("Generate", "Worlds, dungeons and caves", "World creates connected outdoor maps. Dungeon and Cave make linked rooms.",
            "Choose World. Check which world is selected and whether the operation adds or replaces maps. Start small, change a setting and review the map boundaries and crossings in the preview.",
            "Record the seed and settings you like. Apply only after checking the target. A world change can affect several maps at once.",
            "Terrain and World generate natural landscapes. Landmarks and tunnels are placed by hand in Buildings and can be changed there later.",
            "For interiors, choose Dungeon or Cave. Review the entrance and route through the rooms. Check locks, enemies and treasure before creating them."),
        new("World", "Work with neighboring maps", "Keep your active map outlined while seeing the surrounding areas in context.",
            "Choose Neighbors: Full in the map toolbar (N toggles the view). Edges shows only connecting strips; Off returns to a single map. Fit frames the visible neighborhood. Zoom or pan across the artwork.",
            "In Select, click a neighboring map to open it where you clicked. In Tiles, the Pencil can also draw on the neighboring maps. Right-click a neighboring map for map actions and linked interiors.",
            "Right-click an entrance or a linked generated building and choose Enter. An explicit event transfer marks its arrival tile. Alt+Left returns to the previous map and scroll position. Visiting is an editor navigation action, not a playtest."),
        new("World", "Directly edit World Overview", "Draw tiles on any map of the world without opening it.",
            "In World Overview select a map or choose All visible maps for cross-border edits. Choose tiles opens the tiles of the whole game, Tiles from the Map page takes what you had chosen there, and Pick (I) takes tiles from a map.",
            "Pencil (B) draws with them; Erase (E) puts plain ground back, with [ and ] to change its width. Select (V) returns to navigation. A drag is one undoable edit even when it crosses map borders.",
            "Right-click a destination for its map actions or linked interiors. Undo and Redo affect the real project maps. Paint world opens the existing procedural world sketch tools, and Save writes the project."),
        new("World", "Read World Overview", "See how your maps fit together and find gaps in travel routes.",
            "Choose a world. Fit World frames the whole layout. Zoom in and select a map to see its neighbors and connection warnings.",
            "Toggle names, boundaries, entrances and collision to check a crossing. Adjacent edges alone do not guarantee a walkable route.",
            "Double-click a map to open it. Check both ends of a connection and test the route in play."),
        new("Story", "Find original game interactions", "Explore all quests searches the whole world. Use the list above it to narrow the results to people, bosses, room puzzles, treasure, doors, text or story state.",
            "Scripts have editable commands. Game entries are references to the loaded game. Some share a sprite, a gift or a line of text. Check the location and the notes before changing a shared resource.",
            "Select a game entry to highlight its location. Follow related scenes or nearby entrances below. Use Edit on map for props and chests, or select a line to edit its shared wording. A table assignment alone does not prove a sign or tile is present.",
            "A chest, a dungeon completion flag or a switch can be checked from a different map. Choose Place a new conditional event, select the destination map and click a free tile. Write dialogue and apply. This checks state when the event runs. Opening the chest by itself does not start it."),
        new("Story", "Plan a story across maps", "Story Overview opens on your map. The menu above the picture finds maps by name, folder or ID, even places without events.",
            "Check several locations and choose Show selected, or use Whole world. The list stays in scope. The graph also includes events linked directly to those places. Focus links isolates one event.",
            "On map lists the objects and exits. Click a tile to add an event. Drag a custom pin or a card onto a tile to move it. For a different destination, choose Whole world, then open the destination from the map menu and drag the source card there. Undo restores its map and coordinates.",
            "Drag a card to empty graph space to rearrange it for this session. Arrange resets the layout. Drag a card onto another card to review a connection from page 1. Use Connect to pick a different source page.",
            "Append call runs commands here. Enable page after adds a saved switch so the destination page can run there. Original scenes stay at their native locations and can unlock a custom page. Try conditions previews which page wins under your assumptions."),
        new("Story", "Events and connections", "Start with a place on the map or look for an existing event in Story Overview.",
            "In Stamp press F7 and select an event. Open Story Overview to follow related events, switches and conditions.",
            "Select a card and read the trigger, requirements and actions. A shared switch can relate two cards without making one call the other.",
            "Check common events under Tools. For uncommon actions, inspect the original commands before changing a scene."),
        new("Story", "Puzzles and doors", "Open a room, then Story Overview → Puzzles to inspect how environmental objects interact.",
            "Look for torches, switches and blocks. Identify the input and the door it should affect. Check each group separately when a room has multiple puzzles.",
            "Test the unsolved state, solve just one group and confirm only its intended door changes. For persistent puzzles, save in play and revisit the room."),
        new("Story", "Read event thumbnails", "The large picture shows the actor, a map location or a command symbol for shared events. The small colored badge shows what starts that page.",
            "Look for footprints for player touch, an arrow through a door for map entry, a speech bubble for Action and a sword for a hit. Type a trigger name into the event search field to narrow the list.",
            "Select an event. Each page has its own picture and trigger. The last page whose conditions are met runs. Drag a divider to widen either side. Double-click a divider to reset both panels."),
        new("Story", "Test a puzzle", "Make a group from a room’s torches, floor switches or movable blocks. Choose its shutter or key door and how many inputs must be active.",
            "Select Blocks can hold floor switches to let a block count. Leave it off for a switch only Link can hold. Objects at the same coordinates on different floors are independent.",
            "In the group graph choose Test this room. The game opens a temporary copy with a lamp, magic and keys. Watch the inputs here, then check the door. A solved lock still needs its key.",
            "Stop the test and start a new one after edits. Each test begins with fresh saves. To check remembered solutions across sessions, play the project with the same save slot."),
        new("Story", "Enemy traits", "Open Database, choose Enemies, then duplicate one into Enemy Studio. Scroll to Traits under Stats and drops.",
            "Try Charging and Fire together. The summary shows how the traits multiply the base numbers. Huge and Tiny replace each other. Clear traits leaves stats and palettes alone.",
            "Place your variant on a map and test the encounter in game. The comparison shows the base artwork. Tints and abilities take effect in play."),
        new("Story", "People and enemies", "Use the inspector to find an individual character. Use the database to review shared definitions.",
            "In Events select a villager or shopkeeper. Open NPC Studio from the available actions or Story Overview. Check the dialogue, personality and shop inventory.",
            "Open Database with F8 to review characters and enemy variants. Preview palettes, stats and drops. Check whether the edit affects a shared character before saving.",
            "Use Resources to trace pictures and sounds. Tools also contains Game texts, Switches and Variables."),
        new("Finish", "Keep or undo your work", "A preview, an applied map edit and a saved project are three different stages.",
            "When you change tabs with a preview open, keep editing to stay. Apply & switch commits the preview when it is valid. Discard & switch drops only the pending preview.",
            "Ctrl+Z takes back, Ctrl+Y puts back. In a preview, undo takes back its strokes first.",
            "Ctrl+S saves applied edits. For a separate copy, use File → Save as new game data... Check Tools → What I changed before sharing."),
        new("Finish", "Test your adventure", "Use a short walk to verify more than the artwork.",
            "Choose Events and right-click to set the start on your own map. The gold star marks the starting spot.",
            "F9 runs Test play with applied edits, including unsaved changes. Walk up ramps, pass under roofs and try both directions of each door.",
            "Use Tools → Check my game for problems to look for issues. Save the project separately after playtesting.")
    ];

    private static readonly Lesson[] CampaignLessons = [
        new("Campaign", "Build your story on the map", "Choose a map, then Events (F7). Everything that happens is an event at a place on a map.",
            "Double-click an empty tile to create an event. Double-click an existing event to edit its pages, appearance, conditions and commands.",
            "Each page describes one state of the event. The last page whose conditions are met is active. A trigger says when that page's commands run.",
            "Apply the event, save the project and use Test play to check it in game."),
        new("Campaign", "Track progress across maps", "Story (beside the Map tab) holds switches, variables and common events, and a list of all your events.",
            "Add a switch such as Found the key. In an event, use Control switches to turn it on. An event on another map can wait for it.",
            "Use a variable for a changing number, such as reputation. Select it in Story to see where events read or write it.",
            "Use an event's self switches A–D for changes that belong only to that event, such as a chest that has already opened. All events shows those conditions.",
            "Story lists what your game uses. Their values change during play."),
        new("Campaign", "Reuse common events", "A common event holds commands that many events can call.",
            "Open Story → Common events → Edit common events. Choose New, give it a name and add commands.",
            "Use Call common event from any map event to run that sequence. Choose an autorun or parallel trigger only when it should run while a switch is on."),
        new("Campaign", "Characters and enemies", "Place an event on the map and edit its appearance, movement and command list.",
            "Use the event's own movement for a scripted character, or the game's own behavior for an enemy. Test the result in game.",
            "Database (F8) contains shared character and enemy definitions. Check whether a change should affect this event or a shared definition."),
        new("Campaign", "Puzzles and doors", "Rooms can keep their existing puzzle groups while you make events on the map.",
            "Open a room and use its puzzle controls to choose torches, switches, blocks and the door they affect.",
            "Test each group separately. Use a switch when a solved puzzle should enable an event on another map.")
    ];
    private IEnumerable<Lesson> GuideLessons => FullGuide(LegacyStoryEnabled);

    internal Window GuideWindow;
    private Action<string> _guideTopic, _guideFind;

    private void OpenGuide(string requested = null, bool home = false)
    {
        var topic = requested ?? (PlanOn ? "Maps" : _campaignView != null ? "Campaign" : _storyView != null ? "Story" : _overview != null ? "World" :
            EventsOn && !LegacyStoryEnabled ? "Events" :
            GenerateMode.IsChecked == true ? "Generate" : BuildMode.IsChecked == true ? "Build" :
            PaintMode.IsChecked == true ? "Paint" : "Stamp");
        if (GuideWindow != null) { _guideTopic(home ? "Home" : topic); GuideWindow.Activate(); return; }

        var search = new TextBox { Name = "GuideSearch", PlaceholderText = "Search the guide…", Margin = new Thickness(8) };
        AutomationProperties.SetName(search,"Search the editor guide");
        var results = new TextBlock { Name = "GuideResults", Foreground = Ui.Muted, FontSize = 12, Margin = new Thickness(10,0,10,6), TextWrapping = TextWrapping.Wrap };
        var chapters = new StackPanel { Spacing = 3, Margin = new Thickness(8,0,8,10) };
        var index = new ScrollViewer { Content = chapters, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var lab = new Button { Name = "GuideLearningLab", Content = "Hands-on walkthroughs", Classes = { "gold" }, Margin = new Thickness(8,8,8,0), HorizontalAlignment = HorizontalAlignment.Stretch };
        lab.Click += (_,_) => OpenLearningLab(topic);
        var homeButton = new Button { Name="GuideHome", Content=Ui.WithText(Ui.Map,"Guide home"), Margin=new Thickness(8,8,8,0), HorizontalAlignment=HorizontalAlignment.Stretch };
        var sidebarHead = new StackPanel { Children = { homeButton, lab, search, results } };
        var side = new DockPanel { Width = 226, Background = Ui.Island, Children = { Docked(sidebarHead,Dock.Top), index } };
        var page = new StackPanel { Spacing = 14, Margin = new Thickness(24,20) };
        var reading = new ScrollViewer { Content = page, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var window = GuideWindow = new Window
        {
            Title = "GD Editor • Guide", Width = 1100, Height = 760, MinWidth = 640, MinHeight = 420,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
            Content = new DockPanel { Background = Ui.Bg, Children = { Docked(side,Dock.Left),reading } }
        };
        var links = new Dictionary<Lesson,ToggleButton>();
        var chapterGroups=new Dictionary<string,Expander>();
        IBrush Tint(string section) => section switch
        {
            "Stamp" => _modeColors[StampMode], "Paint" => _modeColors[PaintMode],
            "Build" => _modeColors[BuildMode], "Generate" => _modeColors[GenerateMode], _ => Ui.Gold
        };
        TextBlock Text(string value,double size = 15) => new() { Text = value, FontSize = size, TextWrapping = TextWrapping.Wrap };
        void Home()
        {
            page.Children.Clear();reading.Offset=default;
            foreach(var link in links.Values)link.IsChecked=false;
            foreach(var expander in chapterGroups.Values)expander.IsExpanded=false;
            var headline=Text("Make your own adventure",30);headline.Classes.Add("title");
            var heroText=new StackPanel{Spacing=8,Children={new TextBlock{Text="WELCOME TO GD EDITOR",FontWeight=FontWeight.Bold,Foreground=Ui.Gold},headline, Text("Choose what you want to make. Every topic starts with one thing to do in the editor.",16)}};
            var start=new Button{Content="Start a first-map walkthrough",Classes={"gold"},HorizontalAlignment=HorizontalAlignment.Left};
            start.Click+=(_,_)=>OpenLearningLab("Start");heroText.Children.Add(start);
            var hero=new Border{Background=Ui.Island2,Padding=new Thickness(19),CornerRadius=new CornerRadius(12),BorderBrush=Ui.Line,BorderThickness=new Thickness(1),Child=heroText};
            page.Children.Add(hero);
            page.Children.Add(Text("Explore the tools",22));
            var cards=new UniformGrid{Name="GuideCards",Columns=2};
            foreach(var card in GuideCards)
            {
                var label=Text(card.Title,19);label.FontWeight=FontWeight.SemiBold;
                var subtitle=Text(card.Subtitle,13);subtitle.Foreground=Ui.Muted;
                var badge=Text(SectionName(card.Section).ToUpperInvariant(),11);badge.Foreground=Ui.Brush(card.Accent);badge.FontWeight=FontWeight.Bold;
                var art=GuidePicture(card,132);
                var info=new StackPanel{Spacing=6,Children={art,badge,label,subtitle}};
                var button=new Button{Name="GuideCard"+card.Section,Content=info,HorizontalContentAlignment=HorizontalAlignment.Stretch,HorizontalAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(4),Padding=new Thickness(11),MinHeight=218};
                button.Click+=(_,_)=>OpenLearningLab(card.Section);cards.Children.Add(button);
            }
            void FitCards(){cards.Columns=window.ClientSize.Width-side.Width>=600?2:1;}
            EventHandler<SizeChangedEventArgs> resize=(_,_)=>FitCards();
            cards.AttachedToVisualTree+=(_,_)=>{window.SizeChanged+=resize;FitCards();};
            cards.DetachedFromVisualTree+=(_,_)=>window.SizeChanged-=resize;
            page.Children.Add(cards);
            var refButton=new Button{Content="Browse detailed reference / use search",HorizontalAlignment=HorizontalAlignment.Left};
            refButton.Click+=(_,_)=>Browse(topic);page.Children.Add(refButton);
        }
        void Read(Lesson lesson)
        {
            page.Children.Clear();
            reading.Offset = default;
            if (lesson == null)
            {
                page.Children.Add(Text("No matching pages. Try fewer words, or clear the search to browse every chapter."));
                return;
            }
            foreach (var (item,b) in links) b.IsChecked = item == lesson;
            if(chapterGroups.TryGetValue(lesson.Section,out var group))group.IsExpanded=true;
            var section = Text(SectionName(lesson.Section).ToUpperInvariant(),13);
            section.Foreground = Tint(lesson.Section);
            var heading = Text(lesson.Title,23);
            heading.Name = "GuideTitle";
            heading.FontWeight = FontWeight.Bold;
            var intro=new StackPanel{Spacing=9,Children={section,heading,Text(lesson.Intro,16)}};

            page.Children.Add(new Border{Background=Ui.Island2,CornerRadius=new CornerRadius(11),Padding=new Thickness(16),Child=intro});
            if (CardFor(lesson.Section) is {} card)
            {
                var demo = new Button { Name="GuideDemo", Content="Start a hands-on walkthrough", Classes={"gold"}, HorizontalAlignment=HorizontalAlignment.Stretch };
                demo.Click+=(_,_)=>OpenLearningLab(lesson.Section); page.Children.Add(demo);
                var screenshot=new Button{Name="GuideShowScreenshot",Content="View actual editor screenshot"};screenshot.Click+=(_,_)=>ShowGuideScreenshot(card.Section,window);page.Children.Add(screenshot);
            }
            var actions = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
            string practiceKey = lesson.Title switch
            {
                "Grow a sampled terrain patch" => "Terrain sample",
                "Place and select sprites" => "Placement",
                "Right-click actions and map selection" => "Context",
                "Tiles, layers and sampling" => "Stamp tiles",
                "Which tiles may be used" => "Terrain paint",
                "Hills, cliffs and ramps" => "Hills",
                "Preview native terrain and change the seed" => "Generate",
                _ => lesson.Section is "Stamp" or "Paint" or "Build" or "Generate" && lesson == Lessons.First(x=>x.Section==lesson.Section) ? lesson.Section : null
            };
            if (practiceKey != null)
            {
                var practice = new Button { Name = "PracticeLesson", Content = "Practice on your map", Classes = { "gold" } };
                practice.Click += (_,_) =>
                {
                    window.Close();
                    ShowEditor();
                    StartPractice(practiceKey);
                };
                actions.Children.Add(practice);
                page.Children.Add(Text("Practice uses your current map. Only your own edits change it.",13));
            }
            if (lesson.Title is "Test a puzzle" or "Puzzles and doors" or "Read event thumbnails" or "Plan a story across maps" or "Enemy traits")
            {
                bool enemies = lesson.Title == "Enemy traits", puzzles = lesson.Title is "Test a puzzle" or "Puzzles and doors";
                var go = new Button { Content = enemies ? "Open Database" : puzzles ? "Open Puzzles" : "Open Story Overview", Classes = { "gold" } };
                go.Click += (_,_) =>
                {
                    if (enemies) { window.Close(); _ = EditDatabase(); return; }
                    if (puzzles && _open?.Kind == MapKind.Room) _puzzleRoom = _open.Id;
                    ShowStory(_storyId,puzzles);
                };
                actions.Children.Add(go);
            }
            var keys = new Button { Content = "Keyboard shortcuts" };
            if (lesson.Section is "World" or "Maps")
            {
                var go=new Button { Content=lesson.Section=="World"?"Open World Overview":"Open Dungeon Overview",Classes={"gold"} };
                go.Click+=(_,_)=>{window.Close();if(lesson.Section=="World")ShowOverview();else DungeonOverviewAction=EnterDungeonOverview();};
                actions.Children.Add(go);
            }
            if (lesson.Section is "Events" or "Campaign" or "Testing" || lesson.CommandOp != null)
            {
                var go = new Button { Name = "GuideMapEvents", Content = "Map events", Classes = { "gold" } };
                go.Click += (_, _) => { window.Close(); CampaignAction = EnterMapEvents(); };
                actions.Children.Add(go);
                var globals = new Button { Name = "GuideCampaignGlobals", Content = "Story" };
                globals.Click += (_, _) => { window.Close(); ShowCampaign(); };
                actions.Children.Add(globals);
            }
            if (lesson.Section is "Enemies" or "Attacks" or "Art" or "Database")
            {
                var database = new Button { Name = "GuideOpenDatabase", Content = "Open Database", Classes = { "gold" } };
                database.Click += (_, _) => { window.Close(); _ = EditDatabase(); };
                actions.Children.Add(database);
            }
            keys.Click += (_,_) => ShowKeys();
            actions.Children.Add(keys);
            page.Children.Add(actions);
            var steps=new StackPanel{Spacing=9};
            var more=new StackPanel{Spacing=9,Margin=new Thickness(0,6,0,0)};
            int n=0;
            foreach(var step in lesson.Steps)
            {
                var number=new Border{Width=32,Height=32,CornerRadius=new CornerRadius(16),Background=Tint(lesson.Section),VerticalAlignment=VerticalAlignment.Top,
                    Child=new TextBlock{Text=(++n).ToString(),Foreground=Ui.Ink,FontWeight=FontWeight.Bold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
                var line=Text(step,15);line.LineHeight=21;
                var row=new DockPanel{Children={Docked(new Border{Margin=new Thickness(0,0,12,0),Child=number},Dock.Left),line}};
                var panel=new Border{Background=Ui.Island,CornerRadius=new CornerRadius(9),Padding=new Thickness(13),Child=row};
                if(n<=3||lesson.CommandOp!=null)steps.Children.Add(panel);else more.Children.Add(panel);
            }
            page.Children.Add(Text("How to do it",20));page.Children.Add(steps);
            if(more.Children.Count>0)page.Children.Add(new Expander{Header=$"More detail ({more.Children.Count} additional steps)",Content=more,IsExpanded=false,HorizontalAlignment=HorizontalAlignment.Stretch});
            var adjacent=GuideLessons.Where(p=>p.Section==lesson.Section).ToArray();
            int lessonIndex=Array.IndexOf(adjacent,lesson);
            var nav=new WrapPanel { ItemSpacing=8,LineSpacing=5 };
            if(lessonIndex>0){var back=new Button{Content="Previous lesson"};back.Click+=(_,_)=>Read(adjacent[lessonIndex-1]);nav.Children.Add(back);}
            if(lessonIndex>=0&&lessonIndex+1<adjacent.Length){var forward=new Button{Content="Next: "+adjacent[lessonIndex+1].Title};forward.Click+=(_,_)=>Read(adjacent[lessonIndex+1]);nav.Children.Add(forward);}
            page.Children.Add(nav);
        }
        void Browse(string selected)
        {
            var words = (search.Text ?? "").Split(' ',StringSplitOptions.RemoveEmptyEntries);
            links.Clear();
            chapterGroups.Clear(); chapters.Children.Clear();
            string section = null; StackPanel groupItems=null;
            foreach (var item in GuideLessons)
            {
                string body = $"{item.Section} {SectionName(item.Section)} {item.Title} {item.Intro} {string.Join(" ",item.Steps)}";
                if (!words.All(word=>body.Contains(word,StringComparison.OrdinalIgnoreCase))) continue;
                if (section != item.Section)
                {
                    section = item.Section;
                    var label=Text(SectionName(section),13);label.FontWeight=FontWeight.SemiBold;
                    groupItems=new StackPanel{Spacing=3,Margin=new Thickness(2,3,2,5)};
                    var expander=new Expander{Header=label,Content=groupItems,IsExpanded=words.Length>0||selected==section,HorizontalAlignment=HorizontalAlignment.Stretch};
                    chapterGroups[section]=expander;chapters.Children.Add(expander);
                }
                var link = new ToggleButton { Content = Text(item.Title,13), HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(7,6) };
                link.Click += (_,_) => Read(item);
                groupItems.Children.Add(link);
                links.Add(item,link);
            }
            results.Text = words.Length == 0 ? $"{links.Count} topics · Ctrl+F to search" : $"{links.Count} matching topics";
            string query = (search.Text ?? "").Trim();
            var target = links.Keys.FirstOrDefault(x=>x.Section==selected)
                ?? (query.Length > 0 ? links.Keys.FirstOrDefault(x=>x.Title.Equals(query,StringComparison.OrdinalIgnoreCase)) : null)
                ?? links.Keys.FirstOrDefault();
            if(selected=="Home")Home();else Read(target);
            index.Offset = default;
            if (target != null && selected != null && selected!="Home")
            {
                var link = links[target];
                Avalonia.Threading.Dispatcher.UIThread.Post(() => link.BringIntoView(), Avalonia.Threading.DispatcherPriority.Loaded);
            }
        }
        _guideTopic = s => { search.Text = ""; Browse(s); };
        _guideFind = s => search.Text = s;
        homeButton.Click+=(_,_)=>_guideTopic("Home");
        search.TextChanging += (_,_) => Browse(null);
        window.KeyDown += (_,e) =>
        {
            if (e.Key == Key.Escape) { window.Close(); e.Handled = true; }
            if (e.Key == Key.F && e.KeyModifiers.AsCtrl() == KeyModifiers.Control) { search.Focus(); search.SelectAll(); e.Handled = true; }
        };
        window.Closed += (_,_) => { GuideWindow = null; _guideTopic = _guideFind = null; };
        TitleChrome.Dialog(window);
        FitGenerator(window);
        window.Show(this);
        Browse(home ? "Home" : topic);
    }
}
