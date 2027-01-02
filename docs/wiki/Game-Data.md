# Game data

A game data is the file the game reads: the maps, the graphics, the music and the texts of one version of
*A Link to the Past*, made by the launcher from your own ROM. Triforge ships none: every game data on your computer
was made there, from a ROM you gave.

The launcher's **Game data** page (menu on the left) lists every game data you have.

| Column | What it shows |
|---|---|
| **Name** | Its name. At first "A Link to the Past (USA)", with the version's own name in the brackets. |
| **Version** | The version of the game, or what kind of game data it is (see [Projects](#projects)). |
| **Language** | The language of its texts: English, German, French, Japanese... |
| **Profiles** | The profiles that play it. |
| **Added** | When it was added. |
| **Size** | The size of the data file. |
| **Actions** | **Rename** (the pen) and **Remove** (the bin). |

Each game data is kept in its own folder in `LauncherData\roms\`. What that folder holds is described in
[First start and your ROM](First-Start-and-Your-ROM#what-the-launcher-does-with-your-rom).

## Adding a game data

1. Open **Game data** and press **+ Add game data**.
2. Drop your ROM on the card, or press **Choose the file…**.
3. The launcher names the version found and makes the data. You may type another name in **Name** meanwhile.
4. Press **Let's go** in the **Ready to play** dialog.

The files accepted and the answers to a refused ROM are the same as at the first start: see
[First start and your ROM](First-Start-and-Your-ROM#which-files-are-accepted).

[Parallel Worlds](Parallel-Worlds), a whole new adventure made by fans, is added the same way: its authors' patch in place of the ROM,
once your USA ROM is there. Other patches made by fans, translations first, are added the same way: see [Patches](Patches).

Giving a ROM that was added already adds nothing: the launcher says "Already there:" with its name.

## Several versions side by side

Any number of game data can be kept, one for each ROM: the USA version and the French one, for example. The playable
versions are listed in [Supported game versions](Supported-Game-Versions). One game data serves every profile that
plays it; it is never copied into a profile.

## Which profile plays which

Each profile plays one game data, shown in the **Game data** selector of its page, next to **Play**.

To change it:

1. Open the profile's page.
2. Click **Game data** and choose another one in the list.

A profile's game files stay with the profile when its game data changes. Parallel Worlds is another game: it has its own game files
in the profile.

When a profile has no game data chosen (a new profile, an imported one, or one whose game data was removed), Play
decides:

| Game data on your computer | What Play does |
|---|---|
| None | Opens the "Your copy of the game" dialog, which asks for a ROM. |
| One | Uses it. |
| Several | Opens the **Which game?** menu. |

In **Which game?**, choose with a click or the arrow keys, then press **Play** or Enter; a double click chooses and
plays. The profile keeps that choice. With several game data, the line under Play on the Home page names the one the
selected profile plays.

The game data of a profile cannot be changed while that profile is being played.

## Renaming and removing

- **Rename**: press the pen, type the name, press **Rename**. The name is yours; it changes nothing in the game.
- **Remove**: press the bin and confirm. The profiles that played it ask for a game data the next time they play. A
  game data cannot be removed while the game runs.

A removed game data is moved to `LauncherData\deleted\` (see [Removed things](Profiles#removed-things)). A game data
made from a ROM can simply be added again from that ROM.

> **Warning:** A project or a shared game cannot be made again from a ROM. Removing it removes the work it holds; it
> is kept only until the removed things are deleted for good.

## Projects

A project is a game of your own, made with the GD Editor (the Game Data Editor) from one of your game data. It is a
whole game data with an id of its own, listed with the others and played the same way, with the profile's mods.

The **Version** column tells them apart:

| Version column | What it is |
|---|---|
| A version's name, such as "USA" | A game data made from a ROM. |
| "USA + …" | That version with a [patch](Patches), whose name follows. |
| "Project · empty game" | A project that began as an empty game. |
| "Project · the real game (USA)" | A project that began as the whole game, here the USA version. |
| "Changed · from …" | A game data changed with a tool, and the one it came from. |

A project is made from the launcher's **Tools** page: **Open the GD Editor**, then **New project** (**Start blank**, **Edit a copy** or
**Learn with The Lost Gem**). The project is a copy: the game data it was made from stays as it is.

To play a project, choose it as a profile's game data, as any other.

## Shared games

A shared game is a game someone made with the GD Editor, written as one `.tfgame` file. It holds only what its author
made, and nothing of the original game. To play it, the launcher rebuilds it from your own ROM, which must be the
same version as the one its author used.

1. Add the game data of that version first, if you do not have it ([Adding a game data](#adding-a-game-data)).
2. Open **Game data** and press **Add a shared game…**. The same entry is in a profile's **Game data** list.
3. Choose the `.tfgame` file.
4. The launcher rebuilds the game and checks every part of it, then lists it as a game data of its own.
5. When you added it from a profile's page, the launcher offers to play it there: **Play it here** or **Not now**. It
   can be chosen in any profile afterwards.

| The launcher says | What to do |
|---|---|
| "A shared game holds only what its author made: it is played with your own ROM of A Link to the Past. Add it first (Game data)." | You have no game data made from a ROM yet. Add one. |
| "This game is played with A Link to the Past (France). Add that ROM first (Game data), then this game." | The game was made from another version than the ones you have; the version is named. Add the game data of that version. |
| "This file is not a shared game." | The file is not a `.tfgame`, or it is damaged. |
| "This shared game is not whole." | The file is incomplete: get it again. |
| "This game was shared by a newer Triforge: update Triforge to play it." | Your Triforge is older than the one the game was shared with. |

Making and sharing a game is described in [Testing and sharing](GD-Editor-Testing-and-Sharing).
