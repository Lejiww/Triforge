using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private async Task<string> TryInventoryItem(int id, Func<bool> keepTrial, Action<string> editCopy)
    {
        if (_testMaking) return "A playtest is being prepared. Try again in a moment.";
        var start = _project.Start;
        bool open = _open != null && _openPicture != null;
        PixelPoint? at = null;
        if (open && start != null && (start.Room is int room ? _open.Kind == MapKind.Room && _open.Id == room : _open.Kind == MapKind.Field && _open.Id == start.Map))
            at = new PixelPoint(start.X, start.Y);
        if (!open && StartProblem() is { } why) return why;
        return await RunTest(at, !open, continueTest: keepTrial, tryItem: id, editCopy: editCopy) ? null : _state.Text;
    }

    private async Task<uint[]> PickItemArtwork(Window owner)
    {
        var choices = ItemChoices.Select(r => (-r.Item - 1, $"{r.Name} · Game item"))
            .Concat(_sprites.All.Concat(_sprites.Variants).Where(s => s.Kind is ActorKind.Enemy or ActorKind.Boss or ActorKind.Npc
                or ActorKind.Hazard or ActorKind.Pickup or ActorKind.Prop)
                .Select(s => (s.Variant > 0 ? VariantBrush + s.Variant : s.Id, $"{s.Name} · Sprite")))
            .ToList();
        var rendered = new Dictionary<int, Task<IImage>>();
        Task<IImage> Picture(int value)
        {
            if (!rendered.TryGetValue(value, out var task)) rendered[value] = task = Load(value);
            return task;
        }
        async Task<IImage> Load(int value)
        {
            if (value < 0)
            {
                int receipt = -value - 1;
                if (_sprites.More.ItemPictures.TryGetValue(receipt, out var file) && File.Exists(file))
                    try { return new Bitmap(file); } catch (Exception) { }
                return await ReceiptPicture(receipt);
            }
            var (type, variant) = SpriteOfBrush(value);
            return await SpritePreview(type, variant);
        }
        // Database edits can change sprite art before the map previews are refreshed.
        InvalidateSpritePreviews();
        int? chosen = await FindChoice(owner, choices, Picture, "sprite", int.MinValue,
            "Search game items and project sprites. The selected picture is fitted to a 16 × 16 frame.", "Use sprite");
        if (chosen == null) return null;
        if (await Picture(chosen.Value) is not Bitmap art)
        {
            await Dialogs.Ask(owner, "Sprite unavailable", "The game did not provide a picture for this entry. Choose another sprite or import a PNG.", "OK");
            return null;
        }
        using var image = new MemoryStream();
        art.Save(image, new PngBitmapEncoderOptions());
        image.Position = 0;
        var (pixels, width, height) = Png.Read(image);
        return DatabaseWindow.FitItemIcon(pixels, width, height);
    }

    internal Action<EventWindow> TestInventoryCommandsWindow;

    private async Task<bool> EditItemCommands(DatabaseWindow owner, GameSprites.OwnItem item, CommonEvent draft)
    {
        var switches = _book.Switches.ToList();
        var variables = _book.Variables.ToList();
        string instructions = draft.Id > 0
            ? "These commands run when Link uses this item and wherever this common event is called."
            : "These commands run in order when Link uses this item. Choose Use commands to assign them to the item.";
        Action<string> DraftForTest()
        {
            var commands = draft.Commands.Select(c => c.Copy()).ToList();
            string name = draft.Name;
            return assets =>
            {
                var book = EventBook.Beside(assets);
                var ev = draft.Id > 0 ? book.Common.FirstOrDefault(c => c.Id == draft.Id) : null;
                if (ev == null) { ev = new CommonEvent { Id = book.NewCommonId() }; book.Common.Add(ev); }
                ev.Name = name;
                ev.Commands = commands;
                book.WriteBeside(assets);
                DatabaseWindow.EditTrialItem(assets, item.Id, saved => { saved.Does = "common"; saved.Common = ev.Id; });
            };
        }
        var w = new EventWindow($"{item.Name} · use commands", instructions, win => owner.WithItemTrial(win, item, new Border
        {
            Margin = new Thickness(18, 0, 18, 0),
            Child = Box("Commands", CommandList(win, draft.Commands, null), fill: true),
        }, DraftForTest)) { Width = 810, Height = 650, AcceptLabel = "Use commands" };
        w.OkCheck = WarnOnce(() => Problems(draft.Commands, "Use commands", EventTrigger.Call));
        if (TestInventoryCommandsWindow != null) TestInventoryCommandsWindow(w); else await w.ShowDialog(owner);
        if (!w.Ok)
        {
            _book.Switches.Clear(); _book.Switches.AddRange(switches);
            _book.Variables.Clear(); _book.Variables.AddRange(variables);
        }
        return w.Ok;
    }
}
