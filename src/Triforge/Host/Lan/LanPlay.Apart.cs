using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Triforge.Diagnostics;
using Triforge.Engine.Achievements;
using Triforge.Engine.Play;
using Triforge.Modding;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Host.Lan;

/// <summary>Where a player is, and his hearts and magic: all that the others need of one who is elsewhere, many times a second.</summary>
/// <param name="Since">for how many frames he has been there</param>
/// <param name="Link">the rest of it, as the game's maps take it</param>
/// <param name="Leader">whose device plays that place, for all who are there</param>
internal sealed record LanWhere(byte Id, byte Nth, byte Leader, uint Since, FarLink Link)
{
    public int Place => Link.Place;
    public void Write(BinaryWriter w)
    {
        w.Write(Id); w.Write(Nth); w.Write(Leader); w.Write(Link.Place); w.Write(Since); w.Write((ushort)Link.X); w.Write((ushort)Link.Y); w.Write((ushort)Link.MapX); w.Write((ushort)Link.MapY);
        w.Write(Link.Dark); w.Write((byte)Link.Palace); w.Write((ushort)Link.Health); w.Write((ushort)Link.Magic);
    }
    public static LanWhere Read(BinaryReader r)
    {
        byte id = r.ReadByte(), nth = r.ReadByte(), leader = r.ReadByte();
        int place = r.ReadInt32();
        uint since = r.ReadUInt32();
        return new(id, nth, leader, since, new(0, place, r.ReadUInt16(), r.ReadUInt16(), r.ReadUInt16(), r.ReadUInt16(), r.ReadBoolean(), r.ReadByte(), r.ReadUInt16(), r.ReadUInt16()));
    }
}

// The players who are not in the same place: each place is played by one device, its leader, and the devices of those who are there with him
// follow it frame by frame, as they do the game's own. The leaders only say where the players are and what changed in the game file they share;
// what devices that are not the game's say to each other goes through it. The game's device leads wherever it is; elsewhere, the first who was
// there does, and the next one when he goes. Where two places are the same, the one of who was there first is the one they all go on in.
internal sealed partial class LanPlay
{
    private const double kSaysWhere = 0.1, kAsksAgain = 2, kDrops = 3;   // (kDrops: seconds without a word between two who are away from the game's device)

    private List<byte> _away = new();                       // the players elsewhere, by their devices' numbers (0: the game's own)
    private readonly Dictionary<byte, LanWhere> _where = new();
    private readonly Dictionary<(byte Id, byte Nth), LanWhere> _whereToo = new();   // the second player of a device, and those after him (for the maps: he is where the first one is)
    private double _saidWhereAt;
    private int _place = -1;
    private uint _beenHere;                                    // how long this player has been there
    private bool _comes;                                    // his Link was sent, what is done here from then on is not kept
    private double _comesAt;
    private byte _leader;                                   // whose device plays the place this one's player is in, when it is another's
    private readonly List<(byte From, LanChange Change)> _early = new();   // from who will lead, before it is known here
    private List<LanPlayer> _playersThere;                  // the last the game's device said, while another one is followed
    private byte[] _setupThere;
    private ulong _chosen;                                  // (the players may hurt each other)
    private readonly List<byte[]> _files = new();           // what others changed in the game file, for the next frame
    private uint _seen;                                     // the last of those changes this game has (the game's device counts them)
    private readonly List<(uint Number, byte From, uint Frame, byte[] What)> _heardFiles = new();   // those told while another leads: his game has them, or this one needs them when he goes
    private readonly byte[] _file = new byte[kFile];        // the game file as the others know it
    private int _keys, _palace = 0xff;

    private bool IsGuestNow => State is NetState.Joined or NetState.Lost;
    private bool IsApart => LocalPlayers.Apart;
    private bool Leads => State == NetState.Open || State == NetState.Joined && IsApart;

    private byte IdOf(Party.Seat s) => s.IsFar ? (byte)(s.Device - Party.Network) : State == NetState.Open ? (byte)0 : _me;

    // Before a frame: those who are away, by their place among the players now.
    private void WhoIsAway()
    {
        int bits = 0;
        for (int i = 0; i < Party.Seats.Count; i++)
            if (Party.Seats[i].Elsewhere = _away.Contains(IdOf(Party.Seats[i])))
                bits |= 1 << i;
        (Worlds.Away, Worlds.Mine, Worlds.Allowed) = (bits, Mine, Party.Far);
        TellMaps();
    }

