using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Engine.Settings;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host.Panel;

/// <summary>
/// What the panel beside the game shows (<see cref="SidePanel"/>), whatever its shape: the item on Y, the hearts, the magic and
/// the counters along its top; under them, where there is room, the items and Link's equipment, or the map.
/// </summary>
internal sealed class PanelPainter
{
    // The panel's design is this wide; the rest in the same units (p.S pixels each).
    private const float kWide = 620, kPad = 12, kStatus = 64, kTabs = 42, kGear = 40, kLeast = 110;

    private readonly List<(Rectangle Box, Action Do)> _touch = new();
    private bool _map, _wholeMap;

    /// <summary>The hearts and the counters fit in a panel of that size.</summary>
    public static bool Fits(Point size) => size.X > 0 && size.Y >= (kStatus + kPad) * size.X / kWide;

    /// <summary>Touched there (the panel's pixels): true when it did something.</summary>
    public bool Touch(Point at)
    {
        foreach (var (box, act) in _touch)
            if (box.Contains(at))
            {
                act();
                return true;
            }
        return false;
    }

    public void Draw(UiPainter p, bool playing)
    {
        _touch.Clear();
        p.S = p.Width / kWide;
        float S = p.S, pad = kPad * S;
        if (!playing)
        {
            float h = Math.Min(p.Height * 0.4f, 150 * S), wide = p.Logo(0, -2 * h, h);
            p.Logo((p.Width - wide) / 2, (p.Height - h) / 2, h);
            return;
        }
        float status = kStatus * S, rest = p.Height - status - 3 * pad;
        bool alone = rest < kLeast * S;
        Status(p, new Rectangle((int)pad, (int)(alone ? (p.Height - status) / 2 : pad), (int)(p.Width - 2 * pad), (int)status));
        if (alone)
            return;
        float y = status + 2 * pad, tab = (p.Width - 2 * pad) / 2;
        Tab(p, new Rectangle((int)pad, (int)y, (int)tab, (int)(kTabs * S)), EngineTexts.PanelItems, !_map, () => _map = false);
        Tab(p, new Rectangle((int)(pad + tab), (int)y, (int)tab, (int)(kTabs * S)), EngineTexts.PanelMap, _map, () => _map = true);
        y += (kTabs + kPad * 0.75f) * S;
        var page = new Rectangle((int)pad, (int)y, (int)(p.Width - 2 * pad), (int)(p.Height - pad - y));
        if (_map) Map(p, page);
        else Items(p, page);
    }

    private void Tab(UiPainter p, Rectangle r, string name, bool on, Action open)
    {
        p.Fill(r, on ? UiTheme.Bar : UiTheme.Row);
        p.TextCentered(name, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, on ? UiTheme.BarText : UiTheme.Dim);
        _touch.Add((r, open));
    }

    // ---------------------------------------------------------------- the hearts, the magic, the counters

    private static ItemRegistry Bag => ItemRegistry.Instance;

    private static void Status(UiPainter p, Rectangle r)
    {
        float S = p.S;
        var link = PlayerCharacter.Instance;
        var box = new Rectangle(r.X, r.Y, r.Height, r.Height);
        p.Fill(box, UiTheme.Value);
        p.Frame(box, UiTheme.Gold, Math.Max(1, (int)(2 * S)));
        var onY = ModItemRegistry.Instance.Equipped?.Icon ?? Bag.EquippedBottle?.Icon ?? Bag.Equipped?.Icon;
        p.Image(onY, 0, Within(box, 7 * S));

        // the hearts: two rows of ten, or of as many as it takes
        int hearts = Math.Max(1, link.MaxHealth / 8), row = Math.Max(10, (hearts + 1) / 2);
        int unit = Math.Max(1, (int)(Math.Min(21 * S, 210 * S / row) / 8)), side = unit * 8;
        int x0 = box.Right + (int)(12 * S);
        var color = HudDrawings.Instance.HeartColor;
        ModImage full = Bag.HeartIcon(color), empty = Bag.HeartIcon(color, false);
        for (int i = 0; i < hearts; i++)
        {
            var at = new Rectangle(x0 + i % row * side, r.Y + i / row * side, side, side);
            int left = link.Health - i * 8;
            p.Image(left > 4 ? full : empty, 0, at);
            if (left is > 0 and <= 4)
                p.DrawPixels(full.Pixels, new Rectangle(0, 0, 4, 8), at with { Width = side / 2 });
        }

        int high = (int)(12 * S), wide = (int)(210 * S);
        var bar = new Rectangle(x0, r.Bottom - high, wide, high);
        p.Fill(bar, UiTheme.BarBack);
        var inside = Within(bar, 2 * S);
        p.Fill(inside with { Width = (int)(inside.Width * Math.Clamp(link.Magic / (float)Math.Max(1, link.Limits.MaxMagic), 0, 1)) }, MagicColor);
        p.Frame(bar, UiTheme.PanelLine, Math.Max(1, (int)S));

        // the counters: two by two
        float cx = x0 + wide + 16 * S, cw = (r.Right - cx) / 2, ch = r.Height / 2f;
        void Counter(int i, ModImage icon, string number)
        {
            float x = cx + i % 2 * cw, y = r.Y + i / 2 * ch, size = 26 * S;
            p.Image(icon, 0, new Rectangle((int)x, (int)(y + (ch - size) / 2), (int)(size * 1.3f), (int)size));
            p.Text(number, x + size * 1.3f + 6 * S, y + (ch - p.LineHeight(UiTextSize.Large)) / 2, UiTheme.Text, UiTextSize.Large);
        }
        Counter(0, Bag.RupeeIcon, link.Rupees.ToString());
        Counter(1, Bag.BombIcon, link.Bombs.ToString());
        Counter(2, Bag.ArrowIcon, link.Arrows.ToString());
        if (Ram.link_num_keys != 0xff)   // (counted in the dungeons only)
            Counter(3, Bag.KeyIcon, link.Keys.ToString());
    }

