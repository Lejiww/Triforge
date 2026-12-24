using System;
using System.Collections.Generic;
using Triforge.Presentation.Hd;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>A light's color: the lit picture's colors multiplied by it (1, 1, 1: white light, above 1 brighter).</summary>
/// <param name="Red">Red, 0 .. 1 (and over: brighter).</param>
/// <param name="Green">Green.</param>
/// <param name="Blue">Blue.</param>
public readonly record struct LightColor(float Red, float Green, float Blue)
{
    /// <summary>White light: the lit picture keeps its own colors.</summary>
    public static readonly LightColor White = new(1.00f, 1.00f, 1.00f);
    /// <summary>A lantern's warm light (the default; Link's own at full warmth is about this).</summary>
    public static readonly LightColor Lantern = new(1.12f, 0.94f, 0.70f);
    /// <summary>Ready light colors.</summary>
    public static readonly LightColor Candle = new(1.20f, 0.88f, 0.58f);
    /// <summary>A fire's orange light, redder than <see cref="Candle"/>.</summary>
    public static readonly LightColor Fire = new(1.30f, 0.80f, 0.48f);
    /// <summary>Moonlight: a cool light, a little blue.</summary>
    public static readonly LightColor Moon = new(0.85f, 0.95f, 1.15f);
    /// <summary>A violet light (less green, more blue).</summary>
    public static readonly LightColor Magic = new(1.00f, 0.80f, 1.25f);
    /// <summary>A crystal's light: cyan, with little red.</summary>
    public static readonly LightColor Crystal = new(0.75f, 1.10f, 1.20f);
}

/// <summary>A light placed in the world (<see cref="WorldRegistry.Lights"/>); change its fields at any time.</summary>
public sealed class WorldLight
{
    /// <summary>A light: set its place and color, then add it.</summary>
    public WorldLight() { }

    /// <summary>Its middle, in world pixels (the coordinates of Link and the sprites).</summary>
    public int X, Y;
    /// <summary>How far it reaches, in game pixels (Link's own is 40 by default).</summary>
    public float Radius;
    /// <summary>How much of the night it takes away at its middle, 0 .. 1.</summary>
    public float Strength = 1f;
    /// <summary>How much it flickers, 0 steady .. 1 a fire's.</summary>
    public float Flicker;
    /// <summary>Its color.</summary>
    public LightColor Color = LightColor.Lantern;
    /// <summary>Off: kept but not shown.</summary>
    public bool On = true;

    internal int Room = -1;          // indoors: the room; outdoors -1
    internal bool DarkWorld;         // outdoors in the game's overworld: which one
    internal ModWorld World;         // outdoors in a mod's world

    /// <summary>Takes the light away for good.</summary>
    public void Remove() => LightRegistry.Instance.Remove(this);
}

/// <summary>
/// Lights in the world: they light the night (<see cref="ScreenGrade.Darkness"/>) around them as Link's own light
/// does around him (a lantern on a post, a camp fire, a glowing crystal...), and the dungeons' dark rooms, beside
/// Link's lamp and the torches. By day, or in a lit room, they show nothing. Drawn by the engine in HD (the player's
/// HD effects on); nothing here changes the game.
/// <para>A light belongs to a place: the game's Light or Dark World, a mod's world, or a room. Add one once (at load,
/// or when its place is made) and keep it, or, for something that moves, call <see cref="Glow"/> each frame from
/// its Update or Draw. Up to <see cref="MaxShown"/> are shown at once (Link's own included), the nearest to the
/// view's middle first.</para>
/// <code>
/// var lamp = Game.World.Lights.Outdoors(848, 1664, 36, LightColor.Lantern, flicker: 0.3f);
/// lamp.On = Game.Time.IsNight;       // later, any time
/// Game.World.Lights.Glow(Game.Link.X + 8, Game.Link.Y + 8, 24, LightColor.Fire, flicker: 1f);   // a torch carried: each frame
/// </code>
/// </summary>
public sealed partial class LightRegistry
{
    /// <summary>The one LightRegistry (<c>Game</c> gives it).</summary>
    internal static readonly LightRegistry Instance = new();

    private LightRegistry() { }

