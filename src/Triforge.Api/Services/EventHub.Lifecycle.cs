namespace Triforge.Api;

public sealed partial class EventHub
{
    /// <summary>The program: started, closing.</summary>
    public ProgramEvents Program { get; } = new();

    /// <summary>The program: started, closing.</summary>
    public sealed class ProgramEvents
    {
        internal ProgramEvents() { }

        /// <summary>The game is started: every mod loaded and its data applied, before the game's first frame (and
        /// before the mods' startup screens). Once.</summary>
        public GameEvent<FrameArgs> Launched { get; } = new("Program.Launched");

        /// <summary>The game is closing (the player quit): the last moment to write what the mod keeps. The game
        /// file is not saved by this (the game's own save points do it).</summary>
        public GameEvent<FrameArgs> Quitting { get; } = new("Program.Quitting");

        /// <summary>The game paused for a menu over it (the pause menu, the options, a mod's screen that pauses it):
        /// no game frame runs until <see cref="Resumed"/>.</summary>
        public GameEvent<FrameArgs> Paused { get; } = new("Program.Paused");

        /// <summary>
        /// While the game is paused (<see cref="Paused"/>), each time the program goes round: for what goes on all the same,
        /// as what comes by the network (the players' session is read then too). The game's own state must not be changed.
        /// </summary>
        public GameEvent<FrameArgs> WhilePaused { get; } = new("Program.WhilePaused");

        /// <summary>
        /// The player gave the game a file: dropped on its window, or opened with Triforge from outside (a mod says which kinds
        /// it opens: <see cref="Mod.Opens"/>). The mod that takes it sets <see cref="FileGivenArgs.Handled"/>; when none does,
        /// the player is told so. A menu may be open, or the title shown.
        /// </summary>
        public GameEvent<FileGivenArgs> FileGiven { get; } = new("Program.FileGiven");

        /// <summary>The game runs again after <see cref="Paused"/>.</summary>
        public GameEvent<FrameArgs> Resumed { get; } = new("Program.Resumed");
    }

    /// <summary>The title screen (<see cref="UiLayer.Title"/>) and the attract mode.</summary>
    public TitleEvents Title { get; } = new();

    /// <summary>The title screen (<see cref="UiLayer.Title"/>) and the attract mode.</summary>
    public sealed class TitleEvents
    {
        internal TitleEvents() { }

        /// <summary>
        /// The intro starts (the game started, a reset), after its first frame: set <see cref="CancelArgs.Cancel"/> to
        /// skip it - the file select comes as soon as the game has set itself up (a few frames), as Start does on the
        /// title.
        /// </summary>
        public GameEvent<CancelArgs> Starting { get; } = new("Title.Starting");

        /// <summary>The title is all there and waits for the player (the logo up, Start taken).</summary>
        public GameEvent<FrameArgs> Shown { get; } = new("Title.Shown");

        /// <summary>
        /// Raised at once when the title's wait runs out and the attract mode (the story told) is about to start: set
        /// <see cref="CancelArgs.Cancel"/> to keep the title waiting another while (asked again then).
        /// </summary>
        public GameEvent<CancelArgs> AttractStarting { get; } = new("Title.AttractStarting");

        /// <summary>The attract mode started (the story told over the title's music).</summary>
        public GameEvent<FrameArgs> AttractStarted { get; } = new("Title.AttractStarted");

        /// <summary>The title (or the attract mode) was left for the file select.</summary>
        public GameEvent<FrameArgs> Left { get; } = new("Title.Left");
    }

    /// <summary>The file select: its screens, the game files made, copied, erased.</summary>
    public FileSelectEvents FileSelect { get; } = new();

    /// <summary>The file select: its screens, the game files made, copied, erased.</summary>
    public sealed class FileSelectEvents
    {
        internal FileSelectEvents() { }

        /// <summary>The file select shows (from the title, after the copy, erase or naming screens).</summary>
        public GameEvent<FrameArgs> Opened { get; } = new("FileSelect.Opened");

