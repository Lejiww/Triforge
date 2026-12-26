using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>What a replay was recorded with: the fingerprint, and what puts another profile's game in the same way.</summary>
public sealed record ReplaySetup(SessionFingerprint Same, GameFileOptions Options = null, string[] Mods = null, string GameVersion = null);

/// <summary>What is told of a replay, for a reader who does not play it. Nothing that opens its states.</summary>
public sealed record ReplayAbout(string Triforge = null, string Started = null, string System = null);

/// <summary>
/// The pieces of a .tfreplay file, version 2: "TFREPLAY", the version (a byte), then pieces one after the other, each its
/// kind (a byte), its length (4 bytes) and its bytes. It can be written as the game is played, and a file cut short is
/// good up to there.
/// <list type="bullet">
/// <item>'A': <see cref="ReplayAbout"/> and the file's salt (JSON);</item>
/// <item>'W': <see cref="ReplaySetup"/>, for the states after it (packed JSON);</item>
/// <item>'S': the whole game at one moment, encrypted;</item>
/// <item>'I': the frames played from it, and a hash of the game after every <see cref="HashEvery"/> of them;</item>
/// <item>'L': lines of the bug log told meanwhile (packed text).</item>
/// </list>
/// A state holds the console's whole memory, so graphics and sounds of the original game: it is encrypted (AES-GCM) with
/// a key made from Link's graphics in the player's own game data, which only a ROM of the game gives. The key, or anything it
/// could be made from, is never written. (The whole file is not used: another version of Triforge may make it another way.)
/// </summary>
public static class ReplayFile
{
    public const byte Version = 2;
    /// <summary>In frames from the state's.</summary>
    public const int HashEvery = 60;
    public const int SaltSize = 16;

    internal static readonly byte[] Magic = Encoding.ASCII.GetBytes("TFREPLAY");
    private const int kNonce = 12, kTag = 16, kStateHead = 9, kMost = 128 << 20;
    private const byte kWhole = 1, kGoesOn = 2;

    private sealed record Head(byte[] Salt, ReplayAbout About);

    // ---------------------------------------------------------------- the key

    private static byte[] s_graphics;
    private static string s_graphicsOf;

    // Link's: the same in every official version of the game. From the file, not the memory: the mods change them there.
    private static byte[] Graphics()
    {
        string file = GameFolders.AssetsFile;
        lock (Magic)
        {
            if (s_graphics != null && s_graphicsOf == file)
                return s_graphics;
            byte[] assets = File.ReadAllBytes(file);
            int at = Assets.kNumberOfAssets * 4 + 88 + (int)BitConverter.ToUInt32(assets, 84), size = 0;
            for (int i = 0; i <= Assets.kLinkGraphics_idx; i++)
                (at, size) = ((at + size + 3) & ~3, (int)BitConverter.ToUInt32(assets, 88 + i * 4));
            s_graphicsOf = file;
            return s_graphics = SHA512.HashData(assets.AsSpan(at, size));
        }
    }

    private static byte[] Key(byte[] salt) => HKDF.DeriveKey(HashAlgorithmName.SHA256, Graphics(), 32, salt, Encoding.ASCII.GetBytes("Triforge replay state"));

    // ---------------------------------------------------------------- written

    public static byte[] Begin(byte[] salt, ReplayAbout about)
    {
        var o = new MemoryStream();
        o.Write(Magic);
        o.WriteByte(Version);
        o.Write(Piece('A', JsonSerializer.SerializeToUtf8Bytes(new Head(salt, about))));
        return o.ToArray();
    }

    public static byte[] Setup(ReplaySetup setup) => Piece('W', Packed(JsonSerializer.SerializeToUtf8Bytes(setup)));

    public static byte[] Lines(string lines) => Piece('L', Packed(Encoding.UTF8.GetBytes(lines)));

