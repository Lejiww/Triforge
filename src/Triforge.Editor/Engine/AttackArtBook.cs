using Triforge.Api;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Engine;

/// <summary>One picture to draw: RGBA 0xAABBGGRR, mirrored or not, the way it looks as the game counts it, and where its middle is from its body's.</summary>
internal sealed record AttackPicture(uint[] Pixels, int Width, int Height, bool Mirrored = false, int Direction = 0, double OffX = 0, double OffY = 0);

/// <summary>
/// The pictures of a tried attack: the enemy, Link, and the game's own shots. They are read from the player's own game as it runs here; none of
/// them is kept with the editor. Loaded once for each enemy, shared by the big picture and the small ones.
/// </summary>
internal sealed class AttackArtBook
{
    internal IReadOnlyDictionary<Facing, AttackPicture[]> Enemy { get; private set; }
    internal static IReadOnlyDictionary<string, AttackPicture[]> Link { get; private set; }
    internal static readonly Dictionary<int, AttackPicture> Shots = new();
    private static readonly HashSet<int> s_asked = new();
    private static Task s_common;
    /// <summary>Something was loaded: to draw again.</summary>
    internal static event Action Loaded;

    private readonly int _type; private readonly int[] _colors;
    private Task _load;
    internal AttackArtBook(int type, int[] colors) { _type = type; _colors = colors; }

    internal Task Load() => _load ??= LoadNow();
    private async Task LoadNow()
    {
        try
        {
            await (s_common ??= LoadCommon());
            Enemy = await GameEngine.Run(() =>
            {
                var reference = SpritePlacementArt.Reference((SpriteId)_type);
                var (bx, by, bw, bh) = ZeldaGame.Sprite.GameHitBox(ZeldaGame.Sprite.kSpriteInit_Flags4[_type]);
                AttackPicture Placed(SpriteFrame f, AttackPicture p) => p with { OffX = f.Width / 2.0 - f.OriginX - bx - bw / 2, OffY = f.Height / 2.0 - f.OriginY - by - bh / 2 };
                return Enum.GetValues<Facing>().ToDictionary(f => f, f =>
                {
                    var frames = reference?.Pictures.Walking(f)?.ToArray() ?? Array.Empty<SpriteFrame>();
                    if (frames.Length == 0 && reference?.Frame is { } first) frames = new[] { first };
                    return frames.Select(frame =>
                    {
                        if (_colors == null) return Placed(frame, Of(frame));
                        var colors = frame.Colours.ToArray(); int row = SpritePlacementArt.PaletteOf((SpriteId)_type, frame);
                        for (int i = 0; i < Math.Min(15, _colors.Length); i++) if (_colors[i] >= 0 && row * 16 + i + 1 < colors.Length) colors[row * 16 + i + 1] = (ushort)_colors[i];
                        return Placed(frame, Of(frame) with { Pixels = EnemySkinLook.Recolor(frame, colors).GetPixels() });
                    }).ToArray();
                });
            });
        }
        catch (Exception e) { GameEngine.Note("attack pictures: " + e.Message); }
        Loaded?.Invoke();
    }

    private static AttackPicture Of(SpriteFrame f) => new(f.Image.GetPixels(), f.Width, f.Height, f.Mirrored, f.Direction);

    private static async Task LoadCommon()
    {
        AttackRehearsal.Known = await GameEngine.Run(Measure);
        if (GameEngine.DataPath == null) return;
        var poses = await LinkModel.Load(new GameDataFile(GameEngine.DataPath), null).CapturePoses();
        Link = poses.ToDictionary(p => p.Name.ToLowerInvariant(), p => p.Frames.Select(f => new AttackPicture(f.Pixels, f.Width, f.Height)).ToArray());
    }

    // the size and the damage of the game's own shots, as it makes them (the fireball and the bone are made ready by Shot)
    private static Dictionary<int, NativeShot> Measure()
    {
        var known = new Dictionary<int, NativeShot>();
        foreach (var (id, _) in EventCombat.Shots)
        {
            int type = id == -1 ? (int)EnemyId.FireballZora : id == -2 ? (int)EnemyId.Stalfos : id;
            if (type < 0 || type >= ZeldaGame.Sprite.kSpriteInit_Flags4.Length) continue;
            int shape = id == -1 ? 0x54 : id == -2 ? 0x14 : ZeldaGame.Sprite.kSpriteInit_Flags4[type];
            int group = (id == -2 ? 32 : EnemyRules.Bump?[type] ?? ZeldaGame.Sprite.kSpriteInit_BumpDamage[type]) & 15;
            if (group > 9) continue;
            var (_, _, w, h) = ZeldaGame.Sprite.GameHitBox(shape);
            known[id] = new NativeShot(Math.Max(1, (w + h) / 4), Game.Rules.Enemies[group, MailColor.Green], Game.Rules.Enemies[group, MailColor.Blue], Game.Rules.Enemies[group, MailColor.Red]);
        }
        return known;
    }

    /// <summary>The picture of one of the game's own shots, asked for; <see cref="Loaded"/> says when it is there.</summary>
    internal static async void AskShot(int id)
    {
        if (id is -2 or -3 || !s_asked.Add(id)) return;   // (the bone, and Triforge's own shots, have a picture already)
        try
        {
            var frame = await GameEngine.Run(() =>
            {
                var type = id == -1 ? SpriteId.FireballZora : (SpriteId)id;
                var direct = SpritePlacementArt.Reference(type)?.Frame;
                if (direct != null && direct.Width <= 32 && direct.Height <= 32) return Of(direct);
                // the ones only another figure brings along, with its set of pictures
                SpriteId? parent = type switch
                {
                    SpriteId.Arrow => SpriteId.BlueArcher, SpriteId.OctorokRock => SpriteId.Octorok, SpriteId.Cannonball => SpriteId.CannonTrooper,
                    SpriteId.HelmasaurFireball => SpriteId.HelmasaurKing, SpriteId.KodongoFire => SpriteId.Kodongo, SpriteId.MothulaBeam => SpriteId.Mothula,
                    SpriteId.FallingIce => SpriteId.Kholdstare, SpriteId.AgahnimBalls => SpriteId.Agahnim, SpriteId.VitreousLightning => SpriteId.Vitreous, _ => null,
                };
                if (parent == null) return null;
                var source = Game.Sprites[parent.Value].Pictures; var shots = Game.Sprites[type].Pictures;
                shots = source.Room is RoomId r ? shots.InRoom((int)r) : source.Area is AreaId a ? shots.In(a) : shots;
                var picture = SpritePlacementArt.FirstVisible(shots, type);
                return picture != null && picture.Width <= 32 && picture.Height <= 32 ? Of(picture) : null;
            });
            if (frame != null) Shots[id] = frame;
        }
        catch (Exception e) { GameEngine.Note("attack picture " + id + ": " + e.Message); }
        Loaded?.Invoke();
    }
}
