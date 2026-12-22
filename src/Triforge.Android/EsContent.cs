using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework.Content;

namespace Triforge.Droid;

/// <summary>
/// The game's content, its shaders made right for a phone as they are read. MonoGame writes them for the computers'
/// OpenGL and asks OpenGL ES for its middle precision (16 bits on most phones: not enough to find a pixel of a picture
/// 2000 pixels wide), and the ones reading a texture by a pixel's size (tex2Dgrad) name the computers' extension, which OpenGL
/// ES refuses. Both are changed in the text itself, each time by as many characters.
/// </summary>
internal sealed class EsContent(IServiceProvider services, string root) : ContentManager(services, root)
{
    private const string kStart = "#ifdef GL_ES\nprecision mediump float;\nprecision mediump int;\n#endif\n";
    private const string kGradient = "\n#if GL_ARB_shader_texture_lod\n", kGradientEnd = "#define texture2DProjGrad(a,b,c,d) texture2DProj(a,b)\n#endif\n";

    private const string kPrecision = "precision highp float;\nprecision highp int;\n";
    private const string kEsGradient = "#ifdef GL_EXT_shader_texture_lod\n#extension GL_EXT_shader_texture_lod : enable\n#define texture2DGrad texture2DGradEXT\n"
                                       + "#else\n#define texture2DGrad(a,b,c,d) texture2D(a,b)\n#endif\n";

    protected override Stream OpenStream(string assetName)
    {
        using var s = base.OpenStream(assetName);
        using var m = new MemoryStream();
        s.CopyTo(m);
        byte[] file = m.ToArray();
        return new MemoryStream(assetName.Contains("Shaders") ? ForPhones(file) : file);
    }

    /// <summary>A compiled shader file with its programs' headers written for OpenGL ES (its length unchanged).</summary>
    internal static byte[] ForPhones(byte[] file)
    {
        // (Latin 1: a character for each byte, whatever the file holds around the texts)
        string text = Encoding.Latin1.GetString(file);
        var made = new StringBuilder(text);
        foreach (string newLine in new[] { "\r\n", "\n" })   // (as the machine that built the content writes them)
        {
            string Of(string t) => t.Replace("\n", newLine);
            string start = Of(kStart), gradient = Of(kGradient), gradientEnd = Of(kGradientEnd);
            for (int at = text.IndexOf(start, StringComparison.Ordinal); at >= 0; at = text.IndexOf(start, at + 1, StringComparison.Ordinal))
            {
                int length = start.Length;
                string header = kPrecision;
                if (string.CompareOrdinal(text, at + length, gradient, 0, gradient.Length) == 0)
                {
                    length = text.IndexOf(gradientEnd, at, StringComparison.Ordinal) + gradientEnd.Length - at;
                    header = kEsGradient + kPrecision;
                }
                header = header.PadRight(length - 1) + "\n";
                for (int i = 0; i < length; i++)
                    made[at + i] = header[i];
            }
        }
        return Encoding.Latin1.GetBytes(made.ToString());
    }
}
