# Publishing a mod

A mod is shared as **one file**, a `.tfmod`. Players put it in the game's `Mods` folder, or add it from the
launcher; the game installs it at its next start.

## What a mod says about itself

In its class:

| Property | What it is |
|---|---|
| `Id` | Its internal name, with no space or special character. Never change it once published: saved data and other mods use it. |
| `Name` | The name players see. |
| `Version` | Major, minor, fix. |
| `Author`, `Description`, `Website` | Shown on the mod's page. |
| `ApiVersion` | The version of the API the mod was written for. Set by the template. |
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

## What players see of it

The project's `Package` folder holds the mod's pictures: `icon.png` (square), `banner.png` (wide, about 3.5 : 1)
and `screenshots/`. The publish panel chooses them and sets the license, the tags and the list of changes.

## Making the file

In Visual Studio: **Publish**. In a terminal:

```text
dotnet publish -p:PublishProfile=Triforge
```

The panel builds the mod in Release, checks it, and writes the `.tfmod` in the project's `.triforge\Packages`.
The mod is read as the game reads it: if the file is made, the game will take the mod.

## What is in a `.tfmod`

A zip archive: the mod's library, its `Content` and `Data`, its pictures, and `mod.json`, written by the build
from the mod's code and its `Package` folder, never by hand. It holds a SHA-256 of every file: a file damaged or
changed is refused by the game, and nothing is installed.

**A mod never holds anything of the original game**: no ROM, no game data, no graphics, music or texts taken out of
it. Each player brings their own game; a mod changes it through the API. Every build warns (`warning TFGAME`) for
each ROM or game data file found in the mod, and the package refuses them. The check knows those files, not a
picture or a sound taken out of the game and converted: that stays the author's responsibility.

## Updates

Only the version counts. When the `.tfmod` in `Mods` has another version than the one installed, it replaces it:
files that are gone are removed, the mod's settings and the files it wrote are kept. A fix is published with a new
`Version`.

Game files saved with an older version are loaded by the new one: `context.FileData.SavedVersion` says which
version last saved the file, to bring old data up to date.

```csharp
if (context.FileData.SavedVersion is string saved && new Version(saved) < new Version(1, 2, 0))
    context.FileData.Set("snowDepth", 0);
```

## Playing together

Players joining a game must have the same mods at the same versions. Say so where the mod is shared, and keep old
versions available.

## Good to know

- One mod per file.
- The mod's `.triforge` folder is the kit's own copy of the game: never share it.
- A mod made for an older API of the same major version still loads; another major version is refused, and the
  loading screen says why.
