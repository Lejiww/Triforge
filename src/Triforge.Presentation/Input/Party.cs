using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Input;

/// <summary>
/// Several players: who plays, and with what. On this computer, each has a controller of their own, the keyboard or a half of it; or they
/// play on another device of the network (<see cref="NetParty"/>). Alone here, every controller and the keyboard are the one player's. The
/// game is told of it frame by frame (<see cref="HeldByOthers"/>), as a replay has it.
/// </summary>
internal static class Party
{
    public const int Most = Partners.Most;

    // the devices that are no controller, after the controllers' numbers (InputBindings.ConnectedDevices)
    public const int Touch = 12, Keyboard = 13, LeftKeys = 14, RightKeys = 15;
    private const int kDevices = 16;
    /// <summary>All there is here, for the one who plays alone on this device; and from there on, the other devices of the network.</summary>
    public const int Everything = 16, Network = 17;
    /// <summary>No device at all: the computer plays (<see cref="ComputerPlayers"/>).</summary>
    public const int Computer = -2;

    /// <summary>One player's place.</summary>
    internal sealed class Seat
    {
        public int Device, Color;
        public int Waits;      // the buttons held as they came in, or as a screen closed: not for the game until let go
        public long Since;     // when they came in
        public string Name;    // the device they play on, when it is another one
        public bool Played;    // their device was used since they play
        public bool Weak;      // nothing is heard of it just now
        public bool Elsewhere; // in a game of their own, on their device
        public Seat(int device, int color) => (Device, Color, Since) = (device, color, Environment.TickCount64);
        public long Id;        // which of the computer's players
        /// <summary>A person, with a device of this computer.</summary>
        public bool IsHere => Device < Network && !IsComputer;
        /// <summary>A person, or the computer's, on another device of the network.</summary>
        public bool IsFar => Device >= Network;
        public bool IsComputer => Device == Computer;
        public Seat Copy() => (Seat)MemberwiseClone();
    }

    private static List<Seat> s_seats = new(), s_known = new();   // who plays, and those the game was told of last

    /// <summary>Who plays, the first one first; empty: one player, with everything.</summary>
    public static IReadOnlyList<Seat> Seats => s_seats;
    public static bool On => s_seats.Count > 1;
    /// <summary>Several of them play on this computer: each has a device of their own.</summary>
    public static bool Several => s_here > 1;
    /// <summary>Some of them play on another device.</summary>
    public static bool Far => s_far;
    private static int s_here;
    private static bool s_far;
    /// <summary>The first player's device.</summary>
    public static int First => Several ? s_seats[0].Device : -1;
    /// <summary>Two players have a half of the keyboard each.</summary>
    public static bool SharesKeyboard => Several && s_seats.Exists(s => s.Device is LeftKeys or RightKeys);

    /// <summary>A key that is one of the players' own while the keyboard is shared, or another player's: not the program's nor the mods'.</summary>
    public static bool HasKey(InputBinding key) => Several && key.Kind == BindingKind.Key && !Ui.UiScreens.IsOpen
        && (SharesKeyboard ? HalfKeys.Has((Keys)key.Code) : First != Keyboard && s_seats.Exists(s => s.Device == Keyboard) && Array.IndexOf(InputBindings.Keyboard, key) >= 0);

    /// <summary>The color of a player's Link (<see cref="Ui.PlayerColors"/>).</summary>
    public static int ColorOf(int player)
    {
        int link = Worlds.LinkOf(player);
        return link >= 0 && Partners.Disguise(link) is >= 0 and var worn ? worn
            : LocalPlayers.ComputerOf(player)?.Color ?? (player < s_seats.Count ? s_seats[player].Color : Ui.PlayerColors.InOrder[player]);
    }

    /// <summary>The name of a player, on several devices: what they wrote, or their device's; "" while everybody is on this one. One the computer plays: his, always.</summary>
    public static string NameOf(int player) => LocalPlayers.ComputerOf(player) is { } guest ? guest.Name : !Far || player >= s_seats.Count ? "" : s_seats[player].Name ?? NetParty.Now?.MyName ?? "";

    /// <summary>The player of this device who asks for something: the one who pressed a button last.</summary>
    public static int Asking => Several ? LastPlayer : Here.DefaultIfEmpty(0).First();

