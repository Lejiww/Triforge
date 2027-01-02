using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// One of the Links of the file being played (<see cref="GamePlayers.Links"/>). Each has their own place, hearts, magic, item in hand and
/// color; the items found, the rupees, the bombs, the arrows and the keys belong to all of them.
/// </summary>
public sealed class LinkPlayer
{
    private readonly int _index;

    internal LinkPlayer(int index) => _index = index;
    internal int Index => _index;

    /// <summary>The player's number, from 1.</summary>
    public int Number => Player + 1;

    // (his place among all the players: some may be elsewhere)
    private int Player => IsPlaying ? Engine.Play.Worlds.PlayerOf(_index) : _index;

    /// <summary>They are in the game (a player may come and go at any time).</summary>
    public bool IsPlaying => _index < Partners.Count;

    /// <summary>The computer plays them (<see cref="GamePlayers.AddComputer"/>), not a person.</summary>
    public bool IsComputer => IsPlaying && Partners.IsComputer(_index);

    /// <summary>The color they chose: their tunic, and their corner of the picture. While they are in <see cref="Disguise"/>: that one.</summary>
    public PlayerColor Color => (PlayerColor)Presentation.Input.Party.ColorOf(Player);

    /// <summary>
    /// A color they wear for a while in place of their own, on their Link and wherever their color shows; null: their own. For a player alone too: a mod that
    /// walks his Link for somebody else dresses him so. It goes with their Link into the next place, a state has it, and it is over at the title.
    /// <code>
    /// Game.Players.Links[0].Disguise = PlayerColor.Gold;   // (null: himself again)
    /// </code>
    /// </summary>
    public PlayerColor? Disguise
    {
        get => IsPlaying && Partners.Disguise(_index) is >= 0 and var color ? (PlayerColor)color : null;
        set
        {
            if (IsPlaying && value is null or >= PlayerColor.Green and <= PlayerColor.White)
                Partners.Disguise(_index, value is { } color ? (int)color : -1);
        }
    }

    /// <summary>
    /// The name they go by, playing on several devices of the same network: the one they wrote, else their device's. One the computer
    /// plays: the name the mod gave him. Else empty when nobody is on another device: around one screen nobody gives a name, the players know each other by their <see cref="Color"/>. For what is shown, never for what the
    /// game does: a player may change it at any time.
    /// </summary>
    public string Name => IsPlaying ? Presentation.Input.Party.NameOf(Player) : "";

    /// <summary><c>Game.Link</c> is this one now.</summary>
    public bool IsCurrent => Partners.Here == _index;

    /// <summary>Their place along x in world pixels: the left of their 16 x 16 body.</summary>
    public int X => IsPlaying ? Partners.X(_index) : 0;

    /// <summary>Their place along y in world pixels: the top of their 16 x 16 body.</summary>
    public int Y => IsPlaying ? Partners.Y(_index) : 0;

    /// <summary>The room they are in: the place's, or in a big room of a mod's the part of it under their feet. Null: outdoors.</summary>
    public Room Room => WorldRegistry.Instance.IsIndoors ? WorldRegistry.Instance.Rooms[RoomNumber] : null;
    internal int RoomNumber => IsPlaying ? Partners.RoomOf(_index) : RoomStore.Here;

    /// <summary>
    /// Their head, 16 x 16, in their color: their mark on a map of the mod's own. The game's maps show every player by themselves.
    /// <code>
    /// int mapX = 40, mapY = 30;   // where the map is on the screen: a pixel for 16 of the world
    /// foreach (var player in Game.Players.Links)
    ///     Game.Graphics.DrawScreen(player.Head, 0, mapX + player.X / 16 - 8, mapY + player.Y / 16 - 8);
    /// </code>
    /// </summary>
    public ModImage Head => Modding.PartnerPictures.Head(Color);

    /// <summary>
    /// The buttons they hold, as the game has them this frame. To take a button before the game does: <see cref="EventHub.InputEvents.Read"/> and
    /// <see cref="EventHub.InputEvents.ReadOther"/>.
    /// </summary>
    public Buttons Held => !IsPlaying ? Buttons.None : _index == 0 ? Modding.ModHooks.TakenButtons : (Buttons)(Partners.Held(_index) & (0xfff | FourthItem.Button));

    /// <summary>What they play with. Alone on this computer: <see cref="PlayerDevice.Any"/>, the keyboard and every controller.</summary>
    public PlayerDevice Device => Presentation.Ui.PlayerButtons.DeviceOf(Player) switch
    {
        Presentation.Input.Party.Computer => PlayerDevice.Computer,
        Presentation.Input.Party.Touch => PlayerDevice.TouchScreen,
        Presentation.Input.Party.Keyboard => PlayerDevice.Keyboard,
        Presentation.Input.Party.LeftKeys => PlayerDevice.KeyboardLeftHalf,
        Presentation.Input.Party.RightKeys => PlayerDevice.KeyboardRightHalf,
        Presentation.Input.Party.Everything => PlayerDevice.Any,
        >= Presentation.Input.Party.Network => PlayerDevice.Elsewhere,
        _ => PlayerDevice.Controller,
    };

