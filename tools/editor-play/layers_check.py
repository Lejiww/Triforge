"""Compares what the game drew with what the GD Editor drew, 16 x 16 cell by cell (layers-play.sh's runs).

Usage: python layers_check.py TESTFOLDER FRAME
For each run in TESTFOLDER/play/<n>/: the game's picture at FRAME (shots/shot_FRAME.png, 3 times the SNES's 256 x 224),
the camera then (testhere.log's "camera at frame" line: BG2's scroll), the editor's lower and upper layers of the map
(layers_<map>_lower.png / _upper.png) laid one over the other. Every cell of the map wholly on the screen, out of the
HUD and away from Link, must match (the screen's line 0 is the map's line scroll + 1, as on the SNES) (each colour channel within 12, 97 % of its pixels). Prints each run's result and
the failing cells (a picture of each failure beside the run: fail_<x>_<y>.png, the game's left, the editor's right).
"""
import os, re, sys
from PIL import Image

test, frame0 = sys.argv[1], int(sys.argv[2])
play = os.path.join(test, "play")
pictures = {}


def editor_map(name):
    if name not in pictures:
        n = name.replace(" ", "_")
        low = Image.open(os.path.join(test, f"layers_{n}_lower.png")).convert("RGBA")
        up_path = os.path.join(test, f"layers_{n}_upper.png")
        if os.path.exists(up_path):
            low.alpha_composite(Image.open(up_path).convert("RGBA"))
        pictures[name] = low.convert("RGB")
    return pictures[name]


# sprites the game itself does not show put alone on an open field (their code read: nothing drawn till their moment),
# with why - out (in a slot) is what is checked; and the ones the game takes away at once alone
UNSEEN = {
    0x28: "the storyteller: outside its rooms none of its kinds (Prep_Storyteller)",
    0x29: "the adult of the houses: outside them none of its three (Prep_Adults)",
    0x38: "the eye statue: drawn by the room's tiles",
    0x4C: "Geldman: under the sand till Link comes near",
    0x91: "the Stalfos knight: waits, undrawn, till Link comes near",
    0x9C: "Zoro: in its hole till Link comes near",
    0x9D: "Babasu: in its wall till Link comes near (Zoro's code)",
    0xAB: "the crystal maiden: drawn only in her scene (Sprite_AB_CrystalMaiden, ai state 3)",
    0xB6: "Kiki: lying in wait till Link comes near",
    0xB8: "the dialogue tester: nothing (the game's debug sprite)",
    0xC6: "the four way shooter: drawn by the room's tiles",
}
GONE = {
    0x10: "the octoballoon's baby: gone at once without its octoballoon",
    0x8D: "Arrghi: gone without Arrghus",
    0xEC: "the thrown item: a thrown pot or bush, it breaks as it touches the ground (z 0)",
    0xA4: "the falling ice: gone without Kholdstare (Sprite_A4_FallingIce)",
}
WIDE = {0x7E: 72, 0x7F: 72, 0x31: 48}   # (and the fortune teller: drawn well above its place, behind its table)   # (fire bars: their fireballs turn 64 pixels around their middle)
hidden_now = set()   # (the slots of the last sprites read whose sprite_E is set: hidden - an item outdoors, in its tree)


def sprites(log, frame):
    global hidden_now
    best = None
    for line in open(log, encoding="utf-8", errors="replace"):
        m = re.search(r"sprites at frame (\d+): (.*)", line)
        if m and int(m.group(1)) <= frame:
            best = [(int(k), int(t, 16), int(x, 16), int(y, 16)) for k, t, x, y in re.findall(r"(\d+):([0-9A-F]{2})/\S*?@([0-9A-F]+),([0-9A-F]+)", m.group(2))]
            hidden_now = {int(k) for k, e in re.findall(r"(\d+):[0-9A-F]{2}/\S*?e(\d+)z", m.group(2)) if e != "0"}
    return best or []


