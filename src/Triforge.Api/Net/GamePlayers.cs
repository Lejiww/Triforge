using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>A player's color in a game played together: their Link's tunic and name on the others' screens.</summary>
public enum PlayerColor { Green, Blue, Red, Gold, Purple, Pink, Teal, White }

/// <summary>
/// One player of the game played together (<see cref="GamePlayers"/>): who, the color, where their Link is, their Link
/// as the others see him (<see cref="Link"/>).
/// </summary>
public sealed class Player
{
    internal Player(Peer peer) => Peer = peer;

    /// <summary>The session's peer behind the player (its ping, its differences from this game).</summary>
    public Peer Peer { get; }

    /// <summary>The player's number in the session (1: the host).</summary>
    public int Id => Peer.Id;

    /// <summary>The name the player chose.</summary>
    public string Name => Peer.Name;

    /// <summary>The player on this PC.</summary>
    public bool IsMe => GamePlayers.Instance.Session.Me == Peer;

    /// <summary>The player hosting the game.</summary>
    public bool IsHost => Peer.IsHost;

    /// <summary>
    /// An operator of the server (as Minecraft's): the player hosting, or a name in its server.json's Operators. Mods'
    /// server parts let operators run the game (start a race, choose what is shared); every player's PC knows it too.
    /// </summary>
    public bool IsOperator => IsHost && !Peer.IsDedicatedServer || ServerHub.IsOperator(Name);

    /// <summary>Their color: by their number (the host green as the game's Link, then blue, red, gold...).</summary>
    public PlayerColor Color => (PlayerColor)((Id - 1) % 8);

    /// <summary>Their round trip to this PC, milliseconds (-1 unknown; 0 for this PC's player).</summary>
    public int Ping => IsMe ? 0 : Peer.Ping;

    /// <summary>Their Link on this screen (null for this PC's player, and until their first state came).</summary>
    public RemoteActor Link => GamePlayers.Instance.Session.Remotes.FirstOrDefault(r => r.Peer == Peer && r.Key == GamePlayers.LinkKey);

    /// <summary>The place their Link is in (a room or an area), null when not known.</summary>
    public IPlace Place => IsMe ? Game.World.Here : Link?.Place;

    /// <summary>Their Link is in the place this PC's Link is in.</summary>
    public bool IsHere => IsMe || Link?.IsHere == true;

    /// <summary>The mods' own values on the player (kept while the session lasts).</summary>
    public PropertyBag Properties { get; } = new();

    /// <summary>The player's name and color, for logs.</summary>
    public override string ToString() => $"{Name} ({Color})";
}

/// <summary>
/// The players of the game played together (<c>Game.Players</c>), over the network's session
/// (<see cref="GameNet.Session"/>): who is there, their colors, and their Links on each other's screens.
/// <code>
/// Game.Net.Session.Host("Ann");                 // or Join(...)
/// Game.Players.ShowsLinks = true;               // this Link on the others' screens, theirs on this one
/// Game.Players.Joined.Subscribe(p => Game.Log.Write("Players", $"{p.Name} joined"));
/// </code>
/// A Link is seen where both play the same place; the picture is the one the game drew on his player's screen (any
/// Link sprite), in the player's color, his name over him.
/// </summary>
public sealed class GamePlayers
{
    /// <summary>The one GamePlayers (<c>Game</c> gives it).</summary>
    internal static readonly GamePlayers Instance = new();

    internal const string LinkKey = "players.link", LinkLook = "players.link";

    private readonly Dictionary<int, Player> _players = new();
    private readonly LinkPlayer[] _links = Enumerable.Range(0, Partners.Most).Select(i => new LinkPlayer(i)).ToArray();
    private NetSession _watched;

    private GamePlayers() { }

