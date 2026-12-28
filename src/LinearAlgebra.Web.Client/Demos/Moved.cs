using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Interop;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>What shows on a plane what a matrix has done to it: the grid, the square between the two unit arrows, and the letter F in this square.</summary>
public static class Moved
{
    /// <summary>The square between the two unit arrows, where a matrix takes it.</summary>
    public static Vector2D[] Square(Matrix2D matrix) => [Vector2D.Zero, matrix.First, matrix.First + matrix.Second, matrix.Second];

    /// <summary>Draws all of it, and replaces what was drawn the last time. The arrows belong above it, see <see cref="NamedArrow"/>.</summary>
    public static void Draw(Plane plane, Matrix2D matrix)
    {
        plane.DrawMovedGrid("grid", matrix);
        plane.DrawShape("square", Square(matrix), Colour.Result);
        plane.DrawShape("figure", Figure.Moved(matrix, Figure.F), Colour.Chalk);
    }

    /// <summary>Draws the square and the F of another matrix as dashed outlines. If this comes first, they lie below what <see cref="Draw"/> draws.</summary>
    public static void DrawOutline(Plane plane, Matrix2D matrix)
    {
        plane.DrawOutline("outline of the square", Square(matrix), Colour.ChalkSoft);
        plane.DrawOutline("outline of the figure", Figure.Moved(matrix, Figure.F), Colour.ChalkSoft);
    }
}
