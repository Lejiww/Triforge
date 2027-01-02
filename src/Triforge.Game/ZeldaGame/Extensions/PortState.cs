using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port addition: the state the port's own additions keep outside WRAM (the open world's map, the extra sprite and
/// ancilla slots, the wide views, the fades, the HUD's pages...), in a state kept in memory
/// (<see cref="ZeldaRtl.CaptureState"/>): every static field of the classes listed, written by reflection with the
/// objects they reach (shared objects stay shared) and put back in place. The game's tables (k...) and the code's
/// hooks (delegates, interfaces) are not state. The C has none of this: with no port additions nothing differs.
/// </summary>
public static partial class PortState
{
    private static readonly Type[] kTypes =
    {
        typeof(OpenWorld), typeof(OwWalls), typeof(OwOverlay), typeof(OwExtTilemap), typeof(OwLayout), typeof(OwBigArea), typeof(ExtSpriteSlots),
        typeof(ExtAncillaSlots), typeof(DoorSlots), typeof(ObjectSlots), typeof(DungBigRoom), typeof(RoomStore), typeof(RoomFrame),
        typeof(PaletteFade), typeof(ViewReach), typeof(WideView), typeof(DungeonWideView), typeof(ExtCamera), typeof(ExtZoom), typeof(ExtStats),
        typeof(HeldItem), typeof(ItemOrigin), typeof(OamOwners), typeof(Hud), typeof(Ending), typeof(Player), typeof(SpriteTrails), typeof(ExtWalk), typeof(SpriteMakers), typeof(Partners), typeof(RoomPictures), typeof(PlayWatches), typeof(GarnishGraphics),
    };

    // Kept by the classes listed but not state: data loaded once (a mod's definitions are the same in every game
    // sharing the frames; another's - a report played with other mods, another version of one - point into data that is not here),
    // scratch buffers, and the areas' pictures, made again from the game's memory (OpenWorld.AfterRestore).
    private static readonly HashSet<string> kSkip = new()
    {
        "RoomFrame.Rooms", "RoomFrame.Loads", "RoomStore.DataOffs", "RoomStore.DoorOffs", "RoomStore.HeaderOffs", "RoomStore.SpriteOffs",
        "RoomStore.SecretOffs", "RoomStore.TeleMsg", "RoomStore.Empty", "RoomStore.TravelHi", "RoomStore.ModBlocks", "RoomStore.ModTorches", "RoomStore.StandFor",
        "RoomStore.DoorEntranceHi", "RoomStore.HoleEntranceHi", "RoomStore.StartingPointEntranceHi",
        "DungBigRoom.s_defs", "DungBigRoom.s_rules", "DungBigRoom.s_open", "OpenWorld.s_saveBg2", "OpenWorld.s_visitMap", "OpenWorld.s_visitValues",
        "OpenWorld.s_banks", "OpenWorld.s_bankCache", "OpenWorld.s_sharedWith", "OpenWorld.s_spriteColors", "OpenWorld.s_newBanks",
        "ExtSpriteSlots.OamBank", "ExtSpriteSlots.CurrentBank", "ExtSpriteSlots.CurrentColors", "ExtSpriteSlots.s_oamSave", "ExtSpriteSlots.s_oamExtSave",
        "ExtSpriteSlots.s_trueXSave", "ExtSpriteSlots.s_trueXStampSave", "ExtSpriteSlots.s_orders", "Player.s_ramBeforeA",
        "PaletteFade.s_wanted", "PaletteFade.s_background", "PaletteFade.s_sprites", "PaletteFade.s_link", "PaletteFade.s_seen",
        "OwWalls.s_ground", "OwWalls.s_isReached", "OwOverlay.s_overlay", "OwOverlay.s_ramCopy",
        "OwOverlay.s_drawn", "OwOverlay.s_drawnBank", "OwOverlay.s_weighed", "ExtWalk.s_way", "RoomPictures.s_banks", "RoomPictures.s_colors", "RoomPictures.s_ramCopy",
        "Partners.s_tiles", "Partners.s_weapons", "Partners.s_sees", "Partners.Viewing", "Partners.KeepsPictures", "Partners.<OnlyKept>k__BackingField",
    };

