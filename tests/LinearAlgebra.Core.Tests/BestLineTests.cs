using System.Numerics;

namespace LinearAlgebra.Core.Tests;

public class BestLineTests
{
    // Both worked out by hand: 5m + 3n = 13 and 3m + 3n = 9 for the plant, and 30m + 10n = 25 and 10m + 5n = 10 for the five points.
    [Test]
    public void TheLinesOfChapter11()
    {
        BestLine plant = Through((0, 1.5), (1, 2), (2, 5.5));
        Assert.That(new[] { plant.Slope, plant.AtZero, plant.SumOfSquares }, Is.EqualTo(new[] { 2, 1, 1.5 }).Within(1e-14));

        BestLine five = Through((0, 1.5), (1, 0.5), (2, 2), (3, 3.5), (4, 2.5));
        Assert.That(new[] { five.Slope, five.AtZero, five.SumOfSquares }, Is.EqualTo(new[] { 0.5, 1, 2.5 }).Within(1e-14));
        Assert.That((five.At(0), five.At(4)), Is.EqualTo((1.0, 3.0)).Within(1e-14));

        BestLine level = Through((0, 0), (1, 1), (2, 0));
        Assert.That(new[] { level.Slope, level.AtZero, level.SumOfSquares }, Is.EqualTo(new[] { 0, 1 / 3.0, 2 / 3.0 }).Within(1e-15));
    }

    [Test]
    public void AThousandSetsOfPointsComparedWithFractions()
    {
        var random = new Random(11);
        int tested = 0;
        while (tested < 1000)
        {
            (int X, int Y)[] places = [.. Enumerable.Range(0, random.Next(2, 13)).Select(_ => (random.Next(-20, 21), random.Next(-20, 21)))];
            BestLine? best = BestLine.Through([.. places.Select(place => new Vector2D(place.X, place.Y))]);
            if (places.All(place => place.X == places[0].X))
            {
                Assert.That(best, Is.Null);
                continue;
            }

            // Sums of whole numbers are exact, and only the last division is not.
            BigInteger count = places.Length, x = 0, y = 0, xx = 0, xy = 0;
            foreach ((int right, int up) in places)
            {
                (x, y, xx, xy) = (x + right, y + up, xx + right * right, xy + right * up);
            }

            BigInteger below = count * xx - x * x;
            (BigInteger steep, BigInteger high) = (count * xy - x * y, xx * y - x * xy);
            BigInteger squares = places.Aggregate(BigInteger.Zero, (sum, place) => sum + BigInteger.Pow(place.Y * below - steep * place.X - high, 2));

            string message = string.Join(" ", places);
            Assert.That(best, Is.Not.Null, message);
            Assert.That(best!.Slope, Is.EqualTo((double)steep / (double)below).Within(1e-11), message);
            Assert.That(best.AtZero, Is.EqualTo((double)high / (double)below).Within(1e-10), message);
            Assert.That(best.SumOfSquares, Is.EqualTo((double)squares / (double)(below * below)).Within(1e-9), message);
            tested++;
        }
    }

    // The shadow of the goal, with as many directions as there are places.
    [Test]
    public void TheMistakesStandAtARightAngleToBothArrows()
    {
        foreach (Vector2D[] places in Random(300))
        {
            BestLine best = BestLine.Through(places)!;
            double[] mistakes = [.. places.Select(place => place.Y - best.At(place.X))];

            Assert.That(mistakes.Zip(places, (mistake, place) => mistake * place.X).Sum(), Is.Zero.Within(1e-9), "to the arrow a");
            Assert.That(mistakes.Sum(), Is.Zero.Within(1e-10), "to the arrow b");
            Assert.That(mistakes.Sum(mistake => mistake * mistake), Is.EqualTo(best.SumOfSquares).Within(1e-9));
        }
    }

    // The meaning of the word, without any equation: every other line has a larger sum.
    [Test]
    public void EveryOtherLineIsWorse()
    {
        var random = new Random(4);
        foreach (Vector2D[] places in Random(300))
        {
            BestLine best = BestLine.Through(places)!;
            for (int i = 0; i < 20; i++)
            {
                (double steeper, double higher) = (random.NextDouble() - 0.5, random.NextDouble() - 0.5);
                BestLine other = best with { Slope = best.Slope + steeper, AtZero = best.AtZero + higher };
                Assert.That(places.Sum(place => Math.Pow(place.Y - other.At(place.X), 2)), Is.GreaterThan(best.SumOfSquares));
            }
        }
    }

    [Test]
    public void NothingIsLeftIfThereIsALineThroughAllPlaces()
    {
        BestLine two = Through((1, 2), (3, 8));
        Assert.That(new[] { two.Slope, two.AtZero, two.SumOfSquares }, Is.EqualTo(new[] { 3, -1, 0.0 }).Within(1e-14), "two places have a line of their own");

        BestLine many = Through((-2, 7), (0, 3), (0, 3), (1, 1), (5, -7));
        Assert.That(new[] { many.Slope, many.AtZero, many.SumOfSquares }, Is.EqualTo(new[] { -2, 3, 0.0 }).Within(1e-13));
    }

    [Test]
    public void PlacesAboveEachOtherHaveNoBestLine()
    {
        Assert.That(BestLine.Through([]), Is.Null);
        Assert.That(BestLine.Through([new(2, 3)]), Is.Null, "a single one");
        Assert.That(BestLine.Through([new(2, 3), new(2, 3)]), Is.Null, "the same one twice");
        Assert.That(BestLine.Through([new(0, 1), new(0, 2), new(0, 5)]), Is.Null, "above 0");
        Assert.That(BestLine.Through([new(0.1 + 0.2, 1), new(0.3, 2)]), Is.Null, "a rounding error is not a distance");
        Assert.That(() => BestLine.Through([new(0, 1), new(1, double.NaN)]), Throws.ArgumentException);
        Assert.That(() => BestLine.Through([new(0, 1), new(double.PositiveInfinity, 1)]), Throws.ArgumentException);
    }

    // Years, and the pixels of a large photo: large numbers with small differences, or with large ones.
    [Test]
    public void LargeAndSmallNumbers()
    {
        BestLine years = Through((2024, 1.5), (2025, 2), (2026, 5.5));
        Assert.That(years.Slope, Is.EqualTo(2).Within(1e-12));
        Assert.That(years.At(2024), Is.EqualTo(1).Within(1e-11));

        foreach (double unit in (double[])[1e-9, 1e-3, 1e3, 1e9])
        {
            BestLine best = Through((0, 1.5), (unit, 2), (2 * unit, 5.5));
            Assert.That(best.Slope * unit, Is.EqualTo(2).Within(1e-12), $"{unit}");
            Assert.That(best.AtZero, Is.EqualTo(1).Within(1e-12), $"{unit}");
        }
    }

    private static BestLine Through(params (double X, double Y)[] places) =>
        BestLine.Through([.. places.Select(place => new Vector2D(place.X, place.Y))]) ?? throw new AssertionException("there is no best line");

    private static IEnumerable<Vector2D[]> Random(int count)
    {
        var random = new Random(7);
        for (int i = 0; i < count; i++)
        {
            yield return [.. Enumerable.Range(0, random.Next(2, 30)).Select(_ => new Vector2D(10 * random.NextDouble() - 5, 10 * random.NextDouble() - 5))];
        }
    }
}
