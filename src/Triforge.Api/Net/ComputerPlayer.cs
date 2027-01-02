using Triforge.Engine.Play;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// A player the computer plays (<see cref="GamePlayers.AddComputer"/>): a Link of his own among the others, who holds the buttons a mod says. He walks,
/// fights, falls and is hurt as any other; but the picture, the HUD and the menus stay those of the people who play, as if he were not there.
/// <code>
/// ComputerPlayer guest = null;
/// Game.Events.World.RoomEntered.Subscribe(_ =&gt; guest ??= Game.Players.AddComputer(PlayerColor.Purple, "Hortensia"));
/// Game.Events.Frame.Ended.Subscribe(_ =&gt;
/// {
///     if (guest?.Link is not { IsDown: false } him) return;
///     var you = Game.Players.Links[0];                      // he walks up to the first player, and strikes now and then
///     var held = Buttons.None;
///     if (you.X - him.X &gt; 24) held |= Buttons.Right;
///     if (him.X - you.X &gt; 24) held |= Buttons.Left;
///     if (you.Y - him.Y &gt; 24) held |= Buttons.Down;
///     if (him.Y - you.Y &gt; 24) held |= Buttons.Up;
///     if (Game.World.FrameCounter % 64 &lt; 2) held |= Buttons.B;
///     guest.Held = held;
/// });
/// </code>
/// What he holds goes the way the other players' buttons go: a replay has it, and every device of a game on the network gets it from the one that has
/// the game. There, and while a replay plays, what a mod says here changes nothing.
/// </summary>
public sealed class ComputerPlayer
{
    private readonly ComputerPlayers.One _was;

    internal ComputerPlayer(ComputerPlayers.One one) => _was = one;

    private ComputerPlayers.One Now => ComputerPlayers.Of(_was.Id);

    /// <summary>The color of his Link.</summary>
    public PlayerColor Color => (PlayerColor)_was.Color;

    /// <summary>The name he was given; empty: none.</summary>
    public string Name => _was.Name;

    /// <summary>His Link, once he is in the game: a frame after he was added, or as soon as the first player stands free. Null before, and once he has left.</summary>
    public LinkPlayer Link => Now is { } one && Partners.LinkOfComputer(one.Slot) is > 0 and var link ? GamePlayers.Instance.LinkOf(link) : null;

    /// <summary>His Link is in the game.</summary>
    public bool IsPlaying => Link != null;

    /// <summary>He has not left: he plays, or is about to come in. A state loaded from before he came (or the time turned back to it) says false; one in which he was, true again.</summary>
    public bool IsThere => Now != null;

    /// <summary>
    /// The buttons he holds, from the next frame on until something else is said. Start and Select do nothing (he opens no menu), nor does X without an item
    /// of his own on it. What the game has of him this frame: <see cref="LinkPlayer.Held"/>.
    /// </summary>
    public Buttons Held
    {
        get => (Buttons)(Now?.Held ?? 0);
        set
        {
            if (Now is { } one)
                one.Held = (int)value & (0xfff | FourthItem.Button);
        }
    }

    /// <summary>He leaves the game, with his Link.</summary>
    public void Leave() => ComputerPlayers.Remove(_was.Id);

    /// <summary>The same player, whenever he was asked for.</summary>
    public override bool Equals(object other) => other is ComputerPlayer p && p._was.Id == _was.Id;

    /// <summary>For a set or a dictionary.</summary>
    public override int GetHashCode() => _was.Id.GetHashCode();

    /// <summary>His name and color, for logs.</summary>
    public override string ToString() => $"{(Name.Length == 0 ? "Computer" : Name)} ({Color})";
}
