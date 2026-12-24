using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port addition (the options' "Hair color", <see cref="Config.LinkHairColor"/>): Link's hair in the color the player
/// chose. His hair is one color, the 8th of his palette (the 15 colors of kPalette_ArmorAndGloves loaded at CGRAM
/// 0xF1, the file select's at 0x81 + 0x20 per file): the green, blue and red mails' only, the bunny's and the
/// electrocuted Link's have other things there. A Link of other graphics (a .zspr, a mod's sprite) has other colors
/// there too: his hair is left as it is. Without the port's additions, or with no color chosen, nothing changes.
/// </summary>
public static class LinkHair
{
    /// <summary>The hair's place in a mail's 15 colors (CGRAM 0xF8 in the game).</summary>
    public const int kHairColor = 7;

    private const int kMails = 3;   // green, blue, red; then the bunny's and the electrocuted Link's

    // The game's own hair color of each mail, taken from the game's data before any other Link's graphics.
    private static readonly ushort[] s_original = new ushort[kMails];
    private static bool s_known;

    // The palette places that hold Link's hair now (main_palette_buffer index): its mail, the color put there.
    private static readonly Dictionary<int, (int Mail, ushort Color)> s_slots = new();

    /// <summary>The game's own hair color of a mail (0 green, 1 blue, 2 red), BGR555; 0 before the game's data is loaded.</summary>
    public static ushort Original(int mail) => (uint)mail < kMails ? s_original[mail] : (ushort)0;

    /// <summary>After the game's data loaded (Assets.LoadAssets, before Link's graphics may replace his palettes).</summary>
    public static void RememberOriginal()
    {
        for (int m = 0; m < kMails; m++)
            s_original[m] = (ushort)(Assets.GetAssetU16(Assets.kPalette_ArmorAndGloves_idx, m * 15 + kHairColor) & 0x7fff);
        s_known = true;
        s_slots.Clear();
    }

    /// <summary>Link's look is the game's own for that mail (not a .zspr's or a mod's sprite's): his hair can take the color chosen.</summary>
    public static bool IsGameLook(int mail) => s_known && (uint)mail < kMails &&
        (Assets.GetAssetU16(Assets.kPalette_ArmorAndGloves_idx, mail * 15 + kHairColor) & 0x7fff) == s_original[mail];

    // The color the hair of that mail is drawn with: the chosen one, else the game's. -1: not Link's own hair (the
    // bunny's, the electrocuted Link's, another Link's graphics).
    private static int Wanted(int mail)
    {
        if (!IsGameLook(mail))
            return -1;
        int c = Config.Instance?.LinkHairColor ?? -1;
        return GameHost.PortAdditions && c >= 0 ? c & 0x7fff : s_original[mail];
    }

    /// <summary>
    /// The game loaded a mail's palette with the hair at <paramref name="index"/> of the palette buffers
    /// (Palette_Load_LinkArmorAndGloves, LoadGearPalettes, Palette_LoadForFileSelect_Armor).
    /// </summary>
    public static void Loaded(int index, int mail, bool shownOnly = false)
    {
        if (shownOnly)
        {
            // (a map opening: the colors Link comes back with are not touched)
            if (Wanted(mail) is >= 0 and var shown)
                main_palette_buffer[index] = (ushort)shown;
            return;
        }
        if (index == 0xf8)
            s_slots.Clear();   // in the game: the file select's places hold other colors from now on
        int want = Wanted(mail);
        if (want < 0)
        {
            s_slots.Remove(index);
            return;
        }
        Put(index, (ushort)want);
        s_slots[index] = (mail, (ushort)want);
    }

    /// <summary>The chosen color changed: the places still holding Link's hair take it at once.</summary>
    public static void Refresh()
    {
        List<int> gone = null;
        bool changed = false;
        foreach (var (index, slot) in s_slots)
        {
            int want = Wanted(slot.Mail);
            if (want < 0 || main_palette_buffer[index] != slot.Color || aux_palette_buffer[index] != slot.Color)
            {
                (gone ??= new()).Add(index);   // the game put other colors there since
                continue;
            }
            if (want == slot.Color)
                continue;
            Put(index, (ushort)want);
            changed = true;
        }
        if (gone != null)
            foreach (int i in gone)
                s_slots.Remove(i);
        if (changed)
        {
            foreach (int i in new List<int>(s_slots.Keys))
                s_slots[i] = (s_slots[i].Mail, main_palette_buffer[i]);
            flag_update_cgram_in_nmi++;
        }
    }

    /// <summary>
    /// A saved state was loaded: its palettes hold the hair as it was then. Link's hair (in the game, his mail's
    /// colors in place) gets the color chosen now.
    /// </summary>
    public static void AfterStateLoad()
    {
        s_slots.Clear();
        if (!s_known || main_module_index is not (7 or 9 or 11 or 14) || link_is_bunny != 0 || link_armor >= kMails)
            return;
        ushort now = main_palette_buffer[0xf8];
        int chosen = Config.Instance?.LinkHairColor ?? -1;
        if (now != s_original[link_armor] && (chosen < 0 || now != (chosen & 0x7fff)))
            return;   // another color there (an effect of the game, an older choice): left as it is
        s_slots[0xf8] = (link_armor, now);
        Refresh();
    }

    private static void Put(int index, ushort color)
    {
        if (main_palette_buffer[index] == color && aux_palette_buffer[index] == color)
            return;
        main_palette_buffer[index] = color;
        aux_palette_buffer[index] = color;
    }
}
