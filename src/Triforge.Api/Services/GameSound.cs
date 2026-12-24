using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>How a music pack changes tracks (<see cref="GameSound.SetMusicPackTransition"/>).</summary>
public enum MusicTransition
{
    /// <summary>The new track at once (the game's way).</summary>
    Cut,
    /// <summary>The old track fades out while the new one fades in.</summary>
    Crossfade,
    /// <summary>The old track fades out, then the new one fades in.</summary>
    FadeOutIn,
    /// <summary>The old track stops, the new one fades in.</summary>
    FadeIn,
}

/// <summary>The game's sound effects and music, and the mods' sounds.</summary>
public sealed partial class GameSound
{
    /// <summary>The one GameSound (<c>Game</c> gives it).</summary>
    internal static readonly GameSound Instance = new();

    private GameSound() { }

    /// <summary>Plays one of the game's sound effects, when its channel is free this frame (as the game asks for it).</summary>
    public void PlayEffect(SoundEffect effect)
    {
        var (channel, id) = Split(effect);
        if (channel == 1) { if (sound_effect_1 == 0) sound_effect_1 = (byte)id; }
        else if (sound_effect_2 == 0) sound_effect_2 = (byte)id;
    }

    /// <summary>
    /// The ambient sound loop (rain, wind...). The game sets it again when Link changes place: set it again on
    /// Game.Events.World.AreaEntered / RoomEntered.
    /// </summary>
    public void PlayAmbient(AmbientSound ambient) => sound_effect_ambient = (byte)ambient;

    /// <summary>
    /// The ambient sound loop asked for last: the one waiting to go to the sound chip this frame, else the last one
    /// it got (<see cref="AmbientSound.Stop"/> after a stop). A mod that plays its own loop sees here when the game has
    /// put another in its place (a change of place: the Lost Woods' none, an area's own).
    /// </summary>
    public AmbientSound Ambient => (AmbientSound)(sound_effect_ambient != 0 ? sound_effect_ambient : sound_effect_ambient_last);

    /// <summary>Starts one of the game's music tracks, as the game itself does (a command: as the methods below).</summary>
    public void PlayMusic(MusicTrack track) => music_control = (byte)track;

    /// <summary>The music fades out, as the game's does.</summary>
    public void FadeOutMusic() => music_control = 0xf1;

    /// <summary>The music plays at half volume, as in the game's houses.</summary>
    public void LowerMusic() => music_control = 0xf2;

    /// <summary>The music back at full volume (after <see cref="LowerMusic"/>).</summary>
    public void RaiseMusic() => music_control = 0xf3;

    /// <summary>The last music command the sound chip got: a track, or a command (fade out, lower, full volume).</summary>
    public MusicTrack LastMusic => (MusicTrack)last_music_control;

    /// <summary>The music command queued before (<see cref="MusicTrack.LowerVolume"/> when a house turned the music down).</summary>
    public MusicTrack QueuedMusic => (MusicTrack)queued_music_control;

    private Func<MusicTrack, MusicTrack> _overworldMusic;

    /// <summary>
    /// The music command for the overworld Link arrives in from a room or a special area, the game's choice given
    /// (<see cref="MusicTrack.FullVolume"/>: the song that plays goes on at full volume, as when leaving a house).
    /// Null: the game's. One mod's answer at a time.
    /// </summary>
    public Func<MusicTrack, MusicTrack> OverworldMusic
    {
        get => _overworldMusic;
        set
        {
            _overworldMusic = value;
            Triforge.Modding.ModHost.World.OverworldSong = value == null ? null : s => (int)value((MusicTrack)s);
        }
    }

    private Func<MusicMoment, MusicTrack, MusicTrack> _overworldMusicAt;

    /// <summary>
    /// The music at the game's other moments (<see cref="MusicMoment"/>; the areas' ones with <see cref="MusicByPlace"/>), the
    /// game's choice given. <see cref="MusicTrack.None"/>: the music goes on as it is. Null: the game's. One mod's answer at a time.
    /// </summary>
    public Func<MusicMoment, MusicTrack, MusicTrack> OverworldMusicAt
    {
        get => _overworldMusicAt;
        set
        {
            _overworldMusicAt = value;
            Triforge.Modding.ModHost.World.OverworldSongAt = value == null ? null : (m, s) => (int)value((MusicMoment)m, (MusicTrack)s);
        }
    }

