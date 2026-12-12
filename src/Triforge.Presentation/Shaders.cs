using Triforge.ZeldaGame;

namespace Triforge.Presentation;

/// <summary>
/// Built-in screen shaders (Content/Shaders/Screen.fx) in two steps that can be combined: a Filter (how the
/// pixels are scaled, the ZSNES filters among them) then a Screen effect (what kind of screen shows them).
/// Settings: display.filter and display.screenEffect; the C version's GLSL shader files are not supported.
/// </summary>
internal static class Shaders
{
    // ---- Filter ----
    public static readonly string[] FilterNames =
        { "", "sharp", "smooth", "eagle", "scale2x", "2xsai", "super2xsai", "supereagle", "hq",
          "xbrz", "scale3x", "bicubic", "catmullrom", "mitchell", "bspline", "lanczos", "cas", "scalefx", "superxbr",
          "hq3x", "hq4x", "scalehq" };
    public static readonly string[] FilterLabels =
        { "Off", "Sharp", "Smooth", "Eagle", "Scale2x", "2xSaI", "Super 2xSaI", "Super Eagle", "HQ2x",
          "xBRZ", "Scale3x", "Bicubic", "Catmull-Rom", "Mitchell", "B-Spline", "Lanczos", "Sharpened smooth", "ScaleFX", "Super-xBR",
          "HQ3x", "HQ4x", "ScaleHQ" };
    private static readonly string[] kFilterTechniques =
        { null, "Sharp", "Sharp", "Eagle", "Scale2x", "Sharp", "Sharp", "Sharp", "Sharp",
          "Xbrz", "Scale3x", "Sharp", "Sharp", "Sharp", "Sharp", "Sharp", "Sharp", "Sharp", "Sharp",
          "Sharp", "Sharp", "Sharp" };

    // Filters run on the picture first, each pass Scale times the one before (Float: a high precision target for the
    // passes' data; Quad: a technique with its own vertex shader, which may read the chain's first pass and the game's
    // picture), then the filter's technique above (Sharp) takes their result to the screen's size. The smoothing
    // filters work at 2 or 3 times the picture, as on the emulators: drawn straight at a big screen's size their blends
    // spread over 6 pixels and more, a blur.
    public readonly record struct ChainPass(string Technique, int Scale, bool Float = false, bool Quad = true);
    private static readonly ChainPass[] kScaleFx =
        { new("ScaleFx0", 1, true), new("ScaleFx1", 1, true), new("ScaleFx2", 1), new("ScaleFx3", 1), new("ScaleFx4", 3) };
    private static readonly ChainPass[] kSuperXbr = { new("SuperXbr0", 1), new("SuperXbr1", 2) };   // (the 2p preset; pass 2 is the smoother 3p one's)
    // HQx (Shaders/Hqx.fx, LGPL): the pattern, then the table's blend at 2, 3 or 4 times
    private static readonly ChainPass[] kHq2x = { new("Hqx0", 1), new("Hqx2", 2) };
    private static readonly ChainPass[] kHq3x = { new("Hqx0", 1), new("Hqx3", 3) };
    private static readonly ChainPass[] kHq4x = { new("Hqx0", 1), new("Hqx4", 4) };
    private static readonly System.Collections.Generic.Dictionary<string, ChainPass[]> kTwice = new();

    /// <summary>The passes a filter runs before its own technique (null for a one-pass filter).</summary>
    public static ChainPass[] Chain(string filter)
    {
        if (!GameHost.PortAdditions)
            return null;
        int i = FilterIndex(filter);
        switch (FilterNames[i])
        {
            case "scalefx": return kScaleFx;
            case "superxbr": return kSuperXbr;
            case "hq": return kHq2x;
            case "hq3x": return kHq3x;
            case "hq4x": return kHq4x;
            case "smooth": case "2xsai": case "super2xsai": case "supereagle": case "scalehq":
            case "bicubic": case "catmullrom": case "mitchell": case "bspline": case "lanczos": case "cas":
                string technique = FilterNames[i] switch
                {
                    "smooth" => "Smooth", "2xsai" => "Sai", "super2xsai" => "Super2xSai", "supereagle" => "SuperEagle",
                    "scalehq" => "Hq", "bicubic" => "Bicubic", "catmullrom" => "CatmullRom", "mitchell" => "Mitchell",
                    "bspline" => "BSpline", "lanczos" => "Lanczos", _ => "Cas",
                };
                lock (kTwice)
                {
                    if (!kTwice.TryGetValue(technique, out var chain))
                        // the 2x filters (SaI, Eagle, ScaleHQ) at twice the picture, the plain interpolations at 3 times
                        kTwice[technique] = chain = new[] { new ChainPass(technique, technique is "Sai" or "Super2xSai" or "SuperEagle" or "Hq" ? 2 : 3, Quad: false) };
                    return chain;
                }
            default: return null;
        }
    }

