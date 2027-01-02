using System;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

/// <summary>
/// The GD Editor's "Try it in the game" of an enemy (launch setting <c>--TF_TESTENEMY=type:variant:health</c> beside
/// <c>--TF_TESTHERE</c>): once Link is there, the place's own sprites are gone and this enemy alone stands before him, with the
/// attacks the editor wrote into the test's game data. Beaten, or left behind, it comes back; Link, beaten, gets his hearts
/// back and the fight begins anew. A boss is fought where the game has it (the editor asks for its room): it is the room's own,
/// with all that belongs to it, and comes once. <c>health</c>: what it has left to begin with, in percent (to see a later stage at once).
/// </summary>
internal static class EnemyTrial
{
    private static int s_type = -1, s_variant, s_health = 100, s_gone;
    private static Api.Sprite s_enemy;
    private static bool s_own;   // (the room's own boss: not made here, not made again)
    private static int s_fresh;   // (the frames until its health is lowered: its full health is first seen whole, HealthRunner)

    /// <summary>The enemy on trial; null: none there now.</summary>
    internal static Api.Sprite Enemy => s_enemy is { Exists: true } ? s_enemy : null;
    internal static bool On => s_type >= 0;

    /// <summary>Begun from the setting: null, or why it cannot be.</summary>
    internal static string Begin(string setting)
    {
        var p = (setting ?? "").Split(':');
        if (p.Length < 2 || !int.TryParse(p[0], out int type) || !int.TryParse(p[1], out int variant) || type is < 0 or > 0xF2) return $"the enemy to try is not understood ({setting})";
        if (variant > 0 && SpriteVariant.Find(variant)?.Base != (SpriteId)type) return "the enemy to try is missing from the test copy";
        (s_type, s_variant, s_gone, s_enemy) = (type, variant, 0, null);
        s_health = p.Length > 2 && int.TryParse(p[2], out int health) ? Math.Clamp(health, 1, 100) : 100;
        s_own = false;
        var there = player_is_indoors != 0 ? Game.Actors.Sprites.FirstOrDefault(s => s.Exists && s.GameType == (SpriteId)type && s.ModType == null) : null;
        if (there != null && variant == 0) { (s_enemy, s_own, s_fresh) = (there, true, 4); link_is_on_lower_level = link_is_on_lower_level_mirror = (byte)there.Floor; return null; }
        (int, int)? at = there == null ? null : (there.X, there.Y);
        EditorTest.LinkAlone(); Put(at);
        return null;
    }
    internal static void End() { s_type = -1; s_enemy = null; }

    private static void Put((int X, int Y)? where = null)
    {
        // five tiles before him, where it can stand; else on another side, else nearer
        var link = Game.Link;
        void Ready(Api.Sprite s)
        {
            if (where != null) return;
            foreach (int far in new[] { 80, 64, 48 })
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, -1), (0, 1) })
                    if (Enumerable.Range(3, far / 8 - 2).All(i => s.CanStandAt(link.X + dx * i * 8, link.Y + 8 + dy * i * 8))) { s.X = link.X + dx * far; s.Y = link.Y + 8 + dy * far; return; }
        }
        (int X, int Y) at = where ?? (link.X + 80, link.Y + 8); s_fresh = 4;
        if (s_type == (int)SpriteId.Blind) { dung_savegame_state_bits |= 0x2000; follower_indicator = 0; }   // (he comes only once the maiden was led into the light)
        var variant = s_variant > 0 ? SpriteVariant.Find(s_variant) : null;
        s_enemy = variant != null ? variant.Spawn(at.X, at.Y, Ready) : Game.Sprites[(SpriteId)s_type].Spawn(at.X, at.Y, s => { OwnGraphics.GivePlacedActor(s); Ready(s); });
    }

    /// <summary>After each of the game's frames.</summary>
    internal static void Frame()
    {
        if (!On) return;
        // Link is beaten: not the end of the test, but his hearts again and a breath
        if (main_module_index == 18 && submodule_index <= 1 && link_health_capacity > 0)
        {
            main_module_index = saved_module_for_menu; submodule_index = 0;
            link_health_current = link_health_capacity; countdown_for_blink = 120;
            if (!s_own) { Enemy?.Remove(); s_enemy = null; }
            s_gone = 0;
            return;
        }
        if (!Game.World.IsPlaying || submodule_index != 0) return;
        if (s_fresh > 0 && Enemy is { IsAlive: true } born && --s_fresh == 0 && s_health < 100) born.Health = Math.Max(1, born.MaxHealth * s_health / 100);
        if (Enemy is { } e && e.DistanceTo(Game.Link.X, Game.Link.Y) < 640) { s_gone = 0; return; }
        if (s_own || ++s_gone < 90) return;
        Enemy?.Remove(); s_gone = 0; Put();
    }
}
