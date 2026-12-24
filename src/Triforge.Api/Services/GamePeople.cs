using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Triforge.ZeldaGame;
using G = Triforge.ZeldaGame.Sprite;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>The game's people a mod can put anywhere (<see cref="ActorQuery.Spawn(PersonId, int, int, Facing)"/>), with their own looks and steps.</summary>
public enum PersonId
{
    /// <summary>The elder of Kakariko's east (the same look as Aginah's brother), facing you: two frames.</summary>
    Sahasrahla,
    /// <summary>The old man of the desert's cave (Sahasrahla's look in his own colors), facing you: two frames.</summary>
    Aginah,
    /// <summary>Kakariko's sweeping lady: her broom moves.</summary>
    SweepingLady,
    /// <summary>The man who runs through Kakariko: four directions, walking.</summary>
    RunningMan,
    /// <summary>The boy by Kakariko's trough: four directions.</summary>
    TroughBoy,
    /// <summary>The bottle seller at Kakariko's square.</summary>
    BottleVendor,
    /// <summary>The young lady who tells the guards: four directions, walking.</summary>
    YoungLady,
    /// <summary>The old lady who tells the guards: four directions, walking.</summary>
    OldLady,
    /// <summary>The innkeeper behind his counter, facing you.</summary>
    InnKeeper,
    /// <summary>The sanctuary's priest: four directions, walking.</summary>
    Priest,
    /// <summary>Sahasrahla's and Aginah's brother (the randomizers' Triforce hunt): the elder's look in a
    /// purple robe, facing you: two frames.</summary>
    Murahdahla,
}

/// <summary>
/// A person's look of one's own (<see cref="ActorQuery.Spawn(PersonLook, int, int, Facing)"/>): a picture whose frames
/// are laid out in rows, one row a facing - down, up, left, right - each with its walking frames (one row only: he
/// shows his front whatever his facing). Drawn standing on his 16 x 16 body's place, his feet at its bottom.
/// </summary>
public sealed class PersonLook
{
    internal static readonly List<PersonLook> All = new();
    internal readonly int Number;

    /// <summary>A look from a picture of frames of <paramref name="frameWidth"/> x <paramref name="frameHeight"/>
    /// pixels, <paramref name="framesPerRow"/> walking frames a row.</summary>
    public PersonLook(ModImage image, int frameWidth = 16, int frameHeight = 24, int framesPerRow = 2)
    {
        Image = image ?? throw new ArgumentNullException(nameof(image));
        FrameWidth = Math.Max(1, frameWidth);
        FrameHeight = Math.Max(1, frameHeight);
        FramesPerRow = Math.Max(1, framesPerRow);
        lock (All) { All.Add(this); Number = All.Count; }
    }

    /// <summary>Its picture (the frames, as <see cref="ModImage"/> holds them).</summary>
    public ModImage Image { get; }
    /// <summary>A frame's width, pixels.</summary>
    public int FrameWidth { get; }
    /// <summary>A frame's height, pixels.</summary>
    public int FrameHeight { get; }
    /// <summary>The walking frames of a row.</summary>
    public int FramesPerRow { get; }
    /// <summary>It has the four facings (else its front only).</summary>
    public bool HasDirections => Image.FrameCount >= FramesPerRow * 4;

    internal static PersonLook Of(int number) => number >= 1 && number <= All.Count ? All[number - 1] : null;
}

/// <summary>What a person does by himself.</summary>
public enum PersonMove
{
    /// <summary>Stays where he is (he still turns to Link with <see cref="Person.LooksAtLink"/>).</summary>
    Still,
    /// <summary>Walks about at random, not farther than <see cref="Person.WanderRadius"/> from where he was put.</summary>
    Wander,
    /// <summary>Walks to the place given by <see cref="Person.WalkTo"/>, then stays.</summary>
    WalkTo,
}

/// <summary>
/// One of the game's people put by a mod (<see cref="ActorQuery.Spawn(PersonId, int, int, Facing)"/>): turn him, make him walk or wander, all with
/// the game's own frames; he stands in Link's way like the game's people, and A facing him raises
/// <see cref="Talked"/>. Kept while his place is loaded (outdoors: near the view; in a room: until Link leaves it).
/// </summary>
public sealed class Person
{
    internal int Slot;
    private readonly int _number;   // (the slot's next one is somebody else)
    internal Person(int slot) { Slot = slot; _number = S.Number; }
    internal GamePeople.State S => Sprite.Data<GamePeople.State>();

