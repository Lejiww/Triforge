using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// What Paint, Build and Generate know of a project map's tiles (its trees, cliffs, bridges, houses: <see cref="DecorBook.Depth"/>,
/// the ground kept as it is: <see cref="DecorBook.WorldGuards"/>) follows the map: it is kept under the map's number and size, so
/// a map given another size, copied, shared or deleted takes it along.
/// </summary>
public sealed partial class MainWindow
{
    private static string MarksKey(int map, int layer, int width, int height) => $"{FieldKey(map)}/{layer}/{width}/{height}";
    private static string GuardsKey(int map, int width, int height) => $"{map}/{width}/{height}";

    private Dictionary<int, DecorBook.Mark> MarksOf(BookMap m, int layer) => _decor.Depth.GetValueOrDefault(MarksKey(m.Id, layer, m.Width, m.Height));

    private bool HasMarks(BookMap m) => MarksOf(m, 0) is { Count: > 0 } || MarksOf(m, 1) is { Count: > 0 };

    // a house of a copy has no rooms yet: those of the first one stay its own
    private static DecorBook.Mark Copied(DecorBook.Mark m) => m.Design is { Home: not 0 } d ? m with { Design = d with { Home = 0 } } : m;

    private static Dictionary<int, DecorBook.Mark> CopyMarks(Dictionary<int, DecorBook.Mark> marks) => marks?.ToDictionary(k => k.Key, k => Copied(k.Value));

    /// <summary>A mark with other numbers for the tiles it names (those of a tileset are others in another project).</summary>
    private static DecorBook.Mark Numbered(DecorBook.Mark m, Func<int, int> number) => m with
    {
        Tile = number(m.Tile), Under = number(m.Under), Crown = number(m.Crown), Detail = number(m.Detail),
        Crossing = m.Crossing is { } c ? c with { Art = number(c.Art), Previous = number(c.Previous) } : null,
        Cascade = m.Cascade is { } f ? f with { Art = number(f.Art), Previous = number(f.Previous) } : null,
    };

    /// <summary>The marks of a map given another size: those of the tiles it still has.</summary>
    private void ResizeMarks(int id, int ow, int oh, int width, int height)
    {
        for (int l = 0; l < 2; l++)
            if (_decor.Depth.Remove(MarksKey(id, l, ow, oh), out var marks))
            {
                var kept = marks.Where(k => (k.Key & 65535) < width && k.Key >> 16 < height).ToDictionary(k => k.Key, k => k.Value);
                if (kept.Count > 0) _decor.Depth[MarksKey(id, l, width, height)] = kept;
            }
        if (_decor.WorldGuards?.Remove(GuardsKey(id, ow, oh), out var guards) == true)
        {
            var kept = guards.Where(i => i % ow < width && i / ow < height).Select(i => i / ow * width + i % ow).ToArray();
            if (kept.Length > 0) _decor.WorldGuards[GuardsKey(id, width, height)] = kept;
        }
    }

    /// <summary>The marks of maps deleted, taken away.</summary>
    private void DropMarks(IEnumerable<int> maps)
    {
        foreach (int id in maps)
        {
            string marks = $"{FieldKey(id)}/", guards = $"{id}/";
            foreach (var k in _decor.Depth.Keys.Where(k => k.StartsWith(marks, StringComparison.Ordinal)).ToList()) _decor.Depth.Remove(k);
            foreach (var k in _decor.WorldGuards?.Keys.Where(k => k.StartsWith(guards, StringComparison.Ordinal)).ToList() ?? new()) _decor.WorldGuards.Remove(k);
        }
        if (_decor.WorldGuards?.Count == 0) _decor.WorldGuards = null;
    }

    private bool AnyMarks(IEnumerable<int> maps) =>
        maps.Any(id => _decor.Depth.Keys.Any(k => k.StartsWith($"{FieldKey(id)}/", StringComparison.Ordinal)) ||
            _decor.WorldGuards?.Keys.Any(k => k.StartsWith($"{id}/", StringComparison.Ordinal)) == true);
}
