using Triforge.Engine.Settings;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The options' "Show the items on L and R": the items put on L, R and X in the item menu (the "Items on L and R" option),
/// each in a box like the one of Y, under it. Drawn in the game's HUD layer: they fade, move and hide with it.
/// </summary>
internal static class ButtonItems
{
    // the button's number in the game (Hud.ItemOnButton), its letter; from top to bottom
    private static readonly (int Button, string Letter)[] kButtons = { (2, "L"), (3, "R"), (1, "X") };

    private const int Size = 20, Step = Size + 2;
    private const int Left = 38, Top = 44;   // under the box of Y, its picture right under the other

    private static ModImage s_box;
    private static readonly ModImage[] s_letters = new ModImage[kButtons.Length];
    private static ModHudPart s_part;   // the player can move them (the options' Move the HUD)

    /// <summary>After a game frame: the boxes of the buttons that have an item.</summary>
    public static void Draw()
    {
        s_part ??= HudDrawings.Instance.AddPart("ButtonItems", Presentation.Ui.EngineTexts.HudButtonItems.Text, Left, Top, 0, 0);
        s_part.Shown = false;
        if (!GameHost.PortAdditions || (enhanced_features0 & Features.kFeatures0_SwitchLR) == 0 || !SettingsStore.Current.ShowLRItems
            || !GraphicsRegistry.Instance.IsHudShown)
            return;
        var (dx, dy, hidden) = HudDrawings.Instance.PartMoved(HudPart.ItemBox);   // (a mod's HUD: they follow the box of Y)
        if (hidden)
            return;
        var g = GraphicsRegistry.Instance;
        int x = Left + dx * 8, y = Top + dy * 8;
        for (int i = 0; i < kButtons.Length; i++)
        {
            int item = Hud.ItemOnButton(kButtons[i].Button);
            if (item == 0)
                continue;
            g.DrawHud(s_box ??= Box(), 0, x, y);
            g.DrawHud(ItemRegistry.Instance.HudItemIcon(item), 0, x + 2, y + 2);
            var letter = s_letters[i] ??= ModImage.Text(kButtons[i].Letter, 0xfff8f8f8, false);
            g.DrawHud(letter, 0, x + Size + 2, y + (Size - letter.Height) / 2);
            y += Step;
        }
        s_part.Name = Presentation.Ui.EngineTexts.HudButtonItems.Text;
        s_part.Area = new Box(x, Top + dy * 8, Size + 10, y - Top - dy * 8 - 2);
        s_part.Shown = y > Top + dy * 8;
    }

    // The box of Y made to the size of a picture: a gold line with round corners, a white one, black inside.
    private static ModImage Box()
    {
        const uint gold = 0xff00ade7, white = 0xffffffff, black = 0xff000000;
        var px = new uint[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int ex = System.Math.Min(x, Size - 1 - x), ey = System.Math.Min(y, Size - 1 - y);   // from the nearest sides
                px[y * Size + x] = ex + ey == 0 ? 0 : ex == 0 || ey == 0 || ex + ey == 2 ? gold : ex == 1 || ey == 1 ? white : black;
            }
        return new ModImage(Size, Size, px);
    }
}