    /// <summary>
    /// The Links of the file being played, one for each who plays in it: on one computer with several controllers, or each on their own
    /// device on the same network. One player alone: that one, so a mod needs no other case.
    /// <code>
    /// var trap = new Box(1200, 640, 32, 32);
    /// foreach (var p in Game.Players.Links)
    ///     if (!p.IsDown &amp;&amp; p.HitBox.Overlaps(trap)) p.Do(link => link.Damage(8));
    /// </code>
    /// </summary>
    public IReadOnlyList<LinkPlayer> Links => new ArraySegment<LinkPlayer>(_links, 0, Partners.Count);

    internal LinkPlayer LinkOf(int index) => _links[index];

    /// <summary>
    /// Brings in a player the computer plays, with a Link of his own beside the first player's, and the buttons the mod says: a visitor, a rival, a friend who helps.
    /// He takes one of the four places; a person who comes later takes a free one. Everybody leaves at the title, and he with them; he is in the states
    /// saved meanwhile, and in the seconds the player can go back (<see cref="Computers"/> has those who are there then).
    /// </summary>
    /// <param name="color">his Link's color</param>
    /// <param name="name">what he is called where players have a name; empty: none</param>
    /// <returns>Null: four play already, or no game file is played.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public ComputerPlayer AddComputer(PlayerColor color, string name = "") =>
        Engine.Play.ComputerPlayers.Add(Math.Clamp((int)color, 0, (int)PlayerColor.White), name ?? "", ModLoader.OwnerOf(System.Reflection.Assembly.GetCallingAssembly())?.Id ?? "") is { } one ? new(one) : null;

    /// <summary>The players the computer plays (<see cref="AddComputer"/>), in the order they came: in the game, or about to come in.</summary>
    public IReadOnlyList<ComputerPlayer> Computers => Engine.Play.ComputerPlayers.All.Select(one => new ComputerPlayer(one)).ToArray();

    /// <summary>The one <c>Game.Link</c> is now: the one an event is about, and the one the game follows the rest of the time.</summary>
    public LinkPlayer Current => _links[Partners.Here];

    /// <summary>The one standing nearest to a place of the world, in pixels; those who lost their last heart are left out.</summary>
    public LinkPlayer Nearest(int x, int y) => Links.Where(p => !p.IsDown).DefaultIfEmpty(Current).MinBy(p => p.DistanceTo(x, y));

    /// <summary>
    /// Each player of this device has a view of their own now: a split screen. What a mod draws with <c>Game.Ui.Hud.Add</c> shows once, over the
    /// whole window; with <see cref="HudDrawings.AddFixed"/>, in each view.
    /// </summary>
    public bool HaveViews => Presentation.Ui.UiScreens.Views is { Length: > 1 };

    /// <summary>
    /// Whose own picture is being drawn: for a drawing at the window's size, called for each view of a split screen (<see cref="HudDrawings.AddFixed"/>,
    /// <see cref="HudDrawings.AddUnder"/>), to draw in one player's only. Where the picture is one player's alone, as with each on their own device: that one. Null: one picture for everybody
    /// (<see cref="InOnePicture"/>, <see cref="ShareOnePicture"/>, a map), and on a split screen outside of such a drawing. The pictures in the game's own pixels: <see cref="GraphicsRegistry.DrawFor"/>.
    /// <code>
    /// using Triforge.Presentation.Ui;
    ///
    /// Game.Ui.Hud.AddFixed(p =&gt;
    /// {
    ///     if (Game.Players.Viewer is { IsSpectator: true })   // who watches reads it, the others do not
    ///         p.Text("You are the tower now", 20 * p.S, p.Height - 40 * p.S, UiTheme.Text);
    /// });
    /// </code>
    /// </summary>
    public LinkPlayer Viewer => Partners.ViewOf is >= 0 and var player && player < Partners.Count ? _links[player] : null;

    /// <summary>
    /// On several devices each player goes where they like, in a game of their own until they meet again, and what a mod counts there is counted
    /// on that device alone. True: a rule of the game played keeps them together, whoever takes a door takes everybody along, as around one
    /// screen; so the whole team's figures are the same everywhere. Set it as the file starts, by what is the same on every device; it is false
    /// again once the game is back to the title.
    /// </summary>
    public bool StayTogether { get => Engine.Play.Worlds.KeepTogether; set => Engine.Play.Worlds.KeepTogether = value; }

