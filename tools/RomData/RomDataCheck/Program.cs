using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Triforge.RomData;

// RomDataCheck [rom] [reference zelda3_assets.dat] [out.dat]: makes the game's data from the ROM and compares it, asset
// by asset, with the asset tool's (default: external/zelda3-reference's zelda3.sfc and zelda3_assets.dat).
// RomDataCheck --versions <rom A> <rom B> [outB.dat]: the data of two versions side by side, how much of each asset is
// the same (another version's RomLayout is right where its data is the USA's; what differs is its own: text, colours...).
// RomDataCheck <rom> x <dir> --dump-music: the sound banks' texts (the tool's sound_*.txt, sfx.txt).
string repo = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
string refDir = Path.Combine(repo, "external", "zelda3-reference");

if (args.Length >= 3 && args[0] == "--text")
{
    // RomDataCheck --text <rom> <message number>...: its messages as the text tool reads them
    var textRom = Rom.Load(args[1]);
    var strings = Text.ReadStrings(textRom, textRom.Version?.Language ?? "us");
    Console.WriteLine($"{textRom.Version?.Name}: {strings.Count} messages");
    foreach (string number in args.Skip(2))
    {
        int i = Convert.ToInt32(number, 16);
        Console.WriteLine($"{i:X3}: {strings[i]}");
    }
    return 0;
}

if (args.Length >= 2 && args[0] == "--credits")
{
    // RomDataCheck --credits <rom>: the credits' words (kEnding_MapData), the staff roll's lines and the scenes'
    // captions as word numbers: where each version keeps its credits' letters.
    var cr = Rom.Load(args[1]);
    var assets = GameDataBuilder.Read(GameDataBuilder.Build(cr)).ToDictionary(x => x.Name, x => x.Data);
    var md = assets["kEnding_MapData"];
    Console.WriteLine("map " + string.Join(" ", Enumerable.Range(0, md.Length / 2).Select(i => $"{md[i * 2] | md[i * 2 + 1] << 8:x4}")));
    var co = assets["kEnding_Credits_Offs"];
    var ct = assets["kEnding_Credits_Text"];
    for (int i = 0; i < co.Length / 2; i++)
    {
        int o = co[i * 2] | co[i * 2 + 1] << 8;
        if (o >= ct.Length || ct[o] == 0xff) continue;
        int n = ct[o + 1];
        Console.WriteLine($"staff {i} " + BitConverter.ToString(ct, o + 2, (n + 1) >> 1));
    }
    var eo = assets["kEnding0_Offs"];
    var ed = assets["kEnding0_Data"];
    for (int sc = 0; sc + 1 < eo.Length / 2; sc++)
    {
        int a0 = eo[sc * 2] | eo[sc * 2 + 1] << 8, b0 = eo[sc * 2 + 2] | eo[sc * 2 + 3] << 8;
        while (a0 < b0)
        {
            int w1 = ed[a0 + 2] | ed[a0 + 3] << 8;
            int m = (w1 >> 9) & 0x7f;
            Console.WriteLine($"scene {sc} " + BitConverter.ToString(ed, a0 + 4, m + 1));
            a0 += 4 + m + 1;
        }
    }
    return 0;
}

if (args.Length >= 3 && args[0] == "--sheets")
{
    // RomDataCheck --sheets <rom A> <rom B> [dump folder]: each graphics sheet of the two versions, decompressed, compared (the
    // numbers a mod gives a sheet must mean the same pictures in every version).
    var ra = Rom.Load(args[1]);
    var rb = Rom.Load(args[2]);
    Console.WriteLine($"A: {ra.Version?.Name}\nB: {rb.Version?.Name}");
    byte[] Sheet(Rom r, int i, bool sprite)
    {
        var lay = r.Version.Layout;
        if (sprite && i < 12) return r.GetBytes(lay.CompSpritePtrs(r)[i], 0x600);
        int ptr = sprite ? lay.CompSpritePtrs(r)[i] : lay.CompBgPtrs(r)[i];
        return Decompress.Run(r, ptr, false, out _);
    }
    foreach (bool sprite in new[] { true, false })
    {
        int n = sprite ? RomLayout.SpriteGfxCount : RomLayout.BgGfxCount;
        for (int i = 0; i < n; i++)
        {
            byte[] sa = Sheet(ra, i, sprite), sb = Sheet(rb, i, sprite);
            if (sa.AsSpan().SequenceEqual(sb)) continue;
            int m = Math.Min(sa.Length, sb.Length);
            int eq = Enumerable.Range(0, m).Count(k => sa[k] == sb[k]);
            // where it went: the same pictures under another number?
            int moved = -1;
            for (int j = 0; j < n && moved < 0; j++)
                if (j != i && Sheet(rb, j, sprite).AsSpan().SequenceEqual(sa)) moved = j;
            if (args.Length > 3)   // [dump folder]: both sheets' bytes, to look at
            {
                File.WriteAllBytes(Path.Combine(args[3], $"{(sprite ? "spr" : "bg")}{i}_a.bin"), sa);
                File.WriteAllBytes(Path.Combine(args[3], $"{(sprite ? "spr" : "bg")}{i}_b.bin"), sb);
            }
            Console.WriteLine($"{(sprite ? "sprite" : "bg"),-6} sheet {i,3}: {sa.Length,5} / {sb.Length,5} bytes, {100.0 * eq / Math.Max(sa.Length, sb.Length),5:0.0}% the same{(moved >= 0 ? $", A's pictures are B's sheet {moved}" : "")}");
        }
    }
    return 0;
}

