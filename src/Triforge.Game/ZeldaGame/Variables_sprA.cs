using System;

namespace Triforge.ZeldaGame;

/// <summary>RAM accessors needed by the sprite_main.c (lines &lt; 13000) port.</summary>
public static partial class Ram
{
    public static readonly RamByteArray beamos_y_hi = new RamByteArray(g_ram, 0x1FF00);
}
