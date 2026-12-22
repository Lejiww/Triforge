# Triforge on Android

`src/Triforge.Android` is one app holding the launcher and the game. It is not in `Triforge.sln`: it needs .NET's Android
workload (`dotnet workload install android`, .NET 11) and the Android SDK.

```sh
dotnet build src/Triforge.Android "-p:AndroidSdkDirectory=C:\Program Files (x86)\Android\android-sdk"
adb install -r src/Triforge.Android/bin/Debug/net11.0-android/io.github.lejiww.triforge-Signed.apk
```

The release's apk is made by `tools/package-release.sh` (`<version> android` for it alone).

## How it is made

- **The same sources.** The game is `src/Triforge`'s files, compiled again for MonoGame's Android library (its program,
  `Program.cs`, left out), over the same libraries as on a computer. The launcher is `src/Triforge.Launcher`'s model,
  bridge and page (`LauncherCore/`, a library apart), without its Photino window. The app's assembly is named
  `Triforge`: the libraries open their internals to that name.
- **Two processes.** `LauncherActivity` (the page in the system's web view) and `GameActivity` (process `:game`), which
  ends with the game: every game starts afresh, as the program does on a computer.
- **What depends on the system** goes through two types of the launcher: `GameSystem` (starting the game, running its
  work without a window, opening a folder or an address) and `ILauncherWindow` (messages, file dialogs). The app gives
  its own of each. A phone's file chooser gives a document, not a file: it is copied to the app's cache first, and
  a file to save is written there, then to the document (`Saved`).
- **The program's work without a window** (`--settings-export`, `--settings-set`, `--install-mods`) is
  `Triforge.Host.ProgramRun`, called in the launcher's process.
- **The files.** The app's own folder is `AppContext.BaseDirectory`: `Profiles/`, `LauncherData/` are there. What the
  game opens as files (`Content/Map`, `Content/Sounds`, the licenses...) is copied there from the apk at the first start
  of each installed version (`TriforgeApp.PutFiles`). An error that stops the app is written in its `crash.log`.
- **The shaders** are MonoGame's for OpenGL, corrected as they are read (`EsContent`): highest precision, and OpenGL
  ES's name for the extension of `tex2Dgrad`. A shader OpenGL ES refuses stops the picture: after changing a `.fx`,
  look at its effect in the emulator.
- **Touch**: `Triforge.Presentation.Input.TouchPad`, a SNES controller drawn over the game, gone while a real one is
  connected.
- **Leaving**: a game has no window to close there. `TriforgeEngine.Ended` closes the screen once everything is saved.
- Not there: the GD Editor, the server, the dev panel, the filmed title screens and the options' live pictures (both
  made by a second game run hidden).

## Trying it

The emulator without a window, on the computer's graphics card (the software renderer is far too slow for the HD effects):

```sh
emulator -avd NAME -no-window -no-audio -gpu host
adb exec-out screencap -p > screen.png
```

A debug build may be looked into: `adb shell run-as io.github.lejiww.triforge ls files`, and its launcher takes the
launch arguments of the tests from its intent (`args`).
