using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Every event a mod can listen to, grouped by subject:
/// <code>
/// Game.Events.Player.Damaged.Subscribe(e => Game.Log.Write("Example", "Link was hurt"));
/// Game.Events.World.AreaEntered.Subscribe(e => Game.Log.Write("Example", "Link came into " + e.Area.Id));
/// </code>
/// Except <see cref="InputEvents.Read"/> (before the frame, so the buttons can be changed), events are raised once the
/// game frame is over, in this order: game, time and weather, world, Link, sprites, text, then <see cref="FrameEvents.Ended"/>. Handlers can
/// then change the game freely (spawn sprites, heal Link...) without disturbing the frame that just ran.
/// </summary>
public sealed partial class EventHub
{
    /// <summary>The one EventHub (<c>Game</c> gives it).</summary>
    internal static readonly EventHub Instance = new();

    private EventHub() { }


    /// <summary>Game frames (60 per second at normal speed).</summary>
    public FrameEvents Frame { get; } = new();
    /// <summary>Game frames (60 per second at normal speed).</summary>
    public sealed class FrameEvents
    {
        internal FrameEvents() { }

        /// <summary>Before a game frame runs, after <see cref="InputEvents.Read"/>.</summary>
        public GameEvent<FrameArgs> Starting { get; } = new("Frame.Starting");
        /// <summary>After a game frame and all its other events. Draw mod pictures from here or from a sprite.</summary>
        public GameEvent<FrameArgs> Ended { get; } = new("Frame.Ended");
    }

    /// <summary>The controller.</summary>
    public InputEvents Input { get; } = new();

    /// <summary>The controller.</summary>
    public sealed class InputEvents
    {
        internal InputEvents() { }

        /// <summary>
        /// Buttons held for the coming frame; a handler may change <see cref="InputArgs.Held"/>. The first player's: with several Links in the
        /// game, <see cref="ReadOther"/> has the others'.
        /// </summary>
        public GameEvent<InputArgs> Read { get; } = new("Input.Read");

        /// <summary>
        /// The same for each of the other players, one after the other, when several Links are in the game (<see cref="GamePlayers.Links"/>):
        /// <see cref="InputArgs.Player"/> says whose buttons they are. A button of the mod's own that every player has takes both events.
        /// <code>
        /// void Read(InputArgs input)
        /// {
        ///     if ((input.Pressed &amp; Buttons.L) != 0)
        ///         input.Player.Do(link => link.Heal(8));
        /// }
        /// Game.Events.Input.Read.Subscribe(Read);
        /// Game.Events.Input.ReadOther.Subscribe(Read);
        /// </code>
        /// </summary>
        public GameEvent<InputArgs> ReadOther { get; } = new("Input.ReadOther");

        /// <summary>
        /// The player's buttons of the coming frame, before a replay or a bug report keeps them: what a handler puts in <see cref="PlayerInputArgs.Held"/> counts as
        /// pressed by the player. For a mod that plays by itself (an AI, a demo). Not raised while a replay plays: it has the buttons already.
        /// In <see cref="Read"/>, a mod changes the buttons again each time a replay is played.
        /// </summary>
        public GameEvent<PlayerInputArgs> Player { get; } = new("Input.Player");
    }

    /// <summary>The game as a whole.</summary>
    public GameEvents Game { get; } = new();

    /// <summary>The game as a whole.</summary>
    public sealed class GameEvents
    {
        internal GameEvents() { }

        /// <summary>The main module changed (title, file select, overworld, dungeon, game over...).</summary>
        public GameEvent<ModuleChangedArgs> ModuleChanged { get; } = new("Game.ModuleChanged");
        /// <summary>A game file starts being played (new game or a file picked on the file select screen).</summary>
        public GameEvent<FrameArgs> FileStarted { get; } = new("Game.FileStarted");
        /// <summary>The game was reset (back to the title).</summary>
        public GameEvent<FrameArgs> Reset { get; } = new("Game.Reset");
        /// <summary>A save state was loaded: the whole game jumped to another moment (raised with the next frame's events).</summary>
        public GameEvent<FrameArgs> StateLoaded { get; } = new("Game.StateLoaded");
        /// <summary>
        /// The game is writing the game file played to its save (a save point, death, Save and Quit...): put what the
        /// mod keeps for that file into its ModFileData now (the hour, counters...) - it is written right after.
        /// </summary>
        public GameEvent<FrameArgs> Saving { get; } = new("Game.Saving");
    }

    /// <summary>Where Link is.</summary>
    public WorldEvents World { get; } = new();

    /// <summary>Where Link is.</summary>
    public sealed class WorldEvents
    {
        internal WorldEvents() { }

