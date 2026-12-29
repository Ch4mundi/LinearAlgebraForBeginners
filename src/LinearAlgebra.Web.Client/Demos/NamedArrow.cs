using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Interop;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>An arrow from 0 to a place, with a name at its point such as "a" or "a + b".</summary>
/// <param name="Label">The name.</param>
/// <param name="Place">Where it ends.</param>
/// <param name="Colour">Its colour.</param>
/// <param name="IsFaint">Dashed, for what was before. Of arrows with the same end, it has to come last, or it is hidden.</param>
public readonly record struct NamedArrow(string Label, Vector2D Place, Colour Colour, bool IsFaint = false)
{
    private static readonly double SameDirection = Math.Cos(double.DegreesToRadians(10));

    /// <summary>
    /// Draws a few arrows that may lie on top of each other, and replaces those of the last time. The longest one lies at the bottom,
    /// so that a shorter one in the same direction can be seen. Arrows that end at the same place share one name. If a longer arrow
    /// goes on in the same direction, the name stands beside the point, and not on the longer arrow.
    /// </summary>
    /// <remarks>
    /// For one group of arrows on a plane, and always with the same number of arrows. One that needs no name gets the label "".
    /// </remarks>
    public static void Draw(Plane plane, params ReadOnlySpan<NamedArrow> arrows) => Draw(plane, arrows, null);

    /// <summary>The same, for arrows on a line that goes on beyond their points: all names stand beside them, and it does not cross them out.</summary>
    public static void DrawOnLine(Plane plane, params ReadOnlySpan<NamedArrow> arrows) => Draw(plane, arrows, LabelAt.Beside);

    /// <summary>The same, for arrows that may come close to each other or to a line in every possible way: each name looks for a place where nothing crosses it.</summary>
    public static void DrawInTheClear(Plane plane, params ReadOnlySpan<NamedArrow> arrows) => Draw(plane, arrows, LabelAt.Clear);

    private static void Draw(Plane plane, ReadOnlySpan<NamedArrow> arrows, LabelAt? labelAt)
    {
        // They have to go first: what is replaced keeps its layer.
        for (int i = 0; i < arrows.Length; i++)
        {
            plane.Remove($"arrow {i}");
        }

        int count = 0;
        foreach ((string label, bool isBeside, NamedArrow arrow) in Arrange(arrows))
        {
            plane.DrawArrow($"arrow {count}", Vector2D.Zero, arrow.Place, arrow.Colour, label, arrow.IsFaint, labelAt: labelAt ?? (isBeside ? LabelAt.Beside : LabelAt.Beyond));
            count++;
        }
    }

    /// <summary>The arrows from the bottom to the top, and what is written at each of them, for example "a = b" at the upper one of two.</summary>
    public static IReadOnlyList<(string Label, bool IsBeside, NamedArrow Arrow)> Arrange(params ReadOnlySpan<NamedArrow> arrows)
    {
        NamedArrow[] all = arrows.ToArray();
        return
        [
            .. all.GroupBy(arrow => (Math.Round(arrow.Place.X, 9), Math.Round(arrow.Place.Y, 9)))
                .OrderByDescending(same => Math.Round(same.First().Place.Length, 9))
                .SelectMany(same => same.Select((arrow, i) => (
                    i == same.Count() - 1 ? string.Join(" = ", same.Select(other => other.Label).Where(label => label != "")) : "",
                    all.Any(other => GoesOn(arrow.Place, other.Place)),
                    arrow))),
        ];
    }

    // True if the other arrow leads further in the same direction, or almost.
    private static bool GoesOn(Vector2D place, Vector2D other) =>
        place != Vector2D.Zero && other.Length > place.Length + 1e-9 && place.Dot(other) > SameDirection * place.Length * other.Length;
}
