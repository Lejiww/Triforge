# Dungeon room objects

Names from the zelda3 sources (`dungeon.c`, `LoadType1ObjectSubtype1/2/3`). Each line: the ids that draw the
same thing, and its name ([L-R] stretches left to right with the size, [U-D] top to bottom, [4-way] both;
(HIGH)/(LOW) wall heights; [N]/[S]/[W]/[E] the wall side). Make them with:

| Family | Ids | Make with |
|---|---|---|
| 1: stretchable | 0x00-0xF7 | `new RoomObject(id, x, y, sizeX, sizeY)` (size 0-3 each) |
| 2: single pieces | 0x00-0x3F | `RoomObject.MakeHigh(id, x, y)` |
| 3: special | 0x00-0x7F | `RoomObject.MakeExtended(id, x, y)` |

x, y: 8-pixel tiles from the room's top left (0-63). Chests (`MakeExtended(0x19)`, big `0x31`) take their content
from `RoomDefinition.Chests` in order. The surest way to build a room: `Game.World.Rooms.Get` a game room close to the idea,
then edit its lists (log `room.Objects[layer]` to see how the game places walls, floors and doors).


## Family 1 (stretchable, Make)

| Ids | Name |
|---|---|
| 0xb8 0xb9 | Blue Switch Block [L-R] |
| 0xb6 0xb7 | [N]Wall Decor: 1/2 [L-R] |
| 0x9 0x0c 0x0d 0x10 0x11 0x14 | / Wall Wood Bot (HIGH) [NW] |
| 0x0a 0x0b 0x0e 0x0f 0x12 0x13 | \ Wall Tile2 Bot (HIGH) [SW] |
| 0x15 0x18 0x19 0x1C 0x1D 0x20 | / Wall Tile Top (LOW)[NW] |
| 0x21 | Mini Stairs [L-R] |
| 0x22 | Horz: Rail Thin [L-R] |
| 0x29 0x2a 0x2b 0x2c 0x2d 0x2e | Pit [N]Edge [L-R] |
| 0x3f 0x40 0x41 0x42 0x43 0x44 | Water Edge [L-R] |
| 0x2f | Rail Wall [L-R] |
| 0x30 | Rail Wall [L-R] |
| 0x31 0x32 | Unused -empty |
| 0x33 | Red Carpet Floor [L-R] |
| 0xb2 0xba | Floor? [L-R] |
| 0x34 | Red Carpet Floor Trim [L-R] |
| 0x36 0x37 | [N]Curtain [L-R] |
| 0x38 | Statue [L-R] |
| 0x39 0x3d | Column [L-R] |
| 0x3a 0x3b | [N]Wall Decor: [L-R] |
| 0x3c | Double Chair [L-R] |
| 0x3e 0x4b | [N]Wall Column [L-R] |
| 0x47 | Unused Waterfall [L-R] |
| 0x4c | Bar [L-R] |
| 0x4d 0x4e 0x4f | Bar [L-R] |
| 0x50 | Cane Ride [L-R] |
| 0x51 0x52 | [N]Canon Hole [L-R] |
| 0x55 0x56 | [N]Wall Torches [L-R] |
| 0xbb | N/A |
| 0x5f | Long Horz: Rail [L-R] |
| 0x60 | Ceiling [U-D] |
| 0x92 0x93 | Blue Peg Block [U-D] |
| 0x61 0x62 0x90 0x91 | [W]Wall Vert: [U-D] |
| 0x65 0x66 | [W]Wall Column [U-D] |
| 0x67 0x68 | [W]Wall Pit [U-D] |
| 0x7d | Pipe Ride [U-D] |
| 0x69 | Vert: Rail Thin [U-D] |
| 0x6a 0x6b | [W]Pit Edge [U-D] |
| 0x79 0x7a | Water Edge [U-D] |
| 0x8d 0x8e | [W]Edge [U-D] |
| 0x6c | [W]Rail Wall [U-D] |
| 0x6d | [E]Rail Wall [U-D] |
| 0x70 0x94 | Red Floor/Wire Floor [U-D] |
| 0x71 | Red Carpet Floor Trim [U-D] |
| 0x73 0x74 | [W]Curtain [U-D] |
| 0x75 0x87 | Column [U-D] |
| 0x76 0x77 | [W]Wall Decor: [U-D] |
| 0x78 0x7b | [W]Wall Top Column [U-D] |
| 0x7c | Cane Ride [U-D] |
| 0x7f 0x80 | [W]Wall Torches [U-D] |
| 0x81 0x82 0x83 0x84 | [W]Wall Decor: [U-D] |
| 0x85 0x86 | [W]Wall Canon Hole [U-D] |
| 0x88 | Large Vert: Rail [U-D] |
| 0x89 | Block Vert: [U-D] |
| 0x8a | Long Vert: Rail [U-D] |
| 0x8b 0x8c | [W]Vert: Jump Edge [U-D] |
| 0x8f | N/A |
| 0x95 | Fake Pot [U-D] |
| 0x96 | Hammer Peg Block [U-D] |
| 0xa0 | / Ceiling [NW] |
| 0xa5 0xa9 | / Ceiling [Trans][NW] |
| 0xa1 | \ Ceiling [SW] |
| 0xa6 0xaa | \ Ceiling [Trans][SW] |
| 0xa2 | \ Ceiling [NE] |
| 0xa7 0xab | \ Ceiling [Trans][NE] |
| 0xa3 | / Ceiling [SE] |
| 0xa8 0xac | / Ceiling [Trans][SE] |
| 0xa4 | Hole [4-way] |
| 0xb0 0xb1 | [S]Horz: Jump Edge [L-R] |
| 0xb5 | N/A |
| 0xbc | fake pots [L-R] |
| 0xbd | Hammer Pegs [L-R] |
| 0xc0 0xc2 | Ceiling Large [4-way] |
| 0xc1 | Chest Pedastal [4-way] |
| 0xc3 | Falling Edge Mask [4-way] |
| 0xd7 | overlay tile? [4-way] |
| 0xc4 | Doorless Room Transition |
| 0xdb | Floor2 [4-way] |
| 0xcd | Moving Wall Right [4-way] |
| 0xce | Moving Wall Left [4-way] |
| 0xdc | Chest Platform? [4-way] |
| 0xdd | Table / Rock [4-way] |
| 0xde | Spike Block [4-way] |