        /// <summary>Link entered an overworld area (also when coming out of a building or dungeon).</summary>
        public GameEvent<AreaArgs> AreaEntered { get; } = new("World.AreaEntered");
        /// <summary>Link entered a room of a building or dungeon.</summary>
        public GameEvent<RoomArgs> RoomEntered { get; } = new("World.RoomEntered");
        /// <summary>
        /// The room Link is in is another one: raised with <see cref="RoomEntered"/>, and when he walks from a part to another of rooms
        /// joined into one (<see cref="RoomRegistry.SetBigRoom"/>), which are one room to enter.
        /// </summary>
        public GameEvent<RoomArgs> RoomChanged { get; } = new("World.RoomChanged");
        /// <summary>
        /// The room Link entered is ready to play (the way through a door or an entrance over): the time to put sprites
        /// in it (one put during RoomEntered on a door's way is cleared with the old room's).
        /// </summary>
        public GameEvent<RoomArgs> RoomReady { get; } = new("World.RoomReady");
        /// <summary>
        /// Link opens a pot, or lifts a block, of a room: the handler may choose what comes out (<see cref="PotOpeningArgs"/>). Every pot is told,
        /// those the game hides nothing in too, each time it is opened.
        /// </summary>
        public GameEvent<PotOpeningArgs> PotOpening { get; } = new("World.PotOpening");
        /// <summary>A wave of a fight starts (<see cref="WaveSet"/>), any mod's.</summary>
        public GameEvent<WaveArgs> WaveStarted { get; } = new("World.WaveStarted");
        /// <summary>A wave of a fight is beaten.</summary>
        public GameEvent<WaveArgs> WaveCleared { get; } = new("World.WaveCleared");
        /// <summary>The last wave of a fight is beaten.</summary>
        public GameEvent<WaveArgs> WavesCleared { get; } = new("World.WavesCleared");
        /// <summary>A fight that was scored is over (<see cref="Scoring"/>), any mod's: its results.</summary>
        public GameEvent<ScoreArgs> FightScored { get; } = new("World.FightScored");
        /// <summary>A room with room types starts (<see cref="RoomPlay"/>), any mod's.</summary>
        public GameEvent<RoomPlayArgs> RoomStarted { get; } = new("World.RoomStarted");
        /// <summary>A room with room types is won.</summary>
        public GameEvent<RoomPlayArgs> RoomWon { get; } = new("World.RoomWon");
        /// <summary>A room with room types is lost.</summary>
        public GameEvent<RoomPlayArgs> RoomLost { get; } = new("World.RoomLost");
        /// <summary>
        /// Raised at once when Link is about to go in through an overworld door: set
        /// <see cref="EntranceArgs.Message"/> (a game or mod text) to keep the door shut and show that text, once,
        /// as the game does when Link may not take someone in; or <see cref="EntranceArgs.WarpTo(ModWorld, int, string)"/>
        /// elsewhere.
        /// </summary>
        public GameEvent<EntranceArgs> EntranceEntering { get; } = new("World.EntranceEntering");
        /// <summary>
        /// Raised at once when the player presses X for the map outdoors, before the game's map (or a mod
        /// world's own map screen) opens: set <see cref="MapOpeningArgs.Cancel"/> to keep it from opening and show
        /// something else instead (a mod's screen, another map...).
        /// </summary>
        public GameEvent<MapOpeningArgs> MapOpening { get; } = new("World.MapOpening");
        /// <summary>
        /// Raised at once when a whirlpool is about to swallow Link: set <see cref="WhirlpoolArgs.Cancel"/> to keep it
        /// from taking him (it asks again once he has left it and come back); <see cref="GameMap.TakeWhirlpool"/> then
        /// takes him where the mod wants.
        /// </summary>
        public GameEvent<WhirlpoolArgs> WhirlpoolEntering { get; } = new("World.WhirlpoolEntering");
        /// <summary>
        /// Raised at once when Link reads a sign outdoors, before its text shows: set <see cref="SignArgs.Message"/> to
        /// have another read (an area has one message for all its signs; a large one tells which quarter Link is in).
        /// </summary>
        public GameEvent<SignArgs> SignReading { get; } = new("World.SignReading");
        /// <summary>
        /// Raised at once when something of the ground is broken: Link cuts grass or a bush, lifts a bush or a rock, breaks or
        /// lifts a pot, or a mod's attack breaks them (<see cref="WorldRegistry.Break(int, int, int?, bool)"/>). To gather
        /// something there, for instance.
        /// </summary>
        public GameEvent<TerrainArgs> TerrainBroken { get; } = new("World.TerrainBroken");
        /// <summary>Raised at once when Link's shovel turns the earth over (a stone or a floor: nothing): where.</summary>
        public GameEvent<DigArgs> GroundDug { get; } = new("World.GroundDug");
        /// <summary>Raised at once when a peg is driven in, by Link's hammer or by a <see cref="Tool"/>: where.</summary>
        public GameEvent<PegArgs> PegPounded { get; } = new("World.PegPounded");
        /// <summary>Raised at once when one of a room's torches is lit or goes out, whoever did it or by itself.</summary>
        public GameEvent<TorchArgs> TorchChanged { get; } = new("World.TorchChanged");
        /// <summary>Raised before a <see cref="Tool"/> is used by a mod: change what it does, or cancel it. Not for the items in Link's hand.</summary>
        public GameEvent<ToolUsingArgs> ToolUsing { get; } = new("World.ToolUsing");
        /// <summary>Raised at once for each thing a <see cref="Tool"/> did something to.</summary>
        public GameEvent<ToolDidArgs> ToolDid { get; } = new("World.ToolDid");
        /// <summary>
        /// A blow struck something: Link's sword and items, a mod's tool or weapon, a companion. Raised once a blow for each 16 x 16 tile of the ground, each sprite and each
        /// <see cref="Spot"/> it touches, whether it did anything to it or not (<see cref="SpriteEvents.Damaged"/>, <see cref="TerrainBroken"/> tell that).
        /// </summary>
        public GameEvent<StruckArgs> Struck { get; } = new("World.Struck");
        /// <summary>Link starts to push a block.</summary>
        public GameEvent<BlockArgs> BlockPushed { get; } = new("World.BlockPushed");
        /// <summary>A block Link pushed has come to rest, or falls into a hole.</summary>
        public GameEvent<BlockArgs> BlockRested { get; } = new("World.BlockRested");
        /// <summary>Link stepped off a tile of the ground and onto another.</summary>
        public GameEvent<SteppedArgs> Stepped { get; } = new("World.Stepped");
        /// <summary>One of the spots that share a name went on or off (<see cref="SpotGroup"/>).</summary>
        public GameEvent<GroupArgs> GroupChanged { get; } = new("World.GroupChanged");
        /// <summary>A puzzle (<see cref="PuzzleRegistry"/>) is solved.</summary>
        public GameEvent<PuzzleArgs> PuzzleSolved { get; } = new("World.PuzzleSolved");
        /// <summary>A puzzle that was solved no longer is.</summary>
        public GameEvent<PuzzleArgs> PuzzleUndone { get; } = new("World.PuzzleUndone");
        /// <summary>Link pushes against a lock of a room: a mod may keep it shut.</summary>
        public GameEvent<UnlockingArgs> Unlocking { get; } = new("World.Unlocking");
        /// <summary>Something was asked to start: it did, or why not (<see cref="SpotRegistry.Trace"/>).</summary>
        public GameEvent<TraceEntry> Traced { get; } = new("World.Traced");

        /// <summary>
        /// Link has left a room for the overworld, the area loaded but not yet shown (before the game turns him into
        /// a bunny in the dark world without the Moon Pearl): the area he comes out in.
        /// </summary>
        public GameEvent<AreaArgs> CameOutdoors { get; } = new("World.CameOutdoors");

        /// <summary>A room has just been drawn, before the game works out where Link can walk from its tiles (<see cref="Room.SetDrawnTile"/>).</summary>
        public GameEvent<RoomArgs> RoomDrawn { get; } = new("World.RoomDrawn");

        /// <summary>Link entered an overworld door (its place in the game's door table).</summary>
        public GameEvent<DoorArgs> DoorTaken { get; } = new("World.DoorTaken");

        /// <summary>A starting point is loaded (a death, a save and quit, the spawn menu): which one.</summary>
        public GameEvent<StartingPointArgs> StartingPointLoading { get; } = new("World.StartingPointLoading");

        /// <summary>A chest was opened (a room's, the chest game's): which one and the item it gave (the item's own
        /// way: <see cref="PlayerEvents.ItemGiving"/>, at once, may change it).</summary>
        public GameEvent<ChestArgs> ChestOpened { get; } = new("World.ChestOpened");

        /// <summary>Link came into a dungeon (its first room shown).</summary>
        public GameEvent<DungeonArgs> DungeonEntered { get; } = new("World.DungeonEntered");

        /// <summary>Link left a dungeon (out of its door, warped, a game over, Save and Quit).</summary>
        public GameEvent<DungeonArgs> DungeonLeft { get; } = new("World.DungeonLeft");
    }

    /// <summary>The hero.</summary>
    public PlayerEvents Player { get; } = new();

    /// <summary>The hero.</summary>
    public sealed class PlayerEvents
    {
        internal PlayerEvents() { }

