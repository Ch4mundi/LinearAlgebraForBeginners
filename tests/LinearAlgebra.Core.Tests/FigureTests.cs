namespace LinearAlgebra.Core.Tests;

public class FigureTests
{
    private static readonly Matrix2D[] TurnedOrMirrored =
        [.. Enumerable.Range(1, 3).Select(i => Matrix2D.Turn(90 * i)), .. Enumerable.Range(0, 4).Select(i => Matrix2D.Mirror(45 * i))];

    [Test]
    public void TheFStandsInTheFirstSquareAndDoesNotTouchTheArrows()
    {
        Assert.That(Figure.F.Min(corner => Math.Min(corner.X, corner.Y)), Is.GreaterThanOrEqualTo(0.1));
        Assert.That(Figure.F.Max(corner => Math.Max(corner.X, corner.Y)), Is.LessThanOrEqualTo(0.9));
    }

    // A square looks the same after seven of these movements, an E after one. An F never does.
    [TestCaseSource(nameof(TurnedOrMirrored))]
    public void TheFLooksDifferentAfterEveryTurnAndInEveryMirror(Matrix2D matrix)
    {
        Assert.That(Outline(Figure.Moved(matrix, Figure.F)), Is.Not.EquivalentTo(Outline(Figure.F)));

        // Moved to where its box begins at 0, because only the look counts.
        static IEnumerable<Vector2D> Outline(IReadOnlyList<Vector2D> corners)
        {
            var begin = new Vector2D(corners.Min(corner => corner.X), corners.Min(corner => corner.Y));
            return corners.Select(corner => corner - begin).Select(corner => new Vector2D(Math.Round(corner.X, 9), Math.Round(corner.Y, 9)));
        }
    }

    [Test]
    public void AMatrixTakesEveryCornerInOrder()
    {
        Vector2D[] moved = Figure.Moved(Matrix2D.FromRows(1, 2, 0, 1), Figure.F);

        Assert.That(moved, Has.Length.EqualTo(Figure.F.Count));
        for (int i = 0; i < moved.Length; i++)
        {
            Assert.That((moved[i] - new Vector2D(Figure.F[i].X + 2 * Figure.F[i].Y, Figure.F[i].Y)).Length, Is.LessThan(1e-12));
        }
    }

    // The sign says whether the corners go around to the left or to the right. In a mirror that changes.
    [TestCase(1.5, -0.5, 0.5, 1)]
    [TestCase(0, 1, 1, 0)]
    [TestCase(-2, 0.5, 1, 1)]
    [TestCase(1, 2, 0.5, 1)]
    public void ItsAreaGrowsWithTheDeterminant(double a, double b, double c, double d)
    {
        Matrix2D matrix = Matrix2D.FromRows(a, b, c, d);

        Assert.That(Area(Figure.F), Is.EqualTo(0.2 * 0.8 + 0.3 * 0.16 + 0.4 * 0.16).Within(1e-12), "the stem and the two arms");
        Assert.That(Area(Figure.Moved(matrix, Figure.F)), Is.EqualTo(matrix.Determinant * Area(Figure.F)).Within(1e-12));

        static double Area(IReadOnlyList<Vector2D> corners) => Enumerable.Range(0, corners.Count)
            .Sum(i => new Matrix2D(corners[i], corners[(i + 1) % corners.Count]).Determinant) / 2;
    }
}
