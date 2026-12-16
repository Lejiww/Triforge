using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Triforge.Engine.Achievements;
using Triforge.Modding;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

/// <summary>
/// An achievement (the game's own, or a mod's) and where the game file being played stands with it. Each game file has
/// its own; a game file's option can turn them off (nothing is unlocked then).
/// </summary>
public sealed class ModAchievement
{
    internal readonly Achievement Inner;
    internal ModAchievement(Achievement inner) => Inner = inner;

    /// <summary>"game.sword", or "&lt;mod id&gt;.&lt;its id&gt;".</summary>
    public string Id => Inner.Id;
    /// <summary>"game" for the original game's set, else the mod's id.</summary>
    public string Source => Inner.Source;
    /// <summary>Its name as the player reads it. Set null: empty.</summary>
    public string Name { get => Inner.Name; set => Inner.Name = value ?? ""; }
    /// <summary>What to do for it, as the player reads it. Set null: empty.</summary>
    public string Description { get => Inner.Description; set => Inner.Description = value ?? ""; }
    /// <summary>Shown as "???" until unlocked.</summary>
    public bool Hidden { get => Inner.Hidden; set => Inner.Hidden = value; }
    /// <summary>0: unlocked by <see cref="Unlock"/>; else unlocked when <see cref="Progress"/> reaches it (a progress bar).</summary>
    public int Goal => Inner.Goal;
    /// <summary>Its icon: a frame of a picture (null: the engine's Triforce).</summary>
    public ModImage Icon { get => Inner.Icon as ModImage; set => Inner.Icon = value; }
    /// <summary>Which frame of <see cref="Icon"/> is its icon (0: the first).</summary>
    public int IconFrame { get => Inner.IconFrame; set => Inner.IconFrame = value; }
    /// <summary>What plays when its card shows; null: its mod's (<see cref="ModAchievementSet.Sound"/>), else the
    /// default (<see cref="GameAchievements.DefaultSound"/>).</summary>
    public AchievementSound Sound { get => AchievementSound.Of(Inner.Sound); set => Inner.Sound = value?.Inner; }

    /// <summary>Unlocked in the game file being played.</summary>
    public bool IsUnlocked => Inner.IsUnlocked;
    /// <summary>When it was unlocked (local time), null while it is not.</summary>
    public DateTime? UnlockedAt => Inner.UnlockedAt;
    /// <summary>Unlocked with no state loaded, no turbo and no debug mode since the game file was opened.</summary>
    public bool Clean => Inner.Clean;

    /// <summary>
    /// Where the game file stands (0 to <see cref="Goal"/>); set it as the player goes on: reaching the goal unlocks it.
    /// The game's own set measures itself.
    /// </summary>
    public int Progress
    {
        get => Inner.Progress;
        set
        {
            if (Inner.Source == Achievement.GameSource)
                throw new InvalidOperationException("the original game's achievements measure themselves");
            AchievementBook.SetProgress(Inner, value);
        }
    }

    /// <summary>Unlocks it in the game file being played (the card shows); false when it already was or achievements are off.</summary>
    public bool Unlock()
    {
        if (Inner.Source == Achievement.GameSource)
            throw new InvalidOperationException("the original game's achievements unlock themselves");
        return AchievementBook.Unlock(Inner);
    }

    /// <summary>Its id and where it stands ("unlocked", "locked", or its progress over its goal), for logs.</summary>
    public override string ToString() => Inner.ToString();
}

/// <summary>
/// What plays when an achievement's card shows (<see cref="ModAchievement.Sound"/>, <see cref="ModAchievementSet.Sound"/>,
/// <see cref="GameAchievements.DefaultSound"/>): one of the game's own sound effects, a sound file of a mod, or nothing.
/// </summary>
public sealed class AchievementSound
{
    internal readonly UnlockSound Inner;
    private AchievementSound(UnlockSound inner) => Inner = inner;

    internal static AchievementSound Of(UnlockSound s) => s == null ? null : new AchievementSound(s);

    /// <summary>No sound.</summary>
    public static AchievementSound None { get; } = new(UnlockSound.None);

    /// <summary>
    /// One of the game's own sound effects, as the game plays it (<see cref="SoundEffect.Secret"/>,
    /// <see cref="SoundEffect.HeartContainer"/>, <see cref="SoundEffect.Chime"/>, <see cref="SoundEffect.ItemGet"/>...).
    /// </summary>
    public static AchievementSound Game(SoundEffect effect)
    {
        var (channel, id) = GameSound.Split(effect);
        return new(UnlockSound.GameEffect(id, channel));
    }

