"""gde-mcp's own check, over the real protocol (a minute, no window, no game but with --play):
    python check.py SERVER.exe CONFIG.json [EDITOR_PROJECT] [--build]
Makes the project "GdeCheck" under the server's root anew. EDITOR_PROJECT: a COPY of an editor project under the root, to try editor_export on.
--build: also compiles the mod. --setup: only the setup (the configs that are wrong, the halves, a world with no project or outside the root).
--play: with either, also tries a world in the game (as the config's "play" starts it)."""
import json, math, os, shutil, struct, subprocess, sys, wave
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gde import Server, ToolError
from PIL import Image, ImageDraw
sys.stdout.reconfigure(encoding="utf-8")
args = [a for a in sys.argv[1:] if not a.startswith("--")]
exe, config = map(os.path.abspath, args[:2])
root = json.loads("\n".join(l.split(" //")[0] if not '"' in l else l for l in open(config, encoding="utf-8").read().replace("{ //", "{\n//").split("\n") if not l.strip().startswith("//")))["root"]
bad = 0


def ok(what, good):
    global bad
    bad += not good
    print(("ok    " if good else "WRONG ") + what)


def setup():
    """The config's own mistakes, in the check's words and to the AI; the halves; a world without a mod project, and one outside the root."""
    here = os.path.join(root, "GdeSetup"); shutil.rmtree(here, True); os.makedirs(os.path.join(here, "projects")); os.makedirs(os.path.join(here, "elsewhere"))
    right = json.loads("\n".join(l for l in open(config, encoding="utf-8").read().split("\n") if not l.strip().startswith("//"))); right["root"] = os.path.join(here, "projects")
    at = os.path.join(here, "config.json")

    def write(text=None, **keys):
        open(at, "w", encoding="utf-8").write(text or json.dumps({k: v for k, v in (right | keys).items() if v is not None}))
        r = subprocess.run([exe, "--check", "--config", at], capture_output=True, text=True, encoding="utf-8", errors="replace")
        return r.returncode, r.stdout

    def says(s, want, tool, **a):
        try: said = s(tool, quiet=True, **a); return want in said
        except ToolError as e: return want in str(e)

    ok("--check: a right config", write()[0] == 0)
    for what, want, keys in (("\\ in a path", "has a path with \\", dict(text='{ "root": "C:\\Users\\x" }')), ("a comma", "needs a comma", dict(text='{\n"root": "C:/x"\n"game": "C:/y"\n}')), ("a key nobody knows", 'did you mean "assets"', dict(asets="x")),
                             ("no root", "root: it is not given", dict(root=None)), ("no such folder", "there is no folder", dict(root=here + "/nothing")), ("no game data", "assets: it is not given", dict(assets=None)),
                             ("a game folder without the game", "game: there is no", dict(game=here)), ("play is no list", "play: a list is wanted", dict(play="x"))):
        code, said = write(**keys)
        ok("--check: " + what, code == 1 and "WRONG" in said and want in said)
        if what in ("\\ in a path", "no root", "no game data"):
            with Server(exe, "--config", at) as s: ok("  the AI gets the same words", says(s, want, "game_list", what="maps") and want in s.hello["instructions"])
    for half, there, gone in (("mod", "creature_set", "world_create"), ("world", "world_create", "creature_set")):
        write(tools=half)
        with Server(exe, "--config", at) as s:
            names = [t["name"] for t in s.ask("tools/list")["tools"]]
            ok(f'"tools": "{half}": {len(names)} tools', there in names and gone not in names and "sprite_draw" in names and says(s, "is not loaded", gone, name="x") and gone not in s.hello["instructions"])
    write()
    with Server(exe, "--config", at) as s:
        ok("with no world and no project: what to do", says(s, "world_create makes one", "world_open") and says(s, "world_open opens one", "world_status"))
        s("world_create", quiet=True, name="Alone", folder="Alone", width=16, height=16)
        ok("a world with no mod project: its picture is kept", says(s, "alone.png", "world_picture", map=1, name="alone"))
        if "--play" in sys.argv:
            ok("a world with no mod project in the game", "frame 30: " in s("world_play", quiet=True, shots=[30], gif=dict(**{"from": 1, "to": 9})))
            ok(f"progress told {len(s.progress)} times, always more", s.progress and all(a["progress"] < b["progress"] for a, b in zip(s.progress, s.progress[1:])))
        s("project_create", quiet=True, folder="Late", id="Late", title="", author="", description="")
        s("sprite_create", quiet=True, name="sheet", width=32, height=16, ramps={"c": ["#204020", "#60A060"]})
        ok("a project opened after the world: its drawings are found", says(s, "tileset", "tileset_set", name="T", sprite="sheet"))
        s("world_save", quiet=True)
    out = os.path.join(here, "elsewhere", "Mine"); shutil.move(os.path.join(here, "projects", "Alone"), out); shutil.move(os.path.join(here, "projects", "Alone.original"), out + ".original")
    with Server(exe, "--config", at) as s: ok("a world outside the root: how to open it", says(s, '"folders"', "world_open", folder=out))
    write(folders=[os.path.join(here, "elsewhere")])
    with Server(exe, "--config", at) as s:
        ok('"folders": it is listed and opens where it is', says(s, "Mine", "world_open") and says(s, '"Alone"', "world_open", folder=out))
        s("world_save", quiet=True)
        ok("  nothing of the server's is left beside it", sorted(os.listdir(os.path.dirname(out))) == ["Mine", "Mine.original"])
        with Server(exe, "--config", at) as two: ok("  a second server does not open it too", says(two, "is open in another chat", "world_open", folder=out))
        ok("  the game as the ROM makes it is not opened", says(s, "it stays as it is", "world_open", folder=out + ".original"))
        ok("  nothing new is made there", says(s, "is outside the server's root", "world_create", name="x", folder=out + "2"))
    ok("  free again when the server ends", not os.path.exists(os.path.join(out, "editor.lock")))
    shutil.rmtree(here)


