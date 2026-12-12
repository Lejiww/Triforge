using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Modding;
using Triforge.Presentation.Ui;
using ET = Triforge.Presentation.Ui.EngineTexts;

namespace Triforge.Api;

/// <summary>
/// The mod makers' inspector (Ctrl+I, in the debug mode only: started with --debug, as a mod's Play in Visual Studio
/// does, or turned on in the options' SYSTEM tab): a panel on the right of the window, the game beside it, paused or
/// running (Run / Pause, Step: one frame). Mouse and keyboard: tabs (Actors, Link, Place, Texts, Graphics, Data,
/// Network), a search typed at any time, a list, the chosen line's details and actions (kill, heal, remove an actor,
/// take Link there, Link's counters and items, a dungeon's keys, a text shown, a sheet's palette...). An actor is
/// chosen by a click on it in the game too; the hitboxes are drawn on demand.
/// </summary>
public sealed class Inspector
{
    /// <summary>The one Inspector (<c>Game.Ui</c> gives it).</summary>
    internal static readonly Inspector Instance = new();

    private Inspector() { }

    /// <summary>The tabs: Actors, Link, Place, Texts, Graphics, Data, Network.</summary>
    public IReadOnlyList<string> Tabs => InspectorScreen.TabKeys;

    /// <summary>The debug mode is on: the inspector can open (it does nothing otherwise).</summary>
    public bool IsAvailable => Triforge.Engine.Settings.DebugMode.IsOn;

    /// <summary>Opens it on a tab (closed first when open); only in the debug mode.</summary>
    public void Open(string tab = null)
    {
        if (!IsAvailable)
            return;
        if (UiScreens.Top is InspectorScreen s)
            s.Close();
        if (tab != null)
            InspectorScreen.SetTab(tab);
        UiScreens.Open(new InspectorScreen());
    }

    /// <summary>Opens it (or closes it when open); only in the debug mode.</summary>
    public void Toggle()
    {
        if (UiScreens.Top is InspectorScreen s)
            s.Close();
        else if (!UiScreens.IsOpen && IsAvailable)
            UiScreens.Open(new InspectorScreen());
    }

    /// <summary>The game runs while it is open (its Run); else it is paused (Step: one frame).</summary>
    public bool Running { get => InspectorScreen.Run; set => InspectorScreen.Run = value; }
}

internal sealed class InspectorScreen : UiScreen
{
    internal static readonly string[] TabKeys = { "Actors", "Link", "Place", "Texts", "Graphics", "Data", "Network" };
    private static readonly EngineText[] kTabTexts = { ET.InspActors, ET.InspLink, ET.InspPlace, ET.InspTexts, ET.InspGraphics, ET.InspData, ET.InspNetwork };

    // kept from one opening to the next
    private static int s_tab;
    internal static bool Run;
    private static readonly object[] s_chosen = new object[TabKeys.Length];
    private static readonly int[] s_scroll = new int[TabKeys.Length];
    private static readonly string[] s_search = Enumerable.Repeat("", TabKeys.Length).ToArray();
    private static int s_palette = 16;
    private static object s_picKey;
    private static ModImage s_pic;

    internal static void SetTab(string tab) =>
        s_tab = Array.FindIndex(TabKeys, x => x.Equals(tab, StringComparison.OrdinalIgnoreCase)) is int i and >= 0 ? i : throw new ArgumentException($"no tab \"{tab}\"");

    // a line of the list
    private sealed class Row
    {
        public string Text, Value;
        public Color Color = UiTheme.Text;
        public object Key;          // what it stands for (an actor, an item...): kept chosen while the list changes
        public bool Header;
        public Func<Details> Details;
    }

    // what the chosen line shows: fields, a drawing, actions
    private sealed class Details
    {
        public string Title;
        public readonly List<(string Label, string Value)> Fields = new();
        public Action<UiPainter, Rectangle> Picture;
        public readonly List<(string Label, Action Run)> Actions = new();
    }

    private List<Row> _rows = new();
    private Details _details;
    private int _chosen = -1, _hover = -1;
    private Actor _hoverActor;
    private KeyboardState _prevKb;
    private GamePadState _prevPad;
    private bool _first = true;
    private double _lastAge, _heldFor;
    private Keys _heldKey;

    // where things were drawn (the last picture): what a click hits
    private Rectangle _panel, _list, _search, _gameView, _detailsArea;
    private int _detailsScroll, _detailsMax;
    private object _detailsOf;
    private readonly List<(Rectangle Area, Action Run)> _buttons = new();
    private float _rowH = 1;
    private int _fit = 1;

    public override bool ShowsGame => false;   // the game as it is, not dimmed
    public override bool RunsGame => Run;
    public override bool TakesKeyboard => true;
    public override int ReserveRight(int w, int h) => PanelWidth(w, h);

    private static int PanelWidth(int w, int h)
    {
        float s = Math.Min(h / 720f, w / 1280f);
        return (int)Math.Clamp(470 * s, Math.Min(360, w * 0.45f), w * 0.45f);
    }

    // ---- input ----

