using Triforge.Api;

namespace MyMod;

/// <summary>The mod: Load runs once, when the game starts.</summary>
public sealed class MyModMod : Mod
{
    public override string Id => "MyMod";                // its name for the game: letters, digits, _ ; never change it once shared
    public override string Name => "MyMod";              // its name for the players
    public override Version Version => new(1, 0, 0);
    public override string Author => "AUTHOR_NAME";
    public override string Description => "What MyMod does.";   // shown in the MODS tab
    // public override string Website => "https://...";         // where players find it and report problems
    // public override string[] Dependencies => new[] { "OtherMod>=1.2" };   // mods it needs (loaded before it)

    // Its part on the server: none - nothing decided by the server yet: share here what all the players must see the same (see Mod.LoadServer).
    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext context)
    {
        // Data/*.json: content with no code, read again while the game runs when a file changes (example.json).
        // In the game, Ctrl+I opens the inspector (the debug mode is on when Play started it).
        Game.Events.World.RoomEntered.Subscribe(e => Log($"Link is in {e.Room.Name}"));
        Game.Events.World.AreaEntered.Subscribe(e => Log($"Link is in {e.Area.Name}"));
        Game.Link.Damaged.Subscribe(e => Log($"Link lost {e.Amount}"));
    }
}
