using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace Triforge.Api;

/// <summary>
/// Link's track through a replay (<see cref="ReplayRecord.Ghost"/>): for every frame recorded, the place he was in,
/// where, and the picture the game drew of him. Shown over another run of the same start
/// (<see cref="GameReplay.ShowGhost"/>): a race against oneself, or against a friend's replay.
/// </summary>
public sealed class GhostTrack
{
    // A frame of the track: the place's kind (0 none, 1 a room, 2 an area) and number, Link's place, his picture.
    internal readonly record struct Step(byte Kind, int Place, short X, short Y, int Pose);

    internal readonly List<Step> Steps = new();
    internal readonly Dictionary<int, LinkPictures.LinkPose> Poses = new();
    private readonly Dictionary<ulong, int> _poseIds = new();
    private readonly Dictionary<int, ActorPicture> _pictures = new();

    /// <summary>Its length in frames (60 a second).</summary>
    public int Frames => Steps.Count;

    // ---------------------------------------------------------------- recording

    /// <summary>Notes Link as he is at the end of this frame.</summary>
    internal void Note()
    {
        var here = Game.World.Here;
        var link = PlayerCharacter.Instance;
        int pose = -1;
        if (link.Picture() is { } pic && LinkPictures.Hash(pic) is var hash)
        {
            if (!_poseIds.TryGetValue(hash, out pose))
            {
                var encoded = LinkPictures.Encode(_poseIds.Count + 1, pic);
                if (encoded != null)
                {
                    pose = encoded.Id;
                    _poseIds[hash] = pose;
                    Poses[pose] = encoded;
                }
                else
                    pose = -1;
            }
        }
        Steps.Add(new Step((byte)(here == null ? 0 : here.Kind == PlaceKind.Room ? 1 : 2), here?.Id ?? 0,
                           (short)link.X, (short)link.Y, pose));
    }

    // ---------------------------------------------------------------- showing

    /// <summary>Draws Link of frame <paramref name="frame"/> of the track when he was in the place Link is in now.</summary>
    internal void Draw(int frame, PlayerColor color)
    {
        if (frame < 0 || frame >= Steps.Count)
            return;
        var s = Steps[frame];
        var here = Game.World.Here;
        if (s.Pose < 0 || here == null || s.Kind != (here.Kind == PlaceKind.Room ? 1 : 2) || s.Place != here.Id)
            return;
        if (!_pictures.TryGetValue(s.Pose, out var pic))
            _pictures[s.Pose] = pic = Poses.TryGetValue(s.Pose, out var p) ? LinkPictures.Decode(p) : null;
        if (pic == null)
            return;
        var img = LinkPictures.Tinted(pic, color, s.Pose);
        GraphicsRegistry.Instance.DrawWorld(img, 0, s.X + pic.OffsetX, s.Y + pic.OffsetY, 2);
    }

    // ---------------------------------------------------------------- files

    private sealed class File_
    {
        public int Version { get; set; } = 1;
        public List<int[]> Steps { get; set; }
        public List<LinkPictures.LinkPose> Poses { get; set; }
    }

    internal void Save(string path)
    {
        var f = new File_
        {
            Steps = Steps.ConvertAll(s => new[] { s.Kind, s.Place, s.X, s.Y, s.Pose }),
            Poses = new List<LinkPictures.LinkPose>(Poses.Values),
        };
        using var stream = File.Create(path);
        using var z = new GZipStream(stream, CompressionLevel.Optimal);
        JsonSerializer.Serialize(z, f);
    }

    internal static GhostTrack Load(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            using var stream = File.OpenRead(path);
            using var z = new GZipStream(stream, CompressionMode.Decompress);
            var f = JsonSerializer.Deserialize<File_>(z);
            if (f?.Steps == null || f.Version != 1)
                return null;
            var t = new GhostTrack();
            foreach (var s in f.Steps)
                if (s.Length == 5)
                    t.Steps.Add(new Step((byte)s[0], s[1], (short)s[2], (short)s[3], s[4]));
            foreach (var p in f.Poses ?? new())
                t.Poses[p.Id] = p;
            return t;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The track kept beside a replay file (the same name, ".tfghost").</summary>
    internal static string PathBeside(string replayPath) => Path.ChangeExtension(replayPath, ".tfghost");
}
