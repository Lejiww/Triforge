using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Modding;
using Triforge.Presentation.Ui;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The debug overlay (<c>Game.Ui.Debug</c>): what the game is doing, written straight over its picture with nothing behind
/// it, as Minecraft's F3. F3 shows or hides it, F3+B the actors' hitboxes - in the debug mode only (as the inspector).
/// Left: the engine, the game's module, the place, Link, the camera; right: the actors, the slots, the mods, the
/// memory, the network, the buttons held, then each mod's own lines (<see cref="Add"/>).
/// <code>
/// Game.Ui.Debug.Add("MyMod", () => $"rupees {Game.Link.Rupees}  hearts {Game.Link.Health}");
/// </code>
/// </summary>
public sealed class DebugOverlay
{
    private readonly List<(string Source, Func<string> Text)> _lines = new();
    private bool _on, _hitboxes;

    internal DebugOverlay() { }

    /// <summary>Shown (only in the debug mode: false otherwise, and setting it does nothing).</summary>
    public bool IsOn
    {
        get => _on && Inspector.Instance.IsAvailable;
        set => _on = value && Inspector.Instance.IsAvailable;
    }

    /// <summary>The actors' and Link's hitboxes drawn over the game (only in the debug mode).</summary>
    public bool Hitboxes
    {
        get => _hitboxes && Inspector.Instance.IsAvailable;
        set => _hitboxes = value && Inspector.Instance.IsAvailable;
    }

    /// <summary>
    /// A mod's line on the overlay (on the right, under its name), made each time it is drawn; several lines with
    /// '\n'. One that throws shows its error instead. Returns a token that takes it away.
    /// </summary>
    public IDisposable Add(string source, Func<string> text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var line = (source ?? "", text);
        lock (_lines) _lines.Add(line);
        return new Line(this, line);
    }

    // a line's token: Dispose takes it away
    private sealed class Line : IDisposable
    {
        private DebugOverlay _overlay;
        private readonly (string, Func<string>) _line;
        public Line(DebugOverlay o, (string, Func<string>) line) { _overlay = o; _line = line; }
        public void Dispose()
        {
            if (_overlay == null) return;
            lock (_overlay._lines) _overlay._lines.Remove(_line);
            _overlay = null;
        }
    }

    // ---- the program's side

    private static Func<(uint Frame, int Speed, bool Paused)> s_host;
    private static readonly Stopwatch s_clock = Stopwatch.StartNew();
    private static long s_lastTick;
    private static int s_pictures, s_pps, s_fps;
    private static uint s_lastFrame;

    /// <summary>The program: its frame count, speed and pause; the overlay drawn over the game from now on.</summary>
    internal static void Start(Func<(uint Frame, int Speed, bool Paused)> host)
    {
        s_host = host;
        UiScreens.AddHud(DrawHud);
        ModHost.Enemies.SpriteAfterDraw += SpriteDrawn;
    }

    // ---- what the game's sprites drew: one that drew nothing on the screen this frame is hidden (an item in a tree
    // waiting for Link's dash, a sprite under a bush...)
    private static readonly byte[] s_drawnAt = new byte[16];
    private static readonly bool[] s_shown = new bool[16];

    private static void SpriteDrawn(int k, int oamStart, int oamBytes)
    {
        if (k < 0 || k >= 16)
            return;
        bool shown = false;
        var ram = Triforge.ZeldaGame.Ram.g_ram;
        for (int a = oamStart; a < oamStart + oamBytes && a + 1 < Triforge.ZeldaGame.Oam.oam_buf + 0x200; a += 4)
            if (ram[a + 1] < 0xf0)   // (0xF0 and below the picture: the game's hidden entries; 0xE0-0xEF show in the extra lines)
            {
                shown = true;
                break;
            }
        s_shown[k] = shown;
        s_drawnAt[k] = frame_counter;
    }

    /// <summary>The actor is out of the picture (the camera's view, its wide sides included).</summary>
    internal static bool OffScreen(Actor a)
    {
        var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
        int e = ppu.extraLeftRight, sx = a.X - GameCamera.Instance.X - ppu.viewShiftX, sy = a.Y - a.Z - GameCamera.Instance.Y + ppu.viewShiftY;
        return sx < -e - 16 || sx > 256 + e || sy < -16 || sy > 224 + ppu.extraBottomMax;
    }

