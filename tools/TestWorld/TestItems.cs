using Triforge.Api;

namespace TestWorld;

/// <summary>
/// Test items, given when Link enters the grid: the Charge Orb (Y: hold to charge, a ring grows around Link,
/// let go for a sound by the charge) and 24 plain numbered items, to fill a second page of the item menu.
/// </summary>
internal sealed class ChargeOrb : ModItemType
{
    private readonly ModImage _icon, _ring;

    public ChargeOrb()
    {
        _icon = TestWorldMod.Square(16, 0xffffd040);
        _ring = TestWorldMod.Square(8, 0xff40d0ff);
    }

    public override string Id => "ChargeOrb";
    public override string Name => "CHARGE  ORB     ";
    public override ModImage Icon => _icon;
    public override int Cooldown => 10;

    public override void Use(ItemUse use) => Game.Sound.PlayEffect(SoundEffect.SwordShine);

    public override void Hold(ItemUse use)
    {
        // A ring of 8 squares around Link, wider as the charge grows (full after 60 frames).
        int r = 8 + Math.Min(use.HeldFrames, 60) / 2;
        for (int i = 0; i < 8; i++)
        {
            double a = i * Math.PI / 4;
            Game.Graphics.DrawWorld(_ring, 0, use.X + 4 + (int)(Math.Cos(a) * r), use.Y + 8 + (int)(Math.Sin(a) * r));
        }
    }

    public override void Release(ItemUse use) => Game.Sound.PlayEffect(use.HeldFrames >= 60 ? SoundEffect.Secret : SoundEffect.ItemPickup);
}

internal sealed class NumberedItem : ModItemType
{
    private readonly int _n;
    private readonly ModImage _icon;

    public NumberedItem(int n)
    {
        _n = n;
        _icon = TestWorldMod.Square(16, 0xff000000 | (uint)(n * 37 % 256) << 16 | (uint)(n * 91 % 256) << 8 | (uint)(n * 53 % 256));
    }

    public override string Id => $"Item{_n}";
    // Letters only in the menu: the number as letters A-X.
    public override string Name => ("ITEM " + (char)('A' + _n - 1)).PadRight(16);
    public override ModImage Icon => _icon;

    public override void Use(ItemUse use) => Game.Sound.PlayEffect(SoundEffect.ItemGet);
}
