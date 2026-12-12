using Triforge.Api;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor.Engine;

/// <summary>
/// One picture of Link as the game draws it (a pose), with what the database needs to change it: its pieces (the game's
/// OAM), the colours drawn with, and for each of Link's own tiles (chars 0x00-0x04 and 0x10-0x14: the game copies them
/// each frame from his sheet, NMI_DoUpdates) the sheet's tile it came from. His sword, shield and items come from other
/// graphics: shown, not changed here.
/// </summary>
public sealed class LinkFrame
{
    public int Width { get; init; }
    public int Height { get; init; }
    public uint[] Pixels { get; init; }
    internal SpriteFrame.Piece[] Pieces { get; init; }
    public ushort[] Colours { get; init; }
    /// <summary>A char's sheet tile (0-895), for Link's own chars.</summary>
    public Dictionary<int, int> SheetTiles { get; init; }

    /// <summary>Where a pixel comes from: the front piece over it, and Link's sheet's pixel (x, y in the 128 x 448 sheet), or -1.</summary>
    public (int Piece, int SheetX, int SheetY)? Source(int x, int y)
    {
        for (int n = 0; n < Pieces.Length; n++)
        {
            var p = Pieces[n];
            if (x < p.X || y < p.Y || x >= p.X + p.Size || y >= p.Y + p.Size) continue;
            int xx = x - p.X, yy = y - p.Y;
            int sx = p.H ? p.Size - 1 - xx : xx, sy = p.V ? p.Size - 1 - yy : yy;
            int col = ((p.Char & 0xf) + (sx >> 3)) & 0xf, row = ((p.Char >> 4 & 0xf) + (sy >> 3)) & 0xf;
            int ch = (p.Char & 0x100) | row << 4 | col;
            if (!SheetTiles.TryGetValue(ch, out int t)) return (n, -1, -1);
            return (n, t % 16 * 8 + (sx & 7), t / 16 * 8 + (sy & 7));
        }
        return null;
    }

    /// <summary>The picture drawn again from Link's sheet as it is now (colour numbers 128 wide) in these colours (16).</summary>
    public uint[] Draw(byte[] sheet, Func<int, uint[]> colours)
    {
        var px = new uint[Width * Height];
        for (int n = Pieces.Length - 1; n >= 0; n--)
        {
            var p = Pieces[n];
            var pal = colours(p.Pal);
            for (int yy = 0; yy < p.Size; yy++)
                for (int xx = 0; xx < p.Size; xx++)
                {
                    int x = p.X + xx, y = p.Y + yy;
                    if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                    int sx = p.H ? p.Size - 1 - xx : xx, sy = p.V ? p.Size - 1 - yy : yy;
                    int col = ((p.Char & 0xf) + (sx >> 3)) & 0xf, row = ((p.Char >> 4 & 0xf) + (sy >> 3)) & 0xf;
                    int ch = (p.Char & 0x100) | row << 4 | col;
                    if (!SheetTiles.TryGetValue(ch, out int t)) { if (Pixels[y * Width + x] != 0) px[y * Width + x] = Pixels[y * Width + x]; continue; }
                    int v = sheet[(t / 16 * 8 + (sy & 7)) * 128 + t % 16 * 8 + (sx & 7)];
                    if (v != 0) px[y * Width + x] = pal[v];
                }
        }
        return px;
    }
}

/// <summary>A pose of Link (standing, walking, the sword...) and its pictures.</summary>
public sealed class LinkPose
{
    public string Name { get; init; }
    public List<LinkFrame> Frames { get; } = new();
}

/// <summary>
/// Link for the database (Link tab): his sheet (kLinkGraphics: 896 tiles of 4 bits a pixel, shown 128 x 448 as colour
/// numbers 0-15), the gloves' colours (the game keeps them in its code: the database file), his poses as the game draws
/// them (captured by playing him in the editor's game, its state put back after).
/// </summary>
public sealed class LinkModel
{
    public const int SheetBytes = 0x7000, Width = 128, Height = 448;
    public byte[] Indexes { get; set; }
    private byte[] _saved;
    public int[] Gloves { get; set; }
    public int[] OriginalGloves { get; init; }
    public List<LinkPose> Poses { get; private set; }

    public bool SheetChanged => !Indexes.AsSpan().SequenceEqual(_saved);

    public static LinkModel Load(GameDataFile f, int[] gloves)
    {
        var raw = f.Get("kLinkGraphics");
        var m = new LinkModel { Indexes = Decode(raw), Gloves = gloves?.ToArray() ?? LoadGfx.kGlovesColor.Select(c => (int)c).ToArray(), OriginalGloves = LoadGfx.kGlovesColor.Select(c => (int)c).ToArray() };
        m._saved = m.Indexes.ToArray();
        return m;
    }