if (args.Length >= 3 && args[0] == "--versions")
{
    var ra = Rom.Load(args[1]);
    var rb = Rom.Load(args[2]);
    Console.WriteLine($"A: {ra.Version?.Name ?? ra.Sha1}\nB: {rb.Version?.Name ?? rb.Sha1}");
    var da = GameDataBuilder.Read(GameDataBuilder.Build(ra));
    byte[] fileB = GameDataBuilder.Build(rb);
    if (args.Length > 3)
    {
        File.WriteAllBytes(args[3], fileB);
        if (GameDataBuilder.BuildTables(rb) is { } tables)
            File.WriteAllBytes(Path.ChangeExtension(args[3], ".tables"), tables);
    }
    var db = GameDataBuilder.Read(fileB);
    int same = 0;
    for (int i = 0; i < da.Count; i++)
    {
        var (name, va) = da[i];
        var vb = db[i].Data;
        if (db[i].Name != name) { Console.WriteLine($"#{i}: name {name} != {db[i].Name}"); continue; }
        if (va.AsSpan().SequenceEqual(vb)) { same++; continue; }
        int n = Math.Min(va.Length, vb.Length);
        int eq = Enumerable.Range(0, n).Count(k => va[k] == vb[k]);
        Console.WriteLine($"{name,-34} {va.Length,7} / {vb.Length,7} bytes, {100.0 * eq / Math.Max(1, Math.Max(va.Length, vb.Length)),5:0.0}% the same");
    }
    Console.WriteLine($"{same} of {da.Count} assets identical");
    return 0;
}

string romPath = args.Length > 0 ? args[0] : Path.Combine(refDir, "zelda3.sfc");
string refPath = args.Length > 1 ? args[1] : Path.Combine(refDir, "zelda3_assets.dat");
var rom = Rom.Load(romPath);
Console.WriteLine($"ROM {rom.Sha1}: {rom.Version?.Name ?? "unknown"}");
if (args.Length > 3 && args[3] == "--dump-music")
{
    foreach (string song in Music.Songs)
    {
        var e = Music.Extract(rom, RomLayout.Us, song);
        File.WriteAllText(Path.Combine(args[2], $"sound_{song}.txt"), e.SongText);
        if (e.SfxText != null) File.WriteAllText(Path.Combine(args[2], "sfx.txt"), e.SfxText);
    }
    return 0;
}
if (rom.Version?.Layout == RomLayout.Us)
{
    // the graphics' addresses the game's own table gives: the asset tool's (tables.py)
    bool ptrs = RomLayout.Us.CompSpritePtrs(rom).SequenceEqual(Names.CompSpritePtrsUs) && RomLayout.Us.CompBgPtrs(rom).SequenceEqual(Names.CompBgPtrsUs);
    Console.WriteLine(ptrs ? "graphics' table: the asset tool's kCompSpritePtrs / kCompBgPtrs" : "graphics' table: DIFFERENT from the asset tool's");
}
var sw = Stopwatch.StartNew();
byte[] made = GameDataBuilder.Build(rom, null, (f, what) => { });
Console.WriteLine($"made {made.Length} bytes in {sw.ElapsedMilliseconds} ms");
if (args.Length > 2)
    File.WriteAllBytes(args[2], made);
byte[] reference = File.ReadAllBytes(refPath);
var a = GameDataBuilder.Read(made);
var b = GameDataBuilder.Read(reference);
int bad = 0;
for (int i = 0; i < Math.Max(a.Count, b.Count); i++)
{
    if (i >= a.Count || i >= b.Count) { Console.WriteLine($"#{i}: missing ({(i < a.Count ? a[i].Name : "-")} / {(i < b.Count ? b[i].Name : "-")})"); bad++; continue; }
    if (a[i].Name != b[i].Name) { Console.WriteLine($"#{i}: name {a[i].Name} != {b[i].Name}"); bad++; continue; }
    if (!a[i].Data.AsSpan().SequenceEqual(b[i].Data))
    {
        int at = Enumerable.Range(0, Math.Min(a[i].Data.Length, b[i].Data.Length)).FirstOrDefault(k => a[i].Data[k] != b[i].Data[k], -1);
        Console.WriteLine($"#{i} {a[i].Name}: {a[i].Data.Length} / {b[i].Data.Length} bytes, first difference at {at}");
        bad++;
    }
}
bool same2 = made.AsSpan().SequenceEqual(reference);
Console.WriteLine(same2 ? "OK: identical to the asset tool's file" : $"DIFFERENT: {bad} asset(s)");
return same2 ? 0 : 1;
