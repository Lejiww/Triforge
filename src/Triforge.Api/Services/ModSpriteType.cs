namespace Triforge.Api;

/// <summary>
/// A kind of sprite added by a mod (an enemy, a boss, a person, an object). Derive from it, register one instance
/// with <see cref="ModContext.RegisterSprite"/>, then spawn sprites of it with <see cref="Spawn"/>.
/// The sprite gets the game's rules for everything it does not handle itself: weapons hurting it, recoil, death
/// animation, drops, falling in holes, disappearing when off screen or when Link leaves the area.
/// </summary>
public abstract class ModSpriteType
{
    /// <summary>Name of the type inside its mod (letters, digits, '_'). Its full id is "ModId.Id".</summary>
    public abstract string Id { get; }

    /// <summary>Health when spawned (the fighter sword takes 2, the master sword 4...).</summary>
    public virtual int Health => 4;

    /// <summary>
    /// Damage dealt to Link on contact, as the game's damage classes: 0 = none... 1 = half a heart (green soldier),
    /// 2 = one heart, 3 = two hearts, 4 = four hearts... Lowered by Link's mail like the game's enemies.
    /// </summary>
    public virtual int ContactDamage => 1;

    /// <summary>
    /// The game sprite type whose rules this one borrows: how much each weapon hurts it, what it drops, its hit
    /// box size. A blob (0x8F) by default; any type 0x00-0xD7 works, its own behavior and look are never used.
    /// A few game rules still follow the type itself: avoid the bosses' (Mothula and the like: a boss's death,
    /// a heart container), 0x13 / 0x26 (a front guard), 0x0D (a sword hit zaps Link), 0x53 / 0x54 / 0x92 / 0x4A
    /// (their own death). When the sprite dies its drop takes the slot: from then on it is the game's sprite.
    /// </summary>
    public virtual SpriteId RulesFrom => (SpriteId)0x8f;

    /// <summary>
    /// The game hit box shape instead of the borrowed type's: <see cref="Triforge.Api.HitBoxShape.Box16x16"/> on the body,
    /// <see cref="Triforge.Api.HitBoxShape.Box24x24"/> around it, <see cref="Triforge.Api.HitBoxShape.Box32x28"/> (a 32 x 32 picture drawn by
    /// Sprite.Draw), <see cref="Triforge.Api.HitBoxShape.Box48x48"/>. Null: keep it.
    /// </summary>
    public virtual HitBoxShape? HitBoxShape => null;

    /// <summary>
    /// True: the sprite stays when it is far off screen (a boss, a person waiting somewhere). False (default): it
    /// goes away like the game's enemies once well outside the view.
    /// </summary>
    public virtual bool StaysOffScreen => false;

    /// <summary>
    /// True: the game's weapons go through it (bombs, arrows, the boomerang, the hookshot, thrown things,
    /// the medallions: the game's sprite_ignore_projectile), for a thing lying on the ground rather than a monster.
    /// </summary>
    public virtual bool Untouchable => false;

    /// <summary>Called once when a sprite of this type appears.</summary>
    /// <summary>
    /// Puts a sprite of this type at a world position (the top left of its 16 x 16 body, like the game's sprites), on
    /// Link's floor; <paramref name="onReady"/> runs on it at once. Null when every extra slot is taken.
    /// </summary>
    public Sprite Spawn(int x, int y, System.Action<Sprite> onReady = null) => ActorTable.ModType(this).Spawn(x, y, onReady);

    /// <summary>Called once when a sprite of this type appears.</summary>
    public virtual void OnSpawn(Sprite sprite) { }

    /// <summary>
    /// Called every frame while the sprite is active and the game is not paused: its behavior. Call
    /// <see cref="Sprite.CheckContactWithLink"/> there for the game's rules of contact (Link's weapons hurting it, its
    /// touch hurting Link), or <see cref="Sprite.CheckHitByLink"/> for the first half only.
    /// </summary>
    public abstract void Update(Sprite sprite);

    /// <summary>Called every frame the sprite is active, even while the game is paused (menus, text): its look.</summary>
    public virtual void Draw(Sprite sprite) { }

    /// <summary>The mod that registered this type.</summary>
    public Mod Mod { get; internal set; }

    /// <summary>"ModId.TypeId".</summary>
    public string FullId => Mod == null ? Id : $"{Mod.Id}.{Id}";
}
