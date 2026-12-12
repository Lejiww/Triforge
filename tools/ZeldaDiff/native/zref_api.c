// Headless C API around the zelda3 reference engine, used by ZeldaDiff to run the
// original C code side by side with the C# port. Replaces src/main.c (SDL host):
// asset loading is copied from main.c, everything else is the untouched reference code.
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "types.h"
#include "zelda_rtl.h"
#include "config.h"
#include "assets.h"
#include "util.h"
#include "features.h"
#include "snes/ppu.h"
#include <direct.h>

#define ZREF_API __declspec(dllexport)

static char g_zref_error[512];

// config.c is not compiled (it needs SDL for key names). The engine only reads g_config,
// so we own it here with the same defaults ParseConfigFile() applies before reading any
// ini file: everything zero/off, msuvolume 100. The C# side must use identical defaults.
Config g_config;

void NORETURN Die(const char *error) {
  // Called by the reference code on fatal errors. There is no way to unwind into the
  // caller from here, so report and exit like main.c does.
  fprintf(stderr, "zelda3ref Die: %s\n", error);
  exit(1);
}

const uint8 *g_asset_ptrs[kNumberOfAssets];
uint32 g_asset_sizes[kNumberOfAssets];

// Same as main.c LoadAssets(), reading from an explicit path and returning an error
// instead of exiting.
static bool ZrefLoadAssets(const char *path) {
  size_t length = 0;
  uint8 *data = ReadWholeFile(path, &length);
  if (!data) {
    snprintf(g_zref_error, sizeof(g_zref_error), "Failed to read %s", path);
    return false;
  }
  static const char kAssetsSig[] = { kAssets_Sig };
  if (length < 16 + 32 + 32 + 8 + kNumberOfAssets * 4 ||
      memcmp(data, kAssetsSig, 48) != 0 ||
      *(uint32*)(data + 80) != kNumberOfAssets) {
    snprintf(g_zref_error, sizeof(g_zref_error), "Invalid assets file");
    return false;
  }
  uint32 offset = 88 + kNumberOfAssets * 4 + *(uint32 *)(data + 84);
  for (size_t i = 0; i < kNumberOfAssets; i++) {
    uint32 size = *(uint32 *)(data + 88 + i * 4);
    offset = (offset + 3) & ~3;
    if ((uint64)offset + size > length) {
      snprintf(g_zref_error, sizeof(g_zref_error), "Assets file corruption");
      return false;
    }
    g_asset_sizes[i] = size;
    g_asset_ptrs[i] = data + offset;
    offset += size;
  }
  if (g_config.features0 & kFeatures0_DimFlashes) {  // patch dungeon floor palettes
    kPalette_DungBgMain[0x484] = 0x70;
    kPalette_DungBgMain[0x485] = 0x95;
    kPalette_DungBgMain[0x486] = 0x57;
  }
  return true;
}

// From main.c.
MemBlk FindInAssetArray(int asset, int idx) {
  return FindIndexInMemblk((MemBlk) { g_asset_ptrs[asset], g_asset_sizes[asset] }, idx);
}

// main.c guards the SPC player with the SDL audio-thread mutex. The harness renders no
// audio and runs single-threaded, so there is nothing to lock.
void ZeldaApuLock() {}
void ZeldaApuUnlock() {}

// Initializes the engine with default config (no zelda3.ini => all enhancements off).
// Returns 0 on success, otherwise see zref_last_error().
ZREF_API int zref_init(const char *assets_path) {
  memset(&g_config, 0, sizeof(g_config));
  g_config.msuvolume = 100;
  if (!ZrefLoadAssets(assets_path))
    return 1;
  ZeldaInitialize();
  g_wanted_zelda_features = g_config.features0;
  ZeldaSetLanguage(g_config.language);
  return 0;
}

ZREF_API const char *zref_last_error(void) { return g_zref_error; }

// Runs one frame with the given joypad state (same bit layout as ZeldaRunFrame).
// Returns 1 while a replay is feeding the inputs.
ZREF_API int zref_run_frame(int input_state) { return ZeldaRunFrame(input_state); }

// Loads saves/ref/<kReferenceSaves[chapter]> from |ref_root| through the reference's own
// SaveLoadSlot (cmd 1 = load the state at the end of the chapter, 2 = replay the chapter).
ZREF_API void zref_load_ref_save(const char *ref_root, int cmd, int chapter) {
  char cwd[1024];
  _getcwd(cwd, sizeof(cwd));
  _chdir(ref_root);
  SaveLoadSlot(cmd, 256 + chapter);
  _chdir(cwd);
}

// Loads <dir>/saves/save<slot>.sav (a state saved from the game with Shift+F<slot>).
ZREF_API void zref_load_slot(const char *dir, int slot) {
  char cwd[1024];
  _getcwd(cwd, sizeof(cwd));
  _chdir(dir);
  SaveLoadSlot(1, slot);
  _chdir(cwd);
}

// Widescreen like main.c: extra columns on each side (+ the features the config parser adds with them).
ZREF_API void zref_set_widescreen(int extra) {
  g_zenv.ppu->extraLeftRight = extra < kPpuExtraLeftRight ? extra : kPpuExtraLeftRight;
  if (extra)
    g_wanted_zelda_features |= kFeatures0_ExtendScreen64 | kFeatures0_WidescreenVisualFixes;
}

ZREF_API uint8 *zref_ram(void) { return g_zenv.ram; }
ZREF_API int zref_ram_size(void) { return 0x20000; }
ZREF_API uint8 *zref_sram(void) { return g_zenv.sram; }
ZREF_API uint16 *zref_vram(void) { return g_zenv.vram; }
ZREF_API uint16 *zref_cgram(void) { return g_zenv.ppu->cgram; }
ZREF_API uint16 *zref_oam(void) { return g_zenv.ppu->oam; }
ZREF_API int zref_frame_counter(void) { return frame_ctr_dbg; }

void zref_watch_install(uint8 *ram, int addr, const int *frame, int from_frame);
// Hardware write watchpoint on ram[addr] (see zref_watch.c); prints the writing C function and callers.
ZREF_API void zref_watch(int addr, int from_frame) { zref_watch_install(g_zenv.ram, addr, &frame_ctr_dbg, from_frame); }

// Renders the current frame into a 256x224 (or larger) 32-bit BGRX buffer.
ZREF_API void zref_draw_frame(uint8 *pixels, int pitch, int render_flags) {
  ZeldaDrawPpuFrame(pixels, pitch, render_flags);
}
