# Profiles

A profile is a separate way of playing the game: it has its own mods, its own three game files, its own settings and
its own backups. Profiles do not touch each other, so one can hold the original game with no mod and another a set of
mods, each with its own saves.

Each profile is one folder, `Profiles\<id>\`, inside the Triforge folder
([where it is on your system](Installing#where-your-files-are)). The id is made from the name the profile was created with:
lowercase letters, digits and dashes.

| In `Profiles\<id>\` | What it is |
|---|---|
| `Mods\` | The profile's mods. `Mods.off\` holds those turned off. |
| `saves\` | Its game files and what goes with them. |
| `settings.json` | Its game options. |
| `backups\` | The copies of its game files. |
| `profile.json` | Its name, your notes, when it was last played, its picture, the game data it plays. |

At its very first start the launcher makes one profile, "My game".

## Where profiles are shown

- **Home**: the **Profile** picker above **Play** chooses the profile that Play starts. Under it, "Your profiles"
  shows a card for each; the selected one is marked "▶ Selected".
- **Profiles** (menu on the left): a card for each profile, with its time played, its number of game files and mods,
  and the first line of its notes. Each card has a **Play this profile** button and a **Delete this profile** button.
  Clicking a card opens the profile's page.

## Creating a profile

1. Press **+ New profile**, on the Home page or the Profiles page.
2. Type its name and press **Create**.

The profile's page opens. The profile is empty: no mod, no game file. It plays the original game.

A profile is also made by installing a mod into "A new profile" (see
[Installing and updating mods](Installing-Mods#installing-a-mod-into-profiles)).

## A profile's page

The top of the page shows the profile's name, its time played, when it was last played and its achievements.
Under it, one bar:

| In the bar | What it does |
|---|---|
| **Game data** | The game data this profile plays. The list chooses another one, and ends with **+ Add game data…** and **Add a shared game…**. See [Game data](Game-Data). |
| **Play** | Starts the game with this profile. The line beside it says which game file was played last, for example "Last game: file 1 “LINK”", or "No game file yet: a new adventure starts." |
| **Back up** | Makes a copy of the profile's game files now. |
| **More** | **Duplicate**, **Share…**, **Export the game files…**, **Import game files…**, **Open the folder** (**Show in Finder** on macOS, **Show in Files** on Android), **Delete this profile…**. |

Then four tabs:

| Tab | What it holds |
|---|---|
| **Overview** | **Game files** (the three slots: name, hearts, pendants and crystals, time played, the place), **My notes**, **Achievements**, **Mods**, **Picture**, **Backups**. |
| **Mods** | The profile's mods: turning them on and off, updating, removing. See [Installing and updating mods](Installing-Mods#a-profiles-mods). |
| **Achievements** | See [Achievements](Achievements). |
| **Game options** | The game's options for this profile. See [Game options](Game-Options). |

On Android the page has no tabs: under **Play**, one line opens each of these parts, and the three dots at the top hold
what **More** holds here.

Backups, exporting and importing game files are described in [Saves and backups](Saves-and-Backups).

While the game runs, the Play buttons show "Playing…" and the profile's game data cannot be changed. Deleting a
profile, changing its mods and bringing back or importing game files are refused with "Close the game before changing
its files."

## Renaming

Press the pen beside the profile's name at the top of its page, type the name, press **Rename**.

## Notes

**My notes**, in the Overview tab, is a free text kept with the profile: where you are, what is next, a seed to try.
It is saved as you type. Its first line is shown on the profile's card in the Profiles page.

## The profile's picture

After 5 to 15 minutes of play (drawn at random), the game keeps a short clip of your own game: 10 seconds, once. It
never films that profile again.

The **Picture** panel of the Overview tab lists the profile's clips. Click one to make it the profile's picture: it
plays behind the top of the profile's page and behind Play on the Home page, and a still of it is on the profile's
cards. A profile that was never played has no clip: "Play this profile to get pictures of it."

The clip is made of pictures of your own game, kept on your computer in the profile's `saves\moments\`. To have
another one taken, delete it there.

## Duplicating

**More > Duplicate** makes a copy of the profile, named after it with "(copy)": its mods, game files, settings and
notes. Its backups are not copied.

## Sharing and importing a profile

**More > Share…** writes the profile as one `.zip` file, where you choose. It holds the profile's mods, settings and
notes. It holds no game file and no backup.

To use a shared profile:

1. Open the Profiles page and press **Import a profile**.
2. Choose the `.zip` file.

A profile is made from it, with its name, or the name followed by a number when a profile has that name already. A
file that is not a shared profile is refused: "this file is not a Triforge profile (no profile.json in it)".

A shared profile holds no ROM and no game data. If the game data it played is not on your computer, the profile asks
which one to play: see [Game data](Game-Data#which-profile-plays-which).

## Deleting

1. Press **More > Delete this profile…** in the profile's page, or the **Delete this profile** button of its card.
2. Confirm: "Its mods, game files, settings and notes go with it."

The profile is not erased at once. Its folder is moved to `LauncherData\deleted\`, under a name that holds the time
and the profile's id.

## Removed things

Everything the launcher removes is moved to `LauncherData\deleted\` instead of being erased: deleted profiles, mods
removed from a profile or from the library, removed game data.

- **Settings > Removed profiles and mods** shows how many items are kept and their size.
- **Delete for good…** erases them all. This cannot be undone.
- The launcher has no button to bring one back. Until they are deleted for good, the folders are still there and can
  be moved back by hand, with the launcher closed: a profile's folder goes back into `Profiles\`.
