# The GD Editor (Game Data Editor, src/Triforge.Editor)

For the 1.13 follow-up integration, remaining work, verification, and requests for help, see the
[GD Editor completion plan](gd-editor-completion.md).

A program of its own beside the game (Avalonia: Windows, macOS, Linux), built with the game into `Editor\`
(`Editor/TriforgeEditor`). **Only the launcher opens it** (Tools > GD Editor); started alone it only says to use the
launcher. The aim: an editor of the whole game as simple as RPG Maker 2003's map editor, every map
of the game, its doors, chests, sprites, and everything 100 % compatible with the game. Made step by step.

Not the in-game Map Editor mod (mods/MapEditor, docs/dev/map-editor.md), which edits the overworld from inside the
running game into map packs.

## Layout (I Wanna Maker's, with RPG Maker's simplicity), in the launcher's look
The overhaul decided with the owner on 2026-11-16 (mockups validated: the map almost the whole window, one column on
the right, things shown as pictures, events changed in place, test from here). Done step by step (Steps, below).
In "Classic" it is as described here; the other looks are in [gd-editor-look.md](gd-editor-look.md).
The launcher's "Evening" (Theme.axaml, the same tokens in code: Views/Ui.cs): its colours (plum night, honey gold,
cream), its fonts (Fraunces for titles, Nunito for text, in Assets/Fonts with their licences), rounded islands with no
lines between them, the main button and a tool chosen honey with dark text, Test here green. Fluent's controls take
the same colours (Program.cs's palette). Every window of the editor (database, event windows, dialogs) has it.
Icons: line drawings on a 24 x 24 grid (Ui.Icon), drawn in the colour of their button.
- Top bar (it moves the window; the window's buttons at its right): the logo and "GD Editor", the game data's name (a
  dot when changed), **the map open** (its picture, where it is, its name; a click: every map), **Story**
  (Beginning / Middle / End: the moment of the story the overworld's areas show, their sprites of that moment; shown
  for the areas only), then **Database** (F9), **...** (Save as, the map's properties, the game's texts, switches and
  variables, common events, Quit) and **Save**.
- The map: the whole window but the column. Over it: the hint (top right: what the mouse does now; in Edit the
  events' summary, or those under the mouse), its name and size and the cell under the mouse (bottom left), the zoom
  (bottom right: - 1x to 4x +; keys - and +, Ctrl+1 to 4).
- The column on the right: three big tabs, **Place** (1 or T: the palette), **Edit** (2: what is chosen on the map),
  **Map** (3 or M: the map open - its picture, name, place, size -, its properties, the rooms it leads to); at its
  bottom the tools: Undo, Redo; the arrow (V), Pencil (B), Rectangle (R), Ellipse (O), Fill (G), Eraser (E); Grid
  (Ctrl+G); the eye (H: the events shown on the map while placing; always with the arrow). See "The mouse and the keys".
- **No modes** (the old Tiles / Events layers are gone; Views/MainWindow.Place.cs): the tool decides. The arrow
  chooses what is on the map - an event (a door, a sprite, a secret, an event with commands...), in a room also its
  pieces (its sprites and events first; a chest's or a pot's piece with what it holds) - drags it to move it, and the
  Edit tab shows it; its right button: the menu (open it, choose the one under it, copy..., new here). The pencil puts
  the palette's thing; Alt+click takes what is on the map. Esc: back to the arrow, nothing chosen.
- **The one palette** (Place): everything that can go on the map open, as pictures in families that fold (a click on
  the family's head; kept from map to map), a search box over it, **Recently used** on top. An area: the scenery's
  objects by kind, the tiles by heading ("Tiles · Ground"..., folded until opened), **Doors & ways** (entrance, hole,
  way out), the characters as the game draws them (**Enemies**, **People**, **Bosses**, **Traps**, **Things**: the game's
  sprites by their kind), **Secrets** (what a bush or a rock hides, its picture the sprite it makes), **Story events**
  (an event with commands: its window opens). A room: the layer (All, 1, 2, 3), its pieces by kind, **Doors & things**
  (a door - put in the top wall, chosen -, a chest, a pot, a pushable block, a torch: the game's free places counted),
  the characters, Story events. A click on the map puts the thing there (chosen, one step to undo); things that cannot
  go there are taken back ("This cannot be put there").
- **Edit, in place** (Views/MainWindow.Edit.cs): the thing chosen's head (its picture - a sprite as the game draws it -,
  its name, what and where it is; its window, Delete), the other things on its tile as pills, its usual settings in
  rows: an entrance or hole where it leads (and how many other doors take it), a sprite its kind and the moments of the
  story it is in (Beginning / Middle / End, one at least), a secret what it hides, a chest what it holds, a pot what
  it hides; an event with commands its pages (+ a page), what it looks like and what starts it, and its commands as
  cards (an icon by kind; a block's parts - an answer, Else - as headings, their commands indented): a click edits
  one (its window), x deletes it (a block with everything in it), "+ Add a command" at the end of each part (RPG
  Maker's command list). "Go to ..." for what leads somewhere; "Open the full window..." (or a double click) for
  every setting. Each change one step to undo.
- On the map: each event a rounded mark of its family's colour with its icon (a sprite, an event with a look: its
  picture, a dot of its colour at its corner), the one chosen ringed with dashes; the thing chosen that leads somewhere
  joined by a dotted line to a picture of where it leads (drawn by the game once; a click: go there).
- **Undo / Redo** go back through everything done on the map in the order it was done (tiles, events, a room's
  pieces), each kind kept in its own steps as before.
- The palette's things of an area (Engine/Palette.cs):
  - **Objects**: the things of the game's maps drawn with the same graphics, whole (each group of tiles that
    are not plain ground joined by their sides - a tree, a house, a rock, a hedge -, from every area of that look,
    kept once), by kind (Trees & big things, Buildings & doors, Bushes & rocks, Water, Ledges & cliffs, Small things),
    the most common first (80 a kind at most). A click: the object is the brush, its ground left as it is.
  - **Tiles**: the single tiles under headings by what the game does with them (Ground, Tall grass & soft ground,
    Water, Ledges, Bushes & rocks, Doors & stairs, Holes, Walls/trees/buildings, Special), in the game's order of its
    tiles, eight to a row; a click or a drag (a block of tiles) makes the brush.
  A room: the game's room objects (the Rooms tool, below).
- **Go to a map** (the map open's button; Views/MainWindow.Browser.cs): a big screen over the window, tabs Light World,
  Dark World (the real world map made of every area as the game draws it: a click opens an area, its name under the
  mouse, the map open framed), Special Areas, Dungeons (each dungeon, its floors, their rooms), Houses & Caves, Other
  Rooms (pictures with their names); a search box finds a map anywhere. The pictures are drawn by the game one after
  the other in the background, a quarter of their size, kept while the editor is open (drawn again once changed).
  Esc or a click outside closes it.
- The maps (MapCatalog), "A Link to the Past" at its top: Light World, Dark World (a large area once), Special
  Areas (Master Sword's Grove, Zora's Domain, Triforce Room), Dungeons (each dungeon, its floors as the game's dungeon
  map names them - B2, B1, 1F... - and their rooms, from the game's own dungeon map), Houses & Caves (the room each of
  the game's entrances leads to, by the entrance's name), Other Rooms (the rest of the 296 rooms). The map open on
  translucent gold.

## Start: the launcher's Tools page (the tools always work on a whole game data)
Every tool works on a **whole game data** of the launcher's list (zelda3_assets.dat and its tables), never on pieces
kept apart: it opens one, changes it and saves it, so the engine and the mods read it as any other (100 % compatible).
- The launcher's **Tools** page lists the tools (the Map Editor alone). Open asks which game data, with
  what a game data is in a few words: **New game data** (a name and the one it is made from - an original or one
  already changed -, a whole copy made: `GameData.CreateFrom`, the original stays as it is; offered first) or **Change
  a game data** (an original is said to be changed then).
- A tool's game data: `LauncherData\roms\<id>\` like a ROM's, an id of its own (no ROM), rom.json `edited: true` and
  `base` (the one it was made from); **never made again from a ROM** (`GameData.DataFor` / `DataOf` give it as it is).
  The launcher names it "Changed · from <base>" in its lists (Game data page, Which game?), and plays it as any other.
- The launcher opens the editor with `--launcher --assets <its data file> --name <its name> --id <its id>`
  (`GameInstall.OpenEditor`, bridge `editor.open`; `data.createFrom` makes a new one).

## How a map is drawn: by the game (Engine/GameEngine.cs)
The game's engine runs in the editor on a thread of its own, hidden and silent (no window, no sound). A map is drawn
by the game itself, then read from its video memory and colors, so it is the game's picture exactly:
- An overworld area: Link warped there (the API's `ModWorlds.Warp`), the game run until the area is up, the animated
  tiles put at their first frame; then every map16 tile of the game's map of the area drawn with the graphics and
  colors the game loaded (Zora's Domain, the large special area, its four screens).
- The special areas: walked into the game's way (Overworld_CheckSpecialSwitchArea's exits 0x180-0x182 from Lost
  Woods, the bridge, Zora's waterfall); the Triforce Room through the ending's own module 19, after its fade-in.
- A room: a copy of the game's room (`Rooms[id].Original`) entered through an entrance like Desert Palace's (as
  RoomForge does), the game run until it is up; its two layers read from the tilemaps the game drew in its memory, in
  the screen's order (layer 1 low, layer 2 low, layer 1 high, layer 2 high; layer 2 only when the header shows it).
Each map drawn is kept. Every version the game plays draws (checked: USA, France, Japan 1.0).

## The mouse and the keys on the map (Controls/PixelGrid.cs, Views/MainWindow.Mouse.cs, Views/MainWindow.Selection.cs)
- One rule in every tool, area or room: **left = act, right = the menu of what is under the mouse, double click = its
  window** (a thing: its event window; a room's piece: chosen, the Edit tab; the ground with the arrow: the map's
  properties). **Alt+click** takes what is under the mouse as the brush (a tile, a drag: a block of tiles; a sprite or a
  secret; a room's piece); the menu has it too (Take what is here). The right button pressed while the left paints or
  draws keeps the stroke (one step in Undo), then is ignored until both are up.
- The interface's size (`Views/UiSize.cs`, View › Interface size, 100 to 300 %, kept in `LauncherData/editor-settings.json`): every window's
  content is drawn bigger by a `LayoutTransformControl` put in its template, its measures (written for 100 %) multiplied as it opens, within the
  screen; the lists, menus and tips follow (`Popup.InheritsTransform`, Theme.axaml). A size of the window (`Bounds` of a `Window`, a place of the
  mouse in it) is divided by `UiSize.Scale` before it is used inside. The map keeps its own zoom, so its pixels stay even (`MapZoom`). Self test
  `--uisize` (pictures at each size, the map's tile under the mouse, the tour, a list and the menus).
- **The right click's menus whole** (`WholeMenus`): Avalonia never makes a menu opened at the mouse bigger after its first layout, and the shortcuts' column has its width at the second
  one only; it is made at once when a menu opens. `--menus` with the other tests; `--menucheck <folder> --assets <dat>`, started by `tools/run-hidden.ps1`: the real windows (menus.txt, menu_*.png).
- The view: the **wheel** zooms where the mouse is (0.25× to 8×), the **middle button** or **Space + left** moves the
  map, **Fit** (F, Ctrl+0) the whole map in the window, + / - , Ctrl+1..8 a zoom; the map in the middle of the view when
  it is smaller; the grid drawn from 6 pixels a cell.
- Tools (the column's bottom): **Arrow** (V, S or A), **Pencil** (B or P; Shift+click: a straight line from the last
  place; it draws without holes when the mouse goes fast), **Rectangle** (R), **Ellipse** (O), **Fill** (G), **Eraser**
  (E: an area's ground - its most common tile - put back; in a room, the pieces under the mouse deleted, one step).
  Under the mouse: the **ghost** of what will be put (tiles, a room's piece, a sprite), the cursor of the tool (a cross;
  the arrow's four arrows over a thing, the hand for the view, the pipette with Alt), the cell and the name of the thing
  at the bottom, one hint at the top right (what is chosen, else what the mouse would do).
- With a thing as the brush (a sprite...), a click on a thing already there chooses it (one thing a cell); the ground
  gets a new one.
- **The arrow**: a click chooses a thing (the Edit tab), Shift/Ctrl+click adds or takes one away; a drag from the ground
  draws a rectangle choosing the things and tiles inside (Shift+drag: anywhere - a room is all pieces); a drag on a
  thing chosen moves the whole choice, its pictures following the mouse (a room's door alone along its walls).
  **Arrows** move the choice one tile (Shift: 4; a room's one piece keeps its own keys, Shift = its size), **Ctrl+C / X
  / V / D**, **Del**, **Ctrl+A**, **Esc**. Pasting goes where the mouse is, on any map: an area's sprite becomes a room's
  and back, the tiles only into an area, a room's pieces only into a room (what cannot be is said), an event with
  commands gets a new id. Several things chosen: the Edit tab lists them with Copy / Cut / Duplicate / Delete. Each
  command is one step in Undo.
- The keys never act while a field, a list, a number or a slider has the focus (only Ctrl+S). Others: H the events on
  the map, Ctrl+G the grid, 1 / 2 / 3 (T, M) the tabs, F5 Test here, F9 the database, Ctrl+P the properties.

## Painting (the overworld's areas)
- **Auto-edge brush** (Azakaela Redfire; "Terrain brush" until 1.15): right-drag a filled 3 x 3 patch on the ground layer of a map
  (corners, edges and centre). Choose Auto-edge brush beside Fill, then drag to grow a patch. Joining strokes
  with the same sample updates old borders locally. Unrelated tiles stay untouched outside the stroke.
  One drag is one undo step; the editor keeps tags in its objects book. The game receives ordinary tiles.
  Use a sample compatible with the map's look.
  Optional **5 x 3 sample**: keep the normal 3 x 3 block at the left, and put the four inward
  corners at the right in a 2 x 2 block (top-left, top-right / bottom-left, bottom-right);
  the two unused cells below these are ignored. The brush still paints a 3 x 3 footprint.
  It picks the inward corner when all four sides are occupied and exactly one diagonal is missing.
  Drag over an old matching 3 x 3 terrain patch with this sample to refine its nearby corners.

- The brush: a click in the palette (a tile) or a drag (a block of tiles), or Alt+click on the map. A changed map has a
  dot in the tree, the title a star; closing asks Save / Don't save / Cancel.
- **Save** (Ctrl+S) writes into the game data open; a launcher's original game data gets rom.json `edited: true` (the
  launcher never makes it again from its ROM). **Save as** (Ctrl+Shift+S) writes a new game data beside it in the
  launcher's roms folder (an id of its own, `edited`, `base` = the one open), then goes on with it; the launcher shows
  it when its window comes back (and when the editor closes).
- **One journal** (Views/MainWindow.Journal.cs): every change - tiles, events, a room's pieces, a map's properties
  (window or Map tab), an area's size, the switches' names, the common events, the texts, the database - is one step
  holding its parts before and after (values: a step undone after a Save is written again). Ctrl+Z undoes the last step
  wherever it was (its map opened again), Ctrl+Y does it again; the buttons' tips name the step; 500 steps kept. A
  window open on a change (event, properties, names) takes in what it opens (the database from "Edit the text...") and
  its Cancel puts everything back. "Changed" (a map's dot, the title's star) is where the journal is against where it
  was saved: undone back to it, nothing is changed. Clicks in a room while it is drawn again wait their turn. After each
  step the game data in memory is written (a model back to what was read writes the file's own bytes: lists encoded
  in a fixed way, rooms and texts made from the bytes read each time - never growing) and the engine is given the
  tables it draws from. A table that cannot hold the step takes it back with a message. The maps' pictures: the 40
  last opened kept. Checked (`--journal`): 300 changes at random on 5 maps, 300 Ctrl+Z: the file the same to the byte
  as read, no map marked; 300 Ctrl+Y: the same bytes as after the changes.
- **Nothing lost** (Views/MainWindow.Safety.cs): a save is written whole into `.saving` beside the files, then the
  files as they were moved to `backups/<date>` (the 5 latest kept; **... > Go back to an earlier save...** puts one
  back, the current state kept as a backup) and the new ones moved into place; a save cut off is put back when the
  editor opens. Every 2 minutes (and on any error) the work is kept in LauncherData/editor-recovery/<id>: opened again,
  the editor offers it back. `editor.lock` (its PID) refuses a second editor on the same game data (the launcher too).
  An events, database or tables file that cannot be read is told, copied to `.broken-<date>` and never written over.
  Saving an original game data asks: Save as my own (recommended) or Change the original. Test here leaves the
  changes unsaved. A full table of the game (the overworld's 65 536 pieces of 2 x 2 tiles, 255 entrances, 16-bit
  offsets) refuses the change with a message, nothing written; the Map tab shows the room left.
- How it is written, in the game's own way (Engine/GameDataFile.cs, Engine/OverworldMaps.cs): the file's assets read
  and written as Assets.LoadAssets / AssetFile.Write do (names unchanged, sizes free). Each screen is 16 x 16 pieces of
  32 x 32 pixels, each piece four map16 tiles (kMap32ToMap16_0..3); a changed 2 x 2 group takes a piece the game has
  with those four tiles, else a new piece added after the game's (the game's pieces never change); a changed screen
  is written with the game's compression's "copy" command (kOverworld_Hibytes_Comp / Lobytes_Comp), which the game's
  Decompress_bank02 reads as any other.
- Checked (`--paint`, USA, France, Japan 1.0): the editor reads the 131 areas exactly as the game; written back
  unchanged, the file is the same bytes; painted, saved and read back: the same tiles; the game itself, Link taken
  there, decodes in its memory (dung_bg2) the same tiles as the file; the engine's picture of the saved data is the
  editor's picture byte for byte.
- Rooms are not painted with tiles: they are made of the game's room objects (the Rooms tool, below).

## The event layer (Engine/Events.cs)
RPG Maker's layer buttons: **Tiles** (painting) and **Events** (T / E). In the event layer the map's events are drawn
as coloured marks with a letter, each at the middle of what it is (pixels: an entrance on its door - the game's place is
the tile at the door's left a row up, Overworld_UseEntrance -, a hole on its hole, a way out and where Link comes in at
his feet, a room's door, chest or pot at its middle; an entrance or hole dropped or added on a cell has its middle
there), painting is off, the hint over the map sums them up ("13 entrances, 2 holes...") and says
what is under the mouse; a click marks a cell, a **double click goes where it leads** (the room an entrance, a hole,
a way out or a door leads to opens in the tree). Read from the game data (nothing changed):
- An area: **E** entrances (kOverworld_Entrance_*: the door, cave or stairs, the room it leads to), **H** holes
  (kFallHole_*), **X** the places Link comes out of rooms (kExitData_*; the game's special ways left out), **S** its
  sprites (kOverworldSprites, the world's middle step: after the castle, before the tower), **?** the secrets under
  its bushes, rocks and ground (kOverworldSecrets).
- A room: **S** sprites, **C** chests and what they hold (the chest objects in order, the room's chest list), **?** what
  pots hide, **D** doors (Dungeon.cs's door places: a door in the outer wall leads to the next room of the game's
  16-wide grid, one between the room's halves stays in it, the dungeon's entrance doors lead outside), **L** where Link
  comes in from outside (the entrances' places). Above the map, "Leads to": its stairs and hole. The header holds four
  stairs' rooms and a hole's whether the room has them or not: a stairs' room is kept when its stairs lead back, or on
  the next floor of the same dungeon; a hole's when lower in the same dungeon (MapCatalog.RealWays).

## Changing the overworld's events (Engine/OverworldEvents.cs, Views/MainWindow.Events.cs)
In the event layer (the Edit tab) the column shows the **Events** panel; the sprites shown are the top bar's Story (the world's three steps:
Beginning, Middle, End - each its own list in the game), the chosen place (a click), a card for each event there
(a sprite's type, a secret's content, the entrance a door or hole takes: lists to change; Go there; Delete), and
**Add here** (sprite, secret, entrance, hole). A mark dragged moves its event; Del deletes the chosen one; Undo / Redo
(per area) work on the events in this layer.
- A room (Engine/RoomEvents.cs): its sprites (type, moved by dragging, added, deleted with the key the sprite drops
  after it), what its chests hold (the game's items) and what its pots hide (the drops, a floor switch). Chests and pots are
  the room's objects: they are put, moved and deleted with the Rooms tool (below), their contents going with them. Written in kDungeonSpriteOffs /
  kDungeonSprites (a sort byte, 3 bytes a sprite, 0xff), kDungeonSecrets (the rooms' places first, then place and
  code, 0xffff), kDungeonRoomChests (room | 0x8000 big, item; a room's in the order of its chests).
  Checked: the 296 rooms read as the game reads them, all written again the same, changed/saved/read back the same,
  the saved file read by the engine the same.
- Written in the game's own tables, only those changed (an unchanged file stays the same bytes): sprites
  (kOverworldSpriteOffs - 3 steps x 144 areas - into kOverworldSprites: y, x, type, 0xff), secrets
  (kOverworldSecrets_Offs into kOverworldSecrets: the place with its top bit kept, what, 0xffff), entrances
  (kOverworld_Entrance_Area / _Pos / _Id), holes (kFallHole_Area / _Pos / _Entrances). Lists the game shares between
  areas (the empty one) are given an area its own when it changes; one area's steps sharing a list keep sharing it.
- An entrance or hole works where Link can touch it: on a door, a cave mouth, a hole of the map's tiles.
- Checked (`--editevents`): the editor reads the 131 areas x 3 steps exactly as the game; all written again, the same
  events; added, moved, deleted, undone, saved and read back: the same; the saved file opened again in the engine:
  the game's reading = the editor's.

## Where a door leads, in three clicks (Views/MainWindow.Links.cs)
A door or a hole put with its brush (or a door's **Where it leads, and back…** in Edit) opens the assistant over the
map: ① **Where to?** - the rooms of Houses & Caves or Dungeons in pictures (as Go to a map shows them, a search), or
**+ New house or cave** (a place of its own, made like the game's first house look); ② **Where Link arrives** - the
room drawn by the game, its doors out glowing: a click near one puts Link in its doorway (as the game's houses have
him, 16 pixels past the door's middle), elsewhere on the 8-pixel cell clicked; a made room with no door out gets one in
its bottom wall (a door drawn and the way out at its place, as the game's houses have them); ③ **The way back** - the
door's picture and the arrival's side by side: a house's or a made room's way back is the game's own (it puts Link back
at the door he came in by), a dungeon's room's way out (kExitData: the rows the game looks in) is moved in front of the
door if asked; a room with no way out is said in red. Done: the door takes an entrance of its own (a new row, never one
of the game's changed), made like an entrance into the same room (else one of its dungeon, else Link's House): its
music, dungeon, palace; the view from Link's place (`EventTables.PlaceLink`), the floor of a made room. One step to
undo (the house made with it); Cancel takes back the door just put. A hole: the same, no way back. A game start
(Edit: **Start in another room…**): ① and ② only. A made room's stairs and holes (Map tab, Its ways, **…**): the place's
rooms, Link arriving at the same place, the stairs back set by themselves (`SetWay`).
**Links** (the top bar's door icon, K): every door, hole and way of the map, a line to a card naming where it leads -
green there and back, amber coming back out elsewhere, red broken (no room, no door out, no way out); a card's click
goes there. `--links5` checks it all (22 checks) and writes links5_testhere.txt: the game walks into the new house by
Sick Boy's House's door in Kakariko and back out in front of it (testhere.log: "into room", then "out in area").

## The event window (Views/EventWindow.cs, Views/MainWindow.EventEditor.cs, Engine/GameTables.cs)
RPG Maker's event editor: in the event layer, the **right button** on an event opens a menu with each event of the
place ("Edit: ..."), and anywhere **New ... here** (an area: sprite, secret, entrance, hole, way out; a map of the project's: secret; a room: sprite,
chest, pot, door), which makes the event and opens its window; the event card's **Edit...** opens it too. The window
(RPG Maker's way, everything in sight): a big window with the event's settings in boxes side by side, each changing
the editor's model at once (lists of the game's values in words, numbers, ticks; hexadecimal digits for the raw
ones); **OK** keeps everything as one step to undo, **Apply** keeps the changes so far as one (the map shows them,
the window stays open), **Cancel** puts everything back to the last Apply (Engine/GameTables.cs's snapshots: the
tables, a room's shape, the map's lists). What each kind holds (a box each):
- **Entrance / hole** (overworld): its place; the entrance it takes (a list of every entrance and the room it leads
  to; "New entrance": a copy of it for this door alone - the game has room for 255 -; a note when other doors take
  the same one); the entrance's **Arrival**: the room, Link's place (numbers, or **Choose on the room...**: the room's
  picture, a click where Link's feet are), the view made from it (ticked: scroll, camera thresholds, view bounds and
  quarters as the game's entrances have them - EventTables.PlaceLink: the room's layout and Link's quarter; the
  camera's y threshold a pixel less in a doorway; the bounds and quarters' bytes learned from the game's entrances;
  108 of the game's 133 made exactly, the others disagree among themselves for the same layout and quarter), the
  layer, the doorway; **Dungeon & music**: the dungeon (its map and keys), the floor, the graphics, the music (or "keep
  the music", "the story's"), the door drawn outside; **Advanced**: every value of kEntranceData_* as it is.
- **Way out** (kExitData_*): the room it is the way out of (the game takes the last one listed for a room: a note
  says when another one wins), the area, Link's place (numbers or **Choose on the area...**), the view made from it as
  the API's ways out make it; the doors drawn opened (plain, big); Advanced: every value. Deleting one leads no room
  to it (0xFFFE, as the API's own new ways out).
- **Link comes in** (a room: an entrance's arrival) and the game's **starting points** (kStartingPoint_*, the house,
  the sanctuary...: G on the map, with the entrance each stands for): the arrival's tabs above. Dragging their mark
  moves Link (the view made again when ticked).
- **Sprite** of an area: its type, place, the story's steps it is in (the game keeps an area's sprites three times;
  in none: refused). Of a room: type or overlord (its number), place, upper floor, subtype, the key it drops.
- **Secret** (an area's, or a project's own map's: `BookMap.Secrets`, things only, given to the game by `ModWorld.AddSecret`), **pot** (what it
  hides, its place, its layer; `HideInRoom`: one that hid nothing, or a new one), **chest** (what it holds; a big chest: the chest
  object changes too), a room's **door** (wall, place, type).

## The game's texts (Engine/GameTexts.cs, Views/TextsWindow.cs)
**Texts** (the top bar's ..., Ctrl+M): every message of the game in a list (searched by words or number), the one chosen
written as the game's texts are (zelda3's dialogue.txt: letters, [commands] with their two-digit numbers), buttons
that put a command in ([Name], the lines, [Scroll], [Waitkey], the answers, waits, speed, colour, the item, sounds,
the box's place, the buttons' symbols), what shows it (an area's signs, a room's telepathic tile), its pages in the
game's text box drawn with the game's letters (Game.Texts.Picture). A wrong command or a letter the font lacks is
told under the text. Read and written as the API decodes and encodes the game data's language
(TextRegistry.GameMessage / EncodeText, through InternalsVisibleTo): kDialogue holds a dialogue a language, the one
the game reads (the engine's dialogue_blk) its dictionary and its messages (a changed one written whole in letters
and commands); the Japanese one its bank of messages (FB) and their numbers (a changed one added to the bank).
Checked (`--texts`, then `--dumptexts` on the saved file): the 397 messages all written again, one changed through the
window; the saved file read by the game: every message the same but the changed one.

## A map's properties (Engine/MapProperties.cs, Views/MainWindow.MapProperties.cs)
**Properties** (the Map tab, the top bar's ..., Ctrl+P), RPG Maker's map properties in the event windows' big window (its boxes side by
side; OK / Apply / Cancel the same);
each graphics or colours choice says which maps of the game use it ("Colours 0 - like Northern Pond..."). OK: the map
drawn again by the engine with them (its tables given the change: GameEngine.Patch); written on Save.
- An area: **General**: its **size** (one screen, or 2 x 2: below) and the message its signs show (kOverworld_SignText,
  "Edit the text..." opens the texts at it); **Music**: the music and ambient sound at each step of the story
  (kOwMusicSets: the Light World's four steps; kOwMusicSets2: the rest); **Look**: tile graphics
  (kOverworldAuxTileThemeIndexes), colours (kOverworldBgPalettes), sprites' graphics and colours at each step.
- A room: **General**: its layout (0-7: its frame of walls and which parts the screen shows together; a room of the
  game is 512 x 512), its two floors, the quarter of its data, the second layer, collision, dark; **Look**: colours,
  graphics, sprites' graphics; **What happens**: effect, tags 1 and 2, its pits hurting Link (kDungeonPitsHurtPlayer),
  its telepathic tile's message (kDungeonRoomTeleMsg); **Stairs & hole**: where the hole and the four stairs lead (a
  room of the same half of the game's rooms: header bytes 9-13) and the layer Link arrives on (bytes 7-8); **Music**:
  the music each entrance into it starts. A changed header is added after the game's (kDungeonRoomHeaders / Offs).
- **An area's size** (EditProperties, ResizeArea): made large, its neighbours at the right, under and under right
  (all small, not on the world's edge) become part of it; made small, its four screens become four areas. Both
  worlds change (they share the layout: the C reads it by cell). The layout (kOverworldMapIsSmall, 0 for each of a
  large area's cells), the four areas' events moved to the area they are in now (sprites of the three steps, secrets,
  entrances, holes: their places from its top left), the ways out onto them made again for the new size, the tree
  made again. The tiles are kept as they are (the game keeps a map a screen). The large area's music, graphics and
  colours are its top left's.
- **The engine** (Triforge.Game, Extensions/OwLayout.cs): the C has the layout twice, in the data and in its code's
  tables made for it (kOverworldAreaHeads, kOverworld_OffsetBaseX / Y, the scroll targets, kSwitchAreaTab1). A game
  data whose layout is the game's uses the C's tables (nothing changes); one whose layout differs has them made from
  it as the C's are (a cell's area: the large area covering it), the same rules as the mods' worlds.
- Checked (`--props`): changed through the window, cancelled, saved, read back; 2A, 2B, 32, 33 made one area, small
  again (the same events at the same places), large again, saved; the saved file opened (`--maps a:2a,a:6a`): the game
  draws 2A and 6A 1024 x 1024 and its memory holds the file's tiles; `--walk`: Link walks into 2A from 29 and from 22,
  out of it into 2C, and from 2C left into 2A (2B is part of it), the map in memory the file's each time.

## The Rooms tool (Engine/RoomObjects.cs, Engine/RoomLook.cs, Views/MainWindow.Rooms.cs)
A room's **Objects** layer (the Tiles button of an area): the room is made of the game's room objects, drawn by the
game one after the other in three layers (1 the main one, 2 the second - BG2 -, 3 drawn last), then its doors,
pushable blocks and torches. The map's grid is then 8 pixels (an object's place); only the thing under the mouse
(a dashed frame) and the things chosen are framed (layer 1 cream, 2 green, 3 violet, doors blue, blocks and torches
yellow; the chosen one gold).
- **The layers' panel** (over the map, at its left; Views/MainWindow.Layers.cs): **All** (as the game shows it), then
  the layers named by what they are - **On top** (layer 3), **Floor & walls** (layer 1, the main one), **Below** (layer
  2: the floor seen through the main one; "Second layer" when the room shows it over the main one) - each with its
  number of pieces, an eye and a lock. A layer chosen: drawn bright, the others faded in the picture itself (the game
  draws the room's two backgrounds apart: GameEngine.Room gives `Main`, `Other` and how the room shows the other one -
  hidden, behind, in front - from the game's own screen registers), only its pieces chosen, new ones put into it. The
  eye hides a layer's pieces (the room drawn again without them; the view only, nothing changed, nothing to undo); the
  lock keeps its pieces from being chosen (click, rectangle, Ctrl+A). Another map: all layers shown again, none locked.
  **Collisions** (C): what Link meets on the main layer coloured over the room (walls, holes, water, stairs, ledges,
  doorways, open to the floor below, chests/pots/blocks, others: the game's tile attributes), with its legend.
  **Upper / lower** (L): ▲ on the marks of sprites and entrances on the upper floor (the game's bridges), ▼ on the lower.
- **Names** in plain words (Engine/PieceNames.cs: each of the game's 328 pieces named from its picture - `--mockrooms`
  draws them all -, with its heading and words to find it by: "wall corner", "stairs", "pots"); the game's code names
  only for a piece not in that table. **Palette**: the pieces of this room's style (used by the game's rooms with its
  graphics) under their headings, then "Other styles' pieces" (closed at first).
- **Sizes without numbers** (Views/MainWindow.Stretch.cs): a piece's real sizes are measured - the game draws it at its
  16 sizes (the bytes' 0-3 each way) and the different pictures are its steps: 16 along one way for walls and rails (the
  game's size 0 is the longest: 32 steps), 4 x 4 for floors and ceilings. The piece chosen shows handles for the ways it
  grows (right, bottom, corner); dragging one shows the piece at once at the size nearest the mouse (the editor's
  picture), released the game draws it (one step to undo). Its card: a slider of its steps ("Length 5 / 16"; Across and
  Down for floors), kept once it rests. Moving pieces carries their picture; a piece put shows at once.
- **Doors** (Views/MainWindow.Doors.cs): the Door brush (Place) - the nearest wall's 12 places lit under the mouse, the
  door drawn at the nearest, "leads to" said; a click puts it (the arrow back). A door dragged snaps the same way. Its
  card: its wall and place in words, **Leads to** the room beyond the outer wall on the game's grid (or the room's other
  half) with **Go there**, its **type in pictures** (each drawn by the game in this room's look and wall:
  Game.Graphics.Door, internal), the types named in plain words (RoomLook.DoorTypeName).
- **A sprite's card**: what it is, its floor (▼ Lower / ▲ Upper), what it drops when beaten (nothing, the room's small
  key, the big key - in pictures), its own setting. **A chest's**: its content in pictures (the item as Link holds it up:
  Game.Items.ReceiptIcon), the most common first, any item in the list. **A pot's**: what it hides, in pictures. A pot of
  the room's second background is marked 0x2000 in kDungeonSecrets (RoomDraw_SinglePot's mark): its place and secret
  follow it.
- **A room's shape** (Map tab; Views/MainWindow.Shape.cs, Engine/RoomTemplates.cs): a room is four quarters of the
  screen's size; its layout (the layout byte's bits 2-4) says which scroll together - 8 pictures, the simplest first
  ("One big room", "Two halves, side by side"...). The game draws each layout's frame of walls itself
  (kDungeonRoomDefault) and keeps the camera in a part (kLayoutQuadrantFlags, which the parts follow). With the Map tab
  open the room's parts are drawn over the map in their colours. One step to undo, named.
- **Templates** (Map tab): Empty room, Corridor (up-down), Corridor (across), Pit in the middle, Four columns - chosen,
  then a click in a part of the room puts it there (the part lit under the mouse): the part's pieces replaced (chests
  and pots kept, with their contents), the template's pieces first in the main layer. They are made of the pieces the
  game's own frames use (walls, corners, the big dark ceiling), so they draw in every dungeon's style. Esc lets go.
- **Rooms beside** (Views/MainWindow.Neighbours.cs): a pill on each edge of the map names the room there on the game's
  grid (16 rooms wide) when it is on the same floor or a door of this room leads to it (not a way out); a click or
  Ctrl+arrow opens it. A door's card says "the world outside" for the ways out.
- **Places of the game data's own** (Views/MainWindow.Places.cs, MainWindow.Ways.cs; the game side
  src/Triforge.Api/Runtime/RoomBook.cs): dungeons, houses and caves made in the editor, with as many floors and rooms as
  wanted, beside the game's 296 rooms. Kept beside the game data in `zelda3_rooms.json` (RoomBook: the places - name,
  kind, floors, boss room -, each room's id, name, place, floor and its bytes in the game's formats - header, objects and
  doors, sprites, pots, chests, blocks, torches, the high bytes of its stairs' and hole's rooms). Each floor is a bank of
  room ids (a 16 x 16 grid of its own: ids 0x200-0xFFF, then 0x1100 and up). While the editor is open the rooms made live
  in its models like the game's (RoomObjects / RoomEvents / MapProperties "extras", never in the game's tables); a step
  keeps the whole book (part "rooms"). The game reads the book at its start (ModStartup: RoomBook.Apply): the rooms as a
  mod's rooms (RoomRegistry.Set), the dungeons as a mod's dungeons (keys, big key, map, compass; the map screen shows
  their floors and the boss's room); without the file the game plays as the original. Making: "Go to a map" ›
  Dungeons › "+ New dungeon" (Houses & Caves › "+ New house or cave"): a window - name, kind, look (each game dungeon's
  entrance room, drawn), first room (the templates). The plan of a place made shows its empty places beside its rooms:
  a click asks what the new room starts as (a template, or a copy of a room beside) and puts doors in the middle of the
  walls it shares with the rooms beside (both sides: they meet). The plan's bar: the place's name (a click renames it),
  its floors, + Floor above / + Floor below (a first room at the place of the room open), Delete... The Map tab of a
  room made: its name, "The boss's room", Delete this room (the doors beside that led to it go too); "Its ways": its
  stairs as the game numbers them (read from the room as the game drew it: the attribute 0x30-0x37 under or over each
  stairs tile), named by their piece, and its holes (its pits), each "leads to" a room of the place; stairs given a room
  whose stairs lead nowhere yet get the way back. Test here into a room made enters it by an entrance of its dungeon (a
  house's or cave's: like Link's house's).
- **The floor plan** (Tab, or the top bar's Floor plan; Controls/RandomFloorPlan.cs, Views/MainWindow.Plan.cs): the open
  room's dungeon floor whole - its rooms at their places on the game's grid, each drawn by the game, the doors between
  rooms that touch drawn over the walls they cross, the stairs and holes to other floors as badges (▲ 2F, ▼ B1: a click
  shows that floor), the floors' buttons; a click on a room opens it; Tab or Esc back to the room. A room on no
  dungeon's floor (a house, a cave) has none (said).
- **The room** (Map tab): Clear the room (pieces, sprites, chests, pots, blocks, torches; its doors kept), Back to the
  original (pieces, doors, shape, sprites, chests, pots, properties as the game has them: the game data the open one was
  made from - rom.json's base, back to one never edited -, else the open one as it is on the disk). One step to undo each.
- The column (Place): **Chosen** (the thing chosen, to change), **Layer** (the layer new pieces go into, as the panel),
  **Add** (a door; a block or a torch at the place
  clicked last), then the palette: every object the game's rooms use, drawn as this room draws it (each alone, by
  the game's own routines in the room's graphics and colours: Game.Graphics.Object; those that draw nothing here left
  out), at the size the game uses most, under headings (Walls & ceilings, Floors & carpets, Pits, water & edges, Stairs
  & ladders, Chests, pots & blocks, Rails & rides, Decor & others), the ones of the rooms with the same graphics first,
  then the most used. A tooltip: its name (the game's), family and id, how many times the game's rooms use it.
- Tools: **the arrow** (V): a click chooses the smallest thing under the mouse, the right button's menu the one under
  it (things on top of each other); dragging moves it (a door to the nearest of the game's door places); Shift+drag a
  rectangle choosing several. **Eraser** (E): the pieces under the mouse deleted. **Pencil** (B):
  the object chosen in the palette put where the mouse clicks (its picture's top left there). Arrows move the thing
  chosen a tile (a door to the next place along its wall), Shift+arrows size a stretchable object, Del deletes it.
- The card of the chosen thing: an object's layer, size (stretchable ones: 0-3 across and down), To back / To front
  (drawn first or last in its layer), Delete; a door's wall, place (1-12: the game's places, 1-6 the outer half) and
  type; a torch lit from the start or not. Undo / Redo per room; each change drawn again by the game (a third of a second).
- A chest keeps its content and a pot what it hides wherever they go (the game gives the n-th chest object the room's
  n-th content of kDungeonRoomChests, a pot what kDungeonSecrets lists at its place); a chest put holds five rupees
  (changed in the Events layer), a chest or pot deleted takes its content with it. A room of the game has 6 chests at
  most (its save flags), 16 blocks and torches together (the game's slots).
- Written in the game's own tables (only those changed): **kDungeonRoom** - a changed room's bytes (the floors, the
  layout, each layer's objects then 0xFFFF, the door list after 0xFFF0) added after the game's, **kDungeonRoomOffs** and
  **kDungeonRoomDoorOffs** pointed at them (the game's bytes untouched; past the 16-bit offsets' 64 KB the table is laid
  again, each room once); **kMovableBlockDataInit** (the game's fixed table of 99 blocks: a block deleted gives its line
  to no room - 0xFFFF -, a block added takes such a line, from any room); **kTorchDataInit** (the game's fixed 0x120
  bytes: the places of the torches deleted go to the game's own spare list - room 0xFFFF -, a torch added takes one; a
  room's first torch also takes two for its list). The game's tables are full: a block or torch is added once one
  (any room's) is deleted; the Add buttons say how many are free.
- An object is never written as the lists' own words (0xFFF0, 0xFFFF): a stretchable or special one goes to x 62 at
  most (x 63 would read as a single piece), as the game's rooms do.
- Checked (`--rooms`, and every self test): the editor reads the 296 rooms' objects, doors, floors, layout, blocks and
  torches as the game reads them; each room made again = the file's bytes and door places; all set again unchanged:
  the same file; in Link's House a pot put, the chest moved (its content with it), a pot with a secret moved (the
  secret with it), an object sized, one put into layer 3, a door added and changed, undone and done again, a torch
  deleted and added, a block deleted in one room and added in another; saved and read back: the same rooms and events;
  the saved file opened again (`--assets <saved> --maps r:104`): the game draws the room as the editor showed it, pixel
  for pixel.

## Events with commands (Views/MainWindow.Scripts.cs; Triforge.Api's Runtime/MapEvents)
RPG Maker's events, beside the game's own: kept in the game data's **events book**, `zelda3_events.json` beside its
zelda3_assets.dat (EventBook: a game data's file like its tables; Save as and the launcher's New game data copy it; an
empty book: no file).
- On the event layer: "!" marks, or the event's first page's sprite drawn as the game draws it (RPG Maker's way);
  the right button's **New event with commands here**, and on one its window, RPG Maker 2003's event editor in one
  window: at the top its name, its place, Delete event; the pages' tabs (1, 2...) with New page, Copy page, Paste
  page, Delete page, Clear page; then the page shown: at the left its **Conditions** (ticked, each with its value:
  a switch is ON, another, a variable is at least a number, its self switch A-D is ON, Link has an item; the game
  takes the last page whose conditions hold), its **Event graphic** (a game sprite, drawn, shown at its place while
  the page is at work, or none) and its **Trigger** (Action button: A pressed facing it or on it - the game's own A
  action left out -; Player touch; Autorun; Parallel process; when Link comes into the map); at the right its **Event
  commands**, the whole height, RPG Maker's list: a line each, indented in its block, coloured by kind, the last line
  "◆" to add at the end; a double click inserts (on the last line) or edits; the right button: Insert..., Edit...,
  Cut, Copy, Paste, Delete, Up, Down; keys Enter, Insert, Delete, Ctrl+C / X / V; the same buttons under it. Insert...
  (a command goes above the line chosen) opens the commands' window: every command by group in sight (three
  columns, what each does when the mouse is on it), then the command's own window. OK, Apply, Cancel as above.
  Dragged, the mark moves it; Del deletes it; its changes undo as the other events'.
- The commands (EventCommands: each a kind, numbers N and a text T): Messages - show text (the game's notation), show a
  game message, show choices (a question, 2 or 3 answers, each with its commands: When ...); Flow - conditional branch
  (a switch, a variable compared, its self switch, an item, rupees, health, the answer chosen, Link's facing, the map
  Link is in; Else), loop and break, label and jump, wait, call a common event, exit, comment; Game progress - control
  switches (a range: on, off, the other way), control variables (set, add, subtract, multiply, divide, remainder: a
  number, a variable, a random number, rupees, health, Link's tile, the last answer, magic), control self switch; Link
  - give an item (held up as the game does), rupees, health, recover all, heart containers, magic, bombs, arrows, small
  keys; Places & sprites - transfer (an area's tile, or a room through an entrance), show a game sprite, erase the
  event; Sound & screen - a sound, a music (or the music fading), a flash, a fade.
- **An event's look is the event itself** (RPG Maker's event graphic; Triforge.Api MapEvents/EventActor.cs): a sprite of
  the engine's own (owned by the game data: GameDataMod) drawn with the chosen game sprite's own pictures (its graphics
  and colours wherever it is; the pictures facing the way it goes, from those the game showed while it moved that way:
  SpritePictures.Walking, animated standing too), never fighting nor hurt, standing in Link's way, unless its page
  **plays the game's own behavior** (ticked by default): then it is the game's sprite itself, its AI, animations and
  fights as in the game (drawn with its own pictures where they are not loaded: SpriteFit). Without it, its page's **Movement**: stays, walks about at
  random (48 pixels round its place), comes toward Link (when near); **Speed** slow, normal, fast; it stops at walls (the
  game's tile collision) and holds still while an event's commands hold Link. Its commands start where it is now: A
  facing it (from Link's feet, or its tile), Touch when it and Link touch. Checked in the game (play.sh on a copy of a
  game data): a Moldorm event walking about before Link's House in its own colours; one coming toward Link and asking
  its question when it touches him.
- **Choosing a switch or a variable** (a page's conditions, the commands, a common event): a button with its number and
  name opens RPG Maker's selector (Views/NamePickWindow.cs): the groups of 20 at the left, the group's at the right, the
  one chosen **named in place** under them, **Max** (by twenties); OK or a double click chooses, Cancel puts the names back.
- **Edit > Switches and variables...**: their names (one a line, side by side). **Edit > Common events...**: RPG
  Maker's database: their list at the left (New, Delete), the one chosen at the right (its name, how it runs - called
  by a command, or autorun / parallel while a switch is on -, its commands as above).
- **In the game** (Triforge.Api, MapEventRunner, internal): the program reads the book beside the game data it plays
  (ModStartup); a book with events starts the hooks as a mod does (a game data without one plays the original game,
  nothing started). Each frame (ModHooks): the map Link is in (`area:2C`, `room:104`), each event's page at work and
  its sprite, what starts its commands, the commands run (a text waits for the box to close, the answers for the one
  chosen, an item for Link to put it down, a transfer for the new place, a fade for its frames); Link held still while
  an event that is not a parallel one runs (the text box still reads the buttons). The switches, variables and self
  switches are saved with the game file (ModLoader.EventsFileData: saves/mods/MapEvents/fileN.json).
- Sure footing (phase 6.A): an event's and a common event's id is never given twice (EventBook NextEventId /
  NextCommonId: a deleted event's self switches and a call to a deleted common event stay theirs); an event always has
  a page (a file with none is read with one); a page copied is pasted with its commands; what a field shows is what is
  kept (a switch or variable shown 0001, a map); a value the list has not (a deleted common event) is shown and kept;
  fewer answers ask before deleting the commands of the answers taken away. In the game: the watch on stuck commands
  counts only play (a text being read, a menu, a Wait are not stuck) and lets the event start again; out of play (the
  title, a file loaded, Link's death, quitting) everything starts again - erased events back, commands stopped, a screen
  the events faded shown, the buttons never held back; a fade stopped halfway is finished; break finds its own loop;
  the map left takes what waited its turn there with it; one parallel process an event; erase in a common event stops
  its caller; a look with no place among the game's sprites is tried again, its tile still starts it.
  Checked: `--eventbugs` (each of them done again, 21 checks).
- Checked: `--scripts` (an event made through the right button, its commands through Insert and each command's window,
  a second page on its self switch, a touch event, a coming-in event, the names, a common event; saved and read back;
  then run by the game's engine: the coming-in event; A on the event - the text, the question, the first answer, the
  item, the switch, the common event, the self switch, the variable -; A again: the second page; Link walking onto the
  touch event: its rupees). The game itself (`tools/TestProbe/play.sh` with `PARGS="--assets <a game data with a
  book>"`, and with no mod at all): Link coming into his house shows the event's text in the game's box, the rupees
  counted up.