    /// <summary>
    /// What they press for a button of the game, by its name on their own <see cref="Device"/>: "Q", "RB", "Circle". Its picture, over the game:
    /// <see cref="DrawButton"/>. For one on another device, and for the computer's: its name here.
    /// </summary>
    /// <param name="button">one button</param>
    public string ButtonName(Buttons button) => Presentation.Ui.PlayerButtons.NameOf(Presentation.Ui.PlayerButtons.DeviceOf(Player), GameControls.Snes(button));

    /// <summary>
    /// Draws what they press for a button of the game as their own <see cref="Device"/> shows it: a key, or the button of their controller. Several ways at once: the cross.
    /// <code>
    /// Game.Ui.Hud.AddFixed(p =&gt;
    /// {
    ///     foreach (var player in Game.Players.Links)
    ///         if (player.IsSpectator &amp;&amp; !player.IsComputer)
    ///         {
    ///             float y = p.Height - 30 * p.S * player.Number, x = 20 * p.S;
    ///             x += player.DrawButton(p, Buttons.A, x, y) + 6 * p.S;
    ///             p.Text("Put it here", x, y - 10 * p.S, UiTheme.Text);
    ///         }
    /// });
    /// </code>
    /// </summary>
    /// <param name="painter">of a HUD drawing or a screen</param>
    /// <param name="button">one button; or several of the four ways</param>
    /// <param name="x">its left</param>
    /// <param name="middleY">its middle, from top to bottom</param>
    /// <param name="draws">false: only how wide it is</param>
    /// <returns>its width</returns>
    public float DrawButton(Presentation.Ui.UiPainter painter, Buttons button, float x, float middleY, bool draws = true)
    {
        const Buttons ways = Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right;
        return (button & ways) == button && System.Numerics.BitOperations.PopCount((uint)button) > 1 ? painter.PadButton("Cross", x, middleY, draws)
            : Presentation.Ui.PlayerButtons.Draw(painter, Presentation.Ui.PlayerButtons.DeviceOf(Player), GameControls.Snes(button), x, middleY, draws);
    }

    /// <summary>The way they face.</summary>
    public Facing Facing => (Facing)(Value(0x2F) >> 1 & 3);

    /// <summary>The floor they are on in rooms with two levels: 0 the upper, 1 the lower.</summary>
    public int Floor => Value(0xEE);

    /// <summary>Their body, 16 x 16 at their feet.</summary>
    public Box HitBox => new(X, Y + 8, 16, 16);

    /// <summary>Their health in eighths of a heart (8: one heart), up to <see cref="PlayerCharacter.MaxHealth"/>, the same for all.</summary>
    public int Health => IsPlaying ? Partners.Health(_index) : 0;

    /// <summary>Their magic (a full meter: 128, or <c>Game.Link.Limits.MaxMagic</c>).</summary>
    public int Magic => IsPlaying ? Partners.Magic(_index) : 0;

    /// <summary>
    /// They lost their last heart: they lie there five seconds, then come back beside another one (<see cref="EventHub.PlayerEvents.GettingUp"/>),
    /// or they are out and watch (<see cref="IsSpectator"/>). The game is over when nobody stands any more.
    /// </summary>
    public bool IsDown => IsPlaying && Partners.IsDown(_index);

    /// <summary>
    /// They fell in a hole alone, and a mod keeps them out of it for a while (<see cref="EventHub.PlayerEvents.FallingBelow"/>): nothing of them is seen or touched until
    /// they stand beside the others again. <see cref="IsDown"/> is true as well; <see cref="X"/> and <see cref="Y"/> are the place where they fell.
    /// </summary>
    public bool FellBelow => IsPlaying && Partners.IsBelow(_index);

    /// <summary>
    /// One who <see cref="FellBelow"/> falls on after all, at the next frame, into the room below, and everybody with them, as it is without a mod. To end the
    /// waiting without that: <see cref="GetUp"/>.
    /// </summary>
    /// <returns>False: they did not fall, or the game does something else just now (a door, a menu): ask again.</returns>
    public bool FallOn() => IsPlaying && Partners.FallOn(_index);

    /// <summary>
    /// They are out until the end of the game, and watch the others: no Link of theirs in the world, nothing they can touch. Their view goes with
    /// one of those who stand (<see cref="Watched"/>; L and R: another one) or where they look with the cross, and they can show a place to all (Y).
    /// <see cref="X"/> and <see cref="Y"/> are then the place they see. <see cref="IsDown"/> is true as well.
    /// </summary>
    public bool IsSpectator => IsPlaying && Partners.IsSpectator(_index);

