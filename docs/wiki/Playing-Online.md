# Playing online

Several players can play together, each in their own game file, on one server: a player's own game that hosts, or a [dedicated server](Dedicated-Server). This page is for the players who join and for the player who hosts from the game.

## What the game gives and what needs a mod

| Part | Where it is |
|---|---|
| The network itself: joining and hosting by address and port, finding games on the local network, the server's rules (password, whitelist, bans, operators), the check of the game and its mods | The game |
| The dedicated server program | The game ([Dedicated Server](Dedicated-Server)) |
| Everything a player sees and uses: the home screen on the title, the **MULTIPLAYER** menu, the server list, the lobby, the other players' Links, the chat, the quick phrases, what is shared, the races | The **Multiplayer** mod |

A package of Triforge comes with no mod: the Multiplayer mod is published apart from the game and installed like any other (see [Installing Mods](Installing-Mods)). **Without it, the game has no menu to host or join.**

> **Note:** The Multiplayer mod is **not released yet**: it is not in the catalogue of Triforge 1.0.0. The Randomizer (beta) has its own
> online play, in its own screens, and does not need it.

The rest of this page describes the game with the Multiplayer mod installed.

## The rule: same game, same mods

A server takes only the players who have:

- the same version of Triforge as the server;
- exactly the same mods, each at the same version: none missing, none more.

**The server never sends a file.** A player who lacks a mod gets it themselves and installs it in the profile they play with.

When a server refuses for that reason, the box shows **MODS DIFFER**, then a page of that name lists every difference, one per line:

| Line | Meaning |
|---|---|
| `Another version of the game` | The server runs another version of Triforge |
| `Missing <mod> <version>` | The server has that mod and you do not |
| `<mod> is not on the server` | You have a mod the server does not |
| `<mod> <version> needed (yours <version>)` | Same mod, another version |

The first differences also show as **CANNOT JOIN** notices. The server list shows **MODS DIFFER** before you even try.

> **Note:** Because the Multiplayer mod is itself one of the mods compared, the server must have it too, at the same version.

## Opening the menu

With the Multiplayer mod, the title screen has a home box: **SOLO**, **MULTIPLAYER**, **REPLAYS**, **OPTIONS**, **QUIT**. **MULTIPLAYER** opens:

| Line | Does |
|---|---|
| **HOST A GAME** | Hosts a game from your own game |
| **SERVERS** | Your list of servers |
| **JOIN A GAME** | The games found on the local network, and joining by address |
| **NAME** | The name the other players see (10 characters at most; `LINK` until you change it) |

Texts are typed as on the game's naming screen: move over the letters with the directions, A types, B rubs out, Start (or **END**) keeps the text.

## Joining

### From the server list

**SERVERS** keeps the servers you added. Each one is asked how it is every 5 seconds; the box shows, for the chosen one, its players and ping (`2/8  35MS`), **MODS DIFFER**, or **OFFLINE**.

1. Choose **ADD SERVER**.
2. Type a name for it (12 characters at most).
3. Type its address: a name or an IP address. Add `:port` only when the server does not use the game's port, 47631 (for example `example.org:47700`).
4. Choose the server in the list, then **JOIN**.

A server's page also has **RENAME**, **ADDRESS** and **DELETE**, and shows the server's message.

### On the local network

**JOIN A GAME** lists the games hosted on your local network, each with its host's name and its number of players; **LOOKING...** shows while none is found. Choose one to join it. A host announces itself once a second by a broadcast on UDP port 47630: a firewall that blocks it hides the game, which can still be joined by address.

### By address

**JOIN A GAME**, then **BY ADDRESS**, joins a host by its IP address (digits and dots) on port 47631. For a host name, another port or a password, add the server to **SERVERS** instead.

### Passwords

A server with a password asks for it when you choose **JOIN** in **SERVERS**. The password is kept with the server in your list. Capital and small letters are the same.

The password never travels on the network: the server sends a random value, and your game answers with a proof computed from that value and the password.

