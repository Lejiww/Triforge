using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// An auxiliary sound bus of a mod (<see cref="GameSound.CreateBus"/>): the mod's own sound processing (reverb, echo,
/// filters...) on chosen sounds of the game, the game's own sound left as it is.
/// <para>
/// The bus receives the sounds the mod sends to it, each at a send level (0-1): the game's sound effects (all of them
/// with <see cref="Effects"/>, or one by one with <see cref="SetEffect"/>), its ambient loops (<see cref="Ambients"/>,
/// <see cref="SetAmbient"/>), the music (<see cref="Music"/>), and the mod's own sound files
/// (<see cref="PlayEffectFile"/>). The game's sounds are taken from the sound chip's voices as they go into the mix,
/// with their volume and pan: the original synthesis is untouched, and an effect made of several voices counts as the
/// effect asked. A game effect a mod replaced by a file (<see cref="GameSound.ReplaceEffect"/>) is sent as that effect.
/// </para>
/// <para>
/// Each block of sound (one game frame's, about 1/60 s), <see cref="Process"/> gets the bus as stereo floats and
/// writes the wet sound only (the dry sound is already in the mix): it is mixed in with the same block, at
/// <see cref="Return"/>, in step with the game. Nothing is sent and nothing captured until a processor is set.
/// </para>
/// </summary>
public sealed class SoundBus
{
    private static readonly SoundBus[] s_open = new SoundBus[AudioBus.Max];
    private static readonly SoundBusBlock s_block = new();

    private readonly AudioBus.Bus _bus;
    private readonly ModContext _ctx;
    private Action<SoundBusBlock> _process;

    private SoundBus(ModContext ctx, string name, AudioBus.Bus bus)
    {
        _ctx = ctx;
        _bus = bus;
        Name = string.IsNullOrWhiteSpace(name) ? ctx.Mod.Id : name;
    }

    /// <summary>The mod that made it.</summary>
    public Mod Mod => _ctx.Mod;

    /// <summary>Its name (the logs say it).</summary>
    public string Name { get; }

    /// <summary>False once <see cref="Close"/>d.</summary>
    public bool IsOpen => s_open[_bus.Index] == this;

    /// <summary>
    /// The sound's rate (frames a second) the blocks come at: the player's sound quality option (a video recording's
    /// blocks give theirs in <see cref="SoundBusBlock.SampleRate"/>).
    /// </summary>
    public int SampleRate => AudioBus.SampleRate;

    /// <summary>
    /// The music's send level (0-1): the sound chip's music and the music files (a music pack, a mod's music).
    /// 0 at first.
    /// </summary>
    public float Music { get => _bus.Music; set => _bus.Music = Level(value); }

    /// <summary>
    /// The send level (0-1) of every game sound effect without one of its own (<see cref="SetEffect"/>): those of
    /// <see cref="GameSound.PlayEffect"/>'s channels 1 and 2 (Link, the menus, the sprites). 0 at first.
    /// </summary>
    public float Effects { get => _bus.Effects; set => _bus.Effects = Level(value); }

    /// <summary>The send level (0-1) of every ambient loop (rain, wind...) without one of its own (<see cref="SetAmbient"/>). 0 at first.</summary>
    public float Ambients { get => _bus.Ambients; set => _bus.Ambients = Level(value); }

    /// <summary>The wet sound's level into the mix (0-2). 1 at first.</summary>
    public float Return { get => _bus.Return; set => _bus.Return = float.IsNaN(value) ? 0 : Math.Clamp(value, 0, 2); }

    /// <summary>
    /// One game sound effect's own send level (0-1; 0: never sent, whatever <see cref="Effects"/> says), the effect's
    /// other parts with it.
    /// </summary>
    public void SetEffect(SoundEffect effect, float level) => _bus.EffectLevel[Key(effect)] = Level(level);

    /// <summary>That effect back to <see cref="Effects"/>'s level.</summary>
    public void ResetEffect(SoundEffect effect) => _bus.EffectLevel[Key(effect)] = float.NaN;

    /// <summary>The send level that effect gets (its own, else <see cref="Effects"/>).</summary>
    public float EffectLevel(SoundEffect effect)
    {
        float v = _bus.EffectLevel[Key(effect)];
        return float.IsNaN(v) ? _bus.Effects : v;
    }

    /// <summary>One ambient loop's own send level (0-1).</summary>
    public void SetAmbient(AmbientSound ambient, float level) => _bus.EffectLevel[Key(ambient)] = Level(level);

    /// <summary>That loop back to <see cref="Ambients"/>'s level.</summary>
    public void ResetAmbient(AmbientSound ambient) => _bus.EffectLevel[Key(ambient)] = float.NaN;

    /// <summary>The send level that ambient loop gets (its own, else <see cref="Ambients"/>).</summary>
    public float AmbientLevel(AmbientSound ambient)
    {
        float v = _bus.EffectLevel[Key(ambient)];
        return float.IsNaN(v) ? _bus.Ambients : v;
    }

    /// <summary>Nothing sent any more: <see cref="Music"/>, <see cref="Effects"/>, <see cref="Ambients"/> 0, every own level gone.</summary>
    public void ClearSends()
    {
        _bus.Music = _bus.Effects = _bus.Ambients = 0;
        Array.Fill(_bus.EffectLevel, float.NaN);
    }

