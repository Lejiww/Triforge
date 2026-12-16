# Publishing a mod

A mod is shared as **one file**, a `.tfmod`. There are two ways to give it to players:

- **the catalogue**: the mod is listed in the launcher's Browse page, and the launcher downloads, checks and installs
  it for the player;
- **the file itself**: you give the `.tfmod` to the players, who add it in the launcher.

This page goes from the mod's project to a published version, then to its updates.

## What a mod says about itself

In its class:

| Property | What it is |
|---|---|
| `Id` | Its internal name: letters, digits and `_`, starting with a letter, 64 characters at most. Never change it once published: saved data, other mods and the catalogue use it. |
| `Name` | The name players see. |
| `Version` | Major, minor, fix. |
| `Author`, `Description`, `Website` | Shown on the mod's page. |
| `Dependencies` | The mods it needs, loaded before it: an id (`"ExtendedPlus"`), or an id and the oldest version that suits (`"ExtendedPlus>=1.2"`). |

```csharp
public sealed class WinterMod : Mod
{
    public override string Id => "Winter";
    public override string Name => "Winter";
    public override Version Version => new(1, 2, 0);
    public override string Author => "Me";
    public override string Description => "Snow over the whole world.";
    public override string Website => "https://example.org/winter";
    public override string[] Dependencies => new[] { "Seasons>=2.0" };

    public override void LoadServer(ModServer server) { }
    public override void Load(ModContext context) { }
}
```

The version of the modding API the mod is made for is not written anywhere by hand: it is the version of the API the
mod was built with. [Compatibility and versioning](Compatibility-and-Versioning) says which games then load the mod.

Some ids are kept and cannot be used: `Triforge`, `MapEvents`, and the names Windows keeps for its devices (`CON`,
`PRN`, `AUX`, `NUL`, `COM1` to `COM9`, `LPT1` to `LPT9`).

## What players see of it

The project's `Package` folder holds what players see of the mod beside its name and description: `icon.png`
(square, 256 x 256 is good), `banner.png` (wide, about 3.5 : 1, 800 pixels wide or more), `screenshots/`, and
`package.json` (its website, license, tags and what changed in this version). The publish panel of Visual Studio
(right click on the project, **Publish**) sets all of them.

## Making the file

In Visual Studio: **Publish**, then the panel's **Compile**, which asks where to save the file. In a terminal, from
the mod's folder:

```text
dotnet publish -p:PublishProfile=Triforge
```

The mod is built in Release and checked, and the file is written in the project's `.triforge\Packages` folder as
`<Id>-<Version>.tfmod` (`Winter-1.2.0.tfmod`). The mod is read as the game reads it: if the file is made, the game
will take the mod.

## What is in a `.tfmod`

A zip archive: the mod's library, its `Content` and `Data`, its pictures, and `mod.json`, written by the build
from the mod's code and its `Package` folder, never by hand. `mod.json` holds the mod's id, name, version, the
modding API it was built with, its dependencies, and a SHA-256 of every file of the package: a file damaged or changed
is refused by the game, and nothing is installed.

**A mod never holds anything of the original game**: no ROM, no game data, no graphics, music or texts taken out of
it. Each player brings their own game; a mod changes it through the API. Every build warns (`warning TFGAME`) for
each ROM or game data file found in the mod, and the package refuses them. The check knows those files, not a
picture or a sound taken out of the game and converted: that stays the author's responsibility.

## The catalogue

