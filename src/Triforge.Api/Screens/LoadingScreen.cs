using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PadButton = Microsoft.Xna.Framework.Input.Buttons;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The loading screen shown at start while the mods load (Modding.ModLoader, on a thread of its own): the Triforge
/// logo, the loader's phase and a progress bar, then one line per mod with its id, name, version and the step it
/// is at (as Modding.ModLoading reports them), in the Triforge look (flat browns, a framed panel of rows, the mod loading now in orange with a white ring). Once the loading is
/// over (even with no mod) it stays 3 seconds with a countdown, fades out, then the game starts. When a mod could not load or an error was
/// logged, it shows the problems (each under its mod's id, with where in the mod's code) and waits: Enter / A goes
/// on without the broken mods, L opens the log, Escape quits. Drawn at the window's size with its own fonts
/// (Content/Fonts), not in the game's picture.
/// </summary>
internal sealed class LoadingScreen
{
    private readonly GraphicsDevice _gd;
    private readonly SpriteFont _text, _title;
    private readonly Texture2D _pixel, _dot, _logo;
    private readonly bool _quick;
    private readonly Sparkle[] _sparkles = new Sparkle[60];
    private readonly Random _rnd = new(1);
    private double _time, _endTime = -1;
    private double _shownFraction;

    private const double HoldSeconds = 3.0, FadeIn = 0.35, FadeOut = 0.45;
    private double _holdStart = -1;   // the loading ended: the screen stays HoldSeconds with a countdown

    // the Triforge look (docs/dev/ui-style.md): flat warm browns, orange for what is going on, a white ring around it
    private static readonly Color Top = UiTheme.Top, Gold = UiTheme.Gold, Teal = UiTheme.Teal, Text = UiTheme.Text,
        Dim = UiTheme.Dim, Ok = UiTheme.Ok, Bad = UiTheme.Bad, Warn = UiTheme.Warn, Section = UiTheme.Section;

    private struct Sparkle { public float X, Y, Speed, Size, Phase; public bool Gold; }

    /// <summary>
    /// <paramref name="quick"/>: no minimum time and no fades (automated runs that count the game's frames).
    /// </summary>
    public LoadingScreen(GraphicsDevice gd, bool quick)
    {
        _gd = gd;
        _quick = quick;
        _text = Presentation.Ui.UiTheme.TextFont;
        _title = Presentation.Ui.UiTheme.TitleFont;
        _pixel = Presentation.Ui.UiTheme.Pixel;
        _dot = Presentation.Ui.UiTheme.Dot;
        _logo = Presentation.Ui.UiTheme.Logo;
        for (int i = 0; i < _sparkles.Length; i++)
            _sparkles[i] = NewSparkle(true);
    }

    /// <summary>The screen has faded out: the game can start.</summary>
    public bool Done { get; private set; }

    /// <summary>The player chose to quit on the problems' screen.</summary>
    public bool QuitRequested { get; private set; }

    private bool _waiting;
    private KeyboardState _prevKb;

    /// <summary>Problems shown: the screen waits for the player (Enter starts the game anyway).</summary>
    public bool Waiting => _waiting;

    /// <summary>Starts the game anyway, as Enter on the problems (the program's dev panel).</summary>
    public void Continue()
    {
        if (!_waiting)
            return;
        _waiting = false;
        _endTime = _time;
    }
    private GamePadState _prevPad;

