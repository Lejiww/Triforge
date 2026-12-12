using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Heart containers a mod lends Link while something holds (an amulet worn, a blessing...): added to his
/// hearts (new ones full), taken back when the mod sets them to 0, and never written into the game's own save - the
/// game file keeps only the hearts Link really earned, so removing the mod leaves him as the game made him. Several
/// mods' bonuses add up. The heart limit is lifted to make room for them (20 hearts plus the most lent), so a heart
/// container found while some are lent is never lost. Kept with save states (the engine's file data).
/// </summary>
internal sealed partial class LinkBonusHealth
{
    /// <summary>The one LinkBonusHealth (<c>Game</c> gives it).</summary>
    internal static readonly LinkBonusHealth Instance = new();

    private LinkBonusHealth() { }

    private readonly Dictionary<string, int> s_parts = new();
    private int s_applied;          // what is added to the health capacity now (eighths)
    private int s_heldHealth = -1;  // while the game writes the file: Link's health before the bonus was taken out

    /// <summary>All the hearts lent now, eighths of a heart.</summary>
    public int Total => s_applied;

    internal void Set(string key, int eighths)
    {
        eighths = Math.Max(0, eighths);
        if (eighths == 0) s_parts.Remove(key);
        else s_parts[key] = eighths;
        int want = s_parts.Values.Sum();
        if (want > 0 && LinkLimits.Instance.MaxHearts * 8 < 160 + want)
        {
            LinkLimits.Instance.MaxHearts = 20 + (want + 7) / 8;   // room above the game's 20 hearts
            if (!ExtStats.On && main_module_index >= 0x05)
            {
                ExtStats.On = true;   // a game file is played: its counters go through the lifted limits from now
                ExtStats.FromGame();
                ExtStats.Push();
            }
        }
        Apply();
    }

    internal int Of(string key) => s_parts.TryGetValue(key, out int v) ? v : 0;

    /// <summary>Brings the capacity to the hearts earned plus those lent (before each frame and on each change).</summary>
    internal void Apply()
    {
        int want = s_parts.Values.Sum();
        if (want == s_applied || s_heldHealth >= 0 || main_module_index < 0x07)
            return;
        int before = PlayerCharacter.Instance.MaxHealth;
        PlayerCharacter.Instance.MaxHealth = before + want - s_applied;
        int real = PlayerCharacter.Instance.MaxHealth - before;
        s_applied += real;
        if (real > 0) PlayerCharacter.Instance.Heal(real);
        else if (PlayerCharacter.Instance.Health > PlayerCharacter.Instance.MaxHealth) PlayerCharacter.Instance.Health = PlayerCharacter.Instance.MaxHealth;
    }

    /// <summary>A game file loaded from its save: nothing lent (the mods lend again as they start).</summary>
    internal void FileStarted()
    {
        s_parts.Clear();
        s_applied = 0;
        s_heldHealth = -1;
    }

    // ---- save states: in the engine's file data at that moment, back with the state

    private sealed class Saved { public Dictionary<string, int> Parts { get; set; } public int Applied { get; set; } }

    internal void ToFileData() =>
        ModLoader.CoreFileData.Set("BonusHealth", new Saved { Parts = new Dictionary<string, int>(s_parts), Applied = s_applied });

    internal void FromFileData()
    {
        FileStarted();
        var s = ModLoader.CoreFileData.Get<Saved>("BonusHealth", null);
        if (s == null) return;
        foreach (var (k, v) in s.Parts ?? new()) s_parts[k] = v;
        s_applied = s.Applied;
    }

    // ---- the game writes the file played: the lent hearts out of it, back right after

    internal void Writing(bool before)
    {
        ModLoader.CoreFileData.Remove("BonusHealth");   // a save state's copy is never the game file's
        if (s_applied == 0) return;
        if (before)
        {
            s_heldHealth = PlayerCharacter.Instance.Health;
            PlayerCharacter.Instance.MaxHealth -= s_applied;
            if (PlayerCharacter.Instance.Health > PlayerCharacter.Instance.MaxHealth) PlayerCharacter.Instance.Health = PlayerCharacter.Instance.MaxHealth;
            if (ExtStats.On) ExtStats.Push();
        }
        else if (s_heldHealth >= 0)
        {
            PlayerCharacter.Instance.MaxHealth += s_applied;
            PlayerCharacter.Instance.Health = s_heldHealth;
            s_heldHealth = -1;
            if (ExtStats.On) ExtStats.Push();
        }
    }
}
