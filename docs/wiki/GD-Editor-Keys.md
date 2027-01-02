# GD Editor: Keys

The complete keyboard and mouse reference of the [GD Editor](GD-Editor). In the editor, **F1** (**Help › Keys...**)
shows the list by group.

A key acts on the map only while no text field, list or number box is in use: those keep their own keys. Ctrl+S
saves from anywhere.

## Layers

| Keys | Effect |
|---|---|
| F5 or 1 | The ground layer, drawn with the chosen tiles |
| F6 or 2 | The upper layer: tiles drawn over Link (in a room F6 is the layer on top) |
| F7 | The events: people, doors, chests, events with commands |
| 3 to 9 | The layers of your own, by their number ([More layers](GD-Editor-Maps#more-layers)). In a room: 1 floor and walls, 2 below, 3 on top |

## Drawing tools (ground and upper layer)

| Keys | Effect |
|---|---|
| B or P | Pencil |
| R | Rectangle |
| O | Ellipse |
| G | Fill: the equal tiles that touch the one clicked. Shift + click: all equal tiles of the map |
| E | Eraser |
| I | Pick a tile: click one on the map to draw with it, or drag over several |
| X / Y | Mirror the chosen tiles left and right / top and bottom |
| J | Make a stamp |
| S, V or A | Select: a click shows what is on a tile, a drag takes a rectangle of tiles (in a room: its pieces) to copy, cut, move |
| Shift + click (pencil) | A straight line from the pencil's last tile |
| Right click, right drag | While you draw: pick the tile, or the block of tiles, under the mouse. Otherwise: the menu |
| Ctrl or Shift + right click | The menu: what can be done on this tile |
| Alt + click, or middle click | Draw with what is under the mouse: a tile, a room's piece, a sprite, a secret |

## Terrain, Buildings and Generate

See [Terrain, Buildings, Generate](GD-Editor-Paint-and-Generate).

| Keys | Effect |
|---|---|
| T | Terrain |
| B / R / O | Freehand, rectangle, ellipse |
| [ and ] | A thinner or a wider brush |
| Drag, right drag | Draw; take away from the draft |
| Enter | Put the draft on the map |
| Escape | Leave (it asks first when something is drawn and not on the map yet) |
| Tab | Only the map and its tools, the panels hidden; again to bring them back |

## Events (F7)

| Keys | Effect |
|---|---|
| Click | Choose the event under the mouse (Shift or Ctrl: add it to the choice or take it out) |
| Drag an event | Move it |
| Drag on empty ground | A rectangle that chooses the events inside |
| Double click | Open the event; on a pot, what it hides; on an empty tile, a new event |
| Right click | The menu: Open, New event…, Place here, Quick event, Cut, Copy, Paste, Duplicate, Delete, Select all, Play from here, Set Link's start here, Test play, Go to…, Map properties… |
| Enter | Open the event chosen |
| Ctrl + click, or Ctrl+Enter | Go where it leads (an entrance, a door, a hole, a whirlpool) |
| Arrows | Move what is chosen by one tile (Shift: four) |
| Delete or Backspace | Take away what is chosen |
| S or Escape | Let go of the thing being placed (Escape: choose nothing, too) |

## Clipboard and undo

| Keys | Effect |
|---|---|
| Ctrl+Z | Undo |
| Ctrl+Y, or Ctrl+Shift+Z | Redo |
| Ctrl+C / Ctrl+X / Ctrl+V | Copy, cut, paste (pasted where the mouse is, on another map or in another window of the editor too) |
| Ctrl+D | Duplicate |
| Ctrl+A | Select all |

## Seeing

| Keys | Effect |
|---|---|
| Mouse wheel | Zoom in or out where the mouse is (0.25× to 8×) |
| + / - | Zoom in / out by one step |
| Ctrl+1 … Ctrl+8 | Zoom 1× to 8× (the toolbar has 1× to 4×) |
| F, or Ctrl+0 | The whole map in the window |
| Middle drag, or Space + drag | Move the view |
| Ctrl+G | The grid (the event layer always shows it) |
| H | Show or hide the events on the tile layers |
| K | The links: where each door leads |
| C | An area or a map of your own: the tile types (what Link meets); a room: its walls and floors |
| L | A room: the floor each sprite is on (▲ upper, ▼ lower) |
| N | The maps around this one, whole, at their places; again to hide them |
| Tab | On a map of tiles: only the map and its tools, the panels hidden; again to bring them back. In a dungeon's room: the **Dungeon Overview**; Tab or Escape comes back |

## World Overview

| Keys | Effect |
|---|---|
| V | Select: choose a map, move the view |
| B | Draw: put the tiles chosen on the world |
| E | Erase: put the maps' ground back |
| [ and ] | A smaller or a bigger eraser |
| I | Pick: a click takes a tile of any map, a drag a block |
| Right click | The menu: edit this map, pick, draw or erase here, go inside |
| Ctrl+Z / Ctrl+Y | Undo, redo the whole last stroke |
| Escape | Back to the map |

## Maps

| Keys | Effect |
|---|---|
| Ctrl+O | Go to a map (Escape closes it) |
| Ctrl + arrows | The map beside, in that direction |
| Alt + Left | Back to the map before |
| Ctrl+P | Map properties |
| M | The map's details, in the Inspector |
| Enter, or F4 | The Inspector: the settings of what is chosen (F4 again closes it) |

## A piece of a room

| Keys | Effect |
|---|---|
| Arrows | Move the piece chosen (a door: to the next place along its wall) |
| Shift + arrows | Change the size of a piece that stretches |
| Double click | Its settings, in the Inspector |

## Files, tools and windows

| Keys | Effect |
|---|---|
| Ctrl+S | Save |
| Ctrl+Shift+S | Save as new game data |
| F8 | The database |
| F9 | Test play: a fresh game, Link on his start tile. In an event's window: **Test draft**, this event alone |
| Ctrl+M | The game's texts |
| Ctrl+F | Find on the maps |
| Ctrl+K | Find a tool, a setting or a map by any word |
| F1 | The keys (F1 or Escape closes the list) |
| Ctrl+F1 | The editor's guide |

## The list of commands of an event

These keys act in the command list of an event's window or of a common event.

| Keys | Effect |
|---|---|
| Double click | Edit the line; on the last line, add a command |
| Enter or Space | Edit the line chosen |
| Insert | Add a command above the line chosen |
| Delete | Delete the lines chosen (a block: with everything in it) |
| Ctrl+C / Ctrl+X / Ctrl+V | Copy, cut, paste commands |
| Ctrl+D | Duplicate the lines chosen under them |
| Alt + Up / Alt + Down | Move the lines chosen up or down, into a block or out of it |
| Drag the lines | Move them to another line |
| Ctrl+Z / Ctrl+Y | Undo, redo the changes made in this list |
| Right click | The same commands as a menu |

In the window that adds a command, typing in **Search a command** filters the list; **Down** goes into the list
and **Enter** takes the first command found.

## The guided tour

| Keys | Effect |
|---|---|
| Enter, Space or Right | The next bubble |
| Escape | End the tour |
