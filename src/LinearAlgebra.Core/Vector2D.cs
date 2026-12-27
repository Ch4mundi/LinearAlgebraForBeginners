namespace LinearAlgebra.Core;

/// <summary>An arrow in the plane: so far to the right, so far up. Where it begins does not matter.</summary>
/// <remarks>
/// Exactly two doubles in this order, because whole arrays of arrows are passed to JavaScript without copying them. The name keeps
/// it apart from System.Numerics.Vector2, which has only 7 digits.
/// </remarks>
/// <param name="X">How far to the right, negative for the left.</param>
/// <param name="Y">How far up, negative for down.</param>
public readonly record struct Vector2D(double X, double Y)
{
    /// <summary>The arrow without length. It is the only one without a direction.</summary>
    public static Vector2D Zero => default;

    /// <summary>How long the arrow is.</summary>
    public double Length => double.Hypot(X, Y);

    /// <summary>
    /// Where the arrow points: 0 is to the right, 90 is up, always less than 360. Null for the arrow without length, because it
    /// points nowhere, and a text that says "0°" would be wrong.
    /// </summary>
    public double? Direction
    {
        get
        {
            if (this == Zero)
            {
                return null;
            }

            double degrees = double.RadiansToDegrees(Math.Atan2(Y, X));

            // An arrow a tiny bit below the right has -1E-17 degrees, and 360 - 1E-17 is 360 in doubles.
            // "+ 0.0" turns -0 into 0.
            return degrees < 0 && degrees + 360 < 360 ? degrees + 360 : Math.Max(degrees, 0) + 0.0;
        }
    }

    /// <summary>The arrow with this direction and length. Quarter turns are exact: 90 degrees leads straight up, not almost.</summary>
    /// <param name="degrees">The direction: 0 is to the right, 90 is up. Any number of turns in both directions is allowed.</param>
    /// <param name="length">The length.</param>
    public static Vector2D At(double degrees, double length = 1)
    {
        (double sin, double cos) = Math.SinCos(double.DegreesToRadians(degrees));
        return length * (degrees % 90 == 0 ? new Vector2D(Math.Round(cos) + 0.0, Math.Round(sin) + 0.0) : new Vector2D(cos, sin));
    }

    /// <summary>
    /// The dot product: the length of the shadow of one arrow on the other, times the length of that other one. 0 if they stand at a
    /// right angle, negative if they point away from each other.
    /// </summary>
    public double Dot(Vector2D other) => X * other.X + Y * other.Y;

    /// <summary>
    /// The shadow of this arrow on the line of another one, with the light falling at a right angle to that line. Null if the other
    /// one has no length, because then there is no line.
    /// </summary>
    public Vector2D? ShadowOn(Vector2D other) => other == Zero ? null : Dot(other) / other.Dot(other) * other;

    /// <summary>One arrow after the other: from the beginning of the first to the end of the second.</summary>
    public static Vector2D operator +(Vector2D a, Vector2D b) => new(a.X + b.X, a.Y + b.Y);

    /// <summary>The arrow that leads from the end of b to the end of a.</summary>
    public static Vector2D operator -(Vector2D a, Vector2D b) => new(a.X - b.X, a.Y - b.Y);

    /// <summary>The same arrow, turned around.</summary>
    public static Vector2D operator -(Vector2D a) => new(0 - a.X, 0 - a.Y);

    /// <summary>The arrow made longer or shorter. A negative factor also turns it around.</summary>
    public static Vector2D operator *(double factor, Vector2D a) => new(factor * a.X, factor * a.Y);
}
