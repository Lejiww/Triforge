namespace Triforge.Api;

/// <summary>
/// A picture of an actor as the game drew it (<see cref="PlayerCharacter.Picture"/>): the picture, and where its top
/// left is from the actor's place (its X, Y), so it is drawn again at the same spot around another place.
/// </summary>
/// <param name="Image">The picture (see-through around it).</param>
/// <param name="OffsetX">Its left from the actor's X, pixels.</param>
/// <param name="OffsetY">Its top from the actor's Y, pixels.</param>
public sealed record ActorPicture(ModImage Image, int OffsetX, int OffsetY);
