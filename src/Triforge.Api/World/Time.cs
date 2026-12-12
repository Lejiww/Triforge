using System;

namespace Triforge.Api;

/// <summary>The four seasons, in their order.</summary>
public enum Season { Spring, Summer, Autumn, Winter }

/// <summary>The weathers: what the sky does where it is.</summary>
public enum WeatherKind { Clear, Cloudy, Rain, Storm, Snow, Fog, Blizzard }

/// <summary>
/// The world's time: the hour and the days, the seasons and the moon, the sun's course and the night's depth. A mod
/// that makes time pass (Living World) drives it: it moves <see cref="Minutes"/> on, tells the sun's hours and how
/// dark it is where Link is; every mod reads it the same way. With no such mod, time stands at 8:00 of the first day of
/// spring, in full daylight. <see cref="EventHub.Time"/> tells every mod of a new hour, day or season.
/// <code>
/// if (Game.Time.IsNight &amp;&amp; Game.Time.Season == Season.Winter) ...
/// Game.Time.SetHour(20);   // on to the next 8 in the evening
/// Game.Events.Time.DayChanged.Subscribe(e => ...);   // a new day
/// </code>
/// </summary>
public sealed class GameTime
{
    /// <summary>The one GameTime (<c>Game</c> gives it).</summary>
    internal static readonly GameTime Instance = new();

    private GameTime() { }

    /// <summary>Minutes in a day (24 hours).</summary>
    public double DayLength => 24 * 60;

    /// <summary>Minutes since 0:00 of the first day of the game file. Any mod may set it (a sundial, a test).</summary>
    public double Minutes { get; set; } = 8 * 60;

    /// <summary>How many days a season lasts (four seasons a year).</summary>
    public int DaysPerSeason { get => _daysPerSeason; set => _daysPerSeason = Math.Max(1, value); }
    private int _daysPerSeason = 7;

    /// <summary>The day of the game file, from 0.</summary>
    public int Day => (int)(Minutes / DayLength);

    /// <summary>The hour of the day, 0 .. 24 (8.5: 8:30).</summary>
    public double Hour => Minutes % DayLength / 60.0;

    /// <summary>The season: the day's, or the one held all year (<see cref="HeldSeason"/>).</summary>
    public Season Season => HeldSeason ?? (Season)(Day / DaysPerSeason % 4);

    /// <summary>A season held all year long whatever the day (null: the seasons pass with the days).</summary>
    public Season? HeldSeason { get; set; }

    /// <summary>The day in its season, from 1.</summary>
    public int DayOfSeason => Day % DaysPerSeason + 1;

    /// <summary>The year, from 1.</summary>
    public int Year => Day / (DaysPerSeason * 4) + 1;

    /// <summary>How far into its season the day is, 0 .. 1 (0.5 with a season held all year).</summary>
    public double SeasonProgress => HeldSeason != null ? 0.5 : (Day % DaysPerSeason + Hour / 24.0) / DaysPerSeason;

    /// <summary>The moon's phase tonight, 0 .. 7 over eight days: 0 the new moon, 4 the full moon.</summary>
    public int MoonPhase => Day % 8;

    /// <summary>The sunrise's hour today (set by the mod that makes time pass; 6 without one).</summary>
    public double Sunrise { get; set; } = 6;

    /// <summary>The sunset's hour today (set by the mod that makes time pass; 18 without one).</summary>
    public double Sunset { get; set; } = 18;

    /// <summary>How deep the night is where Link is: 0 full day .. 1 deep night (the dusk and the dawn between).</summary>
    public double Darkness { get; set; }

    /// <summary>How deep the night is by the sun alone (the hour and the season), wherever Link is: 0 .. 1.</summary>
    public double SunDarkness
    {
        get => _sunDarkness;
        set
        {
            _sunDarkness = value;
            Presentation.Hd.HdScene.SunLight = (float)System.Math.Clamp(1 - value, 0, 1);   // (the houses' windows: the daylight in)
        }
    }
    private double _sunDarkness;

