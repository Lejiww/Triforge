# The map editor made again, RPG Maker 2003's way (plan 3)

Asked on 2026-12-08: the map editor is not clear, not handy, hard to understand; make it again, whole, as complete
as RPG Maker 2003's, with its layers. Decided with the owner the same day:
1. RPG Maker 2003's three layers: **lower**, **upper** (drawn over Link: new in the engine for the maps), **events**,
   one button each.
2. RPG Maker 2003's layout (menu bar, tool bar, chipset top left, map tree under it, the map on the right, a status
   bar) in the launcher's "Evening" colours and fonts.
3. A mockup first (its pictures by `--mockrm`), then every phase
   one after the other without waiting, each at 100 %; ZeldaDiff and regress only proposed at the end.

**Status: all 7 phases done on 2026-12-08** (82da3ae9, aaae9afe, 895d7286, 8e64a5c4, 1b97cad4, then phase 7);
`--rm` checks every gesture (docs/dev/editor.md, "The RPG Maker 2003 layout").

What stays underneath: the game data, the journal (undo/redo), Save / Save as / backups, the event window, the
database, Test here, the maps drawn by the game. What goes: the right column (Place / Edit / Map), the panels over
the map (View, Layers, the hint, the zoom), the "no modes" arrow and pencil, the folding palette of objects, the
top bar's Floor plan / door / story buttons (into the menus and the status bar).

## Phase 1 - The window
Menu bar (File, Edit, View, Mode, Tools, Game, Help), tool bar (Save, Undo, Redo | Lower F5, Upper F6, Events F7 |
1x 2x 3x 4x | Select, Pencil, Rectangle, Ellipse, Fill | Database F8, Resources | Test play F9), the chipset over
the map tree at the left, the map alone on the right, the status bar (map, size, tile, brush, layer, story moment,
zoom). Every function of today kept, in a menu (the menus list them all; nothing lost: checked by a list of the old
commands against the new menus).

## Phase 2 - The chipset and the drawing
The chipset of each look: one picture made by the editor - the game's objects whole (trees, houses, hedges, found
in the areas of that look, packed in rows, the most used first), then the single tiles by family, then the
project's own tilesets - its families' names over it. A click takes a tile, a drag a rectangle (RM's way; an
object's cells that are not its own keep the ground). On the map: left button = the tool (Pencil, Rectangle,
Ellipse, Fill), **right button = take what is under the mouse** (a drag: a rectangle of the map), Select = a zone
copied, cut, pasted, dragged. The brush shown under the mouse. Zoom 1x-4x, wheel scrolls, Ctrl+wheel zooms,
middle button moves the view.

## Phase 3 - The upper layer
Tiles drawn over Link (roofs, tree tops, arches, bridges): each map's upper layer kept with it (a project's map in
zelda3_world.json, a game area in the database), given to the game as pictures over Link through the engine's
TileRegistry (TileLayer.Top, never used until now), their behaviour from the tile's passage set in the database
(Tilesets: ★ under / blocking). With no upper layer nothing changes (the game without a project byte-identical to
the C). In the editor the lower layer dimmed while the upper is drawn, the ★ marks.

## Phase 4 - The event layer
The grid; each event a framed cell with its picture (the game's sprite of a person, an enemy; a door or an
entrance a gold cell); the start position the gold S. Double click: an empty cell a new event, an event its window.
Right click: Edit, New, Quick event (door, chest, person, sign, transfer), Cut, Copy, Paste, Delete, Set Link's
start position, Test play from here, Go to where it leads. Drag to move; Ctrl+C/V between maps. Every event of
today (entrances, holes, ways out, sprites, secrets, chests, pots, events with commands) is an event of this layer.

## Phase 5 - The rooms
The same window: the chipset the room's pieces (the game's room objects, put and stretched), lower = floor and
walls, upper = the room's second layer, events = sprites, chests, pots, doors, stairs. Floor plan in View.

## Phase 6 - The map tree and the properties
One tree: the game (worlds, dungeons by floor, houses and caves, other rooms) and My maps. Right click: Map
properties (Space), New map, New folder, Copy / Paste map, Shift map, Delete, Copy into my maps, Test play this
map, Expand all; drag to put away. One properties window: name, graphics, size, music by the story's moment,
weather, colours, what the signs say (a project's map: free size and its graphics).

## Phase 7 - Keys, tests, guide
RM2k3's keys (F5/F6/F7 layers, F8 database, F9 test, Shift+F9 from the mouse, Ctrl+1..4 zoom, Space properties),
a self test of every gesture (`--rm`), the guide (EDITEUR.md) made again, a UX review on screenshots, deployed in
the test copy.