    /// <param name="before">the state before it in the file, to tell only what differs; null: it is told whole</param>
    /// <param name="goesOn">the frames before it lead to it (else something else changed the game there)</param>
    public static byte[] State(byte[] salt, long frame, byte[] state, byte[] before, bool goesOn)
    {
        byte[] plain = Packed(Differing(state, before));
        var piece = new byte[kStateHead + kNonce + kTag + plain.Length];
        BitConverter.TryWriteBytes(piece, frame);
        piece[8] = (byte)((before == null ? kWhole : 0) | (goesOn ? kGoesOn : 0));
        var nonce = piece.AsSpan(kStateHead, kNonce);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(Key(salt), kTag);
        aes.Encrypt(nonce, plain, piece.AsSpan(kStateHead + kNonce + kTag), piece.AsSpan(kStateHead + kNonce, kTag), piece.AsSpan(0, kStateHead));
        return Piece('S', piece);
    }

    public static byte[] Inputs(IReadOnlyList<FrameInput> frames, IReadOnlyCollection<ulong> hashes)
    {
        var o = new MemoryStream();
        var w = new BinaryWriter(o);
        w.Write7BitEncodedInt(frames.Count);
        for (int i = 0, run; i < frames.Count; i += run)
        {
            for (run = 1; i + run < frames.Count && frames[i + run] == frames[i]; run++) { }
            w.Write((ushort)(frames[i].Buttons & 0x7FFF | (frames[i].Music ? 0x8000 : 0)));
            w.Write7BitEncodedInt(run);
        }
        w.Write7BitEncodedInt(hashes.Count);
        foreach (ulong h in hashes)
            w.Write(h);
        return Piece('I', o.ToArray());
    }

    private static byte[] Piece(char kind, byte[] bytes)
    {
        var o = new byte[5 + bytes.Length];
        o[0] = (byte)kind;
        BitConverter.TryWriteBytes(o.AsSpan(1), bytes.Length);
        bytes.CopyTo(o, 5);
        return o;
    }

    // Most of a state is as it was in the one before, at the same place: nothing but zeros is left of that. Its own inverse.
    private static byte[] Differing(byte[] state, byte[] before)
    {
        if (before == null)
            return state;
        var o = (byte[])state.Clone();
        for (int i = Math.Min(o.Length, before.Length) - 1; i >= 0; i--)
            o[i] ^= before[i];
        return o;
    }

    private static byte[] Packed(byte[] b)
    {
        var o = new MemoryStream();
        using (var z = new BrotliStream(o, CompressionLevel.Optimal))
            z.Write(b);
        return o.ToArray();
    }

    private static byte[] Unpacked(byte[] b)
    {
        var o = new MemoryStream();
        using var z = new BrotliStream(new MemoryStream(b), CompressionMode.Decompress);
        var some = new byte[81920];
        for (int n; (n = z.Read(some)) > 0;)
        {
            o.Write(some, 0, n);
            if (o.Length > kMost)
                throw Damaged();
        }
        return o.ToArray();
    }

    private static InvalidDataException Damaged() => new("the file is damaged");

    /// <summary>One session's files, in order, as one (they have the same salt, and each begins with a whole state).</summary>
    public static byte[] Join(IReadOnlyList<byte[]> files) =>
        files.SelectMany((f, i) => i == 0 ? f.AsEnumerable() : f.Skip(Magic.Length + 1)).ToArray();

    // ---------------------------------------------------------------- read

    private static IEnumerable<(char Kind, byte[] Bytes)> Pieces(byte[] file)
    {
        for (int at = Magic.Length + 1; at + 5 <= file.Length;)
        {
            int size = BitConverter.ToInt32(file, at + 1);
            if (size < 0)
                throw Damaged();
            if (size > file.Length - at - 5)
                yield break;   // (cut while it was written)
            yield return ((char)file[at], file.AsSpan(at + 5, size).ToArray());
            at += 5 + size;
        }
    }

    public static bool Is(byte[] file) => file.Length > Magic.Length && file.AsSpan(0, Magic.Length).SequenceEqual(Magic);