    // Those who are elsewhere, for this place's maps.
    private void TellMaps() => Partners.Elsewhere = Worlds.Told = Party.Seats.Select((seat, i) => (Id: IdOf(seat), Player: i))
        .Where(s => _away.Contains(s.Id) && _where.ContainsKey(s.Id)).Select(s => _whereToo.GetValueOrDefault((s.Id, NthOf(s.Player)), _where[s.Id]).Link with { Player = s.Player }).ToArray();

    // Which one of his device's players he is (0: the first).
    private byte NthOf(int player) => (byte)Party.Seats.Take(player).Count(s => IdOf(s) == IdOf(Party.Seats[player]));

    private void Keep(LanWhere w)
    {
        if (w.Nth == 0) _where[w.Id] = w;
        else _whereToo[(w.Id, w.Nth)] = w;
    }

    private void Elsewhere(byte[] ids)
    {
        _away = ids.ToList();
        WhoIsAway();
        KnowFile();
    }

    private void Forgotten(byte id)
    {
        _away.Remove(id);
        _where.Remove(id);
    }

    // A guest's device follows another one's game again, from the state that comes.
    private void Together()
    {
        (LocalPlayers.Apart, _comes, _leader, _leaderGoes) = (false, false, 0, null);
        _where.Clear();
        _whereToo.Clear();
        _files.Clear();
        Worlds.Forget();
        _away.Clear();
        if (State != NetState.Open)
            _guests.Clear();
        TellMaps();
    }

    // He lost the network and found it again: he is let in at once, where the game is, beside its player (and in his own place among the Links: the
    // others keep theirs). His word of the next frame must not say any more that he is elsewhere: he would be sent away again.
    private void ComesBack(Guest g)
    {
        if (!g.Away) return;
        g.Away = false;
        if (PlayerOf(g.Id) is > 0 and var player && Partners.CanCome && !Worlds.Several)
        {
            TakeFile();
            TellFile();
            lock (_sound)
            {
                Worlds.ComesIn(player, Partners.OwnOf(0));
                Partners.Beside(LinkOf(g.Id), 0);
            }
            KnowFile();
        }
        Forgotten(g.Id);
        WhoIsAway();
    }

    /// <summary>After every frame of this device's game, together or not.</summary>
    private void AfterFrameApart()
    {
        if (State == NetState.Open ? _guests.Count == 0 : State != NetState.Joined)
            return;
        // somebody went elsewhere in this frame
        bool went = false;
        for (int i = 0; i < Party.Seats.Count; i++)
        {
            byte id = IdOf(Party.Seats[i]);
            if (!Worlds.IsAway(i) || _away.Contains(id))
                continue;
            if (_away.Count == 0)
                KnowFile();
            _away.Add(id);
            went = true;
            GameLog.Log($"[LAN] player {i + 1} is elsewhere from now on (here: {Partners.PlaceNow:x})");
            if (_guests.Find(g => g.Id == id) is { } g)
            {
                if (g.In)
                    (g.Last, g.LastUntil) = (_frame - 1, Clock + kDrops);   // (some of the frames until this one may not be there yet)
                IsOut(g);
            }
        }
        if (went)
        {
            if (!Leads && _away.Contains(_leader))
                NextLeader();
            WhoIsAway();
        }
        bool settled = Partners.CanCome && !Worlds.Several;
        int place = settled ? Partners.PlaceNow : -1;
        if (settled && place != _place)
            (_place, _beenHere) = (place, 0);
        _beenHere++;
        if (_away.Count == 0)
            return;
        if (IsApart && main_module_index == 0)   // (he saved and quit, or gave up)
        {
            Leave();
            return;
        }
        if (!Leads)
            return;
        double now = Clock;
        if (_comes && now - _comesAt > 5)
            _comes = false;   // (it never came: on as before)
        TellFile();
        if (now - _saidWhereAt >= kSaysWhere)
        {
            _saidWhereAt = now;
            SayWhere(place);
        }
        if (IsApart)
            foreach (var g in _guests)
                if (g.In && now - g.HeardAt > kDrops)
                    Drop(g);
        if (!settled || _comes)
            return;
        // another place's leader is where this one is: the game's device has them come, else the one who was there first
        foreach (var g in _guests)
            if (g.Away && now - g.AskedAt > kAsksAgain && _where.TryGetValue(g.Id, out var w) && w.Leader == g.Id && w.Place == place
                && (_me == 0 || w.Since < _beenHere || w.Since == _beenHere && _me < g.Id))
            {
                g.AskedAt = now;
                Send(g, Message(LanMessage.Come, o => { o.Write(place); o.Write(_me == 0 && w.Since > _beenHere); }));
            }
    }

