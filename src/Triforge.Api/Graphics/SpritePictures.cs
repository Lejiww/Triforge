using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The pictures of one of the game's sprites (<see cref="SpriteType.Pictures"/>), made from the player's own game data
/// by the game's own code: its graphics and colors as the game loads them in an area where it lives, its frame as the
/// game draws it. Nothing of the game is in the mod, no sheet, tile or palette number: the same mod shows the same
/// bird whatever version of the game the player has.
/// <code>
/// var bird = Game.Sprites[SpriteId.LostWoodsBird].Pictures;
/// var flap = bird.Frame(1);                 // its frame 1 (the game's sprite_graphics)
/// flap.Draw(Game.Link.X, Game.Link.Y - 32, flipX: true);   // in the world, where the game would put such a sprite there
/// </code>
/// Made the first time a frame is asked, between two game frames (a Frame event, a mod's update): not from Load.
/// </summary>
public sealed partial class SpritePictures
{
    private static readonly Dictionary<(SpriteId, int), SpritePictures> s_all = new();

    /// <summary>The pictures of <paramref name="id"/> as it looks where it lives (or in <paramref name="area"/>).</summary>
    internal static SpritePictures Of(SpriteId id, AreaId? area = null)
    {
        int key = area is { } a ? (int)a : -1;
        if (!s_all.TryGetValue((id, key), out var p))
            s_all[(id, key)] = p = new SpritePictures(id, area);
        return p;
    }

    // The outdoor Boulder is spawned by Death Mountain's trap and has no placement to look up.
    internal static SpritePictures OutdoorBoulder => Of(SpriteId.Boulder, AreaId.DeathMountainWest);

    private readonly Dictionary<(int, int, int), SpriteFrame> _frames = new();
    private readonly AreaId? _asked;
    private readonly int _askedRoom = -1;
    private bool _placed;
    private int _area = -1, _phase, _room = -1;

    private SpritePictures(SpriteId id, AreaId? area, int room = -1)
    {
        Id = id;
        _asked = area;
        _askedRoom = room;
    }

    /// <summary>The sprite.</summary>
    public SpriteId Id { get; }

    /// <summary>The same sprite as it looks in <paramref name="area"/> (that area's graphics and colors: the game loads
    /// other ones in the Dark World...). The sprite's own area when it lives in several.</summary>
    public SpritePictures In(AreaId area) => Of(Id, area);

    /// <summary>The way the game moves this sprite, picture after picture, to show on an actor of yours; null when the game has none to show.</summary>
    public IActorAnimation Play(bool loop = false) => Modding.NativeAnimationPlayback.Create(Id, motion: true, 0, 0, loop);

    /// <summary>Its walk the way <paramref name="facing"/>, to show on an actor of yours; the way the game moves it where it has no walk, null when there is nothing to show.</summary>
    public IActorAnimation Walk(Facing facing, bool loop = false) => Modding.NativeAnimationPlayback.Create(Id, motion: true, (int)facing + 1, 0, loop);

    /// <summary>
    /// The picture of its walk at that frame (each stays 8 frames), to draw yourself. An enemy that hides or has no walk of its own gives the
    /// picture it is known by; null when it has none.
    /// </summary>
    public SpriteFrame WalkAt(Facing facing, int ticks)
    {
        var frames = Walking(facing);
        return frames.Count > 0 ? frames[Math.Max(0, ticks) / 8 % frames.Count] : SpritePlacementArt.Reference(Id, Game.World.IsIndoors)?.Frame;
    }

    /// <summary>The picture the game shows at that frame of the way it moves this sprite (<see cref="Play"/>), to draw yourself; null: none at that frame.</summary>
    public SpriteFrame MotionAt(int ticks)
    {
        var shown = Shown();
        int at = Timeline.Count > 0 ? Timeline[Math.Max(0, ticks) % Timeline.Count] : -1;
        return at >= 0 && at < shown.Count ? shown[at].Frame : null;
    }

    /// <summary>It moves in the game, so that <see cref="MotionAt"/> has pictures to give.</summary>
    public bool HasMotion => Shown().Count > 0 && Timeline.Count > 0;

    /// <summary>The picture the game showed as it moved this sprite, with these sprite_graphics and direction; null: it did not show that one.</summary>
    public SpriteFrame Seen(int graphics, int direction) => Shown().FirstOrDefault(p => p.Graphics == graphics && p.Direction == direction).Frame;

    /// <summary>One of its pictures (the game's sprite_graphics and direction) held for that many frames, to show on an actor of yours; null when there is none.</summary>
    public IActorAnimation Hold(int graphics, int direction = 0, int frames = 30, bool loop = false) =>
        Modding.NativeAnimationPlayback.Create(Id, motion: false, graphics << 8 | direction & 255, frames, loop);

    /// <summary>The same sprite as it looks in a room (internal, the editor's database: a sprite the game spawns from
    /// another, drawn with the graphics of a room where that one lives).</summary>
    internal SpritePictures InRoom(int room)
    {
        if (!s_all.TryGetValue((Id, 0x10000 + room), out var p))
            s_all[(Id, 0x10000 + room)] = p = new SpritePictures(Id, null, room);
        return p;
    }

    /// <summary>The overworld area whose graphics and colors the pictures have: one where the game puts this sprite (the
    /// one asked with <see cref="In"/>); null when it lives only indoors (<see cref="Room"/>) or nowhere the game places
    /// it (spawned by another sprite: no pictures).</summary>
    public AreaId? Area
    {
        get
        {
            Place();
            return _area < 0 ? null : (AreaId)_area;
        }
    }

    /// <summary>The room whose graphics and colors the pictures have, for a sprite the game puts in no overworld area (a
    /// Keese: a cave's); null otherwise.</summary>
    public RoomId? Room
    {
        get
        {
            Place();
            return _room < 0 ? null : (RoomId)_room;
        }
    }

