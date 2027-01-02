using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Actual editor screenshots. Bundled images are UI-only crops; full locally captured previews are optional.
    private sealed record GuideCard(string Section,string Title,string Subtitle,string Accent);
    private static readonly GuideCard[] GuideCards =
    [
        new("Start","Make your first map","Start here, then learn the tools as you need them.","#EEC17D"),
        new("Stamp","Draw with tiles","Choose tiles from the tileset and draw them, one by one or as a stamp.","#78BEEA"),
        new("Paint","Draw a landscape","Paths, lakes, cliffs, trees and plants with the right edges.","#80D4A3"),
        new("Build","Place a building","Houses, shops, castles, walls and bridges.","#EBA781"),
        new("Generate","Make a world","Let the editor make a map, a village, a dungeon or a whole world.","#BCA4F3"),
        new("Events","Bring a map to life","Add people, enemies, chests, doors and secrets.","#F2C17D"),
        new("World","Connect the world","See neighboring maps and edit across borders.","#79C9DC"),
        new("Maps","Explore dungeons","Carve rooms, place doors, and see every floor.","#D3B195"),
        new("Campaign","Tell a story","Switches, variables and events that know what the player has done.","#EFBA78"),
        new("Enemies","Design an enemy","Duplicate, recolor, tune stats and preview behavior.","#EF8A94"),
        new("Attacks","Plan an encounter","Slashes, shots and rests, seen as they will be.","#E5A0A8"),
        new("Art","Create new artwork","Paint sprites, edit palettes and preview animations.","#A5A6ED"),
        new("Database","Customize your game","Edit enemies, items, music and shared definitions.","#D4C692"),
        new("Testing","Play your adventure","Test a route, check your game and save when ready.","#87D39B")
    ];

    /// <summary>The name a chapter is shown with. The chapters themselves keep their older keys (pictures, links and tests use them), and the search finds both.</summary>
    internal static string SectionName(string section) => section switch
    {
        "Stamp" => "Tiles", "Paint" => "Terrain", "Build" => "Buildings", "Maps" => "Dungeons",
        "Campaign" => "Story", "Story" => "Story overview", "Finish" => "Save and share", _ => section
    };

    private static GuideCard CardFor(string section)=>GuideCards.FirstOrDefault(c=>c.Section==section);
    private static readonly Dictionary<string,Bitmap> GuideThumbs=new();
    private static string LocalGuidePreview(string section) =>
        Path.Combine(AppContext.BaseDirectory,"..","LauncherData","GuidePreviews",section+".png");

    private static Bitmap LoadGuideScreenshot(string section,bool thumbnail)
    {
        // The full images may contain game art from the owner's own installation.
        // Never bundle or download those. A fresh install uses actual game-art-free UI crops.
        string path=LocalGuidePreview(section);
        if(thumbnail){string crop=LocalGuidePreview(section+"-thumb");if(File.Exists(crop))path=crop;}
        if(File.Exists(path))
        {
            try
            {
                using var local=File.OpenRead(path);
                return thumbnail?Bitmap.DecodeToWidth(local,700):new Bitmap(local);
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException){}
        }
        using var embedded=AssetLoader.Open(new Uri($"avares://TriforgeEditor/Assets/Guide/{section}.png"));
        return thumbnail?Bitmap.DecodeToWidth(embedded,700):new Bitmap(embedded);
    }

    private static Control GuidePicture(GuideCard card,double height=72)
    {
        if(!GuideThumbs.TryGetValue(card.Section,out var bitmap))
        {
            bitmap=LoadGuideScreenshot(card.Section,true);GuideThumbs[card.Section]=bitmap;
        }
        var image=new Image{Name="GuideScreenshot"+card.Section,Source=bitmap,Height=height,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Stretch,IsHitTestVisible=false};
        return new Border{Background=Ui.Deep,CornerRadius=new CornerRadius(7),Padding=new Thickness(4),Child=image,ClipToBounds=true};
    }

    internal Window GuideScreenshotWindow { get; private set; }
    private void ShowGuideScreenshot(string section,Window owner)
    {
        var card=CardFor(section);if(card==null)return;
        GuideScreenshotWindow?.Close();
        var picture=LoadGuideScreenshot(section,false);
        var view=new Image{Name="FullGuideScreenshot",Source=picture,Stretch=Stretch.Uniform};
        var window=GuideScreenshotWindow=new Window{Title="GD Editor • "+card.Title+" — actual screenshot",Width=1100,Height=720,MinWidth=420,MinHeight=320,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,
            Content=new DockPanel{Children={
                Docked(new Border{Padding=new Thickness(12,8),Child=new TextBlock{Text="Actual GD Editor capture • "+card.Title,Foreground=Ui.Muted,TextWrapping=TextWrapping.Wrap}},Dock.Top),
                new Border{Padding=new Thickness(8),Background=Ui.Deep,Child=view}}}};
        window.Closed+=(_,_)=>{view.Source=null;picture.Dispose();if(GuideScreenshotWindow==window)GuideScreenshotWindow=null;};
        TitleChrome.Dialog(window);FitGenerator(window);window.Show(owner??this);
    }
}