        /// <summary>Link lost health.</summary>
        public GameEvent<HealthArgs> Damaged { get; } = new("Player.Damaged");
        /// <summary>
        /// Raised at once (during the frame) when Link is about to be hurt: change <see cref="DamageArgs.Amount"/>
        /// or set <see cref="DamageArgs.Cancel"/>.
        /// </summary>
        public GameEvent<DamageArgs> Damaging { get; } = new("Player.Damaging");
        /// <summary>Link got health back.</summary>
        public GameEvent<HealthArgs> Healed { get; } = new("Player.Healed");
        /// <summary>
        /// Raised when Link's health is about to change, up or down, whoever changes it: a hit, a fall, a heart picked up, a potion, a fairy,
        /// a new container, or a mod, by any way it has. Change <see cref="HealthChangingArgs.Change"/>, or set
        /// <see cref="HealthChangingArgs.Cancel"/>: it does not happen. Hearts are told as they are given, once, not one by one as the game fills
        /// them. A hit and a fall come after <see cref="Damaging"/> and <see cref="FallHurting"/>, which say what hurts. Not raised as he falls for
        /// good, comes back from it, nor as a game file or a state is loaded.
        /// <code>
        /// Game.Events.Player.HealthChanging.Subscribe(e =>      // what is lost is lost, whatever heals him
        /// {
        ///     if (e.IsHealing) e.Change = e.NewHearts;          // (a new container still brings its own heart, full)
        /// });
        /// </code>
        /// </summary>
        public GameEvent<HealthChangingArgs> HealthChanging { get; } = new("Player.HealthChanging");
        /// <summary>Link fell: the game over sequence starts.</summary>
        public GameEvent<FrameArgs> Died { get; } = new("Player.Died");
        /// <summary>Link received an item (chest, gift, pick-up shown over his head).</summary>
        public GameEvent<ItemArgs> ItemReceived { get; } = new("Player.ItemReceived");
        /// <summary>
        /// Raised at once (during the frame) when the game is about to give Link an item (a chest, a person, a heart
        /// piece, a boss's heart, a prize...): <see cref="ItemGivingArgs.Source"/> tells where from, and
        /// <see cref="ItemGivingArgs.Item"/> may be changed to give another one (shown over his head, with its text).
        /// </summary>
        public GameEvent<ItemGivingArgs> ItemGiving { get; } = new("Player.ItemGiving");
        /// <summary>
        /// Raised at once when a sprite pushes Link back (its touch, a bumper...): change the push
        /// (<see cref="PushBackArgs.VelocityX"/>, Y, Z; 0 none) before he flies.
        /// </summary>
        public GameEvent<PushBackArgs> PushedBack { get; } = new("Player.PushedBack");
        /// <summary>
        /// Raised at once when a sprite checks what Link's shield stops (the game: fireballs from the
        /// fire shield (2), magic beams with the mirror shield (3)): set <see cref="ShieldArgs.Blocks"/> to the level
        /// it stops as (the shield's look and the shops do not change).
        /// </summary>
        public GameEvent<ShieldArgs> ShieldChecking { get; } = new("Player.ShieldChecking");
        /// <summary>
        /// While Link wore a lesser piece by choice (Game.Link.Wear), the game changed it: a better one
        /// given (he wears it), the sword left with the smiths, or the piece worn lost (<see cref="GearArgs.Lost"/>:
        /// a like like ate it; he wears his best again).
        /// </summary>
        public GameEvent<GearArgs> GearChanged { get; } = new("Player.GearChanged");
        /// <summary>The rupee count changed.</summary>
        public GameEvent<ValueChangedArgs> RupeesChanged { get; } = new("Player.RupeesChanged");
        /// <summary>The magic meter changed.</summary>
        public GameEvent<ValueChangedArgs> MagicChanged { get; } = new("Player.MagicChanged");
        /// <summary>
        /// Raised before the frame when the player presses Y to use the item on Y, or X, L, R for the ones put there in the item
        /// menu, Link free to use it (playing, not already using one): set <see cref="ItemUsingArgs.Cancel"/> and the game does not
        /// see that button this frame.
        /// </summary>
        public GameEvent<ItemUsingArgs> ItemUsing { get; } = new("Player.ItemUsing");
        /// <summary>
        /// Raised at once when Link takes hold of a bush, a rock, a pot or a sign: <see cref="LiftingArgs.CanLift"/> says whether he gets it up. So a
        /// mod can let him lift one heavy rock without the gloves, or nail one pot down, whatever he wears.
        /// </summary>
        public GameEvent<LiftingArgs> Lifting { get; } = new("Player.Lifting");
        /// <summary>Raised at once when Link uses, on Y, a bottle holding something a mod put in it (<see cref="Bottle.Hold"/>).</summary>
        public GameEvent<BottleUsingArgs> BottleUsing { get; } = new("Player.BottleUsing");
        /// <summary>
        /// Raised at once as Link comes back from a pit he fell in, about to lose a heart (<see cref="Damaging"/> is
        /// not raised for it): change <see cref="FallArgs.Amount"/>.
        /// </summary>
        public GameEvent<FallArgs> FallHurting { get; } = new("Player.FallHurting");
        /// <summary>
        /// Raised at once as the fairy of a bottle is about to bring Link, dead, back to life: with
        /// <see cref="RevivingArgs.Cancel"/> she stays in it, and the next bottle's fairy is asked, if any.
        /// </summary>
        public GameEvent<RevivingArgs> Reviving { get; } = new("Player.Reviving");
        /// <summary>
        /// With several players in one file: raised at once as one of them is about to stand among the others, five seconds after their last
        /// heart, or sooner when all go to another place; and as somebody comes into the game. With
        /// <see cref="GettingUpArgs.StaysOut"/> they do not: they watch the others until the end of the game
        /// (<see cref="LinkPlayer.IsSpectator"/>). Never raised for a player alone, nor when nobody stands any more: that is the game's own end.
        /// <code>
        /// Game.Events.Player.GettingUp.Subscribe(e => { if (!e.IsNew) e.StaysOut = true; });   // who falls is out
        /// </code>
        /// </summary>
        public GameEvent<GettingUpArgs> GettingUp { get; } = new("Player.GettingUp");
        /// <summary>
        /// With several players in one file: raised at once as one of them falls into a hole with a room below while another one stands, once the picture of their
        /// fall is over. The game takes everybody along; with <see cref="FallingBelowArgs.StaysHere"/> they alone are gone for a while, and the others play on.
        /// Never raised for a player alone, nor for the last one who stands: they fall, and everybody with them. A hole with nothing below is
        /// <see cref="FallHurting"/>'s.
        /// <code>
        /// Game.Events.Player.FallingBelow.Subscribe(e =&gt;      // gone for three seconds, and a heart poorer
        ///     (e.StaysHere, e.Frames, e.Health) = (true, 180, e.Health - 8));
        /// </code>
        /// </summary>
        public GameEvent<FallingBelowArgs> FallingBelow { get; } = new("Player.FallingBelow");
        /// <summary>Raised at once when Link's shield stops a projectile (an arrow, a fireball, a beam...): it.</summary>
        public GameEvent<SpriteArgs> ShieldStopped { get; } = new("Player.ShieldStopped");
        /// <summary>Raised at once when Link running (the Pegasus Boots) runs into something and is thrown back.</summary>
        public GameEvent<FrameArgs> Bonked { get; } = new("Player.Bonked");
        /// <summary>Link turned into a bunny (the Dark World without the Moon Pearl) or back.</summary>
        public GameEvent<BunnyArgs> BunnyChanged { get; } = new("Player.BunnyChanged");
    }

