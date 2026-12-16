using System;
using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>The three families of a room's objects, each with its own ids.</summary>
public enum RoomObjectFamily
{
    /// <summary>Walls, floors, rails...: they stretch (<see cref="RoomObjectId"/>).</summary>
    Stretchable,
    /// <summary>Single pieces (<see cref="RoomSingleObject"/>).</summary>
    Single,
    /// <summary>Chests, pots, stairs, switches... (<see cref="RoomSpecialObject"/>).</summary>
    Special,
}

/// <summary>
/// What hides under a pot (or a bush-like object) of a room. The items are the game's for each code: a game data or a
/// mod may change what a code gives (<see cref="ItemFunctions"/>).
/// </summary>
public enum RoomSecretKind
{
    /// <summary>Nothing.</summary>
    Nothing = 0,
    /// <summary>A green rupee.</summary>
    GreenRupee = 1,
    /// <summary>A rock hoarder jumps out.</summary>
    RockHoarder = 2,
    /// <summary>A bee.</summary>
    Bee = 3,
    /// <summary>One of a green rupee, a fairy, a heart or nothing, by chance.</summary>
    Random = 4,
    /// <summary>A bomb.</summary>
    Bomb = 5,
    /// <summary>A heart.</summary>
    Heart = 6,
    /// <summary>A blue rupee.</summary>
    BlueRupee = 7,
    /// <summary>The room's small key (every time: it is never marked as taken).</summary>
    SmallKey = 8,
    /// <summary>Arrows.</summary>
    Arrows = 9,
    /// <summary>A bomb (the second code the game gives one).</summary>
    Bomb2 = 10,
    /// <summary>A heart (the second code the game gives one).</summary>
    Heart2 = 11,
    /// <summary>A small magic jar.</summary>
    SmallMagic = 12,
    /// <summary>A big magic jar.</summary>
    FullMagic = 13,
    /// <summary>A cucco.</summary>
    Cucco = 14,
    /// <summary>A green soldier.</summary>
    GreenSoldier = 15,
    /// <summary>A stal.</summary>
    Stal = 16,
    /// <summary>A blue soldier.</summary>
    BlueSoldier = 17,
    /// <summary>A landmine.</summary>
    Landmine = 18,
    /// <summary>A green rupee (the third code the game gives one).</summary>
    GreenRupee2 = 19,
    /// <summary>A fairy.</summary>
    Fairy = 20,
    /// <summary>A heart (the third code the game gives one).</summary>
    Heart3 = 21,
    /// <summary>A hole opens in the floor.</summary>
    Hole = 0x80,
    /// <summary>A warp tile appears.</summary>
    Warp = 0x82,
    /// <summary>A staircase appears.</summary>
    Staircase = 0x84,
    /// <summary>A bombable floor appears.</summary>
    BombableFloor = 0x86,
    /// <summary>A floor switch appears under it.</summary>
    Switch = 0x88,
}

