# GD Editor: Database

The database of the [GD Editor](GD-Editor) holds what the game is made of beyond its maps: characters, items,
shops, dungeons, music, sounds, screens, texts, pictures and colours. It also holds what is your own: enemies,
people, items, tilesets, common events and files.

## Opening it

Press **F8**, or **Database** in the toolbar, or **Tools › Database...**.

| Part | What it does |
|---|---|
| The list at the left | The pages, by section |
| **Simple** / **Advanced** | Simple shows the game in plain words. Advanced also shows the game's numbers (in hexadecimal) and the section **Advanced** |
| The search field | Searches the whole database by name |
| **OK** / **Cancel** | OK keeps the changes; they are written to the game data when you save in the editor |

## The ● mark and putting the game's back

A thing that is no longer as in the original game carries a mark: a ● after its name in a list, a gold dot on a
character's card ("Changed in this game data").

**Put the game's back** on its page makes it as in the game again. **Tools › What I changed...** lists everything
changed in the whole game data: see [Testing and sharing](GD-Editor-Testing-and-Sharing#what-i-changed).

## The pages

### Characters

| Page | What it edits |
|---|---|
| **Link** | Link's pictures, colours and poses, his sword's beam, his speeds |
| **Enemies** | The game's enemies |
| **Bosses** | The dungeons' guardians and their parts |
| **People** | The people and animals of the world |
| **Traps** | Sparks, rollers, laser eyes, spike blocks... |

Enemies, Bosses, People and Traps show one card for each character, drawn as the game draws it, with its hit
points. The character chosen has tabs:

| Tab | What it edits |
|---|---|
| **Look** | Its pictures (a click paints one in the Pixel Studio, the editor's pixel editor), colours of its own, a look of its own with its animations |
| **Says** | For a person of the game who talks or gives something: what it says and gives |
| **Stats** | Its life and the damage of its touch, in plain words |
| **Drops** | What it leaves when beaten |
| **Where** | The maps the game puts it on |

A picture painted goes into the game's sheet tiles: every sprite that shows the same tiles changes with it. A look
of its own does not have that limit.

### Things

| Page | What it edits |
|---|---|
| **Items** | Your own items; the magic each magic item takes; the damage of each weapon by kind of enemy; **What Link carries** (the most hearts, magic, rupees, bombs and arrows); **Items Link gets** (each item's name, its text, the picture Link holds up) |
| **Drops** | What beaten enemies leave: the game's seven prize packs, and how often |
| **Shops** | What each shop sells, and at what price |

### World

| Page | What it edits |
|---|---|
| **Dungeons** | Each dungeon's boss, reward and rooms |
| **Places** | The places' names and the overworld's scenery sheets |
| **Game start** | What a fresh game file begins with |
| **Story** | The game's story as switches and variables, and its gates |
| **Common events** | The list of common events and how each runs; **Edit the common events...** opens their window |
| **Tilesets** | Your own tilesets |

### Sound

| Page | What it edits |
|---|---|
| **Music** | Each of the game's music tracks, played from a file of yours instead |
| **Sounds** | Each of the game's sound effects, played from a file of yours instead |

### Screens

| Page | What it edits |
|---|---|
| **System** | The project's name, its title screen, the system music and sounds |
| **Resources** | Your own files and where each is used |
| **HUD** | The top of the screen: the places of its parts |
| **Menus & title** | The pictures of the HUD, the menus, the title and the file select |
| **Texts** | Every message of the game, shown in the game's own text box; **+ New message** adds one of your own |

A game data holds its texts in every language of its ROM. The Texts page chooses the language edited; the game
plays the one its player chose.

### Advanced

Shown with **Advanced** only.

| Page | What it edits |
|---|---|
| **Link's sheet** | Link's whole sheet, his poses, his gloves' colours; **Import .zspr...** and **Save as .zspr...** |
| **Sheets** | The game's sheets of pictures, made of tiles of 8 × 8 pixels |
| **Colours** | The game's palettes |
| **Graphics sets** | Which sheets a map loads for its sprites |
| **Own looks** | The sprites and effects given pictures and animations of their own |
| **Other sprites** | Things to pick up, things of the world, shots, effects |

## System

- **The project's name**: shown on the simple title and in the launcher's list (40 characters at most). A game
  data opened without a project has no name to change.
- **The title screen**, one of three:

  | Choice | What the player sees |
  |---|---|
  | **The game's title** | The triforce, the logo and the sword, then the story told while it waits |
  | **A simple title** | The project's name on a plain screen, waiting for Start |
  | **A picture of yours** | Your own PNG picture, as big as the screen (256 × 224 pixels or more), waiting for Start. **Choose a picture...** picks it |

  An empty project has the simple title unless you choose another; a project of the real game has the game's.
- **System music and sounds**: the game's tracks and sounds for fixed moments. A click on one opens its page
  (Music or Sounds), where a file of yours can play instead. The moments: Title, File select, Boss battle, Boss
  beaten, Item fanfare (music); Menu cursor, Menu open, Menu close, Error, Low health, Item got, Secret found
  (sounds).

## Music and sounds

Each of the game's tracks and sound effects can be played from a file of yours.

1. Open **Music** or **Sounds** and choose a track or a sound.
2. Choose your file: OGG, MP3 or WAV.
3. Listen to it on the page, and set its volume.

A music file loops; a sound file is played once, in place of the game's sound. **Put the game's back** removes your
file. An event can also play any music or sound file directly: see the commands **Play a music file** and
**Play a sound file** in [Events](GD-Editor-Events#sound--screen).

## Your own enemies, bosses and people

A character of your own behaves like one of the game's, with its own name, numbers, colours and look.

1. Open **Enemies**, **Bosses**, **People** or **Traps**.
2. Press **New...** and choose, under "It behaves like...", the game's character whose behaviour it takes.
3. On its **Stats** tab, give it its name and its numbers. On its **Look** tab, give it colours of its own or a
   look of its own (pictures and animations in free colours).
4. Put it on a map: in the event layer, it is in the chipset under its kind, by its name.

**Duplicate** on any character does the same from that character. **Remove** takes one of yours away: where it was
put on the maps, the game's character it was made from takes its place.

## Your own items

An item of your own shows in the game's item menu, on pages after the game's items, and is used with the Y button.

1. Open **Items** and choose **New item...**.
2. Set what is asked:

   | Setting | Meaning |
   |---|---|
   | **Choose its icon...** | A PNG of 16 × 16 pixels (from a bigger picture, its top left 16 × 16 is taken) |
   | **Its name** | In the item menu: letters A-Z and spaces, 16 at most |
   | **What it does** | Shoots an arrow (no bow needed); places a bomb; shoots the fire rod's flame; shoots the ice rod's shot; makes a Somaria block; a blast in front of Link; runs a common event |
   | **Magic used** | Each time it is used, from 0 (none) to 128 (the full meter) |

3. Give it to Link with the event command **Give an own item**, which also takes it away.

**Remove** takes the item away; the events that gave it then give nothing.

## Tilesets

Tiles of your own from a PNG of 16 × 16 pixel tiles, each given its type, then chosen in a map's properties. The
whole procedure and the list of types are in [Maps](GD-Editor-Maps#your-own-tilesets).

## Common events

The page lists the common events and how each runs. Making and editing them is described in
[Events](GD-Editor-Events#common-events).

## Game start

What a fresh game file begins with. The original game gives three hearts and nothing else. A file made from the
name screen with this game data gets what is set here, and so does Test play.

| Card | What it sets |
|---|---|
| **Life & money** | Hearts (1 to 20), Magic (none, a quarter, half, full), Rupees (0 to 999), Bombs (0 to 50), Arrows (0 to 70) |
| **Items owned** | Each item: a click gives it at the start or takes it away |
| **Where it starts** | The story's step: The start (the rainy night), The uncle's sword taken, Zelda rescued (at the sanctuary), Agahnim beaten (the Dark World); and the place |

In a project, the tile Link starts on is set on the map itself: see
[Events](GD-Editor-Events#set-links-start-here).

## Story

The game's story as switches and variables of its own (listed on the page, and usable in every event: see
[Events](GD-Editor-Events#switches-variables-and-self-switches)), and the story's *gates*: the moments where the
game checks its story before letting Link on.

| Gate | The game's own rule |
|---|---|
| **The Master Sword** | Link has the three pendants |
| **The castle's barrier** | Link has the Master Sword (he cuts it) |
| **Ganon's Tower** | Link has the seven crystals |
| **Link's form in the Dark World** | Link has the Moon Pearl |

Each gate opens on one of six rules: **The game's**, **Always open**, **Never open**, **A switch is on**,
**A variable is at least**, **Link has an item**.

## Resources

**Resources** (also in the toolbar and in **Tools › Resources...**) lists every file of your own in the game, each
with where it is used. The game's own pictures and sounds are not listed: they come from the player's ROM.

| Filter | What it lists | File formats |
|---|---|---|
| **Music** | The files played in place of the game's tracks | OGG, MP3, WAV |
| **Sounds** | The files played in place of the game's sound effects | OGG, MP3, WAV |
| **Pictures** | The pictures Link holds up, your items' icons, the title picture, the looks of your own | PNG |
| **Tilesets** | Your tilesets and the maps that use each | PNG |
| **Sheets** | The game's sheets of pictures you painted over | Painted in the editor |

For the resource chosen:

| Button | Effect |
|---|---|
| **Go to its page** | Opens the page where it is given its use |
| **Export a copy...** | Saves a copy of the file |
| **Replace with a file...** | Another file of yours in its place |
| **Put the game's back** | Removes your file; the game's own is used again (a tileset: **Remove**) |

**Add...** leads to the page where each kind is added and given its use: Music, Sounds, Items, Tilesets, System,
Enemies. **Export all...** copies every file of yours into a folder, sorted by kind.

Your files are kept with the game data when you save, and travel with the game when you share it: see
[Testing and sharing](GD-Editor-Testing-and-Sharing#sharing-your-game).
