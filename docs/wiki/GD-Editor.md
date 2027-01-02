# GD Editor

> **Pre-alpha version.** The GD Editor is not finished at all, and it is being actively worked on. Take it as a demo:
> things are missing and you will run into bugs. Keep copies of what you make, and please
> [report what goes wrong](https://github.com/Lejiww/Triforge/issues).

The GD Editor ("Game Data Editor") changes the game itself: its maps, rooms, dungeons, people, texts, items, music
and sounds. What you make with it is played in Triforge like the original game, and you write no code. It is made
like RPG Maker 2003: the map in the middle, the list of maps at its left, the tileset under it, layers for the ground, for what is
over Link and for the events, and one button to test.

The editor's menus, buttons and labels are in English. They are written here exactly as the editor shows them.

## I want to…

| I want to… | Go to |
|---|---|
| Begin a game of my own | [Projects](#projects), then [Making a map](GD-Editor-Maps#making-a-map) |
| Find a button or a tool | **Ctrl+K**: [Find a tool](#find-a-tool) |
| Draw a map tile by tile | [Drawing](GD-Editor-Maps#drawing) |
| Draw paths, lakes, hills and woods quickly | [Terrain](GD-Editor-Paint-and-Generate#terrain) |
| Put up a house Link can go into | [Put up a house](GD-Editor-Paint-and-Generate#put-up-a-house) |
| Use tiles I drew myself | [Your own tilesets](GD-Editor-Maps#your-own-tilesets) |
| Have something drawn over Link, or more layers | [The layers](GD-Editor-Maps#the-layers) |
| Lead from one map to another | [Doors](GD-Editor-Rooms#from-a-map-of-your-own), or [maps side by side](GD-Editor-Paint-and-Generate#put-your-maps-side-by-side) |
| Put a person, a sign or a chest on a map | [Your first event](GD-Editor-Events#your-first-event) |
| Make a quest | [Your first quest](GD-Editor-Story#your-first-quest) |
| Make a shop | The command **Shop**: [Messages](GD-Editor-Events#messages) |
| Build a room or a dungeon | [Rooms and dungeons](GD-Editor-Rooms) |
| Make a door that opens when something is done | [Puzzles](GD-Editor-Rooms#puzzles-a-door-that-opens-when-something-is-done) |
| Have a dungeon, a village or a world made for me | [Generate](GD-Editor-Paint-and-Generate#generate) |
| Make an enemy or a boss | [Make an enemy of your own](GD-Editor-Enemies#make-an-enemy-of-your-own) |
| Give an enemy attacks | [Attacks of your own](GD-Editor-Enemies#attacks-of-your-own) |
| Bring in my own sprites | [Import a sprite sheet](GD-Editor-Enemies#import-a-sprite-sheet) |
| Make an item for Link | [Items of your own](GD-Editor-Items) |
| Have my own music | [Music and sounds](GD-Editor-Database#music-and-sounds) |
| Add rain, fog, leaves, light | [Screen overlay](GD-Editor-Maps#screen-overlay), [Effects and ambience](GD-Editor-Events#effects-and-ambience) |
| Try what I made | [Four ways to try something](GD-Editor-Testing-and-Sharing#four-ways-to-try-something) |
| Find out why something does not work | [Check my game](GD-Editor-Testing-and-Sharing#check-my-game) |
| Get back something I lost | [Save, autosave and recovery](GD-Editor-Testing-and-Sharing#save-autosave-and-recovery) |
| Give my game to others | [Sharing your game](GD-Editor-Testing-and-Sharing#sharing-your-game) |
| Let an AI app build with me | [GDE MCP](GD-Editor-MCP) |

## What you need

The editor works on *game data*: the file the launcher makes from your own ROM of A Link to the Past. Triforge holds
nothing of the original game, so you need at least one game data in the launcher before the editor opens. See
[First start and your ROM](First-Start-and-Your-ROM).

## Opening the editor

1. In the launcher, open the **Tools** page.
2. Press **Open the GD Editor**. Without any game data, the launcher asks you to add your ROM first.
3. A window with two tabs opens: **New project** and **Open a project or game data**.
4. Choose or make a project (see below), then press **Create and open** (a project just made) or **Open project**.

The projects you have are also listed on the **Tools** page, under **Your projects**: **Open** goes straight to one, **Open folder** shows its files.

## Projects

A project is a game of your own, made from your copy of A Link to the Past. **A project is a copy: your game data
stays as it is.**

### New project

Type the project's **Name** (60 characters at most), then choose one of three kinds.

| Kind | What it contains |
|---|---|
| **Start blank** | One map of grass, named "Field", with Link's start in its middle. No story and no one around. All the game's tiles, sprites, music and sounds are there to build with. **First map** sets its size: 30 × 30 tiles unless you type another, from 16 × 15 to 256 × 256 (one tile is 16 pixels). |
| **Edit a copy** | A Link to the Past whole: its maps, its people, its dungeons, and its story as events you can change (see [The story](GD-Editor-Story#the-real-games-story-as-events)). It plays the same as the original. |
| **Learn with The Lost Gem** | A small game made with the editor from an empty one: two maps painted with a tileset of its own, an elder, a cave, a chest, an item of its own and a common event. Open it to see how each part is made. |

When the launcher holds more than one original game data, **From your copy of the game** chooses the one the project
is copied from.

### Open a project or game data

The second tab lists **Your projects**, then **Original game data**, the latest first, with a search field when
there are more than six. A double click opens one.

With an original game data chosen, the window has two buttons: **Make a copy…** makes a project from it, **Edit original…** changes it itself.

> **Warning:** **Edit original…** changes the game you play. The launcher asks before, and the editor asks again at the first save
> ("Keep the original game?") and offers **Save as my own...**, which keeps the original as it is.

Only one editor works on a game data at a time.

A project saved with a version of Triforge is then opened with that version or a later one. An older editor does not know
what was added since, and leaves it out when it saves.

To delete a project, see [Delete a project](GD-Editor-Testing-and-Sharing#delete-a-project).

## The window

| Part | Where | What it holds |
|---|---|---|
| Menus | Top | **File**, **Edit**, **View**, **Layout**, **Draw**, **Map**, **Tools**, **Game**, **Help**: every command of the editor. Beside them **Find a tool** ([below](#find-a-tool)) |
| Pages | Under the menus, at the left | **Map**, **World Overview**, **Dungeon Overview**, **Story**; in a narrow window they are behind **Pages**. **Guide** at the right: lessons on each tool, some to practice on your own map |
| Tabs | In the same row | **Tiles**, **Terrain**, **Buildings**, **Events** and **Generate**: what you work with on the map. **Tiles** is the tileset, and the editor opens with it; **Terrain**, **Buildings** and **Generate** have [their own page](GD-Editor-Paint-and-Generate). Then **Allowed: Vanilla / Vanilla+ / All tiles**, **Hide panels** and **Layout** |
| Toolbar | Under that row | Save, undo, redo; the layers; the drawing tools; zoom and the grid; **Database**; **Resources**; **Test play** at the right |
| Options | Under the toolbar | The settings of the tool or the brush chosen |
| Tiles | Bottom | The tiles to draw with, one tab for each tileset of the map |
| Maps | Left | The game's maps and your own, in folders; **Find map...**, **+ New map**, a new folder, and **Project folder**, which opens the folder of the project's files |
| Events on this map | Left, in **Events** | The list of what is on the map: see [Events](GD-Editor-Events#the-list-of-events) |
| Map | Middle | The map open, drawn by the game's own code |
| Status bar | Bottom | The map's name, the tile under the mouse, the layer, the brush, the moment of the story shown, the sprites' count, what a click does here, the zoom |
| Inspector | Right | The settings of what is chosen, or the map's details |

**More room for the map.** **Hide panels** (Tab, outside a dungeon) leaves the map and its tools, and brings the panels back.

### Find a tool

**Find a tool…** beside the menus (Ctrl+K) looks for every tool, option, menu line, thing to put on the map, page of the database, lesson of
the guide and map. Type what you want in your own words and press **Enter**: the editor goes there and does it.

- It knows the words of other editors: *eyedropper*, *bucket*, *autotile*, *chipset*, *warp*, *passage*, *flip*.
- It knows the names tools had before: *stamp*, *paint*, *build*, *place events*, *campaign*, *scratch canvas*.
- Each line says where the tool is, and its key. Before you type it lists what one needs first: a new map, a tileset, an enemy, a door, a test.

### Your own layout

The panels around the map (**Maps**, **Tiles**, **Events**, the brushes of Terrain, Buildings and Generate, **Inspector**, **Scratchpad**)
can be put where you want them. Each has a bar with its name.

| To | Do this |
|---|---|
| Move a panel | Drag it by its bar. The places it can go to light up, and the one it would take says what it is: a side of the window, under the map, above or below another panel, or on another panel as a tab beside it. **Esc** while dragging leaves it where it was |
| Give it a window of its own | Drop it outside the editor, or **···** › **Own window**. **Back to its place** in that window, or closing it, puts it back |
| Move it without dragging | **···** in its bar, or a right click on the bar: **Move to the left**, **Move to the right**, **Move under the map**, **A tab beside**, one place up or down. The same is in the **Layout** menu for each panel (Alt+L, then the arrow keys) |
| Change its size | Drag its edge. A double click on the edge gives the usual size |
| Let it slide away | Click the pin in its bar. Only its name stays, at the edge of the window; point at it or click it and the panel comes out. The pin again, and it stays |
| Close it, open it again | **×** in its bar; **Layout** › its name › **Show** |

The **Layout** menu, also behind the **Layout** button above the map, keeps whole arrangements:

- **Default**, **Painting** (the tiles and brushes at the right, a large map), **Events** and **Small screen** come with the editor.
- **Save this layout as...** keeps yours under a name. **Rename this layout...** and **Delete this layout...** are for your own ones.
- What you change is remembered in the layout you are using. **Back to how it was** undoes it.
- The editor opens with the layout you used last. Layouts belong to you, not to the project.

On a small window, or with a large **Interface size**, the panels at the sides get narrower, and panels that
would be too low to use become tabs of one another, so that the map keeps its room. Your layout is not changed by it: a larger
window shows it again as you made it.
**Help › Reset workspace layout** goes back to **Default** as it came.

### The menus

| Menu | Commands |
|---|---|
| **File** | Save, Save as new game data..., Open project folder, Go back to an earlier save..., Share my game..., Export this map..., Export this map's events..., Import a map or events..., Save the map as a picture..., Quit |
| **Edit** | Undo, Redo, Cut, Copy, Paste, Duplicate, Delete, Select all, Properties of what is chosen..., Keep the selected tiles in My objects..., Find on the maps... |
| **View** | Right-click picks a tile while drawing; Grid; Events on the tile layers; Where each door leads; Names of the neighboring maps; Neighboring maps; The area after its event; Where the Magic Mirror leads; Where Link can walk (tile types); A room's upper and lower floors; Hide the room's layer 1 / 2 / 3; Floor plan of the dungeon; World map (X)...; Story: Beginning / Middle / End; Zoom in; Zoom out; The whole map; **Interface size** (below); **Look** ([below](#the-look-of-the-editor)); Inspector |
| **Layout** | The layouts, **Save this layout as...**, each panel and where it goes, **Hide panels**, **Interface size** ([Your own layout](#your-own-layout)) |
| **Draw** | Ground layer, Upper layer (above Link), Events; Select, Pencil, Rectangle, Ellipse, Fill, Pick a tile from the map, Auto-edge brush, Blend brush, Eraser; Mirror the chosen tiles; the upper layer's passage |
| **Map** | Go to a map..., Map properties..., Map details (rooms beside, shape, room left)..., New map..., Draw dungeon…, Bigger dungeon entrances…, Bigger cave entrances…, Generate cave…, New folder, Move everything on the map..., Put maps side by side..., The map above / below / on the left / on the right, Back to the map before |
| **Tools** | Terrain, Buildings and Generate (on or off), Database..., Resources..., Game texts..., Switches..., Variables..., Common events..., Check my game for problems..., What I changed... |
| **Game** | Test play |
| **Help** | Editor guide..., Hands-on walkthroughs..., Keys..., Guided edit..., Guided tour, Reset workspace layout |

**Texts too small on your screen?** **View › Interface size** makes everything bigger or smaller, from 70 % to 300 %: the texts, the buttons,
the menus, every window. It changes at once and is kept for the next time. Only the sizes your screen has room for are in the list. The
map keeps its own zoom (1× to 4× in the toolbar, or the mouse wheel).

### The look of the editor

**View › Look** changes the colours of the editor, not of your game: **The launcher's look** follows the launcher; **Night sky**, **Dark World**, **Forest** and **Classic** are always the same.
**Moving backgrounds** turns off what moves behind the panels. **Classic** has nothing that moves.

### The status bar's story buttons

The original game puts different sprites on an area at three moments of its story. **Story: Beginning / Middle /
End** (status bar, or the **View** menu) chooses which moment the map shows and which one you edit: the beginning is
before the castle, the middle after the castle and before the tower, the end after the tower.

### The Inspector

**Enter** or **F4** opens the Inspector on what is chosen (a door, a chest, a sprite, a piece of a room). **M**
opens it on the map's details (the rooms beside, a room's shape and templates). **Escape** closes it. The same two sides are its tabs: **Selection** and **Map details**.

### Going to a map

- Click a map in the map tree; the arrow opens a folder.
- **Map › Go to a map...** (Ctrl+O) shows every map as a picture, in tabs: your project's maps, **Light World**,
  **Dark World**, **Special Areas**, **Dungeons**, **Houses & Caves**, **Other Rooms**.
- **Ctrl + arrows** open the map beside the one open, in that direction; **Alt + Left** goes back to the map before.

## Help inside the editor

| Help | What it is |
|---|---|
| **Guide** (Ctrl+F1) | A book of the whole editor, with a search. It needs no internet |
| **Help › Hands-on walkthroughs...** | Fourteen lessons, from your first map to a small adventure. **Start in the real editor** shows each step on your own map; you press the buttons |
| **Help › Guided edit...** | A few short hints for choosing, placing and the right-click menu |
| **Help › Guided tour** | The parts of the window, one after the other |
| **Help › Keys...** (F1) | Every key |
| Point at a button | Its name, what it does and its key |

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
| [Maps](GD-Editor-Maps) | The layers, the tiles and the drawing tools, several tilesets on a map, new maps and the map tree, map properties, weather and overlays, your own tilesets |
| [Terrain, Buildings, Generate](GD-Editor-Paint-and-Generate) | Brushes that draw paths, lakes, hills and forests; buildings with their rooms; a terrain, a village, a dungeon, a cave or a whole world made for you; all your maps side by side |
| [Rooms and dungeons](GD-Editor-Rooms) | Walls and floors, pieces, chests and traps, puzzles, a dungeon of your own, doors and entrances |
| [Events](GD-Editor-Events) | People, signs, chests and doors: pages, conditions, triggers, effects, the full list of event commands |
| [The story](GD-Editor-Story) | Switches, variables, common events, a first quest, the real game's story as events |
| [Enemies and bosses](GD-Editor-Enemies) | Enemies of your own: numbers, traits, pictures and animations, ways to move, the attack planner |
| [Items of your own](GD-Editor-Items) | Items for Link: what they do, their picture, how he gets them |
| [Database](GD-Editor-Database) | Every page of the database: characters, items, shops, dungeons, music, sounds, screens, texts, files |
| [Testing and sharing](GD-Editor-Testing-and-Sharing) | Ways to try your game, what placed sprites do, Check my game, Find on the maps, What I changed, export and import, saving and recovery, deleting a project, sharing a game as a `.tfgame` file |
| [Keys](GD-Editor-Keys) | The complete keyboard and mouse reference |
| [GDE MCP](GD-Editor-MCP) | Let your own AI app use the GD Editor |

The same events can be written in code by a mod: see [Events with commands](Events-with-Commands) and
[A complete game](A-Complete-Game).