    /// <summary>The one a spectator's view goes with; null when they do not watch anybody: they play, or they look around by themselves.</summary>
    public LinkPlayer Watched => IsSpectator && !Partners.LooksAround(_index) ? GamePlayers.Instance.LinkOf(Partners.Watched(_index)) : null;

    /// <summary>
    /// How far their own picture stands back: 1 as near as ever, down to 0.5, twice as much of the world each way. It goes there by itself, in about half a second, and no
    /// farther than the place they are in shows (as <see cref="GameCamera.FarthestZoom"/> says for the game's camera); a spectator sees the whole room then, not only the part of it the one
    /// they watch can walk in. For a split screen, for one who plays alone on their device, and for a spectator among players of the computer's. In a picture for everybody (<see cref="GamePlayers.InOnePicture"/>,
    /// <see cref="GamePlayers.ShareOnePicture"/>, a map) it does nothing, and counts again after it. A mod's <see cref="GameCamera.ZoomTo"/> is for all of them: the farther one of the two shows.
    /// <para>What shows is drawn and awake, as in a wide picture: so set it by what happens in the game, the same in a replay, never by the window or the clock. A
    /// state has it; 1 again at the title, and for one who comes in. A view that stands back is larger to draw, and costs time; those at 1 are
    /// drawn as ever, dot for dot.</para>
    /// <code>
    /// Game.Events.Frame.Ended.Subscribe(_ =&gt;
    /// {
    ///     foreach (var player in Game.Players.Links)
    ///         player.ViewZoom = player.IsSpectator ? 0.5f : 1;   // who watches sees the whole floor
    /// });
    /// </code>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">it is no number, or not above 0</exception>
    public float ViewZoom
    {
        get => IsPlaying ? (float)Partners.ViewZoom(_index) : 1;
        set
        {
            if (!(value > 0) || !float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (IsPlaying)
                Partners.ViewZoom(_index, value);
        }
    }

    /// <summary>
    /// They are out from now on, whatever hearts they have left: a spectator until the end of the game, or until <see cref="GetUp"/>. Nothing happens
    /// when nobody else stands.
    /// </summary>
    public void Watch() => Partners.Watch(_index);

    /// <summary>They stand again at once, spectator or not, or back from a fall (<see cref="FellBelow"/>), beside the nearest of the others. Nothing happens to one who stands already.</summary>
    /// <param name="health">with so much health, in eighths of a heart</param>
    public void GetUp(int health = 24) => Partners.GetUp(_index, Math.Max(health, 1));

    /// <summary>How far they are from a place of the world, in pixels, from the middle of their body.</summary>
    public double DistanceTo(int x, int y) => Math.Sqrt(Math.Pow(X + 8 - x, 2) + Math.Pow(Y + 16 - y, 2));

    /// <summary>
    /// Does something to this one: <c>Game.Link</c> is them until <paramref name="what"/> is over, with everything it can do (heal, hurt, push,
    /// move, what they hold...). Not for what takes everybody elsewhere: another room, a scene.
    /// <code>
    /// Game.Players.Nearest(1200, 640).Do(link => link.Heal(8));
    /// </code>
    /// </summary>
    public void Do(Action<PlayerCharacter> what)
    {
        if (!IsPlaying)
            return;
        int home = Partners.Turn(_index);
        try { what(PlayerCharacter.Instance); }
        finally { Partners.Turn(home); }
    }

    /// <summary>
    /// Their Link as the game drew him this frame (his body, his sword and shield), in their color, its top left from their place (<see cref="X"/>, <see cref="Y"/>):
    /// to show him elsewhere. What <see cref="PlayerCharacter.Picture"/> is for the Link the game follows, for each of them, whoever's turn it is; and
    /// where a mod draws Link itself (<see cref="PlayerCharacter.IsHidden"/>), the picture he would have had. Null while he is not drawn (out of sight, on the way
    /// through a door), and on the first call.
    /// <code>
    /// Game.Events.Frame.Ended.Subscribe(_ =&gt;      // everybody once more, a little higher: on a balcony, say
    /// {
    ///     foreach (var p in Game.Players.Links)
    ///         if (p.Picture() is { } picture)
    ///             Game.Graphics.DrawWorld(picture.Image, 0, p.X + picture.OffsetX, p.Y + picture.OffsetY - 64, 3);
    /// });
    /// </code>
    /// </summary>
    public ActorPicture Picture() => IsPlaying ? Modding.PartnerPictures.Of(_index) : null;

    /// <summary>The player's number and color, for logs.</summary>
    public override string ToString() => $"Player {Number} ({Color})";

    private int Value(int address) => IsPlaying ? Partners.Of(_index, address) : 0;
}
