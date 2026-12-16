# Créer des mods pour Triforge

Un mod est une **bibliothèque C#** (.dll) placée dans son propre dossier `Mods/<NomDuMod>/` à côté du jeu.
Au démarrage, le jeu charge chaque classe qui dérive de `Mod` (`Triforge.Api`) et appelle sa méthode `Load`.
Le mod peut alors :
- réagir aux **événements** du jeu ;
- ajouter des **monstres et des boss** ;
- modifier les **données** du jeu ;
- dessiner des **images** à l'écran ;
- proposer ses **propres écrans** dans les options.

Sans mod actif, le jeu reste une copie exacte du jeu Super Nintendo d'origine. Les capacités ajoutées pour les
mods n'existent que pour eux :
- des emplacements de sprites au-delà des 16 de la console ;
- des images en vraies couleurs, en nombre illimité, sans limite de mémoire vidéo.

Le wiki (en anglais) : `docs/wiki/` — des guides pas à pas, puis une page par type de l'API, publié comme wiki du
dépôt. La référence de l'API (en anglais) : `docs/api/` (chaque type et chaque membre, générée depuis le jeu par
`dotnet run --project tools/ApiReference`) et `docs/MODDING-API.md` (expliquée, avec des
exemples). Les
exemples sont dans `mods/LinkSpriteSwap` (l'apparence de Link, avec son propre écran et un aperçu animé),
`mods/KeyConfig` (l'écran des contrôles : une manette SNES dessinée par le mod, l'API `Controls`),
`mods/EnhancedInventory` (le menu des objets remplacé par un anneau autour de Link : `Player`, `GameItems`),
`mods/MusicPacks` (les packs de musiques MSU-1, un pack ou un mélange de tous : `Game.Sound.UseMusicPack`),
`mods/SmallQuest` (un petit jeu complet écrit seulement en code, voir « Un jeu complet en code ») et
`tools/TestWorld`, le terrain d'essai des tests automatiques (jamais livré, sans ennemis) :
- une grotte sous la maison de Link mène à une grille de 3 x 3 salles carrées identiques (0x2000 à 0x2022) ;
- la salle du milieu a deux torches et un bloc à pousser ;
- un portail à côté de la maison mène à un monde du mod, et en revient.

## Démarrer

### Avec le modèle de mod (Visual Studio)

Il faut Windows (le modèle, sa fenêtre et le panneau de développement sont faits pour lui ; un mod fini marche
partout où le jeu marche), le SDK .NET 9, et un Triforge installé **lancé au moins une fois avec votre ROM ajoutée** :
un mod s'essaie sur votre propre jeu, dont Triforge ne contient rien.

1. Installez le modèle une fois (le paquet NuGet `Triforge.Templates`), puis redémarrez Visual Studio :
   `dotnet new install Triforge.Templates.nupkg` depuis le dossier `ModKit` de Triforge (Windows) ; ou, depuis ce
   dépôt, `bash tools/install-template.sh`.
2. Créez le mod : dans Visual Studio, *Nouveau projet* > **Triforge mod** ; ou en ligne de commande
   `dotnet new triforge-mod -n MonMod --modAuthor "Moi"`. Plusieurs mods peuvent vivre dans une même solution.
3. À la première ouverture du projet (ou au premier build), une fenêtre demande **où Triforge est installé** sur
   l'ordinateur (le dossier de `Triforge.exe`). Le strict nécessaire pour lancer le jeu y est copié dans
   `.triforge\Game\` du projet (ni sauvegarde, ni réglages, ni autres mods) : le mod compile contre cette copie et
   Play la lance. Les données du jeu viennent avec : celles que le Triforge installé a faites de votre ROM (celles
   du profil choisi dans son launcher, sinon le dernier jeu original ajouté) ; s'il n'en a pas encore, le mod
   compile mais le build prévient que Play ne peut pas démarrer : ajoutez la ROM dans Triforge puis recompilez.
   La copie est refaite quand le jeu installé est plus récent ; `dotnet build -t:TriforgeUpdateGame`
   redemande le dossier et la refait (données comprises) ; `dotnet build -p:TriforgeGame=DOSSIER` donne le dossier
   sans fenêtre. Le mod est compilé dans `.triforge\Mods\MonMod\` à côté de la
   solution, avec ses dossiers `Data` et `Content`. Le dossier `.triforge` ne se partage jamais (il contient votre
   jeu) : le `.gitignore` du modèle l'écarte déjà.
4. **Play (F5)** : le jeu démarre sous le débogueur (les points d'arrêt dans le mod arrêtent le jeu), en **mode
   debug**, avec **uniquement les mods de la solution** (un seul s'il est seul), après les avoir tous compilés.
   `dotnet run` fait de même.
5. Le **panneau de développement** s'ouvre à côté du jeu :
   - pendant le démarrage, les étapes (jeu lancé, mods compilés, copiés, chargés, jeu prêt) et la compilation en
     direct ; si un mod plante au chargement, le jeu attend sur son écran de chargement : le panneau le dit et
     propose *Continue anyway*, l'erreur et la fenêtre du jeu ;
   - ensuite le journal en direct (celui des mods, de la compilation, du moteur, du panneau) : recherche (texte ou
     expression régulière), filtres par niveau et par source (clic droit : cette source seule), la pile d'une erreur
     sous sa ligne, *Next error* (F8), le fichier d'une erreur de compilation ouvert d'un double clic, copier,
     enregistrer ;
   - la barre d'outils pilote le jeu : *Rebuild* (F5 : le jeu se ferme, les mods sont recompilés, il redémarre),
     *Restart* (Ctrl+R), *Stop*, *Pause* (F9), *Turbo* (F10), *Reset*, *Inspector* (Ctrl+I), *Screenshot* (F12, dans
     `.triforge\Screenshots`), *Reload data*, sauvegarder / charger un état, la fenêtre du jeu, les dossiers ;
   - à côté : les mods (leurs erreurs ; un clic n'affiche que leurs lignes) et le jeu en direct (lieu, Link, vie,
     rubis, image, images par seconde, écran ouvert).
   Un jeu redémarré par le panneau n'a pas de débogueur : relancez Play dans Visual Studio pour en avoir un.
6. **Publier** (clic droit sur le projet > *Publier*, profil **Triforge**) : le mod est compilé en Release, puis le
   **panneau de publication** s'ouvre. Il montre ce que le code du mod dit de lui (nom, version, auteur, description,
   mods nécessaires : à changer dans le code), et c'est là qu'on règle tout le reste du paquet : l'icône, la
   bannière, les captures d'écran, le site, la licence, les tags et ce qui a changé dans cette version (gardés dans
   le dossier `Package` du projet). Le jeu vérifie le mod à chaque changement : ce qui l'empêche en rouge, ce qui
   manquera aux joueurs en orange. **Compile the .tfmod...** demande où enregistrer `MonMod-<version>.tfmod` et le
   jeu le fabrique (voir *Un mod en un seul fichier* plus bas). En ligne de commande, `dotnet publish
   -p:PublishProfile=Triforge` le fait directement dans `.triforge\Packages\`.

### Le mode debug et l'inspecteur

Les outils des moddeurs ne marchent qu'en **mode debug** : il est actif quand le jeu est lancé par Play (argument
`--debug`), ou quand le joueur l'active dans l'onglet SYSTEM des options (*Debug mode*). Avant de l'activer, le jeu
explique à quoi il sert et donne ses touches, puis demande confirmation. Les outils sont faits pour une fenêtre d'au
moins 1280 x 720 (720p) : dans une fenêtre plus petite, l'option propose de l'agrandir à cette taille (sinon il reste
coupé) ; sur un écran plus petit, il ne peut pas être activé.

**Ctrl+I** ouvre l'**inspecteur** : un panneau à droite, le jeu à côté, figé ou en marche. Ses boutons : *Run* /
*Pause* (F5), *Step* (F10 : une image), *Hitboxes* (Ctrl+H), *Close* (Échap). À la souris et au clavier : les onglets
(clic, Tab), une recherche tapée à tout moment, la liste (clic, molette, flèches), les détails de la ligne choisie et
ses actions en boutons (Entrée : la première). Un clic sur un acteur dans le jeu le choisit.
- Actors : Link puis chaque sprite et ancilla (position, vitesse, corps, état, vie, type, comportement, apparence) ;
  *Kill*, *Hurt*, *Remove*, Link y va, l'amener à Link ;
- Link : vie, magie, rubis, bombes, flèches (avec leurs actions), pendentifs et cristaux, chaque objet (niveau + / -,
  le retirer), les flacons ;
- Place : la salle ou la zone, le donjon (clés, grande clé, carte, boussole), les sprites, coffres et entrées ;
- Texts : tous les textes du jeu et du moteur, l'actuel et l'original ; l'afficher dans le jeu ;
- Graphics : les feuilles graphiques dans les palettes de l'écran ;
- Data : les fichiers JSON des mods et leurs problèmes ; les appliquer de nouveau ;
- Network : les sessions, leurs joueurs et leurs pings.

**F3** affiche l'**affichage de debug** par-dessus le jeu, sans fond, comme le F3 de Minecraft : images par seconde,
module du jeu, lieu, Link, caméra, acteurs proches, mods, mémoire, réseau, boutons tenus. **F3+B** dessine les
boîtes de collision. Un mod y ajoute ses lignes : `Game.Ui.Debug.Add("MonMod", () => $"vague {vague}")`.

Les arguments du jeu : `--mods DOSSIER` (les mods de ce dossier seulement), `--build CHEMIN` (une solution ou un
projet compilé avant le chargement des mods), `--build-config NOM`, `--debug`, `--panel` (le panneau).
Le jeu ne démarre pas seul : un joueur passe par le launcher, qui lui donne son profil (`--profile DOSSIER` : ses
mods, ses parties, ses réglages). Play, avec `--mods`, joue le **profil Debug** (`Profiles\Debug` à côté du jeu :
ses parties et ses réglages, automatique, jamais touché par le launcher) ; `--debug-profile` le joue aussi sans
`--mods` (les mods du dossier `Mods\` du jeu).

### Dans ce dépôt (les mods livrés avec le jeu)

1. Créez `mods/MonMod/MonMod.csproj` :
   ```xml
   <Project Sdk="Microsoft.NET.Sdk"><Import Project="..\Mod.props" /></Project>
   ```
2. Créez la classe du mod :
   ```csharp
   using Triforge.Api;

   public sealed class MonMod : Mod
   {
       public override string Id => "MonMod";              // nom interne : lettres, chiffres, _ ; ne plus le changer
       public override string Name => "Mon premier mod";   // nom affiché
       public override Version Version => new(1, 0, 0);
       public override string Author => "Moi";
       public override string Description => "Soigne Link quand il entre chez lui.";

       public override void Load(ModContext ctx)
       {
           Game.Events.World.AreaEntered.Subscribe(e =>
           {
               if (e.Area.Id == AreaId.LinksHouse) Game.Link.Heal(8 * 3);   // trois cœurs
           });
       }
   }
   ```
3. Compilez : `dotnet build mods/MonMod`. Le mod arrive directement dans
   `src/Triforge/bin/Debug/net9.0/Mods/MonMod/`. Lancez le jeu, puis lisez `Mods/mods.log` : il dit quels mods
   sont chargés, ou pourquoi l'un d'eux ne l'est pas.
4. Les images et les fichiers de données vont dans `mods/MonMod/Content/`. Ils sont copiés avec le mod ; chargez-les
   avec `ctx.LoadImage("Content/image.png", largeurFrame, hauteurFrame)`.
5. Pour les joueurs : **Publier** dans Visual Studio (n'importe quel profil de dossier) ouvre le même panneau de
   publication que le modèle (le paquet réglé là, gardé dans `mods/MonMod/Package/`). `dotnet publish mods/MonMod -c
   Release` fait directement `local/packages/MonMod-<version>.tfmod`. Les bibliothèques du jeu (MonoGame...) ne sont
   pas mises dans le paquet : le jeu les a. Les captures d'écran montrent les graphismes du jeu : elles ne vont pas
   dans git (`mods/*/Package/screenshots/` est ignoré).

## Ce qu'un mod voit

Un mod n'écrit que `using Triforge.Api;` : tout y est, en objets, sous `Game` (`Game.Sound`, `Game.Events`,
`Game.World.Rooms`, `Game.Link`, `Game.Memory`...), chacun un objet (`Game.Sound` est un `GameSound`). Il est compilé contre
`Triforge.Api` et `Triforge.Presentation` (les écrans HD : `UiPainter`, `UiScreen`...).
Dans un mod, `Game` est celui de l'API, même avec `using Microsoft.Xna.Framework;` (un alias que `mods/Mod.props` et le
modèle de mod ajoutent). Le jeu d'origine et le moteur ne lui sont pas accessibles directement : il
passe par l'API.

### Le jeu en objets (`Triforge.Api`)

Tout ce qui vit dans le jeu est un objet, rangé par sorte, avec ses nombres et ses événements. `Game` est l'entrée :
```csharp
using Triforge.Api;

static readonly PropertyKey<bool> Enrage = new("enrage", false);   // une donnée du mod, sur n'importe quel objet

var octo = Game.Enemies[EnemyId.Octorok];        // un type : tous les Octoroks
octo.Health = 12;                                // leur santé à l'apparition (Reset() rend celle du jeu)
Game.Enemies["green sword soldier"].ContactDamage = 3;   // groupe de dégâts ; par nom aussi, en mots ou comme l'identifiant
Game.Bosses[BossId.Moldorm].Died += e => Game.Link.Heal(8 * 4);
octo.Spawned += e => e.Actor.Properties.Set(Enrage, true);

foreach (var ennemi in Game.Actors.Alive.Enemies)            // ce qui est là maintenant
    if (ennemi.DistanceTo(Game.Link) < 48)
        ennemi.SetVelocityAwayFrom(Game.Link, 16);
var proche = Game.Actors.Npcs.NearestTo(Game.Link);

var nouveau = octo.Spawn(Game.Link.X + 32, Game.Link.Y);     // en faire apparaître un
var bombe = Game.Ancillas[AncillaId.Bomb].LaunchFromLink();  // poser une bombe comme Link
Game.Link.Damaged += e => Log($"Link perd {e.Amount}");
```
- Les registres : `Game.Sprites` (les 243 types de sprites du jeu), `Enemies`, `Bosses`, `Npcs`, `Pickups`, `Props`,
  `Hazards`, `Projectiles`, `Ancillas` (les 67 types de ce que les objets de Link et les scènes mettent dans le monde :
  flèches, bombes, boomerang, tirs des baguettes, sorts, étincelles...), `ModTypes` (les types de sprites des mods, par
  leur nom complet `"MonMod.Gluant"`). Un identifiant par type (`EnemyId`, `BossId`..., `SpriteId` pour tous, mêmes
  valeurs que le jeu ; `AncillaId`), ou le nom, en mots ou comme l'identifiant.
- Les types : `Health` et `ContactDamage` (le groupe de dégâts) (sprites du jeu ; valent aussi pour les types que le jeu prépare à sa façon),
  `Spawn(x, y)` (sprites du jeu et des mods), `LaunchFromLink()` (bombe, flèche, boomerang, tirs des baguettes, feu de la
  lanterne, bloc de Somaria, poudre : `CanLaunch`), `Instances`, `Properties`.
- Les acteurs : `Game.Actors` (requête relue à chaque parcours : `Alive`, `OfKind`, `OfType`, `Near`, `Touching`,
  `NearestTo`, `Enemies`, `Ancillas`...), `Game.Link`. Un acteur est un objet par vie : une fois parti (ou son
  emplacement pris par autre chose, un ennemi devenu sa récompense...), `Exists` est faux et le suivant est un autre
  objet. Tous ont position (`X`, `Y`, `Z`, `Floor`), vitesses, `Facing`, `HitBox`, `Properties`. Ceux qui ont de la
  santé (`Creature` : sprites, Link) ont `Health`, `Damage`, `Kill`. Les sprites : `AiState`, `Timer`, `Frame`,
  `Remove`, `Move`, `Draw`... et `Raw` (le `Sprite`, tous ses membres). Les ancillas : `Timer`,
  `Step`, `Remove`. Link : `MaxHealth`, `Rupees`, `Magic`, `State`, `Heal` ; `Damage` et `Kill` passent par le jeu
  (clignotement, son, game over).
- Les événements, sur un type (tous ses acteurs) ou sur un acteur : `Spawned` (le jeu l'a déjà mis en place : changer
  sa santé là tient), `Removed` ; pour ce qui a de la santé `Damaged` (`e.Amount`) et `Died`.
- Un personnage posé par un mod (`Game.Actors.Spawn`) est un `Person`.
- La référence complète : `docs/MODDING-API.md`, « The game as objects ».

### Les comportements : l'IA des acteurs

Un comportement fait agir un acteur à chaque image où il est actif, **à la place** du code du jeu. On le met sur un
type (tous ses acteurs : un type du jeu, un type d'un mod, un type d'ancilla) ou sur un seul acteur :
```csharp
// tous les Octoroks : le jeu pour l'allure et le combat, nos déplacements
Game.Enemies[EnemyId.Octorok].Behavior = new StateBehavior("guet")
    .On("guet", s => { s.Actor.RunOriginal(); if (s.Actor.DistanceTo(Game.Link) < 64) s.Go("charge"); })
    .On("charge", s =>
    {
        s.Actor.RunOriginal(move: false);          // le jeu le dessine, le fait attaquer et blesser, sans le bouger
        s.Actor.SetVelocityToward(Game.Link, 24);
        s.Actor.Step();                            // avance et s'arrête aux murs comme les sprites du jeu
        if (s.Time >= 60) s.Go("guet");
    })
    .WhenDamaged((s, degats) => s.Go("guet"));

// tout prêt, assemblé
Game.Enemies[EnemyId.Moblin].Behavior = Behaviors.Near(96,
    near: Behaviors.All(Behaviors.KeepDistance(48, 80, 12), Behaviors.Shoot(Game.Projectiles[ProjectileId.OctorokRock], 40, 24)),
    far: Behaviors.Wander(8));

// un seul acteur
var garde = Game.Enemies[EnemyId.Octorok].Spawn(x, y);
garde.Behavior = Behaviors.Patrol(16, loop: true, (x, y), (x + 64, y), (x + 64, y + 64));
```
- `RunOriginal()` lance le comportement du jeu pour cette image (pour un sprite de mod : l'`Update` de son type) :
  avant, après ou à la place du sien. `RunOriginal(move: false)` : pareil mais l'acteur garde sa place. Sans lui, un
  sprite du jeu n'est ni dessiné ni blessé par le jeu.
- Écrire le sien : une classe `Behavior` (`Update`, et si besoin `Start`, `Stop`, `Damaged`, `Died` ; `Data<T>(acteur)`
  pour les données de chaque acteur), `Behavior<Enemy>` ou `Behavior<Ancilla>` pour une seule classe d'acteurs, ou
  `Behavior.From(a => ...)`.
- Les états : `StateBehavior` (états en fonctions ou en objets `State`, `Time` dans l'état, `Go`, `Previous`, `Data`,
  `WhenDamaged`, `WhenDied`, `StateOf`).
- Prêts à l'emploi (`Behaviors`) : `Still`, `Chase`, `Flee`, `KeepDistance`, `Wander`, `Patrol`, `Shoot`, et pour
  les assembler `All`, `When`, `Near` ; `Original` pour laisser le jeu faire.
- Un comportement qui plante est écrit dans `Mods/mods.log` et ne tourne plus : le jeu reprend la main.

### Les textes : tous les textes du jeu et du moteur

Chaque texte existant se lit et se change : les messages de la boîte de dialogue du jeu (`Game.Texts`) et tous les
textes des écrans du moteur (`Game.Texts.Engine` : pause, options, aides des touches, pages des mods, chargement...).
`Game.Texts.All` les donne tous. Chacun a son texte d'origine (`Original`), son texte affiché (`Text`, à changer) et
`Reset()`.
```csharp
var m = Game.Texts[MessageId.SignLostWoods]; // un message du jeu, par son nom
m.Text = "Ah, [Name] ! Prends ceci.";        // montré à sa place, partout
m.SetText(() => $"Tu as {Game.Link.Rupees} rubis.");   // fait à chaque affichage
m.Reset();                                   // le texte du jeu revient

var bonjour = Game.Texts.Add("Bonjour [Name] !");      // un texte du mod
bonjour.Show();
Game.Texts.Show("Une ligne, une fois.");
Game.Events.Text.Showing.Subscribe(e => { if (e.Message.Id == 0x5C) e.Text += "[Scroll]Aujourd'hui seulement."; });

Game.Texts.Engine["pause.continue"].Text = "Reprendre l'aventure";            // le menu pause
Game.Texts.Engine["options.SYSTEM.Autosave.label"].Text = "Sauvegarde auto";  // un réglage des options
foreach (var t in Game.Texts.Engine.Search("save")) ctx.Log($"{t.Key} : {t.Text} ({t.Where})");
```
- Les messages s'écrivent comme les textes du jeu (`[Name]`, `[Choose]`, `[2]`, `[3]`, `[Scroll]`, `[Waitkey]`,
  `[A]`...) ; un texte sans `[2]`, `[3]` ni `[Scroll]` est coupé en lignes tout seul ; les lettres accentuées sont
  dessinées à partir de celles du jeu.
- Les textes du moteur ont une clé (`pause.continue`, `options.VIDEO.Filter.label`, `hints.back`...) et disent où
  ils s'affichent (`Where`). Un texte avec `{0}`, `{1}`... reçoit ses morceaux à l'affichage : les garder.
- Les textes dessinés en images (noms des objets du menu, titre) sont des graphismes, pas des textes.

### Les graphismes et les apparences

Tous les graphismes du jeu se lisent, se remplacent et se remettent d'origine par `Game.Graphics` : les feuilles de
tuiles des sprites et du décor (en numéros de couleurs ou en images), les palettes, les couleurs à l'écran, Link, la
police de la boîte de texte, les images des boutons. Les mots dessinés en images (noms des objets du menu, PENDANTS,
CRYSTALS...) sont dans les feuilles de sprites `Menu1`, `Menu2` et `Menu3` (`SpriteSheetId`).
```csharp
var feuille = Game.Graphics.SpriteSheets[SpriteSheetId.Menu2];   // 128 x 64, 4 couleurs (le HUD, les menus)
ModImage image = feuille.Picture();                      // en gris
feuille.Replace(monImage, new uint[] { 0, 0xff303030, 0xff909090, 0xfff8f8f8 });
Game.Graphics.Palettes[PaletteId.MainSprites][3] = Colors.Rgb(255, 0, 0);
Game.Graphics.ScreenColors[0] = Colors.Rgb(0, 0, 64);   // tout de suite
Game.Graphics.Link.Load(ctx.PathOf("Content/link.zspr"));
Game.Graphics.Font.Redraw('e', pixels, 6);              // une lettre du jeu redessinée
Game.Graphics.ResetAll();                                // tout d'origine
```
Les feuilles et les palettes changées s'affichent au prochain lieu chargé (salle, zone).

**Les images d'un sprite du jeu, par son nom** : un oiseau, un écureuil, une abeille, une chauve-souris dessinés par un
mod n'importe où, faits par le code du jeu lui-même à partir des données du joueur (ses graphismes et ses couleurs là
où il vit dans le jeu). Aucun numéro de feuille, de tuile ou de palette dans le mod : il marche avec toutes les
versions du jeu.
```csharp
var oiseau = Game.Sprites[SpriteId.LostWoodsBird].Pictures;   // vit dans le bosquet de l'Épée : ses couleurs
var aile = oiseau.Frame(1);                                    // son image 1 (le sprite_graphics du jeu)
aile.Draw(x, y, z: 12, flipX: true);                           // à 12 pixels du sol, tourné de l'autre côté
var abeille = Game.Sprites[SpriteId.Bee].Pictures.Frame(0, behavior: 1);   // une abeille qui vole
```
Demandées entre deux images du jeu (un événement Frame, la mise à jour d'un mod), jamais dans `Load`.

**L'apparence d'un acteur** : une image du mod dessinée à la place de celle du jeu, sur un type ou un seul acteur
(sprites du jeu, des mods, ancillas) ; le jeu continue de le faire agir, toucher, blesser :
```csharp
var gluant = ModImage.Load(ctx.PathOf("Content/gluant.png"), 16, 16);
Game.Enemies[EnemyId.Octorok].Look = new Look(gluant) { FrameTime = 10, MirrorWhenFacingLeft = true };
Game.Ancillas[AncillaId.Arrow].Look = new Look(ModImage.Load(ctx.PathOf("Content/trait.png"), 8, 8));
```

### Le monde, les objets de Link et la partie

```csharp
var w = Game.World;
w.Entered += e => ctx.Log($"Link entre dans {e.Place} (venant de {e.Previous})");
w.Rooms[RoomId.LinksHouse].Change(r => r.Sprites.Add(new RoomSprite(SpriteId.Cucco, 18, 20)));   // une poule chez Link
w.Areas[AreaId.LinksHouse].SetTile(20, 30, 0x0021);                                    // une tuile du monde
w.Entrances[EntranceId.LinksHouseIntro].Room = 0x105;                                   // une porte qui mène ailleurs
w.Dungeons[DungeonId.EasternPalace].HasBigKey = true;                                              // la grande clé du Palais de l'Est

Game.Items[ItemId.Hookshot].Give();
Game.Items[Equipment.Sword].Level = 3;            // l'épée trempée, visible tout de suite
Game.Items.Bottles[1].Content = BottleContent.RedPotion;   // une potion rouge
Game.Link.Rupees = 500;
DungeonPrize.Pendant(1).Give();
```
Les salles et les zones changées s'affichent au prochain chargement du lieu.

### Un jeu complet en code

L'API passe en premier : tout ce que fait le GD Editor (sa base de données, ses cartes, ses salles, ses événements),
un mod le fait aussi, et davantage. Le GD Editor est son interface pour ceux qui ne codent pas ; chacun choisit de
coder ou d'utiliser l'éditeur. `mods/SmallQuest` est un jeu complet écrit seulement avec l'API :
- son titre (`Game.Ui.Title.ReplaceWithName`) ;
- un monde à lui (`ModWorld`), où commence chaque nouvelle partie (`Game.Story.NewFile.StartOutdoors`) ;
- un ancien qui raconte l'histoire avec des commandes d'événements lancées depuis le code ;
- un donjon de deux salles (`Game.World.Entrances.Add`, `ModWorld.AddDoor` / `AddExit`) ;
- un coffre qui contient un objet du mod (`new RoomChest(cloche)`) ;
- un boss (`ModSpriteType` posé par `RoomModSprite`, vaincu par `Game.Effects.DefeatBoss` avec son réceptacle de cœur) ;
- sa propre fin (`Game.Story.Ending`).

Les événements à commandes (ceux du GD Editor, à la RPG Maker) sont dans `Game.Scripts` :

```csharp
Game.Scripts.Run(new[]
{
    EventCommand.Say("Merci, [Name]."),
    new EventCommand("switch", null, 1, 1, 1),   // interrupteurs 1 à 1 : allumés (0 éteint, 2 inversé)
});
if (Game.Scripts.Switch(1)) Game.Log.Write("le boss est vaincu");
Game.Scripts.UseFile("events.json");          // ou tout un livre d'événements (EventBook)
```

Le contenu des salles se crée avec les constructeurs : `new RoomObject(...)`, `new RoomDoor(...)`,
`new RoomSprite(...)`, `new RoomSecret(...)`. Les sprites d'un mod se posent dans une salle quand elle est prête
(`Game.Events.World.RoomReady`, ou `RoomModSprite` dans la définition de la salle). Le `Update` d'un sprite de mod
appelle `s.CheckContactWithLink()` pour que les armes de Link le touchent et que son contact blesse Link.

### Le temps et la météo

`Game.Time` (l'heure, les jours, les saisons, la lune, la nuit) et `Game.Weather` (le temps qu'il fait, la neige au sol)
sont partagés par tous les mods. Un mod les pilote (Living World : il fait avancer l'heure et choisit la météo), les
autres les lisent ; sans lui, il est 8:00 au premier jour du printemps sous un ciel clair. Les événements
`Game.Events.Time` et `Game.Events.Weather` préviennent chaque mod, quel que soit le mod qui a changé l'heure ou le ciel.
```csharp
if (Game.Time.IsNight && Game.Weather.Here == WeatherKind.Storm) { ... }
Game.Events.Time.HourChanged.Subscribe(e => { if (!e.Jumped) ... });   // une heure de plus à l'horloge (pas un saut : une partie chargée...)
Game.Events.Time.DayChanged.Subscribe(e => ctx.Log($"jour {e.Day}"));
Game.Events.Weather.Changed.Subscribe(e => ctx.Log($"{e.Previous} -> {e.Current}"));
Game.Weather.Kind = WeatherKind.Rain;    // une danse de la pluie : le mod qui pilote la météo repart de là
```
Chaque zone a son biome (`Game.World.Areas[AreaId.LakeHylia].Biome` : forêt, plaine, village, eau, montagne, désert,
marais, cimetière, château ; `Game.World.Biome` là où est Link), qu'un mod peut changer pour ses propres terres.

`mods/LivingWorld` est l'exemple complet d'un mod qui pilote une part du monde pour les autres, uniquement par les
objets, les noms et les événements de l'API : le ciel et les couleurs (`Game.Graphics.Sky`, `Grade`) quand
`Game.World.IsOutdoorsOnScreen`, la carte (`Game.World.Map.IsShown`, `Map.Look`), une ligne sur le HUD du jeu
(`Game.Graphics.DrawHud` quand `IsHudShown`), la pluie entendue (`Game.Sound.PlayAmbient`, `Game.Sound.Ambient`), ses
réglages (`ModMenu`, `ctx.Settings`), ce qu'il garde dans la partie (`ctx.FileData` et `OnSaving`), ses interrupteurs de
test (`Game.Launch.TryGet`).

### Les définitions JSON (sans C#) et le rechargement à chaud

Un mod peut décrire son contenu dans des fichiers JSON de son dossier `Data/` : ils sont appliqués au démarrage,
puis **relus pendant que le jeu tourne** dès qu'un fichier change (ou une image de son dossier `Content`) : ce qu'il
avait donné est défait, puis ce qu'il dit maintenant est appliqué. Une entrée fautive est écrite dans
`Mods/mods.log` et ignorée, les autres s'appliquent.
```json
{
  "types":   { "Octorok": { "health": 12, "behavior": { "chase": { "speed": 16 } } } },
  "enemies": { "Gluant": { "health": 6, "look": { "image": "Content/gluant.png", "frameWidth": 16 },
                           "behavior": { "wander": { "speed": 6, "radius": 48 } } } },
  "spawns":  [ { "area": "LinksHouse", "type": "Gluant", "x": 360, "y": 260 } ],
  "texts":   { "SignLostWoods": "Ah, [Name] !" },
  "engineTexts": { "pause.continue": "Reprendre" },
  "palettes": { "MainSprites": { "3": "#FF0000" } }
}
```
Toutes les clés (types, ennemis, comportements, apparitions, textes, palettes, feuilles) : la référence de l'API,
« JSON definitions ».

### Le réseau : jouer ensemble en réseau local ou sur Internet

Les fondations pour les mods en réseau : un joueur héberge, les autres le rejoignent (par adresse, ou trouvés sur le
réseau local), ils s'envoient leurs propres messages et partagent des acteurs.
```csharp
public sealed class Discussion { public string Texte { get; set; } }

var s = Net.Session;                                   // ou Game.Net
s.Host("Lejiww");                                      // ou s.Join("192.168.1.20", name: "Zelda")
s.On<Discussion>((de, m) => Game.Texts.Show($"{de.Name} : {m.Texte}"));
s.PeerJoined += j => s.Send(j, new Discussion { Texte = $"Bienvenue {j.Name} !" });
Net.Looks["MonMod.Fantome"] = new Look(ModImage.Load(ctx.PathOf("Content/fantome.png"), 16, 24));
s.Share(Game.Link, "link", "MonMod.Fantome");          // les autres voient un fantôme là où est Link
var reseau = Net.Browse();                              // les parties du réseau local : reseau.Games
```
- Un message est une simple classe C# (propriétés publiques) ; il arrive entier et dans l'ordre, sur le fil du jeu.
- Sur Internet : rejoindre l'adresse de l'hôte (son routeur doit laisser passer le port 47631). La première fois
  qu'un jeu héberge, Windows peut demander l'autorisation de son pare-feu.
- Pour tester sur un seul PC : plusieurs sessions dans le même jeu (`Net.Add(new NetSession())`), qui se rejoignent
  sur 127.0.0.1 ; `SimulatedLatency` simule un joueur lointain.
- Le transport (UDP par défaut, TCP fourni aussi) se remplace par un autre (serveur relais) sans rien changer
  d'autre : `INetTransport`.

Les joueurs et leurs Links : `Game.Players` (qui est là, sa couleur, où est son Link) et `Game.Players.ShowsLinks = true`
(le Link de chacun chez les autres, là où ils jouent le même endroit, à sa couleur, son nom au-dessus). Un moment de la
partie s'envoie : `Game.Replay.Moment().ToBytes()` d'un côté, `Game.Replay.Play(ReplayRecord.FromBytes(...))` de
l'autre (une course part ainsi du même instant pour tous). Le mod Multiplayer (livré avec le jeu) fait tout cela.

**Un mod compatible avec le jeu à plusieurs, les replays et les courses.** Le jeu est déterministe : les mêmes boutons
depuis le même moment donnent les mêmes images. Un mod le reste si tout ce qu'il change dans la partie (sprites,
dégâts, objets, la mémoire du jeu) vient des images du jeu :
- son hasard est `Game.Random` (sauvé avec la partie), jamais `System.Random`, l'heure du PC ou un minuteur ;
- il lit les boutons par `Game.Events.Input.Read` (ceux de l'image, ceux d'un replay en lecture), jamais le clavier ;
- son état de partie est dans ses `FileData` et ses sprites (gardés dans les instantanés), pas dans des champs perdus
  à la restauration ;
- ce qui ne fait que se voir (particules, nuages, effets) peut utiliser n'importe quel hasard.
- son monde se décide dans sa partie serveur (voir plus bas), jamais dans sa partie joueur.
Le test : `bash tools/determinism.sh` avec le mod (deux copies du jeu, une heure, la mémoire comparée).
Une partie venue d'ailleurs (un replay, le moment d'un autre joueur) n'écrit rien dans les sauvegardes du joueur :
ni `sram.dat`, ni les `FileData` des mods, ni le temps de jeu ou les succès, jusqu'au retour à l'écran titre.

### Le serveur : chaque mod a deux parties (comme Minecraft)

Le serveur décide du monde et il est le maître de tous les joueurs qui y sont connectés. Seul ou en hébergeant, le
serveur tourne dans ce jeu ; une partie rejointe a son serveur chez l'hôte (plus tard : un serveur dédié, avec son
propre dossier Mods). Chaque mod a donc obligatoirement deux parties :
```csharp
// la partie serveur (obligatoire) : ce qu'elle décide, partage et dit
public override void LoadServer(ModServer server)
{
    server.Share("meteo", () => meteo);                       // envoyée à chaque joueur quand elle change
    server.On<int>("cloche", (joueur, n) => server.Send("sonne", n));   // une demande d'un joueur, puis à tous
}
// la partie joueur : elle écoute son double serveur et applique
public override void Load(ModContext ctx)
{
    ctx.Server.OnShared<Meteo>("meteo", m => Appliquer(m));
    ctx.Server.On<int>("sonne", n => Game.Sound.PlayEffect(SoundEffect.Blip));
    // ... ctx.Server.Send("cloche", 3) pour demander au serveur
}
```
- Seul, le serveur et le joueur sont le même jeu : les messages arrivent tout de suite, un seul chemin à écrire.
- Rien d'autre que des messages ne passe par le réseau : jamais de fichier. Pour rejoindre, il faut le même jeu et
  exactement les mêmes mods aux mêmes versions ; sinon le serveur refuse et dit chaque différence.
- Un mod dont le serveur ne décide rien (une apparence, un écran à soi) laisse `LoadServer` vide et écrit pourquoi.
- L'heure et la météo du jeu (`Game.Time`, `Game.Weather`) sont celles du serveur.

### Le son : bus d'envoi pour ses propres effets (réverbération, écho, filtres...)

Un mod peut traiter lui-même des sons choisis du jeu, sans toucher au son d'origine : il ouvre un **bus**
(`Game.Sound.CreateBus`), y envoie des sons, et donne un traitement qui reçoit le bus et rend le son « mouillé ».
```csharp
var bus = Game.Sound.CreateBus(ctx, "reverb");
var reverb = new Reverb(bus.SampleRate);       // le traitement du mod (exemple complet : tools/TestProbe/ProbeReverb.cs)
bus.Effects = 0.6f;                            // tous les bruitages, à 60 %
bus.SetEffect(SoundEffect.LowHealthBeep, 0);   // sauf le bip de vie faible
bus.Process = reverb.Process;                  // appelé pour chaque bloc de son
Game.Events.World.RoomEntered.Subscribe(_ => reverb.Target = 0.86f);   // dans les salles : une longue queue
Game.Events.World.AreaEntered.Subscribe(_ => reverb.Target = 0.35f);   // dehors : une courte
```
- **Ce qu'on envoie**, chacun avec un niveau d'envoi de 0 à 1 (rien au départ) :
  - les bruitages du jeu : tous (`Effects`), ou un par un (`SetEffect(SoundEffect.Explosion, niveau)` ; un niveau 0
    l'exclut ; `ResetEffect` le rend à `Effects`) ;
  - les boucles d'ambiance (pluie, vent...) : `Ambients`, ou une par une (`SetAmbient(AmbientSound.HeavyRain, niveau)`) ;
  - la musique (`Music`) : celle de la puce son et les fichiers (packs de musiques, musique d'un mod) ;
  - les sons du mod : `bus.PlayEffectFile(ctx, "Content/clac.ogg", pan, envoi)` le joue comme
    `Game.Sound.PlayEffectFile` et l'envoie au bus. Un bruitage remplacé par un fichier (`ReplaceEffect`) est envoyé
    comme le bruitage qu'il remplace.
- Les sons du jeu sont pris sur les voix de la puce son, au moment où elles entrent dans le mélange, avec leur volume
  et leur panoramique : la synthèse d'origine et le son « sec » ne changent pas. Un bruitage fait de plusieurs voix
  compte comme le bruitage demandé. Les options du joueur (musique ou bruitages coupés) s'appliquent aussi au bus.
- **Le traitement** (`bus.Process`) reçoit un `SoundBusBlock` par image du jeu (environ 1/60 s) : `Input`, le bus en
  stéréo entrelacée (gauche, droite...) de -1 à 1, `Frames` et `SampleRate` ; il écrit le son mouillé seul dans
  `Output` (vide au départ). Ce son est mélangé au même bloc, en phase avec le jeu, au niveau `Return` (0 à 2).
  Il tourne pendant la création du son, le son verrouillé : ne faire que du son (pas d'objets du jeu), vite, sans
  allouer de mémoire, et ne rien garder du bloc après l'appel. Un traitement qui lève une exception est écrit dans
  `mods.log` et retiré.
- Les réglages (envois, `Target` de l'exemple...) se changent depuis le jeu (événements, `Frame`) : le traitement les
  lit au bloc suivant. Les transitions et la queue de la réverbération sont celles du mod.
- 4 bus au plus, tous mods confondus (`CreateBus` rend null ensuite, et l'écrit dans le log) ; `bus.Close()` en rend un.
  `bus.InputPeak` donne le niveau reçu au dernier bloc, pour vérifier ce que le bus entend. `Game.Sound.Buses` : ceux
  ouverts.

La **RAM du jeu** se lit et s'écrit directement par `Memory`, avec les noms des variables du C (variables.h) ou par
adresse :
```csharp
Game.Memory.link_x_coord += 16;                 // Link 16 pixels à droite
byte etat = Game.Memory.Get_sprite_state(k);    // l'état du sprite k
Game.Memory.sprite_x_lo[k] = 0x40;              // un tableau, par emplacement
ushort mot = Game.Memory.Word(0xF340);         // 7E:F340 (une adresse de la WRAM moins 0x7E0000)
```
Ce qui est écrit est ce que le jeu lit à sa prochaine image.

**Des sons en boucle** (un ruisseau, des grillons, le vent) : `Game.Sound.PlayLoop` les joue sans fin, avec un volume et
une position qu'on change quand on veut (sans claquement), et `Stop` les éteint en fondu.
```csharp
var grillons = Game.Sound.PlayLoop(ctx, "Content/grillons.ogg", volume: 0);
grillons.Volume = Game.Time.IsNight ? 0.5f : 0f;        // à chaque image : il monte et descend en douceur
Game.Sound.PlayEffectFile(ctx, "Content/pic.ogg", pan: -0.5f, volume: 0.6f);   // un son, à gauche, moins fort
```

### Les codes du jeu : des noms, jamais des numéros

Tout ce que le jeu numérote a son nom dans l'API (des `enum`) : on écrit ce qu'on veut dire, l'éditeur propose la
liste.
```csharp
Game.Sound.PlayEffect(SoundEffect.Secret);                  // le petit air d'un secret trouvé
Game.Sound.PlayMusic(MusicTrack.DarkWorld);
Game.Sound.PlayAmbient(AmbientSound.HeavyRain);
Game.World.Areas[AreaId.Kakariko].SetTile(10, 12, 0x2E6);
Game.World.Rooms[RoomId.LinksHouse].Change(d => d.Sprites.Add(new RoomSprite(SpriteId.Cucco, 18, 20)));
var e = Game.World.Entrances.AddLike(EntranceId.EasternPalace, Game.World.Rooms.NewId(34), DungeonId.EasternPalace);
if (Game.Story.Progress >= StoryProgress.AgahnimBeaten) { ... }
room.Change(d => { d.Tag1 = RoomTag.ClearRoomToOpen; d.Doors[0].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.SmallKey)); });
```
- Les sons : `SoundEffect` (les deux canaux du jeu réunis : la valeur porte le canal), `AmbientSound`, `MusicTrack`.
- Le monde : `AreaId` (les 160 écrans de l'overworld du jeu ; un monde de mod numérote ses propres zones), `EntranceId`,
  `DungeonId`, `RoomId` (les 296 salles du jeu : `RoomId.LinksHouse`, `RoomId.EasternPalace1FBigChest`... ; les salles
  d'un mod prennent leur identifiant par `Game.World.Rooms.NewId(banque, colonne, rangée)`) ; le contenu des salles : `RoomTag`, `RoomEffect`, `RoomCollision`, `RoomBackground`, `RoomDoorType`, `RoomObjectId`
  (et `RoomSingleObject`, `RoomSpecialObject`) ; `Facing` pour un côté.
- Les textes et les graphismes : `MessageId` (les 397 messages du jeu : `Game.Texts[MessageId.SignLostWoods]`),
  `SpriteSheetId` et `BackgroundSheetId` (les planches ; `SheetNNN` : une planche encore sans nom), `PaletteId`
  (`Game.Graphics.Palettes[PaletteId.MainSprites]`), `HitBoxShape` (`Box32x28`), `RoomLayout` (`OneRoom`), `FileField`
  (`Game.File[FileField.Bombs]`). Une sortie est un objet : `Game.World.Exits[RoomId.EasternPalace1FEntrance]`,
  `Exits.Add(...)` et `monde.AddExit(...)` la donnent.
- L'histoire et le reste : `StoryProgress`, `MapMarker`, `CreditsScene`, `SpriteId`, `SpriteState`, `ItemId`,
  `ReceiptId`, `MailColor`, `ShopWareKind`.
- Un numéro calculé (un générateur) se convertit : `(AreaId)a`. Les fichiers JSON (`Data/`, `scenario.json`,
  `achievements.json` : `"game:Secret"`) acceptent les noms comme les numéros.
- Restent des numéros ce qui n'a pas de nom dans le jeu : les
  textes, les sorties, les jeux de sprites et de palettes, les tuiles map16 (`OverworldTile` en nomme une partie).

## Identité d'un mod

Chaque mod expose dans son code :

| Propriété | Rôle |
|---|---|
| `Id` | Nom interne, sans espace ni caractère spécial. Il sert à enregistrer le contenu et les données sauvegardées, et les autres mods l'utilisent pour dépendre de celui-ci. |
| `Name` | Nom affiché au joueur. |
| `Version` | Version du mod (majeure.mineure.correctif). |
| `Author`, `Description`, `Website` | Informations affichées dans l'onglet MODS. |
| `ApiVersion` | Version de l'API avec laquelle le mod a été compilé, lue dans sa bibliothèque (rien à écrire). Le mod est refusé si l'API du jeu a une autre version majeure ou une version mineure plus ancienne. |
| `Dependencies` | Les mods nécessaires, chargés avant celui-ci : leur `Id` (`"ExtendedPlus"`), ou leur `Id` et la plus ancienne version qui convient (`"ExtendedPlus>=1.2"`). S'il en manque un, s'il est trop ancien, s'il ne peut pas tourner, ou si deux mods dépendent l'un de l'autre, le mod n'est pas chargé et l'écran de chargement dit pourquoi. |

## Un mod en un seul fichier (`.tfmod`)

**Un mod ne contient jamais rien du jeu original** : ni ROM, ni données du jeu, ni graphismes, musiques ou textes
qui en sont extraits (chaque joueur apporte son propre jeu ; un mod change le jeu par l'API). Le build avertit
(`warning TFGAME`) pour chaque ROM ou fichier de données du jeu trouvé dans le mod, et le paquet les refuse. Ce
contrôle reconnaît ces fichiers-là, pas une image ou un son que vous auriez extrait puis converti : cela reste votre
responsabilité.

Un `.tfmod` est le fichier à donner aux joueurs : ils le posent dans le dossier `Mods` du jeu. Au démarrage, le jeu
l'installe dans `Mods/<Id>/` (vérifié fichier par fichier), puis le charge comme tout mod. Ensuite, seule la version
compte : si la version installée est la même que celle du `.tfmod`, il n'est plus ouvert ; si elle est différente
(plus récente ou plus ancienne), le `.tfmod` remplace la version installée : ses fichiers disparus sont retirés, les
réglages du mod (`settings.json`) et les fichiers qu'il a écrits sont gardés. Une correction se publie donc avec une
nouvelle `Version`. Un fichier abîmé ou modifié est refusé (rien n'est installé, l'écran de chargement le dit).

Le `.pdb` (les numéros de ligne des erreurs dans `Mods/mods.log`) est gardé, mais compilé en Release il nomme les
fichiers sources `/_/MonMod/...` et n'a pas de SourceLink : aucun dossier du PC ni dépôt git n'y apparaît. Un `.pdb`
qui en montre un (compilé autrement) est laissé hors du paquet, et le panneau le dit.

C'est une archive zip : les fichiers du mod (sa bibliothèque, `Content`, `Data`...), `package/` (ses images) et
`mod.json`, écrit à la compilation du paquet à partir du code du mod et de son dossier `Package`, jamais à la main :

| Champ | D'où il vient |
|---|---|
| `id`, `name`, `version`, `author`, `description`, `website`, `dependencies` | La classe `Mod` du mod. |
| `api` | `ApiVersion` : la version de l'API pour laquelle le mod est compilé. |
| `entry` | La bibliothèque qui contient la classe `Mod`. |
| `icon`, `banner`, `screenshots` | Le dossier `Package` du projet (`icon.png` carré, `banner.png` large, environ 3,5 : 1, `screenshots/`), choisis dans le panneau de publication. |
| `website`, `license`, `tags`, `changes` | `Package/package.json`, réglé dans le panneau (le site : celui du code, `Website`, s'il est laissé vide). |
| `files` | L'empreinte SHA-256 de chaque fichier, calculée par Publier. |
| `built` | La date, la version de l'API du jeu qui l'a fait, compilé en Release ou non. |

Le mod est lu comme le jeu le lit au chargement : si le `.tfmod` est fait, le jeu acceptera le mod (un `Id`
valable, les champs obligatoires remplis, une API compatible, des dépendances bien écrites). Un seul mod par
fichier. `Triforge.exe --pack <dossier compilé> [--pack-assets <dossier Package>] [--pack-out <dossier>]
[--pack-dry] [--pack-report <fichier>]` fait de même sans Visual Studio (`--pack-dry` : seulement les vérifications).

## Ce qu'un mod peut faire

- **Événements à commandes** (`Game.Scripts`) : interrupteurs, variables, événements communs, listes de commandes
  lancées depuis le code, livres d'événements entiers (les mêmes que ceux du GD Editor).
- **Journal** (`Game.Log`) : `Write`, `Warning`, `Error` écrivent dans `Mods/mods.log`.
- **Événements** (`Game.Events.*`) :
  - manette (on peut modifier les boutons) ;
  - début et fin de frame ;
  - changement de module, partie commencée, reset, sauvegarde d'état chargée ;
  - zone ou salle entrée, salle prête (`RoomReady`) ;
  - Link blessé, soigné, mort, objet reçu, rubis, magie ;
  - sprite apparu, blessé, vaincu, disparu ;
  - boîte de texte ouverte.
- **Nouveaux monstres et boss** : une classe `ModSpriteType` avec `Update` (comportement) et `Draw` (apparence).
  Le jeu applique ses propres règles : dégâts de l'épée et des flèches, recul, clignotement, mort, butin
  (`Update` appelle `CheckContactWithLink()` à chaque frame).
- **Son** (`Game.Sound`) : jouer ou remplacer les bruitages et les musiques du jeu par des fichiers, des packs de
  musiques MSU-1, et des **bus d'envoi** pour traiter soi-même des sons choisis (réverbération, écho...).
- **Images** : des PNG de n'importe quelle taille et de n'importe quelles couleurs, découpés en frames. On les
  dessine dans le monde (`Sprite.Draw`, `Game.Graphics.DrawWorld`) ou à l'écran (`Game.Graphics.DrawScreen`).
  `ModImage.Text` fabrique une ligne de texte avec les lettres du jeu.
- **Données du jeu** (`Game.Data`) : les 165 blocs de données du jeu (salles, cartes, graphismes, palettes...) se
  lisent ou se remplacent par leur nom. Les quelque 1900 tables du code (vie des ennemis, dégâts, vitesses...) se
  modifient sur place.
- **Nouveaux objets** (`ModItemType`) : un objet a une icône, un nom, un coût en magie et une action sur Y.
  Une fois donné (`Game.Items.Mods.Give`), il apparaît sur une deuxième page du menu d'objets de Link (aller à droite
  après le dernier objet du jeu). Équipé, son icône s'affiche dans la case du HUD.
- **Donjons** (`Game.World.Rooms`, `Game.World.Entrances`) :
  - lire n'importe quelle salle du jeu, la modifier (objets, portes, ennemis, coffres, pots), ou créer de
    nouvelles salles (0x128 à 0x17F, 0x200 à 0xFFF et 0x1100 à 0x7FFF : plus de 32 000) ; escaliers, trous et bords de
    téléportation peuvent mener à n'importe quelle salle ;
  - créer des entrées vers ces salles et des portes sur l'overworld ;
  - créer des sorties (`Game.World.Exits.Add`) : l'endroit de l'overworld où Link ressort d'une salle
    (`Game.World.Rooms.SetExit`) ou arrive par un passage.

  Le catalogue des objets de salle est dans `docs/MODDING-ROOM-OBJECTS.md`.
- **Overworld** (`Game.World.Overworld`) : changer n'importe quelle tuile de n'importe quelle zone. Le jeu la dessine et
  gère ses collisions comme les siennes.
- **Nouveaux mondes** (`Game.World.ModWorlds`) :
  - un mod crée un overworld entier de 64 écrans, disposés comme le Monde de la Lumière ;
  - chaque zone a sa carte (partie d'une zone du jeu, puis modifiée), son apparence, sa musique et ses portes ;
  - on y entre et on en sort par des passages ;
  - la flûte, le miroir et les tourbillons ramènent au monde du jeu.
- **Textes** (`Game.Texts`) : `var msg = Game.Texts.Add("Bonjour [Name] !")` puis `msg.Show()` ouvre la boîte de
  dialogue du jeu avec le texte du mod. Le texte passe à la ligne et défile automatiquement ; les commandes du jeu
  sont disponibles entre crochets (`[Name]`, `[Choose2]`, `[A]`...). Seules les lettres anglaises (US) sont
  disponibles.
- **Apparence de Link** (`Game.Graphics.Link`, `LinkSprite`) : fichiers `.zspr` de la communauté ou recoloriages.
- **Écrans** (`ModScreen`) : `ctx.AddMenu("Libellé", ...)` ajoute un écran à la page du mod dans l'onglet **MODS** des options.
  On ouvre les options avec Select en jeu, ou depuis l'écran titre. Le jeu est en pause pendant l'écran.
- **Sauvegardes d'état** (F1-F10) : elles gardent aussi les monstres des mods et leurs données.
- **Sauvegarde** :
  - `ctx.Settings` garde les choix du joueur, pour toutes les parties ;
  - `ctx.FileData` garde la progression de la partie en cours. Elle est sauvegardée en même temps que la partie,
    comme la progression du jeu lui-même.

## L'onglet MODS

Tout mod présent dans le dossier `Mods` est chargé : il n'y a rien à activer (un `.tfmod` y est d'abord installé dans
son dossier). Pour revenir au jeu original, retirez son dossier (et son `.tfmod`). L'onglet **MODS** des options a une ligne par mod ; la choisir ouvre sa page (nom, version, auteur,
description, ou la raison pour laquelle il ne peut pas tourner) avec la liste des écrans que le mod a créés
lui-même (`ctx.AddMenu`) : A ouvre l'écran choisi, B revient aux options.

## Règles

- Ne distribuez aucune donnée de Nintendo : ni octet de la ROM, ni graphisme extrait, ni `.zspr` contenant la
  feuille d'origine. Dérivez-les à l'exécution, depuis le jeu chargé.
- Les événements, sauf `Input.Read`, sont déclenchés à la fin de la frame. On peut y modifier le jeu librement ;
  le changement s'applique à la frame suivante.
- Ce qu'un mod dessine ne dure qu'une frame : il faut redessiner à chaque frame.
- Le jeu est déterministe : avec le même état de départ et les mêmes boutons à chaque frame, on obtient la même
  partie (replays, jeu en réseau). Un mod le reste s'il tire son hasard de `Game.Random` (avec une graine, séparé de
  celui du jeu, gardé dans la sauvegarde et dans les états sauvegardés ; `Game.Random.Seed = 1234` pour une course
  ou une partie en réseau), jamais de `new System.Random()` ni de l'horloge (`DateTime`, `Stopwatch`), et rien de ce
  qui change le jeu ne doit dépendre de l'image ou de la vitesse d'affichage. Ce qu'il garde dans ses propres
  variables ne revient avec un état sauvegardé que s'il le met dans `ctx.FileData`.
- Si un mod plante, l'erreur est notée une seule fois dans `Mods/mods.log` et le jeu continue. Un sprite fautif
  est retiré, un écran fautif se ferme.

## Limites actuelles

- Un mod ne peut pas ajouter ses propres passes de rendu (ses shaders) : il dessine des images, change les couleurs
  et la lumière.
- Sur les versions japonaises du jeu, les lettres qu'un mod ajoute à la police (accents...) n'existent pas.
- Un monde est une grille de 8 x 8 cellules de 512 pixels : pour plus grand, plusieurs mondes se joignent par leurs
  bords ; une zone prend n'importe quel rectangle de cellules.
- Une salle fait 512 x 512 pixels : une grande salle en joint plusieurs, jouées comme une seule.
- Dans une salle : 16 pots, blocs et torches au plus, ensemble.
- La seconde manette n'est pas lue.