## The database (Views/DatabaseWindow.cs, Engine/GameSheets.cs, Controls/PixelCanvas.cs)
**Made over (2026-11-16, its mockup validated; Views/DatabaseWindow.Shell.cs), step by step:** tidied by what exists in
the game, not by the Super Nintendo's formats. A rail of categories at the left - Characters (Link, Enemies, Bosses,
People, Traps), then the categories of the later steps -, and Advanced (Sheets, Colours, Graphics sets, Own looks, Other
sprites: shown in Advanced only); at the top Simple / Advanced (Advanced: the game's numbers in hexadecimal too, and its
technical pages), a search over everything (a sprite's name; in Advanced its number), Cancel, OK. A category of
characters: its cards (each sprite's first picture as the game draws it, made one after the other in the background;
its hit points or "never hurt"; a dot when changed), the one chosen at the right: its pictures playing, its name, what
it is, Paint it, Put the game's back, and its tabs - **Look** (its pictures as the game draws them and their editor,
then its own look and animations) and **Stats** (hit points with a slider, the hits to defeat it by sword - fighter 2,
Master 4, tempered 8, golden 16 -, never hurt, the strength of its touch). The pages below (Graphics, Palettes,
Sprites, Animations, Link, Graphics sets) are the categories' insides; the self test's tab names lead to them.
**Comfort** (phase 7.C, --db7f): the search looks everywhere (Views/DatabaseWindow.Search.cs: the characters as cards,
and "Elsewhere" - a category, an item, a music, a sound, a dungeon, a place, a message by its words around the ones
found, in Advanced a sheet or a palette - each a click from its page); Simple shows plain words (a sprite's "Picture 3",
"Message", a place's "Like Lost Woods" and "Sheet 1", "1 hit" for none, "person"), Advanced the game's numbers
(FramePicture.Technical); a colour slider dragged gives the game one value at a time, the last wanted, and is never put
back meanwhile; a card's preview plays the game's animation (SpritePictures.Timeline: the picture of each of the first
300 frames the game ran it); a sprite whose first picture is empty is drawn from another picture or part of its
behavior, else where its parent lives (a sprite, an overlord's room, a room named: kDrawnWhere), else with an icon (the
game draws it with the scenery: Ganon, Blind, Kholdstare's shell...).
**As in the original game** (Advanced: a sheet, a palette, a graphics set; Engine/OriginalData.cs): put back as the game
data the open one was made from has it (rom.json's base, back to one never edited - else the open one as it is on the
disk; a set from its version tables, else the C's kSpriteTilesets: LoadGfx.kSpriteTilesetsC), one step of Undo.
**A character's numbers in plain words** (Views/DatabaseWindow.Stats.cs): **Stats** - its hit points, the hits each
sword needs (the game's damage table: kEnemyDamageData's row of each weapon class, kEnemyDamages), never hurt; the
strength of its touch as the hearts Link loses by mail (kPlayerDamages); **Weak to**: what each weapon does (x n hit
points a hit, stun, freeze, burn, a fairy, a slime, nothing), each a box of the effects its weapon's class has (its
row, 0-7, in the game data's own kEnemyDamageData: MapProperties.SetWeakness, 16 classes of 4 bits a sprite type; the
four swords one row together; the game reads the table it opens). **Its name** (the database file's `"name"`: the
editor's and the mods' lists, the game shows none). **Its colours** (Look tab): its sprite palette's 15 colours of its
own, each chosen by a click and changed by its #RRGGBB, a picture of it in them (`"colors"`, BGR555, -1 the
palette's: `Game.Graphics.SpritePalettes.SetColors(type, -1, ...)`, everywhere it is). **Drops**: its prize pack (nothing, pack 1-7: the eight
things the game takes in turn, their pictures; half the time, pack 4 each time), changed and kept in the database file
(`"prize"`: Game's `SpriteType.PrizePack`, given to each new sprite by the hooks). **Where**: every area (the story's
moments it is in) and room whose list has it, how many; the cards filtered by world (All, Light World, Dark World,
Rooms) from the same lists (MainWindow.SpritePlaces). **Says** (a person's): what it gives - each item it hands to Link
(Engine/People.cs, read from the game's code: the elder's boots, the smithy's sword, the potion shop's powder and
potions, King Zora's flippers and the catfish's Quake out of the water as sprite 0xC0...; the witch's Cane of Byrna left
out, the game never gets there) to be another (the database file's `"gifts"`: "type:item" to a receipt id, the game's
`IItemFlow.ItemToGive` by the running sprite's type, not for chests: ModItemFlow.PersonGifts, before the mods'
`Player.ItemGiving`) - and what it says, each message of the game's with Edit (the Texts page at it); the Texts page
says who says a message (MainWindow.UsedBy). **Speed** (Stats, a character's): how fast it moves, 25-250 % of the
game's (the database file's `"speed"`: `SpriteType.Speed`, the game's `IEnemyRules.SpriteSpeeds` by type, each move of
Sprite_MoveX / Sprite_MoveY; not its jumps). **Size**: 25-400 % of the game's (`"size"`: `ActorType.Scale`, a variant's
`SpriteVariant.Scale`): its picture from its feet up and its hit box; the walls stop it as the game's. **Its parts** (Stats, a boss of several sprites: Arrghus and its puffs,
Kholdstare and its shell and ice, Vitreous and its eyes, Trinexx's heads): each part's hit points. **Duplicate** (any
enemy, boss, person, trap): a sprite of the game data's own made from it - its type's behavior and pictures, its own
name, hit points, strength, speed, size, drops and colours (its weaknesses its type's) - a card of its own (Remove takes it
away); the Place panel lists it under its kind, the map's sprite its type's in the game's lists with its number on it
in the editor (RmSprite / OwSprite.Variant, kept by moving, copying, Undo), the database file's `"variants"` (number:
base and numbers) and `"placed"` (where: "r:room:x:y" a room's tile, "a:area:x:y" an area's tile, written from the
maps on Save, read back on opening: MainWindow.Variants.cs); in the game, Triforge.Modding.SpriteVariants finds a
variant by where its sprite was put as the game sets it up (`IEnemyRules.SpriteStarts`, before and after its prep) and
gives it its numbers (its slot's speed `SpriteSlotSpeeds`, its slot's colours).