    // ---- who leads ----

    private string NameOf(byte id) => Party.Seats.FirstOrDefault(s => IdOf(s) == id)?.Name ?? HostName;

    private int PlayerOf(byte id) => Party.Seats.ToList().FindIndex(s => IdOf(s) == id);

    private static void IsOut(Guest g) => (g.In, g.Away, g.WantsState, g.Met, g.AskedAt) = (false, true, false, false, 0);

    // The one who led is elsewhere: the first of those who stayed does from now on. (All of them know it at the same frame.)
    private void NextLeader()
    {
        byte next = Party.Seats.Select(IdOf).Where(id => !_away.Contains(id)).Min();
        if (_leader == 0)
            foreach (var c in _changesAt.Values.Where(c => (int)(c.Frame - _next) >= 0).OrderBy(c => c.Frame))
                FromTheGame(c);   // (told to one who is elsewhere already, for no frame of his)
        _given.Clear();
        _changesAt.Clear();
        _spares.Clear();
        _heardFiles.RemoveAll(f => f.From == _leader && (int)(f.Frame - _next) < 0);
        _heardAt = Clock;
        if (next == _me)
        {
            Lead();
            return;
        }
        GameLog.Log($"[LAN] player {PlayerOf(next) + 1} leads here from frame {_next}");
        (_leader, _have, _stateAsked, _leaderGoes) = (next, _next - 1, false, null);
        foreach (var (from, c) in _early.ToArray())
            if (from == next)
                Changes(c, from);
        _early.Clear();
    }

    // This device plays the place its player is in from now on, for all who are there.
    private void Lead()
    {
        var held = Replay.Others;
        _chosen = held == null ? 0 : (held[2] | held[3] | held[4]) & LocalPlayers.Strikes;
        (LocalPlayers.Apart, _leader, _comes, _stateAsked, _leaderGoes) = (true, _me, false, false, null);
        (_frame, _loads, _players) = (_next, ZeldaRtl.StatesLoaded, Seated());
        _setupAsked = false;
        _given.Clear();
        _changesAt.Clear();
        _early.Clear();
        _files.Clear();
        _sealing.Clear();
        _guests.Clear();
        Others();
        foreach (var g in _guests)
            if (PlayerOf(g.Id) is > 0 and var p && held != null)
                g.Held((ushort)(held[p + 1] & FourthItem.All));
        ZeldaRtl.MusicPlayingGiven = -1;
        (Replay.Controls, Replay.Pointer, Replay.Others) = (0, default, null);
        _heardAt = Clock;
        KnowFile();
        foreach (var f in _heardFiles)
            _files.Add(f.What);
        _heardFiles.Clear();
        if (_playersThere != null || _setupThere != null)
            FromTheGame(new LanChange { Players = _playersThere, Setup = _setupThere });
        GameLog.Log($"[LAN] this device leads here from frame {_frame}, with {string.Join(", ", _guests.Where(g => g.In).Select(g => g.Name).DefaultIfEmpty("nobody"))}");
    }

    // The others, as a guest who leads has them: those who are here follow from the next frame on.
    private void Others()
    {
        _guests.RemoveAll(g => PlayerOf(g.Id) < 0);
        foreach (var s in Party.Seats)
        {
            byte id = IdOf(s);
            if (id == _me)
                continue;
            var g = _guests.Find(g => g.Id == id);
            if (g == null)
            {
                bool here = !_away.Contains(id);
                _guests.Add(g = new Guest { Id = id, Token = "", In = here, Away = !here, Acked = _frame - 1, HeardAt = Clock, InSince = Clock });
            }
            (g.Seat, g.Name) = (s, s.Name ?? "");
        }
    }

    // Who followed is not heard any more: out of this place, until he is met again.
    private void Drop(Guest g)
    {
        GameLog.Log($"[LAN] {g.Name} is not heard here any more");
        if (!_away.Contains(g.Id))
            _away.Add(g.Id);
        IsOut(g);
        Stay();
    }

    // Only those who are not away have a Link here.
    private void Stay()
    {
        lock (_sound)
            Worlds.Only(Enumerable.Range(0, Party.Seats.Count).Where(i => !_away.Contains(IdOf(Party.Seats[i]))).ToArray());
        WhoIsAway();
    }

