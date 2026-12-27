using System.Globalization;

namespace LinearAlgebra.Core.Tests;

public class EliminationTests
{
    [Test]
    public void TwoEquations()
    {
        Solution solution = Solve(new double[,] { { 2, 1 }, { 1, 3 } }, 5, 10);

        Assert.That(solution.Kind, Is.EqualTo(SolutionKind.One));
        Assert.That(solution.Values, Is.EqualTo(new double[] { 1, 3 }));
        Assert.That(solution.FreeUnknowns, Is.Zero);
    }

    [Test]
    public void ThreeEquations()
    {
        Solution solution = Solve(new double[,] { { 2, 1, -1 }, { -3, -1, 2 }, { -2, 1, 2 } }, 8, -11, -3);

        Assert.That(solution.Kind, Is.EqualTo(SolutionKind.One));
        Assert.That(solution.Values, Is.EqualTo(new double[] { 2, 3, -1 }).Within(1e-14));
    }

    [Test]
    public void TheStepsOfTheTwoEquations()
    {
        IReadOnlyList<EliminationStep> steps = Solve(new double[,] { { 1, 3 }, { 2, 1 } }, 10, 5).Steps;

        Assert.That(steps.Select(Describe), Is.EqualTo(new[]
        {
            "swap 0 and 1: 2 1 5 | 1 3 10",
            "row 1 - 0.5 * row 0: 2 1 5 | 0 2.5 7.5",
            "row 1 / 2.5: 2 1 5 | 0 1 3",
            "row 0 - 1 * row 1: 2 0 2 | 0 1 3",
            "row 0 / 2: 1 0 1 | 0 1 3",
        }));
    }

    [Test]
    public void EndlesslyManySolutions()
    {
        Solution solution = Solve(new double[,] { { 1, 2, 3 }, { 4, 5, 6 }, { 7, 8, 9 } }, 6, 15, 24);

        Assert.That(solution.Kind, Is.EqualTo(SolutionKind.Endless));
        Assert.That(solution.FreeUnknowns, Is.EqualTo(1));
        Assert.That(solution.Values, Is.Empty);
        Assert.That(solution.Steps[^1].After.Row(2).ToArray(), Is.EqualTo(new double[4]), "the last equation says exactly 0 = 0");
    }

    [Test]
    public void NoSolution()
    {
        Solution solution = Solve(new double[,] { { 1, 2, 3 }, { 4, 5, 6 }, { 7, 8, 9 } }, 6, 15, 25);

        Assert.That(solution.Kind, Is.EqualTo(SolutionKind.None));
        Assert.That(solution.Values, Is.Empty);
        double[] last = solution.Steps[^1].After.Row(2).ToArray();
        Assert.That(last[..3], Is.EqualTo(new double[3]), "0 = ...");
        Assert.That(last[3], Is.Not.Zero, "... something");
    }

    [Test]
    public void SpecialCases()
    {
        Assert.That(Solve(new double[,] { { 0, 0 }, { 0, 0 } }, 0, 0), Has.Property(nameof(Solution.FreeUnknowns)).EqualTo(2), "nothing is said");
        Assert.That(Solve(new double[,] { { 0, 0 }, { 0, 0 } }, 0, 1).Kind, Is.EqualTo(SolutionKind.None), "0 = 1");
        Assert.That(Solve(new double[,] { { 1, 1, 1 } }, 3).FreeUnknowns, Is.EqualTo(2), "one equation, three unknowns");
        Assert.That(Solve(new double[,] { { 1, 0 }, { 0, 1 }, { 1, 1 } }, 2, 3, 5).Values, Is.EqualTo(new double[] { 2, 3 }), "three equations that agree");
        Assert.That(Solve(new double[,] { { 1, 0 }, { 0, 1 }, { 1, 1 } }, 2, 3, 6).Kind, Is.EqualTo(SolutionKind.None), "three that do not");
        Assert.That(Solve(new double[,] { { 0, 2, 1 }, { 0, 4, 2 } }, 3, 6).FreeUnknowns, Is.EqualTo(2), "an unknown that never appears");
        Assert.That(Solve(new double[,] { { 1, 0 }, { 0, 1 } }, 4, 5).Steps, Is.Empty, "solved already");
    }

