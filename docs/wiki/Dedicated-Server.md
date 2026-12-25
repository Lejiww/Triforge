# Dedicated server

A dedicated server is the game running alone, with no window, no sound and no player of its own, for example on a computer that stays on. Players join it by its address, find it on the local network, or add it to their server list. Joining, the chat and hosting from one's own game are described in [Playing Online](Playing-Online).

## What it needs

- **The program**, which comes with Triforge on a computer. It uses the game's own files: leave it where it is.

| Triforge comes from | The server |
|---|---|
| Windows | `Triforge.Server.exe` in the Triforge folder |
| The Linux archive | `Triforge.Server` in the Triforge folder |
| The Linux Flatpak | `flatpak run --command=triforge-server io.github.lejiww.triforge` |
| The Linux AppImage | It starts the launcher only: take the Linux archive for a server |
| macOS | `/Applications/Triforge.app/Contents/Resources/Triforge/Triforge.Server` |

- **The game data.** Triforge holds nothing of the original game; the server reads the game data from `Assets\zelda3_assets.dat` in the Triforge folder ([where it is on your system](Installing#where-your-files-are)) and stops at once when that file is missing:

```text
The game data is missing (...\Assets\zelda3_assets.dat): put your zelda3_assets.dat there.
```

- **The same mods as the players.** A server takes only players with its version of Triforge and exactly its mods at their versions, and never sends a file ([the rule](Playing-Online#the-rule-same-game-same-mods)). To be joined from the game's **MULTIPLAYER** menu it must therefore have the Multiplayer mod.

### Getting the game data

The launcher makes the game data from your own ROM and keeps it in the Triforge folder, one folder per ROM ([Game Data](Game-Data)):

```text
LauncherData\roms\<SHA-1 of the ROM>\zelda3_assets.dat
```

The launcher gives that file to the game each time it starts it; the server does not take it that way and reads only `Assets\zelda3_assets.dat`. Copy the file there. For a version of the game other than the USA one, the same folder also holds `zelda3_assets.tables`: copy it beside the `.dat`.

## Starting it

1. Put the game data in `Assets\` as above.
2. Open a terminal and start the program (above, its name on each system; on Windows, from the Triforge folder):

```text
Triforge.Server.exe
```

3. On its first start the server makes its folder and writes `server.json` with the defaults. Stop it (`stop`), put the mods in its `Mods\` folder, set `server.json`, and start it again.

A folder given as argument is used in place of `server`, so one copy of Triforge can run several servers (each on its own port):

```text
Triforge.Server.exe second-server
```

The console prints what the server does, each line with the time:

```text
[HH:mm:ss] Triforge <version> dedicated server, in <the server's folder>
[HH:mm:ss] mod <name> <version>
[HH:mm:ss] Listening on port 47631 (the router must let it in from the Internet). Type help for the commands.
```

`stop`, or closing the console, stops the server.

## The server's folder

The server's folder, `server` in the Triforge folder unless another is given, is the profile the server plays.

| In it | Content |
|---|---|
| `server.json` | The server's rules (below), written with the defaults at the first start |
| `Mods\` | The server's mods. Put each mod's `.tfmod` file there: it is installed at the next start. Each mod's server part runs here and decides for every player connected |
| `saves\` | What the server's mods keep |

## Opening the port

Players reach the server on one UDP port, 47631 unless `Port` says otherwise.

- **On the local network**: let the program through the computer's firewall. The server also announces itself once a second by a broadcast on UDP port 47630, which is how it appears in the players' **JOIN A GAME** list (`Announce`).
- **From the Internet**: on the router, forward the UDP port 47631 to the computer that runs the server. Players then join the router's public address.

## server.json

The file is JSON. The server reads it when it starts, and writes it again each time a console command changes a rule and when it stops. To change it by hand while the server runs, edit it and type `reload`; a hand edit that is not reloaded is lost when the server stops.

| Key | Default | Meaning |
|---|---|---|
| `Port` | `47631` | The UDP port players join. Taken at the start |
| `ListenAddress` | `""` | The address listened on. Empty: every address of the computer. `127.0.0.1`: this computer only. Taken at the start |
| `MaxPlayers` | `8` | The most players at once. A dedicated server is not counted; a player who hosts is |
| `Motd` | `"A Triforge server"` | The server's message, shown in the players' server lists |
| `Password` | `""` | The password to join. Empty: none. Capital and small letters are the same |
| `PasswordAttempts` | `3` | Wrong passwords from one address before that address is banned for a while |
| `PasswordBanMinutes` | `30` | How long that ban lasts, in minutes |
| `Whitelist` | `false` | `true`: only the players named in `WhitelistNames` may join |
| `WhitelistNames` | `[]` | The names the whitelist lets in |
| `Operators` | `[]` | The operators, by name |
| `BannedPlayers` | `[]` | The names banned for good |
| `BannedIps` | `[]` | The addresses banned for good |
| `TempBans` | `{}` | The addresses banned for a while (wrong passwords), each with the time the ban ends. Written by the server |
| `Announce` | `true` | The server announces itself on the local network. Taken at the start |

Names are compared without regard to capital and small letters.

The file as the server first writes it:

```json
{
  "Port": 47631,
  "ListenAddress": "",
  "MaxPlayers": 8,
  "Motd": "A Triforge server",
  "Password": "",
  "PasswordAttempts": 3,
  "PasswordBanMinutes": 30,
  "Whitelist": false,
  "WhitelistNames": [],
  "Operators": [],
  "BannedPlayers": [],
  "BannedIps": [],
  "TempBans": {},
  "Announce": true
}
```

A player who hosts from their own game uses the same file, `Profiles\<profile>\server.json`.

## The console

Type a command and press Enter.

| Command | Does |
|---|---|
| `help` | Lists the commands, the mods' own included (each with its mod's name) |
| `list` | The players there and their ping |
| `kick <name> [why]` | Sends a player away; they are told why |
| `ban <name>` | Bans a name, and sends that player away if they are there |
| `pardon <name>` | Lifts a name's ban |
| `ban-ip <address>` | Bans an address |
| `pardon-ip <address>` | Lifts an address's ban, and its ban for wrong passwords |
| `banlist` | The names banned, the addresses banned, and the addresses banned for a while |
| `whitelist on` / `whitelist off` | Turns the whitelist on or off |
| `whitelist add <name>` / `whitelist remove <name>` | Adds a name to the whitelist, or takes it off |
| `whitelist list` | Shows the whitelist |
| `op <name>` / `deop <name>` | Makes a player an operator / takes that role away |
| `password <password>` / `password off` | Sets the password / removes it |
| `say <text>` | A message to every player, as the server |
| `reload` | Reads `server.json` again (the port changes at the next start) |
| `stop` | Stops the server |

Mods add their own commands to the console; `help` shows the ones of the mods the server runs. The Multiplayer mod adds:

| Command | Does |
|---|---|
| `share none` / `share items` / `share all` | What the players share of what they find: nothing, the items, the items and the hearts |

With the Multiplayer mod, the console also shows the whole chat, and `say` appears in the players' chat as the server's line.

## Who may join

A player who asks to join is checked in this order; the first rule that fails refuses them, with the reason.

1. **Bans.** The address is in `BannedIps`, or banned for a while; the name is in `BannedPlayers`.
2. **The whitelist**, when it is on: the name must be in `WhitelistNames`.
3. **The password**, when there is one.
4. **The game and the mods**: the same version of Triforge, exactly the same mods at the same versions.
5. **Room**: fewer than `MaxPlayers` players.

Bans and the whitelist go by the name a player chose in their game, which anyone can change: to keep someone out for certain, ban their address (`list` does not show it; the console prints it when a player joins or is refused).

### Passwords

The password is never sent on the network. The server sends the joining game a random value (a *challenge*); the game answers with a proof computed from that value and the password (a SHA-256 hash), and the server compares it with its own.

Each wrong password counts against the address it came from. At `PasswordAttempts` wrong ones (3 by default) the address is banned for `PasswordBanMinutes` minutes (30 by default) and listed in `TempBans`; `pardon-ip <address>` lifts the ban. A right password forgets the count.

A server list can ask a server how it is without the password: its message, its players and their names, whether it asks a password, and its game and mods.

### Operators

An operator is a player allowed to run the game on the server: with the Multiplayer mod, start a race from where their game is and choose what is shared. Name them in `Operators`, or with `op <name>`. On a dedicated server nobody gives the start: a player who arrives plays at once.
