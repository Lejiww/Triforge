# Game options

Every option of the game, tab by tab, as the options menu shows them: what each one does, its choices and the choice it has in a new profile.

## Where the options are changed

**In the game**, the options screen opens in four ways:

- the pause menu (`Esc`), then **Options**;
- the `Select` button while playing, and in the item menu;
- **OPTIONS** on the file select screen.

| Input | Does |
|---|---|
| `↑` `↓` | Choose an option |
| `←` `→` | Change it |
| `Enter` or A | Next choice, or run the line's action |
| `Q` `E`, or L R | Previous / next tab |
| `Page Up` `Page Down`, or Y X | A page up / down |
| `Delete` or Y | Clear (on the buttons screen) |
| `Esc`, `Backspace` or B | Back (the options are written when the screen closes) |
| Mouse | Click a tab, a line or its arrows; the wheel scrolls |

The hints at the bottom show the keys of the keyboard, or the buttons of the controller used last (Xbox, PlayStation or Nintendo).

The left side lists the options: a small gold square marks an option whose choice is not the original game's, an option that only works with another one is indented under it and greyed out while that one is off, and a line that only shows something (**Play time**) has no arrows. The right side shows the help of the chosen option, above it for an HD effect a live picture of the game showing it (Lake Hylia for the water, a palace hall for the lights, Kakariko Village outdoors, the Village of Outcasts for the Dark World, the world map for the map) that changes as soon as the option changes, **Original game: …** or **Changed: the original game has …**, what it needs when it is greyed out, and when the change applies. The first time the options open, these pictures take a few seconds to get ready: the game makes them once from its own data, in the background, and keeps them until the game data change. A count at the bottom right says how many changes wait for the next start. Every option **applies at once**, except **Sound quality**, which is taken at the next start of the game (marked ◆).

