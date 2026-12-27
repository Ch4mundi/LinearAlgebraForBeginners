namespace LinearAlgebra.Core.Tests;

public class Matrix2DTests
{
    private static readonly Matrix2D Slanted = Matrix2D.Slant(1);
    private static readonly Matrix2D QuarterTurn = Matrix2D.Turn(90);

    [Test]
    public void TheColumnsAreThePlacesOfTheUnitArrows()
    {
        Matrix2D matrix = Matrix2D.FromRows(
            3, 1,
            -2, 4);

        Assert.That(matrix * new Vector2D(1, 0), Is.EqualTo(new Vector2D(3, -2)));
        Assert.That(matrix * new Vector2D(0, 1), Is.EqualTo(new Vector2D(1, 4)));
        Assert.That(matrix * new Vector2D(2, 5), Is.EqualTo(new Vector2D(11, 16)));
    }

    [Test]
    public void TheOrderMatters()
    {
        Assert.That(Slanted * QuarterTurn, Is.EqualTo(Matrix2D.FromRows(1, -1, 1, 0)), "first turn, then slant");
        Assert.That(QuarterTurn * Slanted, Is.EqualTo(Matrix2D.FromRows(0, -1, 1, 1)), "first slant, then turn");
    }

    [Test]
    public void AProductIsOneMovementAfterTheOther()
    {
        Matrix2D first = Matrix2D.FromRows(2, -1, 0.5, 3);
        Matrix2D then = Matrix2D.FromRows(-1, 4, 2, 1.5);
        var arrow = new Vector2D(-3, 2);

        Assert.That(then * first * arrow, Is.EqualTo(then * (first * arrow)));
    }

    [Test]
    public void QuarterTurnsAreExact()
    {
        Assert.That(QuarterTurn, Is.EqualTo(Matrix2D.FromRows(0, -1, 1, 0)));
        Assert.That(Matrix2D.Turn(180), Is.EqualTo(Matrix2D.FromRows(-1, 0, 0, -1)));
        Assert.That(QuarterTurn * QuarterTurn * QuarterTurn * QuarterTurn, Is.EqualTo(Matrix2D.Resting));
    }

    [Test]
    public void NamedMovements()
    {
        Assert.That(Matrix2D.Stretch(2, 0.5) * new Vector2D(3, 4), Is.EqualTo(new Vector2D(6, 2)));
        Assert.That(Matrix2D.Slant(0.5) * new Vector2D(1, 2), Is.EqualTo(new Vector2D(2, 2)));
        Assert.That(Matrix2D.Mirror(0) * new Vector2D(3, 4), Is.EqualTo(new Vector2D(3, -4)), "over the level axis");
        Assert.That(Matrix2D.Mirror(90) * new Vector2D(3, 4), Is.EqualTo(new Vector2D(-3, 4)), "over the upright axis");
        Assert.That(Matrix2D.Mirror(45) * new Vector2D(3, 4), Is.EqualTo(new Vector2D(4, 3)), "over the diagonal");
        Assert.That(Matrix2D.Shadow(0) * new Vector2D(3, 4), Is.EqualTo(new Vector2D(3, 0)));
        Assert.That(Matrix2D.Shadow(45) * new Vector2D(3, 4), Is.EqualTo(new Vector2D(3.5, 3.5)));
    }

    [Test]
    public void MirrorsAndShadowsInEveryDirection()
    {
        var arrow = new Vector2D(1.3, -0.7);
        for (int degrees = 0; degrees < 180; degrees++)
        {
            Matrix2D mirror = Matrix2D.Mirror(degrees);
            Matrix2D shadow = Matrix2D.Shadow(degrees);
            Vector2D line = Vector2D.At(degrees);

            AssertSame(mirror * mirror, Matrix2D.Resting, 1e-14, $"mirrored twice, {degrees}°");
            Assert.That((mirror * line - line).Length, Is.LessThan(1e-14), $"the line itself stays, {degrees}°");
            Assert.That(mirror.Determinant, Is.EqualTo(-1).Within(1e-14), $"{degrees}°");

            Assert.That((shadow * arrow - arrow.ShadowOn(line)!.Value).Length, Is.LessThan(1e-14), $"{degrees}°");
            Assert.That(shadow.IsFlat, Is.True, $"{degrees}°");
        }
    }

    [Test]
    public void TheWayBack()
    {
        Matrix2D matrix = Matrix2D.FromRows(3, 1, 1, 2);

        Assert.That(matrix.Determinant, Is.EqualTo(5));
        Assert.That(matrix.TryInvert(out Matrix2D back), Is.True);
        AssertSame(back, Matrix2D.FromRows(0.4, -0.2, -0.2, 0.6), 1e-15, "inverse");
        AssertSame(back * matrix, Matrix2D.Resting, 1e-15, "there and back");
        AssertSame(matrix * back, Matrix2D.Resting, 1e-15, "back and there");
    }

    [Test]
    public void NoWayBackFromAFlatPlane()
    {
        Assert.That(Matrix2D.FromRows(1, 2, 2, 4).TryInvert(out Matrix2D back), Is.False);
        Assert.That(back, Is.EqualTo(default(Matrix2D)));
    }

    // -0 comes from both: a 0 that gets a minus sign, and a 0 that is divided by a negative determinant.
    [TestCase(2, 0, 0, 4)]
    [TestCase(-2, 0, 0, 4)]
    [TestCase(0, 1, 1, 0)]
    [TestCase(0, -1, 1, 0)]
    public void AnInverseHasNoMinusZero(double a, double b, double c, double d)
    {
        Assert.That(Matrix2D.FromRows(a, b, c, d).TryInvert(out Matrix2D back), Is.True);

        double[] numbers = [back.First.X, back.First.Y, back.Second.X, back.Second.Y];
        Assert.That(numbers.Count(number => number == 0), Is.EqualTo(2));
        Assert.That(numbers.Any(number => number == 0 && double.IsNegative(number)), Is.False);
    }