    /// <summary>A player of this device could go to another one now, wherever they are.</summary>
    public static CanGo CanGoTo(int player, int to)
    {
        if (!On || player == to || player < 0 || to < 0 || player >= s_seats.Count || to >= s_seats.Count || !s_seats[player].IsHere || s_seats[to].IsComputer || LocalPlayers.ComputerOf(to) != null || Far && Several)
            return CanGo.NotPlaying;   // (two on this device and one on another: the network takes one a device elsewhere)
        if (Far)
            return NetParty.Now?.CanGoTo(to) ?? CanGo.NotPlaying;
        return !Engine.Play.Worlds.MayBeReady(player, goes: true) ? CanGo.YouAreBusy : !Engine.Play.Worlds.MayBeReady(to) ? CanGo.TheyAreBusy : CanGo.Yes;
    }

    /// <summary>He goes, as soon as both have their hands free (five seconds at most: then it is said). False: one of them does not play.</summary>
    public static bool GoTo(int player, int to)
    {
        if (CanGoTo(player, to) == CanGo.NotPlaying)
            return false;
        if (Far)
            return NetParty.Now.GoTo(to);
        Ui.NetNotes.Install();
        Engine.Play.Worlds.Missed = p => Ui.NetNotes.Show(Ui.EngineTexts.NetNotNow.Format(TitleOf(p)), ColorOf(p));
        Engine.Play.Worlds.Wish(player, to);
        return true;
    }

    /// <summary>A player's name, or "Player 2" where nobody gave one.</summary>
    public static string TitleOf(int player) => NameOf(player) is { Length: > 0 } name ? name : Ui.EngineTexts.PlayersPlayer.Format(player + 1);

    /// <summary>Those play from now on; one or none: a single player again.</summary>
    public static void Set(IEnumerable<Seat> seats)
    {
        Take(seats);
        ScreenOpen();
    }

    private static void Take(IEnumerable<Seat> seats)
    {
        s_seats = seats.Take(Most).ToList();
        if (s_seats.FindIndex(s => !s.IsComputer) is > 0 and var person)   // (the first player is never the computer's)
        {
            var first = s_seats[person];
            s_seats.RemoveAt(person);
            s_seats.Insert(0, first);
        }
        if (s_seats.Count < 2)
            s_seats.Clear();
        (s_here, s_far) = (s_seats.Count(s => s.IsHere), s_seats.Exists(s => s.IsFar));
    }

    // The computer's players have their places among the others, in the order all came: a person who comes later takes a free one.
    private static void SeatComputers()
    {
        var all = ComputerPlayers.All;
        if (all.Count == 0 && !s_seats.Exists(s => s.IsComputer))
            return;
        var seats = s_seats.Where(s => !s.IsComputer || all.Any(o => o.Id == s.Id)).ToList();
        foreach (var o in all)
            if (!seats.Exists(s => s.Id == o.Id))
            {
                if (seats.Count == 0)
                    seats.Add(OnlyPlayer());
                if (seats.Count < Most)
                    seats.Add(new Seat(Computer, o.Color) { Id = o.Id, Name = o.Name });
            }
        if (!seats.SequenceEqual(s_seats))
            Take(seats);
    }

    /// <summary>Another device of the network comes in, or goes.</summary>
    public static void Add(Seat far)
    {
        if (s_seats.Count == 0)
            s_seats.Add(OnlyPlayer());
        if (s_seats.Count < Most)
            Set(s_seats.Append(far).ToArray());
    }
    private static Seat OnlyPlayer() => new(Last is >= 0 and < Network ? Last : Everything, Ui.PlayerColors.InOrder[0]);
    public static void Remove(Seat far) => Set(s_seats.Where(s => s != far).ToArray());

    /// <summary>The players this screen is for, by their numbers in the game: those here.</summary>
    public static IEnumerable<int> Here => Enumerable.Range(0, s_seats.Count).Where(i => s_seats[i].IsHere);

    // ---- What each device holds ----

    private static readonly int[] s_held = new int[kDevices], s_pressed = new int[kDevices];
    private static readonly bool[] s_any = new bool[kDevices], s_touched = new bool[kDevices];
    private static long s_updates, s_readAt = -10;

