namespace LinearAlgebra.Core.Tests;

public class Matrix3DTests
{
    private static readonly Vector3D Right = new(1, 0, 0);
    private static readonly Vector3D Up = new(0, 1, 0);
    private static readonly Vector3D Forward = new(0, 0, 1);

    private static readonly Turning[] Turnings = Enum.GetValues<Turning>();

    [Test]
    public void TheColumnsAreThePlacesOfTheUnitArrows()
    {
        Matrix3D matrix = Matrix3D.FromRows(new(3, 1, 0), new(-2, 4, 5), new(7, 6, -1));

        Assert.That(matrix, Is.EqualTo(new Matrix3D(new(3, -2, 7), new(1, 4, 6), new(0, 5, -1))));
        Assert.That(matrix * Right, Is.EqualTo(new Vector3D(3, -2, 7)));
        Assert.That(matrix * Up, Is.EqualTo(new Vector3D(1, 4, 6)));
        Assert.That(matrix * Forward, Is.EqualTo(new Vector3D(0, 5, -1)));
        Assert.That(matrix * new Vector3D(2, 5, -3), Is.EqualTo(new Vector3D(11, 1, 47)));
        Assert.That(Matrix3D.Resting * new Vector3D(2, 5, -3), Is.EqualTo(new Vector3D(2, 5, -3)));
    }

    // The names of the three turns, and nothing else, say which way they go. All six arrows by hand: whoever exchanges two of them mirrors the cube.
    [Test]
    public void TippingTakesUpToForwardSpinningForwardToTheRightAndRollingTheRightUp()
    {
        Matrix3D tip = Matrix3D.Turn(Turning.TipBackwards, 90);
        Assert.That((tip * Right, tip * Up, tip * Forward), Is.EqualTo((Right, Forward, -Up)), "tip backwards");

        Matrix3D spin = Matrix3D.Turn(Turning.Spin, 90);
        Assert.That((spin * Right, spin * Up, spin * Forward), Is.EqualTo((-Forward, Up, Right)), "spin");

        Matrix3D roll = Matrix3D.Turn(Turning.Roll, 90);
        Assert.That((roll * Right, roll * Up, roll * Forward), Is.EqualTo((Up, -Right, Forward)), "roll");
    }

    [Test]
    public void RollingIsTheTurnOfThePlane()
    {
        for (int degrees = -400; degrees <= 400; degrees += 5)
        {
            Matrix3D turn = Matrix3D.Turn(Turning.Roll, degrees);
            Matrix2D flat = Matrix2D.Turn(degrees);

            AssertSame(turn, new(new(flat.First.X, flat.First.Y, 0), new(flat.Second.X, flat.Second.Y, 0), Forward), 2e-15, $"{degrees}°");
        }
    }

    [Test]
    public void ATurnKeepsLengthsAnglesAndItsOwnDirection([ValueSource(nameof(Turnings))] Turning turning)
    {
        Vector3D axis = turning switch { Turning.TipBackwards => Right, Turning.Spin => Up, _ => Forward };
        for (int degrees = -360; degrees <= 360; degrees += 5)
        {
            Matrix3D turn = Matrix3D.Turn(turning, degrees);

            Assert.That(turn * axis, Is.EqualTo(axis), $"{degrees}°");
            Assert.That(turn.Determinant, Is.EqualTo(1).Within(1e-14), $"{degrees}°");
            Assert.That((turn * new Vector3D(1, -2, 3)).Dot(turn * new Vector3D(2, 0.5, -1)), Is.EqualTo(new Vector3D(1, -2, 3).Dot(new Vector3D(2, 0.5, -1))).Within(1e-13), $"{degrees}°");
            AssertSame(Matrix3D.Turn(turning, -degrees) * turn, Matrix3D.Resting, 1e-14, $"{degrees}° there and back");
        }
    }

    [Test]
    public void FourQuarterTurnsAreNone([ValueSource(nameof(Turnings))] Turning turning)
    {
        Matrix3D quarter = Matrix3D.Turn(turning, 90);

        Assert.That(quarter * quarter, Is.EqualTo(Matrix3D.Turn(turning, 180)));
        Assert.That(quarter * quarter * quarter, Is.EqualTo(Matrix3D.Turn(turning, -90)));
        Assert.That(quarter * quarter * quarter * quarter, Is.EqualTo(Matrix3D.Resting));
        Assert.That(new[] { quarter, quarter * quarter, quarter * quarter * quarter }, Has.None.EqualTo(Matrix3D.Resting));
    }

