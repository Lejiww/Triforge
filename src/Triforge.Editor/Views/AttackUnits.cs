using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data.Converters;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The numbers of an attack in units one knows: seconds, tiles, hearts. The box holds the plan's own number (frames, pixels, eighths of a heart);
/// what is read and typed is the unit, so nothing is rounded that was not touched. The plan's number is in the tooltip.
/// </summary>
internal sealed class AttackUnit : IValueConverter
{
    private readonly string _raw; private readonly double _of; private readonly Func<double, string> _words; private readonly string _zero;
    internal int Step { get; }
    private AttackUnit(string raw, double of, int step, Func<double, string> words, string zero = null) { _raw = raw; _of = of; Step = step; _words = words; _zero = zero; }

    internal static readonly AttackUnit
        Time = new("{0} frames of the game, 60 to a second", 60, 3, AttackPlanCheck.Seconds),
        Length = new("{0} pixels, 16 to a tile", 16, 4, AttackPlanCheck.Tiles),
        Distance = new("{0} pixels, 16 to a tile. 0: any distance", 16, 16, AttackPlanCheck.Tiles, "any"),
        Speed = new("{0} sixteenths of a pixel in a frame. Link walks 5.6 tiles in a second", 256 / 60.0, 2, v => $"{v * 60 / 256:0.#} tiles/s"),
        Hearts = new("{0} eighths of a heart", 8, 2, AttackPlanCheck.Hearts),
        Turn = new("{0} degrees: 90 is a quarter of a circle", 1, 5, v => $"{v:0}°"),
        TurnEach = new("{0} degrees in each frame of the game, 60 frames to a second", 1, 1, v => $"{v:0}°"),
        Percent = new("{0} %", 1, 5, v => $"{v:0} %"),
        HealthFrom = new("{0} % or less. 0: whatever it has", 1, 5, v => $"{v:0} %", "any"),
        Count = new("{0}", 1, 1, v => $"{v:0}"),
        Rounds = new("{0} times in a row", 1, 1, v => v == 1 ? "once" : $"{v:0} times"),
        Times = new("{0} times. 0: for as long as the fight lasts", 1, 1, v => v == 1 ? "once" : $"{v:0} times", "for ever"),
        More = new("{0} sixteenths of a pixel more in each frame", 1, 1, v => v == 0 ? "no" : $"{v:+0;-0}");

    internal string Words(int raw) => raw == 0 && _zero != null ? _zero : _words(raw);
    internal string Raw(int raw) => string.Format(CultureInfo.CurrentCulture, _raw, raw);

    internal int? Parse(string text)
    {
        string t = (text ?? "").Trim().ToLowerInvariant();
        if (_zero != null && (t == _zero || t is "never ends" or "forever")) return 0;
        if (t is "once") return 1;
        if (t is "no" or "none") return 0;
        var m = System.Text.RegularExpressions.Regex.Match(t, @"^([+-]?\d*[.,]?\d*)\s*([⅛¼⅜½⅝¾⅞]?)\s*([a-z]*)");
        string number = m.Groups[1].Value.Replace(',', '.'), part = m.Groups[2].Value;
        double value = part == "" ? 0 : ("⅛¼⅜½⅝¾⅞".IndexOf(part[0]) + 1) / 8.0;
        if (number is "" or "-" or "+" or ".") { if (part == "") return null; }
        else if (double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double n)) value += n;
        else return null;
        // (the plan's own number may be written too: "30 frames", "20 px")
        return (int)Math.Round(m.Groups[3].Value is "f" or "frame" or "frames" or "px" or "pixel" or "pixels" ? value : value * _of);
    }

    object IValueConverter.Convert(object value, Type target, object parameter, CultureInfo culture) => Either(value);
    object IValueConverter.ConvertBack(object value, Type target, object parameter, CultureInfo culture) => Either(value);
    // (the box asks for its number from the text, and for the text from its number: which one it is shows from what it gives)
    private object Either(object value) => value switch
    {
        string s => Parse(s) is { } n ? (decimal?)n : throw new FormatException("Write a number."),
        decimal d => Words((int)d), null => null, _ => value,
    };
}

/// <summary>A number of the attack planner: its name, a slider for the usual range, a box for any of them.</summary>
internal sealed class AttackNumber : Grid
{
    internal NumericUpDown Box { get; }
    private readonly Slider _slider; private readonly AttackUnit _unit; private bool _filling;

    internal AttackNumber(string label, string name, string tip, int value, int min, int max, int usual, AttackUnit unit, Action<int> set)
    {
        _unit = unit;
        ColumnDefinitions = new ColumnDefinitions("92,*,84"); ColumnSpacing = 8; MinHeight = 32;
        var text = new TextBlock { Text = label, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        Children.Add(text);
        _slider = new Slider { Name = name + "Slider", Minimum = min, Maximum = Math.Max(usual, value), Value = value, VerticalAlignment = VerticalAlignment.Center, Focusable = false, Margin = new Avalonia.Thickness(0, -10), SmallChange = unit.Step, LargeChange = unit.Step * 4, MinWidth = 40 };
        SetColumn(_slider, 1); Children.Add(_slider);
        Box = new NumericUpDown { Name = name, Minimum = min, Maximum = max, Increment = unit.Step, TextConverter = unit, Value = value, FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center, MinWidth = 0, ShowButtonSpinner = false };
        SetColumn(Box, 2); Children.Add(Box);
        void Tip(int v) { string all = (tip == null ? "" : tip + "\n") + unit.Raw(v); ToolTip.SetTip(text, tip ?? all); ToolTip.SetTip(Box, all); ToolTip.SetTip(_slider, tip ?? all); }
        Tip(value);
        void Set(int v)
        {
            if (_filling) return;
            _filling = true;
            v = Math.Clamp(v, min, max);
            if (v > _slider.Maximum) _slider.Maximum = v;
            _slider.Value = v; Box.Value = v; Tip(v);
            _filling = false; set(v);
        }
        _slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != RangeBase.ValueProperty || _filling) return;
            int v = (int)Math.Round(_slider.Value);
            if (unit.Step > 1 && v != min && v != max) v = (int)Math.Round(v / (double)unit.Step) * unit.Step;
            if (v != (int)(Box.Value ?? 0)) Set(Math.Clamp(v, min, max));
        };
        Box.ValueChanged += (_, e) => { if (e.NewValue is { } v) Set((int)v); };
    }

    /// <summary>The number as it is now (pulled in the picture or the timeline): shown, nothing set.</summary>
    internal void Show(int value)
    {
        if ((int)(Box.Value ?? 0) == value) return;
        _filling = true;
        if (value > _slider.Maximum) _slider.Maximum = value;
        _slider.Value = value; Box.Value = value; _filling = false;
    }
}