/// <summary>
/// An object of a room (wall, floor, chest, pot, stairs...). Made with its id and place
/// (<c>new RoomObject(RoomSpecialObject.Chest, 10, 12)</c>, or <see cref="Chest"/>). The game stores it as 3 bytes
/// (<see cref="B0"/>, <see cref="B1"/>, <see cref="B2"/>, <see cref="FromStored"/>): only tools working on the game's own
/// data need them.
/// </summary>
public readonly record struct RoomObject
{
    internal RoomObject(byte b0, byte b1, byte b2) { B0 = b0; B1 = b1; B2 = b2; }

    /// <summary>Its first byte as the game stores it.</summary>
    public byte B0 { get; }
    /// <summary>Its second byte as the game stores it.</summary>
    public byte B1 { get; }
    /// <summary>Its third byte as the game stores it.</summary>
    public byte B2 { get; }

    /// <summary>An object from the 3 bytes the game stores it as (the game's own data read by a tool).</summary>
    public static RoomObject FromStored(byte b0, byte b1, byte b2) => new(b0, b1, b2);

    /// <summary>
    /// A stretchable object (walls, floors...) at tile (x, y) (8-pixel tiles, 0-63), stretched 0-3 each way.
    /// </summary>
    public RoomObject(RoomObjectId id, int tileX, int tileY, int sizeX = 0, int sizeY = 0) : this(Make((int)id, tileX, tileY, sizeX, sizeY)) { }
    /// <summary>A single piece at tile (x, y) (8-pixel tiles, 0-63).</summary>
    public RoomObject(RoomSingleObject id, int tileX, int tileY) : this(MakeHigh((int)id, tileX, tileY)) { }
    /// <summary>A special object (chests, pots, stairs...) at tile (x, y) (8-pixel tiles, 0-63).</summary>
    public RoomObject(RoomSpecialObject id, int tileX, int tileY) : this(MakeExtended((int)id, tileX, tileY)) { }

    private RoomObject(RoomObject o) : this(o.B0, o.B1, o.B2) { }

    /// <summary>Which of the three families it is: stretchable, single piece or special.</summary>
    public RoomObjectFamily Family => B0 >= 0xfc ? RoomObjectFamily.Single
        : B2 >= 0xf8 ? RoomObjectFamily.Special : RoomObjectFamily.Stretchable;

    /// <summary>Its id when it is stretchable (<see cref="Family"/>), else null.</summary>
    public RoomObjectId? StretchableId => Family == RoomObjectFamily.Stretchable ? (RoomObjectId)B2 : null;
    /// <summary>Its id when it is a single piece, else null.</summary>
    public RoomSingleObject? SingleId => Family == RoomObjectFamily.Single ? (RoomSingleObject)(B2 & 0x3f) : null;
    /// <summary>Its id when it is a special object, else null.</summary>
    public RoomSpecialObject? SpecialId => Family == RoomObjectFamily.Special
        ? (RoomSpecialObject)((B2 - 0xf8) << 4 | (B1 & 3) << 2 | B0 & 3) : null;

    /// <summary>How far it stretches across (0-3; stretchable objects only).</summary>
    public int SizeX => Family == RoomObjectFamily.Stretchable ? B0 & 3 : 0;
    /// <summary>How far it stretches down (0-3; stretchable objects only).</summary>
    public int SizeY => Family == RoomObjectFamily.Stretchable ? B1 & 3 : 0;

    // The game's encodings: family 1 (ids 0x00-0xF7, sizes in the low bits), 2 (0x100-0x13F: byte 0xFC, the position
    // packed), 3 (0xF80-0xFFF: byte 3 = 0xF8 + id >> 4, the low bits in the size).
    internal static RoomObject Make(int id, int x, int y, int sizeX = 0, int sizeY = 0) =>
        new((byte)((x & 63) << 2 | sizeX & 3), (byte)((y & 63) << 2 | sizeY & 3), (byte)id);

    internal static RoomObject MakeHigh(int id, int x, int y) =>
        new((byte)(0xfc | (x >> 4) & 3), (byte)((x & 15) << 4 | (y >> 2) & 15), (byte)((y & 3) << 6 | id & 0x3f));

    internal static RoomObject MakeExtended(int id, int x, int y) =>
        new((byte)((x & 63) << 2 | id & 3), (byte)((y & 63) << 2 | (id >> 2) & 3), (byte)(0xf8 + (id >> 4 & 7)));

    /// <summary>A chest (its content: the next entry of RoomDefinition.Chests).</summary>
    public static RoomObject Chest(int tileX, int tileY) => MakeExtended(0x19, tileX, tileY);
    /// <summary>A big chest (needs the dungeon's big key).</summary>
    public static RoomObject BigChest(int tileX, int tileY) => MakeExtended(0x31, tileX, tileY);
    /// <summary>A pot Link can lift (what it hides: RoomDefinition.Secrets at its position).</summary>
    public static RoomObject Pot(int tileX, int tileY) => MakeExtended(0x2f, tileX, tileY);

    /// <summary>Tile position (8-pixel tiles).</summary>
    public int X => B0 >= 0xfc ? (B0 & 3) << 4 | B1 >> 4 : B0 >> 2;
    /// <summary>Its place, y (8-pixel tiles, 0-63).</summary>
    public int Y => B0 >= 0xfc ? (B1 & 15) << 2 | B2 >> 6 : B1 >> 2;
}

