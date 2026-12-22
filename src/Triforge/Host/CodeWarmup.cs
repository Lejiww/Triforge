using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading;
using Triforge.Diagnostics;

namespace Triforge.Host;

/// <summary>
/// The program's code and the mods' made ready beside the game, once they are loaded. The runtime makes each method's
/// machine code at its first call, on the thread that calls it: a first time outdoors, a first fight, a mod's first
/// event held the picture for a few hundredths of a second, up to a tenth. Low threads do it ahead of the player, in the
/// order the layers come (the game's own code first). A generic method or type used with a value type (a list of places,
/// a search through it) has code of its own for it: those a method uses are found in its instructions and made with it.
/// </summary>
internal static class CodeWarmup
{
    private const BindingFlags All = BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Start(IEnumerable<Assembly> mods)
    {
        if (OperatingSystem.IsAndroid())   // (its code is made ready when the app is built)
            return;
        var own = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name is { } n && (n.StartsWith("Triforge", StringComparison.Ordinal) || n.StartsWith("MonoGame", StringComparison.Ordinal)))
            .OrderBy(a => a.GetName().Name switch { "Triforge.Game" => 0, "Triforge.Presentation" => 1, "Triforge" => 2, "Triforge.Api" => 3, "Triforge.Engine" => 4, _ => 5 });
        var types = new ConcurrentQueue<Type>(own.Concat(mods).Distinct().SelectMany(Types));
        int threads = Math.Clamp(Environment.ProcessorCount / 3, 1, 4), left = threads, made = 0;
        var clock = Stopwatch.StartNew();
        for (int i = 0; i < threads; i++)
            new Thread(() =>
            {
                var todo = new Stack<MethodBase>();
                while (types.TryDequeue(out var type))
                {
                    foreach (var m in Methods(type))
                        todo.Push(m);
                    while (todo.TryPop(out var m))
                    {
                        if (!Make(m))
                            continue;
                        Interlocked.Increment(ref made);
                        foreach (var used in Generics(m))
                            if (s_generics.TryAdd(used, true))
                            {
                                if (used is Type t)
                                    foreach (var its in Methods(t)) todo.Push(its);
                                else
                                    todo.Push((MethodBase)used);
                            }
                    }
                }
                if (Interlocked.Decrement(ref left) == 0)
                    GameLog.Log($"[START] {made} methods made ready beside the game in {clock.ElapsedMilliseconds} ms");
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "code warmup" }.Start();
    }

    // the generic methods and types already met, with their arguments
    private static readonly ConcurrentDictionary<MemberInfo, bool> s_generics = new();

    private static IEnumerable<MethodBase> Methods(Type type) =>
        type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All)).Where(m => !m.IsAbstract && !m.ContainsGenericParameters);

    private static bool Make(MethodBase m)
    {
        try
        {
            var type = m.DeclaringType is { IsGenericType: true } t ? t.GetGenericArguments() : Type.EmptyTypes;
            var own = m.IsGenericMethod ? m.GetGenericArguments() : Type.EmptyTypes;
            if (type.Length + own.Length == 0)
                RuntimeHelpers.PrepareMethod(m.MethodHandle);
            else
                RuntimeHelpers.PrepareMethod(m.MethodHandle, type.Concat(own).Select(a => a.TypeHandle).ToArray());
            return true;
        }
        catch (Exception) { return false; }   // (made at its first call then, as usual)
    }

    private static readonly OpCode[] s_short = new OpCode[256], s_long = new OpCode[256];

    static CodeWarmup()
    {
        foreach (var f in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            if (f.GetValue(null) is OpCode op)
                (op.Size == 1 ? s_short : s_long)[op.Value & 0xff] = op;
    }

    // What a method calls or makes that is generic over a value type: the generic methods, and the types whose methods it
    // uses.
    private static List<MemberInfo> Generics(MethodBase m)
    {
        var found = new List<MemberInfo>();
        try
        {
            if (m.GetMethodBody()?.GetILAsByteArray() is not { } il)
                return found;
            var type = m.DeclaringType is { IsGenericType: true } t ? t.GetGenericArguments() : null;
            var own = m.IsGenericMethod ? m.GetGenericArguments() : null;
            for (int at = 0; at < il.Length;)
            {
                var op = il[at] == 0xfe && at + 1 < il.Length ? s_long[il[at + 1]] : s_short[il[at]];
                at += op.Size;
                switch (op.OperandType)
                {
                    case OperandType.InlineMethod:
                    {
                        MethodBase used = null;
                        try { used = m.Module.ResolveMethod(BitConverter.ToInt32(il, at), type, own); }
                        catch (Exception) { }
                        if (used != null && !used.ContainsGenericParameters)
                        {
                            if (used.IsGenericMethod && OverValues(used.GetGenericArguments()))
                                found.Add(used);
                            // (of a list, a dictionary... what is called; of a type nobody names, the steps of a search
                            // or a script, all of it: called through its interface)
                            if (used.DeclaringType is { IsGenericType: true } its && !its.IsInterface && OverValues(its.GetGenericArguments()))
                                found.Add(its.IsVisible ? used : its);
                        }
                        at += 4;
                        break;
                    }
                    case OperandType.InlineSwitch: at += 4 + 4 * BitConverter.ToInt32(il, at); break;
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar: at += 1; break;
                    case OperandType.InlineVar: at += 2; break;
                    case OperandType.InlineI8 or OperandType.InlineR: at += 8; break;
                    default: at += 4; break;
                }
            }
        }
        catch (Exception) { }
        return found;
    }

    private static bool OverValues(Type[] arguments) => arguments.Any(a => a.IsValueType);

    private static IEnumerable<Type> Types(Assembly a)
    {
        Type[] all;
        try { all = a.GetTypes(); }
        catch (ReflectionTypeLoadException e) { all = e.Types; }
        return all.Where(t => t != null && !t.ContainsGenericParameters && !t.IsInterface);
    }
}
