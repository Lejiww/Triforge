using System.Text;
using Triforge.Music;

// Checks the music packs' decoders without listening (dev tool):
//   decode IN OUT.wav [FRAMES]   IN through MusicSource (loops followed as the player does) to 16-bit .wav at its rate
//   opuz IN.pcm OUT.opuz [LOOP]  an MSU-1 .pcm to zelda3's .opuz (other/msu/encode_opus.py's layout), looping from its
//                                loop point unless LOOP = 0
switch (args.Length > 0 ? args[0] : "")
{
    case "decode": Decode(args[1], args[2], args.Length > 3 ? long.Parse(args[3]) : -1); break;
    case "opuz": Opuz(args[1], args[2], args.Length < 4 || args[3] != "0"); break;
    default: Console.WriteLine("decode IN OUT.wav [FRAMES] | opuz IN.pcm OUT.opuz [LOOP]"); return 1;
}
return 0;

static void Decode(string input, string output, long frames)
{
    using var s = MusicSource.Open(input);
    Console.WriteLine($"{Path.GetFileName(input)}: {s.Channels} ch, {s.SampleRate} Hz, loop {s.LoopStart}, loops itself {s.LoopsItself}");
    var pcm = new List<short>();
    var buf = new float[4096 * s.Channels];
    long done = 0;
    bool justLooped = false;
    while (frames < 0 || done < frames)
    {
        int n = s.Read(buf, (int)Math.Min(4096, frames < 0 ? 4096 : frames - done));
        if (n == 0)
        {
            if (frames < 0 || s.LoopsItself || justLooped)
                break;   // over (or nothing after looping: a seek that failed)
            s.Seek(Math.Max(0, s.LoopStart));   // as the player loops a file
            justLooped = true;
            continue;
        }
        justLooped = false;
        for (int i = 0; i < n * s.Channels; i++)
            pcm.Add((short)Math.Clamp((int)MathF.Round(buf[i] * 32768f), short.MinValue, short.MaxValue));
        done += n;
    }
    using var w = new BinaryWriter(File.Create(output));
    int ch = s.Channels, bytes = pcm.Count * 2;
    w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
    w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(s.SampleRate); w.Write(s.SampleRate * ch * 2);
    w.Write((short)(ch * 2)); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
    foreach (var v in pcm) w.Write(v);
    Console.WriteLine($"  {done} frames decoded");
}

static void Opuz(string input, string output, bool repeat)
{
    byte[] raw = File.ReadAllBytes(input);
    if (Encoding.ASCII.GetString(raw, 0, 4) != "MSU1") throw new InvalidDataException("expecting an MSU-1 .pcm");
    int repeatPos = BitConverter.ToInt32(raw, 4);
    int frames44 = (raw.Length - 8) / 4;
    // 44.1 -> 48 kHz (linear: enough for a test file)
    int frames48 = (int)((long)frames44 * 48000 / 44100);
    var audio = new List<float>(frames48 * 2);
    for (int i = 0; i < frames48; i++)
    {
        double p = i * 44100.0 / 48000; int a = (int)p; double f = p - a; int b = Math.Min(a + 1, frames44 - 1);
        for (int c = 0; c < 2; c++)
            audio.Add((float)((BitConverter.ToInt16(raw, 8 + (a * 2 + c) * 2) * (1 - f) + BitConverter.ToInt16(raw, 8 + (b * 2 + c) * 2) * f) / 32768));
    }
    repeatPos = (int)((long)repeatPos * 48000 / 44100);
    Concentus.OpusCodecFactory.AttemptToUseNativeLibrary = false;
    var enc = Concentus.OpusCodecFactory.CreateEncoder(48000, 2, Concentus.Enums.OpusApplication.OPUS_APPLICATION_AUDIO);
    enc.UseVBR = true; enc.Complexity = 10; enc.Bitrate = 128000; enc.ForceMode = Concentus.Enums.OpusMode.MODE_CELT_ONLY;
    int preskip = enc.Lookahead;
    audio.AddRange(new float[preskip * 2]);
    while (audio.Count % (960 * 2) != 0) audio.Add(0);
    var result = new List<byte>();
    var frameList = new List<(int sample, int offs)>();
    var packet = new byte[1275];
    for (int i = 0; i < audio.Count / 1920; i++)
    {
        int len = enc.Encode(audio.GetRange(i * 1920, 1920).ToArray(), 960, packet, packet.Length);
        int code = len, start = 0;
        if (packet[0] == 0xfc) { start = 1; code = (len - 1) | 0x8000; }
        frameList.Add((i * 960, result.Count));
        result.AddRange(BitConverter.GetBytes((ushort)code));
        result.AddRange(packet.AsSpan(start, len - start).ToArray());
    }
    var ranges = repeat ? new[] { (0, frames48, false), (repeatPos, frames48, true) } : new[] { (0, frames48, false) };
    var header = new List<byte>(Encoding.ASCII.GetBytes("OPUZ")); header.AddRange(BitConverter.GetBytes(0));
    int offs = 8 + ranges.Length * 10;
    for (int i = 0; i < ranges.Length; i++)
    {
        var (start, end, here) = ranges[i];
        var frame = frameList.Last(f => f.sample <= start);
        int flags = (preskip + start - frame.sample) | (here ? 0x4000 : 0) | (i == ranges.Length - 1 ? 0x8000 : 0);
        header.AddRange(BitConverter.GetBytes(frame.offs + offs));
        header.AddRange(BitConverter.GetBytes(end - start));
        header.AddRange(BitConverter.GetBytes((ushort)flags));
    }
    File.WriteAllBytes(output, header.Concat(result).ToArray());
    Console.WriteLine($"{output}: {frameList.Count} packets, repeat {(repeat ? repeatPos : -1)}");
}