A wrong password is refused with the number of tries left. After 3 wrong passwords from the same address (the server's setting), the address is banned for 30 minutes.

### When joining fails

The box shows why in a word:

| Shown | Reason |
|---|---|
| **MODS DIFFER** | Not the same version of Triforge, or not the same mods |
| **PASSWORD** / **WRONG PASSWORD** | The server asks a password / the one given is wrong |
| **BANNED** | Your name or address is banned, for good or for a while |
| **NOT WHITELISTED** | The server takes only the names on its whitelist |
| **GAME FULL** | The server has its most players (8 by default) |
| **NOT FOUND** | Nothing answered at that address |
| **NOT AN ADDRESS** | The address cannot be read |
| **CONNECTION LOST** | The session ended (the host left, the network dropped) |
| **REFUSED** | Any other refusal |

## The lobby and the start

Once in, the box shows the players, each in their color, and **LEAVE**.

- **In a player's hosted game**, the players wait (**WAIT FOR HOST**) until an operator chooses **PLAY**. Everyone then goes to the file select and plays their own game file. A player who joins after the start plays at once.
- **On a dedicated server**, nobody gives the start: a player who arrives plays at once.

While playing, the other players' Links are seen where they play the same place, in their colors.

## Hosting from your own game

1. On the title screen choose **MULTIPLAYER**, then **HOST A GAME**. The box becomes **YOUR GAME**.
2. Let the others join: on the same local network they find the game in **JOIN A GAME**; from elsewhere they join your address.
3. Choose what is shared (the line cycles through **SHARE NONE**, **SHARE ITEMS**, **SHARE ALL**: nothing, the items found, the items and the hearts).
4. Choose **PLAY**.

Your game is then the server: it applies the rules of the file `server.json` of your profile (`Profiles\<profile>\server.json`), written with its defaults the first time you host. Port, most players, message, password, whitelist, bans and operators are the same as a dedicated server's: see [the server.json table](Dedicated-Server#serverjson).

To be joined from the Internet, your router must let the server's port in (UDP, 47631 by default) and send it to your computer: see [Opening the port](Dedicated-Server#opening-the-port).

If hosting fails, the box shows **ANOTHER GAME HOSTS HERE** (the port is already used on this computer) or **NO NETWORK**.

When the host leaves, the game ends for everyone. For a server that stays up without a player hosting, use a [dedicated server](Dedicated-Server).

## The chat

While playing together, `T` on the keyboard, or L3 (a click of the left stick) on a controller, opens the chat line at the bottom left. The game goes on under it.

| Key | Does |
|---|---|
| `Enter` | Sends the line |
| `Esc` | Closes the chat line |
| `↑` / `↓` | Brings back the lines you sent before |
| `Tab` | Completes a player's name |
| `Page Up` / `Page Down`, mouse wheel | Scrolls through the older lines |
| `Ctrl` + `Backspace` | Erases a word |

Opened with L3, the line offers ten quick phrases ("Hello!", "Wait for me!", "Need help!" …): up / down choose one, A says it, B or Start closes. The same phrases are in the mod's page, under **Say**.

### Commands

| Command | Does |
|---|---|
| `/me <action>` | Says what you do, as an action line |
| `/msg <name> <words>` | A private message to one player (the start of the name is enough). `/tell` and `/w` do the same |
| `/list` | The players in the game |

### Limits

The server keeps the chat readable: a line has 120 characters at most, and a player may send 6 lines in 8 seconds (beyond that: "Slow down a little.").

### Chat settings

They are yours, not the server's: Options, tab MODS, **Multiplayer**.

| Setting | Choices | Default |
|---|---|---|
| Show the chat | Off, On | On |
| Lines shown | 3, 5, 8 | 5 |
| Text size | Small, Normal | Small |
| Lines fade after | 5 seconds, 10 seconds, 20 seconds, Never | 10 seconds |

The same page lists the players with their ping and place, and has **Leave the game** (for the host: **End the game for everyone**).

## Operators

An *operator* is a player who runs the game on the server. The player who hosts from their own game always is one. The others are named in the server's `Operators` list (`server.json`, or the console commands `op` and `deop` of a dedicated server).

With the Multiplayer mod, an operator:

- gives the start (**PLAY**) in a player's hosted game;
- chooses what the players share;
- starts a race from where their game is (the mod's page, **Race**).

Sending a player away, bans, the whitelist and the password are the server's: see [Dedicated Server](Dedicated-Server).
