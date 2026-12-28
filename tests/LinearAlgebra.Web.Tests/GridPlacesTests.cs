using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;

namespace LinearAlgebra.Web.Tests;

/// <summary>The self-check looks for the moved grid at a few places. They are only worth something if a wrong grid fails there.</summary>
public class GridPlacesTests
{
    private static readonly Matrix2D Matrix = Matrix2D.FromRows(2, -1, 1, 1.5); // the one of TwoArrows
    private static readonly Area Area = new(-4, -3, 4, 3);

    [Test]
    public void ThereAreEnoughPlacesAndAllAreRight()
    {
        (Vector2D[] lines, Vector2D[] gaps) = GridPlaces.Of(Matrix, Area);

        Assert.That(lines, Has.Length.GreaterThanOrEqualTo(10));
        Assert.That(gaps, Has.Length.GreaterThanOrEqualTo(4));
        Assert.That(lines.Select(place => HasLine(Matrix, place)), Has.All.True);
        Assert.That(gaps.Select(place => HasLine(Matrix, place)), Has.All.False);
    }

    private static IEnumerable<TestCaseData> WrongGrids =>
    [
        new TestCaseData(Matrix2D.FromRows(2, 1, -1, 1.5)).SetArgDisplayNames("rows and columns mixed up"),
        new TestCaseData(Matrix2D.FromRows(2, -1, -1, -1.5)).SetArgDisplayNames("upside down"),
        new TestCaseData(Matrix2D.FromRows(-2, 1, 1, 1.5)).SetArgDisplayNames("left and right exchanged"),
        new TestCaseData(Matrix2D.Resting).SetArgDisplayNames("not moved"),
        new TestCaseData(Matrix2D.FromRows(2.1, -1, 1, 1.5)).SetArgDisplayNames("one number a little wrong"),
    ];

    [TestCaseSource(nameof(WrongGrids))]
    public void AWrongGridFailsAtSeveralPlaces(Matrix2D wrong)
    {
        (Vector2D[] lines, Vector2D[] gaps) = GridPlaces.Of(Matrix, Area);

        Assert.That(lines.Count(place => !HasLine(wrong, place)) + gaps.Count(place => HasLine(wrong, place)), Is.GreaterThanOrEqualTo(3));
    }

    // A line runs through a place if the way back leads to a place with a whole number.
    private static bool HasLine(Matrix2D matrix, Vector2D place)
    {
        Assert.That(matrix.TryInvert(out Matrix2D back), Is.True);
        Vector2D before = back * place;
        return IsWhole(before.X) || IsWhole(before.Y);
    }

    private static bool IsWhole(double value) => Math.Abs(value - Math.Round(value)) < 0.02;
}