    /// <summary>
    /// All players see one picture now, what the game's own camera shows, as near as with one player: no split screen, and no camera that
    /// stands back to have everybody in it (where they chose one picture for all, it goes there and back by itself, in less than half a
    /// second). For a scene a mod leads the camera in (<see cref="GameCamera.PanTo"/>, <see cref="GameCamera.Play"/>,
    /// <see cref="GameCamera.ZoomTo"/>) or puts it somewhere itself; the players go on playing unless the mod holds them. Set back to false,
    /// each has the view they had. It is false again at the title, and once the mods are unloaded.
    /// <code>
    /// Game.Players.ShareOnePicture = true;
    /// Game.Camera.PanTo(Game.Link.X, Game.Link.Y - 160);   // everybody sees it
    /// </code>
    /// </summary>
    public bool ShareOnePicture { get => ZeldaGame.Partners.SharesPicture; set => ZeldaGame.Partners.SharesPicture = value; }

    /// <summary>
    /// The players chose one picture for all of them (the options' Multiplayer page), and more than one is there: the picture has a corner for each one's hearts, magic
    /// and item, by their <see cref="LinkPlayer.Number"/>: 1 and 2 at the top left and right, 3 and 4 at the bottom left and right; the corner of one the computer plays
    /// stays empty, and a spectator's whose controls a mod has (<see cref="SpectatorControls"/>). What a mod draws in a corner asks this first. False: on a split screen, while
    /// <see cref="ShareOnePicture"/> shows one picture there too (its HUD is that of the one the game follows, at its usual places); with one player,
    /// whoever the computer plays beside them; and for players on other devices, each of whom has a picture of their own.
    /// <code>
    /// bool isTaken = Game.Players.InOnePicture &amp;&amp; Game.Players.Links.Any(p =&gt; p.Number == 3 &amp;&amp; !p.IsComputer);   // the bottom left
    /// </code>
    /// </summary>
    public bool InOnePicture => ZeldaGame.Partners.Together;

    /// <summary>
    /// The buttons of one who watches the others (<see cref="LinkPlayer.IsSpectator"/>) do what the game has for them: another one's view, a look around, a place
    /// shown to all; and a box says so. False: nothing of it, and no box, for a mod that gives them something else to do (a pointer to move, say). Their view stays with the one
    /// they watch, whose hearts and item it shows; in one picture for all (<see cref="InOnePicture"/>) their corner of it is empty, free for the mod. Their buttons come as ever through <see cref="EventHub.InputEvents.ReadOther"/> (the first player's through
    /// <see cref="EventHub.InputEvents.Read"/>). True again at the title, and once the mods are unloaded:
    /// say it as a file starts.
    /// <code>
    /// int x = 128, y = 112;                                     // a pointer in the picture, for the one who watches
    /// Game.Events.Game.FileStarted.Subscribe(_ =&gt; Game.Players.SpectatorControls = false);
    /// Game.Events.Input.ReadOther.Subscribe(input =&gt;
    /// {
    ///     if (!input.Player.IsSpectator)
    ///         return;
    ///     x += (input.Held &amp; Buttons.Right) != 0 ? 2 : (input.Held &amp; Buttons.Left) != 0 ? -2 : 0;
    ///     y += (input.Held &amp; Buttons.Down) != 0 ? 2 : (input.Held &amp; Buttons.Up) != 0 ? -2 : 0;
    ///     if ((input.Pressed &amp; Buttons.A) != 0)
    ///         Game.Sound.PlayEffect(SoundEffect.Chime);         // (here: what it does at x, y)
    /// });
    /// </code>
    /// </summary>
    public bool SpectatorControls { get => !ZeldaGame.Partners.SpectatorsLeftAlone; set => ZeldaGame.Partners.SpectatorsLeftAlone = !value; }

