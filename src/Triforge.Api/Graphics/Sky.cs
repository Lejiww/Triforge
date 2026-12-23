using Triforge.Presentation.Hd;

namespace Triforge.Api;

/// <summary>What falls from the sky (<see cref="Sky.Fall"/>).</summary>
public enum Precipitation { None, Rain, Snow }

/// <summary>
/// The sky over the game (<see cref="GraphicsRegistry.Sky"/>), set by a mod (a weather, a time of day): the clouds'
/// cover and their wind, rain or snow falling over the picture, lightning. Drawn by the engine in HD over the game's
/// picture (never over the HUD), whatever the game's own rain does; the cloud cover drives the HD cloud shadows and
/// the clouds mirrored in the HD water (when the player has them on). Nothing here changes the game itself.
/// </summary>
public sealed class Sky
{
    /// <summary>The one Sky (<c>Game.Graphics</c> gives it).</summary>
    internal static readonly Sky Instance = new();

    private Sky() { }

    /// <summary>How much of the sky the clouds cover, 0 clear (no cloud at all) .. 1 overcast (no gap left: no sun anywhere); null: the engine's own (a few clouds).</summary>
    public float? CloudCover { get => SkyFx.CloudCover; set => SkyFx.CloudCover = value; }

    /// <summary>The wind: how fast the clouds drift and how slanted the rain and snow fall (1 the engine's, 0 calm, up to 4),
    /// blowing to the right; negative, to the left (the clouds, the rain and the snow all go that way).</summary>
    public float Wind { get => SkyFx.Wind; set => SkyFx.Wind = value; }

    /// <summary>What falls (<see cref="SetFall"/>).</summary>
    public Precipitation Fall => (Precipitation)SkyFx.Fall;

    /// <summary>How much falls, 0 .. 1: a few drops .. a downpour (<see cref="SetFall"/>).</summary>
    public float Amount => SkyFx.Amount;

    /// <summary>Makes rain or snow fall over the picture, <paramref name="amount"/> 0 .. 1 (a few drops .. a downpour); <see cref="Precipitation.None"/> stops it.</summary>
    public void SetFall(Precipitation what, float amount) => SkyFx.SetFall((FallKind)what, amount);

    /// <summary>A flash of lightning over the whole picture, fading in about half a second (<paramref name="strength"/> 0 .. 1.5); the player's "Dim flashes" softens it.</summary>
    public void Flash(float strength = 1f) => SkyFx.Flash(strength);

    /// <summary>
    /// The game's own rain on the story's rainy night (its overlay added over the picture: the drops, the dark of the
    /// night and the flashes of lightning) not drawn, a mod drawing its own instead (<see cref="SetFall"/>,
    /// <see cref="ScreenGrade.Darkness"/>, <see cref="Flash"/>). Drawing only: the game runs as it does (its thunder
    /// heard, Misery Mire's rain kept).
    /// </summary>
    public bool HideGameRain { get => SkyFx.HideGameRain; set => SkyFx.HideGameRain = value; }

    /// <summary>
    /// A rainbow drawn in HD over the land (the game's sprites and the HUD stay clear of it): the circle it is part of,
    /// centred at (<paramref name="x"/>, <paramref name="y"/>) in the world (pixels; below the view, its arc spans
    /// the sky), <paramref name="radius"/> pixels, its 7 colors from red outside to violet inside, a faint second bow
    /// outside it with its colors the other way, the sky lighter inside, its feet fading into the haze;
    /// <paramref name="strength"/> 0 .. 1 (0: none). Set it each frame to move it (a far rainbow moves less than the
    /// land: a part of the camera's move only).
    /// </summary>
    public void SetRainbow(float x, float y, float radius, float strength) => SkyFx.SetRainbow(x, y, radius, strength);

    /// <summary>The rainbow's strength now, 0: none (<see cref="SetRainbow"/>).</summary>
    public float Rainbow => SkyFx.RainbowStrength;

    /// <summary>Back to the engine's sky.</summary>
    public void Reset() => SkyFx.Reset();
}

/// <summary>
/// A color grade over the game's picture (<see cref="GraphicsRegistry.Grade"/>; never the HUD and the text boxes), set
/// by a mod: the light of an hour (a tint, the night's darkness with light around Link), a season's colors (the greens
/// turned toward autumn, the ground whitened by snow), fog. Drawn in HD by the engine; nothing here changes the game
/// itself.
/// </summary>
public sealed class ScreenGrade
{
    /// <summary>The one ScreenGrade (<c>Game.Graphics</c> gives it).</summary>
    internal static readonly ScreenGrade Instance = new();

    private ScreenGrade() { }

    /// <summary>The picture's red multiplied (1: as it is).</summary>
    public float Red { get => GradeFx.Red; set => GradeFx.Red = value; }

    /// <summary>The picture's green multiplied (1: as it is).</summary>
    public float Green { get => GradeFx.Green; set => GradeFx.Green = value; }

    /// <summary>The picture's blue multiplied (1: as it is).</summary>
    public float Blue { get => GradeFx.Blue; set => GradeFx.Blue = value; }

    /// <summary>Color saturation (1 as it is, 0 gray, up to 2).</summary>
    public float Saturation { get => GradeFx.Saturation; set => GradeFx.Saturation = value; }

    /// <summary>The night: 0 none .. 1 dark (a dim blue world) .. 2 a deep night (half as bright again) .. 5 nearly
    /// black, with <see cref="LightRadius"/> around Link.</summary>
    public float Darkness { get => GradeFx.Darkness; set => GradeFx.Darkness = value; }

    /// <summary>The light Link carries in the dark, its radius in game pixels (0: none).</summary>
    public float LightRadius { get => GradeFx.LightRadius; set => GradeFx.LightRadius = value; }

    /// <summary>How warm Link's light is, 0 .. 1 (0.6 the engine's).</summary>
    public float LightWarmth { get => GradeFx.LightWarmth; set => GradeFx.LightWarmth = value; }

    /// <summary>Fog over the picture, 0 none .. 1 thick, drifting in banks.</summary>
    public float Fog { get => GradeFx.Fog; set => GradeFx.Fog = value; }

    /// <summary>The fog's red, 0 .. 1.</summary>
    public float FogRed { get => GradeFx.FogRed; set => GradeFx.FogRed = value; }

    /// <summary>The fog's green, 0 .. 1.</summary>
    public float FogGreen { get => GradeFx.FogGreen; set => GradeFx.FogGreen = value; }

    /// <summary>The fog's blue, 0 .. 1.</summary>
    public float FogBlue { get => GradeFx.FogBlue; set => GradeFx.FogBlue = value; }

    /// <summary>The greens of the picture (grass, leaves) turned toward autumn's yellows and reds, 0 .. 1.</summary>
    public float Autumn { get => GradeFx.Autumn; set => GradeFx.Autumn = value; }

    /// <summary>The ground (greens and earth tones) whitened as under snow, 0 .. 1.</summary>
    public float Snow { get => GradeFx.Snow; set => GradeFx.Snow = value; }

    /// <summary>The picture faded toward black over the rest of the grade: 1 shown .. 0 black. Kept until changed
    /// (<see cref="Reset"/> leaves it): a cutscene's fade, whatever look another mod gives the picture.</summary>
    public float Fade { get => GradeFx.Fade; set => GradeFx.Fade = System.Math.Clamp(value, 0f, 1f); }

    /// <summary>Back to the picture as it is (the <see cref="Fade"/> kept).</summary>
    public void Reset() => GradeFx.Reset();
}
