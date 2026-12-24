namespace Triforge.ZeldaGame;

/// <summary>The enemies and bosses: their health, damage, colors, behavior.</summary>
public interface IEnemyRules
{
    /// <summary>The sprites' health and touch damage bytes, the damage groups' damage by mail; null the game's.</summary>
    byte[] SpriteHealth { get; }
    byte[] SpriteBumpDamage { get; }
    byte[] PlayerDamages { get; }
    /// <summary>The sprites' speeds by type, in percent of the game's (0 and 100: the game's); null the game's.</summary>
    byte[] SpriteSpeeds { get; }
    /// <summary>The sprites' speeds by slot (a sprite of its own: a game data's variant), over their type's; 0 none; null none.</summary>
    byte[] SpriteSlotSpeeds { get; }

    /// <summary>Blind fights at once here.</summary>
    bool BlindFightsAtOnce();
    /// <summary>A heart container falls in the middle of the screen; in Link's place in that room (-1: none).</summary>
    bool HeartContainerMiddle { get; }
    int HeartContainerOnLinkRoom { get; }
    bool ArrghusOnGround { get; }
    /// <summary>Trinexx's ice breath leaves the floor as it was (no ice tiles).</summary>
    bool TrinexxNoIceFloor { get; }
    /// <summary>Mothula sends no spikes here.</summary>
    bool MothulaHasNoSpikes();
    /// <summary>The sprite type whose wounds the sprites of type <paramref name="type"/> take (what each blow does to
    /// them); the type itself: the game's.</summary>
    int HurtLike(int type);
    /// <summary>The unused sprite 0xB8 is a green eyegore that copies Link's steps, wherever it is, and the eyegores never
    /// do (the game: every eyegore of four rooms does).</summary>
    bool CopyingEyegores { get; }
    /// <summary>The terrorpins walk at random (the game's draw is lost at once: they always turn to Link).</summary>
    bool TerrorpinsWander { get; }
    /// <summary>A kodongo gives up (it is gone) once 32 walls have stopped it (the game's looks for a way out for ever).</summary>
    bool KodongosGiveUp { get; }
    /// <summary>The message the rabbit of the haunted grove stops Link with before it runs away; 0: it says nothing, and
    /// runs away once the flute boy's animals do (the game's).</summary>
    int GroveRabbitSays { get; }
    /// <summary>How many eyes Moldorm has (the game's 2).</summary>
    int MoldormEyes { get; }
    /// <summary>Vitreous's small eyes hold nothing (the game: what the room before left in their slots, a key maybe).</summary>
    bool VitreousEyesEmpty { get; }
    /// <summary>Where the flying tiles of the tile rooms come from (each x, then each y, in the room's quarter), null the game's 22.</summary>
    byte[] FlyingTiles { get; }
    /// <summary>Sprite k goes through water as on the floor.</summary>
    bool Wades(int k);
    /// <summary>The room palette (header byte 1) whose sprite colors a room with palette <paramref name="palette"/> takes, -1 its own.</summary>
    int PalettesFrom(int palette);
    /// <summary>The palette rows of Trinexx's shell (its flashes; the game's 4) and of Kholdstare's (its fading; -1 the game's).</summary>
    int TrinexxShellRow { get; }
    int KholdstareShellRow { get; }

    /// <summary>
    /// Sprite k's own graphics (its sheets and colors as where it lives), drawn by the PPU in place of the video
    /// memory's for its OAM entries (an edited game data's sprite put where its sheets are not loaded); null: none.
    /// </summary>
    Triforge.Snes.Ppu.AreaBank OwnBank(int k);

    /// <summary>Some sprite has colors of its own (<see cref="ColorsOf"/>).</summary>
    bool HasSpriteColors { get; }
    /// <summary>The colors sprite k draws in, by sprite palette (0-7; each by color index 1-15, BGR555 | 0x8000 to
    /// replace the palette's; null: the palette's); null: none.</summary>
    ushort[][] ColorsOf(int k);

    /// <summary>Sprite k is about to lose <paramref name="damage"/> health: the amount it loses (0: none).</summary>
    byte DamageTo(int k, byte damage);
    /// <summary>An active game sprite's behavior this frame: true when another one ran instead of the game's.</summary>
    bool RunsOwnBehavior(int k);
    /// <summary>Sprite k has run its frame; its OAM entries this frame are oamBytes bytes from oamStart (a mod's look may take their place).</summary>
    void SpriteDrawn(int k, int oamStart, int oamBytes);
    /// <summary>Sprite k's size for its hit box, in thousandths (1000: the game's box, Sprite_SetupHitBox and
    /// Sprite_SetupHitBox00 as the C).</summary>
    int HitBoxScale(int k);
    /// <summary>A game sprite starts (state 8): before its prep (where it was put, still), then after it.</summary>
    void SpriteStarts(int k, bool prepared);
    /// <summary>A game sprite is about to start (its prep): true when it is taken away.</summary>
    bool IsRemoved(int k);
    /// <summary>Sprite k was hit: the game's damage class (0 boomerang, 1-5 the sword, 6 arrow ... 15 Quake), whether Link swung the hammer and whether it was something thrown.</summary>
    void OnSpriteHit(int k, int damageClass, bool hammer, bool thrown);
    /// <summary>Active sprite k has lost sight of Link this frame: it looks for him somewhere else and cannot touch him (LostLink).</summary>
    bool LosesLink(int k);
    /// <summary>What guarded sprite k was taken from it: a soldier's shield (he parries no more, and is drawn without it), a mini helmasaur's mask.</summary>
    bool IsUnguarded(int k);
    /// <summary>Link's sword and hammer go through sprite k this frame, as while he is in the air.</summary>
    bool IsUntouchable(int k);
    /// <summary>Lever k is pulled from afar (a mod): it goes through its movement and leaves Link where he is.</summary>
    bool IsPulledFromAfar(int k);
    /// <summary>Every sprite waits this frame: drawn, its own code not run (as while Link holds an item up).</summary>
    bool AllHeld { get; }
    /// <summary>A sprite kept by OwBigArea comes back (Link came near its place): its type's full id, x, y; the slot it took or -1.</summary>
    int RespawnSprite(string type, int x, int y);
}

/// <summary>Link himself: what hurts him, whether he is drawn.</summary>
public interface IPlayerHost
{
    /// <summary>The game does not draw Link (he is drawn another way).</summary>
    bool LinkHidden { get; }
    /// <summary>The body pose Link is drawn in, in place of the one the game chooses: its row of the game's poses (kPlayerOam_Main,
    /// as yt in LinkOam_Main) times 256, plus its step; -1: the game's.</summary>
    int LinkPose { get; }
    /// <summary>Link is about to lose <paramref name="damage"/> health (eighths of a heart): the amount he loses (0: none), null the game's.</summary>
    byte? DamageToLink(byte damage);
    /// <summary>Sprite k just pushed Link back (link_actual_vel_x / y / z set): they may be changed.</summary>
    void OnLinkRecoil(int k);
    /// <summary>Link comes out of a pit he fell in: the health he loses (eighths of a heart; the game's given).</summary>
    byte DamageFromFall(byte game);
    /// <summary>Link has just died with a fairy in bottle <paramref name="bottle"/> (0-3): she brings him back to life. The game: always.</summary>
    bool FairyRevives(int bottle);
    /// <summary>Link's shield just stopped projectile k.</summary>
    void OnShieldStopped(int k);
}
