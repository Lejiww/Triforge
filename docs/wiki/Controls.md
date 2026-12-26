# Controls

The game is played with the twelve buttons of the Super Nintendo controller. Each button has one keyboard key and one controller input; the keyboard and every connected controller work at the same time.

## The Super Nintendo buttons

The controller column is for a controller the system recognises (Xbox, PlayStation, Switch and similar layouts), named as on an Xbox controller. The four face buttons keep their Super Nintendo *positions*: the right button is the SNES A, the bottom one the SNES B.

| SNES button | Keyboard | Controller |
|---|---|---|
| Up | `↑` | D-pad Up |
| Down | `↓` | D-pad Down |
| Left | `←` | D-pad Left |
| Right | `→` | D-pad Right |
| A | `X` | B (right button) |
| B | `Z` | A (bottom button) |
| X | `S` | Y (top button) |
| Y | `A` | X (left button) |
| L | `C` | LB |
| R | `V` | RB |
| Start | `Enter` | Start |
| Select | `Right Shift` | Back |

`Select` opens the game's options while playing and in the item menu: see [Game Options](Game-Options).

## The engine's keys

These keys belong to Triforge itself, not to a Super Nintendo button.

| Key | Does |
|---|---|
| `Esc` | Opens the pause menu: **Continue**, **Options**, **Achievements**, **Save**, then **Return to title screen** and **Quit to desktop** (both ask first: with progress not saved yet, **Save and return to title** or **Save and quit** is chosen, so pressing A again is enough; else **Back**), and **Mark this moment for bug report** ([the bug log](Troubleshooting#the-bug-log)). On a controller: a click of the right stick (R3); on one with no right stick, as the Super Nintendo's, L and R held together. |
| `C` + `V` + `Enter` + `Right Shift` | Held together: saves the game and goes straight back to the choice of the game file. On a controller: L, R, Start and Select. See [Save and quit at once](#save-and-quit-at-once). |
| `M` | Marks this moment for a bug report: see [the bug log](Troubleshooting#the-bug-log). On a controller: a click of the left stick (L3). Can be changed with the other buttons. |
| `P` | Pauses the game, and resumes it. |
| Key left of `1` | Turbo: while held, the game runs faster (x2, x4 or x8). It is the key under `Esc`: `` ` `` on a QWERTY keyboard, `²` on an AZERTY one. On when **Turbo** is on. Another key, or a controller button, can do it: [Change buttons](#in-the-options). |
| `F1` … `F10` | Loads save state 1 … 10. |
| `Shift` + `F1` … `F10` | Saves save state 1 … 10. |
| `Ctrl` + `F1` … `F10` | Replays save state 1 … 10. |
| `F11`, on a Mac `Cmd` + `G` | Saves what you see on the screen as a `.png` picture, in the `Screenshots` folder of your profile (on a Mac: `Pictures`, folder `Triforge`). Another key, or a controller button, can do it: [Change buttons](#in-the-options). |
| `Ctrl` + `R` | Resets the game to the title screen, after asking. |
| `F12` | A test aid of the engine (it plays buttons by itself). Not for play: press it again to turn it off. |

A *save state* is a copy of the whole game at one instant, apart from the three game files: see [Saves and Backups](Saves-and-Backups#save-states). Loading one, or using the turbo, makes the achievements earned afterwards not clean: see [Achievements](Achievements#clean-achievements).

Closing the window while a game is played asks first, as **Quit game** does.

With **Debug mode** on (the mod makers' tools), `F3` shows the debug overlay, `F3` + `B` the hitboxes and `Ctrl` + `I` the inspector; `F3` alone then no longer loads save state 3.

Keys act only while the game's window has the focus.

## Save and quit at once

While playing, hold **L + R + Start + Select** (LB, RB, Menu and View on an Xbox controller): the game is saved and you are back at the choice of the game file, without the title screen. It works from the item menu, the pause menu and the options too, and with other buttons if you choose them (below). In a screen of a mod, leave that screen first.

Where the game cannot be saved (Link asleep at the very start, for instance), it goes on, and after a second it asks whether to go back to the title screen without saving.

## In the menus

The pause menu, the options, the achievements and the mods' pages are driven the same way.

| Action | Keyboard | SNES button |
|---|---|---|
| Move | Arrows | Directions |
| Confirm | `Enter`, `Space` | A, or the button chosen for **Confirm** |
| Back | `Esc`, `Backspace` | B, or the button chosen for **Go back** |
| Previous / next tab | `Q` / `E` | L / R |
| Page up / down | `Page Up` / `Page Down` | Y / X |

The mouse works too: pointing chooses, a click confirms, the wheel scrolls. A direction held repeats. The SNES buttons are read through your own bindings; the keyboard keys of this table always work.

**The bottom button to confirm**, as on an Xbox or a PlayStation: options, tab CONTROLS, **Change buttons**, line **Confirm**, controller column, then press that button. The other one goes back by itself. Only the menus change (and the launcher, for that profile): the sword stays where it was.

## On a touch screen

On Android the Super Nintendo's buttons are drawn over the game: the cross on the left, A B X Y on the right, L and R above
them, Select and Start, and a button with three bars which opens the pause menu. The phone's Back does the same as that
last one. They leave the screen while a controller is connected.

In the menus, tap a line to choose it and drag the page to scroll it. In a mod's own screen, the buttons stand on both
sides of it: use them, or tap the screen itself.

Where the buttons are, their size and their opacity are options: see [Game Options](Game-Options#touch).

## The controller's stick and dead zone

Both are in the options, tab CONTROLS, group **Controller**:

- **Stick moves Link** (On by default): the left stick moves Link as the cross does.
- **Stick dead zone** (30% by default; 10% to 50%): how far a stick must be pushed before it counts. Raise it if Link moves on his own with a worn stick.

A trigger (LT, RT) counts as pressed past half of its travel.

## Several controllers

Every connected controller is read: up to four recognised controllers, and up to eight others (read by their raw buttons, axes and hats once a binding names one). They all press the same twelve buttons, so they all drive the same Link; there is no controller per player. When a direction is held on the keyboard, the controllers' directions are ignored.

## Changing the keys and buttons

The bindings are general settings of the profile, kept in its `settings.json` under `controls`. There are two ways to change them.

### In the options

Options, tab **CONTROLS**, **Change buttons** opens the buttons screen. It has one line per Super Nintendo button, then nine more, and two columns: the keyboard key and the controller input.

| Line | What it is |
|---|---|
| **Pause menu** | One input, or up to four held together |
| **Save and quit** | Two to four inputs held together |
| **Turbo** | The game runs faster while it is held: one input, or up to four together. The key left of `1` until you choose another |
| **Save state** | Keeps the exact moment you are at, in a place of its own: the states of `F1` to `F10` stay as they are. One input, or up to four together; nothing until you choose |
| **Load state** | Goes back to the moment kept with **Save state** |
| **Screenshot** | Saves what you see as a picture. `F11` until you choose another |
| **Mark a bug** | One input, or two to four held together |
| **Confirm**, **Go back** | In the menus only: the game keeps its own buttons |

1. Choose a line and a column (`←` `→`), then confirm.
2. Press the new key, or the new input on any controller. `Esc` cancels, and so does waiting six seconds. For the pause menu, save and quit, and the four lines after them, hold the inputs you want together, then let go.
3. If another button had that input, the two are swapped and the screen says so.

`Delete` or Y clears the chosen cell. The last line, **Restore every button…**, asks first, then gives every line its first keys and controller inputs back. Cleared, **Save and quit** and the four lines after it do nothing any more, and **Confirm** or **Go back** is as in the game again. A key the game keeps for itself is refused with the reason: `Esc`, `F1` to `F10` and `F12`, `P` (pause), the keys chosen for the turbo and the screenshots, and `Ctrl`. The same inputs cannot do two things.

When the screen is wide enough, the Super Nintendo controller is drawn beside the lines: the chosen button glows on it, and a button held lights up, so a press shows which button it is.

### By hand, in settings.json

Close the game first: it writes `settings.json` again when its options close.

| Entry of `controls` | Content | Default |
|---|---|---|
| `keyboard` | Twelve key names separated by commas, in the order Up, Down, Left, Right, Select, Start, A, B, X, Y, L, R | `Up, Down, Left, Right, Right Shift, Return, x, z, s, a, c, v` |
| `gamepad` | Twelve controller input names, same order | `DpadUp, DpadDown, DpadLeft, DpadRight, Back, Start, B, A, Y, X, Lb, Rb` |
| `keyboardMenu` | The pause menu's key, or two to four keys held together written `A & B`. `Esc` always opens it too | `Escape` |
| `gamepadMenu` | The pause menu's controller input, or two to four held together | `R3` |
| `keyboardSaveQuit`, `gamepadSaveQuit` | Save and quit: two to four inputs held together, written the same way; `none` for nothing | L, R, Start and Select, wherever they are |
| `keyboardTurbo`, `gamepadTurbo` | The turbo: one input, or two to four held together; `none` for nothing | The key left of `1` |
| `keyboardSaveState`, `gamepadSaveState`, `keyboardLoadState`, `gamepadLoadState` | Your own save state, kept and gone back to, written the same way | Nothing |
| `keyboardScreenshot`, `gamepadScreenshot` | The picture of the screen, written the same way | `F11` |
| `keyboardInMenus`, `gamepadInMenus` | What confirms and what goes back in the menus, in that order, separated by a comma (`A, B`) | The game's A and B |

An empty entry means the defaults. An empty or unknown name between two commas leaves that button with no input.

Controller input names:

| Names | Input |
|---|---|
| `A`, `B`, `X`, `Y`, `Back`, `Guide`, `Start` | Buttons |
| `Lb`, `Rb`, `L2`, `R2` | Shoulders and triggers |
| `L3`, `R3` | Stick clicks |
| `DpadUp`, `DpadDown`, `DpadLeft`, `DpadRight` | D-pad |
| `LsUp`, `LsDown`, `LsLeft`, `LsRight`, `RsUp`, `RsDown`, `RsLeft`, `RsRight` | A stick pushed one way |
| `Joy Button 0`, `Joy Axis 1+`, `Joy Axis 1-`, `Joy Hat 0 Up` | A controller the system does not recognise: a button, an axis pushed one way, a hat direction (numbers from 0) |

Key names are a letter or a digit (`x`, `7`), `F1` … `F24`, `Keypad 0` … `Keypad 9`, or a name such as `Up`, `Return`, `Space`, `Tab`, `Left Shift`, `Right Shift`, `Left Ctrl`, `Right Ctrl`.

The keys of [the engine](#the-engines-keys) (`Esc`, `P`, `F1` … `F12`, the turbo key, `Ctrl`) keep their own function: do not give them to a button.

## Playing online

In a game played together, `T` (or L3 on a controller) opens the chat. It belongs to the Multiplayer mod: see [Playing Online](Playing-Online#the-chat).
