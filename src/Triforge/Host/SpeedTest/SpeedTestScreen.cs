using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Triforge.Diagnostics;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// Over the speed test (<see cref="SpeedTest"/>): asks first, says where it is while the game plays by itself (Back gives it
/// up), then tells the results. They stay on the device, in the profile (<see cref="FileName"/>); the player can copy them.
/// </summary>
internal sealed class SpeedTestScreen : UiScreen
{
    private const string FileName = "speed-test.json";
    private const int kVersion = 1;   // the test's version: another one when it changes, as its results no longer compare
    private static readonly JsonSerializerOptions s_json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly SpeedTest _test;

    private SpeedTestScreen(SpeedTest test) => _test = test;

    public static void Ask(SpeedTest test) => UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.SpeedTitle, EngineTexts.SpeedAsk, Array.Empty<(string, string)>(), EngineTexts.SpeedStart, EngineTexts.PauseBack) { YesFirst = true }, () => Run(test)));

    /// <summary>Starts it. (--TF_SPEEDTEST=FRAME: with no question, from that frame of the game.)</summary>
    public static void Run(SpeedTest test)
    {
        UiScreens.CloseAll();   // (the options: what was changed there is written, before the test's own are tried)
        var screen = new SpeedTestScreen(test);
        UiScreens.Open(screen);
        screen.Guarded(test.Start);
    }

    public override bool RunsGame => true;
    public override bool KeepsSound => true;
    public override bool DimsGame => false;
    public override bool ShowsGame => !_test.Readying;
    internal override bool TouchSized => true;

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        Guarded(_test.Step);
        if (!_test.Finished)
            return;
        var device = _test.Device;
        Close();
        string details = JsonSerializer.Serialize(new { test = kVersion, device, results = _test.Results }, s_json);
        try { File.WriteAllText(Path.Combine(GameFolders.Profile, FileName), details); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GameLog.Log($"[SPEED] the results were not kept: {ex.Message}"); }
        Tell(device, _test.Results, details, copied: false);
    }

    private void Guarded(Action step)
    {
        try { step(); }
        catch (Exception ex)
        {
            GameLog.Log($"[SPEED] the speed test failed: {ex}");
            Close();
            UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.SpeedFailed, EngineTexts.SpeedFailedText, Array.Empty<(string, string)>(), null, EngineTexts.SpeedDone), () => { }));
        }
    }

    public override void OnClose() => _test.End();

    public override void Draw(UiPainter p)
    {
        if (_test.Readying)
        {
            p.Background();
            p.TextCentered(EngineTexts.SpeedReady, p.Width / 2f, (p.Height - p.LineHeight(UiTextSize.Large)) / 2, UiTheme.Gold, UiTextSize.Large);
        }
        else if (!_test.Finished)
            Say(p, EngineTexts.SpeedStep.Format(_test.Part, _test.Parts, Name(_test.OptionsNow)));
    }

    // Low in the picture, over the game.
    private static void Say(UiPainter p, string text)
    {
        var view = p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        float pad = 10 * p.S, lh = p.LineHeight(UiTextSize.Small), w = p.Measure(text, UiTextSize.Small).X + 2 * pad;
        var box = new Rectangle((int)(view.Center.X - w / 2), (int)(view.Bottom - lh - 3 * pad), (int)w, (int)(lh + 1.4f * pad));
        p.Fill(box, UiTheme.Panel * 0.85f);
        p.Text(text, box.X + pad, box.Y + 0.7f * pad, UiTheme.Text, UiTextSize.Small);
    }

    // ---------------------------------------------------------------- the results

    private static string Name(string options) => options switch { "fast" => EngineTexts.SpeedFast, "balanced" => EngineTexts.SpeedBalanced, "beautiful" => EngineTexts.SpeedBeautiful, _ => EngineTexts.SpeedWide };

    // A set of options is as good as its worst place.
    private static string Verdict(IReadOnlyList<SpeedTest.Result> r)
    {
        double fps = r.Min(x => x.Fps), speed = r.Min(x => x.Speed);
        int pauses = r.Sum(x => x.Pauses);
        string word = fps >= 57 && speed >= 98 && pauses == 0 ? EngineTexts.SpeedGood : fps >= 40 && speed >= 90 ? EngineTexts.SpeedFair : EngineTexts.SpeedPoor;
        return EngineTexts.SpeedLine.Format(word, Math.Round(fps), pauses);
    }

    private static void Tell(DeviceInfo d, IReadOnlyList<SpeedTest.Result> results, string details, bool copied)
    {
        string about = string.Join("\n", new[] { d.Device, $"{d.Processor}, {d.Cores} cores{(d.CoreSpeeds == "" ? "" : $" ({d.CoreSpeeds})")}, {d.MemoryGB} GB", d.Graphics, d.System }.Where(s => s != ""));
        var lines = results.GroupBy(r => r.Options).Select(g => (Name(g.Key), Verdict(g.ToList()))).ToArray();
        UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.SpeedTitle, copied ? $"{about}\n\n{EngineTexts.SpeedCopied}" : about, lines, EngineTexts.SpeedCopy, EngineTexts.SpeedDone), () =>
        {
            Clipboard.Text = details;
            Tell(d, results, details, copied: true);
        }));
    }
}
