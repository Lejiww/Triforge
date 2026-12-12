using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace Triforge.DevPanel;

/// <summary>Raises PropertyChanged for the bindings.</summary>
public abstract class Notifier : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;

    protected void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (Equals(field, value))
            return;
        field = value;
        Raise(name);
    }

    protected void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>The three levels of a line (the mods' log's).</summary>
public enum Level { Info, Warning, Error }

/// <summary>A line of the log: from the game (its mods' log, the engine's), the build, or the panel itself.</summary>
public sealed class LogEntry : Notifier
{
    private bool _expanded;

    public long Index { get; init; }
    public string Time { get; init; }
    public string Source { get; init; }
    public Level Level { get; init; }
    public string Message { get; init; }
    public string Detail { get; init; }
    public Brush SourceBrush { get; init; }

    public bool HasDetail => !string.IsNullOrEmpty(Detail);
    public bool IsError => Level == Level.Error;
    public bool IsWarning => Level == Level.Warning;

    /// <summary>Its detail (an exception's stack) shown under it.</summary>
    public bool Expanded { get => _expanded; set => Set(ref _expanded, value); }

    public override string ToString() => $"{Time} [{Source}] {(Level == Level.Error ? "ERROR " : Level == Level.Warning ? "WARN " : "")}{Message}";

    public string WithDetail => HasDetail ? ToString() + Environment.NewLine + Detail : ToString();
}

/// <summary>A source of lines (loader, build, a mod's id, engine, panel...): shown or not, its count.</summary>
public sealed class SourceFilter : Notifier
{
    private bool _shown = true;
    private int _count;

    public string Name { get; init; }
    public Brush Brush { get; init; }
    public bool Shown { get => _shown; set => Set(ref _shown, value); }
    public int Count { get => _count; set => Set(ref _count, value); }
}

/// <summary>A mod as the game's loader found it.</summary>
public sealed class ModRow : Notifier
{
    private int _errors, _warnings;

    public string Id { get; init; }
    public string Name { get; init; }
    public string Version { get; init; }
    public bool Ok { get; init; }
    public string Problem { get; init; }
    public string Folder { get; init; }
    public string Files { get; init; }
    public Brush Brush { get; init; }
    public int Errors { get => _errors; set { Set(ref _errors, value); Raise(nameof(Badge)); } }
    public int Warnings { get => _warnings; set { Set(ref _warnings, value); Raise(nameof(Badge)); } }
    public string Badge => Errors > 0 ? $"{Errors} error{(Errors > 1 ? "s" : "")}" : Warnings > 0 ? $"{Warnings} warning{(Warnings > 1 ? "s" : "")}" : Ok ? "running" : "not loaded";
}

/// <summary>A step of a start: waiting, under way, done, failed, skipped.</summary>
public enum StepState { Waiting, Active, Done, Failed, Skipped }

/// <summary>A step of the game's start (game started, mods built, copied, loaded, running).</summary>
public sealed class Step : Notifier
{
    private StepState _state;
    private string _detail = "";
    private double _progress = -1;

    public string Title { get; init; }
    public StepState State { get => _state; set { Set(ref _state, value); Raise(nameof(Glyph)); } }
    public string Detail { get => _detail; set => Set(ref _detail, value); }

    /// <summary>0-1 while it runs, -1: none shown.</summary>
    public double Progress { get => _progress; set { Set(ref _progress, value); Raise(nameof(HasProgress)); } }

    public bool HasProgress => _progress >= 0 && _state == StepState.Active;

    public string Glyph => _state switch
    {
        StepState.Done => "\uE73E", StepState.Failed => "\uE711", StepState.Active => "\uE895", StepState.Skipped => "\uE738", _ => "\uE739",
    };
}