    /// <summary>A replay file (any version). InvalidDataException: it is none, it is damaged, or its states cannot be opened here.</summary>
    public static ReplayRecording Read(byte[] file)
    {
        if (!Is(file))
            throw new InvalidDataException("not a replay");
        if (file[Magic.Length] == 0x1F)   // (version 1: packed as a whole from there)
            return ReadFirst(file);
        if (file[Magic.Length] != Version)
            throw new InvalidDataException("a replay of a newer version of the game");
        try
        {
            var r = new ReplayRecording();
            byte[] salt = null;
            ReplaySetup setup = null;
            ReplayPart part = null;
            foreach (var (kind, bytes) in Pieces(file))
                switch (kind)
                {
                    case 'A':
                        (salt, r.About) = JsonSerializer.Deserialize<Head>(bytes);
                        break;
                    case 'W':
                        setup = JsonSerializer.Deserialize<ReplaySetup>(Unpacked(bytes));
                        break;
                    case 'S':
                        if (bytes.Length < kStateHead + kNonce + kTag || salt == null || setup?.Same == null)
                            throw Damaged();
                        part = new ReplayPart(salt, bytes, (bytes[8] & kWhole) != 0 ? null : part ?? throw Damaged())
                        {
                            From = BitConverter.ToInt64(bytes), GoesOn = part != null && (bytes[8] & kGoesOn) != 0, Setup = setup,
                        };
                        r.Parts.Add(part);
                        break;
                    case 'I':
                        ReadInputs(part ?? throw Damaged(), bytes);
                        break;
                    case 'L':
                        r.Lines.AddRange(Encoding.UTF8.GetString(Unpacked(bytes)).Split('\n', StringSplitOptions.RemoveEmptyEntries));
                        break;
                }
            if (r.Parts.Count == 0)
                throw new InvalidDataException("it holds no game to play: no game file had been started");
            r.Parts[0].State();   // (one that cannot be opened is refused here, not once it is played)
            return r;
        }
        catch (Exception ex) when (ex is EndOfStreamException or JsonException or FormatException or ArgumentException or InvalidOperationException) { throw Damaged(); }
    }

    private static void ReadInputs(ReplayPart part, byte[] bytes)
    {
        var r = new BinaryReader(new MemoryStream(bytes));
        int Count(int most) => r.Read7BitEncodedInt() is var n && n >= 0 && n <= most ? n : throw Damaged();
        for (int left = Count(1 << 24); left > 0;)
        {
            ushort b = r.ReadUInt16();
            int run = Count(left);
            if (run == 0)
                throw Damaged();
            for (left -= run; run > 0; run--)
                part.Frames.Add(new FrameInput((ushort)(b & 0x7FFF), (b & 0x8000) != 0));
        }
        for (int n = Count(1 << 20); n > 0; n--)
            part.Hashes.Add(r.ReadUInt64());
    }

    private static ReplayRecording ReadFirst(byte[] file)
    {
        using var z = new GZipStream(new MemoryStream(file, Magic.Length, file.Length - Magic.Length), CompressionMode.Decompress);
        var r = new BinaryReader(z);
        if (r.ReadInt32() != 1)
            throw new InvalidDataException("a replay of a newer version of the game");
        var same = SessionFingerprint.FromJson(r.ReadString());
        var part = new ReplayPart(r.ReadBytes(r.ReadInt32())) { Setup = new(same) };
        int count = r.ReadInt32();
        while (part.Frames.Count < count)
        {
            var fi = new FrameInput(r.ReadUInt16(), r.ReadBoolean());
            int run = r.Read7BitEncodedInt();
            if (run <= 0 || run > count - part.Frames.Count)
                throw Damaged();
            for (; run > 0; run--)
                part.Frames.Add(fi);
        }
        return new ReplayRecording { Parts = { part } };
    }

