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
    /// <summary>Sprite k was hit: the game's damage class (0 boomerang, 1-5 the sword, 6 arrow ... 15 Quake) and whether Link swung the hammer.</summary>
    void OnSpriteHit(int k, int damageClass, bool hammer);
    /// <summary>A sprite kept by OwBigArea comes back (Link came near its place): its type's full id, x, y; the slot it took or -1.</summary>
    int RespawnSprite(string type, int x, int y);
}

/// <summary>Link himself: what hurts him, whether he is drawn.</summary>
public interface IPlayerHost
{
    /// <summary>The game does not draw Link (he is drawn another way).</summary>
    bool LinkHidden { get; }
    /// <summary>Link is about to lose <paramref name="damage"/> health (eighths of a heart): the amount he loses (0: none), null the game's.</summary>
    byte? DamageToLink(byte damage);
    /// <summary>Sprite k just pushed Link back (link_actual_vel_x / y / z set): they may be changed.</summary>
    void OnLinkRecoil(int k);
}
