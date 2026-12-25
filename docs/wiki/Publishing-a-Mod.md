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
[Lejiww/Triforge-mods](https://github.com/Lejiww/Triforge-mods).

- **An author sends the `.tfmod`, nothing else**: a pull request that adds the file to the repository's `incoming/`
  folder. Everything players see (name, author, description, pictures, version, API, the mods it needs) is read from
  inside the file: there is no form to fill in, no address, no SHA-256 to compute.
- **A check runs on every pull request** (below). Nothing of a package is ever run by it.
- **Merging is the moderation.** Once the pull request is merged, the catalogue publishes the package by itself: it
  becomes a release of the catalogue's repository, at an address that never changes, and the mod's page in the
  catalogue is written from it.
- **An id belongs to its first author**: the GitHub account that first publishes an id is the only one to publish its
  later versions.
- **A published version is never replaced.** A fix is a new version, with a new number. Every version stays listed,
  because players who play together need exactly the same versions of the same mods.

What the launcher does for a player: it reads the catalogue, downloads the `.tfmod`, computes its SHA-256, refuses
the file if it is not the one the catalogue names, then installs it.

> **Note:** Being listed says where a file comes from and that it is the file its author published. It does not mean
> the mod's code was reviewed. A mod is a program that runs on the player's computer.

## Publishing to the catalogue

> **Warning:** **No copyrighted content is accepted.** No ROM, nothing taken out of the game or of another game, no commercial
> music, no file you have no right to share, even changed. A package that holds any is refused, and a mod found to hold any is
> taken out of the catalogue. Work by others is accepted only under a license that allows it, with its author, source and license in a
> `CREDITS.txt` of the package. The full list is in the catalogue's
> [CONTRIBUTING.md](https://github.com/Lejiww/Triforge-mods/blob/main/CONTRIBUTING.md).

You need a GitHub account, nothing else.

### 1. Make the `.tfmod`

Fill in what players read: `Name`, `Version`, `Author`, `Description`, `Website` in the mod's code; the icon, the
banner, the screenshots, the license, the tags and what changed in its `Package` folder (see
[What players see of it](#what-players-see-of-it)). Then run the mod's **Publish** ([Making the file](#making-the-file)).
The catalogue asks for a name, an author, a description and a license.

### 2. Check it (optional)

With Python 3, from a copy of [Lejiww/Triforge-mods](https://github.com/Lejiww/Triforge-mods):

```
python tools/validate.py path/to/Winter-1.2.0.tfmod
```

It runs the pull request's checks and says what is wrong in plain words.

### 3. Upload it in a pull request

You upload your file to your own copy of the catalogue's repository (a *fork*), then ask for it to be added. Uploading
straight to [Lejiww/Triforge-mods](https://github.com/Lejiww/Triforge-mods) does not work: GitHub answers *"Uploads are
disabled. File uploads require push access to this repository."*

1. make your copy: **[Fork](https://github.com/Lejiww/Triforge-mods/fork)**, then **Create fork**; you land on
   `github.com/YOUR-NAME/Triforge-mods`;
2. **in your copy**, open the `incoming` folder, then **Add file** > **Upload files**;
3. drop your `.tfmod`, keep **Commit directly to the `main` branch**, then **Commit changes**;
4. back on the first page of your copy: **Contribute** > **Open pull request**, fill in the few lines asked, then
   **Create pull request**.

For your next mod or version, press **Sync fork** on your copy's first page (if GitHub offers to discard your old
commits, accept), then go on from step 2. GitHub's page takes files up to 25 MB: a bigger package goes with git or GitHub
Desktop, into your copy's `incoming` folder.

A pull request may hold several packages, and nothing else.

### 4. Read what the check says

The check runs by itself on the pull request and says what it refuses:

| What | The rule |
|---|---|
| The pull request | It only adds `.tfmod` files to `incoming/`. |
| The package | A `.tfmod` made by Publish: every file its `mod.json` lists is in it with the SHA-256 it gives, and no other; 95 MB at most. |
| What it says of itself | An id, a version, an API, a name, an author, a description and a license; `https` website. |
| Its pictures | In the package, PNG, JPEG, WebP or GIF, 4 MB each at most. |
| The game | No ROM and no game data in it, whatever their names. The rest is looked at before the merge. |
| The id | Well formed, not reserved, and yours (or new). |
| The version | Not published yet. |

The package is opened and read, never run. Correct what the check names, build the package again, and upload it to
your copy's `incoming` folder in place of the old one: the pull request
follows by itself.

### 5. Merged: the mod is listed

Once the pull request is merged, the mod appears in every launcher's Browse page within a few minutes.

## Publishing an update

1. Raise the mod's `Version`, update what changed, and make the new `.tfmod`.
2. Upload it in a new pull request, as the first time.

The mod's page in the catalogue (name, description, pictures, tags) is the newest version's. A mistake in a published
version is corrected the same way: a new version. The older one stays listed, so that players who agreed on it can
still play together.

On the player's side only the version counts. When a newer version is installed over an older one, files that are
gone are removed, and the mod's settings and the files it wrote are kept.

Game files saved with an older version are loaded by the new one: `context.FileData.SavedVersion` says which
version last saved the file, to bring old data up to date.

```csharp
if (context.FileData.SavedVersion is string saved && new Version(saved) < new Version(1, 2, 0))
    context.FileData.Set("snowDepth", 0);
```

## Sharing a mod outside the catalogue

The `.tfmod` is enough. Give the file itself (your own page, a download link); the player adds it in the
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