    /// <summary>The buttons just pressed on a device, as the menus read them.</summary>
    public static int Pressed(int device) => device is >= 0 and < kDevices ? s_pressed[device] : 0;
    /// <summary>The buttons held on a device, as the menus read them.</summary>
    public static int Held(int device) => device is >= 0 and < kDevices ? s_held[device] : 0;
    /// <summary>The player of this computer who pressed something last, by their number in the game.</summary>
    public static int LastPlayer => Several && s_seats.FindIndex(s => s.IsHere && s.Device == Last) is >= 0 and var i ? i : Here.DefaultIfEmpty(0).First();
    /// <summary>Any of its buttons (or keys) was just pressed.</summary>
    public static bool Touched(int device) => device is >= 0 and < kDevices && s_touched[device];
    /// <summary>The device a button was pressed on last.</summary>
    public static int Last { get; private set; } = -1;

    /// <summary>Once an update, with the devices just read: while several play, or a screen is open.</summary>
    public static void Update(KeyboardState kb)
    {
        s_updates++;
        if (!Several && !Ui.UiScreens.IsOpen)
            return;
        bool goesOn = s_readAt == s_updates - 1;   // (else what is held was pressed before: nothing new)
        s_readAt = s_updates;
        for (int d = 0; d < kDevices; d++)
        {
            int held = d switch
            {
                Touch => TouchPad.Bits,
                Keyboard => InputBindings.KeyboardBits(kb, menus: true) | Always(kb),
                LeftKeys or RightKeys => HalfKeys.Bits(right: d == RightKeys),
                _ => InputBindings.ControllersActive ? InputBindings.DeviceBits(d, menus: true) : 0,
            };
            bool any = held != 0 || d == Keyboard && InputBindings.WindowActive && kb.GetPressedKeys().Any(IsForPlaying) || d < Touch && InputBindings.ControllersActive && AnyButton(d);
            (s_pressed[d], s_touched[d]) = goesOn ? (held & ~s_held[d], any && !s_any[d]) : (0, false);
            (s_held[d], s_any[d]) = (held, any);
            if (s_touched[d] || s_pressed[d] != 0)
                Last = d is LeftKeys or RightKeys && !SharesKeyboard ? Last : d;
        }
        if (!Several || Ui.UiScreens.IsOpen)
            return;
        foreach (var s in s_seats)
            s.Played |= s.Device is >= 0 and < kDevices && (s_held[s.Device] & ~s.Waits) != 0;
        // a controller nobody has: its player comes in; or it is the one of a player who was given the keyboard (the screen was opened with it)
        // and never touched it since
        for (int d = 0; d < Touch && s_seats.Count < Most; d++)
            if (s_touched[d] && !s_seats.Exists(s => s.Device == d) && AnyButton(d))
            {
                if (s_seats.Find(s => s.Device == Keyboard && !s.Played) is { } waiting)
                {
                    (waiting.Device, waiting.Waits) = (d, GameBits(d));
                    Ui.QuickNote.Show(Ui.EngineTexts.PlayersTakes.Format(s_seats.IndexOf(waiting) + 1));
                    continue;
                }
                s_seats.Add(new Seat(d, Ui.PlayerColors.Free(s_seats)) { Waits = GameBits(d) });
                s_here++;
                Ui.QuickNote.Show(Ui.EngineTexts.PlayersJoined.Format(s_seats.Count));
            }
    }

    // What the keys that always do it in the menus say.
    private static int Always(KeyboardState kb)
    {
        if (!InputBindings.WindowActive)
            return 0;
        int Is(SnesButton b, params Keys[] keys) => Array.Exists(keys, kb.IsKeyDown) ? 1 << InputBindings.BitOf(b) : 0;
        return Is(SnesButton.A, Keys.Enter, Keys.Space) | Is(SnesButton.B, Keys.Escape, Keys.Back) | Is(SnesButton.L, Keys.Q) | Is(SnesButton.R, Keys.E)
            | Is(SnesButton.Up, Keys.Up) | Is(SnesButton.Down, Keys.Down) | Is(SnesButton.Left, Keys.Left) | Is(SnesButton.Right, Keys.Right);
    }

    private static bool IsForPlaying(Keys k) => k is not (>= Keys.F1 and <= Keys.F24 or Keys.PrintScreen or Keys.LeftWindows or Keys.RightWindows or Keys.LeftAlt or Keys.RightAlt
        or Keys.LeftControl or Keys.RightControl or Keys.CapsLock or Keys.NumLock or Keys.VolumeUp or Keys.VolumeDown or Keys.VolumeMute or Keys.None);