    /// <summary>The game has pictures of it (it lives in an area or a room).</summary>
    public bool Exists
    {
        get
        {
            Place();
            return _area >= 0 || _room >= 0;
        }
    }

    /// <summary>
    /// Frame <paramref name="graphics"/> of the sprite (the game's <c>sprite_graphics</c>: which picture of its animation),
    /// unmirrored, as the game's graphics hold it (its birds, squirrels, rabbits, cuccos face left: the game mirrors them
    /// to face right, a mod draws them with flipX going right),
    /// facing <paramref name="direction"/> (the game's <c>sprite_D</c>, for the sprites that draw by it), standing still on
    /// the ground, without its shadow (<see cref="GraphicsRegistry.DrawShadow"/>). <paramref name="behavior"/>: the part of
    /// its behavior it is in (the game's <c>sprite_ai_state</c>), for a sprite that draws only in some (a bee flies in 1;
    /// -1: as the game sets it up). A graphics or direction of -1 keeps that value from native setup.
    /// Null when the game draws nothing for it, or has no such frame or direction (the log says why): so for a soldier's lookout, which is
    /// never seen (<see cref="Sprite.IsLookout"/>).
    /// </summary>
    public SpriteFrame Frame(int graphics, int direction = 0, int behavior = -1)
    {
        Place();
        if (_frames.TryGetValue((graphics, direction, behavior), out var f))
            return f;
        f = Exists ? Make(graphics, direction, behavior) : null;
        _frames[(graphics, direction, behavior)] = f;
        return f;
    }

    /// <summary>Frames <paramref name="from"/> to <paramref name="to"/> (the game's sprite_graphics), each as <see cref="Frame"/>.</summary>
    public SpriteFrame[] Frames(int from, int to, int direction = 0, int behavior = -1)
    {
        var all = new SpriteFrame[Math.Max(0, to - from + 1)];
        for (int i = 0; i < all.Length; i++)
            all[i] = Frame(from + i, direction, behavior);
        return all;
    }

    // ---- where the game puts it: the first overworld area whose sprite list has it (the main part of the story first;
    // the special areas too: the Master Sword's grove, Zora's waterfall...). In a game data changed by the editor, where
    // the ORIGINAL game puts it (UseOriginal): a sprite put anywhere is seen where it lives, with its own sheets and
    // colours (a boss put in Kakariko is not captured in Kakariko); one only the change puts somewhere, there.

    private static byte[] s_origOw, s_origOwOffs, s_origRooms, s_origRoomOffs;
    private static int s_origVersion;
    internal static int SourceRevision => s_origVersion;
    private int _placedVersion;

    /// <summary>
    /// The original game data (its zelda3_assets.dat) an edited one was made from: each sprite's pictures are taken where
    /// that one places it (internal: the game, SpriteFit; the editor). Null: the game data loaded itself.
    /// </summary>
    internal static void UseOriginal(string originalData)
    {
        (s_origOw, s_origOwOffs, s_origRooms, s_origRoomOffs) = (null, null, null, null);
        s_headers = s_headerOffsets = null;
        try
        {
            if (originalData != null && System.IO.File.Exists(originalData))
            {
                var a = Triforge.Modding.SpriteFit.ReadAssets(originalData);
                (s_origOw, s_origOwOffs, s_origRooms, s_origRoomOffs) = (a["kOverworldSprites"], a["kOverworldSpriteOffs"], a["kDungeonSprites"], a["kDungeonSpriteOffs"]);
                s_headers = a["kDungeonRoomHeaders"];
                s_headerOffsets = a["kDungeonRoomHeadersOffs"];
            }
        }
        catch (Exception e) { Triforge.Modding.ModLog.Write("pictures", $"the original game's sprites not read ({e.Message})"); }
        s_origVersion++;
    }

    private void Place()
    {
        if (_placed && _placedVersion == s_origVersion)
            return;
        if (_placed)
        {
            // the original changed since: placed again, its pictures taken again
            (_area, _phase, _room) = (-1, 0, -1);
            _frames.Clear();
            _shown = null; _timeline = null; _walkingSamples.Clear(); _walkingCache.Clear();
        }
        _placed = true;
        _placedVersion = s_origVersion;
        _sourceStyle = null;
        if (_placement) { SelectDungeonSource(); return; }
        if (_asked == null && _askedRoom < 0 && s_livesIn.TryGetValue(Id, out int home))
        {
            _room = home;
            return;
        }
        if (_asked == null && _askedRoom < 0 && s_origOw != null && PlaceIn(true))
            return;
        if (_askedRoom >= 0)
        {
            _room = _askedRoom;
            return;
        }
        if (_asked == null && Id == SpriteId.Smithy && PlaceIn(false)) return;
        foreach (int phase in new[] { 1, 0, 2 })
            for (int a = 0; a < 0x90; a++)
            {
                if (_asked is { } want && (int)want != a)
                    continue;
                if (_asked != null || AreaHas(a, phase))
                {
                    (_area, _phase) = (a, phase);
                    return;
                }
            }
        if (_asked is { } only)
        {
            if ((int)only < 0x90)
                (_area, _phase) = ((int)only, 1);
            return;
        }
        PlaceIn(false);
    }

    // the first area (then room) that has it, in the original game data (true) or the one loaded
    private bool PlaceIn(bool original) => PlaceIn(original, (byte)Id) || s_kin.TryGetValue((byte)Id, out byte kin) && PlaceIn(original, kin);

    // those whose first place in the game's lists shows something else: Zelda in her cell (in the sanctuary she is taken away until she was
    // brought there), the smithy at home (outdoors there is only his partner as a frog, with other sheets)
    private static readonly Dictionary<SpriteId, int> s_livesIn = new() { [SpriteId.Zelda] = 0x80, [SpriteId.Smithy] = (int)RoomId.Smithy };

