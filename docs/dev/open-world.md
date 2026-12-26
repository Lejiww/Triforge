# Open world (option, off by default)

Asked by the owner on 2026-10-31. In the Light World and the Dark World, no screen transition between areas: the camera
follows Link from one area to the next without stopping. Off, the game is exactly the C's (ZeldaDiff identical).

## What the owner chose
- **Option "Open world"**, off by default (settings + options menu). Off: no change at all.
- **Borders**: open wherever both sides have the same graphics; a **short fade** only where they change (tiles,
  palettes, enemy graphics, overlay: Kakariko / Death Mountain, the Lost Woods' fog...). Decided at run time, border by
  border: an area's graphics depend on the story (sprite set), so a border may be open at one point of the game and
  not at another.
- **Enemies**: only those Link can see are drawn and run their AI. One that leaves the view is **frozen** (not drawn,
  no AI, it keeps its place, health and state) and goes on when Link sees it again. It replaces, in open-world mode,
  the "whole screen alive" rule of the wide view (ViewReach.WholeScreen).
- **Loot on the ground** (hearts, rupees, bombs, arrows, magic...): its time keeps running off the view and it goes
  away by the game's own rules.

## The engine's pieces it builds on
- `OwBigArea` (mods' worlds): an area of any size up to 8 x 8 cells, its whole map16 grid kept outside WRAM, a 2 x 2
  window in dung_bg2 that moves a cell at a time (Recenter), the VRAM tilemap kept right, its sprites list for the
  whole area. The game's own overworld never goes there today.
- The X map: draws every area of a world with its own tiles and colors.
- `Overworld.OverworldHandleTransitions`: what an area change does (area index, music, gfx and screen size, palettes,
  the C's own mosaic for the Lost Woods).

## Steps (each one built, tested hidden and silent, before the next)
0. **Borders measured**: for every border between two neighbouring cells of both worlds, open or fade (same sprite
   set, aux tiles, BG and sprite palettes, overlay, no special code), at several points of the story; a picture of
   both worlds with the borders colored. The owner sees what will be open before anything changes in the game.
1. **The option** (settings.json, options menu, the engine's texts); off = nothing changes.
2. **The open region's map**: the cells joined by open borders handled as one big area through OwBigArea's machinery
   (map grid, window, VRAM streaming, camera bounds = the region).
3. **Crossing an open border**: the area changes silently (area index, its sprites list, entrances, secrets, music,
   everything the transition sets) with no freeze and no slide.
4. **Fade borders**: a short fade out / in in place of the slide.
5. **Enemies**: loaded as they come into view (the neighbour area's too, through an open border), frozen off the
   view, loot timers going on. No 16-slot limit: past the game's 16 slots they go to the extra slots (16 and up, up to
   ModSpriteRunner.MaxSlots, the game's own types run by the game's code, as DungBigRoom's other parts do with
   AllocExtSlot); no enemy is ever given up for want of a slot.
6. **Everything around it**: mirror, flute / bird, whirlpools, entrances and exits, Save & Continue, overlays (rain,
   fog), Living World, the X map, the wide camera, HD water, mods' worlds untouched, save states.
7. **Tests**: a Probe scenario walking across every border of both worlds (logs + pictures, no crash, no softlock);
   then ZeldaDiff is **proposed** to the owner.

## Step 0's result (2026-10-31, PROBE=borders)
The Probe draws both worlds with WorldMapArt.RenderScreen (the X map's code) and, for every border, the 256 pixels
past it drawn with the graphics of the area on the other side against their own (a pixel differs: a channel off by
more than 24). The tables' indexes alone (aux tiles, BG palette) are far too strict: most neighbours that differ
there look the same.
- green, open: the look differs on at most 5 % of the pixels and both sides have the same sprite set and palette.
- yellow, open too (user's choice): the look is the same but the neighbour's enemies use other sprite graphics. Each
  enemy will be drawn with **its own area's** sprite graphics (on the HD side, past the console's one sprite set), so
  the enemies seen across the border look right.
- red, fade: the look differs on more than 5 % of the pixels (other tiles or colors).
Light World (middle of the story): 23 green, 22 yellow, 35 red; Dark World: 17 green, 29 yellow, 34 red. The Light
World's sprite sets follow the story (3 steps): decided at run time. Picture given to the owner on 2026-10-31.

## Design of steps 2-4 (worked out 2026-10-31, from the code)
Pieces in place: the option (`Features.kFeatures0_OpenWorld`, a game file's `openWorld`; play.sh `FILESET="openWorld=true"`)
and the measure (`GameHost.World.AreaLookDifference(from, seen)`, thousandths, Api `OverworldLooks`). On only with
`GameHost.PortAdditions`, the bit, the game's own world (`GameHost.InModWorld == null`), and areas 0x00-0x7F (the
special areas 0x80+ - Master Sword glade, Zora's waterfall - keep the C's ways).

**Who is "the area".** Everything that is not the map or the camera keeps the C's meaning: `overworld_area_index`,
`overworld_screen_index`, `current_area_of_player` always name the real game area Link stands in (entrances, secrets,
music, overlays, the story's per-area code, Save & Continue all read them). Only the map buffer, the window and the
camera bounds are the open world's.

**The map: the whole world through OwBigArea.** OwBigArea already keeps an area of up to 8 x 8 cells outside WRAM
(`s_full`) with a 2 x 2-cell window in dung_bg2 that `Recenter` moves a cell at a time, and the game's code is hooked
for it (CanonicalSrc, TryReadOutside, FarBegin/FarEnd, DoorKey, WrapX/Y, SmallX/Y, BoundX, OnScreenSize, Decode).
Today every hook is gated by `InModWorld`. For the open world its geometry becomes the whole world (Head = 0 or 0x40
| 0, W = H = 8) and `Decode` takes each cell's own map (`Overworld_DecompressAndDrawOneQuadrant(0x2000, cell | world)`,
the cell's screen), the game's per-cell doors/holes/bombed tiles kept as the C keeps them per area (DoorKey: the real
area's key, position relative to the area, not to a cell). The gates become `InModWorld || OpenWorld.Active` where the
hook is about the map's shape, and stay `InModWorld` where it is about a mod's world's content (no secrets, PropsArea,
mods' sprites...).

**The camera.** `Overworld_SetCameraBoundaries` gives the world's bounds; every frame `OpenWorld.ClampCamera` keeps
the view off any cell whose area does not look like Link's (`AreaLookDifference(current, other) > 50` or -1), per axis,
diagonals included (a corner cell shows when both axes reach into it). So the view never shows a cell drawn wrong.

**Crossing an open border (step 3).** `OverworldHandleTransitions`: when Link's cell's area changes and both areas
look alike, no transition: the area variables change as the C's transition sets them (screen / area index, music
as in it, `Overworld_LoadGFXAndScreenSize`'s sprite and aux tile indexes, palettes (blended over a few frames: they
differ on at most 5 % of the pixels), the overlay, `Sprite_LoadGraphicsProperties` parts) while the map, the window,
the camera and Link go on. The tile graphics come in as the C's transition loads them (`Overworld_FinishTransGfx`'s
incremental upload) but during play. The man whose sign Link took and Kiki leave him
there, as the C's transition ends (`Follower_Disable`).

**A fade border (step 4).** Link reaches the edge of a cell whose area does not look alike: the screen fades out,
the game loads the new area at Link's place as after the flute's drop / a mirror warp (the whole area set up, camera
from Link), Link takes his step, the screen fades in. Never the C's slide (its camera assumptions do not hold once the
view sits across two areas).

**Enemies (step 5)** come from the whole world's lists through OwBigArea's sprite table (positions world-relative,
the loaded flags per sprite), past the 16 slots in the extra ones; a sprite's area remembered for its sprite set,
drawn with that set (the PPU taking its OAM entries' tiles from that set's copy of the sprite sheets) when it is not
the one in video memory.

## Status
- 2026-10-31: plan written; step 0 done (above); step 1 done (96bfbc1: the option, the measure).
- 2026-10-31: steps 2-4 done and tested hidden (0e0044a, da91d98): `Extensions/OpenWorld.cs`. Design as built
  (simpler than the OwBigArea plan above): dung_bg2 and every area variable stay the C's (Link's area); the whole
  world's map is kept beside it (each area built by the game's code at every area load of the game's; the area left
  keeps its changes while it shows, built fresh once out of the view); the PPU takes every BG2 tile from it
  (`Ppu.extCoreToo`); tile lookups past the area read it; the camera bounds widen each frame over cells that look
  alike (core screen rows/columns; the wide bands stop at the bounds by themselves); the area switch does the C
  transition's work at once; borders that do not look alike take the C's mosaic transition without its mosaic.
- 2026-10-31: step 5, first part (beaf710): frozen out of view, loot keeps its time, per-area loaded tables kept so
  walking back never loads an enemy twice.

### Left to do (in this order)
1. **No 16-slot limit**: `Sprite.Overworld_AllocSprite` full -> an extra slot (as `DungBigRoom.AllocExtSlot`, set by
   the API); `OpenWorld.s_home` / `UnloadElsewhere` must then cover slots 16+.
2. **Neighbours' enemies seen before Link enters**: today an area's list loads when Link steps in (the game's
   `sprite_where_in_overworld` holds one area). Load the lists of the areas the view shows (same sprite set first).
3. **Yellow borders**: an enemy drawn with its own area's sprite set when it is not the one in video memory (the PPU
   taking its OAM entries' tiles from a copy of that set's sheets). Until then, after a switch the left area's enemies
   of another set draw with the wrong tiles.
