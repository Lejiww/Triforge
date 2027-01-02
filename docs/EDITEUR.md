# Le GD Editor : guide du joueur

Le GD Editor (« Game Data Editor ») change le jeu lui-même : ses cartes, ses salles, ses donjons, ses personnages,
ses textes, ses objets, ses musiques. Ce que tu y fais se joue dans Triforge comme le jeu d'origine, sans écrire une
ligne de code. Il est fait comme RPG Maker 2003 : l'arbre des cartes à gauche, les tuiles sous la carte, ses trois couches (basse, haute, événements), un clic pour tester.

Les noms des boutons sont en anglais dans l'éditeur ; ils sont écrits ici comme tu les vois.

## L'ouvrir : un projet

1. Dans le launcher : **Tools › GD Editor**.
2. **New project**, comme dans RPG Maker :
   - **Empty game** : une seule carte d'herbe (30 × 30 par défaut, taille au choix), Link au milieu, aucune histoire.
     Tout le reste du jeu (tuiles, sprites, musiques, sons) est à toi pour construire ton propre jeu.
   - **The real game** : A Link to the Past entier, ses cartes, ses gens, ses donjons, et son histoire rejouée par des
     événements que tu peux changer. Il se joue pareil.
   - **An example** : « The Lost Gem », un petit jeu fait avec l'éditeur depuis un projet vide (deux cartes de ses
     propres tuiles, un ancien, une grotte, un coffre, un objet à soi, un événement commun). Ouvre-le pour voir comment
     c'est fait.
   Un projet est une copie : ta donnée de jeu reste telle quelle. **Open a project or game data** rouvre un projet.
3. Au premier lancement, une visite guidée montre chaque partie de la fenêtre. **Help › Guided tour** la remontre ;
   **F1** liste toutes les touches.

Pour jouer ton projet : dans un profil, choisis-le comme donnée de jeu, puis **Play**.

## La fenêtre

Comme RPG Maker 2003 :

- **En haut, les menus** : **File** (sauvegarder, partager, exporter, importer), **Edit** (annuler, copier, coller,
  chercher sur les cartes), **View** (la grille, les liens des portes, les zones voisines, les types de tuiles, les
  couches d'une salle), **Draw** (les couches et les outils), **Map** (aller à une carte, propriétés, tout décaler, la
  carte voisine), **Tools** (la base, les ressources, les textes, interrupteurs, variables, événements communs,
  **Check my game for problems**, **What I changed**), **Game** (tester), **Help** (les touches, la visite).
