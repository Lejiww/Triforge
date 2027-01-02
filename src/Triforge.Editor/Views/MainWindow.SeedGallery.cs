using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ContinentWindow
    {
        internal readonly Button CompareSeeds=new(){Content="Compare seeds",Margin=new Thickness(4,0)};
        internal Window Gallery;
        internal readonly List<Button> Candidates=[];
        private readonly List<int> _recent=[];
        private readonly HashSet<int> _stars=[];
        private void Remember(int seed)
        {
            _recent.Remove(seed);_recent.Insert(0,seed);
            if(_recent.Count>12)_recent.RemoveAt(12);
        }
        private async Task CompareLand(ShapeWindow maker)
        {
            if(Gallery!=null || Busy || !Generate.IsEnabled)return;
            var starFile=Path.Combine(PlayerFiles,"LauncherData","world-favorites.txt");
            if(!SelfTesting && File.Exists(starFile))
            {
                try
                {
                    foreach(var line in File.ReadLines(starFile).Take(500))
                        if(int.TryParse(line,out int seed) && seed is >=1 and <=999999)_stars.Add(seed);
                }
                catch(IOException){ }
                catch(UnauthorizedAccessException){ }
            }
            var window=Gallery=new Window{Title="Compare landscapes",Width=920,Height=710,MinWidth=620,MinHeight=480,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
            var cards=new Grid{ColumnDefinitions=new("*,*"),RowDefinitions=new("*,*"),ColumnSpacing=10,RowSpacing=10,Margin=new Thickness(12)};
            var bitmaps=new List<WriteableBitmap>();
            int chosen=0;
            var recent=new ComboBox{Width=185,PlaceholderText="Recent seeds"};
            var favorites=new ComboBox{Width=185,PlaceholderText="Favorite seeds"};
            void Stars()=>favorites.ItemsSource=_stars.ToArray();
            Stars();recent.ItemsSource=_recent.ToArray();
            var roll=SmallButton("Four more");var close=SmallButton("Cancel");close.IsCancel=true;
            close.Click+=(_,_)=>window.Close();
            var bar=new WrapPanel{ItemSpacing=8,Margin=new Thickness(12),Children={recent,favorites,roll,close}};
            var note=FinePrint("Choose a Light World layout. Your settings stay. What you drew and the optional places are added afterwards.");
            note.Margin=new Thickness(12,0,12,10);
            window.Content=new DockPanel{Children={Docked(bar,Dock.Top),Docked(note,Dock.Bottom),cards}};
            void Fill(int first)
            {
                cards.Children.Clear();Candidates.Clear();
                foreach(var b in bitmaps)b.Dispose();
                bitmaps.Clear();
                var used=new HashSet<int>();
                for(int i=0;i<4;i++)
                {
                    int value=i==0?first:Random.Shared.Next(1,1000000);
                    while(!used.Add(value))value=Random.Shared.Next(1,1000000);
                    var panel=new DockPanel{Margin=new Thickness(8)};
                    Grid.SetColumn(panel,i%2);Grid.SetRow(panel,i/2);cards.Children.Add(panel);
                    try
                    {
                        var plan=maker.PlanContinent(Across.SelectedIndex+2,Down.SelectedIndex+2,value,(int)_sea.Value,(int)_extra.Value,
                            scale:Extent.SelectedIndex,passes:false,landscape:ReadLandscape());
                        var bmp=Bitmaps.From(plan.Overview());bitmaps.Add(bmp);
                        var choose=SmallButton($"Use seed {value:D6}");Candidates.Add(choose);
                        choose.Click+=(_,_)=>{chosen=value;window.Close();};
                        var star=new ToggleButton{Content="Favorite",IsChecked=_stars.Contains(value)};
                        star.Click+=(_,_)=>{
                            if(!_stars.Add(value))_stars.Remove(value);
                            Stars();
                            if(SelfTesting)return;
                            try
                            {
                                Directory.CreateDirectory(Path.GetDirectoryName(starFile));
                                File.WriteAllLines(starFile,_stars.Select(s=>s.ToString()));
                            }
                            catch(Exception e) when(e is IOException or UnauthorizedAccessException){note.Text=e.Message;}
                        };
                        panel.Children.Add(Docked(new DockPanel{Margin=new Thickness(2,8),Children={Docked(star,Dock.Right),choose}},Dock.Bottom));
                        panel.Children.Add(new Image{Source=bmp,Stretch=Stretch.Uniform});
                    }
                    catch(InvalidOperationException e){panel.Children.Add(FinePrint(e.Message));}
                }
            }
            recent.SelectionChanged+=(_,_)=>{if(recent.SelectedItem is int n)Fill(n);};
            favorites.SelectionChanged+=(_,_)=>{if(favorites.SelectedItem is int n)Fill(n);};
            roll.Click+=(_,_)=>Fill(Random.Shared.Next(1,1000000));
            try
            {
                Fill((int)Seed.Value.Value);
                await window.ShowDialog(this);
                if(chosen!=0)Seed.Value=chosen;
            }
            finally
            {
                Gallery=null;Candidates.Clear();
                foreach(var b in bitmaps)b.Dispose();
            }
        }
    }
}