    /// <summary>The sprite he is.</summary>
    public Sprite Sprite => ActorTable.At(Slot);

    /// <summary>He is still there (his place loaded, not removed).</summary>
    public bool Exists => Sprite is { Exists: true, ModType: GamePeople.NpcType } && S.Number == _number;   // (his slot freed: no sprite)

    /// <summary>Who he is (one of the game's people; with a look of one's own: <see cref="Look"/>).</summary>
    public PersonId Kind => (PersonId)S.Kind;

    /// <summary>His look of one's own, or null (one of the game's people).</summary>
    public PersonLook Look => PersonLook.Of(S.OwnLook);

    /// <summary>His place along x: the left of his 16 x 16 body, world pixels.</summary>
    public int X { get => Sprite.X; set { var s = Sprite; s.X = value; } }

    /// <summary>His place along y: the top of his 16 x 16 body (his feet at Y + 16), world pixels.</summary>
    public int Y { get => Sprite.Y; set { var s = Sprite; s.Y = value; } }

    /// <summary>The way he faces.</summary>
    public Facing Facing { get => (Facing)S.Facing; set => S.Facing = (int)value; }

    /// <summary>What he does by himself (<see cref="Stay"/>, <see cref="Wander"/>, <see cref="WalkTo"/>).</summary>
    public PersonMove Move => (PersonMove)S.Move;

    /// <summary>He is walking (to the place of <see cref="WalkTo"/>, or wandering).</summary>
    public bool IsWalking => S.Walking;
    /// <summary>Walking speed, pixels a frame (the game's people: about 0.5 - 1).</summary>
    public float Speed { get => S.Speed; set => S.Speed = Math.Clamp(value, 0.1f, 4f); }
    /// <summary>How far he wanders from where he was put (pixels).</summary>
    public int WanderRadius { get => S.Radius; set => S.Radius = Math.Max(8, value); }
    /// <summary>He turns to Link when Link is near and he is not walking.</summary>
    public bool LooksAtLink { get => S.LookAtLink; set => S.LookAtLink = value; }
    /// <summary>Link cannot walk through him (true by default).</summary>
    public bool IsSolid { get => S.Solid; set => S.Solid = value; }
    /// <summary>A little hop, as people speaking in the game's scenes (true: hopping until set false).</summary>
    public bool IsHopping { get => S.Hop; set => S.Hop = value; }

    /// <summary>A facing him (Link next to him, turned to him, walking around): the mod's answer (a text...).</summary>
    public GameEvent Talked => GamePeople.Instance.TalkOf(Slot);

    /// <summary>Turns him to face that way.</summary>
    public void Face(Facing facing) { Facing = facing; }

    /// <summary>Turns him toward Link.</summary>
    public void FaceLink() => Facing = GamePeople.Instance.Toward(X + 8, Y + 8, PlayerCharacter.Instance.X + 8, PlayerCharacter.Instance.Y + 12);

    /// <summary>He stops and stays where he is.</summary>
    public void Stay() { S.Move = (int)PersonMove.Still; S.Walking = false; }

    /// <summary>He walks about at random, not farther than <paramref name="radius"/> pixels from where he is now.</summary>
    public void Wander(int radius = 48) { S.Move = (int)PersonMove.Wander; S.Radius = Math.Max(8, radius); S.HomeX = X; S.HomeY = Y; S.Timer = 0; }

    /// <summary>Walks there (world pixels, his top left), straight, then stays; <see cref="IsWalking"/> until there.</summary>
    public void WalkTo(int x, int y) { S.Move = (int)PersonMove.WalkTo; S.ToX = x; S.ToY = y; S.Walking = true; }

    /// <summary>Takes him away.</summary>
    public void Remove() { if (Exists) Sprite.Remove(); }
}

/// <summary>A person's picture (<see cref="GraphicsRegistry.PersonPicture"/>) and where its top left is from his place (X, Y).</summary>
/// <param name="Image">The picture.</param>
/// <param name="OffsetX">Its top left from the person's place, x.</param>
/// <param name="OffsetY">Its top left from the person's place, y.</param>
public readonly record struct PersonPicture(ModImage Image, int OffsetX, int OffsetY);

