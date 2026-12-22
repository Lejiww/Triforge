using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Android;
using Android.App;
using Android.Content;
using Android.Database;
using Android.OS;
using Android.Provider;
using Android.Webkit;
using Java.IO;
using File = System.IO.File;
using FileNotFoundException = Java.IO.FileNotFoundException;

namespace Triforge.Droid;

/// <summary>
/// Triforge's profiles in the phone's own Files app, as a place beside its downloads: what a player puts by hand in a mod's
/// folder on a computer (music packs, sprites, seeds) goes the same way here, and the saves can be copied out. Only the
/// profiles: the app's other files stay its own.
/// </summary>
[ContentProvider(new[] { Authority }, Exported = true, GrantUriPermissions = true, Permission = Manifest.Permission.ManageDocuments)]
[IntentFilter(new[] { "android.content.action.DOCUMENTS_PROVIDER" })]
public sealed class FilesProvider : DocumentsProvider
{
    public const string Authority = "io.github.lejiww.triforge.files";
    private const string kTop = "profiles";   // the root's own document; the others: "profiles/<path>"

    private static readonly string[] kRootColumns =
    {
        DocumentsContract.Root.ColumnRootId, DocumentsContract.Root.ColumnFlags, DocumentsContract.Root.ColumnIcon,
        DocumentsContract.Root.ColumnTitle, DocumentsContract.Root.ColumnDocumentId,
    };

    private static readonly string[] kColumns =
    {
        DocumentsContract.Document.ColumnDocumentId, DocumentsContract.Document.ColumnMimeType, DocumentsContract.Document.ColumnDisplayName,
        DocumentsContract.Document.ColumnLastModified, DocumentsContract.Document.ColumnFlags, DocumentsContract.Document.ColumnSize,
    };

    private string Top => Path.Combine(Context!.FilesDir!.AbsolutePath, "Profiles");

    public override bool OnCreate() => true;

    /// <summary>That folder as the Files app opens it (null: not one of the profiles').</summary>
    public static Android.Net.Uri Of(string profiles, string folder)
    {
        string path = Path.GetRelativePath(profiles, folder).Replace('\\', '/');
        return path.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(path) ? null
            : DocumentsContract.BuildDocumentUri(Authority, path == "." ? kTop : kTop + "/" + path);
    }

    private string FileOf(string id)
    {
        string path = Path.GetFullPath(Path.Combine(Top, id == kTop ? "" : id[(kTop.Length + 1)..]));
        if (path != Top && !path.StartsWith(Top + "/", StringComparison.Ordinal))
            throw new FileNotFoundException(id);
        return path;
    }

    private string IdOf(string path) => path == Top ? kTop : kTop + "/" + Path.GetRelativePath(Top, path);

    private static string Kind(string path) => Directory.Exists(path) ? DocumentsContract.Document.MimeTypeDir
        : MimeTypeMap.Singleton!.GetMimeTypeFromExtension(Path.GetExtension(path).TrimStart('.').ToLowerInvariant()) ?? "application/octet-stream";

    public override ICursor QueryRoots(string[] projection)
    {
        var c = new MatrixCursor(projection ?? kRootColumns);
        c.NewRow()!.Add(DocumentsContract.Root.ColumnRootId, kTop)!
            .Add(DocumentsContract.Root.ColumnFlags, (int)(DocumentRootFlags.LocalOnly | DocumentRootFlags.SupportsCreate | DocumentRootFlags.SupportsIsChild))!
            .Add(DocumentsContract.Root.ColumnIcon, Resource.Mipmap.icon)!
            .Add(DocumentsContract.Root.ColumnTitle, "Triforge")!
            .Add(DocumentsContract.Root.ColumnDocumentId, kTop);
        return c;
    }

