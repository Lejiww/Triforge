# RomDiff

Runs another version's **original ROM** beside the port playing that version, frame by frame with the same buttons,
and compares their WRAM after each frame (and the save RAM with `--sram`). It does for the other versions what
ZeldaDiff does for the USA, except that the reference is the ROM itself (zelda3's SNES emulator) and not zelda3's C.
Versions described: Japan 1.0, 1.1 and 1.2, France, and the USA itself (its ROM beside the port: what diverges
there too is the port's or the C's, not a version's).

```
tools/RomDiff/native/build.bat            (once: builds native/out/romref.dll; needs Visual Studio's C++ tools)
dotnet run -c Release --project tools/RomDiff -- --rom "<rom>.sfc" --frames 8000
```

## What to run

| Run | Covers |
|---|---|
| `--input autotest` (the default) | power-on, the intro, the file screens, the name, Link's house |
| `--input tools/ZeldaDiff/inputs/<script>.txt` | ZeldaDiff's scripts: the castle, the overworld, chests, the map... |
| `--chapter N` (2-13) `--frames 60000 --sram --continue` | zelda3's reference saves (`saves/ref`), the whole game: each starts from a state the C saved, its recorded buttons drive both sides (the version's text and timings may lead the play elsewhere; both still get the same buttons). Chapter 1 starts from power-on and gets stuck in a name screen another version lays out otherwise. |
| `--input <an empty script>` `--frames 30000 --continue` | no buttons: the title, then the attract mode's story |
| `--random SEED` | random buttons |

`--continue` copies the port into the emulator after a divergence and goes on (`--max-divergences N`). The port's
data for the ROM is made once into `local/romdiff/<sha1>/` (again when `GameDataBuilder.Version` changes).

**Finding the code behind a divergence**: `--watch-rom ADDR [FROM]` prints each write of the ROM's code to that WRAM
address (hex) with the instruction's place (look it up in the version's disassembly, `external/jpdasm` for Japan 1.0);
`--trace-rom N` writes every instruction the ROM runs in frame N to `romdiff_trace_N.txt`; `--trace N --peek A,B`
prints the state and those bytes on both sides every N frames (the buttons a chapter plays shown). The emulator stops
with a message on a BRK no hook handles or a return to the reset vector: a patch or a place is wrong.

## How it works

zelda3 verifies its C against the USA ROM the same way (`src/zelda_cpu_infra.c`): the ROM's code runs in an emulator
for each part of a frame (polyhedral thread, main loop, NMI), the C runs the same frame, the memories are compared.
zelda3's C is not the bare ROM but the ROM with zelda3's `PatchRom` (undefined reads made defined, some variables
moved, the sound chip's port read from `$0648`...), so another version's ROM gets the same patches at its own places.

| Part | Where | What |
|---|---|---|
| Emulator | `native/romref_api.c` | zelda3's `snes/` emulator, headless; knows no version |
| Its CPU | `native/gen_cpu.py` | `snes/cpu.c` copied at build time: its BRK hooks ask the version's addresses; BRA/BRL fixed |
| zelda3's patches | `Versions/Zelda3Patches.cs` | each `PatchRom` patch written once; every write checks what it replaces (`Emulation/RomImage.cs`) |
| A version | `Versions/<Version>.cs` | its `Zelda3PatchPlaces`, its moved hooks, its `FramePlaces`, its memory rules |
| Shared rules | `Versions/VersionNumbering.cs` | from its `RomLayout`: 16x16 tile and message numbers, the text layer's VRAM place |
| Lockstep | `Session/Lockstep.cs` | the port's frame loop runs both (`ZeldaRtl.ZeldaSetupEmuCallbacks`) |
| Comparison | `Comparison/` | the port's memory seen in the version's layout (`MemoryRule`s), then compared |

**Memory rules** say what the port keeps otherwise than the version on purpose, and why (they are printed at the
start of a run): the save's block where the USA's code reads it and its checksum (Japan 1.0), the USA's numbers of
messages and 16x16 tiles, the text layer at the USA's place in VRAM (France). A rule turns the port's memory into
the version's view; the comparison and the copy into the emulator both go through it. `Zelda3MemoryRules`: what
zelda3's own verification leaves out or moves for every version (scratch, the stack, the HDMA table).

**A difference that is not a rule is a bug of the port**: its fix is a `CodeDifference` (the code), a version's
table (`RomLayout.CodeTables` / `CodeConstants`, read by the game through `VersionTables`), or the data.

**Known limits**:
- *Scratch leftovers*: the original leaves values in scratch bytes where zelda3's C uses local variables (the 3bpp
  expansion leaves its last byte in `$BD`, which the item menu then reads as its held-button flag). The C, and so the
  port, has no such leftovers - in every version, the USA's too. RomDiff gives the original's leftovers to the port
  after each frame (`ScratchLeftovers`) so that the code is compared, not the leftovers.
- *The second controller*: the original reads it into `$F1-$F7`; zelda3's C reads none.
- *Where zelda3's C differs from the ROM* (every version, the USA's too; the port follows the C): `Bomb_Draw`
  (88:9E9E) tests the bomb's altitude with the flags of a `CMP` (`BEQ` after `STA`), so the ROM never skips a bomb
  at altitude 0 and gives it the high priority when its `ancilla_objprio` is set - the C skips it (OAM priority bits,
  one frame when a bomb is put down there: chapter 4 in Japan 1.1); `Ancilla15_JumpSplash` (88:A80F) stores its
  other two parts' X with an 8-bit `STA $02`, its first part's high byte left in `$03`, so when that part is off the
  left edge the ROM hides all three - the C draws the other two (chapter 10 in Japan 1.1 and 1.2, nine frames).
- *The European text engine* (France): the ROM's own text engine (its buffers, speeds, box addresses) is not the
  C's, which the port plays with the version's text; its RAM differs from the first message on.

## Adding a version

1. **Its data first** (`docs/dev/game-versions.md`): `RomVersions`, `RomLayout`, `CodeRevision`, tables.
2. `python tools/RomDiff/find_version_places.py <USA rom> <its rom>` lists where zelda3's patch places, hooks and the
   frame's places are in that ROM: found by the USA's surrounding bytes (unique windows), a guess when an operand
   moved (check it), or not found (the code differs there: read its disassembly; code that version does not have is
   left out, as Japan 1.0 lacks ancilla_arr22/23's code). Free space: take the disassembly's free ROM (an FF run may
   end an instruction: `JMP $FF5B` is 4C 5B FF).
3. A class in `Versions/`: its SHA-1, `Places` (a `Zelda3PatchPlaces`), `HookSites` / `HookTargets` (the moved ones),
   `Frame` when its bank 00 moved, its memory rules (`VersionNumbering` + what the port keeps otherwise for it);
   listed in `ReferenceVersions.All`.
4. Run from power-on, ZeldaDiff's scripts, then the 13 chapters (`--chapter N --frames 60000 --sram --continue`).
   Fix every divergence in the port (or, when it is a choice of the port, as a memory rule saying why).