    /// <summary>Enemies, people and objects (the game's sprites and the mods' ones).</summary>
    public SpriteEvents Sprites { get; } = new();

    /// <summary>Enemies, people and objects (the game's sprites and the mods' ones).</summary>
    public sealed class SpriteEvents
    {
        internal SpriteEvents() { }

        /// <summary>A sprite appeared.</summary>
        public GameEvent<SpriteArgs> Spawned { get; } = new("Sprites.Spawned");
        /// <summary>A sprite lost health (<see cref="SpriteArgs.Amount"/>: how much).</summary>
        public GameEvent<SpriteArgs> Damaged { get; } = new("Sprites.Damaged");
        /// <summary>
        /// Raised at once (during the frame) when a sprite is about to lose health: change
        /// <see cref="DamageArgs.Amount"/> or set <see cref="DamageArgs.Cancel"/>; <see cref="DamageArgs.Sprite"/> is it.
        /// </summary>
        public GameEvent<DamageArgs> Damaging { get; } = new("Sprites.Damaging");
        /// <summary>
        /// Raised at once (during the frame) when Link picks up a sprite (a heart, rupees, bombs, arrows, magic, a
        /// small or big key, a shield, a key dashed out of a torch): set <see cref="PickingUpArgs.GiveItem"/> to give that item over his head
        /// instead (raising Game.Events.Player.ItemGiving with this sprite as the source); a key still counts as taken.
        /// </summary>
        public GameEvent<PickingUpArgs> PickingUp { get; } = new("Sprites.PickingUp");
        /// <summary>
        /// Raised at once (during the frame) when a sprite placed in the game's overworld area is about
        /// to come in, its place nearing the view (just off screen, or the whole view on entering the area): set
        /// <see cref="SpriteLoadingArgs.Cancel"/> to keep it away for now - it is tried again whenever its place comes
        /// near (people gone home at night...). See <see cref="Sprite.Unload"/>.
        /// </summary>
        public GameEvent<SpriteLoadingArgs> Loading { get; } = new("Sprites.Loading");
        /// <summary>A sprite was defeated (it starts its death animation).</summary>
        public GameEvent<SpriteArgs> Died { get; } = new("Sprites.Died");
        /// <summary>A sprite is gone (defeated, picked up, off screen, area left...).</summary>
        public GameEvent<SpriteArgs> Removed { get; } = new("Sprites.Removed");
    }

    /// <summary>The main story (<see cref="Game.Story"/>): a game character or boss moved it on.</summary>
    public StoryEvents Story { get; } = new();

    /// <summary>The main story (<see cref="Game.Story"/>): a game character or boss moved it on.</summary>
    public sealed class StoryEvents
    {
        internal StoryEvents() { }

        /// <summary>A story event happened (GameWrote: the game wrote its story state, else the mod that took it over must).</summary>
        public GameEvent<StoryEventArgs> Happened { get; } = new("Story.Happened");

        /// <summary>Ganon is beaten: the ending starts (the Triforce's room, then the credits).</summary>
        public GameEvent<FrameArgs> Ended { get; } = new("Story.Ended");
    }

    /// <summary>Text boxes.</summary>
    public TextEvents Text { get; } = new();

    /// <summary>Text boxes.</summary>
    public sealed class TextEvents
    {
        internal TextEvents() { }

        /// <summary>
        /// At once, when a text box is about to open (in play, not the cutscenes' texts): change its text for this
        /// showing, or set Skip to go on as if it had closed at once; a text that asks something (HasChoice) then gets
        /// Answer (0 = the first choice). One text's own: <see cref="Message.Showing"/>.
        /// </summary>
        public GameEvent<MessageShowingArgs> Showing { get; } = new("Text.Showing");

        /// <summary>A text box opened (one text's own: <see cref="Message.Shown"/>).</summary>
        public GameEvent<MessageShowingArgs> Shown { get; } = new("Text.Shown");

        /// <summary>A text box closed, with the answer chosen when it asked something.</summary>
        public GameEvent<MessageClosedArgs> Closed { get; } = new("Text.Closed");
    }
}

/// <summary>Number of game frames run since the game started.</summary>
/// <param name="Frame">Game frames run since the game started.</param>
public readonly record struct FrameArgs(long Frame);

/// <summary>Buttons of the coming frame. Change <see cref="Held"/> to press or release buttons.</summary>
public sealed class InputArgs
{
    internal InputArgs() { }

    /// <summary>The number of the coming frame (game frames since the game started).</summary>
    public long Frame { get; internal set; }
    /// <summary>Whose buttons they are: the first player in <see cref="EventHub.InputEvents.Read"/>, another one in <see cref="EventHub.InputEvents.ReadOther"/>.</summary>
    public LinkPlayer Player { get; internal set; }
    /// <summary>Buttons held during the coming frame.</summary>
    public Buttons Held { get; set; }
    /// <summary>Buttons held during the previous frame.</summary>
    public Buttons Previous { get; internal set; }
    /// <summary>Buttons pressed this frame (held now, not before).</summary>
    public Buttons Pressed => Held & ~Previous;

    /// <summary>
    /// Of the buttons held, the one that opens the map (<see cref="Buttons.None"/>: not held): <see cref="Buttons.X"/>, or <see cref="Buttons.Select"/> while
    /// X uses the item the player put on it (the option "Items on L and R"); X again where that item has a button of its own (<see cref="Buttons.FourthItem"/>).
    /// A mod with its own map asks this, never X:
    /// <code>
    /// Game.Events.Input.Read.Subscribe(input =>
    /// {
    ///     if ((input.Pressed &amp; input.MapButton) == 0)
    ///         return;
    ///     input.Held &amp;= ~input.MapButton;   // the game does not see it: its map stays closed
    ///     Game.Ui.Notifications.Show(null, 0, "The map", "My own map opens here");
    /// });
    /// </code>
    /// </summary>
    public Buttons MapButton => Held & (ZeldaGame.Messaging.ItemHoldsX && !XIsTheMap ? Buttons.Select : Buttons.X);

    /// <summary>The X held is the map's, though an item is on it (<see cref="ZeldaGame.FourthItem.XIsTheMap"/>).</summary>
    internal bool XIsTheMap { get; set; }
}