    // The states of the versions before are read too (a player's report, replayed here): a static is found by its name, but
    // an object is written field after field with no names. A field added since to a class they hold is told here, for the
    // reader to leave it out (1.0.5 kept the areas' pictures: read, and dropped).
    private static readonly HashSet<FieldInfo> kAddedSince = new()
    {
        typeof(Triforge.Snes.Ppu.AreaBank).GetField(nameof(Triforge.Snes.Ppu.AreaBank.ObjLeft)),
        typeof(Triforge.Snes.Ppu.AreaBank).GetField(nameof(Triforge.Snes.Ppu.AreaBank.IsLive)),
        typeof(Triforge.Snes.Ppu.AreaBank).GetField(nameof(Triforge.Snes.Ppu.AreaBank.Next)),
        typeof(Triforge.Snes.Ppu.AreaBank).GetField(nameof(Triforge.Snes.Ppu.AreaBank.NextRows)),
        typeof(Triforge.Snes.Ppu.AreaBank).GetField(nameof(Triforge.Snes.Ppu.AreaBank.SharedWithNext)),
    };

    // The statics they kept that are no more (a value by its type), and what an object of a class that is no more held: read, and dropped.
    private static readonly Dictionary<string, Type> kGone = new()
    {
        ["PaletteFade.s_bg"] = typeof(object), ["PaletteFade.s_obj"] = typeof(object), ["ExtSpriteSlots.s_oamBytes"] = typeof(int),
        ["DungeonWideView.s_coneX"] = typeof(int), ["DungeonWideView.s_coneY"] = typeof(int),   // (ConeX, ConeY since 1.13.0: worked out at each picture)
    };
    private static readonly Dictionary<string, Type> kGoneClasses = new() { ["Triforge.ZeldaGame.PaletteFade+Fade"] = typeof(FadeOf105) };
#pragma warning disable CS0169, CS0649   // (filled by reflection)
    private sealed class FadeOf105 { private int _from, _to; private ushort[] _lut; private int _r, _g, _b; }
#pragma warning restore CS0169, CS0649

    // A state may come from another player (a report, a replay, a game of the network): only the game's own classes, and what holds values, are made from it.
    private static Type ClassOf(string name)
    {
        if (kGoneClasses.TryGetValue(name.Split(',')[0], out var gone))
            return gone;
        var t = Type.GetType(name, true);
        return IsOfGame(t) ? t : throw new InvalidDataException($"not of the game: {name}");
    }

    private static readonly Dictionary<Type, bool> s_ofGame = new();
    private static bool IsOfGame(Type t)
    {
        if (s_ofGame.TryGetValue(t, out bool known))
            return known;
        bool own = t.Assembly.GetName().Name.StartsWith("Triforge", StringComparison.Ordinal), ok;
        if (t.IsArray)
            ok = IsOfGame(t.GetElementType());
        else if (typeof(Delegate).IsAssignableFrom(t) || t.IsPointer || t.IsByRef)
            ok = false;
        else
            ok = (own || t.IsPrimitive || t == typeof(string) || t == typeof(object) || t == typeof(decimal) || t.Namespace == "System.Collections.Generic"
                  || t.Namespace == "System.Numerics" && t.IsValueType   // (a few numbers together: the see-through pictures' light)
                  || t.Namespace == "System" && (t.FullName.StartsWith("System.ValueTuple", StringComparison.Ordinal) || t.FullName.StartsWith("System.Nullable", StringComparison.Ordinal)))
                 && (!t.IsGenericType || t.GetGenericArguments().All(IsOfGame));
        return s_ofGame[t] = ok;
    }

    private static List<FieldInfo> s_fields;
    private static Dictionary<string, FieldInfo> s_byName;

    private static string NameOf(FieldInfo f) => f.DeclaringType.Name + "." + f.Name;

    private static Dictionary<string, FieldInfo> ByName() => s_byName ??= kTypes
        .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        .Where(f => !f.IsLiteral && IsState(f.FieldType)
                    && !(f.IsInitOnly && f.Name.Length > 1 && f.Name[0] == 'k' && char.IsUpper(f.Name[1])))
        .ToDictionary(NameOf);