    /// <summary>
    /// The processor, run for every block of sound: it reads <see cref="SoundBusBlock.Input"/> and writes the wet sound
    /// in <see cref="SoundBusBlock.Output"/> (cleared before). It runs on the sound's side of the game with the sound
    /// locked: keep it to the sound (no game objects), quick, and allocating nothing. One that throws is logged and
    /// taken away. Null: none (the bus captures nothing).
    /// </summary>
    public Action<SoundBusBlock> Process
    {
        get => _process;
        set
        {
            Audio.ZeldaApuLock();
            try
            {
                _process = IsOpen ? value : null;
                _bus.Processing = _process != null;
                AudioBus.Changed();
            }
            finally { Audio.ZeldaApuUnlock(); }
        }
    }

    /// <summary>The loudest sample (0-1) the bus received in the last block: to check what it hears.</summary>
    public float InputPeak => _bus.Peak;

    /// <summary>
    /// Plays a sound file of the mod (path in its folder: .ogg .mp3 .wav) once over the game's sound, as
    /// <see cref="GameSound.PlayEffectFile"/> (pan -1 left to 1 right), and sends it to this bus at
    /// <paramref name="send"/> (0-1). False: no such file / format, or the bus is closed.
    /// </summary>
    public bool PlayEffectFile(ModContext ctx, string file, float pan = 0, float send = 1) =>
        IsOpen && Audio.PlayEffect(ctx.PathOf(file), pan, _bus.Index, Level(send));

    /// <summary>The bus given back: nothing sent, its processor gone, its place free for another.</summary>
    public void Close()
    {
        Audio.ZeldaApuLock();
        try
        {
            if (!IsOpen)
                return;
            s_open[_bus.Index] = null;
            _process = null;
            _bus.Reset();
            _bus.Open = false;
            AudioBus.Changed();
        }
        finally { Audio.ZeldaApuUnlock(); }
    }

    /// <inheritdoc/>
    public override string ToString() => $"SoundBus {Name} ({Mod.Id})";

    // ---- the machinery -----------------------------------------------------------------------------------------

    /// <summary>A free bus for the mod; null when all are taken (logged).</summary>
    internal static SoundBus Open(ModContext ctx, string name)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        Audio.ZeldaApuLock();
        try
        {
            for (int i = 0; i < s_open.Length; i++)
                if (s_open[i] == null)
                {
                    var b = AudioBus.Buses[i];
                    b.Reset();
                    b.Open = true;
                    AudioBus.Changed();
                    return s_open[i] = new SoundBus(ctx, name, b);
                }
        }
        finally { Audio.ZeldaApuUnlock(); }
        ctx.LogWarning($"no sound bus left for \"{name}\": {AudioBus.Max} are open at most");
        return null;
    }

    /// <summary>The buses open now.</summary>
    internal static SoundBus[] All() => Array.FindAll(s_open, b => b != null);

    /// <summary>Every processor on its bus's block (the game's sound host, audio lock held).</summary>
    internal static void ProcessAll(int samples, int sampleRate)
    {
        foreach (var bus in s_open)
        {
            var p = bus?._process;
            if (p == null)
                continue;
            var b = bus._bus;
            Array.Clear(b.Output, 0, samples * 2);
            s_block.Set(bus, b.Input, b.Output, samples, sampleRate);
            try { p(s_block); }
            catch (Exception ex)
            {
                bus._process = null;
                b.Processing = false;
                AudioBus.Changed();
                Array.Clear(b.Output, 0, samples * 2);
                bus._ctx.LogError($"sound bus \"{bus.Name}\": its processor threw, taken away", ex);
            }
        }
    }

    private static float Level(float v) => float.IsNaN(v) ? 0 : Math.Clamp(v, 0, 1);

    private static int Key(SoundEffect effect)
    {
        var (channel, id) = GameSound.Split(effect);
        return channel * 256 + id;
    }

    private static int Key(AmbientSound ambient) =>
        (int)ambient is >= 1 and <= 0xff ? AudioBus.Ambient * 256 + (int)ambient
            : throw new ArgumentOutOfRangeException(nameof(ambient), ambient, "an ambient loop is 0x01-0xFF");
}

/// <summary>
/// One block of a <see cref="SoundBus"/>'s sound, given to its <see cref="SoundBus.Process"/>: stereo, interleaved
/// (left, right, left...), -1 to 1. The same object every time: keep nothing of it after the call.
/// </summary>
public sealed class SoundBusBlock
{
    private float[] _input, _output;

    internal SoundBusBlock() { }

    internal void Set(SoundBus bus, float[] input, float[] output, int frames, int rate)
    {
        Bus = bus;
        _input = input;
        _output = output;
        Frames = frames;
        SampleRate = rate;
    }

    /// <summary>The bus it belongs to.</summary>
    public SoundBus Bus { get; private set; }

    /// <summary>Its frames (a left and a right sample each): one game frame's sound.</summary>
    public int Frames { get; private set; }

    /// <summary>Frames a second.</summary>
    public int SampleRate { get; private set; }

    /// <summary>What the bus received: <see cref="Frames"/> x 2 samples.</summary>
    public ReadOnlySpan<float> Input => _input.AsSpan(0, Frames * 2);

    /// <summary>The wet sound to mix in, cleared before the call: <see cref="Frames"/> x 2 samples.</summary>
    public Span<float> Output => _output.AsSpan(0, Frames * 2);
}