/// <summary>The player's buttons of the coming frame, for a mod to press in the player's place (<see cref="EventHub.InputEvents.Player"/>).</summary>
public sealed class PlayerInputArgs
{
    internal PlayerInputArgs(Buttons byPlayer) => ByPlayer = Held = byPlayer;

    /// <summary>What the player really holds.</summary>
    public Buttons ByPlayer { get; }
    /// <summary>What the game takes for it: set it to press or release buttons.</summary>
    public Buttons Held { get; set; }
}

/// <summary>The game's main module before and now (<see cref="EventHub.GameEvents.ModuleChanged"/>).</summary>
/// <param name="Previous">The module before.</param>
/// <param name="Current">The module now.</param>
public readonly record struct ModuleChangedArgs(GameModule Previous, GameModule Current);

/// <summary>The area Link came into, and the mod's world it is in (null: the game's own overworld).</summary>
/// <param name="Area">The area.</param>
/// <param name="World">The mod's world it is in (null: the game's overworld).</param>
public readonly record struct AreaArgs(Area Area, ModWorld World)
{
    /// <summary>The area is on the Dark World's side.</summary>
    public bool IsDarkWorld => Area.IsDarkWorld;

    /// <summary>
    /// Link walked on into it with no transition, the view going on with him (the open world, <see cref="WorldRegistry.IsOpenWorld"/>):
    /// the area he left is still on the screen beside it. What a mod shows there can go on; false: a new place, shown anew.
    /// </summary>
    public bool WalkedOn { get; init; }
}

/// <summary>The room Link came into.</summary>
/// <param name="Room">The room.</param>
public readonly record struct RoomArgs(Room Room);

/// <summary>An overworld door: its place in the game's door table.</summary>
/// <param name="Door">Its place in the game's door table.</param>
public readonly record struct DoorArgs(int Door);

/// <summary>A starting point (the game's number: 0 Link's house, 1 the sanctuary, 2 the mountain cave...).</summary>
/// <param name="Point">The starting point's number.</param>
public readonly record struct StartingPointArgs(int Point);

/// <summary>Health in eighths of a heart (8 = one heart). Amount is how much was lost or gained.</summary>
/// <param name="Amount">How much was lost or gained.</param>
/// <param name="Health">Link's health now.</param>
/// <param name="MaxHealth">His health capacity.</param>
public readonly record struct HealthArgs(int Amount, int Health, int MaxHealth);

/// <summary>Link's health about to change (<see cref="EventHub.PlayerEvents.HealthChanging"/>), in eighths of a heart (8 = one heart).</summary>
public sealed class HealthChangingArgs
{
    private readonly int _asked;

    internal HealthChangingArgs(int health, int change, bool byMod, int newHearts, bool all, bool waitedFor) =>
        (Health, Change, _asked, IsByMod, NewHearts, FillsAll, IsWaitedFor) = (health, change, change, byMod, newHearts, all, waitedFor);

    /// <summary>His health before it.</summary>
    public int Health { get; }

    /// <summary>
    /// What he is given (above 0) or loses (below 0); change it. Given: as the game gives it, which may be more than he has room for
    /// (8 a heart, 56 a fairy); all that he misses when it fills him up (<see cref="FillsAll"/>).
    /// </summary>
    public int Change { get; set; }

    /// <summary>True: it does not happen, he keeps the health he had.</summary>
    public bool Cancel { get; set; }

    /// <summary>He is given health; else he loses some.</summary>
    public bool IsHealing => _asked > 0;

    /// <summary>A mod does it, not the game.</summary>
    public bool IsByMod { get; }

    /// <summary>It gives him all his hearts, however many he has: a potion, a great fairy, a fairy's pond, a boss beaten.</summary>
    public bool FillsAll { get; }

    /// <summary>How much of it is the heart that a new container brings, full.</summary>
    public int NewHearts { get; }

    /// <summary>
    /// The game waits for full hearts before it goes on (a boss beaten, a potion drunk, the great fairy). Canceled or made less, his
    /// hearts fill all the same for that scene, and he has his own again after it.
    /// </summary>
    public bool IsWaitedFor { get; }
}

/// <summary>Damage about to be dealt (health units: eighths of a heart for Link); handlers may change it.</summary>
public sealed class DamageArgs
{
    internal DamageArgs() { }

    /// <summary>The sprite being hurt (Game.Events.Sprites.Damaging), null for Link.</summary>
    public Sprite Sprite { get; internal set; }

    /// <summary>The sprite that hurts Link (Game.Events.Player.Damaging), null when it is none (spikes, a trail of fire...).</summary>
    public Sprite Attacker { get; internal set; }

    // The one that shot what hurts Link, when the shot is gone already (the damage is counted at his own turn): its traits count.
    internal Sprite Shooter { get; init; }

    /// <summary>How much it loses (health units); change it.</summary>
    public int Amount { get; set; }

    /// <summary>True: no damage at all.</summary>
    public bool Cancel { get; set; }

    /// <summary>
    /// What hit is not known: the sprite's touch on Link, a mod's Hurt. Else <see cref="BySword"/>,
    /// <see cref="ByHammer"/>, <see cref="ByThrown"/> or <see cref="Weapon"/> says what.
    /// </summary>
    public bool IsUnknownSource => DamageClass < 0;

    // What hit the sprite, as the game classes it: 1-5 the sword by its level and the spin (3 also the hammer; 1 and 3 also what is thrown), the
    // others as Weapon; -1 unknown.
    internal int DamageClass { get; set; } = -1;

    /// <summary>The weapon that hit it (not the sword, the hammer nor a thrown thing: <see cref="BySword"/>, <see cref="ByHammer"/>, <see cref="ByThrown"/>), or null.</summary>
    public Weapon? Weapon => DamageClass is 0 or >= 6 ? (Weapon)DamageClass : null;

    /// <summary>The effect whose own hurt this is (<see cref="StatusEffect.Every"/>: burning, poisoned...); null: none.</summary>
    public StatusEffect Status { get; internal set; }

    /// <summary>The sword hit it (a slash, a beam, a spin).</summary>
    public bool BySword => DamageClass is >= 1 and <= 5 && !ByHammer && !ByThrown;

    /// <summary>How the sword hit it: a cut, a spin, its beam...; null: something else did.</summary>
    public SwordBlow? Sword { get; internal set; }

    /// <summary>The perk of Link's whose own blow this is (<see cref="BlastPart"/>, <see cref="OrbitPart"/>...); null: none.</summary>
    public HeldPerk Perk { get; internal set; }
    /// <summary>The part of <see cref="Perk"/> that struck.</summary>
    public PerkPart PerkPart { get; internal set; }
    /// <summary>What a perk's blow is worth in cuts of Link's sword, before his perks' numbers: for a mod that counts health its own way. 0: no perk's.</summary>
    public double Cuts { get; internal set; }
    /// <summary>The mod's weapon whose blow this is (<see cref="ModContext.AddWeapon"/>); null: none.</summary>
    public ModWeapon OwnWeapon { get; internal set; }
    /// <summary>The stroke of <see cref="OwnWeapon"/> it was.</summary>
    public WeaponSwing Swing { get; internal set; }
    /// <summary>A lucky blow (<see cref="PerkRegistry.Luck"/>).</summary>
    public bool IsLucky { get; internal set; }

