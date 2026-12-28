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
  connected. The player's choices (`EngineSettings.Touch`: when it shows, opacity, size, places, cross under the thumb,
  vibration, fast-forward) are the TOUCH tab of the options, on Android only (`GameSettings.kOnlyOnTouch`; what means
  nothing there is in `kNotOnTouch`). The places are moved in `TouchLayoutScreen`.
- **Held upright** (`Upright`): the picture along the top, the pad along the foot, the panel between them. `GameActivity`
  asks the system for the orientation the player chose (`Display.ScreensChosen`); the picture takes its new shape when
  the window did (`Display.Turned`).
- **The panel** (`Host/SidePanel`, drawn by `Host/Panel`): the hearts, the counters, the items, the map, drawn into a picture
  of its own fifteen times a second. It only reads the game, but for an item touched. The items (`PanelItems`) are in a
  grid of as large cells as the page allows, each bottle and each mod's item in its own, on several pages when they would get smaller than a finger (`kFinger`); the Real world map and the Parchment are the game's map
  shader with a view of its own (`ShaderPipeline.PanelMap`), the other two the game's flat picture. A dungeon's
  floors are drawn from the tiles of the game's own dungeon map (`Messaging.DungeonFloorTiles`). While it shows, the game's HUD is
  left out of the picture (`IHostServices.HudAway`), its tilemap put back after each frame, and with it what is drawn on its
  pieces (a mod's item on Y, the hearts past twenty); what a mod draws elsewhere on the HUD stays in the picture.
- **The panel's map** has three buttons at its right (`PanelPainter.Zooms`): nearer, further, the whole world. The step is kept
  in `Display.PanelMapZoom`, and the map glides to it (`PanelPainter.Glide`, drawn at each picture meanwhile). A dungeon's page has none.
- **A menu on the panel** (`Host/Panel/PanelMenus`, `UiScreens.Beside`): its third page is a mod's screen from `ModContext.AddMenu`, HD or
  described, or the achievements, made as the options make it and not changed for it. It lives beside the game, not over it: it is
  updated after the game's frames, gets the finger and no key of its own, and a screen it opens stays there unless it needs the
  keyboard. As such a screen expects a game that is paused, an HD one is made anew when Link has a new item or opened something, but
  not within 20 seconds of a touch on it. Where the page would be too low for a mod's full layout (a phone held upright), it takes the
  place of the hearts and the counters, and those are drawn over the game again (`PanelPainter.HasStatus`).
- **The surface kept** (`KeptSurface`): MonoGame makes its surface again at each turn of the phone, and draws on nothing for good when
  the system refuses it once. A few times a second the game's activity looks whether there is one, of its view's size, and asks for it again.
- **A second screen** (`SecondDisplay`): a `Presentation` that never takes the keys, holding a surface. The game's thread draws the
  panel's picture there with the game's own GL context, made current on that surface for the time of one quad. Nothing in Android tells
  a built-in screen from a television: the device's or the screen's name does (`SecondDisplay.BuiltIn`), to be completed
  with the consoles to come.
- **The screens under a finger**: the engine's own (`UiScreen.TouchSized`) are drawn bigger, with no pad, and a Back button
  (`TouchBack`); a tap is a click, a drag scrolls. A mod's own screen (`ModHdScreen`) is drawn the same way when it says
  `MadeForTouch`; else it was made for keys and a pointer: it is drawn between two columns of buttons
  (`TouchPad.Column`), or above the pad on a phone held upright, where the pad stays as it is in the game (`TouchPad.Room`: the
  part of the window the screen has), and a tap or a drag in it is a click or the wheel. With `KeepsGameButtons`, and for the
  retro screens, the pad stays over them as it is over the game.
- **A phone on this PC**: `--TF_TOUCH=DENSITY` draws and reads the touch screen as on a phone of that density (a phone of
  2772x1272 at half its size: `1.9375` in a window of 1386x636), `--TF_FINGER="FRAME:X,Y;FROM-TO:X,Y>X2,Y2"` touches it, and
  `--TF_GLYPHS=xbox` with them is a phone with a controller connected. A window higher than wide is a phone held upright.
  `--TF_SECONDSCREEN=1240x1080` with a `TF_SHOT` run saves what a second screen of that size shows beside each picture;
  `"1240x1080;1290:260,655"` taps it there at that frame, `1290:260,655>260,300` drags.
- **The launcher's page on a phone**: `ui/phone.js` (its pages) and `ui/phone.css` (`html.android`), put in the page by
  `Assets.Page(phone: true)` and in no other system's. The state, the words and what the buttons do stay `app.js`'s. One
  column, nothing scrolls sideways: the four pages in a bar at the foot (at the left when the screen is wider than high), a
  page opened from another has its way back at the top (`phOpen`, `phBack`: the phone's Back too), a choice comes up from the
  bottom (`phSheet`). The app gives the page the system bar's height (`--sb`).
- **The files, for the player**: `FilesProvider` shows the profiles, and nothing else, in the phone's Files app.
- **Files from the other apps**: `OpenActivity` ("Open with", "Share"; content addresses only) copies them in the app's cache and
  leaves them to the launcher, brought in front as the icon does it: a game being played stays on top and takes them itself
  (docs/dev/launcher.md, "Files opened with Triforge"). In the game, `Game.Ui.Files` shows the phone's own screens
  (`GameActivity.Files`).
- **The icon**: `python tools/scripts/make_android_icon.py` (an adaptive icon: background, foreground, monochrome).
- **Leaving**: a game has no window to close there. `TriforgeEngine.Ended` closes the screen once everything is saved.
- Not there: the GD Editor, the server, the dev panel, the filmed title screens and the options' live pictures (both
  made by a second game run hidden).

## Trying it

The emulator without a window, on the computer's graphics card (the software renderer is far too slow for the HD effects):

```sh
emulator -avd NAME -no-window -no-audio -gpu host
adb exec-out screencap -p > screen.png
```

A phone's shape is given to it with `adb shell wm size 1272x2772` and `wm density 620` (`reset` puts them back).

With the published app already there, build another beside it: `-p:ApplicationId=io.github.lejiww.triforge.trial` (and another
`FilesProvider.Authority` for that build); `-read-only` on the emulator's command line leaves it as it was.

A debug build may be looked into: `adb shell run-as io.github.lejiww.triforge ls files`, and its launcher takes the
launch arguments of the tests from its intent (`args`), and those of a game to start at once (`game`): a profile put in
`files/Profiles` with the Probe mod plays as `play.sh` does here, `am start -S -n .../...LauncherActivity --esa game
"--profile,<folder>,--assets,<data>,--TF_NOAUDIO=1,--PROBE=..."` (a comma inside a value: `\,`; the whole quoted for the phone's shell).
