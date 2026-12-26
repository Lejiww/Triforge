using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Engine.Settings;
using Triforge.Presentation.Input;
using Triforge.Presentation.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The pieces of the game's HUD put where the player wants them (the options' Video tab, Move the HUD), over the game as it
/// is played. With a controller or the keyboard: the directions choose a piece, confirm picks it up, the directions carry it
/// (faster while held), confirm puts it down. With the mouse or a finger: dragged. Kept at once (<see cref="HudPlaces"/>).
/// </summary>
internal sealed class HudLayoutScreen : UiScreen
{
    private string _chosen = "Life";
    private bool _carried, _dragged, _deleteHeld;
    private string _before;                 // the places as the piece was picked up
    private Vector2 _at, _grab;             // where the carried piece is, not rounded; where in it the mouse holds it
    private double _heldFor, _age;
    private Rectangle _done, _reset, _panel;

    public HudLayoutScreen()
    {
        HudView.Editing = true;
        TouchPad.Editing = TouchPad.Exists && TouchPad.ShownInGame;   // (what the thumbs cover is seen)
        HudPlaces.Redraw();
    }

    internal override bool TouchSized => true;
    internal override bool TakesDrag => true;
    internal override bool Alone => true;

    public override void OnClose()
    {
        HudView.Editing = false;
        TouchPad.Editing = false;
        HudPlaces.Redraw();
        GameSettings.Save();
    }

    public override void Update(UiInput input)
    {
        double seconds = Math.Clamp(Age - _age, 0, 0.1);
        _age = Age;
        var pieces = HudPlaces.Pieces();
        if (pieces.Count == 0)
        {
            Close();
            return;
        }
        int i = Math.Max(0, pieces.FindIndex(p => p.Piece.Id == _chosen));
        bool delete = input.Keyboard.IsKeyDown(Keys.Delete), deleted = delete && !_deleteHeld;
        _deleteHeld = delete;

        if (_dragged)
        {
            if (input.MouseDown)
                Put(pieces[i], HudPlaces.InGame(input.Mouse) - _grab);
            else
                _dragged = false;
            return;
        }
        if (_carried)
        {
            Carry(input, pieces[i], seconds);
            return;
        }

        if (input.Click)
        {
            if (_done.Contains(input.Mouse)) { Close(); return; }
            if (_reset.Contains(input.Mouse)) { PutBack(null); return; }
        }
        // the smallest piece under the mouse or the finger
        int under = !input.MouseMoved && !input.Click || _panel.Contains(input.Mouse) ? -1
            : Enumerable.Range(0, pieces.Count).Where(k => Around(pieces[k].Box, 0).Contains(input.Mouse))
                .OrderBy(k => pieces[k].Box.Width * pieces[k].Box.Height).DefaultIfEmpty(-1).First();
        if (under >= 0)
            _chosen = pieces[i = under].Piece.Id;
        if (input.Click && under >= 0)
        {
            _dragged = true;
            _grab = HudPlaces.InGame(input.Mouse) - pieces[i].Box.Location.ToVector2();
            return;
        }

        if (input.Back) { Close(); return; }
        if (input.PrevTab || input.NextTab)
            i = (i + (input.NextTab ? 1 : pieces.Count - 1)) % pieces.Count;
        var way = new Point((input.Right ? 1 : 0) - (input.Left ? 1 : 0), (input.Down ? 1 : 0) - (input.Up ? 1 : 0));
        if (way != Point.Zero)
            i = Toward(pieces, i, way);
        _chosen = pieces[i].Piece.Id;
        if (input.PageUp || deleted)
            PutBack(pieces[i].Piece);
        else if (input.PageDown)
            PutBack(null);
        else if (input.Confirm)
        {
            _carried = true;
            _heldFor = 0;
            _before = HudPlaces.Layout;
            _at = pieces[i].Box.Location.ToVector2();
        }
    }

    private void Carry(UiInput input, (HudPlaces.Piece Piece, Rectangle Box) piece, double seconds)
    {
        if (input.Back)
        {
            HudPlaces.Layout = _before;
            HudPlaces.Redraw();
            _carried = false;
            return;
        }
        if (input.Confirm || input.Click)
        {
            _carried = false;
            return;
        }
        var way = input.Held.ToVector2();
        if (way == Vector2.Zero)
        {
            _heldFor = 0;
            _at = piece.Box.Location.ToVector2();
            return;
        }
        // one pixel at the first press, then on and on, faster and faster
        float by = _heldFor == 0 ? 1 : _heldFor < 0.25 ? 0 : (float)(seconds * Math.Min(30 + (_heldFor - 0.25) * 130, 190));
        _heldFor += Math.Max(seconds, 1e-6);
        _at += way * by;
        var kept = Put(piece, _at);
        if (Math.Abs(kept.X - _at.X) > 1) _at.X = kept.X;   // (stopped by the picture's side)
        if (Math.Abs(kept.Y - _at.Y) > 1) _at.Y = kept.Y;
    }

