namespace Triforge.Api;

// The world's time and weather (Game.Time, Game.Weather): what changed since the last frame, whoever changed it.
public sealed partial class EventHub
{
    /// <summary>The world's time (<see cref="Game.Time"/>): a new hour, a new day, a new season.</summary>
    public TimeEvents Time { get; } = new();

    /// <summary>The world's time (<see cref="Game.Time"/>): a new hour, a new day, a new season.</summary>
    public sealed class TimeEvents
    {
        internal TimeEvents() { }

        /// <summary>The clock shows a new hour (8:59 to 9:00), as time runs or as a mod sets it.</summary>
        public GameEvent<TimeChangedArgs> HourChanged { get; } = new("Time.HourChanged");
        /// <summary>A new day (after midnight), as time runs or as a mod sets it.</summary>
        public GameEvent<TimeChangedArgs> DayChanged { get; } = new("Time.DayChanged");
        /// <summary>A new season: its days are over, a mod set the time, or the season held all year changed.</summary>
        public GameEvent<SeasonChangedArgs> SeasonChanged { get; } = new("Time.SeasonChanged");
    }

    /// <summary>The world's weather (<see cref="Game.Weather"/>).</summary>
    public WeatherEvents Weather { get; } = new();

    /// <summary>The world's weather (<see cref="Game.Weather"/>).</summary>
    public sealed class WeatherEvents
    {
        internal WeatherEvents() { }

        /// <summary>The world's weather (<see cref="GameWeather.Kind"/>) is another, whichever mod changed it.</summary>
        public GameEvent<WeatherChangedArgs> Changed { get; } = new("Weather.Changed");
    }

    private double _minutes = double.NaN;
    private Season _season;
    private WeatherKind _weather;

    /// <summary>Once a frame, with the game's events: what Game.Time and Game.Weather say now against the last frame.
    /// The mod that makes time pass moves it on in its frame (Frame.Ended): seen here the frame after.</summary>
    internal void TimeAndWeather()
    {
        var t = GameTime.Instance;
        var w = GameWeather.Instance;
        double now = t.Minutes;
        if (double.IsNaN(_minutes))
        {
            (_minutes, _season, _weather) = (now, t.Season, w.Kind);
            return;
        }
        double was = _minutes;
        if (now != was)
        {
            _minutes = now;
            // the clock running moves it on by its minutes of a frame at most; anything else is a jump
            bool jumped = now < was || now - was > t.MinutesPerFrame + 1e-6;
            int hourWas = (int)(was / 60), hourNow = (int)(now / 60);
            if (hourNow != hourWas)
                Time.HourChanged.Raise(new TimeChangedArgs(was, now, jumped));
            if ((int)(now / t.DayLength) != (int)(was / t.DayLength))
                Time.DayChanged.Raise(new TimeChangedArgs(was, now, jumped));
        }
        var season = t.Season;
        if (season != _season)
        {
            var before = _season;
            _season = season;
            Time.SeasonChanged.Raise(new SeasonChangedArgs(before, season));
        }
        if (w.Kind != _weather)
        {
            var before = _weather;
            _weather = w.Kind;
            Weather.Changed.Raise(new WeatherChangedArgs(before, _weather));
        }
    }
}

/// <summary>The world's time before and now (<see cref="EventHub.TimeEvents"/>), in minutes since the game file's first day.</summary>
/// <param name="PreviousMinutes">The time before (<see cref="GameTime.Minutes"/>).</param>
/// <param name="Minutes">The time now.</param>
/// <param name="Jumped">Not the clock running: a game file loaded, a mod set the hour or skipped ahead, time turned back.</param>
public readonly record struct TimeChangedArgs(double PreviousMinutes, double Minutes, bool Jumped)
{
    /// <summary>The hour now, 0 .. 23.</summary>
    public int Hour => (int)(Minutes % (24 * 60) / 60);
    /// <summary>The day now, from 0 (<see cref="GameTime.Day"/>).</summary>
    public int Day => (int)(Minutes / (24 * 60));
}

/// <summary>The season before and now (<see cref="EventHub.TimeEvents.SeasonChanged"/>).</summary>
/// <param name="Previous">The season before.</param>
/// <param name="Current">The season now.</param>
public readonly record struct SeasonChangedArgs(Season Previous, Season Current);

/// <summary>The world's weather before and now (<see cref="EventHub.WeatherEvents.Changed"/>).</summary>
/// <param name="Previous">The weather before.</param>
/// <param name="Current">The weather now.</param>
public readonly record struct WeatherChangedArgs(WeatherKind Previous, WeatherKind Current);
