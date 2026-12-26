"""Settings of the Triforge website: addresses, the sections and the order of their pages. Change them here only."""

PUBLISHER = "Lejiww"
PROFILE_URL = "https://github.com/Lejiww"
REPO_URL = "https://github.com/Lejiww/Triforge"
RELEASES_URL = "https://github.com/Lejiww/Triforge/releases/latest"
ISSUES_URL = "https://github.com/Lejiww/Triforge/issues"
MODS_INDEX_URL = "https://github.com/Lejiww/Triforge-mods"
BASE_URL = "https://lejiww.github.io/triforge/"
SITE_FOLDER = "triforge"
YEAR = "2026"

# The documentation's sections. Each is a folder of the site; `home` is the wiki page shown as its front page, and
# `groups` gives the order of its other pages in the menu. A page of docs/wiki written by hand must be in one of
# them: the build stops otherwise, so that a new guide is never left out.
SECTIONS = [
    {
        "id": "play", "title": "Play", "home": "Player-Guide",
        "lead": "Install Triforge, give it your ROM, play: profiles, mods, options, saves, network play.",
        "groups": [
            ("Getting started", ["Installing", "First-Start-and-Your-ROM", "Supported-Game-Versions"]),
            ("The launcher", ["Profiles", "Game-Data", "Installing-Mods", "Saves-and-Backups", "Achievements"]),
            ("The game", ["Game-Options", "Controls"]),
            ("Playing together", ["Playing-Online", "Dedicated-Server"]),
            ("Help", ["Troubleshooting", "FAQ"]),
        ],
    },
    {
        "id": "create", "title": "Create", "home": "GD-Editor",
        "lead": "Make your own adventure with the GD Editor: maps, events, the game's database. No code. It is a pre-alpha version, a demo that is not finished at all.",
        "groups": [
            ("The GD Editor", ["GD-Editor-Maps", "GD-Editor-Events", "GD-Editor-Database",
                               "GD-Editor-Testing-and-Sharing", "GD-Editor-Keys"]),
        ],
    },
    {
        "id": "mod", "title": "Mod", "home": "Modding",
        "lead": "Change the game in C#: guides, then the reference of every type and member of the API.",
        "groups": [
            ("Start", ["Getting-Started", "Your-First-Mod", "How-a-Mod-Works"]),
            ("Guides", ["Events", "Actors", "Writing-Behaviors", "New-Enemies-and-Bosses", "Texts", "Graphics",
                        "Sound", "The-World", "Items-and-the-Game-File", "Story-and-Cutscenes",
                        "Events-with-Commands", "Screens-and-Menus", "Data-Files", "Multiplayer", "A-Complete-Game",
                        "Debug-Tools", "Bug-Reports-and-Replays"]),
            ("Sharing", ["Publishing-a-Mod", "Compatibility-and-Versioning", "Rules-and-Limits"]),
        ],
    },
]

# docs/wiki's Home is the documentation's front page.
DOCS_HOME = "Home"

# The API's types by subject, for the reference's menu: the first rule whose pattern is found in a type's name
# gives its group; a type no rule names goes by the Game object it is reached from, else to "Other".
API_DOMAINS = [
    ("Core", r"^(Game|Mod|ModContext|ModApi|ModValues|ModFileData|ModSettings?|ModsLog|Registry|GameEvent|"
             r"IGameObject|PropertyBag|PropertyKey|GameLaunch|GameRandom|GameEdition|GameRegion|GameLanguage|"
             r"GameModule|GameSubmodule|EventPriority|CancelArgs|FrameArgs)(-|$)"),
    ("Events", r"^EventHub|Args$"),
    ("Multiplayer", r"Net|Server|Peer|Lan|^Player(Color)?$|GamePlayers|Transport|Replay|Ghost"),
    ("Events with commands", r"^(EventBook|EventCommand|EventCommands|EventPage|EventTrigger|EventMove|"
                             r"CommonEvent|CommandKind|CommandParam|ScriptEvent|GameScripts|StoryGate|GateKind|"
                             r"Script)"),
    ("Story and cutscenes", r"Story|Cutscene|Credits|Camera|MapMarker|NewFile"),
    ("Screens and controls", r"^Ui|Screen|Menu|Hud|Buttons?$|ButtonPicture|Control|Input|Inspector|DebugOverlay|"
                             r"Notification|Canvas|Title|Painter|Theme|Widget"),
    ("Graphics", r"Graphic|Palette|Sheet|Look$|^Look|Picture|Image|Color|Sky|Light|View|Tile(set|Set)|Frame$|"
                 r"Draw|Font|Oam|Rainbow"),
    ("Sound", r"Sound|Music|Ambient"),
    ("Texts", r"Text|Message|Dialog|Words"),
    ("Items and the game file", r"Item|Bottle|Equipment|Inventory|Shop|GameFile|FileField|Mail|Medallion|"
                                r"Achievement|Gear|Sword|Shield|Glove"),
    ("Link", r"^Link|PlayerCharacter|Follower|Bunny"),
    ("Behaviors", r"Behavior|^IState|^State"),
    ("Actors", r"Actor|Sprite|Enemy|Boss|Npc|Ancilla|Creature|Hazard|Pickup|Projectile|Prop(Id|Type)?$|"
               r"^Prop$|Effect|Facing|HitBox|^Box$|Person"),
    ("The world", r"Room|Area|Dungeon|Entrance|Exit|World|Overworld|Map|Place|Door|Chest|Grave|Biome|Weather|"
                  r"Time|Season|Moon|Warp|Whirlpool|Secret|Tile"),
    ("Data and memory", r"Memory|Data|Json|Definition|Table|Asset"),
    ("Rules", r"Rules?$"),
]
API_GAME_OBJECT_DOMAINS = {
    "Sound": "Sound", "World": "The world", "Graphics": "Graphics", "Ui": "Screens and controls",
    "Items": "Items and the game file", "File": "Items and the game file", "Link": "Link", "Net": "Multiplayer",
    "Players": "Multiplayer", "Story": "Story and cutscenes", "Texts": "Texts", "Memory": "Data and memory",
    "Data": "Data and memory", "Scripts": "Events with commands", "Events": "Events", "Actors": "Actors",
    "Rules": "Rules", "Weather": "The world", "Time": "The world", "Controls": "Screens and controls",
    "Camera": "Story and cutscenes", "Cutscenes": "Story and cutscenes", "Replay": "Multiplayer",
    "Achievements": "Items and the game file", "Shops": "Items and the game file", "Effects": "Actors",
}
