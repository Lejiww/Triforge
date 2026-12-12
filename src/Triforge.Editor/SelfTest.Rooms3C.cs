using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--rooms3c</c> (the plan's phase 3.C): a room's shape without numbers - the 8 layouts as the game reads them
/// (kLayoutQuadrantFlags), chosen in pictures in the Map tab, the room's parts over the map, one step to undo - and
/// the templates (empty, corridors, a pit, columns) put by a click in a part: the part's pieces replaced, chests and
/// pots kept, one step to undo; each template drawn by the game in five dungeons' styles. Checked (OK / FAILED), pictures.
/// </summary>
internal static partial class SelfTest
{
    private static void Rooms3C(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"rooms3c {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var g = w.MapGrid;
        void Move(PixelPoint c) { g.TestMove(c, KeyModifiers.None); Settle(); }
        void Click(PixelPoint c) { g.TestMove(c, KeyModifiers.None); g.TestButton(MouseButton.Left, c, KeyModifiers.None); g.TestUp(c); Settle(); }
        string P(string name) => Path.Combine(folder, "rooms3c_" + name + ".png");
        // (what is seen: the Inspector's panel first, a window of its own that a test never shows, then the window's own)
        IEnumerable<T> Seen<T>() where T : Control => Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.InspectorPanel).OfType<T>().Concat(w.GetVisualDescendants().OfType<T>().Where(c => c.IsEffectivelyVisible));
        T Tip<T>(string start) where T : Control => Seen<T>().FirstOrDefault(c => ToolTip.GetTip(c) is string s && s.StartsWith(start));
        void Press(Button b) { b?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        var ro = w.RoomModel;
        var shapeOf = () => ro.Get(w.OpenId);
        void OpenRoom(int id)
        {
            var node = Find(w.Maps, MapKind.Room, id);
            w.Select(node); Pump(w.Open(node)); Settle();
            for (int i = 0; i < 600 && (w.RoomItems.Count == 0 || w.RoomPieces.Count == 0); i++) Pump(Task.Delay(10));
            w.SetTool(PaintTool.Select); w.FitMap(); Settle();
        }

        // ---------------------------------------------------------------- the layouts as the game reads them
        int wrong = 0;
        for (int l = 0; l < 8; l++)
            for (int q = 0; q < 4; q++)
            {
                int qx = q & 1, qy = q >> 1;
                int f = Triforge.ZeldaGame.Dungeon.kLayoutQuadrantFlags[l * 4 + (qy != 0 ? 2 : 0) + (qx != 0 ? 1 : 0)];
                bool wide = (f & (qx != 0 ? 2 : 1)) == 0, tall = (f & (qy != 0 ? 8 : 4)) == 0;
                var part = RoomTemplates.Parts[l][RoomTemplates.PartAt(l, qx * 32 + 1, qy * 32 + 1)];
                if ((part.W == 2) != wide || (part.H == 2) != tall) wrong++;
            }
        Check("the 8 shapes' parts are the ones the game's camera keeps to", wrong == 0, $"{wrong} quarters wrong");
        Check("the game's rooms use the 8 shapes only (the layout byte's low bits 0)", Enumerable.Range(0, ro.Count).All(r => (ro.Get(r).LayoutByte & ~0x1c) == 0));

        // ---------------------------------------------------------------- the shape in pictures
        OpenRoom(0xc9);
        w.ShowTab(SideTab.Map); Settle();
        int before = w.TestLayout;
        var shapeButtons = RoomTemplates.LayoutNames.Select(s => Tip<Button>(s)).Where(b => b != null).ToList();
        Check("the Map tab shows the 8 shapes in pictures", shapeButtons.Count == 8, $"{shapeButtons.Count}");
        Check("the room's parts drawn over the map", w.GuidesShown == RoomTemplates.Parts[before].Length, $"{w.GuidesShown} parts, layout {before}");
        Snap(w, P("shapes"));
        var undo0 = w.UndoLabel(true);
        var shape0 = shapeOf().Clone();
        Press(Tip<Button>(RoomTemplates.LayoutNames[0]));
        Settle();
        Check("a click on \"Four small rooms\": the room's shape", w.TestLayout == 0 && (shapeOf().LayoutByte & 3) == (shape0.LayoutByte & 3), $"layout {w.TestLayout}");
        Check("its parts over the map: four", w.GuidesShown == 4);
        Check("one step to undo, named", w.UndoLabel(true) != undo0 && w.UndoLabel(true).Contains("shape"), w.UndoLabel(true));
        Snap(w, P("four_rooms"));
        Press(Tip<Button>(RoomTemplates.LayoutNames[1])); Settle();
        Check("then \"Two halves, side by side\"", w.TestLayout == 1 && w.GuidesShown == 2);
        w.UndoStep(true); Settle();
        w.UndoStep(true); Settle();
        Check("undone twice: the room as it was", shapeOf().SameAs(shape0) && w.TestLayout == before);

        // ---------------------------------------------------------------- the templates
        var tplButtons = RoomTemplates.Templates.Select(t => Tip<Button>(t.Name + ":")).Where(b => b != null).ToList();
        Check("the Map tab shows the 5 templates", tplButtons.Count == 5, $"{tplButtons.Count}");
        // the shape "two halves, side by side", then a corridor in the left half
        Press(Tip<Button>(RoomTemplates.LayoutNames[1])); Settle();
        Press(Tip<Button>("Corridor (up-down):"));
        Check("a template chosen: the pencil, the parts lit", w.TemplateBrushOn && w.Tool == PaintTool.Pencil && w.GuidesShown == 2);
        Move(new PixelPoint(10, 30));
        Check("the part under the mouse said", w.StateText.Contains("→ the left half"), w.StateText);
        Snap(w, P("template_hover"));
        var undo1 = w.UndoLabel(true);
        var left = RoomTemplates.Tiles(RoomTemplates.Parts[1][0]);
        int outside = shapeOf().Objects.Sum(l => l.Count(o => !RoomTemplates.In(o, left)));
        Click(new PixelPoint(10, 30));
        var s1 = shapeOf();
        var made = RoomTemplates.Build(RoomTemplates.Template.CorridorDown, left);
        bool inPlace = s1.Objects[0].Take(made.Count).SequenceEqual(made);
        int otherIn = s1.Objects.Sum(l => l.Count(o => RoomTemplates.In(o, left) && !RoomTemplates.Kept(o))) - made.Count(o => RoomTemplates.In(o, left));
        Check("put by a click: the corridor's pieces, the half's own pieces gone", inPlace && otherIn == 0, $"{made.Count} pieces, {otherIn} others left");
        Check("the other half untouched", s1.Objects.Sum(l => l.Count(o => !RoomTemplates.In(o, left))) - made.Count(o => !RoomTemplates.In(o, left)) == outside);
        Check("one step to undo, named; the arrow back", w.UndoLabel(true) != undo1 && w.UndoLabel(true).Contains("corridor") && !w.TemplateBrushOn && w.Tool == PaintTool.Select, w.UndoLabel(true));
        Snap(w, P("corridor"));
        w.UndoStep(true); Settle();
        w.UndoStep(true); Settle();
        Check("undone: the room as it was", shapeOf().SameAs(shape0));
        // Esc lets a template go
        Press(Tip<Button>("Pit in the middle:"));
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        Check("Esc: no template any more", !w.TemplateBrushOn);

        // ---------------------------------------------------------------- chests and pots kept
        OpenRoom(0xa9);
        w.ShowTab(SideTab.Map); Settle();
        var sh = shapeOf();
        var big = Enumerable.Range(0, 3).SelectMany(l => sh.Objects[l].Select(o => (l, o))).FirstOrDefault(x => RoomObjectBytes.IsBigChest(x.o));
        int lay = w.TestLayout;
        var bigPart = RoomTemplates.Tiles(RoomTemplates.Parts[lay][RoomTemplates.PartAt(lay, big.o.X, big.o.Y)]);
        var chests0 = w.RoomEventsModel.ChestsOf(w.OpenId).ToList();
        int kept0 = sh.Objects.Sum(l => l.Count(o => RoomTemplates.In(o, bigPart) && RoomTemplates.Kept(o)));
        Press(Tip<Button>("Empty room:"));
        Click(new PixelPoint(big.o.X, big.o.Y));
        var sh2 = shapeOf();
        int kept1 = sh2.Objects.Sum(l => l.Count(o => RoomTemplates.In(o, bigPart) && RoomTemplates.Kept(o)));
        int rest = sh2.Objects.Sum(l => l.Count(o => RoomTemplates.In(o, bigPart) && !RoomTemplates.Kept(o)));
        Check("\"Empty room\" over the big chest: the chests and pots kept, the rest gone", kept1 == kept0 && kept0 > 0 && rest == 0, $"{kept0} -> {kept1} kept, {rest} others");
        Check("the chests' contents kept", w.RoomEventsModel.ChestsOf(w.OpenId).SequenceEqual(chests0));
        Snap(w, P("emptied"));
        w.UndoStep(true); Settle();
        Check("undone: the room as it was", shapeOf().SameAs(sh));

        // ---------------------------------------------------------------- every template, every shape, five styles
        int drawn = 0, empty = 0;
        foreach (int room in new[] { 0xc9, 0x12, 0x0e, 0x04, 0x49 })
            foreach (int l in new[] { 0, 1, 4, 7 })
            {
                var s = ro.Get(room).Clone();
                for (int k = 0; k < 3; k++) { s.Objects[k].Clear(); s.Doors[k].Clear(); }
                s.LayoutByte = (byte)(l << 2);
                var parts = RoomTemplates.Parts[l];
                for (int i = 0; i < parts.Length; i++)
                    s.Objects[0].AddRange(RoomTemplates.Build((RoomTemplates.Template)((i + l) % 5), RoomTemplates.Tiles(parts[i])));
                var pic = Pump2(GameEngine.Room(room, null, s));
                if (pic?.Picture == null) { empty++; continue; }
                drawn++;
                SavePng(Bitmaps.From(pic.Picture), Path.Combine(folder, $"rooms3c_tpl_{room:X3}_shape{l}.png"));
            }
        Check("the templates drawn by the game in 5 styles and 4 shapes", drawn == 20 && empty == 0, $"{drawn} drawn");

        Log($"rooms3c: {ok} OK, {failed} FAILED of {n}");
    }
}