    private void OnAlone()
    {
        _heardFiles.RemoveAll(f => f.From == _leader && (int)(f.Frame - _next) < 0);
        _away = Party.Seats.Select(IdOf).Where(id => id != _me).ToList();
        Stay();
        Lead();
        WhoIsAway();
    }

    // The game's device says who plays and how, to one who is elsewhere: at once if he leads, else his leader says it at one of his frames.
    private void FromTheGame(LanChange c)
    {
        foreach (var n in c.Notes)
            NetNotes.Show(n.What, Clean(n.Name), n.Color);
        c.Notes.Clear();
        if (!IsApart)
        {
            (_playersThere, _setupThere) = (c.Players ?? _playersThere, c.Setup ?? _setupThere);
            if (c.Players != null && _leader != 0 && !c.Players.Exists(p => p.Id == _leader))
            {
                GameLog.Log("[LAN] who led here plays no more: on alone");
                OnAlone();
            }
            return;
        }
        (_playersThere, _setupThere) = (null, null);
        if (c.Players != null)
        {
            foreach (var g in _guests.ToArray())
                if (!c.Players.Exists(p => p.Id == g.Id))
                {
                    if (g.In) Drop(g);
                    Forgotten(g.Id);
                }
            foreach (var p in c.Players)
                if (p.Id != _me && PlayerOf(p.Id) < 0 && !_away.Contains(p.Id))
                    _away.Add(p.Id);
        }
        Apply(c);
        if (c.Players != null)
            Others();
    }

    /// <summary>What the players of this place hold for the next frame, when this device leads it and is not the game's; <paramref name="inputs"/>: this one's, then the first one's.</summary>
    public OtherPlayers HeldHere(ref int inputs)
    {
        ulong all = LocalPlayers.Plays | _chosen | (_away.Contains(0) ? LocalPlayers.FirstElsewhere : 0);
        var words = new ulong[Partners.Most];
        int first = -1, own = inputs;
        for (int i = 0; i < Party.Seats.Count; i++)
        {
            byte id = IdOf(Party.Seats[i]);
            bool away = _away.Contains(id);
            var computer = LocalPlayers.ComputerOf(i);   // (here the mods of this device say what he holds)
            int held = id == _me ? own & FourthItem.All : away ? 0 : computer != null ? computer.Held & FourthItem.All : HeldBy(id);
            words[i] = all | (computer != null ? LocalPlayers.Computer | (ulong)computer.Slot << LocalPlayers.ComputerAt : 0) | (away ? LocalPlayers.Elsewhere : 0) | (uint)held;
            if (!away && first < 0 && computer == null)
                (first, inputs) = (i, held);
        }
        return new OtherPlayers(words[1], words[2], words[3]);
    }

    // ---- what they say to each other ----

    private void Send(Guest to, byte[] message, bool mayBeLost = false)
    {
        if (to.Peer != null) LanLink.Send(to.Peer, message, mayBeLost);
        else SendTo(to.Id, message, mayBeLost);
    }

    // From a guest's device: to the game's, or through it to another one.
    private void SendTo(byte to, byte[] message, bool mayBeLost = false)
    {
        if (_peer == null)
            return;
        if (to != 0)
            message = message.Prepend((byte)(to | (mayBeLost ? 0x80 : 0))).Prepend((byte)LanMessage.Pass).ToArray();
        LanLink.Send(_peer, message, mayBeLost);
    }

    private static byte[] Message(LanMessage what, Action<BinaryWriter> write)
    {
        var o = new MemoryStream();
        var w = new BinaryWriter(o);
        w.Write((byte)what);
        write(w);
        return o.ToArray();
    }

    // ---- where everybody is ----

    private void SayWhere(int place)
    {
        for (int l = 0; l < Partners.Count; l++)
        {
            int p = Worlds.PlayerOf(l);
            if (p < Party.Seats.Count)
                Keep(new(IdOf(Party.Seats[p]), NthOf(p), _me, _beenHere, Partners.Told(l, p) with { Place = place }));
        }
        if (State == NetState.Joined)
        {
            foreach (var w in _where.Values)
                if (w.Leader == _me && !_away.Contains(w.Id))
                    SendTo(0, Message(LanMessage.Where, w.Write), mayBeLost: true);
            return;
        }
        foreach (var g in _guests)
            foreach (var w in _where.Values.Concat(_whereToo.Values))
                if (w.Id != g.Id)
                    LanLink.Send(g.Peer, Message(LanMessage.Where, w.Write), mayBeLost: true);
    }