**Drops and Game start** (Views/DatabaseWindow.Things.cs): **Drops** (Things) - the game's seven prize packs, each
eight things the game takes in turn (half the time; pack 4 each time): a click on a place, then on a thing to pick up;
the enemies using each; kept in the database file (`"prizePacks"`: `Game.Items.Functions.PrizePacks`); each pack's
chance (each time, half, a quarter, an eighth, a sixteenth of the time, never: the random number's mask); **Bushes, pots
and rocks**: what each secret code gives (kSpawnSecretItems, the random item's four choices among them) and how often
outdoors (the game's half the time); **The digging game**: its four prizes - all in `"drops"` (chances, secrets,
outdoor, dig; IItemRules.PrizeMasks / SecretItems / SecretOutdoorMask / DigPrizes, the game's when null). **Game start**
(World) - what a new game file begins with: hearts, magic, rupees, bombs, arrows, Link's items and equipment, the
items with levels (the bow to the silver bow and arrows, the boomerangs, mushroom / powder, shovel / flute / the bird
called, the mirror), the four bottles' contents, the story's step (the uncle's sword, Zelda rescued, Agahnim beaten:
with the marks the game has made by then) and where it starts (a starting point: at the story's start
`Game.Story.FirstStart`, no intro; past it the file's starting point) (the database file's `"start"`: `Game.Story.NewFile`
- `SetBottle`, `Progress`, `StartingPoint` -, written into the file as the name screen makes it - the game's
`IStoryRules.NewFileMade`, nothing without it - and into Test here's file).

**Items, Shops, Dungeons, Places** (Views/DatabaseWindow.World.cs): **Items** - the magic each kind of item takes with
the full meter (the rods, the medallions, the powder, Somaria, the lamp, Byrna: `"magicCosts"`, the game's
`IItemRules.MagicCost`, half and quarter magic a half and a quarter; `Game.Items.Functions.MagicCosts`); each weapon's
damage class (the boomerang, the four swords, thrown things, arrows, hookshot, bombs, silver arrows, powder, the rods,
the medallions): what a hit does to each of its eight kinds of enemy, with the enemies of each kind (`"weaponDamages"`,
128 = class * 8 + kind, -1 the game's: the game's `IItemRules.WeaponDamage` over kEnemyDamages,
`Game.Items.Functions.WeaponDamages`); what Link carries at most - hearts, magic, rupees, bombs, arrows (`"limits"`:
`Game.Link.Limits`); the items Link gets, each with its name (the database file's `"itemNames"`: the editor's and the
mods' lists, People.ItemName), what the game says as he gets it (kReceiveItemMsgs, Text: the Texts page at it) and the
picture he holds up - the game's, or a PNG of one's own (`"itemPictures"`, copied beside the game data as
items/XX.png; in the game ModItemFlow.ItemPictures held up in its true colours, as `ItemGivingArgs.PicturePhoto`, a
mod's own picture first). **Shops** - each ware's price in every shop (`"shopPrices"`: `IMenuHost.WarePrice`, 0 the game's, -1 free; a price changed is
drawn under the ware in the HUD's digits, `IMenuHost.DrawWarePrice`; `Game.Shops.Prices`); then each shop (its room and
the area of its overworld door: GameSprites.GameShops from kOverworld_Entrance_*, the shopkeeper's rooms) its own three
places - the ware (or nothing: the others centered) and its price there (`"shops"`: room, area, wares 0 the game's / -1
empty / 7-13, prices 0 the ware's / -1 free; the game's `IMenuHost.ShopItem` as the shopkeeper puts out his items, an
empty place a ware gone, the price by `WarePrice` in that shop). **Dungeons** - each dungeon's name (`"dungeonNames"`:
`Dungeon.Name`, the editor's lists), its reward (`"dungeonPrizes"`: `Dungeon.Prize`), its boss (another of the game's
eleven in its boss room: the old one's sprites and overlords out, the new one's as its own room has them - the Armos
Knights with their coordinator - moved to where the old one stood, the room's sprite graphics those of the new one's
room; written in the rooms' sprite lists and headers), its music (kEntranceData_musicTrack of each of its doors:
kEntranceData_palace = the dungeon * 2), its chests (the big key, the compass, the map, the small keys: which chest
holds which, the count) and its rooms by floor; the window's Undo takes the rooms' sprites and chests (the journal's
`rmall`) and the entrances (`tables`) with the rest. **Places** - each overworld area (a large one once): its name
(`"areaNames"`: MapCatalog.OwnName, the editor's lists), its music at each moment of the story (kOwMusicSets /
kOwMusicSets2, the low half of each byte), its colours and graphics (kOverworldBgPalettes,
kOverworldAuxTileThemeIndexes, a large area's four cells alike, each choice saying the areas sharing it) and the scenery
sheets it loads (a click paints one in the Pixel Studio).

**Music and Sounds** (Views/DatabaseWindow.Sound.cs): each of the game's music tracks and sound effects played from a
file of one's own instead (OGG, MP3, WAV; a track loops from the second given, else the file's loop point, else its
start), the game's own otherwise. The files are copied beside the game data on Save (its database's folder, `music\`
and `sounds\`; `"music"`, `"sounds"` in the database file) and given to the game's audio as it opens the game data
(`Audio.ReplaceMusic` / `ReplaceEffect`, as the mods' `Game.Sound.ReplaceMusic`); Test here too. A file's volume
(0-200 %: the music's `"volume"`, `"soundVolumes"` by effect; `Audio.SetReplacedVolume`). **Listen** plays the one
chosen: the game's own made by a sound chip apart (Engine/SoundPreview, the editor's game stays silent), or the file
at its volume (`Audio.DecodeFile`, as the game decodes it); Stop.

**HUD and Menus & title** (Views/DatabaseWindow.Screens.cs): **HUD** - the game's HUD on its tiles (32 x 5), each
part (magic meter, item box, rupees, bombs, arrows, keys, life) a box to drag (by whole tiles) or hide; the database
file's `"hud"`, laid out by the game as the HUD goes to the screen (`IMenuHost.LayoutHud` in the NMI's copy: the game's
buffer untouched; `Game.Ui.Hud.SetPart`). Each part is drawn as the game draws it (GameEngine.Hud: Hud_Rebuild into
its buffer, the tiles from the video memory's BG3 graphics - LoadGfx.UploadHudGraphics, the game data's sheets as they
are now - in the game's colours; the game's memory put back), with numbers of one's own (hearts, magic, rupees, bombs,
arrows, keys: only the preview); its pictures (the digits, the hearts, the frames: sprite sheets 0x6A and 0x6B) painted
in the Pixel Studio from there. **Menus & title** - the title, the file select, the items' menu, game over and the
end as the game draws them (GameEngine.Screen: the game started again and played to it - the title after its opening,
Start for the file select, Link outside his house for the menu, with no more hearts for game over, the end sequence's
first scene - its picture drawn by the PPU as wide as the game's view, the SNES's 256 x 224 kept; as a foreign game, so
nothing is saved; then the game file again as at the editor's start), Draw it again after a sheet painted; the game's
sheets of 4 colours (the HUD's, the menus', the title's, the file select's: their pictures and the words drawn in them),
each painted in the Pixel Studio; their messages: Texts. With The end: **Credits** - each of the 16 scenes shown or
skipped, its caption (title in small letters, name in big ones) and the whole staff roll (a line each, 394: "~" "^"
other colours, "#" big letters, {XXXX} a tilemap word of its own), read from the game data (StoryCredits.CaptionsOf /
StaffNotation: a credits byte is an index into kEnding_MapData, which each version fills in the order its credits use
its words; a letter is known by its tile and colour) and kept in `"credits"` (skip, captions, staff), applied by
StoryCredits as the game opens the game data (a staff line as the game data has it kept as it is, its position too;
a letter the table lacks added to it).

**Texts and Link** (Views/DatabaseWindow.Texts.cs): **Texts** (Screens) - the game texts' window moved into the
database (its list, search, notation buttons and the game's text box; the editor's "Game texts..." / Ctrl+M and the
properties' "Edit the text..." open the database at that message); a line wider than the game's box (21 tiles,
168 pixels a line: RenderText_Refresh) said in red under the preview; **+ New message**: a message after the game's
(GameTexts.Add; written after the game's messages on Save, the game counts them from its data; the signs, the
telepathic tiles and the events choose it like the others), the last new one taken away by Remove. **Link** - his pictures playing, the tunic shown and
its colours, his .zspr, his moves (each of the game's animations of him as a card: a click paints its pictures in the
Pixel Studio; his sheet's tiles, so the moves sharing them follow; their timing and number are the game's), how fast he
goes (walking, dashing, slowed - lifting, the sword charged, in grass or shallow water -, dashing slowed: kSpeedMod's
settings 0, 16, 12, 22 in pixels a frame, the diagonal as the game's to its straight one; the database file's
`"link"."speeds"`, -1 the version's: Player.OwnSpeeds over the version's table), his sword's beam (from which sword,
whatever his hearts: `"beamFrom"`, `"beamAnyHealth"`, the game's `IItemRules.SwordBeam`,
`Game.Items.Functions.SwordBeamFrom` / `SwordBeamAtAnyHealth`), his whole sheet; the page before is Advanced > Link's
sheet (his gloves' colours there).

**The Pixel Studio** (Views/PixelStudio.cs, Controls/StudioCanvas.cs, Views/DatabaseWindow.Studio.cs): the one place
where the database draws, over the whole window: the picture big in the middle (a checkerboard behind, a grid, the
picture before faint), the tools at the left (pencil B, eraser E, fill G, pick I - the right button picks too -, undo,
redo), at the right its pictures playing, its colours (the game's colours of the part under the mouse: a pixel takes a
colour number; an own look: any colour, typed or clicked), what to show (onion skin, grid, mirrored drawing), its
pictures at the bottom (a click, or the arrows; an own look's: new, copy, delete, the animations following). Done
keeps; Cancel (or Esc) puts back what it changed. A picture brought in or saved as a picture where it was before. It
draws a sprite's pictures as the game draws them (their pixels into the sheets' tiles: a click on one of the Look
tab's pictures, or Paint it), an own look (Paint it in the Pixel Studio), a sheet (its page in Advanced) and Link (his
page: a pose's pictures or his whole sheet). The small editors of the pages before are gone (their code stays for the
self test's strokes).
Self test: `--dbui` (dbui_*.png: every category, the Stats tab, Advanced, a search; the studio on the Octorok's
pictures - drawn into the sheets, mirrored, undone, Cancel - on its own look, a sheet and Link).

RPG Maker's database: **Edit > Database...** (F9), tabs over the game data open; OK keeps the changes (written on Save
and Save as), Cancel puts back everything changed in the window. Planned tabs, in this order (decided with the owner,
2026-11-14): Graphics, Palettes, Sprites (enemies, bosses, people, objects: their frames edited as the sprite alone),
Animations (a sprite's own, any number of frames, free colours), Link, Graphics sets, then Items, Music & sounds,
Screens (the HUD with a preview: each part replaced by a picture and moved on the screen), Texts. Everywhere a sheet or
a frame can be replaced by a picture or edited with the simple pixel editor. What the game keeps in its code (sprites'
numbers, animations with more frames than the game's) will go into a file of the game data beside zelda3_assets.dat,
as the events book; without it the original game is unchanged.
- **Graphics** (done): the sprites' 108 sheets (kSprGfx) and the scenery's (kBgGfx), read and changed through the game's
  own engine (Game.Graphics: the game's decoding; the maps drawn show a change at once). Shown in a game palette's
  colours from a colour chosen (or greys), colour 0 transparent; edited whole, a tile (8 x 8) or a block (16 x 16) at a
  time (a click on the sheet chooses it): Pencil, Fill, Pick (and the right button), Undo / Redo (Ctrl+Z / Y) per sheet,
  grid. **Import picture**: a PNG of the sheet's size, or of the part's, each pixel to the nearest colour shown, a
  transparent one to 0; **Save as picture**: the sheet in the colours shown. Used by: the sprite graphics sets loading it.
  Written the game's way: a sprite sheet of 3 bits a pixel as its 0x600 bytes (Decomp_spr copies a sheet of that size as
  it is), any other in the game's compressed format made of "copy" commands (LoadGfx.Decompress reads it as any other).
  Checked (`--database`): a stroke, a tile filled, undone and done again, a picture saved and one brought into a tile,
  a HUD sheet (2 bits) and a scenery sheet changed, Cancel, then saved and read back: each changed sheet decompresses to
  the editor's bytes, every other sheet the same bytes.
- **Palettes** (done, Views/DatabaseWindow.Palettes.cs): every palette of the game data (Game.Graphics.Palettes:
  kPalette_..., kHudPalData, kOverworldMapPaletteData) under a name for the player (the game's in its tooltip), its
  colours in its rows (15 or 7 a row as the data holds them, else 16); the one chosen changed with red, green, blue in
  the Super Nintendo's 32 steps, or typed #RRGGBB (to the nearest); the colour or the palette put back as the game data
  has it; a sheet previewed in the colours of the chosen colour's row; **Save as picture** (a square of 16 x 16 a colour,
  in its rows) and **Import picture** (the same layout: each square's middle). Given to the game at once; written as the
  Super Nintendo's words, only the colours changed (the others keep their bytes). The Graphics tab shows the sheets in
  them. Checked (`--database`): a colour typed, the palette saved as a picture and brought back with a colour changed,
  Cancel, saved: those two words written, every other byte of every palette the same.
- **Sprites** (done, Views/DatabaseWindow.Sprites.cs, Engine/GameSprites.cs): every sprite type (0x00-0xF2) by kind
  (enemies, bosses, people and animals, things to pick up, things of the world, traps, shots, effects), its name and
  number. **Its pictures as the game shows them**: the sprite set up as the game does where it lives, with Link going
  round it, run by the game's own sprite loop for 2400 frames in a copy of the game's state put back after
  (SpritePictures.Shown, internal), each picture it drew kept once with its sprite_graphics and sprite_D, without its
  shadow. A picture opened is **changed as the sprite alone**: each of its pixels comes from a piece of the game's OAM
  (its tile, palette, mirrors, size: SpriteFrame.Pieces, internal) and the tile from the sheet the block of 64 tiles held
  (block 0 Link's own; 1 the misc sheet, 2-3 sheets 6 and 7, 4-7 the area's four sprite sheets: SpriteFrame.BlockSheets),
  so a pixel drawn goes into that sheet's tile (the Graphics tab's sheets, written as they are), and the picture is drawn
  again from the sheets in the colours it was drawn with (+8 for a block put in the upper half). Pencil, Fill (the same
  colour in the same piece), Pick (and the right button: the piece's colours shown), Undo / Redo; **Import picture** (a
  PNG of the picture's size, each pixel to the nearest colour of the piece under it) and **Save as picture**. Its
  **numbers**: health and touch damage group, with the game's put back; kept in the game data's **database file**
  (`zelda3_database.json` beside zelda3_assets.dat, Triforge.Api Runtime/GameDatabase.cs: only what differs from the
  game), which the program applies as it opens the game data (ModStartup: Game.Sprites[id].Health / ContactDamage) and
  the launcher's New game data copies with the rest; no file, the original game.
  Checked (`--database`): the Octorok's 15 pictures drawn again from the sheets = the game's, pixel for pixel; a pixel
  drawn (into sheet 0x0C), undone, done again; the picture saved, a pixel changed back, brought in; its numbers changed,
  Cancel, saved: zelda3_database.json written; the game started on the saved game data (play.sh, PARGS --assets): its
  log "zelda3_database.json: 2 numbers of 1 sprite types".
  Importing a picture changes only the pixels whose colour changes (a palette may hold the same colour twice, and a tile
  shows in other colours in other pictures); the Graphics tab's import the same.
- **Animations** (done, Views/DatabaseWindow.Animations.cs; Triforge.Api Graphics/DatabaseLook.cs): a sprite, or an
  effect (the 0x43 ancilla types: Link's items' shots, explosions, sparkles...), given **a look of its own in free
  colours**. Made from the game's pictures (each placed where the game draws it, the sprite's place kept: OriginX/Y, each
  one an animation shown for its own picture), so nothing changes until something does; an effect's starts with one empty
  picture shown always. Its **pictures** (any size, the sprite's place in them; New, Copy, Delete, a PNG of pictures side
  by side brought in, all saved as one PNG) drawn with Pencil, Eraser, Fill, Pick (and the right button), any colour
  (#RRGGBB, the colours it uses), Undo / Redo; its **animations** (named; pictures in turn, each its time in 60ths of a
  second; a preview played); **which animation each of the game's pictures is shown as** ("sprite_graphics:sprite_D"),
  and the one for any other picture (or the game's own). "Back to the game's look" takes it away. Kept in the database
  file (`look` of a sprite, `effects`) with its pictures in `zelda3_database/` beside it (sprite_XX.png, effect_XX.png:
  the pictures side by side), which the launcher's New game data copies. The program (GameDatabase.Apply) gives each its
  DatabaseLook (an ILook: the animation of the picture the game draws now, at the game's frame counter, the sprite's place
  where the game's is; the game's own picture, from its OAM pieces, where none is given) and starts the hooks for them.
  Checked (`--database`): the Octorok's own look made, its 15 pictures each as the game draws it; a pixel drawn, undone,
  done again; a picture added to an animation; the pictures saved and brought back; the arrow's own look; saved: the
  database file and sprite_08.png, effect_09.png; the game started on it: "2 numbers, 2 looks", no crash.
- **Link** (done, Views/DatabaseWindow.Link.cs, Engine/LinkModel.cs): his sheet (kLinkGraphics: 896 tiles of 4 bits a
  pixel, shown 128 x 448 as colour numbers 0-15) in the colours of a mail (green, blue, red, the bunny) with or without
  gloves (colour 13 the gloves' when worn), changed a tile, a block (16 x 16) or a big block (32 x 32) at a time; **his
  poses as the game draws them**: Link played in the editor's game before his house's door (awake: the game starts with
  him in bed; past the story's start so that he may use his sword; a sword and a shield), standing and walking each way,
  the sword each way, the spin attack, each picture kept once, the game's state put back after (LinkModel.CapturePoses).
  A pose's pixel goes into his sheet: his own chars (0x00-0x04, 0x10-0x14) are copied each frame from the sheet at the
  DMA sources (NMI_DoUpdates: dma_source_addr_0-5), so each char's sheet tile is known; his sword, shield and items come
  from other graphics (shown, not changed here). Pencil, Fill, Pick, Undo / Redo; a picture brought in (the part, the
  whole sheet, or a pose's picture) or saved. **His colours**: the mail's colour chosen (#RRGGBB, the Palettes tab's
  "Link's mails and gloves"), the **gloves'** (the game keeps them in its code, LoadGfx.kGlovesColor: the database file's
  `link.gloves`, applied by the program); **a .zspr** brought in (his sheet, four mails, gloves) or saved (LinkSprite).
  Written: kLinkGraphics as the game data holds it (0x7000 bytes).
  Checked (`--database`): 13 poses, 103 pictures drawn again from his sheet = the game's, pixel for pixel; a pixel of the
  sheet and one of a pose drawn and undone; the sheet saved as a picture and brought back the same; a .zspr saved and
  brought back the same; saved: kLinkGraphics read back as the editor's.
- **Graphics sets** (done, Views/DatabaseWindow.Sets.cs, Engine/SpriteSetsModel.cs): the game's 144 sprite graphics sets
  (kSpriteTilesets: 0-63 the overworld's, 64-143 the rooms'), each slot's sprite sheet chosen (seen beside it; 0 keeps the
  sheet loaded before), **which places load it** (the light world's areas at each step of the story and the dark world's,
  kOverworldSpriteGfx; the rooms, their header's byte 3 + 0x40). **A sprite here**: what a sprite needs (the slot and sheet
  of each of its pictures' pieces in blocks 4-7), whether the set has it, the sets that have all of it, and "Give this set
  what it needs". Given to the game at once (Game.Graphics.SpriteSets). The table is in the game's code: a changed one is
  written into the game data's version tables (`zelda3_assets.tables`, TablesFile: made for a game data without one,
  language and code "us"), which the game reads beside its data (VersionTables, LoadGfx.OwnTilesets). Which set a place
  loads is chosen in its Properties (Look). Checked (`--database`): 74 sets loaded by a place; the Octorok's needs
  (slot 3 = 0x0C); an unused set given them; saved: the tables file's kSpriteTilesets = the editor's; the game started on
  it (play.sh, PARGS --assets): no crash, Link's House as ever.

## A pro editor's tools (More menu; phase 9, `--tools9`)
- **Check my game for problems** (Views/MainWindow.Check.cs, Views/ToolListWindow.cs): doors and holes to no entrance, entrances to
  no room, ways out to no room or no area, made rooms no way reaches, chests with nothing in them, dungeons with fewer
  small keys (chests, pots, enemies) than locked doors, a big key door or big chest with no big key, rooms with more than
  16 sprites, sprites their room's graphics set has not the pictures of (each type's needs: the sheets its first picture
  takes from the set's four slots) with **Fix** (a set that has them all, one step), Autorun pages nothing stops, the
  game's tables of blocks and torches almost full. Every check is made on the game data the open one was made from too
  (rom.json's base): only what the original has not is said. Each row a click from its map.
- **Find on the maps** (Ctrl+F; Views/MainWindow.FindAll.cs): maps by their names, sprites by theirs (each area at
  each moment of the story, each room), items in chests and under pots, bushes and rocks, a message's words (the
  signs, the telepathic tiles, the people who say it, the events that show it), events by their names, switches and
  variables by theirs (where each is used).
- **What I changed** (Views/MainWindow.Changes.cs): each area's tiles, sprites and secrets, the world's doors, each
  room's pieces, sprites, pots, chests and properties, the game's tables, each message, against the original game data;
  **Put the game's back** for each (a step of the journal: Ctrl+Z takes it back). What the original has not (made
  places, events with commands, common events, new messages) listed, a click away; the database: its own window.
- **Export / Import** (Views/MainWindow.Share.cs): the map open (an area's tiles, upper layer, sprites, secrets; a room's
  pieces, blocks, torches, sprites, pots, chests, properties; a map of the project's own: its `BookMap`, its tileset with
  its PNG in base 64 or its surfaces' recipes) with its events (`.tfmap`), or its events alone (the chosen ones, else all:
  `.tfevents`), JSON. Imported onto the map open (an area of the same size, a room, a map of one's own: `WhyNotHere`), or as
  a new map of the project's (`ImportTo.New`); asked when there is a choice (`AskWhere`). Its events are added with new
  numbers; their doors to maps of one's own follow the map itself and the maps of the same names (`Doors`), the others are
  said. A tile this game data does not have becomes the ground, and is counted. A tileset already there (same picture,
  same types) is used again. One step.
- **Save the map as a picture**: the map as the editor draws it, a PNG.
- **Languages** (GameEngine.Languages / UseLanguage, GameTexts.Language): every language of the game data's dialogue
  (kDialogueMap); the Texts page chooses the one edited (its messages read the first time, the engine's dialogue and
  letters with it); on Save each language is written into its own dialogue, encoded in its own letters.
  (SpritePictures.Shown never plays the Somaria pipes and platform: they look for their track until they find it.)

## Room names (MapCatalog)
A room is named by the entrance that leads to it, else its boss ("Armos knight's lair"), else its big chest ("Big
chest room"), else its chests ("Chest: map"), else (a dungeon's room) what it is about with its place on its floor of
the game's dungeon map: its puzzle from its two tags ("Torch room", "Block puzzle", "Lever room", "Switch room",
"Water room", "Holes room", "Fight for a chest", "Fight room"), else its most numerous enemy ("Stalfos room (west)"),
else its place alone ("North-west room"; a number when two share it). Rooms outside the dungeon maps: also "Stairs from ..." / "Under the hole from
...", else "Room n" (rooms the game does not use: after the named ones, by number). Full names
("Eastern Palace 1F, Big chest room") say where events lead.

## The finish (phase 10, `--finish10`)
- **Plain words** (Views/ChoiceWords.cs): the lists of colours, graphics and shapes say the maps that use each ("Like
  Hyrule Castle 1F, Middle room", "Unused"), two alike told apart (" · 2"); messages by their first words; a room's
  overlords by their names (Events.OverlordName; "What it makes" a list, "Its setting"); the lists' lines wrap
  instead of being cut.
- **The same cards everywhere**: a room's piece has the card of every event (its picture 52 x 52, its name, ✕).
- **The first start's guided tour** (Views/MainWindow.Tour.cs): six bubbles, each beside what it tells of (the map, Go
  to a map, the column's tabs, the database, Test here, Save and More), the rest dimmed; Next / Enter, Skip / Escape;
  seen once (the game's LauncherData/editor-settings.json: TourSeen), More › Guided tour shows it again. **F1**: every
  key, by group, and the tour again.
- **1024 x 768**: under 1240 pixels wide the top bar keeps only its buttons' icons (their tips say them), the hint
  over the map stays beside the layers' panel. Every window closes with Escape and has its default button for Enter.
- **Dead code**: the old map tree (built, never shown) taken away; Go to a map opens the maps.
- **Speed** (measured by `--finish10`): an area opens in ~170 ms, a room ~230 ms, a card ~60 ms; Test here's copy is
  made away from the window.
- The player's guide: `docs/EDITEUR.md` (French, as the players' docs).

## The owner's notes of 2026-12-06 (`--fix11`)

- **Test** (Views/MainWindow.TestPick.cs): the button's menu - on this map, Link where the next click is (a gold
  frame under the mouse, a wall refused, Esc); where the mouse was (F5); from the game's start (Shift+F5:
  `--TF_TESTHERE=start`, a new file as the name screen makes one, Link in his bed). The game shows a loading screen
  till Link is there (src/Triforge/Host/TestCover.cs, EditorTest.Covering; the map's name `--TF_TESTNAME`), its
  frames run at once and silent; the mods' loading screen does not wait for a test.
- **Middle click** (Controls/PixelGrid.MiddleClicked): without moving the view, the pipette (a sprite, a secret, a
  room's piece, a tile); dragged, the view moves.
- **Going where a place leads** (Views/MainWindow.Travel.cs): Ctrl+click or the menu's Go there - entrances, holes,
  whirlpools, ways out, room doors, and a room's way in / door outside to the area of its entrance; Alt+Left back
  (where the view was). Ctrl+arrows and the edge pills reach the area beside too (pills when the strips are hidden).
- **Behaviour** of a placed sprite (Views/MainWindow.Behavior.cs): the game's by default; Stays / Walks about / Comes
  to Link / Follows a route make it an event with commands (one page, its sprite, GameBehavior off), one step to
  undo. A boss away from the rooms that have it is said so (what its room gives it that is not there).
- **Bosses anywhere** (2026-12-06, `--bosses`): a sprite's pictures are taken where the ORIGINAL game data puts it
  (SpritePictures.UseOriginal: the game's SpriteFit, the editor's engine at boot; before, a boss put in Kakariko was
  captured in Kakariko, with Kakariko's sheets and colours), as when Link comes to fight it (its boss not beaten,
  Blind's maiden freed, Ganon's torches lit). In the game, Triforge.Modding.BossesAway gives a boss away from its room
  what its room gives it, before its prep (IEnemyRules.SpriteStarts / IsRemoved): its slot (the first slot with no
  boss, or Kholdstare's 2 and Trinexx's 0-2: Lanmolas read a table by their slot, Vitreous's eyes take 1-13, the Armos
  Knights heal 0-5), the other sprites kept (the boss set-up takes every other sprite away), its room's state (boss not
  beaten, Blind's maiden freed, Ganon's two torches lit; Vitreous's neighbours moved out of slots 1-13 when a slot is
  free; a Kholdstare with no shell out of it). Trinexx is drawn in its room's background: the editor refuses it
  elsewhere (BossOnlyHome). `--bosses` writes each boss put in Link's House's area and in the Sanctuary as a game data
  (bosses/XX_a, XX_r; bosses.txt), played hidden with `--TF_TESTSPRITES=N` (the sprites' slots in testhere.log every
  N frames).
- In the game: a sprite with no pictures of its own spawned near one drawn with its own graphics takes that one's
  (OwnGraphics.Inherit: a boss's parts, its shots); a slot taken over by another type is a new sprite for the mods'
  events (ModHooks: Spawned / Removed).

## Projects and the project's own maps (GD Editor 2, phase 2, `--projects`)

- **New project** (the launcher's Tools > GD Editor, `GameData.CreateProject`, bridge `data.createProject`): a whole
  copy of an original game data and its `zelda3_world.json` (Triforge.Api/Runtime/WorldBook.cs). *Empty game*: one map
  "Field" of the size asked (30 × 30 by default; its tiles left empty, the editor fills them with the ground of the
  Light World's grass at the first opening), Link starting in its middle, no story (no rain). *The real game*: the
  game's maps (phase 4 makes its scenes events). A copy of a project (CreateFrom) keeps its project file, its rooms
  and its decor. The Game data list says "Project · empty game" / "Project · the real game".
- **The map tree** (Views/MainWindow.MapTree.cs, the column at the left, RPG Maker's): the project's folder (its name)
  with its folders and maps (their size), and the game's maps in their folders (an empty project: only the places made).
  A click opens a map, the arrow a folder; the folders of the map open are opened. Right click: New map, New folder,
  Map properties, Rename, Copy, Delete (asked; its events with it; Ctrl+Z brings all back) - a game area: Copy into my
  maps. A map or a folder is dragged into another folder. "+ New map" and the folder button below.
- **New map / Map properties** (one window, RPG Maker's): name, folder, kind (Outside; House and Dungeon open the new
  place window), size in tiles (16 × 15 to 256 × 256, presets), the game area its tiles come from (cards of the most
  used, any area in a list), its music (the area's, or any track), its
  weather (none, rain, snow: WorldBook.AfterFrame plays them when Link comes in). A new size keeps the tiles from the
  top left, the new ones the ground.
- **The places made** (dungeons, houses, caves: BookPlace.Folder, zelda3_rooms.json) are in the project's folders beside
  its maps, their rooms under them: opened, renamed, deleted, dragged as a map is (MainWindow.MapTree.cs, OwnPlaces). Link
  can start in one of their rooms (right click a tile; BookStart.Room; in the game a starting point made for that tile,
  Entrances.Add), and "Transfer Link" lists them ("A tile in one of my dungeons, houses or caves": kind 2, a
  room's number). In an empty project the game's intro (Link put in his bed as he enters a room) never applies.
- **A project's map** (MapKind.Field, Views/MainWindow.Fields.cs): its tiles in the work under `FieldBase + id` (the
  journal's `tiles:K`, painted, undone like an area's), the book's other contents the journal's part `world`; saved in
  zelda3_world.json. Its palette: the objects and tiles of its look, people and enemies (put as events playing the
  game's sprite and behavior: no table of the game's is touched), events with commands. Its events' key is `map:N`
  (the runtime: MapEventRunner.MapNow in the map's world, its origin 0,0; "Transfer Link" to a tile of a project's
  map: kind 3). Right click a tile: **Link starts here** (the gold S, moved by dragging too). **Test here** on it:
  `--TF_TESTHERE=m:N:X:Y:S`.

## The game's story as switches and variables, the story's gates (GD Editor 2, phase 3, `--story`)

- **The game's switches and variables** (Triforge.Api/Runtime/MapEvents/GameState.cs): from 9001 on, a switch or a
  variable is not the events' own but the game file's own bytes - the story's marks (0x3C6: uncle left the house, gave
  the sword, Zelda at the sanctuary, priest dead, Aginah spoke), the side quests (0x3C9), the pendants and crystals
  (9012-9021), the variables Chapter (the story's step), Pendants and Crystals (counted, read only), Follower, Map
  marker. MapEventRunner.Switch / Variable read and write them; the game answers them as its story. Their names are
  fixed (EventBook.SwitchName). The selector (NamePickWindow) shows them as its last group, "The game's story".
- **The story's gates** (EventBook.Gates, in zelda3_events.json): the Master Sword, the castle's barrier, Ganon's
  Tower, Link's form in the Dark World - each the game's, always, never, a switch on, a variable at least, or an item.
  MapEventRunner.Load gives them to the game's story rules (Game.Story.SetRule; GameState.ApplyGates); none: the game's
  own. The castle's barrier is a story rule of its own (StoryRule.CastleBarrier, ModApi 9.4): open, it lets Link through
  as when it is cut. Changed in the database's **Story** page (Database > World > Story, with the game's switches and
  variables listed); shown on their maps by a gold G (the pedestal's plaque, the barrier, the tower's door), its
  panel saying when it opens.

## The game's story scenes as events (GD Editor 2, phase 4, `--scenes`)

- **GameScenes** (Triforge.Api/Runtime/MapEvents/GameScenes.cs): the 24 places where the C writes the story
  (StoryEvent), each with its name, words, character (sprite type), map, and the commands writing what the C writes
  there, in the game's switches and variables (GameState: 9022 Agahnim's mark, 9023 Castle's hole open, the variables
  Starting point and Dungeon; the `prize` command's number 0 is the current dungeon's own).
- **The trigger** `EventTrigger.Scene` (a page's or a common event's `Scene`: a StoryEvent's name). MapEventRunner
  sets `GameStory.SceneHandler` when the book has one: at the C's write site, GameStory.OnEvent asks it; an event whose
  page at work has that scene runs (at once, inside the frame, when none of its commands waits: GameScenes.AtOnce;
  queued otherwise) and the C's write is skipped. No such event: the C writes, as ever.
- **The conversion** (MainWindow.Scenes.cs): a project of kind Game (zelda3_world.json present, `Scenes` false) gets
  the scenes at its first opening - an event on its character's tile (the map hinted first), else a common event - and
  `Scenes = true`, written at once. A game data without a project is never converted.
- **The page**: the trigger "When a scene of the game's story happens", the scene's choice and its words, and
  **Back to the game's** (the commands as the conversion made them). Same in a common event.
- **The people's words and gifts** (lot 2): a scene's page begins with `gamewords` lines (a message its people say:
  GameScenes.Said) and `gamegift` lines (GameScenes.Gifts). They are the game data's own texts and gifts (one source):
  a double click opens the database there (Texts at the message; Sprites at the person, its Says tab). A `gamewords`
  line taken away: the message is skipped (MapEventRunner.SkipsWords, asked first by TextRegistry.Opening). Not offered
  by Insert (CommandKind.SceneOnly). A project converted before them gets them at its opening (WorldBook.ScenesLot 2).

## The commands RPG Maker 2003 had and the editor lacked (GD Editor 2, phase 5, `--commands5`)

shop, inn, itemlevel, equip, follower, camera, memorize, recall, savemenu, title, gameover, endgame (EventCommands; run
in MapEventRunner's Interp). A shop and an inn are made at run time of the commands there are (choices, if rupees,
rupees, item, fade, fullheal: ShopCommands / InnCommands) and run as a call. `recall` runs a transfer made from the
three variables (`memorize`: the map as a number - an area, 2000 + a room, 3000 + a map of the game data's own). The
save menu and the title are the game's own (Messaging.DisplaySelectMenu; module 0x17 as its Save and quit). New
parameter kinds: Follower, Equipment.

## The database's new pages (GD Editor 2, phase 6, `--phase6`)

- **System** (DatabaseWindow.System.cs): the project's name (WorldBook.Name) and its title screen - the game's, a
  simple one (the name on a plain screen; an empty project's by default), or a picture of its own (copied to
  `zelda3_database/system/title.png`). Kept in zelda3_database.json `"system"` (GameDatabase.SystemData, the property
  `Project`); the game draws it in HD over the intro (Triforge.Api's Runtime/ProjectTitle.cs, TitleScreen.Stays: no
  attract mode), Start goes to the file select as always. Its card "System music and sounds" leads to the game's
  tracks and effects of those moments (title, file select, boss, menus...) on the Music and Sounds pages.
- **Common events** in the database (DatabaseWindow.Story.cs ShowCommon): the list, how each runs; Edit opens the
  common events' window over the database (MainWindow.EditCommonEvents(owner)).
- **Own items** (Items page, first rows; DatabaseWindow.World.cs): a name (the item menu's letters), a 16 x 16 icon
  (`zelda3_database/items/own_N.png`), what it does on Y - an arrow, a bomb, the fire rod's or the ice rod's shot, a
  Somaria block, a blast, or a common event - and its magic. `"ownItems"` in the database; the game registers them as
  mod items of a "Project" owner (Runtime/ProjectItems.cs). The command **Give an own item** (`ownitem`, ParamKind.OwnItem;
  the names in EventCommands.OwnItemNames) gives or takes them.
- **New enemy** (New... over Enemies, Bosses, People, Traps): a sprite of the game data's own behaving as the game's one
  chosen (a variant: SpriteVariants), with its own name, numbers, colours and now its own look (VariantData.Look,
  `zelda3_database/own_N.png`; the actor's Look set as the game prepares it). Put on the maps from the Place panel.
- **Tilesets** (DatabaseWindow.Tilesets.cs, MainWindow.Tilesets.cs): a PNG of 16 x 16 tiles in free colours, each
  tile given a type (the game's tile attributes, TileTypes.Offered). WorldBook.Tilesets, the picture in
  `zelda3_tilesets/N.png` (a copy kept at the import, `KeepTileset`, written on Save; taken again: `N-2.png`, `TakeTilesetAgain`, so that Undo
  finds the one before; a picture lost is said by the save, Check my game and the game's log); a project map takes one in its properties (BookMap.Tileset) and any number more ("Several tilesets on a map" below). Its tiles have
  a tab of their own above the palette; painted, they are `BookMap.OwnBase + n` in the work and BookMap.Own in the file (the
  game's tile under them: the map's ground). The game draws them with TileRegistry.SetPicture and their types.
  The painting tools' own tiles are kept as `blend-MAP-SET.tfblend` there (Triforge.Modding.BlendArt): what each tile
  takes from the player's own game and what changes, readable only with that game's data; never a picture.

## Resources and Share my game (GD Editor 2, phase 7, `--phase7`)

- **Resources** (database page, also More › Resources; DatabaseWindow.Resources.cs - RPG Maker's Resource Manager):
  every file of the author's - music and sounds played instead of the game's, items' pictures, own items' icons, the
  title picture, tilesets, looks' pictures, the game's sheets painted over - filtered by kind, each with where it is
  used (the track or sound it plays as, the project maps playing that track or using that tileset, the item, the
  character). Listen / see it, Go to its page, Export a copy, Replace with a file, Put the game's back (Remove for a
  tileset); Export all (a folder by kind); Add (each kind added on its own page, where it gets its use). The game's own
  pictures and sounds are not listed: they come from the player's ROM.
- **Share my game** (More; MainWindow.ShareGame.cs): the game as saved (Save asked first) into a `.tfgame`
  (Triforge.RomData's SharedGame): `game.json` (name, kind, the ROM's SHA-1 and version), `data.patch` (each asset
  changed from the data of the ROM at the start of the game data's chain - rom.json's `base` followed until a ROM's -
  as copies from it and the author's own bytes, with the hashes before and after), `tables.patch` when the tables
  changed, `files/` (OwnedNames but the data, tables and rom.json). Nothing of the game's data is in it. The player's
  launcher rebuilds it (docs/dev/launcher.md, Add a shared game).

## The RPG Maker 2003 layout (plan 3, `--rm`)

docs/dev/editor-plan3.md. The window (MainWindow.Shell.cs): a menu bar (every command, the former More menu among
them), a tool bar (the three layers, zoom 1-4x, the tools, Database, Resources, Test play), the left column (the
chipset over the map tree), the map, a status bar; the former right column's Edit and Map panels live in the
Inspector, a tool window (Enter / F4 / M). `EditLayer` Lower / Upper / Events (F5 / F6 / F7, `SetLayer`, kept from map
to map by `ApplyLayer`): the tile layers paint and their right button takes the tiles under it (PixelGrid.RightPicks),
Select chooses tiles or a room's pieces, never events; the event layer chooses only events, shows the grid, its
palette is the things to put and its right button the RPG Maker menu (new event, quick event, the clipboard, Link's
start, test play from here, go to). A room: lower = its layer 1 (or 2), upper = its layer 3, events = its sprites.
The chipset (Engine/Chipset.cs): the look's objects packed whole by kind, 8 wide, then the tile sections.
- **The upper layer** of an area or a project map (MainWindow.Upper.cs): tiles drawn over Link, `_upper[key]` (-1
  none), the journal's `upper:K`, kept in zelda3_world.json (BookMap.Upper, WorldBook.AreaUppers; BookUpper's coding:
  32-bit words of tile + 1, base 64) with `UpperSolid` (tiles that stop Link; the others are passed under, RPG
  Maker's star). The game: WorldBook.Apply puts each tile as a TileRegistry picture on TileLayer.Top (BG1 high, over
  Link) with the look's colours (GraphicsRegistry.TilePixels, colour 0 see-through), Solid where asked. A game data
  with no upper layer is not touched (the book stays empty).
- `--rm`: every gesture checked (rm_*.png): the window, the chipset's objects, painting and its undo, the right
  button's block, Select's tiles only, the upper layer (painted, erased, undone, its passage, kept in the book), the
  event layer (its palette, its menu, a drag, a sprite put), a room's three layers (a piece put on its layer 3, undone),
  Shift map, the map tree's menu, the zoom keys.
- **Every layer, every piece, in the editor then in the real game** (`--layers`, `--layersgame`, `--layersgamecheck`,
  then `bash tools/editor-play/layers-play.sh FOLDER [JOBS]`, which plays each screen hidden and silent and compares
  the game's picture with the editor's, cell by cell - tools/editor-play/layers_check.py):
  - `--layers` (a project): maps of each look (2C, 6C, 03, 30, 00) and of a person's own tileset, every chipset
    heading and object stamped whole in the lower then the upper layer (the other layer untouched), mixes (the same
    objects in both layers, offset, one upper tile erased), the upper layer's passage walked in the game (a wall stops
    Link, a band he walks under), every sprite of the palette put as an event (bosses alone, the others four to a map)
    and each one checked out in the game and seen (hearts, rupees, bombs, arrows, magic and fairies outdoors: hidden
    in their tree, the game's Prep_Absorbable - the editor says so when one is put outdoors).
  - `--layersgame` (the game's own world): two areas (light and dark) with every heading and object in the lower then
    the upper layer, a soldier; rooms of Hyrule Castle (a style's every piece in its layer 1, 2 and 3) and of the Palace
    of Darkness (its entrance room, and a room without its own entrance: entered as from its dungeon's door - its tiles'
    set, RoomArrival.EntranceLike - and from the dark world: its pots skulls), each read back by `--layersgamecheck`.
  - What it found and the fixes: the upper layer not drawn where the game shows no BG1 (Ppu: ColorTileOnlyPixel);
    a look other than the game area's colours (Overworld.LookScreen: palettes, backdrop, graphics, animated tiles of
    the look); a room's pieces the game cannot load (its stairs, ladders and switches counted in an order a new piece
    breaks: GameEngine.RoomTablesFull loads the room and the piece is refused); the editor's rooms drawn from the
    Desert Palace's entrance and in the last world drawn (now: the room's entrance or its dungeon's, its world).
  - Known and right: the look 00's fog and the look 03's mountain background (the game area's overlay, which the
    editor does not show over a map), animated tiles (matched at any of five frames), Link put in deep water the test
    drew (the game sinks him and takes him back).
  - The sprites as events (every one of the palette, four to a map): the game froze on a pipe or a Somaria platform put
    with no rail below (SomariaPlatform_LocatePath looked for ever: now it gives up after a room's size and the sprite
    goes; the editor refuses them outside a room, MainWindow.RailOnly), and a sprite whose code reads past its tables
    where the game never puts it (the storyteller outside its rooms) stopped every frame - the picture frozen; now
    Sprite_ExecuteSingleBody takes that sprite away and logs it once ("taken away"), the frame goes on. The three the
    game never runs (6B, 2D, B8: assert(0) in the C) are refused (MainWindow.Unused). Not drawn and right: the ones
    the game draws nothing of at first where they live (mods.log "the game drew nothing"), and layers_check.py's
    UNSEEN / GONE lists, each with its reason. layers-play.sh keeps each run's game errors (errors.txt): a frozen game
    fails the screen. The storyteller is refused outside its rooms (MainWindow.RoomRefuses); a Swamola is put in
    slots 0-5 (its segments' tables hold six: ActorQuery.SpawnGameSprite); Ganon invincible (D7, never put by the
    game) takes its pictures where Ganon lives (SpritePictures.s_kin); a sprite with no pictures borrows a maker's
    graphics only within 64 pixels (OwnGraphics.Inherit: the fighter shield drew a face with the fake sword's).
    A sprite counts as seen in any of the five pictures (one appears a few frames after its map).

## The panels around the map (Views/Docking)

Where each panel is, is data; the window only draws it. One way, in this order:

- **DockLayout.cs**: the arrangement. Three sides (left, right, bottom), each with groups; a group is one place, its panels are tabs.
  Move, Close, Open, Step, SwapSides; `Repair` makes any arrangement whole again (a panel twice, one that is missing, one unknown).
- **DockPanels.cs**: the panels (id, name, usual size, least size) and the ready layouts. A new panel is one line here, and its body in
  `MainWindow.BuildDocks`. An older layout file gets it at its usual place.
- **DockPlan.cs**: the arithmetic for one window size: the frames, the edges, the strips, the places a dragged panel can go. Where there is
  too little room, sides get narrower and panels become tabs of one another, without a change to the layout.
- **DockStore.cs**: the layouts by name, in `gd-layouts.json` beside the editor's other settings. A file that cannot be read is kept as
  `gd-layouts.json.unreadable`. Without the file, the choices of an older version are taken over from `gd-workspace.txt`, which is still written.
- **DockHost.cs**, **DockFrame.cs**: the drawing, the mouse, the sliding out. **MainWindow.Docks.cs**: what is in each panel, when it is there
  (Tiles in the tab Tiles, the list of events in Events, the tools in Terrain, Buildings and Generate), the Layout menu, the windows of their own.

Names the self tests and tools find them by: `DockMenu_`, `DockWindow_`, `DockPin_`, `DockClose_`, `DockTab_`, `DockStrip_` and the panel's id;
`DockEdgeLeft`, `DockEdgeRight`, `DockEdgeBottom`; `WorkspacePanelPicker` (the Layout button). Self test: `--docks` (the rules, the file, then
the window: drags, menus, all ready layouts, 1280 x 720, 125 to 200 %).

## The names in the editor

What the user reads and what the code calls it are two things: the names shown were made plain in 2027-01 (Stamp is **Tiles**, Paint **Terrain**, Build
**Buildings**, Place events **Events**, Native+ **Vanilla+**, Expanded **All tiles**, Terrain brush **Auto-edge brush**, Blend surfaces **Blend brush**, Scratch
canvas **Scratchpad**, Campaign **Story**); the classes, the controls' `Name`, the keys of the brushes and of `gd-workspace.txt`, `gd-layouts.json` and
`editor-settings.json` kept theirs, so that older settings and projects go on working. One thing has one name everywhere: tab, tooltip, menu, guide, wiki, MCP.

**Find a tool** (Views/MainWindow.FindTool.cs, Ctrl+K) lists the tabs, the tools, the options, the things to place, every menu line, the database's pages, the
guide's lessons and the maps. The menus are read as they are, so that a new menu line is found without more work. A new tab or brush, and the words other
programs or older versions have for a thing, go into `OtherWords` there. A word with a typing mistake is looked for only when nothing fits it as typed.
`--findtool`: what each usual word leads to, and that the line does it.

## Several tilesets on a map

- A project's map: `BookMap.Tileset` (the first, as ever) and `BookMap.MoreTilesets` (a list of numbers, absent when there is none). A tileset taken as a further
  one gets `BookTileset.First`, its place behind the others in the project's count of own tiles: a tile of it is `OwnBase + First + n` on every map, so a tile
  copied from map to map stays the same one. `WorldBook.TilesetsOf(map)` gives a map's tilesets with the number of their first tile; the editor (`OwnTiles`), the
  game (`WorldBook.Apply`), `.tfgame` and `.tfmap` (`MapFile.MoreTilesets`, Views/MainWindow.Share.cs) all go through it.
- The tabs (Views/MainWindow.TilesetTabs.cs): the map's look, the areas added (`BookMap.MoreAreas`; on a game's area `WorldBook.AreaPalettes`), the own tilesets,
  the ground made by the brushes, **Recent**. The areas are only tabs: what is drawn keeps its area by itself ("Tiles that keep another area's look" below).
- `--moretilesets`: two own tilesets and an area on one map, drawn, undone, saved and opened, shared, copied, a tileset taken off and added again.
  New fields are left out of the file when they are empty: a project without them is written as before.

**Pick a tile, Replace all, Mirror** (Views/MainWindow.TileTools.cs): `Alike` finds the equal tiles (the same number and the same area's look), for Shift + Fill and
for the right click's Replace all. `MirrorStamp` needs a mirrored tile to exist: a game's tile has the mirror bits of its four 8 x 8 parts, which
`OverworldTiles.Find` looks up; a PNG's tile is mirrored when its picture has the mirrored tile. There is no turning by 90 degrees: the console cannot. `--tiletools`.

## The workspace and the map tools of pull request #176

- **The panels around the map** ("The panels" below); MainWindow.WorkspacePanels.cs (Hide panels, Side panel / Bar below in Terrain and Generate), MainWindow.StampWorkshop.cs (the tile
  library under the map: the one palette moved there, never a second one; at most 55 % of the room left by the bars, 160 points kept for the map),
  MainWindow.ContextRibbon.cs (the brush's settings in a bar), MainWindow.AuthoringStyle.cs (Allowed: Vanilla / Vanilla+ / All tiles, kept in the project:
  `VanillaTilesOnly`; what is on the maps is not changed).
- **Placing**: MainWindow.QuickPlacement.cs (the window of pictures, Place here; once, unless `_repeatPlacement`).
- **Brushes**: MainWindow.StampScratch.cs (the scratchpad, its own undo), MainWindow.TileLibrary.cs (every place's tiles), MainWindow.ContextBrush.cs (one
  brush with its source's look, for the neighbors and the World Overview), MainWindow.ConstructionKit.cs (pieces that stretch: ordinary tiles, their
  owner and the ground under them kept by the editor), MainWindow.NativePrefabs.cs, RegionalPieces.cs, CastleWall.cs, SmartRegions.cs (the pieces of Buildings),
  MainWindow.NativeSeams.cs (Vanilla's corners), MainWindow.ClearBrush.cs (Clear obstructions), MainWindow.BrushFeedback.cs (the preview and the
  squares in the way).
- **Clipboard**: MainWindow.Clipboard.cs and MainWindow.PortableTiles.cs; the format and its limits: src/Triforge.Editor/Clipboard.md. Numbers only, no picture.
- **Going around**: MainWindow.InteriorNavigation.cs (Enter, Exit to), MainWindow.OverviewTiles.cs (tiles drawn on the World Overview, one undo step for all the maps).
- **Dungeons**: Engine/DungeonSilhouette.cs (the rooms' shapes), Engine/DungeonEncounters.cs (the rooms' themes, enemies and traps).
- **In the game** (Triforge.Api): Runtime/MapEvents/EventTileStamp.cs and MainWindow.StampEventObject.cs (the command Change map area with object, `stamp`),
  Runtime/MapEvents/AttackPixelArt.cs (the attacks' pictures, drawn by the code), Graphics/EnemyWalkPresentation.cs (the steps of an enemy an event leads).

## The example project (GD Editor 2, phase 8, `--example8`)

"The Lost Gem", made from the empty project by the editor's own tools in SelfTest.Example8.cs (a tileset drawn there,
the field grown to 40 x 30 and painted with the rectangle tool, the area's trees from the palette, a cave map, an elder
of three pages, a sign, the ways between the maps, a purple chest giving an own item whose use calls a common event,
named switches, Link's start). Its project files (`example_out` of the test's folder: world, events, database, the
item's icon, the tileset) are kept in src/Triforge.Launcher/Example, embedded in the launcher: New project › An
example (`GameData.CreateExample`: an empty project given those files and the name typed). To change the example:
change the test, run it, copy `example_out` there. Played whole in the hidden game: the cave, the chest, the gem on Y
(the common event), back to the elder (50 rupees, the gem taken back, his third page).
The purple chest (the quick chest's look) is now drawn on any map: its pictures are taken with the smiths' quest at
its step in the copy of the game's state (SpritePictures.Waiting), the game's set-up having taken it away before.

## Self test (off screen)
`TriforgeEditor --selftest <folder> [--assets <dat>] [--maps a:2c,r:104]`: the windows made with Avalonia's headless
platform (nothing shown), maps opened, pictures saved (`win_*.png` the window, `map_*.png` the
map alone) and `selftest.txt` (the tree's folders, each map's time and whether the game drew it; every area read as
the game reads it; the areas asked compared with the game's own memory once Link is there). `--paint`: the painting
test on a copy of the data (see Painting). `--events`: the event layer of a few maps (their events in the log,
pictures), a double click on Link's House's door (its room opens), every room's name (room_names.txt). `--editevents`,
`--props`, `--rooms`, `--eventwin`, `--texts`, `--walk`, `--scripts`, `--database`: the changing of the events, the properties, the
rooms' objects, the event windows, the texts, the overworld walked, the events with commands, the database (each above); `--dumptexts`: every message to texts.txt. `--ui`: the window's look and the one palette (ui_*.png and the log:
the three tabs on Link's House's area, the palette searched, a sprite, a secret and an entrance put and tiles painted,
the arrow on the sprite, undone in order; a room's chest and soldier put, the arrow on the soldier and on a wall; the
story's beginning, zoom 1 with the grid and no events, a room in Place and in Map). `--journal`: the one journal (above). `--mouse`: the mouse and the keys as a person uses them (67 gestures in an area and a room, each checked; mouse_*.png). `--secrets`: what hides on a map of the project's and in a room's pots (39 checks, secrets_*.png; the project left in roms/TEST, to be played). `--eventbugs`: the events' bugs of phase 6.A done again (editor and game, 21 checks). `--rooms3`: the rooms' layers (the panel, faded layers, eye, lock, collisions, upper/lower; 23 checks, rooms3_*.png). `--rooms3d`: the dungeon whole (rooms beside, cleared, back to the original, the floor plan, places made: a dungeon, its rooms, doors beside, floors, ways, saved and read back; 55 checks, rooms3d_*.png). `--ow4`: phase 4, the whole overworld (4.A: a large area made four and large again - its events with commands and the transfers onto it follow their tile, its ways out keep Link's place and the game's own fine offsets, their loading place counted from their new screen, one step; 4.B: the areas beside, faded strips drawn by the game - a click goes there, the pencil paints on them, one step, N hides them; 4.C: after an area's event - the game's own tiles (Overworld_LoadEventOverlay) shown and marked, painted or erased into the database's world.eventOverlays, read by the game; 4.D: the world's ways - the game's 15 gravestones (their map places as the game has them), one dragged, its kind changed, one put on Kakariko with its stone's tiles (world.graves), the flute's first place dragged with its mark on the flute map (kBirdTravel_*, world.fluteIcons), a whirlpool's end marked and led elsewhere, a whirlpool put (its sprite, a kWhirlpoolAreas row and a bird row), the mirror's view on the Village of Outcasts (the game's own TileCheckForMirrorBonk on the Light World's tiles) and a place marked (world.mirrorBlocks), each one step to undo; 4.E: the tiles - the game's 3752 read, the view "Tile types" (C) on Kakariko, a square made deep water (every tile with it, the game's engine reads it), undone, a tile made of four squares (after the game's, the palette's "Made here", the same squares give the same tile), painted, written and read back, the new tile window, Lake Hylia's water animated with the game's 2nd and 3rd frames; 4.G: an entrance and its door - every entrance of the game judged as the game takes it (Overworld_UseEntrance: a doorway's bottom squares, else its secret or its area's event opens it), the doors of an area's graphics (the game's own, 2 x 2), an entrance put on the grass draws its door ("Draw a door with each new entrance", in the same step: the assistant's Cancel takes both back), a doorway painted over marked "!" and said in Edit ("Never"), a door drawn from the card, one step; 4.H: the world map (X), More › World map (X)... - each world's map as the game draws it (opened by the game in the editor's engine: its mode 7 picture, the marks' icons from its sprites), the marks of each of the 9 steps of the story where the game puts them (the X, the pendants, the sword, the crystals, the towers), dragged, their icon changed, taken away, put back; the places' names drawn by Effects: Place names dragged, renamed, added, deleted; "The game's map back"; OK makes one step (world.mapMarks, world.mapNames in the database, read by the game: Messaging.MapMarks, MapPlaceNames.Own); 4.F: a person's own decor objects - tiles chosen kept with a name ("Keep as my object..." in Edit), a found object kept (right click), renamed, put first, deleted (right click on one of My objects), each one step, kept beside the game data (zelda3_objects.json, the editor's only), shown only with the graphics they were made with; 74 checks, ow4_*.png). `--ow4play`: phase 4's "done when" - West Woods emptied and made again with the editor's gestures (grass, a house and a cave copied from the game, their entrances led to a new house and a new cave, a pond and its whirlpool led to Lake Hylia, the flute's first place, a pile of rocks hiding stairs into another new cave, the new file's flute, gloves, boots and flippers), saved; ow4play_testhere.txt holds where Link starts each one and the buttons that play it (testhere.log names the rooms and areas reached; 11 checks). `--testhere8`: phase 8, Test here the pro way (Test with... kept and given to the game, a wall refused, the copy in the background, a profile's mods, the test followed: there, failed, closed before, stalled; 13 checks). `--events6`: phase 6.B-C, the events at RPG Maker 2003's level, made in the editor's windows and played in the engine (movement: a move route for Link or an event made by its step buttons - Link's impossible steps greyed -, a page that follows its own route, under / like / over Link, through, stepping, fixed facing; in the game an event walking, jumping and turning, Link walking his route the game's way, blocked steps skipped, Wait for all movement, a route over and over, an event under Link and one in his way; the game's world: Change a tile, a chest of a room, a crystal, a dungeon's big key, a branch on a crystal made in the windows; in the game a tile of an area changed and still changed when Link comes back, a room's tile (a wall put on the floor), the room's shutter doors closed and opened with the game's animation, a chest, a boss, the story's step, a big key, a crystal given, counted and taken back, each tested by its branch; enemies: one shown and the event waiting until it is beaten, two more, the branch on enemies left, Wait until the enemies are beaten; a variable compared with another, Link's equipment and counts, an event's facing, the timer counted down and tested, Wait for a button, Input a number made with the buttons, a button held; Tint, Shake (the game's tremor), snow, a balloon over Link, an event drawn as another sprite, Link's look from a .zspr brought in (saved into zelda3_database/looks), all undone out of play; Show a picture (a PNG brought in, seen in the window), moved and faded, erased; Transfer into a room's tile facing left with a fade, room to room, out to an area's tile; Play a sound file (a WAV brought in), Music volume, the music at half and full, memorized and resumed; Call event (another's page 2, then the page at work), the four quick events (person, sign, chest, door) and the quick chest opened by Link; Show text's window ([Var 7] put in by its button, the preview of the game's box laid out on 2 pages) and [Var 130] filled in the game; the one window to put a command in (the last ones put in first, a search, the settings beside; events6_picker.png, events6_text.png); the list of commands (two lines duplicated, Ctrl+Z / Ctrl+Y, a line into a block and out with Alt+Up / Down, dragged, a block cut whole and pasted, an Else alone kept); Find... (the sprites searched by a word, with their pictures), Listen (a sound and two songs made by a sound chip apart, silent in the tests: listen_*.wav); Show a sprite's place chosen on the map; a whole event copied and pasted in another map; Switches... / Variables... with where each is used (events6_switches.png); the sprites counted under the map, past 16 said (events6_sprites.png); a small quest played through (a person asks, steps aside, gives the lamp; an enemy waited for; a scene faded with a text; a door into Link's house), the game file saved as the game saves it, everything forgotten, loaded again: all kept, the person on his second page; a new event a person; OK warning once (a jump to no label, a deleted common event, an Autorun nothing stops); a page with commands deleted, the event deleted and the window closed with a change: each asked first; saved with an event that snows, tints, shows a heart, changes Link's look, slides a picture, starts the timer and asks a number, events6_testhere.txt to see it in the real game; 96 checks). `--mockow`: the real pictures for phase 4's mockup (mockow/). `--links5`: phase 5's "done when" (a new house linked to Kakariko there and back with the assistant, undo/redo as one step, Cancel, a hole, a game start, the links view; 22 checks; links5_testhere.txt). `--mockdoors`: the real pictures for phase 5's mockup (mockdoors/). `--dungeon3d`: phase 3's "done when" - a dungeon of 2 floors and 6 rooms made from nothing with the editor's gestures (doors, stairs, a pit, a chest with a small key, a key door and its face beyond, the boss, the boss room), saved; dungeon3d_testhere.txt holds the game's arguments and the buttons that play it from the entrance to the boss (testhere.log names each room entered, its floor and the keys; 11 checks). `--rooms3c`: the shape and the templates (the parts as the game's camera reads them, the 8 pictures, the parts over the map, templates put, chests kept, undo; every template in 5 styles; 21 checks, rooms3c_*.png). `--rooms3b`: pieces without numbers (names, search, styles, real sizes, handles, slider, the Door brush, door types, a sprite's floor and key, a chest's and a pot's content; 32 checks, rooms3b_*.png). `--mockrooms`: the real pictures for a mockup of the rooms' editor (mock/: floors, layers, attributes, every piece of the game in the look that uses it most). `--safety`: nothing lost (saves, backups, recovery, a save cut off, an unreadable events file, Save as). `--tools9`: phase 9 (Check my game silent on the game as it is, a door to nowhere, a chest without content, sprites without their pictures and their Fix; Find on the maps; What I changed with each put back and Ctrl+Z; a room and an area exported and imported elsewhere, a size refused; the map as a PNG; a second language read and written alone). `--finish10`: phase 10 (the window at 1024 x 768, the tour's six bubbles
inside it, seen, F1, plain words in a room's Map tab, a map, a card and a test timed, a room's piece's card, the
dungeons' rooms named by what they are about: finish10_room_names.txt; 10 checks). `--dumpsprites`: each sprite's first picture as the game draws it (spr/<kind>_<id>.png, spr/names.txt: kind, name, health).
Several in one run: `--paint` saves as a new game data at its end, so the tests after it save into that one.

`--corrections`: C on a project's own maps, the database closed with changes, a test that ends on an error, a new map
without a name, doors to a map taken away, small keys outside a dungeon (counted in the game's own code).

The map tools' tests (pull request #176). Alone: `--clipboard` (two windows, the clipboard's text, what is refused, undo), `--creator-feedback`
(tiles copied with their look, Vanilla / All tiles, the tile library, the neighbors' edges), `--map-ux` (right click, right drag, a thing placed once,
Keep placing, the library under the map), `--stamp-scratch`, `--stamp-event-object` (an object made, its event command), `--full-neighbors`, `--overview-direct`
(tiles drawn on the World Overview across maps), `--interior-navigation` (Enter, Exit to, back), `--enemyplans`, `--attackplanner` (the attack planner by mouse and keys, "Try it in the game", every boss with a plan, two players), `--attackparity` (each kind of attack in the picture and in the game: when, where, how much), `--plannershots` (its pictures in two sizes), `--enemycombatlibrary`, `--enemywalking`
(an enemy led by an event walks with its own pictures), `--ownworlds` (attack phases and the branch that ask for an enemy's health, old plans as
they were, a mod's creature put on an own map and in an own room, in the game's own code), `--pagescroll` (a database page made again by a click keeps its place; another page starts at its top).
With `--brushfield`: `--construction-kit`, `--video-feedback` (buildings' previews and footprints), `--native-smart` (Vanilla's landscape and banks),
`--mountain-sculpt` (levels raised and lowered, cliffs open or closed at the edge), `--structures` (with `--native-prefabs`, `--smart-regions` or `--wall-kit`: that
part), `--continents` (with `--shared-elevation`: hills that go on from a map to the next), `--caves`, `--chambers`, `--keys`, `--drawdungeon` (with `--connections
--dungeon-overview`: the Dungeon Overview).

## Steps
1. Done: the start (game data), the map tree of every map, each map drawn by the game, the tiles at the left,
   zoom and grid.
   The launcher's Tools page, the game data made from another, the editor opened only by the launcher: done.
2. Done: painting the overworld's areas (above).
3. Done: the event layer (entrances, holes, ways out, sprites, secrets, chests' and pots' contents: shown and
   changed), the maps' properties (music, graphics, colours, rooms' headers) and the Rooms tool (rooms' objects,
   doors, blocks, torches).
4. Done: RPG Maker's event window (right button: every setting of each event, new events), the game's texts, the maps'
   whole properties in the same window (an area's size: 1 or 2 x 2 screens).
5. Done: RPG Maker's events with commands (pages, conditions, starts, commands, switches, variables, common events),
   run by the game.

The overhaul (2026-11-16, I Wanna Maker's way):
1. Done: the window (top bar with the map open and the story's moment, the map whole, the column with Place / Edit /
   Map, the tools at its bottom, the zoom over the map), the Evening look everywhere.
2. Done: the one palette (everything as pictures in families, search, recently used), no modes (the arrow chooses,
   the pencil puts), undo in the order things were done.
3. Done: Edit in place (settings in plain words, an event's pages and commands shown and changed there), icons on
   the map, the dotted line from a door to a picture of where it leads.
4. Done: Go to a map (the world maps clickable, the dungeons by floor, houses, rooms, search).
5. Done: the Map tab's settings in place (Views/MainWindow.MapTab.cs): an area's size (click the squares: one screen
   or 2 x 2), graphics, colours, what its signs say, its music at each moment of the story; a room's colours,
   graphics, sprites' graphics, effect, the music of each entrance into it, the other rooms of its floor (a click
   opens one); kept at once, the map drawn again (the engine given the tables in one go). Every property: the window.
6. Done: **Test here** (F5, the green button; Views/MainWindow.TestHere.cs): the game data with every change, saved or
   not, written as a copy (the game's `LauncherData\editor-test\data`, what lies beside the game data with it); the
   game started with it on a profile of its own (`LauncherData\editor-test\profile`, its saves made new each time: the
   player's profiles, saves and the game data open never touched), no mods, at the story's moment of the top bar, Link
   taken to the tile under the mouse (else the place chosen, else the map's middle). The game's side:
   `--TF_TESTHERE=a:AA:X:Y:S` / `r:RRR:X:Y:S` (src/Triforge.Api/Runtime/EditorTest.cs): a new file made in the first
   place before the file select reads it (the story's progress, the intro seen, a sword, a shield, three hearts), A
   pressed until it plays, then an exit to the area's tile, or the entrance into the room nearest the tile (Link put on
   the tile when the view shows it); `testhere.log` in the profile. A test still running is closed for the next one.
   Phase 8 (the pro way): **Test with...** (the small button beside it; Views/MainWindow.TestKit.cs, Engine/TestKit.cs,
   kept in `LauncherData\editor-test\kit.json`): as a new game of the game data, or Link's hearts, sword, shield, mail,
   gloves, boots, flippers, moon pearl, magic, rupees, bombs, arrows, Y items, each dungeon's small keys, every big
   key, map and compass - `--TF_TESTKIT` written by the game into the new file (`EditorTest.Kit`) - and maybe the mods
   of one of the launcher's profiles (copied into the test's profile). Link on any tile of a room (`RoomArrival.Enter`,
   as an event's Transfer: the view on him), a wall refused before anything; the special areas the game's own way (the
   Master Sword's glade and Zora's Domain - the flippers given, its way is swimming - from the screen beside by the
   game's special switch, the Triforce's room by its ending). The copy made in the background; the editor follows the
   test (`testhere: ready` / `testhere: failed: why` in the log, the game's errors): Link there said, else "The test
   failed: ..." in a window (failed, closed before - its last step and its error -, nothing after 90 s). The test
   closes with the editor. `--testhere8` (13 checks, testhere8_kit.png; testhere8_testhere.txt: the real game's runs,
   seen hidden: the sanctuary's far tile with the kit, the glade, Zora's Domain, the Triforce's room).
   **Replaced on 2026-12-09 (the owner's note): one Test play only** (F9, the green button, Game > Test play, the map's
   right click): a normal new game from the start (`--TF_TESTHERE=start`, no kit, no mods), Link on the project's
   start tile (the gold S, `WorldBook.Start` -> `ModHost.Story.OutdoorStart`). `StartProblem()` refuses it, in a window,
   when an empty project has no start, or it is on a map gone or off its map; a project of the real game with no start
   of its own starts where the game does. Test with..., the click where Link appears, Shift+F9, the tree's "Test play on
   this map" and `--testhere8` are gone; `TestHere(tile)` stays for the self tests and tools/editor-play only.
   **Try it in the game**, of an enemy's attacks (Views/MainWindow.TryEnemy.cs, src/Triforge.Api/Runtime/EnemyTrial.cs): `--TF_TESTHERE` with a fixed
   place, a boss's own room for a boss, and `--TF_TESTENEMY=type:variant:health`. The attacks are written into the test's copy only.
   `--projects` checks each refusal and the arguments (45 OK), `--fix11` the real game's project (15 OK); the real game
   run hidden with them: `testhere: ready: at the game's start (map 1, Link on tile 5,6)`.

### The blend brush (Azakaela Redfire; "Blend surfaces" until 1.15)

On a map of the project's (ground layer), beside the auto-edge brush: a list above the palette offers the six surfaces of the
author's own tools (dirty grass, dry dirt, rocky ground, gravel, sand, mud) and Restore local ground. Adjacent surfaces share a
quadratic, dithered seam (`RegionMaterial.RegionEdge`). "Sampled ground and surface": a static tile of the palette (its picture,
not what Link meets), or a two-tile right-drag, ground then surface, with a shaded edge (`SurfaceRecipe`, algorithm 1). Only the
look's walkable ground is painted (`SurfaceGround`); events, the start tile, cells under the upper layer and the rest of the scenery
are left alone. One stroke is one undo.

- **No picture is stored.** The map's tileset holds recipes (`BookTileset.Surfaces`: source tile numbers, surface codes, neighbour
  masks, places); the editor (`OwnOf`) and the game (`WorldBook.Apply`) both draw them from the player's own data. They go with
  Share my game (.tfgame). A .tfmap does not hold a map of the project's.
- **A tileset of recipes belongs to one map**: the copy of a map takes a copy of it (`OwnSurfaces`), a map deleted or given another
  tileset takes it away (`DropLostSurfaces`), Map properties do not offer another map's. The map's look changed: the recipes' too.
- **A stroke keeps what the map shows** (`ForgetUnusedSurfaces`): a tile goes through several recipes while the mouse grows the
  surface. The recipes from before keep their numbers; past half of `SurfaceRecipe.MaxTiles` they are all numbered again.
- **The undo's part `surfaces:ID`** holds the lists themselves, which no stroke changes: 220 large strokes on a map of 120 x 120
  take 125 MB (1.5 GB with the whole book in text).

The fourteen regional floor choices extend the same picker: mountain stone/grass, marsh grass/reeds, rippled/packed sand, shaded forest/clearing, five Dark World treatments and volcanic basalt. Original regional accents and dusky recolours are reconstructed from cross-area local tile references. Algorithm 3 recipes keep the full deterministic variation and blend with algorithm 2 surfaces; existing recipes render unchanged. This adds floor materials, not regional scenery or generators.

### Tiles that keep another area's look

A tile of a project's map has its number and, when it was taken elsewhere, the area it is shown as (`BookMap.Looks`: 64 letters, one a
tile, the area + 1 in base 64; none: the map's own). In the editor's work it is `KeptBase + look * 0x10000 + tile` (`BookMap.Keep`, `KeptLook`, `GameTile`).
- The tabs of areas (Views/MainWindow.TilesetTabs.cs, MainWindow.TilesFrom.cs) choose only what the palette shows. "Give the whole map this look"
  is the map's property (`ChangeField`).
- `Taken(area, tile)` / `GameEngine.TakeFrom`: whatever is taken keeps its area, but the area's plain ground (the tile it has most of) when it
  looks the same: it becomes the map's own. Nothing kept is given up when the map's look changes.
- On a game's area only plain tiles are put (it has one look).
- In the game: `Game.World.Tiles.SetLook` (Services/TileRegistry.Looks.cs), given by `WorldBook.PutLooks`: the picture alone is redrawn, from the
  tilemap's word there now (a bush cut: what is left of it, in the same area's look), the moving water by the game's own frame.

`--tilesfrom`: 22 checks (the palette, the tiles taken and pasted, undo and redo, the save, the map's own file, the map's look changed twice, the
paste on a game's area, the water).

`--surfaceblends`: 46 checks (the six surfaces, their joins, undo and redo, the save, the archive opened and imported, the map's own
file, the copy of a map, its look changed, its deletion). A project painted there was then played in the real game.
