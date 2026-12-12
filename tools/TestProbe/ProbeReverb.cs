using Triforge.Api;

namespace Probe;

/// <summary>
/// PROBE=busreverb: the modding docs' sound bus example (docs/MODDING.md, "Le son"), as written there: a small
/// reverb on the sound effects, big in rooms and caves, light outdoors, its changes gliding. Logs "reverb:".
/// </summary>
internal static class ProbeReverb
{
    public static void Start(ModContext ctx)
    {
        // --- the docs' example -----------------------------------------------------------------------------------
        var bus = Game.Sound.CreateBus(ctx, "reverb");
        var reverb = new Reverb(bus.SampleRate);
        bus.Effects = 0.6f;            // every sound effect, at 60 %
        bus.SetEffect(SoundEffect.LowHealthBeep, 0);   // but the low-health beep: none
        bus.Process = reverb.Process;
        Game.Events.World.RoomEntered.Subscribe(_ => reverb.Target = 0.86f);   // indoors: a long tail
        Game.Events.World.AreaEntered.Subscribe(_ => reverb.Target = 0.35f);   // outdoors: a short one
        // ---------------------------------------------------------------------------------------------------------

        int frame = 0;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (++frame % 60 == 0)
                ctx.Log($"reverb: frame {frame} target {reverb.Target:0.00} size {reverb.Size:0.00} input {bus.InputPeak:0.000} processing {bus.Process != null}");
        });
    }
}

/// <summary>The docs' example: Schroeder's reverb (4 combs, 2 all-passes a side), its size gliding to Target.</summary>
internal sealed class Reverb
{
    private readonly float[][] _comb, _pass;
    private readonly int[] _ci = new int[8], _pi = new int[4];
    private readonly float[] _low = new float[8];
    public float Target = 0.35f, Size = 0.35f;

    public Reverb(int rate)
    {
        int[] combs = { 1116, 1188, 1277, 1356 }, passes = { 556, 441 };
        _comb = new float[8][];
        _pass = new float[4][];
        for (int i = 0; i < 8; i++)   // the right side a little longer: a wide sound
            _comb[i] = new float[(combs[i % 4] + (i / 4) * 23) * rate / 44100];
        for (int i = 0; i < 4; i++)
            _pass[i] = new float[(passes[i % 2] + (i / 2) * 23) * rate / 44100];
    }

    public void Process(SoundBusBlock block)
    {
        Size += (Target - Size) * 0.05f;   // a room's change glides over a few blocks
        var input = block.Input;
        var output = block.Output;
        for (int f = 0; f < block.Frames; f++)
            for (int side = 0; side < 2; side++)
            {
                float x = input[f * 2 + side] * 0.25f, y = 0;
                for (int c = side * 4; c < side * 4 + 4; c++)
                {
                    var buf = _comb[c];
                    float o = buf[_ci[c]];
                    _low[c] = o * 0.7f + _low[c] * 0.3f;          // damping: the tail darker
                    buf[_ci[c]] = x + _low[c] * Size;
                    _ci[c] = (_ci[c] + 1) % buf.Length;
                    y += o;
                }
                for (int a = side * 2; a < side * 2 + 2; a++)
                {
                    var buf = _pass[a];
                    float o = buf[_pi[a]];
                    buf[_pi[a]] = y + o * 0.5f;
                    _pi[a] = (_pi[a] + 1) % buf.Length;
                    y = o - y;
                }
                output[f * 2 + side] = y;
            }
    }
}