    internal static byte[] Open(byte[] salt, byte[] piece, byte[] before)
    {
        var plain = new byte[piece.Length - kStateHead - kNonce - kTag];
        using var aes = new AesGcm(Key(salt), kTag);
        try
        {
            aes.Decrypt(piece.AsSpan(kStateHead, kNonce), piece.AsSpan(kStateHead + kNonce + kTag), piece.AsSpan(kStateHead + kNonce, kTag), plain, piece.AsSpan(0, kStateHead));
        }
        catch (CryptographicException) { throw new InvalidDataException("its game is locked with Link's graphics from the game data it was recorded with, and those here are not the same (Link changed in the GD Editor?), or the file is damaged"); }
        return Differing(Unpacked(plain), before);
    }
}

/// <summary>A replay file read: the game kept in parts, each from a state, and what the bug log told meanwhile.</summary>
public sealed class ReplayRecording
{
    public ReplayAbout About { get; set; } = new();
    public List<ReplayPart> Parts { get; } = new();
    public List<string> Lines { get; } = new();

    /// <summary>How many of its frames are played before that one of the session.</summary>
    public int IndexOf(long frame)
    {
        int before = 0;
        foreach (var p in Parts)
        {
            if (frame < p.From + p.Frames.Count)
                return before + (int)Math.Max(0, frame - p.From);
            before += p.Frames.Count;
        }
        return before;
    }

    /// <summary>The frames of the session between those two, from the nearest state before them; without the lines. Null: it has none.</summary>
    public ReplayRecording Cut(long from, long to)
    {
        var r = new ReplayRecording { About = About };
        foreach (var p in Parts)
            if (p.From + p.Frames.Count > from && p.From < to)
                r.Parts.Add(p.From + p.Frames.Count <= to ? p : p.UpTo((int)(to - p.From)));
        return r.Parts.Count == 0 ? null : r;
    }

    public byte[] ToBytes()
    {
        var o = new MemoryStream();
        byte[] salt = RandomNumberGenerator.GetBytes(ReplayFile.SaltSize), last = null;
        o.Write(ReplayFile.Begin(salt, About));
        ReplaySetup setup = null;
        for (int i = 0; i < Parts.Count; i++)
        {
            var p = Parts[i];
            if (!ReferenceEquals(p.Setup, setup))
                o.Write(ReplayFile.Setup(setup = p.Setup));
            o.Write(ReplayFile.State(salt, p.From, p.State(), i % 10 == 0 ? null : last, p.GoesOn));
            o.Write(ReplayFile.Inputs(p.Frames, p.Hashes));
            last = p.State();
        }
        if (Lines.Count != 0)
            o.Write(ReplayFile.Lines(string.Join('\n', Lines)));
        return o.ToArray();
    }
}

/// <summary>The game at one moment, and the frames played from it.</summary>
public sealed class ReplayPart
{
    private readonly byte[] _salt, _piece;
    private readonly ReplayPart _before;
    private byte[] _state;

    internal ReplayPart(byte[] salt, byte[] piece, ReplayPart before) => (_salt, _piece, _before) = (salt, piece, before);

    /// <summary>One in memory (a recording edited).</summary>
    public ReplayPart(byte[] state) => _state = state;

    /// <summary>The frame of the session its first one is.</summary>
    public long From { get; init; }
    /// <summary>The part before it leads to it.</summary>
    public bool GoesOn { get; init; }
    public ReplaySetup Setup { get; init; }
    public List<FrameInput> Frames { get; } = new();
    public List<ulong> Hashes { get; } = new();

    /// <summary>The game at its start (<see cref="ZeldaRtl.GameSnapshot"/>'s bytes).</summary>
    public byte[] State() => _state ??= ReplayFile.Open(_salt, _piece, _before?.State());

    /// <summary>It, stopped after that many of its frames.</summary>
    public ReplayPart UpTo(int frames)
    {
        var p = new ReplayPart(State()) { From = From, GoesOn = GoesOn, Setup = Setup };
        p.Frames.AddRange(Frames.Take(frames));
        p.Hashes.AddRange(Hashes.Take(frames / ReplayFile.HashEvery));
        return p;
    }

    public ZeldaRtl.GameSnapshot Start() => ZeldaRtl.GameSnapshot.FromBytes(State());
}
