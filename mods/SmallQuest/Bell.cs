using Triforge.Api;

namespace SmallQuest;

/// <summary>The Bell (Y): rung, it stuns a Warden near Link for a while (<see cref="Warden"/>).</summary>
internal sealed class Bell : ModItemType
{
    private readonly ModImage _icon = SmallQuestMod.Square(16, 16, 0xff30c0f0);   // (0xAABBGGRR: gold)

    public override string Id => "Bell";
    public override string Name => "BELL";
    public override ModImage Icon => _icon;
    public override int Cooldown => 40;

    public override void Use(ItemUse use)
    {
        Game.Sound.PlayEffect(SoundEffect.SwordShine);
        Warden.Ring(use.X, use.Y);
    }
}
