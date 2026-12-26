using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

namespace Triforge.Modding;

/// <summary>
/// The player's folders, to choose a file or to keep one (<see cref="Api.PlayerFiles"/>): on the left the places to start
/// from, on the right the folder open - the files of the kinds asked for first, the newest at the top (the one just
/// downloaded), then its folders. Controller: up / down choose, left the places, right the folder, A opens, Y goes to the
/// folder above, B gives up.
/// </summary>
internal sealed class FilesScreen : UiScreen
{
    private enum What { Save, Above, File, Folder }
    private sealed record Row(What What, string Name, string Path, string About = "");

    private static string s_last;   // the folder left open the last time

    private readonly string _title;
    private readonly IReadOnlyList<string> _kinds;
    private readonly Action<string, byte[]> _chosen;
    private readonly string _name;           // a file to keep: its name, its bytes
    private readonly byte[] _bytes;
    private readonly Action<string> _kept;

    private readonly List<(string Name, string Path)> _places = Places();
    private readonly List<Row> _rows = new();
    private readonly List<(Rectangle Rect, bool Place, int At)> _hit = new();
    private string _folder, _said;
    private int _at, _place;
    private bool _onPlaces, _follow = true;
    private float _scroll, _most, _view;

    /// <param name="first">a place of the caller's, before the others, where it opens (null: none)</param>
    public FilesScreen(string title, IReadOnlyList<string> kinds, Action<string, byte[]> chosen, (string Name, string Path)? first = null) : this()
    {
        (_title, _kinds, _chosen) = (title, kinds, chosen);
        if (first is { } place && Directory.Exists(place.Path))
        {
            _places.RemoveAll(p => p.Path == place.Path);
            _places.Insert(0, place);
            Open(place.Path);
            return;
        }
        Start();
    }

    public FilesScreen(string name, byte[] bytes, Action<string> kept) : this()
    {
        (_title, _name, _bytes, _kept) = (name, name, bytes, kept);
        Start();
    }

    private FilesScreen() { }

    /// <summary>The folder open (once a file is kept: where it is).</summary>
    public string Folder => _folder;

    public override bool ShowsGame => false;
    public override bool KeepsSound => true;
    internal override bool TouchSized => true;
    internal override bool TouchBack => true;

