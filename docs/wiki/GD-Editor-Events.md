# GD Editor: Events

An *event* is a thing placed on a tile of a map that does something in the game: a person who talks, a sign, a
chest, a door, a cutscene. In the [GD Editor](GD-Editor) an event is made as in RPG Maker 2003: pages, conditions, a
trigger and a list of commands, with no code. A mod writes the same events in code: see
[Events with commands](Events-with-Commands).

## The event layer

Press **F7** (**Events**). The grid shows, and the mouse works the events instead of drawing.

| Gesture | Effect |
|---|---|
| Click | Chooses an event |
| Drag | Moves it |
| Double click on an event | Opens its window |
| Double click on an empty tile | Makes an event there and opens its window |
| Double click on a pot (in a room) | Chooses what it hides |
| Right click | The menu (below) |
| S or Escape | Lets go of the thing being placed |

The event layer holds two sorts of things:

- **The game's own things**, put from the tabs **Objects** and **Traps** at the left, which list them under headings: **Doors & ways** (entrances,
  holes, ways out, whirlpools; on the game's own areas only, a map of your own has **Door**), **People**, **Enemies**, **Bosses**, **Traps**, **Things**, **Secrets** ([what hides
  under a bush, a rock or a pot](#secrets-bushes-rocks-and-pots)). Choose one, then click the map. Their settings are in the Inspector (Enter).
- **Events with commands**, described on this page.

### Putting things on the map

The tab **Events**, over the map, opens the event layer with more buttons: **Enemies**, **People**, **Traps**, **Secrets**, **Events & items** (chests, doors,
signs, empty events) and **Everything**.

1. Press one. A window of pictures opens, with a search field. Your own enemies and people are there with the game's; what cannot go on this
   map says why.
2. Choose a picture, then click an empty tile.
3. The thing is put **once**, and the mouse is back to **Select**: a click chooses, it no longer places. To put several in a row, turn **Keep placing** on;
   **S** or **Escape** stops.

**Place here**, in the right click's menu, opens the same window for the tile under the mouse.

### The right-click menu

| Command | Effect |
|---|---|
| **Open: …** | Opens the event on this tile |
| **New event…** | An empty event on this tile |
| **Place here** | Chooses an enemy, a person, a trap or a thing and puts it on this tile |
| **What this pot hides…** | On a pot of a room that hides nothing yet: chooses what comes out of it |
| **Quick event** | An event ready-made in one click (below) |
| **Cut**, **Copy**, **Paste**, **Duplicate**, **Delete**, **Select all** | The clipboard, on what is chosen |
| **Set Link's start here** | Where a fresh game begins. On your own maps and in the rooms you made |
| **Test play** | Plays the game (F9) |
| **Go to …** | Opens the map a door on this tile leads to |
| **Enter …**, **Exit to …** | Opens the room or the map this place leads to, where Link arrives |
| **Map properties…** | The properties of the map open |

### Quick event

**Quick event** makes one of four events, complete and ready to change:

| Quick event | What it makes |
|---|---|
| A person who talks | A villager who walks about at random; the action button shows a text |
| A sign to read | An invisible event; the action button, facing it, shows a text |
| A chest (an item, once) | Two pages. Page 1 plays the chest's sound, gives an item and turns self switch A on. Page 2, at work once A is on, says the chest is empty |
| A door to elsewhere | Link walking onto it plays the door sound and transfers him. Open the event and choose **Edit destination…** above its commands to set the arrival. |

On the closed door of one of the game's houses, put the event on either half of the door: the door opens when Link pushes it, and he
goes in. To bring him back, transfer him to the tile just under the door: he stands in the middle of the door, and it is open, as when the
game itself lets him out of a house.

To add a house with its room and its way out in one go, see
[An entrance](GD-Editor-Maps#doors-and-entrances): the editor makes both ways.

### Secrets: bushes, rocks and pots

A bush, tall grass, a rock or a pot can hide something: a rupee, a heart, bombs, arrows, magic, a fairy, a bee, an enemy, an item at
random. It comes out when Link lifts, cuts or bombs what is on that tile.

| Where | How |
|---|---|
| On a map, your own or the game's | Choose a thing under **Secrets**, then click the tile of the bush or the rock. Or right click the tile: **Quick event › New secret here** |
| In a room | Choose a thing under **Secrets**, then click a pot; where there is no pot, one is put. Or double click the pot |

A **?** marks each secret. It is an event like the others: a double click changes it, a drag moves it, Delete takes it away. A pot moved
keeps what it hides.

Three things to know:

- Draw the bush or the rock yourself: on a map, a secret under plain grass never comes out.
- Outdoors, a secret comes out half the time, as in the game; from a pot, each time. The database (F8) changes it: **Drops**, then
  **Bushes, pots and rocks**, **Outdoors**.
- A pot can also hide a floor switch: the room's properties say what it opens (**What happens**). On the game's areas, a rock or a bush
  can hide a hole, stairs or a cave; on a map of your own, use an event with a door for that.

### Set Link's start here

Right click a tile of one of your own maps, or of a room of a dungeon, a house or a cave you made, and choose **Set Link's start here**. A gold **S** marks the tile. A fresh game, and Test play, begin there. See
[Testing and sharing](GD-Editor-Testing-and-Sharing#test-play).

## The event's window

At the top: the event's **Name**, its tile (**X**, **Y**) and **Delete event**. Under it, the pages. Then, at the
left, the page's **Conditions**, **Event graphic** and **Trigger**; at the right, its **Event commands**.

**OK** keeps the changes. Closing the window after a change asks first: keep the changes, throw them away, or go
back.

## Pages and their conditions

A *page* is one state of an event: its own conditions, appearance, trigger and commands. An event has one page or
more. **The game takes the last page whose conditions all hold.** A chest is the usual case: page 1 gives the item,
page 2 (condition: self switch A is on) only says it is empty.

The pages' buttons: **New page**, **Copy page**, **Paste page**, **Delete page** (an event keeps one page),
**Clear page**.

A page has five conditions. Each is used only when ticked, and the page is at work while every ticked one holds.

| Condition | It holds when |
|---|---|
| **Switch** | The switch chosen is ON |
| **Switch** (a second one) | The switch chosen is ON |
| **Variable** | The variable chosen is at least the number typed |
| **Self switch** | The event's own switch A, B, C or D is ON |
| **Item** | Link has the item chosen |

## Appearance

**Event graphic** is how the event looks in the world while the page is at work: one of the game's sprites, drawn
with that sprite's own graphics and colours on any map, or **(none: an invisible event)**. The commands start where
the event stands.

| Setting | Choices |
|---|---|
| **Plays the game's own behavior (its AI)** | Ticked: the game's sprite itself, moving, animating and fighting as in the game. Not ticked: the event's own figure, moved as set below, never fighting |
| **Movement** | Stays where it is, Walks about at random, Comes toward Link, or Follows its route. **Edit movement route…** opens the map and the steps this page repeats. |
| **Speed** | Slow, Normal, Fast, Very fast |
| **Priority** | Under Link (a rug: never in his way); Like Link (in his way); Over Link (a bird) |
| **Through (walls and Link do not stop it)** | |
| **Stepping (its steps shown standing)** | |
| **Fixed facing** | It keeps facing the same way as it moves |

## Triggers

The *trigger* is what starts the page's commands.

| Trigger | The commands start |
|---|---|
| **Action button** | When Link stands facing the event (or on it) and presses A |
| **Player touch** | When Link touches it: with a graphic, he bumps into it; without one, he walks onto its tile |
| **Autorun** | At once, with Link held still, over and over while the page is at work |
| **Parallel process** | Over and over, while the game goes on |
| **When Link comes into the map** | Once, each time Link comes into the map |
| **When a scene of the game's story happens** | When the scene chosen happens, wherever Link is |

> **Warning:** An Autorun page holds Link until the page is no longer at work. One of its commands must change a
> switch, a self switch or a variable, erase the event or transfer Link. The editor warns at **OK** when nothing
> in the page stops it, and **Check my game for problems** lists such pages.

## The command list

The list reads from top to bottom. Each line begins with ◆; the commands inside a block are indented; the last
line, a lone ◆, is where commands are added at the end.

| To | Do |
|---|---|
| Add a command | Double click the last line, or press **Insert...** (above the line chosen) |
| Change a command | Double click it, or **Edit...** (Enter) |
| Move commands | **↑** and **↓** (Alt + Up, Alt + Down), or drag the lines |
| Copy, cut, paste, duplicate, delete | The buttons under the list, the right click, or the keys |
| Undo a change in the list | **Undo** (Ctrl+Z; Ctrl+Y redoes) |

**Insert...** opens the window **Event commands**: every command at the left, by group, the ones used last first,
with a search field; the settings of the one chosen at the right.

Three commands open a *block*, whose commands run only in some cases and which ends at its **End** line:
**Conditional branch** (with an **Else** part), **Show choices** (a **When** part for each answer) and **Loop**.

A text uses the game's notation in square brackets, such as `[Name]`, `[2]`, `[3]`, `[Scroll]` and `[Waitkey]`.

### Messages

| Command | What it does |
|---|---|
| **Show text** | The text box with a text you type |
| **Show a game message** | One of the game's own messages |
| **Shop** | A shop: the question, then one or two wares and their prices. Link pays and holds up what he buys; without enough rupees, the shopkeeper says so |
| **Inn** | A rest for rupees: asked, then the screen goes dark, Link's hearts and magic come back, the screen comes back |
| **Show choices** | A question with two or three answers; each answer's commands follow |

### Flow

| Command | What it does |
|---|---|
| **Conditional branch** | Commands done only when a condition holds (**Else**: when it does not). See [the conditions](#the-conditions-of-a-conditional-branch) |
| **Loop** | Its commands over and over, until **Break loop** |
| **Break loop** | Out of the loop it is in |
| **Label** | A place **Jump to label** goes to |
| **Jump to label** | Goes on from a label of the same list |
| **Wait** | Waits a number of frames (60 frames: a second) |
| **Call event** | Runs the commands of a page of another event (or this one), then goes on |
| **Call common event** | Runs a common event's commands, then goes on |
| **Exit event** | Stops the event's commands here |
| **Game over** | Link falls as when his last heart is lost: the game's game over |
| **End the game** | The game's ending: the Triforce room and the credits, then the title |
| **Open the save menu** | The game's own menu: continue, or save and quit |
| **Save and go back to the title** | Saves the game file, then shows the title screen |
| **Comment** | A note for yourself; it does nothing |
| **Timer** | Starts a timer, counted down while Link plays and shown at the top of the screen, or stops it |
| **Wait for a button** | Waits until the player presses a button (any, or one); its number is kept in a variable |
| **Input a number** | The player chooses a number of 1 to 8 digits, kept in a variable |

### Game progress

| Command | What it does |
|---|---|
| **Control switches** | Turns one switch or a range of switches on, off, or the other way |
| **Control variables** | Sets, adds, subtracts, multiplies, divides or takes the remainder, on one variable or a range. The operand: a number, a variable, a random number, the rupees, the health (in eighths of a heart), Link's tile x or y, the last answer chosen, the magic |
| **Control self switch** | Turns the event's own switch A, B, C or D on, off, or the other way |

### Link

| Command | What it does |
|---|---|
| **Give an item** | Link receives an item, holding it up as the game does |
| **Change an item's level** | Sets one of Link's items at once, without holding it up (level 0: taken away) |
| **Change equipment** | Link's sword (1-4), shield (1-3), armor (0-2), gloves (1-2), boots, flippers or Moon Pearl, at once |
| **Give an own item** | Gives or takes away one of the project's own items (see [Database](GD-Editor-Database#your-own-items)) |
| **Change the follower** | Who follows Link (Zelda, the old man, the frog, the purple chest...), or nobody |
| **Change rupees** | Adds rupees, or takes them away with a number below 0 (-999 to 999) |
| **Change health** | Heals or hurts Link, in eighths of a heart (8: one heart) |
| **Recover all** | Link's hearts and magic full |
| **Change heart containers** | Adds or takes away heart containers |
| **Change magic** | Adds or takes away magic (128: the full meter) |
| **Change bombs** | Adds or takes away bombs |
| **Change arrows** | Adds or takes away arrows |
| **Change keys** | Adds or takes away the small keys of the dungeon Link is in |

### The world

| Command | What it does |
|---|---|
| **Open or close the doors** | The room's shutter doors open or close as when its enemies are beaten, with their animation and sound |
| **Change a tile** | A tile of this map made like another tile of it (its look and what Link meets there), at once and each time Link comes in again |
| **Change map area with object** | Puts a group of tiles you prepared over a part of an outdoor map, for good in the player's game file: a bridge built, a house burnt down. See [below](#change-a-part-of-a-map) |
| **Chest opened or closed** | Marks a room's chest opened (empty) or closed (full again) in the game file |
| **Boss beaten or not** | Marks a room's boss beaten (it does not come back) or not, in the game file |
| **Change the story's step** | The story's step in the game file: the start, the uncle's sword, Zelda rescued, Agahnim beaten |
| **Give a dungeon's map, compass or big key** | Gives or takes one of them, for a dungeon chosen or the one Link is in |
| **Give a pendant or a crystal** | Gives or takes a pendant or a crystal, as when a dungeon's boss is beaten |

#### Change a part of a map

1. On an outside map, on the ground layer, choose the tiles with **Select**, or pick them as a stamp: 16 × 16 at most, the game's own tiles only.
2. Press **Keep for events**, over the map, and give it a name. It goes into **My objects**.
3. In an event, insert **Change map area with object**, choose the object, then the map and the tile of its top left corner. The map must
   have the same tiles as the object, be 64 × 64 at most, and the whole object must fit on it.

What Link meets there changes with the picture. An empty square of the object leaves the map as it is. To put the place back later, use the
command again with another object.

### Places & sprites

| Command | What it does |
|---|---|
| **Transfer Link** | Choose a **Destination type**, search by map name or ID, then click the arrival tile in the picture. **Zoom to arrival** gives a closer view. You can also enter **X** and **Y**, set **Facing on arrival**, and choose a **Transition**. A **Game entrance** supplies its own room and tile. |
| **Memorize a place** | Keeps Link's map and tile in three variables, to go back there later |
| **Go to a memorized place** | Takes Link to the place three variables hold, with the screen faded |
| **Show a sprite** | A game sprite appears at the event's place or on a tile of the map; the commands can wait until it is beaten |
| **Wait until the enemies are beaten** | Waits until no enemy is left on the map |
| **Erase event** | The event stops, and its sprite goes, until Link comes into the map again |
| **Show a balloon icon** | A small bubble over Link or an event: Surprise (!), Question (?), Music note, Heart, Anger, Sweat, Silence (...), Sleep (Zz) |
| **Change a look** | An event drawn as another sprite of the game, or Link's look changed (a `.zspr` file of the game data) |

### Movement

| Command | What it does |
|---|---|
| **Set a move route** | Moves Link or an event step by step (below) |
| **Wait for all movement** | Waits until every move route given is done |

In **Set a move route**, choose the actor under **Move**. Click a tile on the map to add walks horizontally first, then vertically. Click a corner first to choose where the path turns. **Whole map** reaches tiles outside the close-up. Select a row in **Route steps** to insert before it, or choose **Add at end** to extend the route. **Undo** reverses one map click or list edit. If a saved actor is unavailable, **OK** keeps that actor ID until you choose a replacement.

**Replay steps** shows one pass from the event placement or Link's selected preview tile, starting facing down. **Set preview start** lets you try another starting tile for Link. Random steps and movement toward a live actor depend on game state. Use **Test draft** to see their outcome, collision and timing.

| Group | Steps |
|---|---|
| Move | Up, Down, Left, Right, Forward, Random step, Toward Link, Away from Link, Jump (Across and Down in tiles, with negative values for left and up) |
| Face | Face up, Face down, Face left, Face right, Face Link, Face away from Link, Turn left, Turn right, Turn around |
| Other | Wait (frames), Speed (1 slow to 4 very fast), Through on / off, Stepping on / off, Fixed facing on / off, Hide, Show |

A route given to Link takes only the steps that fit him: the four directions, Forward, Random step, the fixed
facings and turns, Wait, Hide and Show.

### Sound & screen

| Command | What it does |
|---|---|
| **Play a sound** | One of the game's sound effects |
| **Change music** | Search game tracks and project files, or choose a playback action. |
| **Flash the screen** | A flash of light |
| **Music volume** | The music at full volume, or at half as in the game's houses |
| **Memorize the music** | Keeps the music playing, to play it again with **Resume the music** |
| **Resume the music** | Plays the music kept by **Memorize the music** |
| **Play a music file** | A music file of the game data (.ogg, .mp3, .wav) instead of the game's, looping; or the game's music back |
| **Play a sound file** | A sound file of the game data (.ogg, .mp3, .wav) played once, with its volume and its side (left to right) |
| **Tint the screen** | The picture's colours changed little by little: red, green, blue and saturation in percent (100: as it is) |
| **Shake the screen** | The screen shakes for a number of frames |
| **Set the weather** | Rain or snow over the picture, with a strength of 1 to 10, or none |
| **Show a picture** | A PNG picture of the game data over the game, numbered 1 to 50 (a higher number over a lower), with its place, opacity and zoom, until erased |
| **Move a picture** | A picture shown is moved, faded or zoomed little by little |
| **Erase a picture** | Takes a picture shown away |
| **Scroll the camera** | The camera goes to a tile of this map, or back to Link; the commands wait until it is there |
| **Fade the screen** | The screen goes dark, or comes back |

### The conditions of a Conditional branch

Switch; Variable (compared with a number or another variable: =, >=, <=, >, <, !=); Self switch; Link has an
item; Rupees at least; Health at least (eighths); The answer chosen; Link faces; Link is in the map; A chest is
opened; A room's boss is beaten; The story's step is at least; Link has a dungeon's map, compass or big key; Link
has a pendant or a crystal; Pendants or crystals counted, at least; Enemies left in the map, at least; A button is
held; The timer; Link's equipment at least; Link has at least (bombs, arrows, keys, magic, hearts, heart
containers); An event faces; An enemy's health at most (in percent of its full health).

*An enemy's health at most* asks about this event's own enemy, the selected one, or another event's. It is never true
for an enemy that is not there. With it a boss can speak, call others or start another attack plan once it is hurt.

## Switches, variables and self switches

- A *switch* is a named on/off mark, kept with the game file. Events turn switches on and off and test them, to
  remember what happened: "the elder was met", "the bridge is open".
- A *variable* is a named number, kept with the game file, for what is counted.
- A *self switch* is a switch that belongs to one event. Each event has four: A, B, C and D. An event uses them to
  remember its own state without using up a switch of the game.

**Tools › Switches...** and **Tools › Variables...** list them by number and name them, and say where each is used.
Wherever a switch or a variable is asked for, a button shows its number and name and opens the same selector.

The selector's last group, **The game's story**, holds the game's own switches and variables. They start at number
9001 and are the game file's own marks, not marks of your own: "Uncle left the house", "Uncle gave the sword",
"Zelda at the sanctuary", each pendant and crystal; the variables Chapter (the story's step), Pendants, Crystals,
Follower, Map marker, Starting point and Dungeon. Your events read and change them like the others; Pendants and
Crystals are counted and cannot be set.

## Common events

A *common event* is a list of commands kept once for the whole game. **Tools › Common events...** (or the database's
**Common events** page) lists them: **New**, **Delete**, and for the one chosen its **Name**, how it **Runs** and
its commands.

| Runs | Meaning |
|---|---|
| **Only when a command calls it** | An event runs it with **Call common event**; an item of your own can run it too |
| **Autorun while the switch is on (Link held)** | It runs by itself while the switch chosen is on |
| **Parallel process while the switch is on** | It runs by itself beside the game while the switch chosen is on |
| **When a scene of the game's story happens** | It runs when the scene chosen happens |

## The real game's story as events

In a project of the kind **The real game**, the story of A Link to the Past is not hidden in the game's code: each
of its scenes is an event, or a common event, whose trigger is **When a scene of the game's story happens**. The
game's characters play the scene as in the game; the event's commands write what the story records at that moment
(switches, the story's step, a pendant given). Change the commands and the story changes.

Two lines appear only in those events and are not offered by **Insert...**:

| Line | Meaning | A double click |
|---|---|---|
| **The game's words** | A person of the scene says one of the game's own messages. Delete the line and the person no longer says it | Opens the database's **Texts** page at that message |
| **The game's gift** | What a person of the scene gives, as the game gives it | Opens the database at that person |

**Back to the game's**, under the scene's choice, puts the scene's commands back as the game writes it.

The story's *gates* (when the Master Sword can be taken, when the castle's barrier opens, when Ganon's Tower opens,
Link's form in the Dark World) are set in the database's **Story** page: see
[Database](GD-Editor-Database#story).

A game made of events alone, written in code, is described in [A complete game](A-Complete-Game).
