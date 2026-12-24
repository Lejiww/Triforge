using System.Collections.Generic;
using Triforge.Api;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

// The game's moments as events (Game.Events.Program, Title, FileSelect, Bosses, Menus, the dungeons, the chests, the
// bunny, the item on Y, the texts closed), read from what changed in a frame or told by the game at once.
internal static partial class ModHooks
{
    private static bool s_introSeen, s_titleShown, s_skipIntro, s_itemMenu, s_bunny, s_bossBeaten;
    private static int s_introStep, s_dungeon = -1, s_bossRoom = -1, s_openMessage = -1;
    private static readonly List<int> s_killedNow = new();          // sprites killed this frame (the game's Sprite_MiniMoldorm_Recoil)
    private static readonly bool[] s_killedInRoom = new bool[16];  // the game's slots killed since they came in
    private static readonly List<(ItemSource Source, int Item)> s_chests = new();

    // The bosses whose fall ends the fight (their parts - Arrghus's puffs, Kholdstare's shell, Vitreous's eyes,
    // Trinexx's two heads - do not); those of several bodies end it with the last one.
    private static bool EndsFight(int type) => type is 0x09 or 0x53 or 0x54 or 0x7a or 0x88 or 0x8c or 0x92 or 0xa2
                                                    or 0xbd or 0xcb or 0xce or 0xd6 or 0xd7;
    private static bool OneOfSeveral(int type) => type is 0x53 or 0x54 or 0xa2;

    /// <summary>What the lifecycle events saw at the end of the last frame (kept in the states held in memory).</summary>
    private static int[] SaveLifecycle() =>
        new[] { s_introSeen ? 1 : 0, s_titleShown ? 1 : 0, s_itemMenu ? 1 : 0, s_bunny ? 1 : 0, s_dungeon, s_introStep };

    private static void RestoreLifecycle(int[] seen, int at)
    {
        if (seen.Length < at + 6)
            return;
        (s_introSeen, s_titleShown, s_itemMenu, s_bunny) = (seen[at] != 0, seen[at + 1] != 0, seen[at + 2] != 0, seen[at + 3] != 0);
        (s_dungeon, s_introStep) = (seen[at + 4], seen[at + 5]);
        s_killedNow.Clear();
        System.Array.Clear(s_killedInRoom);
        s_chests.Clear();
        s_skipIntro = s_bossBeaten = false;
    }

    // ---------------------------------------------------------------- the program

    /// <summary>The program started the game: every mod loaded (the program, once).</summary>
    internal static void Launched() => EventHub.Instance.Program.Launched.Raise(new FrameArgs(s_frame));

    /// <summary>The program closes (the program, once).</summary>
    internal static void Quitting() => EventHub.Instance.Program.Quitting.Raise(new FrameArgs(s_frame));

    /// <summary>The game paused for a menu over it, or runs again (the program, as it changes).</summary>
    internal static void Paused(bool paused)
    {
        var f = new FrameArgs(s_frame);
        if (paused) EventHub.Instance.Program.Paused.Raise(f);
        else EventHub.Instance.Program.Resumed.Raise(f);
    }

    /// <summary>The program goes round, the game paused or not: the files the player gave, the system's answers about files (the program).</summary>
    internal static void Around(string profile)
    {
        while (Presentation.Input.SystemFiles.Answers.TryDequeue(out var answer))
            answer();
        while (Presentation.Input.GivenFiles.TryTake(profile, out var given))
            PlayerFiles.Given(given);
    }

    /// <summary>The program goes round, the game paused (the program).</summary>
    internal static void WhilePaused() => EventHub.Instance.Program.WhilePaused.Raise(new FrameArgs(s_frame));

    // ---------------------------------------------------------------- the title

    // Intro_WaitPlayer's wait ran out: kept up by Game.Ui.Title.Stays or a mod cancelling the attract mode.
    private static bool TitleWaits()
    {
        if (TitleScreen.Instance.Stays)
            return true;
        if (!EventHub.Instance.Title.AttractStarting.HasHandlers)
            return false;
        var a = new CancelArgs(s_frame);
        EventHub.Instance.Title.AttractStarting.Raise(a);
        return a.Cancel;
    }

    private static void TitleAfterFrame(int module, FrameArgs f)
    {
        if (module != 0)
        {
            s_introSeen = s_titleShown = s_skipIntro = false;
            s_introStep = 0;
            return;
        }
        // a new intro: the game started, or reset while it was on (its steps begin again)
        if (!s_introSeen || submodule_index < s_introStep)
        {
            s_introSeen = true;
            s_titleShown = false;
            var a = new CancelArgs(f.Frame);
            EventHub.Instance.Title.Starting.Raise(a);
            s_skipIntro = a.Cancel;
        }
        s_introStep = submodule_index;
        if (s_skipIntro && TitleScreen.Instance.ToFileSelect())
        {
            s_skipIntro = false;
            return;
        }
        if (!s_titleShown && TitleScreen.Instance.IsWaiting)
        {
            s_titleShown = true;
            EventHub.Instance.Title.Shown.Raise(f);
        }
    }

    // The moments a module change makes: the title left, the attract mode, the file select, a file named, the ending.
    private static void ModuleLifecycle(int previous, int module, FrameArgs f)
    {
        if (module == 0x01 && previous is 0x00 or 0x14)
            EventHub.Instance.Title.Left.Raise(f);
        if (module == 0x14)
            EventHub.Instance.Title.AttractStarted.Raise(f);
        if (module == 0x01 && previous != 0x01)
            EventHub.Instance.FileSelect.Opened.Raise(f);
        if (previous == 0x04 && module == 0x01 && (srm_var1 >> 1) is >= 1 and <= 3)
            EventHub.Instance.FileSelect.FileCreated.Raise(new FileArgs(srm_var1 >> 1));
        if (module == 0x19)
            EventHub.Instance.Story.Ended.Raise(f);
    }