    public void Update(double seconds, bool loadingFinished, KeyboardState kb, GamePadState pad)
    {
        _time += seconds;
        bool Pressed(Keys k) => kb.IsKeyDown(k) && !_prevKb.IsKeyDown(k);
        bool PadPressed(PadButton b) => pad.IsButtonDown(b) && !_prevPad.IsButtonDown(b);
        if (_waiting)
        {
            if (Pressed(Keys.Enter) || Pressed(Keys.Space) || PadPressed(PadButton.A) || PadPressed(PadButton.Start))
            {
                _waiting = false;
                _endTime = _time;
            }
            else if (Pressed(Keys.L) || PadPressed(PadButton.Y))
                OpenLog();
            else if (Pressed(Keys.Escape) || PadPressed(PadButton.Back))
                QuitRequested = true;
        }
        _prevKb = kb;
        _prevPad = pad;
        for (int i = 0; i < _sparkles.Length; i++)
        {
            _sparkles[i].Y -= _sparkles[i].Speed * (float)seconds;
            if (_sparkles[i].Y < -0.05f)
                _sparkles[i] = NewSparkle(false);
        }
        // The bar moves smoothly toward the loader's progress, and only forward.
        double target = Math.Max(ModLoading.Fraction, _shownFraction);
        _shownFraction += (target - _shownFraction) * Math.Min(1, seconds * 8);
        if (loadingFinished && _endTime < 0 && !_waiting && _holdStart < 0)
        {
            _shownFraction = 1;
            // Problems: the player sees them before the game starts (automated runs go on, the log has them).
            // Else the screen stays a moment, counting down, even with no mod.
            if (_quick)
                _endTime = _time;
            else if (ModLoading.HasErrors)
                _waiting = true;
            else
                _holdStart = _time;
        }
        if (_holdStart >= 0 && _endTime < 0 && _time - _holdStart >= HoldSeconds)
            _endTime = _time;
        if (_endTime >= 0 && (_quick || _time - _endTime >= FadeOut))
            Done = true;
    }

    public void Draw(SpriteBatch sb)
    {
        var vp = _gd.Viewport;
        int w = vp.Width, h = vp.Height;
        // a phone held upright: the screen's width gives the sizes, and all of it stays above the touch buttons
        bool upright = Upright.Is(w, h);
        float s = upright ? w / 640f : h / 720f;
        int bottom = upright ? Upright.Parts(w, h, 256, 224).Panel.Bottom : h;
        float alpha = _quick ? 1 : (float)Math.Min(1, _time / FadeIn);
        if (_endTime >= 0 && !_quick)
            alpha *= (float)Math.Max(0, 1 - (_time - _endTime) / FadeOut);

        _gd.Clear(Color.Black);
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);

        // Background: flat; the logo on top.
        Fill(sb, new Rectangle(0, 0, w, h), Top * alpha);
        float logoW = Math.Min(w * (upright ? 0.72f : 0.5f), 680 * s);
        float logoH = _logo != null ? logoW * _logo.Height / _logo.Width : 0;
        float logoY = h * 0.07f;
        if (_logo != null)
            sb.Draw(_logo, new Rectangle((int)(w / 2f - logoW / 2), (int)logoY, (int)logoW, (int)logoH), Color.White * alpha);
        // The author, small, under the logo (the only place the engine names him).
        string kAuthor = EngineTexts.LoadingAuthor;
        float aw = _text.MeasureString(kAuthor).X * s * 0.8f;
        DrawText(sb, _text, kAuthor, new Vector2(w / 2f - aw / 2, logoY + logoH + 4 * s), Text * (0.55f * alpha), s * 0.8f);

