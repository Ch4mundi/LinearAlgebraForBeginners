namespace LinearAlgebra.Core.Tests;

public class OwnDirectionsTests
{
    private const double Tiny = 1e-12;

    // The matrix that makes a cloth longer along (2, 1) and narrower along (1, −1), in chapter 9.
    private static readonly Matrix2D Pulled = new(new Vector2D(1.5, 0.5), new Vector2D(1, 1));

    [Test]
    public void TwoLinesThatAreNotAtARightAngle()
    {
        OwnDirections own = Pulled.OwnDirections();

        Assert.That(own.Kind, Is.EqualTo(OwnKind.Two));
        Assert.That(own.Lines.Select(line => line.Factor), Is.EqualTo([2, 0.5]), "the strong one first");
        AssertSame(own.Lines[0].Direction, new Vector2D(2 / Math.Sqrt(5), 1 / Math.Sqrt(5)));
        AssertSame(own.Lines[1].Direction, new Vector2D(Math.Sqrt(0.5), -Math.Sqrt(0.5)));
        Assert.That(own.Lines[0].Direction.Dot(own.Lines[1].Direction), Is.GreaterThan(0.3));
    }

    [Test]
    public void RowsAndColumnsAreNotMixedUp()
    {
        // The same numbers with rows and columns exchanged have the same factors, but other lines.
        OwnDirections own = Matrix2D.FromRows(1.5, 0.5, 1, 1).OwnDirections();

        Assert.That(own.Lines.Select(line => line.Factor), Is.EqualTo([2, 0.5]));
        AssertSame(own.Lines[0].Direction, new Vector2D(Math.Sqrt(0.5), Math.Sqrt(0.5)));
        AssertSame(own.Lines[1].Direction, new Vector2D(1 / Math.Sqrt(5), -2 / Math.Sqrt(5)));
    }

    [Test]
    public void AMirrorTurnsTheArrowsOnOneLineAround()
    {
        OwnDirections own = Matrix2D.Mirror(90).OwnDirections();

        Assert.That(own.Kind, Is.EqualTo(OwnKind.Two));
        Assert.That(own.Lines, Is.EqualTo([new OwnLine(new Vector2D(0, 1), 1), new OwnLine(new Vector2D(1, 0), -1)]));
    }

    [Test]
    public void OneLineIfThePlaneIsSlanted()
    {
        Assert.That(Matrix2D.Slant(1).OwnDirections().Kind, Is.EqualTo(OwnKind.One));
        Assert.That(Matrix2D.Slant(1).OwnDirections().Lines, Is.EqualTo([new OwnLine(new Vector2D(1, 0), 1)]));
        Assert.That(new Matrix2D(new Vector2D(1, -3), new Vector2D(0, 1)).OwnDirections().Lines, Is.EqualTo([new OwnLine(new Vector2D(0, 1), 1)]), "upright");
    }

    [Test]
    public void ATurnHasNoLineButAHalfTurnHasEveryOne()
    {
        for (int degrees = 1; degrees < 180; degrees++)
        {
            Assert.That(Matrix2D.Turn(degrees).OwnDirections().Kind, Is.EqualTo(OwnKind.None), $"{degrees}°");
            Assert.That(Matrix2D.Turn(-degrees).OwnDirections().Kind, Is.EqualTo(OwnKind.None), $"-{degrees}°");
        }

        AssertEvery(Matrix2D.Turn(180), -1);
        AssertEvery(Matrix2D.Resting, 1);
        AssertEvery(new Matrix2D(new Vector2D(2, 0), new Vector2D(0, 2)), 2);
        AssertEvery(default, 0);

        static void AssertEvery(Matrix2D matrix, double factor)
        {
            Assert.That(matrix.OwnDirections().Kind, Is.EqualTo(OwnKind.Every));
            Assert.That(matrix.OwnDirections().Lines, Is.EqualTo([new OwnLine(new Vector2D(1, 0), factor), new OwnLine(new Vector2D(0, 1), factor)]));
        }
    }