    // less than a point, from numbers that multiply (PerkRunner.Scale)
    internal double Part;
    internal bool Scaled;

    /// <summary>The hammer hit it.</summary>
    public bool ByHammer { get; internal set; }

    /// <summary>Something thrown hit it: a pot, a bush, a stone, a stunned enemy.</summary>
    public bool ByThrown { get; internal set; }
}

/// <summary>How Link's sword struck (<see cref="DamageArgs.Sword"/>).</summary>
public enum SwordBlow
{
    /// <summary>A cut.</summary>
    Cut,
    /// <summary>The sword held out before him.</summary>
    Held,
    /// <summary>The spin.</summary>
    Spin,
    /// <summary>A dash with the sword.</summary>
    Dash,
    /// <summary>Its beam, or the light of a cane.</summary>
    Beam,
}

/// <summary>An item Link received (<see cref="EventHub.PlayerEvents.ItemReceived"/>) and where it came from.</summary>
/// <param name="Item">The item.</param>
public readonly record struct ItemArgs(ReceiptId Item)
{
    /// <summary>Where it came from: a chest, a sprite (a person, a heart piece, a boss's heart...), other.</summary>
    public ItemSource Source { get; init; }
}

/// <summary>What gives Link an item (Game.Events.Player.ItemGiving).</summary>
public enum ItemSourceKind
{
    /// <summary>A chest of room <see cref="ItemSource.Room"/> (<see cref="ItemSource.ChestIndex"/>: which one).</summary>
    Chest,
    /// <summary>A chest of the chest-opening game (room <see cref="ItemSource.Room"/>).</summary>
    GameChest,
    /// <summary>A sprite: a person, a heart piece, a boss's heart, the pedestal... (<see cref="ItemSource.Sprite"/>).</summary>
    Sprite,
    /// <summary>Something else (a prize after a boss, the flute's bird, the 4th heart piece's heart container...).</summary>
    Other,
}

/// <summary>
/// Where an item comes from: the kind, which chest of the room (0: the room's first in the game's chest data, the
/// Game.Data asset "kDungeonRoomChests"; -1 if not a chest), the sprite's type and the sprite (null if not a sprite),
/// the room (indoors, else null) or the overworld area (outdoors, else null), the dungeon (null outside one).
/// </summary>
/// <param name="Kind">What gives it.</param>
/// <param name="ChestIndex">Which chest of the room (-1: not a chest).</param>
/// <param name="SpriteType">The sprite's type (null: not a sprite).</param>
/// <param name="Sprite">The sprite (null: not a sprite).</param>
/// <param name="Room">The room (indoors), else null.</param>
/// <param name="Area">The overworld area (outdoors), else null.</param>
/// <param name="Dungeon">The dungeon, else null.</param>
public readonly record struct ItemSource(ItemSourceKind Kind, int ChestIndex, SpriteId? SpriteType, Sprite Sprite, Room Room,
                                         Area Area, Dungeon Dungeon)
{
    /// <summary>The pot it came out of, when a mod had put it there (<see cref="PotOpeningArgs.IsFind"/>).</summary>
    public RoomPot? Pot { get; init; }

    // the source as Link stands now: sprite slot k (or -1)
    internal static ItemSource Here(ItemSourceKind kind, int chest, int k)
    {
        bool indoors = Triforge.ZeldaGame.Ram.player_is_indoors != 0;
        int palace = Triforge.ZeldaGame.Ram.cur_palace_index_x2;
        return new ItemSource(kind, chest, k >= 0 ? (SpriteId)Triforge.ZeldaGame.Ram.sprite_type[k] : null, k >= 0 ? ActorTable.At(k) : null,
                              indoors ? WorldRegistry.Instance.Rooms[Triforge.ZeldaGame.RoomStore.Here] : null,
                              indoors ? null : WorldRegistry.Instance.Areas[(AreaId)Triforge.ZeldaGame.Ram.overworld_screen_index],
                              palace == 0xff || palace >> 1 >= 14 ? null : DungeonRegistry.Instance[(DungeonId)(palace >> 1)])   // (a mod's dungeon: none)
        {
            Pot = Triforge.ZeldaGame.PotFinds.At(k) is >= 0 and var at ? RoomPot.Of(Triforge.ZeldaGame.RoomStore.Here, at) : null,
        };
    }
}

/// <summary>Link pushed back by a sprite: <see cref="EventHub.PlayerEvents.PushedBack"/>.</summary>
public sealed class PushBackArgs
{
    internal PushBackArgs() { }

    /// <summary>The sprite pushing.</summary>
    public Sprite Sprite { get; internal set; }
    /// <summary>The push, pixels per frame x 16 (signed) along x and y; up (Z) a hop.</summary>
    public int VelocityX { get; set; }
    /// <summary>The push along y.</summary>
    public int VelocityY { get; set; }
    /// <summary>The hop.</summary>
    public int VelocityZ { get; set; }
}

/// <summary>A piece worn by choice changed by the game: <see cref="EventHub.PlayerEvents.GearChanged"/>.</summary>
public sealed class GearArgs
{
    internal GearArgs() { }

    /// <summary>The piece of equipment changed.</summary>
    public Equipment Equipment { get; internal set; }
    /// <summary>The level worn before.</summary>
    public int Previous { get; internal set; }
    /// <summary>The level worn now (no level while the sword is left with the smiths: <see cref="AtSmiths"/>).</summary>
    public int Current { get; internal set; }
    /// <summary>The sword is left with the smiths (to be tempered).</summary>
    public bool AtSmiths => Current == 0xff;
    /// <summary>The piece worn was lost (not a better one given).</summary>
    public bool Lost { get; internal set; }
}

/// <summary>What Link's shield stops: <see cref="EventHub.PlayerEvents.ShieldChecking"/>.</summary>
public sealed class ShieldArgs
{
    internal ShieldArgs() { }

    /// <summary>The shield he has (0 none, 1 fighter's, 2 fire, 3 mirror).</summary>
    public int Shield { get; internal set; }
    /// <summary>The level it stops as (starts as <see cref="Shield"/>): 2 fireballs, 3 magic beams too.</summary>
    public int Blocks { get; set; }
}

/// <summary>What is broken (Game.Events.World.TerrainBroken, <see cref="WorldRegistry.Break(int, int, int?, bool)"/>).</summary>
public enum Terrain
{
    /// <summary>Tall grass.</summary>
    Grass = 1,
    /// <summary>A bush.</summary>
    Bush = 2,
    /// <summary>A dark bush, as in the Dark World.</summary>
    DarkBush = 3,
    /// <summary>A small rock (the gloves lift it).</summary>
    Rock = 4,
    /// <summary>A pot, in a room.</summary>
    Pot = 5,
    /// <summary>A big rock (the gloves lift it).</summary>
    BigRock = 6,
}

