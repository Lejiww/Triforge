using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Engine.Play;

/// <summary>
/// Several players, each anywhere: one whole game for each place somebody is in, with the same game file under all of them. Every frame runs
/// each of them once, one after the other, the console's memory changed for that place's. Whoever takes a way out leaves alone (the frame is
/// played again in two games, one with him and one with the others); two games that come to the same place are one again.
/// </summary>
public static class Worlds
{
    private sealed class World
    {
        public int[] Who;            // the players in it (0: the first), in the order of its Links
        public PortState.Aside Aside;   // its game, while another one is in memory
        public long Since;           // the frame it came to its place
        public int Place = -1;
        public bool Travels;         // it is on its way elsewhere (and not only in a menu)
    }

    // ---- each device its own place (several devices) ----

    /// <summary>Every device runs only the place its own player is in: whoever goes elsewhere is out of the others' game, and they are out of his.</summary>
    public static bool Far;
    /// <summary>The player of this device, and those who are elsewhere, in a game of their own on their own device (a bit each).</summary>
    public static int Mine, Away;
    /// <summary>Those who play on one device and so are always in one place (a bit each): where one of them goes, they all go.</summary>
    public static int Together;
    private static bool GoWith(int one, int other) => one == other || (Together >> one & Together >> other & 1) != 0;
    public static bool IsAway(int player) => (Away >> player & 1) != 0;

    // Who is in the game here, in the order of its Links.
    private static int[] Here() => LocalPlayers.Playing().Where(p => !IsAway(p)).Take(Partners.Count).ToArray();

    // Somebody travels: from now on his game is his device's. (The same on every device: it follows from the frame.)
    private static void GoApart()
    {
        if (!Several || !s_all.Exists(w => w.Travels))
            return;
        var mine = s_all.First(w => w.Who.Contains(Mine));
        // those who are in one game go on together, and with them those who only look at a menu
        var stay = mine.Travels ? new() { mine } : s_all.Where(w => !w.Travels).ToList();
        int all = s_all.SelectMany(w => w.Who).Aggregate(0, (bits, p) => bits | 1 << p);
        Put(mine);
        s_all.RemoveAll(w => !stay.Contains(w));
        Away |= all & ~stay.SelectMany(w => w.Who).Aggregate(0, (bits, p) => bits | 1 << p);
        Log?.Invoke($"{s_frame}: this device goes on with {string.Join(",", stay.SelectMany(w => w.Who).Select(p => p + 1))}, away {Away:x}");
    }

    /// <summary>Only those players stay in this device's game (nobody plays it for them any more, or for the others).</summary>
    public static void Only(int[] players)
    {
        if (s_all.Find(o => o.Who.Contains(players[0])) is { } w && Several)
            Put(w);
        int[] here = Several ? s_now.Who : Here();
        int[] stay = Enumerable.Range(0, here.Length).Where(i => players.Contains(here[i])).ToArray();
        if (stay.Length != 0 && stay.Length < Partners.Count)
            Partners.KeepOnly(stay);
        Away |= here.Except(players).Aggregate(0, (bits, p) => bits | 1 << p);
        s_all.Clear();
        s_now = null;
    }

    /// <summary>One who was away comes into the game in memory, where he stands in his own; the Links are in the players' order again.</summary>
    public static void ComesIn(int player, byte[] own)
    {
        var who = Here().Append(player).ToArray();
        Partners.LetIn(own);
        Away &= ~(1 << player);
        Partners.KeepOnly(Enumerable.Range(0, who.Length).OrderBy(i => who[i]).ToArray());
        s_all.Clear();
        s_now = null;
    }

    /// <summary>What the other devices tell of the players who are elsewhere.</summary>
    public static IReadOnlyList<FarLink> Told = Array.Empty<FarLink>();
    private static readonly Dictionary<int, FarLink> s_where = new();

    // For the maps of a place: those who are not in it.
    private static void Tell(World w) => Partners.Elsewhere = !Several ? Told
        : s_all.Where(o => o != w).SelectMany(o => o.Who).Where(s_where.ContainsKey).Select(p => s_where[p]).Concat(Told).ToArray();

    /// <summary>All of it forgotten: another game is in memory.</summary>
    public static void Forget()
    {
        s_all.Clear();
        (s_now, Away) = (null, 0);
        s_wishes.Clear();
    }

    /// <summary>The players may be in different places (a wish of the one who has the game).</summary>
    public static bool Allowed;

    /// <summary>A rule of the game played (a mod's, the same on every device): whoever goes elsewhere takes everybody along, all the same.</summary>
    public static bool KeepTogether;

    private static readonly List<World> s_all = new();
    private static World s_now;
    private static PortState.Aside s_free;   // room for a game, to be used again
    private static World s_before;
    private static long s_frame;
    private static readonly byte[] s_shared = new byte[0x500];

