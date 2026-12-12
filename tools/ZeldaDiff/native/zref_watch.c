// Hardware write watchpoint on the reference engine's RAM: prints which C function (and its callers)
// wrote a given WRAM address. Kept apart from zref_api.c because windows.h clashes with zelda3's types.
#include <windows.h>
#include <dbghelp.h>
#include <stdio.h>

static unsigned char *g_addr;
static unsigned char *g_ram_base;
static const int *g_frame;
static int g_from_frame;

static void PrintFrame(HANDLE proc, DWORD64 pc, int depth) {
  char buf[sizeof(SYMBOL_INFO) + 256];
  SYMBOL_INFO *si = (SYMBOL_INFO *)buf;
  si->SizeOfStruct = sizeof(SYMBOL_INFO);
  si->MaxNameLen = 255;
  DWORD64 disp = 0;
  IMAGEHLP_LINE64 line = { sizeof(line) };
  DWORD ldisp = 0;
  const char *name = SymFromAddr(proc, pc, &disp, si) ? si->Name : "?";
  int ln = SymGetLineFromAddr64(proc, pc, &ldisp, &line) ? (int)line.LineNumber : 0;
  const char *file = ln ? strrchr(line.FileName, '\\') : NULL;
  printf("%s%s (%s:%d)\n", depth ? "      <- " : "", name, file ? file + 1 : "?", ln);
}

static LONG CALLBACK WatchHandler(EXCEPTION_POINTERS *e) {
  if (e->ExceptionRecord->ExceptionCode != EXCEPTION_SINGLE_STEP || !(e->ContextRecord->Dr6 & 1))
    return EXCEPTION_CONTINUE_SEARCH;
  e->ContextRecord->Dr6 = 0;
  if (*g_frame < g_from_frame)
    return EXCEPTION_CONTINUE_EXECUTION;
  HANDLE proc = GetCurrentProcess();
  printf("[ref watch] frame %d: 0x%X <- %02X by ", *g_frame, (int)(g_addr - g_ram_base), *g_addr);
  CONTEXT ctx = *e->ContextRecord;
  STACKFRAME64 sf = { 0 };
  sf.AddrPC.Offset = ctx.Rip; sf.AddrPC.Mode = AddrModeFlat;
  sf.AddrFrame.Offset = ctx.Rbp; sf.AddrFrame.Mode = AddrModeFlat;
  sf.AddrStack.Offset = ctx.Rsp; sf.AddrStack.Mode = AddrModeFlat;
  for (int i = 0; i < 6; i++) {
    if (!StackWalk64(IMAGE_FILE_MACHINE_AMD64, proc, GetCurrentThread(), &sf, &ctx, NULL,
                     SymFunctionTableAccess64, SymGetModuleBase64, NULL) || !sf.AddrPC.Offset)
      break;
    PrintFrame(proc, sf.AddrPC.Offset, i);
  }
  fflush(stdout);
  return EXCEPTION_CONTINUE_EXECUTION;
}

// Watches writes to ram[addr] (1 byte) on the calling thread, reporting from frame |from_frame| on.
void zref_watch_install(unsigned char *ram, int addr, const int *frame, int from_frame) {
  static int inited;
  if (!inited) {
    SymSetOptions(SYMOPT_LOAD_LINES | SYMOPT_UNDNAME | SYMOPT_DEFERRED_LOADS);
    SymInitialize(GetCurrentProcess(), NULL, TRUE);
    AddVectoredExceptionHandler(1, WatchHandler);
    inited = 1;
  }
  g_ram_base = ram;
  g_addr = ram + addr;
  g_frame = frame;
  g_from_frame = from_frame;
  CONTEXT c = { 0 };
  c.ContextFlags = CONTEXT_DEBUG_REGISTERS;
  HANDLE t = GetCurrentThread();
  GetThreadContext(t, &c);
  c.Dr0 = (DWORD64)g_addr;
  c.Dr7 = (c.Dr7 & ~0xF0003ull) | 1 | (1 << 16);  // L0 enable, RW0 = write, LEN0 = 1 byte
  SetThreadContext(t, &c);
}
