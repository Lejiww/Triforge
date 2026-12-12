using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Link wears a lesser sword, shield or armor than the best he owns (an armory: the fighter's sword
/// forged to five stars rather than the master sword). The game plays with the one worn (its look, damage, beams,
/// what the shield stops), while everything the story checks - Agahnim's barrier, the tablets, the webs, the smiths,
/// people's words, the shops, the music - looks at the best owned, so the player is never stuck; and the game's save
/// keeps the best owned (the one worn is out of it while the game writes the file). When the game itself gives a
/// better piece (or the smiths take the sword), he wears that one. Kept with save states; a game file starts with
/// its best (a mod puts its choice on again when the file starts).
/// </summary>
internal sealed partial class LinkWornGear
{
    /// <summary>The one LinkWornGear (<c>Game</c> gives it).</summary>
    internal static readonly LinkWornGear Instance = new();

    private LinkWornGear() { }

    // per piece (0 sword, 1 shield, 2 armor): the best owned while a lesser one is worn (-1: none), the one worn
    private readonly int[] s_real = { -1, -1, -1 }, s_worn = { -1, -1, -1 };
    private bool s_writing;

    private int Index(Equipment e) => e switch
    {
        Equipment.Sword => 0, Equipment.Shield => 1, Equipment.Armor => 2,
        _ => throw new ArgumentException("only the sword, the shield and the armor can be worn by choice"),
    };

    private int Ram(int i) => i switch { 0 => link_sword_type, 1 => link_shield_type, _ => link_armor };

    private void SetRam(int i, int v)
    {
        switch (i)
        {
            case 0: link_sword_type = (byte)v; break;
            case 1: link_shield_type = (byte)v; break;
            default: link_armor = (byte)v; break;
        }
    }

    private void Publish()
    {
        ModHost.Items.RealSword = s_real[0];
        ModHost.Items.RealShield = s_real[1];
        ModHost.Items.RealArmor = s_real[2];
    }

    /// <summary>The best piece owned (what the save keeps).</summary>
    internal int Owned(Equipment e) { int i = Index(e); return s_real[i] >= 0 ? s_real[i] : Ram(i); }

    /// <summary>Wears that level (0 none .. the best owned); false when he does not own it or cannot change now.</summary>
    internal bool Wear(Equipment e, int level)
    {
        int i = Index(e);
        int best = Owned(e);
        if (best == 0xff || level < (i == 2 ? 0 : 1) || level > best || main_module_index < 0x07) return false;
        if (level == Ram(i)) return true;
        if (level == best) { s_real[i] = -1; s_worn[i] = -1; }
        else { s_real[i] = best; s_worn[i] = level; }
        SetRam(i, level);
        Publish();
        Refresh(i);
        return true;
    }

    // the game's own refresh when it gives a sword / shield (ItemReceipt) and its armor colors
    private void Refresh(int i)
    {
        switch (i)
        {
            case 0: LoadGfx.DecompressSwordGraphics(); LoadGfx.Palette_Load_Sword(); break;
            case 1: LoadGfx.DecompressShieldGraphics(); LoadGfx.Palette_Load_Shield(); break;
            default: LoadGfx.Palette_Load_LinkArmorAndGloves(); flag_update_cgram_in_nmi++; break;
        }
    }

    /// <summary>Before each frame: did the game change a piece worn by choice? A better one given, the sword left
    /// with the smiths: he wears that. The one worn lost (a like like ate the shield): his best again.</summary>
    internal void BeforeFrame()
    {
        for (int i = 0; i < 3; i++)
        {
            if (s_real[i] < 0 || s_writing) continue;
            int v = Ram(i);
            if (v == s_worn[i]) continue;
            int was = s_worn[i];
            if (v == 0xff || v > s_real[i]) { s_real[i] = -1; s_worn[i] = -1; }
            else
            {
                SetRam(i, s_real[i]);   // the lesser piece is gone: the best one on
                s_real[i] = -1; s_worn[i] = -1;
                Refresh(i);
            }
            Publish();
            EventHub.Instance.Player.GearChanged.Raise(new GearArgs { Equipment = i switch { 0 => Equipment.Sword, 1 => Equipment.Shield, _ => Equipment.Armor },
                                                           Previous = was, Current = Ram(i), Lost = v != 0xff && v < was });
        }
    }

    internal void FileStarted()
    {
        for (int i = 0; i < 3; i++) s_real[i] = s_worn[i] = -1;
        s_writing = false;
        Publish();
    }

    // ---- save states

    private sealed class Saved { public int[] Real { get; set; } public int[] Worn { get; set; } }

    internal void ToFileData() =>
        ModLoader.CoreFileData.Set("WornGear", new Saved { Real = (int[])s_real.Clone(), Worn = (int[])s_worn.Clone() });

    internal void FromFileData()
    {
        FileStarted();
        var s = ModLoader.CoreFileData.Get<Saved>("WornGear", null);
        if (s?.Real is not { Length: 3 } || s.Worn is not { Length: 3 }) return;
        s.Real.CopyTo(s_real, 0);
        s.Worn.CopyTo(s_worn, 0);
        Publish();
    }

    // ---- the game writes the file played: the best owned into it

    internal void Writing(bool before)
    {
        ModLoader.CoreFileData.Remove("WornGear");
        for (int i = 0; i < 3; i++)
            if (s_real[i] >= 0) SetRam(i, before ? s_real[i] : s_worn[i]);
        s_writing = before;
    }
}
