using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Music and Sounds: each of the game's music tracks and sound effects, played from a file of the
/// player's own instead (OGG, MP3 or WAV; a track loops back to the second given, or the file's loop point, or its
/// start), the game's own when none. The files are kept beside the game data (its database's folder, music\ and
/// sounds\) on Save; the game plays them as it opens the game data (Test here too). Listen plays the one chosen (the
/// game's, made by a sound chip of its own, or the file at its volume); a file's volume is kept in the database.
/// </summary>
public sealed partial class DatabaseWindow
{
    private Dictionary<int, (string File, double? Loop)> _musicBefore;
    private Dictionary<int, string> _soundsBefore;
    private int _track = 2, _effect = 0x101;

    /// <summary>The self test's hand: a file given in place of the file picker.</summary>
    internal string TestAudioPath;

    private void SoundBefore()
    {
        _musicBefore ??= new Dictionary<int, (string, double?)>(_sprites.Music);
        _soundsBefore ??= new Dictionary<int, string>(_sprites.Sounds);
    }

    private void PutSoundBack()
    {
        if (_musicBefore != null) _sprites.Music = _musicBefore;
        if (_soundsBefore != null) _sprites.Sounds = _soundsBefore;
    }

    private async Task<string> PickAudio(string what)
    {
        if (TestAudioPath != null) return TestAudioPath;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = what, AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("Music or sound (OGG, MP3, WAV)") { Patterns = new[] { "*.ogg", "*.mp3", "*.wav" } } },
        });
        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    private static Control Note(bool music = true) => new TextBlock
    {
        Text = music ? "Test play (F9) plays the game with these files. A music file loops (from the second given, else its own loop point, else its start)." : "Test play (F9) plays the game with these files: a sound file is played once, in place of the game's sound.",
        Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, FontSize = 12.5,
    };

    /// <summary>The last sound Listen made (the self test reads it).</summary>
    internal short[] TestHeard;

    // Listen (the one chosen: its file at its volume, else the game's) and Stop
    private Control ListenRow(bool music, int id, string file, Func<int> volume)
    {
        var listen = new Button { Content = "▶ Listen", Classes = { "gold" } };
        ToolTip.SetTip(listen, music ? "Hear it (20 seconds)" : "Hear it");
        listen.Click += async (_, _) =>
        {
            var s = file != null ? await SoundPreview.MakeFile(file, music ? 20 : 4, volume() / 100.0) : await SoundPreview.Make(music, id, music ? 20 : 3);
            TestHeard = s;
            SoundPreview.Play(s);
        };
        var stop = new Button { Content = "■ Stop" };
        stop.Click += (_, _) => SoundPreview.Stop();
        return new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { listen, stop } };
    }

    // a file's volume (0-200 %), kept by track or effect
    private Control VolumeCard(Dictionary<int, int> volumes, int id)
    {
        int now = volumes.TryGetValue(id, out int v) ? v : 100;
        var slider = new Slider { Minimum = 0, Maximum = 200, Value = now, Width = 260, TickFrequency = 10, IsSnapToTickEnabled = true };
        var words = new TextBlock { Text = $"{now} %", VerticalAlignment = VerticalAlignment.Center, Width = 60 };
        ToolTip.SetTip(slider, "Its volume (100 %: as the file is)");
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != Slider.ValueProperty) return;
            int p = (int)Math.Round(slider.Value);
            if (p == 100) volumes.Remove(id); else volumes[id] = p;
            words.Text = $"{p} %";
        };
        return DetailCard("Volume", "of the file, in the game and here", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { slider, words } });
    }

    // ---------------------------------------------------------------- Music

    private static List<(int Id, string Name)> Tracks => Enum.GetValues<MusicTrack>().Select(t => ((int)t, Events.Words(t.ToString()))).Where(t => t.Item1 is >= 1 and < 0xf0).DistinctBy(t => t.Item1).OrderBy(t => t.Item1).ToList();

    private void ShowMusic()
    {
        _tab = "Music";
        var tracks = Tracks;
        int chosen = Math.Max(0, tracks.FindIndex(t => t.Id == _track));
        var rows = tracks.Select(t => (t.Name, _sprites.Music.TryGetValue(t.Id, out var m) ? "from " + Path.GetFileName(m.File) : "the game's", IconPic(Ui.Star), _sprites.Music.ContainsKey(t.Id))).ToList();
        var (id, name) = tracks[chosen];
        var page = new StackPanel { Spacing = 12 };
        page.Children.Add(new TextBlock { Text = name, Classes = { "title" }, FontSize = 24 });
        page.Children.Add(new TextBlock { Text = (_advanced ? $"Track 0x{id:X2} · " : "") + (_sprites.Music.TryGetValue(id, out var cur) ? "played from " + cur.File : "the game's own music"), Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap });
        var replace = new Button { Content = "Replace with a file...", Classes = { "gold" } };
        replace.Click += async (_, _) =>
        {
            var f = await PickAudio("A music for " + name);
            if (f == null) return;
            SoundBefore();
            _sprites.Music[id] = (f, _sprites.Music.TryGetValue(id, out var was) ? was.Loop : null);
            ShowMusic();
        };
        var back = new Button { Content = "Put the game's back", IsEnabled = _sprites.Music.ContainsKey(id) };
        back.Click += (_, _) => { SoundBefore(); _sprites.Music.Remove(id); _sprites.More.MusicVolumes.Remove(id); ShowMusic(); };
        page.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { replace, back } });
        page.Children.Add(ListenRow(true, id, _sprites.Music.TryGetValue(id, out var mf) ? mf.File : null, () => _sprites.More.MusicVolumes.GetValueOrDefault(id, 100)));
        if (_sprites.Music.TryGetValue(id, out var m2))
        {
            page.Children.Add(VolumeCard(_sprites.More.MusicVolumes, id));
            var loop = new NumericUpDown { Minimum = -1, Maximum = 3600, Increment = 0.5m, Value = m2.Loop is double l ? (decimal)l : null, FormatString = "0.##", Watermark = "its own loop point", Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            loop.ValueChanged += (_, _) => { SoundBefore(); _sprites.Music[id] = (_sprites.Music[id].File, loop.Value is decimal d ? (double)d : null); };
            page.Children.Add(DetailCard("Loop", "the second it goes back to at its end (-1: plays once)", RowOf("Loops from", loop)));
        }
        page.Children.Add(Note());
        ListAndDetail("Music", $"{tracks.Count} tracks", rows, chosen, k => { _track = tracks[k].Id; ShowMusic(); }, page);
    }

    // ---------------------------------------------------------------- Sounds

    private static List<(int Id, string Name)> Effects => Enum.GetValues<SoundEffect>().Select(e => ((int)e, Events.Words(e.ToString()))).DistinctBy(e => e.Item1).OrderBy(e => e.Item1).ToList();

    private void ShowSounds()
    {
        _tab = "Sounds";
        var effects = Effects;
        int chosen = Math.Max(0, effects.FindIndex(e => e.Id == _effect));
        var rows = effects.Select(e => (e.Name, _sprites.Sounds.TryGetValue(e.Id, out var f) ? "from " + Path.GetFileName(f) : "the game's", IconPic(Ui.Talk), _sprites.Sounds.ContainsKey(e.Id))).ToList();
        var (id, name) = effects[chosen];
        var page = new StackPanel { Spacing = 12 };
        page.Children.Add(new TextBlock { Text = name, Classes = { "title" }, FontSize = 24 });
        page.Children.Add(new TextBlock { Text = (_advanced ? $"Effect 0x{id:X3} · " : "") + (_sprites.Sounds.TryGetValue(id, out var cur) ? "played from " + cur : "the game's own sound"), Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap });
        var replace = new Button { Content = "Replace with a file...", Classes = { "gold" } };
        replace.Click += async (_, _) =>
        {
            var f = await PickAudio("A sound for " + name);
            if (f == null) return;
            SoundBefore();
            _sprites.Sounds[id] = f;
            ShowSounds();
        };
        var back = new Button { Content = "Put the game's back", IsEnabled = _sprites.Sounds.ContainsKey(id) };
        back.Click += (_, _) => { SoundBefore(); _sprites.Sounds.Remove(id); _sprites.More.SoundVolumes.Remove(id); ShowSounds(); };
        page.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { replace, back } });
        page.Children.Add(ListenRow(false, id, _sprites.Sounds.GetValueOrDefault(id), () => _sprites.More.SoundVolumes.GetValueOrDefault(id, 100)));
        if (_sprites.Sounds.ContainsKey(id)) page.Children.Add(VolumeCard(_sprites.More.SoundVolumes, id));
        page.Children.Add(Note(false));
        ListAndDetail("Sounds", $"{effects.Count} sound effects", rows, chosen, k => { _effect = effects[k].Id; ShowSounds(); }, page);
    }

    // ---- the self test's hands
    internal void TestMusicFile(int track, string file) { SoundBefore(); _sprites.Music[track] = (file, 1.5); }
    internal void TestSoundFile(int effect, string file) { SoundBefore(); _sprites.Sounds[effect] = file; Checkpoint(); }
    internal void TestShowSound(bool music, int id) { if (music) { _track = id; ShowMusic(); } else { _effect = id; ShowSounds(); } }
}
