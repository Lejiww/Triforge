using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.Presentation.Input;

namespace Triforge.Host.Lan;

/// <summary>The messages between the device whose game it is and the others: the first byte says which.</summary>
internal enum LanMessage : byte
{
    /// <summary>To the game's device: who asks to come in, and the game they have (<see cref="LanHello"/>).</summary>
    Hello = 1,
    /// <summary>From it: not let in, with the game it has (<see cref="LanRefusal"/>).</summary>
    Refused,
    /// <summary>From it: what changes before a frame (<see cref="LanChange"/>).</summary>
    Change,
    /// <summary>From it: let in, the state of the game comes with its next frame.</summary>
    Welcome,
    /// <summary>One goes, or closes its game.</summary>
    Bye,
    /// <summary>To the game's device: this one's game is not the same any more, its whole state is asked for.</summary>
    AskState,
    /// <summary>To the game's device: another color.</summary>
    Color,
    /// <summary>To the game's device, many times a second, may be lost: the buttons held, the last frame received.</summary>
    Held,
    /// <summary>From it, every frame, may be lost: the frames not received yet.</summary>
    Frames,
    /// <summary>Said to the others: to the game's device by who says it, from it to all of them (<see cref="Talk.Words"/>).</summary>
    Talk,
    /// <summary>Several times a second, may be lost: where the players are, their hearts and magic (<see cref="LanWhere"/>).</summary>
    Where,
    /// <summary>What changed in the game file (rupees, items, keys, chests, the story), while the players are not in the same place.</summary>
    File,
    /// <summary>To a player who is elsewhere: he is where the game's player is now; his Link is asked for, with the whole place when he was there first.</summary>
    Come,
    /// <summary>From him: that.</summary>
    Here,
    /// <summary>To him: they missed each other, he goes on by himself.</summary>
    Stay,
    /// <summary>Between two devices that are not the game's: it passes the message on (whose, or to whom, and 0x80 when it may be lost; then the message).</summary>
    Pass,
    /// <summary>To the one who plays the place a player is in: the sender goes to that player (whom, and his own Link).</summary>
    Go,
    /// <summary>To him: he is there. (When he comes from elsewhere, the state of the place says it.)</summary>
    Went,
    /// <summary>From one who went to a player: he is no more in the place he left; from its leader: since the frame after that one.</summary>
    Goes,
}

/// <param name="SoftFlashes">They ask for softened flashes: the game has them for everybody as long as they play.</param>
internal sealed record LanHello(string Token, string Name, int Color, LanGame Game, bool SoftFlashes = false);
internal sealed record LanRefusal(bool Full, LanGame Game);

/// <summary>What two devices must have the same to play together: the version of Triforge, the game's data, the mods.</summary>
/// <param name="Files">The files of the game's data, each with the start of its hash: which one is not the same.</param>
/// <param name="Patches">The names of the patches its data was made with.</param>
internal sealed record LanGame(string Version, string Language, string Data, List<ModPrint> Mods, List<string> Files = null, List<string> Patches = null)
{
    public static LanGame Here()
    {
        var same = SessionFingerprint.Current();
        return new(Api.Game.Version.ToString(), same.Language, same.GameData, same.Mods, SessionFingerprint.DataFiles(), SessionFingerprint.Patches());
    }

    /// <summary>What keeps this device out of a game that has <paramref name="theirs"/>, in lines for the player.</summary>
    public List<string> Differences(LanGame theirs, string who)
    {
        var d = new List<string>();
        if (Version != theirs.Version)
            d.Add(string.Format(Triforge.Language.Say("Triforge is {0} here and {1} on {2}: the same version is needed."), Version, theirs.Version, who));
        if (Language != theirs.Language)
            d.Add(string.Format(Triforge.Language.Say("Your game's ROM is not the same version as the one on {0}."), who));
        else if (Data != theirs.Data)
        {
            d.Add(string.Format(Triforge.Language.Say("Your game's data is not the same as on {0}."), who));
            // (a patch on one side only, a translation most often: its words are as long as they are, so the two games would not go at the same pace)
            List<string> here = (Patches ?? new()).Except(theirs.Patches ?? new()).ToList(), there = (theirs.Patches ?? new()).Except(Patches ?? new()).ToList();
            foreach (string p in here)
                d.Add(string.Format(Triforge.Language.Say("Turn off the patch {0}, or turn it on on {1} too: both need the same patches."), p, who));
            foreach (string p in there)
                d.Add(string.Format(Triforge.Language.Say("The patch {0} is on on {1}: turn it on here too, or off there."), p, who));
            // (the one file that is too many, missing or changed: most often something put beside the game's data by hand)
            if (here.Count + there.Count == 0 && SessionFingerprint.FirstDifference(Files, theirs.Files) is { } f)
                d.Add(string.Format(f.OnlyHere ? Triforge.Language.Say("The file {0} is only here.") : f.OnlyThere ? Triforge.Language.Say("The file {0} is only on {1}.")
                    : Triforge.Language.Say("The file {0} is not the same."), f.Name, who));
        }
        foreach (var m in theirs.Mods.Where(m => !Mods.Exists(o => o.Id == m.Id)))
            d.Add(string.Format(Triforge.Language.Say("You need the mod {0} {1}."), m.Name, m.Version));
        foreach (var m in Mods.Where(m => !theirs.Mods.Exists(o => o.Id == m.Id)))
            d.Add(string.Format(Triforge.Language.Say("Turn off the mod {0}: {1} plays without it."), m.Name, who));
        foreach (var m in Mods)
            if (theirs.Mods.Find(o => o.Id == m.Id) is { } t && (t.Version != m.Version || t.Code != m.Code))
                d.Add(t.Version != m.Version ? string.Format(Triforge.Language.Say("The mod {0} is {1} here and {2} on {3}: the same version is needed."), m.Name, m.Version, t.Version, who)
                    : string.Format(Triforge.Language.Say("The mod {0} is not the same file here and on {1}."), m.Name, who));
        return d;
    }
}

