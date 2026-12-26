using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace Triforge.Host;

/// <summary>
/// A file that only grows, a piece at a time, written on a thread of its own in the order the pieces are given: the game
/// never waits for it, and what is written stays whatever happens to the game. Others may read and copy it meanwhile.
/// </summary>
internal sealed class SessionFile
{
    private readonly BlockingCollection<Func<byte[]>> _pieces = new();
    private readonly string _path;
    private FileStream _file;   // the thread's own
    private long _size;
    private volatile bool _failed;

    public SessionFile(string path)
    {
        _path = path;
        new Thread(Run) { IsBackground = true, Name = "BugLog.write", Priority = ThreadPriority.BelowNormal }.Start();
    }

    /// <summary>Its size so far, in bytes.</summary>
    public long Size => Interlocked.Read(ref _size);

    /// <summary>A piece made on the file's own thread; null: none after all. One that cannot be made ends the file.</summary>
    public void Add(Func<byte[]> piece)
    {
        if (!_failed && !_pieces.IsAddingCompleted)
            _pieces.Add(piece);
    }

    public void AddLine(string line) => Add(() => Encoding.UTF8.GetBytes(line + "\n"));

    /// <summary>A line of JSON, made on the file's own thread: one that cannot be made says why.</summary>
    public void AddLine(Lazy<string> line) => Add(() =>
    {
        try { return Encoding.UTF8.GetBytes(line.Value + "\n"); }
        catch (Exception ex) { return Encoding.UTF8.GetBytes($"{{\"kind\":\"problem\",\"text\":{JsonSerializer.Serialize(ex.Message)}}}\n"); }
    });

    /// <summary>Waits until the pieces given so far are in the file, that long at most; false: they are not.</summary>
    public bool Flush(int milliseconds)
    {
        var done = new ManualResetEventSlim();   // (not disposed: the thread may come to it after the wait)
        Add(() => { _file.Flush(); done.Set(); return null; });
        return !_failed && done.Wait(milliseconds);
    }

    /// <summary>No more pieces: the file is closed once those given are in it.</summary>
    public void Close() => _pieces.CompleteAdding();

    /// <summary>All of a file, that may still be written.</summary>
    public static byte[] Read(string path)
    {
        using var from = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var o = new MemoryStream();
        from.CopyTo(o);
        return o.ToArray();
    }

    private void Run()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            using var file = new FileStream(_path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            _file = file;
            foreach (var make in _pieces.GetConsumingEnumerable())
            {
                if (make() is { } bytes)
                {
                    file.Write(bytes);
                    Interlocked.Add(ref _size, bytes.Length);
                }
                if (_pieces.Count == 0)
                    file.Flush();
            }
        }
        catch (Exception ex)   // (never the game's trouble)
        {
            _failed = true;
            Diagnostics.GameLog.Log($"[BUGLOG] {Path.GetFileName(_path)} is no longer written: {ex.Message}");
            while (_pieces.TryTake(out _)) { }
        }
    }
}
