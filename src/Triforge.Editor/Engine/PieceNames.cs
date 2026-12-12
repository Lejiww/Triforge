namespace Triforge.Editor.Engine;

/// <summary>
/// The room pieces' names in plain words, as a person sees them (named from each piece drawn in the look that uses it
/// most: the self test's --mockrooms sheets), their heading (RoomLook.Kinds) and words to find them by. The game's own
/// code names ("Wall wood bot high NW") only for a piece not named here.
/// </summary>
internal static class PieceNames
{
    // family-id | name | heading (0 walls, 1 floors, 2 pits & water, 3 stairs, 4 chests/pots/blocks, 5 rails & rides, 6 decor) | words
    private const string Table = @"
1-00|Dark ceiling|0|black void fill top
1-01|Top wall|0|north wall horizontal
1-02|Bottom wall|0|south wall horizontal
1-03|Top wall (lower edge)|0|north wall thin
1-04|Bottom wall (lower edge)|0|south wall thin
1-05|Columns along the top wall|0|pillars north
1-06|Columns along the bottom wall|0|pillars south
1-07|Top wall trim|0|north border
1-08|Bottom wall trim|0|south border
1-09|Diagonal wall /|0|slant corner
1-0A|Diagonal wall \|0|slant corner
1-0B|Diagonal wall \|0|slant corner
1-0C|Diagonal wall /|0|slant corner
1-0D|Diagonal wall /|0|slant corner
1-0E|Diagonal wall \|0|slant corner
1-0F|Diagonal wall \|0|slant corner
1-10|Diagonal wall /|0|slant corner
1-11|Diagonal wall /|0|slant corner
1-12|Diagonal wall \|0|slant corner
1-13|Diagonal wall \|0|slant corner
1-14|Diagonal wall /|0|slant corner
1-15|Low diagonal wall /|0|slant corner
1-16|Low diagonal wall \|0|slant corner
1-17|Low diagonal wall \|0|slant corner
1-18|Low diagonal wall /|0|slant corner
1-19|Low diagonal wall /|0|slant corner
1-1A|Low diagonal wall \|0|slant corner
1-1B|Low diagonal wall \|0|slant corner
1-1C|Low diagonal wall /|0|slant corner
1-1D|Low diagonal wall /|0|slant corner
1-1E|Low diagonal wall \|0|slant corner
1-1F|Low diagonal wall \|0|slant corner
1-20|Low diagonal wall /|0|slant corner
1-21|Small steps (across)|3|stairs
1-22|Thin rail (across)|5|fence railing horizontal
1-23|Pit edge (top)|2|hole border
1-24|Pit edge (top)|2|hole border
1-25|Pit edge (top)|2|hole border
1-26|Pit edge (top)|2|hole border
1-27|Pit edge (top)|2|hole border
1-28|Pit edge (top)|2|hole border
1-29|Pit edge (top)|2|hole border
1-2A|Pit edge (top)|2|hole border
1-2B|Pit edge (top)|2|hole border
1-2C|Pit edge (top)|2|hole border
1-2D|Pit edge (top)|2|hole border
1-2E|Pit edge (top)|2|hole border
1-2F|Railing wall (across)|5|fence horizontal
1-30|Railing wall (across)|5|fence horizontal
1-31|Nothing (unused)|6|empty
1-32|Nothing (unused)|6|empty
1-33|Red carpet|1|rug floor
1-34|Carpet border (across)|1|rug trim
1-35|Carpet border (across)|1|rug trim
1-36|Curtain (top wall)|0|drape
1-37|Curtain (top wall)|0|drape
1-38|Statues (row)|6|statue
1-39|Columns (row)|6|pillar
1-3A|Stone face (top wall)|0|decoration skull
1-3B|Wall grille (top wall)|0|decoration vent
1-3C|Chairs (pairs)|6|seat furniture
1-3D|Tall columns (row)|6|pillar
1-3E|Wall column (top wall)|0|pillar
1-3F|Water edge (top)|2|shore border
1-40|Water edge (top)|2|shore border
1-41|Water edge (top)|2|shore border
1-42|Water edge (top)|2|shore border
1-43|Water edge (top)|2|shore border
1-44|Water edge (top)|2|shore border
1-45|Water edge (top)|2|shore border
1-46|Water edge (top, long)|2|shore border
1-47|Waterfall (unused)|2|water
1-48|Waterfall (unused)|2|water
1-49|Floor tiles (across)|1|ground
1-4A|Floor tiles (across)|1|ground
1-4B|Wall column (top wall)|0|pillar
1-4C|Bar counter|6|table shop
1-4D|Bar counter|6|table shop
1-4E|Bar counter|6|table shop
1-4F|Bar shelf (bottles)|6|table shop
1-50|Cane of Somaria path (across)|5|track ride
1-51|Cannon hole (top wall)|0|shooter
1-52|Cannon hole (top wall)|0|shooter
1-53|Pipe (across)|5|tube
1-54|Pipe (across)|5|tube
1-55|Wall torches (top wall)|0|lamp fire
1-56|Wall torches (top wall)|0|lamp fire
1-57|Wall decoration (top wall)|0|ornament
1-58|Wall decoration (top wall)|0|ornament
1-59|Wall decoration (top wall)|0|ornament
1-5A|Wall decoration (top wall)|0|ornament
1-5B|Wall decoration (top wall)|0|ornament
1-5C|Wall decoration (top wall)|0|ornament
1-5D|Blue windows (top wall)|0|ice panel
1-5E|Stone blocks (row)|4|block square
1-5F|Long rail (across)|5|fence railing
1-60|Dark ceiling (down)|0|black void fill vertical
1-61|Left wall|0|west wall vertical
1-62|Right wall|0|east wall vertical
1-63|Left wall (outer edge)|0|west wall thin
1-64|Right wall (outer edge)|0|east wall thin
1-65|Columns along the left wall|0|pillars west
1-66|Columns along the right wall|0|pillars east
1-67|Wall over a pit (left)|2|hole edge
1-68|Wall over a pit (right)|2|hole edge
1-69|Thin rail (down)|5|fence railing vertical
1-6A|Pit edge (left)|2|hole border
1-6B|Pit edge (right)|2|hole border
1-6C|Railing wall (left)|5|fence vertical
1-6D|Railing wall (right)|5|fence vertical
1-6E|Floor tiles (down)|1|ground
1-6F|Floor tiles (down)|1|ground
1-70|Mesh floor (down)|1|grate wire
1-71|Carpet border (down)|1|rug trim
1-72|Carpet border (down)|1|rug trim
1-73|Curtain (side wall)|0|drape
1-74|Curtain (side wall)|0|drape
1-75|Columns (down)|6|pillar
1-76|Wall decoration (side wall)|0|ornament
1-77|Wall decoration (side wall)|0|ornament
1-78|Small columns (side wall)|0|pillar
1-79|Water edge (side)|2|shore border
1-7A|Water edge (side)|2|shore border
1-7B|Small columns (side wall)|0|pillar
1-7C|Cane of Somaria path (down)|5|track ride
1-7D|Pipe (down)|5|tube
1-7E|Pipe (down)|5|tube
1-7F|Wall torches (side wall)|0|lamp fire
1-80|Wall torches (side wall)|0|lamp fire
1-81|Wall gems (side wall)|0|ornament
1-82|Wall gems (side wall)|0|ornament
1-83|Wall gems (side wall)|0|ornament
1-84|Wall gems (side wall)|0|ornament
1-85|Cannon hole (side wall)|0|shooter
1-86|Cannon hole (side wall)|0|shooter
1-87|Columns (down, pairs)|6|pillar
1-88|Big rail (down)|5|fence railing
1-89|Stone blocks (column)|4|block square
1-8A|Long rail (down)|5|fence railing
1-8B|Ledge to jump down (left)|2|cliff drop edge
1-8C|Ledge to jump down (right)|2|cliff drop edge
1-8D|Edge (left)|2|border
1-8E|Edge (right)|2|border
1-8F|Wall strip (down)|0|bar
1-90|Icy wall (side)|0|ice frozen
1-91|Side wall pillars|0|pillar
1-92|Blue peg blocks (column)|4|switch crystal pegs
1-93|Orange peg blocks (column)|4|switch crystal pegs
1-94|Dark grate floor (down)|1|mesh
1-95|Fake pots (column)|4|pot
1-96|Hammer pegs (column)|4|peg stake
1-A0|Diagonal ceiling, top left|0|slant corner dark
1-A1|Diagonal ceiling, bottom left|0|slant corner dark
1-A2|Diagonal ceiling, top right|0|slant corner dark
1-A3|Diagonal ceiling, bottom right|0|slant corner dark
1-A4|Pit|2|hole fall
1-A5|Diagonal shadow, top left|0|slant corner see-through
1-A6|Diagonal shadow, bottom left|0|slant corner see-through
1-A7|Diagonal shadow, top right|0|slant corner see-through
1-A8|Diagonal shadow, bottom right|0|slant corner see-through
1-A9|Diagonal shadow, top left|0|slant corner see-through
1-AA|Diagonal shadow, bottom left|0|slant corner see-through
1-AB|Diagonal shadow, top right|0|slant corner see-through
1-AC|Diagonal shadow, bottom right|0|slant corner see-through
1-B0|Ledge to jump down (across)|2|cliff drop edge
1-B1|Ledge to jump down (across)|2|cliff drop edge
1-B2|Floor patch|1|ground
1-B3|Ledge rail (across)|5|edge fence
1-B4|Ledge rail (across)|5|edge fence
1-B5|Red curtain|6|drape stage
1-B6|Brick wall (top wall)|0|bricks
1-B7|Brick wall (top wall)|0|bricks
1-B8|Blue switch blocks (row)|4|crystal pegs
1-B9|Orange switch blocks (row)|4|crystal pegs
1-BA|Dark grate floor (across)|1|mesh
1-BB|Rubble (row)|6|rocks stones
1-BC|Fake pots (row)|4|pot
1-BD|Hammer pegs (row)|4|peg stake
1-C0|Dark ceiling (big)|0|black void fill
1-C1|Chest platform|4|pedestal big chest
1-C2|Dark ceiling (big)|0|black void fill
1-C3|Pit (the floor falls)|2|hole fall
1-C4|Passage (no door)|0|doorway opening between rooms
1-C5|Stone floor|1|ground
1-C6|Floor (the room's)|1|ground
1-C7|Floor (the room's)|1|ground
1-C8|Water floor|2|pool
1-C9|Deep water|2|pool swim
1-CA|Moss floor|1|ground green
1-CB|Floor|1|ground
1-CC|Floor|1|ground
1-CD|Moving wall (to the right)|0|crusher
1-CE|Moving wall (to the left)|0|crusher
1-CF|Floor|1|ground
1-D0|Floor|1|ground
1-D1|Rough floor|1|ground
1-D2|Bright tiles|1|ground
1-D3|Floor|1|ground
1-D4|Floor|1|ground
1-D5|Floor|1|ground
1-D6|Floor|1|ground
1-D7|Overlay tile|6|cover
1-D8|Water floor|2|pool
1-D9|Floor|1|ground
1-DA|Water (down)|2|pool
1-DB|Floor (second style)|1|ground
1-DC|Chest platform with steps|4|pedestal stairs
1-DD|Rock table|6|stone
1-DE|Spike block|4|trap
1-DF|Floor spikes|2|trap
1-E0|Grass floor|1|ground green
1-E1|Patterned floor|1|ground rings
1-E2|Blue floor|1|ground
1-E3|Tiled floor|1|ground pattern
1-E4|Tiled floor|1|ground pattern
1-E5|Purple floor|1|ground pattern
1-E6|Purple floor|1|ground pattern
1-E7|Water|2|pool
1-E8|Track (down)|5|rail conveyor
2-00|Wall corner ╔|0|inner corner top left
2-01|Wall corner ╚|0|inner corner bottom left
2-02|Wall corner ╗|0|inner corner top right
2-03|Wall corner ╝|0|inner corner bottom right
2-04|Outer wall corner ╔|0|corner top left
2-05|Outer wall corner ╚|0|corner bottom left
2-06|Outer wall corner ╗|0|corner top right
2-07|Outer wall corner ╝|0|corner bottom right
2-08|Wall corner ╔ (dark)|0|inner corner top left
2-09|Wall corner ╚ (dark)|0|inner corner bottom left
2-0A|Wall corner ╗ (dark)|0|inner corner top right
2-0B|Wall corner ╝ (dark)|0|inner corner bottom right
2-0C|Low wall corner ╔|0|corner top left
2-0D|Low wall corner ╚|0|corner bottom left
2-0E|Low wall corner ╗|0|corner top right
2-0F|Low wall corner ╝|0|corner bottom right
2-10|Wall bend|0|corner s-bend
2-11|Wall bend|0|corner s-bend
2-12|Wall bend|0|corner s-bend
2-13|Wall bend|0|corner s-bend
2-14|Wall bend|0|corner s-bend
2-15|Wall bend|0|corner s-bend
2-16|Wall bend|0|corner s-bend
2-17|Wall bend|0|corner s-bend
2-18|Pit corner ╔|2|hole edge
2-19|Pit corner ╚|2|hole edge
2-1A|Pit corner ╗|2|hole edge
2-1B|Pit corner ╝|2|hole edge
2-1C|Stone ring|6|well round
2-1D|Small statue|6|statue
2-1E|Star tile (off)|4|switch floor
2-1F|Star tile (on)|4|switch floor
2-20|Lit torch|6|fire lamp
2-21|Statue|6|bear
2-22|Bed|6|furniture
2-23|Table|6|furniture
2-24|Golden basin|6|fountain
2-25|Statue|6|statue
2-26|Statue|6|statue
2-27|Stool|6|seat furniture
2-28|Bed|6|furniture
2-29|Dresser|6|furniture cupboard
2-2A|Wall painting|6|picture
2-2B|Wall painting|6|picture
2-2C|Decoration|6|
2-2D|Stairs up (in the floor)|3|staircase climb
2-2E|Stairs down (in the floor)|3|staircase descend
2-2F|Stairs down (in the floor, 2)|3|staircase descend
2-30|Stairs (unused)|3|staircase
2-31|Stairs to the other layer|3|staircase bridge
2-32|Stairs to the other layer|3|staircase bridge
2-33|Stairs under water|3|staircase swim
2-34|Green tile|6|gem
2-35|Water ladder|3|climb swim
2-36|Water ladder (raised)|3|climb swim
2-37|Big water gate|2|dam floodgate
2-38|Staircase up (in the wall)|3|stairs climb
2-39|Staircase down (in the wall)|3|stairs descend
2-3A|Staircase up (in the wall, lower layer)|3|stairs climb
2-3B|Staircase down (in the wall, lower layer)|3|stairs descend
2-3C|Sanctuary wall|0|church altar
2-3D|Decoration|6|
2-3E|Church pew|6|bench seat
2-3F|Dwarves' hole decoration|6|smithy
3-00|Stone face (closed)|2|water fountain
3-01|Waterfall face|2|water fountain
3-02|Waterfall face (long)|2|water fountain
3-03|Cane of Somaria block start|5|track ride
3-04|Cane of Somaria path crossing|5|track ride
3-05|Cane of Somaria path turn|5|track ride
3-06|Cane of Somaria path turn|5|track ride
3-07|Cane of Somaria path turn|5|track ride
3-08|Cane of Somaria path turn|5|track ride
3-09|Cane of Somaria path end|5|track ride
3-0A|Cane of Somaria path end|5|track ride
3-0B|Cane of Somaria path end|5|track ride
3-0C|Cane of Somaria path end|5|track ride
3-0D|Prison cell|6|jail bars
3-0E|Cane of Somaria block start|5|track ride
3-0F|Cane of Somaria path piece|5|track ride
3-10|Blue grate|6|frame
3-11|Blue grate|6|frame
3-12|Rupee floor|6|money gems
3-13|Floor switch|4|button
3-14|Wall opening|0|alcove
3-15|Crystal mass (second layer)|6|ice
3-16|Hammer peg|4|stake
3-17|Prison cell|6|jail bars
3-18|Cell lock|4|key door
3-19|Chest|4|treasure box
3-1A|Chest (open)|4|treasure box
3-1B|Stairs|3|staircase
3-1C|Stairs down to the other layer|3|staircase bridge
3-1D|Wet stairs down to the other layer|3|staircase water
3-1E|Staircase up (going up)|3|stairs climb
3-1F|Staircase down (going up)|3|stairs
3-20|Staircase up (going down)|3|stairs
3-21|Staircase down (going down)|3|stairs descend
3-22|Shadow patch|6|dark
3-23|Shadow patch|6|dark
3-24|Shadow patch|6|dark
3-25|Shadow patch|6|dark
3-26|Staircase up (lower layer)|3|stairs climb
3-27|Staircase up (lower layer)|3|stairs climb
3-28|Staircase down (lower layer)|3|stairs descend
3-29|Staircase down (lower layer)|3|stairs descend
3-2A|Dark room light holes|6|lamp mask
3-2B|Staircase down (lower layer)|3|stairs descend
3-2C|Big liftable block|4|heavy rock
3-2D|Agahnim's altar|6|throne
3-2E|Agahnim's room|6|tower
3-2F|Pot|4|jar vase
3-30|Decoration|6|
3-31|Big chest|4|treasure box
3-32|Big chest (open)|4|treasure box
3-33|Stairs under water|3|staircase swim
3-3A|Pipe mouth (down)|5|tube ride
3-3B|Pipe mouth (up)|5|tube ride
3-3C|Pipe mouth (right)|5|tube ride
3-3D|Pipe mouth (left)|5|tube ride
3-3E|Pipe bend|5|tube ride
3-3F|Pipe bend|5|tube ride
3-40|Pipe bend|5|tube ride
3-41|Pipe bend|5|tube ride
3-42|Pipe end|5|tube ride
3-43|Pipe end|5|tube ride
3-44|Pipe end|5|tube ride
3-45|Pipe end|5|tube ride
3-46|Pipe piece|5|tube ride
3-47|Cracked floor (bomb it)|2|bomb hole
3-48|Cracked-looking floor|1|bomb fake
3-4A|Floor emblem|6|tile mark
3-4B|Wall machine|6|machinery
3-4C|Ornate carpet|1|rug
3-4D|Forge|6|smithy water
3-4E|Hot plate|6|fire
3-4F|Floor emblem (grey)|6|tile mark
3-50|Wall hook|6|anchor
3-54|Stage with a curtain|6|chest show
3-58|Wall plaque|6|sign
3-59|Wall plaque|6|sign
3-5A|Plate on a table|6|food
3-5B|Water trough|6|basin
3-5C|Bookshelf|6|books library
3-5D|Forge (metal)|6|smithy anvil
3-5E|Bird cage|6|cage
3-5F|Bottles|6|potions
3-60|Warp door (left)|0|teleport
3-61|Warp door (right)|0|teleport
3-62|Swamp island|1|grass
3-63|Wall hook|6|anchor
3-64|Lion face|6|statue
3-65|Floor plate|6|tile
3-66|Wall trim|0|border
3-67|Cracked wall (top wall, bomb it)|0|bomb hole secret
3-68|Cracked wall (top wall, bomb it)|0|bomb hole secret
3-69|Cracked wall (left wall, bomb it)|0|bomb hole secret
3-6A|Cracked wall (right wall, bomb it)|0|bomb hole secret
3-6B|Gargoyle statue|6|statue demon
3-6C|Water grate (top)|2|flood
3-6D|Water grate (top)|2|flood
3-6E|Water grate (left)|2|flood
3-6F|Water grate (right)|2|flood
3-70|Light from a window|6|sun beam
3-71|Floor light (second layer)|6|beam
3-72|Trinexx's shell|6|boss
3-73|Whole floor is a pit|2|hole fall
3-74|Boss door|0|entrance big
3-75|Small golden chest|4|treasure box
3-76|Triforce wall|0|ornament gold
3-77|Triforce wall|0|ornament gold
3-78|Triforce floor|1|ornament gold
3-79|Icy wall|0|frozen
3-7A|Ring of skulls|6|bones
3-7B|Vitreous' floor|1|boss slime
3-7C|Floor arrow ↑|6|direction up
3-7D|Floor arrow ↓|6|direction down
3-7E|Floor arrow →|6|direction right
3-7F|Floor arrow ←|6|direction left
";

    private static Dictionary<(int, int), (string Name, int Kind, string Words)> s_table;

    private static Dictionary<(int, int), (string, int, string)> Load()
    {
        if (s_table != null) return s_table;
        var t = new Dictionary<(int, int), (string, int, string)>();
        foreach (var line in Table.Split('\n'))
        {
            var f = line.Trim().Split('|');
            if (f.Length < 4) continue;
            var k = f[0].Split('-');
            t[(int.Parse(k[0]), Convert.ToInt32(k[1], 16))] = (f[1], int.Parse(f[2]), f[3]);
        }
        return s_table = t;
    }

    /// <summary>A piece's plain name, heading and search words; null when it has none here.</summary>
    public static (string Name, string Kind, string Words)? Of(int family, int id) =>
        Load().TryGetValue((family, id), out var v) ? (v.Item1, RoomLook.Kinds[v.Item2], v.Item3) : null;
}
