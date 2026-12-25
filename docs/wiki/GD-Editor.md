# GD Editor

> **Pre-alpha version.** The GD Editor is not finished at all, and it is being actively worked on. Take it as a demo:
> things are missing and you will run into bugs. Keep copies of what you make, and please
> [report what goes wrong](https://github.com/Lejiww/Triforge/issues).

The GD Editor ("Game Data Editor") changes the game itself: its maps, rooms, dungeons, people, texts, items, music
and sounds. What you make with it is played in Triforge like the original game, and you write no code. It is made
like RPG Maker 2003: the chipset at the top left, the map tree under it, the map on the right, three layers (lower,
upper, events) and one button to test.

The editor's menus, buttons and labels are in English. They are written here exactly as the editor shows them.

## What you need

The editor works on *game data*: the file the launcher makes from your own ROM of A Link to the Past. Triforge holds
nothing of the original game, so you need at least one game data in the launcher before the editor opens. See
[First start and your ROM](First-Start-and-Your-ROM).

## Opening the editor

1. In the launcher, open the **Tools** page.
2. On the **GD Editor** card, press **Open**. Without any game data, the launcher asks you to add your ROM first.
3. A window with two tabs opens: **New project** and **Open a project or game data**.
4. Choose or make a project (see below), then press **Create and open** (a project just made) or **Open**.

## Projects

A project is a game of your own, made from your copy of A Link to the Past. **A project is a copy: your game data
stays as it is.**

### New project

Type the project's **Name** (60 characters at most), then choose one of three kinds.

| Kind | What it contains |
|---|---|
| **Empty game** | One map of grass, named "Field", with Link's start in its middle. No story and no one around. All the game's tiles, sprites, music and sounds are there to build with. **First map** sets its size: 30 × 30 tiles unless you type another, from 16 × 15 to 256 × 256 (one tile is 16 pixels). |
| **The real game** | A Link to the Past whole: its maps, its people, its dungeons, and its story as events you can change (see [Events](GD-Editor-Events#the-real-games-story-as-events)). It plays the same as the original. |
| **An example** | "The Lost Gem", a small game made with the editor from an empty one: two maps painted with a tileset of its own, an elder, a cave, a chest, an item of its own and a common event. Open it to see how each part is made. |

When the launcher holds more than one original game data, **From your copy of the game** chooses the one the project
is copied from.

### Open a project or game data

The second tab lists **Your projects**, then **Original game data**, the latest first, with a search field when
there are more than six. A double click opens one.

> **Warning:** Opening an original game data changes that game data itself. The editor asks at the first save
> ("Keep the original game?") and offers **Save as my own...**, which keeps the original as it is.

Only one editor works on a game data at a time.

## The window

| Part | Where | What it holds |
|---|---|---|
| Menus | Top | **File**, **Edit**, **View**, **Mode**, **Map**, **Tools**, **Game**, **Help**: every command of the editor |
| Toolbar | Under the menus | Save, undo, redo; the three layers; zoom 1× to 4×; the drawing tools and the grid; **Database**; **Resources**; **Test play** at the right |
| Chipset | Top left | The tiles to paint with. A *chipset* is the set of tiles a map is painted from. In the event layer it lists the things to put on the map instead |
| Map tree | Bottom left | The game's maps and your own, in folders; **+ New map** under it |
| Map | Right | The map open, drawn by the game's own code |
| Status bar | Bottom | The map's name, the tile under the mouse, the layer, the brush, the moment of the story shown, the sprites' count, what a click does here, the zoom |
| Inspector | A window of its own | The settings of what is chosen, or the map's details |

### The menus

| Menu | Commands |
|---|---|
| **File** | Save, Save as a new game data..., Go back to an earlier save..., Share my game..., Export this map..., Export its events..., Import a map or events..., Save the map as a picture..., Quit |
| **Edit** | Undo, Redo, Cut, Copy, Paste, Duplicate, Delete, Select all, Properties of what is chosen..., Keep the tiles chosen as my object..., Find on the maps... |
| **View** | Grid; Events on the tile layers; Links: where each door leads; The maps beside, named on the edges; Areas beside; After its event; The mirror's places; Tile types (what Link meets); A room's upper and lower floors; Hide the room's layer 1 / 2 / 3; Floor plan of the dungeon; World map (X)...; Story: Beginning / Middle / End; Zoom in; Zoom out; The whole map; Inspector |
| **Mode** | Lower layer, Upper layer, Events; Select, Pencil, Rectangle, Ellipse, Fill, Eraser; the upper layer's passage |
| **Map** | Go to a map..., Map properties..., Map details (rooms beside, shape, room left)..., New map..., New folder, Shift map..., The map above / below / on the left / on the right, Back to the map before |
| **Tools** | Database..., Resources..., Game texts..., Switches..., Variables..., Common events..., Check my game..., What I changed... |
| **Game** | Test play |
| **Help** | Keys..., Guided tour |

### The status bar's story buttons

The original game puts different sprites on an area at three moments of its story. **Story: Beginning / Middle /
End** (status bar, or the **View** menu) chooses which moment the map shows and which one you edit: the beginning is
before the castle, the middle after the castle and before the tower, the end after the tower.

### The Inspector

**Enter** or **F4** opens the Inspector on what is chosen (a door, a chest, a sprite, a piece of a room). **M**
opens it on the map's details (the rooms beside, a room's shape and templates). **Escape** closes it.

### Going to a map

- Click a map in the map tree; the arrow opens a folder.
- **Map › Go to a map...** (Ctrl+O) shows every map as a picture, in tabs: your project's maps, **Light World**,
  **Dark World**, **Special Areas**, **Dungeons**, **Houses & Caves**, **Other Rooms**.
- **Ctrl + arrows** open the map beside the one open, in that direction; **Alt + Left** goes back to the map before.

## The guided tour and F1

At the editor's first start, a guided tour of eight bubbles shows each part of the window. **Next** (or Enter,
Space, Right) goes on, **Skip the tour** (or Escape) ends it. **Help › Guided tour** shows it again.

**F1** (**Help › Keys...**) lists every key by group. The same list, completed, is on [Keys](GD-Editor-Keys).

## Playing your project

**Test play** (F9) plays the project at once, from the editor: see
[Testing and sharing](GD-Editor-Testing-and-Sharing).

To play it as a player does, save it, then in the launcher choose it as a profile's game data and press **Play**.
A project is listed among the game data as "Project · empty game" or "Project · the real game". See
[Game data](Game-Data) and [Profiles](Profiles).

## The other pages

| Page | What it covers |
|---|---|
| [Maps](GD-Editor-Maps) | The lower and upper layers, the painting tools, new maps and the map tree, map properties, your own tilesets, dungeon rooms, new dungeons, doors and entrances |
| [Events](GD-Editor-Events) | The event layer: pages, conditions, triggers, the full list of event commands, switches, variables, common events, the real game's story as events |
| [Database](GD-Editor-Database) | Every page of the database: characters, items, shops, dungeons, music, sounds, screens, texts; your own enemies, items, tilesets and files |
| [Testing and sharing](GD-Editor-Testing-and-Sharing) | Test play, what placed sprites do, Check my game, Find on the maps, What I changed, export and import, saving and recovery, sharing a game as a `.tfgame` file |
| [Keys](GD-Editor-Keys) | The complete keyboard and mouse reference |

The same events can be written in code by a mod: see [Events with commands](Events-with-Commands) and
[A complete game](A-Complete-Game).
