using System;
using System.Collections.Generic;
using System.IO;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A project's own items (GD Editor 2, phase 6; the database's Items page, "items"): each with its icon, its name and
/// what it does - one of the game's gestures (an arrow, a bomb, the fire rod's or the ice rod's shot, a Somaria
/// block, a blast in front of Link) or a common event of the project's - used on Y as a mod's item (the item menu's
/// pages after the game's). Events give and take them ("ownitem").
/// </summary>
internal static class ProjectItems
{
    /// <summary>The project, as the owner of its items (no mod: it is never loaded as one).</summary>
    private sealed class ProjectOwner : Mod
    {
        public override string Id => "Project";
        public override string Name => "The project";
        public override Version Version => new(1, 0);
        public override void Load(ModContext context) { }
        public override void LoadServer(ModServer server) { }
    }

    internal sealed class Item : ModItemType
    {
        public int Number;
        public string Label = "", Does = "", IconFile;
        public int Magic, Common;
        private ModImage _icon;

        public override string Id => $"Own{Number}";
        public override string Name => Label;
        public override int MagicCost => Magic;
        public override ModImage Icon => _icon ??= LoadIcon();

        private ModImage LoadIcon()
        {
            try { if (IconFile != null && File.Exists(IconFile)) return ModImage.Load(IconFile, 16, 16); }
            catch (Exception e) { Game.Log.Write("database", $"{IconFile}: icon not read ({e.Message})"); }
            return new ModImage(16, 16, new uint[256]);
        }

        public override void Use(ItemUse use)
        {
            switch (Does)
            {
                case "arrow": Game.Effects.ShootArrowWithoutBow(); break;
                case "bomb": Game.Effects.PlaceBomb(); break;
                case "firerod": Game.Effects.ShootFireRod(); break;
                case "icerod": Game.Effects.ShootIceRod(); break;
                case "somaria": Game.Effects.MakeSomariaBlock(); break;
                case "blast": Game.Effects.BigBlast(use.X + 8 + use.StepX * 24, use.Y + 8 + use.StepY * 24); break;
                case "common": MapEventRunner.Instance.RunCommon(Common); break;
            }
        }
    }

    private static readonly ProjectOwner s_owner = new();
    private static readonly Dictionary<int, Item> s_items = new();

    /// <summary>The project's items registered (once: a second game data's items are added to them).</summary>
    public static int Use(IEnumerable<Item> items)
    {
        int n = 0;
        foreach (var it in items)
        {
            if (s_items.ContainsKey(it.Number)) continue;
            it.Label = MenuName(it.Label);
            Game.Items.Mods.Register(s_owner, it);
            s_items[it.Number] = it;
            n++;
        }
        return n;
    }

    /// <summary>Gives (true) or takes Link the project's item of that number; false when there is none.</summary>
    public static bool Give(int number, bool give)
    {
        if (!s_items.TryGetValue(number, out var it)) return false;
        if (give) Game.Items.Mods.Give(it); else Game.Items.Mods.Take(it);
        return true;
    }

    public static bool Has(int number) => s_items.TryGetValue(number, out var it) && Game.Items.Mods.Has(it);

    // the item menu's letters: A-Z and spaces, two lines of 8
    private static string MenuName(string name)
    {
        var chars = (name ?? "").ToUpperInvariant().ToCharArray();
        for (int i = 0; i < chars.Length; i++) if (chars[i] is not (>= 'A' and <= 'Z')) chars[i] = ' ';
        string s = new string(chars).Trim();
        return s.Length > 16 ? s[..16] : s.Length == 0 ? "ITEM" : s;
    }
}
