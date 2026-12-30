using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Draw it on the window pane": a cube of wire stands on a floor of square tiles, and an eye at 0 looks at them through a pane that is 1
/// away. Of the three numbers of a corner, two are left for the picture: either the third one is left out, or the others are divided by it.
/// </summary>
/// <param name="Distance">How far away the middle of the cube is. Its edges have the length 2, so its near side is 1 closer and its far side 1 farther away.</param>
/// <param name="Side">How far to the right of the eye the middle of the cube is.</param>
/// <param name="IsDividing">Whether the third number is divided by, and not left out.</param>
public sealed record Window(int Distance, double Side, bool IsDividing)
{
    /// <summary>At this distance, the far side is exactly twice as far away as the near one.</summary>
    public const int Nearest = 3;

    public const int Farthest = 10;

    /// <summary>The sliders to the side goes so far in both directions, in steps of the same length.</summary>
    public const double FarthestAside = 0.5;

    /// <summary>The floor lies 1 below the eye. It begins right behind the pane, so nothing is ever divided by a number close to 0.</summary>
    private const int FloorBegins = 1, FloorEnds = 12, FloorHalf = 8;

    /// <summary>The part of the pane that can always be seen. The cube stays inside in both pictures.</summary>
    public static readonly Area Pane = new(-1.6, -1.2, 1.6, 1.2);

    public static readonly Window Beginning = new(Nearest, Side: 0, IsDividing: false);

    /// <summary>The upper right corner of the near side. It has a dot.</summary>
    public Vector3D NearCorner => Corner(1, 1, -1);

    /// <summary>The corner behind it, at the other end of the same edge. It has a dot as well.</summary>
    public Vector3D FarCorner => Corner(1, 1, 1);

    /// <summary>The near side as a closed path.</summary>
    public IReadOnlyList<Vector3D> NearSide => Around(-1);

    /// <summary>The far side as a closed path.</summary>
    public IReadOnlyList<Vector3D> FarSide => Around(1);

    /// <summary>The four edges between them.</summary>
    public IReadOnlyList<(Vector3D Near, Vector3D Far)> EdgesBetween => [.. Around(-1).Zip(Around(1)).Take(4)];

    /// <summary>The lines between the tiles that lead away from the eye, as one path: along one line, over to the next one at its end, and back.</summary>
    public static IReadOnlyList<Vector3D> FloorAway { get; } = [.. Enumerable.Range(-FloorHalf, 2 * FloorHalf + 1).SelectMany(x =>
        BackAndForth(x, new Vector3D(x, -1, FloorBegins), new Vector3D(x, -1, FloorEnds)))];

    /// <summary>The lines from left to right, in the same way.</summary>
    public static IReadOnlyList<Vector3D> FloorAcross { get; } = [.. Enumerable.Range(FloorBegins, FloorEnds - FloorBegins + 1).SelectMany(z =>
        BackAndForth(z, new Vector3D(-FloorHalf, -1, z), new Vector3D(FloorHalf, -1, z)))];

    /// <summary>How much is divided when nothing moves: 0 for "left out", and 1 for "divided".</summary>
    public double Share => IsDividing ? 1 : 0;

    /// <summary>Where a place is drawn on the pane.</summary>
    /// <param name="place">It must not lie before the pane.</param>
    /// <param name="share">
    /// 0 leaves out the third number, and 1 divides by it. Everything between them is a real picture as well: it is what an eye sees that has stepped back from the pane,
    /// at 0.5 so far that it is 2 away. From infinitely far away, near and far things look equally large.
    /// </param>
    public static Vector2D At(Vector3D place, double share)
    {
        double divisor = 1 + share * (place.Z - 1);
        return new Vector2D(place.X / divisor, place.Y / divisor);
    }

    /// <summary>Where the two corners with a dot land, and how that comes about.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        (Vector3D near, Vector3D far) = (NearCorner, FarCorner);
        return IsDividing
            ?
            [
                lang.Pick($"The near corner with a dot is {Write.PlaceInSpace(lang, near)}. {Divided(lang, near)}", $"Die nahe Ecke mit Punkt ist {Write.PlaceInSpace(lang, near)}. {Divided(lang, near)}"),
                lang.Pick($"The far one is {Write.PlaceInSpace(lang, far)}. {Divided(lang, far)}", $"Die ferne ist {Write.PlaceInSpace(lang, far)}. {Divided(lang, far)}"),
            ]
            :
            [
                lang.Pick(
                    $"The near corner {Write.PlaceInSpace(lang, near)} and the far one, {Write.PlaceInSpace(lang, far)}, both land at {Write.Place(lang, At(near, 0))}.",
                    $"Die nahe Ecke {Write.PlaceInSpace(lang, near)} und die ferne, {Write.PlaceInSpace(lang, far)}, landen beide bei {Write.Place(lang, At(near, 0))}."),
                lang.Pick(
                    "The slider for the distance changes nothing in the picture: its number is the one that is left out.",
                    "Der Regler für die Entfernung ändert nichts am Bild: Genau seine Zahl wird weggelassen."),
            ];
    }

    private static string Divided(Lang lang, Vector3D corner)
    {
        Vector2D place = At(corner, 1);
        bool isExact = Math.Abs(place.X * 100 - Math.Round(place.X * 100)) < 1e-9 && Math.Abs(place.Y * 100 - Math.Round(place.Y * 100)) < 1e-9;
        (string number, string at) = (Write.Number(lang, corner.Z), Write.Place(lang, place));
        return lang.Pick(
            $"Divided by {number}, it lands at {(isExact ? "" : "about ")}{at}.",
            $"Durch {number} geteilt landet sie {(isExact ? "" : "etwa ")}bei {at}.");
    }

    // Each of the three numbers is -1 or 1, seen from the middle of the cube.
    private Vector3D Corner(int right, int up, int forward) => new(Side + right, up, Distance + forward);

    private IReadOnlyList<Vector3D> Around(int forward) => [Corner(1, 1, forward), Corner(-1, 1, forward), Corner(-1, -1, forward), Corner(1, -1, forward), Corner(1, 1, forward)];

    private static Vector3D[] BackAndForth(int number, Vector3D from, Vector3D to) => number % 2 == 0 ? [from, to] : [to, from];
}