    /// <summary>
    /// The dungeons' dark rooms are lit as by all their torches, for as long as it is set: a mod's great light. Set in
    /// a dark room, the room brightens at once; otherwise from the next one entered.
    /// </summary>
    public bool DarkRoomsLit
    {
        get => ModHost.World.DarkRoomsLit;
        set
        {
            ModHost.World.DarkRoomsLit = value;
            if (!value || main_module_index != 7 || submodule_index != 0 || dung_want_lights_out == 0) return;
            // as when the last torch is lit (Module07_0A_ChangeBrightness)
            dung_num_lit_torches = 3;
            dung_want_lights_out = 0;
            TS_copy = 0;
            overworld_fixed_color_plusminus = Triforge.ZeldaGame.Dungeon.kLitTorchesColorPlus[3];
            submodule_index = 10;
            subsubmodule_index = 0;
        }
    }

    /// <summary>The floors that only show while a torch burns (the invisible paths over the pits) show without one.</summary>
    public bool InvisibleFloorsShown { get => ModHost.World.InvisibleFloorsShown; set => ModHost.World.InvisibleFloorsShown = value; }

    /// <summary>Lights shown at once besides Link's.</summary>
    public int MaxShown => 15;

    private readonly List<WorldLight> s_lights = new();
    private readonly List<WorldLight> s_glows = new();

    /// <summary>A light outdoors in the game's own overworld (the Light World, or the Dark World with <paramref name="darkWorld"/>).</summary>
    public WorldLight Outdoors(int x, int y, float radius, LightColor? color = null, float flicker = 0f, bool darkWorld = false) =>
        Add(new WorldLight { X = x, Y = y, Radius = radius, Color = color ?? LightColor.Lantern, Flicker = flicker, DarkWorld = darkWorld });

    /// <summary>A light outdoors in a mod's world.</summary>
    public WorldLight InWorld(ModWorld world, int x, int y, float radius, LightColor? color = null, float flicker = 0f) =>
        Add(new WorldLight { X = x, Y = y, Radius = radius, Color = color ?? LightColor.Lantern, Flicker = flicker,
                             World = world ?? throw new ArgumentNullException(nameof(world)) });

    /// <summary>A light in a room (a building or a dungeon's), in the room's world pixels as Link's there.</summary>
    public WorldLight InRoom(RoomId room, int x, int y, float radius, LightColor? color = null, float flicker = 0f) => InRoom((int)room, x, y, radius, color, flicker);
    internal WorldLight InRoom(int room, int x, int y, float radius, LightColor? color = null, float flicker = 0f) =>
        Add(new WorldLight { X = x, Y = y, Radius = radius, Color = color ?? LightColor.Lantern, Flicker = flicker, Room = room });

    /// <summary>A light where Link is now (the room, the world he is in).</summary>
    public WorldLight Here(int x, int y, float radius, LightColor? color = null, float flicker = 0f) =>
        Add(At(new WorldLight { X = x, Y = y, Radius = radius, Color = color ?? LightColor.Lantern, Flicker = flicker }));

    /// <summary>A light for this frame only, where Link is: call it each frame for a light that moves.</summary>
    public void Glow(int x, int y, float radius, LightColor? color = null, float flicker = 0f, float strength = 1f)
    {
        lock (s_glows)
            s_glows.Add(At(new WorldLight { X = x, Y = y, Radius = radius, Color = color ?? LightColor.Lantern, Flicker = flicker, Strength = strength }));
    }

    /// <summary>Every light added, of every place (<see cref="Glow"/>s left out).</summary>
    public IReadOnlyList<WorldLight> All { get { lock (s_lights) return s_lights.ToArray(); } }

    /// <summary>Takes every light away (those of all mods).</summary>
    public void Clear()
    {
        lock (s_lights) s_lights.Clear();
        lock (s_glows) s_glows.Clear();
    }

    internal void Remove(WorldLight l) { lock (s_lights) s_lights.Remove(l); }

    private WorldLight Add(WorldLight l)
    {
        lock (s_lights) s_lights.Add(l);
        return l;
    }

    private WorldLight At(WorldLight l)
    {
        l.Room = WorldRegistry.Instance.RoomNumber;
        l.DarkWorld = WorldRegistry.Instance.IsDarkWorld;
        l.World = WorldRegistry.Instance.IsIndoors ? null : WorldRegistry.Instance.ModWorld;
        return l;
    }

