namespace Triforge.ZeldaGame;

/// <summary>The story: its rules and events, where it starts and ends, its texts and credits.</summary>
public interface IStoryRules
{
    /// <summary>A story rule (GameHost.kStory*): -1 the game's own answer, 0 no, 1 yes.</summary>
    int RuleAnswer(int rule);
    /// <summary>A story event happens (GameHost.kEv*): true when the game writes its story state for it (its step,
    /// flags, starting point, map icon), false when it is written another way.</summary>
    bool GameWritesEvent(int ev);
    /// <summary>The step whose world the game shows (0-3: its sprites, sprite graphics, music, rain).</summary>
    int WorldStep();

    /// <summary>The spawn menu's three places (starting points), null: the game's {0, 1, 6}.</summary>
    byte[] SpawnMenu { get; }
    /// <summary>The spawn menu has four places, chosen in a box of four lines (<see cref="ChooseSpawn"/>) instead of the game's text.</summary>
    bool HasSpawnBox { get; }
    /// <summary>Module1B with four places: the place picked, -1 while choosing.</summary>
    int ChooseSpawn();
    /// <summary>The room whose hole ends the game (the game's: room 0, where Ganon falls), -1: none.</summary>
    int EndingRoom { get; }
    /// <summary>A game file loaded (Module05_LoadFile) starts outdoors on a map of the game data's own (a GD Editor
    /// project): true when the host made the way there (a warp pending), Link then goes out as from a dungeon.</summary>
    bool StartsOutdoors();
    /// <summary>Where a game file whose story has not begun starts (step 0, starting point 0), -1: Link's bed (the game's).</summary>
    int FirstStartingPoint { get; }

    /// <summary>The fortune teller is about to read message <paramref name="message"/>: the one to show instead (a game message or a text id past the game's).</summary>
    int FortuneFor(int message);
    /// <summary>The credits are about to load scene n (0-15): true when it is skipped.</summary>
    bool SkipsCreditsScene(int scene);
    /// <summary>The credits go four times as fast now (their scenes and the staff roll).</summary>
    bool CreditsAreFast();
    /// <summary>The staff roll ends with the deaths of each dungeon.</summary>
    bool CreditsTellDeaths { get; }
    /// <summary>The text module is about to show message n: -1 to show it, else skip it with that answer (choice_in_multiselect_box).</summary>
    int AnswerBeforeText(int message);
    /// <summary>Text_LoadCharacterBuffer: the encoded text of message n (ids the game has none for), else null.</summary>
    byte[] CustomMessageText(int message);
    /// <summary>A new game file just made (its name written, the game's items and abilities in it): its bytes may be
    /// changed (sram from offset, the file's 0x500 bytes) before the checksum is made.</summary>
    void NewFileMade(byte[] sram, int offset);
}