    [Test]
    public void AFlatPlaneHasTheFactor0()
    {
        // Everything falls straight onto the line along (2, 1). On that line nothing changes, and what stands at a right angle to it disappears.
        OwnDirections own = Matrix2D.FromRows(0.8, 0.4, 0.4, 0.2).OwnDirections();

        Assert.That(own.Kind, Is.EqualTo(OwnKind.Two));
        Assert.That(own.Lines[0].Factor, Is.EqualTo(1).Within(Tiny));
        Assert.That(own.Lines[1].Factor, Is.EqualTo(0).Within(Tiny));
        AssertSame(own.Lines[1].Direction, new Vector2D(1 / Math.Sqrt(5), -2 / Math.Sqrt(5)));
        Assert.That(Matrix2D.FromRows(0, 1, 0, 0).OwnDirections().Lines, Is.EqualTo([new OwnLine(new Vector2D(1, 0), 0)]), "flat, and only one line");
    }

    [Test]
    public void TheStrongLineIsTheOneWithTheLargerFactorWithoutItsSign()
    {
        Assert.That(Matrix2D.Stretch(1, -3).OwnDirections().Lines.Select(line => line.Factor), Is.EqualTo([-3, 1]));

        // The rabbits of chapter 9: the golden ratio, and a factor that lets the direction jump from side to side.
        OwnDirections rabbits = new Matrix2D(new Vector2D(1, 1), new Vector2D(1, 0)).OwnDirections();
        double golden = (1 + Math.Sqrt(5)) / 2;
        Assert.That(rabbits.Lines.Select(line => line.Factor), Is.EqualTo([golden, 1 - golden]).Within(Tiny));
        Assert.That(rabbits.Lines[0].Direction.X / rabbits.Lines[0].Direction.Y, Is.EqualTo(golden).Within(Tiny));
    }

    /// <summary>The number below the root is a whole number here, so there is no doubt about its sign.</summary>
    [Test]
    public void TheNumberOfLinesIsRightForAllMatricesWithHalves()
    {
        var counts = new Dictionary<OwnKind, int>();
        foreach ((int a, int b, int c, int d) in Numbers(4))
        {
            Matrix2D matrix = Matrix2D.FromRows(a / 2.0, b / 2.0, c / 2.0, d / 2.0);
            OwnDirections own = matrix.OwnDirections();

            Assert.That(own.Kind, Is.EqualTo(KindOf(a, b, c, d)), $"{matrix}");
            AssertLines(matrix, own);
            counts[own.Kind] = counts.GetValueOrDefault(own.Kind) + 1;
        }

        Assert.That(counts, Is.EquivalentTo(new Dictionary<OwnKind, int> { [OwnKind.Two] = 4472, [OwnKind.One] = 248, [OwnKind.None] = 1832, [OwnKind.Every] = 9 }));
    }

    /// <summary>Tenths are not exact in doubles, and 3 · 0.1 is even another number than 0.3. Neither changes the answer.</summary>
    [Test]
    public void TheNumberOfLinesIsRightForAllMatricesWithTenths()
    {
        foreach ((int a, int b, int c, int d) in Numbers(10))
        {
            OwnKind expected = KindOf(a, b, c, d);
            Matrix2D matrix = Matrix2D.FromRows(a / 10.0, b / 10.0, c / 10.0, d / 10.0);
            Matrix2D multiplied = Matrix2D.FromRows(a * 0.1, b * 0.1, c * 0.1, d * 0.1);
            if (matrix.OwnDirections().Kind != expected || multiplied.OwnDirections().Kind != expected)
            {
                Assert.Fail($"{matrix} should have the answer {expected}.");
            }

            AssertLines(matrix, matrix.OwnDirections());
        }
    }