    // In the plane it never matters which of two turns comes first (chapter 5). In space it always does, forwards and backwards.
    [Test]
    public void TwoDifferentQuarterTurnsNeverGiveTheSameInBothOrders()
    {
        foreach (Turning one in Turnings)
        {
            foreach (Turning other in Turnings.Where(other => other != one))
            {
                foreach (int back in new[] { 1, -1 })
                {
                    (Matrix3D first, Matrix3D then) = (Matrix3D.Turn(one, 90), Matrix3D.Turn(other, 90 * back));

                    Assert.That(then * first, Is.Not.EqualTo(first * then), $"{one} and {other}, {back}");
                }
            }
        }

        Assert.That(Matrix3D.Turn(Turning.Spin, 90) * Matrix3D.Turn(Turning.TipBackwards, 90), Is.EqualTo(new Matrix3D(-Forward, Right, -Up)), "first tip, then spin");
        Assert.That(Matrix3D.Turn(Turning.TipBackwards, 90) * Matrix3D.Turn(Turning.Spin, 90), Is.EqualTo(new Matrix3D(Up, Forward, Right)), "first spin, then tip");
    }

    // A cube has 6 sides that can be at the front, and each of them can stand in 4 ways.
    [Test]
    public void TheThreeQuarterTurnsLeadToExactly24Positions()
    {
        var steps = new Dictionary<Matrix3D, int> { [Matrix3D.Resting] = 0 };
        var next = new Queue<Matrix3D>(steps.Keys);
        while (next.TryDequeue(out Matrix3D position))
        {
            foreach (Turning turning in Turnings)
            {
                Matrix3D after = Matrix3D.Turn(turning, 90) * position;
                if (steps.TryAdd(after, steps[position] + 1))
                {
                    next.Enqueue(after);
                }
            }
        }

        Assert.That(steps, Has.Count.EqualTo(24));
        Assert.That(steps.Values.CountBy(count => count).OrderBy(group => group.Key).Select(group => group.Value), Is.EqualTo(new[] { 1, 3, 7, 9, 4 }), "how many turns they need, from 0 to 4");
        foreach (Matrix3D position in steps.Keys)
        {
            double[] numbers = Numbers(position);
            Assert.That(position.Determinant, Is.EqualTo(1), $"{position}");
            Assert.That(numbers.Count(number => number == 0), Is.EqualTo(6), $"{position}");
            Assert.That(numbers.Count(number => Math.Abs(number) == 1), Is.EqualTo(3), $"{position}");
            Assert.That(numbers.Any(IsMinusZero), Is.False, $"{position}: -0");
        }
    }

    [Test]
    public void ProductsAreThoseOfTheOtherMatrix()
    {
        var random = new Random(2);
        for (int i = 0; i < 1000; i++)
        {
            (Matrix3D first, Matrix3D then) = (Any(random), Any(random));
            var arrow = new Vector3D(Number(random), Number(random), Number(random));

            Assert.That(ToArray(then * first), Is.EqualTo((ToMatrix(then) * ToMatrix(first)).ToArray()).Within(1e-12));
            Vector3D end = then * arrow;
            Assert.That(new[] { end.X, end.Y, end.Z }, Is.EqualTo(ToMatrix(then).Apply([arrow.X, arrow.Y, arrow.Z])).Within(1e-12));
            Assert.That((then * first * arrow - then * (first * arrow)).Length, Is.LessThan(1e-11), "one movement after the other");
        }
    }

    [Test]
    public void TheDeterminantOfAProductIsTheProductOfTheDeterminants()
    {
        var random = new Random(3);
        for (int i = 0; i < 1000; i++)
        {
            (Matrix3D first, Matrix3D then) = (Any(random), Any(random));

            Assert.That((then * first).Determinant, Is.EqualTo(then.Determinant * first.Determinant).Within(1e-9));
        }
    }

