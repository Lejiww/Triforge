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
| **Dungeon Overview** | The rooms and the floors of a dungeon: see [Rooms and dungeons](GD-Editor-Rooms#the-dungeon-overview) |
| **Story** | The switches, variables and common events of the whole project, and where they are used: see [The story](GD-Editor-Story) |
| **Tiles** | The tileset and its tools, tile by tile: see [Maps](GD-Editor-Maps) |
| **Terrain** | Brushes that draw a landscape: you draw the shape, the edges and corners are set for you. The key **T** opens it too. In a room it is called **Walls & floors** |
| **Buildings** | Houses, shops, castles, temples, bridges and tunnels |
| **Events** | The event layer (F7), with pictures of what can be put on the map: see [Events](GD-Editor-Events#putting-things-on-the-map) |
| **Generate** | A terrain, a village, a dungeon, a cave or a whole world, made from a number (the *seed*) and a few settings |

They are made for the ground layer of **a map of your own**. On the game's own areas, **Terrain** has only paths, lakes, cliffs,
groves, meadows, shrubs and plain ground. In a room, **T** draws walls, floors and furniture: see
[Rooms and dungeons](GD-Editor-Rooms#draw-walls-and-floors).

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
2. Choose a brush. They are in three groups: **Terrain**, **Nature** and **Objects**. **Find a brush…** searches them by name.
3. Drag on the map. **Freehand**, **Rectangle** and **Ellipse** choose the shape. The map shows the result while you drag.

| Group | Brushes |
|---|---|
| **Terrain** | **Path**, **Lake**, **Cliff**, **Hills / ramps**, **Waterfall**, **Ground**, **Water**, **Pattern**, **Soften edges**, **Reset ground** |
| **Nature** | **Grove**, **Meadow**, **Biome**, **Regions**, saplings, flowers, ferns, shrubs, the trees and bushes of this map, **Shuffle plants**, **Erase plants** |
| **Objects** | **Bridges**, **Buildings**, and large things such as rocks and ruins |

- **Apply at once**, on, puts each stroke on the map when you let go; **Done** ends. Off, you work on a draft: a drag adds, a
  drag with the right button takes away, **Apply** (Enter) puts it on the map, **Cancel** (Escape) forgets it. Some brushes, such as the hills, always begin with a draft.
- **[** and **]** make the brush thinner or wider. A path needs 3 tiles to have both its borders.
- A lake or a cliff is not drawn over an event or Link's start: the map shows the squares in the way. **Clear obstructions** takes
  away the trees and rocks under the brush; **Keep existing scenery** draws around them.
- **Match the ground's colour** gives the grass at the edge of a path, a lake or a cliff the colour of the ground you draw on: dead grass,
  the desert's sand or dirt. It uses the game's own pictures and colours; where the game has no such tile, one of the free tiles is used for it.
  It is off in **Vanilla**, until you turn it on. To change what you drew before, turn on **Refine existing terrain** with it.
- **Pin brush** keeps a brush in the bar below.

### Hills and ramps

**Hills / ramps** makes high ground that Link can climb, on up to seven levels.

1. Choose **Level 1 · Foothill** and drag a large shape.
2. Choose **Level 2 · Ridge** and drag a smaller shape inside the first one. Leave some tiles between the edges: that is where Link walks.
3. Choose **Open ramp** and drag from the foot of the hill to its top. Without a ramp Link cannot go up.
4. Turn on **Show ledges and crossings**: red is solid rock, gold is a ramp. Is there a way to the top?
5. Press **Apply**.

- **Terraced hill · auto ramp** makes all levels and their ramps in one drag. Give it room: about 24 × 24 tiles for three levels.
- **Raise one level**, **Lower one level** and **Flatten to ground** change a hill you have. **Close ramp** takes a ramp away. **Hang vines** and **Trim vines** change only its look.
- A hill stops at the map's edge or goes on past it: **Continue cliff off map**, **Close cliff at map edge**.
- A path drawn from one hill to another becomes a bridge. **Bridge gaps between hills** turns that on.
- Drawing over an old **Cliff** makes it a hill. **Rebuild saved edges** gives hills from an older version the new look; you see it first.

### Waterfalls, bridges, tunnels

- **Waterfall**: drag across the front of a cliff or a hill. The brush width makes a thin or a wide one. **Auto · match the pool** takes the colour of the water below; **Remove** takes it away.
- **Bridges**: **Timber bridge** over water or a gap, or **Tunnel through hill**: Link can walk through it, and over it. **Remove crossing** takes one away.

### Plants, biomes and regions

- **Biome** plants what grows in one kind of land, one thing at a time or all together: birches, cherry trees, giant mushrooms, crystals,
  swamp water, lava. Lava burns Link; the magenta spring poisons him: it takes his magic, then his hearts.
- **Regions** draws the ground of a land: mountain, swamp, desert, forest, the Dark World's grounds, basalt. Where two of them meet, they blend.
  **Restore local ground** puts the map's own ground back.
- **Shuffle plants** puts other plants in the place of those there: all, only trees, only bushes, or only grass and flowers. **Erase plants** takes them away.
- On a Dark World map, **Classic · original game** has the plants the game has there, **Extended · custom biomes** has more.

### Your own patterns and mending

- **Pattern** repeats the tiles you have chosen over the shape you drag. Choose them with a right drag, 3 × 3 or 5 × 3. Empty squares leave the map as it is.
- **Pick tiles from the map**, under the brushes, makes a brush of a patch of ground you see on the map: a right drag over 3 × 3 tiles, or 5 × 3 with the inward corners. Then drag, and the
  patch grows with its edges, as with the [auto-edge brush](GD-Editor-Maps#the-auto-edge-brush).
- **Soften edges** rounds the bends of paths and the banks of lakes. Where Link can walk stays the same.
- **Reset ground** makes flat ground again. Buildings, events and crossings stay.

## Buildings

The tab **Buildings** has three sides: **Whole** buildings, **Parts** to build with, and **Edit** to change one. **Find a building or a part…** searches, and a list of regions (**Village**, **Castle**, **Eastern
Ruins**, **Death Mountain**, **Desert**...) shows what fits there.

### Put up a house

1. Open **Buildings**, **Whole**, and choose **Kakariko house**.
2. Choose its storeys, its **Roof**, its **Finish** and where its door is.
3. Tick **With rooms inside** if Link is to go in: a furnished room is made for each floor, with its stairs and its door. Not ticked, the house is only a front; rooms can
   be added later.
4. Click the map for the usual size, or drag for another one. Leave some tiles free before the door.
5. Press **Apply** (Enter). A right click takes a building of the draft away.

- There are houses, a shop, huts, a castle, a sanctuary, shrines, ruins, and the fronts of dungeons. **Village block** is a group of houses.
- **Add villagers and shops** puts people at home and outside, and things to sell in the shops. It needs the rooms.
- **Clear obstructions** takes away the trees and rocks in the way. Off, a building is refused where there is something.

### Build with parts

**Parts** has walls, roofs, windows, doors, arches, pillars, steps, fences and paving, one at a time, and those of the region chosen.

- A castle wall turns and joins by itself as you drag. With **Rectangle** it closes all around. A right drag opens a gate in it.
- Balconies and cliff faces are only pictures: Link cannot climb them.
- A door you put with the parts is only a picture, too. To lead somewhere it needs an event: see [Doors and entrances](GD-Editor-Rooms#from-a-map-of-your-own).

### Change a building

Open **Edit**, choose what to change, then click the building.

| Choice | What it does |
|---|---|
| **Resize footprint** | Makes it larger or smaller |
| **Change roof**, **Change finish**, **Change height** | Its look, its storeys. The door stays where it is |
| **Add interiors** | Makes its rooms |
| **Open interior** | Goes in |
| **Add villagers** | Somebody lives there |
| **Remove building** | Takes it away |

## Generate

Choose what to make: a window opens with its settings and a picture of the result. **Nothing changes in your project before you press the
last button** (**Apply terrain**, **Create world**…), and one Ctrl+Z takes it all back. In **Vanilla**, **Part of the map** uses the game's own tiles only.

| Choice | What it makes |
|---|---|
| **Whole map** | The landscape of the whole map: [ground, hills, water, plants, rocks, paths](#whole-map) |
| **Part of the map** | A wild landscape inside the shape you draw |
| **Enemies and people** | [Groups of enemies and people](#enemies-and-people) on this map |
| **Clean up edges** | The borders of the lakes, paths and cliffs already drawn, made again. Grey until there are some |
| **Village** | [Streets and houses](#village) |
| **World** | [Several maps](#world) joined by roads and rivers |
| **Dungeon**, **Cave** | [Floors, rooms, doors, keys and stairs](#dungeon-and-cave) |

Each has a **Seed**: a number. The same seed and the same settings make the same place again; a new seed makes another. A seed kept from an older version gives
another place now. What is already made in your project does not change.

### Whole map

1. Open a map of your own, then **Generate › Whole map**.
2. Choose the land: **Mixed woodland**, **Birch forest**, **Marshland**, **Rocky uplands**, **Flower meadow**, one of the Dark World, **Volcanic badlands**...
3. Press **New seed** until you like the picture.
4. Open **Ground**, **Elevation**, **Water**, **Vegetation**, **Geology** or **Paths** and move the sliders. **Lock** keeps a part as it is while you try other seeds.
5. Press **Apply terrain**.

**Create hills** and **Connect paths** make the high ground and the ways to it. **Mountain ridges** makes the ridges more or less broken; at zero, the
hills are closed. **Ledges**, over the picture, shows where Link can climb. No tunnel is made by itself: put them where you want them.

### Enemies and people

1. Open your map, then **Generate › Enemies and people**.
2. Choose the **Habitat**, or leave **Auto**: it says which enemies live there.
3. All numbers begin at zero. Set how many groups of enemies, how many **Enemies per roaming band**, and how many people.
4. Look at the picture: gold is an enemy, blue a person.
5. Press **Put them on the map**.

Each one is an ordinary event from then on: move it, change it, delete it.

### Village

1. Open a map with some flat ground, then **Generate › Village**.
2. Click the place in the picture, or drag a rectangle.
3. Choose the **Street plan** (**Village green**, **Market street**, **Winding lanes**, **Follow terrain**), the number of **Buildings** and the **Architecture**.
4. If you want them, tick **With rooms inside**, **Include a shop** and **Add villagers and shops**. People and shops need the rooms.
5. Press **Apply village**.

### World

1. **World › New world**: its name, how many maps wide and tall, the size of its maps, and its seed. **Shuffle** takes another one;
   **Compare seeds** shows several at once.
2. **Terrain**, **Height**, **Scenery** and **Biomes** change the land. **Terrain shape** makes an island, islands, a continent or an inland sea. **Presets** has some lands ready (**River country**,
   **High mountain passes**, **Flooded forest**...), and keeps your own.
3. **Population** adds villages, caves, dungeons and enemies, for each kind of land. All are at zero at first.
4. **Inspect & paint** draws on the whole world before it is made.
5. **Create world** adds the maps to your project. The maps you had stay as they are.

- **Open borders**: Link walks from a map to the next anywhere on dry land. Off, only by the roads.
- **Also create Dark World**: a second world under the first one, with portals between them.
- **Start new games here**: Link begins his game in this world.
- **Hold terrain seed** and **Hold scenery seed** keep one half of what you like while you shuffle the other.
- Begin small: 2 × 2 maps show whether you like the settings. A large world takes longer to draw.

For one map only, right click it in the map tree: **Generate Dark World…** makes its other side, with a portal there and back. It needs a free place of 3 × 5 tiles for it.

### Dungeon and cave

1. **Generate › Dungeon**. Give it a name and a look, one of the game's dungeons.
2. Choose a **Floor layout** and how many **Rooms per floor**, then press **Generate**. Or draw the rooms yourself: **Draw**, and drag from a room to the next to join them. A right drag erases.
   What you drew, outlined in gold, stays when you press **Generate** again.
3. Add floors: **Tower ↑** goes up, **Depths ↓** goes down.
4. Under **Keys and doors** choose how the ways are locked. **Open doors** is the start; **Balanced locks** locks some doors and puts their keys into the dungeon.
5. Under **Details** set enemies, treasure, pits, spikes and traps. At zero, there is none.
6. Press **Inspect**, click a room and choose what it is: a guard, a treasure, a rest.
7. Under **Overworld entrance** choose the place outside that leads in. The editor makes the door and the way back.
8. Press **Create dungeon**.

- The ways Link must take, the entrances and the stairs stay clear.
- **Encounter patterns** gives the rooms a theme: pillars, spikes, rollers, a fenced chasm.
- **Cave** works in the same way, with other looks and a **Cave layout**. It has no enemy and no treasure until you ask for them.
- Afterwards it is a dungeon as any other: change its rooms as told in [Rooms and dungeons](GD-Editor-Rooms). **Draw dungeon…**, in the [Dungeon Overview](GD-Editor-Rooms#the-dungeon-overview), adds rooms
  to it later.
- **Map › Bigger dungeon entrances…** and **Bigger cave entrances…** give the entrances made on a map before a larger front, where there is room.

Test the whole way once: from outside to the boss, and out again.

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