        // Phase, bar, percentage.
        var lines = ModLoading.Lines;
        float barW = w * (upright ? 0.88f : 0.64f), barH = 16 * s, barX = (w - barW) / 2, barY = logoY + logoH + 84 * s;
        string phaseName = ModLoading.Phase, phase = EngineTexts.LoadingWord(phaseName);
        double left = _holdStart >= 0 ? Math.Max(0, HoldSeconds - (_time - _holdStart)) : -1;
        if (left >= 0)
            phase += EngineTexts.LoadingStartingIn.Format(left);
        DrawText(sb, _title, phase, new Vector2(barX, barY - 40 * s), Text * alpha, s * 0.8f);
        string pct = $"{(int)Math.Round(_shownFraction * 100)} %";
        DrawText(sb, _title, pct, new Vector2(barX + barW - _title.MeasureString(pct).X * s * 0.8f, barY - 40 * s), Section * alpha, s * 0.8f);
        int bt = Math.Max(1, (int)MathF.Round(2 * s));
        Fill(sb, new Rectangle((int)barX - bt, (int)barY - bt, (int)barW + 2 * bt, (int)barH + 2 * bt), UiTheme.PanelLine * alpha);
        Fill(sb, new Rectangle((int)barX, (int)barY, (int)barW, (int)barH), UiTheme.Value * alpha);
        int fillW = (int)(barW * Math.Clamp(_shownFraction, 0, 1));
        if (fillW > 0)
            Fill(sb, new Rectangle((int)barX, (int)barY, fillW, (int)barH), Gold * alpha);
        if (left >= 0)   // the countdown: a thin bar emptying under the progress bar
            sb.Draw(_pixel, new Rectangle((int)barX, (int)(barY + barH + 3 * s), (int)(barW * left / HoldSeconds), Math.Max(2, (int)(3 * s))), UiTheme.Scroll * alpha);
        int ready = 0, failed = 0;
        foreach (var l in lines)
        {
            if (l.State is ModLoadState.Ready or ModLoadState.Done) ready++;
            if (l.State == ModLoadState.Failed) failed++;
        }
        int warnings = 0, errors = 0;
        foreach (var p in ModLoading.Problems)
            if (p.IsError) errors++; else warnings++;
        string count = lines.Count == 0 ? EngineTexts.LoadingNoMods : EngineTexts.LoadingCount.Format(ready, lines.Count, DoneWord(ModLoading.Finished ? "" : phaseName))
            + (failed > 0 ? EngineTexts.LoadingCouldNotLoad.Format(failed) : "")
            + (errors > 0 ? (errors > 1 ? EngineTexts.LoadingErrorsCount : EngineTexts.LoadingErrorCount).Format(errors) : "")
            + (warnings > 0 ? (warnings > 1 ? EngineTexts.LoadingWarningsCount : EngineTexts.LoadingWarningCount).Format(warnings) : "");
        DrawText(sb, _text, Ellipsis(count, barW / s), new Vector2(barX, barY + barH + 8 * s), Dim * alpha, s);

        if (_waiting)
        {
            DrawProblems(sb, barX, barY + barH + 58 * s, barW, bottom - 44 * s, s, alpha);
            DrawFooter(sb, w, bottom, s, alpha);
            sb.End();
            return;
        }