    private void Hear(LanWhere w)
    {
        if (!_away.Contains(w.Id))
        {
            // one who follows here is in another's place now (he lost the network, and is back)
            if (IsApart && w.Leader != _me && _guests.Find(g => g.Id == w.Id) is { In: true } g && Clock - g.InSince > 2 && !_comes)
                Drop(g);
            else
                return;
        }
        Keep(w);
        TellMaps();
    }

    // ---- the game file they share ----

    private const int kFile = 0x500, kRupees = 0x360, kKeysNow = 0x36f, kKeysOf = 0x37c;

    // What is one Link's or one place's (Worlds.IsOwn), counts up by itself (the rupees shown, what is still being given), is a sum of the rest.
    private static bool IsTold(int at) => !Worlds.IsOwn(at) && at is not (0x360 or 0x361 or 0x362 or 0x363 or 0x375 or 0x376 or >= 0x4fe) and not (>= kKeysOf and < kKeysOf + 16) && !IsCount(at);
    private static bool IsCount(int at) => at is 0x343 or 0x377 or 0x36c;   // bombs, arrows, the size of the life: more or less of them, never "so many"

    private static int KeysOf(int palace) => kKeysOf + (palace == 2 ? 0 : palace >> 1);

    // The keys are the dungeon's: those in hand of who is in it, else the file's.
    private static int Palace => player_is_indoors != 0 && (byte)cur_palace_index_x2 != 0xff ? (byte)cur_palace_index_x2 : 0xff;

    private void KnowFile()
    {
        Array.Copy(g_ram, 0xf000, _file, 0, kFile);
        (_palace, _keys) = (Palace, g_ram[0xf000 + kKeysNow]);
    }

    private static ushort Word(byte[] of, int at) => (ushort)(of[at] | of[at + 1] << 8);

    private void TellFile()
    {
        if (_comes)
            return;   // (what he does until they are together again is undone by it)
        MemoryStream o = null;
        BinaryWriter w = null;
        void Tell(int at, byte kind, byte a, byte b)
        {
            if (w == null)
            {
                w = new BinaryWriter(o = new MemoryStream());
                w.Write((byte)LanMessage.File);
            }
            w.Write((ushort)at); w.Write(kind); w.Write(a); w.Write(b);
        }
        for (int at = 0; at < kFile; at++)
        {
            byte was = _file[at], now = g_ram[0xf000 + at];
            if (was == now)
                continue;
            if (IsCount(at)) Tell(at, 1, (byte)(now - was), 0);
            else if (IsTold(at)) Tell(at, 0, (byte)(now & ~was), (byte)(was & ~now));
        }
        int more = (short)(Word(g_ram, 0xf000 + kRupees) - Word(_file, kRupees));
        if (more != 0)
            Tell(kRupees, 2, (byte)more, (byte)(more >> 8));
        int palace = Palace, keys = g_ram[0xf000 + kKeysNow];
        if (palace != 0xff && palace == _palace && keys != _keys && keys != 0xff && _keys != 0xff)
            Tell(palace, 3, (byte)(keys - _keys), 0);
        KnowFile();
        if (o == null)
            return;
        var said = o.ToArray();
        GameLog.Log($"[LAN] the game file changed here: {(said.Length - 1) / 5} of it told");
        Spread(said, 0, _frame - 1);
    }

    // What was changed, to every leader: with its number, who changed it, and in which frame of his.
    private void Spread(byte[] said, byte from, uint frame)
    {
        byte[] With(uint number, byte who) => Message(LanMessage.File, o => { o.Write(number); o.Write(who); o.Write(frame); o.Write(said, 1, said.Length - 1); });
        if (State == NetState.Joined)
        {
            SendTo(0, With(0, _me));
            return;
        }
        var all = With(++_seen, from);
        foreach (var g in _guests)
            if (g.Away && g.Id != from)
                LanLink.Send(g.Peer, all);
    }

    // It is for the next frame: whoever follows this device changes it at the same one.
    private void FileChanged(BinaryReader r, Guest guest)
    {
        uint number = r.ReadUInt32();
        byte from = r.ReadByte();
        uint frame = r.ReadUInt32();
        var said = r.ReadBytes((int)(r.BaseStream.Length - r.BaseStream.Position)).Prepend((byte)LanMessage.File).ToArray();
        for (int i = 1; i < said.Length; i += 5)
            if (i + 5 > said.Length || (said[i] | said[i + 1] << 8) >= kFile)
                throw new InvalidDataException("no such place in the game file");
        if (!Leads)
        {
            _heardFiles.Add((number, from, frame, said));
            return;
        }
        _files.Add(said);
        if (guest != null)
            Spread(said, guest.Id, frame);
        else
            _seen = number;
    }