    public static int Count => Math.Max(1, s_all.Count);
    public static bool Several => s_all.Count > 1;
    public static int Players => s_all.Sum(w => w.Who.Length);

    /// <summary>The number of a Link of the game in memory now, among all the players.</summary>
    public static int PlayerOf(int link) => Several && s_now != null && link < s_now.Who.Length ? s_now.Who[link] : Away != 0 ? Here().ElementAtOrDefault(link) : link;

    /// <summary>Which Link of the game in memory is that player's; -1: none of them.</summary>
    public static int LinkOf(int player)
    {
        if (!Several && Away == 0)
            return player < Partners.Count ? player : -1;
        for (int l = 0; l < Partners.Count; l++)
            if (PlayerOf(l) == player)
                return l;
        return -1;
    }

    // Links came in or changed places between two frames: which of them the computer plays.
    private static void Mark()
    {
        for (int l = 1; l < Partners.Count; l++)
            Partners.Mark(l, LocalPlayers.SlotOf(PlayerOf(l)));
    }

    /// <summary>The player, among all of them, whose Link the game's memory holds now (0 with one player).</summary>
    public static int PlayerHere => Partners.On || Several || Away != 0 ? Math.Clamp(PlayerOf(Partners.Here), 0, Partners.Most - 1) : 0;

    /// <summary>What each frame did, for the tests.</summary>
    public static Action<string> Log;

    /// <summary>A frame of one place begins, and it ended (its picture's memory): what is drawn meanwhile is that place's.</summary>
    public static Action Draws;
    public static Action<Ppu> Drew;
    /// <summary>All of them ran: the picture's memory of the game that stays in memory, and of the others.</summary>
    public static Action<Ppu, Ppu[]> AllDrew;

    // ---- one game's memory in the place of another's ----

    private static World Taken(int[] who, World into = null)
    {
        var w = into ?? new World();
        (w.Who, w.Since, w.Place) = (who, s_frame, -1);
        (w.Aside ??= new()).CopyLive();
        return w;
    }

    // Its game in memory; what was there is kept in it, then in the one it was.
    private static void Load(World w)
    {
        w.Aside.Exchange();
        (s_free, w.Aside) = (w.Aside, null);
        s_now = w;
    }

    private static void Put(World w)
    {
        if (w == s_now) return;
        var was = s_now;
        Load(w);
        (was.Aside, s_free) = (s_free, null);
    }

    // ---- the game file, the same under all ----

    // What of it belongs to a Link or to a place: hearts and magic, the keys of the dungeon, the world he is in, who follows him.
    internal static bool IsOwn(int at) => at is 0x36d or 0x36e or 0x372 or 0x373 or 0x36f or 0x3ca or (>= 0x3cc and <= 0x3d3);

    private static void TakeShared()
    {
        for (int i = 0; i < s_shared.Length; i++)
            if (!IsOwn(i)) s_shared[i] = g_ram[0xf000 + i];
    }

    private static void GiveShared()
    {
        for (int i = 0; i < s_shared.Length; i++)
            if (!IsOwn(i)) g_ram[0xf000 + i] = s_shared[i];
    }

    // ---- a frame ----

    private static readonly HashSet<int> kInRoom = new() { 0, 3, 4, 5, 8, 9, 10, 11, 12, 13, 16, 22, 23, 24, 26 };

    /// <summary>The game takes somebody somewhere else.</summary>
    private static bool OnTheWay => main_module_index switch
    {
        7 => !kInRoom.Contains(submodule_index),
        9 or 0x0b => submodule_index != 0,
        6 or 8 or 0x0a or 0x0f or 0x10 or 0x11 or 0x15 => true,
        // (his menu, his maps, his potions: the others play on, and he is back among them as he closes it. What somebody says is for all who are there.)
        0x0e => submodule_index is 1 or 3 or 4 or 5 or 7 or 8 or 9 or 10 or 11,
        _ => false,
    };

    // (not in a menu only. One who saves and quits goes too, unless he is the first: it is his game.)
    private static bool Leaves(World w) => OnTheWay && main_module_index != 0x0e || Far && (main_module_index is 0x17 or 0) && !w.Who.Contains(0);

    private static bool Settled => main_module_index is 7 or 9 or 0x0b && submodule_index == 0;