/// <summary>A door of a room: its wall, its place along it (0-11), its type (<c>new RoomDoor(Facing.Up, 5, RoomDoorType.Normal)</c>).</summary>
public readonly record struct RoomDoor
{
    internal RoomDoor(byte lo, byte type) { Lo = lo; Type = type; }

    /// <summary>A door in the wall at <paramref name="side"/> (Up the top wall ... Right), at a place along it (0-11), of a type.</summary>
    public RoomDoor(Facing side, int position, RoomDoorType type) : this((byte)((int)side & 3 | (position & 15) << 4), (byte)type) { }

    /// <summary>Its place and side as the game stores them (one byte).</summary>
    public byte Lo { get; }
    /// <summary>Its type as the game stores it (<see cref="DoorType"/> names it).</summary>
    public byte Type { get; }

    /// <summary>A door from the 2 bytes the game stores it as (the game's own data read by a tool).</summary>
    public static RoomDoor FromStored(byte lo, byte type) => new(lo, type);

    /// <summary>The wall it is in (Up the top wall, Down the bottom one, Left, Right).</summary>
    public Facing Side => (Facing)(Lo & 3);
    /// <summary>Its type.</summary>
    public RoomDoorType DoorType => (RoomDoorType)Type;
    /// <summary>Its place along the wall (0-11).</summary>
    public int Position => Lo >> 4;
}

/// <summary>A sprite placed in a room: game sprite type, position in 16-pixel cells (0-31), upper floor, subtype.</summary>
public readonly record struct RoomSprite
{
    internal RoomSprite(byte b0, byte b1, byte type) { B0 = b0; B1 = b1; Type = type; }

    /// <summary>Its first byte as the game stores it.</summary>
    public byte B0 { get; }
    /// <summary>Its second byte as the game stores it.</summary>
    public byte B1 { get; }
    /// <summary>Its sprite type as the game stores it (<see cref="Sprite"/> names it).</summary>
    public byte Type { get; }

    /// <summary>A placed sprite from the 3 bytes the game stores it as (the game's own data read by a tool).</summary>
    public static RoomSprite FromStored(byte b0, byte b1, byte type) => new(b0, b1, type);

    /// <summary>A game sprite at cell (cellX, cellY) (16-pixel cells, 0-31: two 8-pixel tiles each), on the upper floor or not, of a subtype (0-31).</summary>
    public RoomSprite(SpriteId type, int cellX, int cellY, bool upperFloor = false, int subtype = 0)
        : this((byte)((upperFloor ? 0x80 : 0) | (subtype >> 3 & 3) << 5 | cellY & 31), (byte)((subtype & 7) << 5 | cellX & 31), (byte)type) { }

    /// <summary>On the upper floor of a room with two floors.</summary>
    public bool IsUpperFloor => !IsKeyDrop && (B0 & 0x80) != 0;
    /// <summary>Its subtype (0-31): which of its kind it is (a soldier's weapon, a sign's message...).</summary>
    public int Subtype => (B0 >> 5 & 3) << 3 | B1 >> 5;
    /// <summary>Not a sprite: the mark that the sprite before it drops the room's key (<see cref="KeyDrop"/>).</summary>
    public bool IsKeyDrop => Type == 0xe4 && B0 >= 0xfd;


    /// <summary>Its sprite type.</summary>
    public SpriteId Sprite => (SpriteId)Type;

    /// <summary>The previous sprite of the list drops the room's small key (big = big key) when defeated.</summary>
    public static RoomSprite KeyDrop(bool big = false) => new(big ? (byte)0xfd : (byte)0xfe, 0, 0xe4);

    /// <summary>Its place, x (16-pixel tiles, 0-31).</summary>
    public int X => B1 & 31;
    /// <summary>Its place, y (16-pixel tiles, 0-31).</summary>
    public int Y => B0 & 31;
}

