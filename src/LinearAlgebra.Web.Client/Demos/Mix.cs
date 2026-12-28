using LinearAlgebra.Core;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>How much of the arrow a, and how much of the arrow b.</summary>
public readonly record struct Amounts(double OfA, double OfB);

/// <summary>
/// How to get to a place with some of one arrow and some of another. There is one mix, none, or there are endlessly many, and nothing
/// else.
/// </summary>
/// <param name="Kind">How many mixes there are.</param>
/// <param name="Examples">The only one, none, or two of endlessly many.</param>
public sealed record Mix(SolutionKind Kind, IReadOnlyList<Amounts> Examples)
{
    /// <summary>Looks for the mixes of a and b that lead from 0 to a place.</summary>
    public static Mix To(Vector2D place, Vector2D a, Vector2D b)
    {
        // Whether something is flat is decided by Matrix2D alone, also below: a place lies on the line of an arrow if the two are flat.
        if (new Matrix2D(a, b).TryInvert(out Matrix2D inverse))
        {
            Vector2D amounts = inverse * place;
            return new Mix(SolutionKind.One, [new Amounts(amounts.X, amounts.Y)]);
        }

        if (a == Vector2D.Zero)
        {
            // Nothing of a, or once a: that changes nothing. If b has no length either, only 0 can be reached.
            return b == Vector2D.Zero && place != Vector2D.Zero || !new Matrix2D(b, place).IsFlat
                ? new Mix(SolutionKind.None, [])
                : new Mix(SolutionKind.Endless, [new Amounts(0, Share(place, b)), new Amounts(1, Share(place, b))]);
        }

        // Whatever is taken of b can be made up for with a. So one mix does without b, and another one takes it once.
        return new Matrix2D(a, place).IsFlat
            ? new Mix(SolutionKind.Endless, [new Amounts(Share(place, a), 0), new Amounts(Share(place - b, a), 1)])
            : new Mix(SolutionKind.None, []);
    }

    // How many times the arrow has to be taken to get to a place on its line.
    private static double Share(Vector2D place, Vector2D arrow) => arrow == Vector2D.Zero ? 0 : place.Dot(arrow) / arrow.Dot(arrow);
}
