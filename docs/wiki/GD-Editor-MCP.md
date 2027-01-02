# GD Editor: MCP

*gde-mcp* is a small program that lets your own AI app use the [GD Editor](GD-Editor). You say what you want in your own words: a map, a dungeon, a boss, a spell. The app draws and
builds it with the editor's own tools, tries it in the real game and looks at the pictures.

"MCP" is the plug between an AI app and another program. Any app that takes an MCP server will do. You do not need this to use the GD Editor.

## What you need

- Windows. Linux and Mac have not been tried.
- The game data the launcher made from your own ROM.
- The source code of Triforge: this program is not in the normal download, you build it with one command.
- A second copy of Triforge, only for the tests.
- An AI app that can start an MCP server on your computer.

## How to set it up

The whole way, with each command to copy, is in its own guide:
**[gde-mcp: setup and use](https://github.com/Lejiww/Triforge/blob/main/tools/GdeMcp/README.md)**.

In short: get .NET and both downloads, build, write the settings file, run the check (`--check` says `ok` or `WRONG` for each thing and what to do), then connect your app.

## A mod or a world?

| You ask for | You get | Good for |
|---|---|---|
| A **mod** | A `.tfmod` file | New enemies, bosses, people and spells in the game as it is |
| A **world** | A `.tfgame` file | Maps, dungeons and events: a game of your own, or the game's world changed |

Both work together: a mod's boss can stand on a map of your world. Then share both files.

## Good to know

- It opens projects only, never the game as your ROM makes it.
- **Close the project in the GD Editor first**, and open it there again when the app has closed it. The editor refuses a project that is open there.
- Each save keeps the one before.
- Look at what it made, and play it. An AI app makes mistakes: a wall where the door should be, a text that says too much.
- Share the one file it makes, never the folder of a world: the folder holds data of your game.