    /// <summary>
    /// The other players of this file who are somewhere else in the world, each playing on in a place of their own: another area, another
    /// dungeon, the other world. Those in the same place as <see cref="Current"/> are in <see cref="Links"/>, never here. For what is shown (a map, a
    /// card), never for what the game does: each device knows a little sooner or later where the others are.
    /// <code>
    /// int mapX = 40, mapY = 24;   // where your own map is on the screen
    /// foreach (var far in Game.Players.Elsewhere)
    ///     Game.Graphics.DrawScreen(far.Head, 0, mapX + far.MapX / 16 - 8, mapY + far.MapY / 16 - 8);
    /// </code>
    /// </summary>
    public IReadOnlyList<PlayerElsewhere> Elsewhere => Partners.Elsewhere.Select(f => new PlayerElsewhere(f)).ToArray();

    /// <summary>Whether this device's player can go to another one now (<see cref="GoTo"/>), or why not: what a button of a mod's says.</summary>
    /// <param name="number">the other player's number, from 1: <see cref="LinkPlayer.Number"/>, <see cref="PlayerElsewhere.Number"/></param>
    public PlayerReach CanGoTo(int number) => (PlayerReach)Presentation.Input.Party.CanGoTo(Presentation.Input.Party.Asking, number - 1);

    /// <summary>
    /// Takes this device's player to another one, wherever they are: he stands beside them, with his own hearts, magic and item in hand. He goes as soon as
    /// both stand free (no jump, no fight, no door, no scene); after five seconds the game says that it could not be. With several players on this
    /// device, the one who pressed a button last goes. For a button the player presses, on their own device only: nothing has to be done on the others'.
    /// </summary>
    /// <returns>False: nobody of that number plays, or nobody else does.</returns>
    public bool GoTo(int number) => Presentation.Input.Party.GoTo(Presentation.Input.Party.Asking, number - 1);

    /// <summary>The session the players are in (the network's own).</summary>
    public NetSession Session => GameNet.Instance.Session;

    /// <summary>The players, by their number (this PC's among them); empty outside a session.</summary>
    public IReadOnlyList<Player> All
    {
        get
        {
            Watch();
            return Session.Peers.Where(p => !p.IsDedicatedServer).Select(Of).ToList();
        }
    }

    /// <summary>This PC's player (null outside a session).</summary>
    public Player Me => Session.Me is { IsDedicatedServer: false } me ? Of(me) : null;

    /// <summary>
    /// This game is the server (as Minecraft's): playing alone, or hosting. Joined to another's game, the server is
    /// there (<see cref="IsRemote"/>). The mods' server parts run where it is (<see cref="Mod.LoadServer"/>).
    /// </summary>
    public bool IsServer => ServerHub.ThisIsServer;

    /// <summary>The server is another game's: joined to it.</summary>
    public bool IsRemote => !ServerHub.ThisIsServer;

    /// <summary>How many players are in the session.</summary>
    public int Count => Session.Peers.Count(p => !p.IsDedicatedServer);

    /// <summary>A player came into the session.</summary>
    public GameEvent<Player> Joined { get; } = new("Players.Joined");

    /// <summary>A player left the session (their Link goes from the screens).</summary>
    public GameEvent<Player> Left { get; } = new("Players.Left");

    private Player Of(Peer peer)
    {
        if (!_players.TryGetValue(peer.Id, out var p) || p.Peer != peer)
            _players[peer.Id] = p = new Player(peer);
        return p;
    }

    // the session's comings and goings as the players'
    private void Watch()
    {
        if (_watched == Session)
            return;
        _watched = Session;
        _watched.PeerJoined.Subscribe(peer =>
        {
            if (!peer.IsDedicatedServer)
                Joined.Raise(Of(peer));
        });
        _watched.PeerLeft.Subscribe(e =>
        {
            var p = Of(e.Peer);
            _players.Remove(e.Peer.Id);
            Left.Raise(p);
        });
        _watched.Disconnected.Subscribe(_ => _players.Clear());
    }

    // ---------------------------------------------------------------- the Links on each other's screens

    private bool _shows;

