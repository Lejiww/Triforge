using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>overworld.c as other versions of the code have it (<see cref="CodeDifference"/>).</summary>
public static partial class Overworld
{
    // ---- CodeDifference.OverworldMusicByRules: no song list ($7F5B00), each place its own rules ----

    /// <summary>
    /// The music chosen by the version's rules (<see cref="CodeDifference.OverworldMusicByRules"/>), unless the layers
    /// above play the areas' song list (a mod gave the areas their songs: <see cref="IWorldRules.PlaysSongList"/>).
    /// </summary>
    internal static bool MusicByRules => (GameCode.Has(CodeDifference.OverworldMusicByRules) || GameHost.World.SongsByPlace) && !GameHost.World.PlaysSongList;

    /// <summary>
    /// port: an area's entry of the song list for a version that keeps none in RAM ($7F5B00 holds its font's offsets):
    /// read from the data's list as <see cref="Overworld_SetSongList"/> would copy it (the story's set, area 0x80 the
    /// woods' song) once a mod gave one, else the list its rules amount to (<see cref="SongListByRules"/>).
    /// </summary>
    internal static byte SongListOutsideRam(int i)
    {
        int step = GameHost.Story.WorldStep();
        bool noSword = GearStory.StorySword < 2;
        if (i == 0x80)
            return (byte)(step < 3 && noSword ? 5 : 2);
        int set = step >= 3 ? 3 : !noSword ? 2 : step < 2 ? 0 : 1;
        if (!GameHost.World.PlaysSongList)   // (the data's list is not this version's: none was given)
            return SongListByRules(set, i);
        return i < 64 ? Assets.GetAssetU8(Assets.kOwMusicSets_idx, set * 64 + i) : Assets.GetAssetU8(Assets.kOwMusicSets2_idx, i - 64);
    }

    /// <summary>
    /// The song list (song in the low nibble, ambient sound in the high one) that a version's rules amount to, at a
    /// story's set (0 the beginning's rain, 1 Zelda rescued, 2 the Master Sword drawn, 3 Agahnim beaten) for area
    /// <paramref name="area"/> (0x00-0x9F): the light world's song (Kakariko's 7 before Agahnim, the woods' 5 before
    /// the Master Sword, the rain's ambient at the beginning), the dark world's 9 (the dark woods', the pyramid's and
    /// the dark Death Mountain's 0x0D, its wind there). What a mod's list starts from on such a version.
    /// </summary>
    public static byte SongListByRules(int set, int area)
    {
        if (area < 0x40)
        {
            int rain = set == 0 ? 0x10 : 0;
            if (area == 0x18 && set < 3) return (byte)(rain | 7);
            if (area == 0x00) return (byte)(set < 2 ? rain | 5 : 0);
            return (byte)(rain | (set == 0 ? 3 : 2));
        }
        if (area < 0x80)
        {
            if (area == 0x43 || area == 0x45 || area == 0x47) return 0x9d;
            return (byte)(area == 0x40 || area == 0x5b ? 0x0d : 9);
        }
        return 2;
    }

    /// <summary>Kakariko (0x18) before Agahnim is beaten: its song is 7, and crossing its edge fades the music.</summary>
    private static bool IsKakarikoBeforeAgahnim(byte screen) => screen == 0x18 && (GameHost.Story.WorldStep() < 3 || GameHost.World.VillageSongStays);

    /// <summary>The dark Death Mountain's screens (their wind, ambient 9).</summary>
    internal static bool IsDarkDeathMountain(byte screen) => screen == 0x43 || screen == 0x45 || screen == 0x47;

    /// <summary>The overworld's song where it comes back to it: 7 in Kakariko before Agahnim, else 2.
    /// Japan 1.0: 02:C1B3 (Overworld_FinalizeEntryOntoScreen).</summary>
    internal static byte OverworldSongByRules() => (byte)(IsKakarikoBeforeAgahnim((byte)overworld_screen_index) ? 7 : 2);

    /// <summary>port: the song after an area's edge where the music faded out: the one that goes on with another recording, else the place's.</summary>
    internal static byte SongAfterEdge()
    {
        byte song = OpenWorld.SongGoesOn != 0 ? OpenWorld.SongGoesOn : OverworldSongByRules();
        OpenWorld.SongGoesOn = 0;
        return song;
    }

    /// <summary>The flute's arrival: the same song, the light world's screen of the dark one counted.
    /// Japan 1.0: 0A:B949.</summary>
    internal static byte FluteSongByRules() =>
        (byte)GameHost.World.SongAt(SongMoment.FluteArrival, IsKakarikoBeforeAgahnim((byte)(overworld_screen_index & 0xbf)) ? 7 : 2);   // port: mods