    private static List<FieldInfo> Fields() => s_fields ??= ByName().Where(f => !kSkip.Contains(f.Key)).Select(f => f.Value).ToList();

    private static bool IsState(Type t) => !typeof(Delegate).IsAssignableFrom(t) && !t.IsInterface && t != typeof(object)
                                           && !t.IsPointer && t != typeof(Type) && !typeof(Stream).IsAssignableFrom(t);

    // The game's memory is the console's state (in the SNES part already): written as a reference to it.
    private static object[] Roots() => new object[] { Ram.g_ram, Ram.sram, ZeldaRtl.Env?.ram, ZeldaRtl.Env?.sram, ZeldaRtl.Env?.ppu, ZeldaRtl.Env?.dma };

    private static readonly MemoryStream s_capture = new();   // (used again: a game that can go back is captured ten times a second)

    public static byte[] Capture()
    {
        if (!GameHost.PortAdditions)
            return null;
        var ms = s_capture;
        ms.SetLength(0);
        var w = new Writer(new BinaryWriter(ms), Roots());
        var fields = Fields();
        w.Out.Write(-fields.Count);   // (below 0: the tuples as they are written since 1.0.6)
        foreach (var f in fields)
        {
            w.Out.Write(NameOf(f));
            w.Value(f.GetValue(null), f.FieldType);
        }
        w.Out.Flush();
        return ms.ToArray();
    }

    public static void Restore(byte[] data)
    {
        WideView.Moved = false;   // (a state of a version that did not keep it: the view goes on to where the game is now)
        HeldItem.DungeonPrize = false;
        ExtZoom.Forget();
        PlayWatches.Put(null);
        GarnishGraphics.Reset();
        Partners.ForgetGuests();
        if (data == null)
        {
            ExtZoom.SetPicture();
            return;
        }
        if (BitConverter.ToInt32(data) < 0)
            Restore(data, 0);
        else
        {
            // Up to 1.0.5 a tuple went with the room its processor gives it: this one's, else the other's (a report from a
            // 32-bit Windows). Nothing in the state says which: the first thing out of place stops the reading.
            try { Restore(data, IntPtr.Size); }
            catch (Exception first)
            {
                try { Restore(data, 12 - IntPtr.Size); }
                catch (Exception) { throw new InvalidDataException(first.Message, first); }
            }
        }
        OpenWorld.AfterRestore();
        Partners.AfterRestore();
        ExtZoom.SetPicture();
    }

    private static void Restore(byte[] data, int pointer)
    {
        var r = new Reader(new BinaryReader(new MemoryStream(data)), Roots(), kAddedSince, pointer);
        var byName = ByName();
        int n = Math.Abs(r.In.ReadInt32());
        for (int i = 0; i < n; i++)
        {
            string name = r.In.ReadString();
            if (kGone.TryGetValue(name, out var was))
            {
                r.Value(was, null);
                continue;
            }
            if (!byName.TryGetValue(name, out var f))
                throw new InvalidDataException("made by another version of the game");
            if (kSkip.Contains(name))   // (a state of a version that kept it)
            {
                r.Value(f.FieldType, null);
                continue;
            }
            object now = f.GetValue(null);
            object v = r.Value(f.FieldType, now);
            if (f.FieldType.IsValueType ? !f.IsInitOnly : !ReferenceEquals(v, now))
            {
                if (f.IsInitOnly)   // a readonly object replaced: its size changed (an array)
                    throw new InvalidDataException($"{NameOf(f)}: cannot be put back in place");
                f.SetValue(null, v);
            }
        }
    }

    /// <summary>The fields of one object (its own, not statics), written as <see cref="Capture"/> writes the statics:
    /// a scene's PPU and DMA kept for its picture (<see cref="ScenePicture"/>).</summary>
    internal static byte[] CaptureObject(object o)
    {
        var ms = new MemoryStream();
        var w = new Writer(new BinaryWriter(ms), Roots());
        foreach (var f in InstanceFields(o.GetType()))
            w.Value(f.GetValue(o), f.FieldType);
        w.Out.Flush();
        return ms.ToArray();
    }