/// <summary>
/// A mod's sprite placed in a room: it appears at (x, y) (room pixels, 0-511) every time Link enters the room.
/// </summary>
/// <param name="X">Its place, x (room pixels).</param>
/// <param name="Y">Its place, y.</param>
public readonly record struct RoomModSprite(ModSpriteType Type, int X, int Y);

/// <summary>What hides under a pot or a bush-like object of a room: at tile (x, y) (8-pixel tiles), the game's item code.</summary>
public readonly record struct RoomSecret
{
    internal RoomSecret(ushort position, byte data) { Position = position; Data = data; }

    /// <summary>Its place as the game stores it.</summary>
    public ushort Position { get; }
    /// <summary>What it hides as the game stores it (<see cref="Kind"/> names it).</summary>
    public byte Data { get; }

    /// <summary>A secret from the word and the byte the game stores it as (the game's own data read by a tool).</summary>
    public static RoomSecret FromStored(ushort position, byte data) => new(position, data);

    /// <summary>At tile (x, y) (8-pixel tiles, 0-63) of a pot or a bush-like object, what it hides.</summary>
    public RoomSecret(int tileX, int tileY, RoomSecretKind kind) : this((ushort)(((tileX & 63) + (tileY & 63) * 64) * 2), (byte)kind) { }

    /// <summary>Its place, x (8-pixel tiles, 0-63).</summary>
    public int X => Position / 2 % 64;
    /// <summary>Its place, y (8-pixel tiles, 0-63).</summary>
    public int Y => Position / 2 / 64;
    /// <summary>What it hides.</summary>
    public RoomSecretKind Kind => (RoomSecretKind)Data;

}

/// <summary>
/// A pushable block of a room, at tile (x, y) (8-pixel tiles, 0-63; a block is 2 x 2 tiles), on the upper layer or
/// not. Pushed into a pit it falls to the room under the hole (RoomDefinition.HoleDestination) and stays there.
/// </summary>
/// <param name="X">Its place, x (8-pixel tiles, 0-63).</param>
/// <param name="Y">Its place, y.</param>
/// <param name="IsUpper">On the upper layer.</param>
public readonly record struct RoomBlock(int X, int Y, bool IsUpper = false)
{
    internal ushort Tile => (ushort)((Y & 63) * 128 + (X & 63) * 2 | (IsUpper ? 0x4000 : 0));
    /// <summary>A block from the game's word for it (its tile, bit 14 the upper layer).</summary>
    public static RoomBlock FromStored(ushort t) => new((t & 0x3fff) / 2 % 64, (t & 0x3fff) / 128, (t & 0x4000) != 0);
}

/// <summary>A torch of a room Link can light (lamp, fire rod), at tile (x, y) (8-pixel tiles, 0-63), lit from the start or not.</summary>
/// <param name="IsLit">Lit from the start.</param>
public readonly record struct RoomTorch(int X, int Y, bool IsLit = false, bool IsUpper = false)
{
    internal ushort Tile => (ushort)((Y & 63) * 128 + (X & 63) * 2 | (IsUpper ? 0x4000 : 0) | (IsLit ? 0x8000 : 0));
    /// <summary>A torch from the game's word for it (its tile, bit 14 the upper layer, bit 15 lit).</summary>
    public static RoomTorch FromStored(ushort t) => new((t & 0x3fff) / 2 % 64, (t & 0x3fff) / 128, (t & 0x8000) != 0, (t & 0x4000) != 0);
}

/// <summary>A rectangle of a room, in room pixels (0-511).</summary>
/// <param name="X">Its left, room pixels.</param>
/// <param name="Y">Its top, room pixels.</param>
/// <param name="Width">Its width, pixels.</param>
/// <param name="Height">Its height, pixels.</param>
public readonly record struct RoomArea(int X, int Y, int Width, int Height);

