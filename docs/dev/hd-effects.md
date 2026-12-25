# HD effects (Presentation/Hd/, Content/Shaders/Screen.fx) — status

All behind `GameHost.PortAdditions` and their own [Graphics] option; ZeldaDiff never sees them.

## Who does what (2026-10-28: the maps moved to the GPU)
- **PPU** (`Triforge.Game/Snes/Ppu.cs`): draws the picture and captures what it alone knows, per pixel: the layer and
  priority level that won (`enhInfo`), the sprite layer's color (`enhObj`), BG2's scroll per line. No HD logic.
- **The scene** (`Presentation/Hd/HdScene.cs`, CPU): only what needs the game: where the picture is (outdoors, dark
  room, rain...), the world's 8 x 8 tiles under it (water, chests), each row's world position, Link's lantern, the
  characters that get a contact shadow or a reflection, the colors seen often on the water. No loop over every pixel
  (the water colors are counted on the water tiles only).
- **The maps** (`Host/Rendering/HdPrep.cs` + `Content/Shaders/HdPrep.fx`, GPU): uploads the captures and the scene,
  owns its textures and render targets, runs the passes in order: lights (FireCells, CellBlur x4, LightMap) and
  water (WaterMask, ShoreStep x16, WaterBehind, EdgeRows, DistColumns, WaterInfo, TintRows, WaterTint, WaterReflection).
- **The orchestra** (`Host/Rendering/HdLayers.cs`): which passes are on, the scene, the maps, the final passes'
  parameters. **The final passes** (Water, Lights, Atmosphere, Grade in `Screen.fx`) read the maps.
- Proven against the CPU maps of before (a temporary byte-by-byte comparison, since removed): identical in the
  house, the woods, Hera, the Eastern Palace, Lake Hylia, Kakariko (contact shadows), the castle's dark sewers; the
  water's tint at most 1 off (the CPU's own float rounding). The fire test and the shadow / color lists were made
  exact on the way (whole bytes; list entries marked used, whatever the shader compiler makes of a loop's bound).
- Cost per game frame: the CPU's maps were 5-9 ms (lights) + up to 5 ms (water); now the scene 0.04-0.4 ms and the
  passes' submission about 1 ms.

## HD water (2026-10-16 rework)
- Before: the game's water pixels kept (SNES tile pattern), refraction / lighting / sky / glints laid over them.
- Now (`EnhWaterSurface`, default on; off = the old look): the water is drawn anew by the Water pass.
  - The GPU's water passes make, per picture: mask (deep / shallow by the game's tile attributes, extended over the
    shore tiles by color), shore fade, shore distance (up to 48 px), the water's own color (the picture's water
    pixels averaged over a 25 x 25 box, alpha = how shallow around, smooth across the 8x8 tiles), the reflections:
    WaterInfo, WaterTint, WaterReflection (see "Who does what").
  - Shader: tint (saturation back x1.18) lighter in the shallows, darker with distance; the bottom seen through in
    shallow water; big waves (WaveSlope) + fine ones (FineSlope, 54 / 96 px layers); sky and clouds mirrored at half
    the old strength; sparkles (pow 700, broken by noise) + a broad sheen; the game's shore pixels blend into it
    over the shore fade; foam (`EnhWaterFoam`) laps in a 6 px band with a thin line at the edge.
  - The light must not move with the waves of the shore. Past the picture's edges, the shore is read on the map's own tiles
    (`HdScene.ShoreBeyond`, `Ppu.TileColorsAt`; the tiles kept 8 frames: under 0.1 ms a picture): seen in the picture only,
    one row of waves at the top of the screen made a shore appear and vanish, and 48 pixels of water with it. A crest (a
    few pixels of its own color, water on every side) is no shore; a color once seen as the water's stays so for 600
    frames (the crests are some 3 pixels in 1000: a threshold in between made the shore's line come and go).
  - What passes in front of the water (a sprite, a mod's picture, the HUD, a text) is not a shore (WaterBehind): the water
    goes on behind it. Taken for one, it had foam and light water all around it, like a halo.
- `EnhWaterStyle` (default Painted, the above): Realistic is another final pass, `WaterRealPS`, over the same maps. Its waves
  are a looping ocean simulated in Blender (`Content/Water/waves.png`: 8 x 8 moments; R, G slope, B height, A light on the
  bottom). The deep water's and the shallows' colors are averaged apart (`DepthRows` / `DepthTint`) and never mixed: where
  Link walks and where he swims stay clear. The same strengths (foam, mist, reflections, sky, glints, caustics) act on it.
- Checked (hidden / silent Probe pictures): Lake Hylia by day and in the rainy night, Zora's river (rocks), the
  Dark World swamp (green), the Swamp Palace entrance room. Before / after: local/tf_autotest/water_before_after.png.
- Fixed on the way: the HD rain (HdScene.Raining) now follows StoryRule.Rain like the game's own rain.
- Waiting for the owner's eye in game: colors, foam strength, sparkles.

## The stormy night, and the doors
- `HdScene.ShownModule`: the place the picture shows. While the game's spotlight closes on a door or opens past it (modules
  0x0F and 0x10), it is still the room or the overworld: the light, the night and the rain there go on until the picture is
  black. Every decision about the place goes by it, never by `main_module_index` alone. `HdScene.Spotlight`: the black
  around the circle stays black (`PastSpotlight` in Lights, Atmosphere and Grade).
- In the houses that night (`HdScene.StormNight`): a dark, cold room; by each window (`ReadRoom`: the room's own objects, none
  behind a door) the moon's cold light on the floor, with the trellis's shadow, moving with the water on the
  glass (`Daylight`, `ThroughWater`). The rain is on the panes only: `Pane` gives which way they go down (always the wall's
  foot) in the light map's A (12 to 36 the glass, 44 to 68 its wood; told apart by the glass color's place in CGRAM,
  `FindGlass`, whatever the game darkens the picture to), and `PaneLight` (Screen.fx) draws the water at the screen's own
  size: a sheet sliding in streaks, drops with their trails, their shine alone over the wood. A strike comes in the same way
  and lights the whole room, blue-white, the water dark on the panes. Its thunder (Content/Sounds) is a sound effect: the
  options' Sound effects turns it off (`AudioMix.EffectsOff`), as it does the mods' sounds.
- Outdoors (`HdScene.StormLightning`): a strike lifts the night to a cold white (`StormCold`), never to the day's own colors;
  none in the first two seconds after a door, where it would pass for the day.

## Clouds and sky
- CloudField (two noise layers drifting + a third fraying the edges) drives: CloudDensity (clear edges: shadows,
  mirrored clouds, moon, glints under clouds) and CloudSoft (the penumbra). 2026-10-16: a little more cover (0.51),
  shadows clear with a soft edge, blue-grey (0.64, 0.68, 0.80), sunlit ground a touch warmer; mirrored clouds keep
  their shapes on the HD surface. Lake mist (EnhWaterMist): Fbm veils over the water now and then, never in the
  rain. Checked: Kakariko 0x18 at four moments (shadows moving), the lake's island (shadow + mist).