        /// <summary>A new game file was named (1-3): it starts when the player picks it.</summary>
        public GameEvent<FileArgs> FileCreated { get; } = new("FileSelect.FileCreated");

        /// <summary>A game file was copied over another one.</summary>
        public GameEvent<FileCopiedArgs> FileCopied { get; } = new("FileSelect.FileCopied");

        /// <summary>A game file was erased.</summary>
        public GameEvent<FileArgs> FileErased { get; } = new("FileSelect.FileErased");
    }

    /// <summary>The bosses.</summary>
    public BossEvents Bosses { get; } = new();

    /// <summary>The bosses.</summary>
    public sealed class BossEvents
    {
        internal BossEvents() { }

        /// <summary>
        /// A boss was beaten, once for the whole fight: the last Armos knight, the last Lanmola, the last of
        /// Kholdstare's three, Trinexx's body after its heads, Vitreous after its eyes... (its parts falling one by one
        /// are <see cref="SpriteEvents.Died"/>). Raised as it starts to die, before its heart container or prize.
        /// </summary>
        public GameEvent<BossDefeatedArgs> Defeated { get; } = new("Bosses.Defeated");
    }

    /// <summary>The game's menus over the play: the item menu.</summary>
    public MenuEvents Menus { get; } = new();

    /// <summary>The game's menus over the play: the item menu.</summary>
    public sealed class MenuEvents
    {
        internal MenuEvents() { }

        /// <summary>The item menu opened (Start while playing).</summary>
        public GameEvent<FrameArgs> ItemMenuOpened { get; } = new("Menus.ItemMenuOpened");

        /// <summary>The item menu closed; <see cref="ItemMenuClosedArgs.Item"/> is the item on Y now.</summary>
        public GameEvent<ItemMenuClosedArgs> ItemMenuClosed { get; } = new("Menus.ItemMenuClosed");
    }
}

/// <summary>Something about to happen that handlers may stop (<see cref="Cancel"/>).</summary>
public sealed class CancelArgs
{
    internal CancelArgs(long frame) => Frame = frame;

    /// <summary>Game frames run since the game started.</summary>
    public long Frame { get; }

    /// <summary>True: it does not happen (what the event says instead).</summary>
    public bool Cancel { get; set; }
}

/// <summary>A whirlpool about to swallow Link (<see cref="EventHub.WorldEvents.WhirlpoolEntering"/>).</summary>
public sealed class WhirlpoolArgs
{
    internal WhirlpoolArgs(Sprite whirlpool, Area area) => (Whirlpool, Area) = (whirlpool, area);

    /// <summary>The whirlpool.</summary>
    public Sprite Whirlpool { get; }

    /// <summary>The area Link is in.</summary>
    public Area Area { get; }

    /// <summary>True: it does not take him.</summary>
    public bool Cancel { get; set; }
}

/// <summary>A game file (1-3).</summary>
/// <param name="File">The game file, 1-3.</param>
public readonly record struct FileArgs(int File);

/// <summary>A game file copied over another one.</summary>
/// <param name="From">The game file copied, 1-3.</param>
/// <param name="To">The game file it was copied over, 1-3.</param>
public readonly record struct FileCopiedArgs(int From, int To);

/// <summary>The item menu closed: the item on Y now.</summary>
/// <param name="Item">The item on Y.</param>
public readonly record struct ItemMenuClosedArgs(ItemId Item);

/// <summary>A boss beaten (<see cref="EventHub.BossEvents.Defeated"/>).</summary>
public sealed class BossDefeatedArgs
{
    internal BossDefeatedArgs(Sprite boss, Room room, Dungeon dungeon) => (Boss, Room, Dungeon) = (boss, room, dungeon);

    /// <summary>The boss (its last part to fall, for a boss in several).</summary>
    public Sprite Boss { get; }

    /// <summary>Which boss.</summary>
    public BossId Id => (BossId)Boss.GameType;

    /// <summary>Its type (<c>Game.Bosses[Id]</c>): its numbers, its events.</summary>
    public BossType Type => Boss.Type as BossType;

