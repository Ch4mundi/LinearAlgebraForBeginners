using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Larger, turned over, gone": the visitor drags the two arrows, and reads how many times as large every area has
/// become. ("Area" is already the name of a part of the plane.)
/// </summary>
/// <param name="Matrix">Where the two arrows end.</param>
/// <param name="Found">What the visitor has found so far.</param>
public sealed record Growth(Matrix2D Matrix, GrowthFinds Found)
{
    /// <summary>With halves, every area is exact: a number of quarters.</summary>
    public const double Snap = 0.5;

    public static readonly Area Reach = new(-2, -1.5, 2, 1.5);

    /// <summary>All of the square can always be seen, wherever the two arrows take it.</summary>
    public static readonly Area Area = new(-4.2, -3.2, 4.2, 3.2);

    public static readonly Growth Beginning = new(Matrix2D.Resting, default);

    /// <summary>Another end for one arrow: 0 is a, 1 is b.</summary>
    public Growth Drag(int column, Vector2D tip)
    {
        Matrix2D matrix = column == 0 ? Matrix with { First = tip } : Matrix with { Second = tip };
        return new Growth(matrix, Found.Look(matrix));
    }

    /// <summary>
    /// What a matrix has done to every area, in one sentence. The size and the side are said separately: an area itself is never less than 0.
    /// </summary>
    public static string Describe(Lang lang, Matrix2D matrix)
    {
        if (matrix == Matrix2D.Resting)
        {
            return lang.Pick("The plane is at rest, and every area is as large as at the beginning.", "Die Ebene ist in Ruhe, und jede Fläche ist so groß wie am Anfang.");
        }

        if (matrix.IsFlat)
        {
            return lang.Pick("Nothing is left of any area: the plane is flat.", "Von keiner Fläche ist etwas übrig: Die Ebene ist flach.");
        }

        double size = Math.Abs(matrix.Determinant);
        string times = Write.Number(lang, size);
        string areas = size == 1
            ? lang.Pick("Every area is as large as before", "Jede Fläche ist so groß wie vorher")
            : lang.Pick($"Every area is now {times} times as large as before", $"Jede Fläche ist jetzt {times}-mal so groß wie vorher");
        return matrix.Determinant < 0
            ? lang.Pick($"{areas}, and the plane has been turned over.", $"{areas}, und die Ebene ist umgeklappt.")
            : $"{areas}.";
    }
}

/// <summary>
/// What the visitor looks for. Whether the plane has been turned over makes no difference for the size: 3 times as large is 3 times as large, whichever
/// side is on top. The page says so.
/// </summary>
/// <param name="Threefold">The first way to make everything 3 times as large.</param>
/// <param name="IsThreefoldTwice">A second way has been found as well.</param>
/// <param name="IsOtherShape">Every area as large as before, and yet the square is no square any more.</param>
/// <param name="IsTurnedOver">The plane has been turned over, whatever its size.</param>
/// <param name="IsGone">The plane has become flat.</param>
public readonly record struct GrowthFinds(Matrix2D? Threefold, bool IsThreefoldTwice, bool IsOtherShape, bool IsTurnedOver, bool IsGone)
{
    /// <summary>Everything that this matrix shows is found from now on.</summary>
    public GrowthFinds Look(Matrix2D matrix)
    {
        double size = Math.Abs(matrix.Determinant); // exact, see Growth.Snap
        return new GrowthFinds(
            Threefold ?? (size == 3 ? matrix : null),
            IsThreefoldTwice || (size == 3 && Threefold is { } first && first != matrix),
            IsOtherShape || (size == 1 && !IsSquare(matrix)),
            IsTurnedOver || (!matrix.IsFlat && matrix.Determinant < 0),
            IsGone || matrix.IsFlat);
    }

    /// <summary>What is still missing.</summary>
    public string Progress(Lang lang)
    {
        string[] missing =
        [
            .. new[]
            {
                IsThreefoldTwice ? "" : Threefold is null ? lang.Pick("3 times as large in two ways", "3-mal so groß auf zwei Arten") : lang.Pick("3 times as large in a second way", "3-mal so groß auf eine zweite Art"),
                IsOtherShape ? "" : lang.Pick("another shape of the same size", "eine andere Form mit gleicher Fläche"),
                IsTurnedOver ? "" : lang.Pick("turned over", "umgeklappt"),
                IsGone ? "" : lang.Pick("flat", "flach"),
            }.Where(find => find != ""),
        ];
        return missing.Length == 0
            ? lang.Pick("You have found everything.", "Du hast alles gefunden.")
            : $"{lang.Pick("Still to find:", "Noch zu finden:")} {string.Join(", ", missing.SkipLast(1))}{(missing.Length > 1 ? lang.Pick(" and ", " und ") : "")}{missing[^1]}.";
    }

    private static bool IsSquare(Matrix2D matrix) => matrix.First.Dot(matrix.Second) == 0 && matrix.First.Dot(matrix.First) == matrix.Second.Dot(matrix.Second);
}