    /// <summary>A frame of every game. <paramref name="held"/>: what each player holds; <paramref name="run"/>: a frame of the one in memory, with its first Link's buttons.</summary>
    public static void Run(ushort[] held, Action<int> run)
    {
        s_frame++;
        if (!Several && Here() is var here && (s_all.Count == 0 || !s_all[0].Who.SequenceEqual(here)))
        {
            s_all.Clear();
            s_all.Add(s_now = new World { Who = here, Since = s_frame });
        }
        if (Several) TakeShared();   // (a mod or a menu gave something between the frames)
        foreach (var w in s_all.ToArray())
        {
            Put(w);
            if (Several) GiveShared();
            Tell(w);
            bool was = OnTheWay;
            var before = w.Who.Length > 1 && !was ? s_before = Taken(w.Who, s_before) : null;
            Frame(w, held, run);
            if (before != null && OnTheWay)
                Part(w, before, held, run);
            w.Travels = Leaves(w);
            for (int i = 0; Several && i < Partners.Count && s_now == w; i++)
                s_where[w.Who[i]] = Partners.Told(i, w.Who[i]);
            TakeShared();
            if (Settled && w.Place != Partners.PlaceNow)
                (w.Place, w.Since) = (Partners.PlaceNow, s_frame);
            else if (!Settled)
                w.Place = -1;
        }
        Meet();
        if (Far)
            GoApart();
        Put(s_all.Find(w => w.Who.Contains(0)) ?? s_all[0]);
        GiveShared();
        Triforge.Diagnostics.GameLog.ManyPlaces = Several;
        AllDrew?.Invoke(ZeldaRtl.Env.ppu, s_all.Where(w => w != s_now).Select(w => w.Aside.Ppu).ToArray());
    }

    private static void Frame(World w, ushort[] held, Action<int> run)
    {
        for (int i = 1; i < w.Who.Length; i++)
            Partners.Hold(i, held[w.Who[i]], LocalPlayers.SlotOf(w.Who[i]));
        Draws?.Invoke();
        run(held[w.Who[0]]);
        Drew?.Invoke(ZeldaRtl.Env.ppu);
    }

    // One of them took a way out: this frame again from its beginning, in a game of his own and in one of those who stay.
    private static void Part(World w, World before, ushort[] held, Action<int> run)
    {
        int leaver = Partners.Here;
        int him = w.Who[leaver];
        int[] go = Enumerable.Range(0, w.Who.Length).Where(i => GoWith(w.Who[i], him)).ToArray(), rest = Enumerable.Range(0, w.Who.Length).Except(go).ToArray();
        if (rest.Length == 0 || KeepTogether || rest.All(Partners.IsSpectator))
            return;   // (all who are here play on one device, or the others only watch: together, as this frame has it)
        int[] who = go.Select(i => w.Who[i]).ToArray();
        Log?.Invoke($"{s_frame}: player {him + 1} goes ({main_module_index:x2}.{submodule_index:x2}), {string.Join(",", rest.Select(i => w.Who[i] + 1))} stay");
        s_before = null;
        Load(before);
        var stay = new World { Aside = s_free };   // (this frame's first try is not wanted any more)
        s_free = null;
        Taken(rest.Select(i => w.Who[i]).ToArray(), stay);
        Partners.KeepOnly(go);
        before.Who = who;
        Frame(before, held, run);
        before.Travels = Leaves(before);
        TakeShared();
        Put(stay);
        GiveShared();
        Partners.KeepOnly(rest);
        (stay.Since, stay.Place, before.Since) = (w.Since, w.Place, s_frame);
        Frame(stay, held, run);
        stay.Travels = Leaves(stay);
        s_all[s_all.IndexOf(w)] = stay;
        s_all.Add(before);
        if (OnTheWay && rest.Length > 1)
            Log?.Invoke("(two at the same frame)");
    }

    /// <summary>Between two frames: that player in a game of his own, where he stands (the others stay), for <paramref name="go"/> to take him elsewhere.</summary>
    public static void Alone(int player, Action go)
    {
        if (s_all.Count == 0)
            s_all.Add(s_now = new World { Who = Enumerable.Range(0, Partners.Count).ToArray(), Since = s_frame });
        var home = s_now;
        var w = s_all.First(o => o.Who.Contains(player));
        Put(w);
        if (w.Who.Length > 1)
        {
            int link = Array.IndexOf(w.Who, player);
            var stay = Taken(w.Who.Where(p => p != player).ToArray());
            (stay.Since, stay.Place) = (w.Since, w.Place);
            Partners.KeepOnly(new[] { link });
            var his = new World { Who = new[] { player }, Since = s_frame };
            s_now = his;
            s_all[s_all.IndexOf(w)] = stay;
            s_all.Add(his);
            Put(stay);
            Partners.KeepOnly(Enumerable.Range(0, stay.Who.Length + 1).Where(i => i != link).ToArray());
            Put(his);
            home = s_all.First(o => o.Who.Contains(0));
        }
        TakeShared();
        go();
        TakeShared();
        Put(home);
        GiveShared();
    }

