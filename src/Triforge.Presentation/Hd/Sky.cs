using System;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Hd;

/// <summary>What falls from the sky (<see cref="SkyFx.Fall"/>).</summary>
internal enum FallKind { None, Rain, Snow }

/// <summary>
/// The sky over the game, set by a mod (a weather, a time of day): the clouds' cover and their wind, rain or snow
/// falling over the picture, lightning. Drawn by the engine in HD over the game's picture (never over the HUD),
/// whatever the game's own rain does; the cloud cover drives the HD cloud shadows and the clouds mirrored in the
/// HD water (when the player has them on). Nothing here changes the game itself.
/// </summary>
internal static class SkyFx
{
    /// <summary>How much of the sky the clouds cover, 0 clear (no cloud at all) .. 1 overcast (no gap left: no sun anywhere); null: the engine's own (a few clouds).</summary>
    public static float? CloudCover { get; set; }

    /// <summary>The wind: how fast the clouds drift and how slanted the rain and snow fall (1 the engine's, 0 calm, up to 4).</summary>
    public static float Wind { get; set; } = 1f;

    /// <summary>What falls, and how much (0 .. 1: a few drops .. a downpour).</summary>
    public static FallKind Fall { get; private set; }
    public static float Amount { get; private set; }

    public static void SetFall(FallKind what, float amount)
    {
        Fall = what;
        Amount = what == FallKind.None ? 0f : Math.Clamp(amount, 0f, 1f);
    }

    /// <summary>A flash of lightning over the whole picture, fading in about half a second.</summary>
    public static void Flash(float strength = 1f) => FlashLevel = Math.Max(FlashLevel, Math.Clamp(strength, 0f, 1.5f) * FlashScale);

    /// <summary>How strong a flash may be: the player's "Dim flashes" softens every one of them as it does the game's own (3 for 14).</summary>
    public static float FlashScale => SettingsStore.General.System.DimFlashes ? 3f / 14f : 1f;

    public static float FlashLevel;

    /// <summary>Engine: once per drawn picture, the flash fades.</summary>
    public static float TakeFlash()
    {
        float f = FlashLevel;
        FlashLevel = Math.Max(0f, FlashLevel - 0.06f);
        return f;
    }

    /// <summary>
    /// The game's own rain on the story's rainy night (its overlay added over the picture: the drops, the dark of the
    /// night and the flashes of lightning) not drawn, a mod drawing its own instead (<see cref="SetFall"/>,
    /// <see cref="GradeFx.Darkness"/>, <see cref="Flash"/>). Drawing only: the game runs as it does (its thunder
    /// heard, Misery Mire's rain kept).
    /// </summary>
    public static bool HideGameRain { get; set; }

    /// <summary>A rainbow: the centre of its circle in the world (pixels), its radius and its strength (0: none).</summary>
    public static float RainbowX, RainbowY, RainbowRadius, RainbowStrength;

    public static void SetRainbow(float x, float y, float radius, float strength)
    {
        (RainbowX, RainbowY, RainbowRadius) = (x, y, Math.Max(1f, radius));
        RainbowStrength = Math.Clamp(strength, 0f, 1f);
    }

    public static bool IsSet => CloudCover != null || Fall != FallKind.None || FlashLevel > 0f || Wind != 1f || RainbowStrength > 0f;

    /// <summary>Back to the engine's sky.</summary>
    public static void Reset()
    {
        HideGameRain = false;
        RainbowStrength = 0f;
        CloudCover = null;
        Wind = 1f;
        Fall = FallKind.None;
        Amount = 0f;
        FlashLevel = 0f;
    }
}

/// <summary>
/// A color grade over the game's picture (never the HUD and the text boxes), set by a mod: the light of an hour
/// (a tint, the night's darkness with light around Link), a season's colors (the greens turned toward autumn, the
/// ground whitened by snow), fog. Drawn in HD by the engine; nothing here changes the game itself.
/// </summary>
internal static class GradeFx
{
    /// <summary>The picture's colors multiplied (1, 1, 1: as they are).</summary>
    public static float Red = 1f, Green = 1f, Blue = 1f;

    /// <summary>Color saturation (1 as it is, 0 grey, up to 2).</summary>
    public static float Saturation { get; set; } = 1f;

    /// <summary>The night: 0 none .. 1 dark (a dim blue world) .. 2 a deep night (half as bright again) .. 5 nearly
    /// black, with
    /// <see cref="LightRadius"/> around Link.</summary>
    public static float Darkness { get; set; }

    /// <summary>The light Link carries in the dark, its radius in game pixels (0: none); warm by <see cref="LightWarmth"/> (0 .. 1).</summary>
    public static float LightRadius { get; set; }
    public static float LightWarmth { get; set; } = 0.6f;

    /// <summary>Fog over the picture, 0 none .. 1 thick, drifting in banks; its color (0 .. 1 each).</summary>
    public static float Fog { get; set; }
    public static float FogRed = 0.86f, FogGreen = 0.89f, FogBlue = 0.92f;

    /// <summary>The greens of the picture (grass, leaves) turned toward autumn's yellows and reds, 0 .. 1.</summary>
    public static float Autumn { get; set; }

    /// <summary>The ground (greens and earth tones) whitened as under snow, 0 .. 1.</summary>
    public static float Snow { get; set; }

    /// <summary>The picture faded toward black over the rest of the grade: 1 shown .. 0 black. Kept until changed
    /// (<see cref="Reset"/> leaves it): a cutscene's fade, whatever look the hour gives the picture.</summary>
    public static float Fade { get; set; } = 1f;

    public static bool IsSet => Red != 1f || Green != 1f || Blue != 1f || Saturation != 1f || Darkness > 0f
        || Fog > 0f || Autumn > 0f || Snow > 0f || Fade < 1f;

    /// <summary>Back to the picture as it is.</summary>
    public static void Reset()
    {
        Red = Green = Blue = Saturation = 1f;
        Darkness = LightRadius = Fog = Autumn = Snow = 0f;
        LightWarmth = 0.6f;
        FogRed = 0.86f; FogGreen = 0.89f; FogBlue = 0.92f;
    }
}
