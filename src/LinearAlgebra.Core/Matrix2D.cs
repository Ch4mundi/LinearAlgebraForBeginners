namespace LinearAlgebra.Core;

/// <summary>
/// A matrix with two rows and two columns: a movement of the whole plane in which straight lines stay straight and 0 stays where it
/// is. It is made of its columns, because these say where the two unit arrows go, and everything else follows from that.
/// </summary>
/// <param name="First">The first column: where the arrow (1, 0) goes.</param>
/// <param name="Second">The second column: where the arrow (0, 1) goes.</param>
public readonly record struct Matrix2D(Vector2D First, Vector2D Second)
{
    // How small the angle between the columns has to be, in radians, so that they count as one line. With numbers of up to three
    // digits, columns that are not on one line are at least 5E-7 apart, and rounding makes errors of about 1E-16.
    private const double FlatAngle = 1e-9;

    /// <summary>The plane at rest: every arrow stays as it is.</summary>
    public static Matrix2D Resting { get; } = new(new Vector2D(1, 0), new Vector2D(0, 1));

    /// <summary>The matrix as it is written down, row by row.</summary>
    /// <param name="a">First row, first column.</param>
    /// <param name="b">First row, second column.</param>
    /// <param name="c">Second row, first column.</param>
    /// <param name="d">Second row, second column.</param>
    public static Matrix2D FromRows(double a, double b, double c, double d) => new(new Vector2D(a, c), new Vector2D(b, d));

    /// <summary>Turns the plane around 0. Quarter turns are exact.</summary>
    /// <param name="degrees">How far. More than 0 is to the left, against the hands of a clock.</param>
    public static Matrix2D Turn(double degrees) => new(Vector2D.At(degrees), Vector2D.At(degrees + 90));

    /// <summary>Stretches the plane to the right and up. A factor between 0 and 1 shrinks it, a negative one also flips it.</summary>
    public static Matrix2D Stretch(double x, double y) => new(new Vector2D(x, 0), new Vector2D(0, y));

    /// <summary>Slants the plane: everything slides sideways, the further up the more, and the level line through 0 stays.</summary>
    /// <param name="sideways">How far a point slides that is 1 above the level line.</param>
    public static Matrix2D Slant(double sideways) => new(new Vector2D(1, 0), new Vector2D(sideways, 1));

    /// <summary>Flips the plane over a line through 0, as in a mirror. Exact for the two axes and the two diagonals.</summary>
    /// <param name="degrees">The direction of the line.</param>
    public static Matrix2D Mirror(double degrees) => new(Vector2D.At(2 * degrees), Vector2D.At(2 * degrees - 90));

    /// <summary>Lets every point fall straight onto a line through 0. Afterwards the plane is flat.</summary>
    /// <param name="degrees">The direction of the line.</param>
    public static Matrix2D Shadow(double degrees)
    {
        // Halfway between a point and its mirror image. So it is exact wherever the mirror is.
        Matrix2D mirror = Mirror(degrees);
        return new Matrix2D(0.5 * (Resting.First + mirror.First), 0.5 * (Resting.Second + mirror.Second));
    }

    /// <summary>
    /// The determinant: how many times as large every area becomes. Negative if the plane has been flipped. To find out whether it is
    /// 0, use <see cref="IsFlat"/>.
    /// </summary>
    public double Determinant => First.X * Second.Y - Second.X * First.Y;

    /// <summary>
    /// True if the whole plane ends on one line, or in one point. Then the determinant is 0, and there is no way back.
    /// </summary>
    /// <remarks>
    /// The only place that decides this. In doubles, the determinant of (-2, -1.6 / -1.5, -1.2) is -4.4E-16 and not 0. It is compared
    /// with the lengths of the columns, not with a fixed number: a plane that has only been shrunk a lot is not flat.
    /// </remarks>
    public bool IsFlat => Math.Abs(Determinant) <= FlatAngle * First.Length * Second.Length;

    /// <summary>Finds the way back: the matrix that undoes this one.</summary>
    /// <returns>False if the plane is flat. Nobody can tell any more where a point came from.</returns>
    public bool TryInvert(out Matrix2D inverse)
    {
        if (IsFlat)
        {
            inverse = default;
            return false;
        }

        double determinant = Determinant;
        inverse = FromRows(
            Divide(Second.Y), Divide(-Second.X),
            Divide(-First.Y), Divide(First.X));
        return true;

        double Divide(double value) => value / determinant + 0.0; // never -0
    }

    /// <summary>
    /// The plane on its way from rest to this matrix, with every number moving evenly. Right for slanting and stretching. In a half
    /// turn, the whole plane would be squashed into one point halfway: for that there is <see cref="TurningWay"/>.
    /// </summary>
    /// <param name="share">0 is the plane at rest, 1 is exactly this matrix.</param>
    public Matrix2D StraightWay(double share) => new(
        (1 - share) * Resting.First + share * First,
        (1 - share) * Resting.Second + share * Second);

    /// <summary>
    /// The plane on its way from rest to this matrix, turning where the matrix turns. It never becomes flat on the way, unless the
    /// matrix flips the plane: then it does so exactly once, because a plane cannot be mirrored without leaving it.
    /// </summary>
    /// <remarks>
    /// Every matrix is a stretch in two directions at a right angle, followed by a turn. The stretch goes the straight way, and the
    /// turn turns. It always takes the shorter way around, and a half turn goes to the left. For a turn of 270 degrees to the left,
    /// use <see cref="Turn"/> with a growing angle instead.
    /// </remarks>
    /// <param name="share">0 is the plane at rest, 1 is exactly this matrix.</param>
    public Matrix2D TurningWay(double share)
    {
        if (share == 1)
        {
            return this; // turning back and forth would leave tiny errors, and the chapters show these numbers
        }

        // "+ 0.0" turns -0 into 0. Otherwise a half turn would sometimes go to the right.
        double degrees = double.RadiansToDegrees(Math.Atan2(First.Y - Second.X + 0.0, First.X + Second.Y));
        Matrix2D stretch = Turn(-degrees) * this;
        return Turn(share * degrees) * stretch.StraightWay(share);
    }

    /// <summary>Where an arrow goes: as much of the first column as it goes to the right, and as much of the second as it goes up.</summary>
    public static Vector2D operator *(Matrix2D matrix, Vector2D arrow) => arrow.X * matrix.First + arrow.Y * matrix.Second;

    /// <summary>One movement after the other. The one on the right comes first, because it stands next to the arrow.</summary>
    /// <param name="then">What happens second, although it is written on the left.</param>
    /// <param name="first">What happens first.</param>
    public static Matrix2D operator *(Matrix2D then, Matrix2D first) => new(then * first.First, then * first.Second);
}