/// <summary>
/// A way out of a room anywhere in its walls (any room size: see <see cref="RoomDefinition.Bounds"/>).
/// Link walking into <see cref="Area"/> going <see cref="Out"/> sees the screen fade; he comes into
/// <see cref="ToRoom"/> standing at (<see cref="ToX"/>, <see cref="ToY"/>) (room pixels, his top left), facing
/// <see cref="Facing"/>. Draw the doorway itself with <see cref="RoomDefinition.Doorways"/>.
/// </summary>
/// <param name="Area">Its rectangle (room pixels).</param>
/// <param name="Out">The way Link goes out through it.</param>
/// <param name="ToRoom">The room it leads to.</param>
/// <param name="ToX">Where Link stands there, x (room pixels, his top left).</param>
/// <param name="ToY">Where Link stands there, y.</param>
/// <param name="Facing">The way he faces there.</param>
public readonly record struct RoomPortal(RoomArea Area, Facing Out, RoomId ToRoom, int ToX, int ToY, Facing Facing);

/// <summary>
/// A doorway of the game's look drawn anywhere in a room's walls: the wall it is in (Up the top wall ... Right) and
/// its top left 8-pixel tile (0-63). An open doorway, 4 tiles along the wall; a way through it is a
/// <see cref="RoomPortal"/>.
/// </summary>
/// <param name="Side">The wall it is in: Up the top wall, Down the bottom one, Left, Right.</param>
/// <param name="TileX">Its top left tile, x (8-pixel tiles).</param>
/// <param name="TileY">Its top left tile, y.</param>
public readonly record struct RoomDoorway(Facing Side, int TileX, int TileY);

/// <summary>
/// A chest's content and whether it is a big chest; the n-th chest object of the room gets the n-th. It holds one of the
/// game's items, or a mod's (<see cref="ModItem"/>: Link holds up its icon and gets it).
/// </summary>
/// <param name="Item">What it holds (one of the game's items; with <see cref="ModItem"/> it is not given).</param>
/// <param name="IsBig">A big chest (the big key opens it).</param>
/// <param name="ModItem">A mod's item it holds instead of a game item (null: the game item).</param>
public readonly record struct RoomChest(ReceiptId Item, bool IsBig = false, ModItemType ModItem = null)
{
    /// <summary>A chest holding a mod's item.</summary>
    public RoomChest(ModItemType modItem, bool isBig = false) : this((ReceiptId)0x42, isBig, modItem) { }
}

/// <summary>
/// Everything a dungeon room is made of, as the game stores it (zelda3 assets: kDungeonRoomHeaders, kDungeonRoom,
/// kDungeonSprites, kDungeonSecrets, kDungeonRoomChests). Read one of the game's with <see cref="RoomRegistry.Get"/>,
/// change it or build one, and give it to <see cref="RoomRegistry.Set"/>.
/// </summary>
public sealed class RoomDefinition
{
    /// <summary>An empty room (a mod's new one).</summary>
    public RoomDefinition() { }

    /// <summary>
    /// Its 14 header bytes as the game stores them (lights, palette, tile set, sprite graphics, effects, tags,
    /// stairs). Each has its own named member here; only tools working on the game's own data need the bytes.
    /// </summary>
    public byte[] Header { get; } = new byte[14];

    /// <summary>
    /// Takes the look of another room: its lights, its layers, its palette, its tile set, its sprite graphics and its
    /// effect. The quick way to a new room that looks like one of the game's:
    /// <c>room.CopyLookFrom(Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition)</c>.
    /// </summary>
    public void CopyLookFrom(RoomDefinition other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Array.Copy(other.Header, Header, 5);
    }