    // Everything a visitor can set by dragging in steps of a tenth, compared with whole numbers.
    [Test]
    public void FlatIsRightForAllMatricesWithTenths()
    {
        int flat = 0, notZeroInDoubles = 0, wrong = 0;
        for (int a = -20; a <= 20; a++)
        for (int b = -20; b <= 20; b++)
        for (int c = -20; c <= 20; c++)
        for (int d = -20; d <= 20; d++)
        {
            Matrix2D matrix = Matrix2D.FromRows(a / 10.0, b / 10.0, c / 10.0, d / 10.0);
            bool isFlat = a * d == b * c;

            flat += isFlat ? 1 : 0;
            notZeroInDoubles += isFlat && matrix.Determinant != 0 ? 1 : 0;
            wrong += matrix.IsFlat != isFlat ? 1 : 0;
        }

        Assert.That(wrong, Is.Zero);
        Assert.That((flat, notZeroInDoubles), Is.EqualTo((17_441, 1_440)), "the numbers in 01-FINDINGS. The second is why a comparison with 0 is not enough");
    }

    [Test]
    public void SmallIsNotFlat()
    {
        Assert.That(Matrix2D.Stretch(0.001, 0.001).IsFlat, Is.False);
        Assert.That(Matrix2D.Stretch(1e-8, 1e-8).IsFlat, Is.False);
        Assert.That(Matrix2D.FromRows(100, 99.9, 100, 100).IsFlat, Is.False, "narrow, but not flat");
        Assert.That(default(Matrix2D).IsFlat, Is.True, "everything in one point");
        Assert.That(Matrix2D.Stretch(1, 0).IsFlat, Is.True);
        Assert.That(Matrix2D.FromRows(1e6 / 3, 2e6 / 3, 1e6 / 7, 2e6 / 7).IsFlat, Is.True, "large numbers");
    }

    [Test]
    public void BothWaysBeginAtRestAndEndExactly()
    {
        foreach (Matrix2D matrix in MatricesWithHalves().Append(Matrix2D.FromRows(0.1, 1.0 / 3, -0.7, 2.2)))
        {
            Assert.That(matrix.StraightWay(0), Is.EqualTo(Matrix2D.Resting));
            Assert.That(matrix.StraightWay(1), Is.EqualTo(matrix));
            AssertSame(matrix.TurningWay(0), Matrix2D.Resting, 1e-15, $"{matrix}");
            Assert.That(matrix.TurningWay(1), Is.EqualTo(matrix));
            AssertSame(matrix.TurningWay(1 - 1e-12), matrix, 1e-10, $"no jump at the end, {matrix}");
        }
    }

    [Test]
    public void AHalfTurnTurnsToTheLeft()
    {
        AssertSame(Matrix2D.Turn(180).TurningWay(0.5), QuarterTurn, 1e-15, "halfway");
        AssertSame(Matrix2D.FromRows(-1, 0, -0.0, -1).TurningWay(0.5), QuarterTurn, 1e-15, "with -0");
        AssertSame(Matrix2D.Turn(-180).TurningWay(0.5), QuarterTurn, 1e-15, "the same matrix");
        AssertSame(Matrix2D.Turn(180).StraightWay(0.5), default, 1e-15, "why the straight way is wrong here");
    }

    [Test]
    public void TurnsAreOnlyTurnedOnTheWay()
    {
        for (int degrees = -179; degrees <= 180; degrees++)
        {
            AssertSame(Matrix2D.Turn(degrees).TurningWay(0.3), Matrix2D.Turn(0.3 * degrees), 1e-14, $"{degrees}°");
        }
    }

    [Test]
    public void ASlantSlidesTheStraightWay() =>
        Assert.That(Slanted.StraightWay(0.5), Is.EqualTo(Matrix2D.FromRows(1, 0.5, 0, 1)));

    [Test]
    public void ThePlaneIsFlatOnTheWayOnlyIfItIsFlippedAndThenOnce()
    {
        const int Steps = 200;
        foreach (Matrix2D matrix in MatricesWithHalves().Where(matrix => !matrix.IsFlat))
        {
            int changes = 0;
            bool wasPositive = true;
            for (int i = 1; i < Steps; i++)
            {
                // Beside the round shares: exactly 0 there would be counted twice.
                double determinant = matrix.TurningWay((i + 1e-6) / Steps).Determinant;
                Assert.That(determinant, Is.Not.Zero);
                changes += determinant > 0 == wasPositive ? 0 : 1;
                wasPositive = determinant > 0;
            }

            if (changes != (matrix.Determinant < 0 ? 1 : 0))
            {
                Assert.Fail($"{matrix} is flat {changes} times on the way");
            }
        }
    }

    // All matrices with entries from -3 to 3 in steps of a half.
    private static IEnumerable<Matrix2D> MatricesWithHalves() =>
        from a in Enumerable.Range(-6, 13)
        from b in Enumerable.Range(-6, 13)
        from c in Enumerable.Range(-6, 13)
        from d in Enumerable.Range(-6, 13)
        select Matrix2D.FromRows(a / 2.0, b / 2.0, c / 2.0, d / 2.0);

    private static void AssertSame(Matrix2D actual, Matrix2D expected, double tolerance, string message)
    {
        double difference = Math.Max((actual.First - expected.First).Length, (actual.Second - expected.Second).Length);
        if (!(difference <= tolerance))
        {
            Assert.Fail($"{message}: {actual} instead of {expected}");
        }
    }
}
