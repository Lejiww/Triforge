using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Triforge.ZeldaGame;
using A = Triforge.ZeldaGame.Assets;

namespace Triforge.Api;

/// <summary>
/// The game's data, open to mods. Two kinds:
/// <list type="bullet">
/// <item><see cref="Assets"/>: the 165 blocks of zelda3_assets.dat (rooms, overworld maps, graphics, palettes,
/// texts, music...), by name. A mod can read one or replace it whole.</item>
/// <item><see cref="Tables"/>: the ~1900 tables written in the game's code (sprite health and damage, item
/// properties, speeds, positions...), by name. A mod can read them and change their values in place.</item>
/// </list>
/// Change data in <see cref="Mod.Load"/>, before the game uses it. Names are those of the zelda3 C sources.
/// </summary>
public sealed partial class GameData
{
    /// <summary>The one GameData (<c>Game</c> gives it).</summary>
    internal static readonly GameData Instance = new();

    private GameData() { }

    /// <summary>The mods' content described in JSON (their Data/*.json files).</summary>
    public JsonDefinitions Definitions => JsonDefinitions.Instance;

    /// <summary>The blocks of zelda3_assets.dat.</summary>
    public GameAssets Assets { get; } = new();
    /// <summary>The blocks of zelda3_assets.dat.</summary>
    public sealed class GameAssets : IGameTables
    {
        internal GameAssets() { }

        private Dictionary<string, int> s_index;
        private readonly Dictionary<int, (byte[] data, int offset, uint size)> s_original = new();

        private Dictionary<string, int> Index => s_index ??= typeof(A)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(int) && f.Name.StartsWith('k') && f.Name.EndsWith("_idx"))
            .ToDictionary(f => f.Name[..^4], f => (int)f.GetRawConstantValue(), StringComparer.Ordinal);

        /// <summary>A palace's floor layouts on the dungeon map (kDungMap_FloorLayout, palace 0-13): a copy of its bytes.</summary>
        public byte[] DungeonFloorLayout(DungeonId dungeon) => DungeonFloorLayout((int)dungeon);

        internal byte[] DungeonFloorLayout(int palace)
        {
            var m = A.kDungMap_FloorLayout(palace);
            var r = new byte[m.size];
            Array.Copy(m.ptr, m.offset, r, 0, m.size);
            return r;
        }

        /// <summary>Names of every asset ("kDungeonRoom", "kOverworldMapGfx", "kPalette_ArmorAndGloves"...).</summary>
        public IReadOnlyCollection<string> Names => Index.Keys;

        /// <summary>A copy of an asset's bytes.</summary>
        public byte[] Get(string name)
        {
            int i = IndexOf(name);
            var r = new byte[A.g_asset_sizes[i]];
            Array.Copy(A.g_asset_ptrs[i], A.g_asset_offsets[i], r, 0, r.Length);
            return r;
        }

        /// <summary>
        /// Replaces an asset. The new bytes must follow the same format as the original (see the zelda3 sources);
        /// the game reads them from then on. The Link sprite has its own API: <see cref="LinkGraphics"/>.
        /// </summary>
        public void Replace(string name, byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);
            int i = IndexOf(name);
            if (!s_original.ContainsKey(i))
                s_original[i] = (A.g_asset_ptrs[i], A.g_asset_offsets[i], A.g_asset_sizes[i]);
            A.g_asset_ptrs[i] = data;
            A.g_asset_offsets[i] = 0;
            A.g_asset_sizes[i] = (uint)data.Length;
        }

        /// <summary>It has an asset of that name.</summary>
        public bool Has(string name) => Index.ContainsKey(name);

        /// <summary>Replaces an asset (as <see cref="Replace"/>).</summary>
        public void Set(string name, byte[] data) => Replace(name, data);

        /// <summary>A copy of the game's own bytes of an asset, before any mod replaced it.</summary>
        public byte[] GetOriginal(string name)
        {
            int i = IndexOf(name);
            if (!s_original.TryGetValue(i, out var o)) return Get(name);
            var r = new byte[o.size];
            Array.Copy(o.data, o.offset, r, 0, r.Length);
            return r;
        }

        /// <summary>Puts back the game's own version of an asset.</summary>
        public void Restore(string name)
        {
            int i = IndexOf(name);
            if (s_original.Remove(i, out var o))
                (A.g_asset_ptrs[i], A.g_asset_offsets[i], A.g_asset_sizes[i]) = o;
        }

        private int IndexOf(string name) =>
            Index.TryGetValue(name ?? "", out int i) ? i : throw new ArgumentException($"No asset named '{name}'");
    }

    /// <summary>The tables of the game's code (static arrays named k...).</summary>
    public GameTables Tables { get; } = new();

    /// <summary>The tables of the game's code (static arrays named k...).</summary>
    public sealed class GameTables
    {
        internal GameTables() { }

        private Dictionary<string, FieldInfo> s_fields;

        private Dictionary<string, FieldInfo> Fields
        {
            get
            {
                if (s_fields != null)
                    return s_fields;
                var all = typeof(Ram).Assembly.GetTypes()
                    .Where(t => t.Namespace == typeof(Ram).Namespace)
                    .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                    .Where(f => f.FieldType.IsArray && f.Name.Length > 1 && f.Name[0] == 'k' && char.IsUpper(f.Name[1]))
                    .ToList();
                s_fields = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);
                foreach (var f in all)
                    s_fields[$"{f.DeclaringType.Name}.{f.Name}"] = f;
                foreach (var g in all.GroupBy(f => f.Name).Where(g => g.Count() == 1))
                    s_fields[g.Key] = g.First();   // short name when no other table has it
                return s_fields;
            }
        }

        /// <summary>Names of every table: "Class.kName", and "kName" alone when it is unique.</summary>
        public IReadOnlyCollection<string> Names => Fields.Keys;

        /// <summary>
        /// The game's own array (not a copy): changing its values changes the game. Its size cannot change.
        /// <code>Game.Data.Tables.Get&lt;byte&gt;("kSpriteInit_Health")[0x41] = 8;   // tougher green soldiers</code>
        /// </summary>
        public T[] Get<T>(string name)
        {
            var a = Find(name).GetValue(null);
            return a as T[] ?? throw new ArgumentException($"Table '{name}' holds {a.GetType().GetElementType().Name}, not {typeof(T).Name}");
        }

        /// <summary>Element type of a table (byte, sbyte, ushort...).</summary>
        public Type ElementType(string name) => Find(name).FieldType.GetElementType();

        private FieldInfo Find(string name) =>
            Fields.TryGetValue(name ?? "", out var f) ? f : throw new ArgumentException($"No table named '{name}'");
    }

}
