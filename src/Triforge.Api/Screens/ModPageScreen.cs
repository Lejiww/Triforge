using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A mod's page (Options > Mods > the mod). At the top its icon, big, beside its name, version, author, id, website and
/// whether it runs (or why not); then its description and its settings: a button per screen the mod made for itself
/// (<see cref="ModContext.AddMenu(string, System.Func{ModScreen})"/>, opened over this page, closing it comes back
/// here), or plainly that it has none. On the right, what its package says (its mod.json: license, the mods it needs,
/// tags, the modding API, what changed in this version).
/// </summary>
internal sealed class ModPageScreen : UiScreen
{
    private readonly ModEntry _entry;
    private readonly List<ModMenuEntry> _screens;
    private readonly ModManifest _manifest;
    private readonly string _icon;
    private int _cursor;
    private readonly List<Rectangle> _rects = new();

    public ModPageScreen(ModEntry entry, List<ModMenuEntry> screens)
    {
        _entry = entry;
        _screens = screens;
        _manifest = entry.Folder != null ? ModManifest.ReadFile(Path.Combine(entry.Folder, ModPackages.ManifestName)) : null;
        string icon = entry.Folder != null ? Path.Combine(entry.Folder, ModPackages.PackageFolder, "icon.png") : null;
        _icon = icon != null && File.Exists(icon) ? icon : null;
    }

    public override bool ShowsGame => false;

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (_screens.Count == 0 || !_entry.Loaded)
            return;
        if (input.Up) _cursor = (_cursor + _screens.Count - 1) % _screens.Count;
        if (input.Down) _cursor = (_cursor + 1) % _screens.Count;
        for (int i = 0; i < _rects.Count; i++)
            if (_rects[i].Contains(input.Mouse))
            {
                if (input.MouseMoved) _cursor = i;
                if (input.Click) { _cursor = i; ModScreens.Instance.Open(_screens[i]); return; }
            }
        if (input.Confirm)
            ModScreens.Instance.Open(_screens[_cursor]);
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 44 * S;
        var mod = _entry.Mod;
        p.Background();
        p.Glow(new Vector2(p.Width * 0.3f, 60 * S), 520 * S, 160 * S, new Color(80, 200, 230) * 0.10f);
        float lw = p.Logo(M, 22 * S, 46 * S);
        // where it is: the options, their Mods tab, this mod
        float bx = M + lw + 22 * S;
        bx += p.Text(EngineTexts.OptionsTitle + "  ›  ", bx, 26 * S, UiTheme.Faint, UiTextSize.Title);
        bx += p.Text(EngineTexts.ModsTitle + "  ›  ", bx, 26 * S, UiTheme.Dim, UiTextSize.Title);
        p.Text(p.Ellipsis(mod.Name, p.Width - M - bx, UiTextSize.Title), bx, 26 * S, UiTheme.Text, UiTextSize.Title);

        var panel = new Rectangle((int)M, (int)(96 * S), (int)(p.Width - 2 * M), (int)(p.Height - 96 * S - 64 * S));
        p.Panel(panel, _entry.Loaded ? UiTheme.Gold : UiTheme.Bad);
        float pad = 32 * S;
        float aboutW = System.Math.Min(420 * S, panel.Width * 0.36f);
        float x = panel.X + pad, y = panel.Y + 24 * S, w = panel.Width - 3 * pad - aboutW;

