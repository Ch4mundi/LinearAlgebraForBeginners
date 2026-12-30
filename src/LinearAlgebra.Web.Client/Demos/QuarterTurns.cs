using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>Two different turns, to be done in both orders.</summary>
public readonly record struct TwoTurns(Turning First, Turning Second)
{
    public Matrix3D OneWay => Matrix3D.Turn(Second, 90) * Matrix3D.Turn(First, 90);

    public Matrix3D OtherWay => Matrix3D.Turn(First, 90) * Matrix3D.Turn(Second, 90);
}

/// <summary>
/// The rules of the experiment "Tip the cube over": three buttons turn a cube with a letter F by a quarter turn each, until it stands like the goal.
/// The turns are always around the directions of the room, however the cube stands: each of them is a matrix that comes after all the others.
/// </summary>
/// <param name="Done">The turns so far, the latest last.</param>
/// <param name="Goal">The number of the chosen goal, from 0.</param>
/// <param name="Reached">The goals that the visitor has reached so far, each of them once.</param>
/// <param name="Compared">If two turns are shown in both orders at the moment: which ones. The visitor's own cube waits meanwhile.</param>
public sealed record QuarterTurns(IReadOnlyList<Turning> Done, int Goal, IReadOnlyList<int> Reached, TwoTurns? Compared = null)
{
    /// <summary>So many turns are listed at most, the latest ones.</summary>
    public const int Listed = 6;

    /// <summary>
    /// One way to each goal, as short as possible. In each of them, the F can be seen from the upper left in front, where the picture is seen from at first.
    /// The second one can only be reached in this order. With the other one, the F ends up on the left side.
    /// </summary>
    public static readonly IReadOnlyList<IReadOnlyList<Turning>> Ways =
    [
        [Turning.Roll, Turning.Roll],
        [Turning.TipBackwards, Turning.Spin],
        [Turning.TipBackwards, Turning.Roll, Turning.TipBackwards],
    ];

    public static readonly IReadOnlyList<TwoTurns> Pairs =
    [
        new(Turning.TipBackwards, Turning.Spin),
        new(Turning.Spin, Turning.Roll),
        new(Turning.TipBackwards, Turning.Roll),
    ];

    public static readonly QuarterTurns Beginning = new([], 0, []);

    /// <summary>Where the three arrows of the cube lead now.</summary>
    public Matrix3D Matrix => After(Done);

    public Matrix3D Wanted => After(Ways[Goal]);

    /// <summary>All entries are 0, 1 or −1, so this is exact. It is about the F: the cube alone looks the same in all 24 positions.</summary>
    public bool IsThere => Matrix == Wanted;

    /// <summary>What comes out of these turns, one after the other.</summary>
    public static Matrix3D After(IEnumerable<Turning> turns) => turns.Aggregate(Matrix3D.Resting, (before, turn) => Matrix3D.Turn(turn, 90) * before);

    /// <summary>One more quarter turn. Two quick presses are two turns: a button always does the same, and with "Back" one of them is gone again.</summary>
    public QuarterTurns Turn(Turning turn)
    {
        QuarterTurns next = this with { Done = [.. Done, turn] };
        return next.IsThere && !Reached.Contains(Goal) ? next with { Reached = [.. Reached, Goal] } : next;
    }

    /// <summary>Without the last turn.</summary>
    public QuarterTurns Back() => this with { Done = [.. Done.SkipLast(1)] };

    public QuarterTurns BeginAgain() => this with { Done = [] };

    /// <summary>Another goal. The cube always begins at rest.</summary>
    public QuarterTurns Choose(int goal) => this with { Goal = goal, Done = [], Compared = null };

    /// <summary>Shows two turns in both orders.</summary>
    public QuarterTurns Compare(TwoTurns pair) => this with { Compared = pair };

    /// <summary>Goes on with the visitor's own cube, which has waited.</summary>
    public QuarterTurns StopComparing() => this with { Compared = null };

    /// <summary>What has been done, how the cube stands now, and whether that is the goal.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="isMoving">Whether the two orders are still being shown. What comes out is only said when it can be seen.</param>
    public IReadOnlyList<string> Sentences(Lang lang, bool isMoving = false)
    {
        if (Compared is { } pair)
        {
            return isMoving
                ?
                [
                    lang.Pick("First the left cube turns, then the right one.", "Erst dreht sich der linke Würfel, dann der rechte."),
                    lang.Pick("Watch where the F goes.", "Achte darauf, wohin das F wandert."),
                ]
                :
                [
                    lang.Pick($"Left, first {Participle(lang, pair.First)}, then {Participle(lang, pair.Second)}: {ShortStand(lang, pair.OneWay)}.",
                        $"Links, erst {Participle(lang, pair.First)}, dann {Participle(lang, pair.Second)}: {ShortStand(lang, pair.OneWay)}."),
                    lang.Pick($"Right, first {Participle(lang, pair.Second)}, then {Participle(lang, pair.First)}: {ShortStand(lang, pair.OtherWay)}.",
                        $"Rechts, erst {Participle(lang, pair.Second)}, dann {Participle(lang, pair.First)}: {ShortStand(lang, pair.OtherWay)}."),
                    lang.Pick("So in space, the order matters.", "Die Reihenfolge zählt."),
                ];
        }

        if (Done.Count == 0)
        {
            return
            [
                lang.Pick("Turn your cube until it stands like the goal.", "Dreh deinen Würfel, bis er so steht wie das Ziel."),
                lang.Pick($"There, {Stand(lang, Wanted)}.", $"Dort {StandAfterVerb(lang, Wanted)}."),
            ];
        }

        string soFar = Done.Count <= Listed
            ? lang.Pick($"So far: {List(lang)}.", $"Bisher: {List(lang)}.")
            : lang.Pick($"{Done.Count} turns so far, the last ones: {List(lang)}.", $"Bisher {Done.Count} Drehungen, zuletzt: {List(lang)}.");
        if (!IsThere)
        {
            string stand = Capital($"{Stand(lang, Matrix)}.");
            return SideOf(Matrix) != SideOf(Wanted) ? [soFar, stand]
                : [soFar, stand, lang.Pick("The side is right, but in the goal the F is turned differently.", "Die Seite stimmt, aber im Ziel ist das F anders gedreht.")];
        }

        int least = Ways[Goal].Count;
        string there = Done.Count == least
            ? lang.Pick($"This is the goal, after {Done.Count} turns.", $"Das ist das Ziel, nach {Done.Count} Drehungen.")
            : lang.Pick($"This is the goal. It took you {Done.Count} turns, and {least} are enough.", $"Das ist das Ziel. Du hast {Done.Count} Drehungen gebraucht, {least} genügen.");
        return Reached.Count < Ways.Count ? [soFar, there]
            : [soFar, there, lang.Pick("You have reached all three goals.", "Damit hast du alle drei Ziele erreicht.")];
    }