    // Two games at the same place: those of the later one go into the other, where they stand.
    private static void Meet()
    {
        for (int i = 0; i < s_all.Count; i++)
            for (int j = s_all.Count - 1; j > i; j--)
            {
                var (a, b) = (s_all[i], s_all[j]);
                if (a.Place < 0 || a.Place != b.Place)
                    continue;
                var (stays, comes) = a.Since <= b.Since ? (a, b) : (b, a);
                Put(comes);
                var own = Enumerable.Range(0, comes.Who.Length).Select(Partners.OwnOf).ToArray();
                Put(stays);
                foreach (var one in own)
                    Partners.LetIn(one);
                var who = stays.Who.Concat(comes.Who).ToArray();
                if (!who.SequenceEqual(who.Order()))   // (the Links are always in the players' order)
                    Partners.KeepOnly(Enumerable.Range(0, who.Length).OrderBy(i => who[i]).ToArray());
                stays.Who = who.Order().ToArray();
                Mark();
                s_all.Remove(comes);
                Log?.Invoke($"{s_frame}: {string.Join(",", comes.Who.Select(p => p + 1))} meet {string.Join(",", stays.Who.Except(comes.Who).Select(p => p + 1))} at {stays.Place:x}");
                i = -1;
                break;
            }
    }

    /// <summary>Between two frames, on one device: those who wait to go to another one go, as soon as both stand free.</summary>
    public static void TakeWishes()
    {
        for (int i = s_wishes.Count - 1; i >= 0; i--)
        {
            var (player, to, left) = s_wishes[i];
            if (Bring(player, to))
                s_wishes.RemoveAt(i);
            else if (left > 1)
                s_wishes[i] = (player, to, left - 1);
            else
            {
                s_wishes.RemoveAt(i);
                Missed?.Invoke(to);
            }
        }
    }

    private static readonly List<(int Player, int To, int Left)> s_wishes = new();
    /// <summary>He could not: the other one was busy too long.</summary>
    public static Action<int> Missed;

    /// <summary>On one device: that player wishes to go to another one (<see cref="TakeWishes"/>).</summary>
    public static void Wish(int player, int to)
    {
        s_wishes.RemoveAll(w => w.Player == player);
        s_wishes.Add((player, to, 300));
    }

    /// <summary>That player stands free, as far as the game in memory says (one who is in another place: not known, so yes).</summary>
    public static bool MayBeReady(int player, bool goes = false)
    {
        for (int l = 0; l < Partners.Count; l++)
            if (PlayerOf(l) == player)
                return goes ? Partners.MayGo(l) : Partners.IsReady(l);
        return true;
    }

    /// <summary>Between two frames, on one device: that player goes to another one, wherever they are. False: one of them is busy.</summary>
    public static bool Bring(int player, int to)
    {
        if (!Several)
        {
            if (!Partners.MayGo(player) || !Partners.IsReady(to)) return false;
            Partners.Beside(player, to);
            return true;
        }
        var (from, there) = (s_all.Find(w => w.Who.Contains(player)), s_all.Find(w => w.Who.Contains(to)));
        if (from == null || there == null)
            return false;
        bool ready = false;
        TakeShared();
        Put(from);
        int link = Array.IndexOf(from.Who, player);
        ready = Partners.MayGo(link);
        byte[] own = Partners.OwnOf(link);
        Put(there);
        ready &= Partners.IsReady(Array.IndexOf(there.Who, to));
        if (ready && from != there)
        {
            Put(from);
            if (from.Who.Length > 1)
            {
                Partners.KeepOnly(Enumerable.Range(0, from.Who.Length).Where(i => i != link).ToArray());
                from.Who = from.Who.Where(p => p != player).ToArray();
            }
            else
                s_all.Remove(from);
            Put(there);
            GiveShared();
            Partners.LetIn(own);
            var who = there.Who.Append(player).ToArray();
            Partners.KeepOnly(Enumerable.Range(0, who.Length).OrderBy(i => who[i]).ToArray());
            there.Who = who.Order().ToArray();
            Mark();
        }
        if (ready)
            Partners.Beside(Array.IndexOf(there.Who, player), Array.IndexOf(there.Who, to));
        Put(s_all.Find(w => w.Who.Contains(0)) ?? s_all[0]);
        GiveShared();
        return ready;
    }

    /// <summary>Something is looked at or drawn in that player's place; then the game goes on where it was.</summary>
    public static void In(int player, Action<int> what)
    {
        var home = s_now;
        var w = s_all.FirstOrDefault(o => o.Who.Contains(player));
        if (w == null) { what(player); return; }
        Put(w);
        try { what(Array.IndexOf(w.Who, player)); }
        finally { Put(home); }
    }
}
