using System;
using System.IO;
using Triforge.Api;
using Triforge.ZeldaGame;
using GameSprite = Triforge.ZeldaGame.Sprite;

namespace Probe;

/// <summary>Checks of the game's state asked by launch arguments, beside any scenario.</summary>
internal static class StateChecks
{
    public static void Start(ModContext ctx)
    {
        // PDUMP=N: at frame N of play, the video memory and the RAM in the copy's folder (vram.bin, wram.bin)
        if (int.TryParse(Game.Launch.Get("PDUMP"), out int dumpAt))
            Every(t =>
            {
                if (t != dumpAt) return;
                var v = new byte[ZeldaRtl.Env.vram.Length * 2];
                for (int i = 0; i < ZeldaRtl.Env.vram.Length; i++) { v[i * 2] = (byte)ZeldaRtl.Env.vram[i]; v[i * 2 + 1] = (byte)(ZeldaRtl.Env.vram[i] >> 8); }
                File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, "vram.bin"), v);
                File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, "wram.bin"), Ram.g_ram);
                ctx.Log($"dump: written at {t}");
            });

        // PBESIDE=N: indoors, every N frames, each live sprite: its place, still or not, in Link's part of the room or beside
        if (int.TryParse(Game.Launch.Get("PBESIDE"), out int every))
            Every(t =>
            {
                if (t % every != 0 || Ram.player_is_indoors == 0) return;
                string s = "";
                for (int k = 0; k < 16; k++)
                {
                    if (Ram.sprite_state[k] == 0) continue;
                    ushort x = GameSprite.Sprite_GetX(k), y = GameSprite.Sprite_GetY(k);
                    s += $" [{k}:{Ram.sprite_type[k]:x2} {x:x},{y:x}{(Ram.sprite_pause[k] != 0 ? " still" : "")}{(DungeonWideView.InLinksPart(x, y) ? "" : " beside")}]";
                }
                ctx.Log($"beside: t{t} room {Ram.dungeon_room_index:x} mod {Ram.main_module_index:x}.{Ram.submodule_index:x} link {Ram.link_x_coord:x},{Ram.link_y_coord:x} cam {Ram.BG2HOFS_copy2:x},{Ram.BG2VOFS_copy2:x}{s}");
            });

        // PSPECIAL=N:EXIT: outdoors, N frames after Link walks out, into that special area (0x180 the grove, 0x181 under
        // the bridge, 0x182 Zora's Domain) as the game does it; 240 frames later the pause menu's save, with the world and the
        // follower of PSPECIALAS=WORLD:FOLLOWER in play
        if (Game.Launch.Get("PSPECIAL")?.Split(':') is { Length: 2 } sp)
        {
            int at = int.Parse(sp[0]), exit = Convert.ToInt32(sp[1], 16), t = 0;
            Every(_ =>
            {
                if (t == 0 && Ram.player_is_indoors != 0) return;
                t++;
                if (t == at)
                {
                    Ram.dungeon_room_index = (ushort)exit;
                    int dir = exit == 0x181 ? 2 : 8, e = exit == 0x181 ? 2 : 0;
                    Ram.link_direction = (byte)dir;
                    Ram.g_ram[0x410] = Ram.g_ram[0x416] = (byte)dir;
                    Ram.g_ram[0x418] = Ram.g_ram[0x69c] = (byte)e;
                    Ram.g_ram[0x419] = Ram.g_ram[0x69d] = 0;
                    Ram.submodule_index = 23;
                    Ram.main_module_index = 11;
                }
                if (t != at + 240) return;
                if (Game.Launch.Get("PSPECIALAS")?.Split(':') is { Length: 2 } a)
                    (Ram.savegame_is_darkworld, Ram.follower_indicator) = (Convert.ToByte(a[0], 16), Convert.ToByte(a[1], 16));
                int o = ((Ram.srm_var1 >> 1) - 1) * 0x500;
                string S() => $"module {Ram.main_module_index:x}.{Ram.submodule_index:x} screen {Ram.overworld_screen_index:x} can {Triforge.Engine.GameSave.CanSave()} unsaved {Triforge.Engine.GameSave.HasUnsavedProgress()} "
                    + $"play world {Ram.savegame_is_darkworld:x} follower {Ram.follower_indicator} rupees {Ram.link_rupees_goal} | file world {ZeldaRtl.Env.sram[o + 0x3ca]:x} follower {ZeldaRtl.Env.sram[o + 0x3cc]} rupees {ZeldaRtl.Env.sram[o + 0x360] | ZeldaRtl.Env.sram[o + 0x361] << 8}";
                Ram.link_rupees_goal += 7;
                ctx.Log("special: before " + S());
                Triforge.Engine.GameSave.Save();
                ctx.Log("special: after " + S());
            });
        }
    }

    private static void Every(Action<int> f)
    {
        int t = 0;
        Game.Events.Frame.Ended.Subscribe(_ => { if (Game.World.IsPlaying || t > 0) f(++t); });
    }
}