    // The game played here has all of them up to that one.
    private void HasSeen(uint number)
    {
        _seen = number;
        _heardFiles.RemoveAll(f => (int)(f.Number - number) <= 0);
    }

    // Before a frame: what the others changed until now.
    private byte[] TakeFile()
    {
        if (_files.Count == 0)
            return null;
        TellFile();   // (what changed here since the last frame is this device's)
        var all = _files.SelectMany(f => f.Skip(1)).Prepend((byte)LanMessage.File).ToArray();
        _files.Clear();
        IntoFile(all);
        KnowFile();
        return all;
    }

    private static void IntoFile(byte[] said)
    {
        for (int i = 1; i + 5 <= said.Length; i += 5)
        {
            int at = said[i] | said[i + 1] << 8;
            byte kind = said[i + 2], a = said[i + 3], b = said[i + 4];
            if (at >= kFile)
                continue;
            ref byte now = ref g_ram[0xf000 + at];
            switch (kind)
            {
                case 0 when IsTold(at): now = (byte)(now & ~b | a); break;
                case 1 when IsCount(at): now = (byte)Math.Clamp(now + (sbyte)a, 0, at == 0x36c ? 160 : 99); break;
                case 2:
                    int rupees = Math.Clamp(Word(g_ram, 0xf000 + kRupees) + (short)(a | b << 8), 0, 9999);
                    (g_ram[0xf000 + kRupees], g_ram[0xf001 + kRupees]) = ((byte)rupees, (byte)(rupees >> 8));
                    break;
                case 3 when (at & 1) == 0 && at < 32:
                    ref byte keys = ref g_ram[0xf000 + (Palace == at ? kKeysNow : KeysOf(at))];
                    keys = (byte)Math.Clamp(keys + (sbyte)a, 0, 99);
                    break;
            }
        }
        if (main_module_index is 7 or 9 or 0x0b)
        {
            Hud.Hud_Rebuild();
            flag_update_hud_in_nmi++;
        }
    }

    // ---- they meet ----

    // Another leader is where this one is, and has them come: the Links of all who are here, with the whole place if they were in it first.
    private void Comes(BinaryReader r, byte from)
    {
        int place = r.ReadInt32();
        bool whole = r.ReadBoolean();
        bool goes = place == -1;   // (he comes to a player who is here, from wherever he is)
        if (!IsApart || Worlds.Several || !Partners.CanCome || !goes && Partners.PlaceNow != place || goes && !Partners.IsReady(LinkOf(r.ReadByte())))
            return;   // (he goes on; he is asked again when they are at the same place)
        if (from != 0 && _me < from && _guests.Find(g => g.Id == from) is { AskedAt: > 0 } asked && Clock - asked.AskedAt < kAsksAgain)
            return;   // (both asked at once: the other one comes)
        TakeFile();
        TellFile();
        var own = new List<(byte Id, byte[] Link)>();
        byte[] state = null;
        lock (_sound)
        {
            for (int l = 0; l < Partners.Count; l++)
                own.Add((IdOf(Party.Seats[Worlds.PlayerOf(l)]), Partners.OwnOf(l)));
            if (whole)
                state = ReplayFile.Seal(ZeldaRtl.CaptureState().ToBytes());
        }
        (_comes, _comesAt) = (true, Clock);
        SendTo(from, Message(LanMessage.Here, o =>
        {
            o.Write(place);
            o.Write((byte)own.Count);
            foreach (var (id, link) in own)
            {
                o.Write(id); o.Write(link.Length); o.Write(link);
            }
            o.Write(state?.Length ?? 0);
            if (state != null) o.Write(state);
        }));
    }