    // the sprites the game never puts anywhere: their pictures where another lives. Ganon invincible, the form Ganon takes
    // between his phases; the soldier with a cannon, drawn with the same sheets as the one with a ball and chain
    private static readonly Dictionary<byte, byte> s_kin = new() { [0xD7] = 0xD6, [0x6B] = 0x6A };

    private bool PlaceIn(bool original, byte want)
    {
        if (original)
        {
            // Smithy also occurs as the frog outdoors. Prefer the actual forge for the default portrait.
            if (want != (byte)SpriteId.Smithy)
            foreach (int phase in new[] { 1, 0, 2 })
                for (int a = 0; a < 0x90; a++)
                    for (int at = s_origOwOffs[(a + phase * 144) * 2] | s_origOwOffs[(a + phase * 144) * 2 + 1] << 8; at + 2 < s_origOw.Length && s_origOw[at] != 0xff; at += 3)
                        if (s_origOw[at + 2] == want) { (_area, _phase) = (a, phase); return true; }
            for (int r = 0; r * 2 + 1 < s_origRoomOffs.Length && r < 0x128; r++)
                for (int at = (s_origRoomOffs[r * 2] | s_origRoomOffs[r * 2 + 1] << 8) + 1; at + 2 < s_origRooms.Length && s_origRooms[at] != 0xff; at += 3)
                    if (s_origRooms[at + 2] == want && (s_origRooms[at + 1] & 0xe0) != 0xe0) { _room = r; return true; }
            return false;
        }
        // indoors only: the first room that has it
        var rooms = WorldRegistry.Instance.Rooms;
        for (int r = 0; r < 0x128; r++)
            foreach (var sp in rooms[r].Sprites)
                if (sp.Type == want && (sp.B1 & 0xe0) != 0xe0)   // (not an overlord)
                {
                    _room = r;
                    return true;
                }
        return false;
    }

    private bool AreaHas(int area, int phase)
    {
        byte[] data = Assets.GetAssetPtr(Assets.kOverworldSprites_idx);
        int src = Assets.GetAssetOffset(Assets.kOverworldSprites_idx) + Assets.GetAssetU16(Assets.kOverworldSpriteOffs_idx, area + phase * 144);
        for (; src + 2 < data.Length && data[src] != 0xff; src += 3)
            if (data[src + 2] == (byte)Id)
                return true;
        return false;
    }

    /// <summary>
    /// The pictures the game shows of it (internal, the editor's database): the sprite set up as the game does, with
    /// Link a little below it, run by the game for <paramref name="frames"/> frames in a copy of the game's state put back
    /// after; each picture it showed (once), with its sprite_graphics and sprite_D then, in the order seen. Empty when the
    /// game takes it away at once.
    /// </summary>
    private List<(int Graphics, int Direction, SpriteFrame Frame, int Dx, int Dy)> _shown;
    private List<int> _timeline;
    private readonly Dictionary<Facing,List<SpriteFrame>> _walkingSamples = new();
    private readonly Dictionary<Facing,List<SpriteFrame>> _walkingCache = new();

    /// <summary>
    /// Its animation as the game plays it (internal, the editor's previews): for each of the first frames <see cref="Shown"/>
    /// ran (Link below it), the picture it showed then (an index into Shown's list; -1 none).
    /// </summary>
    internal IReadOnlyList<int> Timeline { get { Shown(); return _timeline ?? new List<int>(); } }

    /// <summary>
    /// Its pictures facing a way as it walks (the events' people): the pictures the game showed while it moved
    /// that way (Shown), else those of its sprite_D most seen moving that way, else its first.
    /// </summary>
    public List<SpriteFrame> Walking(Facing facing)
    {
        var all = Shown();
        if (_walkingCache.TryGetValue(facing, out var cached)) return cached.ToList();
        List<SpriteFrame> frames = null;
        if (_walkingSamples.TryGetValue(facing, out var exact) && exact.Count > 1)
            frames = exact;
        // A horizontal sprite may only ever travel one way in the native capture.
        // Preserve its genuine animation by mirroring the opposite walking sequence.
        Facing opposite = facing == Facing.Left ? Facing.Right : Facing.Left;
        if (frames == null && facing is Facing.Left or Facing.Right &&
            _walkingSamples.TryGetValue(opposite,out var other) && other.Count > 1)
            frames = other.Select(f => f.MirrorWalk()).ToList();
        // Some NPCs use a direction pose even though they do not move during capture.
        int nativeDirection = facing switch { Facing.Right => 0, Facing.Left => 1, Facing.Down => 2, _ => 3 };
        var directionFrames = all.Where(p=>p.Direction==nativeDirection).Select(p=>p.Frame).ToList();
        if (frames == null && directionFrames.Count > 1) frames = directionFrames;
        if (frames == null && exact?.Count > 0) frames = exact;
        if (frames == null && directionFrames.Count > 0) frames = directionFrames;
        // A one-direction/one-pose creature cannot be given a fabricated front or back.
        // Keep any available real locomotion animation rather than a frozen first frame.
        frames ??= _walkingSamples.Values.OrderByDescending(f=>f.Count).FirstOrDefault();
        if (frames == null || frames.Count == 0)
        {
            var first = all.Count > 0 ? all[0].Frame : Frame(0);
            frames = first == null ? new() : new() { first };
        }
        _walkingCache[facing] = frames;
        return frames.ToList();
    }