    /// <summary>4 bits a pixel tiles (32 bytes each) to colour numbers, 16 tiles a row.</summary>
    public static byte[] Decode(byte[] raw)
    {
        var px = new byte[Width * Height];
        for (int t = 0; t < raw.Length / 32 && t < 896; t++)
            for (int y = 0; y < 8; y++)
            {
                byte b0 = raw[t * 32 + y * 2], b1 = raw[t * 32 + y * 2 + 1], b2 = raw[t * 32 + 16 + y * 2], b3 = raw[t * 32 + 16 + y * 2 + 1];
                for (int x = 0; x < 8; x++)
                {
                    int bit = 7 - x;
                    px[(t / 16 * 8 + y) * Width + t % 16 * 8 + x] = (byte)((b0 >> bit & 1) | (b1 >> bit & 1) << 1 | (b2 >> bit & 1) << 2 | (b3 >> bit & 1) << 3);
                }
            }
        return px;
    }

    public static byte[] Encode(byte[] px)
    {
        var raw = new byte[SheetBytes];
        for (int t = 0; t < 896; t++)
            for (int y = 0; y < 8; y++)
            {
                int b0 = 0, b1 = 0, b2 = 0, b3 = 0;
                for (int x = 0; x < 8; x++)
                {
                    int v = px[(t / 16 * 8 + y) * Width + t % 16 * 8 + x], bit = 7 - x;
                    b0 |= (v & 1) << bit; b1 |= (v >> 1 & 1) << bit; b2 |= (v >> 2 & 1) << bit; b3 |= (v >> 3 & 1) << bit;
                }
                raw[t * 32 + y * 2] = (byte)b0; raw[t * 32 + y * 2 + 1] = (byte)b1; raw[t * 32 + 16 + y * 2] = (byte)b2; raw[t * 32 + 16 + y * 2 + 1] = (byte)b3;
            }
        return raw;
    }

    /// <summary>Said saved (the game data saved with the sheet written into it).</summary>
    public void MarkSaved() => _saved = Indexes.ToArray();

    /// <summary>The sheet written into the game data when changed.</summary>
    public void WriteTo(GameDataFile f, bool copy = false)
    {
        if (!SheetChanged) return;
        f.Set("kLinkGraphics", Encode(Indexes));
        if (!copy) _saved = Indexes.ToArray();   // (a copy for a test: still to save)
    }

    // ---------------------------------------------------------------- his poses, as the game draws them

    /// <summary>
    /// Link played in the editor's game before his house's door with a sword and a shield (standing and walking each way,
    /// the sword each way, the spin attack), each picture he shows kept once, the game's state put back after.
    /// </summary>
    public Task<List<LinkPose>> CapturePoses() => Poses != null ? Task.FromResult(Poses) : GameEngine.Run(() =>
    {
        var poses = new List<LinkPose>();
        var ram = (byte[])g_ram.Clone();
        var vram = (ushort[])ZeldaRtl.Env.vram.Clone();
        try
        {
            if (!GameEngine.GoTo(0x2c, 13, 16)) return poses;   // on the grass before his house's door (the area's middle is water)
            // awake and on his feet (the editor's game starts with him asleep in bed: only his head shows)
            // and past the story's start (the game lets him use his sword from then: sram_progress_indicator)
            sram_progress_indicator = 2;
            player_sleep_in_bed_state = 0; link_player_handler_state = 0; link_visibility_status = 0; link_is_in_deep_water = 0;
            link_sword_type = 1; link_shield_type = 1;
            LoadGfx.DecompressSwordGraphics();
            LoadGfx.DecompressShieldGraphics();
            for (int i = 0; i < 8; i++) ZeldaRtl.RunFrame(0);
            const int Up = 16, Down = 32, Left = 64, Right = 128, B = 1;
            var dirs = new[] { ("down", Down), ("up", Up), ("left", Left), ("right", Right) };
            LinkPose Pose(string name) { var p = new LinkPose { Name = name }; poses.Add(p); return p; }
            void Run(LinkPose p, int input, int frames) { for (int i = 0; i < frames; i++) { ZeldaRtl.RunFrame(input); Keep(p); } }
            foreach (var (n, d) in dirs) { var p = Pose("Standing " + n); ZeldaRtl.RunFrame(d); Run(p, 0, 12); }
            foreach (var (n, d) in dirs) { var p = Pose("Walking " + n); Run(p, d, 40); Run(null, d ^ (d is Up or Down ? Up | Down : Left | Right), 40); }
            foreach (var (n, d) in dirs) { var p = Pose("Sword " + n); ZeldaRtl.RunFrame(d); Run(null, 0, 4); Run(p, B, 1); Run(p, 0, 24); }
            { var p = Pose("Spin attack"); Run(null, B, 1); Run(p, B, 70); Run(p, 0, 50); }
        }
        catch (Exception e) { GameEngine.Note("link poses: " + e.Message); }
        finally
        {
            Array.Copy(ram, g_ram, ram.Length);
            Array.Copy(vram, ZeldaRtl.Env.vram, vram.Length);
        }
        poses.RemoveAll(p => p.Frames.Count == 0);
        Poses = poses;
        return poses;
    });

