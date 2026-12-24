namespace Triforge.ZeldaGame;

/// <summary>
/// Port: a mod's world is a whole overworld on the game's grid of 512-pixel cells, with its own layout (its size up
/// to 8 x 8 cells, areas of any rectangle of cells where it likes: the per-area tables of positions, scroll targets and map
/// loading the game reads come from it), its own maps, look, colors, music, doors, and no game sprites or secrets.
/// While Link is in one, the overworld code asks it here.
/// </summary>
public interface IModWorldHost
{
    /// <summary>Link is in a mod's world.</summary>
    bool Active { get; }
    /// <summary>The game area whose graphics, palettes, sprite set and music an area of the world uses.</summary>
    int PropsArea(int area);
    /// <summary>The game cell whose compressed map (512 x 512) is decoded for a cell of the world (its tiles are then changed).</summary>
    int MapArea(int cell);
    /// <summary>1 when the area (a cell, or the top left cell of a large area) is small, 0 when large (kOverworldMapIsSmall).</summary>
    byte IsSmall(int area);
    /// <summary>The area a cell belongs to: its top left cell (kOverworldAreaHeads).</summary>
    int AreaHead(int cell);
    /// <summary>Width of the area a cell belongs to, in cells (1 small, 2 large, any up to the world's 8: see OwBigArea).</summary>
    int AreaWidth(int cell);
    /// <summary>Height of the area a cell belongs to, in cells.</summary>
    int AreaHeight(int cell);
    /// <summary>Width of the area a cell belongs to, in pixels: its cells' (512 each), or less for a map of the game
    /// data's own whose size is counted in 16-pixel tiles (the camera stops at its edge).</summary>
    int AreaPixelWidth(int cell);
    /// <summary>Height of the area a cell belongs to, in pixels (as <see cref="AreaPixelWidth"/>).</summary>
    int AreaPixelHeight(int cell);
    /// <summary>The game sprites a mod placed in an area (its top left cell): tiles from its top left, the game's type values (0xF3 on: overlords).</summary>
    System.Collections.Generic.IReadOnlyList<(int X, int Y, byte Type)> AreaSprites(int head);
    /// <summary>The music track (an overworld song, 1-15) a mod gave an area of the world (a cell), -1 none (its look's).</summary>
    int MusicOf(int area);
    /// <summary>The secret a mod put under the 16-pixel tile (x, y) of an area (its top left cell; tiles from its top
    /// left): the game's secret code (kOverworldSecrets' third byte), -1 none.</summary>
    int SecretAt(int head, int x, int y);
    /// <summary>What a transition into a cell adds to map16_load_src_off, by direction 0 right 1 left 2 down 3 up (kSwitchAreaTab1).</summary>
    int SwitchAreaOffset(int dir, int cell);
    /// <summary>
    /// Link reaches the edge of an area toward a cell (dir: 0 right, 1 left, 2 down, 3 up): true when that cell is in
    /// the world (the game's transition goes on); false when it is not (the world's edge: the host stopped Link, or
    /// took him to the world joined there).
    /// </summary>
    bool EnterCell(int cell, int dir);
    /// <summary>The game loaded an area's palettes into aux_palette_buffer: the world's colors over them.</summary>
    void Palette();
    /// <summary>X for the map: the world's map screen.</summary>
    void OpenMap();
    /// <summary>The world stands for a place of the game's overworld (ModWorld.ShowGameMap): X opens the game's own map
    /// with Link at that world point, on that side; null: the world's own map screen.</summary>
    (int x, int y, bool dark)? GameMapPoint();
    /// <summary>The key of the world's overworld doors and holes in the door tables (area + world number * 0x100).</summary>
    int AreaKey(int area);
    /// <summary>A warp is under way: the game exit (kExitData index) to arrive at, taken once; else null.</summary>
    int? TakePendingExit();
    /// <summary>The warp just arrived: Link's facing (link_direction_facing) to arrive walking on as he was, without
    /// the walk out of a door (Module09_0A/0B), taken once; else null (the exit's walk).</summary>
    int? TakeArrivalFacing();
    /// <summary>The facing a warp under way keeps (as <see cref="TakeArrivalFacing"/>, not taken); else null.</summary>
    int? PeekArrivalFacing();
    /// <summary>The flute played (the bird called) in the world: true when the world has its own places to fly to (the
    /// host takes Link there; the game's bird does not come), false: the game's own.</summary>
    bool PlayFlute();
    /// <summary>The mirror used outdoors in the world: true when the world has another side (the host takes Link
    /// there), false: the game's own answer.</summary>
    bool UseMirror();
    /// <summary>The game's own travel (flute, mirror, whirlpool) takes Link back to the game's overworld.</summary>
    void Leave();
}

/// <summary>Port: what the item menu (Hud_ModItems.cs) and Link's Y button ask the mods' items layer.</summary>
public interface IModItemHost
{
    /// <summary>Mods' items Link owns (0: no mods' page in the menu).</summary>
    int OwnedCount { get; }
    /// <summary>Name of the i-th owned item (2 lines of 8 letters in the menu).</summary>
    string Name(int i);
    /// <summary>Owned item equipped on Y (-1: the game's item is).</summary>
    int Equipped { get; set; }
    /// <summary>Draws the icon of the i-th owned item with its top left at x, y on the HUD layer, this frame.</summary>
    void DrawIcon(int i, int x, int y);
    /// <summary>Y pressed this frame with a mod's item equipped and Link free to use it.</summary>
    void Use();
    /// <summary>
    /// The menu's pages under the items' box, centred on x with its middle at y on the HUD layer, this frame: one mark
    /// a page (0: the game's), the shown one lit, with the L / R buttons that turn them when <paramref name="lr"/>.
    /// </summary>
    void DrawPages(int page, int pages, bool lr, int x, int y);
}

// SNES register constants are in Triforge.Snes.SnesRegs

/// <summary>Port: a mod's ware in a shop (GameHost.ShopWare, Api.Shops).</summary>
public interface IShopWare
{
    /// <summary>Whether Link may buy it now (else the shop's beep, and <see cref="Refusal"/>).</summary>
    bool CanBuy();
    /// <summary>The message told when he may not (-1: none).</summary>
    int Refusal { get; }
    /// <summary>What it costs taken from Link; false (nothing taken): he has not enough of it.</summary>
    bool Pay();
    /// <summary>Still there once bought (else its place is empty until Link comes back).</summary>
    bool Stays { get; }
    /// <summary>Paid: what Link gets.</summary>
    void Bought();
    /// <summary>Drawn each frame at the item's place on the screen (its top left, as the game's item).</summary>
    void Draw(int x, int y);
    /// <summary>Not there (any more): the item's place empty.</summary>
    bool Gone();
    /// <summary>A place never filled: the items shown are centered without it.</summary>
    bool Empty { get; }
}