        // ---- the top: the icon, big, beside the name
        int isz = (int)(112 * S);
        var iconBox = new Rectangle((int)x, (int)y, isz, isz);
        p.Round(iconBox, UiTheme.BarBack, 14 * S);
        if (_icon == null || p.Photo(_icon, iconBox) == Point.Zero)
        {
            int m = isz / 6;
            AchievementArt.Triforce(p, new Rectangle(iconBox.X + m, iconBox.Y + m, isz - 2 * m, isz - 2 * m), UiTheme.Gold * 0.7f);
        }
        p.RoundFrame(iconBox, _entry.Loaded ? UiTheme.Gold : UiTheme.Bad, 14 * S);
        float tx = x + isz + 22 * S, tw = w - isz - 22 * S, ty = y + 2 * S;
        p.Text(p.Ellipsis(mod.Name, tw, UiTextSize.Title), tx, ty, UiTheme.Gold, UiTextSize.Title);
        ty += p.LineHeight(UiTextSize.Title) + 2 * S;
        p.Text(p.Ellipsis(EngineTexts.ModsMeta.Format(mod.Version, mod.Author, mod.Id), tw, UiTextSize.Normal), tx, ty, UiTheme.Dim);
        ty += p.LineHeight(UiTextSize.Normal) + 4 * S;
        string site = !string.IsNullOrWhiteSpace(_manifest?.Website) ? _manifest.Website : mod.Website;
        if (!string.IsNullOrWhiteSpace(site))
        {
            p.Text(p.Ellipsis(site, tw, UiTextSize.Small), tx, ty, UiTheme.Teal, UiTextSize.Small);
            ty += p.LineHeight(UiTextSize.Small) + 6 * S;
        }
        if (_entry.Loaded)
        {
            p.Check(new Vector2(tx + 10 * S, ty + 12 * S), 10 * S, UiTheme.Ok);
            p.Text(EngineTexts.ModsRunning, tx + 30 * S, ty, UiTheme.Ok);
        }
        else
        {
            p.Check(new Vector2(tx + 10 * S, ty + 12 * S), 10 * S, UiTheme.Bad, cross: true);
            p.Text(EngineTexts.ModsCannotRun, tx + 30 * S, ty, UiTheme.Bad);
            ty += p.LineHeight(UiTextSize.Normal) + 2 * S;
            ty += p.Paragraph(_entry.Problem, tx + 30 * S, ty, tw - 30 * S, UiTheme.Text, UiTextSize.Small, 3);
        }
        y = System.Math.Max(y + isz, ty + p.LineHeight(UiTextSize.Normal)) + 18 * S;

        // ---- its description
        p.Fill(new Rectangle((int)x, (int)y, (int)w, 1), UiTheme.PanelLine);
        y += 14 * S;
        y += p.Paragraph(mod.Description, x, y, w, UiTheme.Text, UiTextSize.Normal, 6) + 22 * S;

        // ---- its settings: buttons that say so, or plainly none
        _rects.Clear();
        p.Text(EngineTexts.ModsSettings, x, y, UiTheme.Gold, UiTextSize.Small);
        y += p.LineHeight(UiTextSize.Small) + 8 * S;
        if (!_entry.Loaded)
            NoSettings(p, x, y, w, EngineTexts.ModsSettingsNotRunning);
        else if (_screens.Count == 0)
            NoSettings(p, x, y, w, EngineTexts.ModsNoSettings);
        else
            for (int i = 0; i < _screens.Count && y < panel.Bottom - 60 * S; i++)
            {
                var r = new Rectangle((int)x, (int)y, (int)System.Math.Min(w, 560 * S), (int)(60 * S));
                _rects.Add(r);
                bool sel = i == _cursor;
                p.Round(r, sel ? UiTheme.Gold * 0.20f : UiTheme.KeyCap, 12 * S);
                p.RoundFrame(r, sel ? UiTheme.Gold : UiTheme.KeyCapLine, 12 * S);
                Sliders(p, new Vector2(r.X + 34 * S, r.Center.Y), 15 * S, sel ? UiTheme.Gold : UiTheme.Dim);
                p.Text(_screens[i].Label, r.X + 64 * S, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, sel ? UiTheme.Gold : UiTheme.Text);
                string open = EngineTexts.ModsOpenSettings;
                float ow = p.Measure(open, UiTextSize.Small).X;
                p.Text(open, r.Right - 44 * S - ow, r.Y + (r.Height - p.LineHeight(UiTextSize.Small)) / 2, sel ? UiTheme.Gold : UiTheme.Faint, UiTextSize.Small);
                p.Arrow(new Vector2(r.Right - 22 * S, r.Center.Y), 1, 12 * S, sel ? UiTheme.Gold : UiTheme.Faint);
                y += 70 * S;
            }

