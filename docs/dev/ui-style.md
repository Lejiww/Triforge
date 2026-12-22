# The Triforge look (every interface)

Decided with the owner on 2026-11-14: every interface of Triforge (the launcher, the map editor, the game's engine
menus, the dev panel) follows one reference picture exactly (the owner's 1.png: an options screen in flat warm browns).
Colours measured on that picture.

## Colours
| Token | Colour | Where |
|---|---|---|
| bar | `#B28C57` | the tab bar along the top |
| bar text | `#301600` | its tabs not chosen (bold serif) |
| tab on | `#583B1D` | the tab chosen (white text) |
| page | `#21190F` | behind everything |
| panel | `#231B11` | panels (the help panel), framed `#3E3121` 2 px |
| row | `#3B2E1F` | a setting row's label part |
| value | `#1F1913` | a row's value part (right half), 2 px inside the row |
| row hover / chosen | `#5C4629` | the row under the mouse, the row chosen |
| chosen bar | `#F2A52B` | a 4 px bar at the chosen row's left |
| chosen value | `#F2A52B` fill, text `#1A1313` bold | the chosen row's value, ringed `#FFF5ED` 3 px outside, `#1C191C` 3 px inside |
| case on | `#574126`, text `#FFF6DB` bold | two cases side by side (Off \| On, TV \| Handheld): the one in use |
| case off | value colour, text `#B7B09D` | the other |
| text | `#FFFBE9` | labels; muted `#B7B09D` |
| arrows | `#A29D85` | the ◂ ▸ of a value with steps |
| section | `#F6AC32` bold serif, then a 2 px line `#3F362D` to the right | a group's title |
| help | title `#D8D0C2` serif, text `#D2CABE`; a note: a 3 px bar `#BDA373` at its left | the help panel |
| warning | `#F6AC32` with a ◆ | "restart needed" |
| scroll | thumb `#DDB273`, track `#140D06`, 6 px | scroll bars |

## Shapes
Everything square (no rounded corner) and flat (no soft shadow, no gradient). Rows 50 px high, 4 px apart, the label
part about half the width. Hover: the row lighter (`#5C4629`); focus and the chosen thing: the white ring.

## Engine menus: rules
- Hints and key signs follow the device used last (`Input/InputDevice.cs`: keyboard, Xbox, PlayStation, Nintendo,
  from the controller's name); `UiPainter.Hints` draws key caps or the bound controller button of each action
  (`ControllerGlyph`, `Glyph`). `--TF_GLYPHS=keyboard|xbox|playstation|nintendo` forces one in tests.
- Menu text size (Video, Menus: 100/115/130 %) is `UiPainter.TextZoom`, for screens only (never the HUD); every
  layout measures text (`LineHeight`, `Measure`, `Wrap`) instead of fixed heights. Check at 1280x800 and 130 %.
- Questions (`ConfirmScreen`): panel, section-colour title, rows; No/Back chosen first, the first 0.25 s of input
  ignored; a timed one (Keep this display?) answers No by itself. The pause menu's two exits ask the same way.
- Options rows: a gold square for a choice that is not the original game's, dependent lines indented and greyed
  while their parent is off, read-only lines without arrows, the active case of two underlined in gold. The help
  never cuts its text: the preview shrinks, then the text goes small, then the preview goes. An HD effect's preview is
  live (marked LIVE): a moment of the game (Game/ScenePicture) drawn with the current settings by the program's own
  renderer (Host/PreviewScenes), made once by a hidden run of the game (--TF_PREVIEWSCENE, SceneMaker) and kept in
  saves/previews until the build or the game data change.
- Every sub-screen says where it is (`Options › Mods › name`, `Options › Buttons`) and Back keeps the focus.

## Fonts
Titles and tabs: a bold serif (Fraunces without its soft and wonky axes). Text: a rounded sans (Nunito).

## Where
- Launcher: `src/Triforge.Launcher/ui/app.css`, its last section "THE TRIFORGE LOOK" (done 2026-11-14).
- Engine menus (done 2026-11-14): `src/Triforge.Presentation/Ui/UiTheme.cs` (the colours), `UiPainter` (flat background,
  square shapes, `Ringed`, `Triangle`), `OptionsScreen` (tab bar, rows, two cases, help), `PauseScreen`; titles in
  Fraunces (`Content/Fonts/LoadingTitle.spritefont`, OFL beside it), text in Inter. Check: `TF_OPEN=options` / `pause:N`.
- Map editor: since 2026-11-16 (its overhaul, the owner's choice) the launcher's "Evening" instead (plum, honey, cream,
  rounded): `src/Triforge.Editor/Theme.axaml`, `Views/Ui.cs`, `Program.cs` (docs/dev/editor.md, Layout).
- Dev panel (`src/Triforge.DevPanel`, WPF): the same colours in App.xaml; the title bar is the gold bar (#B28C57, dark text), the state pill a #583B1D case; titles in "Triforge Serif" (`Assets/Fonts/TriforgeSerif.ttf`, a fixed instance of Fraunces, renamed as its OFL asks: WPF does not read the variable font); square corners.
