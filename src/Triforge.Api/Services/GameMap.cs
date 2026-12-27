using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The game's own map of the world (X outdoors), for a mod's marks on it: whether it is shown, and where
/// a world point shows on it now (zoomed in or out, scrolled), as the game places its crystals' and pendants' marks.
/// Draw the marks with <see cref="GraphicsRegistry.DrawScreen"/> while <see cref="IsOpen"/>. Read only.
/// </summary>
public sealed partial class GameMap
{
    /// <summary>The one GameMap (<c>Game</c> gives it).</summary>
    internal static readonly GameMap Instance = new();

    private GameMap() { }

    /// <summary>The map is on the screen (from its fade in to its fade out).</summary>
    public bool IsOpen => main_module_index == 14 && submodule_index == 7 && overworld_map_state is 4 or 5;

    /// <summary>The world's map is the screen: X's (with its fades in and out) or the flute's, where Link picks where
    /// the bird takes him. Seen from above the clouds: nothing of the weather falls on it.</summary>
    public bool IsShown => main_module_index == 14 && submodule_index is 7 or 0x0a;

    /// <summary>How the Real world map looks now (its night, sky, snow, autumn), set by a mod while it shows.</summary>
    public MapLook Look => MapLook.Instance;

    // ---- the places Link has been to ----

    /// <summary>Link has been to this screen of the overworld (0-63 the Light World, 64-127 the Dark World) in this game
    /// file: a large area counts for its four screens. Kept with the game file.</summary>
    public bool IsExplored(AreaId screen) => Engine.Play.ExploredPlaces.Has((int)screen);

    /// <summary>Counts an area as explored, as if Link had been there (its number as the game gives it: a large
    /// area's top left screen, + 0x40 in the Dark World; its four screens with it).</summary>
    public void Explore(AreaId area) => Engine.Play.ExploredPlaces.Explore((int)area);

    /// <summary>Forgets every place (as a new game file).</summary>
    public void ForgetExplored() => Engine.Play.ExploredPlaces.Forget();

    // The engine keeps them with the game file, mods or not (ExploredPlaces); a state with the mods' data has its own.
    internal void ToFileData() => Modding.ModLoader.CoreFileData.Set("Overworld.Explored", Engine.Play.ExploredPlaces.All);

    internal void FromState()
    {
        if (Modding.ModLoader.CoreFileData.Get<int[]>("Overworld.Explored") is { } list)
            Engine.Play.ExploredPlaces.All = list;
    }

    /// <summary>The Dark World's map is the one shown.</summary>
    public bool IsDarkWorld => (overworld_screen_index & 0x40) != 0 || ModWorldRegistry.Instance.Current?.GameMapAt is (_, _, true);

    /// <summary>Where world point (<paramref name="x"/>, <paramref name="y"/>) (overworld pixels, the same in both
    /// worlds) shows on the map: a point of the game's view; false when it is off the part shown.</summary>
    public bool ScreenPoint(int x, int y, out int sx, out int sy) => Messaging.WorldMap_PointOf(x, y, out sx, out sy);

    // ---- the map of the panel beside the game ----

    private readonly System.Collections.Generic.List<System.Action<Presentation.Ui.UiPainter, System.Func<float, float, Microsoft.Xna.Framework.Vector2>>> _onPanel = new();

    /// <summary>
    /// Draws on the map of the panel beside the game too (a second screen, or under the picture on a phone held upright): called
    /// each time that map is drawn while it shows the overworld, over the game's own marks and under Link's head. The world
    /// shown is <see cref="IsDarkWorld"/>'s. (ModApi 14.5)
    /// </summary>
    /// <param name="draw">What draws, with the panel's painter and the way from a world point (overworld pixels) to its place
    /// there; what falls outside the map is cut. One that throws is logged and called no more.</param>
    public void DrawOnPanel(System.Action<Presentation.Ui.UiPainter, System.Func<float, float, Microsoft.Xna.Framework.Vector2>> draw)
    {
        System.ArgumentNullException.ThrowIfNull(draw);
        _onPanel.Add(draw);
    }

