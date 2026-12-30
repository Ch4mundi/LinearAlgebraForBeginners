using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>What the visitor moves, and what they see of the mistakes.</summary>
public enum LineFitMode
{
    /// <summary>The line. Nothing is said about how good it is.</summary>
    LineByEye,

    /// <summary>The line, and every mistake has a square.</summary>
    LineWithSquares,

    /// <summary>The points. The line is always the best one.</summary>
    Points,
}

/// <summary>Five points and a line, as they are drawn, also in the middle of a movement.</summary>
/// <param name="Left">How high the line is at the first point.</param>
/// <param name="Right">How high it is at the last one.</param>
/// <param name="Heights">How high the points are, from left to right. They stand at 0, 1, 2, ...</param>
public sealed record LineFitPicture(double Left, double Right, IReadOnlyList<double> Heights)
{
    public double Slope => (Right - Left) / (Heights.Count - 1);

    public IReadOnlyList<Mistake> Mistakes => [.. Heights.Select((height, x) => new Mistake(x, height, Left + x * Slope))];

    /// <summary>The sum of the squares: how badly the line fits.</summary>
    public double Sum => Mistakes.Sum(mistake => mistake.Square);

    /// <summary>On the straight way from one picture to another.</summary>
    public static LineFitPicture Between(LineFitPicture from, LineFitPicture to, double share) => share == 1 ? to : new(
        from.Left + share * (to.Left - from.Left),
        from.Right + share * (to.Right - from.Right),
        [.. from.Heights.Zip(to.Heights, (before, after) => before + share * (after - before))]);
}

/// <summary>
/// The rules of the experiment "Lay the line as well as you can": the visitor lays a line through five points, first by eye and then with the squares of its
/// mistakes. After that they move the points, and the best line follows.
/// </summary>
/// <param name="Mode">What the visitor moves.</param>
/// <param name="Left">How high their line is at the first point.</param>
/// <param name="Right">How high it is at the last one.</param>
/// <param name="Heights">How high the points are. As long as the visitor moves the line, these are the <see cref="Measured"/> ones.</param>
/// <param name="Smallest">The smallest sum that they have seen so far, or null as long as they have seen none.</param>
public sealed record LineFit(LineFitMode Mode, double Left, double Right, IReadOnlyList<double> Heights, double? Smallest)
{
    public const double Snap = 0.5;

    /// <summary>The rings go from 0 to here.</summary>
    public const double Highest = 4;

    /// <summary>What can always be seen. No line of the visitor has a square that is cut off.</summary>
    public static readonly Area Area = new(-1.6, -0.7, 5.6, 4.7);

    /// <summary>The points as they are at first. The best line through them goes from 1 to 3, so the rings can reach it.</summary>
    public static readonly IReadOnlyList<double> Measured = [1.5, 0.5, 2, 3.5, 2.5];

    /// <summary>The line of the beginning falls, although the points rise: everybody sees that there is a better one.</summary>
    public static readonly LineFit Beginning = new(LineFitMode.LineByEye, 3, 1, Measured, null);

    /// <summary>Where the last point is, from left to right.</summary>
    public static double Last => Measured.Count - 1;

    /// <summary>What there is to see: the line of the visitor, or the best one if they move the points.</summary>
    public LineFitPicture Picture => Mode == LineFitMode.Points ? Best(Heights) : new(Left, Right, Heights);

    /// <summary>Whether no line at all has a smaller sum. There is only one such line.</summary>
    public bool IsBest => (Left, Right) == (Best(Heights).Left, Best(Heights).Right);

    /// <summary>The visitor moves the left end of the line.</summary>
    public LineFit DragLeft(double height) => (this with { Left = height }).Look();

    /// <summary>The visitor moves the right end.</summary>
    public LineFit DragRight(double height) => (this with { Right = height }).Look();

    /// <summary>The visitor moves one of the points, counted from 0.</summary>
    public LineFit DragPoint(int point, double height) => this with { Heights = [.. Heights.Select((old, i) => i == point ? height : old)] };

    /// <summary>
    /// Moves something else from now on. The points are again where they were measured: only there the visitor can compare a sum with the smallest one so far.
    /// </summary>
    public LineFit Choose(LineFitMode mode) => (this with { Mode = mode, Heights = Measured }).Look();

    /// <summary>Gives the visitor the best line. Only with the squares, because before that nobody has said what "best" means.</summary>
    public LineFit ShowBest() => Mode == LineFitMode.LineWithSquares ? (this with { Left = Best(Heights).Left, Right = Best(Heights).Right }).Look() : this;

    /// <summary>What the line does, and how well.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        LineFitPicture picture = Picture;
        string left = Write.Number(lang, picture.Left), right = Write.Number(lang, picture.Right), sum = Write.About(lang, picture.Sum);
        string added = lang.Pick($"The squares add up to {sum}.", $"Die Quadrate ergeben zusammen {sum}.");
        return Mode switch
        {
            LineFitMode.LineByEye =>
            [
                lang.Pick($"Your line is at height {left} on the left and at height {right} on the right.", $"Deine Gerade liegt links auf Höhe {left} und rechts auf Höhe {right}."),
                lang.Pick($"When you are happy with it, choose “{Name(lang, LineFitMode.LineWithSquares)}”.", $"Wenn du zufrieden bist, wähle „{Name(lang, LineFitMode.LineWithSquares)}“."),
            ],
            LineFitMode.LineWithSquares =>
            [
                added,
                IsBest ? lang.Pick("There is no smaller sum: this is the best line.", "Eine kleinere Summe gibt es nicht: Das ist die beste Gerade.")
                    : picture.Sum <= Smallest ? lang.Pick("That is your smallest sum so far.", "Das ist bisher deine kleinste Summe.")
                    : lang.Pick($"Your smallest sum so far is {Write.About(lang, Smallest ?? 0)}.", $"Deine kleinste Summe bisher ist {Write.About(lang, Smallest ?? 0)}."),
            ],
            _ =>
            [
                lang.Pick($"The best line is at height {left} on the left and at height {right} on the right.", $"Die beste Gerade liegt links auf Höhe {left} und rechts auf Höhe {right}."),
                picture.Sum < 1e-9 ? lang.Pick("It goes through all five points, so no square is left.", "Sie geht durch alle fünf Punkte, also bleibt kein Quadrat übrig.") : added,
            ],
        };
    }

    public static string Name(Lang lang, LineFitMode mode) => mode switch
    {
        LineFitMode.LineByEye => lang.Pick("the line, by eye", "die Gerade, nach Augenmaß"),
        LineFitMode.LineWithSquares => lang.Pick("the line, with squares", "die Gerade, mit Quadraten"),
        LineFitMode.Points => lang.Pick("the points", "die Punkte"),
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    private LineFit Look() => Mode == LineFitMode.LineWithSquares ? this with { Smallest = Math.Min(Smallest ?? double.PositiveInfinity, Picture.Sum) } : this;

    // The points are halves, so the best line is a tenth or a multiple of it on both sides. What rounding leaves beyond that is taken away.
    private static LineFitPicture Best(IReadOnlyList<double> heights)
    {
        BestLine line = BestLine.Through([.. heights.Select((height, x) => new Vector2D(x, height))]) ?? throw new InvalidOperationException("The points stand above each other.");
        return new(Math.Round(line.AtZero, 9), Math.Round(line.At(heights.Count - 1), 9), heights);
    }
}