    /// <summary>
    /// The overworld's music goes by places, as in the first version of the game (Japan 1.0), whichever version is
    /// played: Kakariko and the woods have their song, the other areas their world's. The other versions read a list of
    /// the areas' songs (<see cref="StoryWorld.SetMusic"/>), which is not looked at then.
    /// </summary>
    public bool MusicByPlace
    {
        get => Triforge.Modding.ModHost.World.SongsByPlace;
        set => Triforge.Modding.ModHost.World.SongsByPlace = value;
    }

    /// <summary>With <see cref="MusicByPlace"/>: Kakariko keeps its song once Agahnim is beaten.</summary>
    public bool KakarikoMusicStays
    {
        get => Triforge.Modding.ModHost.World.VillageSongStays;
        set => Triforge.Modding.ModHost.World.VillageSongStays = value;
    }

    private Func<MusicTrack, IEnumerable<int>> _recordings;

    /// <summary>
    /// The recordings to look for in the player's music pack when a track starts, the best one first: numbers of files past
    /// the game's 34 tracks (a dungeon's own, a boss's own...). The first one the pack has is played, the track's own
    /// otherwise. Null: the game's. One mod's answer at a time.
    /// </summary>
    public Func<MusicTrack, IEnumerable<int>> Recordings
    {
        get => _recordings;
        set
        {
            _recordings = value;
            Triforge.Modding.ModHost.Sound.Recordings = value == null ? null : track => value((MusicTrack)track);
        }
    }

    /// <summary>The music is not heard, whatever the player's options say; the game goes on as if it played.</summary>
    public bool MusicOff
    {
        get => Triforge.Modding.ModHost.Sound.MusicOff;
        set => Triforge.Modding.ModHost.Sound.MusicOff = value;
    }

    /// <summary>The game does not wait for the end of a pendant's or a crystal's music: Link lowers it at once.</summary>
    public bool ShortFanfares
    {
        get => Triforge.Modding.ModHost.Sound.FanfaresAreShort;
        set => Triforge.Modding.ModHost.Sound.FanfaresAreShort = value;
    }

    /// <summary>
    /// The game's sound effects in another order: for an effect, the one heard in its place and the one played along with
    /// it (of the same channel as the effect asked for; null: none). An effect that is not given stays the game's.
    /// Null: every effect is the game's again.
    /// </summary>
    public void SetEffectOrder(IReadOnlyDictionary<SoundEffect, (SoundEffect Plays, SoundEffect? With)> order)
    {
        if (order == null)
        {
            Triforge.Modding.ModHost.Sound.Effects = null;
            return;
        }
        var tables = new EffectTables();
        foreach (var (effect, (plays, with)) in order)
        {
            var (channel, id) = Split(effect);
            var (from, played) = Split(plays);
            tables.Plays[channel - 1][id] = ((byte)(from + 1), (byte)played);
            if (with is not { } also)
                continue;
            var (its, other) = Split(also);
            if (its != channel)
                throw new ArgumentException($"{also} is not of {effect}'s channel", nameof(order));
            tables.With[channel - 1][id] = (byte)other;
        }
        Triforge.Modding.ModHost.Sound.Effects = tables;
    }

    /// <summary>The player's music pack has a recording of this number (false without a pack).</summary>
    public bool HasRecording(int track) => Audio.HasRecording(track);

    /// <summary>
    /// Plays the mod's own music: a file of the mod (path in its folder, e.g. "Content/theme.ogg"): .ogg, .mp3, .wav
    /// (any rate, mono or stereo) or MSU-1 .pcm. It loops from <paramref name="loopSeconds"/> (null: the file's own
    /// loop point, the start for most; negative: plays once). The game's music pauses and comes back with
    /// <see cref="StopMusic"/>. False if the file does not exist or its format is unknown (a file that turns out
    /// unreadable is logged and stays silent).
    /// </summary>
    public bool PlayMusicFile(ModContext ctx, string file, double? loopSeconds = null) =>
        Audio.PlayModMusic(ctx.PathOf(file), loopSeconds);

