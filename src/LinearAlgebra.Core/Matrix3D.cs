namespace LinearAlgebra.Core;

/// <summary>
/// The three ways to turn something in space, named after what one does with a cube that stands in front of one. "To the left" would not say it: that
/// depends on where one looks from.
/// </summary>
public enum Turning
{
    /// <summary>Takes up to forward: the upper side moves away from the viewer. What lies to the right stays.</summary>
    TipBackwards,

    /// <summary>Takes forward to the right, as a spinning top does. What points up stays.</summary>
    Spin,

    /// <summary>Takes the right up, as a wheel seen from the front. What points forward stays.</summary>
    Roll,
}

/// <summary>
/// A matrix with three rows and three columns: a movement of the whole space in which straight lines stay straight and 0 stays where it
/// is. It is made of its columns, because these say where the three unit arrows go.
/// </summary>
/// <param name="First">The first column: where the arrow to the right, (1, 0, 0), goes.</param>
/// <param name="Second">The second column: where the arrow up, (0, 1, 0), goes.</param>
/// <param name="Third">The third column: where the arrow forward, (0, 0, 1), goes.</param>
public readonly record struct Matrix3D(Vector3D First, Vector3D Second, Vector3D Third)
{
    // How small the determinant has to be, compared with the lengths of the three columns, so that they count as flat. With numbers of up to three
    // digits, it is 0 or at least 1.9E-10 of that, and rounding makes errors of about 1E-15. The elimination in TryInvert has a border of its own for
    // what counts as 0. This one is so far above it that both always say the same.
    private const double FlatShare = 5e-11;

    /// <summary>The space at rest: every arrow stays as it is.</summary>
    public static Matrix3D Resting { get; } = new(new Vector3D(1, 0, 0), new Vector3D(0, 1, 0), new Vector3D(0, 0, 1));

    /// <summary>The matrix as it is written down, row by row.</summary>
    public static Matrix3D FromRows(Vector3D first, Vector3D second, Vector3D third) => new(
        new Vector3D(first.X, second.X, third.X),
        new Vector3D(first.Y, second.Y, third.Y),
        new Vector3D(first.Z, second.Z, third.Z));

    /// <summary>
    /// Turns the space around one of its three directions. These are the directions of the room, wherever earlier turns have taken a thing in it. Quarter
    /// turns are exact.
    /// </summary>
    /// <param name="turning">Which way.</param>
    /// <param name="degrees">How far. Less than 0 is the way back.</param>
    public static Matrix3D Turn(Turning turning, double degrees)
    {
        (double cos, double sin) = Vector2D.At(degrees);
        double back = 0 - sin; // never -0
        return turning switch
        {
            Turning.TipBackwards => Resting with { Second = new Vector3D(0, cos, sin), Third = new Vector3D(0, back, cos) },
            Turning.Spin => Resting with { Third = new Vector3D(sin, 0, cos), First = new Vector3D(cos, 0, back) },
            Turning.Roll => Resting with { First = new Vector3D(cos, sin, 0), Second = new Vector3D(back, cos, 0) },
            _ => throw new ArgumentOutOfRangeException(nameof(turning), turning, null),
        };
    }

    /// <summary>
    /// The determinant: how many times as large every volume becomes. Negative if left and right have been exchanged as in a mirror. To find out whether
    /// it is 0, use <see cref="IsFlat"/>.
    /// </summary>
    public double Determinant =>
        First.X * (Second.Y * Third.Z - Second.Z * Third.Y)
        + First.Y * (Second.Z * Third.X - Second.X * Third.Z)
        + First.Z * (Second.X * Third.Y - Second.Y * Third.X);

    /// <summary>
    /// True if the whole space ends on one sheet, on one line or in one point. Then the determinant is 0, and there is no way back.
    /// </summary>
    /// <remarks>
    /// The only place that decides this, as <see cref="Matrix2D.IsFlat"/> in the plane, and for the same reasons.
    /// </remarks>
    public bool IsFlat => Math.Abs(Determinant) <= FlatShare * First.Length * Second.Length * Third.Length;

    /// <summary>Finds the way back: the matrix that undoes this one.</summary>
    /// <returns>False if the space is flat. Nobody can tell any more where a point came from.</returns>
    public bool TryInvert(out Matrix3D inverse)
    {
        if (IsFlat)
        {
            inverse = default;
            return false;
        }

        // Elimination compares all numbers with the largest one, so a column that is much shorter than the others would count as nothing. Therefore all
        // columns get about the same length first. Powers of two do that without any rounding.
        (double first, double second, double third) = (Scale(First), Scale(Second), Scale(Third));
        var columns = new Matrix3D(first * First, second * Second, third * Third);
        var rows = new Matrix(new[,]
        {
            { columns.First.X, columns.Second.X, columns.Third.X },
            { columns.First.Y, columns.Second.Y, columns.Third.Y },
            { columns.First.Z, columns.Second.Z, columns.Third.Z },
        });
        inverse = new Matrix3D(WhereFrom(Resting.First), WhereFrom(Resting.Second), WhereFrom(Resting.Third));
        return true;

        static double Scale(Vector3D column) => Math.ScaleB(1, -Math.ILogB(column.Length));

        // Which arrow ends at this place? Three equations with three unknowns.
        Vector3D WhereFrom(Vector3D place)
        {
            IReadOnlyList<double> mix = Elimination.Solve(rows, [place.X, place.Y, place.Z]).Values;
            return new Vector3D(first * mix[0] + 0.0, second * mix[1] + 0.0, third * mix[2] + 0.0); // never -0
        }
    }

    /// <summary>
    /// The space on its way from rest to this matrix, with every number moving evenly. Right for stretching and for making it flat. For a turn, use
    /// <see cref="Turn"/> with a growing angle instead: on the straight way, everything would shrink and grow again.
    /// </summary>
    /// <param name="share">0 is the space at rest, 1 is exactly this matrix.</param>
    public Matrix3D StraightWay(double share) => new(
        (1 - share) * Resting.First + share * First,
        (1 - share) * Resting.Second + share * Second,
        (1 - share) * Resting.Third + share * Third);

    /// <summary>Where an arrow goes: as much of each column as it goes to the right, up and forward.</summary>
    public static Vector3D operator *(Matrix3D matrix, Vector3D arrow) => arrow.X * matrix.First + arrow.Y * matrix.Second + arrow.Z * matrix.Third;

    /// <summary>One movement after the other. The one on the right comes first, because it stands next to the arrow.</summary>
    /// <param name="then">What happens second, although it is written on the left.</param>
    /// <param name="first">What happens first.</param>
    public static Matrix3D operator *(Matrix3D then, Matrix3D first) => new(then * first.First, then * first.Second, then * first.Third);
}