    /// <summary>The room of the fight.</summary>
    public Room Room { get; }

    /// <summary>The dungeon of the fight (null outside one).</summary>
    public Dungeon Dungeon { get; }
}

/// <summary>A chest opened (<see cref="EventHub.WorldEvents.ChestOpened"/>).</summary>
public sealed class ChestArgs
{
    internal ChestArgs(ItemSource source, ReceiptId item) => (Source, Item) = (source, item);

    /// <summary>Where it is: its room, which chest of it (<see cref="ItemSource.ChestIndex"/>), its dungeon.</summary>
    public ItemSource Source { get; }

    /// <summary>The room.</summary>
    public Room Room => Source.Room;

    /// <summary>Which chest of the room (0: the room's first in the game's chest data); -1 for the chest game's.</summary>
    public int Index => Source.ChestIndex;

    /// <summary>A chest of the chest-opening game.</summary>
    public bool IsGameChest => Source.Kind == ItemSourceKind.GameChest;

    /// <summary>The item it gave (after <see cref="EventHub.PlayerEvents.ItemGiving"/>'s changes).</summary>
    public ReceiptId Item { get; }
}

/// <summary>A dungeon Link came into or left.</summary>
/// <param name="Dungeon">The dungeon.</param>
public readonly record struct DungeonArgs(Dungeon Dungeon);

/// <summary>The player about to use the item on Y (<see cref="EventHub.PlayerEvents.ItemUsing"/>).</summary>
public sealed class ItemUsingArgs
{
    internal ItemUsingArgs(ItemId item) => Item = item;

    /// <summary>The item.</summary>
    public ItemId Item { get; }

    /// <summary>True: Y is not pressed for the game this frame (the item not used; the mod may do something else).</summary>
    public bool Cancel { get; set; }
}

/// <summary>Link uses a bottle holding something a mod put in it (<see cref="EventHub.PlayerEvents.BottleUsing"/>).</summary>
public sealed class BottleUsingArgs
{
    internal BottleUsingArgs(Bottle bottle, string mod, string what) => (Bottle, Mod, What) = (bottle, mod, what);

    /// <summary>The bottle.</summary>
    public Bottle Bottle { get; }
    /// <summary>The id of the mod that filled it.</summary>
    public string Mod { get; }
    /// <summary>What it put in (<see cref="Bottle.Hold"/>).</summary>
    public string What { get; }
    /// <summary>True: used (empty the bottle: <see cref="Bottle.Content"/>). Left false, the game plays its refusal.</summary>
    public bool Used { get; set; }
}

/// <summary>Link about to lose health to a fall in a pit (<see cref="EventHub.PlayerEvents.FallHurting"/>).</summary>
public sealed class FallArgs
{
    internal FallArgs() { }

    /// <summary>The health lost, eighths of a heart (the game's: 8); 0: none.</summary>
    public int Amount { get; set; }
}

/// <summary>A bottle's fairy about to bring Link back to life (<see cref="EventHub.PlayerEvents.Reviving"/>).</summary>
public sealed class RevivingArgs
{
    internal RevivingArgs(int bottle) => Bottle = bottle;

    /// <summary>Which of Link's bottles she is in (1 to 4).</summary>
    public int Bottle { get; }

    /// <summary>True: she does not come.</summary>
    public bool Cancel { get; set; }
}

/// <summary>A text box closed (<see cref="EventHub.TextEvents.Closed"/>).</summary>
public sealed class MessageClosedArgs
{
    internal MessageClosedArgs(Message message, int answer) => (Message, Answer) = (message, answer);

    /// <summary>The text's message.</summary>
    public Message Message { get; }

    /// <summary>The answer chosen when it asked something (0 = the first choice); -1 for a text that asks nothing.</summary>
    public int Answer { get; }
}

/// <summary>Link turned into a bunny or back (<see cref="EventHub.PlayerEvents.BunnyChanged"/>).</summary>
/// <param name="IsBunny">He is a bunny now.</param>
public readonly record struct BunnyArgs(bool IsBunny);