    // ---- the folders ----------------------------------------------------------------------------------------------------
    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);

    // Where the system puts what is downloaded: the player may have moved it.
    private static string Downloads(string home)
    {
        if (OperatingSystem.IsWindows())
        {
            IntPtr said = IntPtr.Zero;
            try
            {
                if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out said) == 0)
                    return Marshal.PtrToStringUni(said);
            }
            finally { Marshal.FreeCoTaskMem(said); }
        }
        else if (OperatingSystem.IsLinux())
            try
            {
                string dirs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "user-dirs.dirs");
                if (File.Exists(dirs) && File.ReadLines(dirs).FirstOrDefault(l => l.StartsWith("XDG_DOWNLOAD_DIR=", StringComparison.Ordinal)) is { } line)
                    return line[17..].Trim('"').Replace("$HOME", home);
            }
            catch (Exception ex) when (Fails(ex)) { }
        return Path.Combine(home, "Downloads");
    }

    private static List<(string, string)> Places()
    {
        var places = new List<(string Name, string Path)>();
        void Add(string name, string path)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path) && places.All(p => p.Path != path))
                places.Add((name, path));
        }
        // (automated tests: a folder of their own, never the player's)
        if (Triforge.LaunchArgs.Get("TF_FILES") is { Length: > 0 } test)
        {
            Add(EngineTexts.FilesDownloads, Path.GetFullPath(test));
            return places;
        }
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Add(EngineTexts.FilesDownloads, Downloads(home));
        Add(EngineTexts.FilesDesktop, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        Add(EngineTexts.FilesDocuments, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        Add(EngineTexts.FilesHome, home);
        try
        {
            if (OperatingSystem.IsWindows())
                foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
                    Add(drive.VolumeLabel is { Length: > 0 } label ? $"{label} ({drive.Name.TrimEnd('\\')})" : drive.Name, drive.Name);
            else
                // (what is plugged in: a card, a stick)
                foreach (string at in OperatingSystem.IsMacOS() ? new[] { "/Volumes" } : new[] { "/run/media/" + Environment.UserName, "/media/" + Environment.UserName, "/run/media" })
                    if (Directory.Exists(at))
                        foreach (string card in Directory.GetDirectories(at).Where(d => Path.GetFileName(d) != Environment.UserName))
                            Add(Path.GetFileName(card), card);
        }
        catch (Exception ex) when (Fails(ex)) { }
        return places;
    }

    private static bool Fails(Exception ex) => ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException;

    private void Start()
    {
        string first = s_last != null && Directory.Exists(s_last) ? s_last : _places.Count > 0 ? _places[0].Path : Path.GetPathRoot(AppContext.BaseDirectory);
        Open(first);
    }

    private void Open(string folder, string from = null)
    {
        List<Row> files = new(), folders = new();
        try
        {
            var dir = new DirectoryInfo(folder);
            if (_kinds != null)
                foreach (var f in dir.EnumerateFiles().Where(f => _kinds.Any(k => f.Name.EndsWith(k, StringComparison.OrdinalIgnoreCase)) && !Hidden(f)).OrderByDescending(f => f.LastWriteTime))
                    files.Add(new(What.File, f.Name, f.FullName, f.LastWriteTime.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture)));
            foreach (var d in dir.EnumerateDirectories().Where(d => !Hidden(d)).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
                folders.Add(new(What.Folder, d.Name, d.FullName));
        }
        catch (Exception ex) when (Fails(ex))
        {
            _said = EngineTexts.FilesClosed;
            if (_folder != null)
                return;
        }
        _said = null;
        _folder = folder;
        _rows.Clear();
        if (_bytes != null)
            _rows.Add(new(What.Save, EngineTexts.FilesSaveHere, folder, _name));
        _rows.AddRange(files);
        if (Path.GetDirectoryName(folder.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } above)
            _rows.Add(new(What.Above, EngineTexts.FilesUp, above));
        _rows.AddRange(folders);
        _place = Math.Max(0, _places.FindIndex(p => p.Path == folder));
        _at = Math.Max(0, _rows.FindIndex(r => r.Path == from && r.What == What.Folder));
        (_scroll, _follow) = (0, true);
        _onPlaces &= _rows.Count == 0;
    }

    private static bool Hidden(FileSystemInfo f) => f.Name.StartsWith('.') || (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0;

    private void Above()
    {
        if (_rows.Find(r => r.What == What.Above) is { } above)
            Open(above.Path, _folder);
    }

    // ---- input ----------------------------------------------------------------------------------------------------------
    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Left && _places.Count > 0) _onPlaces = true;
        if (input.Right && _rows.Count > 0) _onPlaces = false;
        int by = (input.Down ? 1 : 0) - (input.Up ? 1 : 0);
        if (by != 0 && _onPlaces)
            _place = (_place + by + _places.Count) % _places.Count;
        else if (by != 0 && _rows.Count > 0)
            (_at, _follow, _said) = ((_at + by + _rows.Count) % _rows.Count, true, null);
        if (input.PageUp)
            Above();
        else if (input.Confirm)
            Use(_onPlaces, _onPlaces ? _place : _at);
        if (input.Wheel != 0 || input.Drag != 0)
            _scroll = Math.Clamp(_scroll - input.Wheel * 60 - input.Drag, 0, _most);
        foreach (var (rect, place, at) in _hit.ToArray())
            if (rect.Contains(input.Mouse))
            {
                if (input.MouseMoved || input.Click)
                    (_onPlaces, _place, _at) = (place, place ? at : _place, place ? _at : at);
                if (input.Click)
                    Use(place, at);
                break;
            }
    }

    private void Use(bool place, int at)
    {
        if (place)
        {
            _onPlaces = false;
            Open(_places[at].Path);
            return;
        }
        if (at < 0 || at >= _rows.Count)
            return;
        var row = _rows[at];
        try
        {
            switch (row.What)
            {
                case What.Folder:
                    Open(row.Path);
                    break;
                case What.Above:
                    Above();
                    break;
                case What.File:
                    if (new FileInfo(row.Path).Length > Presentation.Input.GivenFiles.Most)
                    {
                        _said = EngineTexts.FilesTooBig;
                        break;
                    }
                    var bytes = new byte[new FileInfo(row.Path).Length];
                    using (var from = new FileStream(row.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))   // (the bug log is still written)
                        from.ReadExactly(bytes);
                    s_last = _folder;
                    Close();
                    _chosen(row.Name, bytes);
                    break;
                case What.Save:
                    string path = Free(_folder, _name);
                    File.WriteAllBytes(path, _bytes);
                    s_last = _folder;
                    Close();
                    _kept?.Invoke(Path.GetFileName(path));
                    break;
            }
        }
        catch (Exception ex) when (Fails(ex)) { _said = row.What == What.Save ? EngineTexts.FilesNotKept : EngineTexts.FilesClosed; }
    }

    // (a file already there is never written over)
    private static string Free(string folder, string name)
    {
        string path = Path.Combine(folder, name);
        for (int i = 2; File.Exists(path); i++)
            path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}");
        return path;
    }

    // ---- drawing --------------------------------------------------------------------------------------------------------
    public override void Draw(UiPainter p)
    {
        bool low = p.Height < 620 * p.S;
        float S = p.S, M = (low ? 28 : 44) * S, left = p.Touching ? Math.Max(M, 150 * S) : M;
        p.Background();
        // (the end of a long path says where one is)
        float top = 18 * S, tw = p.Text(p.Ellipsis(_title, (p.Width - left - M) * 0.6f, UiTextSize.Title), left, top, UiTheme.Text, UiTextSize.Title);
        string path = _folder ?? "";
        float room = p.Width - left - tw - M - 24 * S;
        for (int cut = path.Length; path.Length > 4 && p.Measure(path, UiTextSize.Small).X > room && cut > 0; cut--)
            path = "..." + path[Math.Min(path.Length, 4)..];
        float title = p.LineHeight(UiTextSize.Title);
        p.TextRight(path, p.Width - M, top + (title - p.LineHeight(UiTextSize.Small)) / 2, UiTheme.Dim, UiTextSize.Small);

        float y = top + title + 12 * S, foot = p.Height - (p.Touching ? 62 : p.LineHeight(UiTextSize.Small) / S + 26) * S, gap = 14 * S, pad = 10 * S;
        var places = new Rectangle((int)M, (int)y, (int)((p.Width - 2 * M) * 0.26f), (int)(foot - y));
        var list = new Rectangle((int)(places.Right + gap), (int)y, (int)(p.Width - M - places.Right - gap), (int)(foot - y));
        p.Panel(places);
        p.Panel(list);
        _hit.Clear();
        float rowH = p.Touching ? 52 * S : p.LineHeight(UiTextSize.Normal) + 18 * S, step = rowH + 4 * S, ty = (rowH - p.LineHeight(UiTextSize.Normal)) / 2;
        for (int i = 0; i < _places.Count && y + pad + (i + 1) * step < places.Bottom; i++)
        {
            var r = new Rectangle((int)(places.X + pad), (int)(y + pad + i * step), (int)(places.Width - 2 * pad), (int)rowH);
            bool on = _onPlaces && i == _place, open = _places[i].Path == _folder;
            Shade(p, r, on);
            p.Text(p.Ellipsis(_places[i].Name, r.Width - 28 * S, UiTextSize.Normal), r.X + 14 * S, r.Y + ty, open ? UiTheme.Gold : UiTheme.Text);
            _hit.Add((r, true, i));
        }

        var area = new Rectangle((int)(list.X + pad), (int)(list.Y + pad), (int)(list.Width - 2 * pad - 8 * S), (int)(list.Height - 2 * pad));
        float said = 0;
        string word = _said ?? (_kinds != null && _rows.All(r => r.What != What.File) ? string.Format(EngineTexts.FilesNone, string.Join(", ", _kinds)) : null);
        if (word != null)
            said = p.Paragraph(word, area.X + 6 * S, area.Y + 4 * S, area.Width - 12 * S, _said != null ? UiTheme.Bad : UiTheme.Dim) + 14 * S;
        area = new Rectangle(area.X, (int)(area.Y + said), area.Width, (int)(area.Height - said));
        _view = area.Height;
        _most = Math.Max(0, _rows.Count * step - 4 * S - _view);
        if (_follow)
            _scroll = Math.Clamp(_scroll, (_at + 1) * step - 4 * S - _view, _at * step);
        _follow = false;
        _scroll = Math.Clamp(_scroll, 0, _most);
        int around = (int)(4 * S);
        p.Clip(new Rectangle(area.X - around, area.Y - around, area.Width + 2 * around, area.Height + 2 * around));
        for (int i = (int)(_scroll / step); i < _rows.Count && i * step - _scroll < _view; i++)
        {
            var row = _rows[i];
            var r = new Rectangle(area.X, (int)(area.Y + i * step - _scroll), area.Width, (int)rowH);
            Shade(p, r, !_onPlaces && i == _at);
            float x = r.X + 14 * S, about = p.Measure(row.About, UiTextSize.Small).X;
            if (row.What is What.Folder or What.Above)
                x += Sign(p, x, r.Y + rowH / 2, row.What == What.Above) + 12 * S;
            p.Text(p.Ellipsis(row.Name, r.Right - 28 * S - about - x, UiTextSize.Normal), x, r.Y + ty, row.What is What.Save ? UiTheme.Gold : UiTheme.Text);
            p.TextRight(row.About, r.Right - 14 * S, r.Y + (rowH - p.LineHeight(UiTextSize.Small)) / 2, UiTheme.Dim, UiTextSize.Small);
            _hit.Add((Rectangle.Intersect(r, area), false, i));
        }
        p.Clip(null);
        if (_most > 0)
        {
            int w = Math.Max(3, (int)(4 * S)), h = Math.Max((int)(24 * S), (int)(area.Height * _view / (_view + _most)));
            p.Fill(new Rectangle(area.Right + (int)(6 * S), area.Y, w, area.Height), UiTheme.ScrollTrack);
            p.Fill(new Rectangle(area.Right + (int)(6 * S), area.Y + (int)((area.Height - h) * _scroll / _most), w, h), UiTheme.Scroll);
        }
        if (p.Touching)
            return;
        float kx = M, ky = p.Height - p.LineHeight(UiTextSize.Small) - 14 * S;
        void Hint(string key, string what)
        {
            kx += p.Glyph(key, kx, ky) + 8 * S;
            kx += p.Text(what, kx, ky, UiTheme.Dim, UiTextSize.Small) + 26 * S;
        }
        Hint("UpDown", EngineTexts.HintChoose);
        Hint("Confirm", !_onPlaces && _at < _rows.Count && _rows[_at].What == What.Save ? EngineTexts.FilesSaveHere : EngineTexts.HintOpen);
        Hint("LeftRight", EngineTexts.HintPlaces);
        Hint("PageUp", EngineTexts.HintAbove);
        Hint("Back", EngineTexts.HintBack);
    }

    private static void Shade(UiPainter p, Rectangle r, bool on)
    {
        p.Fill(r, on ? UiTheme.RowSel : UiTheme.Row);
        if (!on || p.Touching)
            return;
        p.Fill(new Rectangle(r.X, r.Y, Math.Max(2, (int)(4 * p.S)), r.Height), UiTheme.Gold);
        p.Ringed(r);
    }

    // A folder's sign, or the way to the one above; returns its width.
    private static float Sign(UiPainter p, float x, float cy, bool above)
    {
        float S = p.S, w = 22 * S, h = 16 * S;
        if (above)
        {
            for (int i = 0; i < (int)(9 * S); i++)
                p.Fill(new Rectangle((int)(x + w / 2 - i), (int)(cy - 5 * S) + i, 2 * i + 1, 1), UiTheme.Dim);
            return w;
        }
        p.Fill(new Rectangle((int)x, (int)(cy - h / 2 - 3 * S), (int)(w * 0.45f), (int)(5 * S)), UiTheme.GoldDark);
        p.Fill(new Rectangle((int)x, (int)(cy - h / 2), (int)w, (int)h), UiTheme.GoldDark);
        return w;
    }
}