    internal List<(int Graphics, int Direction, SpriteFrame Frame, int Dx, int Dy)> Shown(int frames = 2400)
    {
        if (_shown != null) return _shown;
        var seen = new List<(int Graphics, int Direction, SpriteFrame Frame, int Dx, int Dy)>();
        var timeline = new List<int>();
        _timeline = timeline;
        Place();
        if (!Exists)
            return seen;
        // the Somaria pipes and platform look for their track in the room's tiles until they find it (the game's
        // SomariaPlatform_LocatePath has no end without one): their first picture only, never played here
        if ((int)Id is >= 0xAE and <= 0xB1 or 0xED)
        {
            if (Frame(0) is { } still) { seen.Add((0, 0, still, 0, 0)); timeline.Add(0); }
            return _shown = seen;
        }
        var ram = (byte[])g_ram.Clone();
        var vram = (ushort[])ZeldaRtl.Env.vram.Clone();
        try
        {
            if (_room >= 0) SetUpRoom(_room); else SetUpArea(_area, _phase);
            const int k = 0;
            ushort x = 0x400, y = 0x400;
            BG2HOFS_copy2 = (ushort)(x - 128);
            BG2VOFS_copy2 = (ushort)(y - 112);
            for (int j = 1; j < 16; j++) sprite_state[j] = 0;
            sprite_type[k] = (byte)Id;
            sprite_x_lo[k] = (byte)x; sprite_x_hi[k] = (byte)(x >> 8);
            sprite_y_lo[k] = (byte)y; sprite_y_hi[k] = (byte)(y >> 8);
            sprite_floor[k] = 0; sprite_subtype[k] = 0; sprite_state[k] = 8;
            Fighting();
            PrepareStoryPicture();
            if (Id == SpriteId.PurpleChest) Waiting();
            ZeldaGame.Sprite.SpriteModule_Initialize(k);
            if (sprite_state[k] != 9) return seen;
            InCrystal(k);
            PrepareTrapPicture(k);
            sprite_flags3[k] &= unchecked((byte)~0x10);   // no shadow
            link_x_coord = x; link_y_coord = (ushort)(y + 40);
            submodule_index = 0;
            int ran = 0;
            for (int f = 0; f < frames && sprite_state[k] == 9 && sprite_type[k] == (byte)Id; f++, ran++)
            {
                frame_counter++;
                for (int a = 0; a < 0x200; a += 4) g_ram[0x800 + a + 1] = 0xf0;
                oam_cur_ptr = 0x800;
                oam_ext_cur_ptr = 0xa20;
                int bx = sprite_x_lo[k] | sprite_x_hi[k] << 8, by = sprite_y_lo[k] | sprite_y_hi[k] << 8;
                ZeldaGame.Sprite.Sprite_ExecuteSingle(k);   // as the game's sprite loop: its timers, then its behavior
                FollowerTiles();
                int mx = (sprite_x_lo[k] | sprite_x_hi[k] << 8) - bx, my = (sprite_y_lo[k] | sprite_y_hi[k] << 8) - by;
                // each picture it shows, once (as drawn this frame); the first side's frames: which one, in time
                int vx = mx != 0 || my != 0 ? mx : (sbyte)sprite_x_vel[k];
                int vy = mx != 0 || my != 0 ? my : (sbyte)sprite_y_vel[k];
                Facing? way = vx == 0 && vy == 0 ? null : Math.Abs(vx)>=Math.Abs(vy)
                    ? (vx<0?Facing.Left:Facing.Right) : (vy<0?Facing.Up:Facing.Down);
                // Record distinct visual poses PER movement direction, including actual
                // mirroring. The database's old global dedup intentionally stays unchanged.
                List<SpriteFrame> walk = null;
                if (way is {} direction && !_walkingSamples.TryGetValue(direction,out walk))
                    _walkingSamples[direction] = walk = new();
                var shot = seen.Count < 64 || f < 300 || walk is {Count:<8} ? Capture(sprite_graphics[k], sprite_D[k]) : null;
                if (walk is {Count:<8} && shot != null && !walk.Any(o=>o.Mirrored==shot.Mirrored &&
                    o.Width==shot.Width && o.Height==shot.Height && o.Image.GetPixels().AsSpan().SequenceEqual(shot.Image.GetPixels())))
                    walk.Add(shot);
                int at = shot == null ? -1 : seen.FindIndex(o => o.Frame.Width == shot.Width && o.Frame.Height == shot.Height && o.Frame.Image.GetPixels().AsSpan().SequenceEqual(shot.Image.GetPixels()));
                if (shot != null && at < 0 && seen.Count < 64)
                {
                    at = seen.Count;
                    seen.Add((sprite_graphics[k], sprite_D[k], shot, mx, my));
                }
                if (f < 300) timeline.Add(at);
                // kept in the view: the camera follows it, Link stays a little below
                int sx = sprite_x_lo[k] | sprite_x_hi[k] << 8, sy = sprite_y_lo[k] | sprite_y_hi[k] << 8;
                BG2HOFS_copy2 = (ushort)(sx - 128); BG2VOFS_copy2 = (ushort)(sy - 112);
                // Link goes round it (below, right, above, left), so that it turns to each side
                int side = f / 300 % 4;
                link_x_coord = (ushort)(sx + (side == 1 ? 40 : side == 3 ? -40 : 0));
                link_y_coord = (ushort)(sy + (side == 0 ? 40 : side == 2 ? -40 : 0));
                sprite_flags3[k] &= unchecked((byte)~0x10);
            }
            Triforge.Modding.ModLog.Write("pictures", $"{Id} shown: {seen.Count} pictures in {ran} frames (state {sprite_state[k]}, ai {sprite_ai_state[k]}, at {sprite_x_lo[k] | sprite_x_hi[k] << 8},{sprite_y_lo[k] | sprite_y_hi[k] << 8})");
        }
        catch (Exception ex)
        {
            Triforge.Modding.ModLog.Write("pictures", $"{Id} shown: {ex.Message}");
        }
        finally
        {
            Array.Copy(ram, g_ram, ram.Length);
            Array.Copy(vram, ZeldaRtl.Env.vram, vram.Length);
        }
        return _shown = seen;
    }

