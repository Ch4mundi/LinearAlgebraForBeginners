using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>Two equations with two unknowns that share their solution, and the same numbers read in columns.</summary>
public sealed record EquationPair(Equation One, Equation Other)
{
    /// <summary>The first column: how many x there are in both equations.</summary>
    public Vector2D A => new(One.OfX, Other.OfX);

    /// <summary>The second column: how many y.</summary>
    public Vector2D B => new(One.OfY, Other.OfY);

    /// <summary>Where x · a + y · b should lead.</summary>
    public Vector2D Goal => new(One.Right, Other.Right);

    public string Text(Lang lang) => $"{One.Text(lang)} {lang.Pick("and", "und")} {Other.Text(lang)}";
}

/// <summary>
/// The rules of the experiment "Lines or arrows": the same two numbers x and y as a place that should lie on two lines, or as a mix of two arrows that should
/// lead to a goal. Whatever is true in one view is true in the other one.
/// </summary>
/// <param name="Pair">The two equations.</param>
/// <param name="X">The first unknown, in steps of <see cref="Step"/>.</param>
/// <param name="Y">The second unknown.</param>
/// <param name="AsArrows">Whether the numbers are read in columns. Otherwise in rows.</param>
public sealed record TwoViews(EquationPair Pair, double X, double Y, bool AsArrows = false)
{
    public const double Step = 0.5;
    public const double Largest = 3;

    /// <summary>Both views show the same part of the plane: everything that the arrows can reach, and the names beside the lines.</summary>
    public static readonly Area Area = new(-1, -2, 9.4, 6.5);

    // The columns of the first pair stay the same if they are exchanged with the rows. Those of the second one do not.
    public static readonly IReadOnlyList<EquationPair> Pairs = [new(new(2, 1, 5), new(1, 1, 3)), new(new(1, 2, 7), new(1, 1, 4))];

    public static readonly TwoViews Beginning = new(Pairs[0], 1, 1);

    /// <summary>As lines: x to the right and y up.</summary>
    public Vector2D Place => new(X, Y);

    /// <summary>As arrows: where the way along a ends and the way along b begins.</summary>
    public Vector2D Corner => X * Pair.A;

    /// <summary>As arrows: x · a + y · b.</summary>
    public Vector2D End => X * Pair.A + Y * Pair.B;

    public bool IsSolved => Pair.One.Fits(Place) && Pair.Other.Fits(Place);

    /// <summary>What stands at the arrows is outside of their bend.</summary>
    public LabelAt NameAt => new Matrix2D(Pair.A, Pair.B).Determinant > 0 ? LabelAt.Right : LabelAt.Left;

    /// <summary>Whether the arrows pass above the goal, or end there. Then its name stands below it, or it would hide where they end.</summary>
    public bool IsGoalNameBelow
    {
        get
        {
            const double HalfAName = 0.7; // on the narrowest phone, in squares
            if (End.X < Pair.Goal.X - HalfAName)
            {
                return false;
            }

            double x = Math.Min(End.X, Pair.Goal.X);
            double height = x <= Corner.X ? x * Pair.A.Y / Pair.A.X : Corner.Y + (x - Corner.X) * Pair.B.Y / Pair.B.X;
            return height > Pair.Goal.Y + 1e-9;
        }
    }

    /// <summary>The same in both views: for each equation whether the two numbers fit.</summary>
    public IReadOnlyList<string> Sentences(Lang lang) =>
    [
        $"{Lines.NameOf(lang, 1)}: {Pair.One.Try(lang, Place)}",
        $"{Lines.NameOf(lang, 2)}: {Pair.Other.Try(lang, Place)}",
        .. IsSolved ? new[] { lang.Pick($"So this is the solution: x is {Write.Number(lang, X)} and y is {Write.Number(lang, Y)}.", $"Das ist also die Lösung: x ist {Write.Number(lang, X)} und y ist {Write.Number(lang, Y)}.") } : [],
    ];
}
