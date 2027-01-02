# A world: everything the GD Editor does

These tools drive the real GD Editor in the background (no window), so what is saved opens in it and a person can go on by hand.
What no tool names is still in reach: `editor_look` (a picture of any window, with every button), `editor_read`, `editor_do` (press, type, pick).

## The order that works

1. `project_create`, then `world_create` (an empty world, or the game's) or `world_open`. `world_status` lists all of it. Without a project a world works too, but
   drawings (`sprite_create`, `look_set`) are kept in one. A project the person made in the launcher opens where it is, once its folder is in the config's `folders`.
2. The ground: draw a sheet of 16 x 16 tiles (a `sprite_create` drawing, or a PNG) and `tileset_set` it, with what each tile does (`types`).
3. `map_set` makes a map (its size, tileset, music, weather). Then lay it: `map_tiles` for a whole map from a JSON file, `tiles_paint` for a part.
   A map can use several tilesets: `map_set` with `moreTilesets` adds them beside its own one, and `"2/3,4"` in `tiles_paint` is column 3, row 4 of tileset 2.
4. `beside` in `map_set` joins maps (or `region`, all at once): same height side by side, same width one over the other, 32 x 32 at least. Link walks across with no
   cut wherever both sides are free. `start_set`: where he starts, and `with` what he has (nothing said: three hearts and no sword).
5. People, doors, signs, shops, chests: `event_set`. Their looks: `sprite_import`/`sprite_draw`, then `look_set`.
6. `world_picture` after every step, `world_check`, then `world_play` and LOOK at the shots: walk behind things, through the doors, over the borders.
7. `world_save`. `world_undo` takes back single steps; every save keeps the one before in the world's `backups` folder.
8. To play it or give it away: `share` with `export_game` writes one .tfgame. In Triforge's launcher: Game data, "Add a shared game...". Never give the world's folder away: it holds the game's own data.

The game's own world is reached the same way: `area_set`, `room_set`, `place_set`, `data_set`, `text_set`, `table_set`.

## Make it a place, not a picture

A house pasted on as one flat picture is what people notice first. What makes it belong:

- One light (top left), one set of colour ramps, one size of pixel for everything. Shade with the ramp, never with black or white over it.
- Ground tiles of 32 x 32 or more that repeat without a seam, with ragged edges between grass, dirt and water, not straight ones.
- A soft shadow on the ground under everything that stands, on the side away from the light.
- **Whatever is taller than Link stands** (`map_tiles` cells with `at` and `depth`): `depth` is how many rows further down that cell's foot is. A cell with
  a depth is drawn in front of Link while his feet are above that line, behind him when they are below. The whole tree, house or lamp shares one ground line.
- **Only the foot is solid** (`solid` "1100": top left, top right, bottom left, bottom right, 8 pixels each). Leave the upper half free, and he can walk behind it.
- Keep every path at least 2 tiles wide, 3 where people walk about. Leave a free tile in front of each door.
- Moving water: `water: true` on a cell. Only blue pixels move. A base with green above 115 gets bright crests all over; keep the base darker
  than that and only the light ripples in it glint (calm water).
- `plant: 4` makes a bush that can be cut and lifted, tile type `grass` tall grass, `ledge_down` a hop down.

## Doors, rooms, people

- A room is a map too, a little larger than its floor, dark around it. At least 16 tiles wide and 14 high, or the view has nothing to stop at.
- A door: an event on each tile of it, `Trigger` "Touch", commands `["sound", "DoorOpen"]`, `["transfer", "map:House", X, Y, "up", "fade"]` (or `"room:104"`, `"area:2C"`). The way back the same.
  Put Link down two tiles from the way back, not on it.
- A person: a page with `Sprite` 41 (0x29) and `EnemyVariant` the number `look_set` gave. Only this one shows a drawing of your own on your own maps.
  Tags `walk_down`, `walk_up`, `walk_left`, `walk_right` in the drawing give the four ways.
- `Move` "Route" with `Route` ["Left", "Wait 60", "Face down"...] walks for ever; `Through` for what flies or swims, `Priority` "Above" for smoke, birds, sails.
- A picture that must be in front of what it stands in (a fire in its hearth) needs empty rows below it.
- A room's own doors (`room_set`): `position` "middle" is the middle of that outer wall; `room_pieces` has all twelve places. `settings` are its light, effects and tags by name.
- Behind a counter: give the counter's own tiles an event with the same words, so that Link can talk across it.

## Names and numbers

What stands for a choice may be given by its name: items, sounds, music, traits, what an `if` asks. `event_commands` with `op` lists a command's choices, `game_list` the long lists.
Rooms and areas as a text are hexadecimal (`"room:104"`), a bare number in a command or in the data is decimal: write the text. Damage and health in words: "half a heart", "2 hearts".
A route is one step a line, one tile each: `Right`, `Right`, `Wait 30`, `Face up`. In `data_set` and events a file is its path from the server's root; it is copied into the world.

## Common refusals

- "has no ..., did you mean": a path or key of `data_set` that nothing reads. Take one of those it names, or look with `data_get`. Nothing was changed.
- "Data: ..." in `world_check`: something written earlier that does nothing in the game; its path is there for `data_set`.
- "tile N is used on a map": a new sheet with fewer tiles. Keep the sheet's size, or lay the map first. Nothing was changed: stop and correct it.
- A map laid new keeps its events. A tile that lost its meaning shows in `world_check`.

A BOSS THAT CHANGES WHEN IT IS HURT
Without a mod: an attack plan's phase with `"HealthAtMost": 50` begins only at half its health or less, one with `"HealthAbove": 50` only before that (Loops 0). In an event: `["if", "enemyhealth", "this event", 50]`.
With a mod (moves, phases and art of its own): `creature_set`, then `place` with "map", and `world_play` with "mod": true.
