using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Each entry is an actual lesson in the editor's reference, not a simulated quiz.
    private static readonly Dictionary<string,string> WalkthroughTopics=new()
    {
        ["Start"]="Your first map", ["Stamp"]="Tiles, layers and sampling", ["Paint"]="Paint a path",
        ["Build"]="Place a building", ["Generate"]="Preview a landscape", ["Events"]="Place and select sprites",
        ["World"]="Read World Overview", ["Maps"]="Place dungeon doors and entrances", ["Campaign"]="Track progress across maps",
        ["Enemies"]="Create a custom enemy variant", ["Attacks"]="Give an enemy its first attacks",
        ["Art"]="Edit existing artwork and animation timing", ["Database"]="Create an inventory item and put it in a chest",
        ["Testing"]="Test your adventure"
    };
    private Window _labWindow, _coachWindow;
    internal Window LearningLabWindow=>_labWindow;
    internal Window LearningCoachWindow=>_coachWindow;

    private Lesson WalkthroughFor(string section)
    {
        var title=WalkthroughTopics.GetValueOrDefault(section);
        return GuideLessons.FirstOrDefault(l=>l.Title==title) ?? GuideLessons.First(l=>l.Section==section);
    }

    private void OpenLearningLab(string section=null)
    {
        if(_labWindow is {IsVisible:true})_labWindow.Close();
        var cards=GuideCards;
        var choice=new ComboBox{Name="LabChoice",ItemsSource=cards.Select(c=>c.Title).ToArray(),HorizontalAlignment=HorizontalAlignment.Stretch};
        var panel=new StackPanel{Spacing=12};
        var heading=new TextBlock{Text="Choose a walkthrough",FontSize=24,Classes={"title"},TextWrapping=TextWrapping.Wrap};
        var start=new Button{Name="LabLive",Content="Start in the real editor",Classes={"gold"},HorizontalAlignment=HorizontalAlignment.Stretch};
        var read=new Button{Name="LabRealEditor",Content="Read the full reference",HorizontalAlignment=HorizontalAlignment.Stretch};
        string Current()=>cards[Math.Max(0,choice.SelectedIndex)].Section;
        void Refresh()
        {
            var card=cards[Math.Max(0,choice.SelectedIndex)];
            var lesson=WalkthroughFor(card.Section);
            panel.Children.Clear();
            var goal=new TextBlock{Text=lesson.Title,FontSize=21,FontWeight=FontWeight.Bold,TextWrapping=TextWrapping.Wrap};
            var screenshot=new Button{Name="LabShowScreenshot",Content="View full editor screenshot",HorizontalAlignment=HorizontalAlignment.Stretch};screenshot.Click+=(_,_)=>ShowGuideScreenshot(card.Section,_labWindow);
            panel.Children.Add(new Border{Background=Ui.Island2,CornerRadius=new CornerRadius(10),Padding=new Thickness(14),
                Child=new StackPanel{Spacing=9,Children={GuidePicture(card,132),screenshot,new TextBlock{Text=SectionName(card.Section).ToUpperInvariant(),Foreground=Ui.Brush(card.Accent),FontWeight=FontWeight.Bold},goal,new TextBlock{Text=lesson.Intro,TextWrapping=TextWrapping.Wrap}}}});
            var first=new TextBlock{Text=lesson.Steps.FirstOrDefault(),TextWrapping=TextWrapping.Wrap,Foreground=Ui.Cream,FontSize=15};
            panel.Children.Add(new Border{Background=Ui.Island,CornerRadius=new CornerRadius(8),Padding=new Thickness(13),Child=new StackPanel{Spacing=6,Children={new TextBlock{Text="FIRST ACTION",Foreground=Ui.Brush(card.Accent),FontWeight=FontWeight.Bold},first}}});
            panel.Children.Add(new TextBlock{Text="You'll use the actual editor. Follow the small on-screen guide, and use Undo or Cancel if you're experimenting. Practice on a spare project when making changes.",Foreground=Ui.Muted,FontSize=13,TextWrapping=TextWrapping.Wrap});
        }
        choice.SelectionChanged+=(_,_)=>Refresh();
        read.Click+=(_,_)=>{string selected=Current();_labWindow.Close();OpenGuide(selected);};
        start.Click+=(_,_)=>{string selected=Current();_labWindow.Close();GuideWindow?.Close();WalkthroughAction=BeginRealWalkthrough(selected);};
        var content=new StackPanel{Spacing=12, Margin=new Thickness(22),Children={heading,new TextBlock{Text="Try one thing at a time in the real editor.",Foreground=Ui.Muted,TextWrapping=TextWrapping.Wrap},choice,panel}};
        var footer=new StackPanel{Spacing=7,Margin=new Thickness(12),Children={start,read}};
        var layout=new DockPanel{Children={Docked(footer,Dock.Bottom),new ScrollViewer{Content=content,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}}};
        _labWindow=new Window{Title="GD Editor • Guided walkthroughs",Width=560,Height=650,MinWidth=390,MinHeight=350,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,Content=layout};
        _labWindow.Closed+=(_,_)=>_labWindow=null;
        TitleChrome.Dialog(_labWindow);FitGenerator(_labWindow);
        choice.SelectedIndex=Math.Max(0,Array.FindIndex(cards,c=>c.Section==section));
        _labWindow.Show(GuideWindow??this);
    }

    internal Task WalkthroughAction=Task.CompletedTask;
    private async Task BeginRealWalkthrough(string section)
    {
        _endPractice?.Invoke();_coachWindow?.Close();
        if(section is "Start" or "Stamp" or "Paint" or "Build" or "Generate" or "Events")
        {
            ShowEditor();
            await ChangeWorkspace(section switch{"Paint"=>1,"Generate"=>2,"Build"=>3,"Events"=>4,_=>0});
            // ChangeWorkspace already checks drafts, available maps, and asks before leaving work.
            StartPractice(section switch{"Start"=>"Stamp","Stamp"=>"Stamp tiles","Events"=>"Placement",_=>section});
            return;
        }
        var lesson=WalkthroughFor(section);
        ShowWalkthroughCoach(lesson,section);
        if(section=="World")ShowOverview();
        else if(section=="Maps")await EnterDungeonOverview();
        else if(section=="Campaign")ShowCampaign();
        else if(section is "Enemies" or "Attacks" or "Art" or "Database")await EditDatabase();
        else ShowEditor();
    }

    private void ShowWalkthroughCoach(Lesson lesson,string section)
    {
        var card=CardFor(section);
        int step=0;
        var progress=new TextBlock{Name="CoachProgress",Foreground=Ui.Brush(card.Accent),FontWeight=FontWeight.Bold};
        var instruction=new TextBlock{Name="CoachInstruction",FontSize=17,TextWrapping=TextWrapping.Wrap,LineHeight=24};
        var previous=new Button{Name="CoachPrevious",Content="Previous"};
        var next=new Button{Name="CoachNext",Content="Next action",Classes={"gold"}};
        var done=new Button{Content="Close walkthrough"};
        var actions=new WrapPanel{ItemSpacing=8,LineSpacing=6,Children={previous,next,done}};
        var content=new StackPanel{Spacing=12,Margin=new Thickness(16),Children={
            new TextBlock{Text=lesson.Title,FontSize=20,Classes={"title"},TextWrapping=TextWrapping.Wrap},
            GuidePicture(card,62),progress,
            new ProgressBar{Name="CoachBar",Minimum=0,Maximum=lesson.Steps.Length,Height=6},
            new Border{Background=Ui.Island2,CornerRadius=new CornerRadius(9),Padding=new Thickness(12),Child=instruction},
            new TextBlock{Text="Do this in the real editor, then click Next action. Nothing is edited automatically.",Foreground=Ui.Muted,TextWrapping=TextWrapping.Wrap,FontSize=12},actions}};
        var bar=(ProgressBar)content.Children[3];
        void Refresh(){progress.Text=$"ACTION {step+1} OF {lesson.Steps.Length}";bar.Value=step+1;instruction.Text=lesson.Steps[step];previous.IsEnabled=step>0;next.Content=step+1==lesson.Steps.Length?"Finish":"Next action";}
        previous.Click+=(_,_)=>{step=Math.Max(0,step-1);Refresh();};
        next.Click+=(_,_)=>{if(step+1>=lesson.Steps.Length)_coachWindow?.Close();else{step++;Refresh();}};
        done.Click+=(_,_)=>_coachWindow?.Close();
        // A separate non-modal window also works beside the modal Database.
        var coach=_coachWindow=new Window{Title="GD Editor • Walkthrough coach",Width=390,Height=460,MinWidth=320,MinHeight=300,ShowInTaskbar=true,WindowStartupLocation=WindowStartupLocation.Manual,
            Position=new PixelPoint(((Window)this).Position.X+24,((Window)this).Position.Y+90),Content=new ScrollViewer{Content=content,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}};
        EventHandler editorClosed=(_,_)=>coach.Close();
        Closed+=editorClosed;
        coach.Closed+=(_,_)=>{Closed-=editorClosed;if(_coachWindow==coach)_coachWindow=null;};
        TitleChrome.Dialog(coach);FitGenerator(coach);
        Refresh();coach.Show();
    }
}