    // Those Links come in, before the next frame; the whole state goes to their devices with it (Give).
    private void IsHereNow(Guest g, BinaryReader r)
    {
        int place = r.ReadInt32();
        byte[] Part()
        {
            int n = r.ReadInt32();
            return n is < 0 or > 32 << 20 || r.ReadBytes(n) is not { } b || b.Length != n ? throw new InvalidDataException("a part is cut") : b;
        }
        int size = Partners.OwnOf(0).Length;
        var come = new List<(Guest Who, int Player, byte[] Link)>();
        for (int n = r.ReadByte(); n > 0; n--)
        {
            byte id = r.ReadByte();
            var link = Part();
            if (link.Length != size)
                throw new InvalidDataException("not a Link");
            come.Add((_guests.Find(o => o.Id == id && o.Away), PlayerOf(id), link));
        }
        var state = Part();
        bool goes = place == -1 && _me == 0 && _goTo >= 0 && come.Exists(c => c.Who?.Id == _goTo) && state.Length != 0 && Partners.MayGo(LinkOf(_me));
        if (come.Count == 0 || come.Exists(c => c.Who == null || c.Player < 0) || _comes || !Partners.CanCome || Worlds.Several || !goes && Partners.PlaceNow != place)
        {
            g.AskedAt = 0;
            Send(g, Message(LanMessage.Stay, _ => { }));
            return;
        }
        TakeFile();
        TellFile();
        uint since = _where.TryGetValue(g.Id, out var w) ? w.Since : 0;
        if (goes)
            LeavesThose();
        lock (_sound)
        {
            if (state.Length != 0)
                InThePlaceOf(state, come.Select(c => c.Player).ToArray());
            else
                foreach (var c in come)
                    Worlds.ComesIn(c.Player, c.Link);
            if (goes)
                Partners.Beside(LinkOf(_me), LinkOf((byte)_goTo));
        }
        if (goes)
            _goTo = -1;
        foreach (var (who, _, _) in come)
        {
            IsIn(who);
            GameLog.Log($"[LAN] {who.Name} is here too ({place:x}{(state.Length != 0 ? ", there first: his place is the one" : "")})");
        }
        if (state.Length != 0)
            _beenHere = Math.Max(_beenHere, since);
        WhoIsAway();
        KnowFile();
    }

    private void IsIn(Guest who)
    {
        _away.Remove(who.Id);
        _where.Remove(who.Id);
        (who.Away, who.WantsState, who.Met, who.HeardAt) = (false, true, true, Clock);
    }

    // ---- one goes to another, wherever he is ----

    private int _goTo = -1;                                 // whose device's number
    private double _goSince, _goAsked;
    private uint? _leaderGoes;                              // the last frame of the one who led here

    private int LinkOf(byte id)
    {
        for (int l = 0; l < Partners.Count; l++)
            if (Worlds.PlayerOf(l) is var p && p < Party.Seats.Count && IdOf(Party.Seats[p]) == id)
                return l;
        return -1;
    }

    public override CanGo CanGoTo(int player)
    {
        if (State is not (NetState.Open or NetState.Joined) || player < 0 || player >= Party.Seats.Count || player == Mine)
            return CanGo.NotPlaying;
        if (!Partners.MayGo(LinkOf(_me)))
            return CanGo.YouAreBusy;
        byte id = IdOf(Party.Seats[player]);
        bool free = _away.Contains(id) ? _where.TryGetValue(id, out var w) && w.Place >= 0 : Partners.IsReady(LinkOf(id));
        return free ? CanGo.Yes : CanGo.TheyAreBusy;
    }

    public override bool GoTo(int player)
    {
        if (State is not (NetState.Open or NetState.Joined) || player < 0 || player >= Party.Seats.Count || player == Mine)
            return false;
        (_goTo, _goSince, _goAsked) = (IdOf(Party.Seats[player]), Clock, 0);
        return true;
    }

    // Once an update: he goes as soon as both stand free.
    private void Going()
    {
        if (_leaderGoes is { } last && !IsApart && State == NetState.Joined && (int)(_next - 1 - last) >= 0)
            LeaderWent();
        if (_goTo < 0)
            return;
        byte to = (byte)_goTo;
        double now = Clock;
        if (State is not (NetState.Open or NetState.Joined) || PlayerOf(to) < 0 || now - _goSince > 5)
        {
            if (PlayerOf(to) is >= 0 and var p)
                NetNotes.Show(EngineTexts.NetNotNow.Format(NameOf(to)), Party.ColorOf(p));
            _goTo = -1;
            return;
        }
        if (_comes || Worlds.Several || now - _goAsked < 0.4 || !Partners.MayGo(LinkOf(_me)))
            return;
        bool here = !_away.Contains(to);
        if (!here && !_where.ContainsKey(to))
            return;
        byte leads = here ? Leads ? _me : _leader : _where[to].Leader;
        if (leads == _me)
        {
            if (!here || !Partners.IsReady(LinkOf(to)))
                return;
            lock (_sound)
                Partners.Beside(LinkOf(_me), LinkOf(to));
            _goTo = -1;
            return;
        }
        _goAsked = now;
        if (_me == 0)   // (the game's device leads wherever it is: that place is given to it)
        {
            if (_guests.Find(g => g.Id == leads) is { Away: true } g)
                Send(g, Message(LanMessage.Come, o => { o.Write(-1); o.Write(true); o.Write(to); }));
            return;
        }
        byte[] own;
        lock (_sound)
            own = Partners.OwnOf(LinkOf(_me));
        SendTo(leads, Message(LanMessage.Go, o => { o.Write(to); o.Write(own.Length); o.Write(own); }));
    }