    /// <summary>Puts back in <paramref name="o"/> the fields <see cref="CaptureObject"/> wrote (its arrays filled in place).</summary>
    internal static void RestoreObject(object o, byte[] data)
    {
        var r = new Reader(new BinaryReader(new MemoryStream(data)), Roots());
        foreach (var f in InstanceFields(o.GetType()))
        {
            object now = f.GetValue(o);
            object v = r.Value(f.FieldType, now);
            if (!ReferenceEquals(v, now) || f.FieldType.IsValueType)
                f.SetValue(o, v);
        }
    }

    // ---- the values: null, a value, an object (new, or one already written), an array, a list, a dictionary ----

    private const byte kNull = 0, kNew = 1, kSeen = 2, kRoot = 3;

    private static readonly Dictionary<Type, FieldInfo[]> s_instanceFields = new();
    private static readonly Dictionary<Type, Raw> s_blittable = new();

    private static FieldInfo[] InstanceFields(Type t)
    {
        lock (s_instanceFields)
        {
            if (s_instanceFields.TryGetValue(t, out var fs))
                return fs;
            var list = new List<FieldInfo>();
            for (var b = t; b != null && b != typeof(object) && b != typeof(ValueType); b = b.BaseType)
                list.AddRange(b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                               .Where(f => IsState(f.FieldType)));
            return s_instanceFields[t] = list.ToArray();
        }
    }

