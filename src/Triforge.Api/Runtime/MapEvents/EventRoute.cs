using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Modding;

/// <summary>
/// A move route's steps (RPG Maker's "Set move route"), each one a line of words: "Up", "Face Link", "Jump 1 0",
/// "Wait 30", "Speed 3", "Through on"... The same words for an event's own route (its page's) and for the command; Link
/// takes the steps he can (moving, facing, turning, waiting, hidden or shown).
/// </summary>
internal static class EventRoute
{
    /// <summary>A step's kind: its words (with "{0}" / "{1}" for its numbers), what it does, whether Link takes it.</summary>
    internal sealed record StepKind(string Words, string Group, string Help, bool ForLink, int Numbers = 0, int Min = 0, int Max = 0, int Default = 0);

    public static readonly StepKind[] Kinds =
    {
        new("Up", "Move", "One tile up", true),
        new("Down", "Move", "One tile down", true),
        new("Left", "Move", "One tile left", true),
        new("Right", "Move", "One tile right", true),
        new("Forward", "Move", "One tile the way it faces", true),
        new("Random step", "Move", "One tile any way", true),
        new("Toward Link", "Move", "One tile toward Link", false),
        new("Away from Link", "Move", "One tile away from Link", false),
        new("Jump {0} {1}", "Move", "A jump, so many tiles across and down (0 0: on the spot)", false, 2, -8, 8, 0),
        new("Face up", "Face", "Turns to face up", true),
        new("Face down", "Face", "Turns to face down", true),
        new("Face left", "Face", "Turns to face left", true),
        new("Face right", "Face", "Turns to face right", true),
        new("Face Link", "Face", "Turns toward Link", false),
        new("Face away from Link", "Face", "Turns its back to Link", false),
        new("Turn left", "Face", "A quarter turn to the left", true),
        new("Turn right", "Face", "A quarter turn to the right", true),
        new("Turn around", "Face", "A half turn", true),
        new("Wait {0}", "Other", "Waits so many frames (60: a second)", true, 1, 1, 6000, 30),
        new("Speed {0}", "Other", "How fast it walks: 1 slow, 2 normal, 3 fast, 4 very fast", false, 1, 1, 4, 2),
        new("Through on", "Other", "Goes through walls and Link", false),
        new("Through off", "Other", "Walls and Link stop it again", false),
        new("Stepping on", "Other", "Its steps shown even standing", false),
        new("Stepping off", "Other", "Still while it stands", false),
        new("Fixed facing on", "Other", "Keeps facing the same way as it moves", false),
        new("Fixed facing off", "Other", "Faces the way it moves again", false),
        new("Hide", "Other", "Not seen (it still moves)", true),
        new("Show", "Other", "Seen again", true),
    };

    /// <summary>A step read: its kind and numbers (null: words not known, skipped).</summary>
    public static (StepKind Kind, int A, int B)? Read(string step)
    {
        string s = (step ?? "").Trim();
        foreach (var k in Kinds)
        {
            if (k.Numbers == 0) { if (string.Equals(s, k.Words, StringComparison.OrdinalIgnoreCase)) return (k, 0, 0); continue; }
            string head = k.Words[..k.Words.IndexOf('{')].Trim();
            if (!s.StartsWith(head + " ", StringComparison.OrdinalIgnoreCase)) continue;
            var n = s[head.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int a = n.Length > 0 && int.TryParse(n[0], out int x) ? Math.Clamp(x, k.Min, k.Max) : k.Default;
            int b = n.Length > 1 && int.TryParse(n[1], out int y) ? Math.Clamp(y, k.Min, k.Max) : k.Default;
            return (k, a, b);
        }
        return null;
    }

    /// <summary>A step's words with its numbers.</summary>
    public static string Write(StepKind k, int a = 0, int b = 0) => k.Numbers == 0 ? k.Words : string.Format(k.Words, a, b);

    /// <summary>The steps of a command's text (one a line).</summary>
    public static List<string> Lines(string text) => (text ?? "").Replace("\r", "").Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

    /// <summary>The steps in a line (the commands' list).</summary>
    public static string Short(IReadOnlyList<string> steps, int most = 6) =>
        steps.Count == 0 ? "(no step)" : string.Join(", ", steps.Take(most)) + (steps.Count > most ? $", ... ({steps.Count} steps)" : "");

    // a way (0 up, 1 down, 2 left, 3 right: the API's Facing) as a step of one tile
    public static (int Dx, int Dy) Delta(int way) => way switch { 0 => (0, -1), 1 => (0, 1), 2 => (-1, 0), _ => (1, 0) };
    public static int TurnLeft(int way) => way switch { 0 => 2, 2 => 1, 1 => 3, _ => 0 };
    public static int TurnRight(int way) => way switch { 0 => 3, 3 => 1, 1 => 2, _ => 0 };
    public static int Back(int way) => way switch { 0 => 1, 1 => 0, 2 => 3, _ => 2 };

    /// <summary>The way from one point toward another (the longer side first).</summary>
    public static int Toward(int dx, int dy) => Math.Abs(dx) >= Math.Abs(dy) ? (dx < 0 ? 2 : 3) : (dy < 0 ? 0 : 1);
}
