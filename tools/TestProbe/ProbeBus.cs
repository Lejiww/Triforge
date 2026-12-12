using Triforge.Api;

namespace Probe;

/// <summary>
/// PROBE=bus (with --TF_AUDIOWAV=file, PSCRIPT walking out and swinging the sword): the sound buses, logged "bus:".
/// A: every effect (its wet a copy of its input times PBUSWET, 0 by default: the WAV then shows the dry mix untouched);
/// B: the music only; C: only the sword's swing (channel 1, effects 1-4), then a mod file played through it;
/// at 1030-1090 a music file (B hears it, A not); D: a processor that throws (logged, taken away). Also: a fifth bus refused, wrong arguments, Close and open again.
/// </summary>
internal static class ProbeBus
{
    private static SoundBus s_a, s_b, s_c, s_d;
    private static readonly float[] s_peak = new float[4];
    private static readonly int[] s_blocks = new int[4];
    private static int s_frame, s_dCalls;
    private static float s_wet;

    public static void Start(ModContext ctx)
    {
        s_wet = float.TryParse(Game.Launch.Get("PBUSWET") ?? "0", System.Globalization.CultureInfo.InvariantCulture, out var w) ? w : 0;
        s_a = Game.Sound.CreateBus(ctx, "effects");
        s_b = Game.Sound.CreateBus(ctx, "music");
        s_c = Game.Sound.CreateBus(ctx, "one");
        s_d = Game.Sound.CreateBus(ctx, "throws");
        var e = Game.Sound.CreateBus(ctx, "fifth");
        ctx.Log($"bus: open {Game.Sound.Buses.Count} ({string.Join(", ", Game.Sound.Buses.Select(b => b.Name))}), fifth {(e == null ? "refused" : "GIVEN")}, rate {s_a.SampleRate}");
        try { s_c.SetEffect((SoundEffect)0x301, 1); ctx.Log("bus: channel 3 ACCEPTED"); }
        catch (ArgumentOutOfRangeException) { ctx.Log("bus: channel 3 refused"); }
        try { s_c.SetEffect((SoundEffect)0x140, 1); ctx.Log("bus: effect 0x40 ACCEPTED"); }
        catch (ArgumentOutOfRangeException) { ctx.Log("bus: effect 0x40 refused"); }
        s_a.Effects = 1;
        s_a.Ambients = 1;
        s_a.Music = 3;   // clamped to 1, then 0 again
        ctx.Log($"bus: A music 3 -> {s_a.Music}");
        s_a.Music = 0;
        s_a.Return = 1;
        s_b.Music = 1;
        s_d.Effects = 1;
        s_d.Music = 1;
        // C: its own levels only
        s_c.SetEffect(SoundEffect.MapOpen, 0.5f);
        ctx.Log($"bus: C effect 2/0x10 {s_c.EffectLevel(SoundEffect.MapOpen)}, 1/0x10 {s_c.EffectLevel(SoundEffect.HammerPound)} (Effects {s_c.Effects})");
        s_c.ResetEffect(SoundEffect.MapOpen);
        for (int k = 1; k <= 4; k++)
            s_c.SetEffect((SoundEffect)(0x100 | k), 1);   // the sword's swing, whatever the sword (SwordSwing1-4)
        s_a.Process = Measure(0, copy: true);
        s_b.Process = Measure(1, copy: false);
        s_c.Process = Measure(2, copy: false);
        s_d.Process = b =>
        {
            if (++s_dCalls == 30)
                throw new InvalidOperationException("the probe's processor fails on purpose");
        };

        // a mod sound file (a 0.3 s tone) to play through C
        string tone = ctx.PathOf("probe_tone.wav");
        WriteTone(tone, s_a.SampleRate);

        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            s_frame++;
            if (s_frame == 900)
                ctx.Log($"bus: C plays the tone: {s_c.PlayEffectFile(ctx, "probe_tone.wav", 0.5f, 1)}");
            if (s_frame == 1030)
                ctx.Log($"bus: a music file plays: {Game.Sound.PlayMusicFile(ctx, "probe_tone.wav", 0)}");
            if (s_frame == 1090)
                Game.Sound.StopMusic();
            if (s_frame == 1000)
            {
                ctx.Log($"bus: D processor after throwing: {(s_d.Process == null ? "gone" : "STILL THERE")}, open {s_d.IsOpen}");
                s_d.Close();
                var again = Game.Sound.CreateBus(ctx, "again");
                ctx.Log($"bus: D closed (open {s_d.IsOpen}, its Process set: {Set(s_d)}), a new bus: {again?.Name ?? "NONE"}, open {Game.Sound.Buses.Count}");
                again?.Close();
            }
            if (s_frame % 30 == 0)
            {
                ctx.Log($"bus: frame {s_frame} peaks A {s_peak[0]:0.000} B {s_peak[1]:0.000} C {s_peak[2]:0.000} (blocks {s_blocks[0]}/{s_blocks[1]}/{s_blocks[2]}) music {(int)Game.Sound.LastMusic:x2}");
                Array.Clear(s_peak);
                Array.Clear(s_blocks);
            }
        });
    }

    private static bool Set(SoundBus b) { b.Process = _ => { }; return b.Process != null; }

    private static Action<SoundBusBlock> Measure(int i, bool copy) => b =>
    {
        var input = b.Input;
        float p = 0;
        foreach (var v in input)
            p = Math.Max(p, Math.Abs(v));
        s_peak[i] = Math.Max(s_peak[i], p);
        s_blocks[i]++;
        if (copy && s_wet != 0)
        {
            var o = b.Output;
            for (int k = 0; k < o.Length; k++)
                o[k] = input[k] * s_wet;
        }
    };

    private static void WriteTone(string path, int rate)
    {
        int n = rate * 3 / 10;
        using var f = new BinaryWriter(File.Create(path));
        f.Write("RIFF"u8); f.Write(36 + n * 4); f.Write("WAVEfmt "u8); f.Write(16); f.Write((short)1); f.Write((short)2);
        f.Write(rate); f.Write(rate * 4); f.Write((short)4); f.Write((short)16); f.Write("data"u8); f.Write(n * 4);
        for (int i = 0; i < n; i++)
        {
            short s = (short)(Math.Sin(i * 2 * Math.PI * 440 / rate) * 12000);
            f.Write(s); f.Write(s);
        }
    }
}