    /// <summary>
    /// This PC's Link is sent to the others (his place, the picture the game drew of him) and theirs drawn here
    /// where they play the same place, in their colors, their names over them.
    /// </summary>
    public bool ShowsLinks
    {
        get => _shows;
        set
        {
            if (value == _shows)
                return;
            _shows = value;
            Watch();
            if (value)
                LinkPictures.Start(Session);
            else
                LinkPictures.Stop(Session);
        }
    }
}

/// <summary>
/// The Links' pictures between the players: each picture the game drew of this PC's Link sent once (its own number),
/// then only its number with his place; the others' pictures kept by player and number, recolored to their color.
/// </summary>
internal static class LinkPictures
{
    /// <summary>A picture of a Link: its colors and, for each pixel, its color's place + 1 (0 see-through).</summary>
    internal sealed class LinkPose
    {
        public int Id { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int OffsetX { get; set; }
        public int OffsetY { get; set; }
        public uint[] Colors { get; set; }
        public string Pixels { get; set; }   // base64, a byte a pixel
    }

    /// <summary>A player asks for a picture they have not got.</summary>
    internal sealed class LinkPoseWanted { public int Id { get; set; } }

    private static readonly Dictionary<ulong, LinkPose> s_mine = new();               // by the picture's content
    private static readonly Dictionary<int, LinkPose> s_mineById = new();
    private static readonly Dictionary<(int peer, int id), ActorPicture> s_theirs = new();
    private static readonly HashSet<(int, int)> s_asked = new();
    private static readonly Dictionary<string, ModImage> s_names = new();
    private static bool s_registered;
    private static int s_lastPose;

    public static void Start(NetSession session)
    {
        if (!s_registered)
        {
            s_registered = true;
            session.Register<LinkPose>();
            session.Register<LinkPoseWanted>();
            session.On<LinkPose>((from, pose) => s_theirs[(from.Id, pose.Id)] = Decode(pose));
            session.On<LinkPoseWanted>((from, w) =>
            {
                if (s_mineById.TryGetValue(w.Id, out var pose))
                    session.Send(from, pose);
            });
            session.PeerLeft.Subscribe(e => Forget(e.Peer.Id));
            GameNet.Instance.AddLook(GamePlayers.LinkLook, new GhostLook());
        }
        session.Share(GamePlayers.LinkKey, State, GamePlayers.LinkLook);
    }

    public static void Stop(NetSession session) => session.Unshare(GamePlayers.LinkKey);

    private static void Forget(int peer)
    {
        foreach (var k in s_theirs.Keys.Where(k => k.peer == peer).ToList())
            s_theirs.Remove(k);
        foreach (var k in s_tintCache.Keys.Where(k => k.Item1 is (int p, int) && p == peer).ToList())
            s_tintCache.Remove(k);
        s_asked.RemoveWhere(k => k.Item1 == peer);
    }

    // This PC's Link now: his place, the number of his picture (sent first when new); null while he is not drawn.
    private static NetSession.SyncState State()
    {
        var link = PlayerCharacter.Instance;
        if (link.Picture() is not { } pic)
            return null;
        ulong hash = Hash(pic);
        if (!s_mine.TryGetValue(hash, out var pose))
        {
            pose = Encode(++s_lastPose, pic);
            if (pose == null)
                return null;
            s_mine[hash] = pose;
            s_mineById[pose.Id] = pose;
            GamePlayers.Instance.Session.Send(pose);   // (reliable: before the state that names it)
        }
        return new NetSession.SyncState
        {
            X = link.X, Y = link.Y, Z = 0, Facing = link.Facing, Frame = pose.Id,
        };
    }

    /// <summary>A picture's content as a number (the same picture, the same number).</summary>
    internal static ulong Hash(ActorPicture pic)
    {
        ulong hash = 1469598103934665603UL ^ (ulong)(pic.Image.Width * 31 + pic.Image.Height) ^ (ulong)(pic.OffsetX * 977 + pic.OffsetY);
        foreach (uint c in pic.Image.GetPixels())
            hash = (hash ^ c) * 1099511628211UL;
        return hash;
    }

