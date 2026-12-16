using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>
/// The run's own settings (<c>Game.Launch</c>), given when the game is started: <c>Triforge.exe --NAME=value</c>, or
/// <c>--NAME</c> alone ("1"), names in capitals. A mod's test switches are read here, never from environment variables.
/// </summary>
public sealed class GameLaunch
{
    /// <summary>The one GameLaunch (<c>Game</c> gives it).</summary>
    internal static readonly GameLaunch Instance = new();

    private GameLaunch() { }

    /// <summary>A setting's value, null when it was not given.</summary>
    public string Get(string name) => Triforge.LaunchArgs.Get(name);

    /// <summary>A setting's value, <paramref name="fallback"/> when it was not given.</summary>
    public string Get(string name, string fallback) => Triforge.LaunchArgs.Get(name) ?? fallback;

    /// <summary>
    /// A setting's value read as <typeparamref name="T"/>: a number (read the same on every PC: <c>--HOUR=20.5</c>), a
    /// bool (<c>1</c>, <c>0</c>, <c>true</c>, <c>false</c>; given alone, true), an enum by its name (<c>--WEATHER=Storm</c>)
    /// or a string. False when it was not given or cannot be read as one.
    /// <code>
    /// if (Game.Launch.TryGet("MY_SEASON", out Season season))
    ///     Game.Log.Write("Example", "Started in " + season);
    /// </code>
    /// </summary>
    public bool TryGet<T>(string name, out T value)
    {
        value = default;
        string text = Get(name);
        if (text == null)
            return false;
        var type = typeof(T);
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        try
        {
            object v;
            if (type.IsEnum)
            {
                // by name only: a number is not a member's name
                if (char.IsDigit(text.Trim().TrimStart('-')[0]) || !System.Enum.TryParse(type, text.Trim(), true, out v) || !System.Enum.IsDefined(type, v))
                    return false;
            }
            else if (type == typeof(bool))
                v = text.Trim().ToLowerInvariant() switch { "1" or "true" or "yes" or "on" => true, "0" or "false" or "no" or "off" => false, _ => throw new System.FormatException() };
            else
                v = System.Convert.ChangeType(text.Trim(), System.Nullable.GetUnderlyingType(type) ?? type, inv);
            value = (T)v;
            return true;
        }
        catch (System.Exception ex) when (ex is System.FormatException or System.InvalidCastException or System.OverflowException or System.IndexOutOfRangeException)
        {
            return false;
        }
    }

    /// <summary>A setting's value read as <typeparamref name="T"/> (see <see cref="TryGet{T}"/>), <paramref name="fallback"/>
    /// when it was not given or cannot be read as one.</summary>
    public T Get<T>(string name, T fallback) => TryGet(name, out T v) ? v : fallback;

    /// <summary>The setting was given.</summary>
    public bool Has(string name) => Triforge.LaunchArgs.Has(name);

    /// <summary>Every setting given (name, value).</summary>
    public IReadOnlyDictionary<string, string> All => Triforge.LaunchArgs.All;
}
