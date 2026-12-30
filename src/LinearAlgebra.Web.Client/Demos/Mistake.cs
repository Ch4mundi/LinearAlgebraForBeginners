using LinearAlgebra.Core;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>How far a line misses a point, straight up or down, for the two experiments of chapter 11.</summary>
/// <param name="X">Where the point is, from left to right.</param>
/// <param name="Height">How high the point is.</param>
/// <param name="OnLine">How high the line is there.</param>
public readonly record struct Mistake(double X, double Height, double OnLine)
{
    /// <summary>More than 0 if the point lies above the line.</summary>
    public double Size => Height - OnLine;

    /// <summary>What the mistake counts: the area of <see cref="Corners"/>.</summary>
    public double Square => Size * Size;

    /// <summary>
    /// The square on the way from the point to the line, corner by corner, beginning at the point. Above the line, it lies on the left of the way, and below the
    /// line on the right: there a rising line does not cross it. It changes sides only where it has no size, so it never jumps.
    /// </summary>
    public Vector2D[] Corners => [new(X, Height), new(X, OnLine), new(X - Size, OnLine), new(X - Size, Height)];
}