    internal void PaintPanel(Presentation.Ui.UiPainter p, System.Func<float, float, Microsoft.Xna.Framework.Vector2> place)
    {
        for (int i = _onPanel.Count - 1; i >= 0; i--)
        {
            try { _onPanel[i](p, place); }
            catch (System.Exception ex)
            {
                Modding.ModLog.Write("map", Modding.ModLogLevel.Error, $"a mod's drawing on the panel's map: {ex.Message}", ex.ToString());
                _onPanel.RemoveAt(i);
            }
            p.Alpha = 1;
        }
    }

    // ---- pictures drawn into the map itself ----

    /// <summary>World pixels a pixel of the map's own picture stands for (the map shows the world at 1 / 16).</summary>
    public int Scale => 16;

    private readonly System.Collections.Generic.Dictionary<long, Snes.Ppu.ExtBgTile>[] s_tiles = { new(), new() };

    /// <summary>
    /// A picture made part of the game's map of the world (Light World, or its Dark World side), as if
    /// drawn into it: its top left at world pixel (<paramref name="worldX"/>, <paramref name="worldY"/>), each of its
    /// pixels one pixel of the map's picture (<see cref="Scale"/> world pixels), shown with the map's zoom, scroll and
    /// HD smoothing like the rest of it. Draw it in the map's style (its outlines, its few colors) for it to look the
    /// game's own. Transparent pixels show the map. Any size; placing another picture over it replaces those pixels.
    /// </summary>
    public void SetPicture(int worldX, int worldY, ModImage image, int frame = 0, bool darkWorld = false)
    {
        System.ArgumentNullException.ThrowIfNull(image);
        image.FrameOrigin(frame, out int sx, out int sy);
        var px = image.Pixels;
        var map = s_tiles[darkWorld ? 1 : 0];
        int ox = 128 + worldX / Scale, oy = 128 + worldY / Scale;   // the world on the map's plane: 128-383
        for (int y = 0; y < image.FrameHeight; y++)
            for (int x = 0; x < image.FrameWidth; x++)
            {
                ushort c = px.Pixels[(sy + y) * px.Width + sx + x];
                if ((c & 0x8000) == 0) continue;
                int mx = ox + x, my = oy + y;
                if ((uint)mx >= 1024 || (uint)my >= 1024) continue;
                long key = Snes.Ppu.ExtBgKey(mx >> 3, my >> 3);
                if (!map.TryGetValue(key, out var t)) map[key] = t = new Snes.Ppu.ExtBgTile { Pixels = new ushort[64] };
                t.Pixels[(my & 7) * 8 + (mx & 7)] = c;
            }
    }

    /// <summary>Takes away the pictures' pixels of a rectangle of world pixels (the map shows again).</summary>
    public void ClearPicture(int worldX, int worldY, int width, int height, bool darkWorld = false)
    {
        var map = s_tiles[darkWorld ? 1 : 0];
        int x0 = 128 + worldX / Scale, y0 = 128 + worldY / Scale, x1 = 128 + (worldX + width - 1) / Scale, y1 = 128 + (worldY + height - 1) / Scale;
        for (int my = y0; my <= y1; my++)
            for (int mx = x0; mx <= x1; mx++)
                if (map.TryGetValue(Snes.Ppu.ExtBgKey(mx >> 3, my >> 3), out var t))
                    t.Pixels[(my & 7) * 8 + (mx & 7)] = 0;
    }

    // Before a frame is drawn: the pictures of the map shown (only while the map is on: mode 7 elsewhere is untouched).
    internal void ForDrawing(Snes.Ppu ppu)
    {
        var map = s_tiles[IsDarkWorld ? 1 : 0];
        ppu.m7Tiles = main_module_index == 14 && submodule_index is 7 or 0x0a && map.Count != 0 ? map : null;   // (0x0A: the flute's)
    }
}