    // a boss as when Link comes to fight it (in the copy of the game's state): its room's boss not beaten (the game's
    // set-up takes it away then), Blind's maiden freed and not following Link (Blind shows itself only then), Ganon's
    // torches lit (he is drawn only then)
    private static void Fighting()
    {
        byte_7E04C5 = 2;
        dung_savegame_state_bits = (ushort)(dung_savegame_state_bits & ~0x8000 | 0x2000);
        if (follower_indicator == 6) follower_indicator = 0;
        if (sprite_type[0] == (byte)SpriteId.Zelda)   // (not freed yet)
        {
            sram_progress_flags &= 0xfb;
            if (follower_indicator is 1 or 7 or 8 or 12) follower_indicator = 0;
        }
    }

    // Story actors use state-dependent graphics, even when captured outside a running scene.
    private void PrepareStoryPicture()
    {
        if (Id == SpriteId.Zelda)
        {
            follower_indicator = 0;
            if (dungeon_room_index == 0x12) sram_progress_flags |= 4;
            else sram_progress_flags &= 0xfb;
        }
        else if (Id == SpriteId.BlindMaiden)
        {
            follower_indicator = 0;
            Set_save_dung_info(0xac, (ushort)(Get_save_dung_info(0xac) & ~0x800));
        }
        else if (Id == SpriteId.Smithy)
        {
            savegame_is_darkworld = (byte)(_room < 0 && (_area & 0x40) != 0 ? 64 : 0);
            follower_indicator = 0;
            sram_progress_indicator_3 &= 0xdf;
        }
    }

    // OAM names dynamically uploaded follower characters. Mirror only those four
    // transfers from the normal NMI, after the draw routine selects head/body poses.
    // The caller already saves and restores RAM and VRAM; never run a whole NMI here.

    // the purple chest as when it waits to be taken (in the copy of the game's state): the smiths' quest at its step, the
    // chest not taken yet nor following Link (the game's set-up takes it away else)
    private static void Waiting()
    {
        sram_progress_indicator_3 = (byte)(sram_progress_indicator_3 & ~16 | 32);
        if (follower_indicator == 12) follower_indicator = 0;
    }

    // a crystal's maiden: her scene unpacks her and gives her her colors (CrystalCutscene_SpawnMaiden), not her own set-up
    private static void InCrystal(int k)
    {
        if (sprite_type[k] != (byte)SpriteId.CrystalMaiden)
            return;
        byte follows = follower_indicator;
        follower_indicator = 6;
        LoadGfx.LoadFollowerGraphics();
        follower_indicator = follows;
        sprite_oam_flags[k] = 0xb;
        sprite_D[k] = 1;
    }

    // the tiles of those who can follow Link (Zelda, the old man, the maidens) are not in a sheet of the room: their set-up unpacks them, and
    // each frame the game copies the head and the body asked for to the video memory (Nmi, 0x4200 to 0x433F)
    private static void FollowerTiles()
    {
        int head = 0xB940 + g_ram[0xAE8] * 2, body = 0xB940 + g_ram[0xAEA] * 2;
        foreach (var (to, from) in new[] { (0x4200, head), (0x4220, body), (0x4300, head + 0x200), (0x4320, body + 0x200) })
            for (int w = 0; w < 0x20; w++)
                ZeldaRtl.Env.vram[to + w] = (ushort)(g_ram[from + w * 2] | g_ram[from + w * 2 + 1] << 8);
    }

    // ---- the frame, drawn by the game in a copy of its own state put back after

    private bool _toldNone;   // (said once: whoever asks each frame has his answer)

    private SpriteFrame Make(int graphics, int direction, int behavior)
    {
        var ram = (byte[])g_ram.Clone();
        var vram = (ushort[])ZeldaRtl.Env.vram.Clone();
        // as the game sets it up; a sprite that hides on a timer, with its timers run out; one hidden under a bush or a
        // rock until Link lifts it (a fairy, a heart outdoors: the game's sprite_E), out of it
        for (int pass = 0; pass < 3; pass++)
        {
            try
            {
                if (Draw(graphics, direction, behavior, pass) is { } frame)
                    return frame;
            }
            catch (IndexOutOfRangeException)
            {
                // (the game's own tables end there: a soldier's lookout has up to 64 directions, and is never drawn)
                if (!_toldNone)
                    Triforge.Modding.ModLog.Write("pictures", $"{Id}: the game has no picture of it with graphics {graphics}, direction {direction}");
                _toldNone = true;
                return null;
            }
            catch (Exception ex)
            {
                Triforge.Modding.ModLog.Write("pictures", $"{Id} frame {graphics}: {ex.Message}");
                return null;
            }
            finally
            {
                Array.Copy(ram, g_ram, ram.Length);
                Array.Copy(vram, ZeldaRtl.Env.vram, vram.Length);
            }
        }
        return null;
    }