    /// <summary>Whether an arrow swings round is asked for each arrow alone, and has to fit the lines that are found without any arrow.</summary>
    [Test]
    public void AnArrowHasAFactorExactlyIfItIsOnAnOwnLine()
    {
        foreach ((int a, int b, int c, int d) in Numbers(3))
        {
            Matrix2D matrix = Matrix2D.FromRows(a / 2.0, b / 2.0, c / 2.0, d / 2.0);
            OwnDirections own = matrix.OwnDirections();
            for (int x = -3; x <= 3; x++)
            {
                for (int y = -3; y <= 3; y++)
                {
                    // The matrix makes (ax + by, cx + dy) of it. On its line, both products are the same.
                    bool stays = (x, y) != (0, 0) && x * (c * x + d * y) == y * (a * x + b * y);
                    double? factor = matrix.FactorOf(new Vector2D(x, y));
                    Assert.That(factor is not null, Is.EqualTo(stays), $"{matrix} and ({x}, {y})");
                    if (factor is { } multiple)
                    {
                        AssertSame(matrix * new Vector2D(x, y), multiple * new Vector2D(x, y));
                        Assert.That(own.Kind == OwnKind.Every
                            ? own.Lines[0].Factor == multiple
                            : own.Lines.Any(line => Math.Abs(line.Factor - multiple) < 1e-9 && Math.Abs(line.Direction.X * y - line.Direction.Y * x) < 1e-9), $"{matrix} and ({x}, {y})");
                    }
                }
            }
        }
    }

    [Test]
    public void AnArrowWithoutLengthHasNoFactor()
    {
        Assert.That(Pulled.FactorOf(Vector2D.Zero), Is.Null);
        Assert.That(default(Matrix2D).FactorOf(Vector2D.Zero), Is.Null);
        Assert.That(default(Matrix2D).FactorOf(new Vector2D(1, 2)), Is.Zero, "nothing is left of it, and nothing swings round");
    }

    [Test]
    public void ItDoesNotMatterHowLargeTheMatrixIs()
    {
        foreach (double size in new[] { 1e-6, 1e6 })
        {
            Assert.That((new Matrix2D(size * Pulled.First, size * Pulled.Second)).OwnDirections().Kind, Is.EqualTo(OwnKind.Two));
            Assert.That(new Matrix2D(new Vector2D(size, 0), new Vector2D(size, size)).OwnDirections().Kind, Is.EqualTo(OwnKind.One));
            Assert.That(new Matrix2D(new Vector2D(0, size), new Vector2D(-size, 0)).OwnDirections().Kind, Is.EqualTo(OwnKind.None));
            Assert.That(new Matrix2D(new Vector2D(size, 0), new Vector2D(0, size)).OwnDirections().Kind, Is.EqualTo(OwnKind.Every));
        }

        // The closest that three digits come to the border from both sides.
        Assert.That(Matrix2D.FromRows(999, 0, 0, 998).OwnDirections().Kind, Is.EqualTo(OwnKind.Two));
        Assert.That(Matrix2D.FromRows(999, -1, 1, 998).OwnDirections().Kind, Is.EqualTo(OwnKind.None));
    }

    private static OwnKind KindOf(int a, int b, int c, int d)
    {
        int belowTheRoot = (a - d) * (a - d) + 4 * b * c;
        return belowTheRoot > 0 ? OwnKind.Two
            : belowTheRoot < 0 ? OwnKind.None
            : a == d && b == 0 && c == 0 ? OwnKind.Every : OwnKind.One;
    }

    // Each direction put into the matrix gives its multiple.
    private static void AssertLines(Matrix2D matrix, OwnDirections own)
    {
        bool isRight = own.Lines.Count == own.Kind switch { OwnKind.None => 0, OwnKind.One => 1, _ => 2 }
            && own.Lines.All(line => (matrix * line.Direction - line.Factor * line.Direction).Length < 1e-9
                && Math.Abs(line.Direction.Length - 1) < Tiny
                && line.Direction is { X: > 0 } or { X: 0, Y: > 0 })
            && (own.Kind != OwnKind.Two || Math.Abs(own.Lines[0].Factor) >= Math.Abs(own.Lines[1].Factor) - Tiny)
            && (own.Lines.Count < 2 || !new Matrix2D(own.Lines[0].Direction, own.Lines[1].Direction).IsFlat);
        if (!isRight)
        {
            Assert.Fail($"{matrix}: {string.Join(", ", own.Lines)}");
        }
    }

    private static IEnumerable<(int A, int B, int C, int D)> Numbers(int largest)
    {
        int[] numbers = [.. Enumerable.Range(-largest, 2 * largest + 1)];
        return from a in numbers from b in numbers from c in numbers from d in numbers select (a, b, c, d);
    }

    private static void AssertSame(Vector2D actual, Vector2D expected) =>
        Assert.That((actual - expected).Length, Is.LessThan(Tiny), $"{actual} should be {expected}.");
}
