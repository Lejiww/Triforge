using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void CampaignTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Settle()=>Pump(Task.Delay(100));
        T Control<T>(string name) where T:Control => w.GetVisualDescendants().OfType<T>().Single(c=>c.Name==name && c.IsEffectivelyVisible);
        bool Words(string value)=>w.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text?.Contains(value)==true && t.IsEffectivelyVisible);
        void Click(string name){Control<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.CampaignAction);Settle();}
        var map=Find(w.Maps,w.EmptyProject?MapKind.Field:MapKind.Area,w.EmptyProject?1:0x2c);
        Pump(w.Open(map));Pump(w.EnterMapEvents());Settle();
        Check(!MainWindow.LegacyStoryEnabled && !w.CampaignShown,"Normal authoring starts on the map without the deferred Story view");
        Check(w.GetVisualDescendants().OfType<Control>().Any(c=>c.Name=="EventPlacementMode" && c.IsEffectivelyVisible),"Map event entry is visible");
        Check(Control<Button>("MapNewEvent").IsEnabled,"New event placement is visible above the actor palette");
        string key=w.EmptyProject?EventBook.FieldKey(1):EventBook.MapKey(false,0x2c);
        string destination=w.EmptyProject?key:EventBook.MapKey(false,0x18);
        int first=0,second=0,shared=0;
        w.TestBook(book=>{
            book.Switches.Add("Met the guide");book.Variables.Add("Relics collected");
            first=book.NewEventId();second=book.NewEventId();shared=book.NewCommonId();
            book.Events.Add(new ScriptEvent{Id=first,Name="Meet the guide",Map=key,X=10,Y=12,Pages=[
                new(){Commands=[EventCommand.Say("Welcome"),EventCommand.SetSwitch(1,true)]},
                new(){SelfSwitch="A",Commands=[EventCommand.Say("We have already met.")]}
            ]});
            book.Events.Add(new ScriptEvent{Id=second,Name="Open the pass",Map=destination,X=12,Y=12,Pages=[
                new(){Switch1=1,Switch2=2,Variable=1,VariableAtLeast=3,Commands=[new("common",null,shared)]}
            ]});
            book.Common.Add(new CommonEvent{Id=shared,Name="Reward the player",Commands=[new("rupees",null,10)]});
        });
        Pump(w.Open(map));Settle();
        string initial=w.BookModel.ToJson();
        w.ShowStory(first);Settle();
        Check(w.CampaignShown && !w.GetVisualDescendants().OfType<MainWindow.StoryGraph>().Any(),"Old Story entry routes to the campaign index without a graph");
        w.ShowCampaign(0,1);Settle();
        Check(Words("Met the guide") && Words("Where used") && Words("Open the pass"),"Progress flag shows its existing event uses");
        w.ShowCampaign(1,1);Settle();
        Check(Words("Relics collected") && Words("at least 3"),"Variable references expose the page threshold");
        w.ShowCampaign(2,shared);Settle();
        Check(Words("Reward the player") && Control<Button>("CampaignEditShared").IsEnabled,"Shared events remain directly editable");
        bool commonOpened=false;
        w.TestPropertiesWindow=win=>{commonOpened=true;w.BookModel.Common.Single(c=>c.Id==shared).Name="Cancel this";win.Close();};
        Click("CampaignEditShared");w.TestPropertiesWindow=null;
        Check(commonOpened && w.BookModel.ToJson()==initial,"Shared-event Cancel preserves campaign data");
        w.ShowCampaign(3,first);Settle();
        Check(Words("This event's switch A is on") && Words("Page 2"),"Event states show ordered pages and local self-switch conditions");
        bool eventOpened=false;
        w.TestEventWindow=win=>{eventOpened=true;win.Show();Settle();Snap(win,Path.Combine(folder,"map-event-editor.png"));win.Close();};
        Click("CampaignEditEvent");w.TestEventWindow=null;
        Check(eventOpened && !w.CampaignShown && w.OpenNode==map,"Edit opens the RPG Maker event editor at its map");
        Check(w.BookModel.ToJson()==initial,"Event Cancel preserves all pages and commands");
        Check(Control<Button>("MapEventCommands").IsEnabled && !Words("Edit in Story Studio"),"Map inspector promotes the event command editor");
        w.ShowCampaign(3,second);Settle();Click("CampaignFindEvent");
        Check(!w.CampaignShown && w.OpenNode.Id==(w.EmptyProject?1:0x18),"Find on map goes to the event's actual destination");
        w.ShowCampaign(0,1);Settle();
        bool namesOpened=false;
        w.TestNameWindow=win=>{namesOpened=true;w.BookModel.Switches[0]="Cancel name";win.Close();};
        Click("CampaignManageGlobals");w.TestNameWindow=null;
        Check(namesOpened && w.BookModel.ToJson()==initial,"Global name Cancel preserves references and names");
        Control<TextBox>("CampaignNewName").Text="Reached the summit";Settle();Click("CampaignAddGlobal");
        Check(w.BookModel.Switches.Count==3 && w.BookModel.Switches[2]=="Reached the summit" && w.BookModel.Switches[1]=="",
            "New progress flag skips a number already used by an unnamed page condition");
        string added=w.BookModel.ToJson();
        Click("CampaignUndo");Check(w.BookModel.ToJson()==initial,"Campaign undo restores definitions without changing events");
        Click("CampaignRedo");Check(w.BookModel.ToJson()==added,"Campaign redo restores the progress flag");
        w.ShowCampaign(1);Settle();Control<TextBox>("CampaignNewName").Text="Reputation";Settle();Click("CampaignAddGlobal");
        Check(w.BookModel.Variables.Last()=="Reputation","New variable uses the existing event-book data model");
        string saved=w.BookModel.ToJson();
        Check(w.Save(),"Save campaign definitions and event pages");
        Snap(w,Path.Combine(folder,"campaign-globals.png"));
        w.ShowCampaign(3,second);Settle();Snap(w,Path.Combine(folder,"campaign-event-states.png"));
        Check(w.BookModel.ToJson()==saved,"Browsing all campaign sections does not mutate the project");
        w.TestKey(Avalonia.Input.Key.Delete,KeyModifiers.None);Settle();
        Check(w.CampaignShown && w.BookModel.ToJson()==saved,"Campaign keyboard input cannot delete an event on the hidden map");
        var reopened=new MainWindow(new GameDataChoice("Campaign test","",assets)){Width=1400,Height=860};
        reopened.Show();Pump(reopened.Ready);Settle();
        Check(reopened.BookModel.ToJson()==saved,"Campaign definitions, shared events and page conditions survive reopening");
        reopened.Close();
        w.TestKey(Avalonia.Input.Key.F7,KeyModifiers.None);Pump(w.CampaignAction);Settle();
        Check(!w.CampaignShown,"F7 returns from Campaign to map event authoring");
        w.ShowCampaign(3,second);Settle();
        Click("CampaignMapEvents");
        Check(!w.CampaignShown,"Map events returns directly to map authoring");
        Snap(w,Path.Combine(folder,"map-first-editor.png"));
    }
}
