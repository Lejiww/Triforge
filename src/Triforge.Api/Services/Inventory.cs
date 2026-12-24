using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A page of the inventory made by a mod (a tracker, the dungeons' keys, a quest log...): the mod draws
/// it as it likes (texts, its pictures, the game's icons through <see cref="ItemRegistry"/>) in the rectangle it is given.
/// Added with <see cref="Inventory.AddPage"/>; the engine turns the pages with L / R in the game's item menu (its own
/// page first), and a mod's screen that replaces that menu shows them too through <see cref="Inventory.Pages"/>.
/// <code>
/// using Microsoft.Xna.Framework;
/// using Triforge.Presentation.Ui;
///
/// sealed class MyPage : InventoryPage
/// {
///     public override string Title => "Quests";
///     public override void Draw(UiPainter p, Rectangle area) =>
///         p.Text("Find the three pendants", area.X + 10 * p.S, area.Y + 10 * p.S, UiTheme.Text);
/// }
/// </code>
/// and, in the mod's Load:
/// <code>
/// Game.Items.Inventory.AddPage(new MyPage());
/// </code>
/// </summary>
public abstract class InventoryPage
{
    /// <summary>The page's name, shown with the pagination.</summary>
    public abstract string Title { get; }

    /// <summary>Whether the page is in the inventory now (asked each time the pages are counted).</summary>
    public virtual bool IsShown => true;

    /// <summary>
    /// Each game frame the page is shown, with the buttons pressed this frame and held: L / R (the pages) and Start
    /// (closes the menu) are the engine's, the others the page's (a cursor, a scroll...).
    /// </summary>
    public virtual void Update(Buttons pressed, Buttons held) { }

    /// <summary>The page drawn in <paramref name="area"/> (window pixels), over the menu's background.</summary>
    public abstract void Draw(Presentation.Ui.UiPainter p, Rectangle area);
}

/// <summary>
/// The inventory's pages: the game's own (its item menu) and the mods' (<see cref="InventoryPage"/>).
/// With a mod's page, L / R turn them in the game's item menu, shown at the top of the menu with the buttons'
/// pictures and a mark per page, and each turn slides the pages. A mod that replaces the item menu reads
/// <see cref="Pages"/> and turns them its own way (<see cref="DrawPagination"/> draws the same marks).
/// </summary>
public sealed partial class Inventory
{
    /// <summary>The one Inventory (<c>Game</c> gives it).</summary>
    internal static readonly Inventory Instance = new();

    private Inventory() { }

    private readonly List<InventoryPage> s_pages = new();

    /// <summary>A mod's page added after the others (the game's own page is always first).</summary>
    public void AddPage(InventoryPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        lock (s_pages)
        {
            if (s_pages.Count == 0)
                HudDrawings.Instance.Add(DrawInGameMenu);
            s_pages.Add(page);
        }
    }

    /// <summary>The mods' pages in the inventory now, in their order (a page whose IsShown throws is left out).</summary>
    public IReadOnlyList<InventoryPage> Pages
    {
        get
        {
            var list = new List<InventoryPage>();
            lock (s_pages)
                foreach (var page in s_pages)
                {
                    bool on;
                    try { on = page.IsShown; }
                    catch { on = false; }
                    if (on)
                        list.Add(page);
                }
            return list;
        }
    }

    /// <summary>
    /// How far the game's item menu moves each frame as it opens and closes, in pixels: 8 is the game's, 232 at once (with the cursor's sound).
    /// 0: the game's own.
    /// </summary>
    public int MenuSpeed
    {
        get => ModHost.Menus.MenuStep;
        set => ModHost.Menus.MenuStep = value is >= 0 and <= 232 ? value : throw new ArgumentOutOfRangeException(nameof(value), value, "0-232 pixels a frame");
    }

    /// <summary>
    /// The frames between two beeps when Link has few hearts left (the game: 32, up to 255), 0: no beep; null: the
    /// game's, or none if the player's options say so.
    /// </summary>
    public int? HeartBeep
    {
        get => ModHost.Menus.HeartBeep < 0 ? null : ModHost.Menus.HeartBeep;
        set => ModHost.Menus.HeartBeep = value is null ? -1 : value is >= 0 and <= 255 ? value.Value : throw new ArgumentOutOfRangeException(nameof(value), value, "0-255 frames");
    }

    /// <summary>
    /// L and R take the item before and after the one held, while Link walks: true, whatever the player's options say;
    /// false, never, and no item can be put on L, R nor X; null, as the options say ("Items on L and R").
    /// </summary>
    public bool? SwapWithShoulders
    {
        get => ModHost.Menus.LRSwapItems;
        set => ModHost.Menus.LRSwapItems = value;
    }

    /// <summary>The title of the game's own page (the item menu) in a pagination.</summary>
    public string GamePageTitle => "Items";

    // ---------------------------------------------------------------- the game's item menu

    private int s_page, s_from;            // the page shown (0: the game's) and the one before the last turn
    private long s_turnedAt;               // Stopwatch time of the last turn
    private int s_turn = 1;                // its way: +1 (R) or -1 (L)
    private bool s_lrClean;                // ItemSwitchLR: L / R held with nothing else pressed yet
    private const double TurnTime = 0.22;

    private double SinceTurn => (System.Diagnostics.Stopwatch.GetTimestamp() - s_turnedAt) / (double)System.Diagnostics.Stopwatch.Frequency;

    // Hud_Init: the menu opens on the game's page.
    internal void OnMenuOpen()
    {
        s_page = s_from = 0;
        s_turnedAt = 0;
    }

    /// <summary>
    /// Hud_NormalMenu (and the bottles' menu, the menu with no item), before the game reads the buttons: L / R turn the pages (with ItemSwitchLR, where L / R hold
    /// items, a press of L or R alone, on its release); on a mod's page the game's menu waits (Start still closes
    /// it). True when the game's menu must not read the buttons this frame.
    /// </summary>
    internal bool MenuInput(bool lrHoldItems)
    {
        var pages = Pages;
        if (pages.Count == 0)
        {
            s_page = 0;
            return false;
        }
        if (s_page > pages.Count)
            s_page = 0;
        Buttons held = ModHooks.HeldButtons, pressed = held & ~ModHooks.RawPrevious, released = ModHooks.RawPrevious & ~held;
        int turn = 0;
        if (!lrHoldItems)
            turn = ((pressed & Buttons.R) != 0 ? 1 : 0) - ((pressed & Buttons.L) != 0 ? 1 : 0);
        else
        {
            if ((pressed & (Buttons.L | Buttons.R)) != 0)
                s_lrClean = (held & ~(Buttons.L | Buttons.R)) == 0;
            else if ((pressed & ~(Buttons.L | Buttons.R)) != 0)
                s_lrClean = false;
            if (s_lrClean && (released & (Buttons.L | Buttons.R)) != 0 && (held & (Buttons.L | Buttons.R)) == 0)
            {
                turn = (released & Buttons.R) != 0 ? 1 : -1;
                s_lrClean = false;
            }
        }
        if (turn != 0)
        {
            int n = pages.Count + 1;
            s_from = s_page;
            s_page = ((s_page + turn) % n + n) % n;
            s_turn = turn;
            s_turnedAt = System.Diagnostics.Stopwatch.GetTimestamp();
            ZeldaGame.Ram.sound_effect_2 = 32;   // the game's sound of a cursor's move
            return true;
        }
        if (s_page == 0)
            return false;
        if ((pressed & Buttons.Start) != 0)
            return false;   // the game closes its menu (on its own page again next time)
        try { pages[s_page - 1].Update(pressed, held); }
        catch (Exception ex) { Fail(pages[s_page - 1], "Update", ex); }
        return true;
    }

    // The menu down and waiting: Hud_NormalMenu (4), the bottles' menu (10), with no item Hud_ChooseNextMode (3).
    private bool MenuOpen =>
        WorldRegistry.Instance.Module == GameModule.Interface && ZeldaGame.Ram.submodule_index == 1 && ZeldaGame.Ram.overworld_map_state is 3 or 4 or 10;

    private void DrawInGameMenu(Presentation.Ui.UiPainter p)
    {
        if (!MenuOpen)
            return;
        var pages = Pages;
        if (pages.Count == 0)
            return;
        if (s_page > pages.Count)
            s_page = 0;
        float u = p.GameScale;   // a game pixel
        var top = p.GamePoint(0, 0);
        var view = new Rectangle((int)top.X, (int)top.Y, (int)(256 * u), (int)(224 * u));
        var area = new Rectangle(view.X, (int)(view.Y + 16 * u), view.Width, (int)(view.Height - 16 * u));

        // the pages sliding: the one coming in from the side of the turn, the one before going out the other side
        double t = Math.Clamp(SinceTurn / TurnTime, 0, 1);
        float ease = 1 - (float)Math.Pow(1 - t, 3);
        p.Clip(view);
        if (t < 1 && s_from > 0 && s_from <= pages.Count)
            DrawPage(p, pages[s_from - 1], Shift(area, -s_turn * ease * view.Width));
        if (s_page > 0)
            DrawPage(p, pages[s_page - 1], Shift(area, s_turn * (1 - ease) * view.Width));
        p.Clip(null);

        var titles = new List<string> { GamePageTitle };
        foreach (var page in pages)
            titles.Add(page.Title);
        DrawPagination(p, view.X + view.Width / 2f, view.Y + 8 * u, u, s_page, titles);
    }

    private Rectangle Shift(Rectangle r, float dx) => new((int)(r.X + dx), r.Y, r.Width, r.Height);

    // A mod's page over the game's menu: the menu's dark ground in a frame, the page in it.
    private void DrawPage(Presentation.Ui.UiPainter p, InventoryPage page, Rectangle area)
    {
        p.Fill(area, new Color(8, 8, 16));
        p.Frame(new Rectangle(area.X + 4, area.Y + 2, area.Width - 8, area.Height - 6), Presentation.Ui.UiTheme.Gold * 0.7f, Math.Max(1, (int)(p.GameScale / 1.5f)));
        var inner = new Rectangle(area.X + (int)(8 * p.GameScale), area.Y + (int)(6 * p.GameScale),
                                  area.Width - (int)(16 * p.GameScale), area.Height - (int)(12 * p.GameScale));
        try { page.Draw(p, inner); }
        catch (Exception ex) { Fail(page, "Draw", ex); }
    }

    private void Fail(InventoryPage page, string where, Exception ex)
    {
        var mod = ModLoader.OwnerOf(page.GetType().Assembly);
        if (mod != null)
            ModLog.Error(mod, $"inventory page {page.GetType().Name}.{where}", ex);
        lock (s_pages)
            s_pages.Remove(page);
    }

    // ---------------------------------------------------------------- the pagination

    private ModImage s_l, s_r, s_on, s_off;

    /// <summary>The picture of a shoulder button of the SNES controller (L or R), 16 x 9, in the game's pixels.</summary>
    public ModImage ShoulderButton(Buttons b) => b == Buttons.R ? s_r ??= Shoulder(false) : s_l ??= Shoulder(true);

    /// <summary>
    /// The pagination: the L button's picture, the title of the page shown with a mark per page under it, the R
    /// button's picture; centered on (<paramref name="cx"/>, <paramref name="cy"/>), <paramref name="unit"/> window
    /// pixels a picture's pixel. <paramref name="titles"/>: every page's title, the game's first.
    /// </summary>
    public void DrawPagination(Presentation.Ui.UiPainter p, float cx, float cy, float unit, int page, IReadOnlyList<string> titles, float alpha = 1)
    {
        s_on ??= Mark(0xff30c8f8);    // gold, as the item menu's own page marks
        s_off ??= Mark(0xff686868);
        float saved = p.Alpha;
        p.Alpha = saved * alpha;
        int k = Math.Max(1, (int)unit);   // whole pixels
        string title = titles[Math.Clamp(page, 0, titles.Count - 1)];
        var m = p.Measure(title, Presentation.Ui.UiTextSize.Small);
        float marksW = titles.Count * 7 * k + (titles.Count - 1) * 3 * k;
        float midW = Math.Max(m.X, marksW), h = m.Y + 6 * k;
        float bw = 16 * k, gap = 8 * k;
        float left = cx - midW / 2 - gap - bw, right = cx + midW / 2 + gap;
        p.Image(ShoulderButton(Buttons.L), 0, new Rectangle((int)left, (int)(cy - 4.5f * k), 16 * k, 9 * k));
        p.Image(ShoulderButton(Buttons.R), 0, new Rectangle((int)right, (int)(cy - 4.5f * k), 16 * k, 9 * k));
        float ty = cy - h / 2;
        p.TextCentered(title, cx, ty, Color.White, Presentation.Ui.UiTextSize.Small);
        float mx = cx - marksW / 2;
        for (int i = 0; i < titles.Count; i++)
            p.Image(i == page ? s_on : s_off, 0, new Rectangle((int)(mx + i * 10 * k), (int)(ty + m.Y), 7 * k, 7 * k));
        p.Alpha = saved;
    }

    // A shoulder button: a grey rounded bar, lighter on top, its letter dark on it (the left one rounded on the left).
    private ModImage Shoulder(bool left)
    {
        const uint Line = 0xff202028, Face = 0xffb0a8a8, Light = 0xffd8d0d0, Shade = 0xff807878, Letter = 0xff383038;
        var px = new uint[16 * 9];
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 16; x++)
            {
                // the outer corner well rounded, the inner one a little
                int ox = left ? x : 15 - x;
                bool cut = (y == 0 || y == 8) && (ox < 3 || ox > 13) || (y == 1 || y == 7) && (ox < 1 || ox > 14);
                if (cut)
                    continue;
                bool edge = y == 0 || y == 8 || ox == 0 || ox == 15 || (y == 1 || y == 7) && (ox < 3 || ox > 13);
                px[y * 16 + x] = edge ? Line : y <= 2 ? Light : y >= 6 ? Shade : Face;
            }
        // the letter, 4 x 5, in the middle
        string[] glyph = left
            ? new[] { "#...", "#...", "#...", "#...", "####" }
            : new[] { "###.", "#..#", "###.", "#.#.", "#..#" };
        for (int y = 0; y < 5; y++)
            for (int x = 0; x < 4; x++)
                if (glyph[y][x] == '#')
                    px[(y + 2) * 16 + x + 6] = Letter;
        return new ModImage(16, 9, px);
    }

    // A page's mark: a 7 x 7 diamond outlined in black (the item menu's own marks).
    private ModImage Mark(uint color)
    {
        var px = new uint[49];
        for (int j = 0; j < 7; j++)
            for (int i = 0; i < 7; i++)
            {
                int d = Math.Abs(i - 3) + Math.Abs(j - 3);
                px[j * 7 + i] = d <= 2 ? color : d == 3 ? 0xff000000 : 0;
            }
        return new ModImage(7, 7, px);
    }
}