    private bool IsHere(WorldLight l) =>
        l.On && l.Radius > 0f && l.Strength > 0f &&
        (WorldRegistry.Instance.IsIndoors ? l.Room == WorldRegistry.Instance.RoomNumber
                         : l.Room < 0 && l.World == WorldRegistry.Instance.ModWorld && (l.World != null || l.DarkWorld == WorldRegistry.Instance.IsDarkWorld));

    /// <summary>
    /// The game's own fires light the night too (true by default): the fire rod's shot, the lamp's flame, a bomb's
    /// fuse, the explosions, Bombos, the Skull Woods fire, and the enemies' fireballs, fire bars and fire snakes.
    /// </summary>
    public bool GameFires { get; set; } = true;

    // the game's fire ancillae: type -> (radius, flicker); the fire sprites: type -> radius
    private readonly Dictionary<int, (float r, float f)> s_fireAncillae = new()
    {
        [0x02] = (40, 0.8f), [0x07] = (18, 1f), [0x19] = (96, 0.6f), [0x2F] = (34, 0.8f), [0x32] = (48, 0.8f),
        [0x33] = (72, 0.6f), [0x34] = (48, 1f), [0x37] = (64, 0.6f), [0x3A] = (96, 0.6f),
    };
    private readonly Dictionary<int, float> s_fireSprites = new()
    {
        [0x70] = 34, [0x7E] = 28, [0x7F] = 28, [0x80] = 28, [0x87] = 30,
    };
    private readonly List<WorldLight> s_fires = new();

    private List<WorldLight> FiresNow()
    {
        s_fires.Clear();
        int n = ZeldaGame.ExtAncillaSlots.MaxAncillae;
        for (int k = 0; k < n; k++)
            if (s_fireAncillae.TryGetValue(ZeldaGame.Ram.ancilla_type[k], out var a))
                s_fires.Add(At(new WorldLight { X = ZeldaGame.Ancilla.Ancilla_GetX(k) + 8, Y = ZeldaGame.Ancilla.Ancilla_GetY(k) + 8, Radius = a.r, Color = LightColor.Fire, Flicker = a.f }));
        for (int k = 0; k < 16; k++)
        {
            if (ZeldaGame.Ram.sprite_state[k] == 0) continue;
            int t = ZeldaGame.Ram.sprite_type[k];
            float r = s_fireSprites.TryGetValue(t, out float fr) ? fr
                    : t == 0x55 && (ZeldaGame.Ram.sprite_flags3[k] & 0x40) != 0 ? 30   // a zora's fireball (Sprite_SpawnFireball)
                    : t == 0x7B ? 30 : 0;                                              // Agahnim's balls
            if (r > 0)
                s_fires.Add(At(new WorldLight { X = ZeldaGame.Sprite.Sprite_GetX(k) + 8, Y = ZeldaGame.Sprite.Sprite_GetY(k) + 8, Radius = r,
                                                Color = t == 0x7B ? LightColor.Magic : LightColor.Fire, Flicker = 0.8f }));
        }
        return s_fires;
    }

    /// <summary>Engine: a new game frame, the last one's glows gone.</summary>
    internal void NewFrame() { lock (s_glows) s_glows.Clear(); }

    /// <summary>
    /// Engine: the lights of where Link is that reach the view (top left <paramref name="left"/>, <paramref name="top"/>
    /// in world pixels, <paramref name="width"/> x <paramref name="height"/>), the nearest to its middle first, at most
    /// <see cref="MaxShown"/>; the game's own fires too, unless told not.
    /// </summary>
    internal List<WorldLight> InView(int left, int top, int width, int height, bool fires = true)
    {
        var r = new List<WorldLight>();
        void Take(List<WorldLight> from)
        {
            lock (from)
                foreach (var l in from)
                    if (IsHere(l) && l.X + l.Radius >= left && l.X - l.Radius <= left + width
                        && l.Y + l.Radius * 1.2f >= top && l.Y - l.Radius * 1.2f <= top + height)
                        r.Add(l);
        }
        Take(s_lights);
        Take(s_glows);
        if (fires && GameFires)
            Take(FiresNow());
        if (r.Count > MaxShown)
        {
            float cx = left + width / 2f, cy = top + height / 2f;
            r.Sort((a, b) => ((a.X - cx) * (a.X - cx) + (a.Y - cy) * (a.Y - cy)).CompareTo((b.X - cx) * (b.X - cx) + (b.Y - cy) * (b.Y - cy)));
            r.RemoveRange(MaxShown, r.Count - MaxShown);
        }
        return r;
    }
}
