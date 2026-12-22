// Triforge's dedicated server (as Minecraft's): Triforge.Server [folder] - the server's folder (server.json, Mods,
// saves), "server" beside the program by default; the run settings as the game's (--NAME=value). Its console takes the
// commands (help).
string folder = args.FirstOrDefault(a => !a.StartsWith("--")) ?? Path.Combine(Triforge.ZeldaGame.GameFolders.Data, "server");
return Triforge.Host.DedicatedServer.Run(folder);
