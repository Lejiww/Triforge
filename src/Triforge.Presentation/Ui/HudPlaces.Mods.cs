using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// What the mods add to the HUD, moved by the player as the game's own pieces. A mod may declare a piece (<see cref="Declare"/>:
/// a name, a box). What it draws without a word is found by itself: its pictures on the HUD's layer, those that touch taken
/// together (<see cref="See"/>), and each of its HD drawings (<see cref="HudDrawing"/>).
/// </summary>
internal static partial class HudPlaces
{
    // ---------------------------------------------------------------- declared

    /// <summary>A mod's piece of the HUD: its pictures drawn in that area go where the player has it.</summary>
    public static Piece Declare(string id, Func<string> name, Func<Rectangle> area)
    {
        id = Word(id);
        s_pieces.RemoveAll(p => p.Id == id && p.OfGame == null);
        var piece = new Piece { Id = id, Name = name, Area = area };
        s_pieces.Add(piece);
        return piece;
    }

    private static string Word(string id) => new string((id ?? "").Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-').ToArray()) is { Length: > 0 } word
        ? word : throw new ArgumentException("a piece of the HUD needs a name of letters and digits", nameof(id));

    public static void Remove(Piece piece)
    {
        if (piece is Found found)
            s_found.Remove(found);
        else if (piece is { OfGame: null })
            s_pieces.Remove(piece);
    }

    // ---------------------------------------------------------------- found

    /// <summary>
    /// A piece known by what is seen of it: its box is what was last drawn. Moved, it goes as far as the player carried it: what
    /// it shows may grow, slide in or follow something, it does so there.
    /// </summary>
    internal sealed class Found : Piece
    {
        public string Mod;                // the mod's id (null: the engine's)
        public bool InHd, Named;          // an HD drawing; its mod gave it a name
        public Rectangle Box;             // where it is made
        public bool Now;                  // it shows now
        public bool JustMoved;            // the player moved it, it was not drawn since
        private long _seen;
        private int _times, _moves;

        public Found() => Area = () => Box;

        /// <summary>Seen again (empty: it draws nothing now).</summary>
        public void See(Rectangle box)
        {
            Now = !box.IsEmpty;
            if (!Now)
                return;
            _seen = s_play;
            if (!Box.IsEmpty)
            {
                static bool Off(int a0, int a1, int b0, int b1) => Math.Abs(a0 - b0) > 1 && Math.Abs(a1 - b1) > 1 && Math.Abs(a0 + a1 - b0 - b1) > 2;
                _times++;
                if (Off(Box.X, Box.Right, box.X, box.Right) || Off(Box.Y, Box.Bottom, box.Y, box.Bottom))
                    _moves++;
            }
            Box = box;
        }

        /// <summary>It covers the picture (a darkness, a black screen): not a piece of the HUD.</summary>
        public bool Covers => Picture is var pic && Rectangle.Intersect(Box, pic) is var on && on.Width * on.Height * 5L > pic.Width * pic.Height * 2L;

        /// <summary>It has a place of its own, and was seen not long ago: it does not follow what moves in the world.</summary>
        public bool IsOfHud => s_play - _seen < kLately && !Covers && (Named || _moves * 6 <= _times);
    }

    private const int kLately = 2 * 60 * 60;   // two minutes played
    private const int kApart = 12;             // the pictures of a mod less far from each other are one piece

    private static readonly List<Found> s_found = new();
    private static long s_play;                // the frames of the game seen

    /// <summary>The game's HUD shows in these modules: play, its transitions, Link's death.</summary>
    internal static bool InPlay => Ram.main_module_index is >= 0x06 and <= 0x18 and not 0x14 and not 0x17;

    private static bool IsListed(Found f) => !HudView.Sample && !f.Box.IsEmpty && (Own.ContainsKey(f.Id) || f.IsOfHud);

    private static readonly List<(string Mod, Rectangle Box, Found Piece)> s_heaps = new();
    private static readonly List<(int At, Piece On)> s_onGame = new();

    /// <summary>
    /// After a frame of the game: the pictures drawn on the HUD, each with the id of the mod that drew it (<see cref="Ppu.ExtObj.Of"/>),
    /// which becomes that of the piece it is in; none for one on a piece of the game's or declared, that goes with it.
    /// </summary>
    internal static void See(Span<Ppu.ExtObj> pictures, bool shown)
    {
        s_play++;
        foreach (var f in s_found)
            if (!f.InHd)
                f.Now = false;
        s_heaps.Clear();
        s_onGame.Clear();
        for (int i = 0; i < pictures.Length; i++)
        {
            ref var o = ref pictures[i];
            if (o.Of == null)
                continue;
            var box = new Rectangle(o.X, o.Y, o.Width, o.Height);
            var on = PieceAt(box.Center, ofMod: true);
            if (!shown || box.Bottom <= 0 || box.Y >= 240 || on is { OfGame: null })
                o.Of = null;
            else if (on != null)
                s_onGame.Add((i, on));
            else
                Heap(o.Of, box);
        }
        // one on a piece of the game's goes with it, unless it is part of something of the mod's that goes past that piece: that
        // stays whole
        for (int k = s_onGame.Count - 1; k >= 0; k--)
        {
            var (at, on) = s_onGame[k];
            var box = new Rectangle(pictures[at].X, pictures[at].Y, pictures[at].Width, pictures[at].Height);
            string mod = pictures[at].Of;
            bool past = s_heaps.Exists(h => h.Mod == mod && Near(h.Box, box, 2));
            for (int n = 0; n < s_onGame.Count && !past; n++)
                past = s_onGame[n].On != on && pictures[s_onGame[n].At] is var o && o.Of == mod && Near(new Rectangle(o.X, o.Y, o.Width, o.Height), box, 2);
            if (!past)
                continue;
            Heap(mod, box);
            s_onGame.RemoveAt(k);
            k = s_onGame.Count;
        }
        foreach (var (at, _) in s_onGame)
            pictures[at].Of = null;
        if (s_heaps.Count == 0)
            return;
        var heaps = CollectionsMarshal.AsSpan(s_heaps);
        foreach (ref var heap in heaps)
        {
            heap.Piece = PieceOf(heap.Mod, heap.Box);
            heap.Piece.See(heap.Piece.Now ? Rectangle.Union(heap.Piece.Box, heap.Box) : heap.Box);
        }
        foreach (ref var o in pictures)
            if (o.Of != null)
                foreach (ref var heap in heaps)
                    if (heap.Mod == o.Of && heap.Box.Contains(new Rectangle(o.X, o.Y, o.Width, o.Height)))
                    {
                        o.Of = heap.Piece.Id;
                        break;
                    }
    }

    // A picture with those of its mod it is near, that it may bring together.
    private static void Heap(string mod, Rectangle box)
    {
        for (int i = s_heaps.Count - 1; i >= 0; i--)
            if (s_heaps[i].Mod == mod && Near(s_heaps[i].Box, box, kApart))
            {
                box = Rectangle.Union(box, s_heaps[i].Box);
                s_heaps.RemoveAt(i);
                i = s_heaps.Count;
            }
        s_heaps.Add((mod, box, null));
    }

    private static bool Near(Rectangle a, Rectangle b, int apart)
    {
        a.Inflate(apart, apart);
        return a.Intersects(b);
    }

    // The piece of a mod's that is there: one the player moved, by the box it was taken from; one already seen; a new one.
    private static Found PieceOf(string mod, Rectangle box)
    {
        static int Shared(Rectangle a, Rectangle b) => Rectangle.Intersect(a, b) is var c ? c.Width * c.Height : 0;
        string start = Word(mod) + "#";
        string id = null;
        int best = 0;
        foreach (var (key, kept) in Own)
            if (key.StartsWith(start, StringComparison.Ordinal) && Shared(new Rectangle(kept.From.In(Picture, kept.Size), kept.Size), box) is var most && most > best)
                (id, best) = (key, most);
        if (id == null)
        {
            var seen = s_found.Where(f => !f.InHd && f.Mod == mod && Shared(f.Box, box) > 0).MaxBy(f => Shared(f.Box, box));
            if (seen != null)
                return seen;
            for (int n = 1; id == null; n++)
                if (start + n is var free && !Own.ContainsKey(free) && !s_found.Exists(f => f.Id == free))
                    id = free;
        }
        if (s_found.Find(f => f.Id == id) is { } known)
            return known;
        var made = new Found { Id = id, Mod = mod };
        made.Name = () => NameOf(made);
        s_found.Add(made);
        return made;
    }

    /// <summary>An HD drawing's piece: a mod's, told apart by what draws it, or one with a name of its own.</summary>
    internal static Found Drawing(string mod, string id, Func<string> name)
    {
        id = name != null ? Word(id) : Word(mod) + "!" + Word(id);
        if (name != null)
            s_found.RemoveAll(f => f.Id == id);
        string first = id;
        for (int n = 2; s_found.Exists(f => f.Id == id); n++)
            id = first + "-" + n;
        var made = new Found { Id = id, Mod = mod, InHd = true, Named = name != null, Name = name };
        made.Name ??= () => NameOf(made);
        s_found.Add(made);
        return made;
    }

    // A piece its mod gave no name: the mod's, with a number when it has several to move.
    private static string NameOf(Found piece)
    {
        string mod = UiScreens.Host.ModName(piece.Mod) ?? piece.Mod;
        var all = s_found.Where(f => f.Mod == piece.Mod && !f.Named && IsListed(f)).ToList();
        return all.Count > 1 && all.IndexOf(piece) is >= 0 and var i ? $"{mod} {i + 1}" : mod;
    }
}
