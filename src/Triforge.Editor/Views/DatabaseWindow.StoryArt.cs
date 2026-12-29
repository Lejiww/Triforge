using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    // The type's default capture is the Priest. Capture the other placements
    // explicitly and keep the original game ID for events, dialogue and AI.
    private bool StoryPair => _spr is { Id: (int)SpriteId.UncleAndPriest, Variant: 0 };
    private bool _uncle;
    private List<FramePicture> _house, _sanctuary;
    private string StoryName => _uncle ? "Uncle" : "Priest";

    private static List<FramePicture> StoryFrames(bool uncle)
    {
        var frames = new List<FramePicture>();
        var flags = sram_progress_flags;
        var role = sprite_E[0];
        var hidden = sprite_A[0];
        try
        {
            sram_progress_flags = 0;
            sprite_E[0] = sprite_A[0] = 0;
            var pictures = Game.Sprites[SpriteId.UncleAndPriest].Pictures;
            // Two steps per facing, then the Priest's last pose. Only
            // block 4 belongs to the actor. Omit the shadow and Link's gear.
            for (int i = 0; i < (uncle ? 8 : 9); i++)
            {
                int room = uncle ? (i < 6 ? 0x104 : 0x55) : 0x12;
                var f = pictures.InRoom(room).Frame(i % 2, i / 2);
                if (f == null || f.BlockSheets.Length <= 4 || f.BlockSheets[4] != (uncle ? 81 : 71)) continue;
                var pieces = f.Pieces.Where(p => p.Char >> 6 == 4).Distinct().ToArray();
                if (pieces.Length == 0) continue;
                int x = pieces.Min(p => p.X), y = pieces.Min(p => p.Y);
                int w = pieces.Max(p => p.X + p.Size) - x, h = pieces.Max(p => p.Y + p.Size) - y;
                var body = pieces.Select(p => p with { X = p.X - x, Y = p.Y - y }).ToArray();
                if (frames.Any(old => old.Pieces.SequenceEqual(body))) continue;
                var sheets = Enumerable.Repeat(-1, 8).ToArray();
                sheets[4] = f.BlockSheets[4];
                frames.Add(new FramePicture {
                    Graphics = i % 2, Direction = i / 2, Width = w, Height = h,
                    OriginX = f.OriginX - x, OriginY = f.OriginY - y, Pixels = new uint[w * h],
                    Pieces = body, Colours = f.Colours, BlockSheets = sheets, BlockHigh = f.BlockHigh
                });
            }
            return frames;
        }
        finally
        {
            sram_progress_flags = flags;
            sprite_E[0] = role;
            sprite_A[0] = hidden;
        }
    }

    private Control StoryPicker()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        void Add(bool uncle, List<FramePicture> list)
        {
            string label = uncle ? "Uncle" : "Priest";
            var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (list.FirstOrDefault() is {} f)
            {
                var icon = new PixelCanvas { Zoom = 1, ShowGrid = false, IsHitTestVisible = false };
                icon.ShowColours(f.Draw(SheetNow), f.Width, f.Height);
                content.Children.Add(icon);
            }
            content.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            var button = new ToggleButton { Name = "Art" + label, Content = content, IsChecked = _uncle == uncle, IsEnabled = list.Count > 0 };
            Avalonia.Automation.AutomationProperties.SetName(button, label);
            button.Click += (_, _) => {
                _uncle = uncle;
                _frames = list;
                _frame = list.FirstOrDefault();
                _detailTab = "Look";
                BuildDetail();
            };
            row.Children.Add(button);
        }
        Add(true, _house);
        Add(false, _sanctuary);
        return row;
    }
}
