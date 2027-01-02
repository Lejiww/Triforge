# GD Editor: Events

An *event* is a thing placed on a tile of a map that does something in the game: a person who talks, a sign, a
chest, a door, a cutscene. In the [GD Editor](GD-Editor) an event is made of pages, conditions, a
trigger and a list of commands, with no code. To let one event know what another one did, see
[The story](GD-Editor-Story). A mod writes the same events in code: see [Events with commands](Events-with-Commands).

## Your first event

1. Press **F7**, or the tab **Events** over the map.
2. Press **+ New event**, in the panel **Events on this map**. Choose **Person** and click an empty tile.
3. The event's window opens. Double-click the line with the text, type your own, press **OK**.
4. Press **Done**. The person stands on the map.
5. Press **F9**, go to the person and press the action button.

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

- **The game's own things**: people, enemies, bosses, traps, [secrets](#secrets-bushes-rocks-and-pots), and on the game's own areas the **Doors & ways** (entrances,
  holes, ways out, whirlpools). Their settings are in the Inspector (Enter).
- **Events with commands**, described on this page.

### Putting things on the map

The tab **Events**, over the map, opens the event layer with more buttons: **Enemies**, **People**, **Traps**, **Secrets**, **Events & items** (chests, doors,
signs, empty events) and **Everything**.

1. Press one. A window of pictures opens, with a search field. Your own enemies and people are there with the game's; what cannot go on this
   map says why.
2. Choose a picture, then click an empty tile.
3. The thing is put **once**, and the mouse is back to **Select**: a click chooses, it no longer places. To put several in a row, turn **Keep placing** on;
   **S** or **Escape** stops.

