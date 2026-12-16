# Supported game versions

The launcher identifies a ROM by its SHA-1, a fingerprint computed from the file's contents. A 512-byte copier header
at the start of the file is removed first, so a file with such a header has another SHA-1 than the one listed here
when you compute it yourself.

A version is in one of two states:

- **Playable**: Triforge knows where everything is in that ROM, makes the game data from it, and plays it as that ROM
  does.
- **Recognised**: Triforge knows which version the ROM is and names it, but cannot make game data from it. The
  launcher refuses it and asks for a playable version.

Any other ROM, including a playable version that was patched or changed, is not recognised at all.

## Playable versions

Eight official versions, each unmodified.

| Version | Language | Shown as | SHA-1 of the ROM |
|---|---|---|---|
| USA | English | US | `6D4F10A8B10E10DBE624CB23CF03B88BB8252973` |
| Germany | German | DE | `2E62494967FB0AFDF5DA1635607F9641DF7C6559` |
| France | French | FR | `229364A1B92A05167CD38609B1AA98F7041987CC` |
| Canada (French) | French | FR-C | `C1C6C7F76FFF936C534FF11F87A54162FC0AA100` |
| Europe | English | EN | `7C073A222569B9B8E8CA5FCB5DFEC3B5E31DA895` |
| Japan 1.0 | Japanese | JA | `E7E852F0159CE612E3911164878A9B08B3CB9060` |
| Japan 1.1 | Japanese | JA | `52F470C80157F6843839C39E3BF52AFBB42FB957` |
| Japan 1.2 | Japanese | JA | `6D9FA9006C160A0C81DB913BCD0EA3E7CC249BC9` |

"Version" is the name the launcher gives it. "Shown as" is the code in the Language column of the launcher's
[Game data](Game-Data) page.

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