/// <summary>
/// The game's people anywhere, in one call: <c>var tobias = Game.Actors.Spawn(PersonId.Aginah, x, y);</c>, then
/// <c>tobias.Face(Facing.Down)</c>, <c>tobias.Wander()</c>, <c>tobias.WalkTo(x, y)</c>, <c>tobias.Talked.Subscribe(...)</c>.
/// Their pictures are made from the player's game data with the game's own frame tables (its draw code's), whatever
/// the place's loaded graphics: a person shows right in any area or room. People who have only a front view in the
/// game face you whatever their facing (<see cref="HasDirections"/>).
/// </summary>
internal sealed partial class GamePeople
{
    // (before the instance: its looks use it, and the statics are made in this order)
    private static readonly int[] kKakariko = { 79, 73, 74, 80 };

    /// <summary>The one GamePeople (<c>Game</c> gives it).</summary>
    internal static readonly GamePeople Instance = new();

    private GamePeople() { }

    // ---------------------------------------------------------------- the looks (from the game's draw code)

    private sealed record Look(G.DrawMultipleData[] Table, int OamFlags, int[] Sheets, int Misc, int Pal0, int Pal6, int DirStride, int AnimStride, int Frames,
                               Func<uint, uint> Recolor = null)
    {
        public bool Directional => DirStride > 0;
    }

    // each person's frame table, the sprite's oam flags and, from where the game shows him: its four sprite sheets,
    // the misc sheet, and its two place-dependent palette rows (row 0: SpriteAux3 at Pal0; row 6: SpriteAux1 at Pal6)
    private readonly Dictionary<PersonId, Look> s_looks = new()
    {
        [PersonId.Sahasrahla] = new(SpriteMain.kElder_Dmd, 0x0d, new[] { 75, 73, 76, 43 }, 10, 0, 70, 0, 2, 2),
        // (the elder's frames in his cave's colors: SpritePrep_Sage, oam flags 11 in room 10; that room's palettes)
        [PersonId.Aginah] = new(SpriteMain.kElder_Dmd, 0x0b, new[] { 75, 73, 76, 43 }, 10, 0, 70, 0, 2, 2),
        [PersonId.SweepingLady] = new(SpriteMain.kSweepingLadyDmd, 0x0f, kKakariko, 11, 7, 70, 0, 2, 2),
        [PersonId.RunningMan] = new(SpriteMain.kRunningMan_Dmd, 0x07, kKakariko, 11, 7, 70, 4, 2, 2),
        [PersonId.TroughBoy] = new(SpriteMain.kTroughBoy_Dmd, 0x01, kKakariko, 11, 7, 70, 2, 0, 1),
        [PersonId.BottleVendor] = new(SpriteMain.kBottleVendor_Dmd, 0x09, kKakariko, 1, 7, 70, 0, 2, 2),
        [PersonId.YoungLady] = new(SpriteMain.kYoungSnitchLady_Dmd, 0x0d, kKakariko, 1, 7, 70, 4, 2, 2),
        [PersonId.OldLady] = new(SpriteMain.kYoungSnitchLady_Dmd, 0x09, kKakariko, 1, 7, 70, 4, 2, 2),
        [PersonId.InnKeeper] = new(SpriteMain.kInnKeeper_Dmd, 0x07, new[] { 79, 77, 74, 80 }, 10, 28, 70, 0, 0, 1),
        [PersonId.Priest] = new(SpriteMain.kPriest_Dmd, 0x07, new[] { 71, 73, 28, 82 }, 10, 0, 7, 4, 2, 2),
        [PersonId.Murahdahla] = new(SpriteMain.kElder_Dmd, 0x0d, new[] { 75, 73, 76, 43 }, 10, 0, 70, 0, 2, 2, GoldToPurple),
    };