4. Step 6 checks: mirror, flute, whirlpools, entrances / exits, Save & Continue, rain / fog overlays, Living World,
   the X map, wide camera, save states (`s_map` is not in a save state: rebuilt at the next area load), mods' worlds.
5. Step 7: a Probe scenario across every border of both worlds; then propose ZeldaDiff to the owner.
- Known: during the fade back in, Link and the HUD show a few frames before the ground (the C's mosaic sequence).

### 2026-11-01: done
- Every area drawn with its own graphics (PPU area banks); a fade only where the overlay changes (the woods, the
  mountain's clouds, the swamp). Enemies: those of the map's lists frozen out of the view, those another sprite
  spawned go off the screen as in the C, loot keeps its time; the neighbours' come in as the view nears them, past the
  16 slots if need be; another area's villagers and game logic drawn but held.
- The bug behind "water enemies on land, soldiers in the water, more enemies than the original": walking into an area
  loaded its list without emptying the table first (sprite_where_in_overworld, as Sprite_ResetAll_noDisable does): the
  area left's sprites came again at the same places of the new one. Fixed (OpenWorld.SwitchSprites).
- Tests: PROBE=owborders (every border, both worlds: 29 + 28, all as expected), PROBE=owsprites (every area's sprites
  after a load, option off against on: none the game does not have), PROBE=owtour (a walk with enemies).

### 2026-12-24 / 25: borders that do not meet
- The game's maps stop short at some borders (a wood or a cliff cut in a straight line): it never shows two areas at
  once. `Extensions/OwBorders.cs` lays the missing tiles over the map when an area is decoded, under the mods' tiles, only
  with the option on. Three tables (both worlds, Light, Dark), 720 tiles in the Light World and 584 in the Dark World, and
  each area's check value: the sum of the game's own tiles under the mended ones, so that a map changed in the editor stays.
- A tile is changed only where Link cannot go, or for one with the same behavior: where he can walk, swim, jump off a ledge
  or come by the mirror is the same before and after, in both worlds.
- Done: the desert's corner (28 / 29 / 30 / 32 / 3a), around the Eastern Palace and the Palace of Darkness (15, 16, 1d, 1e, 25 and
  55, 56, 5d, 5e, 65), the ravine under them (1e / 2e / 2f / 37), Lake Hylia's sides (34 / 35 / 3c, 35 / 37), the mountain (03 / 05), the
  south of the bridge in both worlds.
- Left as the game has them: the waterfalls (0f / 17), the back of the castle and of the pyramid, seen from the north (13 / 1b, 14 / 1b), the
  two woods' and a few cliffs' ends beside a path (18 / 22, 1a / 22, 05 / 07, 32 / 3a...): nothing of the game's own fits there
  without changing a place where Link goes.
- To add some: a tile beside another must be a pair the game itself has inside an area (the slopes: d0 d2 going down to the
  right, 17e 183 to the left). `PAREAS=... PAREATILES=1` of the Probe gives every tile's picture and behaviors, `POWMAP=1` the world's
  map as it is shown (to compare with what was meant).
- The neighbours' ground takes the colors of Link's area near the border (`BankBlendAt`): only the pictures both areas have
  (`Ppu.AreaBank.Shared`). The others keep their colors: seen from the river, the Palace of Darkness's hedges turned blue, and
  the castle's walls were tinted too.

### 2026-12-25: the option turned off during a game
- The camera may stand past Link's area then, where the game's own transitions never end (they slide until the camera is at
  its place: module 9.6 for ever). `OpenWorld.BackToOneArea`, called by `SetCameraBounds` and after a state's load: the
  camera, its thresholds and the map16 load offsets put back inside the area, the other areas' sprites taken away, the
  ground drawn again. While Link walks it acts only if the world's map was built or a state was just loaded; elsewhere
  (doors, fades) only if `FitsArea` says the view does not fit.
- Tests: PROBE=owborders with POWOFF=N (off N frames after Link walks to the border), POWBACK=1 (he turns back),
  POWHOUSE=1 (off inside a house), POWSTATE=1 (a state saved with it on, loaded with it off), POWRANGE=A-B (those borders).
  An `owoff:` line with FROZEN, OUT-OF-VIEW, WRONG-TILES or UNFIT is a failure.