    /// <summary>The actor shows nothing on the screen now (a game's sprite that drew nothing this frame, in the picture).</summary>
    internal static bool IsHidden(Actor a) =>
        a is Sprite s && s.Slot < 16 && s.ModType == null && (s_drawnAt[s.Slot] != frame_counter || !s_shown[s.Slot]);

    /// <summary>
    /// The game shows its world steadily (in a room or an area, no transition, no menu): only then do the actors'
    /// places and the camera go together (the hitboxes, choosing an actor in the game).
    /// </summary>
    internal static bool WorldSteady => main_module_index is 7 or 9 && submodule_index == 0 && Game.World.Here != null;

    private static void DrawHud(UiPainter p)
    {
        var d = Game.Ui.Debug;
        Count();
        if (d.Hitboxes)
            DrawHitboxes(p, d.IsOn);
        if (d.IsOn)
            d.Draw(p);
    }

    // pictures and game frames a second
    private static void Count()
    {
        s_pictures++;
        long now = s_clock.ElapsedMilliseconds;
        if (now - s_lastTick < 1000)
            return;
        uint frame = s_host?.Invoke().Frame ?? 0;
        double secs = (now - s_lastTick) / 1000.0;
        s_pps = (int)Math.Round(s_pictures / secs);
        s_fps = (int)Math.Round((frame - s_lastFrame) / secs);
        s_pictures = 0;
        s_lastFrame = frame;
        s_lastTick = now;
    }

    private static readonly string[] kModules =
    {
        "Intro", "File select", "Copying a file", "Erasing a file", "Naming a file", "Loading a file", "Entering a dungeon",
        "Dungeon", "Entering the overworld", "Overworld", "Entering the overworld", "Overworld (special)", "?", "?",
        "Menu, map or text", "Closing spotlight", "Opening spotlight", "Falling into a hole", "Game over", "Pendant got",
        "Attract mode", "Mirror", "Crystal got", "Save and quit", "Ganon emerges", "Triforce room", "Credits", "Where to start",
    };

    internal static string ModuleName(int m) => m >= 0 && m < kModules.Length ? kModules[m] : "?";

    // ---- the overlay: blocks of lines (a title, labels and values in columns, a table), made a few times a second
    // so the numbers can be read, drawn every picture

    private sealed class Block
    {
        public string Title;
        public readonly List<(string Label, string Value, Color Color)> Fields = new();
        public string[] Head;                       // a table's heads (the first column left, the others right)
        public readonly List<(string[] Cells, Color Color)> Rows = new();
        public string Note;
    }

    private static List<Block> s_left = new(), s_right = new();
    private static long s_madeAt = -1000;
    private static float s_rightWidth;   // grows only: the right column does not move as its numbers change

    private void Draw(UiPainter p)
    {
        long now = s_clock.ElapsedMilliseconds;
        if (now - s_madeAt >= 200)
        {
            s_madeAt = now;
            try { (s_left, s_right) = Make(); }
            catch (Exception ex) { s_left = new() { new Block { Title = "Debug", Note = $"cannot read the game: {ex.Message}" } }; s_right = new(); }
        }
        float S = p.S, m = 10 * S, gap = 8 * S;
        float y = m;
        foreach (var b in s_left)
            y += DrawBlock(p, b, m, y, Width(p, b)) + gap;
        float rw = s_right.Count == 0 ? 0 : s_right.Max(b => Width(p, b));
        s_rightWidth = Math.Max(s_rightWidth, rw);
        y = m;
        foreach (var b in s_right)
            y += DrawBlock(p, b, p.Width - m - s_rightWidth, y, s_rightWidth) + gap;
    }

    private const UiTextSize Size = UiTextSize.Small;

    // a block's width: its title, its fields (labels in a column), its table (each column as wide as its widest cell)
    private static float Width(UiPainter p, Block b)
    {
        float S = p.S, pad = 8 * S;
        float w = b.Title == null ? 0 : p.Measure(b.Title.ToUpperInvariant(), Size).X;
        if (b.Fields.Count != 0)
        {
            float lw = b.Fields.Max(f => p.Measure(f.Label, Size).X), vw = b.Fields.Max(f => p.Measure(f.Value, Size).X);
            w = Math.Max(w, lw + 14 * S + vw);
        }
        if (b.Head != null)
            w = Math.Max(w, Columns(p, b).Sum() + 12 * S * (b.Head.Length - 1));
        if (b.Note != null)
            w = Math.Max(w, p.Measure(b.Note, Size).X);
        return w + 2 * pad;
    }

