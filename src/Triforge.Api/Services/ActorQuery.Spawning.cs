using System;
using System.Collections.Generic;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using G = Triforge.ZeldaGame.Sprite;

namespace Triforge.Api;

/// <summary>
/// The game's weapons, as their damage classes: what each does to an enemy depends on the enemy (the game's
/// table), e.g. a boomerang stuns most enemies, fire burns some, an arrow kills others at once.
/// </summary>
public enum Weapon
{
    Boomerang = 0, Beam = 1, Arrow = 6, Hookshot = 7, Bomb = 8, SilverArrow = 9, Powder = 10, FireRod = 11,
    IceRod = 12, Bombos = 13, Ether = 14, Quake = 15,
}

// Game.Actors: the mods' sprites, the game's people, the sprites put by a type's Spawn.
public sealed partial class ActorQuery
{
    /// <summary>
    /// Registers a kind of sprite owned by <paramref name="owner"/> (a mod's own goes through ModContext.RegisterSprite;
    /// an owner of one's own: a game data's people, of no loaded mod).
    /// </summary>
    public T Register<T>(Mod owner, T type) where T : ModSpriteType
    {
        Triforge.Api.ModSpriteRunner.Instance.Register(owner, type);
        return type;
    }

    /// <summary>
    /// Every sprite waits, the game's and the mods': drawn, but its own code does not run and it hurts nobody, as while Link
    /// holds up what he found. Link himself still plays: take his buttons away in Game.Events.Input.Read. False again once
    /// what needs it is over (it also ends when a game file starts or a state is loaded).
    /// </summary>
    public bool AreHeld { get => ModHost.Enemies.AllHeld; set => ModHost.Enemies.AllHeld = value; }

    /// <summary>The mods' sprites there now (alive, dying...).</summary>
    public ActorQuery<Sprite> ModSprites => Sprites.Where(s => s.ModType != null);

    /// <summary>Most mods' sprites at the same time (the game itself keeps its 16).</summary>
    public int MaxModSprites => ModSpriteRunner.Instance.MaxSlots;

    /// <summary>
    /// Puts one of the game's people at a world position (the top left of his 16 x 16 body), facing <paramref name="facing"/>:
    /// he looks and walks as the game draws him, anywhere; talk to him, move him, take him away (<see cref="Person"/>).
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public Person Spawn(PersonId kind, int x, int y, Facing facing = Facing.Down) =>
        GamePeople.Instance.Spawn(System.Reflection.Assembly.GetCallingAssembly(), kind, x, y, facing);

    /// <summary>
    /// Puts a person with a look of one's own at a world position (the top left of his 16 x 16 body), facing
    /// <paramref name="facing"/>: he walks, wanders, stands in Link's way and is talked to as the game's people
    /// (<see cref="Person"/>).
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public Person Spawn(PersonLook look, int x, int y, Facing facing = Facing.Down) =>
        GamePeople.Instance.Spawn(System.Reflection.Assembly.GetCallingAssembly(), look, x, y, facing);

    /// <summary>The game's people the mods have put, there now.</summary>
    public IEnumerable<Person> People => GamePeople.Instance.All;

    /// <summary>
    /// One of the game's sprite types (0x00-0xF2) put at a world position: in one of the game's 16 slots as the game
    /// does, or when they are all taken in an extra slot (as many as the mods' sprites, run by the game's own code and
    /// drawn with no OAM limit). Its slot, -1 when every slot is taken. (SpriteType.Spawn gives the sprite.)
    /// </summary>
    internal static int SpawnGameSprite(int type, int x, int y)
    {
        if (type < 0 || type > 0xf2)
            throw new ArgumentOutOfRangeException(nameof(type));
        // (a Swamola keeps its 32 segments in the game's tables of six: only slots 0-5 have room - the game's own
        // Swamolas are loaded there; past them its code reads beyond its tables)
        int k = type == 0xCF ? G.Sprite_SpawnDynamicallyEx(0, (byte)type, out _, 5) : G.Sprite_SpawnDynamically(0, (byte)type, out _);
        if (k < 0 && type == 0xCF) return -1;
        if (k < 0)
        {
            k = ModSpriteRunner.Instance.SpawnGame(type, x, y);
            if (k >= 0 && player_is_indoors == 0)
                sprite_N_word[k] = OwBigArea.Register(x, y, type, null);   // a mod's world: kept at its place
            return k;
        }
        G.Sprite_SetX(k, x);
        G.Sprite_SetY(k, y);
        sprite_floor[k] = link_is_on_lower_level;
        sprite_state[k] = 8;   // the game's own set-up for that type runs on the next frame
        if (player_is_indoors == 0)
            sprite_N_word[k] = OwBigArea.Register(x, y, type, null);   // a mod's world: kept at its place (0xFFFF elsewhere)
        return k;
    }
}