    // A button of a controller, whatever it is bound to (a stick that leans says nothing).
    private static bool AnyButton(int device)
    {
        if (device >= InputBindings.kPads)
        {
            if (InputBindings.IsGamepad(device - InputBindings.kPads))
                return false;
            var js = Joystick.GetState(device - InputBindings.kPads);
            return js.IsConnected && (js.Buttons.Any(b => b == ButtonState.Pressed) || js.Hats.Any(h => h.Up == ButtonState.Pressed || h.Down == ButtonState.Pressed
                || h.Left == ButtonState.Pressed || h.Right == ButtonState.Pressed));
        }
        var gp = InputBindings.PadState(device);
        if (!gp.IsConnected)
            return false;
        var (b, c) = (gp.Buttons, gp.DPad);
        return new[] { b.A, b.B, b.X, b.Y, b.Start, b.Back, b.LeftShoulder, b.RightShoulder, b.LeftStick, b.RightStick, c.Up, c.Down, c.Left, c.Right }.Contains(ButtonState.Pressed)
            || gp.Triggers.Left > 0.5f || gp.Triggers.Right > 0.5f;
    }

    /// <summary>That device is there (the keyboard and the screen always are, and the computer).</summary>
    public static bool IsThere(int device) => device >= Touch || device == Computer
        || (device < InputBindings.kPads ? InputBindings.PadState(device).IsConnected : Joystick.GetState(device - InputBindings.kPads).IsConnected);

    /// <summary>A player whose controller is not there any more; -1: none.</summary>
    public static int Missing => Several ? s_seats.FindIndex(s => !IsThere(s.Device)) : -1;

    // ---- For the game ----

    /// <summary>What a player of another device holds, by its number (the program sets it).</summary>
    public static Func<int, int> HeldFar;

    // (a device of the network turned its own around for a mirrored world)
    private static int GameBits(int device) => device >= Network ? (HeldFar?.Invoke(device - Network) ?? 0) & FourthItem.All : MirrorWorld.Buttons(device switch
    {
        Touch => TouchPad.Bits,
        Keyboard => InputBindings.WindowActive ? InputBindings.BitsOfKeys(PlayerKeys.State) : 0,
        LeftKeys or RightKeys => HalfKeys.Bits(right: device == RightKeys),
        _ => InputBindings.ControllersActive ? InputBindings.DeviceBits(device) : 0,
    }) & FourthItem.All;

    /// <summary>A screen is open over the game: what is held as it closes is not for the game.</summary>
    public static void ScreenOpen()
    {
        foreach (var s in s_seats)
            s.Waits = s.IsHere ? FourthItem.All : 0;
    }

    private static OtherPlayers s_last;

    /// <summary>What players 2 to 4 hold for a frame of the game; null: one player.</summary>
    public static OtherPlayers HeldByOthers()
    {
        SeatComputers();
        if (s_seats.Count == 0 && s_known.Count == 0)
            return null;
        // One left: told alone, the others where they were; at the next frame each has the place after them.
        bool left = s_known.Exists(s => !s_seats.Contains(s));
        if (!left)
            s_known = s_seats.ToList();
        ulong chosen = (SettingsStore.General.Controls.PlayersHurt ? LocalPlayers.Strikes : 0) | (SettingsStore.General.Display.PlayersOneScreen && Several && !Far ? LocalPlayers.OneScreen : 0);
        ulong Of(int i)
        {
            if (i >= s_known.Count || !s_seats.Contains(s_known[i]))
                return 0;
            var s = s_known[i];
            if (s.IsComputer)
                return ComputerPlayers.Of(s.Id) is not { } one ? 0 : LocalPlayers.Plays | LocalPlayers.Computer | (ulong)one.Slot << LocalPlayers.ComputerAt | chosen
                    | (s.Elsewhere ? LocalPlayers.Elsewhere : 0) | (Far ? LocalPlayers.WithFirst : 0) | (uint)(one.Held & FourthItem.All);
            int held = GameBits(s.Device);
            s.Waits &= held;
            return LocalPlayers.Plays | chosen | (s.Elsewhere ? LocalPlayers.Elsewhere : 0) | (Far && s.IsHere ? LocalPlayers.WithFirst : 0) | (uint)(held & ~s.Waits);
        }
        var now = new OtherPlayers(Of(1), Of(2), Of(3));
        if (left)
            s_known.RemoveAll(s => !s_seats.Contains(s));
        return s_last = now == s_last ? s_last : now;   // (the same one kept while nothing changes: a recording holds every frame's)
    }
}