    private static Point Put((HudPlaces.Piece Piece, Rectangle Box) piece, Vector2 at)
    {
        var to = new Point((int)MathF.Round(at.X), (int)MathF.Round(at.Y));
        if (to == piece.Box.Location)
            return to;
        HudPlaces.Put(piece.Piece, to.X, to.Y);
        HudPlaces.Redraw();
        return HudPlaces.PlaceOf(piece.Piece);
    }

    private static void PutBack(HudPlaces.Piece piece)
    {
        HudPlaces.PutBack(piece);
        HudPlaces.Redraw();
    }

    // The nearest piece that way: what is straight ahead counts more than what is aside.
    private static int Toward(List<(HudPlaces.Piece Piece, Rectangle Box)> pieces, int from, Point way)
    {
        static float Gap(int a0, int a1, int b0, int b1) => Math.Max(0, Math.Max(b0 - a1, a0 - b1));
        var here = pieces[from].Box;
        int best = from;
        float bestFar = float.MaxValue;
        for (int k = 0; k < pieces.Count; k++)
        {
            var b = pieces[k].Box;
            float ahead = way.X != 0 ? (b.Center.X - here.Center.X) * way.X : (b.Center.Y - here.Center.Y) * way.Y;
            if (k == from || ahead <= 0)
                continue;
            float aside = way.X != 0 ? Gap(here.Y, here.Bottom, b.Y, b.Bottom) : Gap(here.X, here.Right, b.X, b.Right);
            float far = ahead + aside * 3;
            if (far < bestFar)
                (best, bestFar) = (k, far);
        }
        return best;
    }

    private static Rectangle Around(Rectangle box, int by)
    {
        var r = HudPlaces.InWindow(box);
        r.Inflate(by, by);
        return r;
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        int line = Math.Max(1, (int)(2 * S)), room = (int)(3 * S);
        var pieces = HudPlaces.Pieces();
        bool moving = _carried || _dragged;
        Rectangle chosen = default;
        string name = "";
        foreach (var (piece, box) in pieces)
        {
            var r = Around(box, room);
            if (piece.Id == _chosen)
            {
                (chosen, name) = (r, piece.Name());
                continue;
            }
            p.Fill(r, Color.White * (moving ? 0.03f : 0.06f));
            p.Frame(r, UiTheme.Gold * (moving ? 0.3f : 0.55f), line);
            if (piece is HudPlaces.Found { Now: false })   // (a mod's that shows nothing at this moment: its name tells it)
                p.TextCentered(p.Ellipsis(piece.Name(), Math.Max(r.Width - 8 * S, 90 * S), UiTextSize.Small), r.Center.X, r.Center.Y - p.LineHeight(UiTextSize.Small) / 2, UiTheme.Gold * (moving ? 0.4f : 0.8f), UiTextSize.Small);
        }
        if (!chosen.IsEmpty)
        {
            p.Fill(chosen, Color.White * (moving ? 0.16f : 0.12f));
            p.Frame(chosen, UiTheme.Gold, line * (moving ? 2 : 1));
            // its name under it, or over it at the picture's foot
            float w = p.Measure(name, UiTextSize.Normal).X + 20 * S, h = p.LineHeight(UiTextSize.Normal) + 8 * S;
            float x = Math.Clamp(chosen.Center.X - w / 2, 4 * S, Math.Max(4 * S, p.Width - w - 4 * S)), y = chosen.Bottom + 6 * S;
            if (y + h > p.Height - 4 * S)
                y = chosen.Y - 6 * S - h;
            p.Fill(new Rectangle((int)x, (int)y, (int)w, (int)h), UiTheme.Panel * 0.92f);
            p.TextCentered(name, x + w / 2, y + 4 * S, UiTheme.Gold, UiTextSize.Normal);
        }
        if (moving)
            DrawCarried(p, chosen);
        else
            DrawPanel(p, pieces);
    }