    /// <summary>
    /// An unmanaged value type (no references): its bytes copied as they are, the room at a tuple's end apart. The processor
    /// decides of that room (five ints take 24 bytes on 64 bits, 20 on 32), and a state goes from one to the other (a
    /// player's report, a game online): only the bytes <see cref="Used"/> are written.
    /// </summary>
    private readonly record struct Raw(bool Unmanaged, int Size, int Used, bool Tuple)
    {
        /// <summary>The bytes one takes in a state: 0, since 1.0.6; else up to 1.0.5, where a pointer has so many bytes.</summary>
        public int Stored(int pointer) => !Tuple || pointer == 0 ? Used
            : Used > pointer ? Used + pointer - 1 & -pointer : (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)Used);
    }

    private static Raw Blittable(Type t)
    {
        lock (s_blittable)
        {
            if (s_blittable.TryGetValue(t, out var b))
                return b;
            bool un = t.IsValueType && !(bool)typeof(RuntimeHelpers).GetMethod(nameof(RuntimeHelpers.IsReferenceOrContainsReferences))
                                                  .MakeGenericMethod(t).Invoke(null, null);
            int size = un ? SizeOf(t) : 0, used = size;
            // The runtime's own order (a tuple's, not a structure's): its fields from the largest to the smallest, no room between them.
            bool tuple = un && t.IsAutoLayout && !t.IsPrimitive && !t.IsEnum;
            if (tuple)
            {
                var fields = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (fields.All(f => f.FieldType.IsPrimitive || f.FieldType.IsEnum))
                    used = fields.Sum(f => SizeOf(f.FieldType));
                else
                    (un, tuple) = (false, false);   // a structure in it: field after field
            }
            return s_blittable[t] = new Raw(un, size, used, tuple);
        }
    }

    private static int SizeOf(Type t) => (int)typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf)).MakeGenericMethod(t).Invoke(null, null);

    private static Span<byte> ArrayBytes(Array a, int elementSize) =>
        MemoryMarshal.CreateSpan(ref MemoryMarshal.GetArrayDataReference(a), a.Length * elementSize);

    private sealed class Writer
    {
        public readonly BinaryWriter Out;
        private readonly Dictionary<object, int> _seen = new(ReferenceEqualityComparer.Instance);
        private readonly object[] _roots;
        public Writer(BinaryWriter w, object[] roots) => (Out, _roots) = (w, roots);

        public void Value(object v, Type declared)
        {
            if (declared.IsValueType && Nullable.GetUnderlyingType(declared) == null)
            {
                Struct(v, declared);
                return;
            }
            if (v == null) { Out.Write(kNull); return; }
            int root = Array.FindIndex(_roots, x => ReferenceEquals(x, v));
            if (root >= 0) { Out.Write(kRoot); Out.Write(root); return; }
            if (_seen.TryGetValue(v, out int id)) { Out.Write(kSeen); Out.Write(id); return; }
            _seen[v] = _seen.Count;
            Out.Write(kNew);
            var t = v.GetType();
            Out.Write(t.AssemblyQualifiedName);
            if (t.IsValueType) { Struct(v, t); return; }   // a boxed value (a nullable's)
            if (t == typeof(string)) { Out.Write((string)v); return; }
            if (t.IsArray)
            {
                var a = (Array)v;
                if (a.Rank != 1) throw new NotSupportedException("arrays of more than one dimension");
                Out.Write(a.Length);
                var et = t.GetElementType();
                var raw = Blittable(et);
                if (raw.Unmanaged)
                    Bytes(a, raw);
                else
                    foreach (var e in a) Value(e, et);
                return;
            }
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            {
                var l = (IList)v;
                var et = t.GetGenericArguments()[0];
                Out.Write(l.Count);
                foreach (var e in l) Value(e, et);
                return;
            }
            if (t.IsGenericType && (t.GetGenericTypeDefinition() == typeof(Dictionary<,>) || t.GetGenericTypeDefinition() == typeof(HashSet<>)))
            {
                var ga = t.GetGenericArguments();
                var items = ((IEnumerable)v).Cast<object>().ToList();
                Out.Write(items.Count);
                foreach (var e in items)
                {
                    if (ga.Length == 2)
                    {
                        var et = e.GetType();
                        Value(et.GetProperty("Key").GetValue(e), ga[0]);
                        Value(et.GetProperty("Value").GetValue(e), ga[1]);
                    }
                    else
                        Value(e, ga[0]);
                }
                return;
            }
            foreach (var f in InstanceFields(t))
                Value(f.GetValue(v), f.FieldType);
        }

        private void Bytes(Array a, Raw raw)
        {
            var bytes = ArrayBytes(a, raw.Size);
            if (raw.Used == raw.Size)
                Out.Write(bytes);
            else
                for (int at = 0; at < bytes.Length; at += raw.Size)
                    Out.Write(bytes.Slice(at, raw.Used));
        }

        private void Struct(object v, Type t)
        {
            if (Nullable.GetUnderlyingType(t) != null) { Value(v, typeof(object)); return; }
            var raw = Blittable(t);
            if (raw.Unmanaged)
            {
                var a = Array.CreateInstance(t, 1);
                a.SetValue(v, 0);
                Bytes(a, raw);
                return;
            }
            foreach (var f in InstanceFields(t))
                Value(f.GetValue(v), f.FieldType);
        }
    }

    private sealed class Reader
    {
        public readonly BinaryReader In;
        private readonly List<object> _seen = new();
        private readonly object[] _roots;
        private readonly HashSet<FieldInfo> _without;
        private readonly int _pointer;   // (Raw.Stored)
        public Reader(BinaryReader r, object[] roots, HashSet<FieldInfo> without = null, int pointer = 0) =>
            (In, _roots, _without, _pointer) = (r, roots, without, pointer);

        // How many things follow: never more than what is left (read out of place, it would be any number).
        private int Count(int size)
        {
            int n = In.ReadInt32();
            return n >= 0 && (long)n * size <= In.BaseStream.Length - In.BaseStream.Position ? n : throw new InvalidDataException("made by another version of the game");
        }

        private void Bytes(Array a, Raw raw)
        {
            var bytes = ArrayBytes(a, raw.Size);
            int stored = raw.Stored(_pointer), kept = Math.Min(stored, raw.Size);
            if (stored == raw.Size)
                In.BaseStream.ReadExactly(bytes);
            else
                for (int at = 0; at < bytes.Length; at += raw.Size)
                {
                    In.BaseStream.ReadExactly(bytes.Slice(at, kept));
                    In.BaseStream.Position += stored - kept;
                }
        }

        /// <summary>The value read, put in <paramref name="into"/> when it can be (the same object, filled again).</summary>
        public object Value(Type declared, object into)
        {
            if (declared.IsValueType && Nullable.GetUnderlyingType(declared) == null)
                return Struct(declared, into);
            byte tag = In.ReadByte();
            switch (tag)
            {
                case kNull: return null;
                case kRoot: return _roots[In.ReadInt32()];
                case kSeen: return _seen[In.ReadInt32()];
            }
            var t = ClassOf(In.ReadString());
            if (declared != typeof(object) && !(Nullable.GetUnderlyingType(declared) ?? declared).IsAssignableFrom(t))
                throw new InvalidDataException($"a {t.Name} for a {declared.Name}");
            int id = _seen.Count;
            _seen.Add(null);
            if (t.IsValueType) { var bv = Struct(t, into); _seen[id] = bv; return bv; }
            if (t == typeof(string)) { var s = In.ReadString(); _seen[id] = s; return s; }
            if (t.IsArray)
            {
                var et = t.GetElementType();
                var raw = Blittable(et);
                int n = Count(raw.Unmanaged ? raw.Stored(_pointer) : 1);
                var a = into is Array ia && ia.GetType() == t && ia.Length == n ? ia : Array.CreateInstance(et, n);
                _seen[id] = a;
                if (raw.Unmanaged)
                    Bytes(a, raw);
                else
                    for (int i = 0; i < n; i++)
                        a.SetValue(Value(et, a.GetValue(i)), i);
                return a;
            }
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            {
                var l = into != null && into.GetType() == t ? (IList)into : (IList)Activator.CreateInstance(t);
                _seen[id] = l;
                var old = l.Cast<object>().ToList();
                l.Clear();
                var et = t.GetGenericArguments()[0];
                int n = Count(1);
                for (int i = 0; i < n; i++)
                    l.Add(Value(et, i < old.Count ? old[i] : null));
                return l;
            }
            if (t.IsGenericType && (t.GetGenericTypeDefinition() == typeof(Dictionary<,>) || t.GetGenericTypeDefinition() == typeof(HashSet<>)))
            {
                var d = into != null && into.GetType() == t ? into : Activator.CreateInstance(t);
                _seen[id] = d;
                t.GetMethod("Clear").Invoke(d, null);
                var ga = t.GetGenericArguments();
                int n = Count(1);
                var add = ga.Length == 2 ? t.GetMethod("Add", ga) : t.GetMethod("Add", new[] { ga[0] });
                for (int i = 0; i < n; i++)
                {
                    if (ga.Length == 2)
                    {
                        var k = Value(ga[0], null);
                        add.Invoke(d, new[] { k, Value(ga[1], null) });
                    }
                    else
                        add.Invoke(d, new[] { Value(ga[0], null) });
                }
                return d;
            }
            if (t == typeof(Triforge.Snes.Ppu.ExtImage))
                into = null;   // (never written over: the one there may be a picture of the game's, an item's icon)
            var o = into != null && into.GetType() == t ? into : RuntimeHelpers.GetUninitializedObject(t);
            _seen[id] = o;
            foreach (var f in InstanceFields(t))
            {
                if (_without != null && _without.Contains(f))
                    continue;
                object now = f.GetValue(o);
                object v = Value(f.FieldType, now);
                if (!ReferenceEquals(v, now) || f.FieldType.IsValueType)
                    f.SetValue(o, v);
            }
            return o;
        }

        private object Struct(Type t, object into)
        {
            if (Nullable.GetUnderlyingType(t) != null)
                return Value(typeof(object), null);
            var raw = Blittable(t);
            if (raw.Unmanaged)
            {
                var a = Array.CreateInstance(t, 1);
                Bytes(a, raw);
                return a.GetValue(0);
            }
            object v = into ?? RuntimeHelpers.GetUninitializedObject(t);   // boxed: filled, then given back
            foreach (var f in InstanceFields(t))
                f.SetValue(v, Value(f.FieldType, f.GetValue(v)));
            return v;
        }
    }
}