    /// <summary>Stops the mod's music: the game's own comes back.</summary>
    public void StopMusic() => Audio.StopModMusic();

    /// <summary>
    /// Replaces one of the game's music tracks: each time the game plays it, the mod's file (.ogg .mp3 .wav .pcm)
    /// plays instead, looping (loopSeconds: where it loops back to, null: the file's loop point / the start, negative:
    /// once). False: no such file or format.
    /// </summary>
    public bool ReplaceMusic(ModContext ctx, MusicTrack track, string file, double? loopSeconds = null) =>
        Audio.ReplaceMusic((int)track, ctx.PathOf(file), loopSeconds);
    /// <summary>
    /// Replaces one of the game's music tracks with a file given by its full path (a mod's own files:
    /// <see cref="ModContext.PathOf"/>), at a volume (1 as the file is, up to 2). False: no such file or format.
    /// </summary>
    public bool ReplaceMusic(MusicTrack track, string path, double? loopSeconds = null, float volume = 1f)
    {
        if (!Audio.ReplaceMusic((int)track, path, loopSeconds)) return false;
        if (volume != 1f) Audio.SetReplacedVolume(true, (int)track, volume);
        return true;
    }

    /// <summary>The volume of a replaced track (1 as its file is, 0-2).</summary>
    public void SetReplacedMusicVolume(MusicTrack track, float volume) => Audio.SetReplacedVolume(true, (int)track, Math.Clamp(volume, 0f, 2f));

    /// <summary>The game's own track again.</summary>
    public void ResetMusic(MusicTrack track) => Audio.RestoreMusic((int)track);

    /// <summary>
    /// Replaces one of the game's sound effects: the mod's file (.ogg .mp3 .wav) plays instead, panned as the game
    /// asked. False: no such file / format.
    /// </summary>
    public bool ReplaceEffect(ModContext ctx, SoundEffect effect, string file)
    {
        var (channel, id) = Split(effect);
        return Audio.ReplaceEffect(channel, id, ctx.PathOf(file));
    }
    /// <summary>
    /// Replaces one of the game's sound effects with a file given by its full path, at a volume (1 as the file is, up to
    /// 2). False: no such file or format.
    /// </summary>
    public bool ReplaceEffect(SoundEffect effect, string path, float volume = 1f)
    {
        var (channel, id) = Split(effect);
        if (!Audio.ReplaceEffect(channel, id, path)) return false;
        if (volume != 1f) Audio.SetReplacedVolume(false, (int)effect, volume);
        return true;
    }

    /// <summary>The volume of a replaced sound effect (1 as its file is, 0-2).</summary>
    public void SetReplacedEffectVolume(SoundEffect effect, float volume) => Audio.SetReplacedVolume(false, (int)effect, Math.Clamp(volume, 0f, 2f));

    /// <summary>The game's own sound effect again.</summary>
    public void ResetEffect(SoundEffect effect)
    {
        var (channel, id) = Split(effect);
        Audio.RestoreEffect(channel, id);
    }

    /// <summary>An effect's channel (1, 2) and id (0x01-0x3F); a value of neither throws.</summary>
    internal static (int Channel, int Id) Split(SoundEffect effect)
    {
        int v = (int)effect, channel = v >> 8, id = v & 0xff;
        if (channel is not (1 or 2) || id is < 1 or > 0x3f)
            throw new ArgumentOutOfRangeException(nameof(effect), effect, "a sound effect: channel 1 or 2 (0x100, 0x200) and an id 0x01-0x3F");
        return (channel, id);
    }

