namespace Triforge.Presentation.Ui;

/// <summary>
/// What a drawing on the HUD goes with when the player changes the HUD's size or puts it at the edges of a wide picture: a
/// corner of the picture, the middle of a side, or its center. It keeps its distance from there, at the HUD's size.
/// </summary>
public enum UiAnchor
{
    /// <summary>With the magic meter, the item's box and the counters.</summary>
    TopLeft,
    /// <summary>The middle of the top.</summary>
    Top,
    /// <summary>With the hearts.</summary>
    TopRight,
    /// <summary>The middle of the left side.</summary>
    Left,
    /// <summary>The middle of the picture.</summary>
    Center,
    /// <summary>The middle of the right side.</summary>
    Right,
    /// <summary>The bottom left corner.</summary>
    BottomLeft,
    /// <summary>The middle of the bottom.</summary>
    Bottom,
    /// <summary>The bottom right corner.</summary>
    BottomRight,
}
