using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A project's own title screen (the GD Editor's database, System page): its name on a plain screen (an empty
/// project's, by default), or a picture of its own (Game.Ui.Title's replacements); "game": the game's own title.
/// </summary>
internal static class ProjectTitle
{
    private static string s_mode = "game";

    public static string Mode => s_mode;

    public static void Use(string mode, string name, string picture)
    {
        s_mode = mode is "simple" or "picture" ? mode : "game";
        if (s_mode == "game") return;
        if (s_mode == "picture" && picture != null && System.IO.File.Exists(picture)) Game.Ui.Title.ReplaceWithPicture(picture);
        else Game.Ui.Title.ReplaceWithName(name ?? "");
    }
}
