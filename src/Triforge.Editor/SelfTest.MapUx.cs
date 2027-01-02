using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void MapUxTest(MainWindow w,string folder,Action<string> log)
    {
        int count=0;
        void Check(bool yes,string label){if(!yes)throw new InvalidOperationException("Map UX: "+label);log($"PASS Map UX {++count:00}: {label}");}
        void Settle()=>Pump(Task.Delay(250));
        T FindControl<T>(Control host,string name) where T:Control =>host.GetVisualDescendants().OfType<T>().First(c=>c.Name==name);
        void Click(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Settle();}
        var node=Find(w.Maps,w.EmptyProject?MapKind.Field:MapKind.Area,w.EmptyProject?1:0x2c);
        Pump(w.Open(node));w.SetLayer(EditLayer.Lower);w.SetTool(PaintTool.Pencil);Settle();
        w.FitMap();Settle();
        var cells=Enumerable.Range(4,12).Select(x=>new PixelPoint(x,9)).Where(c=>!w.OpenEvents.Any(e=>e.X==c.X&&e.Y==c.Y)).Take(5).ToArray();
        Check(cells.Length>=5,"test map has five free placement tiles");
        var grid=w.MapGrid;var brush=(int[,])w.Brush.Clone();int before=w.JournalCount;
        grid.TestButton(MouseButton.Right,cells[0],KeyModifiers.Control);grid.TestUp(cells[0]);Settle();
        Check(w.LastMenu.Contains("Place here")&&w.LastMenu.Contains("Pick this tile and draw with it")&&w.JournalCount==before&&w.Brush.Cast<int>().SequenceEqual(brush.Cast<int>()),"right click opens spawn and sample commands without modifying brush or map");
        grid.TestButton(MouseButton.Right,new PixelPoint(2,2));grid.TestMove(new PixelPoint(4,4));grid.TestUp(new PixelPoint(4,4));Settle();
        var menuBefore=w.LastMenu;
        grid.TestButton(MouseButton.Right,cells[0]);grid.TestUp(cells[0]);Settle();
        Check(ReferenceEquals(menuBefore,w.LastMenu)&&w.Brush.GetLength(0)==1&&w.Brush.GetLength(1)==1&&w.JournalCount==before,"plain right click samples without opening the action menu");
        grid.TestButton(MouseButton.Right,new PixelPoint(2,2));grid.TestMove(new PixelPoint(4,4));grid.TestUp(new PixelPoint(4,4));Settle();
        Check(w.Brush.GetLength(0)==3&&w.Brush.GetLength(1)==3&&w.JournalCount==before,"right drag still samples a terrain block without a map edit");
        // The same popup used in the actual editor, not just a list of menu headers.
        MainWindow.Filming=true;
        try
        {
            grid.TestButton(MouseButton.Right,cells[0],KeyModifiers.Shift);grid.TestUp(cells[0]);Settle();
            Check(w.FilmMenu?.IsOpen==true,"the actual context menu opens after mouse release");w.FilmMenu.Close();
        }finally{MainWindow.Filming=false;}
        var dock=FindControl<Border>(w,"StampBottomDock");
        Check(dock.IsEffectivelyVisible&&dock.Bounds.Width>w.Width*.8,"Stamp stretches the original game asset library across the bottom");
        Check(w.StampMode.IsChecked==true&&w.EventMode.IsChecked==false,"Stamp is a separate tool workspace");
        Check(!w.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="QuickSpawnEnemies"&&b.IsEffectivelyVisible),"Sprite placement is not mixed into Stamp tools");
        Snap(w,Path.Combine(folder,"stamp-workshop.png"));
        Click(w.EventMode);Pump(w.WorkspaceSwitch);Settle();
        log($"Event workflow state: layer={w.Layer}, event={w.EventMode.IsChecked}, stamp={w.StampMode.IsChecked}, dock attached={w.GetVisualDescendants().Contains(dock)}");
        Snap(w,Path.Combine(folder,"event-workflow.png"));
        Check(w.Layer==EditLayer.Events&&w.EventMode.IsChecked==true&&w.StampMode.IsChecked==false&&!w.GetVisualDescendants().Contains(dock),"Place events opens a separate event workflow and closes the stamp dock");
        Button enemies=FindControl<Button>(w,"QuickSpawnEnemies");
        Check(enemies.IsEnabled&&enemies.IsEffectivelyVisible&&enemies.GetVisualAncestors().OfType<Border>().Any(b=>b.Name=="EventPlacementLibrary"),"Sprite placement buttons are available in the Events workflow");
        Check(!enemies.GetVisualAncestors().OfType<DockPanel>().Any(b=>b.Name=="SingleNavigationRibbon"),"Map navigation no longer contains placement buttons");
        var priorWidth=w.Width;var priorHeight=w.Height;
        w.Width=1920;w.Height=850;Settle();w.UpdateLayout();Settle();
        var wide=FindControl<StackPanel>(w,"EventPlacementRibbon");
        Check(wide.IsEffectivelyVisible&&enemies.GetVisualAncestors().Contains(wide),"Wide event workflow uses the second-row placement ribbon");
        Check(!FindControl<ComboBox>(w,"NumberedMapLayer").IsEffectivelyVisible&&!FindControl<Button>(w,"ManageMapLayers").IsEffectivelyVisible,"Unused tile layer controls release space during event placement");
        Check(wide.GetVisualDescendants().OfType<Button>().Where(b=>b.IsEffectivelyVisible).All(b=>b.TranslatePoint(new Point(b.Bounds.Width,b.Bounds.Height/2),w) is {} p&&p.X<w.Bounds.Width-200),"All wide placement buttons fit before test-play and zoom");
        var focus=FindControl<Button>(w,"EventListFocus");Click(focus);Check((string)focus.Content=="Show maps"&&!w.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="OpenProjectFolder"&&b.IsEffectivelyVisible),"Event list gets the full independent dock when map tree is collapsed");
        Click(focus);Check((string)focus.Content=="Hide maps"&&w.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="OpenProjectFolder"&&b.IsEffectivelyVisible),"Map tree returns on demand without resetting the event list");
        Snap(w,Path.Combine(folder,"event-ribbon-wide.png"));
        var secret=FindControl<Button>(w,"QuickSpawnSecrets");Click(secret);var secretPicker=w.PlacementPaletteWindow;
        Check(secretPicker!=null&&(string)FindControl<ComboBox>(secretPicker,"SpawnCategory").SelectedItem=="Secrets"&&secretPicker.GetVisualDescendants().OfType<Button>().Any(b=>b.Tag is MainWindow.PlaceBrush {Kind:MainWindow.PlaceKind.Secret}),"Secrets opens the genuine native hidden-reward palette");
        Snap(secretPicker,Path.Combine(folder,"native-secrets-palette.png"));secretPicker.Close();Settle();
        w.Width=900;w.Height=600;Settle();w.UpdateLayout();Settle();
        var library=FindControl<Border>(w,"EventPlacementLibrary");var buttons=library.GetVisualDescendants().OfType<Button>().Where(b=>b.IsEffectivelyVisible).ToArray();
        Check(buttons.Length>=7&&buttons.All(b=>b.TranslatePoint(new Point(b.Bounds.Width,b.Bounds.Height/2),library) is {} p&&p.X<=library.Bounds.Width+1),"All placement controls wrap within the compact dock width");
        var scroller=library.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault();
        Check(scroller==null||buttons.All(b=>b.TranslatePoint(new Point(b.Bounds.Width/2,b.Bounds.Height),scroller) is {} p&&p.Y<=scroller.Bounds.Height+1&&p.Y>=0),"Short event dock keeps browse and repeat controls visible before templates");
        Snap(w,Path.Combine(folder,"event-dock-compact.png"));
        w.Width=priorWidth;w.Height=priorHeight;Settle();w.UpdateLayout();Settle();
        enemies=FindControl<Button>(w,"QuickSpawnEnemies");
        Click(enemies);var picker=w.PlacementPaletteWindow;
        Check(picker?.IsVisible==true&&FindControl<TextBox>(picker,"SpawnSearch")!=null,"the toolbar opens a real searchable thumbnail picker");
        FindControl<TextBox>(picker,"SpawnSearch").Text="Octorok";Settle();
        var cards=picker.GetVisualDescendants().OfType<Button>().Where(b=>b.Tag is MainWindow.PlaceBrush).ToArray();
        Check(cards.Length>0&&cards.All(b=>((MainWindow.PlaceBrush)b.Tag).Name.Contains("Octorok",StringComparison.OrdinalIgnoreCase)),"search returns only matching sprites");
        Snap(picker,Path.Combine(folder,"spawn-palette.png"));
        var card=cards.First(b=>b.IsEnabled);
        Click(card);Pump(w.QuickPlacementAction);Settle();
        Check(w.PlacementPaletteWindow==null&&w.Layer==EditLayer.Events&&w.Placing?.Kind==MainWindow.PlaceKind.Sprite,"choosing an enemy enters Events and arms its sprite placement");
        int countBefore=w.OpenEvents.Count;
        grid.TestButton(MouseButton.Left,cells[0]);grid.TestUp(cells[0]);Settle();
        Check(w.OpenEvents.Any(e=>e.X==cells[0].X&&e.Y==cells[0].Y)&&w.Placing==null&&w.Tool==PaintTool.Select,"one click places the selected sprite then disarms placement");
        grid.TestButton(MouseButton.Left,cells[1]);grid.TestUp(cells[1]);Settle();
        Check(!w.OpenEvents.Any(e=>e.X==cells[1].X&&e.Y==cells[1].Y&&e.Source!=null),"the next click selects instead of cloning the enemy");
        w.SetLayer(EditLayer.Lower);w.SetTool(PaintTool.Pencil);Settle();
        grid.TestButton(MouseButton.Right,cells[1],KeyModifiers.Shift);grid.TestUp(cells[1]);Settle();
        w.TestSpawnClick("Enemies");Settle();
        picker=w.PlacementPaletteWindow;FindControl<TextBox>(picker,"SpawnSearch").Text="Octorok";Settle();
        Click(picker.GetVisualDescendants().OfType<Button>().First(b=>b.Tag is MainWindow.PlaceBrush&&b.IsEnabled));
        Pump(w.QuickPlacementAction);Settle();
        Check(w.OpenEvents.Any(e=>e.X==cells[1].X&&e.Y==cells[1].Y&&e.Source!=null)&&w.Tool==PaintTool.Select,"context menu places an actual sprite at its original clicked cell");
        Snap(w,Path.Combine(folder,"map-placement-toolbar.png"));
        // Explicitly request repeat; the button stays on until the user changes it.
        var repeat=FindControl<ToggleButton>(w,"RepeatPlacement");
        repeat.IsChecked=true;repeat.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Settle();
        Click(enemies);picker=w.PlacementPaletteWindow;FindControl<TextBox>(picker,"SpawnSearch").Text="Octorok";Settle();
        Click(picker.GetVisualDescendants().OfType<Button>().First(b=>b.Tag is MainWindow.PlaceBrush&&b.IsEnabled));Pump(w.QuickPlacementAction);Settle();
        grid.TestButton(MouseButton.Left,cells[2]);grid.TestUp(cells[2]);Settle();grid.TestButton(MouseButton.Left,cells[3]);grid.TestUp(cells[3]);Settle();
        Check(cells.Skip(2).Take(2).All(c=>w.OpenEvents.Any(e=>e.X==c.X&&e.Y==c.Y&&e.Source!=null))&&w.Placing!=null,"explicit Repeat allows deliberate multiple placement");
        w.TestKey(Avalonia.Input.Key.S);Settle();Check(w.Placing==null&&w.Tool==PaintTool.Select,"S immediately cancels repeat placement");
        repeat.IsChecked=false;repeat.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Settle();
        w.SetLayer(EditLayer.Lower);w.StartPractice("Context");Settle();
        var tutorial=FindControl<TextBlock>(w,"FirstEditHint");
        Check(tutorial.Text.Contains("right-click",StringComparison.OrdinalIgnoreCase),"guided lesson teaches the context action");
        grid.TestButton(MouseButton.Right,cells[4],KeyModifiers.Control);grid.TestUp(cells[4]);Settle();
        Check(tutorial.Text.Contains("Place here"),"guided lesson observes the real context menu without editing");
        w.StartPractice("Terrain sample");Settle();Check(FindControl<TextBlock>(w,"FirstEditHint").Text.Contains("Auto-edge brush"),"terrain sample tutorial points to the actual brush");
        w.StartPractice("Placement");Settle();Check(FindControl<TextBlock>(w,"FirstEditHint").Text.Contains("Enemies"),"placement practice teaches the visual toolbar");
        w.TestKey(Avalonia.Input.Key.F1,KeyModifiers.Control);Settle();
        if(w.GuideWindow!=null)
        {
            FindControl<TextBox>(w.GuideWindow,"GuideSearch").Text="Place and select sprites";Settle();
            Check(FindControl<TextBlock>(w.GuideWindow,"GuideTitle").Text=="Place and select sprites","search finds new sprite workflow lesson");
            Check(FindControl<Button>(w.GuideWindow,"PracticeLesson")!=null,"new lesson starts guided placement practice");
            Snap(w.GuideWindow,Path.Combine(folder,"guide-placement.png"));w.GuideWindow.Close();
        }
        w.SetLayer(EditLayer.Lower);Settle();
        w.PaintMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.WorkspaceSwitch);Settle();
        Check(w.Shapes!=null&&w.PaintMode.IsChecked==true,"Paint opens its visual brush workspace");
        Check(w.Shapes.PaintPanel.GetVisualDescendants().OfType<Image>().Any(i=>i.Source!=null),"Paint quick tools show actual native tile previews");
        Snap(w,Path.Combine(folder,"paint-thumbnail-tools.png"));
        w.GenerateMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.WorkspaceSwitch);Settle();
        Check(w.GenerateMode.IsChecked==true&&w.GeneratorButtons.ContainsKey("Terrain"),"Generate opens its own gallery after leaving an empty Paint draft");
        w.StampMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.WorkspaceSwitch);Settle();
        Check(w.StampMode.IsChecked==true&&w.Shapes==null&&dock.IsEffectivelyVisible,"Stamp restores the map tools and bottom asset library");
        var vanilla=FindControl<ToggleButton>(w,"VanillaStyle");var expanded=FindControl<ToggleButton>(w,"ExpandedStyle");
        Click(vanilla);Pump(w.StyleChangeAction);Settle();
        Check(w.VanillaOnly&&vanilla.IsChecked==true&&expanded.IsChecked==false,"global Vanilla style is accessible in Stamp");
        Click(w.PaintMode);Pump(w.WorkspaceSwitch);Settle();
        Check(w.Shapes!=null&&vanilla.IsEffectivelyVisible&&expanded.IsEffectivelyVisible,"style choices remain visible during Paint");
        Click(expanded);Pump(w.StyleChangeAction);Settle();
        Check(!w.VanillaOnly&&w.Shapes!=null&&w.PaintMode.IsChecked==true,"switching style safely reopens the current Paint workflow");
        Click(w.StampMode);Pump(w.WorkspaceSwitch);Settle();
        if(w.EmptyProject)
        {
            Click(w.BuildMode);Pump(w.WorkspaceSwitch);Settle();
            Click(w.CanvasLayout);Settle();
            var other=FindControl<Border>(w,"OtherToolsBottomDock");
            Check(other.IsEffectivelyVisible&&w.Shapes.PaintPanel.GetVisualAncestors().Contains(other),"Build library docks across the bottom when requested");
            Snap(w,Path.Combine(folder,"build-bottom-dock.png"));
            Click(w.LibraryLayout);Settle();
            Check(w.Shapes.PaintPanel.IsEffectivelyVisible&&!w.GetVisualDescendants().Contains(other),"Build library redocks to side without losing active tool");
            Click(w.StampMode);Pump(w.WorkspaceSwitch);Settle();
        }
        log($"Map UX: {count} passed");
    }
}