/// <summary>Link takes hold of something to lift it (<see cref="EventHub.PlayerEvents.Lifting"/>).</summary>
public sealed class LiftingArgs
{
    internal LiftingArgs(int x, int y, int kind, int gloves, bool can)
    {
        (X, Y, Needs, CanLift) = (x, y, gloves, can);
        Kind = kind switch
        {
            5 or 6 => Terrain.BigRock,
            _ when Triforge.ZeldaGame.Ram.player_is_indoors != 0 => Terrain.Pot,
            1 or 4 => Terrain.Rock,
            2 => Terrain.Bush,
            3 => Terrain.DarkBush,
            _ => null,
        };
    }

    /// <summary>What it is; null: a sign.</summary>
    public Terrain? Kind { get; }
    /// <summary>Where Link's hands are on it, x (world pixels).</summary>
    public int X { get; }
    /// <summary>Where, y.</summary>
    public int Y { get; }
    /// <summary>What the game asks for: 0 nothing, 1 the Power Glove, 2 the Titan's Mitt.</summary>
    public int Needs { get; }
    /// <summary>He can lift it: at first as the game has it, by what he wears.</summary>
    public bool CanLift { get; set; }
}

/// <summary>What was broken and where (world pixels).</summary>
/// <param name="Kind">What was broken.</param>
/// <param name="X">Where, x (world pixels).</param>
/// <param name="Y">Where, y.</param>
public readonly record struct TerrainArgs(Terrain Kind, int X, int Y);

/// <summary>A sign read (<see cref="EventHub.WorldEvents.SignReading"/>).</summary>
public sealed class SignArgs
{
    internal SignArgs(Area area, bool south, bool east) => (Area, South, East) = (area, south, east);

    public Area Area { get; }
    /// <summary>In a large area, Link is in its lower half.</summary>
    public bool South { get; }
    /// <summary>In a large area, Link is in its right half.</summary>
    public bool East { get; }
    /// <summary>What is read.</summary>
    public Message Message
    {
        get => _message;
        set => _message = value ?? throw new System.ArgumentNullException(nameof(value));
    }
    private Message _message;
}

/// <summary>The earth dug (<see cref="EventHub.WorldEvents.GroundDug"/>) and where (world pixels).</summary>
/// <param name="X">Where, x (world pixels).</param>
/// <param name="Y">Where, y.</param>
public readonly record struct DigArgs(int X, int Y);

/// <summary>Link at an overworld door: <see cref="EventHub.WorldEvents.EntranceEntering"/>.</summary>
public sealed class EntranceArgs
{
    internal EntranceArgs() { }

    /// <summary>The entrance the door leads to now.</summary>
    public Entrance Entrance { get; internal set; }
    /// <summary>The room it leads to.</summary>
    public Room Room { get; internal set; }
    /// <summary>The door: its place in the game's door table.</summary>
    public int Door { get; internal set; }
    /// <summary>The entrance the door had in the game, before any mod led it elsewhere (Game.World.Entrances.RedirectDoor): to know a door whatever another mod did with it.</summary>
    public Entrance GameEntrance { get; internal set; }
    /// <summary>The overworld area Link stands in.</summary>
    public Area Area { get; internal set; }
    /// <summary>A text (the game's or a mod's) to keep the door shut and show; null (default): in he goes.</summary>
    public Message Message { get; set; }
    internal ModWorld WarpWorld;
    internal int WarpExit = -1;
    /// <summary>The door takes Link to a world's exit instead (its iris and load, as a door's).
    /// <paramref name="label"/> names the place in the menu shown when another mod uses the same door (else the mod's
    /// name).</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public void WarpTo(ModWorld world, Exit exit, string label = null) => WarpTo(world, exit.Number, label);
    internal void WarpTo(ModWorld world, int exit, string label = null) =>
        Warp(world, exit, null, label, System.Reflection.Assembly.GetCallingAssembly());
    /// <summary>As <see cref="WarpTo(ModWorld, int, string)"/>, Link arriving facing that way and free at
    /// once (no walk out of a door: a passage, a hollow tree's far side).</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public void WarpTo(ModWorld world, Exit exit, Facing facing, string label = null) => WarpTo(world, exit.Number, facing, label);
    internal void WarpTo(ModWorld world, int exit, Facing facing, string label = null) =>
        Warp(world, exit, facing, label, System.Reflection.Assembly.GetCallingAssembly());
    internal Facing? WarpFacing;
    // every mod's warp (DoorChoices: a door several mods use)
    internal readonly System.Collections.Generic.List<(Mod Mod, string Label, ModWorld World, int Exit, Facing? Facing)> Warps = new();

    private void Warp(ModWorld world, int exit, Facing? facing, string label, System.Reflection.Assembly by)
    {
        WarpWorld = world; WarpExit = exit; WarpFacing = facing;
        var mod = ModLoader.OwnerOf(by);
        Warps.RemoveAll(w => w.Mod == mod);
        Warps.Add((mod, label, world, exit, facing));
    }
}

/// <summary>The map about to open (X outdoors): <see cref="EventHub.WorldEvents.MapOpening"/>.</summary>
public sealed class MapOpeningArgs
{
    internal MapOpeningArgs() { }

    /// <summary>The mod world Link is in (null: the game's overworld).</summary>
    public ModWorld World { get; internal set; }
    /// <summary>The game's own map would show (the game's overworld, or a mod world showing it).</summary>
    public bool ShowsGameMap { get; internal set; }
    /// <summary>True: the map does not open (show your own instead).</summary>
    public bool Cancel { get; set; }
}

/// <summary>A sprite of the overworld about to come in: <see cref="EventHub.SpriteEvents.Loading"/>.</summary>
public sealed class SpriteLoadingArgs
{
    internal SpriteLoadingArgs() { }

    /// <summary>The game's sprite type.</summary>
    public SpriteId Type { get; internal set; }
    /// <summary>Its place along x, world pixels.</summary>
    public int X { get; internal set; }
    /// <summary>Its place along y, world pixels.</summary>
    public int Y { get; internal set; }
    /// <summary>The overworld area it is placed in.</summary>
    public Area Area { get; internal set; }
    /// <summary>True: it does not come now.</summary>
    public bool Cancel { get; set; }
}

/// <summary>Link picking up a sprite: <see cref="EventHub.SpriteEvents.PickingUp"/>.</summary>
public sealed class PickingUpArgs
{
    internal PickingUpArgs() { }

    /// <summary>The sprite picked up.</summary>
    public Sprite Sprite { get; internal set; }
    /// <summary>
    /// Its type: a heart, rupees, bombs, magic, arrows, a fairy, a small key, a big key, a shield, or the key Link
    /// dashed out of a torch.
    /// </summary>
    public SpriteId Type { get; internal set; }
    /// <summary>
    /// The room Link is in (indoors), else null. A mod whose room stands for another one may say so here, for the handlers after its own
    /// (<see cref="HandlerOrder.First"/> puts it before the others).
    /// </summary>
    public Room Room { get; set; }
    /// <summary>The overworld area Link is in (outdoors), else null. It can be set as the room can.</summary>
    public Area Area { get; set; }
    /// <summary>The pot it came out of, when a mod had put it there (<see cref="PotOpeningArgs.IsFind"/>): picked up, it does nothing of its own.</summary>
    public RoomPot? Pot { get; internal set; }
    /// <summary>An item to give over Link's head instead of the pick-up's effect; null (default): none.</summary>
    public ReceiptId? GiveItem { get; set; }
}

