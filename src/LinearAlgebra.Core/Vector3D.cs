namespace LinearAlgebra.Core;

/// <summary>An arrow in space: so far to the right, so far up, so far forward. Where it begins does not matter.</summary>
/// <remarks>
/// Exactly three doubles in this order, because whole arrays of arrows are passed to JavaScript without copying them. No number is ever -0.
/// </remarks>
/// <param name="X">How far to the right, negative for the left.</param>
/// <param name="Y">How far up, negative for down.</param>
/// <param name="Z">
/// How far forward, away from the viewer, negative for towards them. Many books and three.js count this number the other way. Here it says how far in
/// front of the eye something is, and dividing by it makes a picture with perspective.
/// </param>
public readonly record struct Vector3D(double X, double Y, double Z)
{
    /// <summary>The arrow without length.</summary>
    public static Vector3D Zero => default;

    /// <summary>How long the arrow is. Exact for whole numbers such as (2, 3, 6), which Pythagoras twice in a row would not be.</summary>
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);

    /// <summary>
    /// The dot product: the length of the shadow of one arrow on the other, times the length of that other one. 0 if they stand at a
    /// right angle, negative if they point away from each other.
    /// </summary>
    public double Dot(Vector3D other) => X * other.X + Y * other.Y + Z * other.Z + 0.0;

    /// <summary>
    /// The shadow of this arrow on the line of another one, with the light falling at a right angle to that line. Null if the other
    /// one has no length, because then there is no line.
    /// </summary>
    public Vector3D? ShadowOn(Vector3D other) => other == Zero ? null : Dot(other) / other.Dot(other) * other;

    /// <summary>One arrow after the other: from the beginning of the first to the end of the second.</summary>
    public static Vector3D operator +(Vector3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    /// <summary>The arrow that leads from the end of b to the end of a.</summary>
    public static Vector3D operator -(Vector3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    /// <summary>The same arrow, turned around.</summary>
    public static Vector3D operator -(Vector3D a) => new(0 - a.X, 0 - a.Y, 0 - a.Z);

    /// <summary>The arrow made longer or shorter. A negative factor also turns it around.</summary>
    public static Vector3D operator *(double factor, Vector3D a) => new(factor * a.X + 0.0, factor * a.Y + 0.0, factor * a.Z + 0.0); // -1 times 0 is -0
}