**In the launcher**, open a profile and choose its **Game options** tab. It has the same options, read from the game itself, under the tabs **Video**, **HD effects**, **Audio**, **Controls**, **System** and **New games** (the game's GAME FILE tab). A dot beside an option means its choice is not the original game's. The lines that only show something or open a screen of their own (**Play time**, **Hair color**) and the MODS tab are in the game only. A profile that is being played is changed in the game, not in the launcher.

## The original game's choice

Triforge starts as the Super Nintendo game plays: every option that changes how the game plays is off. Each option has an *original game's choice*: the one that matches the Super Nintendo game.

- In the game, the last line of each tab, **Original game settings**, shows **Restore n…** (n: the options of the tab that differ). It lists them and asks first, then puts them back to the original game's choice; it shows **As the original** when nothing differs.
- In the launcher, **Back to the original game's** does the same for the tab shown.

Display preferences have no original choice and are kept by a reset: **Resolution**, **Render resolution**, **Fullscreen**, **Fill screen**, **VSync** and **Achievements**.

In the tables below, a default marked `*` is not the original game's choice: a reset changes it.

## General settings and game file options

| Kind | Tabs | Stored in | Applies to |
|---|---|---|---|
| General settings | TOUCH (Android), VIDEO, HD EFFECTS, AUDIO, CONTROLS, SYSTEM | `settings.json` of the profile | Every game played with the profile |
| Game file options | GAME FILE | `saves/file1.json`, `saves/file2.json`, `saves/file3.json` of the profile | One game file each |

The GAME FILE tab shows the options of the game file being played ("These options belong to game file N."). While no game file is played (title, file select, the launcher's **New games** tab) it shows the options a new game file starts with; these are kept in `settings.json`. A game file copied or erased on the file select takes its options with it.

See [Profiles](Profiles) for what a profile is, and [Saves and Backups](Saves-and-Backups) for the files of a profile.

## GAME FILE

How the game plays. Each game file has its own choices.

### This game file

| Option | Choices | Default | What it does |
|---|---|---|---|
| Play time | (shown only) | - | The time played on this game file. It stops while the game is paused: the pause menu, the item menu and the maps. A game file begun before its time was counted shows the time since, with a plus. |
| Achievements | Off, On | On | Achievements are unlocked as this game file is played: the game's own and those of the mods. Off, nothing is unlocked and nothing pops up. See [Achievements](Achievements). |
| New game with what you won | Open | - | Makes another game file from the one you are playing. See [below](#new-game-with-what-you-won). |

#### New game with what you won

It makes a new game file with what you won in the one you are playing, which stays as it is. Three choices:

- **The story: Goes on.** The same adventure at the same point: your items, your hearts, the story and every place as it is now. Only the mods begin as in a new game file. This is for a mod that asks for one.
- **The story: Begins again.** Link wakes up in his house with your items, hearts, bottles, upgrades and rupees. The story, the dungeons, the pendants and crystals, the world and the mods begin again. The option **Keep the better item** is turned on in that game file, so his uncle does not take a better sword away from him. The story goes by what Link is given in this new game, not by what he brings along: Zelda waits in her cell, the people who give something give it again, and Agahnim's barrier holds until Link draws the Master Sword.
- **Written in.** One of the two other game files. If there is a game in it, that game is erased for good, and you are asked first.

Your achievements and the options of the game file come along. To play it: save, return to the title screen, then choose the new file.

### Items and buttons

| Option | Choices | Default | What it does |
|---|---|---|---|
| Items on L and R | Off, On | Off | L and R switch the equipped item. In the item menu, hold X, L or R to put the selected item on that button; Y plus a direction reorders the items. Both are kept with the game file. With an item on X, the map opens with Select; or give that item [a button of its own](Controls#in-the-options), and X opens the map again. To take the item off, hold the button and press B: the button does its own work again. Pressing Left until you go past the first item does it too: the box says NOT ASSIGNED. Turning the option off gives X back to the map too. |
| Hold L or R to choose | Off, On | Off | With **Items on L and R**, keep L or R down: the items show in a line, the one on Y in the middle, and the game waits. Left and right choose; Y held with left or right sorts the line. Let go of L or R to play on. A button with an item of its own uses it instead. |
| L and R: first four only | Off, On | Off | With **Items on L and R**, L and R only cycle through the first four items of the menu. |
| Show the items on L and R | Off, On | Off | With **Items on L and R**, the items put on L, R and X are shown at the top of the screen, under the one on Y (**4** in place of X, when that item has a button of its own). A button with no item shows nothing. |
| A Y beside the first item | Off, On | Off | With **Show the items on L and R**, the item on Y has its letter too, like the others. It shows while another button has an item. |
| Turn while dashing | Off, On | Off | Link can change direction while dashing with the Pegasus Boots. |
| Sword picks up items | Off, On | Off | A sword swing picks up hearts, rupees and other items lying on the ground. |
| Sword breaks pots | Off, On | Off | With the Master Sword or a better sword, a swing breaks pots. |
| The first sword too | Off, On | Off | With **Sword breaks pots**, the first sword of the game breaks them too. |
| Wide sword cut | Off, On | Off | A swing cuts three tiles of grass and bushes at once, the one in front of Link and one on each side. The pots too with **Sword breaks pots**. |
| Keep the better item | Off, On | Off | A chest or a gift never takes a better item away from Link: no wooden bow in place of the silver arrows, no shovel in place of the flute. In the original game, the last one found always replaces the other. |
| Blue Mail first | Off, On | Off | Whichever mail Link finds first is the Blue Mail, and the second one the Red Mail. In the original game, the Red Mail can be found first: the Blue Mail then gives nothing more. |
| Left-handed Link | Off, On | Off | Link always holds his sword and items in his left hand, and his shield on his right arm. In the original game, he is the mirror image of himself when he faces right, and so swaps hands. With the sword held out to the right, his shield now blocks from below instead of from above. The bow, the bug net and the shovel stay as they are: they take both hands. |
| Four bombs at once | Off, On | Off | Up to four bombs on screen at the same time (the original game allows two). |
| Big wallet | Off, On | Off | The wallet holds ten times more rupees; the counter shows the extra digit. |
| Cancel the bird's flight | Off, On | Off | While choosing where the bird flies, X cancels the trip and leaves Link where he was. |
| Automatic translation | Off, On | Off | Once Link has the Book of Mudora, A reads the ancient Hylian texts, whatever item he has equipped: the Master Sword's pedestal, the stone at the Desert Palace and the tablets of Ether and Bombos. It works just as if he used the book: the palace opens, and the tablets still ask for the Master Sword. The book stays in the item menu and works as before. |

In Parallel Worlds, X held with L or R has a use of its own inside the rooms. It works with **Items on L and R** on: hold X first, and L and R leave your item alone. Keep X without an item there, because pressing X would use it.

### The world

| Option | Choices | Default | What it does |
|---|---|---|---|
| Open world | Off, On | Off | No screen change between the areas of the Light and the Dark World: the view follows Link from one to the next. Where two areas do not look alike, the view fades out and in. Enemies move only while Link can see them. |
| Map fog | Off, On | Off | The world map shows only the places Link has been to, counted from the start of the game file. |
| Mirror to the Dark World | Off, On, After Agahnim | Off | The Magic Mirror also warps Link from the Light World to the Dark World. After Agahnim: only once he is beaten in the castle's tower. |
| Mushroom taken once | Off, On | Off | The mushroom of the Lost Woods does not come back once Link took it. |
| Big gifts to the pond | Off, On | Off | The fairy of the Pond of Happiness takes 100 rupees at once, for one upgrade, or enough for all the bomb or arrow upgrades still missing (700 at first): she gives them together. Each upgrade costs 100 rupees, as in the original game, where it is 5 to 50 rupees at a time. With a single upgrade missing, she asks for 50 or 100; with none, for 25 or 50 as usual, for luck. |
| Flute to Spectacle Rock | Off, On | Off | Place 1 of the flute's map is the top of Spectacle Rock, below the Tower of Hera. In the original game, it is the foot of the mountain. |

### A mirrored world

Left becomes right, on the picture and on the controller. The texts, the HUD, the shops' prices and the numbers on the maps are read as ever, and the maps turn around with the place Link is in. A house or a cave
goes with its world.

| Option | Choices | At first | What it does |
|---|---|---|---|
| Mirrored Light World | Off, On | Off | The Light World and its map as in a mirror. |
| Mirrored Dark World | Off, On | Off | The Dark World and its map as in a mirror. |
| Mirrored dungeons | Off, On | Off | The dungeons of both worlds and their maps as in a mirror. |

### On the screen

| Option | Choices | Default | What it does |
|---|---|---|---|
| Names of the later games | Off, On | Off | The English game's texts and item names as the later Zelda games have them: the ocarina, the fairies, the golden bee, the Pegasus Boots, the sages, the potions, the blue Pendant of Wisdom and the red Pendant of Power. Only for the game in English. |
| Full counters in yellow | Off, On | Off | The rupee, bomb and arrow counters turn yellow at their maximum. |
| Carried items in front | Off, On | Off | An item Link carries over his head stays visible in front of cell bars and wall tops. |
| No low health beep | Off, On | Off | Turns off the repeated warning beep while Link has very little health. |

### Bug fixes

| Option | Choices | Default | What it does |
|---|---|---|---|
| Bug fixes | Off, On | Off | Fixes various bugs and glitches of the original game that do not change how the game plays. |
| Bug fixes that change play | Off, On | Off | Fixes deeper bugs. Some well known tricks and glitches that speedrunners use no longer work. |

These are the original game's own bugs. With both options off, the game keeps them, exactly as on the console.

One you may meet: a crystal switch is hit while Link stands between two blocks that touch by a corner. The red or blue blocks come up under two opposite corners of him, each pushes him back onto the other, and only
the Magic Mirror gets him out. With **Bug fixes** on, he walks off them (since 1.13.0).

Another one, in the Swamp Palace: Link comes back from the waterfalls through the drained pool, climbs out of it, then takes the spiral stairs up. He is put a little too high, back on the stairs, and goes straight down again. With
**Bug fixes** on, he comes out where he should (since 1.13.0). In rooms that a mod joins together, as Open Dungeons does, this is corrected whatever the option says: he could stay stuck there.

## TOUCH

On Android only: the buttons drawn over the game. The launcher shows this tab as **Touch screen**.

| Option | Choices | Default | What it does |
|---|---|---|---|
| Buttons on the screen | Auto, Always, Never | Auto | Auto hides the buttons while a controller is connected. With Never, the phone's Back opens the pause menu. |
| Opacity | 10% to 100% | 40% | How much the buttons hide the game under them. |
| Button size | 70% to 130% | 100% | How big the buttons are. |
| Move, change, add buttons | Open | - | Drag the cross and each group of buttons where your thumbs want them, once for landscape and once for portrait. Tap a button to choose what it does: another button of the game, a state saved or loaded, turbo while held, a picture, Save and quit, or a control of one of your mods. A button of the game can also be hidden. **Add a button** gives up to six more. **Reset** puts everything back. In the game only. |
| Move Link with | Cross, Round stick | Cross | The Super Nintendo's cross, or a round stick you push toward where Link should go. Link walks in the game's eight directions with both. |
| Cross under the thumb | Off, On | Off | The cross (or the stick) comes under your thumb wherever it lands on the left of the screen, and follows it. |
| Vibration | Off, On | Off | A light tap under the finger for each button pressed. |
| Fast-forward button | Off, On | Off | One more button: a press makes the game run faster, another brings it back to normal. **Turbo speed** (CONTROLS) sets how fast. |

The options that only mean something on a computer (the window, the keyboard) are not shown on Android.

## VIDEO

### Picture quality

The first line of the tab sets the picture in one choice. The one in use is lit, and a setting changed by hand afterwards makes it **Custom**.

| Choice | What it does |
|---|---|
| Fast | The game as the Super Nintendo shows it, with nothing added: no HD effect, no filter, no screen effect; on Android, the console's world map too. For a small phone, an old computer or a long battery life. |
| Balanced | The HD effects that ask little: the water with its foam and its reflections, the lights, the clouds' shadows, the mist and the rain, the soft shadows and the Real world map. They are drawn with 1080 lines at most (720 on a phone). For most devices. |
| Beautiful | Every HD effect, at the full resolution of the screen: also the sky and the sun in the water, the light on its bottom, rooms lit by their torches alone, the haze of the Dark World and the HD zoom effects. For a good graphics card. |
| Custom | Your own choices, once you have made some. They are kept when you try another one: choose Custom to find them again. |

Nothing chooses for you: a new profile starts as before. The window, the FPS limit, the shape of the picture, the HUD, the brightness, the hair, the hearts, Link's look and the strength of the lights are never touched, nor a Parchment map.

### The screen

| Option | Choices | Default | What it does |
|---|---|---|---|
| Fullscreen | Off, On | Off | Shows the game on the whole screen. |
| Resolution | Auto, then each display mode of the main screen (640x480 and above) | Auto | The size of the game's window: Auto makes it as large as the screen comfortably allows. In fullscreen Auto keeps the screen as it is and a resolution switches the screen to it; one of another shape than the screen's (2560x1440 on a wide 3440x1440 screen) is shown in its middle, never stretched. |
| Fill screen | Off, On | Off | Scales the picture to fill the window or the screen. Off keeps every pixel the same size, which can leave black borders. |
| Render resolution | Full, 1440p, 1080p, 720p, 540p | Full | How finely the filters, the HD effects and the drawn world maps are made before the picture is enlarged to the screen. Lower is faster and saves a battery. Without them it changes nothing. The menus stay sharp. |
| FPS limit | 30, 50, 60, 90, 120, 144, 160, Max | 60 | Most pictures shown per second. The game always runs at its normal speed of sixty frames per second. A limit above what the screen can show follows the screen. Max draws as fast as the computer can; with **VSync** it follows the screen too. |
| Motion smoothing | Off, On | On `*` | With an **FPS limit** above 60, the pictures between two of the game's frames show the scrolling and the characters part of the way. The game still runs at 60 frames per second; the picture shows about half a frame later. |
| VSync | Off, On | Off | Waits for the screen to refresh before showing a picture, so no tearing line appears, with **FPS limit** on Max too. With an FPS limit at or above the refresh rate of the screen, the pictures always follow the screen. |

A change of **Resolution** or **Fullscreen** asks **Keep this display?**. With no answer, the previous display comes back by itself after 15 seconds.

On Android, in place of **Fullscreen** and **Resolution**:

| Option | Choices | Default | What it does |
|---|---|---|---|
| Screen orientation | Landscape, Auto, Portrait | Landscape | Which way you hold the screen. Auto turns with it. In portrait the game is at the top in its own 4:3 shape, the buttons at the bottom, and between them the hearts, the counters, the item menu, the map (the **World map** you chose) and a menu of your choice (below). |
| Lower screen | Auto, Always, Never | Auto | Shows the hearts, the counters, the item menu, the map and a menu of your choice (below) on the lower screen, while the game has the upper one. Auto does it on the consoles with two screens (AYN Thor, Ayaneo Pocket DS). Always does it on any screen connected, a television too: it then shows this instead of a copy of the game. |
| Swap the screens | Off, On | Off | The other way round: the game goes on the second screen, and the hearts, the items and the map come on this device's own. For a second screen placed above the console (the Retroid Dual Screen Add-on), or a television. **Lower screen** may stay on Auto. It needs a controller, or a device with its own buttons: without one, or without the second screen, the game stays here. Each screen answers to the finger for what it shows. |
| Show the HUD on | Upper screen, Lower screen | Lower screen | Where the hearts, the magic and the counters are: over the game on the upper screen, or on the lower screen. Never on both. In portrait, the lower screen is the part under the game. |

On the lower screen, or under the game in portrait, the third tab holds the game's Start menu while you play: touch an item there to put it on Y. It can hold the achievements instead, or any menu your mods add to the options (a randomizer's tracker, a checklist). Touch the tab to open it, touch it again to choose another menu. The choice is kept. Menus made in the look of the original game are not in the list. On the map of the overworld, the buttons at the right go nearer, further, and to the whole world; a pinch of two fingers does it too. On the map of a dungeon, here or over the whole screen, two fingers swept up or down show the next floor.

### How much you see

| Option | Choices | Default | What it does |
|---|---|---|---|
| Aspect ratio | Auto, 4x3, 16x9, 16x10, 18x9, 21x9, 32x9 | 4x3 | Shows more of the world on the sides. Auto matches the shape of the screen or of the chosen resolution. Rooms stay dark past their walls. |
| Taller screen | Off, On | Off | Shows sixteen more lines at the bottom of the picture. |
| Wide camera | Off, On | On `*` | With a wide or taller screen, the view stays inside the current area at its edges, so no black band shows. Link is then off center near the edges. |
| Enemies as on the console | Off, On | Off | With a wide or taller screen, the enemies wake up and move only once they are where the original 4:3 picture would show them, for those who know the game's timing by heart. Some then appear inside the picture instead of walking in from its edge. |

### The picture

| Option | Choices | Default | What it does |
|---|---|---|---|
| Filter | Off, Sharp, Smooth, Eagle, Scale2x, 2xSaI, Super 2xSaI, Super Eagle, HQ2x, xBRZ, Scale3x, Bicubic, Catmull-Rom, Mitchell, B-Spline, Lanczos, Sharpened smooth, ScaleFX, Super-xBR, HQ3x, HQ4x, ScaleHQ | Off | How the pixels are scaled to the screen. Off draws every pixel exactly as the Super Nintendo made it. The help of the screen describes the chosen filter. |
| Screen effect | Off, Scanlines, CRT, LCD, NTSC, NTSC CRT, CRT Lottes, Aperture grille, Shadow mask, Slot mask, NTSC CRT Lottes, Game Boy, VHS, Bloom, Black and white, Sepia | Off | What kind of screen shows the picture. It combines with any filter. |
| Brightness | 50% to 150%, by steps of 10% | 100% | How bright the game's picture is, after the filter and the effects. Above 100% the dark places get lighter the most: black stays black and white is not washed out. Below 100% the whole picture is dimmer. The menus drawn over the game (the pause menu, the options) keep their own light; the options show a live picture of the game beside the line. |
| Hair color | Original, Custom | Original | The color of Link's hair, picked in a color picker among the colors the Super Nintendo can show. Link drawn from other graphics keeps his own colors. |
| Link's look | Original, Custom | Original | One page, three tabs (`L` and `R`). **Clothes**: the colors of Link's tunic, cap and sleeves, for each of the three mails, and of the Power Glove and the Titan's Mitt. **Swords**: the blade, the shine and the hilt of each of the four. **Shields**: the edge, the face and the pattern of each of the three, and your own picture on any of them. Under each, *Random* draws its colors; *All random* does the whole page, and *Put mine back* undoes it. You see Link with them as you choose; what he receives, what a shop sells and the item menu follow. The bunny and the electric shock keep the game's colors, and so do the graphics of a mod. |

**Your picture on a shield** (*Link's look*, *Shields*, *Draw or import* under the shield; each of the three has its own): the shield is shown big, Link holding it beside. With the controller, the cursor walks on the shield: `A` draws, held it draws a line; `L` and `R` change the color, `Y` takes the one under the cursor, `X` undoes; go past an edge to reach the colors and the buttons. With the mouse or a finger, draw on it. *Fill* paints a whole part, *Eraser* gives the shield's own pixels back. *Random* draws something for you: press it again for another. *Import a picture* takes a PNG, a JPEG, a BMP or a GIF, makes it fit, and shows it inside the frame and on the whole shield: choose one. On a computer you can also drop the file on the window. *Save as a PNG* keeps your shield in a file of 16 x 16 pixels: change it in another program, or give it to a friend, and import it again. Everything is kept when you leave.

### The HUD and the menus

| Option | Choices | Default | What it does |
|---|---|---|---|
| Menu style | Night sky, Dark World, Forest, Classic | Classic | The look of the engine's menus: the pause menu, the options, the achievements and the mods' pages. Triforge asks for it once, at its first start, for the launcher and the game together. The launcher's own is in its Settings, *Look*. |
| Moving backgrounds | Off, On | On (Off on a phone and a TV) | What lies behind the menus drifts slowly: clouds, or the light between leaves. Not with *Classic*. |
| Additional effects in cards | Off, On | Off | With **Moving backgrounds**, each look has its own life behind the menus: twinkling stars and mist in *Night sky*, distant lightning in *Dark World*, leaves, light and fireflies in *Forest*. The launcher's settings have the same choice for its own pages. |
| Menu letters | Triforge, Plain, The game's | Triforge | *Triforge*: pixel capitals for the titles, plain letters for the rest. *Plain*: nothing but plain letters. *The game's*: those of your own copy of the game, read from it as it runs. Not with *Classic*. |
| Show the HUD | Always, When it changes, After the item menu | Always | *When it changes*: the hearts, the magic, the item and the counters show for a few seconds when Link is hurt or healed, or when he gets or uses something, then leave the picture to the game. *After the item menu*: only for a few seconds once that menu is closed. Both also spare a screen that keeps the trace of what never moves. |
| HUD layout | Original, Hearts on the left, Counters at the bottom | Original | *Hearts on the left*: the hearts at the top left with the magic lying under them, the counters in the middle and the item at the right, as in A Link to the Past Redux. *Counters at the bottom*: the same with the counters at the bottom left, as in Parallel Worlds and in later Zelda games. What you moved yourself with *Move the HUD* stays where you put it. Parallel Worlds has its own layout. |
| HUD size | 50%, 60%, 75%, 90%, 100%, 110%, 125%, 150%, 175% | 100% | How big the hearts, the magic, the item, the counters and what your mods add to them are. Above 100% they grow as far as they fit side by side in the picture: a little in the original 4:3 picture, much more in a wide one. |
| Large counter numbers | Off, On | Off | The numbers of rupees, bombs, arrows and keys are taller, with a dark line around them, so they read well over any ground. HUD size makes the whole display bigger. |
| Heart color | Original, Custom | Original | The color inside Link's hearts: at the top of the screen, on the file select and on the second screen. It is picked in a color picker among the colors the Super Nintendo can show, with the hearts drawn as they will be. **Restore default** (`Del`, or Select on a controller) gives the game's own red back. |
| Spread the HUD | Off, On | Off | With a wide screen the magic and the item go to the left of the picture, the counters to its middle and the hearts to its right, with the same space between them, instead of staying where the 4:3 picture ends. On a phone they stop beside the touch buttons. |
| Move the HUD | Open | | Puts each part of the game's display where you want it, over the game: the hearts, the magic, the item, the counters, the keys, the items on L, R and X, and what your mods add, whatever the mod: anything one of them showed in the last two minutes can be moved. With the controller or the keyboard, choose a part, pick it up, move it, put it down; or drag it with the mouse or a finger. **Put back** and **Put all back** undo it. Each profile of the launcher keeps its own places. |
| Menu text size | Normal, Large, Larger | Normal | The size of the text in the engine's menus: the pause menu, the options, the achievements and the mods' pages. The game's own text keeps its size; the hearts and the counters have theirs, **HUD size**. |

### Counters

| Option | Choices | Default | What it does |
|---|---|---|---|
| Show play time | Off, Title, Screen | Off | The time played on the game file. A plus after it: the game file was begun before its time was counted. |
| Show FPS | Off, Title, Screen | Off | Pictures shown per second. Title puts it in the window title, Screen in the top right corner. |
| Show UPS | Off, Title, Screen | Off | Game frames run per second. Sixty is the normal Super Nintendo speed. |

The VIDEO tab's restore gives no filter, no effect, a brightness of 100% and a four by three picture; the window and screen settings are kept.

## HD EFFECTS

Every option here is an enhancement drawn over the game: the game itself is not changed.

### The map

| Option | Choices | Default | What it does |
|---|---|---|---|
| World map | Original, Original HD, Real world, Parchment | Real world `*` | The map of the Light and the Dark World. **Original**: as the Super Nintendo shows it. **Original HD**: the same picture at a much higher resolution. **Real world**: the world drawn with the game's own tiles, every screen as Link sees it, slightly tilted, with clouds and their shadows. **Parchment**: the real world inked on an old parchment with a compass rose. These two show what has changed for good in your game too: the holes of the Pyramid, a palace you opened, a cave you bombed. Link, the dungeons and every mark stay where they are. |
| Place names | Off, On parchment, Always | On parchment `*` | The names of the places written on the world map: in ink on the Parchment map, and with **Always** also as small labels on the Real world map. With **Map fog**, only the places Link has seen. |
| HD zoom effects | Off, On | Off | Draws the game's other zoom and rotation effects (the title's Triforce, the ending) at a much higher resolution. |

### Water

All but **HD water** act only when **HD water** is on.

| Option | Choices | Default | What it does |
|---|---|---|---|
| HD water | Off, On | Off | Lakes, rivers and moats get smooth waves drawn at the full size of the screen. The water bends what lies under it and rain makes rings on it. |
| Water surface | Off, On | On `*` | The water is drawn anew in the color of each place, deeper and darker away from the shore. Off, the effects are laid over the game's own water. |
| Water style | Painted, Realistic | Painted | With **Water surface**, the look of the water. **Realistic** has the waves of real water, and keeps the shallow water you can walk in clearly apart from the deep water. |
| Foam on the shores | Off, On | On `*` | With **Water surface**, soft foam laps along the shores. |
| Mist over lakes | Off, On | On `*` | Now and then a thin veil of mist drifts low over lakes and rivers. Never in the rain. |
| Reflections | Off, On | On `*` | Link, the enemies and the people standing by the water are mirrored in it. |
| Sky in the water | Off, On | On `*` | The sky and the clouds passing over are mirrored in the water. |
| Sun glints | Off, On | On `*` | The sun shines softly on the waves; no glints under the shadow of a cloud. |
| Caustics | Off, On | Off | Faint moving patterns of light play on the bottom of shallow water. |

### Light and sky

| Option | Choices | Default | What it does |
|---|---|---|---|
| Torches and lamps light | Off, On | Off | Torches, flames and fire glow softly. In dark rooms the lantern casts a smooth flickering light around Link instead of the hard cone. |
| Light strength | 25%, 50%, 75%, 100% | 100% | With **Torches and lamps light**, how strong the glow of the flames is and how much they color what is around them. Less keeps the room closer to its own colors. |
| Lamp's reach | 50%, 75%, 100%, 125%, 150%, 175%, 200% | 100% | With **Torches and lamps light**, how far Link's lamp lights in front of him: in the dark rooms, in the storm and in a mod's nights. |
| Room ambience | Off, On | Off | With **Torches and lamps light**, the lit rooms are in a dim light: the more torches burn, the brighter the room. On the story's stormy night the houses are dark, the rain runs down their windows and the lightning comes in by them. |
| Light of the windows | Every window, The door's side | Every window | With **Room ambience**, where the daylight comes in. *The door's side*: only by the windows of the wall the door is on, as if the sun were on that side. |
| Soft glow | Off, Soft, Strong | Off | What shines spreads a soft light around it: flames, magic, the sun on the water, a bright window. The picture itself stays as sharp. |
| Shining ice | Off, On | Off | The floors of the Ice Palace, and any slippery floor, mirror Link, the enemies and the walls, and the light slides on the ice as Link walks. |
| Cloud shadows | Off, On | Off | The shadows of big soft clouds drift over the whole overworld. More clouds in the rain and in the Dark World. |
| Atmosphere | Off, On | Off | Mist floats in the Lost Woods, fine rain falls during the storm, the Dark World looks colder. |
| Lamp in the storm | Off, On | On | With Atmosphere or a mod's own storm: Link's lamp lights the way in front of him outdoors, at the start of the story. Off, the night is still there, without this light. |
| Soft shadows | Off, On | Off | Enemies and people that have no shadow of their own get a soft shadow under their feet. |
| Dark World miasma | Off, On | Off | In the Dark World a purple haze creeps over the ground and dim sparks drift up. |

### Sprites

| Option | Choices | Default | What it does |
|---|---|---|---|
| No sprite limit | Off, On | On with a wide picture, else Off | Removes the console's limits of sprites. Objects no longer flicker or vanish when many are on screen, as they easily are in a wide picture. |

## AUDIO

### Sound

| Option | Choices | Default | What it does |
|---|---|---|---|
| Volume | 0% to 100%, by steps of 10% | 100% | How loud the whole sound plays, music and sound effects together. |
| Music volume | 0% to 100%, by steps of 5% | 100% | How loud the game's own music plays, beside its sound effects. A music pack has its own volume, below. |
| Music pack volume | 0% to 100%, by steps of 10% | 100% | How loud a music pack plays beside the game's own sound. The music and sounds of other mods follow it too. |
| Music | Off, On | On | Plays the background music. |
| Sound effects | Off, On | On | Plays the sound effects. |
| Effects to the sides | Original, Softer, Off | Original | How far a sound at the side of the screen moves to the speaker of that side. The game plays it almost only there, which can seem faint on headphones. **Softer** plays more of it in the other speaker, **Off** the same in both. |

The game is heard on the sound output your system uses. Plug in a headset, unplug it or choose another output while you play: the game
follows within a second or two. With no output at all it plays without sound, and is heard as soon as there is one.

### Quality

| Option | Choices | Default | What it does |
|---|---|---|---|
| Sound quality | 32000 Hz, 44100 Hz, 48000 Hz | 44100 Hz | Sound samples played per second. 32000 Hz is the Super Nintendo's own; 44100 Hz and 48000 Hz suit most sound cards. Taken at the next start. |

## CONTROLS

The keys and buttons themselves are described in [Controls](Controls).

### Buttons

| Option | Choices | Default | What it does |
|---|---|---|---|
| Change buttons | Open | - | Opens the buttons screen: the key and the controller input of each Super Nintendo button, what opens the pause menu and what saves and quits at once (several inputs held together), the turbo, a save state of your own, the screenshots, and what confirms and goes back in the menus only. See [Controls](Controls#in-the-options). |

### Speed

| Option | Choices | Default | What it does |
|---|---|---|---|
| Game speed | Normal, x2 | Normal | x2 runs the whole game twice as fast all the time, sound included. |
| Turbo | Off, On | On `*` | While the turbo key or button is held, the game runs faster, as set by **Turbo speed**. It is the key left of `1` until you choose another in **Change buttons**. |
| Turbo speed | x2, x4, x8 | x4 | How much faster the game runs while the turbo key is held. |

### Controller

| Option | Choices | Default | What it does |
|---|---|---|---|
| Find the button layout | Open | - | Asks for two buttons of your controller, by their place, and sets **Swap A/B and X/Y** for it. The game asks it by itself at the first press of a controller it does not know: see [Controls](Controls#a-and-b-the-wrong-way-round). |
| Swap A/B and X/Y | Off, On | Off | A and B change places on your controller, and so do X and Y. For a controller on which they are the wrong way round, as they can be on a Nintendo or a Super Nintendo style one: see [Controls](Controls#a-and-b-the-wrong-way-round). |
| Stick moves Link | Off, On | On | A controller's left stick moves Link as the cross does. Off: only the cross moves him. |
| Stick dead zone | 10%, 20%, 30%, 40%, 50% | 30% | How far a stick must be pushed before it counts. |
| Controller in the background | Off, On | Off | The controller still plays while another window is in front: a chat, a guide, the program that streams your game. The keyboard and the mouse only play while the game's own window is in front. Not on Android. |
| Vibration | Off, On | On | The controller shakes when a mod asks for it, such as a fish biting. The game itself has no vibration. |
| GameSir's extra buttons | Off, On | Off | For a GameSir G7 Pro 8K or Tarantula 8K, by its cable or with its dongle: Share and the buttons under it can then be chosen in **Change buttons** ([Controls](Controls#more-buttons-than-the-super-nintendos)). |

## SYSTEM

### The game

| Option | Choices | Default | What it does |
|---|---|---|---|
| Autosave | Off, On | Off | Keeps the exact moment you quit apart from the game files (a save state) and resumes it the next time the game starts. The game files themselves are written only when you save in the game. Achievements earned after such a resume are not clean until the game file is opened again from the file select. See [Saves and Backups](Saves-and-Backups#autosave). |
| Skip the intro | Off, On | Off | A button pressed during the opening story and the title sequence jumps straight to the file select screen. |
| Bug log | Off, On | On | Keeps what happens as you play, so that a bug you mark can be reported: see [The bug log](Troubleshooting#the-bug-log). Turn it off if the game is slow on your device. |
| Debug menu | Off, On | Off | Shows the Debug options below. Turning it off turns the debug mode off too. |

### Comfort

| Option | Choices | Default | What it does |
|---|---|---|---|
| Dim flashes | Off, On | Off | Softens the bright full screen flashes such as lightning. |

### This device

| Option | Choices | Default | What it does |
|---|---|---|---|
| Speed test | Open | | Plays three places of the game by itself for about two minutes and tells how well this device runs them: see [The speed test](Troubleshooting#the-speed-test). |
| Benchmark | Open | | Link follows a recorded walk by himself while the device draws as many frames as it can. Tells the average and the lowest FPS, what each step of the picture and each mod takes, and which settings to change: see [Running a benchmark](Running-a-Benchmark). |

### Debug

Shown when **Debug menu** is on.

| Option | Choices | Default | What it does |
|---|---|---|---|
| Debug mode | Off, On | Off | The tools of the mod makers (`Ctrl+I`: the inspector, `F3`: the debug overlay). The game asks before turning it on; it needs a window of at least 1280 x 720. Achievements earned with it on are not clean. |
| Replay | Open | | Opens a replay (`.tfreplay`), from a bug report or this profile's bug log, to go to any moment of it and play on from there: see [Watching a replay](Troubleshooting#watching-a-replay). |

## MODS

The MODS tab shows only when the profile has mods: one line per mod, which opens the mod's page (its version, what it needs, its own settings and screens). Mods are added, updated, turned off and removed in the launcher: see [Installing Mods](Installing-Mods).
