@echo off
rem Builds zelda3ref.dll (the untouched zelda3 C reference engine, headless) for ZeldaDiff.
rem Usage: build.bat [path-to-zelda3-reference]   (default: <repo>\external\zelda3-reference)
setlocal
set "HERE=%~dp0"
set "REF=%~1"
if "%REF%"=="" set "REF=%HERE%..\..\..\external\zelda3-reference"
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
for /f "usebackq delims=" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VS=%%i"
if "%VS%"=="" (echo ERROR: MSVC x64 tools not found & exit /b 1)
call "%VS%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
set "OUT=%HERE%out"
if not exist "%OUT%" mkdir "%OUT%"
set SRC=
for %%f in (ancilla attract audio dungeon ending hud load_gfx messaging misc nmi overlord overworld player player_oam poly select_file spc_player sprite sprite_main tagalong tile_detect util zelda_cpu_infra zelda_rtl) do call set SRC=%%SRC%% "%REF%\src\%%f.c"
for %%f in (apu cart cpu dma dsp input ppu snes snes_other spc tracing) do call set SRC=%%SRC%% "%REF%\snes\%%f.c"
call set SRC=%%SRC%% "%REF%\third_party\opus-1.3.1-stripped\opus_decoder_amalgam.c"
cl /nologo /LD /O2 /Zi /MD /W0 /D_CRT_SECURE_NO_WARNINGS /DNDEBUG /I"%HERE%shim" /I"%REF%" /I"%REF%\src" /Fo"%OUT%\\" /Fe"%OUT%\zelda3ref.dll" "%HERE%zref_api.c" "%HERE%zref_watch.c" %SRC% /link /DEBUG dbghelp.lib || exit /b 1
echo Built %OUT%\zelda3ref.dll