    // the elder's golden robe made purple (its yellows and golds; the skin, beard and brooch kept)
    private static uint GoldToPurple(uint rgba)
    {
        float r = (rgba & 0xff) / 255f, g = (rgba >> 8 & 0xff) / 255f, b = (rgba >> 16 & 0xff) / 255f;
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        if (max <= 0 || d / max < 0.35f)
            return rgba;
        float h = max == r ? 60 * ((g - b) / d % 6) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
        if (h < 0) h += 360;
        if (h < 38 || h > 75)
            return rgba;
        h = 285 - (75 - h) * 0.5f;   // into the purples, keeping the shades apart
        float s = d / max, v = max, c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c;
        (float rr, float gg, float bb) = h < 60 ? (c, x, 0f) : h < 120 ? (x, c, 0f) : h < 180 ? (0f, c, x) : h < 240 ? (0f, x, c) : h < 300 ? (x, 0f, c) : (c, 0f, x);
        uint R = (uint)Math.Round((rr + m) * 255), Gc = (uint)Math.Round((gg + m) * 255), B = (uint)Math.Round((bb + m) * 255);
        return rgba & 0xff000000u | B << 16 | Gc << 8 | R;
    }

    /// <summary>He has the game's four directions (else only his front view).</summary>
    internal bool HasDirections(PersonId kind) => s_looks[kind].Directional;

    // the game's direction index (sprite_D of the people: 0 up, 1 down, 2 left, 3 right), as Facing's
    private static int D(Facing f) => (int)f;

    private readonly Dictionary<(PersonId, int, int), PersonPicture> s_pictures = new();
    private readonly Dictionary<(int, string, int, int), ModImage> s_sheets = new();

    /// <summary>
    /// His picture facing <paramref name="facing"/>, frame <paramref name="frame"/> (0 or 1), and where its top left is
    /// from his place (X, Y): for menus, portraits, scenes drawn by a mod.
    /// </summary>
    internal PersonPicture Picture(PersonId kind, Facing facing = Facing.Down, int frame = 0)
    {
        var look = s_looks[kind];
        int d = look.Directional ? D(facing) : 0, f = look.Frames > 1 ? frame & 1 : 0;
        if (s_pictures.TryGetValue((kind, d, f), out var p)) return p;
        int first = d * look.DirStride + f * look.AnimStride;
        var pieces = new List<(ModImage src, int sx, int sy, int w, int h, int dx, int dy, bool fx, bool fy)>();
        for (int i = 1; i >= 0; i--)   // the first entry is in front: drawn last
        {
            if (first + i >= look.Table.Length) continue;
            var e = look.Table[first + i];
            int v = e.char_flags ^ look.OamFlags << 8;
            int ch = v & 0xff | (v >> 8 & 1) << 8, fl = v >> 8;
            int sheet = ch >= 0x100 ? look.Sheets[(ch - 0x100) >> 6] : ch >= 0xc0 ? 7 : ch >= 0x80 ? 6 : look.Misc;
            int pal = fl >> 1 & 7, size = e.ext == 2 ? 16 : 8, tile = ch & 63;
            (string asset, int at) = pal switch
            {
                0 => ("kPalette_SpriteAux3", look.Pal0), 1 => ("kPalette_MainSpr", 0), 2 => ("kPalette_MainSpr", 15),
                3 => ("kPalette_MainSpr", 30), 4 => ("kPalette_MainSpr", 45), 5 => ("kPalette_SpriteAux1", 21),
                6 => ("kPalette_SpriteAux1", look.Pal6), _ => ("kPalette_ArmorAndGloves", 0),
            };
            int recolored = look.Recolor != null ? (int)kind : -1;
            if (!s_sheets.TryGetValue((sheet, asset, at, recolored), out var img))
            {
                var colors = GraphicsRegistry.Instance.SpriteColors(asset, at);
                if (look.Recolor != null)
                    for (int c = 1; c < colors.Length; c++)
                        colors[c] = look.Recolor(colors[c]);
                s_sheets[(sheet, asset, at, recolored)] = img = GraphicsRegistry.Instance.SpriteSheet(sheet, colors);
            }
            pieces.Add((img, (tile & 15) * 8, (tile >> 4) * 8, size, size, e.x, e.y, (fl & 0x40) != 0, (fl & 0x80) != 0));
        }
        int minX = pieces.Min(q => q.dx), minY = pieces.Min(q => q.dy);
        int w = pieces.Max(q => q.dx + q.w) - minX, h = pieces.Max(q => q.dy + q.h) - minY;
        var pic = ModImage.Compose(w, h, pieces.Select(q => (q.src, q.sx, q.sy, q.w, q.h, q.dx - minX, q.dy - minY, q.fx, q.fy)).ToArray());
        return s_pictures[(kind, d, f)] = new PersonPicture(pic, minX, minY);
    }

