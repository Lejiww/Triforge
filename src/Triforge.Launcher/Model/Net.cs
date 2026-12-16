using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;

namespace Triforge.Launcher.Model;

/// <summary>
/// What the launcher reads from the internet: small texts (the news, the catalogue's index), files (a mod's package)
/// and pictures, each with a time limit and a size limit. Only https addresses; http only for this computer itself
/// (127.0.0.1) and only with --ALLOW_LOCAL (the tests).
/// </summary>
public static class Net
{
    /// <summary>The most a mod's package may weigh.</summary>
    public const long MaxPackage = 200L * 1024 * 1024;
    /// <summary>The most a picture may weigh (a mod's icon, banner or screenshot).</summary>
    public const long MaxPicture = 4L * 1024 * 1024;
    /// <summary>The most a text read from the internet may weigh (the news, the index).</summary>
    public const long MaxText = 16L * 1024 * 1024;

    private static readonly HttpClient s_http = Make();

    private static HttpClient Make()
    {
        var handler = new SocketsHttpHandler { AllowAutoRedirect = true, MaxAutomaticRedirections = 5, ConnectTimeout = TimeSpan.FromSeconds(8) };
        var http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("TriforgeLauncher");
        return http;
    }

    /// <summary>Whether the launcher may read that address: https, or http on 127.0.0.1 with --ALLOW_LOCAL.</summary>
    public static bool Allowed(string url) => Allowed(url, out _);

    private static bool Allowed(string url, out Uri uri)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            return false;
        if (uri.Scheme == Uri.UriSchemeHttps)
            return true;
        return uri.Scheme == Uri.UriSchemeHttp && uri.Host == "127.0.0.1" && LaunchArgs.Get("ALLOW_LOCAL") != null;
    }

    private static Uri Checked(string url) =>
        Allowed(url, out var uri) ? uri : throw new InvalidDataException("This address cannot be read (only https addresses are).");

    // The answer of an address, refused when it was sent elsewhere than an allowed address or says it is too big.
    private static HttpResponseMessage Get(Uri uri, long max, CancellationToken stop)
    {
        var res = s_http.Send(new HttpRequestMessage(HttpMethod.Get, uri), HttpCompletionOption.ResponseHeadersRead, stop);
        try
        {
            if (res.RequestMessage?.RequestUri is { } final && !Allowed(final.AbsoluteUri))
                throw new InvalidDataException("This address sends elsewhere than an https address.");
            if (!res.IsSuccessStatusCode)
                throw new HttpRequestException($"The server answered {(int)res.StatusCode}.");
            if (res.Content.Headers.ContentLength is { } length && length > max)
                throw new InvalidDataException("This file is too big.");
            return res;
        }
        catch
        {
            res.Dispose();
            throw;
        }
    }

    // A stream copied, never more than max bytes; told how many bytes went.
    private static long Copy(Stream from, Stream to, long max, Action<long> told, CancellationToken stop)
    {
        byte[] buffer = new byte[81920];
        long total = 0;
        int n;
        while ((n = from.Read(buffer, 0, buffer.Length)) > 0)
        {
            stop.ThrowIfCancellationRequested();
            total += n;
            if (total > max)
                throw new InvalidDataException("This file is too big.");
            to.Write(buffer, 0, n);
            told?.Invoke(total);
        }
        return total;
    }

    /// <summary>
    /// A text read from an address of the internet, or (the tests' --NEWS and --CATALOG) from a file of this computer.
    /// Throws when it cannot be read in time, or is too big.
    /// </summary>
    public static string Text(string source, int seconds = 6, long max = MaxText)
    {
        if (!source.Contains("://", StringComparison.Ordinal))
        {
            if (new FileInfo(source).Length > max)
                throw new InvalidDataException("This file is too big.");
            return File.ReadAllText(source);
        }
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        try
        {
            using var res = Get(Checked(source), max, stop.Token);
            using var body = res.Content.ReadAsStream(stop.Token);
            using var mem = new MemoryStream();
            Copy(body, mem, max, null, stop.Token);
            return System.Text.Encoding.UTF8.GetString(mem.GetBuffer(), 0, (int)mem.Length);
        }
        catch (OperationCanceledException) { throw new HttpRequestException("The server did not answer in time."); }
    }

    /// <summary>
    /// A file of the internet written to a file of this computer, never more than <paramref name="max"/> bytes;
    /// <paramref name="progress"/> is told the bytes received and the size announced (0: not said). Its SHA-256, lower-case hex.
    /// </summary>
    public static string Download(string url, string toFile, long max, Action<long, long> progress = null)
    {
        // no answer for 30 seconds: given up (a big file on a slow line still comes whole)
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            using var res = Get(Checked(url), max, stop.Token);
            long announced = res.Content.Headers.ContentLength ?? 0;
            using var body = res.Content.ReadAsStream(stop.Token);
            using var sha = SHA256.Create();
            using (var file = File.Create(toFile))
            using (var hashed = new CryptoStream(file, sha, CryptoStreamMode.Write))
            {
                Copy(body, hashed, max, got =>
                {
                    stop.CancelAfter(TimeSpan.FromSeconds(30));
                    progress?.Invoke(got, announced);
                }, stop.Token);
            }
            return Convert.ToHexString(sha.Hash!).ToLowerInvariant();
        }
        catch (OperationCanceledException) { throw new HttpRequestException("The download stopped: the server no longer answered."); }
    }

    /// <summary>
    /// A picture of the internet as a data: address for the page (which loads nothing from the internet itself):
    /// PNG, JPEG, WebP or GIF only, told by its first bytes, never more than <see cref="MaxPicture"/>. Null when it
    /// is not one or cannot be read.
    /// </summary>
    public static string Picture(string url)
    {
        if (!Allowed(url))
            return null;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            using var res = Get(Checked(url), MaxPicture, stop.Token);
            using var body = res.Content.ReadAsStream(stop.Token);
            using var mem = new MemoryStream();
            Copy(body, mem, MaxPicture, null, stop.Token);
            return PictureData(mem.ToArray());
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or OperationCanceledException or WebException) { return null; }
    }

    /// <summary>A picture's bytes as a data: address; null when they are not a PNG, JPEG, WebP or GIF.</summary>
    public static string PictureData(byte[] b)
    {
        string type = PictureType(b);
        return type == null ? null : $"data:{type};base64,{Convert.ToBase64String(b)}";
    }

    /// <summary>The kind of picture some bytes are, by how they begin; null: none the page shows.</summary>
    public static string PictureType(byte[] b)
    {
        if (b == null || b.Length < 12)
            return null;
        if (b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G')
            return "image/png";
        if (b[0] == 0xff && b[1] == 0xd8 && b[2] == 0xff)
            return "image/jpeg";
        if (b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8')
            return "image/gif";
        if (b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P')
            return "image/webp";
        return null;
    }

    /// <summary>A file's SHA-256, lower-case hex.</summary>
    public static string Sha256(string file)
    {
        using var s = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
    }
}
