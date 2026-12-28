using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Interop;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>Where the grid of a matrix must have lines, and where it must have none. For the self-check, which looks there on the canvas.</summary>
public static class GridPlaces
{
    private const int Reach = 8; // squares in each direction

    /// <summary>Chooses places at which nothing else is drawn: no axis, no number, and neither the two arrows nor their names.</summary>
    /// <param name="matrix">Takes the grid along. It must not be symmetric, or mixed up rows and columns would make the same grid.</param>
    /// <param name="area">The part of the plane that can be seen in every window.</param>
    public static (Vector2D[] Lines, Vector2D[] Gaps) Of(Matrix2D matrix, Area area)
    {
        List<Vector2D> lines = [], gaps = [];
        for (int i = -2 * Reach; i <= 2 * Reach; i++)
        {
            for (int j = -2 * Reach; j <= 2 * Reach; j++)
            {
                // In halves of a square: on a line if one of the two is whole, and in the middle of a square if none is.
                var before = new Vector2D(i / 2.0, j / 2.0);
                Vector2D place = matrix * before;
                if (IsFree(before) && IsVisible(place, area))
                {
                    (i % 2 == 0 || j % 2 == 0 ? lines : gaps).Add(place);
                }
            }
        }

        return ([.. lines], [.. gaps]);
    }

    // The two arrows with their names lie along the sides of the first square, the names a little beyond its corners.
    private static bool IsFree(Vector2D before) => !(before is { X: > -0.4 and < 2.3, Y: > -0.6 and < 1.1 } or { Y: > -0.4 and < 2.3, X: > -0.6 and < 1.1 });

    private static bool IsVisible(Vector2D place, Area area) =>
        place.X > area.XMin + 0.2 && place.X < area.XMax - 0.2 && place.Y > area.YMin + 0.2 && place.Y < area.YMax - 0.2
        && Math.Abs(place.X) > 0.45 && Math.Abs(place.Y) > 0.45; // axes with numbers
}