        // The mods in a framed panel under a section title, one row each "id  name | step"; the one loading now chosen
        // (the row lighter, its step orange in a white ring).
        float rowH = 44 * s, gap = 4 * s, pad = 20 * s;
        float panelY = barY + barH + 44 * s, listY = panelY + 58 * s, listBottom = bottom - 52 * s;
        int fit = Math.Max(1, (int)((listBottom - listY) / (rowH + gap)));
        int first = 0;
        for (int i = 0; i < lines.Count; i++)
            if (lines[i].State == ModLoadState.Loading)
                first = Math.Clamp(i - fit / 2, 0, Math.Max(0, lines.Count - fit));
        int shown = Math.Min(fit, lines.Count - first);
        if (shown > 0)
        {
            var panel = new Rectangle((int)(barX - pad), (int)panelY, (int)(barW + 2 * pad), (int)(listY - panelY + shown * (rowH + gap) + pad - gap));
            Fill(sb, panel, UiTheme.Panel * alpha);
            Frame(sb, panel, UiTheme.PanelLine * alpha, bt);
            string head = EngineTexts.LoadingModsTitle;
            DrawText(sb, _title, head, new Vector2(barX, panelY + 18 * s), Section * alpha, s * 0.75f);
            float hx = barX + _title.MeasureString(head).X * s * 0.75f + 16 * s;
            Fill(sb, new Rectangle((int)hx, (int)(panelY + 34 * s), (int)(barX + barW - hx), bt), UiTheme.SectionLine * alpha);
        }
        int ring = Math.Max(2, (int)MathF.Round(3 * s));
        for (int n = 0; n < shown; n++)
        {
            var l = lines[first + n];
            bool now = l.State == ModLoadState.Loading;
            float y = listY + n * (rowH + gap);
            var row = new Rectangle((int)barX, (int)y, (int)barW, (int)rowH);
            Fill(sb, row, (now ? UiTheme.RowSel : UiTheme.Row) * alpha);
            int vw = (int)(barW * 0.42f);
            var val = new Rectangle(row.Right - vw - bt, row.Y + bt, vw, row.Height - 2 * bt);
            Fill(sb, val, (now ? Gold : UiTheme.Value) * alpha);
            if (now)
            {
                Frame(sb, new Rectangle(val.X - ring, val.Y - ring, val.Width + 2 * ring, val.Height + 2 * ring), UiTheme.RingColor * alpha, ring);
                Frame(sb, val, UiTheme.RingGap * alpha, ring);
            }
            float cy = y + rowH / 2;
            DrawIcon(sb, l.State, new Vector2(barX + 20 * s, cy), 9 * s, alpha);
            float x = barX + 40 * s, ty = cy - _title.LineSpacing * s * 0.72f / 2;
            string id = Ellipsis(l.Id, (val.X - 12 * s - x) / (s * 0.72f), _title);
            DrawText(sb, _title, id, new Vector2(x, ty), (now ? Color.White : Text) * alpha, s * 0.72f);
            x += _title.MeasureString(id).X * s * 0.72f + 12 * s;
            string nameVer = (l.Name.Length != 0 && l.Name != l.Id ? l.Name + "  " : "") + (l.Version.Length != 0 ? "v" + l.Version : "");
            nameVer = val.X - 12 * s - x < 40 * s ? "" : Ellipsis(nameVer, (val.X - 12 * s - x) / (s * 0.85f));
            DrawText(sb, _text, nameVer, new Vector2(x, cy - _text.LineSpacing * s * 0.85f / 2), Dim * alpha, s * 0.85f);
            string stepText = EngineTexts.LoadingWord(l.Step);
            if (l.State is ModLoadState.Ready or ModLoadState.Done && l.Errors + l.Warnings > 0)
                stepText += l.Errors > 0 ? (l.Errors > 1 ? EngineTexts.LoadingModErrors : EngineTexts.LoadingModError).Format(l.Errors)
                    : (l.Warnings > 1 ? EngineTexts.LoadingModWarnings : EngineTexts.LoadingModWarning).Format(l.Warnings);
            string step = Ellipsis(stepText, (vw - 24 * s) / (s * 0.85f));
            var stepCol = now ? UiTheme.ChosenText : l.State switch
            {
                ModLoadState.Ready or ModLoadState.Done => l.Errors > 0 ? Bad : l.Warnings > 0 ? Warn : Ok,
                ModLoadState.Failed => Bad, _ => Dim,
            };
            DrawText(sb, _text, step, new Vector2(val.X + vw / 2f - _text.MeasureString(step).X * s * 0.85f / 2, cy - _text.LineSpacing * s * 0.85f / 2), stepCol * alpha, s * 0.85f);
        }

