using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>A move of the whole plane that has a name: what it does, what it is called, and how it is drawn.</summary>
/// <param name="Matrix">Where it takes the two unit arrows.</param>
/// <param name="NameEn">What the visitor does, for a list and for a sentence such as "First turn, then slant."</param>
/// <param name="NameDe">The same in German: "Erst drehen, dann schräg ziehen."</param>
/// <param name="IsTurn">Whether both arrows swing round on the way. Otherwise all four numbers go their way evenly.</param>
public sealed record Move(Matrix2D Matrix, string NameEn, string NameDe, bool IsTurn = false)
{
    public string Name(Lang lang) => lang.Pick(NameEn, NameDe);

    /// <summary>The plane on its way. From 1 to 0, it goes back.</summary>
    /// <param name="share">0 is the plane at rest, 1 is exactly the matrix.</param>
    public Matrix2D Way(double share) => IsTurn ? Matrix.TurningWay(share) : Matrix.StraightWay(share);
}

/// <summary>The moves to choose from, and two of them one after the other.</summary>
public static class Moves
{
    /// <summary>How long two moves in a row take, together with the short stop between them.</summary>
    public const double SecondsForTwo = 2.9;

    /// <summary>How long a single one takes.</summary>
    public const double SecondsForOne = 1.2;

    /// <summary>A quarter turn to the left.</summary>
    public static readonly Move Turn = new(Matrix2D.Turn(90), "turn", "drehen", IsTurn: true);

    public static readonly Move Slant = new(Matrix2D.Slant(1), "slant", "schräg ziehen");

    /// <summary>Left and right change places. On its way, the plane is flat for a moment: nobody can mirror it without that.</summary>
    public static readonly Move Mirror = new(Matrix2D.Mirror(90), "mirror", "spiegeln");

    /// <summary>Everything becomes twice as wide, and stays as high as it was.</summary>
    public static readonly Move Widen = new(Matrix2D.Stretch(2, 1), "widen", "breiter machen");

    /// <summary>An eighth turn to the left, and everything becomes larger. Its four numbers are whole, which no eighth turn alone has.</summary>
    public static readonly Move TurnAndEnlarge = new(new Matrix2D(new Vector2D(1, 1), new Vector2D(-1, 1)), "turn and enlarge", "drehen und vergrößern", IsTurn: true);

    /// <summary>The four simple ones. Only for two of them, mirror and widen, the order does not matter.</summary>
    public static IReadOnlyList<Move> Simple { get; } = [Turn, Slant, Mirror, Widen];

    public static IReadOnlyList<Move> All { get; } = [.. Simple, TurnAndEnlarge];

    /// <summary>No move at all: the plane stays where it is.</summary>
    public static readonly Move Nothing = new(Matrix2D.Resting, "nothing", "nichts");

    /// <summary>Undoes <see cref="Turn"/>: a quarter turn to the right.</summary>
    public static readonly Move TurnBack = new(Matrix2D.Turn(-90), "turn back", "zurückdrehen", IsTurn: true);

    /// <summary>Undoes <see cref="Slant"/>: the same slant to the other side.</summary>
    public static readonly Move SlantBack = new(Matrix2D.Slant(-1), "slant back", "gerade ziehen");

    /// <summary>Undoes <see cref="Widen"/>: everything becomes half as wide.</summary>
    public static readonly Move Narrow = new(Matrix2D.Stretch(0.5, 1), "narrow", "schmaler machen");

    /// <summary>
    /// A move that is only known by its matrix. As long as one of the two arrows keeps its direction, nothing has to swing round: then it
    /// is a stretch, a slant or a mirror.
    /// </summary>
    public static Move Of(Matrix2D matrix)
    {
        bool isStraight = matrix.First is { X: > 0, Y: 0 } || matrix.Second is { X: 0, Y: > 0 };
        return new Move(matrix, "", "", IsTurn: !isStraight);
    }

    /// <summary>The plane on its way through two moves. Each begins and ends gently.</summary>
    /// <param name="first">What happens first.</param>
    /// <param name="then">What happens to everything that has come out of it.</param>
    /// <param name="time">The share of the time that has passed, evenly from 0 to 1. At 1, the plane is exactly where the product of both takes it.</param>
    public static Matrix2D Way(Move first, Move then, double time)
    {
        const double One = SecondsForOne / SecondsForTwo;
        return then.Way(Motion.Course((time - 1) / One + 1)) * first.Way(Motion.Course(time / One));
    }
}
