# Supported game versions

The launcher identifies a ROM by its SHA-1, a fingerprint computed from the file's contents. A 512-byte copier header
at the start of the file is removed first, so a file with such a header has another SHA-1 than the one listed here
when you compute it yourself.

A version is in one of two states:

- **Playable**: Triforge knows where everything is in that ROM, makes the game data from it, and plays it as that ROM
  does.
- **Recognised**: Triforge knows which version the ROM is and names it, but cannot make game data from it. The
  launcher refuses it and asks for a playable version.

Any other ROM, including a playable version that was patched or changed, is not recognised at all, but for
[Parallel Worlds](#parallel-worlds).

## Playable versions

Eight official versions, each unmodified.

| Version | Language | Shown as | SHA-1 of the ROM |
|---|---|---|---|
| USA | English | English | `6D4F10A8B10E10DBE624CB23CF03B88BB8252973` |
| Germany | German | German | `2E62494967FB0AFDF5DA1635607F9641DF7C6559` |
| France | French | French | `229364A1B92A05167CD38609B1AA98F7041987CC` |
| Canada (French) | French | French (Canada) | `C1C6C7F76FFF936C534FF11F87A54162FC0AA100` |
| Europe | English | English (Europe) | `7C073A222569B9B8E8CA5FCB5DFEC3B5E31DA895` |
| Japan 1.0 | Japanese | Japanese | `E7E852F0159CE612E3911164878A9B08B3CB9060` |
| Japan 1.1 | Japanese | Japanese | `52F470C80157F6843839C39E3BF52AFBB42FB957` |
| Japan 1.2 | Japanese | Japanese | `6D9FA9006C160A0C81DB913BCD0EA3E7CC249BC9` |

"Version" is the name the launcher gives it. "Shown as" is what the Language column says of the launcher's
[Game data](Game-Data) page.

### The fan translations

Two fan translations are playable, with their own letters, texts and drawn words. The Russian one is made from the USA version,
the Chinese one (simplified, a ROM of 2 MB) from Japan 1.0:

| Version | Language | Shown as | SHA-1 of the ROM |
|---|---|---|---|
| Russian translation (Chief-Net) | Russian | Russian | `4A9ABC4A40A5B1B0D18E92D3976DE3AB54561E38` |
| Chinese translation | Chinese (simplified) | Chinese | `223FBCE950367D14D488C27EC06BA6ECBC232FBC` |

### Parallel Worlds

A whole new adventure made by fans from the USA version, played from your USA ROM and its authors' patch, version 1.23,
or its easier form, Parallel Remodel 1.1. How to add it, its saves and its mods: [Parallel Worlds](Parallel-Worlds).

| Version | Language | Shown as | SHA-1 of the ROM once patched |
|---|---|---|---|
| Parallel Worlds 1.23 | English | English | `2937534D2095436274FAF2BBAE1812CB4FC9B76E` |
| Parallel Remodel 1.1 | English | English | `D048D25DB9AB28960648FE300C4BE6CFDF402DCB` |

## Recognised, not playable

Seven ROMs of fan translations, named as the launcher names them:

| Version | Number of ROMs known |
|---|---|
| Spanish translation | 1 |
| Polish translation | 1 |
| Portuguese translation | 1 |
| English Redux | 2 |
| Dutch translation | 1 |
| Swedish translation | 1 |

Given one of them, the launcher answers, for example: "This is A Link to the Past (Dutch translation). Triforge
cannot play this version yet: choose USA, Germany, France, Canada (French), Europe, Japan 1.0, Japan 1.1 or Japan
1.2."

## What differs between versions

Each playable version is played as its own ROM plays it:

- **Language.** The texts are those of the ROM: English, German, French or Japanese. The Japanese versions use
  their own text, with kana and kanji.
- **Its own behaviour.** A version keeps the glitches it has and the ones it fixed. Japan 1.1 fixed some of Japan
  1.0's, and Japan 1.2 some of Japan 1.1's.
- **PAL versions.** Europe, France and Germany are the PAL versions, made for 50 frames a second: they keep their own
  timings, speeds and screens.
- **Screens.** A version's title, menus, file screens and on-screen words are its own.

What stays the same:

- **Mods.** A mod is written once and runs on every playable version. A mod's own texts are shown in the letters of
  the version played; the Japanese versions' font has capital letters only and no accented letters.
- **Game files.** A game file's name is written in the letters of the version that made it. Played with another
  version, the name is converted to that version's letters on the file select screen.

Several versions can be kept side by side, and each profile chooses the one it plays: see [Game data](Game-Data).

## Checking a ROM's SHA-1 yourself

For a file without a copier header, these commands give the SHA-1 to compare with the table.

Windows (PowerShell):

```powershell
Get-FileHash .\game.sfc -Algorithm SHA1
```

Linux:

```sh
sha1sum game.sfc
```

macOS:

```sh
shasum -a 1 game.sfc
```
