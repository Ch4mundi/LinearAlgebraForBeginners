using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>What a shadow looks like, compared with the arrow on whose line it falls.</summary>
public enum ShadowKind
{
    /// <summary>The arrow has no length, so nothing casts a shadow.</summary>
    Missing,

    /// <summary>The arrow stands at a right angle to the line.</summary>
    Dot,

    Along,
    Against,
}

/// <summary>
/// The rules of the experiment "The shadow": the light falls at a right angle on the line of the arrow b, which the visitor turns, and the
/// arrow a casts its shadow there.
/// </summary>
/// <param name="A">The arrow that casts the shadow. Its numbers are halves.</param>
/// <param name="Degrees">The direction of the arrow b, a multiple of <see cref="Step"/> from 0 to 345.</param>
/// <param name="Found">What the visitor has found so far.</param>
public sealed record Shadow(Vector2D A, double Degrees, Finds Found)
{
    public const double Snap = 0.5;
    public const double Step = 15;

    /// <summary>How long b is. For the shadow it does not matter.</summary>
    public const double LengthOfB = 2.5;

    /// <summary>What can always be seen.</summary>
    public static readonly Area Area = new(-4, -3, 4, 3);

    public static readonly Area Limits = new(-3, -2, 3, 2);

    /// <summary>
    /// The line lies level at first, like a table. In steps of <see cref="Step"/>, the longest shadow and the dot can only be reached if a
    /// lies on an axis or on a diagonal, as here.
    /// </summary>
    public static readonly Shadow Beginning = new Shadow(new Vector2D(2, 2), 0, default).Look();

    // The numbers of a turned arrow are never exact. So much of both lengths may be missing.
    private const double Hair = 1e-9;

    /// <summary>The arrow on whose line the shadow falls.</summary>
    public Vector2D B => Vector2D.At(Degrees, LengthOfB);

    /// <summary>Where the shadow of a ends. It always begins at 0.</summary>
    public Vector2D End => Kind is ShadowKind.Dot or ShadowKind.Missing ? Vector2D.Zero : A.ShadowOn(B) ?? Vector2D.Zero;

    public ShadowKind Kind =>
        A == Vector2D.Zero ? ShadowKind.Missing
        : Math.Abs(A.Dot(B)) < Hair * A.Length * B.Length ? ShadowKind.Dot
        : A.Dot(B) > 0 ? ShadowKind.Along
        : ShadowKind.Against;

    /// <summary>
    /// The shadow is as long as a, because a lies on the line. It is the direction that counts and not the length: 1° beside the line, the
    /// shadow is still 99.98 % as long as a.
    /// </summary>
    public bool IsLongest => A != Vector2D.Zero && Math.Abs(SideOfA) < Hair * A.Length * B.Length;

    /// <summary>The name of the shadow stands on the side where a is not.</summary>
    public LabelAt NameAt =>
        Kind is ShadowKind.Dot or ShadowKind.Missing ? LabelAt.Beyond
        : SideOfA > 0 == (Kind == ShadowKind.Along) ? LabelAt.Right
        : LabelAt.Left;

    // More than 0 if a is on the left of the line, as seen along b.
    private double SideOfA => B.X * A.Y - B.Y * A.X;

    /// <summary>Another arrow a.</summary>
    public Shadow Drag(Vector2D a) => (this with { A = a }).Look();

    /// <summary>The arrow b points in another direction. It goes to the nearest one that is allowed.</summary>
    public Shadow Turn(double degrees) => (this with { Degrees = (Math.Round(degrees / Step) * Step % 360 + 360) % 360 }).Look();

    /// <summary>How long the shadow is, and where it points: two sentences.</summary>
    public IReadOnlyList<string> Sentences(Lang lang) => Kind == ShadowKind.Missing
        ? [lang.Pick("The arrow a has no length, so it casts no shadow.", "Der Pfeil a hat keine Länge, also wirft er keinen Schatten.")]
        : [lang.Pick($"Length of the shadow: {Write.Rounded(lang, End.Length)}.", $"Länge des Schattens: {Write.Rounded(lang, End.Length)}."), Direction(lang)];

    private string Direction(Lang lang) => (Kind, IsLongest) switch
    {
        (ShadowKind.Dot, _) => lang.Pick("It is only a dot.", "Er ist nur ein Punkt."),
        (ShadowKind.Along, false) => lang.Pick("It points along b.", "Er zeigt in die Richtung von b."),
        (ShadowKind.Along, true) => lang.Pick("It is as long as a itself and points along b.", "Er ist so lang wie a selbst und zeigt in die Richtung von b."),
        (_, false) => lang.Pick("It points against b.", "Er zeigt gegen die Richtung von b."),
        (_, true) => lang.Pick("It is as long as a itself and points against b.", "Er ist so lang wie a selbst und zeigt gegen die Richtung von b."),
    };

    private Shadow Look() => this with
    {
        Found = new Finds(Found.Longest || IsLongest, Found.Dot || Kind == ShadowKind.Dot, Found.Backwards || Kind == ShadowKind.Against),
    };
}

/// <summary>The three shadows that the visitor looks for.</summary>
public readonly record struct Finds(bool Longest, bool Dot, bool Backwards)
{
    /// <summary>What is still missing.</summary>
    public string Progress(Lang lang)
    {
        string[] missing =
        [
            .. new[]
            {
                Longest ? "" : lang.Pick("the longest shadow", "der längste Schatten"),
                Dot ? "" : lang.Pick("a dot", "ein Punkt"),
                Backwards ? "" : lang.Pick("a shadow against b", "ein Schatten gegen b"),
            }.Where(find => find != ""),
        ];
        return missing.Length == 0
            ? lang.Pick("You have found all three.", "Du hast alle drei gefunden.")
            : $"{lang.Pick("Still to find:", "Noch zu finden:")} {string.Join(", ", missing.SkipLast(1))}{(missing.Length > 1 ? lang.Pick(" and ", " und ") : "")}{missing[^1]}.";
    }
}
