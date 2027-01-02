# Reviewing Terrain, Buildings and Generate in GD Editor

Start with a disposable project field on the visible, unlocked ground layer. Keep a backup before using an existing project. Generated terrain can add custom tilesets, linked rooms, events and per-map state. Older editors may not preserve these records.

## Try the workflows

1. In **Tiles**, pick a block with a right drag and place it. Undo. The sample-based **Auto-edge brush** is still available.
2. Open **Terrain** with T. Select Lake, choose Ellipse and drag. Check the shoreline while the pointer is down. With **Apply at once** off, subtract with a right drag and change between **Side panel** and **Bar below**. The draft should stay put. Apply it, then undo.
3. Pin a brush, switch to **Bar below** and use Tab to hide or show its settings. The previews are examples drawn from local data. Placement, adjacent tiles and brush settings affect the final stroke.
4. Open **Generate**. Try **Whole map** with a fixed seed and change one layer while another is locked. Cancel and try World, Village, Enemies and people, Dungeon or Cave. Part of the map and Clean up edges use the map canvas in Generate.
5. On a field with a tunnel through a ridge, use **Terrain > Nature > Regions** to draw a mountain surface across the ridge. Check both entrances and the roof. Apply, undo, redo, save and reopen. In Test Play, check travel through the tunnel and across the roof separately.

## Code guide

- The editor starts in MainWindow.Workflows.cs. PaintPanel, BrushSamples and ShapePaint handle selection, thumbnails and on-map previews. BlendSheet stores additional generated art in project-local tilesets, as `.tfblend` files (Triforge.Modding.BlendArt): which tiles of the player's own game each one is made of and what changes, readable only with that game's data. A project, a map's own file or a shared game never holds a picture of the game's tiles.
- Generator, FieldRoutes, Continent, Village and Dungeons contain the generator entry points. TunnelMouth handles the arch artwork. FieldCrossings handles passage traversal at runtime.
- By default, World creates regions and two-way roads. Check the preview with population off. Each biome starts at zero. Enable population and raise a rate to request buildings with linked interiors or native enemies. Villagers and shops require a separate choice. Open borders, a second world with paired portals, and changing the starting map are independent options.
- Clearing existing scenery and connecting interiors in Structures and Village require explicit selection. Dungeon and cave sliders start with no enemies or treasure. Dungeon doors start open. Manually assigning a room purpose can add a guard or chest.
- Test in a fresh project. An earlier experimental build used extra event, save and room data for campaigns and combat. This branch does not migrate those experimental projects.
- Runtime support covers custom map layers, crossings, animated terrain, optional atmosphere, regional navigation and home doors. Standard event commands implement ordinary enemies, residents and shops. ApiCheck compiles the public mod paths without TRIFORGE_ENGINE. It does not exercise the engine-only rendering and collision paths.

## World Overview and construction

1. In **Generate > World**, change water, relief and scenery with **Live terrain** enabled. Allow the latest redraw to finish. Turn it off for faster planning on large grids. Hold the terrain seed and reroll scenery. Verify that restoring a preset restores the held seeds.
2. Choose **Inspect & paint**, zoom in and sketch across a map boundary. Inspect the terrain while dragging. Return to the plan and cancel. Check that unsaved edits to the open map remain intact.
3. Create a disposable world. Switch to **World Overview**, use **Fit World**, toggle overlays and select a neighbor. Inspect connection warnings. Double-click a map to edit it. Repeat with the optional Dark World enabled. Compare Classic and Extended terrain.
4. In **Buildings**, try a house near the boundary and on scenery. Check the rejection message. Choose **Clear obstructions** only if you intend to replace the scenery. Place a building without linking an interior, then add a modular piece. Check that sketching over the piece protects it. Undo, redo, save and reopen.

## Reproduce the native checks

Build Triforge.sln in Release. Run the editor from its Release output using local assets and a fresh disposable directory per invocation.

    dotnet TriforgeEditor.dll --selftest <new-directory> --assets <local-assets> --maps a:2c --brushfield --routes

Repeat with --blend, --crossings, --regions, --generator, --structures, --village, --continents and --drawdungeon in place of --routes. Run --terrainbrush and --surfaceblends without --brushfield. Read selftest.txt in each directory. Keep generated maps, test data, images and local assets private.


For World Overview, run each of these after the same --maps a:2c argument in a separate directory.

    --brushfield --overview --sketch --live-world
    --brushfield --overview --stress-world
    --brushfield --continents --night-lab --studio-lab
    --brushfield --continents --relief --world-studio --habitats --ages
    --brushfield --continents --night-relief --world-studio --habitats --ages
    --brushfield --continents --night-lab --sapling-world
    --brushfield --darkart
    --brushfield --darkworld

The stress case renders a 5 by 5 grid of 128-tile fields in both worlds. Check that a new slider value supersedes the previous render and closing during a redraw leaves the project untouched. In Test Play, follow generated roads through a map boundary in each world and check that solid scenery blocks movement.