    /// <summary>The floor's pattern of the main layer (0-15).</summary>
    public int Floor1 { get; set; }
    /// <summary>The floor's pattern of the second layer (0-15).</summary>
    public int Floor2 { get; set; }
    /// <summary>The room's layout: how its walls cut it into parts.</summary>
    public RoomLayout Layout { get; set; }
    /// <summary>The quadrant Link starts in.</summary>
    public int StartQuadrant { get; set; }
    /// <summary>Its objects, by layer (0 the main one, 1 the lower, 2 the upper).</summary>
    public List<RoomObject>[] Objects { get; } = { new(), new(), new() };
    /// <summary>Its doors, by layer (0 the main one, 1 the lower, 2 the upper).</summary>
    public List<RoomDoor>[] Doors { get; } = { new(), new(), new() };
    /// <summary>Its sprites on two floors are sorted by floor (a room with an upper and a lower floor).</summary>
    public bool SortsSpritesByFloor { get => SpriteSort != 0; set => SpriteSort = (byte)(value ? 1 : 0); }
    internal byte SpriteSort;            // the game's byte: 1, sorted by floor
    /// <summary>The sprites it starts with.</summary>
    public List<RoomSprite> Sprites { get; } = new();
    /// <summary>The mods' sprites of the room (enemies, bosses, people), as many as wanted.</summary>
    public List<RoomModSprite> ModSprites { get; } = new();
    /// <summary>What hides under its pots and bush-like objects.</summary>
    public List<RoomSecret> Secrets { get; } = new();
    /// <summary>Its chests' contents, in the order of its chest objects.</summary>
    public List<RoomChest> Chests { get; } = new();
    /// <summary>Pushable blocks (a game room's come from the game's list; up to 16 blocks and torches together).</summary>
    public List<RoomBlock> Blocks { get; } = new();
    /// <summary>Lightable torches (up to 16 per room).</summary>
    public List<RoomTorch> Torches { get; } = new();
    /// <summary>The message of the room's telepathic tile.</summary>
    public MessageId TelepathyMessage { get => (MessageId)Telepathy; set => Telepathy = (ushort)value; }
    internal ushort Telepathy;           // the game's number of that message
    /// <summary>Its pits hurt Link and put him back (else he falls to the room under).</summary>
    public bool PitsHurt { get; set; }
    /// <summary>
    /// The room's own size: the part of its 512 x 512 that is the room (a small room, a long hall). The
    /// view stays in it (centerd on it where it is smaller than the view); null: the game's quadrants. Doors into
    /// it are <see cref="Portals"/> (the game's doors are on the 512 x 512's sides).
    /// </summary>
    public RoomArea? Bounds { get; set; }
    /// <summary>Ways out anywhere in the room's walls.</summary>
    public List<RoomPortal> Portals { get; } = new();
    /// <summary>Doorways of the game's look anywhere in the room's walls.</summary>
    public List<RoomDoorway> Doorways { get; } = new();
    /// <summary>
    /// The quadrant (0 top left, 1 top right, 2 bottom left, 3 bottom right) Link comes into when he comes
    /// into this room by stairs from another one, at the same place within the quadrant as he left the stairs (the
    /// game keeps his place in the room: stairs and the way they lead to need not be in the same quadrant); null: the
    /// game's way. Set, the room's camera also follows its own layout's split (which quadrants are one view) whatever
    /// entrance led in (one copied from a room of another layout).
    /// </summary>
    public int? ArrivalQuadrant { get; set; }

