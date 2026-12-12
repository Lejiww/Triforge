# Port status (2026-10-15)

## Verification
- ZeldaDiff regression (`tools/TestProbe/regress.sh`): the 13 reference chapters replayed 600 000 frames and 3 random
  plays, WRAM + video: all `OK: WRAM identical`.
- Random-input runs (`tools/TestProbe/fuzz.sh`): 13 chapters x 14 seeds (101-114), 60 000 to 100 000 frames each,
  WRAM + video. The divergences they found are fixed (commits 5994820, eb5e5ff); the last 104 runs are identical,
  except the copy file screen's phantom file (below), where the reference itself crashes.

## Audit leftovers (port_audit.py), all justified
- EMPTY / `assert(0)` in the C: Door_*_EntranceDoor, ChangeDoorToSwitch, Overlord_StalfosFactory, Overworld_Func1D/1E,
  Sprite_2D_TelepathicTile, Sprite_B8_DialogueTester, the SpritePrep_DoNothing*, Dung_TagRoutine_0x00/0x1B,
  LayerEffect_Nothing, NMI_*Nothing, EXIT_0CCA90, Ancilla_Empty...: empty in the C too.
- MARKED: the "todo" comments come from the C itself (AddBirdTravelSomething, HandleIniConfig, StateRecorder_Load);
  Not_Implemented is the C's own assert/printf.
- MISSING: DstoPtr (pointer helper inlined as an offset), InputStateReadFromFile (debug, its call is commented out in
  the C), RunAudioPlayer / CompareSpcImpls (standalone SPC debug tools, not called by the game).
- SHORT: the C# splits the function into helpers or uses a switch expression (ConfigurePpuSideSpace,
  Sprite_DrawMultiple, Credits_SpriteDraw_Single, Palette_Restore_Coldata, WorldMap_HandleSprites,
  DungeonMap_DrawSingleRowOfRooms); MsuPlayer_Mix plays PCM MSU packs only (the C also decodes Opus ones: an
  enhancement, not the original game).
- find_duplicates.py: AncillaAdd_BushPoof is in partial class Ancilla (another file of the same class): false positive.
- check_tables.py / check_asset_types.py mismatches are deliberate and commented: tables extended with the bytes the C
  reads past their end; U8/U16 reads of int8/int16 assets stored into variables of the same width.

## Known reference bug kept (the C is the spec)
Copy file screen: `uint8 k; if (--k < 0)` never holds in the C, so Up from the first file selects a phantom file
instead of wrapping to the last entry (the ROM's behavior). The C# reproduces it; copying that phantom file makes the
C read outside its 8 KB SRAM buffer (the reference crashes), so there the C# reads the SRAM mirrored.

## Not compared by ZeldaDiff
Audio (SPC / DSP / MSU) runs on neither side; the C# host (window, input, config, HD screens) replaces main.c /
opengl.c by design.
