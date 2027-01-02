using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private bool _eventEffectsTab;
    private static readonly (string Key,string Name,string Help)[] EffectPresets = {
        ("torch","Torch","Warm flickering light and rising embers"),
        ("crystal","Magic crystal","Cool pulsing light and little stars"),
        ("smoke","Smoke vent","Soft drifting smoke"),
        ("fairy","Fairy aura","Pink glow and glitter that follows a moving figure"),
        ("leaves","Falling leaves","Windblown leaves"),
        ("fountain","Fountain","An arc of falling water droplets")
    };
    private Control EventEffectsPanel(EventWindow w,EventPage page)
    {
        var content=new StackPanel{Spacing=12,Margin=new Thickness(8,6)};
        content.Children.Add(new TextBlock{Text="Effects & ambience",FontSize=22,FontWeight=FontWeight.Bold});
        content.Children.Add(EventWindow.Note("These properties belong to this state page: they start and stop automatically with it. A graphic is not required; effects follow a live actor or use the event tile."));
        var presets=new WrapPanel{ItemSpacing=5,LineSpacing=5};
        foreach(var (key,name,help) in EffectPresets)
        {
            var b=EventWindow.Action(name,()=>{page.Effects=EventEffects.Preset(key);w.Rebuild();},help);b.Name="EffectPreset_"+key;presets.Children.Add(b);
        }
        content.Children.Add(Box("Start with a prefab",presets));
        if(page.Effects==null)
        {
            var enable=EventWindow.Action("Add custom effects",()=>{page.Effects=new();w.Rebuild();});enable.Name="EnableEventEffects";content.Children.Add(enable);
            return content;
        }
        var f=page.Effects;
        var clear=EventWindow.Action("Remove all effects from this page",()=>{page.Effects=null;w.Rebuild();});content.Children.Add(clear);
        Control Num(string label,int value,int lo,int hi,Action<int> set,string help=null)=>EventWindow.Row(label,w.Number(value,lo,hi,set),help);
        Control ColorField(string title,int color,Action<int> set)
        {
            var chip=new Border{Width=32,Height=24,CornerRadius=new CornerRadius(4),Background=new SolidColorBrush(Color.FromRgb((byte)(color>>16),(byte)(color>>8),(byte)color))};
            var field=w.Number(color,0,0xffffff,v=>{set(v);chip.Background=new SolidColorBrush(Color.FromRgb((byte)(v>>16),(byte)(v>>8),(byte)v));},hex:true);
            return EventWindow.Row(title,field,"RGB hex (example FFA24B = warm orange)",chip);
        }
        var light=new StackPanel{Spacing=6};
        var enabled=w.Check("Emit world light",f.Light,v=>f.Light=v,true);enabled.Name="EventLightEnabled";light.Children.Add(enabled);
        if(f.Light)
        {
            light.Children.Add(ColorField("Light color",f.LightColor,v=>f.LightColor=v));
            light.Children.Add(Num("Radius (pixels)",f.Radius,8,192,v=>f.Radius=v));
            light.Children.Add(Num("Strength %",f.Strength,0,100,v=>f.Strength=v));
            light.Children.Add(Num("Flicker %",f.Flicker,0,100,v=>f.Flicker=v));
            light.Children.Add(Num("Pulse %",f.Pulse,0,100,v=>f.Pulse=v));
        }
        light.Children.Add(EventWindow.Note("Real light (with HD effects on): it lights up dark places, in daylight you see nothing of it. Up to 15 lights nearby are shown."));
        content.Children.Add(Box("Lighting",light));
        var particles=new StackPanel{Spacing=6};
        particles.Children.Add(EventWindow.Row("Emitter",w.Choice(Enum.GetValues<EventParticleKind>().Select(t=>((int)t,t.ToString())),(int)f.Particles,v=>f.Particles=(EventParticleKind)v,true)));
        if(f.Particles!=EventParticleKind.None)
        {
            particles.Children.Add(ColorField("Particle tint",f.ParticleColor,v=>f.ParticleColor=v));
            particles.Children.Add(Num("Particles / sec",f.ParticleRate,0,60,v=>f.ParticleRate=v));
            particles.Children.Add(Num("Lifetime (1/100 sec)",f.ParticleLife,10,500,v=>f.ParticleLife=v));
            particles.Children.Add(Num("Speed (pixels/sec)",f.ParticleSpeed,0,100,v=>f.ParticleSpeed=v));
            particles.Children.Add(Num("Direction (degrees)",f.ParticleDirection,0,360,v=>f.ParticleDirection=v,"0 right, 90 down, 180 left, 270 up"));
            particles.Children.Add(Num("Spread (degrees)",f.ParticleSpread,0,360,v=>f.ParticleSpread=v));
            particles.Children.Add(Num("Emitter width",f.ParticleWidth,0,64,v=>f.ParticleWidth=v));
            particles.Children.Add(Num("Particle size %",f.ParticleSize,25,400,v=>f.ParticleSize=v));
            particles.Children.Add(w.Check("Additive light",f.Additive,v=>f.Additive=v));
            particles.Children.Add(w.Check("Draw in front",f.InFront,v=>f.InFront=v));
        }
        content.Children.Add(Box("Particle emitter",particles));
        var position=new StackPanel{Spacing=6};
        position.Children.Add(Num("Horizontal offset",f.OffsetX,-64,64,v=>f.OffsetX=v));position.Children.Add(Num("Vertical offset",f.OffsetY,-64,64,v=>f.OffsetY=v));
        position.Children.Add(Num("Activate near Link",f.NearRadius,0,512,v=>f.NearRadius=v,"0 = always; otherwise radius in pixels"));
        content.Children.Add(Box("Placement & proximity",position));
        var sound=new StackPanel{Spacing=6};
        sound.Children.Add(FileRow(w,"sounds",".ogg|.mp3|.wav","Sound loop","(silent)","Looping ambience (.ogg, .mp3, .wav)","Repeats at this event; fades with distance and pans toward its position",f.LoopFile,v=>f.LoopFile=v));
        sound.Children.Add(Num("Audible radius",f.SoundRadius,16,512,v=>f.SoundRadius=v));sound.Children.Add(Num("Volume %",f.SoundVolume,0,100,v=>f.SoundVolume=v));
        content.Children.Add(Box("Positional ambience",sound));
        return content;
    }
    internal static readonly (string Name,string Help,Func<List<EventCommand>> Make)[] CommonRecipes = {
        ("Healing fountain","Restore health and magic, with a light flash.",()=>new(){new("flash"),new("hearts",null,160),new("magic",null,128),EventCommand.Say("You feel refreshed!")}),
        ("Save shrine","Ask the player to save using the game's menu.",()=>new(){EventCommand.Say("Your adventure can be saved here."),new("savemenu")}),
        ("Treasure reward","Give rupees, with editable amounts and message.",()=>new(){new("rupees",null,50),EventCommand.Say("You found 50 rupees!")}),
        ("Earthquake","A dramatic shake, pause and screen flash.",()=>new(){new("shake",null,60,1),new("flash"),EventCommand.Wait(20)}),
        ("Magic refill","Restore full magic without replacing the player's inventory.",()=>new(){new("magic",null,128),EventCommand.Say("Your magic is restored.")}),
        ("Timed challenge start","Start a 60-second on-screen timer.",()=>new(){new("timer",null,0,60),EventCommand.Say("You have one minute!")}),
        ("Timed challenge finish","Stop the timer, grant a reward and announce success.",()=>new(){new("timer",null,1,0),new("rupees",null,50),EventCommand.Say("Challenge complete!")}),
        ("Victory reward","Wait for enemies to be defeated, then reward Link.",()=>new(){new("waitenemies"),new("rupees",null,20),EventCommand.Say("Victory!")}),
    };
    private async Task<int> PickCommonRecipe(Window owner)
    {
        int choice=-1;
        var win=new EventWindow("Common event templates","Make a new editable common event from a recipe. Call it from any map event.",w=>{
            var list=new StackPanel{Spacing=7,Margin=new Thickness(12)};
            for(int i=0;i<CommonRecipes.Length;i++)
            {int k=i;var (name,help,_)=CommonRecipes[i];var b=EventWindow.Action(name,()=>{choice=k;w.CloseNow();},help);list.Children.Add(b);list.Children.Add(EventWindow.Note(help));}
            return new ScrollViewer{Content=list};
        }){Width=540,Height=650};
        await win.ShowDialog(owner);return choice;
    }
}