        DrawFooter(sb, w, bottom, s, alpha);
        sb.End();
    }

    // What the count of mods through the current phase says (ModLoader's phases).
    private static string DoneWord(string phase) => phase switch
    {
        "Initializing mods" => EngineTexts.LoadingInitialized,
        "Loading mods' content" => EngineTexts.LoadingContent,
        "Finishing" => EngineTexts.LoadingFinished,
        _ => EngineTexts.LoadingReady,
    };

    private void DrawFooter(SpriteBatch sb, int w, int h, float s, float alpha)
    {
        DrawText(sb, _text, EngineTexts.LoadingApi.Format(ModApi.Version), new Vector2(24 * s, h - 34 * s), Dim * (0.8f * alpha), s * 0.8f);
        string sign = EngineTexts.LoadingSign;
        DrawText(sb, _title, sign, new Vector2(w - 24 * s - _title.MeasureString(sign).X * s * 0.7f, h - 36 * s), Dim * (0.8f * alpha), s * 0.7f);
    }

    // The problems, errors first, each under its source (a mod's id) with where it happened in the mod's code, then
    // what the player can do.
    private void DrawProblems(SpriteBatch sb, float x, float y, float width, float bottom, float s, float alpha)
    {
        float pad = 14 * s, ts = 0.82f * s;
        float promptY = bottom - 30 * s;
        var box = new Rectangle((int)(x - pad), (int)(y - 8 * s), (int)(width + 2 * pad), (int)(promptY - y + 2 * s));
        Fill(sb, box, UiTheme.Panel * alpha);
        Frame(sb, box, UiTheme.PanelLine * alpha, Math.Max(1, (int)MathF.Round(2 * s)));
        Fill(sb, new Rectangle(box.X, box.Y, Math.Max(3, (int)(4 * s)), box.Height), Bad * alpha);
        DrawText(sb, _title, EngineTexts.LoadingProblems, new Vector2(x, y), Section * alpha, s * 0.75f);
        float cy = y + 34 * s;
        float line = _text.LineSpacing * ts;
        var problems = new List<ModProblem>(ModLoading.Problems);
        problems.Sort((a, b) => b.IsError.CompareTo(a.IsError));
        int shown = 0;
        foreach (var p in problems)
        {
            string head = $"[{p.Source}] ";
            float hw = _title.MeasureString(head).X * ts;
            var wrapped = Wrap(p.Message, (width - hw) / ts);
            string where = WhereInCode(p.Detail);
            float need = line * (wrapped.Count + (where != null ? 1 : 0)) + 6 * s;
            if (cy + need > promptY - line)
            {
                DrawText(sb, _text, EngineTexts.LoadingMore.Format(problems.Count - shown, Path.GetFileName(ModLog.FilePath)), new Vector2(x, cy), Dim * alpha, ts);
                break;
            }
            DrawText(sb, _title, head, new Vector2(x, cy - 2 * s), Gold * alpha, ts);
            for (int i = 0; i < wrapped.Count; i++)
                DrawText(sb, _text, wrapped[i], new Vector2(x + hw, cy + i * line), (p.IsError ? Text : Warn) * alpha, ts);
            cy += line * wrapped.Count;
            if (where != null)
            {
                DrawText(sb, _text, Ellipsis(where, (width - hw) / ts), new Vector2(x + hw, cy), Dim * alpha, ts);
                cy += line;
            }
            cy += 6 * s;
            shown++;
        }
        string prompt = EngineTexts.LoadingPrompt;
        ts = Math.Min(ts, width / _text.MeasureString(prompt).X);
        DrawText(sb, _text, prompt, new Vector2(x + width / 2 - _text.MeasureString(prompt).X * ts / 2, promptY + 6 * s),
                 Gold * (alpha * (0.75f + 0.25f * MathF.Sin((float)_time * 3))), ts);
    }

    // The first line of an exception's stack in a mod's own code ("at TestWorld.TestWorldMod.BuildGrid() in ...:line 42").
    private static string WhereInCode(string detail)
    {
        if (detail == null)
            return null;
        foreach (var raw in detail.Split('\n'))
        {
            string l = raw.Trim();
            if (l.StartsWith("at ") && !l.StartsWith("at Triforge.") && !l.StartsWith("at System."))
            {
                int i = l.IndexOf(" in ", StringComparison.Ordinal);
                if (i > 0)
                    l = l[..i] + " (" + Path.GetFileName(l[(i + 4)..].Replace(":line ", ":")) + ")";
                return l;
            }
        }
        return null;
    }

    private List<string> Wrap(string text, float maxWidth)
    {
        var lines = new List<string>();
        var cur = "";
        foreach (var word in Safe(_text, text ?? "").Split(' '))
        {
            string next = cur.Length == 0 ? word : cur + " " + word;
            if (_text.MeasureString(next).X > maxWidth && cur.Length != 0)
            {
                lines.Add(cur);
                cur = word;
            }
            else
                cur = next;
            if (lines.Count == 3)
                break;
        }
        if (cur.Length != 0 && lines.Count < 3)
            lines.Add(cur);
        return lines;
    }

    private static void OpenLog()
    {
        try
        {
            if (ModLog.FilePath != null && File.Exists(ModLog.FilePath))
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ModLog.FilePath) { UseShellExecute = true });
        }
        catch (Exception) { }
    }

    private void DrawIcon(SpriteBatch sb, ModLoadState state, Vector2 c, float r, float alpha)
    {
        switch (state)
        {
            case ModLoadState.Loading:
                // Eight dots turning, the leading one brightest.
                for (int i = 0; i < 8; i++)
                {
                    float a = (float)(_time * 6) + i * MathF.PI / 4;
                    var p = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                    float d = 2.4f * r / 9;
                    sb.Draw(_dot, new Rectangle((int)(p.X - d), (int)(p.Y - d), (int)(2 * d), (int)(2 * d)), Gold * (alpha * (0.25f + 0.75f * i / 7f)));
                }
                break;
            case ModLoadState.Ready or ModLoadState.Done:
                sb.Draw(_dot, new Rectangle((int)(c.X - r), (int)(c.Y - r), (int)(2 * r), (int)(2 * r)), Ok * alpha);
                Line(sb, c + new Vector2(-r * 0.5f, 0), c + new Vector2(-r * 0.1f, r * 0.45f), r * 0.28f, Top * alpha);
                Line(sb, c + new Vector2(-r * 0.1f, r * 0.45f), c + new Vector2(r * 0.55f, -r * 0.45f), r * 0.28f, Top * alpha);
                break;
            case ModLoadState.Failed:
                sb.Draw(_dot, new Rectangle((int)(c.X - r), (int)(c.Y - r), (int)(2 * r), (int)(2 * r)), Bad * alpha);
                Line(sb, c + new Vector2(-r * 0.45f, -r * 0.45f), c + new Vector2(r * 0.45f, r * 0.45f), r * 0.28f, Top * alpha);
                Line(sb, c + new Vector2(-r * 0.45f, r * 0.45f), c + new Vector2(r * 0.45f, -r * 0.45f), r * 0.28f, Top * alpha);
                break;
            default:
                sb.Draw(_dot, new Rectangle((int)(c.X - r * 0.45f), (int)(c.Y - r * 0.45f), (int)(r * 0.9f), (int)(r * 0.9f)), Dim * alpha);
                break;
        }
    }

    private void Fill(SpriteBatch sb, Rectangle r, Color c) => sb.Draw(_pixel, r, c);

    private void Frame(SpriteBatch sb, Rectangle r, Color c, int t)
    {
        Fill(sb, new Rectangle(r.X, r.Y, r.Width, t), c);
        Fill(sb, new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
        Fill(sb, new Rectangle(r.X, r.Y, t, r.Height), c);
        Fill(sb, new Rectangle(r.Right - t, r.Y, t, r.Height), c);
    }

    private void Line(SpriteBatch sb, Vector2 a, Vector2 b, float width, Color c)
    {
        var d = b - a;
        sb.Draw(_pixel, a, null, c, MathF.Atan2(d.Y, d.X), new Vector2(0, 0.5f), new Vector2(d.Length(), width), SpriteEffects.None, 0);
    }

    private static void DrawText(SpriteBatch sb, SpriteFont f, string text, Vector2 at, Color c, float scale)
    {
        if (string.IsNullOrEmpty(text))
            return;
        sb.DrawString(f, Safe(f, text), new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), c, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
    }

    // Letters the font lacks (other scripts) shown as '?' rather than failing.
    private static string Safe(SpriteFont f, string text)
    {
        foreach (char ch in text)
            if (!f.Characters.Contains(ch))
            {
                var sb = new System.Text.StringBuilder(text.Length);
                foreach (char c in text)
                    sb.Append(f.Characters.Contains(c) ? c : '?');
                return sb.ToString();
            }
        return text;
    }

    private string Ellipsis(string text, float maxWidth, SpriteFont font = null)
    {
        font ??= _text;
        text = Safe(font, text ?? "");
        if (font.MeasureString(text).X <= maxWidth)
            return text;
        while (text.Length > 1 && font.MeasureString(text + "…").X > maxWidth)
            text = text[..^1];
        return text + "…";
    }

    private Sparkle NewSparkle(bool anywhere) => new()
    {
        X = (float)_rnd.NextDouble(),
        Y = anywhere ? (float)_rnd.NextDouble() : 1.05f,
        Speed = 0.02f + (float)_rnd.NextDouble() * 0.05f,
        Size = 3 + (float)_rnd.NextDouble() * 6,
        Phase = (float)(_rnd.NextDouble() * Math.PI * 2),
        Gold = _rnd.Next(3) != 0,
    };
}
