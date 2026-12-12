using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The long lists of the event windows made easier (the plan's phase 6.C): beside a list of the game's sprites or items
/// a "Find..." button opens them in a window with a search and their pictures; beside a list of the game's sounds or
/// music a "Listen" button plays the one chosen (made by a sound chip of its own: the editor's game stays silent).
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>A list's box with "Find..." beside it: the values in a window, searched, with their pictures.</summary>
    private Control WithFind(EventWindow w, ComboBox box, List<(int Value, string Name)> values, Func<int, Task<IImage>> picture, string what)
    {
        var find = EventWindow.Action("Find...", async () =>
        {
            int now = box.SelectedIndex >= 0 && box.SelectedIndex < values.Count ? values[box.SelectedIndex].Value : int.MinValue;
            if (await FindChoice(w, values, picture, what, now) is int v && values.FindIndex(x => x.Value == v) is var i and >= 0) box.SelectedIndex = i;
        }, $"Look for a {what} by its name, with the pictures");
        var d = new DockPanel();
        DockPanel.SetDock(find, Dock.Right);
        find.Margin = new Thickness(6, 0, 0, 0);
        d.Children.Add(find);
        d.Children.Add(box);
        return d;
    }

    /// <summary>A window of values to choose from: a search by words, each with its picture; the one chosen (null: none).</summary>
    private async Task<int?> FindChoice(Window owner, List<(int Value, string Name)> values, Func<int, Task<IImage>> picture, string what, int now)
    {
        int? chosen = null;
        var search = new TextBox { Name = "ChoiceSearch", Watermark = $"Search a {what} by its name", FontSize = 13, Margin = new Thickness(0, 0, 0, 8) };
        var list = new ListBox { FontSize = 13.5 };
        EventWindow win = null;
        void Fill()
        {
            list.Items.Clear();
            string words = (search.Text ?? "").Trim();
            foreach (var (v, name) in values)
            {
                if (words.Length > 0 && !name.Contains(words, StringComparison.OrdinalIgnoreCase)) continue;
                var img = new Image { Width = 32, Height = 32, Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children =
                {
                    new Border { Width = 38, Height = 38, Background = new SolidColorBrush(Color.Parse("#150d12")), Child = img },
                    new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center },
                } };
                var item = new ListBoxItem { Content = row, Tag = v, Padding = new Thickness(6, 3) };
                list.Items.Add(item);
                if (v == now) list.SelectedItem = item;
                if (picture != null) _ = Show(img, v);
            }
        }
        async Task Show(Image img, int v) { try { img.Source = await picture(v); } catch { } }
        search.TextChanged += (_, _) => Fill();
        list.SelectionChanged += (_, _) => chosen = list.SelectedItem is ListBoxItem { Tag: int v } ? v : chosen;
        list.DoubleTapped += (_, _) => { if (chosen != null) win?.Accept(); };
        search.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Down) { list.Focus(); e.Handled = true; } };
        Fill();
        var body = new DockPanel { Margin = new Thickness(22, 0, 22, 0) };
        DockPanel.SetDock(search, Dock.Top);
        body.Children.Add(search);
        body.Children.Add(new Border { Classes = { "well" }, Child = list });
        win = new EventWindow($"Find a {what}", $"Type a part of its name; a double click (or OK) takes it", _ => body) { Width = 620, Height = 720 };
        win.Opened += (_, _) => search.Focus();
        if (TestFindWindow != null) TestFindWindow(win); else await win.ShowDialog(owner);
        return win.Ok ? chosen : null;
    }

    /// <summary>The self test's hand on a window choosing a tile on a map's picture.</summary>
    internal Action<PlacePickWindow> TestPlacePick;

    /// <summary>The self test's hand on a Find window.</summary>
    internal Action<EventWindow> TestFindWindow;

    private readonly Dictionary<int, IImage> _receiptPictures = new();

    /// <summary>An item as Link holds it up (the game's picture of it, in the sprites' colours); null when the game draws it otherwise.</summary>
    internal async Task<IImage> ReceiptPicture(int receipt)
    {
        if (_receiptPictures.TryGetValue(receipt, out var known)) return known;
        var px = await GameEngine.Run(() =>
        {
            try { var m = Game.Items.ReceiptIcon((ReceiptId)receipt); return m == null ? null : (m.Width, m.Height, m.GetPixels()); }
            catch { return ((int, int, uint[])?)null; }
        });
        IImage bmp = null;
        if (px is var (wd, ht, rgba) && wd > 0)
        {
            var pic = new Picture(wd, ht);
            for (int i = 0; i < rgba.Length; i++)
            {
                uint c = rgba[i];
                int s = i * 4;
                pic.Bgra[s] = (byte)(c >> 16); pic.Bgra[s + 1] = (byte)(c >> 8); pic.Bgra[s + 2] = (byte)c; pic.Bgra[s + 3] = (byte)(c >> 24);
            }
            bmp = Bitmaps.From(pic);
        }
        _receiptPictures[receipt] = bmp;
        return bmp;
    }

    /// <summary>A list of sounds or music with "Listen" (the one chosen played) and "Stop" beside it.</summary>
    private Control WithListen(ComboBox box, List<(int Value, string Name)> values, bool music)
    {
        var listen = EventWindow.Action("▶ Listen", async () =>
        {
            if (box.SelectedIndex < 0 || box.SelectedIndex >= values.Count) return;
            int v = values[box.SelectedIndex].Value;
            if (v <= 0 || music && v > 0xff) { SoundPreview.Stop(); return; }   // (a fade, a command: nothing to hear)
            SoundPreview.Play(await SoundPreview.Make(music, v, music ? 20 : 3));
        }, music ? "Hear the music chosen (20 seconds; the editor's game itself stays silent)" : "Hear the sound chosen");
        var stop = EventWindow.Action("■", SoundPreview.Stop, "Stop the sound");
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(6, 0, 0, 0), Children = { listen, stop } };
        var d = new DockPanel();
        DockPanel.SetDock(buttons, Dock.Right);
        d.Children.Add(buttons);
        d.Children.Add(box);
        return d;
    }
}