    // what the game drew of Link this frame (his chars 0x00-0x3F), once
    private static void Keep(LinkPose pose)
    {
        if (pose == null) return;
        var pieces = new List<SpriteFrame.Piece>();
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        for (int i = 0; i < 128; i++)
        {
            int at = 0x800 + i * 4;
            if (g_ram[at + 1] == 0xf0) continue;
            byte flags = g_ram[at + 3];
            int ch = g_ram[at + 2] | (flags & 1) << 8;
            if (ch >= 0x40) continue;
            byte ext = g_ram[0xa20 + i];
            int px = g_ram[at] | (ext & 1) << 8; if (px >= 256) px -= 512;
            int py = g_ram[at + 1]; if (py >= 0xe0) py -= 256;
            int size = (ext & 2) != 0 ? 16 : 8;
            pieces.Add(new SpriteFrame.Piece(px, py, ch, flags >> 1 & 7, (flags & 0x40) != 0, (flags & 0x80) != 0, size));
            left = Math.Min(left, px); top = Math.Min(top, py); right = Math.Max(right, px + size); bottom = Math.Max(bottom, py + size);
        }
        if (pieces.Count == 0) return;
        int w = right - left, h = bottom - top;
        var colours = new ushort[128];
        for (int c = 0; c < 128; c++) colours[c] = Get_aux_palette_buffer(0x80 + c);
        var placed = pieces.Select(p => p with { X = p.X - left, Y = p.Y - top }).ToArray();
        // Link's own chars: copied from his sheet at the DMA sources (NMI_DoUpdates: 0x4100 <- 0, 0x4120 <- 1, 0x4140 <- 2;
        // 0x4000 <- 3, 0x4020 <- 4, 0x4040 <- 5; 0x40 bytes = two tiles, 0x20 one)
        var tiles = new Dictionary<int, int>();
        void Map(int ch, int src, int count) { for (int k = 0; k < count; k++) tiles[ch + k] = (src - 0x8000) / 32 + k; }
        Map(0x10, dma_source_addr_0, 2); Map(0x12, dma_source_addr_1, 2); Map(0x14, dma_source_addr_2, 1);
        Map(0x00, dma_source_addr_3, 2); Map(0x02, dma_source_addr_4, 2); Map(0x04, dma_source_addr_5, 1);
        foreach (var k in tiles.Keys.ToList()) if (tiles[k] < 0 || tiles[k] >= 896) tiles.Remove(k);
        var vram = ZeldaRtl.Env.vram;
        var px32 = new uint[w * h];
        for (int n = placed.Length - 1; n >= 0; n--)
        {
            var p = placed[n];
            for (int yy = 0; yy < p.Size; yy++)
                for (int xx = 0; xx < p.Size; xx++)
                {
                    int sx = p.H ? p.Size - 1 - xx : xx, sy = p.V ? p.Size - 1 - yy : yy;
                    int col = ((p.Char & 0xf) + (sx >> 3)) & 0xf, row = ((p.Char >> 4 & 0xf) + (sy >> 3)) & 0xf;
                    int tile = (p.Char & 0x100) | row << 4 | col;
                    int word = 0x4000 + tile * 16, bit = 7 - (sx & 7), r = sy & 7;
                    ushort w0 = vram[word + r], w1 = vram[word + 8 + r];
                    int idx = (w0 >> bit & 1) | (w0 >> (8 + bit) & 1) << 1 | (w1 >> bit & 1) << 2 | (w1 >> (8 + bit) & 1) << 3;
                    if (idx == 0) continue;
                    px32[(p.Y + yy) * w + p.X + xx] = GameSheets.FromSnes(colours[p.Pal * 16 + idx]);
                }
        }
        if (pose.Frames.Any(f => f.Width == w && f.Height == h && f.Pixels.AsSpan().SequenceEqual(px32))) return;
        pose.Frames.Add(new LinkFrame { Width = w, Height = h, Pixels = px32, Pieces = placed, Colours = colours, SheetTiles = tiles });
    }
}
