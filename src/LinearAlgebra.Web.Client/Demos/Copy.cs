using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>How well the visitor's own square and F lie on those of the goal.</summary>
public enum Fit
{
    None,

    /// <summary>Both arrows are exchanged: the square has the same four corners, but the F in it is mirrored.</summary>
    OnlyTheSquare,

    Everything,
}

/// <summary>
/// The rules of the experiment "Which move was that?": a dashed outline shows where a move takes the square and the F, and the visitor
/// drags both arrows until their own cover it. Then they learn what the move is called.
/// </summary>
/// <param name="Matrix">Where the two arrows of the visitor end.</param>
/// <param name="Goal">The number of the chosen goal, from 0.</param>
/// <param name="Reached">The goals that the visitor has reached so far, each of them once.</param>
public sealed record Copy(Matrix2D Matrix, int Goal, IReadOnlyList<int> Reached)
{
    /// <summary>
    /// Stretched, turned, mirrored, slanted, and the move of the start page, which has no name. The second and the third lie on the same
    /// square, and only the F tells them apart.
    /// </summary>
    public static readonly IReadOnlyList<Matrix2D> Goals =
    [
        Matrix2D.Stretch(2, 2),
        Matrix2D.Turn(90),
        Matrix2D.Mirror(90),
        Matrix2D.Slant(1),
        new(new Vector2D(1.5, 0.5), new Vector2D(-0.5, 1)),
    ];

    public static readonly Copy Beginning = new(Matrix2D.Resting, 0, []);

    /// <summary>Where the arrows would have to end.</summary>
    public Matrix2D Wanted => Goals[Goal];

    public Fit Fit => Matrix == Wanted ? Fit.Everything // all numbers are halves, so this is exact
        : new Matrix2D(Matrix.Second, Matrix.First) == Wanted ? Fit.OnlyTheSquare
        : Fit.None;

    /// <summary>Other places for the two arrows. If they are the right ones, the goal has been reached.</summary>
    public Copy Move(Matrix2D matrix)
    {
        Copy next = this with { Matrix = matrix };
        return next.Fit == Fit.Everything && !Reached.Contains(Goal) ? next with { Reached = [.. Reached, Goal] } : next;
    }

    /// <summary>Another goal. A move always begins at rest.</summary>
    public Copy Choose(int goal) => this with { Goal = goal, Matrix = Matrix2D.Resting };

    /// <summary>What is still wrong, or what the visitor has just done.</summary>
    public IReadOnlyList<string> Sentences(Lang lang) => Fit switch
    {
        Fit.Everything => [
            Reached.Count < Goals.Count ? lang.Pick("Everything fits.", "Alles passt.")
                : lang.Pick("Everything fits, and that makes all five.", "Alles passt, und alle fünf sind geschafft."),
            WhatWasDone(lang),
        ],
        Fit.OnlyTheSquare => [lang.Pick("The square lies right, but the F does not.", "Das Quadrat liegt richtig, das F aber nicht.")],
        _ when Matrix == Matrix2D.Resting => [lang.Pick(
            "Drag both arrows until your square and your F lie exactly on the dashed ones.",
            "Zieh an beiden Pfeilen, bis dein Quadrat und dein F genau auf den gestrichelten liegen.")],
        _ => [lang.Pick("The square does not lie right yet.", "Das Quadrat liegt noch nicht richtig.")],
    };

    private string WhatWasDone(Lang lang) => Goal switch
    {
        0 => lang.Pick(
            "You have stretched the plane: everything is twice as wide and twice as high.",
            "Du hast die Ebene gestreckt: Alles ist doppelt so breit und doppelt so hoch."),
        1 => lang.Pick(
            "You have turned the plane: it was a quarter turn to the left.",
            "Du hast die Ebene gedreht: Das war eine Vierteldrehung nach links."),
        2 => lang.Pick(
            "You have mirrored the plane: left and right have changed places.",
            "Du hast die Ebene gespiegelt: Links und rechts haben die Plätze getauscht."),
        3 => lang.Pick(
            "You have slanted the plane: the lower side of the square has stayed, the upper one has slid to the right.",
            "Du hast die Ebene schräg gezogen: Die untere Seite des Quadrats ist geblieben, die obere nach rechts gerutscht."),
        _ => lang.Pick(
            "This move has no name of its own, but its four numbers say all about it.",
            "Diese Bewegung hat keinen eigenen Namen, aber ihre vier Zahlen sagen alles über sie."),
    };
}