    // Help of each choice (game fonts: letters, '.', ''' and '-' only).
    public static readonly string[] FilterHelp =
    {
        "No filter. Every pixel is drawn exactly as the Super Nintendo made it.",
        "Pixels stay crisp squares at any size. Only the seam between two pixels is softened so none looks bigger than the others.",
        "Smooths the whole picture like the interpolation of the ZSNES emulator. Softer but a bit blurry.",
        "Eagle from the ZSNES emulator. Doubles the picture and fills the corners of diagonal lines.",
        "Scale two times from the ZSNES emulator. Doubles the picture and rounds the stairs of diagonal lines.",
        "Two times SaI from the ZSNES emulator. Doubles the picture and smooths the edges of the drawings.",
        "Super two times SaI from the ZSNES emulator. Smoother edges than two times SaI.",
        "Super Eagle from the ZSNES emulator. Smooth edges with a softer blend of the colors.",
        "The true HQ two times of Maxim Stepin as in the ZSNES emulator. Smooth edges that stay sharp.",
        "The xBRZ smoothing of the emulators. Rounds the edges of every drawing and keeps the colors crisp. Worked out at the real size of your screen so it fits any scale up to six times and past.",
        "Scale three times from the AdvanceMAME emulator. Triples the picture and rounds the stairs of diagonal lines.",
        "Bicubic interpolation. Smooth like Smooth but with sharper edges.",
        "Catmull-Rom interpolation. A sharp bicubic that keeps the details.",
        "Mitchell interpolation. A balanced bicubic between sharp and soft.",
        "B-Spline interpolation. The softest bicubic with no ringing at all.",
        "Lanczos interpolation. The sharpest smooth scaling with a light ringing on the edges.",
        "Smooth scaling then a contrast adaptive sharpening like the one of FSR. Smooth but crisp.",
        "ScaleFX. Triples the picture and follows the slopes of the edges far. Keeps only the colors of the game.",
        "Super-xBR by Hyllian. Doubles the picture with smooth and clean edges then scales it to the screen.",
        "The true HQ three times of Maxim Stepin. Triples the picture with smooth edges that stay sharp.",
        "The true HQ four times of Maxim Stepin. The finest of the HQ filters.",
        "ScaleHQ. An edge smoothing close to the HQ filters but softer.",
    };

    // ---- Screen effect ----
    public static readonly string[] EffectNames = { "", "scanlines", "crt", "lcd", "ntsc", "ntsc+crt",
        "crt-lottes", "aperture", "shadowmask", "slotmask", "ntsc+lottes", "gameboy", "vhs", "bloom", "grayscale", "sepia" };
    public static readonly string[] EffectLabels = { "Off", "Scanlines", "CRT", "LCD", "NTSC", "NTSC CRT",
        "CRT Lottes", "Aperture grille", "Shadow mask", "Slot mask", "NTSC CRT Lottes", "Game Boy", "VHS", "Bloom", "Black and white", "Sepia" };
    private static readonly string[][] kEffectTechniques =
        { null, new[] { "Scanlines" }, new[] { "Crt" }, new[] { "Lcd" }, new[] { "Ntsc" }, new[] { "Ntsc", "Crt" },
          new[] { "CrtLottes" }, new[] { "ApertureGrille" }, new[] { "ShadowMask" }, new[] { "SlotMask" }, new[] { "Ntsc", "CrtLottes" },
          new[] { "GameBoy" }, new[] { "Vhs" }, new[] { "Bloom" }, new[] { "Grayscale" }, new[] { "Sepia" } };

    public static readonly string[] EffectHelp =
    {
        "No screen effect. Works with any filter.",
        "Adds dark lines between the rows of pixels like an old television.",
        "Looks like an old curved television with scanlines and colored stripes and a soft glow.",
        "Shows a fine grid between the pixels like the screen of a handheld console.",
        "Looks like a Super Nintendo plugged in a television through the composite cable. Colors bleed a little sideways.",
        "The composite cable look shown on an old curved television. The most like the real thing.",
        "A curved television in the manner of the CRT shader of Timothy Lottes. Soft beams and sharp scanlines and a shadow mask.",
        "The flat screen of a Trinitron television. Thin red green and blue stripes with scanlines.",
        "The dots of a classic television. Red green and blue dots in triangles with scanlines.",
        "The slots of an arcade monitor. Stripes broken into small bricks with scanlines.",
        "The composite cable look on the Lottes television.",
        "The four green shades of the first Game Boy with its pixel grid.",
        "An old video tape. Colors bleed and a band of noise rolls down the picture.",
        "The bright parts of the picture glow softly over their surroundings.",
        "The picture in black and white.",
        "The picture in the brown tones of an old photograph.",
    };

    public static int FilterIndex(string name) => Index(FilterNames, name);
    public static int EffectIndex(string name) => Index(EffectNames, name);

    private static int Index(string[] names, string name)
    {
        int i = System.Array.IndexOf(names, (name ?? "").Trim().ToLowerInvariant());
        return i < 0 ? 0 : i;
    }

    /// <summary>The shader passes to run, filter first (empty = draw the pixels as they are).</summary>
    public static System.Collections.Generic.List<string> Passes(string filter, string effect)
    {
        var passes = new System.Collections.Generic.List<string>();
        if (!GameHost.PortAdditions)
            return passes;
        if (kFilterTechniques[FilterIndex(filter)] is string f)
            passes.Add(f);
        if (kEffectTechniques[EffectIndex(effect)] is string[] e)
            passes.AddRange(e);
        return passes;
    }
}
