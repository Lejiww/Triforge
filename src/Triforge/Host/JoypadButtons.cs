using System.Collections.Generic;

namespace Triforge.Host;

/// <summary>
/// The SNES joypad's buttons as the game frame takes them (ZeldaRtl.RunFrame's inputs, TF_HOLD's bits).
/// Bits 0-7 are the high byte after the NMI's bit reversal (B, Y, Select, Start, Up, Down, Left, Right),
/// bits 8-11 the low byte (A, X, L, R).
/// </summary>
public static class JoypadButtons
{
    public const int B      = 1 << 0;
    public const int Y      = 1 << 1;
    public const int Select = 1 << 2;
    public const int Start  = 1 << 3;
    public const int Up     = 1 << 4;
    public const int Down   = 1 << 5;
    public const int Left   = 1 << 6;
    public const int Right  = 1 << 7;
    public const int A      = 1 << 8;
    public const int X      = 1 << 9;
    public const int L      = 1 << 10;
    public const int R      = 1 << 11;

    public const int Directions = Up | Down | Left | Right;
    public const int All = 0xfff;

    /// <summary>"A+Up", or "None".</summary>
    public static string Names(int b)
    {
        var parts = new List<string>(6);
        if ((b & A) != 0) parts.Add("A");
        if ((b & B) != 0) parts.Add("B");
        if ((b & X) != 0) parts.Add("X");
        if ((b & Y) != 0) parts.Add("Y");
        if ((b & L) != 0) parts.Add("L");
        if ((b & R) != 0) parts.Add("R");
        if ((b & Start) != 0) parts.Add("Start");
        if ((b & Select) != 0) parts.Add("Select");
        if ((b & Up) != 0) parts.Add("Up");
        if ((b & Down) != 0) parts.Add("Down");
        if ((b & Left) != 0) parts.Add("Left");
        if ((b & Right) != 0) parts.Add("Right");
        return parts.Count > 0 ? string.Join("+", parts) : "None";
    }
}
