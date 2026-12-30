using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "The same search in space": how tall a plant was after 0, 1 and 2 weeks are three equations for two unknowns. Read in columns, they
/// ask for a mix of two arrows in space, and the three numbers of the goal are the three heights. So the same two numbers are a line in the plane and a place on
/// a flat sheet in space, and the mistakes of the line are the way from there to the goal.
/// </summary>
/// <param name="M">How many centimetres the plant grows per week: how much of the arrow a.</param>
/// <param name="N">How tall it was at the beginning, in centimetres: how much of the arrow b.</param>
public sealed record Foot(double M, double N)
{
    public const double Step = 0.5;
    public const double LargestM = 3;
    public const double LargestN = 2;

    /// <summary>What can always be seen on the plane.</summary>
    public static readonly Area Area = new(-1.2, -0.7, 3.2, 8.4);

    /// <summary>How often m counts in the three equations: 0, 1 and 2 weeks have passed.</summary>
    public static readonly Vector3D A = new(0, 1, 2);

    /// <summary>How often n counts: once in each of them.</summary>
    public static readonly Vector3D B = new(1, 1, 1);

    /// <summary>The three heights that were measured.</summary>
    public static readonly Vector3D Goal = new(1.5, 2, 5.5);

    /// <summary>Each arrow once, so that both can be seen as they are.</summary>
    public static readonly Foot Beginning = new(1, 1);

    /// <summary>The farthest corner of the sheet, as it is drawn: all that the sliders can reach.</summary>
    public static readonly Vector3D Farthest = LargestM * A + LargestN * B;

    /// <summary>The axis of the last week. It ends a little beyond the goal, so that its name does not stand there.</summary>
    public const double LongestAxis = 6.5;

    /// <summary>
    /// At first one looks from the front, from a little above and a little from the right. From here the sheet is seen neither from its edge nor straight from
    /// above, and the goal below it is not hidden. <see cref="View.Slanted"/> of other pictures looks almost straight down on this sheet.
    /// </summary>
    public static readonly Vector3D Slanted = new(3, 4, -7);

    /// <summary>
    /// Along the sheet: a mix of its two arrows, once b and a taken away. From there the sheet is a line. It is at a right angle to b, so the angle between b and
    /// the way to the goal is seen as it is.
    /// </summary>
    public static readonly Vector3D AlongSheet = B - A;

    /// <summary>So much of a, from 0.</summary>
    public Vector3D OfA => M * A;

    /// <summary>Where the mix ends. Its three numbers are how high the line is after 0, 1 and 2 weeks.</summary>
    public Vector3D End => M * A + N * B;

    /// <summary>From the mix to the goal: its three numbers are the mistakes of the line.</summary>
    public Vector3D Way => Goal - End;

    /// <summary>The same as mistakes on the plane.</summary>
    public IReadOnlyList<Mistake> Mistakes => [new(0, Goal.X, End.X), new(1, Goal.Y, End.Y), new(2, Goal.Z, End.Z)];

    /// <summary>The sum of the squares of the mistakes.</summary>
    public double Sum => Mistakes.Sum(mistake => mistake.Square);

    /// <summary>How far the mix is from the goal, in space. Its square is the sum above.</summary>
    public double Distance => Way.Length;

    /// <summary>Whether the way stands at a right angle to the whole sheet. All numbers are halves, so this is never a question of rounding.</summary>
    public bool IsFoot => Way.Dot(A) == 0 && Way.Dot(B) == 0;

    /// <summary>What both pictures say, and whether there is something better.</summary>
    public IReadOnlyList<string> Sentences(Lang lang) =>
    [
        lang.Pick($"The squares add up to {Write.Number(lang, Sum)}.", $"Die Quadrate ergeben zusammen {Write.Number(lang, Sum)}."),
        lang.Pick(
            $"In space, the mix is {Write.About(lang, Distance)} away from the goal. The square of that is {Write.Number(lang, Sum)} too.",
            $"Im Raum ist die Mischung {Write.About(lang, Distance)} vom Ziel entfernt. Das Quadrat davon ist auch {Write.Number(lang, Sum)}."),
        IsFoot
            ? lang.Pick("There is no shorter way: this one is at a right angle to both arrows.", "Kürzer geht es nicht: Der Weg steht im rechten Winkel zu beiden Pfeilen.")
            : lang.Pick("There is a shorter way: this one is not at a right angle to both arrows.", "Es geht noch kürzer: Der Weg steht nicht im rechten Winkel zu beiden Pfeilen."),
    ];

    /// <summary>What there is to see in space, for people who cannot see it.</summary>
    public string Description(Lang lang)
    {
        (string end, string goal) = (Write.PlaceInSpace(lang, End), Write.PlaceInSpace(lang, Goal));
        return lang.Pick(
            $"Three directions: to the right how tall the plant was at the beginning, up after one week, forward after two weeks. The arrows a and b lead to the mix at {end}, on a flat sheet. The goal at {goal} lies beside the sheet, and a line leads there from the mix{(IsFoot ? ", at a right angle to the sheet" : "")}.",
            $"Drei Richtungen: nach rechts, wie groß die Pflanze am Anfang war, nach oben nach einer Woche, nach vorn nach zwei Wochen. Die Pfeile a und b führen zur Mischung bei {end}, auf einer Ebene. Das Ziel bei {goal} liegt neben der Ebene, und eine Linie führt von der Mischung dorthin{(IsFoot ? ", im rechten Winkel zur Ebene" : "")}.");
    }
}
