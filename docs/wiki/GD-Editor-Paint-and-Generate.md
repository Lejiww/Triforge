# GD Editor: Terrain, Buildings, Generate

Draw a landscape, put up buildings, or have a whole place made for you, in the [GD Editor](GD-Editor). You choose what
you want, a lake or a village, and the editor puts the right tiles, borders included. Everything is drawn from your own
copy of the game. These tools are the work of SageAzakaela.

## The pages and the tabs

They are in the row under the menus: the pages first, then the tabs of the map.

| Page or tab | What it opens |
|---|---|
| **Map** | The map open |
| **World Overview** | All your maps side by side ([below](#world-overview)) |
| **Dungeon Overview** | The rooms and the floors of a dungeon: see [Maps](GD-Editor-Maps#the-dungeon-overview) |
| **Story** | The switches, variables and common events of the whole project, and where they are used |
| **Tiles** | The tileset and its tools, tile by tile: see [Maps](GD-Editor-Maps) |
| **Terrain** | Brushes that draw a landscape: you draw the shape, the edges and corners are set for you. The key **T** opens it too. In a room it is called **Walls & floors** |
| **Buildings** | Houses, shops, castles, temples, bridges and tunnels |
| **Events** | The event layer (F7), with pictures of what can be put on the map: see [Events](GD-Editor-Events#putting-things-on-the-map) |
| **Generate** | A terrain, a village, a dungeon, a cave or a whole world, made from a number (the *seed*) and a few settings |

They are made for the ground layer of **a map of your own**. On the game's own areas, **Terrain** has only paths, lakes, cliffs,
groves, meadows, shrubs and plain ground. In a room, **T** draws floors and furniture.

The settings of the brush chosen are in a bar over the map. **Side panel** and **Bar below**, at the right, choose where the brushes
themselves are: in a panel at the left, or under the map. **Hide panels** (Tab) hides every panel and leaves the map and its tools;
**Layout** moves, opens and closes them one by one ([Your own layout](GD-Editor#your-own-layout)).

### Vanilla, Vanilla+ or All tiles

**Allowed**, in the same row, says what you draw with. The choice is kept with the project, and Ctrl+Z takes it back.

| Choice | What you draw with |
|---|---|
| **Vanilla** | The game's own tiles only. Lakes and cliffs are shaped so that their borders close with them, and a path is at least 2 tiles wide |
| **Vanilla+** | The same artwork, and new tiles put together from the game's small squares where a narrow path has no corner of its own |
| **All tiles** | The game's tiles, your own tilesets, and the grounds, blends and buildings the editor makes from them |

What is already on your maps stays as it is when you change. Most brushes work in both.

Don't want these tools? **Tools › Terrain, Buildings and Generate** turns them off; what they made stays.

## Terrain

1. Press **T**, or **Terrain**.
2. Choose a brush: **Terrain** (path, lake, cliff, hills and ramps, waterfalls, crossings), **Nature** (grove, meadow, trees, flowers, ferns,
   shrubs, regions) or **Buildings**. **Find a brush…** searches them by name.
3. Drag on the map. **Freehand**, **Rectangle** and **Ellipse** choose the shape. The map shows the result while you drag.

- **Apply at once**, on, puts each stroke on the map when you let go; **Done** ends. Off, you work on a draft: a drag adds, a
  drag with the right button takes away, **Apply** (Enter) puts it on the map, **Cancel** (Escape) forgets it.
- **[** and **]** make the brush thinner or wider. A path needs 3 tiles to have both its borders.
- A lake or a cliff is not drawn over an event or Link's start: the map shows the squares in the way. **Clear obstructions** takes
  away the trees and rocks under the brush; **Keep existing scenery** draws around them.
- **Match the ground's colour** gives the grass at the edge of a path, a lake or a cliff the colour of the ground you draw on: dead grass,
  the desert's sand or dirt. It uses the game's own pictures and colours; where the game has no such tile, one of the free tiles is used for it.
  It is off in **Vanilla**, until you turn it on. To change what you drew before, turn on **Refine existing terrain** with it.
- **Pin brush** keeps a brush in the bar below.
- **Hills / ramps** makes hills on several levels, with ramps to climb them, up to level 7. A path drawn from one hill to another becomes a bridge.
  **Raise one level** and **Lower one level** change a hill without making it flat. A cliff stops at the map's edge or goes on past it:
  **Continue cliff off map**, **Close cliff at map edge**.
- **Bridges** makes a wooden bridge, or a tunnel through a hill: Link can walk through it, and over it.
- **Biome** plants what grows in one kind of land, one thing at a time or all together: birches, cherry trees, giant mushrooms, crystals,
  swamp water, lava. Lava burns Link; the magenta spring poisons him: it takes his magic, then his hearts.
- **Regions** draws the ground of a land: mountain, swamp, desert, forest, the Dark World's grounds, basalt. Where two of them meet, they blend.

## Buildings

Choose **House**, **Shop**, **Hut**, **Castle**, **Temple** or **Block** (a group of houses), then click for the usual size or drag for another one.

- **Roof**, **Finish** and **Height** change a building, now or later.
- **Generate interiors** makes a furnished room for each floor, with its stairs and its door. **Open interior** goes in to change it.
- **Add villagers and shops** puts people at home and outside, and things to sell in the shops.
- **Clear obstructions** takes away the trees and rocks in the way. Off, a building is refused where there is something.
- **Pieces** builds with walls, roofs, doors and arches one at a time. Choose a region to have its own: castle, village, Eastern Ruins,
  Death Mountain, Lost Woods, desert, lake and wetlands, Zora Domain, Dark World. The pieces named **Smart** turn and join by themselves
  as you draw. Balconies and cliff faces are only pictures: Link cannot climb them.
- **Bridge** and **Tunnel** are the same as in **Terrain**.

## Generate

Choose what to make: a window opens with its settings and a picture of the result. **Nothing changes in your project before you press the
last button** (**Apply terrain**, **Create world**…), and one Ctrl+Z takes it all back. In **Vanilla**, **Part of the map** uses the game's own tiles only.

| Choice | What it makes |
|---|---|
| **Whole map** | The landscape of the whole map: ground, hills, water, plants, rocks, paths. A part you like can be locked while you change the others |
| **Part of the map** | A wild landscape inside the shape you draw |
| **Village** | Streets and houses, with their rooms, people and shops if you ask for them |
| **Enemies and people** | Octoroks on the open ground, up to twelve. Each one is an ordinary event you can move or change |
| **World** | Several maps joined by roads and rivers (below) |
| **Clean up edges** | The borders of the lakes, paths and cliffs already drawn, made again |
| **Dungeon** | Floors, rooms, doors, keys and stairs. Draw the rooms yourself, or let it do so |
| **Cave** | The same for a cave |

- **A dungeon** has some enemies, treasure, pits, spikes and moving traps from the start. Each has its slider: at zero, there is none.
  The ways Link must take, the entrances and the stairs stay clear. Locked doors come only when you ask for them.
- **A cave** has no enemy and no treasure until you ask for them.
- **Cliffs** can go on past the edge of a map. **Mountain ridges**, in **Whole map**, makes the ridges more or less broken; at zero, the
  hills are closed.
- **No tunnel is made by itself**: put them where you want them, with **Buildings**.
- A seed kept from an older version gives another place now. What is already made in your project does not change.

### A whole world

1. **World › New world**: its name, how many maps wide and tall, the size of its maps, and its seed. **Shuffle** takes another one;
   **Compare seeds** shows several at once.
2. **Terrain**, **Height**, **Scenery** and **Biomes** change the land; **Presets** has some ready, and keeps your own.
3. **Population** adds villages, caves, dungeons and enemies, for each kind of land. All are at zero at first.
4. **Inspect & paint** draws on the whole world before it is made.
5. **Create world** adds the maps to your project. The maps you had stay as they are.

- **Open borders**: Link walks from a map to the next anywhere on dry land. Off, only by the roads.
- **Also create Dark World**: a second world under the first one, with portals between them.
- **Start new games here**: Link begins his game in this world.

## World Overview

It shows your maps side by side, as they join each other, to check a world at a glance.

- **Fit World** shows all of it; **Connections**, **Boundaries**, **Names**, **Entrances** and **Collision** choose what is written over it.
- Click a map to see its neighbors and its warnings, such as a way out that leads nowhere. Double click it to edit it.
- For a world made by **Generate**, **Paint world** draws its land across the borders of its maps.

### Draw on the whole world

The tiles of your maps can be changed here, without opening each map.

| Tool | Key | What it does |
|---|---|---|
| **Select** | V | Chooses a map and moves the view |
| **Pencil** | B | Puts the tiles chosen on the ground layer |
| **Erase** | E | Puts the map's own ground back. **[** and **]** change its size |
| **Pick** | I | A drag takes a block of tiles of any map, to put it down elsewhere |

- **Choose tiles…** opens the tiles of the whole game; **Tiles from the Map page** takes the tiles you had chosen there.
- **Selected map** stops at the edges of the map chosen. **All visible maps** draws across them.
- A drag is one step: one Ctrl+Z takes it back on every map it touched.
- A right click opens the map there, picks, draws or erases once, or goes inside a house or a cave.

### Put your maps side by side

Link walks from one of your maps to the next over the side they share, wherever both have open ground there. The blue marks
show where.

1. Open **World Overview**. **Move maps** is on by itself when you placed your maps by hand; press it for a generated world.
2. Drag a map to a side of another one: its place shows in blue, with the name of the map it goes beside. Let go.
3. Away from every other map, it is on its own again. **Escape** gives up the drag, **Ctrl+Z** takes back the last move.

Without dragging: click a map, and under **Neighbors** choose the map on each of its four sides. **Nothing** takes it away.

- **New map** asks for it too: **Place**, then a side and a map. The new map is made as large as the one it goes beside.
- **Map › Put maps side by side...**, or a right click on a map in the tree and **Put beside another map…**, brings you there.
- The picture follows Link from one map to the next when both have 32 × 32 tiles or more and their shared sides are as long.
  Otherwise it closes and opens again between them. **Make them match**, under **Neighbors**, gives both the right size.
- With a map open, **Ctrl** and an arrow opens the map beside; its name is on the edge too. **N** shows the maps around it: see
  [Views that help](GD-Editor-Maps#views-that-help).

## Good to know

- Make a copy of your project before trying these tools on it: the GD Editor is a demo, not a finished program.
- A project that uses them needs Triforge 1.0.9 or later.
- **Test play** (F9) shows the place as Link will see it.
- The grounds they blend are kept as changes to your own copy of the game, never as pictures of its tiles. They go with
  [**Share my game**](GD-Editor-Testing-and-Sharing), like the rest.
