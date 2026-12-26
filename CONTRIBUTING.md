# Contributing to Triforge

> [!CAUTION]
> ## No copyrighted content. None.
> **Nothing belonging to Nintendo, to another game, or to anyone who did not allow it is accepted here**: in the code, the
> documentation, an issue, a comment or an attached file. No ROM, no link to one, no graphics, music, sound, map or text taken out
> of the game, even changed. What breaks this rule is deleted.

## Reporting a problem

Open an [issue](https://github.com/Lejiww/Triforge/issues) and say:

- the version of Triforge and your system;
- which mods were on, and which version of the game you play (USA, France, Japan 1.0...);
- what you did, what you expected, what happened.

The [troubleshooting page](docs/wiki/Troubleshooting.md) says where the logs are. **Never attach your ROM, nor the game's data**
(`zelda3_assets.dat`, the `LauncherData/roms` folder). Look at a file before you attach it: it is public once posted.

To fix a problem from a player's report, see [Bug reports and replays](docs/wiki/Bug-Reports-and-Replays.md); an AI agent reads
[docs/AI-BUG-REPORTS.md](docs/AI-BUG-REPORTS.md).

A problem of a mod goes to the [mod catalogue's issues](https://github.com/Lejiww/Triforge-mods/issues).

## Proposing a change

- Everything you send is your own work, or work whose license lets it be here, with its author, source and license added to
  [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). Your change is given under the [MIT License](LICENSE).
- The game's code (`src/Triforge.Game`) follows [zelda3](https://github.com/snesrev/zelda3)'s C: with no mod, it must do the same.
- `dotnet build Triforge.sln` must end without an error.

## Publishing a mod

Mods are not sent here: see the [mod catalogue](https://github.com/Lejiww/Triforge-mods) and
[its rules](https://github.com/Lejiww/Triforge-mods/blob/main/CONTRIBUTING.md).