    /// <summary>
    /// A music pack (as the randomizer community's MSU-1 packs, in any of <see cref="MusicPackFormats"/>):
    /// <paramref name="trackFile"/> gives the full path of each track's file (null: the game's own music for that
    /// track). Played like the game's MSU player (loop points, fades, fanfares once, the overworld's track resumed;
    /// an MSU Deluxe pack's per-area / per-dungeon tracks 35+), streamed, resampled to the output. Null: no pack.
    /// </summary>
    public void UseMusicPack(Func<int, string> trackFile) => Audio.UseMusicPack(trackFile);
    /// <summary>The music pack's file playing now (null: the game's own music).</summary>
    public string MusicPackFilePlaying => Audio.MsuFilePlaying;
    /// <summary>The music file formats a pack may hold, in the order a pack prefers them for one track.</summary>
    public IReadOnlyList<string> MusicPackFormats => Triforge.Music.MusicSource.Extensions;
    /// <summary>Plays a music file now, looping, over the paused game (to hear a pack's track in a menu). False: unreadable.</summary>
    public bool PreviewMusic(string file) => Audio.PreviewMusic(file);
    /// <summary>Stops <see cref="PreviewMusic"/>: the game's music (or the pack's track) comes back.</summary>
    public void StopPreview() => Audio.PreviewMusic(null);
    /// <summary>
    /// How the music pack goes from one track to the next: <see cref="MusicTransition.Cut"/> (the game's way), a
    /// crossfade, a fade out then in, or a fade in, over <paramref name="seconds"/> (0.05-10). Fanfares (tracks played
    /// once) always come in at once.
    /// </summary>
    public void SetMusicPackTransition(MusicTransition transition, double seconds) =>
        Audio.SetPackTransition((Audio.PackTransition)transition, seconds);

    /// <summary>Plays a mod's sound file once (pan -1 left to 1 right), over the game's sound. False: no such file / format.</summary>
    public bool PlayEffectFile(ModContext ctx, string file, float pan = 0) => Audio.PlayEffect(ctx.PathOf(file), pan);

    /// <summary>Plays a mod's sound file once at <paramref name="volume"/> (0 .. 1; pan -1 left to 1 right). False: no such file / format.</summary>
    public bool PlayEffectFile(ModContext ctx, string file, float pan, float volume) => Audio.PlayEffect(ctx.PathOf(file), pan, volume: volume);

    /// <summary>
    /// Plays a mod's sound file on in a loop (.ogg, .mp3, .wav), fading in to <paramref name="volume"/>, until its
    /// <see cref="SoundLoop.Stop"/> (or once to its end with <paramref name="once"/>, its volume and pan still free to
    /// change: a bird's song moving across). Up to 24 at once among all the mods; null: no such file / format, or
    /// none left.
    /// </summary>
    public SoundLoop PlayLoop(ModContext ctx, string file, float volume = 1, float pan = 0, bool once = false) =>
        Audio.PlayLoop(ctx.PathOf(file), volume, pan, once) is { Playing: true } l ? new SoundLoop(l) : null;

    /// <summary>
    /// A sound bus for the mod's own processing (reverb, echo...) of chosen game sounds: see <see cref="SoundBus"/>.
    /// Up to 4 buses are open at once, among all the mods; null when none is left (logged). Its name is for the logs
    /// (null: the mod's id).
    /// </summary>
    public SoundBus CreateBus(ModContext ctx, string name = null) => SoundBus.Open(ctx, name);

    /// <summary>The sound buses open now, every mod's.</summary>
    public IReadOnlyList<SoundBus> Buses => SoundBus.All();
}

/// <summary>When the overworld's music is chosen, besides Link's arrival from a room (<see cref="GameSound.OverworldMusicAt"/>).</summary>
public enum MusicMoment
{
    /// <summary>The picture breaks up before another area (the woods, the special areas): the game fades the music out.</summary>
    AreaDissolving,
    /// <summary>The mirror's warp ends.</summary>
    MirrorArrival,
    /// <summary>The flute's bird put Link down.</summary>
    FluteArrival,
    /// <summary>Soldiers with bolts see Link in Kakariko, or in one of its houses: the alarm.</summary>
    SoldiersAlarm,
    /// <summary>Zelda speaks to Link in her cell.</summary>
    ZeldaRescue,
}
