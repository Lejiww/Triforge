using Triforge.Api;
using A = Triforge.Api;

namespace Probe;

/// <summary>Test helper (scratch only): PROBE env var picks a scenario; logs where Link is.</summary>
public sealed class ProbeMod : Mod
{
    public override string Id => "Probe";
    public override string Name => "Probe";
    public override Version Version => new(0, 0, 1);
    public override string Author => "test";
    public override string Description => "test";

    private int _frame;

    private static ProbeBlob s_probeBlob;
    private static bool s_api13Done;

    // A mod's sprite for PSPAWNFAR: a little blob that walks right and left.
    private sealed class ProbeBlob : ModSpriteType
    {
        public override string Id => "Blob";
        public override void Update(Sprite sprite) => sprite.VelocityX = (sprite.Timer2 = (sprite.Timer2 + 1) & 63) < 32 ? 8 : -8;
    }

    private int _pendingRoom = -1;

    // the parts the player can move, as the screen that moves them has them (internal to the engine)
    private static void LogHudPieces(ModContext ctx, int frame)
    {
        const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        var pieces = typeof(Triforge.Presentation.Ui.UiPainter).Assembly.GetType("Triforge.Presentation.Ui.HudPlaces").GetMethod("Pieces", any);
        foreach (System.Runtime.CompilerServices.ITuple one in (System.Collections.IEnumerable)pieces.Invoke(null, null))
        {
            var type = one[0].GetType();
            ctx.Log($"hud: {frame} {type.GetField("Id").GetValue(one[0])} \"{((Func<string>)type.GetField("Name").GetValue(one[0]))()}\" {one[1]}");
        }
    }

    private static void BrokenStep() => throw new InvalidOperationException("the probe failed on purpose (PFAIL)");

    // Its part on the server: none - the tests' aids are this game's own.
    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext ctx)
    {
        string p = Game.Launch.Get("PROBE") ?? "";
        StateChecks.Start(ctx);
        // PSPAWN4=1: a four-place spawn menu (the sanctuary twice), to see the engine's four-line box
        if (Game.Launch.Get("PSPAWN4") == "1")
        {
            Game.Story.SpawnMenuNames = new[] { "Link's house", "Sanctuary", "Mountain cave", "Link's manor" };
            Game.Story.SpawnMenu = new[] { 0, 1, 6, 1 };
        }
        // PFAIL=1: a broken mod, to see the problems on the loading screen (a warning, then Load throws).
        if (Game.Launch.Get("PFAIL") != null)
        {
            ctx.LogWarning("PFAIL is set: this mod will now fail on purpose");
            ctx.Log("about to throw");
            BrokenStep();
        }
        // PPOP=1: an enemy that appears inside the picture instead of coming in at an edge. Each frame, the game's 16
        // sprite slots drawn (the OAM entries' owners); one drawn now and not the frame before whose place is more than
        // 12 pixels inside the visible picture (its wide bands too) is logged "pop: ..." with the frames since the last
        // transition (sub != 0) and its slot's state.
        if (Game.Launch.Get("PPOP") == "1")
        {
            Triforge.ZeldaGame.OamOwners.Track = true;
            int n = 16 + Triforge.ZeldaGame.ExtSpriteSlots.Count;
            // PPROGRESS=N: the story's progress set when play starts (2: Zelda rescued - the world's enemies change)
            if (int.TryParse(Game.Launch.Get("PPROGRESS"), out int progress))
            {
                bool set = false;
                Game.Events.Frame.Ended.Subscribe(_ =>
                {
                    if (set || !Game.World.IsPlaying) return;
                    set = true;
                    Triforge.ZeldaGame.Ram.sram_progress_indicator = (byte)progress;
                });
            }
            var liveBefore = new int[256];
            var lastType = Enumerable.Repeat(-1, 256).ToArray();
            var lastState = new int[256]; var lastX = new int[256]; var lastY = new int[256]; var lastHp = new int[256];
            var lastInside = new bool[256];
            var drawnAt = new int[256];
            var oamPos = new List<(int x, int y)>();
            int sinceTransition = 0, pops = 0, frame = 0, lastStep = -1, lastArea = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                frame++;
                var mem = Game.Memory;
                n = 16 + Triforge.ZeldaGame.ExtSpriteSlots.Count;
                if (mem.main_module_index == 0x0e) { Array.Fill(liveBefore, frame); Array.Fill(drawnAt, frame); return; }   // (a text box, a menu: nothing moves)
                if (!Game.World.IsPlaying && mem.main_module_index is not (7 or 9)) { Array.Clear(liveBefore); return; }   // (a transition is watched too)
                sinceTransition = mem.submodule_index != 0 ? 0 : sinceTransition + 1;
                int stateNow = mem.main_module_index << 8 | mem.submodule_index;
                if (stateNow != lastStep || mem.overworld_area_index != lastArea)
                    ctx.Log($"step: f{frame} mod {mem.main_module_index:x}.{mem.submodule_index:x} area {mem.overworld_area_index:x2} cam {mem.BG2HOFS_copy2:x},{mem.BG2VOFS_copy2:x} link {Game.Link.X:x},{Game.Link.Y:x}");
                lastStep = stateNow; lastArea = mem.overworld_area_index;
                Triforge.ZeldaGame.ViewReach.Refresh();
                int l = Triforge.ZeldaGame.ViewReach.Left, r = Triforge.ZeldaGame.ViewReach.Right;
                int t = Triforge.ZeldaGame.ViewReach.Top, b = Triforge.ZeldaGame.ViewReach.Bottom;
                int live = 0, inView = 0, drawnNow = 0;
                oamPos.Clear();
                var ram = Triforge.ZeldaGame.Ram.g_ram;
                for (int e = 0; e < 128; e++)
                {
                    int oy = ram[0x801 + e * 4];
                    if (oy == 0xf0) continue;
                    oamPos.Add(((ram[0x800 + e * 4] | (ram[0xA20 + e] & 1) << 8), oy));
                }
                foreach (var (entry, high) in Triforge.ZeldaGame.ExtSpriteSlots.Oam)
                {
                    int oy = (int)(entry >> 8 & 0xff);
                    if (oy == 0xf0) continue;
                    oamPos.Add(((int)(entry & 0xff) | (high & 1) << 8, oy));
                }
                for (int k = 0; k < Math.Min(n, 256); k++)
                {
                    int slot = k;
                    int state = Triforge.ZeldaGame.Ram.sprite_state[slot];
                    // only the sprites placed on the map (another sprite's spawn - a soldier's probe, a note - appears by design)
                    bool placed = Game.World.IsIndoors ? Triforge.ZeldaGame.Ram.sprite_N[slot] != 0xff : Triforge.ZeldaGame.Ram.sprite_N_word[slot] != 0xffff;
                    if (state == 0 || !placed)
                    {
                        if (lastType[k] >= 0 && liveBefore[k] == frame - 1 && lastInside[k])
                            ctx.Log($"gone: f{frame} slot {k} type {lastType[k]:x2} was state {lastState[k]:x} at {lastX[k]},{lastY[k]} hp {lastHp[k]} mod {mem.main_module_index:x}.{mem.submodule_index:x}");
                        lastType[k] = -1;
                        continue;
                    }
                    live++;
                    int sx = Triforge.ZeldaGame.Sprite.Sprite_GetX(slot) - mem.BG2HOFS_copy2;
                    int sy = Triforge.ZeldaGame.Sprite.Sprite_GetY(slot) - mem.BG2VOFS_copy2;
                    bool inside = sx > -l + 12 && sx < 256 + r - 28 && sy > -t + 12 && sy < 224 + b - 28;
                    if (inside) inView++;
                    bool drawn = false;
                    foreach (var (ox, oy) in oamPos)
                    {
                        int dx = (ox - sx) & 0x1ff, dy = oy - (sy & 0xff);
                        if ((dx < 24 || dx > 512 - 24) && ((dy & 0xff) < 24 || (dy & 0xff) > 256 - 32)) { drawn = true; break; }
                    }
                    if (!drawn && inside && liveBefore[k] >= frame - 30 && frame - drawnAt[k] == 30)
                        ctx.Log($"unseen: f{frame} slot {k} type {Triforge.ZeldaGame.Ram.sprite_type[slot]:x2} state {state:x} at {sx},{sy} view {-l}..{256 + r},{-t}..{224 + b} mod {mem.main_module_index:x}.{mem.submodule_index:x} pause {Triforge.ZeldaGame.Ram.sprite_pause[slot]} flags2 {Triforge.ZeldaGame.Ram.sprite_flags2[slot]:x2} world {Triforge.ZeldaGame.Sprite.Sprite_GetX(slot):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(slot):x}");
                    if (drawn)
                    {
                        if (drawnAt[k] < frame - 8 && liveBefore[k] >= frame - 8 && inside)
                            ctx.Log($"show: f{frame} slot {k} type {Triforge.ZeldaGame.Ram.sprite_type[slot]:x2} state {state:x} at {sx},{sy} view {-l}..{256 + r},{-t}..{224 + b} not drawn {frame - drawnAt[k]} frames mod {mem.main_module_index:x}.{mem.submodule_index:x} pause {Triforge.ZeldaGame.Ram.sprite_pause[slot]}");
                        drawnAt[k] = frame;
                        drawnNow++;
                    }
                    if (liveBefore[k] < frame - 8 && inside)   // (empty for 8 frames at least: a new sprite there)
                    {
                        pops++;
                        ctx.Log($"pop: f{frame} {(Game.World.IsIndoors ? $"room {RoomNumbers.Now:x}" : $"area {mem.overworld_area_index:x2}")} slot {k} type {Triforge.ZeldaGame.Ram.sprite_type[slot]:x2} state {state:x} at {sx},{sy} view {-l}..{256 + r},{-t}..{224 + b} link {Game.Link.X - mem.BG2HOFS_copy2},{Game.Link.Y - mem.BG2VOFS_copy2} mod {mem.main_module_index:x}.{mem.submodule_index:x} since {sinceTransition} world {Triforge.ZeldaGame.Sprite.Sprite_GetX(slot):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(slot):x} cam {mem.BG2HOFS_copy2:x},{mem.BG2VOFS_copy2:x}");
                    }
                    liveBefore[k] = frame;
                    lastType[k] = Triforge.ZeldaGame.Ram.sprite_type[slot]; lastState[k] = state; lastX[k] = sx; lastY[k] = sy;
                    lastHp[k] = Triforge.ZeldaGame.Ram.sprite_health[slot]; lastInside[k] = inside;
                }
                if (frame % 100 == 0)
                    ctx.Log($"pop: {pops} so far at f{frame}, {live} live, {inView} in view, {drawnNow} drawn, {oamPos.Count} oam, {(Game.World.IsIndoors ? "in" : $"area {mem.overworld_area_index:x2}")}");
            });
        }
        // No enemies while testing (PENEMIES=1 keeps them): every game sprite is removed each frame.
        if (Game.Launch.Get("PENEMIES") != "1")
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                foreach (var sp in Game.Actors.Sprites.ToList())
                    if (sp.ModType == null && !(p == "itemsheet" && Game.Memory.sprite_type[sp.Slot] is >= 0xdc and <= 0xe2 or 0x1b))
                        sp.Remove();
            });
        // PSTARTGAME=1: A pressed now and then from the boot until the first frame of play (the title, the file select),
        // never after: a game file started whatever the boot's timing, no A in the game (a trailer's first shot).
        if (Game.Launch.Get("PSTARTGAME") == "1")
        {
            bool started = false;
            int bootT = 0;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (started || (started = Game.World.IsPlaying))
                    return;
                if (++bootT % 24 < 3) e.Held |= Buttons.A;
            });
        }
        // PPAN=DX:DY:FROM:SPEED: a camera move for a trailer: from frame FROM of play outdoors the game's camera travels
        // (Game.Camera.PanTo, SPEED pixels a frame) to the point DX, DY pixels from where it looks then; Link hidden.
        if (Game.Launch.Get("PPAN") is { Length: > 0 } pan && pan.Split(':') is [var pdx, var pdy, var pfrom, var psp])
        {
            int dx = int.Parse(pdx), dy = int.Parse(pdy), from = int.Parse(pfrom), sp = int.Parse(psp), panT = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors) return;
                Game.Link.IsHidden = true;
                Game.Link.Heal(160);
                if (++panT != from) return;
                var v = Game.World.View;
                Game.Camera.PanTo(v.X + v.Width / 2 + dx, v.Y + v.Height / 2 + dy, sp);
                ctx.Log($"pan: from {v.X},{v.Y} by {dx},{dy}");
            });
        }
        ProbeMapTiles.SpawnBy(ctx);
        if (p == "maptiles")
            ProbeMapTiles.Start(ctx);
        if (p == "pictures")
            ProbePictures.Start(ctx);
        if (p == "bus")
            ProbeBus.Start(ctx);
        if (p == "echo")
            ProbeKeys.Start_(ctx);
        if (p == "busreverb")
            ProbeReverb.Start(ctx);
        if (p == "rooms")
            for (int r = 0; r < 0x128; r++)
            {
                var d = Game.World.Rooms[(RoomId)r].Definition;
                ctx.Log($"R {r:x3} lay {d.Layout} q {d.StartQuadrant} f {d.Floor1},{d.Floor2} obj {d.Objects[0].Count}/{d.Objects[1].Count}/{d.Objects[2].Count} spr {d.Sprites.Count} doors "
                    + string.Join(" ", d.Doors.SelectMany((l, i) => l.Select(x => $"{i}:{x.Side}.{x.Position}.{x.Type:x2}"))));
            }
        if (p == "room1" && Game.Launch.Get("PROOM") is string pr)
        {
            var d = Game.World.Rooms[(RoomId)Convert.ToInt32(pr, 16)].Definition;
            ctx.Log("hdr " + BitConverter.ToString(d.Header));
            for (int l = 0; l < 3; l++)
                foreach (var o in d.Objects[l])
                    ctx.Log($"L{l} {o.B0:x2} {o.B1:x2} {o.B2:x2} x{o.X} y{o.Y}");
        }
        if (p.StartsWith("layout:"))
        {
            var d = new RoomDefinition();
            d.Layout = (RoomLayout)(int.Parse(p[7..]));
            d.Floor1 = 1; d.Floor2 = 14;
            var g = Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition;
            Array.Copy(g.Header, d.Header, 14);
            foreach (var s in (Game.Launch.Get("PDOORS") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var f = s.Split('.');
                d.Doors[2].Add(new RoomDoor((Facing)(int.Parse(f[0])), int.Parse(f[1]), (RoomDoorType)(Convert.ToInt32(f[2], 16))));
            }
            Game.World.Rooms[(RoomId)0x2111].Set(d);
            Game.World.Entrances.AddLike(EntranceId.EasternPalace, (RoomId)0x2111, dungeon: DungeonId.None);
            p = "room:2111";
        }
        // PROBE=roomdoors: every game room's doors (layer side position type) and its layout, one line a room.
        if (p == "roomdoors")
        {
            for (int r = 0; r < 0x128; r++)
            {
                var d = Game.World.Rooms[(RoomId)r].Original;
                var doors = d.Doors.SelectMany((l, i) => l.Select(x => $"{i}:{x.Side}.{x.Position}.{x.Type:x2}"));
                ctx.Log($"roomdoors {r:x3} layout {d.Layout} doors {string.Join(" ", doors)}");
            }
        }
        // PARRIVE=X:Y:F (room pixels, facing U/D/L/R) with PROBE=room:RRRR: once in the room, Link put there (a test arrival).
        if (Game.Launch.Get("PARRIVE") is { Length: > 0 } arrive && p.StartsWith("room:"))
        {
            var a = arrive.Split(':');
            int ar = Convert.ToInt32(p[5..], 16), at = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (at < 0 && Game.World.IsPlaying && RoomNumbers.Now == ar) at = 0;
                if (at >= 0 && at++ == 20)
                {
                    Game.Memory.link_x_coord = (ushort)((ar & 15) * 512 + int.Parse(a[0]));
                    Game.Memory.link_y_coord = (ushort)((ar >> 4 & 15) * 512 + int.Parse(a[1]));
                }
            });
        }
        // PALLITEMS=M:FF:TT with PROBE=room:RRRR: once in the room, Link gets every item FF to TT (hex) one after the other with the
        // receipt method M (1: a chest's), the texts closed with A; each one after which the method is not back to 0 is logged.
        if (Game.Launch.Get("PALLITEMS") is { Length: > 0 } allItems && p.StartsWith("room:"))
        {
            var ai = allItems.Split(':');
            int method = int.Parse(ai[0]), it = Convert.ToInt32(ai[1], 16), last = Convert.ToInt32(ai[2], 16), ar = Convert.ToInt32(p[5..], 16), wait = -1, free = 0, bad = 0, clock = 0;
            Game.Events.Input.Read.Subscribe(e => { if (wait >= 0 && Game.Memory.main_module_index == 14 && ++clock % 8 < 3) e.Held |= Buttons.A; });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                var m = Game.Memory;
                bool calm = Game.World.IsPlaying && m.main_module_index == 7 && m.submodule_index == 0 && m.flag_is_link_immobilized == 0 && m.link_player_handler_state == 0;
                if (wait == -2 || RoomNumbers.Now != ar && wait < 0) return;
                free = calm ? free + 1 : 0;
                wait++;
                if (free < 40 && wait < 900) return;
                if (wait > 40)
                {
                    if (m.item_receipt_method != 0 || wait >= 900) { bad++; ctx.Log($"allitems: 0x{it - 1:x2} leaves the method at {m.item_receipt_method} (still {m.flag_is_link_immobilized}, state {m.link_player_handler_state}, module {m.main_module_index:x}.{m.submodule_index:x}, room {RoomNumbers.Now:x}, after {wait} frames)"); m.item_receipt_method = 0; }
                }
                if (it > last || RoomNumbers.Now != ar) { ctx.Log($"allitems: done to 0x{it - 1:x2}, {bad} left on, room {RoomNumbers.Now:x}"); wait = -2; return; }
                wait = 0; free = 0;
                if (it % 8 == 0) ctx.Log($"allitems: at 0x{it:x2}");
                m.item_receipt_method = (byte)method;
                Triforge.ZeldaGame.Player.Link_ReceiveItem((byte)it++, 0x0a0c);
            });
        }
        // PSTAIRS=N with PROBE=room:RRRR: once in the room, Link is put below its N-th staircase going to another floor (all
        // are logged) and walks up into it.
        if (Game.Launch.Get("PSTAIRS") is { Length: > 0 } stairs && p.StartsWith("room:"))
        {
            int sr = Convert.ToInt32(p[5..], 16), sw = -1;
            Game.Events.Input.Read.Subscribe(e => { if (sw is > 42 and < 200) e.Held |= Buttons.Up; });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (sw == -1 && Game.World.IsPlaying && RoomNumbers.Now == sr && Game.Memory.main_module_index == 7 && Game.Memory.submodule_index == 0) sw = 0;
                if (sw < 0 || sw > 1000) return;
                if (sw < 200 && RoomNumbers.Now != sr) { ctx.Log($"stairs: in room {RoomNumbers.Now:x}, lower level {Triforge.ZeldaGame.Ram.link_is_on_lower_level}"); sw = 1001; return; }
                if (sw++ != 40) return;
                var found = new List<(int X, int Y, int Low, int Tile)>();
                for (int q = 0; q < 0x2000; q++)
                    if (Triforge.ZeldaGame.Ram.Get_dung_bg2_attr_table((ushort)q) is var t && t is 0x5e or 0x5f && (q & 63) > 0 && Triforge.ZeldaGame.Ram.Get_dung_bg2_attr_table((ushort)(q - 1)) != t)
                        found.Add(((q & 63) * 8, (q >> 6 & 63) * 8, q >> 12, t));
                ctx.Log("stairs: " + string.Join("  ", found) + " to " + string.Join(" ", Enumerable.Range(0, 5).Select(i => Triforge.ZeldaGame.Ram.Get_dung_hdr_travel_destinations(i).ToString("x2"))));
                if (int.Parse(stairs) is var n && n < found.Count) { Game.Link.X = (sr & 15) * 512 + found[n].X; Game.Link.Y = (sr >> 4 & 15) * 512 + found[n].Y + 12; Triforge.ZeldaGame.Ram.link_is_on_lower_level = (byte)found[n].Low; }
            });
        }
        // PCANNON=1 with PROBE=room:00b9 (PENEMIES=1, PGOD=1): the cannons' balls (0x50) fired in the last 120 frames, those
        // there now, the sprites in all, and each cannon's place on the picture ("cannon:").
        if (Game.Launch.Get("PCANNON") == "1")
        {
            int fired = 0, tick = 0;
            var was = new bool[16];
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || !Game.World.IsIndoors)
                    return;
                int balls = 0, all = 0;
                for (int k = 0; k < 16; k++)
                {
                    bool live = Triforge.ZeldaGame.Ram.sprite_state[k] != 0, ball = live && Triforge.ZeldaGame.Ram.sprite_type[k] == 0x50;
                    if (live) all++;
                    if (ball) balls++;
                    if (ball && !was[k]) fired++;
                    was[k] = ball;
                }
                if (++tick % 120 != 0)
                    return;
                var mem = Game.Memory;
                var at = Enumerable.Range(0, 8).Where(k => mem.Get_overlord_type(k) is 2 or 3)
                    .Select(k => $"{mem.Get_overlord_type(k)}@{(mem.Get_overlord_x_lo(k) | mem.Get_overlord_x_hi(k) << 8) - mem.BG2HOFS_copy2},{(mem.Get_overlord_y_lo(k) | mem.Get_overlord_y_hi(k) << 8) - mem.BG2VOFS_copy2}");
                ctx.Log($"cannon: room {RoomNumbers.Now:x} fired {fired}, there {balls} of {all} sprites, Link {mem.link_x_coord & 0x1ff},{mem.link_y_coord & 0x1ff}, cannons {string.Join(" ", at)}");
                fired = 0;
            });
        }
        // PBALL=1 with PROBE=room:0020 (PENEMIES=1, PGOD=1, PSAVESET="359=2"): Agahnim fought for real: his words passed, Link
        // below him, turned to each ball that comes and the sword swung at it; logged: the swings, the balls sent back, his health.
        if (Game.Launch.Get("PBALL") is { Length: > 0 } && p.StartsWith("room:"))
        {
            int bt = 0, swing = 0, swings = 0, wait = 0, lastHp = -1, free = 0;
            var back = new HashSet<int>();
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (Game.Memory.main_module_index == 14 && bt++ % 24 < 4) e.Held |= Buttons.A;
                if (swing > 0) { swing--; e.Held |= Buttons.B; }
                if (free > 60 && RoomNumbers.Now == 0x30) e.Held |= Buttons.Up;
            });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                var m = Game.Memory;
                // (from the room before, PROBE=room:0030: Zelda's scene over, Link put under the door, which he takes on foot)
                if (Game.World.IsPlaying && RoomNumbers.Now == 0x30 && m.main_module_index == 7 && m.submodule_index == 0)
                {
                    bool scene = m.flag_is_link_immobilized != 0 || Enumerable.Range(0, 16).Any(i => m.sprite_state[i] != 0 && m.sprite_type[i] is 0xc1 or 0x7a);
                    if (scene) free = 0;
                    int was = Game.Link.Y;
                    if (!scene && ++free == 60) { Game.Link.X = 0x78; Game.Link.Y = (0x30 >> 4) * 512 + 48; ctx.Log($"ball: the scene is over, level {Triforge.ZeldaGame.Ram.link_is_on_lower_level}, quadrant {Triforge.ZeldaGame.Ram.link_quadrant_y}, Link was at {was:x}"); }
                }
                if (!Game.World.IsPlaying || RoomNumbers.Now != 0x20 || m.main_module_index != 7 || m.submodule_index != 0) return;
                int a = Enumerable.Range(0, 16).FirstOrDefault(i => m.sprite_state[i] != 0 && m.sprite_type[i] == 0x7a, -1);
                if (a >= 0 && m.sprite_health[a] != lastHp) ctx.Log($"ball: Agahnim's health {lastHp = m.sprite_health[a]}, sword {Triforge.ZeldaGame.Ram.link_sword_type}, floors {m.sprite_floor[a]} / Link {Triforge.ZeldaGame.Ram.link_is_on_lower_level}");
                if (wait > 0) wait--;
                if (Game.Launch.Get("PBALL") == "2" && Game.World.FrameCounter % 60 == 0 && a >= 0)   // (PBALL=2: every second, where they all are)
                    ctx.Log($"ball: f{_frame} Agahnim ai {m.sprite_ai_state[a]} at {Triforge.ZeldaGame.Sprite.Sprite_GetX(a):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(a):x}, Link {Game.Link.X:x},{Game.Link.Y:x} quadrant {Triforge.ZeldaGame.Ram.link_quadrant_y} state {m.link_player_handler_state} imm {m.flag_is_link_immobilized}, balls "
                        + string.Join(" ", Enumerable.Range(0, 16).Where(i => m.sprite_state[i] != 0 && m.sprite_type[i] == 0x7b && m.sprite_ai_state[i] == 0).Select(i => $"{i}:A{m.sprite_A[i]}B{m.sprite_B[i]}@{Triforge.ZeldaGame.Sprite.Sprite_GetX(i):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(i):x}")));
                for (int i = 0; i < 16; i++)
                {
                    if (m.sprite_state[i] != 9 || m.sprite_type[i] != 0x7b || m.sprite_ai_state[i] != 0) { back.Remove(i); continue; }
                    if (m.sprite_A[i] != 0) { if (back.Add(i)) ctx.Log($"ball: sent back, slot {i}"); continue; }
                    if (m.sprite_B[i] != 0 || a < 0) continue;
                    int dx = Triforge.ZeldaGame.Sprite.Sprite_GetX(i) - Game.Link.X, dy = Triforge.ZeldaGame.Sprite.Sprite_GetY(i) - Game.Link.Y - 8;
                    if (Math.Abs(dx) + Math.Abs(dy) > 44 || wait > 0) continue;
                    m.link_direction_facing = (byte)(Math.Abs(dx) > Math.Abs(dy) ? dx < 0 ? 4 : 6 : dy < 0 ? 0 : 2);
                    swing = 3; wait = 26; swings++;
                    ctx.Log($"ball: swing {swings} at {dx},{dy} floor {m.sprite_floor[i]} facing {m.link_direction_facing} hand {m.link_item_in_hand:x} mode {m.link_position_mode:x} b {m.button_b_frames:x}");
                }
            });
        }
        // PAGA2=1 with PROBE=room:000D: the second Agahnim beaten at once (the game's own way out: the bird, the bat, the pyramid);
        // logged every 60 frames: the module, the scene's step, the area, Link and the camera.
        if (Game.Launch.Get("PAGA2") == "1")
        {
            int at = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                var m = Game.Memory;
                if (at < 0 && (!Game.World.IsPlaying || RoomNumbers.Now != 0x0d || m.main_module_index != 7 || m.submodule_index != 0)) return;
                if (++at == 60)
                {
                    if (Game.Launch.Get("PMENUCTR") is { Length: > 0 } ctr) Triforge.ZeldaGame.Ram.some_menu_ctr = Convert.ToByte(ctr, 16);   // (PMENUCTR=40: the flute's map left with X before)
                    Triforge.ZeldaGame.Dungeon.PrepareDungeonExitFromBossFight();
                }
                if (at % 60 == 0 && at < 2400)
                    ctx.Log($"aga2 {at}: module {m.main_module_index}/{m.submodule_index} step {m.overworld_map_state} area {m.overworld_screen_index:x2} dark {Triforge.ZeldaGame.Ram.savegame_is_darkworld:x} Link {Game.Link.X:x4},{Game.Link.Y:x4} camera {m.BG2HOFS_copy2:x4},{m.BG2VOFS_copy2:x4} indoors {m.player_is_indoors}");
            });
        }
        // PSPAWNAT=TT:XXXX:YYYY with PROBE=room:RRRR: that sprite put at that world place once in the room (hex).
        // PJOIN=RRRR:WxH: those rooms are one big room (a sprite in the part beside lives).
        // Its OAM entries shown are logged every 60 frames.
        if (Game.Launch.Get("PSPAWNAT") is { Length: > 0 } putAt && p.StartsWith("room:"))
        {
            var v = putAt.Split(':').Select(x => Convert.ToInt32(x, 16)).ToArray();
            if (Game.Launch.Get("PJOIN") is { Length: > 0 } join)
                Triforge.ZeldaGame.DungBigRoom.Define(Convert.ToInt32(join[..4], 16), join[5] - '0', join[7] - '0');
            int putRoom = Convert.ToInt32(p[5..], 16), slot = -1, n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                var m = Game.Memory;
                if (!Game.World.IsPlaying || RoomNumbers.Now != putRoom || m.main_module_index != 7 || m.submodule_index != 0) return;
                if (++n == 20 && (slot = Triforge.ZeldaGame.Sprite.Sprite_SpawnDynamically(0, (byte)v[0], out var _)) >= 0)
                {
                    Triforge.ZeldaGame.Sprite.Sprite_SetX(slot, (ushort)v[1]);
                    Triforge.ZeldaGame.Sprite.Sprite_SetY(slot, (ushort)v[2]);
                }
                if (slot < 0 || n % 60 != 30) return;
                var eyes = Enumerable.Range(0, 128).Where(i => Triforge.ZeldaGame.Ram.g_ram[0x801 + i * 4] < 0xf0 && Triforge.ZeldaGame.OamOwners.Of[i] == slot + 2)
                    .Select(i => $"{i}:{Triforge.ZeldaGame.Oam.ShownX(i, Triforge.ZeldaGame.Ram.g_ram[0x800 + i * 4] | (Triforge.ZeldaGame.Ram.g_ram[0xa20 + i] & 1) << 8)},{Triforge.ZeldaGame.Ram.g_ram[0x801 + i * 4]}");
                ctx.Log($"spawnat {n}: slot {slot} state {m.sprite_state[slot]} type {m.sprite_type[slot]:x} at {Triforge.ZeldaGame.Sprite.Sprite_GetX(slot):x4},{Triforge.ZeldaGame.Sprite.Sprite_GetY(slot):x4} camera {m.BG2HOFS_copy2:x4}, big room {Triforge.ZeldaGame.DungBigRoom.Active}, alive there {Triforge.ZeldaGame.ViewReach.KeepsAlive((ushort)v[1], (ushort)v[2])}, paused {Triforge.ZeldaGame.Ram.sprite_pause[slot]}: shown {string.Join(" ", eyes)}");
            });
        }
        // PTORCHCHEST=1 with PROBE=room:RRRR: once in the room, its torches are lit one after the other (the game's own
        // Dungeon_LightTorch, as the fire rod does), then Link is put below its first chest, faces up and presses A; what
        // the game knows of the chest and the item received are logged.
        if (Game.Launch.Get("PTORCHCHEST") == "1" && p.StartsWith("room:"))
        {
            int tr = Convert.ToInt32(Game.Launch.Get("PTORCHROOM") ?? p[5..], 16), tt = -1;   // (PTORCHROOM=RRRR: that room, reached on foot from the first)
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (tt >= 202 && tt < 228) e.Held |= Buttons.Up;   // (long enough for a slow Link)
                if (tt is >= 230 and < 233 or >= 290 and < 293) e.Held |= Buttons.A;
            });
            Game.Events.Player.ItemReceived.Subscribe(e => ctx.Log($"torchchest: received 0x{(int)e.Item:x2} in room {RoomNumbers.Now:x}"));
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (tt == -1 && Game.World.IsPlaying && RoomNumbers.Now == tr && Game.Memory.main_module_index == 7 && Game.Memory.submodule_index == 0) tt = Game.Launch.Get("PTAKE") == "1" ? -240 : 0;
                // PTAKE=1: the item lying in the room (a key, a piece of heart) is taken first
                if (tt < -1)
                {
                    foreach (var s in Game.Actors.Sprites.ToList())
                        if (tt == -230 && s.Type.ToString() is var lies && (lies.Contains("Key") || lies.Contains("Heart") || lies.Contains("Piece"))) { Game.Link.X = s.X; Game.Link.Y = s.Y - 4; ctx.Log($"torchchest: on {s.Type} at {s.X & 511},{s.Y & 511}"); }
                    if (tt == -231) ctx.Log("torchchest: sprites " + string.Join(" ", Game.Actors.Sprites.Select(x => $"{x.Type}@{x.X & 511},{x.Y & 511}")));
                    if (tt is -200 or -120 or -10) ctx.Log($"torchchest {tt}: receipt method {Game.Memory.item_receipt_method}, state {Game.Memory.link_player_handler_state}, aux {Triforge.ZeldaGame.Ram.link_auxiliary_state}, module {Game.Memory.main_module_index:x}.{Game.Memory.submodule_index:x}");
                    if (++tt == -1) tt = 0;
                    return;
                }
                if (tt < 0 || tt > 500) return;
                int n = Game.World.Rooms[(RoomId)tr].Definition.Torches.Count;
                int which = int.Parse(Game.Launch.Get("PCHEST") ?? "0"), loc = Triforge.ZeldaGame.Ram.Get_dung_chest_locations(which),   // (PCHEST=N: the room's N-th chest)
                    pos = (loc & 0x7fff) >> 1, x = (pos & 63) * 8, y = (pos >> 6 & 63) * 8;
                if (tt >= 60 && tt < 60 + n * 10 && tt % 10 == 0)
                {
                    Triforge.ZeldaGame.Ram.g_ram[0x333] = (byte)(0xc0 | (tt - 60) / 10);
                    Triforge.ZeldaGame.Misc.Dungeon_LightTorch();
                }
                if (tt == 199 && Game.Launch.Get("PWAITOUT") == "1" && Enumerable.Range(0, 16).Any(q => Triforge.ZeldaGame.Ram.Get_dung_torch_timers(q) != 0)) return;   // (PWAITOUT=1: only once they have burnt out)
                // PFULL=TT: at the first press on A every slot of what Link throws and leaves is taken by one of type TT (hex; 7 a bomb);
                // taken off again once the chest has been touched
                if (Game.Launch.Get("PFULL") is { Length: > 0 } full && tt is 229 or 240)
                    for (int q = 0; q < 5; q++)
                        if (tt == 229) Triforge.ZeldaGame.Ram.ancilla_type[q] = Convert.ToByte(full, 16);
                        else if (Triforge.ZeldaGame.Ram.ancilla_type[q] == Convert.ToByte(full, 16)) Triforge.ZeldaGame.Ram.ancilla_type[q] = 0;
                if (tt == 200 && Game.Launch.Get("PRECEIPT") is { Length: > 0 } method) Game.Memory.item_receipt_method = byte.Parse(method);   // (PRECEIPT=1: as if an item were still being received)
                if (tt == 200 && Game.Launch.Get("PLEVEL") is { Length: > 0 } level) { Triforge.ZeldaGame.Ram.link_is_on_lower_level = Triforge.ZeldaGame.Ram.link_is_on_lower_level_mirror = byte.Parse(level); ctx.Log($"torchchest: level {level}, the room's collision {Triforge.ZeldaGame.Ram.dung_hdr_collision}, bg2 {Triforge.ZeldaGame.Ram.dung_hdr_bg2_properties}"); }   // (PLEVEL=1: Link on the lower level)
                if (tt == 200) { Game.Link.X = (tr & 15) * 512 + x; Game.Link.Y = (tr >> 4 & 15) * 512 + y + 24; }
                if (tt is >= 226 and < 236)
                {
                    int lx = Triforge.ZeldaGame.Ram.link_x_coord, ly = Triforge.ZeldaGame.Ram.link_y_coord, q = ((ly + 7) & 0x1f8) * 8 + ((lx + 8 & 0x1f8) >> 3);
                    string around = string.Join(" ", new[] { -64, 0, 64 }.Select(r => string.Join(",", Enumerable.Range(-1, 3).Select(c => Triforge.ZeldaGame.Ram.Get_dung_bg2_attr_table((ushort)(q + r + c)).ToString("x2")))));
                    ctx.Log($"torchchest {tt} flags: at {lx:x},{ly:x} mask {Triforge.ZeldaGame.Ram.tilemap_location_calc_mask:x} level {Triforge.ZeldaGame.Ram.link_is_on_lower_level}/{Triforge.ZeldaGame.Ram.link_is_on_lower_level_mirror} walls {Triforge.ZeldaGame.Ram.cheatWalkThroughWalls} tiles {around} best {Triforge.ZeldaGame.Player.Link_HandleLiftables()} state {Triforge.ZeldaGame.Ram.link_player_handler_state} transforming {Triforge.ZeldaGame.Ram.link_is_transforming} sub {Game.Memory.submodule_index:x} pressed {Triforge.ZeldaGame.Ram.filtered_joypad_L:x} room {Triforge.ZeldaGame.Ram.dungeon_room_index:x}");
                }
                if (tt is 228 or 231 or 240 or 291 or 300 or 400 or 499)   // everything that refuses the A button or the chest
                {
                    var m = Game.Memory;
                    ctx.Log($"torchchest {tt} flags: hand {m.link_item_in_hand:x} mode {m.link_position_mode:x} 379 {m.byte_7E0379:x} b {m.button_b_frames:x}/{m.button_mask_b_y:x} state {m.link_state_bits:x} wall {m.link_grabbing_wall:x} rupees {m.link_need_for_pullforrupees_sprite:x} statue {m.link_is_near_moveable_statue:x} ancilla {m.flag_is_ancilla_to_pick_up:x} sprite {m.flag_is_sprite_to_pick_up:x} ability {Triforge.ZeldaGame.Ram.link_ability_flags:x} facing {m.link_direction_facing:x} receipt {m.item_receipt_method:x} aux {Triforge.ZeldaGame.Ram.link_auxiliary_state:x} a {m.bitfield_for_a_button:x} stun {m.link_incapacitated_timer:x} touch {Triforge.ZeldaGame.Ram.tiledetect_chest:x} still {m.flag_is_link_immobilized:x} pressed {Triforge.ZeldaGame.Ram.filtered_joypad_L:x}/{Triforge.ZeldaGame.Ram.joypad1L_last:x} action {Triforge.ZeldaGame.Ram.tile_action_index:x}");
                }
                if (tt is 50 or 199 or 228 or 240 or 300)
                    ctx.Log($"torchchest {tt}: Link {Game.Link.X & 511},{Game.Link.Y & 511} level {Triforge.ZeldaGame.Ram.link_is_on_lower_level}, chest at {x},{y} level {pos >> 12 & 1}, {n} torches, tags {Triforge.ZeldaGame.Ram.g_ram[0xae]:x2} {Triforge.ZeldaGame.Ram.g_ram[0xaf]:x2}, chests {Triforge.ZeldaGame.Ram.dung_num_chests_x2 / 2} at {loc:x4} ({x},{y}) attr {Triforge.ZeldaGame.Ram.g_ram[0x12000 + pos]:x2}, link {Game.Link.X & 511},{Game.Link.Y & 511} state {Game.Memory.link_player_handler_state} lower {Triforge.ZeldaGame.Ram.link_is_on_lower_level}, module {Game.Memory.main_module_index:x}.{Game.Memory.submodule_index:x}, text {Triforge.ZeldaGame.Ram.dialogue_message_index:x}, receipt method {Game.Memory.item_receipt_method}, aux {Triforge.ZeldaGame.Ram.link_auxiliary_state}");
                tt++;
            });
        }
        // PSETTINGS=Key:choice;Key:choice... : from t300, one every 60 frames, chosen as in the options menu (the window's
        // and the picture's size logged after each)
        if (Game.Launch.Get("PSETTINGS") is { Length: > 0 } pset)
        {
            var steps = pset.Split(';');
            int st = 0;
            var gs = Type.GetType("Triforge.Presentation.Settings.GameSettings, Triforge.Presentation");
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                st++;
                if (st < 300 || (st - 300) % 60 != 0 || (st - 300) / 60 > steps.Length) return;
                var cfg = Triforge.ZeldaGame.Config.Instance;
                ctx.Log($"settings: window {cfg.WindowWidth}x{cfg.WindowHeight} scale {cfg.WindowScale} aspect {cfg.ExtendedAspectRatio} y {cfg.ExtendY} ppu {Triforge.ZeldaGame.ZeldaRtl.Env.ppu.extraLeftRight}");
                int i = (st - 300) / 60;
                if (i >= steps.Length) return;
                var kv = steps[i].Split(':');
                var all = (System.Collections.IList)gs.GetField("All").GetValue(null);
                foreach (var s in all)
                    if ((string)s.GetType().GetField("Key").GetValue(s) == kv[0])
                    {
                        gs.GetMethod("Choose").Invoke(null, new[] { s, (object)int.Parse(kv[1]) });
                        ctx.Log($"settings: {kv[0]} -> {kv[1]}");
                    }
            });
        }
        if (p == "entrances")
        {
            byte[] q1 = Game.Data.Assets.Get("kEntranceData_quadrant1"), q2 = Game.Data.Assets.Get("kEntranceData_quadrant2"),
                rc = Game.Data.Assets.Get("kEntranceData_relativeCoords"), cx = Game.Data.Assets.Get("kEntranceData_cameraX"),
                cy = Game.Data.Assets.Get("kEntranceData_cameraY"), px = Game.Data.Assets.Get("kEntranceData_playerX"),
                py = Game.Data.Assets.Get("kEntranceData_playerY"), sx = Game.Data.Assets.Get("kEntranceData_scrollX"),
                sy = Game.Data.Assets.Get("kEntranceData_scrollY");
            for (int i = 0; i < 133; i++)
                ctx.Log($"E {i} room {Game.World.Entrances.RoomOf((EntranceId)i):x3} lay {Game.World.Rooms[Game.World.Entrances.RoomOf((EntranceId)i)].Definition.Layout} q1 {q1[i]:x2} q2 {q2[i]:x2} rc {BitConverter.ToString(rc, i * 8, 8)} cam {BitConverter.ToUInt16(cx, i * 2):x4},{BitConverter.ToUInt16(cy, i * 2):x4} p {BitConverter.ToUInt16(px, i * 2):x4},{BitConverter.ToUInt16(py, i * 2):x4} s {BitConverter.ToUInt16(sx, i * 2):x4},{BitConverter.ToUInt16(sy, i * 2):x4}");
        }
        // PSPRITES=N: every N frames in a room, its live sprites (type/state@x,y) and the sprite graphics loaded
        if (int.TryParse(Game.Launch.Get("PSPRITES"), out int spEvery) && spEvery > 0)
        {
            int sf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || ++sf % spEvery != 0) return;
                ctx.Log($"sprites {(Game.World.IsIndoors ? "room" : "area")} {(Game.World.IsIndoors ? Game.Memory.dungeon_room_index : Game.Memory.overworld_screen_index):x} set {Game.Memory.sprite_graphics_index:x} gfx "
                        + $"{Game.Memory.sprite_gfx_subset_0},{Game.Memory.sprite_gfx_subset_1},{Game.Memory.sprite_gfx_subset_2},{Game.Memory.sprite_gfx_subset_3}: "
                        + $"pal {Game.Memory.palette_sp0l},{Game.Memory.palette_sp5l},{Game.Memory.palette_sp6l} cg13 {string.Join(",", Enumerable.Range(0xD0, 16).Select(i => Triforge.ZeldaGame.ZeldaRtl.Env.ppu.cgram[i].ToString("x4")))} | "
                        + string.Join(" ", Enumerable.Range(0, 16).Where(i => Game.Memory.sprite_state[i] != 0)
                            .Select(i => $"{Game.Memory.sprite_type[i]:x2}/{Game.Memory.sprite_state[i]}p{Game.Memory.sprite_oam_flags[i] >> 1 & 7}@{(Game.Launch.Get("PSPRFULL") == "1" ? Triforge.ZeldaGame.Sprite.Sprite_GetX(i) : Triforge.ZeldaGame.Sprite.Sprite_GetX(i) & 0x1ff):x},{(Game.Launch.Get("PSPRFULL") == "1" ? Triforge.ZeldaGame.Sprite.Sprite_GetY(i) : Triforge.ZeldaGame.Sprite.Sprite_GetY(i) & 0x1ff):x}{(Game.Launch.Get("PSPRFULL") == "1" ? " " + Triforge.ZeldaGame.OpenWorld.Describe(i).Replace(" ", "") + " attr" + Triforge.ZeldaGame.OwExtTilemap.TileAttr(Triforge.ZeldaGame.Sprite.Sprite_GetX(i) + 8, Triforge.ZeldaGame.Sprite.Sprite_GetY(i) + 8).ToString("x") : "")}")));
            });
        }
        // PPLACES=N: the places of the world's map Link has been to (Map fog), logged every N frames; PPLACESADD=F:AA one counted at
        // frame F (hex): with PSTATEAT before and PSTATELOAD after, it must be gone.
        if (Game.Launch.Get("PPLACES") is { Length: > 0 } places)
        {
            int placeF = 0;
            var add = Game.Launch.Get("PPLACESADD")?.Split(':');
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                placeF++;
                if (add != null && placeF == int.Parse(add[0])) Triforge.Engine.Play.ExploredPlaces.Explore(Convert.ToInt32(add[1], 16));
                if (placeF % int.Parse(places) == 0)
                    ctx.Log($"places f{placeF}: {string.Join(",", Triforge.Engine.Play.ExploredPlaces.All.Select(i => i.ToString("x2")))}");
            });
        }
        // PSTATEAT=N: a save state (slot 9) at frame N, for ZeldaDiff --state (the reference from there)
        if (Game.Launch.Get("PSTATEAT") is string pst)
        {
            int sf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++sf != int.Parse(pst)) return;
                Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Save, 9);
                ctx.Log($"state saved f{sf} room {Game.Memory.dungeon_room_index:x} link {Game.Link.X:x} {Game.Link.Y:x}");
            });
        }
        // PSTATELOAD=N[,N...]: that save state (slot 9) loaded back at frame N: what a mod keeps must follow
        if (Game.Launch.Get("PSTATELOAD") is string psl)
        {
            int lf = 0;
            var at = psl.Split(',').Select(int.Parse).ToHashSet();
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!at.Contains(++lf)) return;
                Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Load, 9);
                ctx.Log($"state loaded f{lf} link {Game.Link.X:x} {Game.Link.Y:x}");
            });
        }
        // PTILES=N: at frame N, the 8 x 8 tiles (tile numbers) the room's two tile maps use, and Kholdstare's shell's
        if (Game.Launch.Get("PTILES") is string ptl)
        {
            int tf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++tf != int.Parse(ptl)) return;
                var g = Game.Memory.g_ram;
                foreach (var (name, at) in new[] { ("bg2", 0x2000), ("bg1", 0x4000) })
                {
                    var set = new SortedSet<int>();
                    for (int i = 0; i < 0x1000; i++) set.Add(BitConverter.ToUInt16(g, at + i * 2) & 0x3ff);
                    ctx.Log($"tiles {name}: {string.Join(" ", set.Select(t => t.ToString("x3")))}");
                }
                var sh = new SortedSet<int>();
                for (int i = 0; i < 80; i++) sh.Add(Triforge.ZeldaGame.Misc.SrcPtrRead(0x1dfa, i) & 0x3ff);
                ctx.Log($"tiles kholdstare shell: {string.Join(" ", sh.Select(t => t.ToString("x3")))}");
                // PCELLS=x0,y0,w,h: those cells of both tile maps (words)
                if (Game.Launch.Get("PCELLS") is string pc && pc.Split(',').Select(int.Parse).ToArray() is { Length: 4 } c)
                    foreach (var (name, at) in new[] { ("bg2", 0x2000), ("bg1", 0x4000) })
                        for (int y = c[1]; y < c[1] + c[3]; y++)
                            ctx.Log($"cells {name} y{y:d2}: {string.Join(" ", Enumerable.Range(c[0], c[2]).Select(x => BitConverter.ToUInt16(g, at + (y * 64 + x) * 2).ToString("x4")))}");
                var rd = Game.World.Rooms[(RoomId)Game.Memory.dungeon_room_index].Definition;
                ctx.Log($"tiles header: fl {rd.Floor1} {rd.Floor2} hdr {string.Join(" ", rd.Header.Select(x => x.ToString("x2")))} | {string.Join(" | ", rd.Objects.Select(l => l.Count))}");
            });
        }
        if (Game.Launch.Get("PBIGKEY") != null)
            Game.Events.World.RoomEntered.Subscribe(_ =>
            {
                foreach (var dg in Game.World.Dungeons.Mods) { dg.HasBigKey = true; dg.HasMap = true; dg.HasCompass = true; dg.Keys = 3; }
            });
        if (Game.Launch.Get("PCUCCOS") is string pc)
            Game.Events.World.RoomEntered.Subscribe(e =>
            {
                int n = 0;
                for (int i = 0; i < int.Parse(pc); i++)
                    if (Game.Sprites[SpriteId.Cucco].Spawn(Game.World.Rooms[e.Room.Id].WorldX(64 + i % 10 * 36), Game.World.Rooms[e.Room.Id].WorldY(300 + i / 10 * 40)) != null) n++;
                ctx.Log($"spawned {n} cuccos");
            });
        if (Game.Launch.Get("POAM") != null)
        {
            int f = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++f % 200 != 0 || !Game.World.IsIndoors) return;
                var sb = new System.Text.StringBuilder("OAM vanilla:");
                for (int i = 0, n = 0; i < 128 && n < 8; i++)
                    if (Game.Memory.g_ram[0x800 + i * 4 + 1] != 0xf0) { n++; sb.Append($" {BitConverter.ToUInt32(Game.Memory.g_ram, 0x800 + i * 4):x8}/{Game.Memory.g_ram[0xa20 + i]:x}"); }
                sb.Append(" | ext:");
                foreach (var e in Triforge.ZeldaGame.ZeldaRtl.Env.ppu.extOam.Take(8)) sb.Append($" {e.entry:x8}/{e.high:x}");
                sb.Append($" ({Triforge.ZeldaGame.ZeldaRtl.Env.ppu.extOam.Count}) slots:");
                sb.Append($" count {Triforge.ZeldaGame.ExtSpriteSlots.Count}"); for (int k = 14; k < 16 + Math.Min(6, Triforge.ZeldaGame.ExtSpriteSlots.Count); k++) sb.Append($" {k}:{Game.Memory.sprite_state[k]}/{Game.Memory.sprite_type[k]:x2}/{Triforge.ZeldaGame.ExtSpriteSlots.IsGame[k]}");
                ctx.Log(sb.ToString());
            });
        }
        if (p == "clones")
        {
            int f = 0;
            bool done = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (done || Game.World.IsIndoors || !Game.World.IsPlaying || ++f < 60) return;
                for (int k = 0; k < 16; k++)
                    if (Game.Memory.sprite_state[k] == 9)
                    {
                        int t = Game.Memory.sprite_type[k], n = 0;
                        for (int i = 0; i < 30; i++)
                            if (Game.Sprites[(SpriteId)t].Spawn(Game.Link.X - 120 + i % 10 * 24, Game.Link.Y - 80 + i / 10 * 40) != null) n++;
                        ctx.Log($"cloned type {t:x2} x{n}, ext slots {Triforge.ZeldaGame.ExtSpriteSlots.Count}");
                        done = true;
                        return;
                    }
            });
        }
        // PCROWD=TT:N[:S] (hex type, with PENEMIES=1; PCROWDAT=frame of play, 700): the sprites about taken away, N of that
        // type around Link; S: they are kept stunned (a picture that changes then is a piece that blinks).
        if (Game.Launch.Get("PCROWD") is { Length: > 0 } crowd)
        {
            var c = crowd.Split(':');
            int cf = 0, at = int.Parse(Game.Launch.Get("PCROWDAT") ?? "700");
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying && cf == 0) return;
                cf++;
                if (cf == at - 20)
                    foreach (var s in Game.Actors.Sprites) s.Remove();
                if (cf == at)
                {
                    int n = 0, want = int.Parse(c[1]);
                    for (int i = 0; i < want; i++)
                        if (Game.Sprites[(SpriteId)Convert.ToInt32(c[0], 16)].Spawn(Game.Link.X - 108 + i % 8 * 30, Game.Link.Y - 72 + i / 8 * 36) != null) n++;
                    ctx.Log($"crowd: {n} of {c[0]}");
                }
                if (cf > at && c.Length > 2)
                    for (int k = 0; k < 16; k++)
                        Triforge.ZeldaGame.Ram.sprite_stunned[k] = 200;
            });
        }
        if (Game.Launch.Get("PGOD") != null)
        {
            int blocked = 0;
            Game.Events.Player.Damaging.Subscribe(a => { a.Cancel = true; if (++blocked % 5 == 1) ctx.Log($"blocked damage {a.Amount} (#{blocked})"); });
            Game.Sprites[SpriteId.GreenSwordSoldier].Behavior = Behavior.From(a => a.RunOriginal(move: false));   // soldiers keep their AI but stand still
        }
        // PROBE=world (the first mod world, at exit 0) or world:N (the N-th, at tile (11, 18) of its area 0x2C, or 0x00).
        if (p == "world" || p.StartsWith("world:"))
        {
            bool warped = false;
            int n = p.StartsWith("world:") ? int.Parse(p[6..]) : -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (warped || !Game.World.IsPlaying || Game.World.IsIndoors || Game.World.ModWorlds.All.Count == 0) return;
                warped = true;
                if (n < 0) Game.World.ModWorlds.Warp(Game.World.ModWorlds.All[0], RoomNumbers.ExitAt(0));
                else { var w = Game.World.ModWorlds.All[n]; Game.World.ModWorlds.Warp(w, w.IsArea(0x2c) ? 0x2c : 0x00, 11, 18); }
            });
        }
        if (p == "limits")
        {
            Game.Link.Limits.MaxHearts = 60; Game.Link.Limits.MaxMagic = 512; Game.Link.Limits.MaxRupees = 999999; Game.Link.Limits.MaxBombs = 300; Game.Link.Limits.MaxArrows = 150;
            Game.Events.Game.FileStarted.Subscribe(_ =>
            {
                Game.Link.MaxHealth = 56 * 8; Game.Link.Health = 45 * 8 + 4; Game.Link.Rupees = 123456; Game.Link.Bombs = 250; Game.Link.Arrows = 120; Game.Link.Magic = 300;
                ctx.Log($"set: hp {Game.Link.Health}/{Game.Link.MaxHealth} r {Game.Link.Rupees} b {Game.Link.Bombs} a {Game.Link.Arrows} m {Game.Link.Magic}");
            });
            int lf = 0;
            Game.Events.Frame.Ended.Subscribe(_ => {
                if (lf == 300) Game.Memory.link_give_damage = 16;
                if (lf == 400) Game.Link.Heal(100);
                if (lf == 700) ctx.Log("magic cost ok " + Triforge.ZeldaGame.Player.LinkCheckMagicCost(0) + " m " + Game.Link.Magic);
                if (lf == 710) { Game.Link.Magic = 3; ctx.Log("magic cost 3 left: " + Triforge.ZeldaGame.Player.LinkCheckMagicCost(0) + " m " + Game.Link.Magic); }
                if (lf == 720) { Game.Memory.link_magic_filler = 0x80; }
                if (lf == 730) { Game.Memory.link_bomb_filler = 100; Game.Memory.link_item_bombs--; }
            });
            Game.Events.Frame.Ended.Subscribe(_ => { if (++lf % 60 == 0) ctx.Log($"f{lf} hp {Game.Link.Health}/{Game.Link.MaxHealth} r {Game.Link.Rupees} b {Game.Link.Bombs} a {Game.Link.Arrows} m {Game.Link.Magic} raw {Game.Memory.link_health_current}/{Game.Memory.link_health_capacity} {Game.Memory.link_rupees_goal}"); });
        }
        if (p == "chests")
        {
            var d = new RoomDefinition();
            Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition.Header.CopyTo(d.Header, 0);
            d.Layout = RoomLayout.OneRoom; d.Floor1 = 1; d.Floor2 = 14;
            d.Doors[2].Add(new RoomDoor(Facing.Down, 7, 0x00)); d.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
            for (int k = 0; k < 10; k++) { d.Objects[2].Add(RoomObject.Chest(18 + k % 5 * 6, 40 + k / 5 * 7)); d.Chests.Add(new RoomChest(ReceiptId.TwentyRupees)); }
            Game.World.Rooms[(RoomId)0x2111].Set(d);
            Game.World.Entrances.AddLike(EntranceId.DesertPalaceMain, (RoomId)0x2111);
            p = "room:2111";
            int ct = -1;
            Game.Events.World.RoomEntered.Subscribe(e => { if ((int)e.Room.Id == 0x2111) ct = 0; });
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (ct < 0) return;
                int k = ct / 150, f = ct % 150;
                ct++;
                if (k >= 10) { if (ct == 10 * 150 + 1) ctx.Log($"done rupees {Game.Link.Rupees} open {string.Join(",", Triforge.ZeldaGame.RoomStore.ExtChestsOpen.SelectMany(kv => kv.Value))} bits {Game.Memory.dung_savegame_state_bits:x4}"); return; }
                if (f == 0) { Game.Link.X = Game.World.Rooms[(RoomId)0x2111].WorldX((18 + k % 5 * 6) * 8); Game.Link.Y = Game.World.Rooms[(RoomId)0x2111].WorldY((42 + k / 5 * 7) * 8 + 2); }
                if (f >= 30 && f < 36) e.Held |= Buttons.Up;
                if (f >= 40 && f < 43) e.Held |= Buttons.A;
                if (f == 149) ctx.Log($"chest {k}: rupees {Game.Link.Rupees} module {(int)Game.World.Module:x}");
            });
        }
        // PROBE=chestat:RRRR:X:Y: once Link walks in room RRRR (hex), he is put below its chest object at tile (X, Y)
        // (8-pixel tiles, as the room data gives them), faces up and presses A; the item over his head is logged.
        if (p.StartsWith("chestat:"))
        {
            var a = p.Split(':');
            int room = Convert.ToInt32(a[1], 16), cx = int.Parse(a[2]), cy = int.Parse(a[3]), ct = -1;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (ct < 0 && Game.World.IsPlaying && Game.World.IsIndoors && RoomNumbers.Now == room
                    && Game.Memory.link_player_handler_state == 0) ct = 0;   // Link up (not asleep in the intro)
                if (ct < 0 || ct > 260) return;
                if (ct == 0) { Game.Link.X = Game.World.Rooms[(RoomId)room].WorldX(cx * 8); Game.Link.Y = Game.World.Rooms[(RoomId)room].WorldY((cy + 2) * 8 + 2); }
                if (ct >= 10 && ct < 16) e.Held |= Buttons.Up;
                if (ct >= 24 && ct < 27) e.Held |= Buttons.A;
                // PTHENROOM=RRRR: then into that room (its last entrance), the chest's item in hand
                if (ct == 200 && Game.Launch.Get("PTHENROOM") is { Length: > 0 } then)
                {
                    int to = Convert.ToInt32(then, 16);
                    for (int i = Game.World.Entrances.Count - 1; i >= 0; i--)
                        if ((int)Game.World.Entrances.RoomOf((EntranceId)i) == to) { ctx.Log($"then entrance {i} to room {to:x}"); Game.World.EnterEntrance((EntranceId)i); break; }
                }
                ct++;
            });
            Game.Events.Player.ItemReceived.Subscribe(e => ctx.Log($"received item 0x{(int)e.Item:x2} in room {RoomNumbers.Now:x}"));
        }
        // PROBE=gtopen (PCRYST=hex crystal bits): once Link walks outdoors, his crystals are set, he is warped to the top
        // of the dark mountain (area 0x43) and put on the sprite that starts Ganon's Tower's cutscene (the game's
        // "waterfall" sprite 0x37 there); whether the tower opens (save_ow_event_info[0x43] bit 0x20) is logged.
        if (p == "gtopen")
        {
            int gt = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (gt < 0 && Game.World.IsPlaying && !Game.World.IsIndoors) gt = 0;
                if (gt < 0 || gt > 2000) return;
                if (gt == 30)
                {
                    Game.File[0x37a] = Convert.ToInt32(Game.Launch.Get("PCRYST") ?? "7f", 16);
                    Game.File[0x357] = 1;   // the moon pearl: Link, not a bunny, up there
                    Game.World.ModWorlds.Warp(null, 0x43, int.Parse(Game.Launch.Get("PGTX") ?? "16"), int.Parse(Game.Launch.Get("PGTY") ?? "26"));
                }
                if (gt > 60 && Game.World.IsPlaying && !Game.World.IsIndoors && Game.World.Area == AreaId.DarkDeathMountainWest)
                {
                    for (int i = 0; i < 16; i++)
                        if (Game.Memory.sprite_state[i] != 0 && Game.Memory.sprite_type[i] == 0x37 && gt % 60 == 0)
                        {
                            Game.Link.X = Triforge.ZeldaGame.Sprite.Sprite_GetX(i);
                            Game.Link.Y = Triforge.ZeldaGame.Sprite.Sprite_GetY(i);
                        }
                    // what the sprite does when Link touches it (it is not in every story step's sprite list)
                    if (gt >= 300 && gt % 30 == 0 && (Game.Memory.save_ow_event_info[0x43] & 0x20) == 0)
                        Triforge.ZeldaGame.Ancilla.AncillaAdd_GTCutscene();
                    if (gt == 240)
                        for (int i = 0; i < 16; i++)
                            if (Game.Memory.sprite_state[i] != 0)
                                ctx.Log($"gtopen sprite {i}: type {Game.Memory.sprite_type[i]:x2} at {Triforge.ZeldaGame.Sprite.Sprite_GetX(i):x} {Triforge.ZeldaGame.Sprite.Sprite_GetY(i):x}");
                    if (gt % 120 == 0)
                        ctx.Log($"gtopen t{gt}: crystals {Game.File[0x37a]:x2} open {(Game.Memory.save_ow_event_info[0x43] & 0x20) != 0} module {(int)Game.World.Module:x} link {Game.Link.X:x} {Game.Link.Y:x}");
                }
                gt++;
            });
        }
        // PROBE=owsprite:TT: every overworld area's sprites of type TT (hex) in the game's lists (each world step): area,
        // step, 16-pixel tile.
        if (p.StartsWith("owsprite:"))
        {
            int want = Convert.ToInt32(p[9..], 16);
            var data = Triforge.ZeldaGame.Assets.GetAssetPtr(Triforge.ZeldaGame.Assets.kOverworldSprites_idx);
            for (int step = 0; step < 3; step++)
                for (int area = 0; area < 144; area++)
                {
                    int src = Triforge.ZeldaGame.Assets.GetAssetOffset(Triforge.ZeldaGame.Assets.kOverworldSprites_idx)
                              + Triforge.ZeldaGame.Assets.GetAssetU16(Triforge.ZeldaGame.Assets.kOverworldSpriteOffs_idx, area + step * 144);
                    for (; data[src] != 0xff; src += 3)
                        if (data[src + 2] == want)
                            ctx.Log($"owsprite: area {area:x2} step {step} tile {data[src + 1]} {data[src]}");
                }
        }
        // PROBE=curtains: the game's rooms with a curtain the sword slashes (door type 50), from the rooms' data.
        if (p == "curtains")
            for (int room = 0; room < 0x128; room++)
            {
                try
                {
                    var def = Game.World.Rooms[(RoomId)room].Original;
                    for (int l = 0; l < def.Doors.Length; l++)
                        foreach (var d in def.Doors[l])
                            if (d.Type == 50)
                                ctx.Log($"curtains: room {room:x3} layer {l} door lo {d.Lo:x2}");
                }
                catch (Exception e) { if (room < 2) ctx.Log($"curtains: {e.Message}"); }
            }
        // PMEDAL=1: once outdoors, Link gets Ether and full magic, Ether on Y, presses Y; his magic is logged (a spell
        // cast uses some).
        if (Game.Launch.Get("PMEDAL") == "1")
        {
            int md = -1;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (md < 0 && Game.World.IsPlaying && !Game.World.IsIndoors) md = 0;
                if (md < 0 || md > 400) return;
                if (md == 10) { Game.File[0x348] = 1; Game.File[0x36e] = 0x80; Game.Items[ItemId.Ether].Equip(); }
                if (md >= 60 && md < 64) e.Held |= Buttons.Y;
                if (md == 30 || md == 300) ctx.Log($"medal t{md}: sword {Game.File[0x359]} magic {Game.File[0x36e]:x2}");
                md++;
            });
        }
        // PROBE=hammer:WHAT (barrier, tablet, ganon): Link gets the hammer (and the Book for the tablet), is put just
        // below the castle's barrier (area 0x1B, sprite 0x40), the Bombos tablet (area 0x30, sprite 0xF2) or Ganon
        // (room 0x00, spawned if needed) and swings the hammer / reads the Book now and then; what happens is logged
        // (the barrier's broken flag, Bombos owned, Ganon's health). Link takes no damage.
        // (Ganon: PHAMMER=ganon with PROBE=room:0000 to get there.)
        if (p.StartsWith("hammer:") || Game.Launch.Get("PHAMMER") is { Length: > 0 })
        {
            string what = p.StartsWith("hammer:") ? p[7..] : Game.Launch.Get("PHAMMER");
            int ht = -1, area = what == "barrier" ? 0x1b : 0x30;
            int type = what switch { "barrier" => 0x40, "tablet" => 0xf2, _ => 0xd6 };
            Game.Events.Player.Damaging.Subscribe(a => a.Cancel = true);
            Game.Events.Input.Read.Subscribe(e =>
            {
                bool there = what == "ganon" ? Game.World.IsPlaying && Game.World.IsIndoors && RoomNumbers.Now == 0x00
                                             : Game.World.IsPlaying && !Game.World.IsIndoors && Game.World.Area == (AreaId)area;
                if (ht < 0 && Game.World.IsPlaying && (what == "ganon" ? there : !Game.World.IsIndoors)) ht = 0;
                if (ht < 0 || ht > 2400) return;
                ht++;
                if (ht == 5)
                {
                    Game.File[0x34b] = 1;   // the hammer
                    Game.File[0x34e] = 1;   // the Book
                    Game.Items[what == "tablet" ? ItemId.Book : ItemId.Hammer].Equip();
                    if (what != "ganon")   // PHX / PHY: the tile Link arrives at (16-pixel tiles of the area)
                        Game.World.ModWorlds.Warp(null, area, int.Parse(Game.Launch.Get("PHX") ?? "16"),
                                       int.Parse(Game.Launch.Get("PHY") ?? "16"));
                }
                if (!there || ht < 120) return;
                int k = -1;
                for (int i = 0; i < 16; i++)
                    if (Game.Memory.sprite_state[i] != 0 && Game.Memory.sprite_type[i] is var st && (st == type || (type == 0xd6 && st == 0xd7)))
                        k = i;
                if (k < 0 && what == "ganon" && ht == 130)
                {
                    int j = Triforge.ZeldaGame.Sprite.Sprite_SpawnDynamically(0, 0xd6, out Triforge.ZeldaGame.Sprite.SpriteSpawnInfo _);
                    Triforge.ZeldaGame.Sprite.Sprite_SetX(j, (ushort)Game.Link.X);
                    Triforge.ZeldaGame.Sprite.Sprite_SetY(j, (ushort)(Game.Link.Y - 32));
                }
                if (ht == 200 && k < 0)
                    ctx.Log($"hammer {what}: no sprite {type:x2}; link {Game.Link.X:x} {Game.Link.Y:x}, sprites " + string.Join(" ", Enumerable.Range(0, 16)
                        .Where(i => Game.Memory.sprite_state[i] != 0).Select(i => $"{Game.Memory.sprite_type[i]:x2}@{Triforge.ZeldaGame.Sprite.Sprite_GetX(i):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(i):x}")));
                if (k < 0) return;
                int phase = ht % 60;
                if (phase == 0)
                {
                    Game.Link.X = Triforge.ZeldaGame.Sprite.Sprite_GetX(k);
                    // PHDY: how far below the sprite (pixels; near enough for the hammer, not touching it)
                    Game.Link.Y = Triforge.ZeldaGame.Sprite.Sprite_GetY(k) + int.Parse(Game.Launch.Get("PHDY") ?? (what == "tablet" ? "18" : "22"));
                }
                // facing up; walking up into the barrier would get Link shocked (the game's rule)
                if (phase == 1) Game.Memory.link_direction_facing = 0;
                if (phase is >= 2 and < 6 && what != "barrier") e.Held |= Buttons.Up;
                if (phase is >= 10 and < 13) e.Held |= Buttons.Y;
                if (ht == 121)
                    ctx.Log($"hammer {what}: sprite at {Triforge.ZeldaGame.Sprite.Sprite_GetX(k):x} {Triforge.ZeldaGame.Sprite.Sprite_GetY(k):x}, link {Game.Link.X:x} {Game.Link.Y:x}");
                // PBALLUNIT=1: Agahnim's energy ball (0x7B) put just above Link; the game's hit test on the state of a
                // hammer blow, then of the bug net: whether they send it back (Carry, 0x01 bit)
                if (what == "ganon" && Game.Launch.Get("PBALLUNIT") == "1" && ht == 300)
                {
                    int b = Triforge.ZeldaGame.Sprite.Sprite_SpawnDynamically(k, 0x7b, out Triforge.ZeldaGame.Sprite.SpriteSpawnInfo _);
                    foreach (var tool in new[] { "hammer", "net", "nothing" })
                    {
                        Game.Link.X = Triforge.ZeldaGame.Sprite.Sprite_GetX(b);
                        Game.Link.Y = Triforge.ZeldaGame.Sprite.Sprite_GetY(b) + 12;
                        Game.Memory.sprite_hit_timer[b] = 0;
                        Game.Memory.link_direction_facing = 0;
                        Game.Memory.link_item_in_hand = (byte)(tool == "hammer" ? 2 : 0);
                        Game.Memory.link_position_mode = (byte)(tool == "net" ? 16 : 0);
                        Game.Memory.player_oam_x_offset = 0xfe;
                        Game.Memory.player_oam_y_offset = 0xfe;
                        byte hit = Triforge.ZeldaGame.Sprite.Sprite_CheckDamageFromLink(b);
                        ctx.Log($"ball unit: {tool}: hit {hit:x2} (type {Game.Memory.sprite_type[b]:x2})");
                    }
                    Game.Memory.link_position_mode = 0;
                }
                // PGANONUNIT=1: the game's hit test called on the state of a hammer blow (the hammer in hand, its hit box
                // valid, Link just below Ganon), Game.Rules.NoSword's Ganon rule off then on: what it returns and the damage given
                if (what == "ganon" && Game.Launch.Get("PGANONUNIT") == "1" && ht == 300)
                {
                    foreach (bool on in new[] { false, true })
                    {
                        Game.Rules.NoSword.HammerHurtsGanon = on;
                        Game.Memory.sprite_hit_timer[k] = 0;
                        Game.Memory.sprite_give_damage[k] = 0;
                        Game.Link.X = Triforge.ZeldaGame.Sprite.Sprite_GetX(k);
                        Game.Link.Y = Triforge.ZeldaGame.Sprite.Sprite_GetY(k) + 16;
                        Game.Memory.link_direction_facing = 0;
                        Game.Memory.link_item_in_hand = 2;
                        Game.Memory.player_oam_x_offset = 0xfe;
                        Game.Memory.player_oam_y_offset = 0xfe;
                        byte hit = Triforge.ZeldaGame.Sprite.Sprite_CheckDamageFromLink(k);
                        ctx.Log($"hammer ganon unit: rule {on}: hit {hit:x2} damage given {Game.Memory.sprite_give_damage[k]} type {Game.Memory.sprite_type[k]:x2}");
                    }
                }
                // Ganon put here by hand does not fight (no intro): the game's hit test of his AI is called for him
                if (what == "ganon" && (Game.Memory.link_item_in_hand & 10) != 0)
                {
                    var hb = default(Triforge.ZeldaGame.Sprite.SpriteHitBox);
                    Triforge.ZeldaGame.Sprite.Player_SetupActionHitBox(ref hb);
                    string pbox = $"{hb.r8_xhi:x2}{hb.r0_xlo:x2},{hb.r9_yhi:x2}{hb.r1_ylo:x2} {hb.r2}x{hb.r3}";
                    Triforge.ZeldaGame.Sprite.Sprite_SetupHitBox(k, ref hb);
                    if (ht < 400) ctx.Log($"hammer ganon t{ht}: link box {pbox} oam {Game.Memory.player_oam_x_offset:x2},{Game.Memory.player_oam_y_offset:x2} sprite box {hb.r10_spr_xhi:x2}{hb.r4_spr_xlo:x2},{hb.r11_spr_yhi:x2}{hb.r5_spr_ylo:x2} {hb.r6_spr_xsize}x{hb.r7_spr_ysize}");
                    if (Game.Memory.player_oam_y_offset != 0x80)
                    {
                        byte hit = Triforge.ZeldaGame.Sprite.Sprite_CheckDamageFromLink(k);
                        ctx.Log($"hammer ganon t{ht}: hit {hit:x2} give {Game.Memory.sprite_give_damage[k]} timer {Game.Memory.sprite_hit_timer[k]:x2} floor {Game.Memory.sprite_floor[k]}/{Game.Memory.link_is_on_lower_level}");
                    }
                }
                if (Game.Launch.Get("PHDBG") == "1" && ht < 300 && phase is >= 8 and < 36)
                    ctx.Log($"hammer dbg t{ht}: in hand {Game.Memory.link_item_in_hand:x2} oamy {Game.Memory.player_oam_y_offset:x2} facing {Game.Memory.link_direction_facing} " +
                            $"link {Game.Link.X:x} {Game.Link.Y:x} hit {Game.Memory.sprite_hit_timer[k]:x2} give {Game.Memory.sprite_give_damage[k]} floor {Game.Memory.sprite_floor[k]}/{Game.Memory.link_is_on_lower_level} state {Game.Memory.sprite_state[k]} flags3 {Game.Memory.sprite_flags3[k]:x2} defl {Game.Memory.sprite_defl_bits[k]:x2}");
                if (phase == 40)
                    ctx.Log($"hammer {what} t{ht}: sprite {Game.Memory.sprite_type[k]:x2} health {Game.Memory.sprite_health[k]} " +
                            $"barrier broken {(Game.Memory.save_ow_event_info[0x1b] & 0x40) != 0} nosword {Game.Rules.NoSword.HammerBreaksBarrier} bombos {Game.File[0x347]} sword {Game.File[0x359]}");
            });
        }
        // PDOORLOG=1: in a room, its doors' opened bits (dung_door_opened_incl_adjacent) logged every 300 frames.
        if (Game.Launch.Get("PDOORLOG") == "1")
        {
            int dl = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (Game.World.IsPlaying && Game.World.IsIndoors && ++dl % 300 == 0)
                    ctx.Log($"doors room {RoomNumbers.Now:x}: opened {Game.Memory.dung_door_opened_incl_adjacent:x4}");
            });
        }
        // PWARP=AA:X:Y (hex area, 16-pixel tiles): 60 frames after Link first walks outdoors, he is warped there.
        // PSHROOM=1: the Lost Woods' mushroom (the game's set-up) spawned by Link while he holds one, then after giving it
        // to the witch; whether it stays is logged (the MushroomOnce option keeps it away)
        if (Game.Launch.Get("PSHROOM") == "1")
        {
            int st = -1;
            Sprite tried = null;
            string triedWhen = null;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (st < 0 && Game.World.IsPlaying && !Game.World.IsIndoors) st = 0;
                if (st < 0) return;
                st++;
                if (tried != null && st % 10 == 5)   // a few frames on: still there?
                {
                    ctx.Log($"shroom: {triedWhen}: mushroom held {Game.Items[ItemId.Mushroom].Level}, still there {tried.Exists} state {(tried.Exists ? tried.State : -1)} slot {tried.Slot} type now {Game.Memory.sprite_type[tried.Slot]:x} raw state {Game.Memory.sprite_state[tried.Slot]}");
                    tried.Remove();
                    tried = null;
                }
                void Try(string when)
                {
                    tried = Game.Sprites[SpriteId.Mushroom].Spawn(Game.Link.X, Game.Link.Y - 32);
                    triedWhen = when;
                    ctx.Log($"shroom: {when}: spawned {tried != null}, state {tried?.State}, exists {tried?.Exists}");
                }
                if (st == 30) Game.World.ModWorlds.Warp(null, Game.World.Exits.Add(0x00, 30, 25), Facing.Up);   // the Lost Woods, below its place
                if (st == 300) { Game.Items[ItemId.Mushroom].Level = 0; Try("none held"); }
                if (st == 320) { Game.Items[ItemId.Mushroom].Level = 1; Try("held"); }
                if (st == 340) { Game.Items[ItemId.Mushroom].Level = 0; Game.World.Rooms[RoomId.PotionShop].Flags |= 0x80; Try("given to the witch"); }
                if (st == 360) { Game.World.Rooms[RoomId.PotionShop].Flags &= ~0x80; Game.Items[ItemId.Mushroom].Level = 2; Try("powder"); }
            });
        }
        // PACHSOUND=1: three achievements of the Probe unlocked once in play, 5 s apart (their cards then show 4 s each):
        // the default sound, the game's secret (0x1B), the Probe's beep.wav (the achievement sounds' test).
        if (Game.Launch.Get("PACHSOUND") == "1")
        {
            var sd = ctx.Achievements.Add("snd_default", "Default sound", "The engine's sound.");
            var sg = ctx.Achievements.Add("snd_game", "Game sound", "The game's secret found.");
            sg.Sound = AchievementSound.Game(SoundEffect.Secret);
            var sf = ctx.Achievements.Add("snd_file", "File sound", "The Probe's beep.wav.");
            sf.Sound = AchievementSound.Parse(ctx, "beep.wav");
            int at = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying) return;
                at++;
                if (at == 10) { Game.Sound.FadeOutMusic(); Game.Sound.PlayAmbient(AmbientSound.Stop); }
                var a = at == 200 ? sd : at == 500 ? sg : at == 800 ? sf : null;
                if (a != null) ctx.Log($"achsound: {a.Id} unlocked {a.Unlock()} sound {a.Sound?.ToString() ?? "default " + Game.Achievements.DefaultSound}");
            });
        }
        // PSFX="2:1b;1:2c;a:0f;...": the game's sound effects played one by one once in play (channel 1 or 2, a: the
        // ambient one), PSFXGAP frames apart (default 180), the music faded out first; each logged (to cut a recording).
        if (Game.Launch.Get("PSFX") is { Length: > 0 } sfxList)
        {
            var list = sfxList.Split(';', StringSplitOptions.RemoveEmptyEntries);
            int gap = int.TryParse(Game.Launch.Get("PSFXGAP"), out int g) ? g : 180;
            int st = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying)
                    return;
                st++;
                if (st == 10) { Game.Sound.FadeOutMusic(); Game.Sound.PlayAmbient(AmbientSound.Stop); }
                int i = (st - 120) / gap;
                if (st < 120 || (st - 120) % gap != 0 || i >= list.Length)
                    return;
                var e = list[i].Split(':');
                int id = Convert.ToInt32(e[1], 16);
                if (e[0] == "a") Game.Sound.PlayAmbient((AmbientSound)id);
                else Game.Sound.PlayEffect((SoundEffect)(int.Parse(e[0]) << 8 | id));
                ctx.Log($"sfx {i} {list[i]} at {st}");
            });
        }
        // PFLASH=1: in a room, a soldier put beside Link and kept flashing as if hit (the HD lights must not take its
        // flash colors for a flame).
        if (Game.Launch.Get("PFLASH") == "1")
        {
            int ft = 0;
            Sprite flash = null;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || !Game.World.IsIndoors || ++ft < 120)
                    return;
                if (flash == null)
                {
                    flash = Game.Sprites[SpriteId.BlueSwordSoldier].Spawn(Game.Link.X + 24, Game.Link.Y - 48);
                    ctx.Log($"flash: soldier spawned {flash != null}");
                }
                if (flash != null && flash.Exists)
                {
                    Game.Memory.sprite_hit_timer[flash.Slot] = 0x1f;
                    Game.Memory.sprite_health[flash.Slot] = 50;
                }
            });
        }
        if (Game.Launch.Get("PWARP") is { Length: > 0 } warp)
        {
            var w = warp.Split(':');
            int wt = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (wt < 0 && Game.World.IsPlaying && !Game.World.IsIndoors) wt = 0;
                if (wt >= 0 && wt++ == 60)
                    Game.World.ModWorlds.Warp(null, Convert.ToInt32(w[0], 16), int.Parse(w[1]), int.Parse(w[2]));
            });
        }
        // Live commands while someone plays: tp.txt in the Probe's folder, read every 20 frames of play, then deleted.
        // Commands separated by ';': ent:N (just below the overworld door of entrance N), room:RRRR (of the first
        // entrance leading to room RRRR), area:AA:X:Y (hex area, 16-pixel tiles), rupees:N, give:XX (Game.Link.Receive),
        // save:OOO=VV (a byte of the game file, hex), ram:XXX=VV (a byte of the RAM), free (Link held still by an item
        // received: let go). One command at a time, while Link is free to move (a warp in the middle of an item held
        // up leaves him frozen).
        string tpFile = ctx.PathOf("tp.txt");
        int tpt = 0;
        var tpQueue = new Queue<string>();
        int tpWait = 0, doorDx = 0, doorWait = 0;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (!Game.World.IsPlaying)
                return;
            if (++tpt % 20 == 0 && File.Exists(tpFile))
                try
                {
                    foreach (var c in File.ReadAllText(tpFile).Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        tpQueue.Enqueue(c);
                    File.Delete(tpFile);
                }
                catch (IOException) { }
            if (tpQueue.Count > 0 && tpQueue.Peek() == "free")
            {
                tpQueue.Dequeue();
                Game.Memory.flag_is_link_immobilized = 0;
                Game.Memory.link_pose_for_item = 0;
                Game.Memory.link_receiveitem_index = 0;
                ctx.Log("tp: free");
            }
            // door:N: Link moved onto the door's column once the warp is over (60 frames of play in the area)
            if (doorDx != 0 && Game.World.Module == GameModule.Overworld && Game.Memory.submodule_index == 0 && ++doorWait >= 60)
            {
                Game.Memory.link_x_coord += (ushort)doorDx;
                doorDx = doorWait = 0;
            }
            if (tpQueue.Count == 0 || Game.Memory.flag_is_link_immobilized != 0 || Game.Memory.link_pose_for_item != 0
                || (Game.World.Module != GameModule.Overworld && Game.World.Module != GameModule.Dungeon) || Game.Memory.submodule_index != 0)
                return;
            if (tpWait > 0) { tpWait--; return; }
            {
                var c = tpQueue.Dequeue();
                var a = c.Split(':');
                if (a[0] is "ent" or "room")
                {
                    int want = a[0] == "ent" ? int.Parse(a[1]) : Convert.ToInt32(a[1], 16);
                    var ids = Game.Data.Assets.Get("kOverworld_Entrance_Id");
                    for (int i = 0; i < ids.Length; i++)
                    {
                        int id = ids[i] | Triforge.ZeldaGame.RoomStore.DoorHi(i) << 8;   // (past 255: the high part kept apart)
                        if ((a[0] == "ent" ? id : (int)Game.World.Entrances.RoomOf((EntranceId)id)) != want) continue;
                        int area = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Area"), i * 2);
                        int pos = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Pos"), i * 2);
                        Game.World.ModWorlds.Warp(null, area, (pos & 0x7f) * 8 / 16, (pos >> 7) + 1);
                        ctx.Log($"tp: {c} -> entrance {id} area {area:x2}");
                        break;
                    }
                }
                else if (a[0] == "door")   // just below the door at place N of the door table
                {
                    int i = int.Parse(a[1]);
                    int area = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Area"), i * 2);
                    int pos = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Pos"), i * 2);
                    Game.World.ModWorlds.Warp(null, area, (pos & 0x7f) * 8 / 16, (pos >> 7) + 1);
                    doorDx = 8;   // (Link enters with his middle on the door: 8 pixels right of the tile, once there)
                    ctx.Log($"tp: door {i} -> entrance {Game.World.Entrances.DoorEntrance(i)} area {area:x2}");
                }
                else if (a[0] == "tilesearch")   // the game's areas using map16 tiles (hex, comma separated)
                {
                    foreach (var tt in a[1].Split(','))
                    {
                        int want = Convert.ToInt32(tt, 16);
                        var found = new List<string>();
                        for (int ar = 0; ar < 0x80; ar++)
                        {
                            int[,] m;
                            try { m = Game.World.Overworld.GameAreaMap((AreaId)ar); } catch { continue; }
                            var at = new List<string>();
                            for (int yy = 0; yy < m.GetLength(0); yy++)
                                for (int xx = 0; xx < m.GetLength(1); xx++)
                                    if (m[yy, xx] == want) at.Add($"{xx},{yy}");
                            if (at.Count > 0) found.Add($"{ar:x2}[{m.GetLength(1)}x{m.GetLength(0)}]:" + string.Join(" ", at.Take(8)));
                        }
                        ctx.Log($"tp: tile {want:x4} in " + string.Join(" ", found));
                    }
                }
                else if (a[0] == "tilepics")   // map16 tiles as the area shows them, raw RGBA 16 x 16 each, to tilepics.bin
                {
                    var ids = a[1].Split(',').Select(s => Convert.ToInt32(s, 16)).ToArray();
                    using var f = File.Create(ctx.PathOf("tilepics.bin"));
                    foreach (int id in ids)
                        foreach (uint px in Game.World.Overworld.Map16Picture(id).GetPixels())
                            f.Write(BitConverter.GetBytes(px));
                    ctx.Log($"tp: tilepics {ids.Length}");
                }
                else if (a[0] == "maptiles")   // the area's map16 tiles now: maptiles:X:Y:W:H (64 a row)
                {
                    int x0 = int.Parse(a[1]), y0 = int.Parse(a[2]), w = int.Parse(a[3]), h = int.Parse(a[4]);
                    for (int yy = y0; yy < y0 + h; yy++)
                        ctx.Log($"tp: row {yy}: " + string.Join(" ", Enumerable.Range(x0, w).Select(xx => $"{Game.Memory.Get_dung_bg2(yy * 64 + xx):x4}")));
                }
                else if (a[0] == "wait")   // the next command N frames of play later
                    tpWait = int.Parse(a[1]);
                else if (a[0] == "holes")   // the hole table: each hole's area, place and entrance
                {
                    var he = Game.Data.Assets.Get("kFallHole_Entrances");
                    var ha = Game.Data.Assets.Get("kFallHole_Area");
                    for (int i = 0; i < he.Length; i++)
                        ctx.Log($"tp: hole {i} area {BitConverter.ToUInt16(ha, i * 2):x2} entrance {he[i]:x2}");
                }
                else if (a[0] == "list")   // every overworld door: its entrance, room, area and tile
                {
                    var ids = Game.Data.Assets.Get("kOverworld_Entrance_Id");
                    for (int i = 0; i < ids.Length; i++)
                    {
                        int id = ids[i] | Triforge.ZeldaGame.RoomStore.DoorHi(i) << 8;
                        int area = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Area"), i * 2);
                        int pos = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Pos"), i * 2);
                        ctx.Log($"tp: door {i} entrance {id} room {Game.World.Entrances.RoomOf((EntranceId)id):x} area {area:x2} tile {(pos & 0x7f) * 8 / 16} {(pos >> 7) + 1}");
                    }
                }
                else if (a[0] == "secrets")   // a room's secrets now (decimal room)
                    ctx.Log($"tp: secrets {a[1]}: " + string.Join(" ", Game.World.Rooms[(RoomId)int.Parse(a[1])].Definition.Secrets.Select(x => $"({x.Position & 0xff},{x.Position >> 8},{x.Data})")));
                else if (a[0] == "area")
                    Game.World.ModWorlds.Warp(null, Convert.ToInt32(a[1], 16), int.Parse(a[2]), int.Parse(a[3]));
                else if (a[0] == "equip")   // the item on Y (a ItemId's name)
                    Game.Items[Enum.Parse<ItemId>(a[1])].Equip();
                else if (a[0] == "rupees")
                    Game.Link.Rupees = int.Parse(a[1]);
                else if (a[0] == "give")
                {
                    ctx.Log($"tp: give {a[1]}: {Game.Link.Receive((ReceiptId)(Convert.ToInt32(a[1], 16)))}");
                    tpWait = 30;   // (the item held up starts)
                }
                else if (a[0] == "save")
                {
                    var s = a[1].Split('=');
                    Game.File[Convert.ToInt32(s[0], 16)] = Convert.ToInt32(s[1], 16);
                }
                else if (a[0] == "ram")
                {
                    var s = a[1].Split('=');
                    Game.Memory.g_ram[Convert.ToInt32(s[0], 16)] = (byte)Convert.ToInt32(s[1], 16);
                }
                ctx.Log("tp: " + c);
            }
        });
        // PSAVELOG=359,35a: those bytes of the game file (Game.File offsets, hex) logged every 300 frames of play.
        if (Game.Launch.Get("PSAVELOG") is { Length: > 0 } saveLog)
        {
            var offsets = saveLog.Split(',').Select(o => Convert.ToInt32(o, 16)).ToArray();
            int sl = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (Game.World.IsPlaying && ++sl % 300 == 0)
                    ctx.Log($"save t{sl}: " + string.Join(" ", offsets.Select(o => $"{o:x}={Game.File[o]:x2}")));
            });
        }
        // PFUNC=1: the item functionality through the game's own functions (log "func ..."): at play frame 120 a
        // soldier hit by the boomerang / hookshot (its damage: 251-252 a stun), by an arrow then a silver one, the
        // powder on it (what it turns into), the prizes' replacement; then a red potion drunk from 1 heart of 20
        // (the health it stops at), then a green one from no magic.
        if (Game.Launch.Get("PFUNC") is { Length: > 0 })
        {
            int fnf = 0;
            Game.Events.Frame.Ended.Subscribe(_fa =>
            {
                if (!Game.World.IsPlaying && Game.Memory.main_module_index != 0x0e)
                    return;
                fnf++;
                if (fnf == 120)
                {
                    int Hit(Action<int> hit)
                    {
                        int k = Triforge.ZeldaGame.Sprite.Sprite_SpawnDynamically(0, 0x41, out Triforge.ZeldaGame.Sprite.SpriteSpawnInfo _si);
                        if (k < 0) return -1;
                        Game.Memory.sprite_give_damage[k] = 0;
                        hit(k);
                        int d = Game.Memory.sprite_give_damage[k], type = Game.Memory.sprite_type[k];
                        Game.Memory.sprite_state[k] = 0;
                        return d << 8 | type;
                    }
                    int boom = Hit(k => Triforge.ZeldaGame.Sprite.Ancilla_CheckDamageToSprite_preset(k, 0));
                    int hook = Hit(k => Triforge.ZeldaGame.Sprite.Ancilla_CheckDamageToSprite_preset(k, 7));
                    Game.Memory.link_item_bow = 2;
                    int arrow = Hit(k => Triforge.ZeldaGame.Ancilla.Ancilla_CheckDamageToSprite_aggressive(k, 9));
                    Game.Memory.link_item_bow = 4;
                    int silver = Hit(k => Triforge.ZeldaGame.Ancilla.Ancilla_CheckDamageToSprite_aggressive(k, 9));
                    int powder = Hit(k => Triforge.ZeldaGame.Sprite.Sprite_GiveDamage(k, 249, 0));
                    ctx.Log($"func boomerang dmg {boom >> 8}, hookshot dmg {hook >> 8}, arrow dmg {arrow >> 8}, silver dmg {silver >> 8}, " +
                            $"powder -> {powder & 0xff:x2}, prizes e0->{Triforge.ZeldaGame.GameHost.Items.Prize(0xe0):x2} e3->{Triforge.ZeldaGame.GameHost.Items.Prize(0xe3):x2}, " +
                            $"cape {string.Join(",", Triforge.ZeldaGame.GameHost.Items.CapeDepletion ?? new byte[0])}, byrna off {Triforge.ZeldaGame.GameHost.Items.ByrnaNoProtection}, " +
                            $"no fairy {Triforge.ZeldaGame.GameHost.Items.NoFairyCatching}, medallions {Triforge.ZeldaGame.GameHost.Items.MedallionsWithoutSword} " +
                            $"tablets {Triforge.ZeldaGame.GameHost.Items.TabletsWithHammer} hammer-Ganon {Triforge.ZeldaGame.GameHost.Items.HammerHurtsGanon}");
                    // a red potion drunk from one heart of twenty
                    Game.File[0x36c] = 0xa0;
                    Game.File[0x36d] = 8;
                    Game.Memory.saved_module_for_menu = Game.Memory.main_module_index;
                    Game.Memory.main_module_index = 0x0e;
                    Game.Memory.submodule_index = 4;
                }
                if (fnf == 500)
                {
                    ctx.Log($"func red potion: health {Game.File[0x36d]} of {Game.File[0x36c]} (module {Game.Memory.main_module_index:x})");
                    Game.Memory.link_magic_power = 0;
                    Game.Memory.saved_module_for_menu = Game.Memory.main_module_index;
                    Game.Memory.main_module_index = 0x0e;
                    Game.Memory.submodule_index = 8;
                }
                if (fnf == 800)
                    ctx.Log($"func green potion: magic {Game.Memory.link_magic_power:x2} (module {Game.Memory.main_module_index:x})");
            });
        }
        // PSECRETS=R,R (decimal rooms): each room's secrets (what its pots and bushes hide) logged as x y data, once a
        // game file plays (the mods' changes made)
        if (Game.Launch.Get("PSECRETS") is { Length: > 0 } secretRooms)
        {
            bool logged = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (logged || !Game.World.IsPlaying) return;
                logged = true;
                foreach (var r in secretRooms.Split(',').Select(int.Parse))
                {
                    var rd = Game.World.Rooms[(RoomId)r].Definition;
                    ctx.Log($"secrets {r}: " + string.Join(" ", rd.Secrets.Select(x => $"({x.Position & 0xff},{x.Position >> 8},{x.Data})")));
                    ctx.Log($"sprites {r}: gfx {rd.Header[3]} " + string.Join(" ", rd.Sprites.Select(x => $"({x.B0:x2},{x.B1:x2},{x.Type:x2})")));
                }
            });
        }
        // PLISTENT=RRRR,RRRR: the entrances leading to those rooms, logged at load ("entrance N -> room").
        if (Game.Launch.Get("PLISTENT") is { Length: > 0 } listRooms)
        {
            var rooms = listRooms.Split(',').Select(r => Convert.ToInt32(r, 16)).ToHashSet();
            for (int i = 0; i < Game.World.Entrances.Count; i++)
                if (rooms.Contains((int)(Game.World.Entrances.RoomOf((EntranceId)i))))
                    ctx.Log($"entrance {i} -> room {Game.World.Entrances.RoomOf((EntranceId)i):x}");
        }
        // PTEXT=MSG:FRAME[,MSG:FRAME...]: the game's message MSG (decimal) shown at that frame of play (Game.Texts.Show),
        // as a tile or a person would (a mod's text in its place shows instead).
        if (Game.Launch.Get("PTEXT") is { Length: > 0 } texts)
        {
            var shows = texts.Split(',').Select(s => s.Split(':')).Select(s => (int.Parse(s[0]), int.Parse(s[1]))).ToArray();
            int tf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying)
                    return;
                tf++;
                foreach (var (m, f) in shows)
                    if (f == tf)
                    {
                        Game.Texts[(MessageId)m].Show();
                        ctx.Log($"text {m} shown");
                    }
            });
        }
        // PTEXTRAW=MSG:FRAME[,MSG:FRAME...]: the game's message MSG (decimal, the C's numbers) at that frame of play,
        // straight into the game's text module (dialogue_message_index, Main_ShowTextMessage): any version's text,
        // whatever Game.Texts knows of it.
        if (Game.Launch.Get("PTEXTRAW") is { Length: > 0 } rawTexts)
        {
            var shows = rawTexts.Split(',').Select(s => s.Split(':')).Select(s => (int.Parse(s[0]), int.Parse(s[1]))).ToArray();
            int rf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying)
                    return;
                rf++;
                foreach (var (m, f) in shows)
                    if (f == rf)
                    {
                        Triforge.ZeldaGame.Ram.dialogue_message_index = (ushort)m;
                        Triforge.ZeldaGame.Misc.Main_ShowTextMessage();
                        ctx.Log($"raw text {m} shown");
                    }
            });
        }
        // PSTAND=1: at frame 200 of play, a heart piece at Link's left and a small key at his right, shown as another item
        // (Game.Items.Looks.Standing), on the ground and falling, and a heart piece as the game has it further left.
        if (Game.Launch.Has("PSTAND"))
        {
            int sf = 0;
            Game.Items.Looks.Standing = (s, r) => s.Sprite is { } lying && lying.X > Game.Link.X - 40 ? ReceiptId.Hookshot : null;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (Game.World.IsPlaying && ++sf == 200)
                {
                    Game.Sprites[SpriteId.HeartPiece].Spawn(Game.Link.X - 56, Game.Link.Y + 8);
                    Game.Sprites[SpriteId.HeartPiece].Spawn(Game.Link.X - 28, Game.Link.Y + 8);
                    Game.Sprites[SpriteId.SmallKey].Spawn(Game.Link.X + 28, Game.Link.Y + 8);
                }
            });
        }
        // PHUD=1 (die: Link dies at frame 260 of play): a part of the mod's own on the HUD (Game.Ui.Hud.AddPart), its word drawn in it, a square in HD around the
        // hearts (PlaceOf), items on L, R and X; where each part of the HUD shows is logged at frame 200 of play.
        if (Game.Launch.Get("PHUD") != null)
        {
            var part = Game.Ui.Hud.AddPart("Probe.Word", "The probe's word", 100, 60, 48, 12);
            var word = ModImage.Text("PROBE", 0xff20ffff, false);
            int hf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                part.Shown = Game.Graphics.IsHudShown;
                if (part.Shown)
                    Game.Graphics.DrawHud(word, 0, 100, 60);
                if (!Game.World.IsPlaying)
                    return;
                Triforge.ZeldaGame.Ram.g_ram[0x656] = 2;   // (X; L and R: the two bytes after)
                (Triforge.ZeldaGame.Ram.g_ram[0x657], Triforge.ZeldaGame.Ram.g_ram[0x658]) = (4, 11);
                if (++hf == 260 && Game.Launch.Get("PHUD") == "die")
                    Game.Link.Kill();
                if (hf == 200)
                {
                    foreach (HudPart p in Enum.GetValues<HudPart>())
                        ctx.Log($"hud: {p} {Game.Ui.Hud.PlaceOf(p)}");
                    ctx.Log($"hud: the mod's {part.Place}");
                }
            });
            Game.Ui.Hud.Add(p =>
            {
                var b = Game.Ui.Hud.PlaceOf(HudPart.Life);
                var (from, to) = (p.GamePoint(b.X, b.Y), p.GamePoint(b.Right, b.Bottom));
                p.Frame(new Microsoft.Xna.Framework.Rectangle((int)from.X, (int)from.Y, (int)(to.X - from.X), (int)(to.Y - from.Y)), Microsoft.Xna.Framework.Color.Cyan, 2);
            });
        }
        // PHUDMODS=1: what a mod draws on the HUD without a word about where the player may want it: a counter of three pictures
        // under the hearts, another from the free space before the hearts into them, a clock near the foot, two drawings in HD (a list at the left that grows, a line over Link's head that
        // follows him), a black veil. What of them the player can move, and where it shows, is logged at frame 200 of play and at its end.
        if (Game.Launch.Get("PHUDMODS") != null)
        {
            var digits = new[] { "7", "4", "2" }.Select(t => ModImage.Text(t, 0xff20ffff, false)).ToArray();
            var clock = ModImage.Text("12:34", 0xffffff20, false);
            int mf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (Game.World.IsPlaying)
                    mf++;
                if (!Game.Graphics.IsHudShown)
                    return;
                for (int i = 0; i < 3; i++)
                    Game.Graphics.DrawHud(digits[i], 0, 200 + i * 8, 44);
                for (int i = 0; i < 3; i++)
                    Game.Graphics.DrawHud(digits[i], 0, 146 + i * 10, 24);
                Game.Graphics.DrawHud(clock, 0, 108, 200);
                if (mf is 200 or 400)
                    LogHudPieces(ctx, mf);
            });
            Game.Ui.Hud.Add(p =>
            {
                float y = p.GamePoint(0, 80).Y;
                for (int i = 0; i < 1 + mf / 100 % 4; i++, y += 40 * p.S)
                {
                    p.Panel(new Microsoft.Xna.Framework.Rectangle((int)(p.GameView.X + 12 * p.S), (int)y, (int)(200 * p.S), (int)(36 * p.S)));
                    p.Text($"Line {i + 1}", p.GameView.X + 24 * p.S, y + 4 * p.S, Microsoft.Xna.Framework.Color.White);
                }
            });
            Game.Ui.Hud.Add(p =>
            {
                if (Game.World.IsPlaying)
                    p.TextCentered("Link", p.GamePoint(Game.Link.ScreenX + 8, 0).X, p.GamePoint(0, Game.Link.ScreenY - 12).Y, Microsoft.Xna.Framework.Color.Cyan);
            });
            Game.Ui.Hud.Add(p => p.Fill(new Microsoft.Xna.Framework.Rectangle(0, 0, p.Width, p.Height), Microsoft.Xna.Framework.Color.Black * 0.15f));
        }
        // PFLOORSHOW=FRAME:FLOOR[,FRAME:FLOOR...]: at that frame of play, the dungeon floor FLOOR (signed) as the floor
        // indicator shows it (dung_cur_floor, hud_floor_changed_timer = 1): the indicator of each version checked.
        if (Game.Launch.Get("PFLOORSHOW") is { Length: > 0 } floors)
        {
            var shows = floors.Split(',').Select(s => s.Split(':')).Select(s => (int.Parse(s[0]), int.Parse(s[1]))).ToArray();
            int ff = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying)
                    return;
                ff++;
                foreach (var (f, fl) in shows)
                    if (f == ff)
                    {
                        Game.Memory.dung_cur_floor = (byte)(sbyte)fl;
                        Game.Memory.hud_floor_changed_timer = 1;
                        ctx.Log($"floor {fl} shown");
                    }
            });
        }
        // PFINDSPRITE=61: the game's rooms whose sprites hold that type (hex), logged once at load ("find sprite 61: rooms ...").
        if (Game.Launch.Get("PFINDSPRITE") is { Length: > 0 } findSprite)
        {
            int type = Convert.ToInt32(findSprite, 16);
            var rooms = Enumerable.Range(0, 0x128).Where(r => Game.World.Rooms[(RoomId)r].Definition.Sprites.Any(s => s.Type == type)).Select(r => r.ToString("X3"));
            ctx.Log($"find sprite {type:X2}: rooms {string.Join(" ", rooms)}");
        }
        // PSAVESET=37e=02,366=40: those bytes of the game file (Game.File offsets and values, hex) set at the first frame
        // of play (a game file in a given state: keys, items...).
        if (Game.Launch.Get("PSAVESET") is { Length: > 0 } saveSet)
        {
            // ("rXXX=VV": a byte of the RAM instead, e.g. r202 the item on Y)
            var sets = saveSet.Split(',').Select(s => s.Split('=')).Select(s => (s[0], Convert.ToInt32(s[1], 16))).ToArray();
            int ss = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (Game.World.IsPlaying && ++ss == 1)
                {
                    foreach (var (o, v) in sets)
                        if (o.StartsWith("r"))
                            Game.Memory.g_ram[Convert.ToInt32(o[1..], 16)] = (byte)v;
                        else
                            Game.File[Convert.ToInt32(o, 16)] = v;
                    ctx.Log("save set: " + saveSet);
                }
            });
        }
        // PRAMAT=N:642=01,...: those bytes of the RAM (hex) set N frames after the first frame of play (a switch pulled
        // without walking to it: 642 the water gate of the swamp's dam, room 10B).
        // Several moments: N:...;M:...
        foreach (var ramAt in (Game.Launch.Get("PRAMAT") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int colon = ramAt.IndexOf(':'), when = int.Parse(ramAt[..colon]), ra = 0;
            var bytes = ramAt[(colon + 1)..].Split(',').Select(s => s.Split('=')).Select(s => (Convert.ToInt32(s[0], 16), (byte)Convert.ToInt32(s[1], 16))).ToArray();
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if ((ra > 0 || Game.World.IsPlaying) && ++ra == when)
                {
                    foreach (var (at, v) in bytes)
                        Game.Memory.g_ram[at] = v;
                    ctx.Log("ram set: " + ramAt);
                }
            });
        }
        // PGANON=hex crystal bits (with PROBE=room:0000 and PENEMIES=1): in Ganon's room, Link's crystals are set and
        // Ganon is hit by a sword beam now and then (Sprite.Hurt, the game's damage path); his health is logged.
        if (Game.Launch.Get("PGANON") is { Length: > 0 } ganonCrystals)
        {
            int gn = 0, gl = 0;
            Game.Events.Player.Damaging.Subscribe(a => a.Cancel = true);   // Link lives through the test
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (Game.World.IsIndoors && ++gl % 120 == 0)
                    ctx.Log($"ganon room {RoomNumbers.Now:x} module {(int)Game.World.Module:x} sprites {string.Join(" ", Game.Actors.ModSprites.Where(s => s.Slot < 16).Select(s => ((int)s.GameType).ToString("x2")))}");
                if (!Game.World.IsPlaying || !Game.World.IsIndoors || RoomNumbers.Now != 0x00 || gn > 3000) return;
                if (gn++ == 0)
                {
                    Game.File[0x37a] = Convert.ToInt32(ganonCrystals, 16);
                    // PGANONSET=374=07,3c5=03: more of the game file's bytes set (pendants, story step...)
                    foreach (var set in (Game.Launch.Get("PGANONSET") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                        Game.File[Convert.ToInt32(set.Split('=')[0], 16)] = Convert.ToInt32(set.Split('=')[1], 16);
                }
                // Ganon only comes with his cutscene from the pyramid's hole: put him in the room the game's way
                if (gn == 60 && !Game.Actors.Sprites.Any(s => s.Slot < 16 && (int)s.GameType is 0xd6 or 0xd7))
                {
                    int j = Triforge.ZeldaGame.Sprite.Sprite_SpawnDynamically(0, 0xd6, out Triforge.ZeldaGame.Sprite.SpriteSpawnInfo _);
                    if (j >= 0)
                    {
                        Triforge.ZeldaGame.Sprite.Sprite_SetX(j, (ushort)Game.Link.X);
                        Triforge.ZeldaGame.Sprite.Sprite_SetY(j, (ushort)(Game.Link.Y - 40));
                        ctx.Log($"ganon spawned in slot {j}, health {Game.Memory.sprite_health[j]}");
                    }
                }
                for (int i = 0; i < 16; i++)
                    if (Game.Memory.sprite_state[i] != 0 && Game.Memory.sprite_type[i] is 0xd6 or 0xd7)
                    {
                        // a hit as the game deals it: the damage given, then the hit timer (applied when it reaches 24)
                        if (gn % 90 == 0) { Game.Memory.sprite_give_damage[i] = 8; Game.Memory.sprite_hit_timer[i] = 32; }
                        if (gn % 90 == 45) ctx.Log($"ganon t{gn}: crystals {Game.File[0x37a]:x2} slot {i} state {Game.Memory.sprite_state[i]} health {Game.Memory.sprite_health[i]}");
                    }
                if (gn % 300 == 61) ctx.Log($"ganon t{gn}: slot 15 state {Game.Memory.sprite_state[15]} type {Game.Memory.sprite_type[15]:x2}");
            });
        }
        // PROBE=doorlist: every overworld door: its area, tile, entrance and the room it leads to.
        if (p == "doorlist")
        {
            var ids = Game.Data.Assets.Get("kOverworld_Entrance_Id");
            for (int i = 0; i < ids.Length; i++)
            {
                int area = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Area"), i * 2);
                int pos = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Pos"), i * 2);
                ctx.Log($"doorlist: area {area:x2} tile {(pos & 0x7f) * 8 / 16} {pos >> 7} entrance {ids[i]} room {Game.World.Entrances.RoomOf((EntranceId)ids[i]):x3}");
            }
        }
        // PROBE=fight:MOD.TYPE,MOD.TYPE,... (with PENEMIES=1, PSCRIPT="20-135:32" to walk out; PFIGHT=N monsters in
        // all, default 6): a fight played by a pilot, for videos. Once outdoors, the monsters come in turn, two at a time,
        // around Link (40-70 pixels away, never on him); Link lines up with the nearest, walks to the sword's reach,
        // strikes, steps back, and now and then charges a spin attack when two are close; between them and at the
        // end he walks over the spoils left on the ground. He takes no damage (no knockback, no blinking).
        if (p.StartsWith("fight:"))
        {
            var kinds = p[6..].Split(',');
            int total = int.TryParse(Game.Launch.Get("PFIGHT"), out int pfN) ? pfN : 6;
            int ft = -1, spawned = 0, back = 0, swing = 0, spin = 0, cool = 0, hx = 0, hy = 0;   // (hx, hy: where the fight is, Link kept near)
            var rng = new Random(7);
            Game.Events.Player.Damaging.Subscribe(d => d.Cancel = true);
            Sprite[] Foes() => Game.Actors.Sprites.Where(s => s.IsActive && s.ModType != null && s.ModType.Id != "Loot" && s.ModType.Id != "BombBlast"
                                                            && Math.Abs(s.X + 8 - hx) < 110 && Math.Abs(s.Y + 8 - hy) < 90).ToArray();
            int aim = 0, tx = 0;
            Buttons aimDir = 0;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (ft < 0 && Game.World.IsPlaying && !Game.World.IsIndoors && Game.Controls.Held == 0) ft = 0;
                if (ft > 60 && !Game.World.IsPlaying && (int)Game.World.Module == 0x0e && Game.Memory.submodule_index == 2)
                {   // a text (the first spoils' words): read, then closed
                    if (++tx % 70 >= 66) e.Held |= Buttons.A;
                    return;
                }
                if (ft < 0 || !Game.World.IsPlaying) return;
                ft++;
                if (ft < 60) return;
                if (ft == 60) (hx, hy) = (Game.Link.X + 8, Game.Link.Y + 12);
                var foes = Foes();
                if (ft % 120 == 0) ctx.Log($"fight t{ft}: spawned {spawned}/{total} foes {string.Join(" ", foes.Select(f => $"{f.ModType.Id}@{f.X - Game.Link.X},{f.Y - Game.Link.Y}:{f.Health}"))} loot {Game.Actors.Sprites.Count(s => s.Exists && s.ModType?.Id == "Loot")}");
                // the next ones come in
                if (spawned < total && foes.Length < (spawned < 3 ? 1 : 2) && ft % 50 == 0)   // one at a time first, then two
                {
                    double a = rng.NextDouble() * Math.PI * 2; int r = 48 + rng.Next(24);
                    var ty = Game.ModTypes.Find(kinds[spawned % kinds.Length]);
                    if (ty?.Spawn(hx - 8 + (int)(Math.Cos(a) * r), hy - 12 + (int)(Math.Sin(a) * r * 0.8)) != null) spawned++;
                }
                int lx = Game.Link.X + 8, ly = Game.Link.Y + 12;
                Buttons Toward(int dx, int dy) => Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? Buttons.Right : Buttons.Left) : (dy > 0 ? Buttons.Down : Buttons.Up);
                if (spin > 0)   // the spin attack: B held, released when charged
                {
                    spin--;
                    if (spin > 0) e.Held |= Buttons.B;
                    return;
                }
                if (aim > 0) { aim--; e.Held |= aimDir; if (aim == 0) swing = 14; return; }   // turned toward it, then the blow
                if (swing > 0) { swing--; if (swing > 8) e.Held |= Buttons.B; return; }
                if (back > 0) { back--; e.Held |= back > 0 && foes.Length > 0 ? Toward(lx - foes.OrderBy(f => f.DistanceTo(lx, ly)).First().X - 8, ly - foes.OrderBy(f => f.DistanceTo(lx, ly)).First().Y - 8) : 0; return; }
                if (cool > 0) cool--;
                if (foes.Length > 0)
                {
                    var f = foes.OrderBy(s => s.DistanceTo(lx, ly)).First();
                    int dx = f.X + 8 - lx, dy = f.Y + 8 - ly, d = (int)Math.Sqrt(dx * dx + dy * dy);
                    if (foes.Count(s => s.DistanceTo(lx, ly) < 40) >= 2 && cool == 0 && rng.Next(3) == 0) { spin = 75; cool = 200; return; }
                    if (d < 14) { e.Held |= Toward(-dx, -dy); return; }   // too close: a step back first
                    if (d < 28 && cool == 0) { aimDir = Toward(dx, dy); aim = 3; back = 8; cool = 24; return; }   // face it, strike, step back
                    // line up on the shorter axis, then walk in
                    if (Math.Abs(dx) > Math.Abs(dy)) e.Held |= Math.Abs(dy) > 6 ? (dy > 0 ? Buttons.Down : Buttons.Up) : (dx > 0 ? Buttons.Right : Buttons.Left);
                    else e.Held |= Math.Abs(dx) > 6 ? (dx > 0 ? Buttons.Right : Buttons.Left) : (dy > 0 ? Buttons.Down : Buttons.Up);
                    if (d < 28) e.Held &= ~(Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right);   // (waiting to strike again)
                    return;
                }
                // the spoils left on the ground: walk over each (near the fight's place), else back to it
                var loot = Game.Actors.Sprites.Where(s => s.Exists && s.ModType?.Id == "Loot" && s.Z == 0 && Math.Abs(s.X + 8 - hx) < 90 && Math.Abs(s.Y + 8 - hy) < 80)
                                              .OrderBy(s => s.DistanceTo(lx, ly)).FirstOrDefault();
                if (loot == null && (Math.Abs(lx - hx) > 6 || Math.Abs(ly - hy) > 6))
                {
                    if (Math.Abs(lx - hx) > 6) e.Held |= lx < hx ? Buttons.Right : Buttons.Left;
                    if (Math.Abs(ly - hy) > 6) e.Held |= ly < hy ? Buttons.Down : Buttons.Up;
                }
                if (loot != null)
                {
                    int dx = loot.X + 8 - lx, dy = loot.Y + 8 - ly;
                    if (Math.Abs(dx) > 3) e.Held |= dx > 0 ? Buttons.Right : Buttons.Left;
                    if (Math.Abs(dy) > 3) e.Held |= dy > 0 ? Buttons.Down : Buttons.Up;
                }
            });
        }
        // PROBE=spawn:TT (hex, with PENEMIES=1 and PSCRIPT="20-135:32" to walk out): once outdoors, one game sprite of
        // type TT put 80 pixels below Link, again whenever none of that type is left (a monster to look at, alone).
        if (p.StartsWith("spawn:"))
        {
            string what = p[6..];   // hex: a game sprite type; else a mod's type (MOD.TYPE)
            bool game = int.TryParse(what, System.Globalization.NumberStyles.HexNumber, null, out int type);
            int st = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (st < 0 && Game.World.IsPlaying && !Game.World.IsIndoors) st = 0;
                if (st < 0 || ++st % 60 != 30) return;
                if (game ? Game.Actors.Sprites.Any(s => s.ModType == null && Game.Memory.sprite_type[s.Slot] == type)
                         : Game.Actors.Sprites.Any(s => s.ModType?.FullId == what)) return;
                bool ok = game ? Game.Sprites[(SpriteId)type].Spawn(Game.Link.X, Game.Link.Y + 80) != null
                               : Game.ModTypes.Find(what)?.Spawn(Game.Link.X + 48, Game.Link.Y + 64) != null;
                ctx.Log($"spawn {what}: {ok}");
            });
        }
        // PROBE=ppudump:N: at game frame N of play, the PPU's VRAM, CGRAM and sprite tile bases written to ppu_vram.bin,
        // ppu_cgram.bin and ppu_obj.txt in the Probe's folder (to draw the game's own tiles outside it).
        if (p.StartsWith("ppudump:"))
        {
            int at = int.Parse(p[8..]), dumpT = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || ++dumpT != at) return;
                var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                var vb = new byte[ppu.vram.Length * 2]; Buffer.BlockCopy(ppu.vram, 0, vb, 0, vb.Length);
                var cb = new byte[ppu.cgram.Length * 2]; Buffer.BlockCopy(ppu.cgram, 0, cb, 0, cb.Length);
                File.WriteAllBytes(ctx.PathOf("ppu_vram.bin"), vb);
                File.WriteAllBytes(ctx.PathOf("ppu_cgram.bin"), cb);
                File.WriteAllText(ctx.PathOf("ppu_obj.txt"), $"{ppu.objTileAdr1} {ppu.objTileAdr2} {ppu.objSize}");
                ctx.Log($"ppudump at {dumpT}: room {RoomNumbers.Now:x} area {Game.World.Area:x}");
            });
        }
        // PROBE=itemsheet (with PSCRIPT="20-135:32" to walk out): once outdoors, Link gets bottles, bow, bombs and the
        // Book; the item menu's and HUD's pictures and the held-up ones are saved (icons/*.raw: width, height, RGBA),
        // then he shoots arrows four ways, silver ones, drops a bomb and the bomb and arrow pickups are put by him;
        // every frame of that, the PPU's OAM, CGRAM and sprite tile bases (dump/fNNNNN.bin) and its VRAM when it changed
        // (dump/vNNN.bin). The phases are logged (o counts frames from outdoors).
        if (p == "itemsheet")
        {
            int o = -1, vramN = -1; ulong vramHash = 0;
            string dir = ctx.PathOf("dump"), icons = ctx.PathOf("icons");
            Directory.CreateDirectory(dir); Directory.CreateDirectory(icons);
            void SaveIcon(string name, ModImage im)
            {
                if (im == null) { ctx.Log($"itemsheet: no {name}"); return; }
                var px = im.GetPixels();
                using var bw = new BinaryWriter(File.Create(Path.Combine(icons, name + ".raw")));
                bw.Write(im.Width); bw.Write(im.Height);
                foreach (var c in px) bw.Write(c);
            }
            ModImage FromData(ItemId item, int level) => (ModImage)typeof(ItemRegistry).GetMethod("IconFromData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
                new[] { typeof(ItemId), typeof(int) })!.Invoke(Game.Items, new object[] { item, level });
            var dirs = new[] { Buttons.Up, Buttons.Down, Buttons.Left, Buttons.Right };
            // the shots: 4 normal, 4 silver, each 100 frames from o = 100
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (o < 0 && Game.World.IsPlaying && !Game.World.IsIndoors) o = 0;
                if (o < 0) return;
                o++;
                if (o == 2)
                {
                    Game.File[0x340] = 2; Game.File[0x377] = 30; Game.File[0x343] = 10; Game.File[0x34e] = 1;
                    Game.File[0x35c] = 2; Game.File[0x35d] = 3; Game.File[0x35e] = 4; Game.File[0x35f] = 5; Game.File[0x34f] = 1;
                }
                if (o == 4)
                {
                    foreach (var (n, lv) in new[] { ("empty", 2), ("red", 3), ("green", 4), ("blue", 5) })
                        SaveIcon("menu_bottle_" + n, FromData(ItemId.Bottle, lv));
                    for (int lv = 1; lv <= 4; lv++) SaveIcon("menu_bow_" + lv, FromData(ItemId.Bow, lv));
                    SaveIcon("menu_bombs", FromData(ItemId.Bombs, 1));
                    SaveIcon("menu_book", FromData(ItemId.Book, 1));
                    SaveIcon("hud_bomb", Game.Items.BombIcon);
                    SaveIcon("hud_arrow", Game.Items.ArrowIcon);
                    foreach (var r in new[] { ReceiptId.Bottle, ReceiptId.BottleWithRedPotion, ReceiptId.BottleWithGreenPotion, ReceiptId.BottleWithBluePotion,
                                 ReceiptId.RedPotion, ReceiptId.GreenPotion, ReceiptId.BluePotion, ReceiptId.Bomb, ReceiptId.ThreeBombs, ReceiptId.TenBombs,
                                 ReceiptId.Bow, ReceiptId.BowAndArrows, ReceiptId.BowAndSilverArrows, ReceiptId.Arrow, ReceiptId.TenArrows, ReceiptId.BookOfMudora })
                        SaveIcon("held_" + r, Game.Items.ReceiptIcon(r));
                    Game.File[0x340] = 4;
                    SaveIcon("hud_arrow_silver", Game.Items.ArrowIcon);
                    Game.File[0x340] = 2;
                    Game.Items[ItemId.Bow].Equip();
                }
                if (o >= 10 && o < 40) e.Held |= Buttons.Down;   // away from the house's door
                int s = o - 100;
                if (s >= 0 && s < 800)
                {
                    int shot = s / 100, f = s % 100;
                    if (f == 0) for (int k = 0; k < 10; k++) if (Game.Memory.ancilla_type[k] is 9 or 10) Game.Memory.ancilla_type[k] = 0;   // the last arrow, flying on
                    if (f == 0) { Game.File[0x340] = shot < 4 ? 2 : 4; Game.File[0x377] = 30; ctx.Log($"itemsheet: phase {(shot < 4 ? "arrow" : "silver")}_{dirs[shot % 4]} {o}-{o + 99}"); }
                    if (f < 8 && shot % 4 != 1) e.Held |= dirs[shot % 4];
                    if (f >= 12 && f < 15) e.Held |= Buttons.Y;
                    if (f < 15 && shot % 4 == 1) Game.Memory.link_direction_facing = 2;   // (he would not turn down there)
                    if (shot % 4 == 1 && f < 20) ctx.Log($"itemsheet: down f{f} facing {Game.Memory.link_direction_facing} held {e.Held} link {Game.Link.X:x},{Game.Link.Y:x} state {Game.Memory.link_player_handler_state}");
                }
                if (o == 900) { Game.Items[ItemId.Bombs].Equip(); Game.File[0x343] = 10; ctx.Log($"itemsheet: phase bomb {o + 10}-{o + 279}"); }
                if (o >= 910 && o < 913) e.Held |= Buttons.Y;
                if (o >= 925 && o < 985) e.Held |= Buttons.Left;   // away from the blast
                if (o >= 1190 && o < 1250) e.Held |= Buttons.Right;   // back
                if (o == 1260)
                {
                    ctx.Log($"itemsheet: phase drops {o}-{o + 59}");
                    int[] t = { 0xdc, 0xdd, 0xde, 0xe1, 0xe2 };
                    for (int i = 0; i < t.Length; i++)
                        ctx.Log($"itemsheet: drop {t[i]:x2} {(Game.Sprites[(SpriteId)t[i]].Spawn(Game.Link.X - 48 + i * 24, Game.Link.Y + 40) != null)}");
                }
                if (o > 1260 && o < 1430)   // (spawned outdoors, they start hidden as under a rock)
                    for (int k = 0; k < 16; k++)
                        if (Game.Memory.sprite_state[k] != 0 && Game.Memory.sprite_type[k] is >= 0xdc and <= 0xe2) Game.Memory.sprite_E[k] = 0;
                if (o > 1260 && o < 1320 && o % 10 == 1)
                    ctx.Log($"itemsheet: o{o} " + string.Join(" ", Enumerable.Range(0, 16).Where(k => Game.Memory.sprite_state[k] != 0).Select(k => $"{k}:{Game.Memory.sprite_type[k]:x2}/{Game.Memory.sprite_state[k]:x}@{Game.Memory.sprite_x_lo[k] | Game.Memory.sprite_x_hi[k] << 8:x},{Game.Memory.sprite_y_lo[k] | Game.Memory.sprite_y_hi[k] << 8:x}")) + $" link {Game.Link.X:x},{Game.Link.Y:x}");
                if (o == 1330 && o > 0) { ctx.Log($"itemsheet: phase enemyarrow {o}-{o + 89}"); ctx.Log($"itemsheet: arrow {Game.Sprites[SpriteId.Arrow].Spawn(Game.Link.X + 56, Game.Link.Y - 24) != null}"); }
                if (o == 1430) ctx.Log("itemsheet: done");
            });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (o < 90 || o > 1430) return;
                var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                ulong h = 1469598103934665603UL;
                foreach (var w in ppu.vram) h = (h ^ w) * 1099511628211UL;
                if (h != vramHash || vramN < 0)
                {
                    vramHash = h; vramN++;
                    var vb = new byte[ppu.vram.Length * 2]; Buffer.BlockCopy(ppu.vram, 0, vb, 0, vb.Length);
                    File.WriteAllBytes(Path.Combine(dir, $"v{vramN:d3}.bin"), vb);
                }
                using var bw = new BinaryWriter(File.Create(Path.Combine(dir, $"f{o:d5}.bin")));
                foreach (var w in ppu.oam) bw.Write(w);
                foreach (var w in ppu.cgram) bw.Write(w);
                bw.Write(ppu.objTileAdr1); bw.Write(ppu.objTileAdr2); bw.Write(ppu.objSize); bw.Write((ushort)vramN);
                bw.Write((ushort)Game.Link.X); bw.Write((ushort)Game.Link.Y); bw.Write((ushort)Game.Camera.X); bw.Write((ushort)Game.Camera.Y);
            });
        }
        // PROBE=door:RRRR (with PSCRIPT="20-135:32" to walk out): once outdoors, Link is warped just below the
        // overworld door leading to room RRRR, then walks up into it (the game's own way in: Overworld_UseEntrance).
        if (p.StartsWith("door:"))
        {
            int room = Convert.ToInt32(p[5..], 16), dt = -1;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (dt < 0 && Game.World.IsPlaying && !Game.World.IsIndoors)
                {
                    dt = 0;
                    var ids = Game.Data.Assets.Get("kOverworld_Entrance_Id");
                    for (int i = 0; i < ids.Length; i++)
                    {
                        if ((int)Game.World.Entrances.RoomOf((EntranceId)ids[i]) != room) continue;
                        int area = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Area"), i * 2);
                        int pos = BitConverter.ToUInt16(Game.Data.Assets.Get("kOverworld_Entrance_Pos"), i * 2);
                        int tx = (pos & 0x7f) * 8 / 16, ty = (pos >> 7);
                        ctx.Log($"door: entrance {ids[i]} area {area:x2} tile {tx} {ty}");
                        Game.World.ModWorlds.Warp(null, area, tx + (int.TryParse(Game.Launch.Get("PDOORDX"), out int ddx) ? ddx : 0), ty + 1);   // PDOORDX: tiles to the right
                        break;
                    }
                }
                if (dt == 100 && int.TryParse(Game.Launch.Get("PDOORPX"), out int dpx)) Game.Link.X += dpx;   // PDOORPX: pixels to the right
                if (dt >= 0 && dt++ is > 120 and < 180) e.Held |= Buttons.Up;
            });
        }
        // PROBE=touch:RRRR:X:Y (with room:RRRR to get there): once Link walks in room RRRR (hex), he is put below the
        // sprite at 16-pixel tile (X, Y) of the room's sprite list, walks up into it and presses A now and then (to
        // read what it says); items received and the story progress (0x3C5) are logged.
        if (p.StartsWith("room:") && Game.Launch.Get("PTOUCH") is { Length: > 0 } touch)
        {
            var a = touch.Split(':');
            int room = Convert.ToInt32(p[5..], 16), tx = int.Parse(a[0]), ty = int.Parse(a[1]), ct = -1;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (ct < 0 && Game.World.IsPlaying && Game.World.IsIndoors && RoomNumbers.Now == room) ct = 0;
                if (ct < 0 || ct > 900) return;
                if (ct < 90 && Game.Memory.link_player_handler_state != 0) return;   // landing after a drop
                if (ct == 0) { Game.Link.X = Game.World.Rooms[(RoomId)room].WorldX(tx * 16); Game.Link.Y = Game.World.Rooms[(RoomId)room].WorldY(ty * 16 + 28); }
                if (ct == 1) Game.Memory.link_is_on_lower_level = (byte)(Game.Launch.Get("PFLOOR") == "1" ? 1 : Game.Memory.link_is_on_lower_level);
                var dir = Game.Launch.Get("PDIR") switch { "left" => Buttons.Left, "right" => Buttons.Right, "down" => Buttons.Down, _ => Buttons.Up };
                int walk = int.TryParse(Game.Launch.Get("PWALK"), out int w) ? w : 30;
                if (ct >= 10 && ct < 10 + walk) e.Held |= dir;
                if (ct >= 20 + walk && ct % 40 < 3) e.Held |= Buttons.A;
                if (ct == 5)
                    for (int i = 0; i < 16; i++)
                        if (Game.Memory.sprite_state[i] != 0)
                            ctx.Log($"sprite {i}: type {Game.Memory.sprite_type[i]:x2} at {Triforge.ZeldaGame.Sprite.Sprite_GetX(i):x} {Triforge.ZeldaGame.Sprite.Sprite_GetY(i):x} floor {Game.Memory.sprite_floor[i]} (link {Game.Link.Floor})");
                if (ct % 150 == 0) ctx.Log($"touch {ct}: progress {Game.File[0x3c5]} flags {Game.File[0x3c6]:x2} sword {Game.File[0x359]} link {Game.Link.X:x} {Game.Link.Y:x}");
                ct++;
            });
            Game.Events.Player.ItemReceived.Subscribe(e => ctx.Log($"received item 0x{(int)e.Item:x2} in room {RoomNumbers.Now:x}"));
        }
        // PBRIDGE=DX:DY[:F] (with room:0062 and PENEMIES=1): once Link walks in the room, he is put DX, DY further on its lower
        // level, and a soldier of an extra sprite slot (past the game's 16) over him on the floor F (0 up, the default): on
        // a walkway Link passes under, the soldier must be whole and Link hidden.
        if (Game.Launch.Get("PBRIDGE") is { Length: > 0 } bridge)
        {
            var a = Array.ConvertAll(bridge.Split(':'), int.Parse);
            int bt = -1, slot = -1, x = 0, y = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (bt < 0 && Game.World.IsPlaying && Game.World.IsIndoors && $"room:{RoomNumbers.Now:X4}" == p.ToUpperInvariant().Replace("ROOM", "room") && Game.Memory.link_player_handler_state == 0) bt = 0;
                if (bt < 0) return;
                if (bt++ == 0)
                {
                    (x, y) = (Game.Link.X + a[0], Game.Link.Y + a[1]);
                    for (int i = 0; i < 40 && slot < 16; i++)
                        slot = Game.Sprites[SpriteId.BlueSwordSoldier].Spawn(x, y)?.Slot ?? slot;
                    for (int k = 0; k < 16; k++) Triforge.ZeldaGame.Ram.sprite_state[k] = 0;
                    ctx.Log($"bridge: Link at {x:x} {y:x}, soldier in slot {slot}, sort {Game.Memory.sort_sprites_setting}");
                }
                (Game.Link.X, Game.Link.Y) = (x, y);
                Game.Memory.link_is_on_lower_level = Game.Memory.link_is_on_lower_level_mirror = 1;
                if (slot < 16) return;
                Triforge.ZeldaGame.Sprite.Sprite_SetX(slot, (ushort)x);
                Triforge.ZeldaGame.Sprite.Sprite_SetY(slot, (ushort)(y - 2));
                Triforge.ZeldaGame.Ram.sprite_floor[slot] = (byte)(a.Length > 2 ? a[2] : 0);
            });
        }
        // PLAYERS=1 (walk: Link goes right, left, up and down by himself, through the walls): each game frame the camera moves, where BG1 and BG2 stand in the picture (scroll + the wide camera's shift),
        // in the game's frame: a far layer goes at its part of the ground's speed, and stands still with it.
        if (Game.Launch.Get("PLAYERS") is "1" or "walk")
        {
            var last = (0, 0, 0, 0);
            int lt = 0;
            string start = p.Split(':')[0];
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (Game.Launch.Get("PLAYERS") != "walk" || !Game.World.IsPlaying) return;
                bool there = start == "room" ? Game.World.IsIndoors && $"room:{RoomNumbers.Now:x4}" == p.ToLowerInvariant()
                    : !Game.World.IsIndoors && (int)Game.Memory.overworld_screen_index == Convert.ToInt32(p.Split(':')[1], 16);
                if (!there && lt == 0 || Game.Memory.submodule_index != 0) return;
                lt++;
                Game.Memory.cheatWalkThroughWalls = 1;
                if (lt < 60) return;
                e.Held = (lt - 60) switch { < 60 => start == "room" ? Buttons.Up : Buttons.None, < 160 => Buttons.Right, < 360 => Buttons.Left, < 460 => Buttons.Right, < 520 => Buttons.Up, < 580 => Buttons.Down, _ => Buttons.None };
            });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                var at = (Triforge.ZeldaGame.Ram.BG1HOFS_copy2 + ppu.bg1ShiftX, Triforge.ZeldaGame.Ram.BG2HOFS_copy2 + ppu.viewShiftX,
                          Triforge.ZeldaGame.Ram.BG1VOFS_copy2 - ppu.bg1ShiftY, Triforge.ZeldaGame.Ram.BG2VOFS_copy2 - ppu.viewShiftY);
                if (!Game.World.IsPlaying || Game.Launch.Get("PLAYERS") == "1" && at == last) return;
                last = at;
                ctx.Log($"layers: bg1 {at.Item1},{at.Item3} bg2 {at.Item2},{at.Item4} scroll {Triforge.ZeldaGame.Ram.BG1HOFS_copy2},{Triforge.ZeldaGame.Ram.BG2HOFS_copy2} shift {ppu.bg1ShiftX},{ppu.viewShiftX} sub {Triforge.ZeldaGame.Ram.submodule_index} overlay {Triforge.ZeldaGame.Ram.overlay_index:x}");
            });
        }
        // PHUDBOW=N:R[:DX:DY]: once the game is played, the bow N (1 to 4: 3 and 4 the silver arrows) and R rupees; DX, DY: Link
        // held that far from the first sprite of the room (a picture to look at beside him).
        if (Game.Launch.Get("PHUDBOW") is { Length: > 0 } hudBow)
        {
            var a = Array.ConvertAll(hudBow.Split(':'), int.Parse);
            int ht = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying) return;
                if (++ht == 60)
                {
                    Game.Memory.link_item_bow = (byte)a[0];
                    Game.Memory.link_rupees_goal = Game.Memory.link_rupees_actual = (ushort)a[1];
                    Triforge.ZeldaGame.Hud.Hud_RefreshIcon();
                }
                if (a.Length < 4 || !Game.World.IsIndoors || $"room:{RoomNumbers.Now:x4}" != p.ToLowerInvariant()) return;
                for (int k = 15; k >= 0; k--)
                    if (Triforge.ZeldaGame.Ram.sprite_state[k] == 9 && Triforge.ZeldaGame.Ram.sprite_type[k] == 0x33)
                    {
                        (Game.Link.X, Game.Link.Y) = (Triforge.ZeldaGame.Sprite.Sprite_GetX(k) + a[2], Triforge.ZeldaGame.Sprite.Sprite_GetY(k) + a[3]);
                        if (ht % 200 == 0) ctx.Log($"picture: sprite {k} at {Triforge.ZeldaGame.Sprite.Sprite_GetX(k):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(k):x}, Link {Game.Link.X:x},{Game.Link.Y:x}");
                        break;
                    }
            });
        }
        // PBOY=caught|away (with area:18:...): Kakariko's running man, on his way to the right: caught, Link right in front of
        // him (A pressed to close his text: he must say it once and go on); away, Link stays where he is (he must be gone
        // once off the picture, his place free again).
        if (Game.Launch.Get("PBOY") is { Length: > 0 } boy)
        {
            int slot = -1, ft = 0, said = 0, blk = 0;
            bool talking = false;
            string was = "";
            Game.Events.Input.Read.Subscribe(e => { if (talking && ft % 16 < 4) e.Held |= Buttons.A; });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying && slot < 0 || Game.World.IsIndoors) return;
                if (slot < 0)
                {
                    if (ft++ < 60) return;
                    for (int k = 0; k < Triforge.ZeldaGame.ExtSpriteSlots.First + 40 && slot < 0; k++)
                        if (Triforge.ZeldaGame.Ram.sprite_state[k] == 9 && Triforge.ZeldaGame.Ram.sprite_type[k] == 0x74) slot = k;
                    if (slot < 0) { if (ft % 120 == 0) ctx.Log($"boy: not there (Link {Game.Link.X:x},{Game.Link.Y:x})"); return; }
                    blk = Triforge.ZeldaGame.Ram.sprite_N_word[slot];
                    int x = Triforge.ZeldaGame.Sprite.Sprite_GetX(slot), y = Triforge.ZeldaGame.Sprite.Sprite_GetY(slot);
                    ctx.Log($"boy: slot {slot} at {x:x},{y:x}, open world {Triforge.ZeldaGame.OpenWorld.Active}, whole screen {Triforge.ZeldaGame.ViewReach.WholeScreen}, Link {Game.Link.X:x},{Game.Link.Y:x}");
                    Triforge.ZeldaGame.Ram.sprite_ai_state[slot] = 2;
                    Triforge.ZeldaGame.Ram.sprite_head_dir[slot] = 3;
                    Triforge.ZeldaGame.Ram.sprite_A[slot] = 100;
                    Triforge.ZeldaGame.Ram.sprite_B[slot] = 1;
                    if (boy == "caught") (Game.Link.X, Game.Link.Y) = (x + 18, y + 4);
                    ft = 0;
                    return;
                }
                ft++;
                bool now = Game.Memory.main_module_index == 14 && Game.Memory.submodule_index == 2;
                if (now && !talking) ctx.Log($"boy: frame {ft}, text {Game.Memory.dialogue_message_index:x}, time {++said}");
                talking = now;
                var r = Triforge.ZeldaGame.Ram.sprite_state[slot] == 0 || Triforge.ZeldaGame.Ram.sprite_type[slot] != 0x74 ? "gone"
                    : $"ai {Triforge.ZeldaGame.Ram.sprite_ai_state[slot]} leg {Triforge.ZeldaGame.Ram.sprite_B[slot]} pause {Triforge.ZeldaGame.Ram.sprite_pause[slot]}";
                if (r != was) ctx.Log($"boy: frame {ft}, {r}, at {Triforge.ZeldaGame.Sprite.Sprite_GetX(slot):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(slot):x}, view {Triforge.ZeldaGame.Ram.BG2HOFS_copy2:x}, loaded {(Triforge.ZeldaGame.Ram.Get_overworld_sprite_was_loaded(blk >> 3) & 0x80 >> (blk & 7)) != 0}");
                was = r;
            });
        }
        // PMENU=KEY: at frame 300 the options opened on the line KEY (e.g. WorldMap: its live preview), kept open.
        if (Game.Launch.Get("PMENU") is { Length: > 0 } menuKey)
        {
            int mf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++mf != 300) return;
                // PMAPSTYLE=N: the world map's style first (0 original .. 3 parchment)
                if (int.TryParse(Game.Launch.Get("PMAPSTYLE"), out int style))
                {
                    Triforge.ZeldaGame.Config.Instance.WorldMap = style;
                    ctx.Log($"menu: world map style {style}");
                }
                var asm = Type.GetType("Triforge.Presentation.Ui.UiScreens, Triforge.Presentation").Assembly;
                var gs = asm.GetType("Triforge.Presentation.Settings.GameSettings") ?? asm.GetType("Triforge.Presentation.GameSettings");
                const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
                int tabs = ((string[])gs.GetProperty("Tabs", any).GetValue(null)).Length;
                for (int t = 0; t < tabs; t++)
                {
                    var list = (System.Collections.IList)gs.GetMethod("Grouped", any).Invoke(null, new object[] { t });
                    for (int r = 0; r < list.Count; r++)
                    {
                        var setting = list[r].GetType().GetField("Item2").GetValue(list[r]);
                        if ((string)setting.GetType().GetField("Key").GetValue(setting) != menuKey) continue;
                        var screen = Activator.CreateInstance(asm.GetType("Triforge.Presentation.Ui.OptionsScreen"), any, null, new object[] { t }, null);
                        screen.GetType().GetField("_row", any).SetValue(screen, r);
                        asm.GetType("Triforge.Presentation.Ui.UiScreens").GetMethod("Open", any).Invoke(null, new[] { screen });
                        ctx.Log($"menu: options opened on {menuKey} (tab {t}, row {r})");
                        return;
                    }
                }
                ctx.Log($"menu: no line {menuKey}");
            });
        }
        // PSTORM=1: the houses' stormy night (HD): every 60 frames, and each frame a strike lights the room.
        if (Game.Launch.Get("PSTORM") == "1")
        {
            // PSTORMPROGRESS=N: the story's progress set (0: the game's start, the stormy night) once in a room
            bool storySet = !int.TryParse(Game.Launch.Get("PSTORMPROGRESS"), out int stormProgress);
            var hd = Type.GetType("Triforge.Presentation.Hd.HdScene, Triforge.Presentation");
            int sf = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                sf++;
                if (!storySet && Game.Memory.main_module_index == 7) { Game.File[0x3c5] = (byte)stormProgress; storySet = true; }
                float l = (float)(hd?.GetField("Lightning")?.GetValue(null) ?? 0f);
                if (sf % 60 == 0 || l > 0.05f)
                    ctx.Log($"storm {sf}: night {hd?.GetField("StormNight")?.GetValue(null)} lightning {l:0.00} windows {hd?.GetField("WindowLight")?.GetValue(null)} "
                        + $"amb {hd?.GetField("Ambient")?.GetValue(null)} room {RoomNumbers.Now:x} mod {Game.Memory.main_module_index} "
                        + $"progress {Game.File[0x3c5]} ow70 {Game.File[0x2f0]:x2} amb-on {hd?.GetField("Ambience")?.GetValue(null)}");
            });
        }
        // PDARKLIST=1: the game's dark rooms (header lights out) and their torches, logged at the start.
        if (Game.Launch.Get("PDARKLIST") == "1")
            for (int r = 0; r < 0x128; r++)
            {
                var d = Game.World.Rooms[(RoomId)r].Original;
                if (d.LightsOut)
                    ctx.Log($"dark room {r:x3}: torches {d.Torches.Count} " + string.Join(" ", d.Torches.Select(t => $"({t.X},{t.Y}{(t.IsLit ? " lit" : "")})"))
                        + " doors " + string.Join(" ", d.Doors.SelectMany(l => l).Select(o => $"{o.Side}:{o.Position}:{o.Type:x}")));
            }
        // PLIGHT=1 (with room:RRRR, a dark room, and the lamp: PSAVESET=34a=1): once Link stands in it, he faces PLDIR
        // (up, down, left, right: the light cone's four pictures) and at 100 frames the room's torch PTORCH (0: the
        // first one the game loaded) is lit by the game's own Dungeon_LightTorch (what the lamp's flame calls); the
        // wide camera's shift and side space are logged each 4 frames (`light`), so a jump shows.
        if (p.StartsWith("room:") && Game.Launch.Get("PLIGHT") == "1")
        {
            int room = Convert.ToInt32(p[5..], 16), lt = -1;
            int face = Game.Launch.Get("PLDIR") switch { "down" => 2, "left" => 4, "right" => 6, _ => 0 };
            int ti = int.TryParse(Game.Launch.Get("PTORCH"), out int ptorch) ? ptorch : 0;   // -1: none lit
            // PLWALK=N: from frame 120, Link walks PLDIR for N frames (out of the room: the transition logged)
            int walk = int.TryParse(Game.Launch.Get("PLWALK"), out int pw) ? pw : 0;
            // the HD scene's light (internal to the program: read by reflection)
            var hdType = Type.GetType("Triforge.Presentation.Hd.HdScene, Triforge.Presentation");
            object Hd(string f) => hdType?.GetField(f)?.GetValue(null) ?? "?";
            var walkDir = Game.Launch.Get("PLDIR") switch { "down" => Buttons.Down, "left" => Buttons.Left, "right" => Buttons.Right, _ => Buttons.Up };
            // PLPATH="up:180,left:400": from frame 120, those directions for those frames, one after the other
            var path = (Game.Launch.Get("PLPATH") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':'))
                .Select(x => (Dir: x[0] switch { "down" => Buttons.Down, "left" => Buttons.Left, "right" => Buttons.Right, _ => Buttons.Up }, N: int.Parse(x[1]))).ToList();
            if (path.Count > 0) walk = path.Sum(x => x.N);
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (lt < 120 || lt >= 120 + walk) return;
                if (path.Count == 0) { e.Held |= walkDir; return; }
                int at = lt - 120;
                foreach (var (d, n) in path) { if (at < n) { e.Held |= d; return; } at -= n; }
            });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (lt < 0 && Game.World.IsPlaying && Game.World.IsIndoors && RoomNumbers.Now == room && Game.Memory.main_module_index == 7 && Game.Memory.submodule_index == 0) lt = 0;
                if (lt < 0 || lt > 900) return;
                if (lt == 0 && int.TryParse(Game.Launch.Get("PLDY"), out int dy)) Game.Link.Y += dy;   // PLDY: pixels down
                if (lt < 100) Game.Memory.link_direction_facing = (byte)face;
                if (lt == 100 && ti >= 0)
                {
                    int n = (Game.Memory.dung_index_of_torches - Triforge.ZeldaGame.Ram.dung_index_of_torches_start) >> 1;
                    ctx.Log($"light: {n} torches, lighting {ti}");
                    Triforge.ZeldaGame.Ram.g_ram[0x333] = (byte)(0xc0 | ti);
                    Triforge.ZeldaGame.Misc.Dungeon_LightTorch();
                }
                var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                if ((lt % 4 == 0 || Game.Memory.submodule_index != 0) && lt >= 60 && lt <= (walk > 0 ? 120 + walk + 60 : 200))
                    ctx.Log($"light {lt}: dark {Triforge.ZeldaGame.Ram.hdr_dungeon_dark_with_lantern} TS {Triforge.ZeldaGame.Ram.TS_copy} lit {Game.Memory.dung_num_lit_torches} face {Game.Memory.link_direction_facing} mod {Game.Memory.main_module_index:x}.{Game.Memory.submodule_index:x} shift {ppu.viewShiftX},{ppu.viewShiftY} side {ppu.extraLeftCur},{ppu.extraRightCur} link {Game.Link.X:x},{Game.Link.Y:x} cam {Triforge.ZeldaGame.Ram.BG2HOFS_copy2:x},{Triforge.ZeldaGame.Ram.BG2VOFS_copy2:x} room {RoomNumbers.Now:x} fade {ppu.enhFade:0.00} ss {Game.Memory.subsubmodule_index} hd dark {Hd("DarkRoom")} amb {Hd("Ambient")} want {Triforge.ZeldaGame.Ram.dung_want_lights_out},{Triforge.ZeldaGame.Ram.dung_want_lights_out_copy}");
                lt++;
            });
        }
        // PROBE=receive:XX: 60 frames after Link first walks around, Game.Link.Receive((ReceiptId)0xXX); what he gets is logged.
        if (p.StartsWith("receive:"))
        {
            int item = Convert.ToInt32(p[8..], 16), rt = -1, at = int.TryParse(Game.Launch.Get("PRECVAT"), out int ra) ? ra : 60;   // PRECVAT: frames to wait
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (rt < 0 && Game.World.IsPlaying) rt = 0;
                if (rt >= 0 && rt < 10000 && ++rt == at) ctx.Log($"Player.Receive(0x{item:x2}): {Game.Link.Receive((ReceiptId)item)}, arrows {Game.Link.Arrows}");
                if (rt == at + 140) ctx.Log($"after: arrows {Game.Link.Arrows}");
            });
            Game.Events.Player.ItemReceived.Subscribe(e => ctx.Log($"received item 0x{(int)e.Item:x2}"));
            int tf = -1;
            Game.Events.Text.Shown.Subscribe(e => { ctx.Log($"text shown {e.Message.Id:x}"); tf = 0; });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (tf < 0 || tf > 120) return;
                if (tf++ % 8 == 0) ctx.Log($"  text+{tf} mod {Game.Memory.main_module_index:x}.{Game.Memory.submodule_index:x} joy {Game.Memory.joypad1H_last:x2}{Game.Memory.joypad1L_last:x2} msg {Game.Memory.dialogue_message_index:x} frame {Game.World.FrameCounter}");
            });
        }
        if (p == "ent")
        {
            for (int i = 0; i < 250; i++) Game.World.Entrances.AddLike(EntranceId.DesertPalaceMain, (RoomId)0x2111);
            ctx.Log($"entrances now {Game.World.Entrances.Count}");
            int et = -1;
            Game.Events.Input.Read.Subscribe(e => {
                if (et < 0 && Game.World.IsPlaying && Game.World.Area == AreaId.LinksHouse) { et = 0; Game.Link.X = 0x888; Game.Link.Y = 0xb74; }
                if (et >= 0 && et < 90) { et++; if (et > 30) e.Held |= Buttons.Up; if (et % 10 == 0) ctx.Log($"et {et} mod {(int)Game.World.Module:x} sub {Game.Memory.submodule_index} link {Game.Link.X:x} {Game.Link.Y:x} held {e.Held}"); } });
            Game.Events.World.RoomEntered.Subscribe(e => ctx.Log($"in room {e.Room:x} by entrance {Triforge.ZeldaGame.RoomStore.Entrance}"));
        }
        // PROBE=textimage:WORDS: the words drawn on the screen with ModImage.Text (the game's letters), each frame.
        if (p.StartsWith("textimage:"))
        {
            var img = ModImage.Text(p[10..].Replace('_', ' '));
            Game.Events.Frame.Ended.Subscribe(_ => Game.Graphics.DrawScreen(img, 0, 16, 200));
        }
        // PROBE=areamusic:AA:TT: area AA's song set to TT (hex) at every set, then each area Link enters logged with the
        // song asked and the one playing (a version whose code chooses the music by rules too).
        if (p.StartsWith("areamusic:"))
        {
            var parts = p.Split(':');
            var area = (AreaId)Convert.ToInt32(parts[1], 16);
            Game.World.Areas[area].SetMusic((MusicTrack)Convert.ToInt32(parts[2], 16));
            ctx.Log($"areamusic: {area} -> {Game.World.Areas[area].MusicAt(0)}, {Game.World.Areas[area].MusicAt(3)}; edition {Game.Edition.Language}");
            int last = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                int a = Game.Memory.overworld_screen_index;
                if (Game.Memory.player_is_indoors != 0 || a == last) return;
                last = a;
                ctx.Log($"area {a:x2}: list {Triforge.ZeldaGame.Ram.Get_overworld_music(a):x2}, playing {Game.Memory.music_unk1:x2}");
            });
            int lastSong = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (Game.Memory.music_unk1 == lastSong) return;
                lastSong = Game.Memory.music_unk1;
                ctx.Log($"song {lastSong:x2} in {Game.Memory.overworld_screen_index:x2}");
            });
        }
        // PROBE=switch:N: switch N of the events with commands (Game.Scripts) turned on once Link walks around (a story
        // step reached, e.g. a boss beaten, without playing up to it).
        if (p.StartsWith("switch:") && int.TryParse(p[7..], out int storySwitch))
        {
            bool done = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (done || !Game.World.IsPlaying) return;
                done = true;
                Game.Scripts.SetSwitch(storySwitch, true);
                ctx.Log($"switch {storySwitch} on");
            });
        }
        // PROBE=credits: scene 0's caption rewritten, scene 1 skipped, staff line 0 rewritten, then (once Link walks
        // around) straight to the credits (module 0x1A).
        if (p == "credits")
        {
            Game.Story.Credits.SetCaption(0, "THE PROBE'S RETURN", "TEST KINGDOM 2");
            Game.Story.Credits.SkipScene(CreditsScene.LoyalSage);
            if (Game.Launch.Get("PSKIPALL") == "1") for (int sc = 1; sc < Game.Story.Credits.SceneCount; sc++) Game.Story.Credits.SkipScene((CreditsScene)sc);
            Game.Story.Credits.SetStaffLine(0, "PROBE PRODUCER", CreditsStyle.Small3);
            Game.Story.Credits.SetStaffLine(4, "TRIFORGE", CreditsStyle.Big);
            bool go = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (go || !Game.World.IsPlaying) return;
                go = true;
                Game.Memory.main_module_index = 0x1a;
                Game.Memory.submodule_index = 0;
                Game.Memory.subsubmodule_index = 0;
                ctx.Log("credits: start");
            });
        }
        // PSAVEMODS=1: game file 1 reads as saved with a mod missing now ("Shadow Quest") and an older Extended+ (the
        // engine's record of the file's mods, saves/mods/Triforge/file1.json), for the file select's warning.
        if (Game.Launch.Get("PSAVEMODS") == "1")
        {
            string dir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saves", "mods", "Triforge");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "file1.json"),
                "{ \"Mods\": [ { \"Id\": \"ShadowQuest\", \"Name\": \"Shadow Quest\", \"Version\": \"2.1.0\" }," +
                " { \"Id\": \"ExtendedPlus\", \"Name\": \"Extended+\", \"Version\": \"0.0.9\" }," +
                " { \"Id\": \"Probe\", \"Name\": \"Probe\", \"Version\": \"0.0.1\" } ] }");
            ctx.Log("PSAVEMODS: file 1's record written");
        }
        // PSAVEAT=N (N:E: then every E frames too): at the N-th frame of play the game saves the file played (as its save menu does); the hearts in
        // play and in the save (SRAM 0x36C capacity, 0x36D health) are logged before, then and 60 frames later.
        if (Game.Launch.Get("PSAVEAT")?.Split(':') is { } savings && int.TryParse(savings[0], out int psaveAt))
        {
            int st = 0, again = savings.Length > 1 ? int.Parse(savings[1]) : 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying && st == 0) return;
                st++;
                int offs = ((Game.Memory.srm_var1 >> 1) - 1) * 0x500;
                string Line() => $"play {Game.Link.Health}/{Game.Link.MaxHealth} bonus {Game.Link.BonusHealth} sword {Game.Items[Equipment.Sword].Level}/{Game.Items[Equipment.Sword].OwnedLevel} sram-sword {Triforge.ZeldaGame.ZeldaRtl.Env.sram[offs + 0x359]} sram {Triforge.ZeldaGame.ZeldaRtl.Env.sram[offs + 0x36d]}/{Triforge.ZeldaGame.ZeldaRtl.Env.sram[offs + 0x36c]}";
                if (st == psaveAt - 1) ctx.Log("save: before " + Line());
                if (st == psaveAt) { Triforge.Engine.GameSave.Save(); ctx.Log("save: saved " + Line()); }
                if (st == psaveAt + 60) ctx.Log("save: after " + Line());
                if (again > 0 && st == psaveAt + again) st = psaveAt - 2;
            });
        }
        // PDIE=N: at the N-th frame of play, Link takes a deadly blow (the game over, any scenario).
        if (int.TryParse(Game.Launch.Get("PDIE"), out int dieAt))
        {
            int played = 0;
            bool died = false;   // once (back from dying: alive)
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (died) return;
                if (Game.World.IsPlaying && ++played >= dieAt && played < dieAt + 60) { Game.Memory.link_give_damage = Game.Memory.link_health_current; if (played == dieAt) ctx.Log("PDIE: deadly blow"); }
                if (played >= dieAt && Game.Memory.link_health_current == 0) died = true;
            });
        }
        // PROBE=duel:MOD.TYPE (with PSCRIPT="20-135:32;300-2000:B pulses"): once Link is outdoors, a mod's sprite of that
        // type is put just below him, again whenever none is left; its state, health and hit timer, the music and
        // sounds asked are logged when they change (a mod monster's death, its sounds).
        if (p.StartsWith("duel:"))
        {
            string full = p[5..];
            string last = "";
            int lastMusic = -1, n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors) return;
                var mine = Game.Actors.ModSprites.Where(x => x.ModType?.FullId == full).ToList();
                if (mine.Count == 0 && Game.ModTypes.Find(full) is { } ty)
                {
                    var sp = ty.Spawn(Game.Link.X, Game.Link.Y + 18);
                    ctx.Log($"duel: spawn #{++n} {sp}");
                    return;
                }
                foreach (var x in mine)
                {
                    string st = $"slot {x.Slot} state {x.State} hp {x.Health} hit {Game.Memory.sprite_hit_timer[x.Slot]:x2} type {x.Type:x2} z {x.Z}";
                    if (st != last) { ctx.Log($"duel f{Game.World.FrameCounter}: {st}"); last = st; }
                }
                if (Game.Memory.music_control != 0 && Game.Memory.music_control != lastMusic) ctx.Log($"duel f{Game.World.FrameCounter}: music_control {Game.Memory.music_control:x2}");
                lastMusic = Game.Memory.music_control;
                if (Game.Memory.sound_effect_1 != 0 || Game.Memory.sound_effect_2 != 0 || Game.Memory.sound_effect_ambient != 0)
                    ctx.Log($"duel f{Game.World.FrameCounter}: sfx1 {Game.Memory.sound_effect_1:x2} sfx2 {Game.Memory.sound_effect_2:x2} amb {Game.Memory.sound_effect_ambient:x2}");
            });
        }
        // PROBE=roomsprites: every game room's sprite types (to find where a monster lives).
        if (p == "roomsprites")
            for (int r = 0; r < 0x128; r++)
            {
                var d = Game.World.Rooms[(RoomId)r].Definition;
                if (d.Sprites.Count != 0)
                    ctx.Log($"RS {r:x3} " + string.Join(" ", d.Sprites.Select(x => x.Type.ToString("x2"))));
            }
        // PROBE=capture:TT (PCAPROOM=RRR room, PCAPLIKE=EE entrance to copy): Link starts in that room; every frame
        // the OAM entries drawn around the first sprite of type TT are read (char, palette, flips, size) and each new
        // look is written to capture_TT.txt with its tiles resolved to (sprite sheet, tile) and its palette row found
        // in the game's palette assets: what a mod needs to draw that monster from GameGraphics.
        if (p.StartsWith("capture:"))
        {
            int type = Convert.ToInt32(p[8..], 16);
            if (Game.Launch.Get("PCAPROOM") is string cr)
            {
                int like = Convert.ToInt32(Game.Launch.Get("PCAPLIKE") ?? "25", 16);
                int ent = (int)(Game.World.Entrances.AddLike((EntranceId)like, (RoomId)Convert.ToInt32(cr, 16)));
                Game.Story.FirstStart = Game.Story.AddStartingPoint((EntranceId)ent);
                // a game file already started: taken through that entrance once Link is outdoors (PSCRIPT="20-135:32" walks out)
                bool went = false;
                Game.Events.Frame.Ended.Subscribe(_ => {
                    if (went || !Game.World.IsPlaying || Game.World.IsIndoors) return;
                    went = true;
                    int room = Convert.ToInt32(cr, 16);   // the room as never visited (its boss back, its enemies all there)
                    Game.Memory.Set_save_dung_info(room, 0);
                    Game.World.EnterEntrance((EntranceId)ent);
                });
            }
            var seen = new HashSet<string>();
            bool moved = false;
            // PCAPAREA=AA:X:Y: outdoors instead (the world by day: Game.Story.WorldStepRule 2), warped there once Link is up
            if (Game.Launch.Get("PCAPAREA") is string ca)
            {
                var q = ca.Split(':');
                var exitA = Game.World.Exits.Add((AreaId)(Convert.ToInt32(q[0], 16)), int.Parse(q[1]), int.Parse(q[2]));
                Game.Story.WorldStepRule = () => StoryProgress.ZeldaRescued;
                Game.Story.SetRule(StoryRule.Intro, () => false);
                Game.Story.HideNpc(StoryNpc.Uncle);
                bool warped = false;
                Game.Events.Frame.Ended.Subscribe(_ => { if (!warped && Game.World.IsPlaying) { warped = true; Game.World.ModWorlds.Warp(null, exitA); } });
            }
            int reach = int.TryParse(Game.Launch.Get("PCAPREACH"), out int rr) ? rr : 24;
            var lines = new List<string>();
            string path = ctx.PathOf($"capture_{type:x2}.txt");
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (seen.Count >= 64) return;
                if (Game.World.IsPlaying && Game.World.FrameCounter % 256 == 0)
                    ctx.Log("capture: sprites " + string.Join(" ", Game.Actors.Sprites.Where(x => x.ModType == null).Select(x => $"{x.Type:x2}{(x.IsActive ? "" : "-")}@{x.X:x},{x.Y:x}")));
                var sp = Game.Actors.Sprites.Where(x => (int)x.GameType == type && x.IsActive && x.ModType == null)   // the nearest to Link (on the screen)
                    .OrderBy(x => Math.Abs(x.X - Game.Link.X) + Math.Abs(x.Y - Game.Link.Y)).FirstOrDefault();
                if (!sp.Exists)
                {
                    // one of that type loaded but not active (off screen): Link is taken next to it once
                    var far = Game.Actors.Sprites.FirstOrDefault(x => (int)x.GameType == type && x.ModType == null);
                    if (far.Exists && Game.World.IsPlaying && !moved) { moved = true; Game.Link.X = far.X + 40; Game.Link.Y = far.Y + 24; }
                    return;
                }
                var g = Game.Memory.g_ram;
                int camX = Game.Memory.BG2HOFS_copy2, camY = Game.Memory.BG2VOFS_copy2;
                int sx = sp.X - camX, sy = sp.Y - camY - sp.Z;
                int[] subsets0() => new int[] { Game.Memory.sprite_gfx_subset_0, Game.Memory.sprite_gfx_subset_1, Game.Memory.sprite_gfx_subset_2, Game.Memory.sprite_gfx_subset_3, Game.Memory.misc_sprites_graphics_index };
                if (Game.Launch.Get("PCAPDBG") == "1" && Game.World.FrameCounter % 128 == 0)   // where the sprite is, what the OAM holds
                    ctx.Log($"capture: {type:x2} at {sx},{sy} flags {Game.Memory.sprite_oam_flags[sp.Slot]:x2} subsets {string.Join(",", subsets0())} pals {string.Join(" ", Enumerable.Range(0, 16).Select(r => $"{r / 2}{(r % 2 == 1 ? "H" : "L")}=" + PaletteFinder.Find(Enumerable.Range(1, 7).Select(i => (int)Triforge.ZeldaGame.ZeldaRtl.Env.ppu.cgram[128 + r * 8 + i]).ToArray())))} oam " + string.Join(" ", Enumerable.Range(0, 128).Where(e => g[0x801 + e * 4] < 0xf0)
                        .Select(e => $"{g[0x800 + e * 4]},{g[0x801 + e * 4]}:{g[0x802 + e * 4] | (g[0x803 + e * 4] & 1) << 8:x3}")));
                var ents = new List<string>();
                var cg = Triforge.ZeldaGame.ZeldaRtl.Env.ppu.cgram;
                int[] subsets = { Game.Memory.sprite_gfx_subset_0, Game.Memory.sprite_gfx_subset_1, Game.Memory.sprite_gfx_subset_2, Game.Memory.sprite_gfx_subset_3 };
                for (int e = 0; e < 128; e++)
                {
                    int o2 = 0x800 + e * 4;
                    int ex = g[o2] | (g[0xa20 + e] & 1) << 8, ey = g[o2 + 1];
                    if (ex >= 256) ex -= 512;
                    if (ey >= 0xf0) continue;
                    bool big = (g[0xa20 + e] & 2) != 0;
                    int dx = ex - sx, dy = ey - sy;
                    if (dx < -reach || dx > reach || dy < -reach || dy > reach) continue;
                    int ch = g[o2 + 2] | (g[o2 + 3] & 1) << 8, fl = g[o2 + 3];
                    int pal = fl >> 1 & 7;
                    string where;
                    int sheet = -1;
                    bool forceHigh = false;
                    if (ch >= 0x100) { int slot = (ch - 0x100) >> 6; sheet = subsets[slot]; }
                    else if (ch >= 0xc0) sheet = 7;
                    else if (ch >= 0x80) sheet = 6;
                    else if (ch >= 0x40) { sheet = Game.Memory.misc_sprites_graphics_index; forceHigh = true; }
                    else continue;   // Link's own tiles
                    where = $"sheet {sheet} tile {ch & 63}";
                    if (Game.Launch.Get("PCAPCOMMON") != "1" && ch < 0x100 && (ch & 63) is >= 0x2c and <= 0x2f) continue;   // the shadow
                    bool high = forceHigh || ch >= 0x100 && sheet is 0x52 or 0x53 or 0x5a or 0x5b or 0x5c or 0x5e or 0x5f;
                    int cbase = 128 + pal * 16 + (high ? 8 : 0);
                    var colors = Enumerable.Range(1, 7).Select(i => (int)cg[cbase + i]).ToArray();
                    ents.Add($"{dx},{dy} {(big ? 16 : 8)} {where} pal{pal}{(high ? "H" : "L")} {((fl & 0x40) != 0 ? "h" : "-")}{((fl & 0x80) != 0 ? "v" : "-")} prio{fl >> 4 & 3} [{PaletteFinder.Find(colors)}]");
                }
                string sig = string.Join("; ", ents);
                // PCAPBOTH=1: big monsters drawn half a frame each (OAM shared): both halves kept, merged later
                string key = $"{Game.Memory.sprite_graphics[sp.Slot]}/{Game.Memory.sprite_oam_flags[sp.Slot] & 0x40}"
                    + (Game.Launch.Get("PCAPBOTH") == "1" ? $"/{Game.Memory.frame_counter & 1}" : "");
                if (ents.Count == 0 || !seen.Add(key)) return;
                lines.Add($"look {seen.Count}: gfx {Game.Memory.sprite_graphics[sp.Slot]} ai {sp.AiState} dir {sp.Facing} oamflags {Game.Memory.sprite_oam_flags[sp.Slot]:x2} | {sig}");
                System.IO.File.WriteAllLines(path, lines);
            });
        }
        // PROBE=areasprites: the overworld areas' sprite types per set (Game.Story.World).
        if (p == "areasprites")
            for (int set = 0; set < Game.Story.World.SpriteSetCount; set++)
                for (int ar = 0; ar < Game.Story.World.AreaCount; ar++)
                {
                    var l = Game.Story.World.Sprites(set, (AreaId)ar);
                    if (l.Count != 0) ctx.Log($"AS {set} {ar:x2} " + string.Join(" ", l.Select(x => Game.Launch.Get("PASPOS") == "1" ? $"{(int)x.Type:x2}@{x.X},{x.Y}" : ((int)x.Type).ToString("x2"))));
                }
        // PROBE=sheetdump: every sprite sheet's color indexes (Game.Graphics, 128 x 32 bytes each, sheets 0-127) and the
        // sprite palette assets, raw, into the Probe's folder (sheets.bin, pal_NAME.bin), for tools/scripts.
        if (p == "sheetdump")
        {
            using (var f = System.IO.File.Create(ctx.PathOf("sheets.bin")))
                for (int sh = 0; sh < 128; sh++)
                {
                    byte[] b;
                    try { b = Game.Graphics.SpriteSheets[(SpriteSheetId)sh].Indexes; } catch { b = new byte[128 * 32]; }
                    f.Write(b, 0, b.Length);
                }
            foreach (var n2 in new[] { "kPalette_MainSpr", "kPalette_SpriteAux1", "kPalette_SpriteAux3", "kPalette_MiscSprite_Indoors" })
                System.IO.File.WriteAllBytes(ctx.PathOf("pal_" + n2 + ".bin"), Game.Data.Assets.Get(n2));
            ctx.Log("sheetdump done");
        }
        // PROBE=creditsdump: the credits' tables (scene captions, staff roll lines, the letters' tile words).
        if (p == "creditsdump")
        {
            var md = Game.Data.Assets.Get("kEnding_MapData");
            ctx.Log("mapdata " + string.Join(" ", Enumerable.Range(0, md.Length / 2).Select(i => $"{i:x2}={BitConverter.ToUInt16(md, i * 2):x4}")));
            var co = Game.Data.Assets.Get("kEnding_Credits_Offs");
            var ct = Game.Data.Assets.Get("kEnding_Credits_Text");
            ctx.Log($"staff offs {co.Length / 2} text {ct.Length}");
            for (int i = 0; i < co.Length / 2; i++)
            {
                int o2 = BitConverter.ToUInt16(co, i * 2);
                if (ct[o2] == 0xff) continue;
                int n = ct[o2 + 1];
                ctx.Log($"staff {i} x {ct[o2]} n {n} " + BitConverter.ToString(ct, o2 + 2, (n + 1) >> 1));
            }
            var eo = Game.Data.Assets.Get("kEnding0_Offs");
            var ed = Game.Data.Assets.Get("kEnding0_Data");
            for (int sc = 0; sc + 1 < eo.Length / 2; sc++)
            {
                int a = BitConverter.ToUInt16(eo, sc * 2), b = BitConverter.ToUInt16(eo, sc * 2 + 2);
                while (a < b)
                {
                    int w0 = ed[a] | ed[a + 1] << 8, w1 = ed[a + 2] | ed[a + 3] << 8;
                    int m = (w1 >> 9) & 0x7f;
                    ctx.Log($"scene {sc} at {w0:x4} hdr {w1:x4} " + BitConverter.ToString(ed, a + 4, m + 1));
                    a += 4 + m + 1;
                }
            }
        }
        // PGRADE=night|storm|snow|autumn|fog (several with +): the ScreenGrade / Sky APIs, for pictures.
        foreach (var g in (Game.Launch.Get("PGRADE") ?? "").Split('+', StringSplitOptions.RemoveEmptyEntries))
            switch (g)
            {
                case "night": Game.Graphics.Grade.Darkness = 0.85f; Game.Graphics.Grade.LightRadius = 44; break;
                case "dusk": Game.Graphics.Grade.Red = 1.08f; Game.Graphics.Grade.Green = 0.86f; Game.Graphics.Grade.Blue = 0.74f; Game.Graphics.Grade.Darkness = 0.3f; Game.Graphics.Grade.LightRadius = 44; break;
                case "storm": Game.Graphics.Sky.CloudCover = 1f; Game.Graphics.Sky.Wind = 2.5f; Game.Graphics.Sky.SetFall(Precipitation.Rain, 1f); Game.Graphics.Grade.Saturation = 0.75f; Game.Graphics.Grade.Red = Game.Graphics.Grade.Green = 0.8f; Game.Graphics.Grade.Blue = 0.88f;
                    Game.Events.Frame.Ended.Subscribe(_ => { if (Game.World.FrameCounter == 40) Game.Graphics.Sky.Flash(); }); break;
                case "snow": Game.Graphics.Grade.Snow = 0.85f; Game.Graphics.Sky.SetFall(Precipitation.Snow, 0.7f); Game.Graphics.Sky.CloudCover = 0.8f; Game.Graphics.Grade.Blue = 1.05f; break;
                case "autumn": Game.Graphics.Grade.Autumn = 0.8f; break;
                case "fog": Game.Graphics.Grade.Fog = 0.55f; break;
            }
        // PSCENARIO=path: a scenario file loaded by the Probe (Scenario.Load); logs the Master Sword rule after 60 frames of play.
        if (Game.Launch.Get("PSCENARIO") is string scenarioPath)
        {
            Scenario.Load(ctx, scenarioPath);
            int ft = 0;
            Game.Events.Frame.Ended.Subscribe(_ => { if (Game.World.IsPlaying && ++ft % 200 == 1) ctx.Log($"scenario rule MasterSword={Game.Story.RuleHolds(StoryRule.MasterSword)} module {Game.World.Module}"); });
            Game.Events.Game.ModuleChanged.Subscribe(e => ctx.Log($"module {e.Previous} -> {e.Current}"));
        }
        // PROBE=story:EE (hex entrance): Story API phase 1. A starting point made from entrance EE is a new file's
        // first start (no intro, no bed); the rules forced by PSTORY (e.g. "Equipment=1;MasterSword=1;SaveOnDeath=0")
        // and the ending room moved to PENDROOM (hex, "none": no ending). Logs the point, the room Link begins in and
        // every rule's answer once he walks around.
        // PROBE=areatour:AA (with PENEMIES=1, TF_FAST=1): warped to area AA (hex) once Link is up, he walks over all of it, through
        // walls and unhurt, row after row; what the area's list has at a place of the picture and that is not loaded there for 40
        // frames is logged ("tour: missing"), then the count of all that was seen.
        if (p.StartsWith("areatour:"))
        {
            int at = Convert.ToInt32(p.Split(':')[1], 16), tourT = -1, leg = 0, legT = 0, wmax = 0, stuck = 0, sideT = 0, wasX = 0, wasY = 0;
            bool sideUp = false;
            var exitT = Game.World.Exits.Add((AreaId)at, 6, 6);
            var way = new List<(int X, int Y)>();
            var waits = new Dictionary<int, int>();
            var met = new HashSet<int>();
            var lacking = new HashSet<int>();
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (tourT < 200 || leg >= way.Count) return;
                e.Held = Buttons.None;
                int dx = way[leg].X - Game.Link.X, dy = way[leg].Y - Game.Link.Y;
                // held by a statue or a sign: a step aside, the other way each time
                stuck = Game.Link.X == wasX && Game.Link.Y == wasY ? stuck + 1 : 0;
                (wasX, wasY) = (Game.Link.X, Game.Link.Y);
                if (stuck >= 30) { stuck = 0; sideUp = !sideUp; sideT = 45; }
                if (sideT > 0) { sideT--; e.Held |= Math.Abs(dx) > 5 ? sideUp ? Buttons.Up : Buttons.Down : sideUp ? Buttons.Left : Buttons.Right; }
                else if (Math.Abs(dx) > 5) e.Held |= dx > 0 ? Buttons.Right : Buttons.Left;
                else if (Math.Abs(dy) > 5) e.Held |= dy > 0 ? Buttons.Down : Buttons.Up;
                else { leg++; legT = 0; }
                if (++legT > 1200) { ctx.Log($"tour: leg {leg} given up at {Game.Link.X:x},{Game.Link.Y:x}"); leg++; legT = 0; }
            });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (tourT < 0) { if (Game.World.IsPlaying) { tourT = 0; Game.World.ModWorlds.Warp(null, exitT); } return; }
                Game.Memory.cheatWalkThroughWalls = 1;
                Game.Link.Health = Game.Link.MaxHealth;
                if (++tourT < 200 || !Game.World.IsPlaying) return;
                int bx = Triforge.ZeldaGame.Ram.sprcoll_x_base, by = Triforge.ZeldaGame.Ram.sprcoll_y_base, w = Triforge.ZeldaGame.Ram.sprcoll_x_size, h = Triforge.ZeldaGame.Ram.sprcoll_y_size;
                if (way.Count == 0)
                {
                    for (int y = 60, k = 0; y < h; y += 190, k++)
                    {
                        int yy = by + Math.Min(y, h - 60);
                        way.Add((bx + (k % 2 == 0 ? 50 : w - 50), yy));
                        way.Add((bx + (k % 2 == 0 ? w - 50 : 50), yy));
                    }
                    ctx.Log($"tour: area {at:x} {w}x{h}, whole screen {Triforge.ZeldaGame.ViewReach.WholeScreen}, {way.Count} legs");
                }
                int here = Enumerable.Range(0, 14).Count(i => Triforge.ZeldaGame.Ram.sprite_state[i] != 0);
                wmax = Math.Max(wmax, here);
                Triforge.ZeldaGame.ViewReach.Refresh();
                int l = Triforge.ZeldaGame.Ram.BG2HOFS_copy2 - Triforge.ZeldaGame.ViewReach.Left, r = Triforge.ZeldaGame.Ram.BG2HOFS_copy2 + 240 + Triforge.ZeldaGame.ViewReach.Right;
                int top = Triforge.ZeldaGame.Ram.BG2VOFS_copy2, bot = top + 208;
                for (int blk = 0; blk < 0x1000; blk++)
                {
                    int ty = Triforge.ZeldaGame.Ram.Get_sprite_where_in_overworld(blk);
                    if (ty == 0 || ty >= 0xf4) continue;
                    int sx = bx + (blk >> 8 & 3) * 256 + (blk & 15) * 16, sy = by + (blk >> 10) * 256 + (blk & 0xf0);
                    if (sx < l || sx > r || sy < top || sy > bot) { waits[blk] = 0; continue; }
                    met.Add(blk);
                    bool loaded = (Triforge.ZeldaGame.Ram.Get_overworld_sprite_was_loaded(blk >> 3) & 0x80 >> (blk & 7)) != 0;
                    waits[blk] = loaded ? 0 : waits.GetValueOrDefault(blk) + 1;
                    if (waits[blk] == 40 && lacking.Add(blk))
                        ctx.Log($"tour: missing {(SpriteId)(ty - 1)} at {sx:x},{sy:x} (Link {Game.Link.X:x},{Game.Link.Y:x}, {here} of 14 slots taken)");
                }
                if (leg == way.Count && way.Count > 0)
                {
                    leg++;
                    ctx.Log($"tour: area {at:x} done at frame {tourT}: {met.Count} seen, {lacking.Count} missing at some time, at most {wmax} of 14 slots taken");
                }
            });
        }
        if (p.StartsWith("story"))
        {
            if (p.Split(':') is { Length: > 1 } sa)
            {
                int ent = Convert.ToInt32(sa[1], 16);
                int sp = Game.Story.AddStartingPoint((EntranceId)ent);
                Game.Story.FirstStart = sp;
                ctx.Log($"story: starting point {sp} (of {Game.Story.StartingPointCount}) from entrance {ent:x} into room {Game.World.Entrances.RoomOf((EntranceId)ent):x}");
            }
            foreach (var kv in (Game.Launch.Get("PSTORY") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var r = Enum.Parse<StoryRule>(kv.Split('=')[0]);
                bool v = kv.Split('=')[1] == "1";
                Game.Story.SetRule(r, () => v);
            }
            if (Game.Launch.Get("PENDROOM") is string er)
                Game.Story.EndingRoom = er == "none" ? null : (RoomId)Convert.ToInt32(er, 16);
            // PWORLDSTEP=N: the world shown as at step N. PAREASPR=SET:AA[:X,Y,TT;...]: area AA's sprites at set SET
            // replaced (none: an empty area). PWARP=AA:X:Y: once Link is up (indoors too), a warp to area AA's tile
            // (X, Y); 120 frames later the live sprites, the rain and the music are logged.
            if (Game.Launch.Get("PWORLDSTEP") is string ws)
            {
                int wsv = int.Parse(ws);
                Game.Story.WorldStepRule = () => (StoryProgress)wsv;
            }
            if (Game.Launch.Get("PAREASPR") is string asp)
            {
                var q = asp.Split(':');
                int set = int.Parse(q[0]), ar = Convert.ToInt32(q[1], 16);
                ctx.Log($"story: area {ar:x} set {set} had " + string.Join(" ", Game.Story.World.Sprites(set, (AreaId)ar).Select(s => $"{s.X},{s.Y}:{(int)s.Type:x2}")));
                var list = q.Length > 2 ? q[2].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(e =>
                {
                    var f = e.Split(',');
                    return new AreaSprite(int.Parse(f[0]), int.Parse(f[1]), (SpriteId)(Convert.ToInt32(f[2], 16)));
                }).ToList() : new List<AreaSprite>();
                Game.Story.World.SetSprites(set, (AreaId)ar, list);
                ctx.Log($"story: area {ar:x} set {set} now " + string.Join(" ", Game.Story.World.Sprites(set, (AreaId)ar).Select(s => $"{s.X},{s.Y}:{(int)s.Type:x2}")));
            }
            // PNPC=Uncle,Zelda...: those story characters taken away. PTAKE=UncleLeftHouse,...: those events' story
            // state left to the mod (not written). Every story event is logged with the step / flags / point after it.
            foreach (var n in (Game.Launch.Get("PNPC") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                Game.Story.HideNpc(Enum.Parse<StoryNpc>(n));
            foreach (var n in (Game.Launch.Get("PTAKE") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                Game.Story.TakeOver(Enum.Parse<StoryEvent>(n));
            Game.Events.Story.Happened.Subscribe(e => ctx.Log($"story: event {e.Event} game wrote {e.GameWrote}: step {Game.Story.Progress} "
                + $"flags {Game.Memory.sram_progress_flags:x2} point {Game.Story.StartingPoint}"));
            // PCHAPTER=TEXT: under each file of the file select, "FILE N TEXT". PENDING=1: the game ends once Link walks
            // around (Game.Story.EndGame) with the Probe's ending screen (open 120 updates, then the title).
            if (Game.Launch.Get("PCHAPTER") is string ch)
                Game.Story.FileChapter = f => $"FILE {f} {ch}";
            if (Game.Launch.Get("PENDING") == "1")
            {
                Game.Story.Ending = () => { ctx.Log("story: ending screen opens"); return new EndingScreen(ctx); };
                bool ended = false;
                int tw = 0;
                Game.Events.Frame.Ended.Subscribe(_ =>
                {
                    if (!ended && Game.World.IsPlaying && ++tw == 60) { ended = true; ctx.Log("story: EndGame"); Game.Story.EndGame(); }
                });
                Game.Events.Game.ModuleChanged.Subscribe(e => ctx.Log($"story: module {e.Previous} -> {e.Current}"));
            }
            if (Game.Launch.Get("PWARP") is string pw)
            {
                var a = pw.Split(':');
                var exit = Game.World.Exits.Add((AreaId)(Convert.ToInt32(a[0], 16)), int.Parse(a[1]), int.Parse(a[2]));
                int wt = -1;
                Game.Events.Frame.Ended.Subscribe(_ =>
                {
                    if (wt < 0 && Game.World.IsPlaying) { wt = 0; Game.World.ModWorlds.Warp(null, exit); ctx.Log("story: warp"); }
                    else if (wt >= 0 && ++wt == 240)
                        ctx.Log($"story: area {Game.World.Area:x} dw {Game.Memory.savegame_is_darkworld:x} bunny {Game.Memory.link_is_bunny} step {Game.Story.Progress} world {Game.Story.WorldStep} rain {(Game.Story.RuleHolds(StoryRule.Rain) ? 1 : 0)} "
                            + $"music {Game.Memory.music_control:x}/{Game.Memory.Get_overworld_music((int)(Game.World.Area ?? 0) & 0x3f):x} sprites "
                            + string.Join(" ", Game.Actors.Sprites.Select(s => $"{s.Type:x2}")));
                });
            }
            bool logged = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (logged || !Game.World.IsPlaying || Game.World.Module != (GameModule)7) return;
                logged = true;
                ctx.Log($"story: in room {RoomNumbers.Now:x} at ({Game.Link.X:x}, {Game.Link.Y:x}), step {Game.Story.Progress}, point {Game.Story.StartingPoint}, "
                    + string.Join(" ", Enum.GetValues<StoryRule>().Select(r => $"{r}={(Game.Story.RuleHolds(r) ? 1 : 0)}/{(Game.Story.OriginalRuleHolds(r) ? 1 : 0)}"))
                    + $" ending {Game.Story.EndingRoom?.ToString("x") ?? "none"} spawn {string.Join(",", Game.Story.SpawnMenu)}");
            });
        }
        // PROBE=cave: the exact way into TestWorld's cave (below Link's house) from game file 1, which starts in the
        // house: Down held for frames 20-135 of play walks out of the house; once Link walks around in area 0x2C he
        // is put at (0x888, 0xB74), just below the cave's opening (its door tile is (8, 22) of the area), and Up
        // held 60 frames takes him in (room 0x2021, the grid's first room).
        if (p == "cave")
        {
            int ct = -1, t0 = -1;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (t0 < 0 && Game.World.Module == (GameModule)7) t0 = 0;
                if (t0 < 0) return;
                if (++t0 >= 20 && t0 <= 135) e.Held |= Buttons.Down;
                if (ct < 0 && t0 > 135 && Game.World.IsPlaying && Game.World.Area == AreaId.LinksHouse) { ct = 0; Game.Link.X = 0x888; Game.Link.Y = 0xb74; }
                if (ct >= 0 && ct < 90 && ++ct > 30) e.Held |= Buttons.Up;
            });
        }
        // PROBE=itemcolors: once outdoors, Link's sword, shield and items in plain green (true colors), B swings.
        if (p == "itemcolors")
        {
            bool done = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (done || !Game.World.IsPlaying || Game.World.IsIndoors) return;
                done = true;
                var sh = Game.Graphics.Link.ItemColorSheet(5);
                var px = new uint[sh.Width * sh.Height];
                for (int y = 0; y < sh.Height; y++)
                    for (int x = 0; x < sh.Width; x++)
                        px[y * sh.Width + x] = sh.GetPixel(x, y) != 0 ? 0xff00ff00 : 0;
                Game.Graphics.Link.ApplyItemColors(new ModImage(sh.Width, sh.Height, px));
                ctx.Log("item colors applied");
            });
        }
        // PROBE=backdrop: outdoors, the game's ground hidden and a tiled gradient sky behind everything (half speed).
        if (p == "backdrop")
        {
            var px = new uint[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    px[y * 64 + x] = 0xff000000u | (uint)(160 + y) << 16 | (uint)(60 + y * 2) << 8 | (uint)((x / 8 + y / 8) % 2 == 0 ? 40 : 90);
            var sky = new ModImage(64, 64, px);
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors) return;
                Game.Graphics.HideGameLayers(background: true, foreground: false);
                Game.Graphics.DrawBackdropTiled(sky, 0, -Game.Camera.X / 2, -Game.Camera.Y / 2);
            });
        }
        // PROBE=cutscene: once outdoors, a cutscene (walk, face, camera away and back, a text); logs each step.
        if (p == "cutscene")
        {
            bool started = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (started || !Game.World.IsPlaying || Game.World.IsIndoors) return;
                started = true;
                int x = Game.Link.X, y = Game.Link.Y;
                new Cutscene()
                    .Do(() => ctx.Log($"cs start link {Game.Link.X:x} {Game.Link.Y:x} cam {Game.Camera.X:x} {Game.Camera.Y:x}"))
                    .Walk(x + 40, y + 48)
                    .Do(() => ctx.Log($"cs walked link {Game.Link.X:x} {Game.Link.Y:x}"))
                    .Face(Facing.Up)
                    .CameraTo(x + 260, y + 40, 3)
                    .Do(() => ctx.Log($"cs camera at {Game.Camera.X:x} {Game.Camera.Y:x} link {Game.Link.X:x} {Game.Link.Y:x}"))
                    .Wait(30)
                    .Say("Une cinématique !")
                    .Do(() => ctx.Log("cs text closed"))
                    .CameraBack(4)
                    .Do(() => ctx.Log($"cs camera back {Game.Camera.X:x} {Game.Camera.Y:x} led {Game.Camera.IsLed}"))
                    .Start();
            });
        }
        // PROBE=tiles: pictures in the game's layers by Link's house: a checkered ground with a hole (Ground), a
        // blue square over Link (Top), a solid red block (Ground, Solid).
        // PROBE=ancillae: Game.Link.Limits.MaxAncillas 30; once Link is up, a fire rod shot (downward) is spawned every 40
        // frames and copied into extra slots 10, 11, 12... shifted right; logs the extra slots in use and the
        // extended OAM entries they drew.
        if (p == "ancillae")
        {
            Game.Link.Limits.MaxAncillas = 30;
            int n = 0, copies = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || ++n < 120)
                    return;
                if (n % 40 == 0 && copies < 12)
                {
                    Game.Memory.link_direction_facing = 2;
                    Triforge.ZeldaGame.Ancilla.AncillaAdd_FireRodShot(1, 0);
                    for (int j = 0; j < 10; j++)
                        if (Game.Memory.ancilla_type[j] == 1)
                        {
                            int e = Triforge.ZeldaGame.ExtAncillaSlots.FreeAncilla();
                            if (e < 0) break;
                            Triforge.ZeldaGame.ExtAncillaSlots.Ancillae.CopySlot(j, e);
                            int x = Game.Memory.ancilla_x_lo[e] + 24 * (copies + 1);
                            Game.Memory.ancilla_x_lo[e] = (byte)x;
                            Game.Memory.ancilla_x_hi[e] = (byte)(Game.Memory.ancilla_x_hi[e] + (x >> 8));
                            copies++;
                            break;
                        }
                }
                if (n % 20 == 0 && n <= 600)
                {
                    int used = 0;
                    var g = Triforge.ZeldaGame.ExtAncillaSlots.Ancillae;
                    for (int k = g.First; k < g.End; k++)
                        if (Game.Memory.ancilla_type[k] != 0) used++;
                    ctx.Log($"frame {n}: extra ancillae {used} of {g.Count}, extended OAM entries {Triforge.ZeldaGame.ExtSpriteSlots.Oam.Count}");
                }
            });
        }
        if (p == "tiles")
        {
            ModImage Pic(int w, int h, Func<int, int, uint> f)
            {
                var px = new uint[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
                return new ModImage(w, h, px);
            }
            var ground = Pic(64, 32, (x, y) => (x - 32) * (x - 32) + (y - 16) * (y - 16) < 64 ? 0 : ((x / 8 + y / 8) % 2 == 0 ? 0xff2020e0 : 0xfff0f0f0));
            var top = Pic(32, 32, (x, y) => (x + y) % 6 < 3 ? 0xffe08020 : 0);
            var block = Pic(16, 16, (x, y) => x == 0 || y == 0 || x == 15 || y == 15 ? 0xff000000 : 0xff3030c0);
            Game.World.Tiles.SetPicture(null, 0x880, 0xb00, ground);
            Game.World.Tiles.SetPicture(null, 0x8b0, 0xb30, top, layer: TileLayer.Top);
            Game.World.Tiles.SetPicture(null, 0x8e0, 0xb00, block, behavior: TileBehavior.Solid);
        }
        // PROBE=pack: logs the music pack's file playing (the MusicPacks mod chooses the pack); track 2 at frame 300.
        if (p == "pack")
        {
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++n == 300) Game.Sound.PlayMusic(MusicTrack.LightWorld);
                if (n % 120 == 0 && n <= 480)
                    ctx.Log($"frame {n}: track {Game.Memory.music_unk1}, pack file {Game.Sound.MusicPackFilePlaying ?? "(none: the game's music)"}, peak {Triforge.ZeldaGame.Audio.PackPeak:0}");
            });
        }

        // PROBE=fade: the pack's transition (PROBE_FADE = Cut / Crossfade / FadeOutIn / FadeIn, 2 s): track 2 at frame
        // 300; logs each 15 frames the gains of the track playing and of the one fading out, and the level mixed.
        if (p == "fade")
        {
            var kind = Enum.Parse<MusicTransition>(Game.Launch.Get("PROBE_FADE") ?? "Crossfade");
            Game.Sound.SetMusicPackTransition(kind, 2);
            var audioType = typeof(Triforge.ZeldaGame.Audio);
            const System.Reflection.BindingFlags kStatic = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            string Voice(string field)
            {
                var v = audioType.GetField(field, kStatic)!.GetValue(null);
                if (v == null) return "-";
                object F(string n) => v.GetType().GetField(n)!.GetValue(v);
                return $"{System.IO.Path.GetFileName((string)F("File"))} gain {(float)F("Gain"):0.00} delay {F("Delay")}";
            }
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                // as a change of place: the game fades out (0xF1), then the next track ~1 s later
                // (PROBE_NEXT=0: none, the music must fade out after the wait)
                bool next = Game.Launch.Get("PROBE_NEXT") != "0";
                if (++n == 360) Game.Sound.FadeOutMusic();
                // (PROBE_NEXT=late: the next track long after the fade out, as the uncle's at a new game's start)
                bool late = Game.Launch.Get("PROBE_NEXT") == "late";
                if (n == (late ? 660 : 420) && next) Game.Sound.PlayMusic(MusicTrack.LightWorld);
                if (n >= 345 && n <= 760 && n % 15 == 0)
                    ctx.Log($"frame {n} {kind}: playing [{Voice("s_pack")}], volume {(float)audioType.GetField("s_packVolume", kStatic)!.GetValue(null):0.00}, out [{Voice("s_packOut")}], peak {Triforge.ZeldaGame.Audio.PackPeak:0}");
            });
        }

        // PROBE=packwatch: every 30 frames, the pack's file playing, its volume and the level mixed (a play through
        // changes of place, TF_HOLD driving Link).
        if (p == "packwatch")
        {
            var audioType = typeof(Triforge.ZeldaGame.Audio);
            const System.Reflection.BindingFlags kStatic = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            object F(string n) => audioType.GetField(n, kStatic)!.GetValue(null);
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++n % 30 == 0)
                    ctx.Log($"frame {n} module {Game.World.Module}: {System.IO.Path.GetFileName(Game.Sound.MusicPackFilePlaying ?? "-")} volume {(float)F("s_packVolume"):0.00} hold {F("s_fadeOutWait")} peak {Triforge.ZeldaGame.Audio.PackPeak:0}");
            });
        }

        // PROBE=keepsound: at frame 120 an HD screen that keeps the sound (as the ring menu) opens over the paused game;
        // it logs the music pack's level mixed meanwhile, then closes.
        if (p == "keepsound")
        {
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++n == 120)
                    Game.Ui.Screens.Open(new SoundScreen(ctx));
            });
        }

        // PROBE=msu: the game's own MSU player (zelda3.ini EnableMSU): its state, file and decoding position.
        if (p == "msu")
        {
            var audioType = typeof(Triforge.ZeldaGame.Audio);
            var mp = audioType.GetField("g_msu_player", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null);
            object F(string n) => mp.GetType().GetField(n)!.GetValue(mp);
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++n % 100 == 0 && n <= 400)
                    ctx.Log($"frame {n}: track {Game.Memory.music_unk1}, msu state {F("state")}, file {(F("f") as System.IO.FileStream)?.Name ?? "-"}, offset {F("cur_file_offs")}, opus {F("opus") != null}");
            });
        }

        // PROBE=random: Game.Random in the running game, logged "random:": its seed once the file is played, the same
        // rolls again from a State put back and from the same Seed, the game's own chance byte ($0FA1) never used by it.
        if (p == "random")
        {
            int n = 0;
            Game.Events.Game.FileStarted.Subscribe(_ => ctx.Log($"random: file started, seed {Game.Random.Seed} state {Game.Random.State}"));
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++n != 500) return;
                var r = Game.Random;
                ctx.Log($"random: seed {r.Seed} state {r.State}");
                byte game = Game.Memory.Byte(0xFA1);
                ulong at = r.State;
                string Rolls() => string.Join(",", Enumerable.Range(0, 6).Select(_ => r.Next(1000)));
                string a = Rolls();
                r.State = at;
                string b = Rolls();
                long seed = r.Seed;
                r.Seed = 1234; string c = Rolls();
                r.Seed = 1234; string d = Rolls();
                r.Seed = seed;
                ctx.Log($"random: rolls {a} / again {b} -> {(a == b ? "SAME" : "DIFFERENT")}; seed 1234: {c} / {d} -> {(c == d ? "SAME" : "DIFFERENT")}");
                ctx.Log($"random: game's byte $0FA1 {(Game.Memory.Byte(0xFA1) == game ? "untouched" : "CHANGED")}; next(5,8) {r.Next(5, 8)} double {r.NextDouble():F3} chance {r.Chance(50)}");
            });
            // a save state (slot 9) at 550, rolls, the state loaded back at 600: the same rolls follow; the game file
            // saved at 650 (its state logged: a run with PKEEPSAVE=1 must start the file from it)
            string afterState = null;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                var r = Game.Random;
                string Rolls() => string.Join(",", Enumerable.Range(0, 6).Select(_ => r.Next(1000)));
                if (n == 550)
                {
                    Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Save, 9);
                    afterState = Rolls();
                    ctx.Log($"random: state saved, rolls {afterState}");
                }
                if (n == 600)
                {
                    Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Load, 9);
                    string again = Rolls();
                    ctx.Log($"random: state loaded, rolls {again} -> {(again == afterState ? "SAME" : "DIFFERENT")}");
                }
                if (n == 650)
                {
                    Triforge.ZeldaGame.Messaging.SaveGameFile();
                    ctx.Log($"random: file saved, seed {r.Seed} state {r.State}");
                }
            });
        }

        // PROBE=sound: the dark world's music (track 9) and the sword's swing replaced by beep.wav (in the mod's
        // folder); logs whether the game's track request played the file.
        if (p == "sound")
        {
            ctx.Log("replace music 9: " + Game.Sound.ReplaceMusic(ctx, MusicTrack.DarkWorld, "beep.wav"));
            for (int fx = 1; fx <= 4; fx++)   // the swords' swings (kFireBeamSounds, channel 1)
                Game.Sound.ReplaceEffect(ctx, (SoundEffect)(0x100 | fx), "beep.wav");
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++n == 300) Game.Sound.PlayMusic(MusicTrack.LightWorld);   // another track: the game's music comes back
                if (n == 480) Game.Sound.PlayMusic(MusicTrack.DarkWorld);     // the replaced one again: the file
                if (n is >= 200 and <= 215 && Triforge.ZeldaGame.Audio.ModEffectsPlaying > 0)
                    ctx.Log($"frame {n}: {Triforge.ZeldaGame.Audio.ModEffectsPlaying} mod sound(s) playing");
                if (n % 120 == 0 && n <= 600)
                    ctx.Log($"frame {n}: mod music playing {Triforge.ZeldaGame.Audio.ModMusicPlaying}, module {Game.World.Module}, track {Game.Memory.music_unk1} last {Game.Memory.last_music_control} dark {Game.World.IsDarkWorld}");
            });
        }

        // PROBE=api: the objects' API (Triforge.Api), every part in the running game: the registries, a type's numbers,
        // spawning, hurting and killing a sprite, every ancilla Link can launch, Link hurt then killed, the queries, and
        // every event on the way (logged "api:").
        if (p == "api")
        {
            // the game's things by name: messages, sheets, palettes, exits, the file's fields
            try
            {
                var sign = Triforge.Api.Game.Texts[Triforge.Api.MessageId.SignLostWoods];
                var way = Triforge.Api.Game.World.Exits[Triforge.Api.RoomId.EasternPalace1FEntrance];
                ctx.Log($"api names: message {sign.Id} = {(int)sign.Id}, {sign.Original.Length} letters; " +
                        $"{Triforge.Api.Game.Graphics.SpriteSheets[Triforge.Api.SpriteSheetId.Menu2].Name}, {Triforge.Api.Game.Graphics.SpriteSheets.Count} + {Triforge.Api.Game.Graphics.BackgroundSheets.Count} sheets, " +
                        $"found {Triforge.Api.Game.Graphics.BackgroundSheets.Find("HyruleCastleArea1")?.Name}; palette {Triforge.Api.Game.Graphics.Palettes[Triforge.Api.PaletteId.MainSprites].Name}, " +
                        $"found {Triforge.Api.Game.Graphics.Palettes.Find("Shield")?.Id}; exit of {way.Room} in {way.Area}, {System.Linq.Enumerable.Count(Triforge.Api.Game.World.Exits.All)} exits; " +
                        $"set 1: {string.Join(",", Triforge.Api.Game.Graphics.SpriteSets.Get(1))}; sign of {Triforge.Api.AreaId.LostWoods}: {Triforge.Api.Game.World.Areas[Triforge.Api.AreaId.LostWoods].SignMessage?.Id}");
            }
            catch (Exception e) { ctx.Log("api names: FAILED " + e); }
            // ModApi 13.0: the sheets all named, room objects by their enums, maps' keys by name, common events by name
            Triforge.Api.Game.Events.World.RoomReady.Subscribe(_ =>
            {
                if (s_api13Done) return;
                s_api13Done = true;
                try
                {
                    var g = Triforge.Api.Game.Graphics;
                    var room = Triforge.Api.RoomId.LinksHouse;
                    var wall = g.Object(room, (Triforge.Api.RoomObjectId)0x01, 1, 0);
                    var single = g.Object(room, (Triforge.Api.RoomSingleObject)0x00);
                    var special = g.Object(room, (Triforge.Api.RoomSpecialObject)0x00);
                    var asObject = g.Object(room, new Triforge.Api.RoomObject((Triforge.Api.RoomObjectId)0x01, 0, 0, 1, 0));
                    var book = new Triforge.Api.EventBook();
                    book.Common.Add(new Triforge.Api.CommonEvent { Id = book.NewCommonId(), Name = "probe common", Commands = { new Triforge.Api.EventCommand("comment", "probe") } });
                    Triforge.Api.Game.Scripts.Use(book);
                    bool byName = Triforge.Api.Game.Scripts.CallCommon("probe common"), missing = Triforge.Api.Game.Scripts.CallCommon("none such");
                    ctx.Log($"api 13: {g.SpriteSheets[Triforge.Api.SpriteSheetId.GanonBat].Name}, {g.SpriteSheets[Triforge.Api.SpriteSheetId.IntroLegendBackdrop].Name}, " +
                            $"{g.BackgroundSheets[Triforge.Api.BackgroundSheetId.WaterAnimatedTiles2].Name}; objects {wall.W}x{wall.H} {single.W}x{single.H} {special.W}x{special.H}, " +
                            $"same {asObject.W == wall.W && asObject.H == wall.H}; keys {Triforge.Api.EventBook.MapKey(Triforge.Api.AreaId.LinksHouse)} {Triforge.Api.EventBook.MapKey(room)}; " +
                            $"common by name {byName}, unknown {missing}");
                }
                catch (Exception e) { ctx.Log("api 13: FAILED " + e); }
            });
            ctx.Log($"api: {Triforge.Api.Game.Sprites.Count} sprite types, {Triforge.Api.Game.Enemies.Count} enemies, {Triforge.Api.Game.Bosses.Count} bosses, " +
                    $"{Triforge.Api.Game.Npcs.Count} people, {Triforge.Api.Game.Pickups.Count} pickups, {Triforge.Api.Game.Props.Count} props, " +
                    $"{Triforge.Api.Game.Hazards.Count} hazards, {Triforge.Api.Game.Projectiles.Count} projectiles, {Triforge.Api.Game.Ancillas.Count} ancilla types, " +
                    $"{Triforge.Api.Game.ModTypes.Count} mod types");
            var octo = Triforge.Api.Game.Enemies[Triforge.Api.EnemyId.Octorok];
            var soldier = Triforge.Api.Game.Enemies["green sword soldier"];
            ctx.Log($"api: {octo.Name} health {octo.Health} touch {octo.ContactDamage}; by name: {soldier.Id} = {Triforge.Api.Game.Enemies["GreenSwordSoldier"].Name}; " +
                    $"bomb: {Triforge.Api.Game.Ancillas[Triforge.Api.AncillaId.Bomb]} launch {Triforge.Api.Game.Ancillas["bomb"].CanLaunch}; find: {Triforge.Api.Game.Bosses.Find("nothing") == null}");
            octo.Health = 12;
            octo.ContactDamage = 3;
            ctx.Log($"api: {octo.Name} health now {octo.Health} touch {octo.ContactDamage} (game {octo.OriginalHealth} {octo.OriginalContactDamage})");
            octo.Reset();
            ctx.Log($"api: {octo.Name} reset: health {octo.Health} touch {octo.ContactDamage}");
            octo.Health = 12;
            var blob = ctx.RegisterSprite(new ApiBlob());
            var blobType = Triforge.Api.Game.ModTypes[$"{ctx.Mod.Id}.ApiBlob"];
            ctx.Log($"api: mod types {Triforge.Api.Game.ModTypes.Count}: {blobType} same {Triforge.Api.Game.ModTypes.Of(blob) == blobType}");
            blobType.Spawned.Subscribe(e => ctx.Log($"api: spawned {e.Actor} at {e.Actor.X},{e.Actor.Y} health {((Triforge.Api.Creature)e.Actor).Health}"));
            blobType.Damaged.Subscribe(e => ctx.Log($"api: type event: {e.Actor} lost {e.Amount}"));
            blobType.Died.Subscribe(e => ctx.Log($"api: type event: {e.Actor} died"));
            blobType.Removed.Subscribe(e => ctx.Log($"api: removed {e.Actor}"));

            foreach (var st in Triforge.Api.Game.Sprites)
            {
                st.Spawned.Subscribe(e => ctx.Log($"api: spawned {e.Actor} at {e.Actor.X},{e.Actor.Y} health {((Triforge.Api.Creature)e.Actor).Health}"));
                st.Damaged.Subscribe(e => ctx.Log($"api: type event: {e.Actor} lost {e.Amount}"));
                st.Died.Subscribe(e => ctx.Log($"api: type event: {e.Actor} died"));
                st.Removed.Subscribe(e => ctx.Log($"api: removed {e.Actor}"));
            }
            foreach (var at in Triforge.Api.Game.Ancillas)
            {
                at.Spawned.Subscribe(e => ctx.Log($"api: ancilla spawned {e.Actor} at {e.Actor.X},{e.Actor.Y} facing {e.Actor.Facing} box {e.Actor.HitBox}"));
                at.Removed.Subscribe(e => ctx.Log($"api: ancilla removed {e.Actor}"));
            }
            Triforge.Api.Game.Link.Damaged.Subscribe(e => ctx.Log($"api: Link lost {e.Amount}, health {Triforge.Api.Game.Link.Health}"));
            Triforge.Api.Game.Link.Died.Subscribe(e => ctx.Log("api: Link died"));

            var launches = new[]
            {
                Triforge.Api.AncillaId.Bomb, Triforge.Api.AncillaId.Arrow, Triforge.Api.AncillaId.Boomerang,
                Triforge.Api.AncillaId.FireRodShot, Triforge.Api.AncillaId.IceRodShot, Triforge.Api.AncillaId.LampFlame,
                Triforge.Api.AncillaId.SomariaBlock, Triforge.Api.AncillaId.MagicPowder,
            };
            Triforge.Api.Sprite spawned = null, modOne = null;
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                var link = Triforge.Api.Game.Link;
                if (n % 240 == 0)
                {
                    var near = Triforge.Api.Game.Actors.Near(link, 96).Select(a => $"{a}");
                    ctx.Log($"api: frame {n} link {link.X},{link.Y} facing {link.Facing} hp {link.Health}; {Triforge.Api.Game.Actors.Count()} actors " +
                            $"({Triforge.Api.Game.Actors.Enemies.Count()} enemies, {Triforge.Api.Game.Actors.Ancillas.Count()} ancillas); near: {string.Join(", ", near)}");
                }
                if (n == 900)
                {
                    spawned = octo.Spawn(link.X + 40, link.Y);
                    spawned.Died.Subscribe(e => ctx.Log($"api: own event: {e.Actor} died"));
                    spawned.Damaged.Subscribe(e => ctx.Log($"api: own event: {e.Actor} lost {e.Amount}"));
                    spawned.Removed.Subscribe(e => ctx.Log($"api: own event: {e.Actor} removed"));
                    ctx.Log($"api: Spawn -> {spawned} exists {spawned.Exists} state {spawned.State} health {spawned.Health} type {octo.Health} at {spawned.X},{spawned.Y}; query OfType {Triforge.Api.Game.Actors.OfType(Triforge.Api.SpriteId.Octorok).Count()}, instances {octo.Instances.Count()}");
                }
                if (n == 905)
                    ctx.Log($"api: {spawned} health {spawned.Health} alive {spawned.IsAlive} box {spawned.HitBox}; nearest to Link: {Triforge.Api.Game.Actors.NearestTo(link)}");
                if (n == 960)
                {
                    ctx.Log($"api: Damage(3) on {spawned}");
                    spawned.Damage(3);
                }
                if (n == 1020)
                {
                    ctx.Log($"api: Kill() on {spawned} (health {spawned.Health})");
                    spawned.Kill();
                }
                if (n == 1100)
                {
                    modOne = blobType.Spawn(link.X - 40, link.Y);
                    ctx.Log($"api: mod Spawn -> {modOne} kind {modOne?.Kind} type {modOne?.ModType?.Id} health {modOne?.Health}");
                }
                if (n == 1110)
                    modOne.Damage(1);
                if (n == 1120)
                    modOne.Kill();
                if (n == 1200)
                    ctx.Log($"api: {spawned} exists {spawned.Exists} (a new object for whatever is in slot {spawned.Slot}: {Triforge.Api.Game.Actors.At(spawned.Slot)})");
                for (int i = 0; i < launches.Length; i++)
                    if (n == 1240 + i * 50)
                    {
                        var a = Triforge.Api.Game.Ancillas[launches[i]].LaunchFromLink();
                        ctx.Log($"api: LaunchFromLink {launches[i]} -> {(a == null ? "null" : $"{a} kind {a.Kind} exists {a.Exists} at {a.X},{a.Y} vel {a.VelocityX},{a.VelocityY} box {a.HitBox}")}; " +
                                $"ancillas now {string.Join(", ", Triforge.Api.Game.Actors.Ancillas)}; touching Link {string.Join(", ", Triforge.Api.Game.Actors.Touching(link))}");
                    }
                if (n == 1700)
                {
                    ctx.Log($"api: Link.Damage(8), health {link.Health}");
                    link.Damage(8);
                }
                if (n == 1800)
                {
                    ctx.Log($"api: Link.Kill(), health {link.Health}");
                    link.Kill();
                }
            });
        }

        // PROBE=behave: the objects' API's behaviors (Triforge.Api) in the running game (with PENEMIES=1
        // PSCRIPT="20-135:32"): a state behavior on a type (watch / charge / hurt), an actor's own behavior over
        // its type's (Wander), a mod type's (Patrol), shooting while keeping away (All, KeepDistance, Shoot), a
        // homing arrow (an ancilla type's behavior), a behavior that throws (logged, the game's own instead), a
        // type's behavior taken away, Start / Stop / Damaged / Died told; logged "behave:".
        if (p == "behave")
        {
            var octo = A.Game.Enemies[A.EnemyId.Octorok];
            var Walls = new A.PropertyKey<int>("walls", 0);
            var charge = new A.StateBehavior("watch")
                .On("watch", s => { s.Actor.RunOriginal(); if (s.Actor.DistanceTo(A.Game.Link) < 72) s.Go("charge"); },
                    enter: s => ctx.Log($"behave: {s.Actor} watch (from {s.Previous})"))
                .On("charge", s =>
                {
                    s.Actor.RunOriginal(move: false);
                    s.Actor.SetVelocityToward(A.Game.Link, 20);
                    if (s.Actor.Step()) s.Data.Set(Walls, s.Data.Get(Walls) + 1);
                    if (s.Time >= 60) s.Go("watch");
                }, enter: s => ctx.Log($"behave: {s.Actor} charge at {s.Actor.X},{s.Actor.Y} dist {s.Actor.DistanceTo(A.Game.Link)}"),
                   exit: s => ctx.Log($"behave: {s.Actor} charge over after {s.Time} frames, dist {s.Actor.DistanceTo(A.Game.Link)}, walls {s.Data.Get(Walls)}"))
                .On("hurt", new HurtState(ctx))
                .WhenDamaged((s, amount) => { ctx.Log($"behave: {s.Actor} hurt {amount} in {s.State}"); s.Go("hurt"); })
                .WhenDied(s => ctx.Log($"behave: {s.Actor} died in {s.State}"));
            octo.Behavior = new LoggedBehavior(ctx, "octorok type", charge);
            octo.Damaged.Subscribe(e => ctx.Log($"behave: {e.Actor} lost {e.Amount} (type event)"));
            octo.Died.Subscribe(e => ctx.Log($"behave: {e.Actor} died (type event)"));

            var blob = ctx.RegisterSprite(new ApiBlob());
            var blobType = A.Game.ModTypes.Of(blob);

            var arrow = A.Game.Ancillas[A.AncillaId.Arrow];
            arrow.Behavior = new HomingArrow(ctx);

            // a behavior that throws on its 5th frame, on the blue soldiers
            int thrown = 0;
            A.Game.Enemies[A.EnemyId.BlueSwordSoldier].Behavior = A.Behavior.From(a =>
            {
                a.RunOriginal();
                if (++thrown == 5) throw new InvalidOperationException("probe: a broken behavior");
            });

            A.Sprite first = null, wanderer = null, shooter = null, blobOne = null, chaser = null, lazy = null;
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                var link = A.Game.Link;
                if (n > 600 && link.Health < 24)
                    link.Health = link.MaxHealth;   // kept alive for the tests that follow
                if (n == 600)
                {
                    first = octo.Spawn(link.X + 90, link.Y + 30, a => ctx.Log($"behave: onReady {a} state {a.State} health {a.Health}"));
                    wanderer = octo.Spawn(link.X + 100, link.Y + 90);
                    wanderer.Behavior = new LoggedBehavior(ctx, "wanderer's own", A.Behaviors.Wander(12, 40, 30));
                    ctx.Log($"behave: spawned {first} and {wanderer} (its own behavior {wanderer.Behavior != null}, active is its own {wanderer.ActiveBehavior == wanderer.Behavior})");
                }
                if (n > 600 && n <= 900 && n % 30 == 0 && first != null)
                    ctx.Log($"behave: f{n} first {first.X},{first.Y} {charge.StateOf(first)} dist {first.DistanceTo(link)} hp {first.Health}; " +
                            $"wanderer {wanderer.X},{wanderer.Y} state {charge.StateOf(wanderer) ?? "-"} exists {wanderer.Exists}; link hp {link.Health}");
                if (n == 700)
                {
                    blobType.Behavior = new LoggedBehavior(ctx, "blob type",
                        A.Behaviors.Patrol(16, false, (link.X + 70, link.Y - 30), (link.X + 70, link.Y + 70)));
                    blobOne = blobType.Spawn(link.X + 70, link.Y - 30);
                    ctx.Log($"behave: blob {blobOne}");
                }
                if (n > 700 && n <= 1000 && n % 25 == 0 && blobOne?.Exists == true)
                    ctx.Log($"behave: f{n} blob {blobOne.X},{blobOne.Y} vel {blobOne.VelocityX},{blobOne.VelocityY} facing {blobOne.Facing}");
                if (n == 720)
                {
                    charge.Go(first, "hurt");   // from outside its frame
                    ctx.Log($"behave: Go(first, hurt) -> {charge.StateOf(first)}");
                }
                if (n == 760)
                {
                    ctx.Log($"behave: Damage(1) on {first}");
                    first.Damage(1);
                }
                if (n == 900)
                {
                    ctx.Log($"behave: Kill() on the wanderer {wanderer}");
                    wanderer.Kill();
                }
                if (n == 1000)
                {
                    shooter = A.Game.Enemies[A.EnemyId.Moblin].Spawn(link.X + 70, link.Y - 20);
                    shooter.Behavior = A.Behaviors.All(A.Behaviors.KeepDistance(48, 96, 12),
                        A.Behaviors.Shoot(A.Game.Projectiles[A.ProjectileId.OctorokRock], 40, 24));
                    A.Game.Projectiles[A.ProjectileId.OctorokRock].Spawned.Subscribe(e =>
                        ctx.Log($"behave: rock {e.Actor} at {e.Actor.X},{e.Actor.Y} vel {e.Actor.VelocityX},{e.Actor.VelocityY} (Link {link.X},{link.Y})"));
                }
                if (n == 1010)
                {
                    // near: runs off; far: comes back (Near, Flee, Chase); and one left to the game's own when far (When)
                    (link.X, link.Y) = (2302, 2790);   // on the open path right of the house
                    chaser = octo.Spawn(2302, 2860);
                    chaser.Behavior = A.Behaviors.Near(60, A.Behaviors.Flee(20), A.Behaviors.Chase(14));
                    lazy = octo.Spawn(2380, 2800);
                    lazy.Behavior = A.Behaviors.When(a => a.DistanceTo(A.Game.Link) < 40, A.Behaviors.Chase(16));
                }
                if (n > 1000 && n <= 1240 && n % 40 == 0 && shooter?.Exists == true)
                    ctx.Log($"behave: f{n} shooter {shooter.X},{shooter.Y} dist {shooter.DistanceTo(link)}; chaser {chaser?.X},{chaser?.Y} dist {chaser?.DistanceTo(link)} vel {chaser?.VelocityX},{chaser?.VelocityY}; " +
                            $"lazy {lazy?.X},{lazy?.Y} dist {lazy?.DistanceTo(link)} (the game's own)");
                if (n == 1240)
                {
                    ctx.Log($"behave: Kill() on {first} in {charge.StateOf(first)}");
                    first.Kill();
                    chaser?.Remove();
                    lazy?.Remove();
                }
                if (n == 1250)
                {
                    shooter?.Remove();
                    ctx.Log("behave: octorok type's behavior taken away");
                    octo.Behavior = null;
                }
                if (n == 1270)
                {
                    first?.Remove();
                    // on the open dirt path right of the house; an arrow flying over some tiles goes above the sprites
                    // (the game's objprio) and then hits only those that take it there (sprite_defl_bits 2: the blob)
                    link.X = 2302;
                    link.Y = 2790;
                    link.Facing = A.Facing.Down;
                    var target = octo.Spawn(link.X + 36, link.Y + 72);
                    target.Behavior = A.Behaviors.Still();
                    ctx.Log($"behave: a still target {target} at {target.X},{target.Y}, Link at {link.X},{link.Y} facing {link.Facing}");
                }
                if (n == 1300)
                {
                    var target = A.Game.Actors.Enemies.Alive.NearestTo(link);
                    var shot = A.Game.Ancillas[A.AncillaId.Arrow].LaunchFromLink();
                    ctx.Log($"behave: arrow launched: {shot}, nearest enemy {target} at {target?.X},{target?.Y}");
                }
            });
        }

        // PROBE=texts: the objects' API's texts (Triforge.Api) in the running game, logged "texts:": every game message
        // decoded (against PDIALOGUE, zelda3's assets/dialogue.txt, when given) and encoded back (the game's own bytes,
        // its dictionary opened); a game message changed then reset, a mod's texts (its own, made when shown, a
        // one-off), Showing changing a showing, a question skipped with its answer.
        if (p == "texts")
        {
            // the engine's own texts, changed by a mod (seen with TF_OPEN=pause / options)
            var et = A.Game.Texts.Engine;
            ctx.Log($"texts: {et.Count} engine texts; all texts {A.Game.Texts.All.Count()}; keys: {string.Join(", ", et.Take(6).Select(x => x.Key))}");
            ctx.Log($"texts: search \"reset\": {string.Join(", ", et.Search("reset").Take(8).Select(x => $"{x.Key}=\"{x.Text}\""))}");
            ctx.Log($"texts: the VIDEO tab's texts: {et.Count(x => x.Key.StartsWith("options.VIDEO."))}; Filter label: {et.Find("options.VIDEO.Filter.label")?.Text}");
            et["pause.continue"].Text = "Back to the game (changed)";
            et["options.title"].Text = "Settings (changed)";
            et["options.tab.VIDEO"].Text = "PICTURE";
            et["options.on"].Text = "Yes";
            et["options.SYSTEM.Autosave.label"].Text = "Save when quitting";
            et["options.original"].Text = "Like the console: {0}";
            et["loading.count"].Text = "broken {9}";   // a changed text missing its parts: the original's shown
            ctx.Log($"texts: a broken format falls back: \"{et["loading.count"].Format(1, 2, "x")}\"; reset: {et["loading.count"].IsChanged}");
            et["loading.count"].Reset();
            ctx.Log($"texts: after Reset: {et["loading.count"].IsChanged}, \"{et["loading.count"].Text}\"");
            var hello = A.Game.Texts.Add("Hello [Name]! A mod's text: à é è ç ù ô ï.");
            int frame = 0;
            var counter = A.Game.Texts.Add(() => $"Made now: frame {frame}, rupees {A.Game.Link.Rupees}.");
            hello.Showing.Subscribe(e => { e.Text += "[Scroll](changed while showing)"; ctx.Log($"texts: Showing {e.Message.Name}: {e.Text}"); });
            A.Game.Events.Text.Shown.Subscribe(e => ctx.Log($"texts: Shown {e.Message.Name}: {e.Text}"));

            // a text box is closed by the probe itself: A tapped once it has shown a while
            int shownAt = 0;
            Game.Events.Text.Shown.Subscribe(_ => shownAt = frame);
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (Triforge.ZeldaGame.Ram.main_module_index == 0x0e && frame - shownAt > 80 && (frame / 6) % 2 == 0)
                    e.Held |= Buttons.A;
            });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                frame++;
                if (frame == 10)
                {
                    // decoded against the reference, encoded back against the game's bytes
                    string[] reference = Game.Launch.Get("PDIALOGUE") is { } path && System.IO.File.Exists(path)
                        ? System.IO.File.ReadAllLines(path) : null;
                    var encode = typeof(A.TextRegistry).GetMethod("EncodeText",   // (internal: the text box's encoder, tested)
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var env = Triforge.ZeldaGame.ZeldaRtl.Env;
                    var dict = Triforge.ZeldaGame.TypeHelpers.FindIndexInMemblk(env.dialogue_blk, 0);
                    var all = Triforge.ZeldaGame.TypeHelpers.FindIndexInMemblk(env.dialogue_blk, 1);
                    int n = A.Game.Texts.GameCount, refBad = 0, encBad = 0;
                    for (int i = 0; i < n; i++)
                    {
                        string text = A.Game.Texts[(MessageId)i].Original;
                        // the reference's lines are "N: text", message i on line N = i + 1
                        string expected = reference != null && i < reference.Length ? reference[i][(reference[i].IndexOf(": ") + 2)..] : null;
                        if (reference != null && expected != text && refBad++ < 5)
                            ctx.Log($"texts: 0x{i:X3} decoded \"{text}\" reference \"{expected}\"");
                        var mine = (byte[])encode.Invoke(A.Game.Texts, new object[] { text });
                        var game = new List<byte>();
                        void Expand(Triforge.ZeldaGame.MemBlk b)
                        {
                            for (int j = b.offset; j < b.offset + b.size; j++)
                            {
                                byte c = b.ptr[j];
                                if (c >= 0x88) Expand(Triforge.ZeldaGame.TypeHelpers.FindIndexInMemblk(dict, c - 0x88));
                                else { game.Add(c); if (c == 0x7f) return; }
                            }
                        }
                        Expand(Triforge.ZeldaGame.TypeHelpers.FindIndexInMemblk(all, i));
                        if (game.Count == 0 || game[^1] != 0x7f) game.Add(0x7f);
                        bool same = mine.Length - 1 == game.Count && mine.Take(game.Count).SequenceEqual(game);
                        if (!same && encBad++ < 5)
                            ctx.Log($"texts: 0x{i:X3} encoded back differs: \"{text}\" game {BitConverter.ToString(game.ToArray())} mine {BitConverter.ToString(mine)}");
                    }
                    ctx.Log($"texts: {n} game messages; against the reference {(reference == null ? "not given" : $"{refBad} differ")}; encoded back {encBad} differ");
                    ctx.Log($"texts: 0x1F original: {A.Game.Texts[MessageId.ZeldaTelepathyHelp].Original}");
                    ctx.Log($"texts: 0x001 asks {A.Game.Texts[MessageId.ChoiceTwoLower].HasChoice}, 0x1F asks {A.Game.Texts[MessageId.ZeldaTelepathyHelp].HasChoice}");
                    ctx.Log($"texts: search \"Master Sword\": {string.Join(", ", A.Game.Texts.Search("Master Sword").Take(4).Select(m => m.Name))}");
                }
                if (frame == 560)
                {
                    A.Game.Texts[MessageId.ZeldaTelepathyHelp].Text = "The message 0x1F changed by a mod, for [Name].";
                    A.Game.Texts[MessageId.ZeldaTelepathyHelp].Show();
                }
                if (frame == 700)
                {
                    A.Game.Texts[MessageId.ZeldaTelepathyHelp].Reset();
                    ctx.Log($"texts: 0x1F reset: changed {A.Game.Texts[MessageId.ZeldaTelepathyHelp].IsChanged}");
                }
                if (frame == 760) hello.Show();
                if (frame == 960) counter.Show();
                if (frame == 1160)
                {
                    A.Game.Texts.Show("A one-off line, then [Name]'s name.");
                }
                if (frame == 1360) A.Game.Texts[MessageId.ZeldaTelepathyHelp].Show();
                if (frame == 1260)
                {
                    var q = A.Game.Texts.Add("Which one?[2]  > First[3]    Second[Choose]");
                    q.Showing.Subscribe(e => { e.Skip = true; e.Answer = 1; ctx.Log($"texts: question showing, skipped with answer 1"); });
                    q.Show();
                }
                if (frame == 1340) ctx.Log($"texts: after the skipped question: LastChoice {A.Game.Texts.LastChoice}");
            });
        }

        // PROBE=gfx: the objects' API's graphics (Triforge.Api) in the running game (with PENEMIES=1 PSCRIPT="20-135:32"),
        // logged "gfx:": the sheets, palettes, screen colors, Link, the font, the buttons (read, changed, reset), the
        // sheets written as pictures in the test copy (gfx_sprite_sheets.png, gfx_bg_sheets.png); looks on a type, an
        // actor, a mod's sprite and an ancilla type (the game's picture hidden, the look drawn), a look that throws.
        // PGFXSHEETS=1 also mirrors every sprite sheet's tiles before the first area loads (the soldiers drawn mirrored).
        if (p == "gfx")
        {
            var gfx = A.Game.Graphics;
            ctx.Log($"gfx: {gfx.SpriteSheets.Count} sprite sheets, {gfx.BackgroundSheets.Count} background sheets, {gfx.Palettes.Count} palettes, {gfx.All.Count()} graphics");
            ctx.Log($"gfx: sheets not of 0x600 bytes: {string.Join(", ", gfx.SpriteSheets.Concat(gfx.BackgroundSheets).Where(s => s.OriginalRaw.Length != 0x600).Select(s => $"{s.Name} 0x{s.OriginalRaw.Length:X}"))}");
            // every sheet in greys, 8 a row, for a look at them
            GfxPng.Write(System.IO.Path.Combine(AppContext.BaseDirectory, "gfx_sprite_sheets.png"), gfx.SpriteSheets.Where(s => s.Bits == 3).Select(s => s.Picture()).ToList(), 8);
            GfxPng.Write(System.IO.Path.Combine(AppContext.BaseDirectory, "gfx_hud_sheets.png"), gfx.SpriteSheets.Where(s => s.Bits == 2).Select(s => s.Picture()).ToList(), 1);
            GfxPng.Write(System.IO.Path.Combine(AppContext.BaseDirectory, "gfx_bg_sheets.png"), gfx.BackgroundSheets.Select(s => s.Picture()).ToList(), 8);
            // a sheet's numbers back gives the game's own bytes
            int same = 0, sized = 0;
            foreach (var s in gfx.SpriteSheets.Concat(gfx.BackgroundSheets))
            {
                var raw = s.OriginalRaw;
                if (raw.Length != 0x600 && raw.Length != 0x800) continue;
                sized++;
                s.Replace(s.OriginalIndexes);
                if (s.Raw.SequenceEqual(raw) && s.IsChanged) same++;
                s.Reset();
            }
            ctx.Log($"gfx: {same} of {sized} sheets (3 and 2 bits): their numbers written back give the game's bytes; changed after reset: {gfx.All.Count(g => g.IsChanged)}");
            if (Game.Launch.Get("PGFXSHEETS") == "1")
            {
                // every sprite sheet's colors turned round (1 <-> 7, 2 <-> 6...): the sprites drawn in other colors
                int done = 0;
                foreach (var s in gfx.SpriteSheets)
                {
                    int top = (1 << s.Bits);
                    s.Replace(s.Indexes.Select(v => v == 0 ? (byte)0 : (byte)(top - v)).ToArray());
                    done++;
                }
                ctx.Log($"gfx: {done} sprite sheets with their colors turned round; changed {gfx.SpriteSheets.Count(s => s.IsChanged)}");
            }
            // a sheet's picture back into it (the colors given are told apart): the game's bytes again
            var colors8 = new uint[] { 0, 0xff000010, 0xff002000, 0xff300000, 0xff404040, 0xff505000, 0xff006060, 0xff707070 };
            var probeSheet = gfx.SpriteSheets[SpriteSheetId.StalfosKnightAndZol];
            probeSheet.Replace(probeSheet.Picture(colors8), colors8);
            ctx.Log($"gfx: {probeSheet.Name} from its own picture: the game's bytes {probeSheet.Raw.SequenceEqual(probeSheet.OriginalRaw)}");
            probeSheet.Reset();
            var pal = gfx.Palettes[PaletteId.MainSprites];
            uint before = pal[3];
            pal[3] = A.Colors.Rgb(255, 0, 0);
            ctx.Log($"gfx: {pal}: color 3 {before:X8} -> {pal[3]:X8}, changed {pal.IsChanged}; original {pal.Original[3]:X8}");
            pal.Reset();
            ctx.Log($"gfx: after reset {pal[3]:X8}, changed {pal.IsChanged}");
            var font = gfx.Font;
            var a = font.Letter('A');
            ctx.Log($"gfx: font: 'A' {a.Count(v => v != 0)} pixels drawn; has 'é' {font.HasLetter('é')}, has 'A' {font.HasLetter('A')}");
            var box = new byte[8 * 16];
            for (int y = 3; y < 14; y++) for (int x = 0; x < 6; x++) box[y * 8 + x] = (byte)(x == 0 || x == 5 || y == 3 || y == 13 ? 2 : 1);
            font.Redraw('e', box, 7);
            font.Add('Ж', box, 7);
            ctx.Log($"gfx: font: 'e' redrawn: {font.Letter('e').SequenceEqual(box)}, changed {font.IsChanged}");
            var red = new ModImage(11, 11, Enumerable.Repeat(0xff0000ffu, 121).ToArray());
            var btn = gfx.Buttons[Buttons.A];
            int ow = btn.Original.Width;
            btn.Picture = red;
            ctx.Log($"gfx: button A: original {ow} wide, now the mod's {btn.Picture == red}, changed {btn.IsChanged}");
            btn.Reset();
            ctx.Log($"gfx: button A after reset: the engine's {btn.Picture != red}, changed {btn.IsChanged}");
            ctx.Log($"gfx: Link: standing {gfx.Link.Standing().Width}x{gfx.Link.Standing().Height}, changed {gfx.Link.IsChanged}");

            // looks: a checkerboard of two frames for every Octorok, stripes for one, a disc for the mod's blob and for arrows
            ModImage Pattern(Func<int, int, int, uint> f, int w, int h, int frames)
            {
                var px = new uint[w * frames * h];
                for (int fr = 0; fr < frames; fr++)
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                            px[y * w * frames + fr * w + x] = f(fr, x, y);
                return new ModImage(w * frames, h, px, w, h);
            }
            var checker = Pattern((fr, x, y) => ((x / 4 + y / 4 + fr) & 1) == 0 ? 0xff00ffffu : 0xffff00ffu, 16, 16, 2);
            var stripes = Pattern((fr, x, y) => (y / 2 & 1) == 0 ? 0xff00ff00u : 0xff000000u, 16, 16, 1);
            var disc = Pattern((fr, x, y) => (x - 7.5) * (x - 7.5) + (y - 7.5) * (y - 7.5) < 50 ? 0xffffff00u : 0u, 16, 16, 1);
            var octo = A.Game.Enemies[A.EnemyId.Octorok];
            octo.Look = new A.Look(checker) { FrameTime = 6, Shadow = true };
            var blob = ctx.RegisterSprite(new ApiBlob());
            A.Game.ModTypes.Of(blob).Look = new A.Look(disc);
            A.Game.Ancillas[A.AncillaId.Arrow].Look = new A.Look(disc) { OffsetX = -4, OffsetY = -4 };
            A.Game.Enemies[A.EnemyId.BlueSwordSoldier].Look = new ThrowingLook();
            A.Sprite one = null, other = null;
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                var link = A.Game.Link;
                if (n == 600)
                {
                    (link.X, link.Y) = (2302, 2790);
                    one = octo.Spawn(2280, 2830);
                    other = octo.Spawn(2330, 2830);
                    other.Look = new A.Look(stripes);
                    A.Game.ModTypes.Of(blob).Spawn(2302, 2860);
                    ctx.Log($"gfx: spawned {one} (type's look {one.ActiveLook?.GetType().Name}) and {other} (its own {other.Look != null})");
                }
                if (n == 700)
                {
                    link.Facing = A.Facing.Down;
                    A.Game.Ancillas[A.AncillaId.Arrow].LaunchFromLink();
                }
                if (n == 760)
                {
                    for (int i = 0; i < 16; i++) gfx.ScreenColors[i] = A.Colors.Rgb(200, 40, 40);
                    ctx.Log($"gfx: screen colors 0-15 red: {gfx.ScreenColors[1]:X8}");
                }
                if (n == 800)
                    A.Game.Texts.Show("Letters: e redrawn as a box, and an added one: Ж.");
                if (n == 650)
                {
                    // Link in other colors: his own sheet, his palettes' colors turned round
                    var now = gfx.Link.Current;
                    var palBytes = (byte[])now.Palette.Clone();
                    for (int i = 0; i + 1 < palBytes.Length; i += 2)
                    {
                        int c = palBytes[i] | palBytes[i + 1] << 8;
                        c = 0x7fff - c;
                        palBytes[i] = (byte)c; palBytes[i + 1] = (byte)(c >> 8);
                    }
                    gfx.Link.Current = new LinkSprite((byte[])now.Sheet.Clone(), palBytes);
                    ctx.Log($"gfx: Link in other colors: changed {gfx.Link.IsChanged}");
                }
                if (n == 900)
                    octo.Look = null;
                if (n == 950)
                {
                    int changed = gfx.All.Count(g => g.IsChanged);
                    gfx.ResetAll();
                    ctx.Log($"gfx: ResetAll: {changed} changed before, {gfx.All.Count(g => g.IsChanged)} after; Link changed {gfx.Link.IsChanged}");
                }
            });
        }

        // PROBE=world: the objects' API's world and data (Triforge.Api) in the running game (with PENEMIES=1
        // PSCRIPT="20-135:32"), logged "world:": the place (Here, Entered / Left), a room and an area changed, the
        // entrances, the dungeons; the items and the game file; a JSON file of the Probe's Data folder (a type's numbers,
        // look and behavior, a new enemy, spawns, texts, an engine text, a palette, a sheet, a bad entry) applied at the
        // start, then written again while the game runs (hot reload: its new values, a section taken out undone).
        if (p == "world")
        {
            // the JSON definitions: written before the engine reads the mods' Data folders
            System.IO.Directory.CreateDirectory(ctx.PathOf("Data"));
            System.IO.Directory.CreateDirectory(ctx.PathOf("Content"));
            var slimePx = new uint[32 * 16];
            for (int fr = 0; fr < 2; fr++)
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                        slimePx[y * 32 + fr * 16 + x] = (x - 7.5) * (x - 7.5) + (y - 9.5 + fr) * (y - 9.5 + fr) < 40 ? 0xff40c040u : 0u;
            GfxPng.Write(ctx.PathOf("Content/slime.png"), new List<ModImage> { new ModImage(32, 16, slimePx) }, 1, transparent: true);
            string Json(int octoHealth, string text, string behavior, bool withTexts) => "{\n" +
                $"  \"types\": {{ \"Octorok\": {{ \"health\": {octoHealth}, \"touchDamage\": 2 }}, \"NoSuchThing\": {{ \"health\": 1 }} }},\n" +
                "  \"enemies\": { \"Slime\": { \"health\": 6, \"contactDamage\": 1, \"look\": { \"image\": \"Content/slime.png\", \"frameWidth\": 16, \"frameTime\": 12 }, " +
                $"\"behavior\": {behavior} }} }},\n" +
                "  \"spawns\": [ { \"area\": \"0x2C\", \"type\": \"Slime\", \"x\": 360, \"y\": 260 }, { \"room\": \"0x104\", \"type\": \"Slime\", \"x\": 300, \"y\": 300 } ],\n" +
                (withTexts ? $"  \"texts\": {{ \"0x1F\": \"{text}\" }},\n  \"engineTexts\": {{ \"pause.continue\": \"From JSON\" }},\n" : "") +
                "  \"palettes\": { \"kPalette_MainSpr\": { \"3\": \"#FF0000\" } }\n}\n";
            string defs = ctx.PathOf("Data/probe.json");
            if (Game.Launch.Get("PDEFS") is { Length: > 0 } extra)
                System.IO.File.Copy(extra, ctx.PathOf("Data/extra.json"), true);   // another file to check (the reference's example)
            System.IO.File.WriteAllText(defs, Json(12, "Message 0x1F from a JSON file.", "{ \"wander\": { \"speed\": 8, \"radius\": 40 } }", true));
            A.Game.Data.Definitions.Applied.Subscribe(d => ctx.Log($"world: applied {System.IO.Path.GetFileName(d.Path)}: {d.Problems.Count} problems{(d.Problems.Count > 0 ? ": " + string.Join(" | ", d.Problems) : "")}; " +
                $"Octorok health {A.Game.Enemies[A.EnemyId.Octorok].Health}, 0x1F changed {A.Game.Texts[MessageId.ZeldaTelepathyHelp].IsChanged}, pause.continue \"{A.Game.Texts.Engine["pause.continue"].Text}\", " +
                $"MainSpr[3] {A.Game.Graphics.Palettes[PaletteId.MainSprites][3]:X8}, Slime {A.Game.ModTypes.Find("Probe.Slime")?.Behavior?.GetType().Name}"));

            // the world: a cucco put in Link's house, a tile and a sprite by it outdoors
            var w = A.Game.World;
            var house = w.Rooms[RoomId.LinksHouse];
            ctx.Log($"world: {house}: {house.Sprites.Count} sprites, {house.Chests.Count} chests, game room {house.IsGame}");
            house.Change(r => r.Sprites.Add(new RoomSprite(SpriteId.Cucco, 18, 20)));
            ctx.Log($"world: {house} now {house.Sprites.Count} sprites, changed {house.IsChanged}");
            var outside = w.Areas[AreaId.LinksHouse];
            int tileBefore = outside.Tile(20, 30);
            outside.SetTile(20, 30, outside.Tile(18, 30) == tileBefore ? 0x0021 : outside.Tile(18, 30));
            ctx.Log($"world: {outside}: large {outside.IsLarge}, dark {outside.IsDarkWorld}, tile (20, 30) {tileBefore:X4} -> {outside.Tile(20, 30):X4} (game's {outside.OriginalTile(20, 30):X4})");
            ctx.Log($"world: {w.Entrances.Count} entrances: {w.Entrances[0]}, {w.Entrances[EntranceId.LinksHouse]}; dungeons: {string.Join(", ", w.Dungeons.Take(4).Select(d => d.Name))}...");
            Game.Events.World.RoomEntered.Subscribe(e => ctx.Log($"world: entered {e.Room}, here {w.Here}, indoors {w.IsIndoors}"));
            Game.Events.World.AreaEntered.Subscribe(e => ctx.Log($"world: entered {e.Area}, here {w.Here}, indoors {w.IsIndoors}"));

            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                if (n == 300)
                {
                    // the items and the game file
                    var items = A.Game.Items;
                    ctx.Log($"world: items: {string.Join(", ", items.Where(i => i.Has).Select(i => $"{i.YItem}{(i.IsEquipment ? i.Equipment.ToString() : "")}={i.Level}"))}; bottles {string.Join(", ", items.Bottles)}");
                    items[ItemId.Hookshot].Give();
                    items[Equipment.Sword].Level = 3;
                    items["boots"].Give();
                    items.Bottles[1].Content = BottleContent.RedPotion;
                    ctx.Log($"world: hookshot {items[ItemId.Hookshot].Level} \"{items[ItemId.Hookshot].Name}\", sword {items[Equipment.Sword].Level} \"{items[Equipment.Sword].Name}\", boots {items["Boots"].Has}, bottle 2 {items.Bottles[1].Name}, equipped {items.Equipped}");
                    var file = A.Game.File;
                    A.Game.Link.Rupees = 500;
                    bool hadCourage = items.Pendants[0].Has;
                    items.Pendants[0].Give();
                    DungeonPrize.Crystal(3).Give();
                    ctx.Log($"world: file {file.Number}: rupees {A.Game.Link.Rupees}, health {A.Game.Link.Health}/{A.Game.Link.MaxHealth}, pendant 1 {hadCourage} -> {items.Pendants[0].Has}, crystal 3 {DungeonPrize.Crystal(3).Has}, progress {A.Game.Story.Progress}, " +
                            $"house flags {A.Game.World.Rooms[RoomId.LinksHouse].Flags:X4}, area 0x2C flags {A.Game.World.Areas[AreaId.LinksHouse].Flags:X2}");
                    var eastern = w.Dungeons[DungeonId.EasternPalace];
                    eastern.HasBigKey = true;
                    eastern.Keys = 2;
                    ctx.Log($"world: {eastern}: big key {eastern.HasBigKey}, map {eastern.HasMap}, keys {eastern.Keys}, prize {eastern.Prize}; Hyrule Castle's big key {w.Dungeons[DungeonId.HyruleCastle].HasBigKey}");
                    eastern.HasBigKey = false;
                    eastern.Keys = 0;
                    if (!hadCourage) items.Pendants[0].Take();
                    DungeonPrize.Crystal(3).Take();
                }
                if (n == 700)
                    ctx.Log($"world: actors near Link: {string.Join(", ", A.Game.Actors.Near(A.Game.Link, 200).Select(a => a.ToString()))}");
                if (n == 760)
                {
                    ctx.Log("world: probe.json written again (hot reload): Octorok 20, a new text, the Slime chasing");
                    System.IO.File.WriteAllText(defs, Json(20, "Message 0x1F changed while the game runs.", "{ \"chase\": { \"speed\": 10 } }", true));
                }
                if (n == 900)
                {
                    ctx.Log("world: probe.json written again without its texts: they go back");
                    System.IO.File.WriteAllText(defs, Json(20, "", "\"still\"", false));
                }
                if (n == 1000)
                    ctx.Log($"world: after: 0x1F changed {A.Game.Texts[MessageId.ZeldaTelepathyHelp].IsChanged}, pause.continue \"{A.Game.Texts.Engine["pause.continue"].Text}\", Octorok health {A.Game.Enemies[A.EnemyId.Octorok].Health}");
            });
        }

        // PROBE=net: the objects' API's network (Triforge.Api) in one game (with PSCRIPT="20-135:32"), logged "net:":
        // a host and players on this PC (127.0.0.1), the local network's browser, typed messages to all and to one, a
        // message type a side does not know (not read), pings with a simulated latency, a full game refusing a player,
        // a shared actor drawn on the other side (a disc 40 pixels right of Link) and smoothed, players leaving, the
        // host leaving (the others told).
        if (p == "net")
        {
            var host = A.Game.Net.Session;
            var c1 = A.Game.Net.Add(new A.NetSession());
            var c2 = A.Game.Net.Add(new A.NetSession());
            var c3 = A.Game.Net.Add(new A.NetSession());
            void Watch(A.NetSession s, string who)
            {
                s.Connected.Subscribe(() => ctx.Log($"net: {who}: in as {s.Me}"));
                s.Disconnected.Subscribe(why => ctx.Log($"net: {who}: out: {why}"));
                s.PeerJoined.Subscribe(peer => ctx.Log($"net: {who}: {peer} joined"));
                s.PeerLeft.Subscribe(e => ctx.Log($"net: {who}: {e.Peer} left ({e.Reason})"));
                s.On<NetChat>((from, m) => ctx.Log($"net: {who} got from {from}: \"{m.Text}\""));
            }
            Watch(host, "host"); Watch(c1, "c1"); Watch(c2, "c2"); Watch(c3, "c3");
            c2.Register<NetSecret>();
            c1.Register<NetSecret>();   // c1 sends it; the host and c3 know it not: only c2 reads it
            c2.On<NetSecret>((from, m) => ctx.Log($"net: c2 got a secret from {from}: {m.Code}"));
            var dot = new uint[16 * 16];
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) if ((x - 7.5) * (x - 7.5) + (y - 7.5) * (y - 7.5) < 40) dot[y * 16 + x] = 0xffff40ffu;
            A.Game.Net.AddLook("probe.ghost", new A.Look(new ModImage(16, 16, dot)));
            host.RemoteAdded.Subscribe(r => ctx.Log($"net: host sees {r.Name} (look {r.LookName})"));
            host.RemoteRemoved.Subscribe(r => ctx.Log($"net: host lost {r.Name}"));
            A.LanBrowser browser = null;
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                if (n == 100)
                {
                    host.MaxPlayers = 3;
                    host.Info = "probe";
                    // 127.0.0.1 only, no announce: nothing the Windows firewall asks about (PNETLAN=1: every address, the
                    // local network's browser too - the firewall may ask, on the screen)
                    bool lan = Game.Launch.Get("PNETLAN") == "1";
                    host.Host("Host", port: 0, transport: lan ? null : new A.TcpTransport(System.Net.IPAddress.Loopback), announce: lan);
                    browser = lan ? A.Game.Net.Browse() : null;
                    ctx.Log($"net: hosting on port {host.Port}");
                }
                if (n == 110) c1.Join("127.0.0.1", host.Port, "Ann");
                if (n == 120) c2.Join("127.0.0.1", host.Port, "Bob");
                if (n == 130) c3.Join("127.0.0.1", host.Port, "Cid");   // the fourth: refused
                if (n == 250)
                {
                    if (browser != null)
                    {
                        ctx.Log($"net: lan games: {string.Join(", ", browser.Games.Select(g => $"{g.Name} {g.Address}:{g.Port} {g.Players} players api {g.Api} \"{g.Info}\""))}");
                        browser.Stop();
                    }
                    ctx.Log($"net: host's peers {string.Join(", ", host.Peers)}; c1's {string.Join(", ", c1.Peers)}; c1 is {c1.Me}, host {c1.IsHost}");
                    c1.Send(new NetChat { Text = "hello all, from Ann" });
                    c1.Send(c2.Me != null ? c1.Peers.First(x => x.Id == c2.Me.Id) : null, new NetChat { Text = "only for Bob" });
                    host.Send(new NetChat { Text = "the host speaks" });
                    c1.Send(new NetSecret { Code = 42 });
                }
                if (n == 400)
                {
                    ctx.Log($"net: pings: host sees {string.Join(", ", host.Others.Select(x => $"{x.Name} {x.Ping} ms"))}; c1 sees host {c1.Peers.First(x => x.IsHost).Ping} ms");
                    c1.SimulatedLatency = 150;
                }
                if (n == 600)
                {
                    ctx.Log($"net: with 150 ms simulated on Ann's side: host sees Ann {host.Others.First(x => x.Name == "Ann").Ping} ms, Ann sees host {c1.Peers.First(x => x.IsHost).Ping} ms");
                    c1.SimulatedLatency = 0;
                    var link = A.Game.Link;
                    // 40 pixels right of Link, sliding right 24 pixels a state (20 a second): drawn in between
                    int step = 0;
                    c1.Share("link", () => new A.NetSession.SyncState { X = link.X + 40 + (step++ % 4) * 24, Y = link.Y, Facing = link.Facing }, "probe.ghost");
                }
                if (n > 640 && n <= 652)
                    ctx.Log($"net: f{n} remote x {host.Remotes.FirstOrDefault()?.X}");
                if (n > 600 && n <= 690 && n % 15 == 0)
                {
                    var r = host.Remotes.FirstOrDefault();
                    ctx.Log($"net: f{n} remote {r?.ToString() ?? "-"} here {r?.IsHere}; Link {A.Game.Link.X},{A.Game.Link.Y}; sent {c1.BytesSent} B, host got {host.BytesReceived} B");
                }
                if (n == 700)
                {
                    c1.Unshare("link");
                    c2.Leave();
                }
                if (n == 760)
                    host.Leave("the host closed the game");
                if (n == 820)
                    ctx.Log($"net: after: host in {host.IsConnected}, c1 in {c1.IsConnected}, c2 in {c2.IsConnected}, c3 in {c3.IsConnected}");
            });
        }

        // PROBE=udp: the UDP transport (Triforge.Api.UdpTransport) on this PC (127.0.0.1), logged "udp:": a host requiring
        // the same game and a player, both with 40-60 ms of lag and 10 % of loss simulated; 300 messages sent whole
        // and in order (all must come, in order), 300 that may be lost (most come); the ping, the round trip and the
        // loss measured; the fingerprint's differences told for another version of a mod; the player leaving.
        if (p == "udp")
        {
            var hostT = new A.UdpTransport(System.Net.IPAddress.Loopback);
            var c1T = new A.UdpTransport(System.Net.IPAddress.Loopback);
            hostT.SimulateLag(40, 60, 10);
            c1T.SimulateLag(40, 60, 10);
            var host = A.Game.Net.Session;
            var c1 = A.Game.Net.Add(new A.NetSession());
            int got = 0, inOrder = 0, gotU = 0, last = -1;
            host.On<NetSeq>((from, m) => { got++; if (m.N == last + 1) inOrder++; last = m.N; });
            host.On<NetSeqU>((from, m) => gotU++);
            host.PeerJoined.Subscribe(peer => ctx.Log($"udp: host: {peer} joined, differences: {peer.Differences.Count}"));
            c1.Connected.Subscribe(() => ctx.Log($"udp: c1: in as {c1.Me}"));
            c1.Disconnected.Subscribe(why => ctx.Log($"udp: c1: out: {why}"));
            host.PeerLeft.Subscribe(e => ctx.Log($"udp: host: {e.Peer} left ({e.Reason})"));
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                if (n == 100)
                {
                    host.RequireSameGame = true;
                    host.Host("Host", port: 0, transport: hostT, announce: false);
                    ctx.Log($"udp: hosting on port {host.Port}");
                }
                if (n == 110) c1.Join("127.0.0.1", host.Port, "Ann", c1T);
                if (n == 200)
                    for (int i = 0; i < 300; i++)
                    {
                        c1.Send(new NetSeq { N = i });
                        c1.SendUnreliable(new NetSeqU { N = i });
                    }
                if (n == 600)
                {
                    ctx.Log($"udp: reliable: {got}/300 came, {inOrder} in order; unreliable: {gotU}/300 came");
                    ctx.Log($"udp: ping: host sees Ann {host.Others.FirstOrDefault()?.Ping} ms, Ann sees host {c1.Peers.FirstOrDefault(x => x.IsHost)?.Ping} ms; " +
                            $"transport: round trip {hostT.RoundTrip(1)} ms, loss {hostT.PacketLoss(1):0.#} %");
                    var fp = Triforge.Engine.Play.SessionFingerprint.Current();
                    var other = Triforge.Engine.Play.SessionFingerprint.FromJson(fp.ToJson());
                    if (other.Mods.Count > 0)
                        other.Mods[0] = other.Mods[0] with { Version = "9.9.9" };
                    other.Mods.Add(new Triforge.Engine.Play.ModPrint("Nope", "Some mod", "1.0.0", "x"));
                    ctx.Log($"udp: fingerprint {fp.Hash()}, mods {string.Join(" ", fp.Mods.Select(m => m.Id + "@" + m.Version))}; same as itself: {fp.Differences(fp).Count == 0}");
                    foreach (var d in fp.Differences(other, "Bob"))
                        ctx.Log("udp: differs: " + d);
                }
                if (n == 700) c1.Leave();
                if (n == 760) host.Leave("the host closed the game");
            });
        }

        // PROBE=replay: Game.Replay, logged "replay:": 600 frames recorded from frame 300 (the PSCRIPT's buttons), saved
        // to the profile's replays folder, read back and played from its start at frame 901; once it ended, the game's
        // hash must be the one at the end of the recording. Then a state captured in memory and put back at once: the
        // same hash.
        if (p == "replay")
        {
            int n = 0;
            ulong endHash = 0;
            bool ended = false;
            A.Game.Replay.Ended.Subscribe(() => ended = true);
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                if (n == 300)
                {
                    A.Game.Replay.Record();
                    ctx.Log($"replay: recording from {Triforge.ZeldaGame.ZeldaRtl.StateHash():x16}, Link {A.Game.Link.X},{A.Game.Link.Y}");
                }
                if (n == 900)
                {
                    var rec = A.Game.Replay.StopRecording();
                    endHash = Triforge.ZeldaGame.ZeldaRtl.StateHash();
                    string path = rec.Save("probe.tfreplay");
                    System.IO.File.WriteAllText(path + ".hash", endHash.ToString("x16"));   // for PROBE=replayfile
                    ctx.Log($"replay: {rec.Frames} frames recorded, end {endHash:x16}, Link {A.Game.Link.X},{A.Game.Link.Y}; file {System.IO.Path.GetFileName(path)} {new System.IO.FileInfo(path).Length} bytes");
                }
                if (n == 901)
                {
                    var problems = A.Game.Replay.Play(A.ReplayRecord.Load("probe.tfreplay"));
                    ctx.Log($"replay: playing: {(problems.Count == 0 ? "yes" : string.Join(" ", problems))}, back at Link {A.Game.Link.X},{A.Game.Link.Y}, length {A.Game.Replay.Length}");
                }
                if (ended)
                {
                    ended = false;
                    ulong h = Triforge.ZeldaGame.ZeldaRtl.StateHash();
                    ctx.Log($"replay: ended at frame {n}: {h:x16}, Link {A.Game.Link.X},{A.Game.Link.Y}: {(h == endHash ? "the same as recorded" : "DIFFERENT from the recording")}");
                    var s = Triforge.ZeldaGame.ZeldaRtl.CaptureState();
                    Triforge.ZeldaGame.ZeldaRtl.RestoreState(s);
                    ctx.Log($"replay: a state captured and put back: {(Triforge.ZeldaGame.ZeldaRtl.StateHash() == h ? "same hash" : "DIFFERENT hash")}, {s.ToBytes().Length} bytes");
                }
                if (n == 1000 && A.Game.Replay.IsPlaying)
                    ctx.Log($"replay: playing, frame {A.Game.Replay.Position}/{A.Game.Replay.Length}");
            });
        }

        // PROBE=replayfile (after PROBE=replay, with PKEEPSAVE=1): the replay that run saved, played by this new run of
        // the game at frame 200; once ended the game's hash must be the one that run wrote beside it.
        if (p == "replayfile")
        {
            int n = 0;
            bool ended = false;
            A.Game.Replay.Ended.Subscribe(() => ended = true);
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++n == 200)
                {
                    var problems = A.Game.Replay.Play(A.ReplayRecord.Load("probe.tfreplay"));
                    ctx.Log($"replayfile: playing: {(problems.Count == 0 ? "yes" : string.Join(" ", problems))}");
                }
                if (ended)
                {
                    ended = false;
                    string want = System.IO.File.ReadAllText(System.IO.Path.Combine(A.GameReplay.Folder, "probe.tfreplay.hash"));
                    string h = Triforge.ZeldaGame.ZeldaRtl.StateHash().ToString("x16");
                    ctx.Log($"replayfile: ended: {h}, recorded {want}: {(h == want ? "the same" : "DIFFERENT")}");
                }
            });
        }

        // PROBE=inspector (with PENEMIES=1 PSCRIPT="20-135:32" SET="system.debugMode=true"): the debug overlay and its
        // hitboxes on at frame 300 (a line of the Probe's on it); the inspector opened at frame 600
        // on its Actors tab; R taps (TF_HOLD "640-642:2048;680-682:2048;...") go through the others, shots between them
        // (630;670;710;750;790;830;870). Without the debug mode it does not open (logged). A network session hosted on
        // 127.0.0.1 so its tab has something.
        if (p == "inspector")
        {
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                if (n == (Game.Launch.Get("POVERLAYAT") is { } at ? int.Parse(at) : 300))
                {
                    // the debug overlay (F3) and its hitboxes, a mod's own lines on it
                    A.Game.Ui.Debug.IsOn = true;
                    A.Game.Ui.Debug.Hitboxes = true;
                    A.Game.Ui.Debug.Add("Probe", () => $"probe frame {n}\nsecond line");
                    ctx.Log($"inspector: overlay {A.Game.Ui.Debug.IsOn}, hitboxes {A.Game.Ui.Debug.Hitboxes}");
                }
                if (n % 60 == 0 && n > 600)
                    ctx.Log($"inspector: frame {n} under the inspector");
                if (n == 590)
                    A.Game.Net.Session.Host("Probe", 0, new A.TcpTransport(System.Net.IPAddress.Loopback), announce: false);
                if (n == 600)
                {
                    ctx.Log($"inspector: available {A.Game.Ui.Inspector.IsAvailable}");
                    A.Game.Ui.Inspector.Running = Game.Launch.Get("PINSPRUN") == "1";   // the game going on under it
                    A.Game.Ui.Inspector.Open("Actors");
                }
            });
        }

        // PROBE=features: the game's features in RAM and the game file whose options apply, every 120 frames.
        if (p == "features")
        {
            int n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++n % 120 == 0)
                    ctx.Log($"frame {n}: module {Game.World.Module}, file {Triforge.Engine.Settings.SettingsStore.CurrentFile}, features {Triforge.ZeldaGame.Features.enhanced_features0:x8}, big wallet {(Triforge.ZeldaGame.Features.enhanced_features0 & Triforge.ZeldaGame.Features.kFeatures0_CarryMoreRupees) != 0}");
            });
        }

        // PROBE=controls: the Controls API (bindings, swap, refusal, settings.json, reset) and that the game reads it.
        if (p == "controls")
        {
            string Line(string section) => section == "KeyMap" ? Triforge.Engine.Settings.SettingsStore.General.Controls.Keyboard
                : Triforge.Engine.Settings.SettingsStore.General.Controls.Gamepad;   // as written in settings.json
            string Show() => string.Join(" ", Game.Controls.All.Select(b => $"{b}={Game.Controls.Keyboard(b)?.Name}/{Game.Controls.Controller(b)?.Name}"));
            ctx.Log("controls start: " + Show());
            var j = ControlInput.OfKey(Microsoft.Xna.Framework.Input.Keys.J);
            ctx.Log("set B=J: " + (Game.Controls.Set(Buttons.B, j, out var sw1) ?? "ok") + " swapped " + sw1);
            ctx.Log("set Y=J: " + (Game.Controls.Set(Buttons.Y, j, out var sw2) ?? "ok") + " swapped " + sw2 + " -> B=" + Game.Controls.Keyboard(Buttons.B)?.Name + " Y=" + Game.Controls.Keyboard(Buttons.Y)?.Name);
            ctx.Log("set A=Escape: " + (Game.Controls.Set(Buttons.A, ControlInput.OfKey(Microsoft.Xna.Framework.Input.Keys.Escape), out _) ?? "ok"));
            ctx.Log("set A=F5: " + (Game.Controls.Set(Buttons.A, ControlInput.OfKey(Microsoft.Xna.Framework.Input.Keys.F5), out _) ?? "ok"));
            ctx.Log("ini KeyMap: " + Line("KeyMap"));
            ctx.Log("ini GamepadMap: " + Line("GamepadMap"));
            Game.Controls.ResetAll();
            ctx.Log("after reset: " + Show());
            ctx.Log("ini KeyMap after reset: " + Line("KeyMap"));
        }

        // PROBE=borders: the open world's step 0 (docs/dev/open-world.md): every border between two areas of the Light
        // and Dark World, for each step of the story that changes the sprite sets (Light World: 0 = before Agahnim's rain
        // ends, 1 = the middle, 2 = after the Master Sword's pedestal... as Sprite_LoadGraphicsProperties_light_world_only),
        // open when both sides draw with the same things (sprite set, sprite palette, aux tiles, BG palette, no fog),
        // else fade. One line per cell: "cell W PH C head H gfx G spal P aux A bgpal B music M", then
        // "border W PH C D open|fade why" (D = right / down neighbour).
        if (p == "borders")
        {
            // both worlds as the game draws them (WorldMapArt.RenderScreen, the X map's), 4096 x 4096 RGBA each, written
            // as borders_world0.raw / borders_world1.raw in the test copy, once Link plays
            bool drawn = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (drawn || !Game.World.IsPlaying) return;
                drawn = true;
                var art = Type.GetType("Triforge.Host.Rendering.WorldMapArt, Triforge");
                var render = art?.GetMethod("RenderScreen");
                if (render == null) { ctx.Log("borders: no WorldMapArt.RenderScreen"); return; }
                for (int w = 0; w < 2; w++)
                {
                    var px = new uint[4096 * 4096];
                    for (int sc = 0; sc < 64; sc++)
                        render.Invoke(null, new object[] { w, px, sc });
                    var bytes = new byte[px.Length * 4];
                    Buffer.BlockCopy(px, 0, bytes, 0, bytes.Length);
                    File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, $"borders_world{w}.raw"), bytes);
                    ctx.Log($"borders: world {w} drawn");
                }
                // the visible test: the 256 pixels past each border drawn with the graphics of the area on the other side,
                // against their own: the share of pixels that look different (a channel off by more than 24)
                var bf = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                var gr = Type.GetType("Triforge.Api.GraphicsRegistry, Triforge.Api").GetField("Instance", bf)?.GetValue(null)
                    ?? Type.GetType("Triforge.Api.GraphicsRegistry, Triforge.Api").GetProperty("Instance", bf).GetValue(null);
                var om = Type.GetType("Triforge.Api.OverworldMap, Triforge.Api").GetField("Instance", bf).GetValue(null);
                var tilePx = gr.GetType().GetMethod("TilePixels");
                var scrMap = om.GetType().GetMethod("GameScreenMap");
                var hd = Game.Data.Tables.Get<byte>("kOverworldAreaHeads");
                static bool Diff(uint a, uint b)
                {
                    for (int sh = 0; sh < 24; sh += 8)
                        if (Math.Abs((int)(a >> sh & 255) - (int)(b >> sh & 255)) > 24) return true;
                    return false;
                }
                // cell `cell` (its 16-px tiles in the half next to the border, side: 0 left, 1 right, 2 top, 3 bottom) drawn as `asArea`
                double Share(int w, int cell, int side, int asArea)
                {
                    var map = (int[,])scrMap.Invoke(om, new object[] { cell | w << 6 });
                    int own = hd[cell] | w << 6, diff = 0, all = 0;
                    for (int ty = 0; ty < 32; ty++)
                        for (int tx = 0; tx < 32; tx++)
                        {
                            bool near = side switch { 0 => tx < 16, 1 => tx >= 16, 2 => ty < 16, _ => ty >= 16 };
                            if (!near) continue;
                            var a = (uint[])tilePx.Invoke(gr, new object[] { own, map[ty, tx], false });
                            var b = (uint[])tilePx.Invoke(gr, new object[] { asArea, map[ty, tx], false });
                            for (int i = 0; i < 256; i++) { all++; if (Diff(a[i], b[i])) diff++; }
                        }
                    return 100.0 * diff / all;
                }
                for (int w = 0; w < 2; w++)
                    for (int c = 0; c < 64; c++)
                        foreach (int d in new[] { c + 1, c + 8 })
                        {
                            if ((d == c + 1 && (c & 7) == 7) || d >= 64 || hd[c] == hd[d]) continue;
                            bool right = d == c + 1;
                            double ab = Share(w, d, right ? 0 : 2, hd[c] | w << 6);   // d's near half seen from c
                            double ba = Share(w, c, right ? 1 : 3, hd[d] | w << 6);   // c's near half seen from d
                            ctx.Log($"visible {w} {c:x2} {d:x2} {ab:F1} {ba:F1}");
                        }
                // the engine's own measure (IWorldRules.AreaLookDifference, OverworldLooks): every pair of neighbouring areas
                var seenPairs = new HashSet<(int, int)>();
                for (int w = 0; w < 2; w++)
                    for (int c = 0; c < 64; c++)
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int x = (c & 7) + dx, y = (c >> 3) + dy;
                                if ((uint)x >= 8 || (uint)y >= 8) continue;
                                int a = hd[c] | w << 6, b = hd[y * 8 + x] | w << 6;
                                if (a == b || !seenPairs.Add((a, b))) continue;
                                ctx.Log($"looks {a:x2} {b:x2} {Triforge.ZeldaGame.GameHost.World.AreaLookDifference(a, b)}");
                            }
            });
            var heads = Game.Data.Tables.Get<byte>("kOverworldAreaHeads");
            byte U8(int idx, int i) => Triforge.ZeldaGame.Assets.GetAssetU8(idx, i);
            byte[] gfx = Triforge.ZeldaGame.Assets.GetAssetPtr(Triforge.ZeldaGame.Assets.kOverworldSpriteGfx_idx);
            int gfxOff = Triforge.ZeldaGame.Assets.GetAssetOffset(Triforge.ZeldaGame.Assets.kOverworldSpriteGfx_idx);
            byte[] pal = Triforge.ZeldaGame.Assets.GetAssetPtr(Triforge.ZeldaGame.Assets.kOverworldSpritePalettes_idx);
            int palOff = Triforge.ZeldaGame.Assets.GetAssetOffset(Triforge.ZeldaGame.Assets.kOverworldSpritePalettes_idx);
            for (int w = 0; w < 2; w++)
                for (int ph = 0; ph < (w == 0 ? 3 : 1); ph++)
                {
                    (int g, int sp, int aux, int bg) Props(int head)
                    {
                        int sc = head | w << 6;
                        int t = w == 0 ? ph * 64 + head : 0xc0 + head;
                        return (gfx[gfxOff + t], pal[palOff + t], U8(Triforge.ZeldaGame.Assets.kOverworldAuxTileThemeIndexes_idx, sc), U8(Triforge.ZeldaGame.Assets.kOverworldBgPalettes_idx, sc));
                    }
                    for (int c = 0; c < 64; c++)
                    {
                        var cp = Props(heads[c]);
                        ctx.Log($"cell {w} {ph} {c:x2} head {heads[c]:x2} gfx {cp.g:x2} spal {cp.sp:x2} aux {cp.aux:x2} bgpal {cp.bg:x2}");
                    }
                    for (int c = 0; c < 64; c++)
                        foreach (int d in new[] { c + 1, c + 8 })
                        {
                            if ((d == c + 1 && (c & 7) == 7) || d >= 64 || heads[c] == heads[d])
                                continue;
                            var a = Props(heads[c]);
                            var b = Props(heads[d]);
                            var why = new List<string>();
                            if (a.g != b.g) why.Add("sprites");
                            if (a.sp != b.sp) why.Add("spritepal");
                            if (a.aux != b.aux) why.Add("tiles");
                            if (a.bg != b.bg) why.Add("bgpal");
                            if (heads[c] == 0 || heads[d] == 0) why.Add("fog");
                            ctx.Log($"border {w} {ph} {c:x2} {d:x2} {(why.Count == 0 ? "open" : "fade " + string.Join(",", why))}");
                        }
                }
        }

        // PROBE=owtour (the open world, docs/dev/open-world.md; with FILESET="openWorld=true"): Link walks a snake through
        // every cell of a world (POWWORLD=0 Light, 1 Dark: warped there first), row by row, along each row's middle,
        // the d-pad held as a player would; when something stops him he is pushed 8 pixels on (the camera still follows
        // his walk). Logged: every area change ("owtour: area A -> B sub S" - sub 0: no transition), the camera far from
        // Link ("owtour: CAMERA"), a transition or a fade, a building entered (he is put back outdoors), the end.
        // PROBE=achievements: a mod's achievements through the API: one added in C# (unlocked 300 frames into play) and one
        // with a goal (progress 1 each 100 frames, goal 3); logged "ach:" (added, the original game's set, each unlocked).
        if (p == "achievements")
        {
            var once = ctx.Achievements.Add("probe_once", "Probe Once", "Unlocked by the Probe after 300 frames.");
            var count = ctx.Achievements.Add("probe_count", "Probe Counts", "Three steps of 100 frames.", goal: 3);
            ctx.Log($"ach: added {once.Id}, {count.Id}; all {Game.Achievements.All.Count}, original {Game.Achievements.Original.Count()}");
            Game.Achievements.Unlocked.Subscribe(e => ctx.Log($"ach: unlocked {e.Achievement.Id} wasDone {e.WasDone} clean {e.Achievement.Clean}"));
            int at = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || !Game.Achievements.Enabled) return;
                at++;
                if (at == 300) ctx.Log($"ach: unlock once -> {once.Unlock()}");
                if (at % 100 == 0 && at <= 300) { count.Progress = at / 100; ctx.Log($"ach: count {count.Progress}/{count.Goal}"); }
                if (at == 320) ctx.Log("ach: state " + string.Join(", ", Game.Achievements.All.Select(a => a.ToString())));
            });
        }
        // PFLAWLESS=0 / 1 (with PROBE=room:00C8, the Eastern Palace's boss room, and PFLAWLESSSET=374=00: set at the first frame of play): a boss beaten
        // without being hurt, seen by the achievements: 60 frames in the room, Link loses a heart (1) or not (0), then
        // at 120 the pendant's bit is set as the game sets it when Link takes it; logged "flawless:" (the achievements).
        if (Game.Launch.Get("PFLAWLESS") is { Length: > 0 } flawlessHurt)
        {
            int fn = 0;
            bool fset = false;
            int fRoom = Convert.ToInt32(Game.Launch.Get("PFLAWLESSROOM") ?? "c8", 16);   // PFLAWLESSROOM: the room it happens in (00C9: the Eastern Palace's real entrance)
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!fset && Game.World.IsPlaying)
                {
                    fset = true;   // the game file's bytes set at its first frame of play, before Link goes to the room
                    foreach (var set in (Game.Launch.Get("PFLAWLESSSET") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                        Game.File[Convert.ToInt32(set.Split('=')[0], 16)] = Convert.ToInt32(set.Split('=')[1], 16);
                }
                if (!Game.World.IsPlaying || !Game.World.IsIndoors || RoomNumbers.Now != fRoom || fn > 200) return;
                fn++;
                if (fn == 60 && flawlessHurt == "1") { Game.Link.Health -= 8; ctx.Log($"flawless: Link hurt, health {Game.Link.Health}"); }
                if (fn == 120) { Game.File[0x374] |= 4; ctx.Log("flawless: pendant of courage set"); }
                if (fn == 180)
                    ctx.Log("flawless: eastern " + Game.Achievements["game.eastern"] + ", " + Game.Achievements["game.eastern_flawless"] + ", " + Game.Achievements["game.spotless_courage"] + $" (palace index x2 {Triforge.ZeldaGame.Ram.cur_palace_index_x2:x})");
            });
        }
        // PACHSIM=pond / chickens (outdoors; chickens with PENEMIES=1): the achievements' counted challenges fed as the game
        // would: pond, the Pond of Happiness's counter goes 30, 60, 90, then 20 (a wish granted takes 100 off: 120 thrown);
        // chickens, an avenger cucco (type 0x0B, sprite_C set, as Cucco_SummonAvenger makes them) kept near Link for 35
        // seconds, Link not hurt. Logged "achsim:".
        if (Game.Launch.Get("PACHSIM") is { Length: > 0 } achSim)
        {
            int an = 0;
            if (achSim == "chickens")
                Game.Events.Player.Damaging.Subscribe(a => a.Cancel = true);
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors || an > 2400) return;
                an++;
                if (achSim == "pond" && an is 100 or 110 or 120 or 130)
                {
                    Game.File[0x36a] = an switch { 100 => 30, 110 => 60, 120 => 90, _ => 20 };
                    ctx.Log($"achsim: pond {Game.File[0x36a]}, make_a_wish {Game.Achievements["game.make_a_wish"]}");
                }
                if (achSim == "chickens" && an % 30 == 0 && an <= 35 * 60)
                {
                    bool any = false;
                    for (int k = 0; k < 16; k++)
                        any |= Game.Memory.sprite_state[k] != 0 && Game.Memory.sprite_type[k] == 0x0b && Game.Memory.sprite_C[k] != 0;
                    if (!any)
                    {
                        int j = Triforge.ZeldaGame.Sprite.Sprite_SpawnDynamically(0, 0x0b, out Triforge.ZeldaGame.Sprite.SpriteSpawnInfo _);
                        if (j >= 0)
                        {
                            Game.Memory.sprite_C[j] = 1;
                            Triforge.ZeldaGame.Sprite.Sprite_SetX(j, (ushort)(Game.Link.X + 40));
                            Triforge.ZeldaGame.Sprite.Sprite_SetY(j, (ushort)Game.Link.Y);
                        }
                    }
                    if (an % 600 == 0) ctx.Log($"achsim: chickens t{an}, fowl_play {Game.Achievements["game.fowl_play"]}");
                }
                if (an == 2200) ctx.Log($"achsim: end, make_a_wish {Game.Achievements["game.make_a_wish"]}, fowl_play {Game.Achievements["game.fowl_play"]}");
            });
        }
        // PINVINCIBLE=1: Link takes no damage (a test among enemies).
        if (Game.Launch.Get("PINVINCIBLE") == "1")
            Game.Events.Player.Damaging.Subscribe(a => a.Cancel = true);
        // POAMLOG=N: the OAM the game made (WRAM 0x800, 128 entries) each frame, N frames: "oam f n: x,y,tile,attr ..." of
        // the visible entries (a sprite flickering: an entry there one frame and gone the next).
        if (int.TryParse(Game.Launch.Get("POAMLOG"), out int oamFrames))
        {
            int of = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || of >= oamFrames) return;
                of++;
                var ram = Triforge.ZeldaGame.Ram.g_ram;
                var sb = new System.Text.StringBuilder();
                int n = 0;
                for (int i = 0; i < 128; i++)
                {
                    int x = ram[0x800 + i * 4], y = ram[0x801 + i * 4], t = ram[0x802 + i * 4], at = ram[0x803 + i * 4];
                    if (y >= 0xe0) continue;
                    n++;
                    sb.Append($" {i}:{x},{y},{t:x2},{at:x2}");
                }
                ctx.Log($"oam f{of} n{n} link {Game.Link.X:x},{Game.Link.Y:x} dark {Triforge.ZeldaGame.Ram.hdr_dungeon_dark_with_lantern} want {Triforge.ZeldaGame.Ram.dung_want_lights_out},{Triforge.ZeldaGame.Ram.dung_want_lights_out_copy} mod {Game.Memory.main_module_index:x}.{Game.Memory.submodule_index:x}:" + (Game.Launch.Get("POAMLIST") == "0" ? "" : sb.ToString()));
            });
        }
        // PMUSIC=1: the song each time it changes: the area, what the game asks (music_control) and what it plays (music_unk1).
        if (Game.Launch.Get("PMUSIC") == "1")
        {
            int wasSong = -1, wasMusicArea = -1;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                int song = Triforge.ZeldaGame.Ram.music_unk1, at = Game.World.IsIndoors ? -1 : Game.Memory.overworld_area_index;
                if (song == wasSong && at == wasMusicArea || song == 0xf1) return;
                wasSong = song; wasMusicArea = at;
                ctx.Log($"music: area {at:x} plays {song:x2} (asked {Game.Memory.music_control:x2}), its list {(at < 0 ? 0 : Triforge.ZeldaGame.Ram.Get_overworld_music(at)):x2}");
            });
        }
        // PHUDTILES=51,fa: those tiles of the text layer (the HUD's) in the log, their colours 0-3 a point, at frame 200 of play
        if (Game.Launch.Get("PHUDTILES") is { Length: > 0 } hudTiles)
        {
            int frame = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || ++frame != 200) return;
                var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                int[] tiles = hudTiles.Split(',').Select(t => Convert.ToInt32(t, 16)).ToArray();
                for (int row = 0; row < 8; row++)
                    ctx.Log("tiles " + string.Join("|", tiles.Select(t =>
                    {
                        int at = 0x7000 + t * 8 + row, w = at < 0x8000 ? ppu.vram[at] : ppu.pastVram is { } past && at - 0x8000 - ppu.pastVramFrom is >= 0 and var i0 && i0 < past.Length ? past[i0] : 0;
                        return string.Concat(Enumerable.Range(0, 8).Select(i => (w >> 7 - i & 1) | (w >> 15 - i & 1) << 1));
                    })));
            });
        }
        if (p == "owtour")
        {
            int world = Game.Launch.Get("POWWORLD") == "1" ? 0x40 : 0;
            int n = 0, row = 0, lastArea = -1, lastX = -1, lastY = -1, still = 0, phase = 0, bestProg = int.MinValue;
            bool right = true, done = false;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (!done && Game.Memory.main_module_index == 14 && n % 16 < 2) { e.Held |= Buttons.A; return; }   // a text box: closed
                if (done || phase != 2 || !Game.World.IsPlaying || Game.World.IsIndoors) return;
                int ty = row * 512 + 256;
                int ly = Game.Link.Y;
                Buttons b = right ? Buttons.Right : Buttons.Left;
                if (ly < ty - 8) b |= Buttons.Down;
                else if (ly > ty + 8) b |= Buttons.Up;
                e.Held = (e.Held & ~(Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right)) | b;
            });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (done) return;
                n++;
                var mem = Game.Memory;
                if (phase == 0 && Game.World.IsPlaying && !Game.World.IsIndoors && n > 30)
                {
                    phase = 1;
                    row = int.TryParse(Game.Launch.Get("POWROW"), out int r0) ? r0 : 0;   // POWROW: the first row
                    int h0 = Triforge.ZeldaGame.Overworld.GameAreaHead(row * 8);
                    Game.World.ModWorlds.Warp(null, h0 | world, 4, (row - (h0 >> 3)) * 32 + 16);
                    ctx.Log($"owtour: start world {world:x2}");
                    return;
                }
                if (phase == 1)
                {
                    if (Game.World.IsPlaying && mem.main_module_index == 9 && mem.submodule_index == 0) phase = 2;
                    return;
                }
                if (phase != 2) return;
                int area = mem.overworld_area_index;
                int lx = Game.Link.X, ly = Game.Link.Y;
                if (mem.main_module_index != 9)
                {
                    if (mem.main_module_index is 7 or 6 or 8 or 0x0f or 0x10)
                    {
                        if (Game.World.IsIndoors && mem.main_module_index == 7 && mem.submodule_index == 0)
                        {
                            ctx.Log($"owtour: entered a building at {lx:x},{ly:x}; put back outdoors");
                            int cell = ((row * 512 + 256) >> 9) * 8 + Math.Clamp((lastX + (right ? 64 : -64)) >> 9, 0, 7);
                            Game.World.ModWorlds.Warp(null, Triforge.ZeldaGame.Overworld.GameAreaHead(cell) | world, ((lastX + (right ? 64 : -64)) & 0x1ff) >> 4, 16);
                            phase = 1;
                        }
                    }
                    return;
                }
                if (area != lastArea)
                {
                    ctx.Log($"owtour: area {lastArea:x2} -> {area:x2} sub {mem.submodule_index} link {lx:x},{ly:x} cam {mem.BG2HOFS_copy2:x},{mem.BG2VOFS_copy2:x}");
                    lastArea = area;
                }
                if (mem.submodule_index != 0 && n % 30 == 0)
                    ctx.Log($"owtour: TRANSITION sub {mem.submodule_index} area {area:x2} link {lx:x},{ly:x}");
                if (mem.submodule_index == 0)
                {
                    int sx = lx - mem.BG2HOFS_copy2, sy = ly - mem.BG2VOFS_copy2;
                    if (sx < -16 || sx > 272 || sy < -16 || sy > 240)
                        ctx.Log($"owtour: CAMERA link {lx:x},{ly:x} cam {mem.BG2HOFS_copy2:x},{mem.BG2VOFS_copy2:x} area {area:x2}");
                }
                Game.Link.Heal(160);
                if (n % 1000 == 0)
                    ctx.Log($"owtour: at {lx:x},{ly:x} area {area:x2} row {row} sub {mem.submodule_index}");
                if (mem.submodule_index != 0) { still = 0; return; }
                // stuck: no progress along the row for a while (a wiggle against a wall counts as none)
                int prog = right ? lx : -lx;
                if (prog > bestProg + 4) { bestProg = prog; still = 0; } else still++;
                lastX = lx; lastY = ly;
                if (still >= 40)
                {
                    // pushed on, never across a cell's edge (the game would not see Link change area)
                    int ty = row * 512 + 256;
                    int nx = lx, ny = ly;
                    if (Math.Abs(ly - ty) > 8) ny += ly < ty ? 8 : -8;
                    else nx += right ? 8 : -8;
                    // (across an open border the game sees Link change area; a fade border must be walked through)
                    int AreaAt(int x, int y) => Triforge.ZeldaGame.Overworld.GameAreaHead(Math.Clamp(y >> 9, 0, 7) * 8 + Math.Clamp(x >> 9, 0, 7)) | world;
                    bool Fade(int x, int y) => AreaAt(x, y) != area && !Triforge.ZeldaGame.OpenWorld.LooksAlike(area, AreaAt(x, y));
                    bool cross = Fade(nx, ny) || Fade(nx + 15, ny) || Fade(nx, ny + 23) || Fade(nx + 15, ny + 23);
                    if (!cross)
                    {
                        // a step as the game takes one: the position, then its camera with that speed
                        Game.Link.X = nx; Game.Link.Y = ny; still = 0;
                        byte vx = (byte)(nx - lx), vy = (byte)(ny - ly);
                        byte ovx = Triforge.ZeldaGame.Ram.link_x_vel, ovy = Triforge.ZeldaGame.Ram.link_y_vel;
                        Triforge.ZeldaGame.Ram.link_x_vel = vx; Triforge.ZeldaGame.Ram.link_y_vel = vy;
                        Triforge.ZeldaGame.OpenWorld.SetCameraBounds();
                        Triforge.ZeldaGame.Overworld.Overworld_OperateCameraScroll();
                        Triforge.ZeldaGame.Ram.link_x_vel = ovx; Triforge.ZeldaGame.Ram.link_y_vel = ovy;
                    }
                    else if (still >= 200)
                    {
                        int ncx = Math.Clamp((lx >> 9) + (right ? 1 : -1), 0, 7), ncy = Math.Clamp(ty >> 9, 0, 7);
                        int cellN = ncy * 8 + ncx, head = Triforge.ZeldaGame.Overworld.GameAreaHead(cellN);
                        ctx.Log($"owtour: BLOCKED at a border link {lx:x},{ly:x} area {area:x2}; loaded into cell {cellN:x2}");
                        Game.World.ModWorlds.Warp(null, head | world, ((ncx - (head & 7)) * 32) + 16, ((ncy - (head >> 3)) * 32) + 16);
                        phase = 1;
                        still = 0;
                    }
                }
                bool atEnd = right ? lx >= 8 * 512 - 40 : lx <= 24;
                if (atEnd)
                {
                    row++;
                    right = !right;
                    bestProg = int.MinValue;
                    if (row >= 8)
                    {
                        done = true;
                        ctx.Log("owtour: done");
                    }
                }
            });
        }

        // PROBE=owborders (the open world; FILESET="openWorld=true", POWWORLD=0 / 1): every border of a world crossed for
        // real. For each pair of neighbouring areas, a place along their border where Link's feet stand on plain ground
        // on both sides (the world's map, OpenWorld.TryRead; 8 x 8 attributes 0) is looked for; Link is loaded there
        // (Warp) and walks across. One line each: "owb: A -> B dir: open | fade | NO-PATH | STUCK | WRONG-AREA ..."
        // with the submodules seen (0 only: no transition) and the camera's distance to Link.
        // POWOFF=N: the option turned off N frames after Link walks toward the border (POWBACK=1: he turns back 40 frames
        // later), 420 frames each: "owoff: ... FROZEN" when the game never gives him back. POWRANGE=A-B: those borders only.
        if (p == "owborders")
        {
            int offAt = int.TryParse(Game.Launch.Get("POWOFF"), out int oa) ? oa : -1;
            bool goBack = Game.Launch.Get("POWBACK") == "1";
            var range = Game.Launch.Get("POWRANGE")?.Split('-').Select(int.Parse).ToArray();
            // POWHOUSE=1: at that frame Link goes into a house and the option goes off in there; he comes out and walks on.
            // POWSTATE=1: a state is saved at that frame, the option goes off, and the state is loaded 60 frames later.
            bool house = Game.Launch.Get("POWHOUSE") == "1", state = Game.Launch.Get("POWSTATE") == "1";
            int inside = 0, stuck = 0;
            int badTiles = 0, badFrames = 0, unfit = 0;
            // The tiles of the SNES screen in the VRAM's tilemap that are not the area's map's.
            int WrongTiles()
            {
                int wrong = 0;
                var ram = Game.Memory;
                var vram = Triforge.ZeldaGame.ZeldaRtl.Env.ppu.vram;
                int ax = (ram.overworld_area_index & 7) * 512, ay = ((ram.overworld_area_index >> 3) & 7) * 512;
                for (int ty = 0; ty < 28; ty++)
                    for (int tx = 0; tx < 32; tx++)
                    {
                        int wx = ram.BG2HOFS_copy2 + tx * 8, wy = ram.BG2VOFS_copy2 + 1 + ty * 8;
                        int m16 = ram.Get_dung_bg2(((wy - ay) >> 4) * 64 + ((wx - ax) >> 4));
                        int want = Triforge.ZeldaGame.Assets.GetAssetU16(Triforge.ZeldaGame.Assets.kMap16ToMap8_idx, m16 * 4 + ((wy & 8) >> 2) + ((wx >> 3) & 1));
                        int cx = (wx >> 3) & 63, cy = (wy >> 3) & 63;
                        if (vram[(cy & 32) << 6 | (cx & 32) << 5 | (cy & 31) << 5 | cx & 31] != want) wrong++;
                    }
                return wrong;
            }
            void Option(bool on)
            {
                // chosen as in the options menu: a state loaded later finds the file's options as the player left them
                var gs = Type.GetType("Triforge.Presentation.Settings.GameSettings, Triforge.Presentation");
                foreach (var s in (System.Collections.IList)gs.GetField("All").GetValue(null))
                    if ((string)s.GetType().GetField("Key").GetValue(s) == "OpenWorld")
                        gs.GetMethod("Choose").Invoke(null, new[] { s, (object)(on ? 1 : 0) });
            }
            int world = Game.Launch.Get("POWWORLD") == "1" ? 0x40 : 0;
            var heads = Game.Data.Tables.Get<byte>("kOverworldAreaHeads");
            var todo = new List<(int a, int b, int x, int y, int dir)>();   // dir: 0 right, 1 down
            bool listed = false, done = false;
            int idx = -1, step = 0, tk = 0, n = 0, maxCam = 0, fromArea = 0, wantArea = 0;
            var subs = new HashSet<int>();
            bool Ground(int x, int y)
            {
                int a = Triforge.ZeldaGame.OwExtTilemap.TileAttr(x, y);
                return a == 0;
            }
            bool Fits(int x, int y) => Ground(x, y + 8) && Ground(x + 15, y + 8) && Ground(x, y + 23) && Ground(x + 15, y + 23);
            void List()
            {
                var pairs = new HashSet<(int, int)>();
                for (int c = 0; c < 64; c++)
                    foreach (int dir in new[] { 0, 1 })
                    {
                        int d = dir == 0 ? c + 1 : c + 8;
                        if ((dir == 0 && (c & 7) == 7) || d >= 64 || heads[c] == heads[d]) continue;
                        int a = heads[c] | world, b = heads[d] | world;
                        if (!pairs.Add((Math.Min(a, b) * 1000 + Math.Max(a, b), dir))) continue;
                        // along the shared edge, a place with ground 48 pixels deep each side (every 8 pixels)
                        int found = -1;
                        for (int s = 8; s < 512 - 32 && found < 0; s += 8)
                        {
                            bool ok = true;
                            for (int dd = -48; dd <= 48 && ok; dd += 8)
                            {
                                int x = dir == 0 ? ((c & 7) + 1) * 512 + dd : (c & 7) * 512 + s;
                                int y = dir == 0 ? (c >> 3) * 512 + s - 8 : ((c >> 3) + 1) * 512 + dd - 16;
                                ok = Fits(x, y);
                            }
                            if (ok) found = s;
                        }
                        if (found < 0) { ctx.Log($"owb: {a:x2} -> {b:x2} {(dir == 0 ? "right" : "down")}: NO-PATH (no plain ground across)"); continue; }
                        int sx = dir == 0 ? ((c & 7) + 1) * 512 - 48 : (c & 7) * 512 + found;
                        int sy = dir == 0 ? (c >> 3) * 512 + found - 8 : ((c >> 3) + 1) * 512 - 48 - 16;
                        todo.Add((a, b, sx, sy, dir));
                    }
                if (offAt >= 0) todo.RemoveAll(q => !Triforge.ZeldaGame.OpenWorld.LooksAlike(q.a, q.b));
                if (range != null) todo = todo.Skip(range[0]).Take(range[1] - range[0] + 1).ToList();
                ctx.Log($"owb: {todo.Count} borders to cross in world {world:x2}");
            }
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (inside > 0 && !done)
                {
                    e.Held = (e.Held & ~(Buttons.Up | Buttons.Left | Buttons.Right)) | Buttons.Down;
                    return;
                }
                if (step != 2 || done) return;
                var dirB = todo[idx].dir == 0 ? Buttons.Right : Buttons.Down;
                if (offAt >= 0 && goBack && tk > offAt + 40) dirB = dirB == Buttons.Right ? Buttons.Left : Buttons.Up;
                e.Held = (e.Held & ~(Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right)) | dirB;
            });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (done) return;
                n++;
                var mem = Game.Memory;
                if (!listed)
                {
                    if (!Game.World.IsPlaying || Game.World.IsIndoors || n < 30) return;
                    if (step == 0) { Game.World.ModWorlds.Warp(null, 0x2c | world, 16, 16); step = 10; return; }
                    if (step == 10 && mem.main_module_index == 9 && mem.submodule_index == 0 && Triforge.ZeldaGame.OpenWorld.Active)
                    {
                        List();
                        listed = true;
                        step = 0;
                    }
                    return;
                }
                Game.Link.Heal(160);
                if (step == 0)
                {
                    idx++;
                    if (offAt >= 0) Option(true);
                    if (idx >= todo.Count) { done = true; ctx.Log("owb: done"); return; }
                    var (a, b, x, y, dir) = todo[idx];
                    fromArea = a; wantArea = b;
                    int head = a;
                    Game.World.ModWorlds.Warp(null, head, ((x - (head & 7) * 512) >> 4), ((y + 8 - ((head >> 3) & 7) * 512) >> 4));
                    step = 1; tk = 0; subs.Clear(); maxCam = 0;
                    return;
                }
                if (step == 1)
                {
                    if (++tk > 600) { ctx.Log($"owb: {fromArea:x2} -> {wantArea:x2}: LOAD-FAILED"); step = 0; return; }
                    if (mem.main_module_index == 9 && mem.submodule_index == 0 && Game.World.IsPlaying && tk > 20)
                    {
                        var (a, b, x, y, dir) = todo[idx];
                        Game.Link.X = x; Game.Link.Y = y;
                        step = 2; tk = 0;
                    }
                    return;
                }
                if (step == 2)
                {
                    tk++;
                    subs.Add(mem.main_module_index * 256 + mem.submodule_index);
                    if (mem.submodule_index == 0 && mem.main_module_index == 9)
                    {
                        int sx = Game.Link.X - mem.BG2HOFS_copy2 - 120, sy = Game.Link.Y - mem.BG2VOFS_copy2 - 100;
                        maxCam = Math.Max(maxCam, Math.Max(Math.Abs(sx), Math.Abs(sy)));
                    }
                    int area = mem.overworld_area_index;
                    if (offAt >= 0)
                    {
                        if (house && tk >= offAt && inside >= 0)
                        {
                            if (inside == 0) { Game.World.EnterEntrance(EntranceId.KakarikoTavernSouth); inside = 1; }
                            else if (inside == 1 && Game.World.IsIndoors && Game.World.IsPlaying) { Option(false); inside = 2; }
                            else if (inside == 2 && !Game.World.IsIndoors && Game.World.IsPlaying) inside = -1;
                            tk = offAt;
                            if (++n > 6000) { ctx.Log("owoff: the house was not left"); done = true; }
                            return;
                        }
                        if (state && tk == offAt) Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Save, 9);
                        if (state && tk == offAt + 60) Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Load, 9);
                        if (!house && tk == offAt) Option(false);
                        stuck = mem.submodule_index != 0 ? stuck + 1 : 0;
                        if (tk > offAt + (state ? 63 : 2) && mem.submodule_index == 0)
                        {
                            int bad = WrongTiles();
                            badTiles = Math.Max(badTiles, bad);
                            if (bad > 0) badFrames++;
                            if (!Triforge.ZeldaGame.OpenWorld.FitsArea()) unfit++;
                        }
                        if (tk < 420) return;
                        int cx = Game.Link.X - mem.BG2HOFS_copy2, cy = Game.Link.Y - mem.BG2VOFS_copy2;
                        bool frozen = stuck > 240, lost = cx is < -16 or > 256 || cy is < -16 or > 224;
                        ctx.Log($"owoff: {fromArea:x2} -> {wantArea:x2} {(todo[idx].dir == 0 ? "right" : "down")}: area {area:x2} mod {mem.main_module_index:x}.{mem.submodule_index:x} link in view {cx},{cy}{(frozen ? " FROZEN" : "")}{(lost ? " OUT-OF-VIEW" : "")}{(badFrames > 0 ? $" WRONG-TILES {badTiles} x {badFrames}" : "")}{(unfit > 0 ? $" UNFIT {unfit}" : "")}{(Triforge.ZeldaGame.OpenWorld.Enabled ? " STILL-ON" : "")} subs {string.Join(",", subs.Select(v => $"{v >> 8:x}.{v & 255:x}"))}");
                        badTiles = badFrames = unfit = stuck = inside = 0;
                        step = frozen ? 3 : 0;
                        if (frozen) { done = true; ctx.Log("owoff: the game no longer answers"); }
                        return;
                    }
                    if (tk >= 140)
                    {
                        string subsTxt = string.Join(",", subs.Select(v => $"{v >> 8:x}.{v & 255:x}"));
                        bool open = subs.All(v => v == 0x900);
                        string res = area != wantArea ? (area == fromArea ? "STUCK" : $"WRONG-AREA {area:x2}") : open ? "open" : "fade";
                        string expect = Triforge.ZeldaGame.OpenWorld.LooksAlike(fromArea, wantArea) ? "open" : "fade";
                        ctx.Log($"owb: {fromArea:x2} -> {wantArea:x2} {(todo[idx].dir == 0 ? "right" : "down")}: {res} (expected {expect}) subs {subsTxt} cam {maxCam}{(res != expect ? "  <<<" : "")}");
                        for (int k = 0; k < 16 + Triforge.ZeldaGame.ExtSpriteSlots.Count; k++)
                        {
                            int kk = k < 16 ? k : Triforge.ZeldaGame.ExtSpriteSlots.First + k - 16;
                            if (mem.sprite_state[kk] != 0)
                                ctx.Log($"owb:   slot {kk} type {mem.sprite_type[kk]:x2} st {mem.sprite_state[kk]} at {Triforge.ZeldaGame.Sprite.Sprite_GetX(kk):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(kk):x} {Triforge.ZeldaGame.OpenWorld.Describe(kk)}");
                        }
                        step = 0;
                    }
                }
            });
        }

        // PROBE=owsprites (POWWORLD=0 / 1): every area of a world loaded (Warp, Link in its middle); 2 frames after the
        // load, the sprites of that area (not the neighbours' the open world brings in) logged sorted by type and place:
        // "ows: AA t@x,y ..." - run with the option off and on, the lines must be the same.
        if (p == "owsprites")
        {
            int world = Game.Launch.Get("POWWORLD") == "1" ? 0x40 : 0;
            var heads = Game.Data.Tables.Get<byte>("kOverworldAreaHeads");
            var areas = Enumerable.Range(0, 64).Where(c => heads[c] == c).Select(c => c | world).ToList();
            int idx = -1, step = 0, tk = 0, n = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                n++;
                var mem = Game.Memory;
                if (step == -1) return;
                if (step == 0)
                {
                    if (!Game.World.IsPlaying || Game.World.IsIndoors || n < 30) return;
                    idx++;
                    if (idx >= areas.Count) { ctx.Log("ows: done"); step = -1; return; }
                    int a = areas[idx];
                    bool big = Triforge.ZeldaGame.Assets.GetAssetU8(Triforge.ZeldaGame.Assets.kOverworldMapIsSmall_idx, a & 0x3f) == 0;
                    Game.World.ModWorlds.Warp(null, a, big ? 32 : 16, big ? 32 : 16);
                    step = 1; tk = 0;
                    return;
                }
                if (step == 1)
                {
                    if (++tk > 600) { ctx.Log($"ows: {areas[idx]:x2} LOAD-FAILED"); step = 0; return; }
                    if (mem.main_module_index == 9 && mem.submodule_index == 0 && Game.World.IsPlaying && mem.overworld_area_index == areas[idx]) { step = 2; tk = 0; }
                    return;
                }
                if (step == 2 && ++tk >= 2)
                {
                    int a = areas[idx];
                    var list = new List<string>();
                    for (int k = 0; k < 16 + Triforge.ZeldaGame.ExtSpriteSlots.Count; k++)
                    {
                        int kk = k < 16 ? k : Triforge.ZeldaGame.ExtSpriteSlots.First + k - 16;
                        if (mem.sprite_state[kk] == 0 || mem.sprite_type[kk] == 0x6c) continue;
                        int x = Triforge.ZeldaGame.Sprite.Sprite_GetX(kk), y = Triforge.ZeldaGame.Sprite.Sprite_GetY(kk);
                        int ax = (a & 7) * 512, ay = ((a >> 3) & 7) * 512;
                        bool big = Triforge.ZeldaGame.Assets.GetAssetU8(Triforge.ZeldaGame.Assets.kOverworldMapIsSmall_idx, a & 0x3f) == 0;
                        int size = big ? 1024 : 512;
                        if (x < ax || x >= ax + size || y < ay || y >= ay + size) continue;   // a neighbour's
                        if (Triforge.ZeldaGame.OpenWorld.Describe(kk).StartsWith("home ") && !Triforge.ZeldaGame.OpenWorld.Describe(kk).StartsWith("home ffffffff")) continue;
                        list.Add($"{mem.sprite_type[kk]:x2}@{x:x},{y:x}");
                    }
                    list.Sort(StringComparer.Ordinal);
                    ctx.Log($"ows: {a:x2} {string.Join(" ", list)}");
                    step = 0;
                }
            });
        }

        // PROBE=switchtab: the layout formula of the map loading offsets (Game.World.ModWorlds' host) against the game's kSwitchAreaTab1.
        if (p == "switchtab")
        {
            var heads = Game.Data.Tables.Get<byte>("kOverworldAreaHeads");
            var tab = Game.Data.Tables.Get<short>("kSwitchAreaTab1");
            int bad = 0;
            for (int dir = 0; dir < 4; dir++)
                for (int c = 0; c < 64; c++)
                {
                    int h = heads[c];
                    bool large = h != c || (c < 63 && (c & 7) < 7 && heads[c + 1] == c);
                    bool lower = large && (c >> 3) != (h >> 3), right = large && (c & 7) != (h & 7);
                    int v = dir switch { 0 => 0x60 + (lower ? 0x1000 : 0), 1 => (large ? 0x80 : 0x40) + (lower ? 0x1000 : 0),
                        2 => 0x1800 + (right ? 0x40 : 0), _ => (large ? 0x2000 : 0x1000) + (right ? 0x40 : 0) };
                    // The cell Link comes from (right: the one on the left...): off the map or in the same area, the
                    // transition never happens and the game's table holds a don't-care value there (0x60 for the lower
                    // left cell of a large area on the left edge: 0x08, 0x09, 0x20, 0x21, 0x38, 0x39).
                    int from = dir switch { 0 => (c & 7) > 0 ? c - 1 : -1, 1 => (c & 7) < 7 ? c + 1 : -1, 2 => c - 8, _ => c + 8 };
                    bool reachable = from >= 0 && from < 64 && heads[from] != h;
                    if (v != tab[dir * 64 + c])
                    {
                        if (reachable) bad++;
                        ctx.Log($"switchtab dir {dir} cell {c:x2}: {v:x} game {tab[dir * 64 + c]:x}{(reachable ? "" : " (never entered that way: the game's value unused)")}");
                    }
                }
            ctx.Log($"switchtab mismatches {bad}");
        }
        // PROBE=layout: a 3 x 2 world (a large area at 0x00, small 0x02 and 0x0A), all grass, entered at area 0x02;
        // PLAYOUTDIR walks there (L R U D, 300 frames each) and the log shows the areas and Link's positions.
        if (p == "layout")
        {
            var w = ctx.CreateWorld("Lay");
            w.Name = "Layout test";
            w.SetSize(3, 2);
            w.SetLarge(0x00);
            foreach (int a2 in new[] { 0x00, 0x02, 0x0a }) w.CopyArea(a2, AreaId.LinksHouse);
            for (int i = 1; i < 128; i++)   // the lower area's background palettes all shades of purple
                w.SetColor(0x0a, i, 0xff000000u | (uint)(80 + i) << 16 | 30u << 8 | (uint)(60 + i));
            w.JoinEdge(0x02, Facing.Right, null, 0x2c);   // walking out right of 0x02: the game's area 0x2C
            bool warped = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (warped || !Game.World.IsPlaying || Game.World.IsIndoors) return;
                warped = true;
                var counts = new Dictionary<int, int>();
                var snap = Game.World.Overworld.Snapshot();
                foreach (int t2 in snap) counts[t2] = counts.GetValueOrDefault(t2) + 1;
                int grass = counts.OrderByDescending(kv => kv.Value).First().Key;
                ctx.Log($"grass tile {grass:x}");
                w.Fill(0x00, 0, 0, 64, 64, grass);
                w.Fill(0x02, 0, 0, 32, 32, grass);
                w.Fill(0x0a, 0, 0, 32, 32, grass);
                Game.World.ModWorlds.Warp(w, 0x02, 16, 16);
            });
            string dirs = Game.Launch.Get("PLAYOUTDIR") ?? "";
            int lt = -1;
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (lt < 0 && Game.World.ModWorld == w && Game.World.IsPlaying) lt = 0;
                if (lt < 0) return;
                int k = lt / 300; lt++;
                if (k < dirs.Length) e.Held |= dirs[k] switch { 'L' => Buttons.Left, 'R' => Buttons.Right, 'U' => Buttons.Up, _ => Buttons.Down };
                if (lt % 60 == 0) ctx.Log($"lay t{lt} area {Game.World.Area:x} link {Game.Link.X:x} {Game.Link.Y:x} cam {Game.Camera.X:x} {Game.Camera.Y:x} mod {(int)Game.World.Module:x}.{Game.Memory.submodule_index:x}");
            });
        }
        // PROBE=bigarea: a 4 x 4 world with a 3 x 3 area at 0x00 (cells from the game's 0x22-0x34), a 1 x 2 at 0x03
        // (the world's right edge) and a 2 x 1 at 0x18; grass paths across them, a wall of solid tiles across the
        // 1 x 2's path (tile y 50). Link arrives at tile (PBIGX, PBIGY) (default 40, 20) of the 3 x 3 and walks
        // PBIG ("R900;D600": direction and frames, one after the other); every 30 frames: area, Link, camera, the
        // window's base, the map loading offset and the tile behavior under Link.
        if (p == "bigarea")
        {
            var w = ctx.CreateWorld("Big");
            w.Name = "Big areas";
            // PBIGSIZE=WxH (1x3, 3x1, 4x4, 8x8...): instead, a world of one W x H area (the game's map from area 0x00
            // on) at cell 0x08 with a row of small areas above and below it and a column on its right (when it fits:
            // an area 7 or 8 cells high is at 0x00, one 8 wide has no column), all grass; grass paths across the area
            // at tile row / column PBIGY / PBIGX.
            string sizeArg = Game.Launch.Get("PBIGSIZE");
            int sw = 0, sh = 0, ha = 0x00;
            if (sizeArg != null)
            {
                sw = int.Parse(sizeArg.Split('x')[0]);
                sh = int.Parse(sizeArg.Split('x')[1]);
                ha = sh <= 6 ? 0x08 : 0x00;
                w.SetSize(Math.Min(sw + 1, 8), sh <= 6 ? sh + 2 : sh);
                w.SetArea(ha, sw, sh);
                w.CopyArea(ha, 0x00);
                for (int c = 0; c < 64; c++)
                    if (w.IsArea(c) && c != ha)
                        w.CopyArea(c, AreaId.LinksHouse);
                ctx.Log($"bigsize {sw}x{sh} at {ha:x2} area {w.AreaSize(ha)} world {w.Width}x{w.Height}");
            }
            else
            {
                w.SetSize(4, 4);
                w.SetArea(0x00, 3, 3);
                w.SetArea(0x03, 1, 2);
                w.SetArea(0x18, 2, 1);
            }
            // PDOOR=1: the 3 x 3 is Kakariko's cells (0x18 on) with one of the game's doors there (the farthest from
            // the top left), Link arrives below it.
            bool doorTest = Game.Launch.Get("PDOOR") == "1";
            if (sizeArg == null)
                w.CopyArea(0x00, (AreaId)(doorTest ? 0x18 : 0x22));
            (int x, int y, int id) door = (-1, -1, -1);
            if (doorTest)
            {
                var da = Game.Data.Assets.Get("kOverworld_Entrance_Area");
                var dp = Game.Data.Assets.Get("kOverworld_Entrance_Pos");
                var di = Game.Data.Assets.Get("kOverworld_Entrance_Id");
                for (int i = 0; i < di.Length; i++)
                {
                    int ar = BitConverter.ToUInt16(da, i * 2), pos = BitConverter.ToUInt16(dp, i * 2);
                    if (ar >= 0x40) continue;
                    int px = (pos & 0x7f) >> 1, py = pos >> 7;
                    int dx = (ar & 7) + (px >> 5), dy = (ar >> 3) + (py >> 5) - 3;
                    if (dx < 0 || dx > 2 || dy < 0 || dy > 2) continue;
                    int tx = dx * 32 + (px & 31), ty = dy * 32 + (py & 31);
                    if (tx + ty > door.x + door.y && di[i] != 0x00) door = (tx, ty, di[i]);
                }
                ctx.Log($"bigarea door at tile ({door.x}, {door.y}) entrance {door.id:x}");
                w.AddDoor(0x00, door.x, door.y, (EntranceId)door.id);
            }
            if (sizeArg == null)
            {
                w.SetMapFrom(0x03, AreaId.DeathMountainEast);
                w.SetLookFrom(0x03, AreaId.LinksHouse);
                w.SetMapFrom(0x18, AreaId.Kakariko);
                w.SetLookFrom(0x18, AreaId.LinksHouse);
            }
            // PBIGSPR=1: cuccos (0x0B) placed far apart in the area (AddSprite: loaded as Link comes near).
            if (Game.Launch.Get("PBIGSPR") == "1")
                foreach (var (sx, sy) in new[] { (80, 21), (40, 70), (85, 85), (20, 20) })
                    w.AddSprite(ha, sx, sy, SpriteId.Cucco);
            // PBIGOVL=1: the game's overlord 8 (the Zol spawner: 0xF3 + 8 - 1) placed at tile (80, 21).
            if (Game.Launch.Get("PBIGOVL") == "1")
                w.AddSprite(ha, 80, 21, (SpriteId)0xfa);
            // PBIGSNITCH=1: the snitch lady (0x34) at tile (72, 21), her target (overlord 1, 0xF3) at (76, 17): touched,
            // she runs there and draws a wooden door (tiles (76, 17) and (77, 17)).
            if (Game.Launch.Get("PBIGSNITCH") == "1")
            {
                w.AddSprite(ha, 72, 21, SpriteId.YoungSnitchLady);
                w.AddSprite(ha, 76, 17, (SpriteId)0xf3);
            }
            ctx.Log($"bigarea sizes 00 {w.AreaSize(0x00)} 0a {w.AreaSize(0x0a)} 03 {w.AreaSize(0x0b)} 18 {w.AreaSize(0x19)} 13 {w.AreaSize(0x13)}");
            // A solid tile: all four 8 x 8 tiles of behavior 0x01 (a wall).
            var m16 = Game.Data.Assets.Get("kMap16ToMap8");
            var attr = Game.Data.Assets.Get("kMap8DataToTileAttr");
            int solid = -1;
            for (int tt = 1; tt < m16.Length / 8 && solid < 0; tt++)
            {
                bool all = true;
                for (int q = 0; q < 4; q++)
                    all &= attr[BitConverter.ToUInt16(m16, (tt * 4 + q) * 2) & 0x1ff] == 0x01;
                if (all) solid = tt;
            }
            ctx.Log($"bigarea solid tile {solid:x}");
            bool warped = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (warped || !Game.World.IsPlaying || Game.World.IsIndoors) return;
                warped = true;
                var counts = new Dictionary<int, int>();
                foreach (int t2 in Game.World.Overworld.Snapshot()) counts[t2] = counts.GetValueOrDefault(t2) + 1;
                int grass = counts.OrderByDescending(kv => kv.Value).First().Key;
                ctx.Log($"bigarea grass tile {grass:x}");
                if (doorTest)
                {
                    Game.World.ModWorlds.Warp(w, 0x00, door.x, door.y + 1);
                    return;
                }
                int bx = int.Parse(Game.Launch.Get("PBIGX") ?? "40");
                int by = int.Parse(Game.Launch.Get("PBIGY") ?? "20");
                if (sizeArg != null)
                {
                    w.Fill(ha, 0, by - 2, sw * 32, 6, grass);      // across the whole area
                    w.Fill(ha, bx - 2, 0, 6, sh * 32, grass);      // down the whole area
                    for (int c = 0; c < 64; c++)
                        if (w.IsArea(c) && c != ha)
                            w.Fill(c, 0, 0, 32, 32, grass);
                    Game.World.ModWorlds.Warp(w, ha, bx, by);
                    return;
                }
                w.Fill(0x00, 0, 18, 96, 6, grass);      // across the 3 x 3 (past x 1024) to its right edge
                w.Fill(0x00, 38, 0, 6, 96, grass);      // down the 3 x 3 to its bottom edge
                w.Fill(0x00, 0, 38, 96, 6, grass);      // across its middle row of cells
                w.Fill(0x03, 0, 0, 32, 64, grass);      // the 1 x 2 all grass
                w.Fill(0x03, 0, 50, 32, 1, solid);      // its wall
                w.Fill(0x18, 0, 0, 64, 32, grass);      // the 2 x 1 all grass
                // PBIGBOMB=1: bushes on tiles 62-66 of row 21, across the window's right edge (column 64).
                if (Game.Launch.Get("PBIGBOMB") == "1")
                    w.Fill(0x00, 62, 21, 5, 1, 0x36);
                // PBIGFAR=1: a bush (0x36) and a solid tile far right of the window (tiles 80 / 82, row 21).
                if (Game.Launch.Get("PBIGFAR") == "1")
                {
                    w.SetTile(0x00, 80, 21, 0x36);
                    w.SetTile(0x00, 82, 21, solid);
                }
                Game.World.ModWorlds.Warp(w, 0x00, bx, by);
            });
            var steps = (Game.Launch.Get("PBIG") ?? "R900")
                .Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => (d: s[0], n: int.Parse(s[1..]))).ToList();
            int bt = -1, bf = 0, badTotal = 0;
            int saveAt = int.Parse(Game.Launch.Get("PSAVE") ?? "-1");
            int loadAt = int.Parse(Game.Launch.Get("PLOAD") ?? "-1");
            int logEvery = int.Parse(Game.Launch.Get("PBIGLOG") ?? "30");
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                bf++;
                // PSAVE / PLOAD: a save state (slot 9) saved / loaded once Link has walked that many frames.
                if (bt == saveAt && saveAt >= 0)
                {
                    Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Save, 9);
                    ctx.Log($"big state saved t{bt} link {Game.Link.X:x} {Game.Link.Y:x} cam {Game.Camera.X:x} {Game.Camera.Y:x} base {Game.Memory.overworld_offset_base_x << 3:x} {Game.Memory.overworld_offset_base_y:x}");
                    saveAt = -1;
                }
                if (bt == loadAt && loadAt >= 0)
                {
                    ctx.Log($"big state loading t{bt} link {Game.Link.X:x} {Game.Link.Y:x} area {Game.World.Area:x}");
                    Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Load, 9);
                    ctx.Log($"big state loaded link {Game.Link.X:x} {Game.Link.Y:x} area {Game.World.Area:x} cam {Game.Camera.X:x} {Game.Camera.Y:x} base {Game.Memory.overworld_offset_base_x << 3:x} {Game.Memory.overworld_offset_base_y:x}");
                    loadAt = -1;
                }
                // PBIGBOMB=1: a bomb laid by the game's code (AncillaAdd_Bomb, as Link's Y does) put at x 0x407, so its
                // blast (Overworld_BombTiles32x32: tiles 63-65 of rows 21-23) crosses the window's right edge.
                if (bt == 5 && Game.Launch.Get("PBIGBOMB") == "1")
                {
                    Game.Memory.link_item_bombs = 9;
                    Triforge.ZeldaGame.Ancilla.AncillaAdd_Bomb(7, 1);
                    int bk = -1;
                    for (int a = 0; a < 10; a++)
                        if (Game.Memory.ancilla_type[a] == 7) bk = a;
                    if (bk >= 0) Triforge.ZeldaGame.Ancilla.Ancilla_SetXY(bk, 0x407, 21 * 16 + 20);
                    ctx.Log($"bigbomb laid slot {bk}, window base {Game.Memory.overworld_offset_base_x << 3:x}; tiles 62-66: {string.Join(" ", Enumerable.Range(62, 5).Select(x => Game.World.Overworld.GetTile(x, 21).ToString("x")))}");
                }
                if (Game.Launch.Get("PBIGBOMB") == "1" && bt > 5 && bt % 40 == 0 && bt <= 900)
                    ctx.Log($"bigbomb t{bt} bombs {Enumerable.Range(0, 10).Count(a => Game.Memory.ancilla_type[a] == 7)} tiles 62-66: {string.Join(" ", Enumerable.Range(62, 5).Select(x => Game.World.Overworld.GetTile(x, 21).ToString("x")))} row 22: {string.Join(" ", Enumerable.Range(62, 5).Select(x => Game.World.Overworld.GetTile(x, 22).ToString("x")))} wrapped 0-1: {Game.World.Overworld.GetTile(0, 21):x} {Game.World.Overworld.GetTile(1, 21):x}");
                // PSPAWNFAR=1: a game sprite (a cucco) and a mod's sprite spawned far right of the view (tile 85, 21 / 88, 21).
                if (bt == 5 && Game.Launch.Get("PSPAWNFAR") == "1")
                {
                    var g1 = Game.Sprites[SpriteId.Cucco].Spawn(85 * 16, 21 * 16);
                    var m1 = (s_probeBlob ??= ctx.RegisterSprite(new ProbeBlob())).Spawn(88 * 16, 21 * 16);
                    ctx.Log($"spawnfar game slot {g1?.Slot} mod slot {m1?.Slot}");
                }
                // PBIGFAR=1: the far tiles read and bombed from where Link stands (the window's left part).
                if (bt == 5 && Game.Launch.Get("PBIGFAR") == "1")
                {
                    int ax = 80 * 16, ay = 21 * 16;
                    int attrSolid = Triforge.ZeldaGame.TileDetect.Overworld_GetTileAttributeAtLocation((ushort)((82 * 16 + 4) >> 3), (ushort)(ay + 4));
                    int attrRead = Triforge.ZeldaGame.Overworld.Overworld_ReadTileAttribute((ushort)((82 * 16 + 4) >> 3), (ushort)(ay + 4));
                    int wpos = (((ay - Game.Memory.overworld_offset_base_y) & Game.Memory.overworld_offset_mask_y) << 3)
                             + (((ax >> 3) - Game.Memory.overworld_offset_base_x) & Game.Memory.overworld_offset_mask_x);
                    int wrapBefore = Game.Memory.Get_dung_bg2(wpos >> 1), farBefore = Game.World.Overworld.GetTile(80, 21);
                    int vu = Game.Memory.vram_upload_offset;
                    Triforge.ZeldaGame.Overworld.Overworld_BombTile(ax, ay);
                    ctx.Log($"bigfar solid attr {attrSolid:x} read {attrRead:x}; bush far {farBefore:x} -> {Game.World.Overworld.GetTile(80, 21):x}, wrapped window tile {wrapBefore:x} -> {Game.Memory.Get_dung_bg2(wpos >> 1):x}, vram uploads {vu} -> {Game.Memory.vram_upload_offset}");
                }
            });
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (bt < 0 && Game.World.ModWorld == w && Game.World.IsPlaying) bt = 0;
                if (bt >= 0 && Game.World.IsIndoors && bt % 30 == 0) ctx.Log($"big f{bf} t{bt} indoors room {RoomNumbers.Now:x} link {Game.Link.X:x} {Game.Link.Y:x}");
                if (bt < 0) return;
                int acc = 0;
                foreach (var (d, n) in steps)
                {
                    if (bt < acc + n)
                    {
                        e.Held |= d switch { 'L' => Buttons.Left, 'R' => Buttons.Right, 'U' => Buttons.Up, 'D' => Buttons.Down, 'A' => (bt & 8) != 0 ? Buttons.A : 0, _ => 0 };
                        break;
                    }
                    acc += n;
                }
                if (bt % logEvery == 0)
                {
                    // The BG2 tilemap in VRAM against the map the game holds, over the screen: wrong tiles = garbage.
                    int bad = 0, seen = 0;
                    if (Game.Memory.main_module_index == 9 && Game.Memory.submodule_index == 0)
                    {
                        var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                        int tb = ppu.bgLayer[1].tilemapAdr;
                        for (int sy = 0; sy < 224; sy += 8)
                            for (int sx = 0; sx < 256; sx += 8)
                            {
                                int wx = Game.Camera.X + sx, wy = Game.Camera.Y + sy;
                                int mm;
                                if (Triforge.ZeldaGame.OwBigArea.TryReadWorld(wx, wy, out ushort bv)) mm = bv;
                                else
                                {
                                    int pos = ((wy - Game.Memory.overworld_offset_base_y) & Game.Memory.overworld_offset_mask_y) * 8
                                            + (((wx >> 3) - Game.Memory.overworld_offset_base_x) & Game.Memory.overworld_offset_mask_x);
                                    mm = Game.Memory.Get_dung_bg2(pos >> 1);
                                }
                                int exp = BitConverter.ToUInt16(m16, (mm * 4 + ((wy & 8) >> 2) + ((wx >> 3) & 1)) * 2);
                                int cx = (wx >> 3) & 63, cy = (wy >> 3) & 63;
                                int got = ppu.vram[(tb + ((cx & 32) != 0 ? 0x400 : 0) + ((cy & 32) != 0 ? 0x800 : 0) + (cy & 31) * 32 + (cx & 31)) & 0x7fff];
                                seen++;
                                if (got != exp) bad++;
                            }
                    }
                    badTotal += bad;
                    if (Game.Launch.Get("PBIGSPR") == "1" || Game.Launch.Get("PBIGOVL") == "1"
                        || Game.Launch.Get("PBIGSNITCH") == "1" || Game.Launch.Get("PSPAWNFAR") == "1")
                        ctx.Log("bigspr " + string.Join(" ", Game.Actors.Sprites.Select(sp => $"{sp.Slot}:{((sp.ModType != null) ? "mod" : ((int)sp.GameType).ToString("x"))}@{sp.X:x},{sp.Y:x}"))
                            + " ovl " + string.Join(" ", Enumerable.Range(0, 8).Where(o => Game.Memory.overlord_type[o] != 0)
                                .Select(o => $"{Game.Memory.overlord_type[o]:x}@{Game.Memory.overlord_x_hi[o]:x}{Game.Memory.overlord_x_lo[o]:x2}"))
                            + (Game.Launch.Get("PBIGSNITCH") == "1" ? $" door {Game.World.Overworld.GetTile(76, 17):x} {Game.World.Overworld.GetTile(77, 17):x} text {Game.Memory.main_module_index:x}" : ""));
                    int lx = Game.Link.X, ly = Game.Link.Y;
                    int ta = Triforge.ZeldaGame.TileDetect.Overworld_GetTileAttributeAtLocation((ushort)((lx + 8) >> 3), (ushort)(ly + 12));
                    ctx.Log($"big f{bf} t{bt} area {Game.World.Area:x} link {lx:x} {ly:x} cam {Game.Camera.X:x} {Game.Camera.Y:x} base {Game.Memory.overworld_offset_base_x << 3:x} {Game.Memory.overworld_offset_base_y:x} src {Game.Memory.map16_load_src_off:x} attr {ta:x} mod {(int)Game.World.Module:x}.{Game.Memory.submodule_index:x} vram {bad}/{seen} sum {badTotal}");
                }
                bt++;
            });
        }
        // PROBE=bigroom: big rooms (Game.World.Rooms.SetBigRoom): a 2 x 2 (rooms 0x1100, 0x1101, 0x1110, 0x1111) and a 3 x 1
        // (0x1120-0x1122) of rooms made like the "layout:" scenario's (layout PBLAY, default 7), their inner sides
        // opened by SetBigRoom(..., openSeams: true) (PCARVE=1: covered with floor objects here; PCARVE=0: walls kept,
        // with doorways instead). Entered by 0x1111's bottom door; Link is walked
        // through waypoints: up across the seam into 0x1101, left into 0x1100, against a wall of 0x1101 just past
        // the seam, down into 0x1110, down by the door into 0x1120 (the 3 x 1), right to 0x1122 and out by its exit
        // door. A rat (0x6D) in 0x1101 and one in 0x1121. Every PLOG2 frames (20): room, Link, camera, the tile
        // under him, the big room, the sprites, the VRAM tilemap against dung_bg1/2 over the screen; every submodule
        // change.
        // PROBE=bigroom PBIGT=obj|pit|hole|die (with PENEMIES=1 PSCRIPT="20-135:32"): a big room's objects and states.
        // obj: a 2 x 2 (0x1150 A, 0x1151 B, 0x1160 C, 0x1161 D) made with SetBigRoom(..., openSeams: true) (no
        // carving by hand), objects just past its seams, each dealt with from the other side: C's floor switch (top
        // row; tag 0x17 toggles C's left shutter) stood on with Link's center in A, A's chest (bottom row) opened
        // from C, A's key door (bottom side) opened from C, B's pot (left column) lifted from A, B's torch lit from A
        // (lamp), A's block (right column) pushed into B; every part visited and the objects checked again, then
        // out by A's top edge (opened by hand into room 0x1140 above) with the view across the seam: the camera's
        // steps are logged ('cam' lines: any step over 4 pixels is a jump). PSAVE=N: a save state before step N,
        // PSAVEX=N: at the first seam crossing from step N; PLOAD=N: loaded before step N. 'obj' lines: each
        // object's tile behavior / tile in its part's kept state.
        // pit: a 2 x 1 (0x1170, 0x1171; open seams), 0x1171's pits hurt (PitsHurt): Link walks into the pit just past
        // the seam and is put back; hole: 0x1170's hole (HoleDestination 0x1180, an ordinary room) dropped into;
        // die: as pit with a quarter heart left, Link dies, Continue (A) at the game over menu.
        // PFINDEXT=1e,1f,...: logs the game's rooms holding those extended objects (id@x,y) and their stairs' rooms.
        if (Game.Launch.Get("PFINDEXT") is { Length: > 0 } findExt)
        {
            var want = findExt.Split(',').Select(h => Convert.ToInt32(h, 16)).ToHashSet();
            for (int gr = 0; gr < 0x128; gr++)
            {
                var gd = Game.World.Rooms[(RoomId)gr].Definition;
                var ids = new List<string>();
                foreach (var l in gd.Objects) foreach (var ob in l)
                    if (ob.B2 >= 0xf8 && ob.B0 < 0xfc && want.Contains((ob.B2 - 0xf8) << 4 | (ob.B1 & 3) << 2 | (ob.B0 & 3)))
                        ids.Add($"{((ob.B2 - 0xf8) << 4 | (ob.B1 & 3) << 2 | (ob.B0 & 3)):x}@{ob.X},{ob.Y}");
                if (ids.Count != 0)
                    ctx.Log($"ext room {gr:x} {string.Join(" ", ids)} stairs {gd.StairDestination(0):x} {gd.StairDestination(1):x} layout {gd.Layout}");
            }
        }
        if (p == "bigroom" && Game.Launch.Get("PBIGT") is { Length: > 0 } bigT)
        {
            var g0 = Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition;
            RoomDefinition NewPart()
            {
                var d = new RoomDefinition();
                d.Layout = RoomLayout.OneRoom;
                d.Floor1 = 1; d.Floor2 = 1;
                Array.Copy(g0.Header, d.Header, 14);
                d.Header[5] = d.Header[6] = 0;
                return d;
            }
            const int A = 0x1150, B = 0x1151, C = 0x1160, D = 0x1161;
            var steps = new List<(int room, int x, int y, string what, Buttons hold, int frames, Action act)>();
            void Go(int room, int x, int y, string what, int timeout = 300) => steps.Add((room, x, y, what, Buttons.None, timeout, null));
            void Hold(Buttons bt, int n, string what) => steps.Add((-1, 0, 0, what, bt, n, null));
            void Do(string what, Action act) => steps.Add((-1, 0, 0, what, Buttons.None, 0, act));
            int R(int room, int adr) => Triforge.ZeldaGame.DungBigRoom.PartRam(room, adr);
            int W(int room, int adr) => R(room, adr) < 0 ? -1 : R(room, adr) | R(room, adr + 1) << 8;
            int At(int room, int tx, int ty) => R(room, 0x12000 + ty * 64 + tx);
            int Tl(int room, int tx, int ty) => W(room, 0x2000 + (ty * 64 + tx) * 2);
            string Where() => $"f{_frame} room {Game.Memory.dungeon_room_index:x} part {Triforge.ZeldaGame.DungBigRoom.CurrentPart:x} link {Game.Link.X:x} {Game.Link.Y:x} cam {Game.Camera.X:x} {Game.Camera.Y:x} big {Triforge.ZeldaGame.DungBigRoom.Active}";
            void LogObj(string tag) => ctx.Log($"obj {tag} {Where()} | D trap {W(D, 0x468)} | corner switch C {At(C, 62, 0):x} pot B {At(B, 0, 62):x} | peg B {At(B, 8, 8):x} | lit {Game.Memory.dung_num_lit_torches} B timer {R(B, 0x4f0)} | switch C {At(C, 20, 0):x} trap {W(C, 0x468)} | chest A {At(A, 10, 62):x} {Tl(A, 10, 62):x} | door A {W(A, 0x400):x} keys {Game.Memory.link_num_keys} | pot B {At(B, 0, 40):x} {Tl(B, 0, 40):x} | torch B {At(B, 0, 56):x} {Tl(B, 0, 56):x} | block A {At(A, 62, 20):x} {Tl(A, 62, 20):x} B {At(B, 0, 20):x} {Tl(B, 0, 20):x}");
            int entryRoom;
            bool camLog = false;
            if (bigT == "obj")
            {
                var a = NewPart(); var b = NewPart(); var c = NewPart(); var dd = NewPart(); var up = NewPart();
                a.Objects[0].Add(RoomObject.Chest(10, 62));
                a.Chests.Add(new RoomChest(ReceiptId.OneRupee));
                a.Blocks.Add(new RoomBlock(62, 20));
                a.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.SmallKey));   // a key door on the bottom (inner) side
                for (int q = 0; q < 64; q += 16) a.Objects[0].Add(new RoomObject((RoomObjectId)0xdb, q, 0, 3, 1));   // the top edge open by hand
                for (int q = 0; q < 64; q += 16) up.Objects[0].Add(new RoomObject((RoomObjectId)0xdb, q, 56, 3, 1));
                b.Objects[0].Add(RoomObject.Pot(0, 40));
                b.Torches.Add(new RoomTorch(0, 56));
                c.Objects[0].Add(new RoomObject((RoomSpecialObject)0x50, 20, 0));   // floor switch
                c.Tag1 = RoomTag.SwitchToggleToOpen;
                c.Doors[2].Add(new RoomDoor(Facing.Left, 7, RoomDoorType.Shutter));   // a shutter on the left (outer) side
                c.Doors[2].Add(new RoomDoor(Facing.Down, 7, 0));
                c.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
                // At the corner of A, B, C: C's switch (top right) under Link standing in A while he faces B's pot.
                c.Objects[0].Add(new RoomObject((RoomSpecialObject)0x50, 62, 0));
                b.Objects[0].Add(RoomObject.Pot(0, 62));
                // A crystal switch in A, a peg in B; D: kill-all tag (none to kill) opening its right shutter.
                a.Sprites.Add(new RoomSprite(SpriteId.CrystalSwitch, 8, 8));
                b.Objects[0].Add(new RoomObject((RoomObjectId)0xb8, 8, 8, 0, 0));
                dd.Tag1 = RoomTag.ClearRoomToOpen;
                dd.Doors[2].Add(new RoomDoor(Facing.Right, 7, RoomDoorType.Shutter));
                Game.World.Rooms[(RoomId)A].Set(a); Game.World.Rooms[(RoomId)B].Set(b); Game.World.Rooms[(RoomId)C].Set(c); Game.World.Rooms[(RoomId)D].Set(dd); Game.World.Rooms[(RoomId)0x1140].Set(up);
                Game.World.Rooms.SetBigRoom((RoomId)A, 2, 2, true);
                entryRoom = C;
                Do("setup", () =>
                {
                    Game.Memory.link_num_keys = 1;
                    Game.Memory.link_item_torch = 1;
                    Game.Memory.hud_cur_item = 11;   // the lamp
                    Game.Memory.current_item_y = 9;
                    Game.Memory.link_magic_power = 0x80;
                });
                Go(C, 0x100, 0x1a0, "up in C");
                Do("start", () => LogObj("start"));
                Go(C, 0x58, 0x40, "left of C's switch");
                Go(A, 0x58, 0x1c0, "up into A");
                Go(A, 0xa8, 0x1c0, "above C's switch, in A");
                Do("before", () => LogObj("before the switch"));
                Go(A, 0xa8, 0x1fc, "down onto C's switch, center still in A", 120);
                Hold(Buttons.None, 60, "stand on it");
                Do("switch", () => LogObj("switch"));
                Go(C, 0x58, 0x30, "below A's chest");
                Go(C, 0x58, 0x04, "against A's chest from C", 90);
                Hold(Buttons.A, 6, "open it");
                Hold(Buttons.None, 120, "receive");
                Do("chest", () => LogObj("chest"));
                Go(C, 0x140, 0x30, "beside A's key door");
                Go(A, 0x140, 0x1a0, "into A beside it");
                Go(A, 0x100, 0x1a0, "above A's key door (A's bottom side, at the seam)");
                Go(A, 0x100, 0x1d0, "against it from A", 90);
                Hold(Buttons.Down, 60, "push the door with the key");
                Do("door", () => LogObj("door"));
                Go(C, 0x100, 0x30, "down through the opened door into C");
                Go(A, 0x100, 0x1a0, "back up through it into A");
                Go(A, 0x180, 0x144, "toward B's pot");
                Go(A, 0x1f8, 0x144, "against B's pot from A", 90);
                Hold(Buttons.A, 6, "lift it");
                Hold(Buttons.None, 40, "carry");
                Do("pot", () => LogObj("pot"));
                Hold(Buttons.A, 6, "throw it");
                Hold(Buttons.None, 40, "...");
                Go(A, 0x1c0, 0x1c4, "toward B's torch");
                Go(A, 0x1f8, 0x1c4, "against B's torch from A", 90);
                Hold(Buttons.Y, 6, "lamp");
                Hold(Buttons.None, 60, "...");
                Do("torch", () => LogObj("torch"));
                Go(A, 0x1c0, 0xa4, "toward A's block");
                Go(A, 0x1e8, 0xa4, "against A's block", 90);
                Hold(Buttons.Right, 90, "push it right across the seam");
                Do("block", () => LogObj("block"));
                Go(A, 0x1c0, 0x1fa, "toward the corner of A, B and C");
                Go(A, 0x1f8, 0x1fa, "onto C's corner switch facing B's corner pot (center in A)", 90);
                Hold(Buttons.None, 50, "...");
                Do("switch+pot 1", () => LogObj("on C's switch"));
                Hold(Buttons.A, 6, "lift B's pot");
                Hold(Buttons.None, 40, "carry");
                Do("switch+pot 2", () => LogObj("B's pot lifted"));
                Hold(Buttons.A, 6, "throw it");
                Hold(Buttons.None, 40, "...");
                Go(A, 0x140, 0x140, "away from the corner");
                Go(A, 0x88, 0x140, "below A's crystal switch, far");
                Go(A, 0x88, 0xc8, "below A's crystal switch");
                Go(A, 0x88, 0x9c, "against it", 90);
                Do("pegs 0", () =>
                {
                    LogObj("pegs before");
                    var sp = new List<string>();
                    for (int k = 0; k < 16 + Triforge.ZeldaGame.ExtSpriteSlots.Count; k++)
                        if (Game.Memory.sprite_state[k] != 0)
                            sp.Add($"{k}:{Game.Memory.sprite_type[k]:x}@{Triforge.ZeldaGame.Sprite.Sprite_GetX(k):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(k):x}");
                    ctx.Log($"bo sprites {string.Join(" ", sp)} barrier {Game.Memory.g_ram[0x7EC172 - 0x7E0000]:x}");
                });
                Hold(Buttons.B, 6, "sword on the crystal switch");
                Hold(Buttons.None, 80, "...");
                Do("pegs 1", () => LogObj("pegs after"));
                Go(A, 0x1c0, 0x100, "back");
                Go(B, 0x80, 0x100, "into B");
                Go(D, 0x80, 0x100, "into D");
                Go(C, 0x180, 0x100, "into C");
                Go(A, 0x180, 0x100, "into A");
                Do("kept", () => LogObj("kept"));
                Go(A, 0x1f0, 0x40, "top right of A (the view across the seam)");
                Do("cam", () => camLog = true);
                Go(0x1140, 0x1f0, 0x180, "out by A's top edge into 0x1140", 400);
                Do("out", () => ctx.Log($"obj out {Where()}"));
            }
            else if (bigT == "dark" || bigT == "stairs")
            {
                // dark: a dark 2 x 1 (0x11A0, 0x11A1), a torch in each part, lit with the lamp one after the other, then
                // walked across: the light level counts both parts' torches. stairs: a 2 x 1 (0x11C0, 0x11C1), straight
                // stairs up in 0x11C1's top wall near the seam (to 0x11D1), taken with the view across the seam.
                int h0 = bigT == "dark" ? 0x11a0 : 0x11c0;
                var a = NewPart(); var b = NewPart();
                a.Doors[2].Add(new RoomDoor(Facing.Down, 7, 0));
                a.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
                if (bigT == "dark")
                {
                    a.LightsOut = b.LightsOut = true;
                    a.Torches.Add(new RoomTorch(30, 20));
                    b.Torches.Add(new RoomTorch(30, 20));
                }
                else
                {
                    b.Objects[0].Add(new RoomObject((RoomSpecialObject)0x1e, 8, 4));
                    b.SetStairDestination(0, (RoomId)0x11d1);
                    var to = NewPart();
                    to.Objects[0].Add(new RoomObject((RoomSpecialObject)0x29, 8, 55));
                    to.SetStairDestination(0, (RoomId)(h0 + 1));
                    Game.World.Rooms[(RoomId)0x11d1].Set(to);
                }
                Game.World.Rooms[(RoomId)h0].Set(a); Game.World.Rooms[(RoomId)(h0 + 1)].Set(b);
                Game.World.Rooms.SetBigRoom((RoomId)h0, 2, 1, true);
                entryRoom = h0;
                Do("setup", () =>
                {
                    Game.Memory.link_item_torch = 1;
                    Game.Memory.hud_cur_item = 11;
                    Game.Memory.current_item_y = 9;
                    Game.Memory.link_magic_power = 0x80;
                });
                void Light(string what) => ctx.Log($"bo light {what} {Where()} lit {Game.Memory.dung_num_lit_torches} color {Game.Memory.overworld_fixed_color_plusminus} parts {R(h0, 0x2000 + (20 * 64 + 30) * 2):x} {R(h0 + 1, 0x2000 + (20 * 64 + 30) * 2):x}");
                Go(h0, 0x100, 0x1a0, "up in the left part");
                if (bigT == "dark")
                {
                    Do("dark0", () => Light("none"));
                    Go(h0, 0xc0, 0xa4, "toward the left part's torch");
                    Go(h0, 0xe8, 0xa4, "against it", 90);
                    Hold(Buttons.Y, 6, "lamp");
                    Hold(Buttons.None, 80, "...");
                    Do("dark1", () => Light("one"));
                    Go(h0, 0xe8, 0xd0, "around it");
                    Go(h0 + 1, 0xc0, 0xd0, "into the right part");
                    Go(h0 + 1, 0xc0, 0xa4, "toward its torch");
                    Go(h0 + 1, 0xe8, 0xa4, "against it", 90);
                    Hold(Buttons.Y, 6, "lamp");
                    Hold(Buttons.None, 80, "...");
                    Do("dark2", () => Light("two"));
                    Go(h0, 0x180, 0x100, "back into the left part");
                    Do("dark3", () => Light("back in the left part"));
                    Hold(Buttons.None, 800, "wait for the torches to burn out");
                    Do("dark4", () => Light("burnt out"));
                }
                else
                {
                    Go(h0, 0x180, 0x80, "toward the seam");
                    Go(h0 + 1, 0x50, 0x80, "right of the seam, below the stairs");
                    Do("cam", () => camLog = true);
                    Go(h0 + 1, 0x50, 0x10, "up the stairs", 300);
                    Do("after", () => ctx.Log($"bo after {Where()}"));
                }
            }
            else
            {
                var a = NewPart(); var b = NewPart();
                a.Doors[2].Add(new RoomDoor(Facing.Down, 7, 0));
                a.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
                if (bigT == "hole")
                {
                    a.Objects[0].Add(new RoomObject((RoomObjectId)0xa4, 46, 20, 0, 0));   // a hole near the seam, to the room below
                    a.HoleDestination = (RoomId)0x1180;
                    Game.World.Rooms[(RoomId)0x1180].Set(NewPart());
                }
                else
                {
                    b.Objects[0].Add(new RoomObject((RoomObjectId)0xa4, 2, 20, 0, 0));   // a pit just past the seam
                    b.PitsHurt = true;
                }
                Game.World.Rooms[(RoomId)0x1170].Set(a); Game.World.Rooms[(RoomId)0x1171].Set(b);
                Game.World.Rooms.SetBigRoom((RoomId)0x1170, 2, 1, true);
                entryRoom = 0x1170;
                if (bigT == "die")
                    Do("one quarter heart left", () =>
                    {
                        Game.Memory.link_health_current = 2;
                        if (Game.Launch.Get("PBIGFAIRY") != "1")
                            for (int bi = 0; bi < 4; bi++) Game.Memory.Set_link_bottle_info(bi, 0);   // no fairy: the game over menu
                    });
                Go(0x1170, 0x100, 0x1a0, "up in 0x1170");
                Go(0x1170, 0x180, 0xb0, "toward the seam");
                if (bigT == "hole")
                    Go(0x1170, 0x178, 0xa8, "into the hole", 200);
                else
                    Go(0x1171, 0x30, 0xa8, "across the seam into the pit", 200);
                Hold(Buttons.None, 300, "fall, come back");
                Do("after", () => ctx.Log($"bo after {Where()} hp {Game.Memory.link_health_current} mod {Game.Memory.main_module_index:x}"));
                Go(0x1170, 0x180, 0x100, "walk on (after it)");
            }
            p = $"room:{entryRoom:x}";
            int saveAt = int.TryParse(Game.Launch.Get("PSAVE"), out int sva) ? sva : -1;
            int saveXAt = int.TryParse(Game.Launch.Get("PSAVEX"), out int svx) ? svx : -1;
            int loadAt = int.TryParse(Game.Launch.Get("PLOAD"), out int lda) ? lda : -1;
            bool armSaveX = false, lastBig = false;
            Game.Events.Frame.Ended.Subscribe(_ => _frame++);   // game frames (as TF_SHOT counts them)
            int si = 0, sf = 0, bt3 = -1, lastSub3 = -1, lastRoom3 = -1, lastMod3 = -1, lastPart = -1, camX = -1, camY = -1, camN = 0, camJumps = 0;
            Game.Events.Input.Read.Subscribe(e =>
            {
                int mod = Game.Memory.main_module_index, sub = Game.Memory.submodule_index;
                if (bt3 < 0 && Game.World.IsIndoors && RoomNumbers.Now == entryRoom) bt3 = 0;
                if (bt3 < 0) return;
                bt3++;
                int room = Game.Memory.dungeon_room_index;
                int part = Triforge.ZeldaGame.DungBigRoom.CurrentPart;
                if (sub != lastSub3 || room != lastRoom3 || mod != lastMod3)
                    ctx.Log($"bo t{bt3} mod {mod:x}.{sub:x} {Where()} hp {Game.Memory.link_health_current}");
                lastSub3 = sub; lastRoom3 = room; lastMod3 = mod;
                if (armSaveX && part >= 0 && lastPart >= 0 && part != lastPart)
                {
                    Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Save, 9);
                    LogObj("saved (first frame past the seam)");
                    armSaveX = false;
                }
                lastPart = part;
                if (camLog)
                {
                    int cx = Game.Camera.X, cy = Game.Camera.Y;
                    if (camX >= 0 && (Math.Abs(cx - camX) > 4 || Math.Abs(cy - camY) > 4) && Game.World.IsIndoors)
                    {
                        if (Math.Abs((cx & 0x3ff) - (camX & 0x3ff)) > 4 || Math.Abs((cy & 0x3ff) - (camY & 0x3ff)) > 4)
                            camJumps++;
                        ctx.Log($"cam {((Math.Abs((cx & 0x3ff) - (camX & 0x3ff)) > 4 || Math.Abs((cy & 0x3ff) - (camY & 0x3ff)) > 4) ? "JUMP" : "rebase (same picture)")} t{bt3} {camX:x},{camY:x} -> {cx:x},{cy:x} mod {mod:x}.{sub:x}");
                    }
                    bool big = Triforge.ZeldaGame.DungBigRoom.Active;
                    if (camN++ % 8 == 0 || big != lastBig)
                        ctx.Log($"cam t{bt3} f{_frame} {cx:x} {cy:x} mod {mod:x}.{sub:x} link {Game.Link.X:x} {Game.Link.Y:x} big {big} inidisp {Game.Memory.INIDISP_copy:x} filter {Game.Memory.darkening_or_lightening_screen:x} mosaic {Game.Memory.mosaic_level:x}");
                    lastBig = big;
                    camX = cx; camY = cy;
                    if (camN == 200)
                    {
                        ctx.Log($"cam done: {camJumps} jumps");
                        camLog = false;
                    }
                }
                if (mod == 0x12 && bt3 % 40 < 3)
                    e.Held |= Buttons.A;   // the game over menu: Continue
                if (si >= steps.Count || mod != 7 || sub != 0)
                    return;
                var st = steps[si];
                if (sf == 0)
                {
                    if (si == saveAt)
                    {
                        Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Save, 9);
                        LogObj($"saved before step {si}");
                        saveAt = -1;
                    }
                    if (si == saveXAt)
                    {
                        armSaveX = true;
                        saveXAt = -1;
                    }
                    if (si == loadAt)
                    {
                        loadAt = -1;
                        Triforge.ZeldaGame.ZeldaRtl.SaveLoadSlot(Triforge.ZeldaGame.ZeldaRtl.kSaveLoad_Load, 9);
                        LogObj($"loaded before step {si}");
                        return;
                    }
                }
                if (st.act != null)
                {
                    st.act();
                    si++; sf = 0;
                    return;
                }
                if (st.room < 0)
                {
                    e.Held |= st.hold;
                    if (Game.Launch.Get("PBIGDBG") == "1" && sf % 10 == 0)
                        ctx.Log($"dbg {st.what} var2 {Game.Memory.tiledetect_var2:x} to {Game.Memory.gravestone_push_timeout} orth {Game.Memory.link_num_orthogonal_directions} st0 {Game.Memory.Get_dung_replacement_tile_state(0):x} ch {Game.Memory.Get_index_of_changable_dungeon_objs(0)}{Game.Memory.Get_index_of_changable_dungeon_objs(1)} mask {Game.Memory.tilemap_location_calc_mask:x} {Where()}");
                    if (++sf >= st.frames)
                    {
                        ctx.Log($"bo step {si} '{st.what}' done {Where()}");
                        si++; sf = 0;
                    }
                    return;
                }
                int tx = Game.World.Rooms[(RoomId)st.room].WorldX(st.x), ty = Game.World.Rooms[(RoomId)st.room].WorldY(st.y);
                int lx = Game.Link.X + 8, ly = Game.Link.Y + 12;
                if (lx < tx - 2) e.Held |= Buttons.Right; else if (lx > tx + 2) e.Held |= Buttons.Left;
                if (ly < ty - 2) e.Held |= Buttons.Down; else if (ly > ty + 2) e.Held |= Buttons.Up;
                if (++sf > st.frames || Math.Abs(lx - tx) <= 2 && Math.Abs(ly - ty) <= 2)
                {
                    ctx.Log($"bo step {si} '{st.what}' {(sf > st.frames ? "STOPPED" : "reached")} {Where()}");
                    si++; sf = 0;
                }
            });
        }
        if (p == "bigroom")
        {
            int lay = int.Parse(Game.Launch.Get("PBLAY") ?? "7");
            // PCARVE unset: the inner sides opened by SetBigRoom(..., openSeams: true); 1: covered with floor here; 0: doorways.
            string pcarve = Game.Launch.Get("PCARVE");
            bool helper = pcarve == null;
            bool carve = pcarve == "1";
            var g = Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition;
            RoomDefinition Part(bool l, bool r, bool u, bool dn)
            {
                var d = new RoomDefinition();
                d.Layout = (RoomLayout)(lay);
                d.Floor1 = 1; d.Floor2 = int.Parse(Game.Launch.Get("PBFLOOR2") ?? "1");
                Array.Copy(g.Header, d.Header, 14);
                d.Header[5] = d.Header[6] = 0;   // no room tags
                if (carve)
                {
                    // Floor2 (0xdb, 4-way, (size + 1) * 4 tiles) over the layout's walls on the inner sides.
                    for (int a = 0; a < 64; a += 16)
                    {
                        if (l) d.Objects[0].Add(new RoomObject((RoomObjectId)0xdb, 0, a, 1, 3));
                        if (r) d.Objects[0].Add(new RoomObject((RoomObjectId)0xdb, 56, a, 1, 3));
                        if (u) d.Objects[0].Add(new RoomObject((RoomObjectId)0xdb, a, 0, 3, 1));
                        if (dn) d.Objects[0].Add(new RoomObject((RoomObjectId)0xdb, a, 56, 3, 1));
                    }
                }
                else if (!helper)
                {
                    if (l) d.Doors[2].Add(new RoomDoor(Facing.Left, 1, 0));
                    if (r) d.Doors[2].Add(new RoomDoor(Facing.Right, 7, 0));
                    if (u) d.Doors[2].Add(new RoomDoor(0, 1, 0));
                    if (dn) d.Doors[2].Add(new RoomDoor(Facing.Down, 7, 0));
                }
                return d;
            }
            var r00 = Part(false, true, false, true);
            var r01 = Part(true, false, false, true);
            var r10 = Part(false, true, true, false);
            var r11 = Part(true, false, true, false);
            // A wall right past the seam in 0x1101 (tiles x 0-3, y 24-39: Link stops before his center crosses), a rat.
            r01.Objects[0].Add(new RoomObject((RoomObjectId)0x61, 0, 24, 0, 3));
            r01.Sprites.Add(new RoomSprite(SpriteId.Rat, 8, 8));
            // 0x1110's bottom door leads to 0x1120 (the 3 x 1's left part, below it); 0x1111's is the way in and out.
            r10.Doors[2].Add(new RoomDoor(Facing.Down, 7, 0));
            r11.Doors[2].Add(new RoomDoor(Facing.Down, 7, 0));
            r11.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
            Game.World.Rooms[(RoomId)0x1100].Set(r00); Game.World.Rooms[(RoomId)0x1101].Set(r01); Game.World.Rooms[(RoomId)0x1110].Set(r10); Game.World.Rooms[(RoomId)0x1111].Set(r11);
            var s0 = Part(false, true, false, false);
            var s1 = Part(true, true, false, false);
            var s2 = Part(true, false, false, false);
            s0.Doors[2].Add(new RoomDoor(0, 1, 0));
            s1.Sprites.Add(new RoomSprite(SpriteId.Rat, 16, 16));
            s2.Doors[2].Add(new RoomDoor(Facing.Down, 7, 0));
            s2.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
            Game.World.Rooms[(RoomId)0x1120].Set(s0); Game.World.Rooms[(RoomId)0x1121].Set(s1); Game.World.Rooms[(RoomId)0x1122].Set(s2);
            Game.World.Rooms.SetBigRoom((RoomId)0x1100, 2, 2, helper);
            Game.World.Rooms.SetBigRoom((RoomId)0x1120, 3, 1, helper);
            ctx.Log($"bigroom of 1111 {Game.World.Rooms[(RoomId)0x1111].BigRoom} of 1121 {Game.World.Rooms[(RoomId)0x1121].BigRoom} of 1130 {Game.World.Rooms[(RoomId)0x1130].BigRoom}");
            p = "room:1111";
            var wps = new List<(int room, int x, int y, string what)>
            {
                (0x1111, 0x100, 0x140, "up in 1111"),
                (0x1101, 0x100, 0x100, "up across the seam into 1101"),
                (0x1100, 0x100, 0x100, "left into 1100"),
                (0x1100, 0x040, 0x040, "top left corner (camera at the edges)"),
                (0x1100, 0x1f0, 0x040, "top, at the seam (the outer wall goes on across it)"),
                (0x1100, 0x1c0, 0x0d0, "back right to the seam"),
                (0x1101, 0x060, 0x0d0, "into the wall past the seam (Link must stop at x ~ 0x1f0, center still in 0x1100)"),
                (0x1100, 0x100, 0x180, "back"),
                (0x1110, 0x100, 0x100, "down into 1110"),
                (0x1110, 0x100, 0x1a0, "to its bottom door"),
                (0x1120, 0x100, 0x080, "down through the door into 1120 (the 3 x 1)"),
                (0x1121, 0x100, 0x100, "right into 1121"),
                (0x1122, 0x100, 0x100, "right into 1122"),
                (0x1122, 0x100, 0x1a0, "to its exit door"),
                (0x1122, 0x100, 0x230, "out"),
            };
            if (Game.Launch.Get("PBSHORT") == "1")
                wps.RemoveRange(1, 6);   // 1111 -> 1110 -> the door down
            int wi = 0, wt = 0, bt2 = -1, lastSub = -1, lastRoom = -1;
            int every = int.TryParse(Game.Launch.Get("PLOG2"), out int pl2) ? pl2 : 20;
            Game.Events.Frame.Ended.Subscribe(_ => _frame++);   // game frames (as TF_SHOT counts them)
            Game.Events.Input.Read.Subscribe(e =>
            {
                int mod = Game.Memory.main_module_index, sub = Game.Memory.submodule_index;
                if (bt2 < 0 && Game.World.IsIndoors && RoomNumbers.Now == 0x1111) bt2 = 0;
                if (bt2 < 0) return;
                bt2++;
                int room = Game.Memory.dungeon_room_index;
                if (sub != lastSub || room != lastRoom)
                    ctx.Log($"br t{bt2} mod {mod:x}.{sub:x} room {room:x} link {Game.Link.X:x} {Game.Link.Y:x} cam {Game.Camera.X:x} {Game.Camera.Y:x} big {Triforge.ZeldaGame.DungBigRoom.Active}");
                lastSub = sub; lastRoom = room;
                if (wi < wps.Count && mod == 7 && sub == 0)
                {
                    var w = wps[wi];
                    int tx = Game.World.Rooms[(RoomId)w.room].WorldX(w.x), ty = Game.World.Rooms[(RoomId)w.room].WorldY(w.y);
                    int lx = Game.Link.X + 8, ly = Game.Link.Y + 12;
                    if (lx < tx - 2) e.Held |= Buttons.Right; else if (lx > tx + 2) e.Held |= Buttons.Left;
                    if (ly < ty - 2) e.Held |= Buttons.Down; else if (ly > ty + 2) e.Held |= Buttons.Up;
                    if (++wt > 400 || Math.Abs(lx - tx) <= 2 && Math.Abs(ly - ty) <= 2)
                    {
                        ctx.Log($"br waypoint {wi} '{w.what}' {(wt > 400 ? "STOPPED" : "reached")} f{_frame} renderer {((Triforge.ZeldaGame.ZeldaRtl.Env.ppu.renderFlags & 1) != 0 ? "new" : "old")} at {Game.Link.X:x} {Game.Link.Y:x} room {room:x} cam {Game.Camera.X:x} {Game.Camera.Y:x}");
                        wi++; wt = 0;
                    }
                }
                else if (wi < wps.Count && Game.World.IsPlaying && !Game.World.IsIndoors)
                {
                    ctx.Log($"br outdoors area {Game.World.Area:x} link {Game.Link.X:x} {Game.Link.Y:x} (left by the exit)");
                    wi = wps.Count;
                }
                if (bt2 % every == 0 && Game.World.IsIndoors)
                {
                    var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                    int bad = 0, seen = 0, other = 0;
                    if (mod == 7 && sub == 0)
                        for (int layer = 0; layer < 2; layer++)
                        {
                            int tb = ppu.bgLayer[layer].tilemapAdr, src = layer == 0 ? 0x4000 : 0x2000;
                            for (int sy = 0; sy < 224; sy += 8)
                                for (int sx = 0; sx < 256; sx += 8)
                                {
                                    int wx = Game.Camera.X + sx, wy = Game.Camera.Y + sy;
                                    if (Triforge.ZeldaGame.DungBigRoom.TileAt(layer, wx, wy) >= 0) { other++; continue; }
                                    int cx = (wx >> 3) & 63, cy = (wy >> 3) & 63;
                                    int got = ppu.vram[(tb + ((cx & 32) != 0 ? 0x400 : 0) + ((cy & 32) != 0 ? 0x800 : 0) + (cy & 31) * 32 + (cx & 31)) & 0x7fff];
                                    int exp = BitConverter.ToUInt16(Game.Memory.g_ram, src + (cy * 64 + cx) * 2);
                                    seen++;
                                    if (got != exp) bad++;
                                }
                        }
                    var sprs = new List<string>();
                    for (int k = 0; k < 16 + Triforge.ZeldaGame.ExtSpriteSlots.Count; k++)
                        if (Game.Memory.sprite_state[k] != 0)
                            sprs.Add($"{k}:{Game.Memory.sprite_type[k]:x}@{Triforge.ZeldaGame.Sprite.Sprite_GetX(k):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(k):x}");
                    ctx.Log($"br t{bt2} room {room:x} link {Game.Link.X:x} {Game.Link.Y:x} cam {Game.Camera.X:x} {Game.Camera.Y:x} tile {Game.Memory.link_tile_below:x} door {Game.Memory.is_standing_in_doorway} big {Triforge.ZeldaGame.DungBigRoom.Active} q {Game.Memory.link_quadrant_x}{Game.Memory.link_quadrant_y} vram {bad}/{seen} other {other} spr {string.Join(" ", sprs)}");
                }
            });
        }
        // PROBE=cgram: logs the background palettes (CGRAM 0-127) once outdoors, and the colors under Link's feet.
        if (Game.Launch.Get("PCGRAM") != null)
            Game.Events.World.AreaEntered.Subscribe(e =>
            {
                var cg = Triforge.ZeldaGame.ZeldaRtl.Env.ppu.cgram;
                ctx.Log($"area {e.Area:x} world {e.World?.Id} aux_tile {Game.Memory.aux_tile_theme_index:x} main_tile {Game.Memory.main_tile_theme_index:x} spr {Game.Memory.sprite_graphics_index:x}");
                for (int r = 2; r < 8; r++)
                    ctx.Log($"pal {r}: " + string.Join(" ", Enumerable.Range(0, 16).Select(i => cg[r * 16 + i].ToString("x4"))));
            });
        if (Game.Launch.Get("PNOFILTER") != null)
            Game.Events.Game.FileStarted.Subscribe(_ => { foreach (var w in Game.World.ModWorlds.All) w.SetColorFilter(-1, (i, c) => c); });
        if (p == "cgram")
        {
            bool done = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (done || !Game.World.IsPlaying || Game.World.IsIndoors) return;
                done = true;
                var cg = Triforge.ZeldaGame.ZeldaRtl.Env.ppu.cgram;
                for (int r = 0; r < 8; r++)
                    ctx.Log($"pal {r}: " + string.Join(" ", Enumerable.Range(0, 16).Select(i => cg[r * 16 + i].ToString("x4"))));
            });
        }
        // PROBE=pendantsave: once playing, clears the Wisdom pendant (bit 1), receives it the game's way (item 0x38),
        // saves like the pause menu, and logs the pendants in WRAM and in the file's SRAM slot at each step.
        if (p == "pendantsave")
        {
            int t2 = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors && t2 == 0)
                    return;
                t2++;
                var R = Game.Memory.g_ram;
                int slot = ((Game.Memory.srm_var1 >> 1) - 1) * 0x500;
                string State() => $"wram {Convert.ToString(R[0xF374], 2)} sram {Convert.ToString(Triforge.ZeldaGame.ZeldaRtl.Env.sram[slot + 0x374], 2)} slot {slot / 0x500 + 1}";
                if (t2 == 30) { R[0xF374] &= 0xfe; Triforge.ZeldaGame.ZeldaRtl.Env.sram[slot + 0x374] &= 0xfe; ctx.Log("cleared: " + State()); }
                if (t2 == 40) ctx.Log($"receive 0x38: {Game.Link.Receive(ReceiptId.PendantOfWisdom)} " + State());
                if (t2 == 150) { ctx.Log("before save: " + State()); Triforge.Engine.GameSave.Save(); ctx.Log("after save: " + State()); }
            });
        }
        // PROBE=options: once playing, the engine's options screen opened (POPTROW: the row chosen, by Down presses)
        if (p == "options")
        {
            bool opened = false;
            int playing = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (opened || !Game.World.IsPlaying || ++playing < 120)
                    return;
                opened = true;
                var ui = typeof(Triforge.Presentation.Ui.UiScreen).Assembly;
                var screen = Activator.CreateInstance(ui.GetType("Triforge.Presentation.Ui.OptionsScreen"), new object[] { int.TryParse(Game.Launch.Get("POPTTAB"), out int t) ? t : 1 });
                ui.GetType("Triforge.Presentation.Ui.UiScreens").GetMethod("Open").Invoke(null, new[] { screen });
            });
        }
        // PROBE=pauseask: once playing, the pause menu opened on its Reset question with unsaved progress.
        if (p == "pauseask")
        {
            bool opened = false;
            int playing = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (opened || !Game.World.IsPlaying || ++playing < 200)
                    return;
                opened = true;
                // (the engine's own pause screen, internal: through reflection)
                var ui = typeof(Triforge.Presentation.Ui.UiScreen).Assembly;
                var all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var pause = Activator.CreateInstance(ui.GetType("Triforge.Presentation.Ui.PauseScreen"), all, null,
                    new object[] { (Func<bool>)(() => true), (Func<bool>)(() => true), (Action)(() => { }), (Action)(() => { }), (Action)(() => { }), "Reset" }, null);
                ui.GetType("Triforge.Presentation.Ui.UiScreens").GetMethod("Open").Invoke(null, new[] { pause });
            });
        }
        // PROBE=menukeys: sets the pause menu to M (keyboard) and Back + Start (controller), logs them and zelda3.ini's
        // lines, refuses Start alone and a mixed pair, then puts the defaults back.
        if (p == "menukeys")
        {
            string Show(IReadOnlyList<ControlInput> c) => string.Join(" + ", c.Select(i => i.Name));
            ctx.Log($"menu default: {Show(Game.Controls.MenuKeyboard)} / {Show(Game.Controls.MenuController)}");
            ctx.Log($"set M: {Game.Controls.SetMenu(ControlInput.OfKey(Microsoft.Xna.Framework.Input.Keys.M)) ?? "ok"}");
            var start = Game.Controls.Controller(Buttons.Start);
            var select = Game.Controls.Controller(Buttons.Select);
            ctx.Log($"set Start alone: {Game.Controls.SetMenu(start) ?? "ok"}");
            ctx.Log($"set Select + Start: {Game.Controls.SetMenu(select, start) ?? "ok"}");
            ctx.Log($"set M + Start: {Game.Controls.SetMenu(ControlInput.OfKey(Microsoft.Xna.Framework.Input.Keys.M), start) ?? "ok"}");
            ctx.Log($"menu now: {Show(Game.Controls.MenuKeyboard)} / {Show(Game.Controls.MenuController)}");
            var cs = Triforge.Engine.Settings.SettingsStore.General.Controls;
            ctx.Log($"settings: menu {cs.KeyboardMenu} / {cs.GamepadMenu}");
            Game.Controls.ResetMenu();
            ctx.Log($"menu reset: {Show(Game.Controls.MenuKeyboard)} / {Show(Game.Controls.MenuController)}");
        }
        // PROBE=findsprite:TT : logs the game's rooms whose sprite list has type TT (hex), with their positions.
        if (p.StartsWith("findsprite:"))
        {
            int type = Convert.ToInt32(p[11..], 16);
            for (int r = 0; r < 0x128; r++)
            {
                var d = Game.World.Rooms[(RoomId)r].Definition;
                foreach (var s in d.Sprites)
                    if (s.Type == type)
                        ctx.Log($"room {r:x}: type {type:x} x {s.B1 & 31} y {s.B0 & 31} bit7 {s.B0 >> 7}");
            }
        }
        // PROBE=area:AA:X:Y : once outdoors, a warp to the game's area AA at 16-px tile (X, Y) from its top left.
        // PMAPRGBA=1: the area Link is in (its tiles now, mods' included) drawn tile by tile into map_AA.rgba in the
        // Probe's folder (8 bytes of width and height, then RGBA), 300 frames after he arrives outdoors; tools turn it
        // into a PNG. To plan changes to the world.
        if (Game.Launch.Get("PMAPRGBA") == "1")
        {
            int seenMap = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors || ++seenMap != 300) return;
                var tiles = Game.World.Overworld.Snapshot();
                int th = tiles.GetLength(0), tw = tiles.GetLength(1), w = tw * 16, h = th * 16;
                var cache = new Dictionary<int, uint[]>();
                var buf = new byte[8 + w * h * 4];
                BitConverter.GetBytes(w).CopyTo(buf, 0); BitConverter.GetBytes(h).CopyTo(buf, 4);
                for (int ty = 0; ty < th; ty++)
                    for (int tx = 0; tx < tw; tx++)
                    {
                        int t = tiles[ty, tx];
                        if (!cache.TryGetValue(t, out var px)) cache[t] = px = Game.World.Overworld.Map16Picture(t).GetPixels();
                        for (int y = 0; y < 16; y++)
                            for (int x = 0; x < 16; x++)
                            {
                                uint c = px[y * 16 + x];
                                int o = 8 + ((ty * 16 + y) * w + tx * 16 + x) * 4;
                                buf[o] = (byte)c; buf[o + 1] = (byte)(c >> 8); buf[o + 2] = (byte)(c >> 16); buf[o + 3] = 255;
                            }
                    }
                System.IO.File.WriteAllBytes(ctx.PathOf($"map_{(int?)Game.World.Overworld.CurrentArea:x2}.rgba"), buf);
                ctx.Log($"map of area {(int?)Game.World.Overworld.CurrentArea:x2}: {tw} x {th} tiles");
            });
        }
        // PHUDCHECK=1: logs the HUD's counters' upgrades once they leave their tables (arrows 0-7, bombs 0-7)
        if (Game.Launch.Get("PHUDCHECK") == "1")
        {
            int seen = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                var R = Game.Memory.g_ram;
                if (seen < 5 && (R[0xF371] > 7 || R[0xF370] > 7)) { seen++; ctx.Log($"hudcheck: arrows up {R[0xF371]:x2} bombs up {R[0xF370]:x2} room {RoomNumbers.Now:x4} frame {Game.World.FrameCounter}"); }
            });
        }
        // PLAYOUTS=1: the 8 room layouts' objects (kDungeonRoomDefault, as room_RRRR.txt lists them) into layouts.txt
        if (Game.Launch.Get("PLAYOUTS") == "1")
        {
            var A = typeof(Triforge.ZeldaGame.Assets);
            byte[] ld = Triforge.ZeldaGame.Assets.g_asset_ptrs[Triforge.ZeldaGame.Assets.kDungeonRoomDefault_idx];
            int lb = Triforge.ZeldaGame.Assets.g_asset_offsets[Triforge.ZeldaGame.Assets.kDungeonRoomDefault_idx];
            var sb = new System.Text.StringBuilder();
            for (int l = 0; l < 8; l++)
            {
                int off = Triforge.ZeldaGame.Assets.GetAssetU16(Triforge.ZeldaGame.Assets.kDungeonRoomDefaultOffs_idx, l);
                sb.AppendLine($"layout {l}");
                for (int q = lb + off; ; q += 3)
                {
                    ushort d = BitConverter.ToUInt16(ld, q);
                    if (d == 0xffff || d == 0xfff0) break;
                    var o = RoomObject.FromStored(ld[q], ld[q + 1], ld[q + 2]);
                    string id = o.B0 >= 0xfc ? $"h{0x100 + (o.B2 & 0x3f):x3}" : o.B2 >= 0xf8 ? $"x{0xf80 + ((o.B2 - 0xf8) << 4) + ((o.B1 & 3) << 2) + (o.B0 & 3):x3}" : $"o{o.B2:x2} s{o.B0 & 3}{o.B1 & 3}";
                    sb.AppendLine($"  {id} @{o.X},{o.Y}");
                }
            }
            System.IO.File.WriteAllText(ctx.PathOf("layouts.txt"), sb.ToString());
        }
        // PROOMSHOTS=all | 0c9,0da,...: each of those rooms entered in turn (an entrance copied into it, the game's
        // module 6 run from indoors) and, once shown, the whole room (512 x 512: dung_bg2 under dung_bg1, the VRAM's
        // tiles in the CGRAM's colors) written to room_RRRR.rgba (as PMAPRGBA's) with room_RRRR.txt: its header,
        // layout, floors, every object (id, x, y, sizes) by layer and its doors - what the tower's room generator
        // learns from, and how its own rooms are looked at.
        if (Game.Launch.Get("PROOMSHOTS") is string rsl)
        {
            // changed:4000-40ff: the rooms of that range a mod has set (read once the mods are loaded)
            var rooms = rsl == "all" ? Enumerable.Range(0, 0x128).ToList() : rsl.StartsWith("changed:") ? new List<int>() : rsl.Split(',').Select(x => Convert.ToInt32(x, 16)).ToList();
            // PROOMLIKE=auto: each room entered like its own dungeon's (or cave's) entrance, in its own graphics (the
            // entrance's main tile set): the entrance into it, else one into the palace whose map has it
            string likeText = Game.Launch.Get("PROOMLIKE") ?? "25";
            int LikeOf(int r) => likeText != "auto" ? Convert.ToInt32(likeText, 16) : ProbeRooms.OwnEntrance(r) ?? 0x25;
            var ents = new Dictionary<int, int>();
            void Prepare()
            {
                if (rsl.StartsWith("changed:") && rooms.Count == 0)
                {
                    var q = rsl[8..].Split('-').Select(x => Convert.ToInt32(x, 16)).ToArray();
                    rooms.AddRange(Game.World.Rooms.Changed.Select(r => (int)r.Id).Where(r => r >= q[0] && r <= q[1]).OrderBy(r => r));
                }
                foreach (var r in rooms) if (!ents.ContainsKey(r)) ents[r] = (int)(Game.World.Entrances.AddLike((EntranceId)(LikeOf(r)), (RoomId)r));
            }
            int idx = 0, wait = 0, stall = 0;
            bool asked = false, forced = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (ents.Count == 0) Prepare();
                if (idx >= rooms.Count) return;
                if (asked && ++stall > 900) { ctx.Log($"roomshot {rooms[idx]:x4} skipped (stuck)"); idx++; asked = false; stall = 0; forced = true; }
                if (!Game.World.IsPlaying && !(forced && !asked)) return;
                forced = false;
                int room = rooms[idx];
                if (!asked)
                {
                    asked = true; wait = 0; stall = 0;
                    Game.Memory.Set_save_dung_info(room, 0);
                    if (!Game.World.IsIndoors) { Game.World.EnterEntrance((EntranceId)ents[room]); return; }
                    Game.Memory.which_entrance = (byte)ents[room];
                    Triforge.ZeldaGame.RoomStore.EntranceHi = ents[room] >> 8;
                    Game.Memory.main_module_index = 6;
                    Game.Memory.submodule_index = 0;
                    Game.Memory.subsubmodule_index = 0;
                    return;
                }
                if (RoomNumbers.Now != room) { if (++wait > 300) asked = false; return; }   // not there (walked out): asked again
                if (wait < 1000) wait = 1000;   // there: counted from now
                if (++wait < 1030) return;
                var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                const int W = 512;
                var buf = new byte[8 + W * W * 4];
                BitConverter.GetBytes(W).CopyTo(buf, 0); BitConverter.GetBytes(W).CopyTo(buf, 4);
                foreach (var (layer, bgi) in new[] { (2, 1), (1, 0) })
                {
                    int chr = ppu.bgLayer[bgi].tileAdr;
                    for (int ty = 0; ty < 64; ty++)
                        for (int tx = 0; tx < 64; tx++)
                        {
                            int e = layer == 2 ? Game.Memory.Get_dung_bg2(ty * 64 + tx) : Game.Memory.Get_dung_bg1(ty * 64 + tx);
                            int t = e & 0x3ff, pal = e >> 10 & 7;
                            bool hf = (e & 0x4000) != 0, vf = (e & 0x8000) != 0;
                            for (int y = 0; y < 8; y++)
                            {
                                int sy = vf ? 7 - y : y;
                                int a = (chr + t * 16 + sy) & 0x7fff, b = (chr + t * 16 + 8 + sy) & 0x7fff;
                                ushort p01 = ppu.vram[a], p23 = ppu.vram[b];
                                for (int x = 0; x < 8; x++)
                                {
                                    int bit = hf ? x : 7 - x;
                                    int ci = (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
                                    if (ci == 0 && layer == 1) continue;
                                    ushort c = ppu.cgram[ci == 0 ? 0 : pal * 16 + ci];
                                    int o = 8 + ((ty * 8 + y) * W + tx * 8 + x) * 4;
                                    buf[o] = (byte)((c & 31) << 3); buf[o + 1] = (byte)((c >> 5 & 31) << 3); buf[o + 2] = (byte)((c >> 10 & 31) << 3); buf[o + 3] = 255;
                                }
                            }
                        }
                }
                System.IO.File.WriteAllBytes(ctx.PathOf($"room_{room:x4}.rgba"), buf);
                var d = Game.World.Rooms[(RoomId)room].Definition;
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"room {room:x4} layout {d.Layout} floor1 {d.Floor1} floor2 {d.Floor2} bg2mode {(int)d.Background} palette {d.Palette:x2} tileset {d.TileSet:x2} sprgfx {d.SpriteGraphics:x2} effect {(int)d.Effect:x2} tag1 {(int)d.Tag1:x2} tag2 {(int)d.Tag2:x2} lightsout {d.LightsOut} collision {d.Collision}");
                for (int l = 0; l < 3; l++)
                {
                    foreach (var o in d.Objects[l])
                    {
                        string id = o.B0 >= 0xfc ? $"h{0x100 + (o.B2 & 0x3f):x3}" : o.B2 >= 0xf8 ? $"x{0xf80 + ((o.B2 - 0xf8) << 4) + ((o.B1 & 3) << 2) + (o.B0 & 3):x3}" : $"o{o.B2:x2} s{o.B0 & 3}{o.B1 & 3}";
                        sb.AppendLine($"L{l} {id} @{o.X},{o.Y}");
                    }
                    foreach (var dr in d.Doors[l]) sb.AppendLine($"L{l} door side {dr.Side} pos {dr.Position} type {dr.Type:x2}");
                }
                foreach (var s in d.Sprites) sb.AppendLine($"sprite {s.Type:x2} @{s.X},{s.Y}");
                System.IO.File.WriteAllText(ctx.PathOf($"room_{room:x4}.txt"), sb.ToString());
                ctx.Log($"roomshot {room:x4} ({idx + 1}/{rooms.Count})");
                idx++; asked = false;
            });
        }
        // PAREAS=13,14,1b: those game areas drawn in their own graphics and colors (Game.Graphics) into
        // garea_AA.rgba (as PMAPRGBA's) and their tile numbers into garea_AA.txt, once the game data is loaded
        if (Game.Launch.Get("PAREAS") is string pas)
        {
            bool doneAreas = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (doneAreas || !Game.World.IsPlaying) return;
                doneAreas = true;
                foreach (var a in pas.Split(',').Select(x => Convert.ToInt32(x, 16)))
                {
                    var map = Game.World.Overworld.GameAreaMap((AreaId)a);
                    int th = map.GetLength(0), tw = map.GetLength(1), w = tw * 16, h = th * 16;
                    var buf = new byte[8 + w * h * 4];
                    BitConverter.GetBytes(w).CopyTo(buf, 0); BitConverter.GetBytes(h).CopyTo(buf, 4);
                    var txt = new System.Text.StringBuilder();
                    for (int ty = 0; ty < th; ty++)
                    {
                        for (int tx = 0; tx < tw; tx++)
                        {
                            int t = map[ty, tx];
                            txt.Append(t.ToString("x3")).Append(' ');
                            var px = Game.Graphics.TilePixels((AreaId)a, t, false);
                            for (int y = 0; y < 16; y++)
                                for (int x = 0; x < 16; x++)
                                {
                                    uint c = px[y * 16 + x];
                                    int o = 8 + ((ty * 16 + y) * w + tx * 16 + x) * 4;
                                    buf[o] = (byte)c; buf[o + 1] = (byte)(c >> 8); buf[o + 2] = (byte)(c >> 16); buf[o + 3] = 255;
                                }
                        }
                        txt.AppendLine();
                    }
                    System.IO.File.WriteAllBytes(ctx.PathOf($"garea_{a:x2}.rgba"), buf);
                    System.IO.File.WriteAllText(ctx.PathOf($"garea_{a:x2}.txt"), txt.ToString());
                    ctx.Log($"game area {a:x2}: {tw} x {th}");
                }
                // PAREATILES=1: every tile either world uses, in each of those areas' graphics (tiles_AA.bin: 256 RGB pixels a
                // tile, in the order of tiles.txt: its number, then the behavior of its four 8 x 8 parts), to mend the
                // open world's borders (docs/dev/open-world.md)
                if (Game.Launch.Get("PAREATILES") == "1")
                {
                    var used = new SortedSet<int>();
                    foreach (var a in pas.Split(',').Select(x => Convert.ToInt32(x, 16)))
                        foreach (int t in Game.World.Overworld.GameAreaMap((AreaId)a))
                            used.Add(t);
                    int to8 = Triforge.ZeldaGame.Assets.kMap16ToMap8_idx, attrs = Triforge.ZeldaGame.Assets.kMap8DataToTileAttr_idx;
                    System.IO.File.WriteAllLines(ctx.PathOf("tiles.txt"), used.Select(t => t.ToString("x3") + string.Concat(Enumerable.Range(0, 4).Select(q =>
                    {
                        int w = Triforge.ZeldaGame.Assets.GetAssetU16(to8, t * 4 + q), b = Triforge.ZeldaGame.Assets.GetAssetU8(attrs, w & 0x1ff);
                        return " " + (b >= 0x10 && b < 0x1c ? b | w >> 14 : b).ToString("x2");
                    }))));
                    foreach (var a in pas.Split(',').Select(x => Convert.ToInt32(x, 16)))
                    {
                        var all = new byte[used.Count * 768];
                        int at = 0;
                        foreach (int t in used)
                            foreach (uint c in Game.Graphics.TilePixels((AreaId)a, t, false))
                            {
                                all[at++] = (byte)c;
                                all[at++] = (byte)(c >> 8);
                                all[at++] = (byte)(c >> 16);
                            }
                        System.IO.File.WriteAllBytes(ctx.PathOf($"tiles_{a:x2}.bin"), all);
                    }
                    ctx.Log($"{used.Count} tiles written for each area");
                }
            });
        }
        // PMAP7=1: once the game's world map is open, its mode 7 plane (128 x 128 tiles of 8 x 8, VRAM) drawn in its colors
        // into map7.rgba (8-byte header w, h), with the map's state (M7Y, BG1HOFS, flags) logged
        if (Game.Launch.Get("PMAP7") == "1")
        {
            bool m7done = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (m7done || !Game.World.Map.IsOpen) return;
                m7done = true;
                var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
                var buf = new byte[8 + 1024 * 1024 * 4];
                BitConverter.GetBytes(1024).CopyTo(buf, 0); BitConverter.GetBytes(1024).CopyTo(buf, 4);
                for (int y = 0; y < 1024; y++)
                    for (int x = 0; x < 1024; x++)
                    {
                        int tile = ppu.vram[(y >> 3) * 128 + (x >> 3)] & 0xff;
                        int pix = ppu.vram[tile * 64 + (y & 7) * 8 + (x & 7)] >> 8;
                        ushort c = ppu.cgram[pix];
                        int o = 8 + (y * 1024 + x) * 4;
                        buf[o] = (byte)((c & 31) * 255 / 31); buf[o + 1] = (byte)((c >> 5 & 31) * 255 / 31); buf[o + 2] = (byte)((c >> 10 & 31) * 255 / 31); buf[o + 3] = 255;
                    }
                System.IO.File.WriteAllBytes(ctx.PathOf("map7.rgba"), buf);
                bool okp = Game.World.Map.ScreenPoint(Game.Launch.Get("PMAP7X") is string px7 ? int.Parse(px7) : 0x500, Game.Launch.Get("PMAP7Y") is string py7 ? int.Parse(py7) : 0x800, out int sx, out int sy);
                ctx.Log($"map7: M7Y {Game.Memory.M7Y_copy:x} hofs {Game.Memory.BG1HOFS_copy2:x} flags {Game.Memory.overworld_map_flags} m7 {string.Join(",", ppu.m7matrix)} point {okp} ({sx},{sy}) spexit {Game.Memory.link_x_coord_spexit},{Game.Memory.link_y_coord_spexit}");
            });
        }
        // PBURN=TT (hex game sprite type): once Link walks outdoors, that enemy is put beside him and set burning (as
        // the fire rod does: state 7); the sprites killed are logged (Game.Events.Sprites.Died: burnt ones too)
        if (Game.Launch.Get("PBURN") is string burn)
        {
            int burnT = 0;
            Game.Events.Sprites.Died.Subscribe(e => ctx.Log($"killed type {(int)e.Sprite.GameType:x2} at {e.Sprite.X},{e.Sprite.Y}"));
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (burnT < 0 || !Game.World.IsPlaying || Game.World.IsIndoors || ++burnT < 60) return;
                burnT = -1;
                if (Game.Sprites[(SpriteId)(Convert.ToInt32(burn, 16))].Spawn(Game.Link.X + 32, Game.Link.Y) is Sprite s)
                {
                    Game.Memory.sprite_state[s.Slot] = 7;
                    Game.Memory.sprite_delay_main[s.Slot] = 0x1f;
                    ctx.Log($"burning {burn} in slot {s.Slot}");
                }
            });
        }
        // PNPCS=1: the game's people (Game.People) in rows around Link once he walks outdoors: all facing down, then the
        // four directions of those who have them; the last one wanders
        if (Game.Launch.Get("PNPCS") == "1")
        {
            bool put = false; int wait = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (put || !Game.World.IsPlaying || Game.World.IsIndoors || ++wait < 60) return;
                put = true;
                var kinds = Enum.GetValues<PersonId>();
                for (int i = 0; i < kinds.Length; i++) Game.Actors.Spawn(kinds[i], Game.Link.X - 100 + i * 22, Game.Link.Y + (int.TryParse(Game.Launch.Get("PNPCSDY"), out int ndy) ? ndy : -60));   // PNPCSDY: the first row's height from Link
                int c = 0;
                foreach (var k in kinds.Where(Game.Graphics.PersonHasDirections))
                    foreach (var d in new[] { Facing.Up, Facing.Down, Facing.Left, Facing.Right })
                        Game.Actors.Spawn(k, Game.Link.X - 100 + c++ * 20, Game.Link.Y - 26, d);
                Game.Actors.Spawn(PersonId.RunningMan, Game.Link.X + 40, Game.Link.Y + 20).Wander(40);
                ctx.Log($"npcs put: {Game.Actors.People.Count()}");
            });
        }
        // PGHOST=1: Link as a ghost for pictures: not drawn, never hurt, and the d-pad (PSCRIPT / TF_HOLD) moves him
        // through anything, 4 pixels a frame (the game does not see the d-pad then).
        if (Game.Launch.Get("PGHOST") == "1")
        {
            int ghostFrames = 0, ghostFrom = int.TryParse(Game.Launch.Get("PGHOSTFROM"), out int gf) ? gf : 200;
            double ghostSpeed = double.TryParse(Game.Launch.Get("PGHOSTSPEED"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double gs) ? gs : 4, ghostAcc = 0;
            bool ghostReady = false;   // subscribed at the first frame: after PSCRIPT's own handler, so it sees its d-pad
            Game.Events.Frame.Starting.Subscribe(_ => { if (ghostReady) return; ghostReady = true; Game.Events.Input.Read.Subscribe(e =>
            {
                if (!Game.World.IsPlaying || ++ghostFrames < ghostFrom) return;   // not before Link is out of his house
                var d = e.Held & (Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right);
                e.Held &= ~d;
                // PGHOSTSPEED: pixels a frame (default 4; 0.5 to 1.5 for the trailer's slow camera moves)
                ghostAcc += ghostSpeed;
                int step = (int)ghostAcc;
                ghostAcc -= step;
                if ((d & Buttons.Up) != 0) Game.Link.Y -= step;
                if ((d & Buttons.Down) != 0) Game.Link.Y += step;
                if ((d & Buttons.Left) != 0) Game.Link.X -= step;
                if ((d & Buttons.Right) != 0) Game.Link.X += step;
            }); });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying) return;
                Game.Link.IsHidden = true;
                Game.Link.Heal(160);
            });
        }
        // PFIRE="f1;f2": a fire rod shot from Link (as the rod's Y) on those frames counted from his first frame outdoors
        if (Game.Launch.Get("PFIRE") is string pf)
        {
            var at = pf.Split(';').Select(int.Parse).ToHashSet();
            int outdoors = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors) return;
                if (at.Contains(outdoors++)) { Triforge.ZeldaGame.Ancilla.AncillaAdd_FireRodShot(2, 1); ctx.Log($"fire rod shot at {outdoors - 1}"); }
            });
        }
        // PTILES=x0:y0:w:h: the tiles of the area Link is in (as the game sees them now) and the game's own map of it,
        // once, 120 frames after he arrives outdoors (with PROBE=area:...)
        if (Game.Launch.Get("PTILES") is string pt && pt.Split(':').Select(int.Parse).ToArray() is [var tx0, var ty0, var tsw, var tsh])
        {
            int seen = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors || ++seen != 300) return;
                var game = Game.World.Overworld.GameAreaMap(Game.World.Overworld.CurrentArea ?? 0);
                for (int y = ty0; y < ty0 + tsh; y++)
                    ctx.Log($"tiles {(int?)Game.World.Overworld.CurrentArea:x2} y{y}: " + string.Join(" ", Enumerable.Range(tx0, tsw).Select(x => Game.World.Overworld.GetTile(x, y).ToString("x3")))
                            + "  | game " + string.Join(" ", Enumerable.Range(tx0, tsw).Select(x => game[y, x].ToString("x3"))));
            });
        }
        // POWMAP=1 (the open world): the world's map as it is shown, once Link has been outdoors for 300 frames (owmap_00.bin
        // or owmap_40.bin: 256 x 256 map16 numbers of 16 bits; with PROBE=area:...)
        if (Game.Launch.Get("POWMAP") == "1")
        {
            int out300 = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (!Game.World.IsPlaying || Game.World.IsIndoors || ++out300 != 300) return;
                var all = new byte[256 * 256 * 2];
                int missing = 0;
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                        if (Triforge.ZeldaGame.OpenWorld.TryRead(x * 16, y * 16, out ushort t16))
                            BitConverter.GetBytes(t16).CopyTo(all, (y * 256 + x) * 2);
                        else missing++;
                System.IO.File.WriteAllBytes(ctx.PathOf($"owmap_{Game.Memory.overworld_area_index & 0x40:x2}.bin"), all);
                ctx.Log($"owmap: written, {missing} tiles missing");
            });
        }
        if (p.StartsWith("area:"))
        {
            var a = p.Split(':');
            int area = Convert.ToInt32(a[1], 16), ax = int.Parse(a[2]), ay = int.Parse(a[3]);
            var exit = Game.World.Exits.Add((AreaId)area, ax, ay);
            bool warped = false;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (warped || !Game.World.IsPlaying || Game.World.IsIndoors)
                    return;
                warped = true;
                Game.World.ModWorlds.Warp(null, exit);
                ctx.Log($"warp to area {area:x} tile {ax},{ay}");
            });
        }
        if (p == "exit")
            Game.World.Rooms[(RoomId)0x1234].Exit = Game.World.Exits.Add(AreaId.LinksHouse, 20, 26);
        if (p == "exits")
        {
            string[] names = { "kExitData_ScreenIndex", "kExitData_YCoord", "kExitData_ScrollY", "kExitData_CameraYScroll",
                "kExitData_XCoord", "kExitData_ScrollX", "kExitData_CameraXScroll", "kExitData_Map16LoadSrcOff",
                "kExitData_Unk1", "kExitData_Unk3", "kExitData_NormalDoor", "kExitData_FancyDoor", "kExitDataRooms" };
            var tb = names.Select(n => Game.Data.Assets.Get(n)).ToArray();
            for (int k = 0; k < 79; k++)
            {
                var sb = new System.Text.StringBuilder($"{k}:");
                for (int i = 0; i < names.Length; i++)
                    sb.Append(i == 0 || i == 8 || i == 9 ? $" {tb[i][k]:x2}" : $" {BitConverter.ToUInt16(tb[i], k * 2):x4}");
                ctx.Log(sb.ToString());
            }
        }
        // PSCRIPT="FROM-TO:MASK;..." held buttons by game frame (counted from the first frame of play); frames
        // counted here are the same in every run.
        var script = new List<(int a, int b, int m)>();
        foreach (var h in (Game.Launch.Get("PSCRIPT") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var r = h.Split(':'); var ft = r[0].Split('-');
            script.Add((int.Parse(ft[0]), int.Parse(ft[1]), int.Parse(r[1])));
        }
        int t = -1;
        Game.Events.Input.Read.Subscribe(e =>
        {
            if (t < 0 && (Game.World.Module == (GameModule)7 || Game.World.Module == (GameModule)9)) t = 0;   // (indoors or out)
            if (t < 0) return;
            t++;
            foreach (var s in script)
                if (t >= s.a && t <= s.b) e.Held |= (Buttons)s.m;
            if (t % (int.TryParse(Game.Launch.Get("PLOG"), out int pl) ? pl : 60) == 0)
                ctx.Log($"t{t} mod {(int)Game.World.Module:x}.{Game.Memory.submodule_index:x} room {RoomNumbers.Now:x} area {Game.World.Area:x} link {Game.Link.X:x} {Game.Link.Y:x} cam {Game.Camera.X:x} {Game.Camera.Y:x} bg1 {Game.Memory.BG1HOFS_copy2:x},{Game.Memory.BG1VOFS_copy2:x} bg2 {Game.Memory.BG2HOFS_copy2:x},{Game.Memory.BG2VOFS_copy2:x} ov {Game.Memory.overlay_index:x} hp {Game.Link.Health} cs {Game.Cutscenes.IsRunning} led {Game.Camera.IsLed} joy {Game.Memory.joypad1H_last:x} dir {Game.Memory.link_direction:x} st {Game.Memory.link_player_handler_state} door {Game.Memory.is_standing_in_doorway} imm {Game.Memory.flag_is_link_immobilized} bg3 {Triforge.ZeldaGame.ZeldaRtl.Env.ppu.bgLayer[2].hScroll},{Game.Graphics.HudVScroll} vshift {Triforge.ZeldaGame.ZeldaRtl.Env.ppu.viewShiftX},{Triforge.ZeldaGame.ZeldaRtl.Env.ppu.viewShiftY}");
        });
        Game.Events.World.RoomEntered.Subscribe(e => ctx.Log($"room {e.Room:x} link {Game.Link.X:x} {Game.Link.Y:x}"));
        // PROBE=room:XXXX : once outdoors, go straight into the entrance leading to room XXXX (one made like the
        // game's entrance 9, a full room by its bottom door, if no entrance leads there).
        if (p.StartsWith("room:"))
            _pendingRoom = Convert.ToInt32(p[5..], 16);   // checked on the first frame, once every mod made its rooms
        // PHEART=1: in the room, a boss's heart container dropped on Link (Link held still, as after a boss), then
        // Link put on the dungeon's prize when it has fallen; Link's state logged (the boss item's receipt)
        if (Game.Launch.Get("PHEART") == "1" && _pendingRoom >= 0)
        {
            int hr = _pendingRoom, ht = -1;   // (the room of PROBE=room:)
            Game.Events.World.RoomEntered.Subscribe(e => { if ((int)e.Room.Id == hr && ht < 0) ht = 0; });
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (ht < 0 || ht > 900) return;
                ht++;
                if (ht == 120)
                {
                    int j = Triforge.ZeldaGame.Sprite.Sprite_SpawnDynamically(0, 0xea, out Triforge.ZeldaGame.Sprite.SpriteSpawnInfo _);
                    Triforge.ZeldaGame.Sprite.Sprite_SetX(j, Game.Memory.link_x_coord);
                    Triforge.ZeldaGame.Sprite.Sprite_SetY(j, (ushort)(Game.Memory.link_y_coord + 8));
                    Game.Memory.sprite_A[j] = 1;
                    Game.Memory.flag_is_link_immobilized = 1;
                    ctx.Log($"heart: spawned {j}");
                }
                if (ht == (int.TryParse(Game.Launch.Get("PHEARTAT"), out int hat) ? hat : 130))   // (the heart put in the middle of the screen: Link on it)
                    for (int i = 0; i < 16; i++)
                        if (Game.Memory.sprite_state[i] != 0 && Game.Memory.sprite_type[i] == 0xea)
                        {
                            Game.Memory.link_x_coord = Triforge.ZeldaGame.Sprite.Sprite_GetX(i);
                            Game.Memory.link_y_coord = (ushort)(Triforge.ZeldaGame.Sprite.Sprite_GetY(i) - 8);
                        }
                if (ht > 120 && ht % 20 == 0)
                {
                    int prize = -1;
                    for (int i = 0; i < 10; i++)
                        if (Game.Memory.ancilla_type[i] == 0x29) prize = i;
                    ctx.Log($"heart t{ht}: imm {Game.Memory.flag_is_link_immobilized} state {Game.Memory.link_player_handler_state} pose {Game.Memory.link_pose_for_item} mod {Game.Memory.main_module_index}.{Game.Memory.submodule_index} prize {prize} link {Game.Link.X:x},{Game.Link.Y:x} sprites " + string.Join(" ", Enumerable.Range(0, 16).Where(i => Game.Memory.sprite_state[i] != 0).Select(i => $"{Game.Memory.sprite_type[i]:x2}/{Game.Memory.sprite_state[i]}p{Game.Memory.sprite_oam_flags[i] >> 1 & 7}@{Triforge.ZeldaGame.Sprite.Sprite_GetX(i):x},{Triforge.ZeldaGame.Sprite.Sprite_GetY(i):x},z{Game.Memory.sprite_z[i]},fl{Game.Memory.sprite_floor[i]}")) + $" floor {Game.Memory.link_is_on_lower_level}"
                        + (prize >= 0 ? $" at {Triforge.ZeldaGame.Ancilla.Ancilla_GetX(prize):x},{Triforge.ZeldaGame.Ancilla.Ancilla_GetY(prize):x} z {Game.Memory.ancilla_z[prize]}" : ""));
                    if (prize >= 0 && Game.Memory.ancilla_z[prize] == 0 && Game.Memory.flag_is_link_immobilized == 0 && ht % 100 == 0)
                    {
                        Game.Link.X = Triforge.ZeldaGame.Ancilla.Ancilla_GetX(prize);
                        Game.Link.Y = Triforge.ZeldaGame.Ancilla.Ancilla_GetY(prize) + 4;
                    }
                }
            });
        }
        bool entered = false;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            // PQUAD=tl|tr|bl|br: the room entered by an entrance made like one of the game's that comes into that quarter
            // of a room of the same layout (the game puts Link and the view there itself)
            if (_pendingRoom >= 0 && Game.Launch.Get("PQUAD") is { Length: 2 } quad)
            {
                bool right = quad[1] == 'r', bottom = quad[0] == 'b';
                int layout = (int)Game.World.Rooms[(RoomId)_pendingRoom].Definition.Layout, source = -1;
                var px = Game.Data.Assets.Get("kEntranceData_playerX");
                var py = Game.Data.Assets.Get("kEntranceData_playerY");
                for (int i = 0; i < 0x84 && source < 0; i++)
                {
                    int r = (int)(Game.World.Entrances.RoomOf((EntranceId)i)), ex = BitConverter.ToUInt16(px, i * 2) & 0x1ff, ey = BitConverter.ToUInt16(py, i * 2) & 0x1ff;
                    if (r < 0x128 && Game.World.Rooms[(RoomId)r].Definition.Layout == (RoomLayout)layout && ex >= 256 == right && ey >= 256 == bottom)
                        source = i;
                }
                for (int i = 0; i < 0x84 && source < 0; i++)   // (none of that layout: any room's)
                {
                    int ex = BitConverter.ToUInt16(px, i * 2) & 0x1ff, ey = BitConverter.ToUInt16(py, i * 2) & 0x1ff;
                    if ((int)Game.World.Entrances.RoomOf((EntranceId)i) < 0x128 && ex >= 256 == right && ey >= 256 == bottom)
                        source = i;
                }
                ctx.Log($"quad {quad}: entrance like {source}");
                if (source >= 0)
                {
                    int made = (int)(Game.World.Entrances.AddLike((EntranceId)source, (RoomId)_pendingRoom));
                    // the room's own dungeon's graphics and palace (its main tile set: the walls as the game shows them)
                    if (ProbeRooms.OwnEntrance(_pendingRoom) is int own)
                        foreach (var asset in new[] { "kEntranceData_blockset", "kEntranceData_palace" })
                        {
                            var a = Game.Data.Assets.Get(asset);
                            a[made] = a[own];
                            Game.Data.Assets.Replace(asset, a);
                        }
                    // in, Link is put 3 tiles into the room, off the door (a boss room's shutter closes on it)
                    int quadRoom = _pendingRoom;
                    bool moved = false;
                    Game.Events.World.RoomEntered.Subscribe(e =>
                    {
                        if (moved || (int)e.Room.Id != quadRoom) return;
                        moved = true;
                        int ly = Game.Link.Y & 0xff;
                        Game.Link.Y += ly >= 0x80 ? -0x38 : 0x38;
                        Game.Memory.is_standing_in_doorway = 0;   // off the door: free to walk
                        int fx = Game.Memory.quadrant_fullsize_x, fy = Game.Memory.quadrant_fullsize_y;
                        // the view's bounds as the room's layout has them (the copied entrance's are another room's)
                        Triforge.ZeldaGame.Dungeon.Dungeon_AdjustForRoomLayout();
                        ctx.Log($"quad: full size {fx},{fy} -> {Game.Memory.quadrant_fullsize_x},{Game.Memory.quadrant_fullsize_y}");
                        // PPALACE=hex: the dungeon Link is in (cur_palace_index_x2; the copied entrance may have none)
                        if (Game.Launch.Get("PPALACE") is { Length: > 0 } pal)
                            Game.Memory.cur_palace_index_x2 = Convert.ToUInt16(pal, 16);
                    });
                }
                _pendingRoom = -1;
            }
            if (_pendingRoom >= 0)
            {
                bool any = false;
                for (int i = 0; i < Game.World.Entrances.Count; i++) any |= (int)Game.World.Entrances.RoomOf((EntranceId)i) == _pendingRoom;
                if (!any) Game.World.Entrances.AddLike(EntranceId.DesertPalaceMain, (RoomId)_pendingRoom);
                _pendingRoom = -1;
            }
            if (entered || !p.StartsWith("room:") || !Game.World.IsPlaying || Game.World.IsIndoors)
                return;
            int room = Convert.ToInt32(p[5..], 16);
            if (int.TryParse(Game.Launch.Get("PENTRANCE"), out int chosen))
            {
                entered = true;   // PENTRANCE=N: that entrance (a door rather than a hole to drop in)
                ctx.Log($"entering entrance {chosen}");
                Game.World.EnterEntrance((EntranceId)chosen);
                return;
            }
            if (Game.Launch.Get("PTILE") is { Length: > 0 } onTile)
            {
                entered = true;   // PTILE=X:Y: onto that tile of the room (16 pixels), the view on Link as a door sets it
                var xy = onTile.Split(':');
                ctx.Log($"entering room {room:x} on tile {onTile}");
                Game.World.EnterEntrance(Game.World.Entrances.Add((RoomId)room, int.Parse(xy[0]), int.Parse(xy[1])));
                return;
            }
            for (int i = Game.World.Entrances.Count - 1; i >= 0; i--)
                if ((int)Game.World.Entrances.RoomOf((EntranceId)i) == room)
                {
                    entered = true;
                    ctx.Log($"entering entrance {i}");
                    Game.World.EnterEntrance((EntranceId)i);
                    return;
                }
        });
        Game.Events.World.AreaEntered.Subscribe(e =>
        {
            ctx.Log($"area {e.Area:x} link {Game.Link.X:x} {Game.Link.Y:x}");
        });
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (false)
                ctx.Log($"f{_frame} mod {(int)Game.World.Module:x} indoors {Game.World.IsIndoors} room {RoomNumbers.Now:x} link {Game.Link.X:x} {Game.Link.Y:x}");
        });
    }
}

/// <summary>PROBE=keepsound: an HD screen keeping the sound, logging what the music pack mixes while it is open.</summary>
internal static class PaletteFinder
{
    // The game's palette assets searched for 7 colors in a row (a sprite palette row): "asset@first" or the raw colors.
    private static readonly string[] kAssets = { "kPalette_MainSpr", "kPalette_SpriteAux1", "kPalette_SpriteAux3", "kPalette_MiscSprite_Indoors", "kPalette_ArmorAndGloves", "kPalette_Sword", "kPalette_Shield", "kPalette_DungBgMain", "kPalette_OverworldBgMain", "kPalette_OverworldBgAux12", "kPalette_OverworldBgAux3" };
    public static string Find(int[] colors)
    {
        foreach (var a in kAssets)
        {
            byte[] b;
            try { b = Game.Data.Assets.Get(a); } catch { continue; }
            for (int f = 0; f + 7 <= b.Length / 2; f++)
            {
                bool ok = true;
                for (int i = 0; i < 7 && ok; i++)
                    ok = (b[(f + i) * 2] | b[(f + i) * 2 + 1] << 8) == (colors[i] & 0x7fff);
                if (ok) return a + "@" + f;
            }
        }
        return "raw " + string.Join(",", colors.Select(c => c.ToString("x4")));
    }
}

internal sealed class EndingScreen : ModHdScreen
{
    private readonly ModContext _ctx;
    private int _updates;
    public EndingScreen(ModContext ctx) => _ctx = ctx;
    public override void Update(Triforge.Presentation.Ui.UiInput input)
    {
        if (++_updates == 120) { _ctx.Log("story: ending screen closes"); Close(); }
    }
    public override void Draw(Triforge.Presentation.Ui.UiPainter p)
    {
        p.Background();
        p.Text("THE END OF THE PROBE'S ADVENTURE", 40 * p.S, 40 * p.S, Triforge.Presentation.Ui.UiTheme.Gold, Triforge.Presentation.Ui.UiTextSize.Title);
    }
}

internal sealed class SoundScreen : ModHdScreen
{
    private readonly ModContext _ctx;
    private int _updates;
    public SoundScreen(ModContext ctx) => _ctx = ctx;
    public override bool KeepsSound => true;
    public override void Update(Triforge.Presentation.Ui.UiInput input)
    {
        if (++_updates % 200 == 0)
            _ctx.Log($"screen open, update {_updates}: pack peak {Triforge.ZeldaGame.Audio.PackPeak:0}");
        if (_updates >= 1000)
            Close();
    }
    public override void Draw(Triforge.Presentation.Ui.UiPainter p) { }
}

internal static class ProbeRooms
{
    // The game's entrance into a room's own dungeon (or cave): the entrance into it, else one into the palace whose map
    // has it (its main tile set and palace: the room in its own graphics); null: none found.
    internal static int? OwnEntrance(int r)
    {
        var rooms = Game.Data.Assets.Get("kEntranceData_rooms");
        var palaces = Game.Data.Assets.Get("kEntranceData_palace");
        for (int i = 0; i < 133; i++)
            if (BitConverter.ToUInt16(rooms, i * 2) == r) return i;
        for (int p = 0; p < 14; p++)
        {
            var m = Triforge.ZeldaGame.Assets.kDungMap_FloorLayout(p);
            for (int i = 0; i < m.size; i++)
                if (m.ptr[m.offset + i] == r && r != 0x0f)
                    for (int e = 0; e < 133; e++)
                        if (palaces[e] == p * 2) return e;
        }
        return null;
    }
}

/// <summary>PROBE=api: a mod's sprite type, to test the API on mods' sprites.</summary>
internal sealed class ApiBlob : ModSpriteType
{
    public override string Id => "ApiBlob";
    public override int Health => 5;
    public override void Update(Sprite sprite) => sprite.CheckContactWithLink();
}

/// <summary>PROBE=behave: a behavior that tells its Start / Stop / Damaged / Died and runs another.</summary>
internal sealed class LoggedBehavior : A.Behavior
{
    private readonly ModContext _ctx;
    private readonly string _name;
    private readonly A.IBehavior _inner;

    public LoggedBehavior(ModContext ctx, string name, A.IBehavior inner) => (_ctx, _name, _inner) = (ctx, name, inner);

    public override void Start(A.Actor a) { _ctx.Log($"behave: {_name} Start on {a}"); _inner.Start(a); }
    public override void Update(A.Actor a) => _inner.Update(a);
    public override void Stop(A.Actor a) { _ctx.Log($"behave: {_name} Stop on {a}"); _inner.Stop(a); }
    public override void Damaged(A.Actor a, int amount) { _ctx.Log($"behave: {_name} Damaged {amount} on {a}"); _inner.Damaged(a, amount); }
    public override void Died(A.Actor a) { _ctx.Log($"behave: {_name} Died on {a}"); _inner.Died(a); }
}

/// <summary>PROBE=behave: a state as an object: hurt, it backs off from Link for 40 frames.</summary>
internal sealed class HurtState : A.State
{
    private readonly ModContext _ctx;
    public HurtState(ModContext ctx) => _ctx = ctx;

    public override void Enter(A.StateContext c) => _ctx.Log($"behave: {c.Actor} hurt state in (from {c.Previous})");

    public override void Update(A.StateContext c)
    {
        c.Actor.RunOriginal(move: false);
        c.Actor.SetVelocityAwayFrom(A.Game.Link, 24);
        c.Actor.Step();
        if (c.Time >= 40)
            c.Go("watch");
    }

    public override void Exit(A.StateContext c) => _ctx.Log($"behave: {c.Actor} hurt state out after {c.Time} frames, dist {c.Actor.DistanceTo(A.Game.Link)}");
}

/// <summary>PROBE=behave: Link's arrows turn toward the nearest enemy (an ancilla type's behavior).</summary>
internal sealed class HomingArrow : A.Behavior<A.Ancilla>
{
    private readonly ModContext _ctx;
    public HomingArrow(ModContext ctx) => _ctx = ctx;

    private sealed class Flight { public int Frames; }

    public override void Start(A.Ancilla a) => _ctx.Log($"behave: homing Start on {a} at {a.X},{a.Y} vel {a.VelocityX},{a.VelocityY}");

    public override void Update(A.Ancilla a)
    {
        var f = Data<Flight>(a);
        var target = A.Game.Actors.Enemies.Alive.NearestTo(a);
        if (target != null && f.Frames++ > 4)
        {
            a.SetVelocityToward(target, 48);
            a.FaceMovement();
        }
        a.RunOriginal();   // the game's flight with the new speed: its walls, its hits
        if (f.Frames % 6 == 0)
            _ctx.Log($"behave: arrow {a} at {a.X},{a.Y} vel {a.VelocityX},{a.VelocityY} toward {target} at {target?.X},{target?.Y}");
    }

    public override void Stop(A.Ancilla a) => _ctx.Log($"behave: homing Stop on {a} after {Data<Flight>(a).Frames} frames");
}

/// <summary>PROBE=gfx: a look that throws (logged, taken away: the game's picture again).</summary>
internal sealed class ThrowingLook : A.ILook
{
    public void Draw(A.Actor actor, int priority) => throw new InvalidOperationException("probe: a broken look");
}

/// <summary>PROBE=gfx: pictures written as a PNG (side by side, a few a row), to look at what the API reads.</summary>
internal static class GfxPng
{
    public static void Write(string path, List<ModImage> images, int perRow, bool transparent = false)
    {
        if (images.Count == 0) return;
        int pad = transparent ? 0 : 2, cw = images.Max(i => i.Width) + pad, ch = images.Max(i => i.Height) + pad;
        int rows = (images.Count + perRow - 1) / perRow, w = cw * perRow, h = ch * rows;
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = transparent ? 0u : 0xff402020;
        for (int n = 0; n < images.Count; n++)
        {
            var src = images[n].GetPixels();
            int ox = n % perRow * cw, oy = n / perRow * ch;
            for (int y = 0; y < images[n].Height; y++)
                for (int x = 0; x < images[n].Width; x++)
                    if ((src[y * images[n].Width + x] >> 24) != 0)
                        px[(oy + y) * w + ox + x] = src[y * images[n].Width + x];
        }
        using var ms = new System.IO.MemoryStream();
        void Chunk(string type, byte[] data)
        {
            var len = BitConverter.GetBytes(data.Length); Array.Reverse(len); ms.Write(len);
            var t = System.Text.Encoding.ASCII.GetBytes(type); ms.Write(t); ms.Write(data);
            uint crc = Crc(t.Concat(data).ToArray()); var c = BitConverter.GetBytes(crc); Array.Reverse(c); ms.Write(c);
        }
        ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        BitConverter.GetBytes(w).Reverse().ToArray().CopyTo(ihdr, 0);
        BitConverter.GetBytes(h).Reverse().ToArray().CopyTo(ihdr, 4);
        ihdr[8] = 8; ihdr[9] = 6;
        Chunk("IHDR", ihdr);
        using var raw = new System.IO.MemoryStream();
        for (int y = 0; y < h; y++)
        {
            raw.WriteByte(0);
            for (int x = 0; x < w; x++)
            {
                uint c = px[y * w + x];
                raw.WriteByte((byte)c); raw.WriteByte((byte)(c >> 8)); raw.WriteByte((byte)(c >> 16)); raw.WriteByte((byte)(c >> 24));
            }
        }
        using var z = new System.IO.MemoryStream();
        using (var zs = new System.IO.Compression.ZLibStream(z, System.IO.Compression.CompressionLevel.Fastest, true))
            zs.Write(raw.ToArray());
        Chunk("IDAT", z.ToArray());
        Chunk("IEND", Array.Empty<byte>());
        System.IO.File.WriteAllBytes(path, ms.ToArray());
    }

    private static uint Crc(byte[] data)
    {
        uint c = 0xffffffff;
        foreach (byte b in data)
        {
            c ^= b;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1;
        }
        return c ^ 0xffffffff;
    }
}

/// <summary>PROBE=net: a message of the probe's.</summary>
public sealed class NetChat { public string Text { get; set; } }

/// <summary>PROBE=net: a message only one side knows.</summary>
public sealed class NetSecret { public int Code { get; set; } }

/// <summary>PROBE=udp: a numbered message, sent whole and in order.</summary>
public sealed class NetSeq { public int N { get; set; } }

/// <summary>PROBE=udp: a numbered message that may be lost.</summary>
public sealed class NetSeqU { public int N { get; set; } }
