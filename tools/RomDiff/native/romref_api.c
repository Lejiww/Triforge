// romref.dll: zelda3's SNES emulator, headless, running an original ROM of the game frame by frame beside the C#
// port, as zelda3's own verification does for the USA ROM (src/zelda_cpu_infra.c). It knows no version: RomDiff
// gives it the ROM already patched for that version (Versions/*.cs) and the table of its hook addresses.
//
// Hooks: zelda3's PatchRom puts BRKs where the original code reads undefined values; snes/cpu.c runs them by their
// USA address. The generated cpu.c (gen_cpu.py) asks RomRefToUsa which USA hook a BRK of this version is, and
// RomRefFromUsa where a hook's USA jump target or table is in this version.
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "snes/snes.h"
#include "snes/cpu.h"
#include "snes/dma.h"
#include "snes/snes_regs.h"
#include "romref_api.h"

#define ROMREF_API __declspec(dllexport)
#define WORD(x) (*(uint16_t *)&(x))

enum {
  kReset = 0x008000,             // Reset: the code went wrong
  kMaxInstructions = 20000000,   // one loop never takes that many: the code ran away
};

// Where a frame's parts start and end in the version's code (romref_set_frame_places; the USA's by default).
static uint32_t kMainLoopWait = 0x008034;      // MainGameLoop, waiting for the NMI
static uint32_t kNmiBody = 0x0080D9;           // the NMI after its register saves
static uint32_t kNmiReturn = 0x008225;         // the NMI's end (REP #$30 before its pulls)
static uint32_t kIrqThreadReturn = 0x0082D2;   // the IRQ's end when it switched to the polyhedral thread
static uint32_t kPolyhedralThread = 0x09F81D;  // Polyhedral_RunThread

static Snes *g_snes;
static uint8_t *g_rom;
static char g_error[512];

// ---------------------------------------------------------------- the hooks' addresses

// Two tables, so that a hook's place and another hook's jump target never mix: the BRKs' places (sites) and the
// addresses their code jumps to or reads (targets).
typedef struct { uint32_t usa, here; } AddressMove;
typedef struct { AddressMove *moves; int count; } AddressTable;
static AddressTable g_sites, g_targets;

static void SetTable(AddressTable *t, const uint32_t *usa, const uint32_t *here, int n) {
  free(t->moves);
  t->moves = malloc(sizeof(AddressMove) * (n ? n : 1));
  for (int i = 0; i < n; i++)
    t->moves[i] = (AddressMove){ usa[i], here[i] };
  t->count = n;
}

// Banks 80-FF mirror 00-7F (the version may run its code there): the tables know the low banks.
static uint32_t Unmirrored(uint32_t addr) { return addr & 0x7fffff; }

uint32_t RomRefToUsa(uint32_t addr) {
  addr = Unmirrored(addr);
  for (int i = 0; i < g_sites.count; i++)
    if (g_sites.moves[i].here == addr) return g_sites.moves[i].usa;
  return addr;
}

uint32_t RomRefFromUsa(uint32_t addr) {
  for (int i = 0; i < g_targets.count; i++)
    if (g_targets.moves[i].usa == addr) return g_targets.moves[i].here;
  return addr;
}

void RomRefUnknownHook(uint32_t addr) {
  snprintf(g_error, sizeof(g_error), "A BRK at %06X that no hook handles (a patch or a hook's place is wrong)", addr);
  g_snes->cpu->stopped = true;
}

// cpu.c calls it when an RTS reaches a breakpoint set by C calling the ROM's code: never done here.
void HookedFunctionRts(int is_long) { (void)is_long; }

// ---------------------------------------------------------------- the API

ROMREF_API int romref_init(const uint8_t *rom, int size, uint8_t *ram) {
  g_rom = malloc(size);
  memcpy(g_rom, rom, size);
  g_snes = snes_init(ram);
  if (!snes_loadRom(g_snes, g_rom, size)) {
    snprintf(g_error, sizeof(g_error), "The emulator does not take this ROM");
    return 1;
  }
  snes_reset(g_snes, true);
  return 0;
}

ROMREF_API void romref_set_hooks(const uint32_t *usa, const uint32_t *here, int n) { SetTable(&g_sites, usa, here, n); }
ROMREF_API void romref_set_targets(const uint32_t *usa, const uint32_t *here, int n) { SetTable(&g_targets, usa, here, n); }

ROMREF_API void romref_set_frame_places(uint32_t main_loop_wait, uint32_t nmi_body, uint32_t nmi_return,
                                        uint32_t irq_thread_return, uint32_t polyhedral_thread) {
  kMainLoopWait = main_loop_wait;
  kNmiBody = nmi_body;
  kNmiReturn = nmi_return;
  kIrqThreadReturn = irq_thread_return;
  kPolyhedralThread = polyhedral_thread;
}

ROMREF_API const char *romref_last_error(void) { return g_error; }

// An instruction trace of the frames asked (romref_trace): each instruction's address and registers.
static FILE *g_trace;

ROMREF_API void romref_trace(const char *path) {
  if (g_trace) fclose(g_trace);
  g_trace = path ? fopen(path, "a") : NULL;
}

