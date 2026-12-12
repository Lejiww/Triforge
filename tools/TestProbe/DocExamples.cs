using Triforge.Api;

namespace Probe;

/// <summary>
/// The modding docs' examples (docs/MODDING.md "Les codes du jeu", the zelda-modding skill's recipes), compiled with
/// the Probe so a change of the API that breaks them shows at once. Never run.
/// </summary>
internal static class DocExamples
{
    public static void GameCodes(ModContext ctx, Room room, ModSpriteType slime, ModWorld w)
    {
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Game.Sound.PlayMusic(MusicTrack.DarkWorld);
        Game.Sound.PlayAmbient(AmbientSound.HeavyRain);
        Game.World.Areas[AreaId.Kakariko].SetTile(10, 12, 0x2E6);
        var e = Game.World.Entrances.AddLike(EntranceId.EasternPalace, (RoomId)0x150, DungeonId.EasternPalace);
        if (Game.Story.Progress >= StoryProgress.AgahnimBeaten) { }
        room.Change(d => { d.Tag1 = RoomTag.ClearRoomToOpen; d.Doors[0].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.SmallKey)); });

        // MODDING.md, the world
        var wr = Game.World;
        wr.Rooms[RoomId.LinksHouse].Change(r => r.Sprites.Add(new RoomSprite(SpriteId.Cucco, 18, 20)));
        wr.Areas[AreaId.LinksHouse].SetTile(20, 30, 0x0021);
        wr.Entrances[EntranceId.LinksHouseIntro].Room = RoomId.SahasrahlasHouse;
        wr.Dungeons[DungeonId.EasternPalace].HasBigKey = true;
        Game.Events.World.AreaEntered.Subscribe(a => { if (a.Area.Id == AreaId.LinksHouse) Game.Link.Heal(8 * 3); });

        // recipes
        Game.Events.World.AreaEntered.Subscribe(a =>
        {
            if (a.World == null && a.Area.Id == AreaId.LinksHouse)
                slime.Spawn(Game.Camera.X + 120, Game.Camera.Y + 96);
        });
        Game.Events.World.RoomEntered.Subscribe(r => { if (r.Room.Id == RoomId.Sanctuary) { } });
        Game.Events.Player.Damaged.Subscribe(h => { if (h.Health <= 8) Game.Sound.PlayEffect(SoundEffect.LowHealthBeep); });
        var hall = Game.World.Rooms[RoomId.EasternPalace1FEntrance].Definition;
        hall.Sprites.Add(new RoomSprite(SpriteId.BlueSwordSoldier, 8, 20));
        var e2 = Game.World.Entrances.AddLike(EntranceId.EasternPalace, (RoomId)0x150);
        Game.World.Overworld.SetTiles(AreaId.EasternPalace, 53, 1, new int[,] { { 1 } });
        Game.World.Entrances.AddOverworldDoor(AreaId.EasternPalace, 53, 2, e2);
        Game.World.Overworld.SetTile(AreaId.LinksHouse, 20, 12, 0x2E6);
        w.CopyArea(0x1E, AreaId.PalaceOfDarkness);
        w.SetLookFrom(0x1D, AreaId.DarkCastleEastBridge);
        Game.World.ModWorlds.AddWarp(AreaId.EasternPalace, 52, 6, 3, 2, w, exit: Game.World.Exits[RoomId.EasternPalace1FEntrance]);
        w.AddWarp(0x1E, 0, 20, 1, 3, null, exit: Game.World.Exits[RoomId.EasternPalace1FEntrance]);
        Game.Events.World.AreaEntered.Subscribe(a => { if (a.Area.Id == AreaId.Kakariko) { } });

        // the sound bus
        var bus = Game.Sound.CreateBus(ctx, "reverb");
        bus.SetEffect(SoundEffect.LowHealthBeep, 0);
        bus.SetEffect(SoundEffect.Explosion, 1);
        bus.SetAmbient(AmbientSound.HeavyRain, 0.5f);
        _ = e;
    }
}