    // While a piece is carried: only its keys, away from it.
    private void DrawCarried(UiPainter p, Rectangle piece)
    {
        _panel = _done = _reset = Rectangle.Empty;
        if (!_carried || p.Touching)
            return;
        float S = p.S;
        var hints = new (string, string)[] { (EngineTexts.KeysArrows, EngineTexts.HudLayoutMove), (EngineTexts.KeysConfirm, EngineTexts.HudLayoutPutDown), (EngineTexts.KeysBack, EngineTexts.HudLayoutCancel) };
        float w = p.HintsWidth(hints) + 16 * S, h = 48 * S;
        float y = piece.Center.Y > p.Height / 2 ? 24 * S : p.Height - 24 * S - h;
        var bar = new Rectangle((int)((p.Width - w) / 2), (int)y, (int)w, (int)h);
        p.Panel(bar);
        p.Hints(bar.X + 18 * S, bar.Y + (h - p.LineHeight(UiTextSize.Small)) / 2, hints);
    }

    private void DrawPanel(UiPainter p, List<(HudPlaces.Piece Piece, Rectangle Box)> pieces)
    {
        float S = p.S, pad = 22 * S, bh = 46 * S, lineH = p.LineHeight(UiTextSize.Small);
        var rows = new[]
        {
            new (string, string)[] { (EngineTexts.KeysArrows, EngineTexts.HintChoose), (EngineTexts.KeysConfirm, EngineTexts.HudLayoutPickUp) },
            new (string, string)[] { (EngineTexts.KeysClear, EngineTexts.HudLayoutOneBack), (EngineTexts.KeysBack, EngineTexts.HudLayoutDone) },
        };
        float keys = p.Touching ? 0 : rows.Max(r => p.HintsWidth(r)) - 20 * S;
        // (with a controller or the keyboard: the button that puts all back, before its words)
        string all = EngineTexts.HudLayoutReset;
        float key = p.Touching ? 0 : p.Glyph("PageDown", 0, 0, draw: false) + 10 * S, words = p.Measure(all, UiTextSize.Normal).X;
        float w = Math.Min(p.Width - 40 * S, Math.Max(Math.Max(440 * S, 2 * (key + words + 28 * S) + 14 * S + 2 * pad), keys + 2 * pad));
        var lines = p.Wrap((p.Touching ? EngineTexts.HudLayoutTextTouch : EngineTexts.HudLayoutText).Text, w - 2 * pad, UiTextSize.Normal);
        float h = pad + p.LineHeight(UiTextSize.Large) + 8 * S + lines.Count * p.LineHeight(UiTextSize.Normal) + 16 * S + (p.Touching ? 0 : rows.Length * (lineH + 16 * S)) + bh + pad;
        // where it hides the least of the HUD
        var boxes = pieces.Select(x => Around(x.Box, (int)(3 * S))).ToList();
        _panel = new[] { 0.5f, 0.72f, 0.28f, 1f, 0f }.Select(k => new Rectangle((int)((p.Width - w) / 2), (int)(12 * S + (p.Height - h - 24 * S) * k), (int)w, (int)h))
            .MinBy(r => boxes.Sum(b => Rectangle.Intersect(b, r) is var c ? c.Width * c.Height : 0));
        p.Panel(_panel);
        float y = _panel.Y + pad;
        p.TextCentered(EngineTexts.HudLayoutTitle, _panel.Center.X, y, UiTheme.Section, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 8 * S;
        foreach (string l in lines)
        {
            p.TextCentered(l, _panel.Center.X, y, UiTheme.Text, UiTextSize.Normal);
            y += p.LineHeight(UiTextSize.Normal);
        }
        y += 16 * S;
        if (!p.Touching)
            foreach (var r in rows)
            {
                p.Hints(_panel.Center.X - (p.HintsWidth(r) - 20 * S) / 2, y + 4 * S, r);
                y += lineH + 16 * S;
            }
        float bw = (w - 2 * pad - 14 * S) / 2;
        _reset = new Rectangle((int)(_panel.X + pad), (int)y, (int)bw, (int)bh);
        _done = new Rectangle((int)(_panel.X + pad + bw + 14 * S), (int)y, (int)bw, (int)bh);
        bool any = HudPlaces.AnyMoved;
        p.Fill(_reset, any ? UiTheme.Row : UiTheme.Value);
        p.Fill(_done, UiTheme.Gold);
        float ty = y + (bh - p.LineHeight(UiTextSize.Normal)) / 2;
        float rx = _reset.Center.X - (key + words) / 2;
        if (key > 0)
            p.Glyph("PageDown", rx, y + (bh - lineH) / 2);
        p.Text(all, rx + key, ty, any ? UiTheme.Text : UiTheme.Faint, UiTextSize.Normal);
        p.TextCentered(EngineTexts.HudLayoutDone, _done.Center.X, ty, UiTheme.ChosenText, UiTextSize.Normal);
    }
}