    private static float[] Columns(UiPainter p, Block b)
    {
        var cols = new float[b.Head.Length];
        for (int c = 0; c < cols.Length; c++)
            cols[c] = Math.Max(p.Measure(b.Head[c], Size).X, b.Rows.Count == 0 ? 0 : b.Rows.Max(r => p.Measure(r.Cells[c], Size).X));
        return cols;
    }

    // a block on a see-through dark ground (as Minecraft's lines): its height back
    private static float DrawBlock(UiPainter p, Block b, float x, float y, float width)
    {
        float S = p.S, pad = 8 * S, lh = p.LineHeight(Size) + 2 * S;
        int lines = (b.Title != null ? 1 : 0) + b.Fields.Count + (b.Head != null ? 1 + b.Rows.Count : 0) + (b.Note != null ? 1 : 0);
        float h = lines * lh + 2 * pad - 2 * S;
        p.Fill(new Rectangle((int)x, (int)y, (int)width, (int)h), Color.Black * 0.62f);
        float cx = x + pad, cy = y + pad;
        if (b.Title != null)
        {
            p.Text(b.Title.ToUpperInvariant(), cx, cy, UiTheme.Gold, Size);
            p.Fill(new Rectangle((int)x, (int)y, Math.Max(2, (int)(2 * S)), (int)h), UiTheme.Gold * 0.8f);
            cy += lh;
        }
        if (b.Fields.Count != 0)
        {
            float lw = b.Fields.Max(f => p.Measure(f.Label, Size).X) + 14 * S;
            foreach (var (label, value, color) in b.Fields)
            {
                p.Text(label, cx, cy, UiTheme.Dim, Size);
                p.Text(value, cx + lw, cy, color, Size);
                cy += lh;
            }
        }
        if (b.Head != null)
        {
            var cols = Columns(p, b);
            void Row(string[] cells, Color color)
            {
                float rx = cx;
                for (int c = 0; c < cells.Length; c++)
                {
                    if (c == 0 || c == 1) p.Text(cells[c], rx, cy, color, Size);
                    else p.TextRight(cells[c], rx + cols[c], cy, color, Size);   // numbers on the right: they do not move
                    rx += cols[c] + 12 * S;
                }
                cy += lh;
            }
            Row(b.Head, UiTheme.Faint);
            foreach (var (cells, color) in b.Rows)
                Row(cells, color);
        }
        if (b.Note != null)
            p.Text(b.Note, cx, cy, UiTheme.Faint, Size);
        return h;
    }