**Place here**, in the right click's menu, opens the same window for the tile under the mouse. It has two groups more: **Bosses** and **Ambient effects**
(a lantern, a campfire, a fountain, a glowing crystal: [light, particles and sound](#effects-and-ambience)).

### The list of events

The panel **Events on this map** lists what is on the map. A click finds it and shows its settings in the **Inspector**; a double click opens it.

- **+ New event** asks "What are you making?": **Person**, **Message or sign**, **Treasure chest**, **Door or travel**, **Enemy encounter**, **Touch reaction** or
  **Blank event**. Then click its place.
- **Drag onto the map** has a person, an enemy, a chest and a door to drag.
- The list can show all, only your own events, enemies and people, secrets, or doors and starts. A field searches it.
- **Everything you can place** turns the panel into the list of what can be put on the map.
- **Hide maps** hides the map tree, so that the list has more room.

### The right-click menu

| Command | Effect |
|---|---|
| **Open: …** | Opens the event on this tile |
| **New event…** | An empty event on this tile |
| **Place here** | Chooses an enemy, a person, a trap or a thing and puts it on this tile |
| **What this pot hides…** | On a pot of a room that hides nothing yet: chooses what comes out of it |
| **Quick event** | An event ready-made in one click (below) |
| **Cut**, **Copy**, **Paste**, **Duplicate**, **Delete**, **Select all** | The clipboard, on what is chosen |
| **Play from here** | Tries this place at once: a test with Link on this tile. The start of a new game stays where it is |
| **Set Link's start here** | Where a fresh game begins. On your own maps and in the rooms you made |
| **Test play** | Plays the game (F9) |
| **Go to …** | Opens the map a door on this tile leads to |
| **Enter …**, **Exit to …** | Opens the room or the map this place leads to, where Link arrives |
| **Map properties…** | The properties of the map open |

### Quick event

**Quick event** makes an event that is complete and ready to change:

| Quick event | What it makes |
|---|---|
| A person who talks | A villager who walks about at random; the action button shows a text |
| A sign to read | An invisible event; the action button, facing it, shows a text |
| A chest (an item, once) | Two pages. Page 1 plays the chest's sound, gives an item and turns self switch A on. Page 2, at work once A is on, says the chest is empty |
| A door to elsewhere | Link walking onto it plays the door sound and transfers him. Open the event and choose **Edit destination…** above its commands to set the arrival. |
| An enemy encounter | An enemy that fights. [How it fights here…](GD-Editor-Enemies#one-enemy-at-one-place) gives this one its own attacks |
| A touch reaction | A Buzzblob that cries out, flashes and bursts when Link touches it: an example to change |
| New secret here | [What hides under a bush or a rock](#secrets-bushes-rocks-and-pots) |

On the closed door of one of the game's houses, put the event on either half of the door: the door opens when Link pushes it, and he
goes in. To bring him back, transfer him to the tile just under the door: he stands in the middle of the door, and it is open, as when the
game itself lets him out of a house.

To add a house with its room and its way out in one go, see
[Doors and entrances](GD-Editor-Rooms#doors-and-entrances): the editor makes both ways.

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

Right click a tile of one of your own maps, or of a room of a dungeon, a house or a cave you made, and choose **Set Link's start here**. A **gold star** marks the tile. A fresh game, and Test play, begin there. See
[Testing and sharing](GD-Editor-Testing-and-Sharing#test-play).

## The event's window

At the top are the event's **Name**, its tile (**X**, **Y**) and **Delete event**, then its **State pages**.

| At the left: what it is | At the right: what it does |
|---|---|
| **Appearance & movement**: [how it looks and walks](#appearance) | **Map preview & test draft**: the place on the map, and [a quick test](#try-an-event-at-once) |
| **Entity material**: [other colours, or see-through](#a-material-of-its-own) | **What happens · in order**: [the commands](#the-command-list) |
| **How it fights**, for an enemy: [its attacks at this place](GD-Editor-Enemies#one-enemy-at-one-place) | **Effects & ambience**: [light, particles and sound](#effects-and-ambience) |
| **When it runs**: [the trigger](#triggers) | |
| **Only if…**: [the page's conditions](#pages-and-their-conditions) | |

**Apply** keeps the changes and leaves the window open. **Done** keeps them and goes back to the map. **Cancel** asks first when something was changed. They are
written to the disk when you save the project (**Ctrl+S**).

### Try an event at once

**▶ Test draft** (**F9** in this window) plays a copy of the map with the event as it is now. The window stays open and nothing is saved. Click the preview to choose where Link
begins. **Stop test** ends it. The event's trigger and its conditions count as in the game: a page that waits for a switch does not run while the switch is off.

## Pages and their conditions

A *page* is one state of an event: its own conditions, appearance, trigger and commands. An event has one page or
more. **The game takes the last page whose conditions all hold.** A chest is the usual case: page 1 gives the item,
page 2 (condition: self switch A is on) only says it is empty.

The pages' buttons: **New page**, **Copy page**, **Paste page**, **Delete page** (an event keeps one page),
**Clear page**.

Under **Only if…** a page has five conditions. Each is used only when ticked, and the page is at work while every ticked one holds. Switches and variables are
explained on the page [The story](GD-Editor-Story#switches-variables-and-self-switches).

| Condition | It holds when |
|---|---|
| **Switch** | The switch chosen is ON |
| **Switch** (a second one) | The switch chosen is ON |
| **Variable** | The variable chosen is at least the number typed |
| **Self switch** | The event's own switch A, B, C or D is ON |
| **Item** | Link has the item chosen |

## Appearance

**Appearance & movement** says how the event looks in the world while the page is at work: one of the game's sprites or of yours, drawn
with its own graphics and colours on any map, or **(none: an invisible event)**. **Find...** shows them as pictures. The commands start where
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

### A material of its own

**Entity material**, with **Override material for this page** ticked, draws this event in another way than its enemy or person in the database: other colours, lighter or darker, see-through,
glowing, a white shape. The settings are those of an [enemy's material](GD-Editor-Enemies#entity-material). Each page has its own: a ghost on page 1, solid on page 2.

### Effects and ambience

The tab **Effects & ambience** gives a page light, particles and a sound around it. They begin and end with the page, and the event needs no picture.

1. Choose a ready one: **Torch**, **Magic crystal**, **Smoke vent**, **Fairy aura**, **Falling leaves** or **Fountain**. Or **Add custom effects**.
2. Change what you like:

| Part | What it sets |
|---|---|
| **Lighting** | **Emit world light**, its colour, how far and how strong, **Flicker**, **Pulse** |
| **Particle emitter** | Sparkles, embers, smoke, leaves or droplets: how many, how long, how fast and where to |
| **Placement & proximity** | A little beside the tile, or only when Link is near. **0** is always |
| **Positional ambience** | A sound that repeats, louder when Link is near. **Bring in a file...** takes yours |

3. **Test draft** shows it. **Remove all effects from this page** takes it away.

The light is seen in dark places, with the HD effects of the game's settings on. By day you see nothing of it. The 15 lights nearest are shown.

For a lantern or a campfire with nothing else to it, use **Place here › Ambient effects...** on the map: one click.

## Triggers

The *trigger*, under **When it runs**, is what starts the page's commands.

| Trigger | The commands start |
|---|---|
| **Action button** | When Link stands facing the event (or on it) and presses A |
| **Player touch** | When Link touches it: with a graphic, he bumps into it; without one, he walks onto its tile |
| **Autorun** | At once, with Link held still, over and over while the page is at work |
| **Parallel process** | Over and over, while the game goes on |
| **When Link comes into the map** | Once, each time Link comes into the map |
| **Called by another event** | Only when another event (**Call event**) or a puzzle calls it |
| **Hit by a weapon or tool** | When the attack you choose touches the event |
| **Player steps off** | When Link leaves the tile |
| **Block lands on tile** | When a block Link pushes comes to rest on the tile |
| **Last enemy defeated** | When the last enemy of the map falls |
| **When a scene of the game's story happens** | When the scene chosen happens, wherever Link is |

> **Warning:** An Autorun page holds Link until the page is no longer at work. One of its commands must change a
> switch, a self switch or a variable, erase the event or transfer Link. The editor warns when nothing
> in the page stops it, and **Check my game for problems** lists such pages.

## The command list

The list reads from top to bottom. Each line begins with ◆; the commands inside a block are indented; the last
line, a lone ◆, is where commands are added at the end.

| To | Do |
|---|---|
| Add a command | **Add command** (above the line chosen, or at the end), or a double click on the last line |
| Change a command | Double click it, or **Edit...** (Enter) |
| Move commands | **↑** and **↓** (Alt + Up, Alt + Down), or drag the lines |
| Copy, cut, paste, duplicate, delete | The buttons under the list, the right click, or the keys |
| Undo a change in the list | **Undo** (Ctrl+Z; Ctrl+Y redoes) |

**Add command** opens the window **Event commands**: every command at the left, by group, the ones used last first,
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
| **Give an own item** | Gives or takes away one of the project's own items (see [Items of your own](GD-Editor-Items)) |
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

### Enemy actions

These commands change an enemy while the game goes on. Most of them work on *the selected enemy*: begin with **Select an enemy on the map**, or with **Spawn an enemy or variant**, which selects
the new one.

| Command | What it does |
|---|---|
| **Select an enemy on the map** | The nearest living enemy of a kind, not farther than you say |
| **Spawn an enemy or variant** | A new one appears, on a tile or at this event, and is the selected one |
| **Change enemy movement** | It walks in another way |
| **Fire a projectile** | One shot, now |
| **Set repeating projectile attack** | A shot again and again. 0 stops it |
| **Change an enemy trait** | Gives or takes a [trait](GD-Editor-Enemies#traits): it can begin to fly, or catch fire |
| **Set enemy tactics** | One of the [ways to move](GD-Editor-Enemies#how-it-moves), with a speed, a distance and how far it sees |
| **Set enemy attack pattern** | Single shots, a fan, a ring or a burst, with the time before and after |
| **Give an enemy an attack plan** | The [attack planner](GD-Editor-Enemies#attacks-of-your-own). The commands can wait until the plan is done |
| **Stop an enemy's attack plan** | It stops |
| **Change enemy appearance** | It looks like another one. Its life and its attacks stay |
| **Change enemy palette**, **Grade enemy colors** | Other colours. Not for pictures you brought in yourself |
| **Set enemy pixel material** | See-through, glowing, a white shape |
| **Restore enemy control** | It is itself again: its steps, its look, its colours. Traits stay |

**A boss that changes at half its life:** an event with the trigger **Parallel process**, a **Conditional branch** on *An enemy's health at most* 50, and in it **Show text**,
**Give an enemy an attack plan** and **Control self switch**, so that it happens once.

### Animation & effects

| Command | What it does |
|---|---|
| **Play an actor animation** | A person, an enemy or Link plays an animation: one of yours, or one of the game's poses |
| **Flash an actor's colors** | It flashes, as when it is hit |
| **Explode an actor** | It bursts, and stays or is gone for this visit. Only to look at: it hurts nobody |
| **Play a visual effect** | Sparkles, sparks, dust, or an effect from the database |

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
