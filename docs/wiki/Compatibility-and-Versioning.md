# Compatibility and versioning

Three things have a version: Triforge, the modding API, and each mod. This page says which mods a game loads, what
the API promises from one version to the next, and how to number a mod's own versions.

## The three versions

| Version | What it is | Where it shows |
|---|---|---|
| Triforge's | The version of the programs: the game, the launcher, the GD Editor. Three numbers (`1.0.0`). | The launcher; `Game.Version` for a mod. |
| The modding API's | The version of what mods can use, `Triforge.Api`. Two numbers, major and minor (`14.0`). | `ModApi.Version`. |
| A mod's | Its author's: major, minor, fix (`1.2.0`). | The mod's `Version`. |

Triforge's version and the API's are counted apart.

## Which mods a game loads

A mod records the version of the API it was built with: it is read from the mod's library, not written by hand. The
game then loads the mod when both hold:

1. **the same major version** as the game's API;
2. **a minor version not above** the game's.

| The mod was built with | The game has | Loaded? |
|---|---|---|
| 14.0 | 14.0 | Yes. |
| 14.0 | 14.3 | Yes: a minor version only adds. |
| 14.3 | 14.0 | No: the mod may use what that game does not have. The player updates Triforge. |
| 13.0 | 14.0 | No: another major version. The mod needs its author's update. |
| 15.0 | 14.0 | No: the mod is made for a newer Triforge. The player updates Triforge. |

A mod that is not loaded stops nothing else: the game starts without it, and the loading screen and the log say why
in words, for example:

```text
made for an older Triforge (modding API 13.0, this game has 14.0): it needs its author's update
made for a newer Triforge (modding API 14.3, this game has 14.0): update the game
```

The same rule is applied when the `.tfmod` is made, and when a package is installed.

## What the API promises

- **A minor version only adds.** Every type and member a mod uses is still there, with the same meaning, in every
  later minor version of the same major version. A mod built for 14.0 runs unchanged on 14.1, 14.2 and so on.
- **A major version may break mods.** Types and members may be renamed, changed or removed. A mod is then built
  again with the new API, and published as a new version of the mod.
- **Every version of the game is the same for a mod.** A mod is written once and runs whatever official version of
  the game the player's data comes from: the API names things, and the engine finds them in that version.

The changes of each version of the API are listed in `docs/API-CHANGELOG.md` of Triforge's repository.

## What is outside the promise

- **`Game.Memory`**, the game's RAM read and written by address or by name. It gives the original game's own
  memory, as the game's code lays it out; it is there for what the API does not cover yet. The API's objects are the
  promise, the memory under them is not.
- **The game's own libraries under the API** (`Triforge.Game`, `Triforge.Engine`, the program). A mod builds against
  `Triforge.Api` and `Triforge.Presentation` only. A mod that references the libraries under them may stop working at
  any version, the game's log warns about it, and such a mod cannot be made into a `.tfmod`.
- **What is not public.** Only public types and members of the reference are the API.

## A mod's own versions

- **A published version is never replaced.** Once a `.tfmod` is given to players, that file is that version for
  good: a correction is a new version, with a new number. The catalogue enforces it
  ([Publishing a mod](Publishing-a-Mod#the-catalogue)): its index names each version's SHA-256, and the launcher
  refuses any other file.
- **Players who play together need the same versions.** A server takes only players who have exactly its mods at
  exactly its versions ([Multiplayer](Multiplayer)). That is why old versions stay available.
- **Saved data crosses versions.** A game file saved with an older version of a mod is loaded by a newer one;
  `context.FileData.SavedVersion` says which version last saved it.
- **Dependencies name the oldest version that suits**: `"Seasons>=2.0"`. A mod whose dependency is missing or too old
  is not loaded, and the loading screen says which one.

A common way to number a mod: raise the fix number for a correction, the minor number when something is added, the
major number when saved data or other mods relying on yours must change.

## When the API changes its major version

1. Install the mod kit of the new version of Triforge and build the mod again; the compiler names every type and
   member that changed.
2. Read that version's section of `docs/API-CHANGELOG.md` for what replaces them.
3. Raise the mod's `Version` and publish it as a new version. The older version stays listed for players who stay on
   the older Triforge: Browse offers each player the newest version their game loads.