/// <summary>How the game is played, imposed on those who join: its file's options, how much of the world is seen (which enemies are awake), the mods' settings.</summary>
internal sealed record LanSetup(GameFileOptions Options, uint Features, int Sides, bool Taller, bool WideCamera, bool WholeMap, Dictionary<string, System.Text.Json.Nodes.JsonObject> Mods);

/// <summary>A player, for the others: the number of their device (0: the game's own), its name, their color, whether it is heard now.</summary>
internal sealed record LanPlayer(byte Id, string Name, byte Color, bool Weak);

/// <summary>Something to say to everybody of a player.</summary>
internal sealed record LanNote(NetNews What, string Name, byte Color);

/// <summary>What changes before a frame, whatever is null does not: who plays, how, the whole state of the game.</summary>
internal sealed class LanChange
{
    public uint Frame;
    public List<LanPlayer> Players;
    public List<LanNote> Notes = new();
    public byte[] Setup, State;   // (JSON; sealed)
    public byte You;              // the number of the device it is sent to
    public byte[] Away = Array.Empty<byte>();   // the players who are elsewhere, by their numbers
    public bool Met;              // they met: the state is of the place they are in together from now on
    public uint Seen;             // the last change of the game file that this game has
    public byte[] File;           // what others changed in the game file they share (a LanMessage.File)

    public byte[] ToBytes()
    {
        var o = new MemoryStream();
        var w = new BinaryWriter(o);
        w.Write((byte)LanMessage.Change);
        w.Write(Frame);
        w.Write(You);
        w.Write(Seen);
        w.Write((byte)Away.Length);
        w.Write(Away);
        w.Write((byte)((Players != null ? 1 : 0) | (Setup != null ? 2 : 0) | (State != null ? 4 : 0) | (File != null ? 8 : 0) | (Met ? 16 : 0)));
        if (Players != null)
        {
            w.Write((byte)Players.Count);
            foreach (var p in Players)
            {
                w.Write(p.Id); w.Write(p.Name); w.Write(p.Color); w.Write(p.Weak);
            }
        }
        w.Write((byte)Notes.Count);
        foreach (var n in Notes)
        {
            w.Write((byte)n.What); w.Write(n.Name); w.Write(n.Color);
        }
        foreach (var part in new[] { Setup, State, File })
            if (part != null)
            {
                w.Write(part.Length);
                w.Write(part);
            }
        return o.ToArray();
    }

    public static LanChange Read(BinaryReader r)
    {
        var c = new LanChange { Frame = r.ReadUInt32(), You = r.ReadByte(), Seen = r.ReadUInt32() };
        c.Away = r.ReadBytes(r.ReadByte());
        byte has = r.ReadByte();
        if ((has & 1) != 0)
        {
            c.Players = new();
            for (int n = r.ReadByte(); n > 0; n--)
                c.Players.Add(new(r.ReadByte(), r.ReadString(), (byte)(r.ReadByte() % Presentation.Ui.PlayerColors.Count), r.ReadBoolean()));
        }
        for (int n = r.ReadByte(); n > 0; n--)
            c.Notes.Add(new((NetNews)r.ReadByte(), r.ReadString(), (byte)(r.ReadByte() % Presentation.Ui.PlayerColors.Count)));
        byte[] Part()
        {
            int n = r.ReadInt32();
            var b = n is < 0 or > 32 << 20 ? null : r.ReadBytes(n);
            return b?.Length == n ? b : throw new InvalidDataException("a part is cut");
        }
        if ((has & 2) != 0) c.Setup = Part();
        if ((has & 4) != 0) c.State = Part();
        if ((has & 8) != 0) c.File = Part();
        c.Met = (has & 16) != 0;
        return c;
    }
}

/// <summary>A frame of the game as the device whose game it is played it: what every other one is given for it.</summary>
/// <param name="Hash">of the game before it (<see cref="ZeldaGame.ZeldaRtl.MomentHash"/>): another one here means the two games are not the same any more</param>
/// <param name="Changes">a <see cref="LanChange"/> comes before it</param>
internal readonly record struct LanFrame(FrameInput Input, uint Hash, bool Changes)
{
    /// <summary>How many fit in a packet.</summary>
    public const int Most = 40;

    public void Write(BinaryWriter w, bool changes)
    {
        var (i, o) = (Input, Input.Others);
        w.Write((byte)((i.Music ? 1 : 0) | (Changes || changes ? 2 : 0) | (i.Controls != 0 ? 4 : 0) | (i.Pointer != default ? 8 : 0) | (o != null ? 16 : 0)));
        w.Write(i.Buttons);
        w.Write(Hash);
        if (i.Controls != 0)
            w.Write(i.Controls);
        if (i.Pointer != default)
            i.Pointer.Write(w);
        if (o != null)
        {
            w.Write((uint)o.Second); w.Write((uint)o.Third); w.Write((uint)o.Fourth);
        }
    }

    public static LanFrame Read(BinaryReader r)
    {
        byte has = r.ReadByte();
        ushort buttons = r.ReadUInt16();
        uint hash = r.ReadUInt32();
        ulong controls = (has & 4) != 0 ? r.ReadUInt64() : 0;
        var pointer = (has & 8) != 0 ? PointerInput.Read(r) : default;
        var others = (has & 16) != 0 ? new OtherPlayers(r.ReadUInt32(), r.ReadUInt32(), r.ReadUInt32()) : null;
        return new(new(buttons, (has & 1) != 0, controls, pointer, others), hash, (has & 2) != 0);
    }
}