    // ---------------------------------------------------------------- Link, the dungeons, the item menu

    private static void PlayerLifecycle(int module)
    {
        bool playing = module is 0x07 or 0x09 or 0x0b or 0x0e;
        // the dungeon Link is in: none on the title, the file select or a load; kept through the other moments
        int dungeon = playing ? PlayerCharacter.Instance.Dungeon : module <= 0x05 ? -1 : s_dungeon;
        if (module == 0x0e && dungeon < 0 && s_dungeon >= 0 && player_is_indoors != 0)
            dungeon = s_dungeon;   // (a menu over a room of it)
        if (dungeon != s_dungeon)
        {
            // (the game's dungeons only: a mod's dungeon, 0x20 and up, has no Dungeon object - DungeonRegistry.CurrentMod)
            if (s_dungeon is >= 0 and < 14)
                EventHub.Instance.World.DungeonLeft.Raise(new DungeonArgs(DungeonRegistry.Instance[(DungeonId)s_dungeon]));
            s_dungeon = dungeon;
            if (dungeon is >= 0 and < 14)
                EventHub.Instance.World.DungeonEntered.Raise(new DungeonArgs(DungeonRegistry.Instance[(DungeonId)dungeon]));
        }
        if (playing)
        {
            bool bunny = link_is_bunny != 0;
            if (bunny != s_bunny)
            {
                s_bunny = bunny;
                EventHub.Instance.Player.BunnyChanged.Raise(new BunnyArgs(bunny));
            }
        }
        bool itemMenu = module == 0x0e && submodule_index == 0x01;
        if (itemMenu != s_itemMenu)
        {
            s_itemMenu = itemMenu;
            if (itemMenu)
                EventHub.Instance.Menus.ItemMenuOpened.Raise(new FrameArgs(s_frame));
            else
                EventHub.Instance.Menus.ItemMenuClosed.Raise(new ItemMenuClosedArgs((ItemId)System.Math.Min((int)current_item_y, 20)));
        }
    }

    // Y pressed for the item on Y, Link free to use it (playing, no item in hand): the mods may keep it from the game.
    private static int ItemUsing(int inputs)
    {
        var ev = EventHub.Instance.Player.ItemUsing;
        if (!ev.HasHandlers || (inputs & (int)Buttons.Y) == 0 || (s_prevButtons & Buttons.Y) != 0)
            return inputs;
        if (main_module_index is not (0x07 or 0x09) || submodule_index != 0 || current_item_y == 0
            || link_item_in_hand != 0 || link_position_mode != 0)
            return inputs;
        var a = new ItemUsingArgs((ItemId)System.Math.Min((int)current_item_y, 20));
        ev.Raise(a);
        return a.Cancel ? inputs & ~(int)Buttons.Y : inputs;
    }

    // ---------------------------------------------------------------- texts and chests

    private static void TextClosed()
    {
        int id = s_openMessage;
        s_openMessage = -1;
        if (id < 0 || !EventHub.Instance.Text.Closed.HasHandlers || TextRegistry.Instance.Find(id) is not { } m)
            return;
        EventHub.Instance.Text.Closed.Raise(new MessageClosedArgs(m, m.HasChoice ? choice_in_multiselect_box : -1));
    }

    private static void ChestGiven(ItemSource source, int item)
    {
        if (source.Kind is ItemSourceKind.Chest or ItemSourceKind.GameChest)
            s_chests.Add((source, item));
    }

    private static void RaiseChests()
    {
        foreach (var (source, item) in s_chests)
            EventHub.Instance.World.ChestOpened.Raise(new ChestArgs(source, (ReceiptId)item));
        s_chests.Clear();
    }

    // ---------------------------------------------------------------- the sprites killed, the bosses beaten

    private static void SpriteKilled(int k)
    {
        s_killedNow.Add(k);
        if (k < s_killedInRoom.Length)
            s_killedInRoom[k] = true;
    }

    private static bool KilledThisFrame(int k) => s_killedNow.Contains(k);

    private static void BossesAfterFrame()
    {
        int room = player_is_indoors != 0 ? dungeon_room_index : -1;
        if (room != s_bossRoom)
        {
            s_bossRoom = room;
            s_bossBeaten = false;
        }
        for (int j = 0; j < s_killedInRoom.Length; j++)
            if (sprite_state[j] == 0)
                s_killedInRoom[j] = false;
        foreach (int k in s_killedNow)
        {
            if (k >= 16 || s_bossBeaten || ModSpriteRunner.Instance.TypeAt(k) != null)
                continue;
            int type = sprite_type[k];
            if (!EndsFight(type) || OneOfSeveral(type) && AnotherStands(type, k))
                continue;
            s_bossBeaten = true;
            if (ActorTable.At(k) is { } boss)
                EventHub.Instance.Bosses.Defeated.Raise(new BossDefeatedArgs(boss,
                    room >= 0 ? WorldRegistry.Instance.Rooms[room] : null,
                    PlayerCharacter.Instance.Dungeon is int d and >= 0 ? DungeonRegistry.Instance[(DungeonId)d] : null));
        }
        s_killedNow.Clear();
    }

    // another of this boss's bodies still fights (in its slot, not killed)
    private static bool AnotherStands(int type, int k)
    {
        for (int j = 0; j < 16; j++)
            if (j != k && sprite_state[j] != 0 && sprite_type[j] == type && !s_killedInRoom[j])
                return true;
        return false;
    }
}
