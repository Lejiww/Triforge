// What the generated cpu.c (gen_cpu.py) asks romref_api.c: the hooks' addresses in the ROM being run.
#pragma once
#include <stdint.h>

// The USA address of this version's hook at addr (addr itself when it is not a moved hook).
uint32_t RomRefToUsa(uint32_t addr);
// Where the USA address addr (a hook's jump target or table) is in this version.
uint32_t RomRefFromUsa(uint32_t addr);
// A BRK at addr that no hook handles: the run stops there with an error.
void RomRefUnknownHook(uint32_t addr);
// A write of the CPU (before it is done): reported when it is the WRAM address watched.
void RomRefOnWrite(uint32_t addr, uint8_t value);