        // ---- on the right: what its package says
        var about = new Rectangle((int)(panel.Right - pad - aboutW), (int)(panel.Y + 24 * S), (int)aboutW, (int)(panel.Height - 48 * S));
        p.Round(about, UiTheme.BarBack * 0.6f, 12 * S);
        p.RoundFrame(about, UiTheme.Gold * 0.18f, 12 * S);
        float ax = about.X + 20 * S, ay = about.Y + 16 * S, aw = about.Width - 40 * S;
        p.Text(EngineTexts.ModsAbout, ax, ay, UiTheme.Gold, UiTextSize.Small);
        ay += p.LineHeight(UiTextSize.Small) + 10 * S;
        void Fact(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(value) || ay > about.Bottom - 40 * S) return;
            p.Text(key, ax, ay, UiTheme.Dim, UiTextSize.Small);
            ay += p.LineHeight(UiTextSize.Small);
            ay += p.Paragraph(value, ax, ay, aw, UiTheme.Text, UiTextSize.Normal, 2) + 10 * S;
        }
        Fact(EngineTexts.ModsLicense, _manifest?.License);
        var deps = (_manifest?.Dependencies is { Length: > 0 } md ? md : SafeDependencies(mod)) ?? System.Array.Empty<string>();
        Fact(EngineTexts.ModsNeeds, deps.Length > 0 ? string.Join(", ", deps) : EngineTexts.ModsNeedsNone);
        if (_manifest?.Tags is { Length: > 0 } tags && ay < about.Bottom - 60 * S)
        {
            p.Text(EngineTexts.ModsTags, ax, ay, UiTheme.Dim, UiTextSize.Small);
            ay += p.LineHeight(UiTextSize.Small) + 4 * S;
            float cx = ax;
            foreach (var t in tags)
            {
                float cw = p.Measure(t, UiTextSize.Small).X + 18 * S;
                if (cx + cw > ax + aw) { cx = ax; ay += p.LineHeight(UiTextSize.Small) + 12 * S; }
                var chip = new Rectangle((int)cx, (int)ay, (int)cw, (int)(p.LineHeight(UiTextSize.Small) + 6 * S));
                p.Round(chip, UiTheme.Gold * 0.12f, chip.Height / 2f);
                p.RoundFrame(chip, UiTheme.Gold * 0.6f, chip.Height / 2f);
                p.Text(t, cx + 9 * S, ay + 3 * S, UiTheme.Gold, UiTextSize.Small);
                cx += cw + 8 * S;
            }
            ay += p.LineHeight(UiTextSize.Small) + 18 * S;
        }
        Fact(EngineTexts.ModsApi, SafeApi(mod));
        if (!string.IsNullOrWhiteSpace(_manifest?.Changes) && ay < about.Bottom - 60 * S)
        {
            p.Text(EngineTexts.ModsChanges, ax, ay, UiTheme.Dim, UiTextSize.Small);
            ay += p.LineHeight(UiTextSize.Small);
            p.Paragraph(_manifest.Changes, ax, ay, aw, UiTheme.Text, UiTextSize.Small, (int)((about.Bottom - 16 * S - ay) / p.LineHeight(UiTextSize.Small)));
        }

        if (_rects.Count > 0)
            p.Hints(M, p.Height - 42 * S, (EngineTexts.KeysUpDown, EngineTexts.HintChoose), (EngineTexts.KeysConfirm, EngineTexts.HintOpen), (EngineTexts.KeysBack, EngineTexts.HintBack));
        else
            p.Hints(M, p.Height - 42 * S, (EngineTexts.KeysBack, EngineTexts.HintBack));
    }

    // No settings: a quiet box that says so, its sliders greyed.
    private static void NoSettings(UiPainter p, float x, float y, float w, string text)
    {
        float S = p.S;
        float tw = p.Measure(text, UiTextSize.Normal).X;
        var r = new Rectangle((int)x, (int)y, (int)System.Math.Min(w, tw + 96 * S), (int)(56 * S));
        p.RoundFrame(r, UiTheme.PanelLine, 12 * S);
        Sliders(p, new Vector2(r.X + 34 * S, r.Center.Y), 15 * S, UiTheme.Faint * 0.8f);
        p.Paragraph(text, r.X + 64 * S, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, r.Width - 76 * S, UiTheme.Faint, UiTextSize.Normal, 2);
    }

    // The settings' sign: three lines, each with its knob.
    private static void Sliders(UiPainter p, Vector2 c, float size, Color color)
    {
        float[] knobs = { 0.35f, -0.4f, 0.1f };
        for (int i = 0; i < 3; i++)
        {
            float ly = c.Y + (i - 1) * size * 0.62f;
            p.Line(new Vector2(c.X - size, ly), new Vector2(c.X + size, ly), System.Math.Max(2, size * 0.16f), color);
            p.Circle(new Vector2(c.X + knobs[i] * size * 1.6f, ly), size * 0.24f, color);
        }
    }

    private static string[] SafeDependencies(Mod m)
    {
        try { return m.Dependencies; } catch { return null; }
    }

    private static string SafeApi(Mod m)
    {
        try { return m.ApiVersion is { } v ? $"{v.Major}.{v.Minor}" : null; } catch { return null; }
    }
}