    private SpriteFrame Draw(int graphics, int direction, int behavior, int pass)
    {
        if (_room >= 0)
            SetUpRoom(_room);
        else
            SetUpArea(_area, _phase);
        byte_7E0FC6 = 0;   // (as an area freshly loaded: no sprite graphics loaded in halves)
        flag_unk1 = 0;

        // The sprite in slot 0, set up by the game, in the middle of the view.
        const int k = 0;
        ushort x = 0x400, y = 0x400;
        BG2HOFS_copy2 = (ushort)(x - 128);
        BG2VOFS_copy2 = (ushort)(y - 112);
        sprite_type[k] = (byte)Id;
        sprite_x_lo[k] = (byte)x; sprite_x_hi[k] = (byte)(x >> 8);
        sprite_y_lo[k] = (byte)y; sprite_y_hi[k] = (byte)(y >> 8);
        sprite_floor[k] = 0;
        sprite_subtype[k] = 0;
        sprite_state[k] = 8;
        Fighting();
        PrepareStoryPicture();
        if (Id == SpriteId.PurpleChest)
            Waiting();
        ZeldaGame.Sprite.SpriteModule_Initialize(k);
        if (sprite_state[k] != 9)
        {
            Triforge.Modding.ModLog.Write("pictures", $"{Id}: the game's set-up took it away (state {sprite_state[k]})");
            return null;
        }
        sprite_x_lo[k] = (byte)x; sprite_x_hi[k] = (byte)(x >> 8);
        sprite_y_lo[k] = (byte)y; sprite_y_hi[k] = (byte)(y >> 8);
        sprite_z[k] = 0;
        sprite_x_vel[k] = sprite_y_vel[k] = sprite_z_vel[k] = 0;
        if (pass >= 1)
            sprite_delay_main[k] = sprite_delay_aux1[k] = sprite_delay_aux2[k] = sprite_delay_aux3[k] = 0;
        if (pass >= 2)
            sprite_E[k] = 0;
        InCrystal(k);
        PrepareTrapPicture(k);
        if (behavior >= 0)
            sprite_ai_state[k] = (byte)behavior;
        sprite_flags3[k] &= unchecked((byte)~0x10);   // no shadow
        if (graphics >= 0) sprite_graphics[k] = (byte)graphics;
        if (direction >= 0) sprite_D[k] = (byte)direction;
        sprite_pause[k] = 0;
        submodule_index = 1;   // the game's sprites draw, then stop there (Sprite_ReturnIfInactive)

        for (int a = 0; a < 0x200; a += 4)
            g_ram[0x800 + a + 1] = 0xf0;
        for (int a = 0; a < 0x80; a++)
            g_ram[0xa20 + a] = 0;
        oam_cur_ptr = 0x800;
        oam_ext_cur_ptr = 0xa20;
        ZeldaGame.Sprite.Sprite_Get16BitCoords(k);
        SpriteMain.RunGameRoutine(k);
        FollowerTiles();

        var drawn = Capture(sprite_graphics[k], sprite_D[k]);
        if (drawn == null && pass == 2)
            Triforge.Modding.ModLog.Write("pictures", $"{Id} frame {graphics}: the game drew nothing (behavior {sprite_ai_state[k]})");
        return drawn;
    }

    // What the game drew into its OAM (the first entry in front), from the sprite graphics and colors loaded: the picture,
    // unmirrored as the game's graphics hold it, and (for the editor's database) its pieces, colours and sheets.
    private static readonly Dictionary<string, ushort[]> s_vram = new();

