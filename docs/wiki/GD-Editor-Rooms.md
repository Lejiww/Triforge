# GD Editor: Rooms and Dungeons

How to build indoors in the [GD Editor](GD-Editor): a room's walls and floors, its chests, doors and traps, its puzzles, and whole
dungeons, houses and caves of your own.

To have a whole dungeon or a cave made for you first, and change it after, see
[Generate](GD-Editor-Paint-and-Generate#dungeon-and-cave).

A room is not drawn tile by tile as an outside map is. It is built from the game's room pieces, drawn by the game one after the other, then its
doors, pushable blocks and torches. Its grid is 8 pixels.

## Your first room

1. **Map › New map...**, **Kind**: **Dungeon** (or **House**). Give it a name and a look. Its first room opens.
2. Press **T** for the tab **Walls & floors**. Choose **Walls** and drag over the room: a wall. Choose **Floors** and drag: another floor. Press **Apply room**.
3. Open the tab **Tiles**. Under **Dungeon objects** press **Chest**, choose what is inside, and click the floor.
4. Open the tab **Events**, press **Enemies**, choose one and click the floor.
5. Press **F9** and walk through it. Then **Ctrl+S**.

To let Link get there, lead a door of one of your maps to it: see [Doors and entrances](#doors-and-entrances).

## The room's layers

The list over the map, or the keys **1**, **2** and **3**, choose the layer you draw on.

| Layer | Key | What it holds |
|---|---|---|
| **1 • Floor & walls** | 1 or F5 | The main layer: floor and walls |
| **2 • Below** | 2 | The room's second background: the floor seen through the main one, or a layer drawn with it, depending on the room |
| **3 • On top** | 3 or F6 | What is drawn on top |
| **Events** | F7 | Its sprites, chests, pots and events with commands |

- A room shows its second background only when **Second layer** is not **Off** in its [properties](#what-a-room-does).
- On the same layer, a piece further down the room covers one further up: **Lower pieces cover higher ones**. Turned off, what you draw last is on top. Where
  Link can walk stays the same.
- **View › Hide the room's layer 1 / 2 / 3** hides a layer's pieces; nothing is changed by it.

## Draw walls and floors

The tab **Walls & floors** (**T**) draws in a room as with a brush. You see the result before anything changes.

| Tool | What it does |
|---|---|
| **Walls** | Adds walls. They join the walls beside them, over up to two bare tiles |
| **Carve** | Opens a way. Drag from one floor through the wall to the other. A right drag puts the wall back |
| **Floors** | Lays another floor or a carpet |
| **Pits** | Holes Link falls into. With **Damage and return Link**, they hurt him and put him back instead |
| **Railings** | Fences. Drag a straight line, or choose **Rectangle** for a fence all around |
| **Furniture**, **Debris**, **Decor** | Single things: beds, shelves, broken stone, statues. A click puts one, a drag repeats it. **Find a piece…** searches |
| **Erase** | Takes away what you drew |

- **Brush**, **Rectangle** and **Ellipse** are the three ways to drag. **Brush width** makes the brush wider. A right drag takes your strokes away again.
- **Apply room** keeps it. **Cancel** throws it away. **Original** shows the room as it was.
- **Collision** shows where Link can walk: red stops him, dark purple is a pit, blue is water.
- The outer wall, the doors, and the tiles where something stands are protected.
- **Include other room styles** adds the furniture of every other place. It keeps its own colours.
- **Fill & carve** fills the room with rock, all but the places of doors and events. Then **Carve** your ways through it: good for a cave.
- **Reset walls** takes away the walls you painted and closes what you carved; floors and furniture stay. **Refresh walls & art** makes the joins again in an older room.

### Room presets and furniture

**Room presets & furniture…**, on the tab **Tiles**, fills a part of the room at once: **Pillared hall**, **Walled chamber**, **Columns**, **Pot clusters**, floors, or **Furnish room**
with lamps and columns. Drag over the room, press **Shuffle** for another one, a right drag clears. **Apply shape** keeps it. Stairs, doors, events and treasure stay
where they are.

### Templates

A *template* is a ready-made part of a room, in this room's style.

1. Press **M**.
2. Under **Templates**, choose one: **Empty room**, **Corridor (up-down)**, **Corridor (across)**,
   **Pit in the middle** or **Four columns**.
3. Click a part of the room. That part's pieces are replaced; its chests and pots are kept. Escape lets go.

One step to undo.

## Pieces

The tab **Tiles** of a room holds every piece of the game's rooms, one by one.

- **Putting a piece**: choose it, then click the room. **Find room pieces, doors, stairs…** searches them. The pieces of this room's style come first;
  **Other styles' pieces** keep the picture of the place they come from.
- **Choosing**: with **Select**, click a piece or drag a rectangle. A double click opens its settings in the
  Inspector (a door's type, a chest's content).
- **Moving**: drag it, or use the arrows.
- **Handles**: a piece that stretches (a wall, a rail, a floor) shows handles on the sides it grows. Drag a handle,
  or press Shift + arrows; the Inspector has a slider of its sizes.
- **Copying**: **Ctrl + C** and **Ctrl + V**, in another room too. **Make a stamp of the selection** (J) keeps it for later.
- **Deleting**: Delete, or the **Eraser**.

A piece that would keep the game from loading the room (some stairs, ladders and switches) is refused, and the
status bar says why.

## Chests, pots, blocks and torches

**Dungeon objects**, on the tab **Tiles**: drag one onto the room, or click it and then a tile.

| Object | What it is |
|---|---|
| **Chest** | Choose what is inside first: an item of the game or [one of your own](GD-Editor-Items) |
| **Pot** | It hides nothing at first. Double-click it to choose what it hides: see [Secrets](GD-Editor-Events#secrets-bushes-rocks-and-pots) |
| **Push block** | A block Link pushes |
| **Torch** | A torch to light |
| **Rolling balls** | Balls roll down from this tile. Leave space below it |
| **Room cannons** | Cannons fire from the walls around this part of the room |

A room has eight places for the game's traps. The tab **Events**, **Traps**, has more of them: fire bars, spikes, eyes that shoot.

## Seeing a room

| View | Key | What it shows |
|---|---|---|
| **Where Link can walk (tile types)** | C | Walls, holes, water, stairs, ledges, doorways, chests and pots, in colour |
| **A room's upper and lower floors** | L | ▲ on the sprites and entrances of the upper floor, ▼ on the lower |
| **Floor plan of the dungeon** | Tab | The [Dungeon Overview](#the-dungeon-overview) |

## Its shape

A room is four quarters, each the size of the screen. Its *shape* says which quarters scroll together: the game
draws the walls of the shape chosen and keeps the camera inside one part.

1. Press **M** (**Map › Map details...**).
2. Under **Its shape**, choose one of the eight shapes.

| Shape | Shape |
|---|---|
| One big room | Two halves, side by side |
| Two halves, one over the other | Four small rooms |
| Left quarters, right half | Left half, right quarters |
| Top quarters, bottom half | Top half, bottom quarters |

## What a room does

**Map › Map properties...** (Ctrl+P) in a room:

| Part | What it is for |
|---|---|
| **Second layer** | How the second background is seen: **Off**, **On top**, **Translucent** and others |
| **Collision** | Which of the two layers stops Link |
| **Dark (Link needs the lamp)** | A dark room |
| **Effect**, **Tag 1**, **Tag 2** | The game's own rules for a room, such as doors that open when all enemies are beaten. The next part makes them for you |
| **Its pits hurt Link and put him back** | Off: he falls into the room under the hole |
| **Music**, **Screen overlay** | As on an [outside map](GD-Editor-Maps#screen-overlay). **Copy overlay to all … rooms** gives it to the whole dungeon |
| **Colours**, **Graphics**, **Sprites' graphics** | The look. An enemy that looks wrong needs other sprite graphics: **Check my game for problems** finds and mends it |
| **Stairs & hole** | Where its hole and its stairs lead, and on which layer Link arrives |

## Puzzles: a door that opens when something is done

First put the things into the room: torches, blocks or floor switches, and a shutter door or a small chest. Then press **Connect puzzle objects…** on the tab **Tiles**.

**Shutters** are the doors that stay shut until something opens them.

### One rule for the whole room

1. Choose **Connect on map**.
2. Click a torch, a block or a switch. Then click a shutter or a chest.
3. Read what it will do, and press **Connect and view graph**.

| First | The rule |
|---|---|
| A torch | Any four torches of the room must burn together. The room needs four |
| A block | It is pushed |
| A floor switch | It is held down, or with **Toggle on each press** each step on it changes the door |

The rule is for all shutters or all small chests of the room, not for one of them. A room has two such rules at most. A big chest is always seen and cannot be hidden.

### One door, its own things

For two puzzles in one room, or for a door that asks for exactly these things:

1. Choose **New independent group**.
2. Click the torches, switches or blocks that count, then **one** door: a shutter, or a small or big key door.
3. Choose how many of them it needs: all, any one, or a number.
4. **Blocks can hold floor switches** lets Link push a block onto a switch and leave it there.
5. **Remember solved per save file** keeps the door open for good. Without it, a shutter closes again when the things are no longer so.
6. Give it a name and press **Save group and view graph**.

- A pushed block counts until Link leaves the room.
- A key door still needs its key after the puzzle is solved.
- **Test this room** tries it at once on a copy; your save is not touched. **Stop test** comes back. **Edit on map** and **Remove group** change it later.

For anything else, use an [event](GD-Editor-Events): a switch of the story, the trigger **Last enemy defeated**, or **Block lands on tile**.

## A dungeon of your own

A dungeon, a house or a cave of your own has as many floors and rooms as you want, beside the game's rooms. A
dungeon has its own small keys, big key, map and compass, and its floors show on the game's map screen; a house or
a cave has no keys and no map.

1. Open **Map › Go to a map...** (Ctrl+O), tab **Dungeons**, and press **+ New dungeon** (tab **Houses & Caves**:
   **+ New house or cave**). **New map…** with the kind **Dungeon** or **House** opens the same window, and puts the
   place in the folder you chose.
2. Give its name, its kind and its look (the walls, floors and colours of one of the game's dungeons), and choose
   what its first room starts as.
3. The first room opens. Press **Tab** for the [Dungeon Overview](#the-dungeon-overview).
4. There, click an empty place, **+ New room**. Choose what it starts as (a template, or a copy of
   a room beside), with **Doors to the rooms beside (in the middle of the walls they share)** if you want them.
5. Add floors with **+ Floor above** and **+ Floor below**, each with a first room.

In the map's details (M) of a room you made: its name, **The boss's room (the compass shows it)**, **Delete this
room**, and where its stairs and holes lead.

**Draw dungeon…** draws more rooms onto a dungeon you have: see [Generate](GD-Editor-Paint-and-Generate#dungeon-and-cave). The rooms that are there stay as they are.

### The Dungeon Overview

It shows a whole dungeon: its rooms at their places, the doors between them, its stairs and its floors. Press **Tab** in a dungeon's room, or
the tab **Dungeon Overview** under the menus.

- Choose the dungeon in the list, then a floor, or **All floors**.
- Click a room to edit it. Click **+ New room** to make one there.
- The button with the pencil renames the dungeon. **Delete dungeon** takes it away with its rooms and their events; Ctrl+Z brings it back.
- At the right, **Exterior links** lists the dungeon's entrances: **Enter room** goes in, **View exterior** opens the map outside.
- **Tab**, **Escape** or **Back to map** comes back to the map.

A house or a cave has no floor plan.

## Doors and entrances

### Between two rooms

On the tab **Tiles**, under **Doors & entrances**, drag a door onto a wall, or click it and then the wall. It goes to the nearest of the
game's door places there (12 on each wall).

| Door | What it does |
|---|---|
| **Doorway** | Always open |
| **Small key** | Locked until Link uses a small key of this dungeon |
| **Shutters** | Shut until something opens them: see [Puzzles](#puzzles-a-door-that-opens-when-something-is-done) |
| **Cracked** | A wall a bomb opens |

A door leads to the room beyond that wall on the floor plan, or to the other half of its own room. Choose the door for its other types, in pictures, in the
Inspector.

**Entrance pieces** are only pictures: they make a wall look like a way in. The door does the rest.

### From a map of your own

On a map of your own a door is an event.

1. On the tab **Events**, press **Door** and click the place on the map.
2. Press **Edit destination…** in the event's window, and choose the room or the map, and the tile where Link arrives.
3. Put another one there to bring him back.

Houses from [Buildings](GD-Editor-Paint-and-Generate#buildings) and dungeons from Generate make both ways for you.

### From an area of the game

An *entrance* is a door, a cave mouth or stairs of an area that leads into a room.

1. In the event layer of one of the game's areas (**Events**, F7), open the tab **Objects** at the left, choose **Entrance (a door, a
   cave, stairs)** under **Doors & ways**, and click the map. **Hole (Link falls into a room)** is put the same way.
2. The wizard "Where does it lead?" opens over the map:
   - **① Where to?** Choose the room, shown as in Go to a map, with a search field. On the tab
     **Houses & Caves**, **New house or cave** makes a room of its own with a door out.
   - **② Where Link arrives.** Click the place in the room. In front of a door out, Link comes in by that door.
     A room with no door out gets one in its bottom wall.
   - **③ The way back.** The wizard makes it: going out of the room, Link comes out in front of this door.
     A hole has no way back.

The game holds 255 entrances; when all are used, the editor says so.

### The links view

**View › Where each door leads** (K) shows every door, hole and way of the map and where it leads:

| Colour | Meaning |
|---|---|
| Green | Goes there and comes back |
| Amber | Comes back out elsewhere |
| Red | Broken: it leads nowhere |

A click on a label goes there. Ctrl + click on a door, or Ctrl+Enter with it chosen, goes where it leads; Alt +
Left comes back.
