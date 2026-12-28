using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>The directions of the arrow b in the experiment "Two parts, two shadows".</summary>
public enum Slope
{
    Level,
    Uphill,
    Downhill,
    Steep,
}

/// <summary>
/// The rules of the experiment "Two parts, two shadows": the arrow a leads some steps to the side and some up. Each of the two parts casts a
/// shadow of its own on the line of b, one after the other, and together they are the shadow of a.
/// </summary>
/// <param name="A">The arrow that casts the shadow, in whole steps.</param>
/// <param name="Slope">Which arrow b is chosen.</param>
public sealed record Parts(Vector2D A, Slope Slope)
{
    public const double Snap = 1;

    public static readonly Area Area = new(-4, -3, 4, 3);

    public static readonly Area Limits = new(-3, -2, 3, 2);

    /// <summary>So far beside the line lies a shadow that leads back.</summary>
    private const double Aside = 0.4;

    public static readonly Parts Beginning = new(new Vector2D(2, 1), Slope.Uphill);

    /// <summary>A shadow on the line of b.</summary>
    /// <param name="Length">How long it is, less than 0 if it points against b.</param>
    /// <param name="From">Where it begins on the line.</param>
    /// <param name="To">Where it ends on the line.</param>
    /// <param name="Aside">So far beside the line it is drawn.</param>
    /// <param name="NameAt">On which side of it its length is written.</param>
    public readonly record struct Piece(double Length, Vector2D From, Vector2D To, Vector2D Aside, LabelAt NameAt);

    /// <summary>The arrow b. Every one of them has the length 1 and short numbers.</summary>
    public Vector2D B => ArrowOf(Slope);

    /// <summary>Where the steps to the side end and those up begin.</summary>
    public Vector2D Corner => new(A.X, 0);

    /// <summary>How long the shadow of the steps to the side is, less than 0 if it points against b.</summary>
    public double ShadowToTheSide => A.X * B.X;

    /// <summary>The same for the steps up.</summary>
    public double ShadowUp => A.Y * B.Y;

    public static Vector2D ArrowOf(Slope slope) => slope switch
    {
        Slope.Uphill => new Vector2D(0.8, 0.6),
        Slope.Downhill => new Vector2D(0.8, -0.6),
        Slope.Steep => new Vector2D(0.6, 0.8),
        _ => new Vector2D(1, 0),
    };

    /// <summary>
    /// Both shadows, for an arrow b with the length 1 that may be on its way from one slope to another. If the second one leads back, it is
    /// drawn beside the line, or it would lie on the first one. Then the whole of a is on the other side. The lengths are written where a is
    /// not, but that of the first shadow gives way to a second one beside it.
    /// </summary>
    public (Piece ToTheSide, Piece Up) PiecesOn(Vector2D b)
    {
        (double side, double up) = (A.X * b.X, A.Y * b.Y);
        bool isAAbove = b.X * A.Y - b.Y * A.X >= 0;
        bool isCornerAbove = -b.Y * A.X > 0 || b.Y * A.X == 0 && isAAbove;
        bool isBack = side * up < 0;
        Vector2D aside = isBack ? (isAAbove ? Aside : -Aside) * new Vector2D(b.Y, -b.X) : Vector2D.Zero;
        return (
            new Piece(side, Vector2D.Zero, side * b, Vector2D.Zero, OnTheOtherSide(isBack ? !isCornerAbove : isCornerAbove, side)),
            new Piece(up, side * b, (side + up) * b, aside, OnTheOtherSide(isAAbove, up)));

        // Left and right are meant as seen along the shadow.
        static LabelAt OnTheOtherSide(bool isAbove, double length) => isAbove == length > 0 ? LabelAt.Right : LabelAt.Left;
    }

    /// <summary>The length of each shadow, and their sum: up to three sentences.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        if (A == Vector2D.Zero)
        {
            return [lang.Pick("The arrow a has no length, so it casts no shadow.", "Der Pfeil a hat keine Länge, also wirft er keinen Schatten.")];
        }

        string[] parts =
        [
            .. new[]
            {
                A.X == 0 ? "" : Shadow(A.X, A.X > 0 ? lang.Pick("to the right", "nach rechts") : lang.Pick("to the left", "nach links"), ShadowToTheSide),
                A.Y == 0 ? "" : Shadow(A.Y, A.Y > 0 ? lang.Pick("up", "nach oben") : lang.Pick("down", "nach unten"), ShadowUp),
            }.Where(part => part != ""),
        ];
        return [.. parts, $"{lang.Pick("Together:", "Zusammen:")} {Write.Products(lang, (A.X, B.X), (A.Y, B.Y))}."];

        string Shadow(double steps, string way, double length) => lang.Pick(
            $"Shadow of {Write.Number(lang, Math.Abs(steps))} {way}: {Write.Number(lang, length)}.",
            $"Schatten von {Write.Number(lang, Math.Abs(steps))} {way}: {Write.Number(lang, length)}.");
    }
}
