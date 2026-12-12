@echo off
rem Builds romref.dll for RomDiff: zelda3's SNES emulator, headless (its cpu.c's hooks made version-independent).
rem Usage: build.bat [path-to-zelda3-reference]   (default: <repo>\external\zelda3-reference)
setlocal
set "HERE=%~dp0"
set "REF=%~1"
if "%REF%"=="" set "REF=%HERE%..\..\..\external\zelda3-reference"

rem the latest Visual Studio that has the C++ x64 tools (vcvars64.bat)
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
set "VCVARS="
for /f "usebackq delims=" %%i in (`"%VSWHERE%" -all -products * -property installationPath`) do (
  if exist "%%i\VC\Auxiliary\Build\vcvars64.bat" set "VCVARS=%%i\VC\Auxiliary\Build\vcvars64.bat"
)
if "%VCVARS%"=="" (echo ERROR: no Visual Studio with the C++ x64 tools ^(vcvars64.bat^) & exit /b 1)
call "%VCVARS%" >nul || exit /b 1

set "OUT=%HERE%out"
if not exist "%OUT%" mkdir "%OUT%"
python "%HERE%gen_cpu.py" "%REF%" "%OUT%\cpu.c" || exit /b 1
set SRC=
for %%f in (apu cart dma dsp input ppu snes snes_other spc tracing) do call set SRC=%%SRC%% "%REF%\snes\%%f.c"
cl /nologo /LD /O2 /Zi /MD /W0 /D_CRT_SECURE_NO_WARNINGS /DNDEBUG /I"%HERE%." /I"%REF%" /I"%REF%\snes" /Fo"%OUT%\\" /Fe"%OUT%\romref.dll" "%HERE%romref_api.c" "%OUT%\cpu.c" %SRC% || exit /b 1
echo Built %OUT%\romref.dll
