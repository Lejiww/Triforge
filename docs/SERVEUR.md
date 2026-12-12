# Héberger un serveur Triforge

Comme pour Minecraft : un joueur peut héberger depuis son jeu, ou un **serveur dédié** tourne seul (sans écran ni
son), par exemple sur une machine qui reste allumée. Les joueurs le rejoignent par son adresse, le trouvent sur le
réseau local, ou l'ajoutent à leur liste de serveurs (Multiplayer › Servers).

## Rejoindre
- **Servers** : la liste des serveurs gardée (nom, adresse ; `adresse:port` quand ce n'est pas 47631). Pour chacun :
  en ligne ou non, joueurs, ping, message ; « MODS DIFFER » quand il n'a pas les mêmes mods.
- Il faut **le même jeu et exactement les mêmes mods aux mêmes versions** que le serveur ; sinon il refuse et dit
  chaque différence. Le serveur n'envoie jamais de fichier.
- Un serveur à mot de passe le demande (il ne passe jamais en clair sur le réseau : une preuve le remplace) ; il est
  gardé avec le serveur dans la liste.

## Le serveur dédié
`Triforge.Server.exe [dossier]` (à côté de `Triforge.exe`). Le dossier du serveur (par défaut `server` à côté du
programme) est son profil :
- `server.json` : ses règles (ci-dessous), écrit avec les valeurs par défaut au premier lancement ;
- `Mods\` : ses mods (les parties serveur de chacun y tournent et sont maîtres pour tous les joueurs connectés) ;
- `saves\` : ce que les mods du serveur gardent.
Le jeu a besoin de ses données (`Assets\zelda3_assets.dat` à côté du programme), comme le jeu lui-même.

Sur Internet, la box de l'hébergeur doit laisser entrer le port du serveur (UDP, 47631 par défaut) vers la machine du
serveur, comme pour un serveur Minecraft.

## server.json
| Clé | Défaut | Rôle |
|---|---|---|
| `Port` | 47631 | Le port des joueurs |
| `ListenAddress` | "" | L'adresse écoutée (vide : toutes ; `127.0.0.1` : cette machine seule) |
| `MaxPlayers` | 8 | Joueurs à la fois au plus |
| `Motd` | "A Triforge server" | Le message montré dans les listes de serveurs |
| `Password` | "" | Le mot de passe (vide : aucun ; majuscules et minuscules égales) |
| `PasswordAttempts` | 3 | Mauvais mots de passe d'une même adresse avant son bannissement |
| `PasswordBanMinutes` | 30 | La durée de ce bannissement, en minutes |
| `Operators` | [] | Les opérateurs (noms) : ils lancent les courses, choisissent ce qui est partagé, donnent le départ (le joueur qui héberge l'est toujours) |
| `Whitelist` | false | Seuls les joueurs de `WhitelistNames` peuvent entrer |
| `WhitelistNames` | [] | Les noms de la liste blanche |
| `BannedPlayers` | [] | Les noms bannis |
| `BannedIps` | [] | Les adresses bannies |
| `TempBans` | {} | Les adresses bannies pour un temps (mauvais mots de passe) et jusqu'à quand |
| `Announce` | true | Annoncé sur le réseau local |

Le jeu d'un joueur qui héberge lit le `server.json` de son profil.

## La console
| Commande | Rôle |
|---|---|
| `help` | Les commandes (celles des mods aussi) |
| `list` | Les joueurs et leur ping |
| `kick <nom> [raison]` | Renvoie un joueur |
| `ban <nom>` / `pardon <nom>` | Bannit un joueur / lève son bannissement |
| `ban-ip <adresse>` / `pardon-ip <adresse>` | Bannit une adresse / lève son bannissement (et celui des mauvais mots de passe) |
| `banlist` | Les bannissements |
| `whitelist on`, `off`, `add <nom>`, `remove <nom>`, `list` | La liste blanche |
| `op <nom>` / `deop <nom>` | Fait d'un joueur un opérateur / lui retire ce rôle |
| `password <mot de passe>` / `password off` | Le mot de passe |
| `say <texte>` | Un message à tous les joueurs (dans leur chat, comme le serveur) |
| `reload` | Relit `server.json` (le port change au prochain lancement) |
| `stop` | Arrête le serveur |
| `share none`, `items`, `all` | (mod Multiplayer) ce que les joueurs se partagent de ce qu'ils trouvent |
| `multiworld [préréglage]` | (mod Randomizer) un multiworld pour les joueurs connectés |

Sur un serveur dédié, un joueur qui arrive joue tout de suite (aucun hôte ne donne le départ). Une course part de la
partie de l'opérateur qui la lance (menu Multiplayer du jeu) : toutes les parties vont à ce moment-là.

## Le chat
En jeu, **T** (ou **L3** sur une manette) ouvre la ligne du chat en bas à gauche, sans mettre le jeu en pause ;
Entrée envoie, Échap ferme. Les dernières lignes restent quelques secondes au-dessus du jeu puis s'effacent (leur
nombre, la taille du texte et le délai se règlent dans le menu Multiplayer). Haut / Bas reprennent ce qu'on a déjà
envoyé, Tab complète un nom de joueur, Page haut / bas ou la molette remontent l'historique. À la manette, la ligne
propose les phrases rapides. Commandes : `/me <action>`, `/msg <nom> <mots>` (message privé), `/list`. Le serveur
limite le rythme (6 lignes en 8 secondes par joueur) et la longueur (120 caractères) ; sa console affiche tout le chat.

Le monde vit autour de chaque joueur, comme sur un serveur Minecraft : chaque joueur dit au serveur où il est, et
Living World tire les événements de vie pour chaque endroit où il y a des joueurs ; ceux qui sont au même endroit
voient le même. L'heure et la météo sont celles du serveur.
