using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.RomData;

/// <summary>
/// A version of the game, known by its ROM's SHA-1 (the asset tool's ZELDA3_SHA1). <see cref="Layout"/> says where
/// everything is in it: a version with a layout can make the whole game's data; the others are known (named, their
/// language) but not yet laid out. Making another version playable is giving it its layout (RomLayout).
/// </summary>
public sealed class RomVersion
{
    /// <summary>The asset tool's language code of its dialogue (us, de, fr, fr-c, en, es, pl, pt, redux, nl, sv).</summary>
    public string Language { get; init; }
    /// <summary>Its name, as the asset tool gives it.</summary>
    public string Name { get; init; }
    /// <summary>A short name for the player (region or translation).</summary>
    public string Label { get; init; }
    public string Sha1 { get; init; }
    /// <summary>Where everything is in it; null: this version cannot make the game's data yet.</summary>
    public RomLayout Layout { get; init; }

    public bool Supported => Layout != null;
}

public static class RomVersions
{
    /// <summary>Every ROM the asset tool knows (util.py, ZELDA3_SHA1).</summary>
    public static readonly IReadOnlyList<RomVersion> All = new[]
    {
        V("6D4F10A8B10E10DBE624CB23CF03B88BB8252973", "us", "Legend of Zelda, The - A Link to the Past (USA)", "USA", RomLayout.Us),
        V("2E62494967FB0AFDF5DA1635607F9641DF7C6559", "de", "Legend of Zelda, The - A Link to the Past (Germany)", "Germany", RomLayout.De),
        V("229364A1B92A05167CD38609B1AA98F7041987CC", "fr", "Legend of Zelda, The - A Link to the Past (France)", "France", RomLayout.Fr),
        V("C1C6C7F76FFF936C534FF11F87A54162FC0AA100", "fr-c", "Legend of Zelda, The - A Link to the Past (Canada)", "Canada (French)", RomLayout.Fc),
        V("7C073A222569B9B8E8CA5FCB5DFEC3B5E31DA895", "en", "Legend of Zelda, The - A Link to the Past (Europe)", "Europe", RomLayout.Eu),
        V("461FCBD700D1332009C0E85A7A136E2A8E4B111E", "es", "Spanish - https://www.romhacking.net/translations/2195/", "Spanish translation"),
        V("3C4D605EEFDA1D76F101965138F238476655B11D", "pl", "Polish - https://www.romhacking.net/translations/5760/", "Polish translation"),
        V("D0D09ED41F9C373FE6AFDCCAFBF0DA8C88D3D90D", "pt", "Portuguese - https://www.romhacking.net/translations/6530/", "Portuguese translation"),
        V("B2A07A59E64C498BC1B2F28728F9BF4014C8D582", "redux", "English Redux - https://www.romhacking.net/translations/6657/", "English Redux"),
        V("9325C22EB0A2A1F0017157C8B620BC3A605CEDE1", "redux", "English Redux - https://www.romhacking.net/hacks/2594/", "English Redux"),
        V("FA8ADFDBA2697C9A54D583A1284A22AC764C7637", "nl", "Dutch - https://www.romhacking.net/translations/1124/", "Dutch translation"),
        V("43CD3438469B2C3FE879EA2F410B3EF3CB3F1CA4", "sv", "Swedish - https://www.romhacking.net/translations/982/", "Swedish translation"),
        // not in the asset tool's list: the speedrunners' version (TASVideos: Zelda no Densetsu - Kamigami no Triforce
        // (J) (V1.0) [!], MD5 03A63945398191337E896E5771F77173, CRC32 3322EFFC); its code is the game's CodeRevision
        // jp10, its text its own (RomLayout.OwnText)
        V("E7E852F0159CE612E3911164878A9B08B3CB9060", "ja", "Zelda no Densetsu - Kamigami no Triforce (Japan) (Rev 0)", "Japan 1.0", RomLayout.Jp),
        V("52F470C80157F6843839C39E3BF52AFBB42FB957", "ja", "Zelda no Densetsu - Kamigami no Triforce (Japan) (Rev 1)", "Japan 1.1", RomLayout.Jp11),
        V("6D9FA9006C160A0C81DB913BCD0EA3E7CC249BC9", "ja", "Zelda no Densetsu - Kamigami no Triforce (Japan) (Rev 2)", "Japan 1.2", RomLayout.Jp12),
    };

    private static RomVersion V(string sha1, string lang, string name, string label, RomLayout layout = null) =>
        new() { Sha1 = sha1, Language = lang, Name = name, Label = label, Layout = layout };

    /// <summary>The version with that SHA-1, or null.</summary>
    public static RomVersion Find(string sha1) =>
        All.FirstOrDefault(v => string.Equals(v.Sha1, sha1, StringComparison.OrdinalIgnoreCase));
}
