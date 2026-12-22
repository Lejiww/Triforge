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
public static class PortState
{
    private static readonly Type[] kTypes =
    {
        typeof(OpenWorld), typeof(OwExtTilemap), typeof(OwLayout), typeof(OwBigArea), typeof(ExtSpriteSlots),
        typeof(ExtAncillaSlots), typeof(DoorSlots), typeof(DungBigRoom), typeof(RoomStore), typeof(RoomFrame),
        typeof(PaletteFade), typeof(ViewReach), typeof(DungeonWideView), typeof(ExtCamera), typeof(ExtStats),
        typeof(HeldItem), typeof(ItemOrigin), typeof(OamOwners), typeof(Hud), typeof(Ending), typeof(Player),
    };

    // Kept by the classes listed but not state: data loaded once (a mod's definitions are the same in every game
    // sharing the frames), scratch buffers.
    private static readonly HashSet<string> kSkip = new()
    {
        "RoomFrame.Rooms", "RoomStore.DataOffs", "RoomStore.DoorOffs", "RoomStore.HeaderOffs", "RoomStore.SpriteOffs",
        "RoomStore.SecretOffs", "RoomStore.TeleMsg", "DungBigRoom.s_defs", "OpenWorld.s_saveBg2",
    };

    private static List<FieldInfo> s_fields;

    private static List<FieldInfo> Fields() => s_fields ??= kTypes
        .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        .Where(f => !f.IsLiteral && IsState(f.FieldType) && !kSkip.Contains(f.DeclaringType.Name + "." + f.Name)
                    && !(f.IsInitOnly && f.Name.Length > 1 && f.Name[0] == 'k' && char.IsUpper(f.Name[1])))
        .ToList();

    private static bool IsState(Type t) => !typeof(Delegate).IsAssignableFrom(t) && !t.IsInterface && t != typeof(object)
                                           && !t.IsPointer && t != typeof(Type) && !typeof(Stream).IsAssignableFrom(t);

    // The game's memory is the console's state (in the SNES part already): written as a reference to it.
    private static object[] Roots() => new object[] { Ram.g_ram, Ram.sram, ZeldaRtl.Env?.ram, ZeldaRtl.Env?.sram, ZeldaRtl.Env?.ppu, ZeldaRtl.Env?.dma };

    public static byte[] Capture()
    {
        if (!GameHost.PortAdditions)
            return null;
        var ms = new MemoryStream();
        var w = new Writer(new BinaryWriter(ms), Roots());
        var fields = Fields();
        w.Out.Write(fields.Count);
        foreach (var f in fields)
        {
            w.Out.Write(f.DeclaringType.Name + "." + f.Name);
            w.Value(f.GetValue(null), f.FieldType);
        }
        w.Out.Flush();
        return ms.ToArray();
    }

    public static void Restore(byte[] data)
    {
        if (data == null)
            return;
        var r = new Reader(new BinaryReader(new MemoryStream(data)), Roots());
        var byName = Fields().ToDictionary(f => f.DeclaringType.Name + "." + f.Name);
        int n = r.In.ReadInt32();
        for (int i = 0; i < n; i++)
        {
            var f = byName[r.In.ReadString()];
            object now = f.GetValue(null);
            object v = r.Value(f.FieldType, now);
            if (f.FieldType.IsValueType ? !f.IsInitOnly : !ReferenceEquals(v, now))
            {
                if (f.IsInitOnly)   // a readonly object replaced: its size changed (an array)
                    throw new InvalidDataException($"{f.DeclaringType.Name}.{f.Name}: cannot be put back in place");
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
    private static readonly Dictionary<Type, (bool Unmanaged, int Size)> s_blittable = new();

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

    // An unmanaged value type (no references): its bytes copied as they are.
    private static (bool Unmanaged, int Size) Blittable(Type t)
    {
        lock (s_blittable)
        {
            if (s_blittable.TryGetValue(t, out var b))
                return b;
            bool un = t.IsValueType && !(bool)typeof(RuntimeHelpers).GetMethod(nameof(RuntimeHelpers.IsReferenceOrContainsReferences))
                                                  .MakeGenericMethod(t).Invoke(null, null);
            int size = un ? (int)typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf)).MakeGenericMethod(t).Invoke(null, null) : 0;
            return s_blittable[t] = (un, size);
        }
    }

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
                var (un, size) = Blittable(et);
                if (un)
                    Out.Write(ArrayBytes(a, size));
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

        private void Struct(object v, Type t)
        {
            if (Nullable.GetUnderlyingType(t) != null) { Value(v, typeof(object)); return; }
            var (un, size) = Blittable(t);
            if (un)
            {
                var a = Array.CreateInstance(t, 1);
                a.SetValue(v, 0);
                Out.Write(ArrayBytes(a, size));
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
        public Reader(BinaryReader r, object[] roots) => (In, _roots) = (r, roots);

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
            var t = Type.GetType(In.ReadString(), true);
            int id = _seen.Count;
            _seen.Add(null);
            if (t.IsValueType) { var bv = Struct(t, into); _seen[id] = bv; return bv; }
            if (t == typeof(string)) { var s = In.ReadString(); _seen[id] = s; return s; }
            if (t.IsArray)
            {
                int n = In.ReadInt32();
                var et = t.GetElementType();
                var a = into is Array ia && ia.GetType() == t && ia.Length == n ? ia : Array.CreateInstance(et, n);
                _seen[id] = a;
                var (un, size) = Blittable(et);
                if (un)
                    In.BaseStream.ReadExactly(ArrayBytes(a, size));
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
                int n = In.ReadInt32();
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
                int n = In.ReadInt32();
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
            var o = into != null && into.GetType() == t ? into : RuntimeHelpers.GetUninitializedObject(t);
            _seen[id] = o;
            foreach (var f in InstanceFields(t))
            {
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
            var (un, size) = Blittable(t);
            if (un)
            {
                var a = Array.CreateInstance(t, 1);
                In.BaseStream.ReadExactly(ArrayBytes(a, size));
                return a.GetValue(0);
            }
            object v = into ?? RuntimeHelpers.GetUninitializedObject(t);   // boxed: filled, then given back
            foreach (var f in InstanceFields(t))
                f.SetValue(v, Value(f.FieldType, f.GetValue(v)));
            return v;
        }
    }
}