    private static Color MagicColor => HudDrawings.Instance.MagicColor switch
    {
        MagicMeterColor.Blue => new Color(72, 128, 232), MagicMeterColor.Red => new Color(224, 64, 56), MagicMeterColor.Yellow => new Color(240, 208, 64),
        MagicMeterColor.Orange => new Color(240, 144, 48), _ => new Color(48, 200, 72),
    };

    private static Rectangle Within(Rectangle r, float by)
    {
        r.Inflate(-(int)by, -(int)by);
        return r;
    }

    // ---------------------------------------------------------------- the items

    private void Items(UiPainter p, Rectangle r)
    {
        float S = p.S;
        if (r.Height > (kGear + 150) * S)
        {
            Gear(p, new Rectangle(r.X, (int)(r.Bottom - kGear * S), r.Width, (int)(kGear * S)));
            r.Height -= (int)((kGear + kPad) * S);
        }
        var mods = ModItemRegistry.Instance.Owned;
        int count = Bag.YItems.Count + mods.Count;
        // as many a row as makes the squares the largest
        int columns = Enumerable.Range(5, Math.Max(1, count - 4)).MaxBy(n => Side(n, count));
        float Side(int n, int all) => Math.Min(r.Width / (float)n, r.Height / (float)((all + n - 1) / n));
        float side = Math.Min(Side(columns, count), 100 * S);
        int rows = (count + columns - 1) / columns;
        float x0 = r.X + (r.Width - side * columns) / 2, y0 = r.Y + (r.Height - side * rows) / 2;
        var equipped = Bag.Equipped;
        var ofMod = ModItemRegistry.Instance.Equipped;
        for (int i = 0; i < count; i++)
        {
            var box = Within(new Rectangle((int)(x0 + i % columns * side), (int)(y0 + i / columns * side), (int)side, (int)side), 2 * S);
            if (i >= Bag.YItems.Count)
            {
                var mine = mods[i - Bag.YItems.Count];
                Slot(p, box, mine.Icon, mine == ofMod, () => ModItemRegistry.Instance.Equip(mine));
                continue;
            }
            var item = Bag.YItems[i];
            if (!item.Has)
                p.Fill(box, UiTheme.Value);
            else if (item.YItem == ItemId.Bottle)
                Slot(p, box, (Bag.EquippedBottle ?? NextBottle(null)).Icon, item == equipped, () => NextBottle(Bag.EquippedBottle)?.Equip());
            else
                Slot(p, box, item.Icon, item == equipped, () => item.Equip());
        }
    }

    // The bottle after that one, round the four: touched again, the bottles come one after the other.
    private static Bottle NextBottle(Bottle now)
    {
        int from = now?.Number ?? 0;
        for (int i = 0; i < 4; i++)
            if (Bag.Bottles[(from + i) % 4] is { Content: not BottleContent.None } b)
                return b;
        return null;
    }

    private void Slot(UiPainter p, Rectangle box, ModImage icon, bool on, Action equip)
    {
        p.Fill(box, on ? UiTheme.CaseOn : UiTheme.Row);
        if (on)
            p.Frame(box, UiTheme.Gold, Math.Max(2, (int)(3 * p.S)));
        p.Image(icon, 0, Within(box, box.Width * 0.12f));
        _touch.Add((box, () =>
        {
            // as L and R do it in the game: Link free to act, the item on Y not in use
            if (!WorldRegistry.Instance.IsPlaying || (Ram.joypad1H_last & 0x40) != 0)
                return;
            equip();
            Ram.sound_effect_2 = 32;
        }));
    }

    private static void Gear(UiPainter p, Rectangle r)
    {
        var icons = Enum.GetValues<Equipment>().Where(e => e == Equipment.Armor || Bag.Level(e) != 0).Select(e => Bag[e].Icon)
            .Concat(Bag.Pendants.Where(d => d.Has).Select(d => d.Icon)).Concat(Bag.Crystals.Where(c => c.Has).Select(c => c.Icon)).ToList();
        p.Fill(r, UiTheme.Value);
        float each = Math.Min(r.Height, r.Width / (float)icons.Count), x = r.X + (r.Width - each * icons.Count) / 2;
        for (int i = 0; i < icons.Count; i++)
            p.Image(icons[i], 0, Within(new Rectangle((int)(x + i * each), r.Y, (int)each, r.Height), 3 * p.S));
    }

