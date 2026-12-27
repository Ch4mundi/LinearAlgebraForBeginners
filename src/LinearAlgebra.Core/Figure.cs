namespace LinearAlgebra.Core;

/// <summary>A figure on the plane that shows what a movement does to it.</summary>
public static class Figure
{
    /// <summary>
    /// The corners of a letter F that stands in the first square, not touching the two unit arrows on its floor and at its wall. An F
    /// that has been turned or mirrored looks different every time; a square would not.
    /// </summary>
    public static IReadOnlyList<Vector2D> F { get; } =
    [
        new(0.2, 0.1), new(0.4, 0.1), new(0.4, 0.4), new(0.7, 0.4), new(0.7, 0.56),
        new(0.4, 0.56), new(0.4, 0.74), new(0.8, 0.74), new(0.8, 0.9), new(0.2, 0.9),
    ];

    /// <summary>Where a matrix takes the corners of a figure. The lines between them stay straight, so nothing else is needed.</summary>
    public static Vector2D[] Moved(Matrix2D matrix, IReadOnlyList<Vector2D> corners) => [.. corners.Select(corner => matrix * corner)];
}