    [Test]
    public void OneSolutionExactlyIfThePlaneIsNotFlat()
    {
        int wrong = 0;
        for (int a = -10; a <= 10; a++)
        for (int b = -10; b <= 10; b++)
        for (int c = -10; c <= 10; c++)
        for (int d = -10; d <= 10; d++)
        {
            Solution solution = Solve(new[,] { { a / 10.0, b / 10.0 }, { c / 10.0, d / 10.0 } }, 0.3, 0.7);
            bool isFlat = Matrix2D.FromRows(a / 10.0, b / 10.0, c / 10.0, d / 10.0).IsFlat;

            // On a flat plane, (3, 7) can be reached only if it lies on the line of the columns.
            SolutionKind expected = !isFlat ? SolutionKind.One
                : (a, b, c, d) != (0, 0, 0, 0) && 7 * a == 3 * c && 7 * b == 3 * d ? SolutionKind.Endless
                : SolutionKind.None;
            wrong += solution.Kind != expected ? 1 : 0;
        }

        Assert.That(wrong, Is.Zero);
    }

    [Test]
    public void SolutionsFitAndStepsCanBePlayedAgain()
    {
        var random = new Random(3);
        var kinds = new Dictionary<SolutionKind, int>();
        for (int i = 0; i < 1000; i++)
        {
            int equations = random.Next(1, 9);
            int unknowns = random.Next(4) == 0 ? random.Next(1, 9) : equations;
            Matrix matrix = MatrixTests.WholeNumbers(random, equations, unknowns);
            double[] rightSide = [.. Enumerable.Range(0, equations).Select(_ => (double)random.Next(-9, 10))];

            Solution solution = Elimination.Solve(matrix, rightSide);

            kinds[solution.Kind] = kinds.GetValueOrDefault(solution.Kind) + 1;
            if (solution.Kind == SolutionKind.One)
            {
                Assert.That(matrix.Apply(solution.Values), Is.EqualTo(rightSide).Within(1e-9), $"system {i}");
            }

            AssertPlaysAgain(matrix, rightSide, solution.Steps, $"system {i}");
        }

        Assert.That(kinds, Has.Count.EqualTo(3), "all three kinds have been tested");
    }

    // Numbers of very different size, as with four corners in a photo of 1600 x 1200: the largest is 2 million, the smallest 1.
    [Test]
    public void EightEquationsForFourCorners()
    {
        (double X, double Y)[] sheet = [(0, 0), (4, 0), (3, 2), (1, 2)];
        (double X, double Y)[] square = [(0, 0), (1, 0), (1, 1), (0, 1)];

        Assert.That(Corners(square, sheet).Values, Is.EqualTo(new double[] { 4, 2, 0, 0, 4, 0, 0, 1 }).Within(1e-14), "calculated with fractions");

        (double X, double Y)[] photo = [(212, 143), (1387, 96), (1511, 1104), (88, 1012)];
        (double X, double Y)[] picture = [(0, 0), (1600, 0), (1600, 1200), (0, 1200)];
        double[] h = [.. Corners(picture, photo).Values];
        for (int i = 0; i < 4; i++)
        {
            (double x, double y) = picture[i];
            double distance = h[6] * x + h[7] * y + 1;
            Assert.That((h[0] * x + h[1] * y + h[2]) / distance, Is.EqualTo(photo[i].X).Within(1e-6));
            Assert.That((h[3] * x + h[4] * y + h[5]) / distance, Is.EqualTo(photo[i].Y).Within(1e-6));
        }

        static Solution Corners((double X, double Y)[] from, (double X, double Y)[] to)
        {
            var matrix = new double[8, 8];
            var rightSide = new double[8];
            for (int i = 0; i < 4; i++)
            {
                ((double x, double y), (double u, double v)) = (from[i], to[i]);
                double[] first = [x, y, 1, 0, 0, 0, -x * u, -y * u];
                double[] second = [0, 0, 0, x, y, 1, -x * v, -y * v];
                for (int column = 0; column < 8; column++)
                {
                    matrix[2 * i, column] = first[column];
                    matrix[2 * i + 1, column] = second[column];
                }

                (rightSide[2 * i], rightSide[2 * i + 1]) = (u, v);
            }

            return Solve(matrix, rightSide);
        }
    }

