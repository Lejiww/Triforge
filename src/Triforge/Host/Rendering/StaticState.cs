using System;
using System.Collections.Generic;
using System.Reflection;

namespace Triforge.Host.Rendering;

/// <summary>A static field <see cref="StaticState"/> leaves alone: what it holds goes on through a picture drawn on the side.</summary>
[AttributeUsage(AttributeTargets.Field)]
internal sealed class KeptThroughAttribute : Attribute { }

/// <summary>
/// The state some classes keep in their static fields (values, which objects, and the contents of arrays of values), taken and put
/// back whole: a picture drawn on the side (an options' live preview) moves the world map's camera and zoom as the
/// game's own picture does; put back after it, the game's go on as if it had not been drawn.
/// </summary>
internal sealed class StaticState
{
    private const int kMaxArray = 1 << 16;
    private readonly List<(FieldInfo Field, object Value)> _values = new();

    private StaticState() { }

    /// <summary>The state of these classes now.</summary>
    public static StaticState Take(params Type[] types)
    {
        var s = new StaticState();
        foreach (var t in types)
            foreach (var f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (f.IsLiteral || f.IsDefined(typeof(KeptThroughAttribute)))
                    continue;
                var ft = f.FieldType;
                if (ft.IsArray && ft.GetElementType()!.IsValueType && f.GetValue(null) is Array a)
                {
                    if (a.Length <= kMaxArray)
                        s._values.Add((f, a.Clone()));
                    // (a bigger one is a working buffer, filled again whenever used: the world map's own)
                }
                else if (!f.IsInitOnly)
                    s._values.Add((f, f.GetValue(null)));   // (a value, or which object: the textures shown)
            }
        return s;
    }

    /// <summary>Everything as it was taken (arrays filled again in place).</summary>
    public void PutBack()
    {
        foreach (var (f, v) in _values)
        {
            if (v is Array saved)
            {
                if (f.GetValue(null) is Array now && now.Length == saved.Length)
                    Array.Copy(saved, now, saved.Length);
                else if (!f.IsInitOnly)
                    f.SetValue(null, saved.Clone());
            }
            else
                f.SetValue(null, v);
        }
    }
}