    // ---------------------------------------------------------------- spawning

    private readonly Dictionary<Mod, NpcType> s_types = new();
    private readonly Dictionary<int, GameEvent> s_talk = new();
    private int s_spawned;   // people put so far: each one's number

    /// <summary>
    /// Puts one of the game's people at a world position (the top left of his 16 x 16 body, his feet at y + 16), in
    /// the place Link is in (outdoors or a room), facing <paramref name="facing"/>; null if no sprite slot is free.
    /// </summary>
    internal Person Spawn(System.Reflection.Assembly by, PersonId kind, int x, int y, Facing facing)
    {
        var mod = ModLoader.OwnerOf(by) ?? throw new InvalidOperationException("Game.Actors.Spawn of a person is for mods");
        if (!s_types.TryGetValue(mod, out var type))
        {
            s_types[mod] = type = new NpcType();
            ModSpriteRunner.Instance.Register(mod, type);
        }
        if (type.Spawn(x, y) is not { } s) return null;
        var st = s.Data<State>();
        (st.Number, st.Kind, st.Facing, st.HomeX, st.HomeY) = (++s_spawned, (int)kind, (int)facing, x, y);
        s_talk.Remove(s.Slot);
        return new Person(s.Slot);
    }

    /// <summary>A person with a look of one's own, as <see cref="Spawn(System.Reflection.Assembly, PersonId, int, int, Facing)"/>.</summary>
    internal Person Spawn(System.Reflection.Assembly by, PersonLook look, int x, int y, Facing facing)
    {
        ArgumentNullException.ThrowIfNull(look);
        var p = Spawn(by, PersonId.Sahasrahla, x, y, facing);
        if (p != null) p.S.OwnLook = look.Number;
        return p;
    }

    /// <summary>The people of the game the mods have put, there now.</summary>
    internal IEnumerable<Person> All => Game.Actors.Sprites.Where(s => s.ModType is NpcType).Select(s => new Person(s.Slot));

    internal GameEvent TalkOf(int slot) => s_talk.TryGetValue(slot, out var e) ? e : s_talk[slot] = new GameEvent("Person.Talked");

    internal Facing Toward(int fx, int fy, int tx, int ty)
    {
        int dx = tx - fx, dy = ty - fy;
        return Math.Abs(dx) > Math.Abs(dy) ? (dx < 0 ? Facing.Left : Facing.Right) : (dy < 0 ? Facing.Up : Facing.Down);
    }

    /// <summary>A person's state (kept with save states).</summary>
    public sealed class State
    {
        public int Number, Kind, Facing = (int)Api.Facing.Down, Move, HomeX, HomeY, ToX, ToY, Radius = 48, Timer, Step, OwnLook;
        public float Speed = 0.75f, Fx, Fy;
        public bool Walking, LookAtLink, Solid = true, Hop;
    }

    /// <summary>The engine's sprite type behind the people (one per mod that puts them).</summary>
    public sealed class NpcType : ModSpriteType
    {
        public override string Id => "GameNpc";   // (kept: the name in the mods' saves)
        public override int Health => 255;
        public override int ContactDamage => 0;
        public override bool StaysOffScreen => true;
        public override bool Untouchable => true;
        public override void OnSpawn(Sprite s) => s.Health = 255;

