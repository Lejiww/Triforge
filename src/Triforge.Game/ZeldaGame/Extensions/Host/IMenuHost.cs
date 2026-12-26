namespace Triforge.ZeldaGame;

/// <summary>The menus and what is drawn over the game: the item menu's pages, the HUD, the maps, the shops, the bombs.</summary>
public interface IMenuHost
{
    /// <summary>The HUD's parts are moved or hidden (<see cref="LayoutHud"/> asked as the HUD goes to the screen).</summary>
    bool LaysOutHud { get; }
    /// <summary>The HUD's 165 tiles (32 a row) as the game made them, laid out again in place.</summary>
    void LayoutHud(ushort[] tiles);
    /// <summary>Where <see cref="LayoutHud"/> puts a piece of the HUD: moved by (Dx, Dy) tiles, or hidden.</summary>
    (int Dx, int Dy, bool Hidden) HudPieceMoved(HudPiece piece);
    /// <summary>A shop's ware (7 red potion ... 13 bee): its price, the game's given (the game data's own when changed).</summary>
    int WarePrice(int ware, int price);
    /// <summary>A ware whose price is not the game's: its price drawn under it (screen pixels of the ware's top left).</summary>
    void DrawWarePrice(int x, int y, int price);
    /// <summary>The item menu opens: its other pages start on the game's.</summary>
    void OnItemMenuOpened();
    /// <summary>
    /// The item menu reads its buttons (true: L / R hold items): its other pages turn with L / R. True when the game's
    /// menu must not read the buttons this frame.
    /// </summary>
    bool ItemMenuTakesInput(bool lrHoldItems);
    /// <summary>How many pages the item menu shows besides the game's.</summary>
    int ItemMenuPageCount();
    /// <summary>The items besides the game's (Link's item menu page and Y button), null without them.</summary>
    IModItemHost ModItems { get; }

    /// <summary>The HUD's key icon left blank (as the game does with no key): another one is drawn.</summary>
    bool HideHudKeyIcon { get; }
    /// <summary>The item menu's big key (its dungeon items' corner) not drawn: another one is drawn.</summary>
    bool HideMenuBigKey { get; }
    /// <summary>How far the item menu moves each frame as it opens and closes, in pixels (232: at once); 0: the game's.</summary>
    int MenuStep { get; }
    /// <summary>The frames between two beeps of the last hearts (the game: 32), 0: no beep; -1: the game's, as the options say.</summary>
    int HeartBeep { get; }
    /// <summary>L / R take the next item: true, whatever the options say; false, never, and no item is held on L, R nor X; null: as the options say.</summary>
    bool? LRSwapItems { get; }
    /// <summary>A heart's tile for game file 0-2 on the file select (its colour in its bits 10-12), the game's given.</summary>
    ushort FileHeart(int file, ushort game);

    /// <summary>X pressed for the map (Module09_00_PlayerControl): false keeps the game's map (and a world's own map
    /// screen) from opening, something else shown instead.</summary>
    bool MapOpens();
    /// <summary>X pressed for the map in a dungeon the game has no map of: that dungeon's map screen.</summary>
    void OpenModDungeonMap();
    /// <summary>A dungeon's map draws the skull beside the floor of its boss, at (x, y) on the screen: true when another picture was drawn there.</summary>
    bool DrawsFloorBoss(int dungeon, int x, int y);

    /// <summary>The ware in a shop's place (0-2) as the shopkeeper puts out his items (the game's item: his subtype 7-13); null keeps the game's.</summary>
    IShopWare WareAt(int place, int item);
    /// <summary>The game's ware (7-13) put at a shop's place (0-2) as the shopkeeper puts out his items, the game's given.</summary>
    int ShopItem(int place, int item);
    /// <summary>The fairy of the pond of happiness sells wares (WareAt, places 0-2, null an empty place) instead of taking rupees.</summary>
    bool HappinessPondSells { get; }
    /// <summary>The shopkeeper is not there (someone else in his place): not drawn, silent, not in Link's way; his items still put out.</summary>
    bool IsShopKeeperHidden();
    /// <summary>The shopkeeper says nothing to Link, neither as he comes in nor when asked.</summary>
    bool IsShopKeeperSilent();
    /// <summary>The shopkeeper of the Light World (false) or the Dark World's (true), the game's by the world Link is in given.</summary>
    bool IsShopKeeperDark(bool game);

    /// <summary>Bomb_Draw (ancilla slot, screen x, y of the bomb lifted by z, its fuse flashing): true when another look
    /// was drawn instead of the game's bomb or blast.</summary>
    bool DrawsBomb(int k, int x, int y, int z, bool flashing);

    /// <summary>The title screen's wait ran out (Intro_WaitPlayer, Intro_WaitBeforeAttract): true keeps the title waiting
    /// another while instead of starting the attract mode.</summary>
    bool TitleStays();
}