    private (List<Block>, List<Block>) Make()
    {
        Color T = UiTheme.Text, C = UiTheme.Teal;
        var left = new List<Block>();
        var right = new List<Block>();
        var (frame, speed, paused) = s_host?.Invoke() ?? (0, 1, false);

        var engine = new Block { Title = $"Triforge {ModApi.Version}  -  debug", Note = $"F3 hide   F3+B hitboxes ({(Hitboxes ? "on" : "off")})   Ctrl+I inspector" };
        engine.Fields.Add(("Pictures", $"{s_pps} a second", T));
        engine.Fields.Add(("Game", $"{s_fps} frames a second, frame {frame}{(speed > 1 ? $", speed x{speed}" : "")}{(paused ? ", PAUSED" : "")}", paused ? UiTheme.Warn : T));
        engine.Fields.Add(("Memory", $"{GC.GetTotalMemory(false) / (1024 * 1024)} MB, collections {GC.CollectionCount(0)} / {GC.CollectionCount(1)} / {GC.CollectionCount(2)}", T));
        left.Add(engine);

        var w = Game.World;
        var here = w.Here;
        var game = new Block { Title = "Where" };
        game.Fields.Add(("Screen", $"{ModuleName(main_module_index)}{(submodule_index != 0 ? " (changing)" : "")}   module {main_module_index:X2}.{submodule_index:X2}", T));
        switch (here)
        {
            case Room r:
                int f = (sbyte)dung_cur_floor;
                game.Fields.Add(("Place", $"Room {r.Id:X3}{(r.IsGame ? "" : " (a mod's)")}, floor {(f >= 0 ? $"{f + 1}F" : $"B{-f}")}", T));
                game.Fields.Add(("Dungeon", w.CurrentDungeon is { } dg
                    ? $"{dg.Name}: {dg.Keys} key{(dg.Keys == 1 ? "" : "s")}{(dg.HasBigKey ? ", big key" : "")}{(dg.HasMap ? ", map" : "")}{(dg.HasCompass ? ", compass" : "")}"
                    : "none (a house, a cave)", T));
                break;
            case Area a:
                game.Fields.Add(("Place", $"{(w.IsDarkWorld ? "Dark World" : "Light World")}, area {(int)a.Id:X2} ({(a.IsLarge ? "large" : "small")})", T));
                break;
            default:
                game.Fields.Add(("Place", "not in the world", T));
                break;
        }
        game.Fields.Add(("Camera", $"{GameCamera.Instance.X}, {GameCamera.Instance.Y}", T));
        left.Add(game);

        var link = Game.Link;
        var lb = new Block { Title = "Link" };
        lb.Fields.Add(("Position", $"{link.X}, {link.Y}   height {link.Z}   layer {(link.Floor == 0 ? "upper" : "lower")}", C));
        lb.Fields.Add(("Doing", $"{link.State}, facing {link.Facing}{(link.VelocityX != 0 || link.VelocityY != 0 ? $", moving {link.VelocityX}, {link.VelocityY}" : "")}", C));
        lb.Fields.Add(("Health", $"{link.Health / 8.0:0.##} of {link.MaxHealth / 8} hearts", link.Health * 4 <= link.MaxHealth ? UiTheme.Bad : C));
        lb.Fields.Add(("Carries", $"{link.Rupees} rupees, {Game.Link.Bombs} bombs, {Game.Link.Arrows} arrows, magic {link.Magic}", C));
        if (here is Area ar)
        {
            int size = ar.IsLarge ? 1024 : 512, tx = (link.X & (size - 1)) / 16, ty = (link.Y & (size - 1)) / 16;
            lb.Fields.Add(("Standing on", $"tile {tx}, {ty} = {ar.Tile(tx, ty):X4}", C));
        }
        lb.Fields.Add(("Buttons", Buttons(), C));
        left.Add(lb);

        // right: the actors, as a table by slot (a line stays where it is), then the mods, the network, the mods' lines
        var actors = Game.Actors.Alive.Cast<Actor>().ToList();
        var sprites = actors.OfType<Sprite>().OrderBy(s => s.Slot).ToList();
        var ancillas = actors.OfType<Ancilla>().OrderBy(a => a.Slot).ToList();
        var ab = new Block
        {
            Title = $"Actors: {sprites.Count} sprite{(sprites.Count == 1 ? "" : "s")} ({sprites.Count(s => s.Slot < 16)}/16 slots), {ancillas.Count} effect{(ancillas.Count == 1 ? "" : "s")}",
            Head = new[] { "Slot", "Name", "Health", "Distance" },
        };
        const int MaxRows = 12;
        foreach (var a in sprites.Cast<Actor>().Concat(ancillas).Take(MaxRows))
        {
            string slot = a is Sprite s ? $"{s.Slot}" : $"e{((Ancilla)a).Slot}";
            bool off = OffScreen(a), hidden = !off && IsHidden(a);
            string name = a.Name + (off ? " (off screen)" : hidden ? " (hidden)" : "");
            if (name.Length > 36)
                name = name[..35] + "...";
            ab.Rows.Add((new[] { slot, name, a is Creature c ? $"{c.Health}" : "-", $"{a.DistanceTo(link)} px" }, KindColor(a) * (off || hidden ? 0.6f : 1f)));
        }
        int more = sprites.Count + ancillas.Count - MaxRows;
        if (more > 0)
            ab.Note = $"and {more} more (the inspector shows them all)";
        else if (ab.Rows.Count == 0)
            ab.Note = "none";
        right.Add(ab);

        var mods = ModLoader.Entries;
        var mb = new Block { Title = "Mods" };
        mb.Fields.Add(("Running", mods.Count(e => e.Loaded).ToString(), T));
        foreach (var e in mods.Where(e => !e.Loaded))
            mb.Fields.Add((e.Mod?.Name ?? System.IO.Path.GetFileName(e.Folder), $"not loaded: {e.Problem}", UiTheme.Bad));
        right.Add(mb);

        foreach (var s in GameNet.Instance.Sessions.Where(s => s.IsConnected))
        {
            var nb = new Block { Title = $"Network: {(s.IsHost ? "hosting" : "joined")}" };
            foreach (var peer in s.Peers)
                nb.Fields.Add((peer.Name + (peer == s.Me ? " (me)" : ""), peer == s.Me ? "-" : $"{peer.Ping} ms", T));
            right.Add(nb);
        }

        (string Source, Func<string> Text)[] mine;
        lock (_lines) mine = _lines.ToArray();
        foreach (var group in mine.GroupBy(l => l.Source))
        {
            var gb = new Block { Title = group.Key };
            foreach (var (_, text) in group)
            {
                string s;
                try { s = text() ?? ""; }
                catch (Exception ex) { s = $"error: {ex.Message}"; }
                foreach (string line in s.Split('\n'))
                    gb.Fields.Add(("", line, T));
            }
            right.Add(gb);
        }
        return (left, right);
    }

    // the game's buttons held this frame
    private static string Buttons()
    {
        int h = joypad1H_last, l = joypad1L_last;
        var b = new List<string>();
        if ((h & 0x08) != 0) b.Add("Up");
        if ((h & 0x04) != 0) b.Add("Down");
        if ((h & 0x02) != 0) b.Add("Left");
        if ((h & 0x01) != 0) b.Add("Right");
        if ((l & 0x80) != 0) b.Add("A");
        if ((h & 0x80) != 0) b.Add("B");
        if ((l & 0x40) != 0) b.Add("X");
        if ((h & 0x40) != 0) b.Add("Y");
        if ((l & 0x20) != 0) b.Add("L");
        if ((l & 0x10) != 0) b.Add("R");
        if ((h & 0x10) != 0) b.Add("Start");
        if ((h & 0x20) != 0) b.Add("Select");
        return b.Count == 0 ? "none" : string.Join(" ", b);
    }

    // ---- hitboxes (the overlay's and the inspector's)

    /// <summary>Where an actor's body is in the window (window pixels).</summary>
    internal static Rectangle ScreenBox(UiPainter p, Actor a)
    {
        var box = a.HitBox;
        // where the picture shows it: the picture's camera and view shift (as Game.Link.PictureCenter) and, between two
        // of the game's frames (motion smoothing), the object part of the way as the picture draws it
        var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
        int i = a switch
        {
            PlayerCharacter => 0,
            Sprite s when s.Slot < 16 => 1 + s.Slot,
            Ancilla n when n.Slot < 10 => 17 + n.Slot,
            _ => -1,
        };
        int dx = i < 0 ? 0 : Triforge.Presentation.Hd.MotionSmoothing.ObjDX[i], dy = i < 0 ? 0 : Triforge.Presentation.Hd.MotionSmoothing.ObjDY[i];
        int ox = dx - GameCamera.Instance.X - Triforge.Presentation.Hd.MotionSmoothing.CamDX - ppu.viewShiftX;
        int oy = dy - GameCamera.Instance.Y - Triforge.Presentation.Hd.MotionSmoothing.CamDY + ppu.viewShiftY;
        var tl = p.GamePoint(box.X + ox, box.Y - a.Z + oy);
        var br = p.GamePoint(box.Right + ox, box.Bottom - a.Z + oy);
        return new Rectangle((int)tl.X, (int)tl.Y, Math.Max(1, (int)(br.X - tl.X)), Math.Max(1, (int)(br.Y - tl.Y)));
    }

    internal static Color KindColor(Actor a) => a switch
    {
        PlayerCharacter => UiTheme.Ok,
        Ancilla => new Color(190, 140, 255),
        _ => a.Kind switch
        {
            ActorKind.Enemy or ActorKind.Boss or ActorKind.Projectile or ActorKind.Hazard => UiTheme.Bad,
            ActorKind.Npc => UiTheme.Teal,
            ActorKind.Pickup => UiTheme.Gold,
            _ => UiTheme.Dim,
        },
    };

    internal static void DrawHitboxes(UiPainter p, bool names)
    {
        if (!WorldSteady)
            return;   // a transition: the places and the camera do not go together
        int t = Math.Max(2, (int)(p.S * 1.5f));
        p.Clip(p.GameView);
        foreach (Actor a in Game.Actors.Alive.Cast<Actor>().Prepend(Game.Link))
        {
            // only what shows: a sprite that drew nothing this frame has no box (a guard's probe flying ahead of him to
            // look for Link, an item in a tree waiting for a dash...); the inspector and the overlay's table list them
            if (IsHidden(a))
                continue;
            var r = ScreenBox(p, a);
            var c = KindColor(a);
            p.Fill(r, c * 0.18f);
            p.Frame(r, c, t);
            if (names)
                p.Text(a.Name, r.X, r.Y - p.LineHeight(UiTextSize.Small), c, UiTextSize.Small);
        }
        p.Clip(null);
    }
}