        public override void Update(Sprite s)
        {
            var st = s.Data<State>();
            st.Step++;
            if (st.Move == (int)PersonMove.Wander && !st.Walking && --st.Timer <= 0)
            {
                // a few steps somewhere near home, then a rest
                int dir = Game.Random.Next(4);
                int len = Game.Random.Next(16, 40);
                (int dx, int dy) = dir switch { 0 => (0, -len), 1 => (0, len), 2 => (-len, 0), _ => (len, 0) };
                int tx = Math.Clamp(s.X + dx, st.HomeX - st.Radius, st.HomeX + st.Radius), ty = Math.Clamp(s.Y + dy, st.HomeY - st.Radius, st.HomeY + st.Radius);
                (st.ToX, st.ToY, st.Walking) = (tx, ty, true);
                st.Timer = Game.Random.Next(60, 180);
            }
            if (st.Walking)
            {
                int dx = st.ToX - s.X, dy = st.ToY - s.Y;
                if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1)
                {
                    s.X = st.ToX; s.Y = st.ToY; st.Walking = false; st.Fx = st.Fy = 0;
                    if (st.Move == (int)PersonMove.WalkTo) st.Move = (int)PersonMove.Still;
                }
                else
                {
                    // one axis at a time, as the game's people walk; a wall ends the walk
                    bool alongX = Math.Abs(dx) >= Math.Abs(dy);
                    st.Facing = (int)(alongX ? (dx < 0 ? Facing.Left : Facing.Right) : (dy < 0 ? Facing.Up : Facing.Down));
                    int ox = s.X, oy = s.Y;
                    if (alongX) { st.Fx += Math.Sign(dx) * st.Speed; int m = (int)st.Fx; st.Fx -= m; s.X += Math.Clamp(m, -Math.Abs(dx), Math.Abs(dx)); }
                    else { st.Fy += Math.Sign(dy) * st.Speed; int m = (int)st.Fy; st.Fy -= m; s.Y += Math.Clamp(m, -Math.Abs(dy), Math.Abs(dy)); }
                    if (s.TouchesWall()) { s.X = ox; s.Y = oy; st.Walking = false; if (st.Move == (int)PersonMove.WalkTo) st.Move = (int)PersonMove.Still; }
                }
            }
            else if (st.LookAtLink && Math.Abs(PlayerCharacter.Instance.X - s.X) < 48 && Math.Abs(PlayerCharacter.Instance.Y - s.Y) < 40)
                st.Facing = (int)Instance.Toward(s.X + 8, s.Y + 8, PlayerCharacter.Instance.X + 8, PlayerCharacter.Instance.Y + 12);
            s.Z = st.Hop && st.Step / 6 % 4 == 0 ? 3 : 0;
            if (st.Solid && !st.Walking)
            {
                int lx = PlayerCharacter.Instance.X - s.X, ly = PlayerCharacter.Instance.Y + 8 - (s.Y + 8);   // he stands in the way, as the game's people do
                if (Math.Abs(lx) < 14 && Math.Abs(ly) < 14)
                {
                    if (Math.Abs(lx) > Math.Abs(ly)) PlayerCharacter.Instance.X = s.X + (lx < 0 ? -14 : 14);
                    else PlayerCharacter.Instance.Y = s.Y + (ly < 0 ? -14 : 14);
                }
            }
            // A facing him: the mod's answer
            if (Instance.s_talk.TryGetValue(s.Slot, out var talk) && talk.HasHandlers && (Ram.filtered_joypad_L & 0x80) != 0 && WorldRegistry.Instance.IsPlaying && !GameCutscenes.Instance.IsRunning
                && Instance.Toward(PlayerCharacter.Instance.X + 8, PlayerCharacter.Instance.Y + 12, s.X + 8, s.Y + 8) == PlayerCharacter.Instance.Facing
                && Math.Abs(PlayerCharacter.Instance.X - s.X) < 20 && Math.Abs(PlayerCharacter.Instance.Y + 8 - (s.Y + 8)) < 22)
                talk.Raise();
        }

        public override void Draw(Sprite s)
        {
            var st = s.Data<State>();
            if (PersonLook.Of(st.OwnLook) is { } own)
            {
                int row = own.HasDirections ? st.Facing switch { (int)Api.Facing.Up => 1, (int)Api.Facing.Left => 2, (int)Api.Facing.Right => 3, _ => 0 } : 0;
                int f = st.Walking ? st.Step / 8 % own.FramesPerRow : 0;
                s.DrawShadow();
                GraphicsRegistry.Instance.DrawWorld(own.Image, row * own.FramesPerRow + f, s.X + (16 - own.FrameWidth) / 2, s.Y + 16 - own.FrameHeight - s.Z, 2);
                return;
            }
            var look = Instance.s_looks[(PersonId)st.Kind];
            int frame = look.Frames > 1 && (st.Walking ? st.Step / 8 % 2 == 1 : !look.Directional && st.Step / 24 % 2 == 1) ? 1 : 0;
            var (img, ox, oy) = Instance.Picture((PersonId)st.Kind, (Facing)st.Facing, frame);
            s.DrawShadow();
            GraphicsRegistry.Instance.DrawWorld(img, 0, s.X + ox, s.Y + oy - s.Z, 2);
        }
    }
}
