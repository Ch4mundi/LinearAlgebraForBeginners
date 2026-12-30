namespace LinearAlgebra.Core;

/// <summary>
/// The line that fits some places best. "Best" has to be decided first. Here it means: how far the line misses each place, straight up or down, is
/// squared, and the sum of these squares is as small as possible. This is the method of least squares.
/// </summary>
/// <param name="Slope">How much higher the line is one step further to the right.</param>
/// <param name="AtZero">How high it is at 0.</param>
/// <param name="SumOfSquares">What is left: the sum of the squares of all mistakes. 0 if the line goes through every place.</param>
public sealed record BestLine(double Slope, double AtZero, double SumOfSquares)
{
    // Places that are closer to each other than this share of their distance from 0 stand above each other: that is only what rounding has left.
    private const double Hair = 1e-12;

    /// <summary>How high the line is at another place.</summary>
    public double At(double x) => AtZero + Slope * x;

    /// <summary>Finds the best line through some places.</summary>
    /// <param name="places">In any order. The same place may come several times.</param>
    /// <returns>
    /// The only best line, or null if there is none: places that all stand above each other say nothing about how steep it should be, and neither does a
    /// single one.
    /// </returns>
    /// <exception cref="ArgumentException">A number is infinite or not a number.</exception>
    public static BestLine? Through(IReadOnlyList<Vector2D> places)
    {
        if (places.Count == 0)
        {
            return null;
        }

        // Counted from the first place, and with the greatest distance from there as the unit. With years such as 2030, the numbers below would be so large
        // that rounding would decide about them.
        double start = places[0].X;
        double width = places.Max(place => Math.Abs(place.X - start));
        if (double.IsFinite(width) && width <= Hair * places.Max(place => Math.Abs(place.X)))
        {
            return null;
        }

        // Read in columns, every place is one direction: "goal = slope · a + height · b" with the arrows a, where the places are, and b, only ones. Usually
        // no mix reaches the goal. The closest one has its mistakes at a right angle to both arrows, and that makes two equations.
        double[] a = [.. places.Select(place => (place.X - start) / width)];
        double[] b = [.. places.Select(_ => 1.0)];
        double[] goal = [.. places.Select(place => place.Y)];
        Solution solution = Elimination.Solve(new Matrix(new[,] { { Dot(a, a), Dot(a, b) }, { Dot(b, a), Dot(b, b) } }), [Dot(a, goal), Dot(b, goal)]);
        if (solution.Values is not [double ofA, double ofB])
        {
            return null;
        }

        double[] mistakes = [.. goal.Select((height, i) => height - (ofA * a[i] + ofB * b[i]))];
        return new BestLine(ofA / width, ofB - ofA / width * start, Dot(mistakes, mistakes));
    }

    // The dot product of arrows with any number of directions.
    private static double Dot(double[] one, double[] other) => one.Zip(other, (left, right) => left * right).Sum();
}
