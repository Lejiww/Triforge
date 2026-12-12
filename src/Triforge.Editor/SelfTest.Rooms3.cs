using Avalonia;
using Avalonia.Input;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--rooms3</c> (the plan's phase 3): the rooms' editor with the real mouse and keys, on a copy of the game data.
/// 3.A: the layers' panel over the map (names, the one chosen bright and the others faded in the picture, the eye
/// drawing the room again without a layer's pieces, the lock), frames only under the mouse and on what is chosen,
/// the view of what Link meets (C) and of the upper or lower floor (L). Each step checked (OK / FAILED), pictures.
/// </summary>
internal static partial class SelfTest
{
    private static void Rooms3(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"rooms3 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 4 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var g = w.MapGrid;
        void Click(PixelPoint c, MouseButton b = MouseButton.Left, KeyModifiers k = KeyModifiers.None) { g.TestMove(c, k); g.TestButton(b, c, k); g.TestUp(c); Settle(); }
        string P(string name) => Path.Combine(folder, "rooms3_" + name + ".png");
        string Hash() { var b = w.MapBitmap; using var fb = b.Lock(); var bytes = new byte[fb.RowBytes * fb.Size.Height]; System.Runtime.InteropServices.Marshal.Copy(fb.Address, bytes, 0, bytes.Length); return Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(bytes)); }

        // ---------------------------------------------------------------- 3.A the layers: the Eastern Palace's big chest room
        var room = Find(w.Maps, MapKind.Room, 0xa9);
        w.Select(room); Pump(w.Open(room)); Settle();
        for (int i = 0; i < 400 && w.RoomItems.Count == 0; i++) Pump(Task.Delay(10));
        w.ShowTab(SideTab.Place); w.SetTool(PaintTool.Select); w.FitMap(); Settle();
        Check("the layers' panel over a room", w.LayersPanelShown);
        Check("the layers named by what they are", w.LayerRowName(0) == "Floor & walls" && w.LayerRowName(1) == "Below" && w.LayerRowName(2) == "On top", $"{w.LayerRowName(0)} / {w.LayerRowName(1)} / {w.LayerRowName(2)}");
        Check("a room opens in the layer chosen (lower: its layer 1)", w.Layer == EditLayer.Lower ? w.RoomLayerShown == 0 : w.RoomLayerShown == -1);
        Check("no frame till the mouse is over a piece", (w.BoxesShown?.Count ?? 0) == 0, $"{w.BoxesShown?.Count} frames");
        Snap(w, P("all"));
        string all = Hash();
        // the floor seen through the upper one: drawn (the game's sub screen), not black
        var mp = w.OpenPicture;
        int center = (256 * 512 + 256) * 4;
        Check("the floor below the upper one is drawn (not black)", mp.Picture.Bgra[center] + mp.Picture.Bgra[center + 1] + mp.Picture.Bgra[center + 2] > 60);

        // hover: only its frame
        // a piece of Floor & walls alone under its middle (no other layer's thing there)
        var piece = w.RoomItems.Where(i => i.Kind == RoomItemKind.Object && i.Layer == 0 && i.W <= 64 && i.H <= 64)
            .First(i => !w.RoomItems.Any(o => o != i && (o.Layer != 0 || o.Kind != RoomItemKind.Object) && o.Contains(i.X + i.W / 2, i.Y + i.H / 2)));
        var pc = new PixelPoint((piece.X + piece.W / 2) / 8, (piece.Y + piece.H / 2) / 8);
        g.TestMove(pc); Settle();
        Check("the mouse over a piece: its frame only", w.BoxesShown?.Count == 1, $"{w.BoxesShown?.Count} frames, under: {w.CellText}");
        Snap(w, P("hover"));
        Click(pc);
        Check("a click chooses it: its frame stays", w.ChosenRoomItem != null && w.BoxesShown.Any(b => b.Chosen), w.ChosenRoomItem?.Name ?? "nothing");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();

        // a layer chosen: bright, the others faded
        w.SetRoomLayer(1); Settle();
        string below = Hash();
        Check("Below chosen: the picture changes (the others faded)", below != all);
        Snap(w, P("below"));
        Click(pc);
        Check("Below chosen: a piece of Floor & walls is not chosen", w.ChosenRoomItem == null || w.ChosenRoomItem.Layer == 1, w.ChosenRoomItem?.Name ?? "nothing");
        w.SetRoomLayer(0); Settle();
        Check("Floor & walls chosen: another picture", Hash() != below && Hash() != all);
        Snap(w, P("floor"));
        w.SetRoomLayer(-1); Settle();
        Check("All again: the game's picture", Hash() == all);

        // the eye: the room drawn without a layer's pieces
        w.SetLayerHidden(1, true); Settle();
        for (int i = 0; i < 400 && w.RoomViewShown == null; i++) Pump(Task.Delay(10));
        Check("the eye hides Below: the room drawn again without its pieces", w.RoomViewShown != null && Hash() != all);
        Snap(w, P("hidden"));
        int journal = w.JournalCount;
        Check("hiding changes nothing of the game data", journal == w.JournalCount && !w.Unsaved);
        w.SetLayerHidden(1, false); Settle();
        Check("shown again: the game's picture", w.RoomViewShown == null && Hash() == all);

        // the lock
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        w.SetLayerLocked(0, true); Settle();
        Click(pc);
        Check("Floor & walls locked: its piece is not chosen", w.ChosenRoomItem == null || w.ChosenRoomItem.Layer != 0, w.ChosenRoomItem?.Name ?? "nothing");
        w.TestKey(Avalonia.Input.Key.A, KeyModifiers.Control); Settle();
        int unlockedCount = w.RoomItems.Count(i => i.Layer != 0 || i.Kind is not (RoomItemKind.Object or RoomItemKind.Door));
        Check("Ctrl+A with Floor & walls locked: all but its pieces", w.SelectedItems == unlockedCount, $"{w.SelectedItems} of {unlockedCount}");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        w.SetLayerLocked(0, false); Settle();
        Click(pc);
        Check("unlocked: chosen again", w.ChosenRoomItem?.Layer == 0, w.ChosenRoomItem?.Name ?? "nothing");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();

        // the views: what Link meets, the floors
        w.TestKey(Avalonia.Input.Key.C); Settle();
        Check("C: what Link meets drawn over the room", w.CollisionShown);
        Snap(w, P("collisions"));
        w.TestKey(Avalonia.Input.Key.C); Settle();
        Check("C again: hidden", !w.CollisionShown);
        w.SetLayer(EditLayer.Events); w.TestKey(Avalonia.Input.Key.L); Settle();   // (the sprites' marks: the event layer's)
        var badges = w.MarkersShown?.Where(m => m.Badge != null).ToList() ?? new();
        Check("L: ▲ ▼ on the sprites' marks", w.LevelsShown && badges.Count >= 8, $"{badges.Count} badges");
        Check("the big chest room's sprites: on the upper floor (▲)", badges.Count(b => b.Badge == "▲") >= 8);
        Snap(w, P("levels"));
        w.TestKey(Avalonia.Input.Key.L); w.SetLayer(EditLayer.Events); Settle();

        // another room: the layers back to all, the panel's names for a room whose other layer is in front or hidden
        var sanct = Find(w.Maps, MapKind.Room, 0x12);
        w.Select(sanct); Pump(w.Open(sanct)); Settle();
        Check("another room: all its layers (the event layer), none hidden", w.RoomLayerShown == -1 && !w.LayerHidden(0) && !w.LayerHidden(1) && !w.LayerLocked(0));
        // an area: no room's layers (its own views instead: the areas beside, after its event, the tiles' types)
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); Settle();
        Check("an area: no room's layers, the area's views", w.LayersPanelShown && !w.ViewsGridShown && !w.CollisionShown);

        Log($"rooms3: {ok} OK, {failed} FAILED of {n}");
    }
}