    /// <summary>Crossing a screen's edge: leaving 0x68 while song 0x0E plays brings song 9 back; Kakariko before
    /// Agahnim, left or entered, fades the music (no ambient, no moon pearl test). Japan 1.0: 02:A968.
    /// port: these rules ask for nothing where the song stays the same, but an MSU Deluxe pack has a recording of it for each
    /// place: where the next area's is another one, the song fades out there too and is asked for again.</summary>
    internal static void OverworldTransition_SongByRules(byte oldScreen, byte newScreen)
    {
        if (oldScreen == 0x68 && music_unk1 == 0x0e)
            music_control = 9;
        if (IsKakarikoBeforeAgahnim(oldScreen))
            music_control = 0xf1;
        if (IsKakarikoBeforeAgahnim(newScreen))
            music_control = 0xf1;
        if (music_control != 0)
            OpenWorld.SongGoesOn = 0;
        else if (music_unk1 != 0xf1)   // (fading already: Link crosses another edge before the song is back, what it is stays)
        {
            OpenWorld.SongGoesOn = music_unk1 is not 0 and < 0xf0 && !Audio.ZeldaIsPlayingMusicTrack(music_unk1) ? music_unk1 : (byte)0;
            if (OpenWorld.SongGoesOn != 0)
                music_control = 0xf1;
        }
    }

    /// <summary>A mosaic transition's start: the music fades except on a fixed list of screens (the woods, the
    /// pedestal, the castle's...) once the Master Sword is out. Japan 1.0: 02:AD6C.
    /// port: <paramref name="always"/>, the open world: Link walks over the woods' edge, no transition runs.</summary>
    internal static void MosaicTransition_FadeSongByRules(bool always = false)
    {
        byte sc = (byte)overworld_screen_index;
        if (submodule_index != 0x0d && sc == 0 && !always)
            return;
        if (sc == 0x2d || sc == 0x0f || sc == 0x81)
            return;
        if ((sc == 0x80 || sc == 0x11 || sc == 0x10 || sc == 0x02 || sc == 0x00) && (savegame_has_master_sword_flags & 0x40) != 0)
            return;
        if (GameHost.World.SongAt(SongMoment.AreaDissolving, 0xf1) is not 0 and var song)   // port: mods
            music_control = (byte)song;
    }

    /// <summary>A mosaic transition's end: song 2 (light world) or 9 (dark); in the woods 0x0D (dark), 5 before the
    /// Master Sword is drawn, else none; the pedestal's screen keeps its music (and from Japan 1.1 on the haunted
    /// grove's and 0x0F's: <see cref="CodeDifference.MosaicKeepsSongOnGroveAndFalls"/>). Japan 1.0: 02:B021.</summary>
    internal static void MosaicTransition_SongByRules()
    {
        byte sc = (byte)overworld_screen_index;
        if (sc == 0x80)
            return;
        if ((sc == 0x2a || sc == 0x0f) && GameCode.Has(CodeDifference.MosaicKeepsSongOnGroveAndFalls) && !GameHost.World.SongsByPlace)
            return;
        music_control = (byte)(sc < 0x40 ? 2 : 9);
        if ((sc & 0x3f) != 0)
            return;
        if (savegame_is_darkworld != 0)
            music_control = 0x0d;
        else if ((savegame_has_master_sword_flags & 0x40) != 0)
            music_control = music_unk1 == 0xf1 ? OpenWorld.SongGoesOn : (byte)0;   // port: the song goes on there, in the woods' recording
        else
            music_control = 5;
    }

    /// <summary>After the mirror: song 4 in the dark world without the moon pearl, 9 in the dark world, 7 in Kakariko
    /// before Agahnim, else 2; on the pyramid and the dark Death Mountain 0x0D (4 without the pearl), the mountain's
    /// wind there. Japan 1.0: 02:B1C1.</summary>
    private static void MirrorWarp_SongByRules()
    {
        byte sc = (byte)overworld_screen_index;
        bool pearl = GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0);
        if (savegame_is_darkworld != 0 && !pearl)
            music_control = 4;
        else if (sc >= 0x40)
            music_control = 9;
        else
            music_control = OverworldSongByRules();
        if (IsDarkDeathMountain(sc))
            sound_effect_ambient = 9;
        if (sc == 0x40 || IsDarkDeathMountain(sc))
            music_control = (byte)(pearl ? 0x0d : 4);
        music_control = (byte)GameHost.World.SongAt(SongMoment.MirrorArrival, music_control);   // port: mods
    }
}