## Family 2 (single pieces, MakeHigh)

| Ids | Name |
|---|---|
| 0x04 0x05 0x06 0x07 | Wall Outer Corner (HIGH) [NW] |
| 0x0c 0x0d 0x0e 0x0f | Wall Outer Corner (LOW) [NW] |
| 0x10 0x11 0x12 0x13 | Wall S-Bend (LOW) [N1] |
| 0x14 0x15 0x16 0x17 | Wall S-Bend (LOW) [W1] |
| 0x18 0x19 0x1a 0x1b | Wall Pit Corner (Lower) [NW] |
| 0x1d 0x21 0x26 | Statue |
| 0x1e | Star Tile Off |
| 0x1f | Star Tile On |
| 0x20 | Torch Lit |
| 0x22 0x28 | Weird Bed |
| 0x23 | Table |
| 0x2a | Wall Painting |
| 0x2c | ??? |
| 0x2d | Floor Stairs Up (room) |
| 0x2e | Floor Stairs Down (room) |
| 0x2f | Floor Stairs Down2 (room) |
| 0x30 | Stairs [N](unused) |
| 0x31 | Stairs [N](layer) |
| 0x32 | Stairs [N](layer) |
| 0x33 | Stairs Submerged [N](layer) |
| 0x35 | Water Ladder |
| 0x36 | Water Ladder Inactive |
| 0x37 | Water Gate Large |
| 0x38 | Door Staircase Up R |
| 0x39 | Door Staircase Down L |
| 0x3a | Door Staircase Up R (Lower) |
| 0x3b | Door Staircase Down L (Lower) |
| 0x3c | Sanctuary Wall |
| 0x3e | Church Pew |
| 0x3f | used in hole at the smithy dwarves |

## Family 3 (special, MakeExtended)

| Ids | Name |
|---|---|
| 0x00 | Water Face Closed |
| 0x01 | Waterfall Face |
| 0x02 | Waterfall Face Longer |
| 0x03 0x0e | Cane Ride Spawn [?]Block |
| 0x04 0x05 0x06 0x07 | Cane Ride Node [4-way] |
| 0x0d 0x17 | Prison Cell |
| 0x12 | Rupee Floor |
| 0x15 | BG2 |
| 0x16 | Single Hammer Peg |
| 0x18 | Cell Lock |
| 0x19 | Chest |
| 0x1b | Stair |
| 0x1c | Stair [S](Layer) |
| 0x1d | Stair Wet [S](Layer) |
| 0x1e | Staircase going Up(Up) |
| 0x1f | Staircase Going Down (Up) |
| 0x20 | Staircase Going Up (Down) |
| 0x21 | Staircase Going Down (Down) |
| 0x26 | Staircase Going Up (Lower) |
| 0x27 | Staircase Going Up (Lower) |
| 0x28 | Staircase Going Down (Lower) |
| 0x29 | Staircase Going Down (Lower) |
| 0x2a | Dark Room BG2 Mask |
| 0x2b | Staircase Going Down (Lower) not really |
| 0x2c | Large Pick Up Block |
| 0x2d | Agahnim Altar |
| 0x2e | Agahnim Room |
| 0x2f | Pot |
| 0x30 | ?? |
| 0x31 | Big Chest |
| 0x32 | Big Chest Open |
| 0x33 | Stairs Submerged [S](layer) |
| 0x3a 0x3b | Pipe Ride Mouth [S] |
| 0x3c 0x3d 0x5c | Pipe Ride Mouth [E] |
| 0x47 | Bomb Floor |
| 0x48 0x66 0x6b 0x7a | Fake Bomb Floor |
| 0x4d 0x5d | Forge |
| 0x5b | Water Troof |
| 0x5a | Plate on Table |
| 0x60 0x61 | Left/Right Warp Door |
| 0x69 0x6a 0x6e 0x6f | Left Crack Wall |
| 0x70 | Window Light |
| 0x71 | Floor Light Blind BG2 |
| 0x72 | TrinexxShell  Boss Goo/Shell BG2 |
| 0x73 | Entire floor is pit, Bg2 Full Mask |
| 0x74 | Boss Entrance |
| 0x7b | Vitreous Boss? |
