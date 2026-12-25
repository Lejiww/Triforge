using System.IO;
using System.Linq;
using Android.App;
using Android.Content;
using Android.Database;
using Android.OS;
using Android.Provider;
using File = System.IO.File;

namespace Triforge.Droid;

/// <summary>
/// The new version's apk the launcher downloaded (Model/ProgramUpdate), as the system's installer reads it: that one file,
/// for the one program it is given to, and nothing else of the app.
/// </summary>
[ContentProvider(new[] { Authority }, Exported = false, GrantUriPermissions = true)]
public sealed class UpdateProvider : ContentProvider
{
    private const string Authority = "io.github.lejiww.triforge.update";
    public const string Kind = "application/vnd.android.package-archive";

    /// <summary>The address of the file, for the installer.</summary>
    public static Android.Net.Uri Address => Android.Net.Uri.Parse($"content://{Authority}/triforge.apk");

    private string Apk
    {
        get
        {
            string folder = Path.Combine(Context!.FilesDir!.AbsolutePath, "LauncherData", "update");
            return Directory.Exists(folder) ? Directory.GetFiles(folder, "*.apk").FirstOrDefault() : null;
        }
    }

    public override bool OnCreate() => true;
    public override string GetType(Android.Net.Uri uri) => Kind;

    public override ParcelFileDescriptor OpenFile(Android.Net.Uri uri, string mode) =>
        Apk is { } file && mode == "r" ? ParcelFileDescriptor.Open(new Java.IO.File(file), ParcelFileMode.ReadOnly) : throw new Java.IO.FileNotFoundException(uri?.ToString());

    public override ICursor Query(Android.Net.Uri uri, string[] projection, string selection, string[] selectionArgs, string sortOrder)
    {
        var c = new MatrixCursor(new[] { IOpenableColumns.DisplayName, IOpenableColumns.Size });
        if (Apk is { } file)
            c.AddRow(new Java.Lang.Object[] { Path.GetFileName(file), new FileInfo(file).Length });
        return c;
    }

    public override Android.Net.Uri Insert(Android.Net.Uri uri, ContentValues values) => null;
    public override int Delete(Android.Net.Uri uri, string selection, string[] selectionArgs) => 0;
    public override int Update(Android.Net.Uri uri, ContentValues values, string selection, string[] selectionArgs) => 0;
}