    [TestCase(1e-9)]
    [TestCase(1e9)]
    public void TheSizeOfTheNumbersDoesNotMatter(double size)
    {
        var values = new[,] { { 1 * size, 2 * size, 3 * size }, { 4 * size, 5 * size, 6 * size }, { 7 * size, 8 * size, 9 * size } };

        Assert.That(Solve(values, 6 * size, 15 * size, 24 * size).Kind, Is.EqualTo(SolutionKind.Endless));
        Assert.That(Solve(values, 6, 15, 24).Kind, Is.EqualTo(SolutionKind.Endless), "only the unknowns are of another size");
        Assert.That(Solve(values, 6, 15, 25).Kind, Is.EqualTo(SolutionKind.None));
        values[2, 2] = 10 * size;
        Assert.That(Solve(values, 6 * size, 15 * size, 25 * size).Values, Is.EqualTo(new double[] { 1, 1, 1 }).Within(1e-12));
    }

    [Test]
    public void WrongInputIsRefused()
    {
        Assert.That(() => Solve(new double[2, 2], 1), Throws.ArgumentException.With.Message.Contains("2 equations").And.Message.Contains("1 numbers"));
        Assert.That(() => Solve(new[,] { { double.NaN } }, 1), Throws.ArgumentException);
        Assert.That(() => Solve(new double[,] { { 1 } }, double.PositiveInfinity), Throws.ArgumentException);
    }

    private static Solution Solve(double[,] matrix, params double[] rightSide) => Elimination.Solve(new Matrix(matrix), rightSide);

    /// <summary>Follows only what the steps say, and compares with what they show after each one.</summary>
    private static void AssertPlaysAgain(Matrix matrix, double[] rightSide, IReadOnlyList<EliminationStep> steps, string message)
    {
        double[][] rows = [.. Enumerable.Range(0, matrix.Rows).Select(row => (double[])[.. matrix.Row(row), rightSide[row]])];
        foreach (EliminationStep step in steps)
        {
            switch (step)
            {
                case SwapStep(int row, int other, _):
                    (rows[row], rows[other]) = (rows[other], rows[row]);
                    break;
                case SubtractStep(int row, double times, int other, _):
                    rows[row] = [.. rows[row].Zip(rows[other], (value, minus) => value - times * minus)];
                    break;
                case DivideStep(int row, double by, _):
                    rows[row] = [.. rows[row].Select(value => value / by)];
                    break;
            }

            for (int row = 0; row < rows.Length; row++)
            {
                Assert.That(rows[row], Is.EqualTo(step.After.Row(row).ToArray()).Within(1e-9), message);
            }
        }
    }

    private static string Describe(EliminationStep step)
    {
        string what = step switch
        {
            SwapStep(int row, int other, _) => $"swap {row} and {other}",
            SubtractStep(int row, double times, int other, _) => $"row {row} - {Write(times)} * row {other}",
            DivideStep(int row, double by, _) => $"row {row} / {Write(by)}",
            _ => "unknown",
        };
        IEnumerable<string> rows = Enumerable.Range(0, step.After.Rows).Select(row => string.Join(' ', step.After.Row(row).ToArray().Select(Write)));
        return $"{what}: {string.Join(" | ", rows)}";

        static string Write(double value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