    /// <summary>A sound file of the mod (.wav, .ogg, .mp3), its path in the mod's folder ("Sounds/fanfare.ogg").</summary>
    public static AchievementSound File(ModContext ctx, string file)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        string path = ctx.PathOf(file);
        if (!System.IO.File.Exists(path))
            throw new FileNotFoundException($"no sound file {file} in the mod's folder", path);
        return new(UnlockSound.FromFile(path));
    }

    /// <summary>
    /// From a text, as Content/achievements.json gives it: "none", "game:Secret" (a <see cref="SoundEffect"/> by name;
    /// also "game:0x1B", channel 2, and "game:1:0x2C"), or a sound
    /// file's path in the mod's folder.
    /// </summary>
    public static AchievementSound Parse(ModContext ctx, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("a sound: none, game:0xNN, game:1:0xNN or a file", nameof(text));
        text = text.Trim();
        if (text.Equals("none", StringComparison.OrdinalIgnoreCase))
            return None;
        if (text.StartsWith("game:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = text[5..].Split(':');
            static int Num(string v) => v.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToInt32(v[2..], 16) : int.Parse(v);
            if (parts.Length == 1 && Enum.TryParse<SoundEffect>(parts[0], true, out var named))
                return Game(named);   // game:Secret
            return parts.Length == 1 ? Game((SoundEffect)(0x200 | Num(parts[0]))) : Game((SoundEffect)(Num(parts[0]) << 8 | Num(parts[1])));
        }
        return File(ctx, text);
    }

    /// <summary>Plays it now (to hear it in a mod's options...).</summary>
    public void Play() => Inner.Play();

    /// <summary>The sound's file, else the game's sound it is ("game:" and its numbers), else "none".</summary>
    public override string ToString() => Inner.ToString();
}

/// <summary>An achievement unlocked (<see cref="GameAchievements.Unlocked"/>).</summary>
public sealed class AchievementArgs : EventArgs
{
    /// <summary>The achievement unlocked.</summary>
    public ModAchievement Achievement { get; internal init; }
    /// <summary>Found already done when the game file opened (no card of its own).</summary>
    public bool WasDone { get; internal init; }
}

/// <summary>
/// The achievements (<c>Game.Achievements</c>): the original game's set and every mod's, as the game file being played
/// has them. A mod adds its own with its <see cref="ModContext.Achievements"/> (in C#, or in its Content/achievements.json).
/// </summary>
public sealed class GameAchievements
{
    /// <summary>The one GameAchievements (<c>Game</c> gives it).</summary>
    internal static readonly GameAchievements Instance = new();

    private readonly Dictionary<Achievement, ModAchievement> _wrappers = new();

    private GameAchievements()
    {
        AchievementBook.Unlocked += (a, quiet) => Unlocked.Raise(new AchievementArgs { Achievement = Wrap(a), WasDone = quiet });
        AchievementArt.DrawIcon = (p, box, a) =>
        {
            if (a.Icon is not ModImage image)
                return false;
            p.Image(image, a.IconFrame, box);
            return true;
        };
        AchievementArt.SourceName = id => ModLoader.Contexts.FirstOrDefault(c => c.Mod.Id == id)?.Mod.Name;
    }

    /// <summary>An achievement unlocked in the game file being played (the original game's or a mod's).</summary>
    public GameEvent<AchievementArgs> Unlocked { get; } = new("Achievements.Unlocked");

    /// <summary>What plays when a card shows, for every achievement with no sound of its own nor of its mod (the game's
    /// "game file chosen", channel 1 0x2C, unless a mod changes it; <see cref="AchievementSound.None"/>: silent).</summary>
    public AchievementSound DefaultSound
    {
        get => AchievementSound.Of(AchievementBook.DefaultSound);
        set => AchievementBook.DefaultSound = value?.Inner ?? UnlockSound.None;
    }

    /// <summary>The game file being played earns achievements (one is played, its option is on).</summary>
    public bool Enabled => AchievementBook.Active;

    /// <summary>Every achievement: the original game's first, then the mods'.</summary>
    public IReadOnlyList<ModAchievement> All => AchievementBook.All.Select(Wrap).ToList();

    /// <summary>The one with that id ("game.sword", "mymod.boss"), else null.</summary>
    public ModAchievement this[string id] => AchievementBook.Get(id) is { } a ? Wrap(a) : null;

