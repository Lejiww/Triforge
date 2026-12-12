using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Triforge.Api;

/// <summary>
/// A server's rules (as a Minecraft server's server.properties, whitelist and bans, in one JSON file): its port, how
/// many players, its message, its password, who may come, who is banned, and how a wrong password is punished. Read
/// when the server starts (<see cref="Load"/>), written again when the console changes it. The game's own server (a
/// player hosting) reads the profile's server.json; a dedicated server the one beside it.
/// </summary>
public sealed class ServerConfig
{
    /// <summary>The port players join (their router must let it in from the Internet).</summary>
    public int Port { get; set; } = NetSession.DefaultPort;

    /// <summary>The address listened on (as Minecraft's server-ip): empty, every address; "127.0.0.1", this PC only.</summary>
    public string ListenAddress { get; set; } = "";

    /// <summary>The most players at once (the host or none counted).</summary>
    public int MaxPlayers { get; set; } = 8;

    /// <summary>The server's message, shown in the players' server lists.</summary>
    public string Motd { get; set; } = "A Triforge server";

    /// <summary>The password to join; empty: none. Never sent over the network (a challenge proves it).</summary>
    public string Password { get; set; } = "";

    /// <summary>Wrong passwords from one address before it is banned for <see cref="PasswordBanMinutes"/>.</summary>
    public int PasswordAttempts { get; set; } = 3;

    /// <summary>How long an address that missed the password <see cref="PasswordAttempts"/> times is banned, minutes.</summary>
    public int PasswordBanMinutes { get; set; } = 30;

    /// <summary>Only the players named in <see cref="WhitelistNames"/> may join.</summary>
    public bool Whitelist { get; set; }

    /// <summary>The players the whitelist lets in (names, any case).</summary>
    public List<string> WhitelistNames { get; set; } = new();

    /// <summary>
    /// The operators (names, any case), as Minecraft's: the players who run the game on the server - start a race from
    /// where their game is, choose what is shared, give the start. The player hosting is one always.
    /// </summary>
    public List<string> Operators { get; set; } = new();

    /// <summary>The players banned for good (names, any case).</summary>
    public List<string> BannedPlayers { get; set; } = new();

    /// <summary>The addresses banned for good.</summary>
    public List<string> BannedIps { get; set; } = new();

    /// <summary>The addresses banned for a while (wrong passwords): address -> until when (UTC).</summary>
    public Dictionary<string, DateTime> TempBans { get; set; } = new();

    /// <summary>Announced on the local network (the players' LAN list).</summary>
    public bool Announce { get; set; } = true;

    /// <summary>The file it was read from (written back there).</summary>
    [JsonIgnore]
    public string Path { get; private set; }

    private static readonly JsonSerializerOptions kJson = new() { WriteIndented = true };

    /// <summary>The game's own server's file: server.json in the profile.</summary>
    public static string ProfilePath => System.IO.Path.Combine(Triforge.ZeldaGame.GameFolders.Profile, "server.json");

    /// <summary>Reads a server's rules (the file made with the defaults when there is none).</summary>
    public static ServerConfig Load(string path)
    {
        ServerConfig c = null;
        try
        {
            if (File.Exists(path))
                c = JsonSerializer.Deserialize<ServerConfig>(File.ReadAllText(path), kJson);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Triforge.Modding.ModLog.Write("server", $"server.json not read ({ex.Message}): the defaults");
        }
        c ??= new ServerConfig();
        c.Path = path;
        c.WhitelistNames ??= new();
        c.BannedPlayers ??= new();
        c.BannedIps ??= new();
        c.TempBans ??= new();
        if (!File.Exists(path))
            c.Save();
        return c;
    }

    /// <summary>Writes the rules back to their file.</summary>
    public void Save()
    {
        if (Path == null)
            return;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path)));
            File.WriteAllText(Path, JsonSerializer.Serialize(this, kJson));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static bool Has(List<string> list, string name) => list.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Why a player cannot join (null: they may): banned name or address, the whitelist.</summary>
    internal string Refuses(string name, string address)
    {
        if (address != null && Has(BannedIps, address))
            return "banned from this server";
        if (address != null && TempBans.TryGetValue(address, out var until))
        {
            if (until > DateTime.UtcNow)
                return $"banned for {Math.Ceiling((until - DateTime.UtcNow).TotalMinutes)} minutes (wrong password)";
            TempBans.Remove(address);
            Save();
        }
        if (Has(BannedPlayers, name))
            return "banned from this server";
        if (Whitelist && !Has(WhitelistNames, name))
            return "not on this server's whitelist";
        return null;
    }

    private readonly Dictionary<string, int> _misses = new();

    /// <summary>A wrong password from an address: banned for a while after <see cref="PasswordAttempts"/>. The misses left.</summary>
    internal int Missed(string address)
    {
        address ??= "?";
        _misses[address] = _misses.TryGetValue(address, out int n) ? n + 1 : 1;
        int left = Math.Max(0, PasswordAttempts - _misses[address]);
        if (left == 0)
        {
            _misses.Remove(address);
            TempBans[address] = DateTime.UtcNow.AddMinutes(Math.Max(1, PasswordBanMinutes));
            Save();
        }
        return left;
    }

    /// <summary>The right password from an address: its misses forgotten.</summary>
    internal void Passed(string address) => _misses.Remove(address ?? "?");

    /// <summary>The proof of a password for a challenge (what the joining side sends: never the password).</summary>
    public static string Proof(string password, string nonce) =>
        Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(nonce + ":" + (password ?? "").ToUpperInvariant())));   // (the game's letters: any case)
}
