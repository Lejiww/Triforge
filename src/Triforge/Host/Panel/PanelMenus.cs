using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Settings;
using Triforge.Modding;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Host.Panel;

/// <summary>
/// The panel's third page: a menu of a mod's (any line of its page in the options that opens one in HD), kept there while the
/// game is played, or the list to choose it from. The screen is the mod's own, unchanged: it is made as the options make it.
/// </summary>
internal sealed class PanelMenus
{
    private const double kQuiet = 20;   // seconds without a touch before a page is made anew over what the player did there

    /// <summary>A menu that can be there: its name for the settings, the one the player reads, its mod's.</summary>
    internal sealed record Entry(string Id, string Name, string Of, Func<UiScreen> Make, bool Watches);

    private List<Entry> _all;
    private Entry _shown;       // the one made now (null: the list, or nothing)
    private bool _listed;
    private double _still, _age;
    private bool _touched;
    private int _state;

    // (the retro screens are the size of the game's picture and want its buttons: not those)
    private List<Entry> All => _all ??= ModLoader.MenuEntries.Where(m => m.Open == null)
        .Select(m => new Entry($"{m.Mod.Id}/{m.Label}", m.Label, m.Mod.Name, m.Build != null ? () => new ModMenuScreen(m.Build(), m.Mod) : () => m.OpenHd(), m.OpenHd != null))
        .Append(new Entry("/achievements", EngineTexts.PauseAchievements, "Triforge", () => new AchievementsScreen(), false)).ToList();

    private static DisplaySettings Set => SettingsStore.General.Display;

    private Entry Chosen => All.Find(e => e.Id == Set.PanelMenu);

    /// <summary>The page's name on its tab.</summary>
    public string Title => Chosen?.Name ?? EngineTexts.PanelMenus;

    /// <summary>The list to choose from is asked for, or left.</summary>
    public void Turn()
    {
        bool list = !_listed;
        Leave();
        if (list || Chosen == null)
            OpenList();
    }

    /// <summary>Nothing of it shows any more: its screen is closed.</summary>
    public void Leave()
    {
        if (_shown != null || _listed)
            UiScreens.CloseBeside();
        (_shown, _listed) = (null, false);
    }

    /// <summary>After the game's frames: the page's own update, with the finger on it.</summary>
    public void Update(double seconds, TouchPad.FingerState finger, float density)
    {
        if (!_listed && _shown == null)
        {
            if (Chosen is { } chosen) Open(chosen);
            else OpenList();
        }
        _age += seconds;
        _still = finger.Down ? 0 : _still + seconds;
        _touched |= finger.Down;
        if (!UiScreens.UpdateBeside(seconds, finger, density))
        {
            // it closed itself (its own Back, its key): there again, as when opened; one that cannot stay leaves the list
            var again = _shown;
            (_shown, _listed) = (null, false);
            if (again != null && _age > 0.5) Open(again);
            else OpenList();
            return;
        }
        // A screen made for a paused game reads some of it once, when it opens: made anew when Link has something new or
        // opened something, unless the player is using it. (Not for each room: making one may take it seconds of drawing.)
        if (_shown is not { Watches: true } || UiScreens.BesideCount != 1 || _touched && _still < kQuiet)
            return;
        int state = State();
        if (state != _state)
            Open(_shown);
    }

    private static int State()
    {
        var hash = new HashCode();
        for (int at = 0xf340; at < 0xf37c; at++)   // what Link has, but the bombs, the rupees, the hearts, the magic, the keys and the arrows
            if (at is not (0xf343 or >= 0xf360 and < 0xf36b or >= 0xf36d and < 0xf374 or >= 0xf375 and < 0xf379))
                hash.Add(Ram.g_ram[at]);
        // the chests and what else was taken in the rooms (as saved when Link leaves them) and on the overworld's screens
        for (int at = 0xf000; at < 0xf250; at += 2)
            hash.Add((Ram.g_ram[at] | Ram.g_ram[at + 1] << 8) & 0x0ff0);
        for (int at = 0xf280; at < 0xf300; at++)
            hash.Add(Ram.g_ram[at] & 0x40);
        return hash.ToHashCode();
    }

    private void Open(Entry entry)
    {
        (_shown, _listed, _still, _age, _touched, _state) = (entry, false, 0, 0, false, State());
        try { UiScreens.OpenBeside(entry.Make()); }
        catch (Exception ex)
        {
            ModLog.Write("ui", ModLogLevel.Error, $"{entry.Id} on the panel: {ex.Message}", ex.ToString());
            OpenList();
        }
    }

    private void OpenList()
    {
        (_shown, _listed) = (null, true);
        UiScreens.OpenBeside(new MenuList(All, Chosen, chosen =>
        {
            Set.PanelMenu = chosen.Id;
            SettingsStore.Save();
            _next = chosen;
        }));
    }

    private Entry _next;   // chosen in the list, which closes first

    /// <summary>After <see cref="Update"/>: what was chosen in the list takes its place.</summary>
    public void TakeChosen()
    {
        if (_next is not { } next)
            return;
        _next = null;
        Open(next);
    }

    /// <summary>The list of the menus, each with its mod.</summary>
    private sealed class MenuList(List<Entry> all, Entry chosen, Action<Entry> choose) : UiScreen
    {
        private readonly List<(Rectangle Box, Entry Entry)> _rows = new();
        private float _scroll, _most;

        public override bool ShowsGame => false;
        internal override bool TouchSized => true;

        public override void Update(UiInput input)
        {
            _scroll = Math.Clamp(_scroll - input.Drag, 0, _most);
            if (input.Click)
                foreach (var (box, entry) in _rows)
                    if (box.Contains(input.Mouse))
                    {
                        choose(entry);
                        return;
                    }
        }

        public override void Draw(UiPainter p)
        {
            float S = p.S, pad = 16 * S, row = 62 * S, line = p.LineHeight(UiTextSize.Large);
            p.Background();
            p.Text(EngineTexts.PanelChoose, pad, pad * 0.6f, UiTheme.Gold, UiTextSize.Large);
            int top = (int)(line + 1.4f * pad);
            var view = new Rectangle(0, top, p.Width, p.Height - top);
            _most = Math.Max(0, all.Count * row - view.Height);
            _scroll = Math.Min(_scroll, _most);
            _rows.Clear();
            p.Clip(view);
            float text = p.LineHeight(UiTextSize.Large);
            for (int i = 0; i < all.Count; i++)
            {
                var box = new Rectangle((int)pad, (int)(top + i * row - _scroll), (int)(p.Width - 2 * pad), (int)(row - 6 * S));
                if (box.Bottom < view.Y || box.Y > view.Bottom)
                    continue;
                bool on = all[i] == chosen;
                p.Fill(box, on ? UiTheme.Bar : UiTheme.Row);
                float y = box.Y + (box.Height - text) / 2, of = Math.Min(p.Measure(all[i].Of, UiTextSize.Normal).X, box.Width * 0.45f);
                p.Text(p.Ellipsis(all[i].Name, box.Width - of - 3 * pad, UiTextSize.Large), box.X + pad, y, on ? UiTheme.BarText : UiTheme.Text, UiTextSize.Large);
                p.TextRight(p.Ellipsis(all[i].Of, of + 1, UiTextSize.Normal), box.Right - pad, box.Y + (box.Height - p.LineHeight(UiTextSize.Normal)) / 2, on ? UiTheme.BarText : UiTheme.Dim, UiTextSize.Normal);
                _rows.Add((Rectangle.Intersect(box, view), all[i]));
            }
            p.Clip(null);
        }
    }
}