- **Find a tool…** (Ctrl+K), à côté des menus : écris ce que tu cherches (« tileset », « eraser », « door »), Entrée y va.
- **Les onglets** sous les menus : **Tiles** (les tuiles), **Terrain** (chemins, eau, falaises, aux bords faits tout seuls), **Buildings**
  (les maisons), **Events** (les événements), **Generate** (une carte faite d'un coup).
- **La barre d'outils** : sauvegarder, annuler, refaire ; les trois couches **Ground layer** (F5), **Upper layer**
  (F6), **Events** (F7) ; le zoom 1× à 4× ; les outils Select, crayon, rectangle, ellipse, remplissage, gomme, la
  grille ; **Database** (F8), **Resources** ; **Test play** (F9) à droite.
- **Sous la carte, les tuiles** (l'onglet **Tiles**) : un onglet par tileset de la carte ; **+ Add tileset** en ajoute un, une image à toi ou une
  autre zone du jeu. D'abord les objets du jeu entiers (arbres, maisons,
  rochers, rangés par sorte), puis chaque tuile par ce qu'elle fait. Un clic ou un rectangle tiré en fait le pinceau.
  Dans la couche des événements, il montre à la place ce qu'on pose : portes, ennemis, personnages, secrets.
- **À gauche, l'arbre des cartes** : les cartes du jeu et les tiennes, en dossiers ; **+ New map** en ajoute
  une. Clic droit : propriétés, **Move everything on the map…**, **Copy into my maps**, nouvelle carte, renommer,
  supprimer.
- **À droite, la carte**, dessinée par le jeu lui-même. Molette : zoom ; Espace + glisser ou clic molette glissé :
  déplacer la vue ; F : toute la carte.
- **En bas, la barre d'état** : la carte, la case sous la souris, la couche, le pinceau, le moment de l'histoire
  (début, milieu, fin), les sprites de la salle, et ce que fait un clic à cet endroit.
- **L'Inspecteur** (Entrée ou F4) : les réglages de ce qui est choisi (une porte, un coffre, une pièce de salle) ;
  **M** : les détails de la carte (musique, couleurs, forme d'une salle).

## Changer une carte : les trois couches

- **La couche basse** (F5) : le sol. Choisis des tuiles sous la carte et dessine : crayon, rectangle, ellipse,
  remplissage, gomme. Shift + clic trace une ligne droite. **Le clic droit prend ce qui est sous la souris** (glissé :
  un bloc de tuiles) comme pinceau, comme dans RPG Maker. **Select** choisit un rectangle de tuiles à copier, couper,
  déplacer.
- **La couche haute** (F6) : des tuiles dessinées **par-dessus Link** (le haut d'un arbre, un toit, une arche) ; la
  couche basse s'assombrit pendant que tu la peins. Link passe dessous (★) ; **★ / ■ Passage of the tiles chosen**
  (ou **Draw**) rend les tuiles du pinceau bloquantes (■, marquées en rouge sur la carte), ou passables à nouveau.
- **La couche des événements** (F7) : voir plus bas.
- **Map › Move everything on the map…** décale toutes les tuiles de la carte (ce qui sort d'un côté revient de l'autre).
- **Une salle de donjon** : les mêmes trois couches. La couche basse est sa couche 1 (sol et murs ; un bouton passe à
  sa couche 2), la couche haute sa couche 3 (ce qui passe devant Link), les événements ses personnages, coffres et pots.
  Pose des pièces (murs, sols, escaliers, blocs), étire-les par leur poignée. **Map details › Its shape** choisit
  comment la caméra découpe la salle ; les **Templates** posent une partie toute faite.
- **Un nouveau donjon** : **Map › Go to a map › Dungeons › + New dungeon**. Autant d'étages et de salles que tu veux,
  avec ses propres clés, sa carte et sa boussole.
- **Les portes** : pose une entrée, puis choisis où elle mène ; un assistant crée l'aller et le retour. La vue des
  liens (K) montre en rouge une porte qui ne mène nulle part.

## Les événements

Dans la couche des événements (F7), comme dans RPG Maker : un clic choisit, glisser déplace, **un double clic sur
une case vide crée un événement**, et un double clic sur un personnage, un coffre, un panneau ou un événement ouvre sa
fenêtre :
des pages (la dernière dont les conditions tiennent est à l'œuvre : un interrupteur, une variable, son interrupteur à
lui A-D, un objet), son apparence (un sprite du jeu), ce qui la déclenche (A devant, le toucher, automatique, en
parallèle, à l'entrée sur la carte) et sa liste de commandes : dire un texte, poser une question, donner un objet,
changer les rubis ou les cœurs, téléporter Link, magasin, auberge, compagnon, caméra, sons et musiques, images,
écran qui tremble, Game over, fin du jeu… Le clic droit ouvre le menu : **New event**, **Quick event** (personne,
panneau, coffre, porte, prêts en un clic), couper, copier, coller, supprimer, **Set Link's start here** (sur tes
cartes), **Test play**, aller où mène une porte.

Les **interrupteurs** et les **variables** (Tools) ont des noms ; ceux de l'histoire du jeu y sont aussi, nommés
(« Uncle gave the sword »…). Les **événements communs** (Tools, ou la base) sont appelés par une commande ou tournent
seuls pendant qu'un interrupteur est allumé. Dans *The real game*, chaque scène de l'histoire est un événement : ses
lignes **The game's words** et **The game's gift** mènent à leur source dans la base.

## La base de données (F8)

Le jeu lui-même : ennemis et boss, objets, magasins, musiques et sons, l'interface, les menus, les textes, Link,
chaque image et chaque couleur. Chaque chose changée porte un ● et son bouton pour remettre celle du jeu. Et ce qui
est à toi :

- **System** : le nom du projet et l'écran titre (celui du jeu, un titre simple au nom du projet, ou ton image), les
  musiques et sons système (titre, choix du fichier, boss, menus…).
- **Enemies / Bosses / People › New…** : un personnage à toi qui se comporte comme celui du jeu choisi, avec son nom,
  ses chiffres, ses couleurs et sa propre image ; pose-le depuis **Place**.
- **Items › New item…** : un objet à toi (une icône 16 × 16, un nom, ce qu'il fait sur Y : une flèche, une bombe, le
  tir de la baguette de feu ou de glace, un bloc de Somaria, une explosion, ou un événement commun ; sa magie). La
  commande **Give an own item** le donne ou le reprend.
- **Tilesets** : tes propres tuiles depuis un PNG (des carrés de 16 × 16, toutes les couleurs) ; donne à chaque tuile
  son type (sol, mur, eau profonde, trou, herbe haute…), choisis le jeu de tuiles dans les propriétés d'une carte, et
  peins avec depuis la palette.
- **Common events** : la liste des événements communs.
- **Resources** (aussi dans la barre d'outils) : tous tes fichiers (musiques, sons, images, jeux de tuiles, planches
  repeintes), chacun avec l'endroit où il sert ; écouter ou voir, exporter une copie, remplacer, remettre celui du
  jeu, tout exporter.

## Tester

**Test play** (F9) lance le jeu avec tes changements, sauvegardés ou non, comme une vraie partie neuve (un écran de
chargement, puis la carte) : Link commence sur **sa case de départ**, le S doré (clic droit sur une case d'une de tes
cartes, dans la couche des événements : **Set Link's start here**). Sans case de départ (ou sur une carte supprimée,
ou hors de sa carte), le test refuse de démarrer et dit pourquoi. Un projet du vrai jeu sans case de départ à lui
commence où le jeu commence (Link se réveille dans son lit). Ce qu'il a sur lui : la **Database**, onglet Game start.
Tes propres sauvegardes ne sont jamais touchées.

Un sprite posé garde le comportement du jeu (son IA) ; dans l'Inspecteur, **Behaviour** le fait rester, se promener,
venir vers Link ou suivre un trajet (il devient alors un événement, sans combattre). Un boss posé hors de sa salle
combat comme chez lui, avec ses propres graphismes, et les autres sprites autour restent ; seules les astuces de sa
salle manquent (sol qui bouge, eau, torches : Ganon combat éclairé, Kholdstare sans sa carapace). Les 13 yeux de
Vitreous prennent presque toutes les places de sprites. Trinexx ne va que dans sa salle (son corps est dessiné dans le
décor de la salle). Dehors, un cœur, un rubis, des bombes, des flèches, une fiole de magie ou une
fée posés restent cachés dans leur arbre, comme dans le jeu : ils tombent quand Link fonce dessus avec les Bottes de
Pégase (dans une salle, ils se voient tout de suite).

Certains sprites ne vont pas partout, et l'éditeur le dit dans la barre du bas quand il les refuse :
- les tuyaux et les plates-formes de la Canne de Somaria roulent sur les rails d'une salle : seulement dans une salle,
  sur leur rail (ou en haut à gauche de celui-ci) ;
- trois sprites que le jeu n'utilise jamais (le soldat-canon seul, la tuile télépathique, le testeur de dialogues) :
  pour les boulets, pose un canon mural ; une tuile télépathique parle par l'étiquette de sa salle ;
- le conteur : seulement dans ses salles (0E, 12, 14, 1A), d'où il sait lequel il est.

D'autres se posent, mais le jeu ne les montre qu'à leur moment, comme chez eux : un Geldman ou un Zoro sortent quand
Link approche, une statue d'œil ou un lance-feu sont dessinés par les tuiles de la salle, un poisson-chat reste dans
l'eau, la glace qui tombe et le bébé d'Octoballon s'en vont sans leur boss. L'adulte des maisons ne fait rien hors de
ses salles. Si le code d'un sprite échoue là où il est posé, le jeu le retire au lieu de se figer.

Une salle ne peut pas tout recevoir : si une pièce (escalier, échelle, interrupteur) empêche le jeu de charger la
salle, elle est refusée et la barre du bas dit pourquoi.

## Les outils (menus Tools, Edit, File)

- **Check my game for problems** : ce qui ne va pas (une porte vers nulle part, un coffre vide, un donjon sans assez de clés, trop
  de sprites dans une salle…), chaque ligne à un clic de sa carte, avec **Fix** quand c'est possible.
- **Find on the maps** (Ctrl+F) : une carte, un sprite, un objet, les mots d'un message, un interrupteur.
- **What I changed** : tout ce qui n'est plus comme dans le jeu d'origine, avec **Put the game's back** pour chaque
  chose.
- **File › Export / Import** : une carte ou des événements dans un fichier à partager ; **Save the map as a picture**.
- **File › Share my game** : ton jeu dans un fichier `.tfgame` à donner. Il ne contient que ce que tu as fait, rien des
  données du jeu : le joueur l'ajoute dans le launcher (**Game data › Add a shared game…**) avec sa propre ROM de
  A Link to the Past (la même version que la tienne), et le jeu est refait exactement comme le tien.

## Ne rien perdre

- **Ctrl+Z** annule tout, une action à la fois (Ctrl+Y refait).
- **Save** garde toujours la version d'avant ; l'éditeur sauvegarde aussi de lui-même pendant que tu travailles et te
  propose de reprendre si quelque chose s'est mal passé.
- **File › Save as new game data…** fait une nouvelle donnée de jeu depuis celle ouverte.

## Les touches utiles

| Touches | Effet |
|---|---|
| F1 | Toutes les touches |
| F5 / F6 / F7 | Couche basse / couche haute / événements (aussi 1 / 2 / 3) |
| S / B | Select / le crayon |
| R / O / G / E | Rectangle, ellipse, remplissage, gomme |
| Clic droit | Couches de tuiles : prendre ce qui est sous la souris ; événements : le menu |
| Double clic | Événements : ouvrir l'événement, ou en créer un sur une case vide |
| Entrée / F4 | Ouvrir ce qui est choisi / l'Inspecteur |
| Ctrl+Z / Ctrl+Y | Annuler / refaire |
| Ctrl+C / X / V / D | Copier, couper, coller, dupliquer |
| Suppr | Retirer ce qui est choisi |
| Échap | Ne plus rien choisir |
| Ctrl+S | Sauvegarder |
| Ctrl+1…4 | Zoom 1× à 4× |
| Ctrl+O | Aller à une carte |
| F8 | La base de données |
| F9 | Test play : une partie neuve, Link sur sa case de départ |
| Ctrl+clic / Ctrl+Entrée | Aller où mène une entrée, une porte, un tourbillon |
| Alt+← | Revenir à la carte d'avant |
| Ctrl+F | Chercher sur les cartes |
| Tab | Le plan de l'étage (une salle de donjon ouverte) |
