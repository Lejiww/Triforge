using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

/// <summary>
/// The overworld's layout walked (<c>--walk</c>): in the game's engine, Link put at the right edge of an area, then
/// walking right (the game's own transition) until he is in the next area - into a large area made by the editor
/// (2A from 29) and out of it (2C from 2A) -: the area he reaches, and its map in the game's memory against the file.
/// </summary>
internal static partial class SelfTest
{
    private const int kRight = 0x80, kLeft = 0x40, kDown = 0x10;   // (the frame's input bits: 0x10 down, 0x20 up)

    private static void Walk(Action<string> Log)
    {
        // (from, the cell walked into, the way): the area reached is the one the layout gives that cell
        foreach (var (from0, cell, input) in new[] { (0x29, 0x2a, kRight), (0x2a, -1, kRight), (0x2c, 0x2b, kLeft), (0x22, 0x2a, kDown) })
        {
            var t = GameEngine.Run(() =>
            {
                int from = Overworld.GameAreaHead(from0);
                int size = MapCatalog.IsLarge(from) ? 64 : 32;
                int c = cell >= 0 ? cell : from + size / 32;   // -1: the cell right of the area
                int to = Overworld.GameAreaHead(c);
                int x0 = input == kRight ? size - 2 : 1;
                string tried = "";
                for (int row = 4; row < size - 4; row += 2)
                {
                    int tx = input == kDown ? row : x0, ty = input == kDown ? size - 2 : row;
                    try { Game.World.ModWorlds.Warp(null, from, tx, ty); } catch (Exception e) { return "warp: " + e.Message; }
                    for (int f = 0; f < 300 && !(main_module_index == 9 && submodule_index == 0 && f > 20); f++) ZeldaRtl.RunFrame(0);
                    if (overworld_area_index != from) { tried += $" ({tx},{ty}) not there"; continue; }
                    link_player_handler_state = 0;   // (the game file the engine loaded starts with Link asleep: he walks now)
                    for (int f = 0; f < 400 && overworld_area_index == from; f++) ZeldaRtl.RunFrame(input);
                    for (int f = 0; f < 120; f++) ZeldaRtl.RunFrame(input);
                    if (overworld_area_index == to)
                    {
                        // the map the game decoded there = the file's (the area's tiles, 64 to a row)
                        var map = GameEngine.AreaMap(to);
                        int n = map.GetLength(0), diff = 0;
                        for (int y = 0; y < n; y++)
                            for (int x = 0; x < n; x++)
                                if (Get_dung_bg2(y * 64 + x) != map[y, x]) diff++;
                        return $"from {from:X2} toward cell {c:X2} at ({tx},{ty}): reached {overworld_area_index:X2}, module {main_module_index:X2}, Link at ({link_x_coord:X4},{link_y_coord:X4}); its map in memory: {(diff == 0 ? "the file's" : $"{diff} tiles different")}";
                    }
                    tried += $" ({tx},{ty})->{overworld_area_index:X2}";
                }
                return $"from {from:X2}: {to:X2} NOT reached:{tried}";
            });
            Pump(t);
            Log($"walk: {t.Result}");
        }
    }
}