    // Header fields (dungeon.c Dungeon_LoadHeader).
    /// <summary>A dark room (the lamp's light only).</summary>
    public bool LightsOut { get => (Header[0] & 1) != 0; set => Header[0] = (byte)(Header[0] & ~1 | (value ? 1 : 0)); }
    /// <summary>Which layers Link walks on.</summary>
    public RoomCollision Collision { get => (RoomCollision)(Header[0] >> 2 & 7); set => Header[0] = (byte)(Header[0] & ~0x1c | ((int)value & 7) << 2); }
    /// <summary>How the room's lower layer (BG2) is drawn.</summary>
    public RoomBackground Background { get => (RoomBackground)(Header[0] >> 5); set => Header[0] = (byte)(Header[0] & 0x1f | ((int)value & 7) << 5); }
    /// <summary>The room palette (header).</summary>
    public int Palette { get => Header[1]; set => Header[1] = (byte)value; }
    /// <summary>The room's tile set (its walls' and floors' graphics).</summary>
    public int TileSet { get => Header[2]; set => Header[2] = (byte)value; }
    /// <summary>The sprite graphics set (header).</summary>
    public int SpriteGraphics { get => Header[3]; set => Header[3] = (byte)value; }
    /// <summary>The room's effect (a moving floor, red flashes...).</summary>
    public RoomEffect Effect { get => (RoomEffect)Header[4]; set => Header[4] = (byte)value; }
    /// <summary>The room's first tag: what it does (shutters opened by kills, a switch, water...).</summary>
    public RoomTag Tag1 { get => (RoomTag)Header[5]; set => Header[5] = (byte)value; }
    /// <summary>The room's second tag.</summary>
    public RoomTag Tag2 { get => (RoomTag)Header[6]; set => Header[6] = (byte)value; }
    // High bytes of the travel destinations (hole, staircases 0-3; staircases 2 and 3 are also the teleport edges
    // left and right): -1 is the game's way (the destination is in the current room's bank).
    internal readonly int[] TravelHigh = { -1, -1, -1, -1, -1 };

    /// <summary>Takes another room's ways down and up: where its hole and its four staircases lead.</summary>
    public void CopyDestinationsFrom(RoomDefinition other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Array.Copy(other.Header, 9, Header, 9, 5);
        other.TravelHigh.CopyTo(TravelHigh, 0);
    }

    /// <summary>Room under the room's hole (a full room id: another bank is fine).</summary>
    public RoomId HoleDestination { get => (RoomId)HoleNumber; set => HoleNumber = (int)value; }
    internal int HoleNumber
    {
        get => TravelHigh[0] >= 0 ? TravelHigh[0] << 8 | Header[9] : Header[9];
        set { Header[9] = (byte)value; TravelHigh[0] = value > 0xff ? value >> 8 : -1; }
    }
    /// <summary>Room staircase 0-3 leads to (a full room id: another bank is fine).</summary>
    public RoomId StairDestination(int i) => (RoomId)StairNumber(i);
    internal int StairNumber(int i) => TravelHigh[1 + i] >= 0 ? TravelHigh[1 + i] << 8 | Header[10 + i] : Header[10 + i];
    /// <summary>Where stairs <paramref name="i"/> (0-3) lead: a room.</summary>
    public void SetStairDestination(int i, RoomId room) => SetStairDestination(i, (int)room);
    internal void SetStairDestination(int i, int room) { Header[10 + i] = (byte)room; TravelHigh[1 + i] = room > 0xff ? room >> 8 : -1; }

    /// <summary>A copy.</summary>
    public RoomDefinition Clone()
    {
        var c = new RoomDefinition
        {
            Floor1 = Floor1, Floor2 = Floor2, Layout = Layout, StartQuadrant = StartQuadrant, SpriteSort = SpriteSort,
            Telepathy = Telepathy, PitsHurt = PitsHurt, Bounds = Bounds, ArrivalQuadrant = ArrivalQuadrant,
        };
        c.Portals.AddRange(Portals);
        c.Doorways.AddRange(Doorways);
        Header.CopyTo(c.Header, 0);
        TravelHigh.CopyTo(c.TravelHigh, 0);
        for (int l = 0; l < 3; l++) { c.Objects[l].AddRange(Objects[l]); c.Doors[l].AddRange(Doors[l]); }
        c.Sprites.AddRange(Sprites);
        c.ModSprites.AddRange(ModSprites);
        c.Secrets.AddRange(Secrets);
        c.Chests.AddRange(Chests);
        c.Blocks.AddRange(Blocks);
        c.Torches.AddRange(Torches);
        return c;
    }

    // ---- The game's formats ----