    /// <summary>The original game's set (it unlocks itself, from the game's memory).</summary>
    public IEnumerable<ModAchievement> Original => All.Where(a => a.Source == Achievement.GameSource);

    internal ModAchievement Wrap(Achievement a)
    {
        lock (_wrappers)
        {
            if (!_wrappers.TryGetValue(a, out var w))
                _wrappers[a] = w = new ModAchievement(a);
            return w;
        }
    }

    // ---- a mod's Content/achievements.json

    private sealed class JsonAchievement
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Goal { get; set; }
        public bool Hidden { get; set; }
        public string Icon { get; set; }
        public int Frame { get; set; }
        public int FrameWidth { get; set; }
        public int FrameHeight { get; set; }
        public string Sound { get; set; }
    }

    /// <summary>After a mod's content loaded: its Content/achievements.json, when it has one.</summary>
    internal void LoadFile(ModContext ctx)
    {
        string path = ctx.PathOf(Path.Combine("Content", "achievements.json"));
        if (!File.Exists(path))
            return;
        var list = JsonSerializer.Deserialize<List<JsonAchievement>>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var images = new Dictionary<string, ModImage>();
        foreach (var j in list ?? new())
        {
            ModImage icon = null;
            if (!string.IsNullOrEmpty(j.Icon) && !images.TryGetValue(j.Icon, out icon))
                images[j.Icon] = icon = ctx.LoadImage(Path.Combine("Content", j.Icon), j.FrameWidth, j.FrameHeight);
            var a = ctx.Achievements.Add(j.Id, j.Name, j.Description, j.Goal, j.Hidden, icon, j.Frame);
            if (!string.IsNullOrEmpty(j.Sound))
                a.Sound = AchievementSound.Parse(ctx, j.Sound);
        }
        ModLog.Write(ctx.Mod.Id, $"achievements: {list?.Count ?? 0} from Content/achievements.json");
    }
}

/// <summary>A mod's own achievements (<see cref="ModContext.Achievements"/>): its ids are its own (the mod's id is put before).</summary>
public sealed class ModAchievementSet
{
    private readonly Mod _mod;
    internal ModAchievementSet(Mod mod) => _mod = mod;

    /// <summary>
    /// Adds an achievement of the mod (best in its Load or LoadContent): <paramref name="id"/> its own (letters, digits,
    /// '_'), <paramref name="goal"/> 0 to unlock it with <see cref="ModAchievement.Unlock"/>, else the count its
    /// <see cref="ModAchievement.Progress"/> reaches; <paramref name="icon"/> a frame of a picture (null: the Triforce).
    /// </summary>
    public ModAchievement Add(string id, string name, string description, int goal = 0, bool hidden = false, ModImage icon = null, int frame = 0)
    {
        if (string.IsNullOrEmpty(id) || !id.All(c => char.IsLetterOrDigit(c) || c == '_'))
            throw new ArgumentException("an achievement's id: letters, digits and '_'", nameof(id));
        if (goal < 0)
            throw new ArgumentOutOfRangeException(nameof(goal));
        if (_mod.Id == Achievement.GameSource)
            throw new InvalidOperationException($"a mod named '{Achievement.GameSource}' cannot have achievements (the original game's set)");
        var a = AchievementBook.Add(new Achievement(_mod.Id, id, name, description)
        {
            Goal = goal, Hidden = hidden, Icon = icon, IconFrame = frame,
        });
        return GameAchievements.Instance.Wrap(a);
    }

    /// <summary>What plays when the card of one of the mod's achievements shows, for those with no sound of their own
    /// (null: the default, <see cref="GameAchievements.DefaultSound"/>).</summary>
    public AchievementSound Sound
    {
        get => AchievementBook.SourceSounds.TryGetValue(_mod.Id, out var s) ? AchievementSound.Of(s) : null;
        set
        {
            if (value == null) AchievementBook.SourceSounds.Remove(_mod.Id);
            else AchievementBook.SourceSounds[_mod.Id] = value.Inner;
        }
    }

    /// <summary>The mod's achievement with that id (its own, without the mod's id), else null.</summary>
    public ModAchievement this[string id] => GameAchievements.Instance[$"{_mod.Id}.{id}"];

    /// <summary>The mod's achievements.</summary>
    public IEnumerable<ModAchievement> All => GameAchievements.Instance.All.Where(a => a.Source == _mod.Id);
}