    // Somebody comes to a player who is here.
    private void Lets(Guest g, BinaryReader r)
    {
        byte to = r.ReadByte();
        var own = r.ReadBytes(r.ReadInt32());
        int link = LinkOf(to), player = PlayerOf(g.Id);
        if (own.Length != Partners.OwnOf(0).Length)
            throw new InvalidDataException("not a Link");
        if (!Leads || _comes || Worlds.Several || player < 0 || to == g.Id || !Partners.IsReady(link) || !g.In && !g.Away)
            return;   // (he asks again)
        bool here = !_away.Contains(g.Id);
        if (here && (g.WantsState || !Partners.MayGo(LinkOf(g.Id))))   // (he is on his way already)
            return;
        TakeFile();
        TellFile();
        lock (_sound)
        {
            if (!here)
                Worlds.ComesIn(player, own);
            Partners.Beside(LinkOf(g.Id), LinkOf(to));
        }
        if (here)
            Send(g, Message(LanMessage.Went, _ => { }));
        else
        {
            IsIn(g);
            KnowFile();
        }
        WhoIsAway();
        GameLog.Log($"[LAN] {g.Name} came to player {PlayerOf(to) + 1} ({Partners.PlaceNow:x})");
    }

    // A guest is where he went to: those he was with are told.
    private void LeavesThem(byte now)
    {
        if (_goTo < 0)
            return;
        _goTo = -1;
        if (IsApart)
            LeavesThose();
        else if (_leader != now)
            SendTo(_leader, Message(LanMessage.Goes, o => o.Write(0u)));
    }

    // The leader goes: those who followed have all the frames until this one, and then the next of them leads.
    private void LeavesThose()
    {
        foreach (var g in _guests)
        {
            if (!g.In)
                continue;
            Tell(g, sure: true);
            Send(g, Message(LanMessage.Goes, o => o.Write(_frame - 1)));
            _away.Add(g.Id);
            IsOut(g);
        }
        Stay();
    }

    private void LeaderWent()
    {
        GameLog.Log($"[LAN] player {PlayerOf(_leader) + 1}, who led here, went to another one");
        _leaderGoes = null;
        if (_away.Count == 0)
            KnowFile();
        _away.Add(_leader);
        Stay();
        NextLeader();
        WhoIsAway();
    }

    // The place as their device has it, with those who play here let into it. The game file stays this device's: theirs has told all it changed.
    private void InThePlaceOf(byte[] state, int[] theirs)
    {
        var mine = Enumerable.Range(0, Partners.Count).Select(l => (Player: Worlds.PlayerOf(l), Own: Partners.OwnOf(l))).ToArray();
        var file = g_ram.AsSpan(0xf000, kFile).ToArray();
        var sram = ZeldaRtl.Env.sram.ToArray();
        var clean = AchievementBook.Cleanness;
        ZeldaRtl.RestoreState(ZeldaRtl.GameSnapshot.FromBytes(ReplayFile.Unseal(state)));
        AchievementBook.Cleanness = clean;
        sram.CopyTo(ZeldaRtl.Env.sram, 0);
        for (int at = 0; at < kFile; at++)
            if (!Worlds.IsOwn(at) || at == kKeysNow)
                g_ram[0xf000 + at] = file[at];
        if (Partners.Count != theirs.Length)
            throw new InvalidDataException("not the Links that were told");
        // (those in memory are them now; the others come in, then all are in the players' order)
        foreach (var (_, own) in mine)
            Partners.LetIn(own);
        var who = theirs.Concat(mine.Select(m => m.Player)).ToArray();
        Partners.KeepOnly(Enumerable.Range(0, who.Length).OrderBy(i => who[i]).ToArray());
        int away = theirs.Aggregate(Worlds.Away, (bits, p) => bits & ~(1 << p));
        Worlds.Forget();
        Worlds.Away = away;
    }
}
