using Triforge.Api;

namespace Probe;

/// <summary>
/// PROBE=pictures: the game's own animals drawn by a mod from their names (SpriteType.Pictures), two rows of them
/// above and below Link once he plays outdoors, each frame of its animation side by side; their areas logged
/// (`pictures: ...`). The same run on another version's data (PARGS="--assets ...") must show the same animals.
/// </summary>
internal static class ProbePictures
{
    private static readonly (SpriteId Id, int First, int Frames, int Behavior)[] kAnimals =
    {
        (SpriteId.LostWoodsBird, 0, 2, -1), (SpriteId.LostWoodsSquirrel, 0, 4, -1), (SpriteId.HauntedGroveBird, 0, 4, -1),
        (SpriteId.HauntedGroveRabbit, 0, 6, -1), (SpriteId.Bee, 0, 4, 1), (SpriteId.Cucco, 0, 6, -1), (SpriteId.FloppingFish, 1, 6, -1),
        (SpriteId.Raven, 0, 4, -1), (SpriteId.Keese, 0, 4, -1), (SpriteId.Fairy, 0, 4, -1), (SpriteId.Octorok, 0, 2, -1),
        (SpriteId.Vulture, 0, 4, -1), (SpriteId.Crab, 0, 4, -1), (SpriteId.Rope, 0, 4, -1), (SpriteId.Rat, 0, 4, -1),
        (SpriteId.Toppo, 0, 4, -1), (SpriteId.Popo, 0, 4, -1), (SpriteId.Poe, 0, 4, -1), (SpriteId.Ropa, 0, 4, -1),
        (SpriteId.Leever, 0, 4, -1), (SpriteId.Buzzblob, 0, 4, -1), (SpriteId.Stal, 0, 4, -1), (SpriteId.Pikit, 0, 4, -1),
    };

    public static void Start(ModContext ctx)
    {
        bool logged = false;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (!Game.World.IsOutdoorsOnScreen || Game.World.Here == null)
                return;
            if (!logged)
            {
                logged = true;
                foreach (var (id, first, n, b) in kAnimals)
                {
                    var p = Game.Sprites[id].Pictures;
                    var f = p.Frame(first, 0, b);
                    // each frame's pixels in the Probe's folder (pic_ID_N.rgba: width, height, then RGBA), for a picture of them all
                    for (int g = 0; g < n; g++)
                        if (p.Frame(first + g, 0, b) is { } one)
                        {
                            var px = one.Image.GetPixels();
                            var bytes = new byte[8 + px.Length * 4];
                            BitConverter.GetBytes(one.Width).CopyTo(bytes, 0);
                            BitConverter.GetBytes(one.Height).CopyTo(bytes, 4);
                            Buffer.BlockCopy(px, 0, bytes, 8, px.Length * 4);
                            System.IO.File.WriteAllBytes(ctx.PathOf($"pic_{id}_{g}.rgba"), bytes);
                        }
                    ctx.Log($"pictures: {id} area {(p.Area is { } a ? a.ToString() : "none")} frame0 {(f == null ? "none" : $"{f.Width}x{f.Height} origin {f.OriginX},{f.OriginY}")}");
                }
            }
            int x = Game.Link.X - 110, y = Game.Link.Y + 28;
            int i = 0;
            foreach (var (id, first, n, b) in kAnimals)
            {
                var p = Game.Sprites[id].Pictures;
                for (int g = 0; g < n; g++)
                {
                    var f = p.Frame(first + g, 0, b);
                    f?.Draw(x + (i % 6) * 40 + g * 18, y + (i / 6) * 30);
                }
                i++;
            }
        });
    }
}