    [Test]
    public void TheDeterminantSaysHowLargeAVolumeBecomes()
    {
        Assert.That(new Matrix3D(2 * Right, 3 * Up, 0.5 * Forward).Determinant, Is.EqualTo(3));
        Assert.That(new Matrix3D(-Right, Up, Forward).Determinant, Is.EqualTo(-1), "mirrored");
        Assert.That(new Matrix3D(Up, Right, Forward).Determinant, Is.EqualTo(-1), "mirrored, too");
        Assert.That(Matrix3D.FromRows(new(1, 2, 3), new(4, 5, 6), new(7, 8, 10)).Determinant, Is.EqualTo(-3));
        Assert.That(new Matrix3D(Right, new(5, 1, 0), new(-3, 7, 1)).Determinant, Is.EqualTo(1), "slanting keeps every volume");
    }

    [Test]
    public void ThereAndBackIsAtRest()
    {
        var random = new Random(4);
        int count = 0;
        while (count < 1000)
        {
            Matrix3D there = Any(random);
            if (Math.Abs(there.Determinant) < 1)
            {
                continue; // the smaller it is, the larger the errors
            }

            count++;
            Assert.That(there.TryInvert(out Matrix3D back), Is.True);
            AssertSame(back * there, Matrix3D.Resting, 1e-11, $"{there}");
            AssertSame(there * back, Matrix3D.Resting, 1e-11, $"{there}, the other way round");
        }

        Assert.That(Matrix3D.FromRows(new(1, 1, 1), new(0, 1, 1), new(0, 0, 1)).TryInvert(out Matrix3D exact), Is.True);
        Assert.That(exact, Is.EqualTo(Matrix3D.FromRows(new(1, -1, 0), new(0, 1, -1), new(0, 0, 1))));
    }

    [Test]
    public void TheWayBackFromATurnIsTheTurnBack([ValueSource(nameof(Turnings))] Turning turning)
    {
        Assert.That(Matrix3D.Turn(turning, 90).TryInvert(out Matrix3D back), Is.True);
        Assert.That(back, Is.EqualTo(Matrix3D.Turn(turning, -90)));
        Assert.That(Numbers(back).Any(IsMinusZero), Is.False);
    }

    [Test]
    public void FlatHasNoWayBack()
    {
        double third = 1 / 3.0;
        var grey = new Vector3D(third, third, third);
        Matrix3D[] flat =
        [
            new(grey, grey, grey), // everything on one line
            new(Right, Up, new(1, 1, 0)), // on a sheet
            new(new(0.1, 0.2, 0.3), new(0.4, 0.5, 0.6), new(0.7, 0.8, 0.9)), // in doubles, its determinant is not 0
            new(Right, Up, Vector3D.Zero),
            default,
        ];

        foreach (Matrix3D matrix in flat)
        {
            Assert.That(matrix.IsFlat, Is.True, $"{matrix}, determinant {matrix.Determinant}");
            Assert.That(matrix.TryInvert(out Matrix3D back), Is.False, $"{matrix}");
            Assert.That(back, Is.EqualTo(default(Matrix3D)));
        }

        Assert.That(flat[2].Determinant, Is.Not.EqualTo(0), "so it is no good to compare it with 0");
    }

    // Every matrix with whole numbers from -1 to 1, in tenths, and then random ones with three digits, against whole numbers.
    [Test]
    public void FlatIsRightForTenthsAndForThreeDigits()
    {
        int flat = 0;
        for (int code = 0; code < 19683; code++) // 3 to the power of 9
        {
            int[] numbers = [.. Enumerable.Range(0, 9).Select(place => code / (int)Math.Pow(3, place) % 3 - 1)];
            bool isFlat = Determinant(numbers) == 0;
            flat += isFlat ? 1 : 0;
            Assert.That(Of(numbers, 10).IsFlat, Is.EqualTo(isFlat), string.Join(' ', numbers));
        }

        Assert.That(flat, Is.EqualTo(7875));

        var random = new Random(5);
        for (int i = 0; i < 20_000; i++)
        {
            int[] numbers = [.. Enumerable.Range(0, 9).Select(_ => random.Next(-999, 1000))];
            if (i % 2 == 0)
            {
                // The third column is a mix of the other two. With one more or less, it lies as close to the sheet as it can.
                int[] mix = [.. Enumerable.Range(0, 3).Select(row => (numbers[row] + numbers[3 + row]) / 2)];
                mix.CopyTo(numbers, 6);
            }

            Assert.That(Of(numbers, 100).IsFlat, Is.EqualTo(Determinant(numbers) == 0), string.Join(' ', numbers));
        }

        static Matrix3D Of(int[] numbers, double parts)
        {
            double[] n = [.. numbers.Select(number => number / parts)];
            return new(new(n[0], n[1], n[2]), new(n[3], n[4], n[5]), new(n[6], n[7], n[8]));
        }

        static long Determinant(int[] n) =>
            (long)n[0] * (n[4] * n[8] - n[5] * n[7]) + (long)n[1] * (n[5] * n[6] - n[3] * n[8]) + (long)n[2] * (n[3] * n[7] - n[4] * n[6]);
    }