    /// <summary>It is night where Link is (<see cref="Darkness"/> over 0.6).</summary>
    public bool IsNight => Darkness > 0.6;

    /// <summary>-1 .. 1: the dawn's light (below 0), the dusk's (above 0), 0 neither.</summary>
    public double Twilight { get; set; }

    /// <summary>Minutes of the world's time a game frame (0: time stands still).</summary>
    public double MinutesPerFrame { get; set; }

    /// <summary>The night's lights: how dark it gets and the light Link carries.</summary>
    public NightLights Lights => NightLights.Instance;

    /// <summary>On to the next time the clock shows <paramref name="hour"/> (0 .. 24), never back.</summary>
    public void SetHour(double hour)
    {
        double day = Math.Floor(Minutes / DayLength);
        double target = day * DayLength + hour * 60;
        Minutes = target > Minutes ? target : target + DayLength;
    }
}

/// <summary>
/// The night's lights (<see cref="GameTime.Lights"/>): the settings the mod that makes time pass draws the night with,
/// open to every mod. The player sets them in that mod's options; another mod may change them while it needs (an
/// amulet to see in the dark, a ring that widens the lamp's light) and put them back after.
/// </summary>
public sealed class NightLights
{
    /// <summary>The one NightLights (<c>Game.Time</c> gives it).</summary>
    internal static readonly NightLights Instance = new();

    private NightLights() { }

    /// <summary>How dark the deepest night gets, in % (100: dark, a dim blue world; 300: a deep night; 500: nearly black).</summary>
    public float Darkness { get; set; } = 300;

    /// <summary>Not used: at night Link carries no light of his own, only his lamp's (<see cref="LampRadius"/>), as the
    /// HD lights come only from flames and the lamp. Kept for the mods built before 8.1.</summary>
    [Obsolete("Link carries no light of his own at night, only his lamp's: use LampRadius.")]
    public float Radius { get; set; } = 40;

    /// <summary>The light Link carries at night once he has the lamp, its radius in game pixels (0: none).</summary>
    public float LampRadius { get; set; } = 60;

    /// <summary>How warm Link's light is, 0 white .. 1 the color of a flame.</summary>
    public float Warmth { get; set; } = 0.6f;
}

/// <summary>
/// The world's weather: what the sky does now, and the snow on the ground. A mod that makes the weather (Living World)
/// drives it; every mod reads it the same way. With no such mod, the sky stays clear. <see cref="EventHub.Weather"/>
/// tells every mod when it changes.
/// <code>
/// if (Game.Weather.Here == WeatherKind.Storm) ...   // where Link is
/// Game.Events.Weather.Changed.Subscribe(e => ...);   // e.Previous, e.Current
/// </code>
/// </summary>
public sealed class GameWeather
{
    /// <summary>The one GameWeather (<c>Game</c> gives it).</summary>
    internal static readonly GameWeather Instance = new();

    private GameWeather() { }

    /// <summary>The world's weather now (in the Light World's sky). The mod that makes the weather moves it on; any mod may
    /// set it (a rain dance, a test), and that mod's weather goes on from there.</summary>
    public WeatherKind Kind { get; set; }

    /// <summary>The weather where Link is (clear where none comes: the Dark World, the desert).</summary>
    public WeatherKind Here { get; set; }

    /// <summary>Rain is falling where Link is.</summary>
    public bool IsRaining { get; set; }

    /// <summary>The snow lying on the ground, 0 none .. 1 a thick white cover (any mod may set it too).</summary>
    public double SnowCover { get; set; }

    /// <summary>The wind where Link is: its strength (0 calm, 1 a breeze, 2 a strong wind, 3 and more a storm's gale) and
    /// its way, blowing to the right, negative to the left. The tall grass, the rain, the snow, the clouds, the leaves and
    /// the smoke all go with it. Set by the mod that makes the weather (0 without one).</summary>
    public double Wind { get; set; }

    /// <summary>How strong the wind is, whatever its way (<see cref="Wind"/>).</summary>
    public double WindSpeed => Math.Abs(Wind);
}
