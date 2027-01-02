using System.Text.Json;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private Control PuzzleInspector(MapNode room, RoomShape shape, DoorGroup g)
    {
        var panel = new StackPanel { Spacing = 6 };
        var live = new TextBlock { Name = "PuzzleReading", Foreground = Ui.Muted,
            TextWrapping = TextWrapping.Wrap, FontSize = 13 };
        var start = new Button { Name = "TestGroup", Content = "Test this room" };
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Ui.Gold, IsVisible = false };
        var stop = new Button { Name = "StopGroupTest", Content = "Stop test" };
        panel.Children.Add(start);
        panel.Children.Add(stop);
        panel.Children.Add(message);
        panel.Children.Add(live);
        void Show(string text, IBrush brush)
        {
            if (text != live.Text) live.Text = text;
            live.Foreground = brush;
        }
        void Read()
        {
            stop.IsVisible = _testGame is { HasExited: false };
            start.IsVisible = !stop.IsVisible;
            if (!stop.IsVisible)
            {
                Show("Run a temporary copy to watch each input and the door here. Your saves stay separate.", Ui.Muted);
                return;
            }
            try
            {
                string path = Path.Combine(TestRoot, "profile", PuzzleMonitor.FileName);
                if (!File.Exists(path)) { Show("Waiting for the test room…", Ui.Gold); return; }
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var state = JsonSerializer.Deserialize<PuzzleMonitor>(stream);
                if (state == null) return;
                if (state.Room != room.Id && state.Loaded != room.Id)
                {
                    Show($"Enter room {room.Id:X3} in the test to follow this group.", Ui.Muted);
                    return;
                }
                var current = state.Groups.FirstOrDefault(x => x.Id == g.PuzzleId);
                if (current == null)
                {
                    Show("Group unavailable. Check the door and restart after edits.\n" + state.Last, Ui.Bad);
                    return;
                }
                Show(DescribePuzzle(current, state.Last), current.Solved ? Ui.Ok : Ui.Cream);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            { Show("Waiting for the next update…", Ui.Muted); }
        }
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        timer.Tick += (_, _) => Read();
        panel.AttachedToVisualTree += (_, _) => { Read(); timer.Start(); };
        panel.DetachedFromVisualTree += (_, _) => timer.Stop();
        stop.Click += (_, _) => { StopTest(); Read(); };
        start.Click += async (_, _) =>
        {
            if (_testMaking) return;
            start.IsEnabled = false;
            message.IsVisible = false;
            try
            {
                var mp = await GameEngine.Room(room.Id, _props.Header(room.Id), shape);
                if (!panel.IsAttachedToVisualTree()) return;
                if (mp?.Attributes is not { Length: >= 4096 } attrs)
                    throw new InvalidOperationException("Open the room and pick a start tile with Play from here.");
                int x = (g.Inputs[0] & 63) / 2, y = (g.Inputs[0] >> 6 & 63) / 2;
                // Start beside an input, clear of walls, hazards and the input itself.
                var cells = from j in Enumerable.Range(2,28) from i in Enumerable.Range(2,28)
                    let offset = 128*j + i*2
                    where new[]{0,1,64,65}.All(d=>attrs[offset+d]==0)
                    let distance = Math.Abs(x-i)+Math.Abs(y-j)
                    where distance>0 orderby distance select (i,j);
                if (!cells.Any()) throw new InvalidOperationException("Choose a safe floor tile on the map with Play from here.");
                var cell=cells.First();
                if (!await RunTest(new Avalonia.PixelPoint(cell.i,cell.j), false, room))
                    throw new InvalidOperationException(_state.Text);
            }
            catch(Exception e) { message.Text = e.Message; message.IsVisible = true; }
            finally { start.IsEnabled = true; Read(); }
        };
        return panel;
    }

    internal static string DescribePuzzle(PuzzleMonitor.Group p, string trace) =>
        $"{(p.Solved ? "Solved" : "Waiting")}  ·  {p.Active}/{p.Required} active\n{p.Door}\n" +
        string.Join("\n", p.Inputs) + (string.IsNullOrWhiteSpace(trace) ? "" : "\nLast action · " + trace);
}
