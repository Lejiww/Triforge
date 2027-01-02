using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal Action<EventWindow> TestMaterialWindow;
    private Control MaterialQuickAction(string label,Action action)
    {
        var button=ContextAction(Ui.Edit,"Material & shader…",label,action);
        button.Name="MapEventMaterial";
        return button;
    }

    private async Task<(bool Accepted,EntityMaterial Material)> MaterialDialog(Window owner,EventPage draft,string title,string note,bool placed=false)
    {
        await CombatModel();
        var window=new EventWindow(title,note,w=>new ScrollViewer
        {
            Content=new Border { Padding=new Thickness(18,5,18,12), Child=EventMaterialPanel(w,draft,placed) }
        }) { Width=540,Height=720,MinWidth=440,MinHeight=460 };
        if(TestMaterialWindow!=null)TestMaterialWindow(window);
        else await window.ShowDialog(owner);
        return (window.Ok,draft.Material);
    }

    private async Task EditScriptMaterial(int eventId,int pageIndex)
    {
        if(Script(eventId) is not { } ev||pageIndex<0||pageIndex>=ev.Pages.Count)return;
        var page=ev.Pages[pageIndex];
        var draft=new EventPage{Sprite=page.Sprite,EnemyVariant=page.EnemyVariant,Material=page.Material};
        var result=await MaterialDialog(this,draft,ev.Name+" • Material & shader","This state page only; other events and database definitions stay unchanged.");
        if(!result.Accepted||page.Material==result.Material)return;
        Change(()=>{if(Script(eventId) is {} current&&pageIndex<current.Pages.Count)current.Pages[pageIndex].Material=result.Material;});
    }

    // A raw placed sprite has no event page. Use an isolated database variant so its native
    // map slot, floor, subtype, story phases and key drop stay exactly as authored.
    private async Task<int?> PickPlacedMaterial(Window owner,int type,int variant)
    {
        var model=await CombatModel();
        var source=model.Variants.FirstOrDefault(v=>v.Variant==variant&&v.Id==type)??model.All.FirstOrDefault(v=>v.Id==type);
        if(source==null)return null;
        var draft=new EventPage{Sprite=type,EnemyVariant=variant,Material=source.Material};
        var result=await MaterialDialog(owner,draft,source.Name+" • Material & shader",
            "Applies to this placement, not every enemy of the same kind. Apply creates a private appearance variant; it behaves as before.",placed:true);
        if(!result.Accepted||result.Material==source.Material)return null;
        var made=model.Duplicate(source);
        made.Name=model.FreeName(source.OriginalName+" • material");
        made.Material=result.Material;
        return made.Variant;
    }

    private async Task EditNativeMaterial(OverworldSprite sprite)
    {
        if(!CanEditEvents||_open==null)return;
        await CombatModel();
        var map=_open;
        var before=Begin("Material of "+Engine.Events.SpriteName(sprite.Type),EventParts(map).Append("db"),map);
        int? variant=await PickPlacedMaterial(this,sprite.Type,sprite.Variant);
        if(variant==null){Discard(before);return;}
        var next=sprite with{Variant=variant.Value};
        for(int phase=0;phase<3;phase++)
        {
            var list=_ow.Sprites(map.Id,phase).ToList();int index=list.IndexOf(sprite);
            if(index>=0){list[index]=next;_ow.SetSprites(map.Id,phase,list);}
        }
        End(before);await RefreshEvents(true);
        if(_open==map&&_events.FirstOrDefault(e=>Equals(e.Source,next)) is {} selected)ChooseOnly(selected);
    }
    private async Task EditNativeMaterial(RmSprite sprite)
    {
        if(!CanEditEvents||_open==null||sprite.IsOverlord||sprite.IsKeyDrop)return;
        await CombatModel();
        var map=_open;
        var before=Begin("Material of "+Engine.Events.SpriteName(sprite.Type),EventParts(map).Append("db"),map);
        int? variant=await PickPlacedMaterial(this,sprite.Type,sprite.Variant);
        if(variant==null){Discard(before);return;}
        var list=_rm.Sprites(map.Id).ToList();int index=list.IndexOf(sprite);
        if(index<0){await Revert(before);return;}
        var next=sprite with{Variant=variant.Value};list[index]=next;_rm.SetSprites(map.Id,list);
        End(before);await RefreshEvents(true);
        if(_open==map&&_events.FirstOrDefault(e=>Equals(e.Source,next)) is {} selected)ChooseOnly(selected);
    }
}