    // ---------------------------------------------------------------- the map

    private void Map(UiPainter p, Rectangle r)
    {
        p.Fill(r, UiTheme.Value);
        if (PanelMaps.DungeonFloor() is { } plan)
        {
            Dungeon(p, r, plan);
            return;
        }
        var (dark, at) = PanelMaps.Link();
        if (PanelMaps.World(dark) is not { } world)
            return;
        _touch.Add((r, () => _wholeMap = !_wholeMap));
        // the world as wide as the page around Link, or the whole of it
        const int kSide = PanelMaps.WorldSide;
        float scale = (_wholeMap ? Math.Min(r.Width, r.Height) : Math.Max(r.Width, r.Height)) / (float)kSide;
        int w = Math.Min(kSide, (int)(r.Width / scale)), h = Math.Min(kSide, (int)(r.Height / scale));
        var part = new Rectangle(Math.Clamp((int)(at?.X ?? 128) - w / 2, 0, kSide - w), Math.Clamp((int)(at?.Y ?? 128) - h / 2, 0, kSide - h), w, h);
        var shown = new Rectangle(0, 0, (int)(w * scale), (int)(h * scale));
        shown.Offset(r.Center.X - shown.Width / 2, r.Center.Y - shown.Height / 2);
        p.DrawPixels(world, part, shown, fill: true);
        p.Clip(shown);
        int X(float x) => (int)MathF.Round(shown.X + (x - part.X) * scale);
        int Y(float y) => (int)MathF.Round(shown.Y + (y - part.Y) * scale);
        if (SettingsStore.Current.MapFog)
            for (int s = 0; s < 64; s++)
                if (!GameMap.Instance.IsExplored((AreaId)(s | (dark ? 0x40 : 0))))
                {
                    int x = X(s % 8 * 32), y = Y(s / 8 * 32);
                    p.Fill(new Rectangle(x, y, X(s % 8 * 32 + 32) - x, Y(s / 8 * 32 + 32) - y), UiTheme.BarBack);
                }
        if (at is var (lx, ly))
            Head(p, X(lx), Y(ly));
        p.Clip(null);
    }

    private static uint[] s_head;
    private static int s_headOf = -1;

    // Link's own head where he is.
    private static void Head(UiPainter p, int x, int y)
    {
        if (s_headOf != LinkHeads.Mail)
            (s_headOf, s_head) = (LinkHeads.Mail, LinkHeads.Head(LinkHeads.Shown[0], LinkHeads.Mail, Config.Instance.LinkHairColor));
        int side = 16 * Math.Max(1, (int)MathF.Round(2 * p.S));
        float ring = side * 0.62f;
        p.Disc(new Vector2(x, y), ring, UiTheme.Gold);
        p.Disc(new Vector2(x, y), ring - Math.Max(2, 3 * p.S), UiTheme.Value);
        p.Pixels(16, 16, s_head, new Rectangle(x - side / 2, y - side / 2, side, side));
    }

    private static void Dungeon(UiPainter p, Rectangle r, PanelMaps.Plan plan)
    {
        float S = p.S, name = 70 * S;
        p.TextCentered(plan.Floor >= 0 ? EngineTexts.DungeonMapFloor.Format(plan.Floor + 1) : EngineTexts.DungeonMapBasement.Format(-plan.Floor),
            r.X + name / 2, r.Center.Y - p.LineHeight(UiTextSize.Large) / 2, UiTheme.Gold, UiTextSize.Large);
        int wide = Math.Max(5, plan.Rooms.Count == 0 ? 0 : plan.Rooms.Max(m => m.X) + 1), high = Math.Max(5, plan.Rooms.Count == 0 ? 0 : plan.Rooms.Max(m => m.Y) + 1);
        float side = Math.Min((r.Width - 2 * name) / wide, (r.Height - 2 * kPad * S) / high);
        float x0 = r.Center.X - side * wide / 2, y0 = r.Center.Y - side * high / 2;
        foreach (var room in plan.Rooms)
        {
            var box = Within(new Rectangle((int)(x0 + room.X * side), (int)(y0 + room.Y * side), (int)side, (int)side), S);
            p.Fill(box, room.Visited ? UiTheme.Bar : UiTheme.Row);
            if (room.Boss)
                p.Disc(box.Center.ToVector2(), side * 0.22f, UiTheme.Bad);
        }
        if (plan.Link is var (x, y))
        {
            var at = new Vector2(x0 + x * side, y0 + y * side);
            p.Disc(at, Math.Max(4 * S, side * 0.13f), UiTheme.Value);
            p.Disc(at, Math.Max(3 * S, side * 0.09f), UiTheme.RingColor);
        }
    }
}