    private void Row(MatrixCursor c, string path)
    {
        bool folder = Directory.Exists(path), top = path == Top;
        var flags = top ? DocumentContractFlags.DirSupportsCreate
            : DocumentContractFlags.SupportsDelete | DocumentContractFlags.SupportsRename | (folder ? DocumentContractFlags.DirSupportsCreate : DocumentContractFlags.SupportsWrite);
        var when = new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero).ToUnixTimeMilliseconds();
        var row = c.NewRow()!.Add(DocumentsContract.Document.ColumnDocumentId, IdOf(path))!
            .Add(DocumentsContract.Document.ColumnMimeType, Kind(path))!
            .Add(DocumentsContract.Document.ColumnDisplayName, top ? "Triforge" : Path.GetFileName(path))!
            .Add(DocumentsContract.Document.ColumnLastModified, when)!
            .Add(DocumentsContract.Document.ColumnFlags, (int)flags)!;
        if (!folder)
            row.Add(DocumentsContract.Document.ColumnSize, new FileInfo(path).Length);
    }

    public override ICursor QueryDocument(string documentId, string[] projection)
    {
        string path = FileOf(documentId);
        if (path == Top)
            Directory.CreateDirectory(path);
        else if (!File.Exists(path) && !Directory.Exists(path))
            throw new FileNotFoundException(documentId);
        var c = new MatrixCursor(projection ?? kColumns);
        Row(c, path);
        return c;
    }

    public override ICursor QueryChildDocuments(string parentDocumentId, string[] projection, string sortOrder)
    {
        var c = new MatrixCursor(projection ?? kColumns);
        foreach (string path in Directory.EnumerateFileSystemEntries(FileOf(parentDocumentId)).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            Row(c, path);
        c.SetNotificationUri(Context!.ContentResolver, DocumentsContract.BuildChildDocumentsUri(Authority, parentDocumentId));
        return c;
    }

    public override bool IsChildDocument(string parentDocumentId, string documentId) =>
        parentDocumentId == kTop || documentId!.StartsWith(parentDocumentId + "/", StringComparison.Ordinal);

    /// <summary>The folders down to that one, from the root's or from a parent's: the Files app asks for them to open on it (<see cref="AndroidGameSystem.OpenFolder"/>).</summary>
    public override DocumentsContract.Path FindDocumentPath(string parentDocumentId, string childDocumentId)
    {
        string from = parentDocumentId ?? kTop;
        if (childDocumentId != from && !IsChildDocument(from, childDocumentId))
            throw new FileNotFoundException(childDocumentId);
        var way = new List<string> { from };
        for (int i = from.Length; i < childDocumentId!.Length;)
        {
            int next = childDocumentId.IndexOf('/', i + 1);
            i = next < 0 ? childDocumentId.Length : next;
            way.Add(childDocumentId[..i]);
        }
        return new DocumentsContract.Path(parentDocumentId == null ? kTop : null, way);
    }

    public override ParcelFileDescriptor OpenDocument(string documentId, string mode, CancellationSignal signal) =>
        ParcelFileDescriptor.Open(new Java.IO.File(FileOf(documentId)), ParcelFileDescriptor.ParseMode(mode));

    public override string CreateDocument(string parentDocumentId, string mimeType, string displayName)
    {
        string folder = FileOf(parentDocumentId), name = Clean(displayName), path = Path.Combine(folder, name);
        for (int i = 2; File.Exists(path) || Directory.Exists(path); i++)
            path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}");
        if (mimeType == DocumentsContract.Document.MimeTypeDir)
            Directory.CreateDirectory(path);
        else
            File.Create(path).Dispose();
        Changed(parentDocumentId);
        return IdOf(path);
    }

    public override void DeleteDocument(string documentId)
    {
        string path = FileOf(documentId);
        if (path == Top)
            throw new FileNotFoundException(documentId);
        if (Directory.Exists(path))
            Directory.Delete(path, true);
        else
            File.Delete(path);
        Changed(IdOf(Path.GetDirectoryName(path)));
    }

    public override string RenameDocument(string documentId, string displayName)
    {
        string path = FileOf(documentId), folder = Path.GetDirectoryName(path)!, to = Path.Combine(folder, Clean(displayName));
        if (path == Top || File.Exists(to) || Directory.Exists(to))
            throw new FileNotFoundException(displayName);
        if (Directory.Exists(path))
            Directory.Move(path, to);
        else
            File.Move(path, to);
        Changed(IdOf(folder));
        return IdOf(to);
    }

    private static string Clean(string name)
    {
        string n = (name ?? "").Replace('/', '_').Trim();
        return n is "" or "." or ".." ? "file" : n;
    }

    private void Changed(string folder) => Context!.ContentResolver!.NotifyChange(DocumentsContract.BuildChildDocumentsUri(Authority, folder)!, null);
}
