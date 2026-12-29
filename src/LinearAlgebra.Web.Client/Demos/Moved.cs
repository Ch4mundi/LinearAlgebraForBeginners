using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Interop;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>What shows on a plane what a matrix has done to it: the grid, the square between the two unit arrows, and the letter F in this square.</summary>
public static class Moved
{
    /// <summary>The square between the two unit arrows, where a matrix takes it.</summary>
    public static Vector2D[] Square(Matrix2D matrix) => [Vector2D.Zero, matrix.First, matrix.First + matrix.Second, matrix.Second];

    /// <summary>Draws all of it, and replaces what was drawn the last time. The arrows belong above it, see <see cref="NamedArrow"/>.</summary>
    /// <param name="plane">Where to draw.</param>
    /// <param name="matrix">What has happened to the plane.</param>
    /// <param name="outline">Another matrix. Dashed outlines show where it takes the square and the F. They lie below everything else.</param>
    public static void Draw(Plane plane, Matrix2D matrix, Matrix2D? outline = null)
    {
        Remove(plane); // what is replaced keeps its layer

        if (outline is { } other)
        {
            plane.DrawOutline("outline of the square", Square(other), Colour.ChalkSoft);
            plane.DrawOutline("outline of the figure", Figure.Moved(other, Figure.F), Colour.ChalkSoft);
        }

        plane.DrawMovedGrid("grid", matrix);
        plane.DrawShape("square", Square(matrix), Colour.Result);
        plane.DrawShape("figure", Figure.Moved(matrix, Figure.F), Colour.Chalk);
    }

    /// <summary>Removes all of it, for a plane that only shows it while it moves.</summary>
    public static void Remove(Plane plane)
    {
        foreach (string name in (string[])["outline of the square", "outline of the figure", "grid", "square", "figure"])
        {
            plane.Remove(name);
        }
    }
}