static void TraceInstruction(Cpu *cpu) {
  fprintf(g_trace, "%02X:%04X A=%04X X=%04X Y=%04X S=%04X D=%04X B=%02X P=%02X\n", cpu->k, cpu->pc, cpu->a, cpu->x, cpu->y,
          cpu->sp, cpu->dp, cpu->db, cpu_getFlags(cpu));
}

// A WRAM address watched (romref_watch): each write of the ROM's code to it is printed with the instruction's place.
static int g_watch = -1;
static uint32_t g_instruction;   // the place of the instruction running

ROMREF_API void romref_watch(int wram_address) { g_watch = wram_address; }

static int WramAddress(uint32_t addr) {
  uint8_t bank = (addr >> 16) & 0xff;
  uint16_t a = addr & 0xffff;
  if (bank == 0x7e || bank == 0x7f) return ((bank & 1) << 16) | a;
  if ((bank & 0x7f) < 0x40 && a < 0x2000) return a;
  return -1;
}

void RomRefOnWrite(uint32_t addr, uint8_t value) {
  if (g_watch >= 0 && WramAddress(addr) == g_watch)
    printf("  rom writes %02X to %05X at %06X (frame counter %02X)\n", value, g_watch, g_instruction, g_snes->ram[0x1a]);
}

// Runs the ROM's code from where the CPU is until one of the places a frame's part ends.
static void RunToFrameBoundary(Snes *snes) {
  Cpu *cpu = snes->cpu;
  cpu->a = cpu->x = cpu->y = 0;
  cpu->e = false;
  cpu->irqWanted = cpu->nmiWanted = cpu->waiting = cpu->stopped = 0;
  cpu_setFlags(cpu, 0x30);
  for (int n = 0;; n++) {
    g_instruction = cpu->k << 16 | cpu->pc;
    if (g_trace)
      TraceInstruction(cpu);
    cpu_runOpcode(cpu);
    while (snes->dma->dmaBusy)
      dma_doDma(snes->dma);
    uint32_t pc = Unmirrored(cpu->k << 16 | cpu->pc);
    if (g_error[0] || cpu->stopped)
      return;
    if (pc == kReset) {
      snprintf(g_error, sizeof(g_error), "The ROM's code went back to its reset");
      return;
    }
    if (pc == kMainLoopWait || (pc == kPolyhedralThread && n >= 10) || pc == kNmiReturn || pc == kIrqThreadReturn)
      return;
    if (n > kMaxInstructions) {
      snprintf(g_error, sizeof(g_error), "The ROM's code ran away at %06X", pc);
      return;
    }
  }
}

static void StartAt(Cpu *cpu, uint32_t addr, uint16_t sp, uint16_t dp, uint8_t db) {
  cpu->sp = sp;
  cpu->dp = dp;
  cpu->db = db;
  cpu->k = (uint8_t)(addr >> 16);
  cpu->pc = (uint16_t)addr;
}

// zelda3's RunEmulatedSnesFrame: from reset the first time, then the polyhedral thread (run_what & 2), the main loop
// (run_what & 1) and the NMI, as the port runs them (ZeldaRtl.RunFrame).
ROMREF_API void romref_run_frame(int input_state, int run_what) {
  Snes *snes = g_snes;
  Cpu *cpu = snes->cpu;
  g_error[0] = 0;
  snes->input1->currentState = (uint16_t)input_state;
  if (cpu->k == 0 && cpu->pc == 0x8000) {
    RunToFrameBoundary(snes);
    snes->ram[0x12] = 1;
    WORD(snes->ram[0xAE0]) = 0xb280;          // (zelda3: an uninitialized variable)
    WORD(snes->ram[0xAE2]) = 0xb280 + 0x60;
  }
  if (run_what & 2) {
    StartAt(cpu, kPolyhedralThread, 0x1f3e, 0x1f00, 9);
    RunToFrameBoundary(snes);
  }
  if (run_what & 1) {
    StartAt(cpu, kMainLoopWait, 0x1ff, 0, 0);
    RunToFrameBoundary(snes);
  }
  snes_doAutoJoypad(snes);
  if (snes->ram[0xadd] == 0)
    WORD(snes->ram[0xadc]) = 0xa680;          // (zelda3: animated_tile_vram_addr uninitialized)
  snes_write(snes, DMAP0, 0x01);             // (zelda3: flag_update_hud_in_nmi reads an undefined value)
  snes_write(snes, BBAD0, 0x18);
  StartAt(cpu, kNmiBody, 0x1ff, 0, 0);
  RunToFrameBoundary(snes);
}

// The port's state was just copied in: from power-on the CPU starts at reset; a game going on (a state loaded) is
// never started over from reset, its frames run from the main loop.
ROMREF_API void romref_synced(int game_started) {
  Cpu *cpu = g_snes->cpu;
  if (!game_started)
    cpu_reset(cpu);
  else if (cpu->k == 0 && cpu->pc == 0x8000)
    StartAt(cpu, kMainLoopWait, 0x1ff, 0, 0);
}

ROMREF_API uint8_t *romref_sram(void) { return g_snes->cart->ram; }
ROMREF_API int romref_sram_size(void) { return g_snes->cart->ramSize; }
ROMREF_API uint16_t *romref_vram(void) { return g_snes->ppu->vram; }
ROMREF_API uint16_t *romref_cgram(void) { return g_snes->ppu->cgram; }
ROMREF_API uint16_t *romref_oam(void) { return g_snes->ppu->oam; }