    /// <summary>
    /// A room read from the game's own formats: its objects' data, its 14-byte header, its sprites (from their sort
    /// byte to 0xFF), its secrets (pairs of a word and a byte, to 0xFFFF), each from its offset.
    /// </summary>
    public static RoomDefinition Decode(byte[] data, int dataOff, byte[] hdr, int hdrOff, byte[] spr, int sprOff,
                                         byte[] sec, int secOff)
    {
        var d = new RoomDefinition();
        Array.Copy(hdr, hdrOff, d.Header, 0, 14);
        d.Floor1 = data[dataOff] & 15;
        d.Floor2 = data[dataOff] >> 4;
        d.Layout = (RoomLayout)(data[dataOff + 1] >> 2);
        d.StartQuadrant = data[dataOff + 1] & 3;
        int p = dataOff + 2;
        for (int l = 0; l < 3; l++)
        {
            for (;;)
            {
                ushort w = BitConverter.ToUInt16(data, p);
                if (w == 0xffff) { p += 2; break; }
                if (w == 0xfff0)
                {
                    p += 2;
                    for (; (w = BitConverter.ToUInt16(data, p)) != 0xffff; p += 2)
                        d.Doors[l].Add(new RoomDoor(data[p], data[p + 1]));
                    p += 2;
                    break;
                }
                d.Objects[l].Add(new RoomObject(data[p], data[p + 1], data[p + 2]));
                p += 3;
            }
        }
        d.SpriteSort = spr[sprOff++];
        for (; spr[sprOff] != 0xff; sprOff += 3)
            d.Sprites.Add(new RoomSprite(spr[sprOff], spr[sprOff + 1], spr[sprOff + 2]));
        for (; BitConverter.ToUInt16(sec, secOff) != 0xffff; secOff += 3)
            d.Secrets.Add(new RoomSecret(BitConverter.ToUInt16(sec, secOff), sec[secOff + 2]));
        return d;
    }

    /// <summary>Room data bytes and the offset of its door list (the last layer with doors, else the end).</summary>
    /// <param name="openSides">Sides opened into the rest of a big room (1 left, 2 right, 4 top, 8 bottom): floor
    /// (object 0xDB, the lower layer's floor) over the layout's walls there, 64 pixels deep, before the room's own
    /// objects.</param>
    internal byte[] EncodeData(out int doorOffs, int openSides = 0)
    {
        var o = new List<byte> { (byte)(Floor1 & 15 | (Floor2 & 15) << 4), (byte)(((int)Layout & 63) << 2 | StartQuadrant & 3) };
        doorOffs = -1;
        for (int a = 0; a < 64 && openSides != 0; a += 16)
            foreach (var (side, ob) in new[]
            {
                (1, RoomObject.Make(0xdb, 0, a, 1, 3)), (2, RoomObject.Make(0xdb, 56, a, 1, 3)),
                (4, RoomObject.Make(0xdb, a, 0, 3, 1)), (8, RoomObject.Make(0xdb, a, 56, 3, 1)),
            })
                if ((openSides & side) != 0) { o.Add(ob.B0); o.Add(ob.B1); o.Add(ob.B2); }
        for (int l = 0; l < 3; l++)
        {
            foreach (var ob in Objects[l]) { o.Add(ob.B0); o.Add(ob.B1); o.Add(ob.B2); }
            if (Doors[l].Count != 0 || l == 2)   // the game's rooms always end with a (maybe empty) door list
            {
                o.Add(0xf0); o.Add(0xff);
                doorOffs = o.Count;
                foreach (var dr in Doors[l]) { o.Add(dr.Lo); o.Add(dr.Type); }
            }
            o.Add(0xff); o.Add(0xff);
        }
        if (doorOffs < 0)
            doorOffs = o.Count - 2;
        return o.ToArray();
    }

    internal byte[] EncodeSprites()
    {
        var o = new List<byte> { SpriteSort };
        foreach (var s in Sprites) { o.Add(s.B0); o.Add(s.B1); o.Add(s.Type); }
        o.Add(0xff);
        return o.ToArray();
    }

    internal byte[] EncodeSecrets()
    {
        var o = new List<byte>();
        foreach (var s in Secrets) { o.Add((byte)s.Position); o.Add((byte)(s.Position >> 8)); o.Add(s.Data); }
        o.Add(0xff); o.Add(0xff);
        return o.ToArray();
    }
}