    /// <summary>What there is to see when nothing moves any more, for people who cannot see it.</summary>
    public string Description(Lang lang) => Compared is { } pair
        ? lang.Pick($"Two cubes. On the left, {Stand(lang, pair.OneWay)}. On the right, {Stand(lang, pair.OtherWay)}.", $"Zwei Würfel. Beim linken {StandAfterVerb(lang, pair.OneWay)}. Beim rechten {StandAfterVerb(lang, pair.OtherWay)}.")
        : lang.Pick($"A cube with a letter F on one side and three arrows a, b and c: {Stand(lang, Matrix)}. Beside it the goal: {Stand(lang, Wanted)}.", $"Ein Würfel mit einem Buchstaben F auf einer Seite und drei Pfeilen a, b und c: {Capital(Stand(lang, Matrix))}. Daneben das Ziel: {Capital(Stand(lang, Wanted))}.");

    /// <summary>What a turn is called in the name of a button that does two of them.</summary>
    public static string Name(Lang lang, TwoTurns pair)
    {
        return Capital($"{Verb(pair.First)}, {Verb(pair.Second)}");

        string Verb(Turning turn) => turn switch
        {
            Turning.TipBackwards => lang.Pick("tip", "kippen"),
            Turning.Spin => lang.Pick("spin", "drehen"),
            _ => lang.Pick("roll", "rollen"),
        };
    }

    /// <summary>What has been done with the cube: "tipped".</summary>
    public static string Participle(Lang lang, Turning turn) => turn switch
    {
        Turning.TipBackwards => lang.Pick("tipped", "gekippt"),
        Turning.Spin => lang.Pick("spun", "gedreht"),
        _ => lang.Pick("rolled", "gerollt"),
    };

    /// <summary>On which side of the cube the F is, and where its upper end points: "the F is on top, and its upper end points to the right".</summary>
    public static string Stand(Lang lang, Matrix3D matrix) => lang.Pick($"the F is {Side(lang, matrix)}, and {End(lang, matrix)}", $"das F ist {Side(lang, matrix)}, und {End(lang, matrix)}");

    // For two cubes at once: "F on top, upper end to the right". On a phone, whole sentences would need too much room.
    private static string ShortStand(Lang lang, Matrix3D matrix) => lang.Pick($"F {Side(lang, matrix)}, upper end {WayOfEnd(lang, matrix)}", $"F {Side(lang, matrix)}, oberes Ende {WayOfEnd(lang, matrix)}");

    private static string StandAfterVerb(Lang lang, Matrix3D matrix) => lang.Pick(Stand(lang, matrix), $"ist das F {Side(lang, matrix)}, und {End(lang, matrix)}");

    // The F is on the front of the cube at rest. The third arrow leads away from there, through the middle of the cube.
    private static Vector3D SideOf(Matrix3D matrix) => -matrix.Third;

    private static string Side(Lang lang, Matrix3D matrix) => SideOf(matrix) switch
    {
        (1, _, _) => lang.Pick("on the right", "rechts"),
        (-1, _, _) => lang.Pick("on the left", "links"),
        (_, 1, _) => lang.Pick("on top", "oben"),
        (_, -1, _) => lang.Pick("at the bottom", "unten"),
        (_, _, 1) => lang.Pick("at the back", "hinten"),
        _ => lang.Pick("in front", "vorn"),
    };

    private static string End(Lang lang, Matrix3D matrix) => lang.Pick("its upper end points ", "sein oberes Ende zeigt ") + WayOfEnd(lang, matrix);

    private static string WayOfEnd(Lang lang, Matrix3D matrix) => matrix.Second switch
    {
        (1, _, _) => lang.Pick("to the right", "nach rechts"),
        (-1, _, _) => lang.Pick("to the left", "nach links"),
        (_, 1, _) => lang.Pick("up", "nach oben"),
        (_, -1, _) => lang.Pick("down", "nach unten"),
        (_, _, 1) => lang.Pick("away from you", "von dir weg"),
        _ => lang.Pick("towards you", "zu dir hin"),
    };

    private static string Capital(string text) => $"{char.ToUpperInvariant(text[0])}{text[1..]}";

    private string List(Lang lang) => string.Join(", ", Done.TakeLast(Listed).Select(turn => Participle(lang, turn)));
}
