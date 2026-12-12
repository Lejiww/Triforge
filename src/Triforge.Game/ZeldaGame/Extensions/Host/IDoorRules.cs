namespace Triforge.ZeldaGame;

/// <summary>The ways in and out: entrances, exits, rooms, starting points.</summary>
public interface IDoorRules
{
    /// <summary>
    /// Overworld_UseEntrance: Link is about to go in through overworld entrance n (ids past 255 included), the door at
    /// place <paramref name="door"/> of the door table, going in (else only pushing a shut door): a message to show
    /// and the door kept shut, or -1 to let him in (-2: he was taken elsewhere).
    /// </summary>
    int EnterEntrance(int entrance, int door, bool goingIn);
    /// <summary>The iris closed all the way, the next module about to start (saved_module_for_menu), the screen black.</summary>
    void OnIrisClosed();
    /// <summary>Leaving a room that is not the game's outdoors: the exit (kExitData index) it was given, or null for the door Link came in by.</summary>
    int? ExitOf(int room);
    /// <summary>A room was just drawn (Dungeon_LoadRoom done, its collision not yet worked out): its tiles may change.</summary>
    void OnRoomDrawn(int room);
    /// <summary>Link enters an overworld door (its place in the door table).</summary>
    void OnDoorTaken(int door);
    /// <summary>The doors to draw opened when Link comes out of the room just entered (ow_entrance_value,
    /// big_rock_starting_address), null: the entrance's own.</summary>
    (int, int)? DoorFrameOnArrival();
    /// <summary>Link walks down into the room he enters (the tavern's back door), null: the game's (entrance 0x43).</summary>
    bool? WalksDownInto();
    /// <summary>Link just left a room for the overworld (LoadOverworldFromDungeon done, the bunny check to come).</summary>
    void OnOverworldFromDungeon();
    /// <summary>A starting point is about to be loaded (after a death, a save and quit).</summary>
    void OnStartingPointLoading(int point);
    /// <summary>The spawn menu's place chosen (0-2) starts outside its room's exit.</summary>
    bool StartsAtExit(int place);
}
