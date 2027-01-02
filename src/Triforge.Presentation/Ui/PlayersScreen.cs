using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Settings;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Who's playing? Four places: whoever presses a button of their controller, or a key, comes in, with a Link of their color; L and R change
/// it, B leaves. Under them: play, one picture for all or a part for each, how two views are laid out, two players on one keyboard, and whether they can hurt each other. Nothing
/// changes in the game before Play; the first player's B goes back. The game may be opened to the other devices of the network (<see cref="NetParty"/>): their
/// players come in by themselves; or one of the network's is joined. In another device's game: who plays there. The players a mod has the computer play
/// have their places here, too, and nothing to change on them.
/// </summary>
internal sealed class PlayersScreen : UiScreen
{
    private const double kSettle = 0.35;   // seconds: the press that comes in does nothing more

    private enum Row { Play, Network, Join, Name, Screen, Views, SharedKeyboard, Hurt, GoTo, Map, Leave }

    private readonly List<Party.Seat> _seats;
    private readonly Dictionary<Party.Seat, Party.Seat> _was = new();   // those who play already: their own place, kept
    private readonly Rectangle[] _colors = new Rectangle[Party.Most], _leave = new Rectangle[Party.Most];
    private readonly List<Rectangle> _rows = new();
    private readonly List<(Rectangle Where, int Player)> _others = new();   // the names on the line "Go to a player"
    private int _to = -1;
    private Row _chosen;
    private double _joinedAt = double.NegativeInfinity, _saidUntil;
    private string _said;

    /// <summary>The players' map (the program's).</summary>
    internal static Func<UiScreen> Map;

    public PlayersScreen()
    {
        _seats = Party.Seats.Select(s => { var c = s.Copy(); _was[c] = s; return c; }).ToList();
        if (_seats.Count == 0)
            _seats.Add(new Party.Seat(Opener(), PlayerColors.InOrder[0]));
        else if (!Party.Several && !Guest)
            _seats[0].Device = Opener();   // (alone here, with others elsewhere: the one held now)
    }

    /// <summary>This device plays in another's game.</summary>
    private static bool Guest => NetParty.IsGuest;

    // The players of the other devices come and go by themselves, at any time.
    private void TakeFar()
    {
        if (Guest)
        {
            _seats.Clear();
            _seats.AddRange(Party.Seats);
            return;
        }
        _seats.RemoveAll(s => !s.IsHere && !Party.Seats.Contains(_was[s]));
        foreach (var far in Party.Seats)
        {
            if (far.IsHere)
                continue;
            var mine = _seats.Find(s => _was.TryGetValue(s, out var was) && was == far);
            if (mine == null)
            {
                if (_seats.Count == Party.Most)
                    _seats.RemoveAt(_seats.FindLastIndex(s => s.IsHere));   // (somebody was about to come in here: the place is taken)
                _was[mine = far.Copy()] = far;
                _seats.Add(mine);
            }
            (mine.Color, mine.Weak) = (far.Color, far.Weak);
        }
    }

    // Who opened it: the device used last.
    private static int Opener() => InputDevice.IsController ? Party.Last is >= 0 and < Party.Keyboard ? Party.Last : TouchPad.Shown ? Party.Touch : InputDevice.PadInUse : Party.Keyboard;

    internal override bool TouchSized => true;
    internal override bool TouchBack => true;
    internal override bool Alone => true;

    private bool Shared => _seats.Exists(s => s.Device is Party.LeftKeys or Party.RightKeys);

    private List<Row> Rows
    {
        get
        {
            if (Guest)
                return Others.Any() ? new() { Row.Play, Row.GoTo, Row.Map, Row.Leave } : new() { Row.Play, Row.Leave };
            var r = new List<Row> { Row.Play };
            if (Others.Any()) r.AddRange(new[] { Row.GoTo, Row.Map });
            if (NetParty.Now != null) r.Add(Row.Network);
            if (NetParty.Now is { State: NetState.Off or NetState.Refused } && !_seats.Exists(s => s.IsFar)) r.Add(Row.Join);
            if (NetParty.IsOpen) r.Add(Row.Name);   // (the one who joins has it on the next screen)
            int here = _seats.Count(s => s.IsHere);
            bool far = _seats.Exists(s => s.IsFar);
            if (far && here == 1)
            {
                r.Add(Row.Hurt);   // (each has a whole screen)
                return r;
            }
            if (!far) r.Add(Row.Screen);
            if (here < 3 && (far || !SettingsStore.General.Display.PlayersOneScreen)) r.Add(Row.Views);
            if (!OperatingSystem.IsAndroid()) r.Add(Row.SharedKeyboard);
            r.Add(Row.Hurt);
            return r;
        }
    }

