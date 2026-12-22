using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// Opened on the file select when the player picks a game file saved with other mods than the running ones (a mod
/// missing, another version of one): what differs, mod by mod, and what it means for that file; then Play anyway
/// or Back. The game waits under it, dimmed, like under the pause menu.
/// </summary>
internal sealed class SaveModsScreen : UiScreen
{
    private readonly int _file;
    private readonly SaveMods.Report _report;
    private readonly Action _play;
    private int _cursor = 1;   // Back first: playing is the player's choice to make
    private readonly List<Rectangle> _rects = new();
    private static ModImage s_sign;

    private static string[] kItems => new[] { EngineTexts.SaveModsPlay.Text, EngineTexts.SaveModsBack.Text };

    public SaveModsScreen(int file, SaveMods.Report report, Action play)
    {
        _file = file;
        _report = report;
        _play = play;
    }

    internal override bool TouchSized => true;

    public override void Update(UiInput input)
    {
        if (input.Back) { Close(); return; }
        if (input.Up || input.Down || input.Left || input.Right) _cursor ^= 1;
        for (int i = 0; i < _rects.Count; i++)
            if (_rects[i].Contains(input.Mouse))
            {
                if (input.MouseMoved) _cursor = i;
                if (input.Click) { _cursor = i; Pick(); return; }
            }
        if (input.Confirm) Pick();
    }

    private void Pick()
    {
        Close();
        if (_cursor == 0) _play();
    }

    // The window's lines: (text, color, size, indent); null text = a gap.
    private List<(string text, Color color, UiTextSize size, float indent)> Lines()
    {
        var l = new List<(string, Color, UiTextSize, float)>();
        l.Add((EngineTexts.SaveModsIntro, UiTheme.Text, UiTextSize.Normal, 0));
        if (_report.Missing.Count != 0)
        {
            l.Add((null, default, UiTextSize.Small, 0));
            l.Add((EngineTexts.SaveModsMissing.Format(_report.Missing.Count), UiTheme.Bad, UiTextSize.Large, 0));
            foreach (var m in _report.Missing)
                l.Add((EngineTexts.SaveModsMod.Format(m.Name, m.Id, m.Version), UiTheme.Text, UiTextSize.Normal, 14));
            l.Add((EngineTexts.SaveModsMissingHelp, UiTheme.Dim, UiTextSize.Small, 14));
            l.Add((EngineTexts.SaveModsMissingSave, UiTheme.Dim, UiTextSize.Small, 14));
        }
        if (_report.Changed.Count != 0)
        {
            l.Add((null, default, UiTextSize.Small, 0));
            l.Add((EngineTexts.SaveModsChanged.Format(_report.Changed.Count), UiTheme.Warn, UiTextSize.Large, 0));
            foreach (var (s, now) in _report.Changed)
                l.Add((EngineTexts.SaveModsChangedMod.Format(s.Name, s.Id, s.Version, now), UiTheme.Text, UiTextSize.Normal, 14));
            l.Add((EngineTexts.SaveModsChangedHelp, UiTheme.Dim, UiTextSize.Small, 14));
        }
        if (_report.Added.Count != 0)
        {
            l.Add((null, default, UiTextSize.Small, 0));
            l.Add((EngineTexts.SaveModsAdded.Format(_report.Added.Count), UiTheme.Ok, UiTextSize.Large, 0));
            foreach (var m in _report.Added)
                l.Add((EngineTexts.SaveModsMod.Format(m.Name, m.Id, m.Version), UiTheme.Text, UiTextSize.Normal, 14));
            l.Add((EngineTexts.SaveModsAddedHelp, UiTheme.Dim, UiTextSize.Small, 14));
        }
        return l;
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        float w = Math.Min(860 * S, p.Width - 32 * S), pad = 40 * S, inner = w - 2 * pad;
        var lines = Lines();
        // heights first, to size and center the window
        float bodyH = 0;
        foreach (var (text, _, size, indent) in lines)
            bodyH += text == null ? 10 * S : p.Wrap(text, inner - indent * S, size).Count * p.LineHeight(size) + 4 * S;
        float titleH = p.LineHeight(UiTextSize.Title), rowH = 52 * S;
        float h = Math.Min(p.Height - 24 * S, 34 * S + titleH + 22 * S + bodyH + 24 * S + kItems.Length * rowH + 60 * S);
        var box = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Glow(box.Center.ToVector2(), w * 0.9f, h * 0.7f, new Color(230, 120, 80) * 0.10f);
        p.Fill(box, new Color(14, 11, 30, 240));
        p.Frame(box, UiTheme.PanelLine, 1);
        p.Fill(new Rectangle(box.X, box.Y, box.Width, (int)(3 * S)), _report.Missing.Count != 0 ? UiTheme.Bad : UiTheme.Warn);

        // the title, after the same sign as on the file select
        float y = box.Y + 34 * S;
        s_sign ??= SaveMods.MakeSign();
        int k = Math.Max(2, (int)(titleH / 11));
        p.Image(s_sign, 0, new Rectangle((int)(box.X + pad), (int)(y + (titleH - 11 * k) / 2), 12 * k, 11 * k));
        p.Text(EngineTexts.SaveModsTitle.Format(_file), box.X + pad + 12 * k + 16 * S, y, UiTheme.Text, UiTextSize.Title);
        y += titleH + 22 * S;

        foreach (var (text, color, size, indent) in lines)
        {
            if (text == null) { y += 10 * S; continue; }
            y += p.Paragraph(text, box.X + pad + indent * S, y, inner - indent * S, color, size) + 4 * S;
        }
        y += 24 * S;

        _rects.Clear();
        for (int i = 0; i < kItems.Length; i++)
        {
            var r = new Rectangle(box.X + (int)(28 * S), (int)y, box.Width - (int)(56 * S), (int)(rowH - 6 * S));
            _rects.Add(r);
            bool sel = i == _cursor;
            if (sel)
            {
                p.Fill(r, UiTheme.Selection);
                p.Fill(new Rectangle(r.X, r.Y, (int)(3 * S), r.Height), UiTheme.Gold);
            }
            p.Text(kItems[i], r.X + 22 * S, r.Y + (r.Height - p.LineHeight(UiTextSize.Large)) / 2,
                   sel ? UiTheme.Gold : UiTheme.Text, UiTextSize.Large);
            y += rowH;
        }
        p.Hints(box.X + 34 * S, box.Bottom - 40 * S, (EngineTexts.KeysUpDown, EngineTexts.HintChoose), (EngineTexts.KeysConfirm, EngineTexts.HintSelect), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }
}