    private static SpriteFrame Capture(int graphics, int direction)
    {
        // What it drew: the OAM entries (the first in front), from the area's sprite graphics and colors.
        var pieces = new List<(int X, int Y, int Char, int Pal, bool H, bool V, int Size)>();
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        for (int i = 0; i < 128; i++)
        {
            int at = 0x800 + i * 4;
            if (g_ram[at + 1] == 0xf0)
                continue;
            byte ext = g_ram[0xa20 + i];
            int px = g_ram[at] | (ext & 1) << 8;
            if (px >= 256) px -= 512;
            int py = g_ram[at + 1];
            if (py > 0xf0) py -= 256;   // (the game writes -15 to -1 there; 0xe0 to 0xef: under the view, a long roller's end)
            byte flags = g_ram[at + 3];
            int size = (ext & 2) != 0 ? 16 : 8;
            pieces.Add((px, py, g_ram[at + 2] | (flags & 1) << 8, flags >> 1 & 7, (flags & 0x40) != 0, (flags & 0x80) != 0, size));
            left = Math.Min(left, px); top = Math.Min(top, py);
            right = Math.Max(right, px + size); bottom = Math.Max(bottom, py + size);
        }
        // As the game stores it, not mirrored: the game mirrors most of its creatures to face right (sprite_oam_flags
        // 0x40, from its speed or its direction, here standing still), the picture is given facing as drawn in the game's
        // graphics; the mod mirrors it for the other side.
        bool mirrored = pieces.Count > 0 && System.Linq.Enumerable.Count(pieces, p => p.H) * 2 > pieces.Count;
        if (mirrored)
            for (int n = 0; n < pieces.Count; n++)
            {
                var p = pieces[n];
                pieces[n] = p with { X = left + right - p.X - p.Size, H = !p.H };
            }
        if (pieces.Count == 0)
            return null;
        int w = right - left, h = bottom - top;
        var px32 = new uint[w * h];
        var vram = ZeldaRtl.Env.vram;
        for (int n = pieces.Count - 1; n >= 0; n--)   // the last behind
        {
            var p = pieces[n];
            for (int yy = 0; yy < p.Size; yy++)
                for (int xx = 0; xx < p.Size; xx++)
                {
                    int sx = p.H ? p.Size - 1 - xx : xx, sy = p.V ? p.Size - 1 - yy : yy;
                    int col = ((p.Char & 0xf) + (sx >> 3)) & 0xf, row = ((p.Char >> 4 & 0xf) + (sy >> 3)) & 0xf;
                    int tile = (p.Char & 0x100) | row << 4 | col;
                    int word = 0x4000 + tile * 16, bit = 7 - (sx & 7), r = sy & 7;
                    ushort w0 = vram[word + r], w1 = vram[word + 8 + r];
                    int idx = (w0 >> bit & 1) | (w0 >> (8 + bit) & 1) << 1 | (w1 >> bit & 1) << 2 | (w1 >> (8 + bit) & 1) << 3;
                    if (idx == 0)
                        continue;
                    ushort c = Get_aux_palette_buffer(0x80 + p.Pal * 16 + idx);
                    int r5 = c & 31, g5 = c >> 5 & 31, b5 = c >> 10 & 31;
                    uint rgba = 0xff000000u | (uint)(b5 << 3 | b5 >> 2) << 16 | (uint)(g5 << 3 | g5 >> 2) << 8 | (uint)(r5 << 3 | r5 >> 2);
                    px32[(p.Y - top + yy) * w + (p.X - left + xx)] = rgba;
                }
        }
        // For the editor's database (internal): the pieces from the picture's top left, the 128 sprite colours, and the
        // sheet each block of 64 tiles holds (block 0 Link's own; 1 the misc sheet, 2 and 3 sheets 6 and 7; 4-7 the
        // area's or room's four sprite sheets), and whether it was put in the upper half of the colours (Do3To4High).
        var colours = new ushort[128];
        for (int c = 0; c < 128; c++)
            colours[c] = Get_aux_palette_buffer(0x80 + c);
        int[] sheets = { -1, misc_sprites_graphics_index, 6, 7, sprite_gfx_subset_0, sprite_gfx_subset_1, sprite_gfx_subset_2, sprite_gfx_subset_3 };
        var high = new bool[8];
        for (int b = 0; b < 8 && !high[b]; b++)
            for (int word = 0x4000 + b * 0x400; word < 0x4000 + (b + 1) * 0x400 && !high[b]; word += 16)
                for (int r = 0; r < 8; r++)
                    if ((vram[word + 8 + r] & 0xff00) != 0) { high[b] = true; break; }
        var placed = pieces.Select(p => new SpriteFrame.Piece(p.X - left, p.Y - top, p.Char, p.Pal, p.H, p.V, p.Size)).ToArray();
        // the video memory's sprite blocks 1-7 (words 0x4400-0x5FFF) as they were: its own graphics anywhere (SpriteFit)
        var low = new ushort[0x1c00];
        Array.Copy(vram, 0x4400, low, 0, low.Length);
        string key = Convert.ToBase64String(System.Security.Cryptography.SHA1.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(low.AsSpan())));
        if (!s_vram.TryGetValue(key, out var shared)) s_vram[key] = shared = low;
        return new SpriteFrame(new ModImage(w, h, px32), 128 - left, 112 - top) { Pieces = placed, Colours = colours, BlockSheets = sheets, BlockHigh = high, Mirrored = mirrored, SpriteVram = shared,
            Graphics = graphics, Direction = direction };
    }

    // An overworld area's sprite graphics and colors.
    private static void SetUpArea(int area, int phase)
    {
        bool dark = (area & 0x40) != 0;
        // The areas' sprite graphics and colors for that part of the story, as the game sets them
        // (Sprite_LoadGraphicsProperties), then the area's read from them as the game reads them.
        byte[] gfxSrc = Assets.GetAssetPtr(Assets.kOverworldSpriteGfx_idx), palSrc = Assets.GetAssetPtr(Assets.kOverworldSpritePalettes_idx);
        int gfxOff = Assets.GetAssetOffset(Assets.kOverworldSpriteGfx_idx), palOff = Assets.GetAssetOffset(Assets.kOverworldSpritePalettes_idx);
        for (int j = 0; j < 64; j++)
        {
            Set_overworld_sprite_gfx(j, gfxSrc[gfxOff + phase * 64 + j]);
            Set_overworld_sprite_palettes(j, palSrc[palOff + phase * 64 + j]);
            Set_overworld_sprite_gfx(64 + j, gfxSrc[gfxOff + 0xc0 + j]);
            Set_overworld_sprite_palettes(64 + j, palSrc[palOff + 0xc0 + j]);
        }
        byte gfx = g_ram[0xFCC0 + area], pal = g_ram[0xFD40 + area];   // (Get_overworld_sprite_gfx without a mod's world)
        if (area >= 0x80)
        {
            // a special area: its own, as the game enters it (kSpExit_SprGfx, kSpExit_PalSpr, by its exit: 0x180 the Master
            // Sword's grove, 0x181 under the bridge, the same area 0x80; 0x182 Zora's Domain, area 0x81)
            int exit = area == 0x81 ? 2 : (area - 0x80) & 15;
            gfx = Assets.GetAssetU8(Assets.kSpExit_SprGfx_idx, exit);
            pal = Assets.GetAssetU8(Assets.kSpExit_PalSpr_idx, exit);
        }

        main_module_index = 0x09;
        submodule_index = 0;
        player_is_indoors = 0;
        overworld_screen_index = (ushort)area;
        overworld_area_index = (ushort)area;
        sprite_graphics_index = gfx;
        misc_sprites_graphics_index = Overworld.kVariousPacks[6 + (dark ? 8 : 0)];
        LoadGfx.InitializeTilesets();
        overworld_palette_aux_or_main = 0;
        palette_swap_flag = 0;
        sbyte s0 = LoadGfx.kOwSprPalInfo[pal * 2], s1 = LoadGfx.kOwSprPalInfo[pal * 2 + 1];
        if (s0 >= 0) palette_sp5l = (byte)s0;
        if (s1 >= 0) palette_sp6l = (byte)s1;
        LoadGfx.Palette_Load_SpriteMain();
        LoadGfx.Palette_MiscSprite_Outdoors();
        LoadGfx.Palette_Load_Sp5L();
        LoadGfx.Palette_Load_Sp6L();
    }

    // A room's sprite graphics and colors, from its header as the game reads it (Dungeon's room loading).
    private void SetUpRoom(int room)
    {
        int hdr = RoomStore.Header(room);
        byte h1 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdr + 1), h3 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdr + 3);
        if (_sourceStyle is { } style) (h1, h3) = style;
        main_module_index = 0x07;
        submodule_index = 0;
        player_is_indoors = 1;
        dungeon_room_index = (ushort)room;
        sprite_graphics_index = (byte)(h3 + 0x40);
        misc_sprites_graphics_index = 10;
        LoadGfx.InitializeTilesets();
        overworld_palette_aux_or_main = 0;
        palette_swap_flag = 0;
        var (sp0, sp5, sp6) = ZeldaGame.Dungeon.SpritePalettesOf(h1);
        palette_sp0l = (byte)sp0;
        palette_sp5l = (byte)sp5;
        palette_sp6l = (byte)sp6;
        LoadGfx.Palette_Load_SpriteMain();
        LoadGfx.Palette_Load_Sp0L();
        LoadGfx.Palette_Load_Sp5L();
        LoadGfx.Palette_Load_Sp6L();
        LoadGfx.Palette_Load_SpriteEnvironment_Dungeon();
    }
}

