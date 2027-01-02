# Generators and smart brushes

The editor can build by itself, with the game's own artwork: whole fields, villages people live in, dungeons whose keys fit, worlds of many maps.
What comes out is ordinary: tiles, rooms and events, to go on with by hand. Every call is one step of `world_undo`.

**Use a generator** for everything that is land, a place to explore, or a start to change. **Paint by hand** (`tiles_paint`, `map_tiles`, `room_set`) for what has to be
exactly so, and for a tileset of your own: the generators know only the editor's artwork. In between are the brushes: you say where, they do edges, bends, ramps and bridges.

## The order that works

1. `map_set` an empty map, 48 x 48 or more (a village needs about 20 x 20 of free ground for 4 houses, a dungeon's front about 12 x 8).
2. `generate` the terrain and put the start on open ground (`start_set`: dungeons and caves are only put where Link can walk to), then lakes and hills with brushes, then the village or dungeon, then paths, then encounters. Later ones go round what is there.
3. `preview: true` shows it and changes nothing. Not good? Another `Seed`, or an option changed. The same options and seed make the same again: call it without `preview`.
4. LOOK (`world_picture`), then `world_check`: after a dungeon it often has repairs to offer, take them with `fix`. Then `world_play` through a door or two.

## The kinds, with the options worth knowing (`list: true` shows all with what they may be)

```
generate {"kind": "terrain", "map": "Field", "options": {"Climate": "Birch forest", "Seed": 12, "Height": 3, "Lake size": 50, "Tree density": 40}}
```
The whole field. `Climate` brings its own numbers with it (13 kinds: woods, marsh, uplands, scrub, meadow, the Dark World's...). On land already made: `Overwrite terrain`, `Overwrite height`.
`Hill frequency` 0 is flat, `Connections` 0 no paths, `Coverage` how much of the ground it touches.

```
generate {"kind": "village", "map": "Field", "at": [32, 30], "options": {"Buildings": 6, "Architecture": "Stone village", "Street plan": "Market street", "Interiors": true, "Add villagers and shops": true, "Include a shop": true, "Clear obstructions": true, "Layout seed": 5}}
```
`at` its middle, or `area` the ground it may use, or neither. `Interiors`: a furnished room behind every door, with the ways in and out. `Clear obstructions` takes trees away for it.

```
generate {"kind": "dungeon", "map": "Field", "at": [20, 12], "options": {"Dungeon name": "Ember Vault", "Appearance": "Turtle Rock", "Rooms per floor": 10, "Floors": 2, "Keys and doors": "Balanced locks", "Enemies": 50, "Seed": 77}}
```
`at` where its front door stands (none: the best place); without `map` rooms only. `Keys and doors`: "Open doors" is none; the others are checked, nobody can lock himself out.
`Temple or dungeon theme` dresses all of it. `Encounter patterns`, `Pits`, `Spikes`, `Traps`, `Treasure`, `Loot`. `"Entrance": "portal"` where no front fits. Its boss is yours to put in (`room_set`).

```
generate {"kind": "cave", "map": "Field", "options": {"Cave name": "Dripstone", "Cave theme": "Water cave", "Rooms per floor": 4}}
generate {"kind": "encounters", "map": "Field", "options": {"Enemies": 6, "NPCs": 0}}
generate {"kind": "world", "options": {"World name": "Aldry", "Across": "3 wide", "Down": "2 tall", "Land & water": "Archipelago", "Starting landscapes": "Sunlit coast", "Populate world": true, "Villages": 60, "Caves": 40, "Dungeons": 20, "Copy to all": true, "Start new games here": true, "Seed": 7}}
```
A world: 4 to 25 maps joined by roads (minutes, not seconds). `Villages`, `Caves`, `Dungeons` are chances for each map of the biome in `Biomes`; `"Copy to all": true` gives them to every biome. `Also create Dark World` makes a second one with portals.

```
generate {"kind": "brush", "map": "Field", "brush": "Dirt path", "way": [[4,30],[20,30],[28,18]], "options": {"Width": 3}}
generate {"kind": "brush", "map": "Field", "brush": "Lake", "area": [36,8,14,10], "options": {"Draw": "Ellipse", "Bank style": "Sandy shore"}}
generate {"kind": "brush", "map": "Field", "brush": "Hills & ramps", "area": [6,6,16,12], "options": {"Hill tool": "Terraced hill"}}
generate {"kind": "brush", "map": "Field", "brush": "Structures", "at": [30,24], "options": {"House tool": "Shop", "Interiors": true}}
```
`way` a stroke through these tiles, `area` a rectangle (or ellipse), `at` one place. Paths want a width of 3. A path dragged over a hill opens a ramp, `Bridges & tunnels` joins two hilltops.
Others: Cliff, Grove, Meadow, Biome brush (29 `Species`), Waterfalls, Bushes & rocks, Erase vegetation, Reset ground, Blend terrain. `kind: "brush", "list": true` names those of a map; in a room there are others.

## Common refusals

- "Nothing to apply": no free ground there. Another place, a bigger area, `Clear obstructions`, or the brush `Reset ground` first.
- "No room for the entrance": clear, level ground that Link can walk to from his start. `start_set` on the open land, another `at`, or `"Entrance": "portal"`.
- "A draft is open": something begun with `editor_do` waits for its Apply or Cancel.

## Files of the person's own

`file_add` brings in music, sounds, item pictures, the title screen and pictures for events (OGG, MP3, WAV, PNG under the server's root). Its answer says length, loudness and where it is used. `remove: true` gives the game's own back.