/// <summary>A pot (or a block that is lifted) of a room, at tile (x, y) (8-pixel tiles, 0-63).</summary>
/// <param name="Room">The room it is in.</param>
/// <param name="X">Its place, x (8-pixel tiles, 0-63).</param>
/// <param name="Y">Its place, y; 64 more (64-127) on the lower one of a room's two levels.</param>
public readonly record struct RoomPot(RoomId Room, int X, int Y)
{
    /// <summary>A pot from the room and the place the game stores (the one a <see cref="RoomSecret"/> has).</summary>
    public static RoomPot Of(int room, int place) => new((RoomId)room, place / 2 % 64, (place & 0x3fff) / 128);
}

/// <summary>A pot Link opens, lifted or broken: <see cref="EventHub.WorldEvents.PotOpening"/>.</summary>
public sealed class PotOpeningArgs
{
    internal PotOpeningArgs() { }

    /// <summary>The pot.</summary>
    public RoomPot Pot { get; internal set; }
    /// <summary>What the game hides there comes out (null, the default), or this.</summary>
    public RoomSecretKind? Secret { get; set; }
    /// <summary>A sprite that comes out instead (a red rupee, ten arrows, an enemy...); null (default): none.</summary>
    public SpriteId? Sprite { get; set; }
    /// <summary>
    /// Something a mod gives comes out instead and stays there until Link picks it up: what it looks like is asked of
    /// <see cref="ItemLooks.Standing"/> or <see cref="ItemLooks.StandingPicture"/>, and <see cref="EventHub.SpriteEvents.PickingUp"/> tells
    /// that he takes it; both say the pot it came from.
    /// </summary>
    public bool IsFind { get; set; }
}

/// <summary>An item about to be given to Link: <see cref="EventHub.PlayerEvents.ItemGiving"/>.</summary>
public sealed class ItemGivingArgs
{
    internal ItemGivingArgs() { }

    /// <summary>The item; set another one to give it instead.</summary>
    public ReceiptId Item { get; set; }
    /// <summary>The item the game was giving.</summary>
    public ReceiptId Original { get; internal set; }
    /// <summary>
    /// Where it comes from. A mod whose room or chest stands for another one may set it (<c>e.Source = e.Source with { Room = ... }</c>): the
    /// handlers after its own are told that, and <see cref="EventHub.PlayerEvents.ItemReceived"/> and the open chests' events too.
    /// </summary>
    public ItemSource Source { get; set; }
    /// <summary>
    /// A mod's picture (16 x 16 frames) held up instead of the item's own look; the item is given as the game
    /// gives it (its effect, its text). Null: the game's look.
    /// </summary>
    public ModImage Picture { get; set; }
    /// <summary>
    /// <see cref="Picture"/> alone: Link holds it up with the fanfare, nothing of the game's is given and no text comes
    /// (the mod gives what it stands for). Without a picture: the game's item all the same.
    /// </summary>
    public bool GivesNothing { get; set; }
    /// <summary>The frame of <see cref="Picture"/> held up.</summary>
    public int PictureFrame { get; set; }
    /// <summary>The picture drawn in HD at the game item's size (16 game pixels high, its width in
    /// proportion, on the item's middle and bottom), a finer drawing (32 x 32...) staying sharp.</summary>
    public bool PictureHd { get; set; }
    /// <summary>
    /// A mod's item given instead of any of the game's: Link holds up its icon with the fanfare and gets it (nothing of
    /// the game's is given). Null: the game's item.
    /// </summary>
    public ModItemType ModItem { get; set; }
    /// <summary>Or a picture file (PNG) held up instead of the item's look, in its true colors and smoothed
    /// (UiPainter.Photo), 16 game pixels high, its width in proportion, on the item's middle and bottom.</summary>
    public string PicturePhoto { get; set; }
}

/// <summary>A number before and now (rupees, magic).</summary>
/// <param name="Previous">Before.</param>
/// <param name="Current">Now.</param>
public readonly record struct ValueChangedArgs(int Previous, int Current);

/// <summary>A sprite (gone already when Removed: its type and kind are still told), and for damage how many hit points it lost.</summary>
/// <param name="Sprite">The sprite.</param>
/// <param name="Amount">For damage: the hit points lost.</param>
public readonly record struct SpriteArgs(Sprite Sprite, int Amount = 0);

/// <summary>Controller buttons, as the game reads them.</summary>
[System.Flags]
public enum Buttons
{
    /// <summary>No button.</summary>
    None = 0,
    B = 1 << 0, Y = 1 << 1, Select = 1 << 2, Start = 1 << 3,
    Up = 1 << 4, Down = 1 << 5, Left = 1 << 6, Right = 1 << 7,
    A = 1 << 8, X = 1 << 9, L = 1 << 10, R = 1 << 11,
    /// <summary>
    /// Not a button of the Super Nintendo's: the player gave a button of its own to the item put on X in the item menu (the option "Items on L and R";
    /// <see cref="GameShortcut.FourthItem"/>), and holds it. Never there for the others, whose X uses that item.
    /// </summary>
    FourthItem = 1 << 12,
}

/// <summary>
/// The game's main modules (main_module_index): what the game is doing as a whole. Dungeon and Overworld are play
/// indoors and outdoors (OverworldSpecial: the areas off the main map), PreDungeon and PreOverworld their loading;
/// Interface is play held by a text box, the item menu or a map; SpotlightClose and SpotlightOpen are the closing and
/// opening circle of a doorway; HoleToDungeon is the fall from the overworld into a room; Attract is the title's
/// story and demo; SpawnSelect asks where to start after loading a game file.
/// </summary>
public enum GameModule
{
    Intro = 0x00, FileSelect = 0x01, CopyFile = 0x02, EraseFile = 0x03, NamePlayer = 0x04, LoadingFile = 0x05,
    PreDungeon = 0x06, Dungeon = 0x07, PreOverworld = 0x08, Overworld = 0x09, PreOverworldSpecial = 0x0a,
    OverworldSpecial = 0x0b, Interface = 0x0e, SpotlightClose = 0x0f, SpotlightOpen = 0x10, HoleToDungeon = 0x11,
    GameOver = 0x12, BossVictoryPendant = 0x13, Attract = 0x14, MirrorWarp = 0x15, BossVictoryCrystal = 0x16,
    SaveAndQuit = 0x17, GanonEmerges = 0x18, TriforceRoom = 0x19, Credits = 0x1a, SpawnSelect = 0x1b,
}