    // Those of the game being played the one who asks can go to.
    private static IEnumerable<int> Others => Enumerable.Range(0, Party.Seats.Count).Where(i => Party.CanGoTo(Party.Asking, i) != CanGo.NotPlaying);

    private int To => Others.Contains(_to) ? _to : Others.First();

    // The line "Go to a player": left and right choose who, A goes; a name touched goes at once.
    private void GoTo(UiInput input, bool confirm, bool click)
    {
        var others = Others.ToList();
        int at = others.IndexOf(To);
        if (input.Left || input.Right)
            _to = others[(at + (input.Left ? others.Count - 1 : 1)) % others.Count];
        else if (click)
        {
            if (_others.FindIndex(o => o.Where.Contains(input.Mouse)) is >= 0 and var i)
                _to = _others[i].Player;
            else if (others.Count > 1)
                return;
        }
        else if (!confirm)
            return;
        if (input.Left || input.Right)
            return;
        int who = Party.Asking, to = To;
        UiScreens.CloseAll();
        Party.GoTo(who, to);
    }

    // The keyboard is the first player's because the screen was opened with it: with players on controllers, they may go and leave it to them.
    private bool KeyboardLeaves => !Guest && _seats.Count > 1 && _seats[0].Device == Party.Keyboard && _seats[1].IsHere;
    private bool _delete;

    private bool CanPlay => _seats.Count > 1 || Party.On || NetParty.IsOpen;

    public override void Update(UiInput input)
    {
        TakeFar();
        if (Guest)
        {
            UpdateGuest(input);
            return;
        }
        // a controller unplugged: its player's place is free
        _seats.RemoveAll(s => _seats.Count > 1 && !Party.IsThere(s.Device));
        if (Come())
            return;   // (that press is for nothing else)
        var rows = Rows;
        int cursor = Math.Max(0, rows.IndexOf(_chosen));   // (a row that went: the first)
        bool settled = Age - _joinedAt >= kSettle;

        // each one's own: their color, their way out, Start to play
        bool back = input.Back && !Devices().Any(d => (Party.Pressed(d) & Bit(SnesButton.B)) != 0);   // (the right mouse button)
        foreach (var s in _seats.ToArray())
        {
            int pressed = Party.Pressed(s.Device);
            if (pressed == 0 || !settled)
                continue;
            if ((pressed & (Bit(SnesButton.L) | Bit(SnesButton.R))) != 0)
                s.Color = PlayerColors.Next(_seats, s, (pressed & Bit(SnesButton.R)) != 0 ? 1 : -1);
            if ((pressed & Bit(SnesButton.Start)) != 0 && s.Device != Party.Keyboard && CanPlay)
            {
                Play();
                return;
            }
            if ((pressed & Bit(SnesButton.B)) != 0)
            {
                if (s == _seats[0]) back = true;
                else Leave(s);
            }
        }
        if (back)
        {
            Close();
            return;
        }
        if (input.Up) cursor = (cursor + rows.Count - 1) % rows.Count;
        if (input.Down) cursor = (cursor + 1) % rows.Count;

        bool delete = input.Keyboard.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Delete);
        if (delete && !_delete && KeyboardLeaves)
            Leave(_seats[0]);
        _delete = delete;