/// <summary>
/// One picture of a game sprite (<see cref="SpritePictures.Frame"/>): the image and the point in it that is the
/// sprite's place in the world (where the game puts such a sprite at x, y).
/// </summary>
public sealed class SpriteFrame
{
    /// <summary>An OAM piece of the frame (internal, the editor's): its place from the picture's top left, its tile
    /// (0-511), palette (0-7), mirrors, size (8 or 16).</summary>
    internal readonly record struct Piece(int X, int Y, int Char, int Pal, bool H, bool V, int Size);

    internal Piece[] Pieces { get; init; } = Array.Empty<Piece>();
    /// <summary>The number of the picture in the sprite's own code (what <see cref="SpritePictures.Hold"/> takes).</summary>
    public int Graphics { get; internal init; }
    /// <summary>The way it looks, as the sprite's own code counts it.</summary>
    public int Direction { get; internal init; }
    /// <summary>The 128 sprite colours the frame was drawn with (the Super Nintendo's words).</summary>
    internal ushort[] Colours { get; init; } = Array.Empty<ushort>();
    /// <summary>The 128 colors it was drawn with, eight palettes of 16 (the game's: <see cref="Triforge.Api.Colors.FromSnes"/>); empty: not known.</summary>
    public IReadOnlyList<ushort> Colors => Colours;
    /// <summary>The sprite sheet each block of 64 tiles held (-1: block 0, Link's own).</summary>
    internal int[] BlockSheets { get; init; } = Array.Empty<int>();
    /// <summary>The blocks put in the upper half of their palettes' colours (3 bits to 4: +8).</summary>
    internal bool[] BlockHigh { get; init; } = Array.Empty<bool>();
    /// <summary>The video memory's sprite tiles (words 0x4400-0x5FFF) the frame was captured with.</summary>
    internal ushort[] SpriteVram { get; init; }
    /// <summary>The game drew it mirrored (it is given unmirrored): drawn mirrored again to show it as the game did.</summary>
    public bool Mirrored { get; internal init; }

    internal SpriteFrame(ModImage image, int originX, int originY)
    {
        Image = image;
        OriginX = originX;
        OriginY = originY;
    }

    internal SpriteFrame MirrorWalk() => new(Image, Width-OriginX-16, OriginY)
    {
        Pieces=Pieces, Colours=Colours, BlockSheets=BlockSheets, BlockHigh=BlockHigh, SpriteVram=SpriteVram,
        Graphics=Graphics, Direction=Direction, Mirrored=!Mirrored
    };

    /// <summary>The picture.</summary>
    public ModImage Image { get; }

    /// <summary>Where the sprite's place is in the picture, from its left.</summary>
    public int OriginX { get; }

    /// <summary>Where the sprite's place is in the picture, from its top.</summary>
    public int OriginY { get; }

    /// <summary>Its width in pixels.</summary>
    public int Width => Image.Width;

    /// <summary>Its height in pixels.</summary>
    public int Height => Image.Height;

    /// <summary>
    /// A square of the sprites' graphics the picture was made from: a boss's other parts, put together by the mod at places of its own.
    /// </summary>
    /// <param name="ch">Its first 8 x 8 char, 0-511, as <see cref="GraphicsRegistry.SpriteChars"/>'s and <see cref="GamePiece.Tile"/>.</param>
    /// <param name="size">8 or 16 pixels.</param>
    /// <param name="palette">Its colors: one of the eight sprite palettes, 0-7.</param>
    /// <param name="flipX">Turned left to right.</param>
    public ModImage SpriteChars(int ch, int size, int palette, bool flipX = false) =>
        SpriteVram == null || Colours.Length < 128 ? new ModImage(size, size, new uint[size * size])
            : GraphicsRegistry.SpriteChars(SpriteVram, ((ch & 0x100) << 4) - 0x400, Colours, 0, ch, size, palette & 7, flipX);   // (from the word 0x4400 on)

    /// <summary>Draws it this frame where the game would draw the sprite at world (<paramref name="x"/>, <paramref name="y"/>),
    /// <paramref name="z"/> pixels above the ground, mirrored with <paramref name="flipX"/> (see <see cref="GraphicsRegistry.DrawWorld(ModImage, int, int, int, int, bool, bool, bool)"/>).</summary>
    public void Draw(int x, int y, int z = 0, bool flipX = false, int priority = 2) =>
        GraphicsRegistry.Instance.DrawWorld(Image, 0, x - OriginX, y - OriginY - z, priority, flipX);

    /// <summary>Same as <see cref="Draw"/>, standing on the ground among the other sprites by its foot (the sprite's place
    /// plus <paramref name="foot"/>: 16 for a sprite of 16 pixels; see <see cref="GraphicsRegistry.DrawWorldStanding"/>).</summary>
    public void DrawStanding(int x, int y, int foot = 16, int z = 0, bool flipX = false, int priority = 2) =>
        GraphicsRegistry.Instance.DrawWorldStanding(Image, 0, x - OriginX, y - OriginY - z, y + foot, priority, flipX);
}
