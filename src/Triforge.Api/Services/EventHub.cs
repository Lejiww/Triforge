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

        /// <summary>Buttons held for the coming frame; a handler may change <see cref="InputArgs.Held"/>.</summary>
        public GameEvent<InputArgs> Read { get; } = new("Input.Read");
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
        /// The room Link entered is ready to play (the way through a door or an entrance over): the time to put sprites
        /// in it (one put during RoomEntered on a door's way is cleared with the old room's).
        /// </summary>
        public GameEvent<RoomArgs> RoomReady { get; } = new("World.RoomReady");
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
        /// Raised at once when Link breaks the overworld's ground: cuts grass or a bush, lifts a bush or a
        /// rock (to gather something there, for instance).
        /// </summary>
        public GameEvent<TerrainArgs> TerrainBroken { get; } = new("World.TerrainBroken");
        /// <summary>Raised at once when Link's shovel turns the earth over (a stone or a floor: nothing): where.</summary>
        public GameEvent<DigArgs> GroundDug { get; } = new("World.GroundDug");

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
        /// Raised before the frame when the player presses Y to use the item on Y, Link free to use it (playing, not
        /// already using one): set <see cref="ItemUsingArgs.Cancel"/> and the game does not see Y this frame.
        /// </summary>
        public GameEvent<ItemUsingArgs> ItemUsing { get; } = new("Player.ItemUsing");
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
    /// <summary>Buttons held during the coming frame.</summary>
    public Buttons Held { get; set; }
    /// <summary>Buttons held during the previous frame.</summary>
    public Buttons Previous { get; internal set; }
    /// <summary>Buttons pressed this frame (held now, not before).</summary>
    public Buttons Pressed => Held & ~Previous;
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

/// <summary>Damage about to be dealt (health units: eighths of a heart for Link); handlers may change it.</summary>
public sealed class DamageArgs
{
    internal DamageArgs() { }

    /// <summary>The sprite being hurt (Game.Events.Sprites.Damaging), null for Link.</summary>
    public Sprite Sprite { get; internal set; }

    /// <summary>The sprite that hurts Link (Game.Events.Player.Damaging), null when it is none (spikes, a trail of fire...).</summary>
    public Sprite Attacker { get; internal set; }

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

    /// <summary>The sword hit it (a slash, a beam, a spin).</summary>
    public bool BySword => DamageClass is >= 1 and <= 5 && !ByHammer && !ByThrown;

    /// <summary>The hammer hit it.</summary>
    public bool ByHammer { get; internal set; }

    /// <summary>Something thrown hit it: a pot, a bush, a stone, a stunned enemy.</summary>
    public bool ByThrown { get; internal set; }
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
    // the source as Link stands now: sprite slot k (or -1)
    internal static ItemSource Here(ItemSourceKind kind, int chest, int k)
    {
        bool indoors = Triforge.ZeldaGame.Ram.player_is_indoors != 0;
        int palace = Triforge.ZeldaGame.Ram.cur_palace_index_x2;
        return new ItemSource(kind, chest, k >= 0 ? (SpriteId)Triforge.ZeldaGame.Ram.sprite_type[k] : null, k >= 0 ? ActorTable.At(k) : null,
                              indoors ? WorldRegistry.Instance.Rooms[Triforge.ZeldaGame.Ram.dungeon_room_index] : null,
                              indoors ? null : WorldRegistry.Instance.Areas[(AreaId)Triforge.ZeldaGame.Ram.overworld_screen_index],
                              palace == 0xff || palace >> 1 >= 14 ? null : DungeonRegistry.Instance[(DungeonId)(palace >> 1)]);   // (a mod's dungeon: none)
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

/// <summary>What Link broke on the overworld (Game.Events.World.TerrainBroken).</summary>
public enum Terrain { Grass = 1, Bush = 2, DarkBush = 3, Rock = 4, BigRock = 6 }

/// <summary>The ground broken and where (world pixels).</summary>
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
    /// <summary>The room Link is in (indoors), else null.</summary>
    public Room Room { get; internal set; }
    /// <summary>The overworld area Link is in (outdoors), else null.</summary>
    public Area Area { get; internal set; }
    /// <summary>An item to give over Link's head instead of the pick-up's effect; null (default): none.</summary>
    public ReceiptId? GiveItem { get; set; }
}

/// <summary>An item about to be given to Link: <see cref="EventHub.PlayerEvents.ItemGiving"/>.</summary>
public sealed class ItemGivingArgs
{
    internal ItemGivingArgs() { }

    /// <summary>The item; set another one to give it instead.</summary>
    public ReceiptId Item { get; set; }
    /// <summary>The item the game was giving.</summary>
    public ReceiptId Original { get; internal set; }
    /// <summary>Where it comes from.</summary>
    public ItemSource Source { get; internal set; }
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
