using Triforge.Api;
using Triforge.Presentation.Ui;

namespace SmallQuest;

/// <summary>The game's ending, in place of the Triforce room and the credits: its lines rise, any button closes it.</summary>
internal sealed class EndingScreen : ModHdScreen
{
    private static readonly string[] kLines =
    {
        "SMALL QUEST", "", "The Hollow is quiet again.", "The Meadow sleeps in peace.", "",
        "A game made with the Triforge API alone:", "a world, a dungeon, a boss,", "an item, a story and this ending.", "", "Thank you for playing.",
    };

    private float _y = 1;

    public override void Update(UiInput input)
    {
        _y = Math.Max(0.15f, _y - 0.002f);
        if (_y <= 0.15f && (input.Confirm || input.Back)) Close();
    }

    public override void Draw(UiPainter p)
    {
        p.Background();
        float line = 40 * p.S, top = _y * p.Height;
        for (int i = 0; i < kLines.Length; i++)
            p.TextCentered(kLines[i], p.Width / 2f, top + i * line, i == 0 ? UiTheme.Gold : UiTheme.Text, i == 0 ? UiTextSize.Title : UiTextSize.Normal);
    }
}
