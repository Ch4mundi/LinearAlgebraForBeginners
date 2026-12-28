using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>What the dot product says about two arrows.</summary>
public enum AngleKind
{
    /// <summary>One of them has no length, so there is no angle.</summary>
    Missing,

    /// <summary>They stand at a right angle to each other.</summary>
    Right,

    /// <summary>They point rather in the same direction.</summary>
    Along,

    /// <summary>They point rather away from each other.</summary>
    Against,
}

/// <summary>
/// The rules of the experiment "Find the right angle": the arrow a stays, and the visitor looks for arrows b that stand at a right angle to
/// it. All numbers are whole, so whether the dot product is 0 is never a question of rounding.
/// </summary>
/// <param name="B">The second arrow.</param>
/// <param name="Found">The arrows b at a right angle that have been found so far, each of them once.</param>
public sealed record RightAngle(Vector2D B, IReadOnlyList<Vector2D> Found)
{
    public const double Snap = 1;

    /// <summary>So many there are among all places that the ring can reach.</summary>
    public const int All = 2;

    public static readonly Vector2D A = new(3, 2);

    /// <summary>What can always be seen: a little more than the ring can reach.</summary>
    public static readonly Area Area = new(-5.2, -3.9, 5.2, 3.9);

    public static readonly Area Limits = new(-4, -3, 4, 3);

    public static readonly RightAngle Beginning = new(new Vector2D(1, 3), []);

    /// <summary>The dot product.</summary>
    public double Product => A.Dot(B);

    public AngleKind Kind =>
        B == Vector2D.Zero ? AngleKind.Missing
        : Product == 0 ? AngleKind.Right
        : Product > 0 ? AngleKind.Along
        : AngleKind.Against;

    /// <summary>Another arrow b. If it stands at a right angle and has not been found before, it counts.</summary>
    public RightAngle Try(Vector2D b)
    {
        RightAngle next = this with { B = b };
        return next.Kind == AngleKind.Right && !Found.Contains(b) ? next with { Found = [.. Found, b] } : next;
    }

    /// <summary>The three corners of the small square that marks a right angle. The fourth one is 0.</summary>
    public Vector2D[] Mark
    {
        get
        {
            (Vector2D a, Vector2D b) = (0.4 / A.Length * A, 0.4 / B.Length * B);
            return [a, a + b, b];
        }
    }

    /// <summary>The calculation, and what its result says: two sentences.</summary>
    public IReadOnlyList<string> Sentences(Lang lang) =>
    [
        $"{Write.Products(lang, (A.X, B.X), (A.Y, B.Y))}.",
        Kind switch
        {
            AngleKind.Right => lang.Pick("Exactly 0: b stands at a right angle to a.", "Genau 0: b steht im rechten Winkel zu a."),
            AngleKind.Along => lang.Pick("More than 0: b points rather in the direction of a.", "Mehr als 0: b zeigt eher in die Richtung von a."),
            AngleKind.Against => lang.Pick("Less than 0: b points rather against a.", "Weniger als 0: b zeigt eher gegen die Richtung von a."),
            _ => lang.Pick(
                "This is 0 too, but it does not count: without a length, b has no direction, and so there is no angle.",
                "Das ist auch 0, zählt aber nicht: Ohne Länge hat b keine Richtung, und dann gibt es keinen Winkel."),
        },
    ];

    /// <summary>How far the search has got.</summary>
    public string Progress(Lang lang) => Found.Count switch
    {
        0 => lang.Pick("You have not found a right angle yet.", "Du hast noch keinen rechten Winkel gefunden."),
        < All => lang.Pick("You have found one right angle. There is another one.", "Du hast einen rechten Winkel gefunden. Es gibt noch einen."),
        _ => lang.Pick("You have found both. The red dots show where b ended.", "Du hast beide gefunden. Die roten Punkte zeigen, wo b geendet hat."),
    };
}