def camera(log, frame, first=False):
    best = None
    for line in open(log, encoding="utf-8", errors="replace"):
        m = re.search(r"camera at frame (\d+): Link (-?\d+),(-?\d+) bg2 (\d+),(\d+)", line)
        if m and (first or int(m.group(1)) <= frame):
            best = tuple(int(g) for g in m.groups())
            if first: return best
    return best


runs = sorted((d for d in os.listdir(play) if d.isdigit()), key=int)
total_cells = total_bad = failed_runs = 0
for d in runs:
    rd = os.path.join(play, d)
    if not os.path.exists(os.path.join(rd, "case.txt")):
        continue   # (a run stopped before it began)
    case = open(os.path.join(rd, "case.txt"), encoding="utf-8").read().strip().split("|")
    name, at = case[1], case[2]
    frame = int(case[5]) if len(case) > 5 and case[5] else frame0
    flags = case[4].split(";") if len(case) > 4 and case[4] else []
    flag = {f.split("=")[0]: f.split("=", 1)[1] if "=" in f else "" for f in flags if not re.match(r"linky[<>]=", f)}
    linky = [f for f in flags if re.match(r"linky[<>]=", f)]
    shot = os.path.join(rd, "shots", f"shot_{frame}.png")
    log = os.path.join(rd, "testhere.log")
    if not os.path.exists(shot) or not os.path.exists(log):
        print(f"run {d} {name} {at}: NO PICTURE (the game did not get there)"); failed_runs += 1; continue
    # the game's own log: a frame that stopped (an exception every frame: the picture frozen) fails the screen; a sprite
    # whose code failed where it was put was taken away (named)
    errs = open(os.path.join(rd, "errors.txt"), encoding="utf-8", errors="replace").read() if os.path.exists(os.path.join(rd, "errors.txt")) else ""
    crashed = "RunFrame CRASH" in errs
    taken = {int(m, 16) for m in re.findall(r"sprite ([0-9A-F]{2}) \(slot \d+\) taken away", errs)}
    # the sprites whose pictures the game itself draws nothing of where it lives, at first (mods.log: "frame 0: the game
    # drew nothing"): not drawn at first is right
    ml = os.path.join(rd, "profile", "Mods", "mods.log")
    nothing = set(re.findall(r"\[pictures\] (\w+) frame 0: the game drew nothing", open(ml, encoding="utf-8", errors="replace").read())) if os.path.exists(ml) else set()
    cam = camera(log, frame)
    if cam is None:
        print(f"run {d} {name} {at}: NO CAMERA in testhere.log"); failed_runs += 1; continue
    _, lx, ly, cx, cy = cam
    standing = not (len(case) > 3 and case[3])
    notes0 = []
    cy += 1   # (the SNES shows the layers from their line 1: the screen's first line is the scroll's + 1)
    # the map's place in the game's world (BG2's scroll is the world's): a game area's, a room's; a project's map: 0
    kind, num = at.split(":")[0], int(at.split(":")[1], 16)
    ox, oy = ((num & 7) * 512, ((num & 0x3f) >> 3) * 512) if kind == "a" else ((num & 0xf) * 512, ((num >> 4) & 0xf) * 512) if kind == "r" else (0, 0)
    cx -= ox; cy -= oy; lx -= ox; ly -= oy
    if standing and not (0 <= lx < 4096 and 0 <= ly < 4096 and abs(lx - cx - 120) < 160 and abs(ly - cy - 112) < 160):
        # (Link put in deep water or a pit the test drew: the game sinks him and takes him back to his start - his place
        # no more the screen's; his picture where he was put, masked wider)
        lx, ly = int(at.split(":")[2]) * 16, int(at.split(":")[3]) * 16 + 24
        notes0.append("Link put in deep water or a pit (the game takes him back)")
    if kind == "r":   # (in a room the game keeps Link's place in the room's 512 x 512 on its own)
        pass
    sprite_boxes = [(x - ox - cx, y - oy - cy) for _, _, x, y in sprites(log, frame)]
    img = Image.open(shot)
    img = Image.merge("RGB", img.split()[:3]) if img.mode == "RGBA" else img.convert("RGB")
    sc = img.width // 256
    game = img.resize((256, img.height // sc), Image.NEAREST)
    # the pictures a few frames later (Link standing: the same camera): an animated tile matches at any of its steps
    later = []
    if not (len(case) > 3 and case[3]):
        for k in (8, 16, 24, 40):
            p2 = os.path.join(rd, "shots", f"shot_{frame + k}.png")
            if os.path.exists(p2):
                i2 = Image.open(p2); i2 = Image.merge("RGB", i2.split()[:3]) if i2.mode == "RGBA" else i2.convert("RGB")
                later.append(i2.resize((256, i2.height // sc), Image.NEAREST).load())
    later_moving = []   # (Link walking: the camera moves, the later pictures are not used)
    ed = editor_map(name)
    gp, ep = game.load(), ed.load()
    bad, cells = [], 0
    # (an events map: only its sprites checked - their shots, words and moves leave its ground no measure; a fog: the
    # look's overlay over all)
    for ty in ([] if "nocells" in flag else range(cy // 16, (cy + 224) // 16 + 1)):
        for tx in range(cx // 16, (cx + 256) // 16 + 1):
            sx, sy = tx * 16 - cx, ty * 16 - cy
            if sx < 0 or sy < 48 or sx < 80 and sy < 64 or sx + 16 > 256 or sy + 16 > 224:   # (wholly on the screen, out of the HUD: its magic meter reaches line 60)
                continue
            if tx * 16 + 16 > ed.width or ty * 16 + 16 > ed.height:
                continue
            lsx, lsy = lx - cx, ly - cy   # Link's box on the screen (his body: 16 x 24 from 8 above)
            if "nolink" not in flag and sx < lsx + 24 and sx + 16 > lsx - 8 and sy < lsy + 32 and sy + 16 > lsy - 16:
                continue
            if any(sx < bx + 24 and sx + 16 > bx - 8 and sy < by + 32 and sy + 16 > by - 16 for bx, by in sprite_boxes):
                continue   # (a sprite in front)
            cells += 1
            same = 0
            for pic in [gp] + later:
                s1 = 0
                for y in range(16):
                    for x in range(16):
                        a, b = pic[sx + x, sy + y], ep[tx * 16 + x, ty * 16 + y]
                        if "openbackdrop" in flag and b == (0, 0, 0):
                            s1 += 1; continue   # (the backdrop: the look's overlay shows there in the game)
                        if abs(a[0] - b[0]) <= 12 and abs(a[1] - b[1]) <= 12 and abs(a[2] - b[2]) <= 12:
                            s1 += 1
                same = max(same, s1)
                if same >= 0.97 * 256: break
            if same < 0.97 * 256:
                bad.append((tx, ty, same))
                pair = Image.new("RGB", (36, 16))
                pair.paste(game.crop((sx, sy, sx + 16, sy + 16)), (0, 0))
                pair.paste(ed.crop((tx * 16, ty * 16, tx * 16 + 16, ty * 16 + 16)), (20, 0))
                pair.resize((36 * 6, 16 * 6), Image.NEAREST).save(os.path.join(rd, f"fail_{tx}_{ty}.png"))
    notes = notes0
    # where Link is (walks: stopped by a wall, under a band, through it)
    ty = (ly + 8) // 16
    for f in linky:
        n = int(f[7:])
        good = ty >= n if f[5] == ">" else ty <= n
        notes.append(f"Link on row {ty} ({f}: {'OK' if good else 'FAIL'})")
        if not good:
            bad.append((-1, ty, 0))
    # the sprites put as events: each out (its slot) and seen (its place differs from the map's ground)
    if "sprites" in flag:
        out = sprites(log, frame)
        names = flag.get("names", "").split(",")
        for i, w in enumerate(re.findall(r"([0-9A-F]{2})@\d+,\d+", flag["sprites"])):
            t = int(w, 16)
            nm = names[i] if i < len(names) else f"{t:02X}"
            slots = [o for o in out if o[1] == t]
            seen = False; onscreen = False
            # seen in any of the five pictures, each at the sprite's place then (one appears a few frames after its
            # map: the game sets it up, then draws it)
            for dk, pic in [(0, gp)] + list(zip((8, 16, 24, 40), later)) + ([] if later else [(k2, p2) for k2, p2 in later_moving]):
                for k, _, x, y in [o for o in sprites(log, frame + dk) if o[1] == t]:
                    x -= ox; y -= oy
                    sx, sy = x - cx, y - cy
                    if -16 < sx < 256 and -16 < sy < 224:
                        onscreen = True
                        diff = 0; n = 0
                        r = WIDE.get(t, 0)
                        for yy in range(max(0, sy - 8 - r), min(224, sy + 16 + r)):
                            for xx in range(max(0, sx - r), min(256, sx + 16 + r)):
                                a = pic[xx, yy]; mx, my = cx + xx, cy + yy
                                if 0 <= mx < ed.width and 0 <= my < ed.height:
                                    b = ep[mx, my]; n += 1
                                    if abs(a[0] - b[0]) > 24 or abs(a[1] - b[1]) > 24 or abs(a[2] - b[2]) > 24:
                                        diff += 1
                        seen |= n > 0 and diff >= 12
            # an item outdoors (hearts, rupees, bombs, arrows, magic, fairies: D8-E3): the game hides it in a tree till a
            # dash (Prep_Absorbable) - out and hidden is right
            tree = 0xD8 <= t <= 0xE3 and kind != "r"
            hid = any(k in hidden_now for k, _, _, _ in slots)
            if tree:
                notes.append(f"{nm} ({t:02X}): {'out' if slots else 'NOT OUT'}{', hidden in its tree' if hid else ', NOT HIDDEN' if slots else ''}")
                if not slots or not hid:
                    bad.append((-2, t, 0))
                continue
            if t in taken:
                notes.append(f"{nm} ({t:02X}): TAKEN AWAY BY THE GAME (its code fails there)"); bad.append((-2, t, 0)); continue
            if t in GONE and not slots:
                notes.append(f"{nm} ({t:02X}): gone, as in the game ({GONE[t]})"); continue
            if nm.replace(" ", "").lower() in {n.lower() for n in nothing} and slots and not seen:
                notes.append(f"{nm} ({t:02X}): out, not drawn, as where it lives (the game draws nothing of it at first)"); continue
            if t in UNSEEN and slots and not seen:
                notes.append(f"{nm} ({t:02X}): out, not drawn, as in the game ({UNSEEN[t]})"); continue
            notes.append(f"{nm} ({t:02X}): {'out' if slots else 'NOT OUT'}{', seen' if seen else (', NOT SEEN' if onscreen else ', gone off the screen' if slots else '')}")
            if not slots or onscreen and not seen:
                bad.append((-2, t, 0))
    if crashed:
        notes.append("THE GAME STOPPED (an error every frame: " + (re.search(r"CRASH #\d+: ([^|]*)", errs).group(1).strip() if re.search(r"CRASH #\d+: ([^|]*)", errs) else "?") + ")")
        bad.append((-3, 0, 0))
    total_cells += cells; total_bad += len(bad)
    if bad:
        failed_runs += 1
    print(f"run {d} {name} {at}: camera {cx},{cy}: {cells} cells, {len([b for b in bad if b[0] >= 0])} different"
          + (": " + " ".join(f"{x},{y}({s})" for x, y, s in bad[:40] if x >= 0) if any(b[0] >= 0 for b in bad) else "")
          + ("; " + "; ".join(notes) if notes else "") + (" -> FAIL" if bad else ""))
print(f"TOTAL: {len(runs)} screens, {total_cells} cells compared, {total_bad} different, {failed_runs} screens failing")