    // The elimination has a border of its own. Just above ours, it must not find anything to give up at.
    [Test]
    public void WhateverIsNotFlatHasAWayBack()
    {
        var random = new Random(6);
        int close = 0;
        for (int i = 0; i < 20_000; i++)
        {
            var first = new Vector3D(Number(random), Number(random), Number(random));
            var second = new Vector3D(Number(random), Number(random), Number(random));
            double size = Math.Pow(10, random.Next(-12, 13));
            double beside = Math.Pow(10, -8 - 4 * random.NextDouble());
            Vector3D third = Number(random) * first + Number(random) * second + beside * new Vector3D(Number(random), Number(random), Number(random));
            var matrix = new Matrix3D(first, size * second, 1 / size * third);

            Assert.That(matrix.TryInvert(out Matrix3D back), Is.EqualTo(!matrix.IsFlat));
            if (!matrix.IsFlat)
            {
                close++;
                Assert.That(Numbers(back).All(double.IsFinite), Is.True);
            }
        }

        Assert.That(close, Is.InRange(2000, 18_000), "some on both sides of the border");
    }

    [Test]
    public void SmallIsNotFlat()
    {
        var tiny = new Matrix3D(1e-9 * Right, Up, 1e9 * Forward);

        Assert.That(tiny.IsFlat, Is.False);
        Assert.That(tiny.TryInvert(out Matrix3D back), Is.True);
        AssertSame(back * tiny, Matrix3D.Resting, 1e-15, "there and back");
    }

    [Test]
    public void TheStraightWayBeginsAtRestAndEndsExactlyThere()
    {
        double third = 1 / 3.0;
        var grey = new Vector3D(third, third, third);
        foreach (Matrix3D matrix in (Matrix3D[])[new(grey, grey, grey), new(2 * Right, 0.5 * Up, -Forward), Matrix3D.FromRows(new(0.1, 0.7, 0.3), new(1, 2, 3), new(0, -0.9, 4))])
        {
            Assert.That(matrix.StraightWay(0), Is.EqualTo(Matrix3D.Resting));
            Assert.That(matrix.StraightWay(1), Is.EqualTo(matrix));
            AssertSame(matrix.StraightWay(0.25), new(
                0.75 * Right + 0.25 * matrix.First, 0.75 * Up + 0.25 * matrix.Second, 0.75 * Forward + 0.25 * matrix.Third), 1e-15, "a quarter of the way");
            Assert.That(Numbers(matrix.StraightWay(1)).Any(IsMinusZero), Is.False);
        }
    }

    private static double Number(Random random) => Math.Round(6 * random.NextDouble() - 3, 2);

    private static Matrix3D Any(Random random) => new(
        new(Number(random), Number(random), Number(random)), new(Number(random), Number(random), Number(random)), new(Number(random), Number(random), Number(random)));

    private static double[] Numbers(Matrix3D matrix) =>
        [matrix.First.X, matrix.First.Y, matrix.First.Z, matrix.Second.X, matrix.Second.Y, matrix.Second.Z, matrix.Third.X, matrix.Third.Y, matrix.Third.Z];

    private static bool IsMinusZero(double number) => number == 0 && double.IsNegative(number);

    private static double[,] ToArray(Matrix3D matrix) => new[,]
    {
        { matrix.First.X, matrix.Second.X, matrix.Third.X },
        { matrix.First.Y, matrix.Second.Y, matrix.Third.Y },
        { matrix.First.Z, matrix.Second.Z, matrix.Third.Z },
    };

    private static Matrix ToMatrix(Matrix3D matrix) => new(ToArray(matrix));

    private static void AssertSame(Matrix3D actual, Matrix3D expected, double tolerance, string message)
    {
        double farthest = new[] { actual.First - expected.First, actual.Second - expected.Second, actual.Third - expected.Third }.Max(difference => difference.Length);
        Assert.That(farthest, Is.LessThanOrEqualTo(tolerance), $"{message}: {actual} instead of {expected}");
    }
}