    public override void Update(UiInput input)
    {
        double dt = Age - _lastAge;
        _lastAge = Age;
        var kb = input.Keyboard;
        var padState = input.Pad;
        if (_first)
        {
            _first = false;
            _prevKb = kb;
            _prevPad = padState;
        }
        bool ctrl = kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl);
        bool shift = kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift);
        bool K(Keys k) => kb.IsKeyDown(k) && !_prevKb.IsKeyDown(k);
        bool P(Microsoft.Xna.Framework.Input.Buttons b) => padState.IsButtonDown(b) && !_prevPad.IsButtonDown(b);

        // keys held repeat (moving in the list, taking letters away)
        Keys repeat = Keys.None;
        foreach (var k in new[] { Keys.Up, Keys.Down, Keys.PageUp, Keys.PageDown, Keys.Back })
            if (kb.IsKeyDown(k))
            {
                if (k != _heldKey) { _heldKey = k; _heldFor = 0; repeat = k; }
                else
                {
                    double before = _heldFor;
                    _heldFor += dt;
                    if (_heldFor >= 0.4 && Math.Floor((_heldFor - 0.4) / 0.05) != Math.Floor((before - 0.4) / 0.05))
                        repeat = k;
                }
                break;
            }
        if (!kb.IsKeyDown(_heldKey))
            _heldKey = Keys.None;

        string search = s_search[s_tab];
        // a controller (or a test's script): the screens' usual input, when no key is down (the keys are read above)
        bool pad = kb.GetPressedKeyCount() == 0;
        if (K(Keys.Escape) || pad && input.Back)
        {
            if (search.Length != 0) SetSearch("");
            else { Close(); return; }
        }
        if (K(Keys.Tab)) Tab(shift ? -1 : 1);
        if (pad && input.NextTab) Tab(1);
        if (pad && input.PrevTab) Tab(-1);
        if (repeat == Keys.Up || pad && input.Up) Move(-1);
        if (repeat == Keys.Down || pad && input.Down) Move(1);
        if (repeat == Keys.PageUp || pad && input.PageUp) Move(-10);
        if (repeat == Keys.PageDown || pad && input.PageDown) Move(10);
        if (K(Keys.Home)) Move(-100000);
        if (K(Keys.End)) Move(100000);
        if (K(Keys.Enter) || pad && input.Confirm) Act(0);
        if (K(Keys.F5) || P(Microsoft.Xna.Framework.Input.Buttons.Start)) Run = !Run;
        if ((K(Keys.F10) || pad && input.Select) && !Run) UiScreens.StepGame();
        if (ctrl && K(Keys.H)) Game.Ui.Debug.Hitboxes = !Game.Ui.Debug.Hitboxes;
        if (repeat == Keys.Back && search.Length != 0) SetSearch(ctrl ? "" : search[..^1]);
        if (!ctrl && input.Text.Length != 0) SetSearch(search + input.Text);

        MouseInput(input);
        _prevKb = kb;
        _prevPad = padState;
    }

    private void MouseInput(UiInput input)
    {
        var m = input.Mouse;
        _hover = -1;
        _hoverActor = null;
        if (_list.Contains(m))
        {
            int i = s_scroll[s_tab] + (int)((m.Y - _list.Y) / _rowH);
            if (i >= 0 && i < _rows.Count && !_rows[i].Header)
                _hover = i;
            if (input.Wheel != 0)
                Scroll(-input.Wheel * 3);
            if (input.Click && _hover >= 0)
                Choose(_hover);
        }
        else if (_detailsArea.Contains(m) && input.Wheel != 0)
            _detailsScroll = Math.Clamp(_detailsScroll - input.Wheel * 40, 0, _detailsMax);
        else if (_gameView.Contains(m) && !_panel.Contains(m))
        {
            _hoverActor = ActorAt(m);
            if (input.Click && _hoverActor != null)
            {
                s_tab = 0;
                s_chosen[0] = _hoverActor;
            }
        }
        if (input.Click)
            foreach (var (area, run) in _buttons.ToArray())
                if (area.Contains(m))
                {
                    run();
                    break;
                }
    }

    // the actor whose body is under the mouse (the smallest one: the one in front of a bigger)
    private Actor ActorAt(Point m)
    {
        if (!DebugOverlay.WorldSteady || _painter == null)
            return null;
        return Game.Actors.Alive.Cast<Actor>().Prepend(Game.Link)
            .Select(a => (a, r: DebugOverlay.ScreenBox(_painter, a)))
            .Where(x => Grow(x.r, 4).Contains(m))
            .OrderBy(x => x.r.Width * x.r.Height).Select(x => x.a).FirstOrDefault();
    }

    private static Rectangle Grow(Rectangle r, int by) => new(r.X - by, r.Y - by, r.Width + 2 * by, r.Height + 2 * by);

    private void Tab(int dir) => s_tab = (s_tab + dir + TabKeys.Length) % TabKeys.Length;

    private void SetSearch(string s)
    {
        s_search[s_tab] = s;
        s_scroll[s_tab] = 0;
    }

    private void Move(int by)
    {
        if (_rows.Count == 0)
            return;
        int i = Math.Clamp((_chosen < 0 ? (by > 0 ? -1 : _rows.Count) : _chosen) + by, 0, _rows.Count - 1);
        // past the headers, in the direction moved
        int step = by > 0 ? 1 : -1;
        while (i >= 0 && i < _rows.Count && _rows[i].Header) i += step;
        if (i < 0 || i >= _rows.Count)
            return;
        Choose(i);
        if (i < s_scroll[s_tab]) s_scroll[s_tab] = i;
        if (i >= s_scroll[s_tab] + _fit) s_scroll[s_tab] = i - _fit + 1;
    }

    private void Choose(int i)
    {
        _chosen = i;
        s_chosen[s_tab] = _rows[i].Key ?? _rows[i].Text;
    }

    private void Scroll(int by) => s_scroll[s_tab] = Math.Clamp(s_scroll[s_tab] + by, 0, Math.Max(0, _rows.Count - _fit));

    private void Act(int n)
    {
        if (_details != null && n < _details.Actions.Count)
            Try(_details.Actions[n].Run);
    }

    private static void Try(Action a)
    {
        try { a(); }
        catch (Exception ex) { ModLog.Write("inspector", ModLogLevel.Warning, $"action failed: {ex.Message}"); }
    }

    // ---- drawing ----

    private UiPainter _painter;

    public override void Draw(UiPainter p)
    {
        _painter = p;
        _buttons.Clear();
        _gameView = p.GameView;
        float S = p.S;
        int W = p.Width, H = p.Height, pw = PanelWidth(W, H);
        _panel = new Rectangle(W - pw, 0, pw, H);

        // over the game: the hitboxes, the actor under the mouse, the one chosen
        if (Game.Ui.Debug.Hitboxes)
            DebugOverlay.DrawHitboxes(p, true);
        if (DebugOverlay.WorldSteady)
        {
            p.Clip(p.GameView);
            if (_hoverActor != null)
                p.Frame(Grow(DebugOverlay.ScreenBox(p, _hoverActor), 3), Color.White * 0.8f, Math.Max(1, (int)S));
            if (s_tab == 0 && s_chosen[0] is Actor a && (a is PlayerCharacter || a.Exists))
            {
                var r = Grow(DebugOverlay.ScreenBox(p, a), (int)(3 * S));
                p.Frame(r, UiTheme.Gold, Math.Max(2, (int)(2 * S)));
                if (!Game.Ui.Debug.Hitboxes)
                    p.Text(a.Name, r.X, r.Bottom + 2 * S, UiTheme.Gold, UiTextSize.Small);
            }
            p.Clip(null);
        }
        StateSign(p);

        // the panel
        p.Fill(_panel, new Color(13, 10, 27));
        p.Fill(new Rectangle(_panel.X, 0, Math.Max(2, (int)(2 * S)), H), UiTheme.Gold * 0.55f);
        float x = _panel.X + 16 * S, right = _panel.Right - 12 * S, y = 12 * S;

        // the title, the game's controls on its line (from the right)
        float bh = ButtonHeight(p);
        p.Text(ET.InspTitle, x, y + (bh - p.LineHeight(UiTextSize.Large)) / 2, UiTheme.Gold, UiTextSize.Large);
        float bx = right;
        bx = ButtonLeftOf(p, ET.InspClose, bx, y, false, Close);
        bx = ButtonLeftOf(p, ET.InspHitboxes, bx, y, Game.Ui.Debug.Hitboxes, () => Game.Ui.Debug.Hitboxes = !Game.Ui.Debug.Hitboxes);
        bx = ButtonLeftOf(p, ET.InspStep, bx, y, false, () => { if (!Run) UiScreens.StepGame(); }, !Run);
        ButtonLeftOf(p, Run ? ET.InspPause : ET.InspRun, bx, y, Run, () => Run = !Run);
        y += bh + 12 * S;

        // the tabs
        float tx = x;
        for (int i = 0; i < TabKeys.Length; i++)
        {
            string label = kTabTexts[i];
            float w = p.Measure(label, UiTextSize.Small).X + 14 * S;
            if (tx + w > right)
            {
                tx = x;
                y += bh + 4 * S;
            }
            var r = new Rectangle((int)tx, (int)y, (int)w, (int)bh);
            bool on = i == s_tab;
            p.Fill(r, on ? UiTheme.Gold * 0.22f : UiTheme.BarBack);
            p.Frame(r, on ? UiTheme.Gold : UiTheme.PanelLine, 1);
            p.TextCentered(label, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Small)) / 2, on ? UiTheme.Gold : UiTheme.Text, UiTextSize.Small);
            int t = i;
            _buttons.Add((r, () => s_tab = t));
            tx += w + 3 * S;
        }
        y += bh + 10 * S;

        // the search
        _search = new Rectangle((int)x, (int)y, (int)(right - x), (int)(bh + 2 * S));
        p.Fill(_search, new Color(30, 24, 52));
        p.Frame(_search, s_search[s_tab].Length != 0 ? UiTheme.Gold : UiTheme.PanelLine, 1);
        float sy = _search.Y + (_search.Height - p.LineHeight(UiTextSize.Small)) / 2;
        if (s_search[s_tab].Length == 0)
            p.Text(ET.InspSearch, _search.X + 10 * S, sy, UiTheme.Faint, UiTextSize.Small);
        else
        {
            float end = _search.X + 10 * S + p.Text(p.Ellipsis(s_search[s_tab], _search.Width - 30 * S, UiTextSize.Small), _search.X + 10 * S, sy, UiTheme.Text, UiTextSize.Small);   // the text's right edge (Text gives its width)
            if ((int)(p.Time * 2) % 2 == 0)
                p.Fill(new Rectangle((int)(end + 1 * S), (int)sy, Math.Max(1, (int)S), (int)p.LineHeight(UiTextSize.Small)), UiTheme.Gold);
        }
        y = _search.Bottom + 8 * S;

        // the lines
        try { _rows = Rows(s_tab, s_search[s_tab]); }
        catch (Exception ex) { _rows = new() { new Row { Text = $"cannot read: {ex.Message}", Color = UiTheme.Bad } }; }
        _chosen = s_chosen[s_tab] == null ? -1 : _rows.FindIndex(r => !r.Header && Equals(r.Key ?? r.Text, s_chosen[s_tab]));
        if (_chosen < 0 && _rows.FindIndex(r => !r.Header) is int first and >= 0)
            Choose(first);   // a line is always chosen: its details show
        float hintsH = p.LineHeight(UiTextSize.Small) * 2 + 10 * S;
        float room = H - y - hintsH - 8 * S, rowH = p.LineHeight(UiTextSize.Small) + 8 * S;
        float listH = Math.Clamp(_rows.Count * rowH + 4 * S, rowH * 3, room * 0.48f);
        _list = new Rectangle((int)x, (int)y, (int)(right - x), (int)listH);
        float detailsH = room - listH;
        List(p);

        // the chosen line's details
        var area = new Rectangle((int)x, _list.Bottom + (int)(8 * S), (int)(right - x), (int)detailsH);
        _details = null;
        if (!Equals(_detailsOf, s_chosen[s_tab]))
        {
            _detailsOf = s_chosen[s_tab];
            _detailsScroll = 0;
        }
        if (_chosen >= 0 && _rows[_chosen].Details is { } make)
            try { _details = make(); }
            catch (Exception ex) { _details = new Details { Title = $"cannot read: {ex.Message}" }; }
        DetailsArea(p, area);

        p.Paragraph(ET.InspHints, x, H - hintsH + 2 * S, right - x, UiTheme.Faint, UiTextSize.Small, 2);
    }

    // in the game's corner: paused (two bars) or running (a triangle), an icon the size of the letters
    private static void StateSign(UiPainter p)
    {
        var g = p.GameView;
        float S = p.S;
        string text = Run ? ET.InspRunning : ET.InspPaused;
        var color = Run ? UiTheme.Ok : UiTheme.Warn;
        var size = p.Measure(text, UiTextSize.Small);
        int ih = Math.Max(6, (int)MathF.Round(size.Y * 0.5f));   // the letters' height, not the line's
        int iw = (int)MathF.Round(ih * 0.9f);
        var r = new Rectangle(g.X + (int)(8 * S), g.Bottom - (int)(size.Y + 14 * S), (int)(size.X + iw + 22 * S), (int)(size.Y + 8 * S));
        p.Fill(r, Color.Black * 0.6f);
        int x0 = (int)(r.X + 8 * S), ty = (int)(r.Y + 4 * S);
        int y0 = ty + (int)MathF.Round((size.Y - ih) * 0.55f);
        if (Run)
        {
            // a filled triangle pointing right, row by row
            for (int y = 0; y < ih; y++)
            {
                float d = Math.Abs(y + 0.5f - ih / 2f) / (ih / 2f);
                int w = (int)MathF.Round(iw * (1 - d));
                if (w > 0)
                    p.Fill(new Rectangle(x0, y0 + y, w, 1), color);
            }
        }
        else
        {
            // two thick bars with a gap a little narrower than a bar
            int bar = Math.Max(2, (int)MathF.Round(iw * 0.36f)), gap = iw - 2 * bar;
            p.Fill(new Rectangle(x0, y0, bar, ih), color);
            p.Fill(new Rectangle(x0 + bar + gap, y0, bar, ih), color);
        }
        p.Text(text, x0 + iw + 7 * S, ty, color, UiTextSize.Small);
    }

    private static float ButtonHeight(UiPainter p) => p.LineHeight(UiTextSize.Small) + 10 * p.S;

    // a button: its right edge back
    private float Button(UiPainter p, string label, float x, float y, bool on, Action run, bool enabled = true)
    {
        float S = p.S, w = p.Measure(label, UiTextSize.Small).X + 22 * S, h = ButtonHeight(p);
        var r = new Rectangle((int)x, (int)y, (int)w, (int)h);
        bool hover = enabled && r.Contains(Microsoft.Xna.Framework.Input.Mouse.GetState().Position);
        p.Fill(r, on ? UiTheme.Gold * 0.25f : hover ? new Color(60, 48, 92) : UiTheme.BarBack);
        p.Frame(r, on || hover ? UiTheme.Gold : UiTheme.PanelLine, 1);
        p.TextCentered(label, r.Center.X, r.Y + (h - p.LineHeight(UiTextSize.Small)) / 2, !enabled ? UiTheme.Faint : on ? UiTheme.Gold : UiTheme.Text, UiTextSize.Small);
        if (enabled)
            _buttons.Add((r, run));
        return x + w + 6 * S;
    }

    // a button whose right edge is at x: its left edge back
    private float ButtonLeftOf(UiPainter p, string label, float x, float y, bool on, Action run, bool enabled = true)
    {
        float w = p.Measure(label, UiTextSize.Small).X + 22 * p.S;
        Button(p, label, x - w, y, on, run, enabled);
        return x - w - 6 * p.S;
    }

    private void List(UiPainter p)
    {
        float S = p.S;
        p.Fill(_list, new Color(20, 16, 38));
        _rowH = p.LineHeight(UiTextSize.Small) + 8 * S;
        _fit = Math.Max(1, (int)(_list.Height / _rowH));
        s_scroll[s_tab] = Math.Clamp(s_scroll[s_tab], 0, Math.Max(0, _rows.Count - _fit));
        int top = s_scroll[s_tab];
        p.Clip(_list);
        for (int i = top; i < _rows.Count && i < top + _fit + 1; i++)
        {
            var row = _rows[i];
            var r = new Rectangle(_list.X, (int)(_list.Y + (i - top) * _rowH), _list.Width - (int)(8 * S), (int)_rowH);
            if (i == _chosen)
            {
                p.Fill(r, UiTheme.Gold * 0.18f);
                p.Fill(new Rectangle(r.X, r.Y, Math.Max(2, (int)(3 * S)), r.Height), UiTheme.Gold);
            }
            else if (i == _hover)
                p.Fill(r, Color.White * 0.06f);
            float ty = r.Y + (r.Height - p.LineHeight(UiTextSize.Small)) / 2;
            if (row.Header)
            {
                p.Text(row.Text.ToUpperInvariant(), r.X + 10 * S, ty, UiTheme.Gold * 0.85f, UiTextSize.Small);
                continue;
            }
            // the name first (up to 60 %), the value in what is left
            float inner = r.Width - 20 * S;
            float nameW = Math.Min(p.Measure(row.Text, UiTextSize.Small).X, row.Value == null ? inner : Math.Max(inner * 0.6f, inner - p.Measure(row.Value, UiTextSize.Small).X - 14 * S));
            float end = r.X + 12 * S + p.Text(p.Ellipsis(row.Text, nameW + 1, UiTextSize.Small), r.X + 12 * S, ty, row.Color, UiTextSize.Small);   // the name's right edge (Text gives its width)
            if (row.Value != null)
                p.TextRight(p.Ellipsis(row.Value, r.Right - 8 * S - end - 14 * S, UiTextSize.Small), r.Right - 8 * S, ty, UiTheme.Dim, UiTextSize.Small);
        }
        p.Clip(null);
        if (_rows.Count == 0)
            p.Text(ET.InspNothing, _list.X + 12 * S, _list.Y + 8 * S, UiTheme.Faint, UiTextSize.Small);
        if (_rows.Count > _fit)
        {
            // the scroll bar
            float frac = _fit / (float)_rows.Count, h = Math.Max(16 * S, _list.Height * frac);
            float ty = _list.Y + (_list.Height - h) * (top / (float)Math.Max(1, _rows.Count - _fit));
            p.Fill(new Rectangle(_list.Right - (int)(5 * S), (int)ty, Math.Max(2, (int)(4 * S)), (int)h), UiTheme.PanelLine);
        }
    }

    private void DetailsArea(UiPainter p, Rectangle area)
    {
        float S = p.S, x = area.X + 12 * S, y = area.Y + 10 * S, w = area.Width - 24 * S;
        p.Fill(area, new Color(20, 16, 38));
        p.Frame(area, UiTheme.PanelLine, 1);
        if (_details == null)
        {
            p.Paragraph(ET.InspChoose, x, y, w, UiTheme.Faint, UiTextSize.Small);
            return;
        }
        // the actions at the bottom, the rest above
        float bh = ButtonHeight(p), rows = 1, ax = x;
        foreach (var (label, _) in _details.Actions)
        {
            float bw = p.Measure(label, UiTextSize.Small).X + 28 * S;
            if (ax + bw > x + w) { rows++; ax = x; }
            ax += bw;
        }
        float actionsH = _details.Actions.Count == 0 ? 0 : rows * (bh + 6 * S);
        float bottom = area.Bottom - 10 * S - actionsH;
        _detailsArea = new Rectangle(area.X, area.Y, area.Width, (int)(bottom - area.Y));
        p.Clip(_detailsArea);
        float top = y;
        y -= _detailsScroll;
        y += p.Paragraph(_details.Title, x, y, w, UiTheme.Gold, UiTextSize.Normal, 2) + 6 * S;
        float labelW = 0;
        foreach (var (label, _) in _details.Fields)
            labelW = Math.Max(labelW, p.Measure(label, UiTextSize.Small).X);
        labelW = Math.Min(labelW + 12 * S, w * 0.4f);
        foreach (var (label, value) in _details.Fields)
        {
            p.Text(label, x, y, UiTheme.Dim, UiTextSize.Small);
            y += Math.Max(p.LineHeight(UiTextSize.Small), p.Paragraph(value ?? "", x + labelW, y, w - labelW, UiTheme.Text, UiTextSize.Small)) + 2 * S;
        }
        if (_details.Picture != null && bottom - y > 20 * S)
            _details.Picture(p, new Rectangle((int)x, (int)(y + 4 * S), (int)w, (int)(bottom - y - 8 * S)));
        p.Clip(null);
        // what does not fit: the wheel over it scrolls
        _detailsMax = Math.Max(0, (int)(y + _detailsScroll - bottom + 6 * S));
        _detailsScroll = Math.Clamp(_detailsScroll, 0, _detailsMax);
        if (_detailsMax > 0)
        {
            float frac = (bottom - top) / (bottom - top + _detailsMax), h = Math.Max(12 * S, (bottom - top) * frac);
            float sy = top + (bottom - top - h) * (_detailsScroll / (float)_detailsMax);
            p.Fill(new Rectangle(area.Right - (int)(6 * S), (int)sy, Math.Max(2, (int)(4 * S)), (int)h), UiTheme.PanelLine);
        }
        ax = x;
        float ay = bottom + 4 * S;
        foreach (var (label, run) in _details.Actions)
        {
            float bw = p.Measure(label, UiTextSize.Small).X + 28 * S;
            if (ax + bw > x + w) { ax = x; ay += bh + 6 * S; }
            var act = run;
            ax = Button(p, label, ax, ay, false, () => Try(act)) + 0 * S;
        }
    }

    // ---- the tabs' lines ----

    private List<Row> Rows(int tab, string search)
    {
        var rows = TabKeys[tab] switch
        {
            "Actors" => ActorRows(),
            "Link" => LinkRows(),
            "Place" => PlaceRows(),
            "Texts" => TextRows(),
            "Graphics" => GraphicsRows(),
            "Data" => DataRows(),
            _ => NetRows(),
        };
        if (search.Length == 0)
            return rows;
        // the lines found, with their headers
        var found = new List<Row>();
        Row header = null;
        foreach (var r in rows)
        {
            if (r.Header) { header = r; continue; }
            if (r.Text.Contains(search, StringComparison.OrdinalIgnoreCase) || (r.Value ?? "").Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                if (header != null) { found.Add(header); header = null; }
                found.Add(r);
            }
        }
        return found;
    }

    private static Row Header(string text) => new() { Text = text, Header = true };

    private List<Row> ActorRows()
    {
        var link = Game.Link;
        var rows = new List<Row> { new() { Text = "Link", Value = $"{link.Health / 8.0:0.##} hearts", Color = UiTheme.Ok, Key = link, Details = () => ActorDetails(link) } };
        foreach (var a in Game.Actors.Alive.Cast<Actor>().OrderBy(a => a is Ancilla).ThenBy(a => a is Sprite s ? s.Slot : ((Ancilla)a).Slot))
        {
            var act = a;
            rows.Add(new Row
            {
                Text = DebugOverlay.OffScreen(a) ? $"{a.Name} (off screen)" : DebugOverlay.IsHidden(a) ? $"{a.Name} (hidden)" : a.Name, Value = $"{(a is Creature c ? $"hp {c.Health}  " : "")}{a.DistanceTo(link)} px",
                Color = DebugOverlay.KindColor(a), Key = a, Details = () => ActorDetails(act),
            });
        }
        return rows;
    }

    private static Details ActorDetails(Actor a)
    {
        var d = new Details { Title = a is PlayerCharacter ? "Link" : $"{a.Name}  ({a.Kind})" };
        d.Fields.Add(("place", $"x {a.X}  y {a.Y}  z {a.Z}  layer {a.Floor}"));
        d.Fields.Add(("speed", $"{a.VelocityX}, {a.VelocityY}, {a.VelocityZ}  facing {a.Facing}"));
        d.Fields.Add(("body", $"{a.HitBox.X}, {a.HitBox.Y}  {a.HitBox.Width} x {a.HitBox.Height}"));
        var link = Game.Link;
        if (a is PlayerCharacter)
        {
            d.Fields.Add(("health", $"{link.Health} / {link.MaxHealth} ({link.Health / 8.0:0.##} hearts)"));
            d.Fields.Add(("state", link.State.ToString()));
            d.Actions.Add((ET.InspHeal, () => link.Heal(link.MaxHealth)));
            d.Actions.Add((ET.InspHurt, () => link.Damage(4)));
            return d;
        }
        if (a is Sprite s)
        {
            d.Fields.Add(("slot", $"{s.Slot}  state {s.State}  ai {s.AiState}  frame {s.Frame}"));
            d.Fields.Add(("health", $"{s.Health}"));
            d.Fields.Add(("timers", $"{s.Timer} / {s.Timer2}"));
            d.Fields.Add(("type", $"0x{(int)s.GameType:X2} {s.GameType}{(s.ModType != null ? $"  (mod type {s.ModType.FullId})" : "")}"));
            if (s.SpriteType is { } st)
                d.Fields.Add(("type's numbers", $"health {st.Health}  contact damage {st.ContactDamage}"));
        }
        if (a is Ancilla n)
            d.Fields.Add(("ancilla", $"slot {n.Slot}  id 0x{(int)n.Id:X2} {n.Id}  timer {n.Timer}  step {n.Step}"));
        d.Fields.Add(("behavior", $"{a.ActiveBehavior?.GetType().Name ?? "the game's"}{(a.Behavior != null ? " (its own)" : "")}"));
        d.Fields.Add(("look", $"{a.ActiveLook?.GetType().Name ?? "the game's"}{(a.Look != null ? " (its own)" : "")}"));
        if (a.Properties.Names.Any())
            d.Fields.Add(("mods' data", string.Join(", ", a.Properties.Names)));
        if (a is Creature c)
        {
            d.Actions.Add((ET.InspKill, () => c.Kill()));
            d.Actions.Add((ET.InspHurt, () => c.Damage(1)));
        }
        if (a is Sprite sa) d.Actions.Add((ET.InspRemove, () => sa.Remove()));
        if (a is Ancilla an) d.Actions.Add((ET.InspRemove, () => an.Remove()));
        d.Actions.Add((ET.InspLinkHere, () => { link.X = a.X; link.Y = a.Y + 16; }));
        d.Actions.Add((ET.InspBringHere, () => { a.X = link.X + 24; a.Y = link.Y; }));
        return d;
    }

    private List<Row> LinkRows()
    {
        var items = Game.Items;
        var link = Game.Link;
        var rows = new List<Row> { Header($"game file {Game.File.Number}") };
        Row Counter(string name, string value, params (string, Action)[] actions) => new()
        {
            Text = name, Value = value, Key = "counter " + name,
            Details = () => { var d = new Details { Title = $"{name}: {value}" }; d.Actions.AddRange(actions); return d; },
        };
        rows.Add(Counter("Health", $"{link.Health / 8.0:0.##} / {link.MaxHealth / 8} hearts",
            (ET.InspRefill, () => link.Health = link.MaxHealth), (ET.InspMoreHearts, () => { link.MaxHealth = Math.Min(160, link.MaxHealth + 8); link.Health = link.MaxHealth; }),
            (ET.InspLessHearts, () => { link.MaxHealth = Math.Max(8, link.MaxHealth - 8); link.Health = Math.Min(link.Health, link.MaxHealth); })));
        rows.Add(Counter("Magic", $"{link.Magic} / 128", (ET.InspRefill, () => link.Magic = 128), (ET.InspEmpty, () => link.Magic = 0)));
        rows.Add(Counter("Rupees", $"{link.Rupees}", (ET.InspPlus100, () => link.Rupees = Math.Min(999, link.Rupees + 100)), (ET.InspPlus10, () => link.Rupees = Math.Min(999, link.Rupees + 10)), (ET.InspZero, () => link.Rupees = 0)));
        rows.Add(Counter("Bombs", $"{link.Bombs}", (ET.InspPlus10, () => link.Bombs = Math.Min(99, link.Bombs + 10)), (ET.InspZero, () => link.Bombs = 0)));
        rows.Add(Counter("Arrows", $"{link.Arrows}", (ET.InspPlus10, () => link.Arrows = Math.Min(99, link.Arrows + 10)), (ET.InspZero, () => link.Arrows = 0)));
        rows.Add(new Row
        {
            Text = "Pendants and crystals", Key = "prizes",
            Value = $"{string.Join("", Enumerable.Range(1, 3).Select(i => DungeonPrize.Pendant(i).Has ? "P" : "-"))} {string.Join("", Enumerable.Range(1, 7).Select(i => DungeonPrize.Crystal(i).Has ? "C" : "-"))}",
            Details = () =>
            {
                var d = new Details { Title = "Pendants and crystals" };
                d.Fields.Add(("pendants", string.Join("  ", Enumerable.Range(1, 3).Select(i => $"{i}: {(DungeonPrize.Pendant(i).Has ? "yes" : "no")}"))));
                d.Fields.Add(("crystals", string.Join("  ", Enumerable.Range(1, 7).Select(i => $"{i}: {(DungeonPrize.Crystal(i).Has ? "yes" : "no")}"))));
                d.Fields.Add(("progress", Game.Story.Progress.ToString(CultureInfo.InvariantCulture)));
                return d;
            },
        });
        rows.Add(Header("items"));
        foreach (var i in Game.Items)
        {
            var item = i;
            rows.Add(new Row
            {
                Text = item.IsEquipment ? item.Equipment.ToString() : item.YItem.ToString(), Value = item.Has ? $"{item.Name}  {item.Level}/{item.MaxLevel}" : "-",
                Color = item.Has ? UiTheme.Text : UiTheme.Faint, Key = item,
                Details = () =>
                {
                    var d = new Details { Title = item.Has ? item.Name : (item.IsEquipment ? item.Equipment.ToString() : item.YItem.ToString()) };
                    d.Fields.Add(("level", $"{item.Level} of {item.MaxLevel}"));
                    d.Actions.Add((ET.InspGive, () => item.Give()));
                    d.Actions.Add((ET.InspLower, () => item.Level = Math.Max(0, item.Level - 1)));
                    d.Actions.Add((ET.InspTake, () => item.Take()));
                    return d;
                },
            });
        }
        rows.Add(Header("bottles"));
        foreach (var b in Game.Items.Bottles)
            rows.Add(new Row { Text = $"Bottle {b.Number}", Value = b.Name, Color = b.Content != 0 ? UiTheme.Text : UiTheme.Faint, Key = "bottle " + b.Number });
        return rows;
    }

    private List<Row> PlaceRows()
    {
        var w = Game.World;
        var here = w.Here;
        var rows = new List<Row>
        {
            new()
            {
                Text = here?.Name ?? "not in the world (title, file select...)", Value = here is Area ? (w.IsDarkWorld ? "Dark World" : "Light World") : null,
                Color = UiTheme.Gold, Key = "here",
                Details = () =>
                {
                    var d = new Details { Title = here?.Name ?? "not in the world" };
                    d.Fields.Add(("module", $"0x{Triforge.ZeldaGame.Ram.main_module_index:X2} {DebugOverlay.ModuleName(Triforge.ZeldaGame.Ram.main_module_index)}"));
                    if (here is Room r)
                    {
                        var def = r.Definition;
                        d.Fields.Add(("room", $"0x{r.Id:X3}  {(r.IsGame ? "the game's" : "a mod's")}{(r.IsChanged ? "  (changed)" : "")}"));
                        d.Fields.Add(("layout", $"{def.Layout}  floors {def.Floor1} / {def.Floor2}"));
                        d.Fields.Add(("contents", $"objects {def.Objects.Sum(o => o.Count)}  doors {def.Doors.Sum(o => o.Count)}  sprites {def.Sprites.Count}  chests {def.Chests.Count}  secrets {def.Secrets.Count}  blocks {def.Blocks.Count}  torches {def.Torches.Count}"));
                    }
                    if (here is Area a)
                    {
                        int size = a.IsLarge ? 1024 : 512, tx = (Game.Link.X & (size - 1)) / 16, ty = (Game.Link.Y & (size - 1)) / 16;
                        d.Fields.Add(("area", $"0x{(int)a.Id:X2}  {(a.IsLarge ? "large" : "small")}{(a.IsChanged ? "  (changed)" : "")}"));
                        d.Fields.Add(("Link's tile", $"({tx}, {ty}) 0x{a.Tile(tx, ty):X4} (the game's 0x{a.OriginalTile(tx, ty):X4})"));
                    }
                    return d;
                },
            },
        };
        if (w.CurrentDungeon is { } dg)
        {
            rows.Add(Header("dungeon"));
            rows.Add(new Row
            {
                Text = dg.Name, Value = $"keys {dg.Keys}{(dg.HasBigKey ? "  big key" : "")}{(dg.HasMap ? "  map" : "")}{(dg.HasCompass ? "  compass" : "")}", Key = "dungeon",
                Details = () =>
                {
                    var d = new Details { Title = dg.Name };
                    d.Fields.Add(("keys", dg.Keys.ToString(CultureInfo.InvariantCulture)));
                    d.Fields.Add(("big key, map, compass", $"{(dg.HasBigKey ? "yes" : "no")}, {(dg.HasMap ? "yes" : "no")}, {(dg.HasCompass ? "yes" : "no")}"));
                    d.Fields.Add(("prize", dg.Prize?.ToString() ?? "-"));
                    d.Actions.Add((ET.InspKeyPlus, () => dg.Keys = Math.Min(9, dg.Keys + 1)));
                    d.Actions.Add((ET.InspKeyMinus, () => dg.Keys = Math.Max(0, dg.Keys - 1)));
                    d.Actions.Add((ET.InspBigKey, () => dg.HasBigKey = !dg.HasBigKey));
                    d.Actions.Add((ET.InspMap, () => dg.HasMap = !dg.HasMap));
                    d.Actions.Add((ET.InspCompass, () => dg.HasCompass = !dg.HasCompass));
                    return d;
                },
            });
        }
        if (here is Room room)
        {
            var def = room.Definition;
            if (def.Sprites.Count != 0)
            {
                rows.Add(Header("sprites placed"));
                foreach (var s in def.Sprites)
                    rows.Add(new Row { Text = s.ToString(), Color = UiTheme.Dim });
            }
            if (def.Chests.Count != 0)
            {
                rows.Add(Header("chests"));
                foreach (var c in def.Chests)
                    rows.Add(new Row { Text = c.ToString(), Color = UiTheme.Dim });
            }
            var entrances = w.Entrances.Where(e => e.Room == room.Id).ToList();
            if (entrances.Count != 0)
            {
                rows.Add(Header("entrances leading here"));
                foreach (var e in entrances)
                    rows.Add(new Row { Text = e.Name, Color = UiTheme.Dim });
            }
        }
        return rows;
    }

    private static List<Row> TextRows()
    {
        var rows = new List<Row>();
        foreach (var t in Game.Texts.All)
        {
            var text = t;
            rows.Add(new Row
            {
                Text = text.Name, Value = Short(text.Text), Color = text.IsChanged ? UiTheme.Warn : UiTheme.Text, Key = text.Name,
                Details = () =>
                {
                    var d = new Details { Title = text.Name + (text.IsChanged ? "  (changed)" : "") };
                    d.Fields.Add(("now", text.Text));
                    if (text.IsChanged)
                        d.Fields.Add(("original", text.Original));
                    if (text is Message m)
                        d.Actions.Add((ET.InspShowText, () =>
                        {
                            m.Show();
                            if (!Run) UiScreens.Top?.Close();   // shown once the game runs again
                        }));
                    return d;
                },
            });
        }
        return rows;
    }

    private static string Short(string s)
    {
        s = (s ?? "").Replace('\n', ' ');
        return s.Length > 40 ? s[..40] + "..." : s;
    }

    private static List<Row> GraphicsRows()
    {
        var rows = new List<Row>();
        void Sheets(string title, IReadOnlyList<GraphicsSheet> sheets, bool background)
        {
            rows.Add(Header(title));
            foreach (var sh in sheets)
            {
                var sheet = sh;
                rows.Add(new Row
                {
                    Text = sheet.Name, Value = $"{sheet.Bits} bits{(sheet.IsChanged ? "  changed" : "")}", Key = sheet,
                    Color = sheet.IsChanged ? UiTheme.Warn : UiTheme.Text,
                    Details = () =>
                    {
                        var d = new Details { Title = sheet.Name };
                        uint[] colors = null;
                        string pal = "greys";
                        if (s_palette < 16)
                        {
                            int baseIndex = (background ? 0 : 128) + s_palette / 2 * 16 + s_palette % 2 * 8;
                            colors = Enumerable.Range(0, 8).Select(i => Game.Graphics.ScreenColors[baseIndex + i]).ToArray();
                            pal = $"screen colors {baseIndex}-{baseIndex + 7}";
                        }
                        d.Fields.Add(("size", $"{sheet.Bits} bits a pixel, 128 x {sheet.Height}{(sheet.IsChanged ? "  (changed by a mod)" : "")}"));
                        d.Fields.Add(("palette", pal));
                        // made again when the sheet or the palette changes, or each second (the screen's colors move)
                        var key = (sheet, s_palette, Environment.TickCount64 / 1000);
                        if (!Equals(s_picKey, key)) { s_picKey = key; s_pic = sheet.Picture(colors); }
                        var pic = s_pic;
                        d.Picture = (p, r) =>
                        {
                            float fit = Math.Min(r.Width / (float)pic.Width, r.Height / (float)pic.Height);
                            float scale = fit >= 1 ? MathF.Floor(fit) : fit;   // whole pixels when it fits
                            var dest = new Rectangle(r.X, r.Y, (int)(pic.Width * scale), (int)(pic.Height * scale));
                            p.Fill(dest, Color.Black);
                            p.Image(pic, 0, dest);
                        };
                        d.Actions.Add((ET.InspPrevPalette, () => s_palette = (s_palette + 16) % 17));
                        d.Actions.Add((ET.InspNextPalette, () => s_palette = (s_palette + 1) % 17));
                        return d;
                    },
                });
            }
        }
        Sheets(ET.InspSpriteSheets, Game.Graphics.SpriteSheets, false);
        Sheets(ET.InspSceneSheets, Game.Graphics.BackgroundSheets, true);
        return rows;
    }

    private static List<Row> DataRows()
    {
        var rows = new List<Row>();
        foreach (var path in Definitions.Files.OrderBy(x => x))
        {
            var problems = Definitions.ProblemsOf(path);
            rows.Add(new Row
            {
                Text = System.IO.Path.GetFileName(path), Value = problems.Count == 0 ? "applied" : $"{problems.Count} problems",
                Color = problems.Count == 0 ? UiTheme.Ok : UiTheme.Bad, Key = path,
                Details = () =>
                {
                    var d = new Details { Title = System.IO.Path.GetFileName(path) };
                    d.Fields.Add(("file", path));
                    d.Fields.Add(("state", problems.Count == 0 ? "applied with no problem; read again whenever it changes" : string.Join("\n", problems)));
                    d.Actions.Add((ET.InspApplyData, Definitions.ReloadAll));
                    return d;
                },
            });
        }
        if (rows.Count == 0)
            rows.Add(new Row { Text = "no mod has JSON definitions (a mod's Data folder)", Color = UiTheme.Faint });
        return rows;
    }

    private static List<Row> NetRows()
    {
        var rows = new List<Row>();
        int n = 0;
        foreach (var s in GameNet.Instance.Sessions)
        {
            n++;
            var session = s;
            rows.Add(Header($"session {n}"));
            rows.Add(new Row
            {
                Text = s.IsConnected ? s.IsHost ? $"hosting on port {s.Port}" : "joined" : "not in a game", Value = $"{s.Peers.Count} players", Key = s,
                Details = () =>
                {
                    var d = new Details { Title = $"session {n}" };
                    d.Fields.Add(("sent / received", $"{session.BytesSent} / {session.BytesReceived} bytes"));
                    if (session.SimulatedLatency > 0)
                        d.Fields.Add(("simulated latency", $"{session.SimulatedLatency} ms"));
                    d.Fields.Add(("shared actors here", string.Join(", ", session.Remotes.Select(r => r.ToString()))));
                    return d;
                },
            });
            foreach (var peer in s.Peers)
                rows.Add(new Row { Text = $"{peer}{(peer == s.Me ? " (me)" : "")}", Value = peer.Ping < 0 ? "-" : $"{peer.Ping} ms", Key = peer });
        }
        if (rows.Count == 0)
            rows.Add(new Row { Text = "no network session", Color = UiTheme.Faint });
        return rows;
    }
}