The catalogue is the list of mods the launcher's **Browse** page shows. It is a GitHub repository,
[Lejiww/Triforge-mods](https://github.com/Lejiww/Triforge-mods), and it holds no mod: only an index.

- **The index** has one file per mod, `mods/<Id>.json`. It says who made the mod, what it is, and lists every
  version published, each with the address of its `.tfmod` and the SHA-256 of that file.
- **The mod's files stay with their author**: each `.tfmod` is an asset of a release of the author's own GitHub
  repository.
- **An author publishes by pull request**: a pull request that adds `mods/<Id>.json`, or adds a version to it.
- **A check runs on every pull request** (below). Nothing of a package is ever run by it.
- **Merging is the moderation**: a mod is in the catalogue once its pull request is merged.
- **An id belongs to its first author**: only they publish later versions under it.
- **A published version is never replaced.** A fix is a new version, with a new number. Every version stays listed,
  because players who play together need exactly the same versions of the same mods.

What the launcher does for a player: it reads the index, downloads the `.tfmod` from the address the index gives,
computes its SHA-256, refuses the file if it is not the one the index names, then installs it.

> **Note:** Being listed says where a file comes from and that it is the file its author published. It does not mean
> the mod's code was reviewed. A mod is a program that runs on the player's computer.

## Publishing to the catalogue

### 1. Make the `.tfmod`

As above: `dotnet publish -p:PublishProfile=Triforge`. Try that very file in the game before publishing it: a
published version cannot be replaced.

### 2. Create a release in your repository

In your mod's own GitHub repository, create a release (a tag named after the version is the usual way, `v1.2.0`)
and attach the `.tfmod` to it. The file's address is then:

```text
https://github.com/<you>/<repository>/releases/download/<tag>/<Id>-<Version>.tfmod
```

Do not change or delete that file afterwards: the index names its SHA-256, and the launcher refuses any other file.

### 3. Compute its SHA-256 and its size

The SHA-256 is written in lower-case hexadecimal, the size in bytes.

Windows (PowerShell):

```powershell
(Get-FileHash .\Winter-1.2.0.tfmod -Algorithm SHA256).Hash.ToLower()
(Get-Item .\Winter-1.2.0.tfmod).Length
```

Linux:

```sh
sha256sum Winter-1.2.0.tfmod
stat -c %s Winter-1.2.0.tfmod
```

macOS:

```sh
shasum -a 256 Winter-1.2.0.tfmod
stat -f %z Winter-1.2.0.tfmod
```

### 4. Write `mods/<Id>.json`

The file is named after the mod's id, exactly: `mods/Winter.json` for the mod whose `Id` is `Winter`.

```json
{
  "id": "Winter",
  "name": "Winter",
  "author": "Me",
  "description": "Snow over the whole world.",
  "website": "https://example.org/winter",
  "repository": "https://github.com/example/winter",
  "license": "MIT",
  "tags": ["weather", "graphics"],
  "icon": "https://raw.githubusercontent.com/example/winter/main/Package/icon.png",
  "banner": "https://raw.githubusercontent.com/example/winter/main/Package/banner.png",
  "screenshots": [],
  "versions": [
    {
      "version": "1.2.0",
      "api": "14.0",
      "dependencies": ["Seasons>=2.0"],
      "url": "https://github.com/example/winter/releases/download/v1.2.0/Winter-1.2.0.tfmod",
      "sha256": "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08",
      "size": 48213,
      "date": "2026-12-24",
      "changes": "Snow on the roofs of Kakariko."
    }
  ]
}
```

| Field | What it is |
|---|---|
| `id` | The mod's `Id`. The same as the file's name and as the `id` in the package's `mod.json`. |
| `name`, `author`, `description` | As players see them in Browse. |
| `website` | The mod's page, if it has one. |
| `repository` | The author's GitHub repository, where the releases are. |
| `license` | The license the mod is shared under. |
| `tags` | A few words Browse filters by. |
| `icon`, `banner` | Optional: the addresses (https) of the mod's pictures. |
| `screenshots` | The addresses (https) of pictures of the mod; may be empty. |
| `versions` | Every version published, each as below. A version is added to this list, never changed or removed. |

For each version:

| Field | What it is |
|---|---|
| `version` | The mod's `Version`, as in the package's `mod.json`. |
| `api` | The modding API the version was built with (`mod.json` says it: `api`). |
| `dependencies` | The mods it needs, as its code gives them (`"Seasons>=2.0"`); `[]` when it needs none. |
| `url` | The address of the `.tfmod`: https, an asset of a release of your repository. |
| `sha256` | The file's SHA-256, 64 lower-case hexadecimal characters. |
| `size` | The file's size in bytes. |
| `date` | The day the version was published. |
| `changes` | What changed in this version. |

### 5. Open the pull request

Fork [Lejiww/Triforge-mods](https://github.com/Lejiww/Triforge-mods), add your `mods/<Id>.json`, and open a pull
request. One pull request per mod.

### 6. Read what the check says

The check runs by itself on the pull request and says what it refuses. It verifies:

| What | The rule |
|---|---|
| The file's shape | Every field has the type and the form the tables above give. |
| The id | It is the file's name, and it is not a reserved id. |
| The package | It is downloaded from `url`; its SHA-256 and its size are the ones the file gives. |
| The package's `mod.json` | Its id, version, API and dependencies are the ones the file gives. |

The package is opened and read, never run. Correct what the check names and push again to the same pull request.

### 7. Merged: the mod is listed

Once the pull request is merged, the launcher's Browse page shows the mod.

## Publishing an update

1. Raise the mod's `Version` and make the new `.tfmod`.
2. Create a new release in your repository with the new file.
3. Add a new entry to `versions` in your `mods/<Id>.json`, with the new address, SHA-256, size, date and changes.
   Leave the older entries as they are.
4. Open a pull request. The check runs on the new version.

A mistake in a published version is corrected the same way: a new version. The older one stays listed, so that
players who agreed on it can still play together.

On the player's side only the version counts. When a newer version is installed over an older one, files that are
gone are removed, and the mod's settings and the files it wrote are kept.

Game files saved with an older version are loaded by the new one: `context.FileData.SavedVersion` says which
version last saved the file, to bring old data up to date.

```csharp
if (context.FileData.SavedVersion is string saved && new Version(saved) < new Version(1, 2, 0))
    context.FileData.Set("snowDepth", 0);
```

## Sharing a mod outside the catalogue

The `.tfmod` is enough. Give the file itself (your own page, a release of your repository); the player adds it in the
launcher's **My mods** page, or drops it on the launcher's window, then installs it into the profiles they choose.

The launcher marks such a mod **Not from the catalogue** and asks the player to confirm before it installs it: no
index says who published that file. A `.tfmod` that is byte for byte a version listed in the catalogue is recognised
as that version, wherever the player got it.

## Playing together

Players joining a game must have the same mods at the same versions as the server. Say which version a server
runs where you share the mod. In the catalogue every version stays available; outside it, keep the older files
available yourself.

## Good to know

- One mod per file.
- The mod's `.triforge` folder is the kit's own copy of the game: never share it.
- A mod that references the game's own libraries under the API (`Triforge.Game`, `Triforge.Engine`, `Triforge`) is
  refused as a package: a mod goes through `Triforge.Api` and `Triforge.Presentation` only.
- [Rules and limits](Rules-and-Limits) lists what every mod must respect.