if "--setup" in sys.argv:
    setup()
    print("all well" if not bad else f"{bad} WRONG")
    sys.exit(bool(bad))

with Server(exe, "--config", config) as s:
    q = lambda t, **a: s(t, quiet=True, **a)

    def refused(what, t, **a):
        try: q(t, **a)
        except ToolError as e: ok(f"refused: {what} ({str(e).splitlines()[0][:80]})", True)
        else: ok("refused: " + what, False)

    ok("older protocol: " + s.hello["protocolVersion"], len(s.ask("tools/list")["tools"]) >= 27)
    home = os.path.join(root, "GdeCheck")
    if os.path.isfile(os.path.join(home, "gde.json")): shutil.rmtree(home)
    q("project_create", folder="GdeCheck", id="GdeCheck", title="Check", author="nobody", description="made by check.py")
    q("sprite_create", name="blob", width=24, height=24, ramps={"c": ["#201030", "#603050", "#A06060", "#E0B080"]}, tags=[dict(name="idle", frames=2, ms=200), dict(name="death", frames=1)])
    q("sprite_draw", name="blob", cels=[dict(tag="idle", ops=[dict(op="ball", cx=12, cy=14, rx=8, ry=8, ramp="c"), dict(op="outline")]), dict(frame=1, ops=[dict(op="ball", cx=12, cy=16, rx=9, ry=6, ramp="c"), dict(op="outline")]), dict(frame=2, ops=[dict(op="ball", cx=12, cy=20, rx=9, ry=2, ramp="c")])])

    # out and in again
    q("sprite_export", name="blob", **{"as": "png"}); q("sprite_export", name="blob", **{"as": "aseprite"}); q("sprite_export", name="blob", **{"as": "gif"})
    out = os.path.join(home, "Export")
    sheet = Image.open(os.path.join(out, "blob.png")).convert("RGBA")
    ok(f"PNG sheet {sheet.size}", sheet.size == (72, 24))
    ok("GIF has its 2 frames", Image.open(os.path.join(out, "blob_idle.gif")).n_frames == 2)
    q("sprite_import", name="again", path=os.path.join(out, "blob.aseprite")); q("sprite_export", name="again", **{"as": "png"})
    ok("aseprite out and in: the same pixels", Image.open(os.path.join(out, "again.png")).convert("RGBA").tobytes() == sheet.tobytes())
    q("sprite_import", name="frompng", path=os.path.join(out, "blob.png"), frameWidth=24, frameHeight=24, tags=[{"name": "idle", "from": 0, "to": 1, "ms": 200}]); q("sprite_export", name="frompng", **{"as": "png"})
    ok("PNG in and out: the same pixels", Image.open(os.path.join(out, "frompng.png")).convert("RGBA").tobytes() == sheet.tobytes())

    ok("game_map: the picture and who is there", "Soldier" in q("game_map", area="2C"))

    # what must not be
    refused("a name with a path", "sprite_create", name="../x", width=8, height=8)
    refused("a project outside the root", "project_create", folder="../../x", id="X", title="", author="", description="")
    refused("an editor project outside the root", "editor_export", creature="Blob", editorProject="../..", like="08")
    refused("a ramp that is not there", "sprite_draw", name="blob", cels=[dict(frame=0, ops=[dict(op="ball", cx=1, cy=1, rx=3, ramp="zz")])])
    refused("a file that is no picture", "sprite_import", name="z", path=os.path.abspath(__file__))
    refused("a creature with a wrong key", "creature_set", id="Q", data=dict(helth=3))
    refused("a tool that is not there", "nope")
    refused("an argument too many", "sprite_info", name="blob", b=1)

    # a creature, a shot, a place; then back
    q("effect_set", id="puff", data=dict(sprite="again", tag="idle", speed=2, life=40, damage=1, hits="link"))
    q("creature_set", id="Blob", data=dict(name="Blob", kind="enemy", sprite="blob", health=4, damage=2, phases=[dict(below=1, roam="chase", speed=0.5, moves=[dict(name="spit", steps=[dict(anim="idle", frames=30, shoot=dict(effect="puff"))])])]))
    q("place", creature="Blob", area="2C", x=5, y=5)
    ok("validate finds nothing wrong", "No errors" in q("validate"))
    ok("deleting a sprite in use says who used it", "creature Blob" in q("sprite_delete", name="blob"))
    q("project_undo")
    before = q("part_get", type="creature", id="Blob")
    q("creature_set", id="Blob", data=dict(health=9)); q("project_undo")
    ok("undo brings the creature back", q("part_get", type="creature", id="Blob") == before)
    if len(args) > 2:
        said = q("editor_export", creature="Blob", editorProject=args[2], like="08")
        ok("editor_export, read back by the editor's code: the same", "the same pictures and animations" in said)
        print("      " + said.splitlines()[0][:200])
    ok("game_list: what a creature does to Link, in hearts", "41 " in (said := q("game_list", what="sprites", find="soldier")) and "hurts Link: half a heart" in said)
    # own code: its example compiles, a mistake is told by file and line
    said = q("code_get"); q("code_set", file="Rules.cs", text=said[said.index("using Triforge.Api;"):]); ok("own code", "Code/Rules.cs (" in q("code_get"))
    refused("own code outside its folder", "code_set", file="../x.cs", text="x"); refused("a piece that is not in it", "code_set", file="Rules.cs", replace="zzz")
    if "--build" in sys.argv:
        q("code_set", file="Rules.cs", replace="Rupees++", **{"with": "Rupeez++"})
        try: q("mod_build"); said = ""
        except ToolError as e: said = str(e)
        ok("a mistake in own code: its file and line", "Rules.cs(10," in said); q("project_undo")
        ok("mod_build: leads to the one file", '"package": true' in q("mod_build"))
        said = q("mod_build", package=True); ok("mod_build with package: the .tfmod, and where it goes", os.path.isfile(next(l for l in said.split("\n") if l.endswith(".tfmod")).split("file: ")[1]) and "My mods" in said)

    # a little world: a sheet of tiles, two maps side by side, a tree that stands, somebody who lives there, a door
    sheet = Image.new("RGBA", (128, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(sheet)
    def tile(n, colour, spots):
        x, y = n % 8 * 16, n // 8 * 16
        d.rectangle((x, y, x + 15, y + 15), fill=colour)
        for i in range(5): d.point((x + (i * 7 + n * 3) % 16, y + (i * 5 + n) % 16), fill=spots)
    tile(0, "#6FA84F", "#8CC063"); tile(1, "#C8A870", "#B08F58"); tile(2, "#A89880", "#8C7C68"); tile(3, "#5A3A28", "#78503A")
    d.rectangle((22, 50, 25, 63), fill="#6A4630", outline="#3A2418"); d.ellipse((1, 17, 46, 54), fill="#3F7A3C", outline="#1E3E24"); d.ellipse((8, 20, 30, 38), fill="#5C9A4A")
    sheet.save(os.path.join(home, "tiles.png"))
    who = Image.new("RGBA", (16 * 4, 24), (0, 0, 0, 0)); d = ImageDraw.Draw(who)
    for i, face in enumerate((8, None, 4, 11)):   # down, up, left, right
        x = i * 16
        d.rectangle((x + 3, 11, x + 12, 22), fill="#3C6CB0", outline="#1C2C50"); d.ellipse((x + 2, 1, x + 13, 13), fill="#E8B888" if face else "#8A5A30", outline="#4A2C18")
        if face: d.point((x + face - 1, 7), fill="#201010"); d.point((x + face + 1, 7), fill="#201010")
    who.save(os.path.join(home, "who.png"))
    q("world_create", name="Meadow", kind="empty", width=32, height=32)
    there = q("place", creature="Blob", map="Field", x=16, y=10)
    ok("a mod's creature on a map of one's own world", 'world_play with "mod": true' in there and "map Field of a world" in q("project_status"))
    refused("a place on a map and in an area", "place", creature="Blob", map="Field", area="2C", x=1, y=1)
    if "--play" in sys.argv:
        said = q("world_play", map=1, x=16, y=16, mod=True, shots=[40], do=["30 hp Blob 1"])
        ok("mod and world together in the game", "frame 40: " in said and "not placed" not in said and "rror" not in said)
    q("place", creature="Blob", map="Field", x=16, y=10, remove=True)
    ok("an enemy's health is asked by name", "enemyhealth" in q("event_commands", op="if"))
    q("tileset_set", name="Meadow", png="GdeCheck/tiles.png", types={"ground": ["0-1"], "wall": [2]})
    W, H = 32, 32
    lower = [[0] * W for _ in range(H)]; upper = [[-1] * W for _ in range(H)]; cells = []
    for x in range(W): lower[16][x] = lower[17][x] = 1
    for y in range(8, 11):
        for x in range(20, 25): lower[y][x] = 2
    lower[10][22] = 3
    for r in range(3):
        for c in range(3):
            upper[11 + r][10 + c] = 8 + r * 8 + c
            cells.append({"at": [10 + c, 11 + r], "depth": 3 - r, "name": "tree", "solid": "1111" if (r, c) == (2, 1) else "0000"})
    json.dump({"lower": lower, "upper": upper, "cells": cells}, open(os.path.join(home, "west.json"), "w"))
    json.dump({"lower": lower, "upper": [[-1] * W] * H, "cells": []}, open(os.path.join(home, "east.json"), "w"))
    first = json.loads(q("data_get", part="world", path="Maps/0/Id"))
    q("map_set", map=first, name="West", tileset="Meadow"); q("map_tiles", map="West", file="GdeCheck/west.json")
    said = q("map_set", name="East", width=32, height=32, tileset="Meadow", beside=dict(map="West", side="right")); q("map_tiles", map="East", file="GdeCheck/east.json")
    ok("a map put beside another one, as the editor does", "west: map" in said and "open" in said)
    q("tileset_set", name="Second", png="GdeCheck/tiles.png", types={"wall": ["0-1"]}); q("map_set", map="East", moreTilesets=["Second"])
    q("tiles_paint", map="East", ops=[dict(put=[[1, 1, "Second/2,0"]]), dict(at=[3, 1], sheet=[0, 0, 2, 1], tileset="Second")])
    ok("a second tileset on one map, painted and read", q("tiles_get", map="East", rect=[1, 1, 1, 1], layer="lower").strip().endswith("/2,0") and "/1,0" in q("tiles_get", map="East", rect=[3, 1, 2, 1], layer="lower"))
    refused("a tile of a tileset the map has not", "tiles_paint", map="West", ops=[dict(put=[[1, 1, "Second/2,0"]])])
    q("tiles_paint", map="East", ops=[dict(fill=[1, 1, 4, 1], tile="0,0")]); q("map_set", map="East", moreTilesets=[])
    q("sprite_import", name="who", path=os.path.join(home, "who.png"), frameWidth=16, frameHeight=24, tags=[{"name": f"walk_{w}", "from": i, "to": i, "ms": 200} for i, w in enumerate(("down", "up", "left", "right"))])
    look = int(q("look_set", sprite="who", like="29", foot=[8, 22], damage="half a heart").split("own look ")[1].split()[0].strip(".:,;"))
    door = lambda sound: [dict(map="West", x=22, y=10, name="Door", pages=[dict(Trigger="Touch", Commands=[["sound", sound], ["transfer", 3, 1, 22, 13, 2, 1]])])]
    refused("a sound that is none", "event_set", events=door(21)); refused("a sound by a wrong name", "event_set", events=door("Dooropn"))
    q("event_set", events=door("DoorOpen") + [dict(map="West", x=14, y=14, name="Neighbour", pages=[dict(Sprite=0x29, EnemyVariant=look, Move="Route", Route=["Face left"], Commands=[["text", "Good morning!"]])])])
    ok("a sound by its name", [533] in [c["N"] for e in json.loads(q("data_get", part="events", path="Events")) for c in e["Pages"][0]["Commands"]])
    refused("an item that is none", "start_set", **{"with": dict(items=dict(Lampp=1))})
    q("start_set", map="West", x=16, y=16, **{"with": dict(hearts=6, items=dict(lamp=1), equipment=dict(Sword=1, Shield=1))})
    ok("what Link starts with", json.loads(q("data_get", part="database", path="start")) == dict(hearts=6, items=dict(Lamp=1), equipment=dict(Sword=1, Shield=1), progress=1))
    # names for numbers, and what would do nothing is refused
    data = lambda path, value, part="database": dict(part=part, changes=[dict(path=path, value=value)])
    at = lambda *c, **p: dict(events=[dict(id=ids["Neighbour"], pages=[dict(Sprite=0x29, EnemyVariant=look, Commands=list(c), **p)])])
    ids = {e["Name"]: e["Id"] for e in json.loads(q("data_get", part="events", path="Events"))}
    for what, path, value in (("a path that is none", "Shops/0/Price", 5), ("a plan with no phases", "attackPatterns/p", dict(Name="P", Phases=[])), ("a trait that is none", f"variants/{look}/traits", ["flyng"]), ("a HUD part that is none", "hud/Nonsense", {}),
                              ("a file that is not there", "music/2", dict(file="GdeCheck/none.ogg"))): refused(what, "data_set", **data(path, value))
    q("data_set", **data("shops/-", dict(room=0x10f, wares=["Bombs", 0, -1], prices=[5, 0, 0]))); q("data_set", **data("Shops/0/prices/0", 30))
    ok("a list begun with -, a ware by its name", [(x["wares"][0], x["prices"][0]) for x in json.loads(q("data_get", part="database", path="shops"))] == [(12, 30)])
    hurt = lambda: json.loads(q("data_get", part="database", path=f"variants/{look}/damage"))
    first = hurt(); q("data_set", **data(f"variants/{look}/damage", "2 hearts")); ok("damage in words", (first, hurt()) == (1, 5))
    for what, c in (("a route that is none", ["route", "Link", "right 3 down"]), ("a picture that is not there", ["picture", 1, 0, 0, 0, "none.png"]), ("a map that is none", ["transfer", "map:Nowhere", 1, 1]), ("an item that is none", ["item", "Lampp"])): refused(what, "event_set", **at(c))
    ok("a number that leads elsewhere is told", "room:104" in q("event_set", **at(["transfer", 2, 104, 3, 4])))
    q("event_set", **at(["route", "Link", "right right down wait 30"], ["transfer", "map:East", 3, 4, "up", "fade"], ["transfer", "room:104", 3, 4], ["item", "Lamp"]))
    made = [e for e in json.loads(q("data_get", part="events", path="Events")) if e["Id"] == ids["Neighbour"]][0]["Pages"][0]["Commands"]
    ok("a route in one line, places and an item by name", made[0]["T"].split("\n") == ["Right", "Right", "Down", "Wait 30"] and [c["N"] for c in made[1:]] == [[3, 2, 3, 4, 1, 1], [2, 0x104, 3, 4, 0, 0], [18]])
    ok("event_commands: names", "18 Lamp" in q("event_commands", op="item") and "533" in q("game_list", what="sounds", find="DoorOpen"))
    q("world_save"); said = q("world_check"); ok("world_check: " + said.splitlines()[0][:120], said == "Nothing wrong found.")

    # the generators: every example of the guide, shown and not made; then a few made, one step back each
    q("world_create", name="Built", folder="GdeCheck/Built", kind="empty", width=64, height=64); q("map_set", map=json.loads(q("data_get", part="world", path="Maps/0/Id")), name="Field")
    for line in [l for l in q("generate").splitlines() if l.startswith("generate {")]:
        a = json.loads(line[9:])
        try: said = q("generate", preview=True, **a)
        except ToolError as e: said = str(e)
        ok(f"  {a['kind']} {a.get('brush', '')}", said.startswith("PREVIEW"))
    whole = lambda: [q("data_get", part=p, path=w) for p, w in (("world", "Maps"), ("events", "Events"))] + [q("tiles_get", map="Field")]
    for what, want, a in (("terrain", "One step", dict(options={"Seed": 3, "Hill frequency": 0, "Lake size": 10})), ("village", "front doors at", dict(at=[32, 32], options={"Buildings": 3, "Interiors": True, "Clear obstructions": True})),
                          ("dungeon", "its entrance", dict(options={"Dungeon name": "Vault", "Rooms per floor": 4, "Keys and doors": "Balanced locks"}))):
        was = whole(); said = q("generate", kind=what, map="Field", **a); now = whole(); q("world_undo"); back = whole(); q("world_undo", redo=True)
        ok(f"generate {what}: {said.splitlines()[0][:80]}", want in said and was != now and was == back)
    refused("an option that is none", "generate", kind="terrain", map="Field", options=dict(Seeed=1)); refused("a brush that is none", "generate", kind="brush", map="Field", brush="Snow plough", way=[[1, 1], [5, 1]])

    # files of one's own
    with wave.open(os.path.join(home, "tune.wav"), "wb") as w: w.setparams((1, 2, 22050, 0, "NONE", "")); w.writeframes(b"".join(struct.pack("<h", int(9000 * math.sin(i * .09))) for i in range(44100)))
    open(os.path.join(home, "broken.ogg"), "wb").write(b"OggSno" * 50); Image.new("RGB", (256, 224), "#284078").save(os.path.join(home, "title.png"))
    ok("an option by the name it had before", q("generate", preview=True, kind="brush", map="Field", brush="Dirt path", way=[[4, 30], [20, 30]], options={"Stroke width": 3}).startswith("PREVIEW"))
    ok("own music", "2.0 seconds" in q("file_add", kind="music", file="GdeCheck/tune.wav", **{"for": "Light world"}))
    refused("a broken sound", "file_add", kind="music", file="GdeCheck/broken.ogg", **{"for": "Cave"}); refused("a picture as music", "file_add", kind="music", file="GdeCheck/title.png", **{"for": "Cave"})
    ok("own title picture", "256 x 224" in q("file_add", kind="title", file="GdeCheck/title.png"))
    q("world_save"); q("world_open", folder="GdeCheck/Built"); ok("they are there when it is opened again", "Light world: " in q("file_add", kind="music") and "a picture" in q("file_add", kind="title"))
    q("file_add", kind="music", remove=True, **{"for": "Light world"}); ok("the game's own music again", "Own files" not in q("file_add", kind="music"))

    # by hand: a tile of the map, a key that closes the window it is pressed in, a generator's end waited for
    q("editor_do", actions=[{"key": "F8"}]); ok("Escape closes a window", "window 2" in q("editor_read", find="zz") and "window 2" not in q("editor_do", actions=[{"key": "Escape"}]))
    q("map_set", name="Hand", width=40, height=32); ok("a click on a tile", "the editor says" in q("editor_do", actions=[{"key": "F5"}, {"click": {"tile": [39, 31]}}])); refused("a tile outside", "editor_do", actions=[{"click": {"tile": [40, 3]}}])
    q("editor_do", actions=[{"click": "Generate"}, {"click": "Dungeon"}]); q("editor_do", actions=[{"click": "Create dungeon"}]); ok("Create dungeon is waited for", "New dungeon" in q("world_status"))
    q("world_save"); q("world_open", folder="GdeCheck/World")

with Server(exe, "--config", config, modern=True) as s:
    ok("newer protocol: server/discover and a call", bool(s.ask("server/discover")) and "content" in s.ask("tools/call", {"name": "guide", "arguments": {}}))
print("all well" if not bad else f"{bad} WRONG")
sys.exit(bool(bad))