    /// <summary>A picture as its colors and a color's place a pixel (null: more than 255 colors).</summary>
    internal static LinkPose Encode(int id, ActorPicture pic)
    {
        var px = pic.Image.GetPixels();
        var colors = new List<uint>();
        var index = new byte[px.Length];
        for (int i = 0; i < px.Length; i++)
        {
            uint c = px[i];
            if (c >> 24 < 128)
                continue;
            int k = colors.IndexOf(c);
            if (k < 0)
            {
                if (colors.Count == 255)
                    return null;
                colors.Add(c);
                k = colors.Count - 1;
            }
            index[i] = (byte)(k + 1);
        }
        return new LinkPose
        {
            Id = id, Width = pic.Image.Width, Height = pic.Image.Height, OffsetX = pic.OffsetX, OffsetY = pic.OffsetY,
            Colors = colors.ToArray(), Pixels = Convert.ToBase64String(index),
        };
    }

    /// <summary>The picture again (null when the data is not one).</summary>
    internal static ActorPicture Decode(LinkPose pose)
    {
        try
        {
            var index = Convert.FromBase64String(pose.Pixels ?? "");
            if (pose.Width <= 0 || pose.Height <= 0 || pose.Width > 128 || pose.Height > 128 || index.Length != pose.Width * pose.Height)
                return null;
            var px = new uint[index.Length];
            for (int i = 0; i < px.Length; i++)
                if (index[i] != 0 && index[i] - 1 < pose.Colors.Length)
                    px[i] = pose.Colors[index[i] - 1] | 0xff000000u;
            return new ActorPicture(new ModImage(pose.Width, pose.Height, px), pose.OffsetX, pose.OffsetY);
        }
        catch (FormatException) { return null; }
    }

    // ---------------------------------------------------------------- drawing the others' Links

    internal static uint Tint(uint c, PlayerColor color) => Presentation.Ui.PlayerColors.Tint(c, (int)color);

    private static readonly Dictionary<(object, PlayerColor), ModImage> s_tintCache = new();

    /// <summary>A Link's picture in a player's color (kept by <paramref name="key"/>: the same key, the same picture).</summary>
    internal static ModImage Tinted(ActorPicture pic, PlayerColor color, object key)
    {
        if (color == PlayerColor.Green)
            return pic.Image;
        if (!s_tintCache.TryGetValue((key, color), out var img))
        {
            if (s_tintCache.Count > 4096)
                s_tintCache.Clear();
            s_tintCache[(key, color)] = img = pic.Image.Recolor(c => c >> 24 < 128 ? c : Tint(c, color));
        }
        return img;
    }

    private sealed class GhostLook : ILook
    {
        public void Draw(Actor actor, int priority)
        {
            if (actor is not RemoteActor r)
                return;
            var key = (r.Peer.Id, r.Frame);
            if (!s_theirs.TryGetValue(key, out var pic) || pic == null)
            {
                if (s_asked.Add(key))
                    GamePlayers.Instance.Session.Send(r.Peer, new LinkPoseWanted { Id = r.Frame });
                return;
            }
            var player = GamePlayers.Instance.All.FirstOrDefault(p => p.Peer == r.Peer);
            var color = player?.Color ?? PlayerColor.Blue;
            var img = Tinted(pic, color, (r.Peer.Id, r.Frame));
            int x = r.X + pic.OffsetX, y = r.Y + pic.OffsetY;
            GraphicsRegistry.Instance.DrawWorld(img, 0, x, y, priority);
            if (player != null)
            {
                if (!s_names.TryGetValue(player.Name, out var name))
                    s_names[player.Name] = name = ModImage.Text(player.Name.ToUpperInvariant(), color == PlayerColor.Green ? 0xff40c040 : Presentation.Ui.PlayerColors.Of((int)color).PackedValue);
                GraphicsRegistry.Instance.DrawWorld(name, 0, x + pic.Image.Width / 2 - name.Width / 2, y - name.Height - 2, 3);
            }
        }
    }
}