        bool click = false;
        if (input.MouseMoved || input.Click)
        {
            for (int i = 0; i < _rows.Count && i < rows.Count; i++)
                if (_rows[i].Contains(input.Mouse))
                    (cursor, click) = (i, input.Click);
            for (int i = 0; i < _seats.Count && input.Click; i++)
                if (!_seats[i].IsHere)
                    continue;
                else if (_colors[i].Contains(input.Mouse))
                {
                    _seats[i].Color = PlayerColors.Next(_seats, _seats[i], 1);
                    return;
                }
                else if (_leave[i].Contains(input.Mouse))
                {
                    Leave(_seats[i]);
                    return;
                }
        }
        var row = _chosen = rows[cursor];
        if (row == Row.Play)
        {
            if ((input.Confirm && settled || click) && CanPlay)
                Play();
        }
        else if (row == Row.GoTo)
            GoTo(input, input.Confirm && settled, click);
        else if (input.Confirm && settled || click || input.Left || input.Right)
            Change(row);
    }

    // In another's game: one's own color, back to it, or out of it.
    private void UpdateGuest(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.PrevTab || input.NextTab)
            NetParty.Now.ChangeColor(input.NextTab ? 1 : -1);
        var rows = Rows;
        int cursor = Math.Max(0, rows.IndexOf(_chosen));
        if (input.Up) cursor = (cursor + rows.Count - 1) % rows.Count;
        if (input.Down) cursor = (cursor + 1) % rows.Count;
        bool click = false;
        for (int i = 0; i < _rows.Count && i < rows.Count; i++)
            if (_rows[i].Contains(input.Mouse) && (input.MouseMoved || input.Click))
                (cursor, click) = (i, input.Click);
        _chosen = rows[cursor];
        int mine = _seats.FindIndex(s => s.IsHere);
        if (input.Click && mine >= 0 && _colors[mine].Contains(input.Mouse))
            NetParty.Now.ChangeColor(1);
        if (_chosen == Row.GoTo)
        {
            GoTo(input, input.Confirm && Age > kSettle, click);
            return;
        }
        if (!(input.Confirm && Age > kSettle || click))
            return;
        if (_chosen == Row.Map)
        {
            UiScreens.Open(Map());
            return;
        }
        UiScreens.CloseAll();
        if (_chosen == Row.Leave)
            NetParty.Now.Leave();
    }

    // What a player plays with, or who plays them elsewhere.
    private static string WithWhat(Party.Seat s) => s.IsHere ? NameOf(s.Device) : s.IsComputer && string.IsNullOrEmpty(s.Name) ? EngineTexts.PlayersComputer.Text : EngineTexts.PlayersOwnDevice.Format(s.Name);

    private static int Bit(SnesButton b) => 1 << InputBindings.BitOf(b);

    // The devices that are listened to here: every controller, the keyboard or its halves.
    private IEnumerable<int> Devices() => Enumerable.Range(0, Party.Touch + 1).Concat(Shared ? new[] { Party.LeftKeys, Party.RightKeys } : new[] { Party.Keyboard });

    // A button on a device nobody has: its player comes in.
    private bool Come()
    {
        bool came = false;
        foreach (int d in Devices())
        {
            if (!Party.Touched(d) || d == Party.Touch || _seats.Exists(s => s.Device == d))
                continue;
            if (_seats.Count == Party.Most)
                Say(EngineTexts.PlayersFull.Text);
            else
                Add(d);
            came = true;
        }
        return came;
    }

    private void Add(int device)
    {
        _seats.Add(new Party.Seat(device, PlayerColors.Free(_seats)));
        _joinedAt = Age;
    }

    private void Leave(Party.Seat s)
    {
        _seats.Remove(s);
        if (s.Device is Party.LeftKeys or Party.RightKeys && _seats.Find(o => o.Device is Party.LeftKeys or Party.RightKeys) is { } other)
            other.Device = Party.Keyboard;   // (the whole of it for the one left)
    }

    private void Say(string text) => (_said, _saidUntil) = (text, Age + 2.5);

    private void Change(Row row)
    {
        var general = SettingsStore.General;
        switch (row)
        {
            case Row.Network when NetParty.IsOpen:
                NetParty.Now.Close();
                break;
            case Row.Network:
                if (!NetParty.Now.Open())
                    Say(NetParty.Now.Why.FirstOrDefault() ?? "");
                break;
            case Row.Join:
                UiScreens.Open(new JoinScreen());
                break;
            case Row.Map:
                UiScreens.Open(Map());
                break;
            case Row.Name:
                NetParty.Now.AskName();
                break;
            case Row.Screen:
                general.Display.PlayersOneScreen = !general.Display.PlayersOneScreen;
                SettingsStore.Save();
                break;
            case Row.Views:
                general.Display.PlayersBeside = !general.Display.PlayersBeside;
                SettingsStore.Save();
                break;
            case Row.Hurt:
                general.Controls.PlayersHurt = !general.Controls.PlayersHurt;
                SettingsStore.Save();
                break;
            case Row.SharedKeyboard when Shared:
                foreach (var s in _seats.FindAll(s => s.Device == Party.RightKeys))
                    Leave(s);
                foreach (var s in _seats.FindAll(s => s.Device == Party.LeftKeys))
                    s.Device = Party.Keyboard;
                break;
            case Row.SharedKeyboard:
                var whole = _seats.Find(s => s.Device == Party.Keyboard);
                if (_seats.Count + (whole == null ? 2 : 1) > Party.Most)
                {
                    Say(EngineTexts.PlayersFull.Text);
                    break;
                }
                if (whole != null) whole.Device = Party.LeftKeys;
                else Add(Party.LeftKeys);
                Add(Party.RightKeys);
                UiScreens.Open(new HalfKeyboardScreen(_seats.Find(s => s.Device == Party.LeftKeys).Color, _seats[^1].Color));
                break;
        }
    }

    private void Play()
    {
        Party.Set(_seats.Select(s =>
        {
            if (!_was.TryGetValue(s, out var place))
                return s;
            (place.Device, place.Color) = (s.Device, s.Color);
            return place;
        }));
        UiScreens.CloseAll();
    }

    // ---- The picture ----

    /// <summary>What a player plays with, in words.</summary>
    internal static string NameOf(int device) => device switch
    {
        Party.Touch => EngineTexts.PlayersTouch.Text,
        Party.Keyboard => TvRemote.InHand ? EngineTexts.PlayersRemote.Text : EngineTexts.PlayersKeyboard.Text,
        Party.Everything => EngineTexts.PlayersThisDevice.Text,
        Party.LeftKeys => EngineTexts.PlayersKeysLeft.Text,
        Party.RightKeys => EngineTexts.PlayersKeysRight.Text,
        _ => InputDevice.MakeOf(device) is { } make ? EngineTexts.PlayersPadOf.Format(make) : EngineTexts.PlayersPad.Text,
    };

    public override void Draw(UiPainter p)
    {
        float S = p.S, gap = 12 * S, small = p.LineHeight(UiTextSize.Small), normal = p.LineHeight(UiTextSize.Normal);
        float w = Math.Min(p.Width - 24 * S, 1120 * S), pad = Math.Min(26 * S, w * 0.03f);
        var rows = Rows;
        bool narrow = (w - 2 * pad - 3 * gap) / 4 < 150 * S;   // (a phone held upright: two by two)
        int across = narrow ? 2 : 4;
        float rowH = normal + 16 * S, rowGap = 6 * S, foot = p.Touching ? UiScreens.BackRoom * S : small + 16 * S;
        float titleH = UiStyle.Classic ? p.LineHeight(UiTextSize.Title) : small + 6 * S, rowsH = rows.Count * (rowH + rowGap) + 6 * S;
        float room = p.Height - 16 * S - 2 * pad - titleH - 14 * S - rowsH - foot;
        int downs = Party.Most / across;
        // (a low screen, a phone held sideways: no room for the players above the rows, they are beside them)
        bool beside = !narrow && room < 28 * S + normal + 3 * (small + 10 * S);
        if (beside)
        {
            (across, downs, gap, pad) = (1, Party.Most, 8 * S, Math.Min(pad, 14 * S));
            room = p.Height - 16 * S - 2 * pad - titleH - 14 * S - foot;
            rowH = Math.Min(rowH, room / Math.Max(1, rows.Count) - rowGap);
            rowsH = 0;
        }
        float cardH = Math.Clamp((room - gap * (downs - 1)) / downs, 60 * S, beside ? small + normal + 40 * S : 318 * S * p.TextZoom);
        float h = 2 * pad + titleH + 14 * S + downs * cardH + (downs - 1) * gap + rowsH + foot;
        var box = new Rectangle((int)((p.Width - w) / 2), (int)Math.Max(8 * S, (p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.6f);
        p.Panel(box, UiMetal.Gold);
        float x = box.X + pad, y = box.Y + pad, inner = w - 2 * pad;

        p.Title(EngineTexts.PlayersTitle, box, x, y, inner, UiTextSize.Title, UiTheme.Section);
        float titleW = UiStyle.Classic ? p.Measure(EngineTexts.PlayersTitle, UiTextSize.Title).X + 24 * S : 0;
        string sub = Guest ? EngineTexts.NetGame.Format(NetParty.Now.HostName) : _said != null && Age < _saidUntil ? _said : (_seats.Count < Party.Most ? EngineTexts.PlayersEach : EngineTexts.PlayersFull).Text;
        p.TextRight(p.Ellipsis(sub, inner - titleW, UiTextSize.Small), x + inner, y + titleH - small - 4 * S, UiTheme.Dim, UiTextSize.Small);
        y += titleH + 14 * S;

        float cardW = beside ? inner * 0.32f : (inner - gap * (across - 1)) / across, rowsW = inner;
        for (int i = 0; i < Party.Most; i++)
        {
            var r = new Rectangle((int)(x + i % across * (cardW + gap)), (int)(y + i / across * (cardH + gap)), (int)cardW, (int)cardH);
            if (i < _seats.Count && beside) LowCard(p, r, i);
            else if (i < _seats.Count) Card(p, r, i);
            else if (beside)
            {
                // (the places nobody has make one: how to come in needs the room)
                r.Height = (int)((Party.Most - i) * (cardH + gap) - gap);
                Free(p, r, i);
                break;
            }
            else Free(p, r, i);
        }
        if (beside)
            (x, rowsW) = (x + cardW + 14 * S, inner - cardW - 14 * S);
        else
            y += downs * cardH + (downs - 1) * gap + 14 * S;

        _rows.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            var r = new Rectangle((int)x, (int)y, (int)rowsW, (int)rowH);
            _rows.Add(r);
            DrawRow(p, r, rows[i], i == Math.Max(0, rows.IndexOf(_chosen)));
            y += rowH + rowGap;
        }
        var hints = new[] { (EngineTexts.KeysUpDown.Text, EngineTexts.HintChoose.Text), (EngineTexts.KeysLeftRight.Text, EngineTexts.HintChange.Text),
            (EngineTexts.KeysTab.Text, EngineTexts.PlayersMyColor.Text), (EngineTexts.KeysConfirm.Text, EngineTexts.HintSelect.Text), (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) };
        if (Guest)
            hints = hints.Where((_, i) => i != 1 || _chosen == Row.GoTo).ToArray();
        p.Hints(box.Center.X - p.HintsWidth(hints) / 2, box.Bottom - pad - small + 6 * S, hints);
    }

    private void DrawRow(UiPainter p, Rectangle r, Row row, bool chosen)
    {
        float S = p.S, ty = r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, side = 20 * S;
        if (row is Row.Join or Row.Leave or Row.Name or Row.Map)
        {
            p.RingedLine(r, chosen);
            p.Text(p.Ellipsis((row == Row.Join ? EngineTexts.PlayersJoin : row == Row.Name ? EngineTexts.NetMyName : row == Row.Map ? EngineTexts.PlayersOnMap : EngineTexts.NetLeave).Text, r.Width - 2 * side, UiTextSize.Normal), r.X + side, ty, UiTheme.Text);
            if (row != Row.Leave)
                p.TextRight(row == Row.Name ? NetParty.Now.MyName + "   >" : ">", r.Right - side, ty, UiTheme.Dim);
            return;
        }
        if (row == Row.Play)
        {
            string text = Guest ? EngineTexts.NetBackToGame.Text : _seats.Count > 1 ? EngineTexts.PlayersPlay.Format(_seats.Count)
                : (NetParty.IsOpen ? EngineTexts.PlayersPlayOpen : Party.On ? EngineTexts.PlayersAlone : EngineTexts.PlayersNeedTwo).Text;
            if (chosen && (CanPlay || !UiStyle.Classic)) p.Chosen(r);
            else p.RingedOver(r, chosen, !CanPlay ? UiTheme.Value : UiTheme.Switch);
            p.TextCentered(p.Ellipsis(text, r.Width - 2 * side, UiTextSize.Normal), r.Center.X, ty, !CanPlay ? UiTheme.Dim : chosen ? UiTheme.ChosenInk : UiTheme.Text);
            return;
        }
        if (row == Row.GoTo)
        {
            p.RingedLine(r, chosen);
            _others.Clear();
            float end = r.Right - 6 * S;
            int to = To;
            var all = Others.Reverse().ToList();
            float most = r.Width * 0.62f / all.Count - 6 * S;   // (three long names: each its part)
            foreach (int i in all)
            {
                string who = p.Ellipsis(Party.TitleOf(i), most - 28 * S, UiTextSize.Small);
                float w = p.Measure(who, UiTextSize.Small).X + 28 * S;
                var b = new Rectangle((int)(end - w), (int)(r.Y + 6 * S), (int)w, (int)(r.Height - 12 * S));
                _others.Add((b, i));
                p.Fill(b, chosen && i == to ? UiTheme.Gold : UiTheme.Value);
                p.Fill(new Rectangle(b.X, b.Bottom - (int)(3 * S), b.Width, (int)(3 * S)), PlayerColors.Of(Party.ColorOf(i)));
                p.TextCentered(who, b.Center.X, b.Y + (b.Height - p.LineHeight(UiTextSize.Small)) / 2, chosen && i == to ? UiTheme.ChosenInk : UiTheme.Text, UiTextSize.Small);
                end -= w + 6 * S;
            }
            p.Text(p.Ellipsis(EngineTexts.PlayersGoTo, end - r.X - side - 8 * S, UiTextSize.Normal), r.X + side, ty, UiTheme.Text);
            return;
        }
        var general = SettingsStore.General;
        var (name, no, yes, on) = row switch
        {
            Row.Network => (EngineTexts.PlayersNetwork, EngineTexts.OptionsOff, EngineTexts.OptionsOn, NetParty.IsOpen),
            Row.Screen => (EngineTexts.PlayersScreen, EngineTexts.PlayersSplit, EngineTexts.PlayersTogether, general.Display.PlayersOneScreen),
            Row.Views => (EngineTexts.PlayersViews, EngineTexts.PlayersAbove, EngineTexts.PlayersBeside, general.Display.PlayersBeside),
            Row.SharedKeyboard => (EngineTexts.PlayersShared, EngineTexts.OptionsOff, EngineTexts.OptionsOn, Shared),
            _ => (EngineTexts.PlayersHurt, EngineTexts.OptionsOff, EngineTexts.OptionsOn, general.Controls.PlayersHurt),
        };
        p.RingedLine(r, chosen);
        float right = r.Right - 6 * S;
        foreach (var (text, isIt) in new[] { (yes, on), (no, !on) })   // the two answers, the one it is lit
        {
            float w = p.Measure(text, UiTextSize.Small).X + 28 * S;
            var b = new Rectangle((int)(right - w), (int)(r.Y + 6 * S), (int)w, (int)(r.Height - 12 * S));
            bool gold = isIt && UiStyle.Classic, off = isIt && text == EngineTexts.OptionsOff.Text;   // (the new style: as the options' answers, green says on)
            p.Fill(b, gold ? UiTheme.Gold : !isIt ? UiTheme.Value : off ? UiTheme.PanelLine : UiTheme.CaseOn);
            p.TextCentered(text, b.Center.X, b.Y + (b.Height - p.LineHeight(UiTextSize.Small)) / 2, gold ? UiTheme.ChosenText : isIt ? UiTheme.Text : UiTheme.Dim, UiTextSize.Small);
            right -= w + 6 * S;
        }
        p.Text(p.Ellipsis(name, right - r.X - side - 8 * S, UiTextSize.Normal), r.X + side, ty, UiTheme.Text);
    }

    // A player's place: who, their Link in their color, what they play with, the buttons of their own controller.
    private void Card(UiPainter p, Rectangle r, int i)
    {
        var s = _seats[i];
        float S = p.S, small = p.LineHeight(UiTextSize.Small), normal = p.LineHeight(UiTextSize.Normal);
        var color = PlayerColors.Of(s.Color);
        p.Fill(r, UiTheme.Row);
        p.Fill(new Rectangle(r.X, r.Y, r.Width, (int)(6 * S)), color);
        if (s.Device == Party.Last && Age - _joinedAt < 0.5 && i == _seats.Count - 1)
            p.Frame(r, color, Math.Max(2, (int)(3 * S)));
        float y = r.Y + 14 * S;
        p.TextCentered(EngineTexts.PlayersPlayer.Format(i + 1), r.Center.X, y, UiTheme.Text);
        y += normal + 4 * S;
        float bottom = r.Bottom - 10 * S, line = small + 10 * S;
        bool own = Guest ? s.IsHere : s.IsHere && Party.IsThere(s.Device), leaves = (i > 0 || KeyboardLeaves) && r.Height > 180 * S && own && !Guest;
        float under = 3 * line;   // (the last line is kept on the first player's card too: the four are alike)
        float portrait = bottom - under - y;
        if (portrait > 26 * S)
        {
            var size = LinkHeads.BodySize;
            var px = LinkHeads.Body(2, p.Time, 0, 0, LinkColors.ClothesChosen, Config.Instance?.LinkHairColor ?? -1);
            for (int k = 0; k < px.Length; k++)
                px[k] = px[k] >> 24 < 128 ? px[k] : PlayerColors.Tint(px[k], s.Color);
            p.Pixels(size.X, size.Y, px, new Rectangle(r.X, (int)y, r.Width, (int)portrait));
        }
        y = bottom - under;
        p.TextCentered(p.Ellipsis(WithWhat(s), r.Width - 12 * S, UiTextSize.Small), r.Center.X, y + 4 * S, UiTheme.HelpText, UiTextSize.Small);
        y += line;
        // the color, between the buttons that change it
        string name = PlayerColors.NameOf(s.Color);
        float nameW = p.Measure(name, UiTextSize.Small).X, cy = y + line / 2;
        if (!own)
        {
            (_colors[i], _leave[i]) = (Rectangle.Empty, Rectangle.Empty);
            p.TextCentered(name, r.Center.X, cy - small / 2, PlayerColors.Text(s.Color), UiTextSize.Small);
            if (s.Weak)
                p.TextCentered(p.Ellipsis(EngineTexts.NetWeak.Format(s.Name), r.Width - 12 * S, UiTextSize.Small), r.Center.X, y + line, UiTheme.Dim, UiTextSize.Small);
            else if (s.IsComputer && !string.IsNullOrEmpty(s.Name))
                p.TextCentered(p.Ellipsis(EngineTexts.PlayersComputer, r.Width - 12 * S, UiTextSize.Small), r.Center.X, y + line, UiTheme.Dim, UiTextSize.Small);
            return;
        }
        float lw = Button(p, s.Device, SnesButton.L, 0, 0, false), rw = Button(p, s.Device, SnesButton.R, 0, 0, false);
        float all = lw + rw + nameW + 24 * S, x = r.Center.X - all / 2;
        Button(p, s.Device, SnesButton.L, x, cy, true);
        p.Text(name, x + lw + 12 * S, cy - small / 2, PlayerColors.Text(s.Color), UiTextSize.Small);
        Button(p, s.Device, SnesButton.R, x + lw + nameW + 24 * S, cy, true);
        _colors[i] = new Rectangle(r.X, (int)y, r.Width, (int)line);
        y += line;
        if (!leaves)
        {
            _leave[i] = Rectangle.Empty;
            return;
        }
        // (the first one's own button closes the screen: the mouse, or Delete)
        float bw = i == 0 ? KeyCap(p, "Del", 0, 0, false) : Button(p, s.Device, SnesButton.B, 0, 0, false), tw = p.Measure(EngineTexts.PlayersLeave, UiTextSize.Small).X;
        x = r.Center.X - (bw + 8 * S + tw) / 2;
        cy = y + line / 2;
        if (i == 0) KeyCap(p, "Del", x, cy, true);
        else Button(p, s.Device, SnesButton.B, x, cy, true);
        p.Text(EngineTexts.PlayersLeave, x + bw + 8 * S, cy - small / 2, UiTheme.Dim, UiTextSize.Small);
        _leave[i] = new Rectangle(r.X, (int)y, r.Width, (int)line);
    }

    // The same on a low screen, two lines beside their Link: who and what they play with, then their color.
    private void LowCard(UiPainter p, Rectangle r, int i)
    {
        var s = _seats[i];
        float S = p.S, small = p.LineHeight(UiTextSize.Small), normal = p.LineHeight(UiTextSize.Normal), bar = 6 * S;
        bool own = Guest ? s.IsHere : s.IsHere && Party.IsThere(s.Device);
        p.Fill(r, UiTheme.Row);
        p.Fill(new Rectangle(r.X, r.Y, (int)bar, r.Height), PlayerColors.Of(s.Color));
        var size = LinkHeads.BodySize;
        var px = LinkHeads.Body(2, p.Time, 0, 0, LinkColors.ClothesChosen, Config.Instance?.LinkHairColor ?? -1);
        for (int k = 0; k < px.Length; k++)
            px[k] = px[k] >> 24 < 128 ? px[k] : PlayerColors.Tint(px[k], s.Color);
        float side = r.Height - 12 * S, x = r.X + bar + side + 8 * S, right = r.Right - 12 * S;
        p.Pixels(size.X, size.Y, px, new Rectangle((int)(r.X + bar + 4 * S), (int)(r.Y + 6 * S), (int)side, (int)side));

        float y = r.Y + (r.Height - normal - small - 6 * S) / 2;
        string who = EngineTexts.PlayersPlayer.Format(i + 1);
        float whoW = p.Measure(who, UiTextSize.Normal).X + 12 * S;
        p.Text(who, x, y, UiTheme.Text);
        p.TextRight(p.Ellipsis(WithWhat(s), right - x - whoW, UiTextSize.Small), right, y + normal - small - 2 * S, UiTheme.HelpText, UiTextSize.Small);
        y += normal + 6 * S;
        string name = PlayerColors.NameOf(s.Color);
        (_colors[i], _leave[i]) = (Rectangle.Empty, Rectangle.Empty);
        if (!own)
        {
            p.Text(p.Ellipsis(s.Weak ? EngineTexts.NetWeak.Format(s.Name) : name, right - x, UiTextSize.Small), x, y, s.Weak ? UiTheme.Dim : PlayerColors.Text(s.Color), UiTextSize.Small);
            return;
        }
        float cy = y + small / 2, lw = Button(p, s.Device, SnesButton.L, x, cy, true), nameW = p.Measure(name, UiTextSize.Small).X;
        p.Text(name, x + lw + 12 * S, y, PlayerColors.Text(s.Color), UiTextSize.Small);
        float end = x + lw + nameW + 24 * S;
        end += Button(p, s.Device, SnesButton.R, end, cy, true);
        _colors[i] = new Rectangle((int)x, r.Y, (int)(end - x), r.Height);
        float bw = i == 0 ? KeyCap(p, "Del", 0, 0, false) : Button(p, s.Device, SnesButton.B, 0, 0, false), leaveW = bw + 8 * S + p.Measure(EngineTexts.PlayersLeave, UiTextSize.Small).X;
        if (i == 0 && !KeyboardLeaves || Guest || end + 16 * S + leaveW > right)
            return;
        if (i == 0) KeyCap(p, "Del", right - leaveW, cy, true);
        else Button(p, s.Device, SnesButton.B, right - leaveW, cy, true);
        p.TextRight(EngineTexts.PlayersLeave, right, y, UiTheme.Dim, UiTextSize.Small);
        _leave[i] = new Rectangle((int)(right - leaveW), r.Y, (int)leaveW, r.Height);
    }

    // A place nobody has: what to do to come in, on the first of them.
    private void Free(UiPainter p, Rectangle r, int i)
    {
        float S = p.S, small = p.LineHeight(UiTextSize.Small), normal = p.LineHeight(UiTextSize.Normal);
        bool next = i == _seats.Count && !Guest;
        p.Fill(r, next ? UiTheme.Value : UiTheme.BarBack);
        p.Frame(r, next ? UiTheme.KeyCapLine : UiTheme.SectionLine, Math.Max(1, (int)(2 * S)));
        if (!next)
        {
            p.TextCentered(EngineTexts.PlayersFree, r.Center.X, r.Center.Y - small / 2, UiTheme.Faint, UiTextSize.Small);
            return;
        }
        string how = NetParty.IsOpen ? EngineTexts.PlayersPressNet.Text : _seats.Exists(s => s.Device >= Party.Keyboard) || OperatingSystem.IsAndroid() ? EngineTexts.PlayersPress.Text : EngineTexts.PlayersPressAny.Text;
        var lines = p.Wrap(how, r.Width - 24 * S, UiTextSize.Small);
        int most = Math.Max(1, (int)((r.Height - 12 * S - normal - 8 * S) / small));
        if (lines.Count > most)
            lines = lines.Take(most - 1).Append(p.Ellipsis(string.Join(" ", lines.Skip(most - 1)), r.Width - 24 * S, UiTextSize.Small)).ToList();
        float h = normal + 8 * S + lines.Count * small, y = r.Center.Y - h / 2;
        p.TextCentered(EngineTexts.PlayersPlayer.Format(i + 1), r.Center.X, y, UiTheme.Text);
        y += normal + 8 * S;
        foreach (var l in lines)
        {
            p.TextCentered(l, r.Center.X, y, UiTheme.HelpText, UiTextSize.Small);
            y += small;
        }
    }

    // One of the menus' buttons as that player's own device has it; its width.
    private static float Button(UiPainter p, int device, SnesButton b, float x, float cy, bool draw)
    {
        if (device is Party.LeftKeys or Party.RightKeys)
            return KeyCap(p, HalfKeys.NameOf(HalfKeys.Of(device == Party.RightKeys)[(int)b]), x, cy, draw);
        if (device == Party.Everything)
            device = InputDevice.IsController ? InputDevice.PadInUse : TouchPad.Shown ? Party.Touch : Party.Keyboard;
        if (device == Party.Keyboard)
            return KeyCap(p, b switch { SnesButton.L => TvRemote.InHand ? "<<" : "Q", SnesButton.R => TvRemote.InHand ? ">>" : "E", _ => TvRemote.InHand ? EngineTexts.HintBack.Text : "Esc" }, x, cy, draw);
        return p.ControllerGlyph(InputBindings.InMenus(keyboard: false)[(int)b], InputDevice.StyleOfDevice(device), x, cy, draw);
    }

    private static float KeyCap(UiPainter p, string name, float x, float cy, bool draw) =>
        draw ? p.Key(name, x, cy - p.LineHeight(UiTextSize.Small) / 2) : p.Measure(name, UiTextSize.Small).X + 16 * p.S;
}
