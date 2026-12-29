using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Bring the F home": one or two moves have taken the F away, and the visitor chooses at most two that bring it back.
/// </summary>
/// <param name="Task">The number of the chosen task, from 0.</param>
/// <param name="First">What the visitor does first.</param>
/// <param name="Then">What the visitor does second.</param>
/// <param name="IsDone">Whether the plane has made the moves of the visitor. Otherwise it lies where the task has left it.</param>
/// <param name="Solved">The tasks that have been solved so far, each of them once.</param>
public sealed record Undo(int Task, Move First, Move Then, bool IsDone, IReadOnlyList<int> Solved)
{
    /// <summary>
    /// What has happened, in this order. Every task is solved by exactly one way of at most two moves; for the first one, "nothing" may come before or
    /// after it.
    /// </summary>
    public static readonly IReadOnlyList<IReadOnlyList<Move>> Tasks =
    [
        [Moves.Turn],
        [Moves.Slant, Moves.Widen],
        [Moves.Turn, Moves.Slant],
        [Moves.Mirror, Moves.Turn],
    ];

    /// <summary>What the visitor can choose. A third move would take the F out of the picture, up to 9 to the side.</summary>
    public static readonly IReadOnlyList<Move> Choices = [Moves.TurnBack, Moves.SlantBack, Moves.Narrow, Moves.Mirror, Moves.Nothing];

    /// <summary>
    /// Whatever the visitor chooses, the square stays between −5 and 5, and between −4.13 and 4.13 on its way. Only the arrows have names, and they are much
    /// shorter.
    /// </summary>
    public static readonly Area Area = new(-5.2, -4.25, 5.2, 4.25);

    public static readonly Undo Beginning = new(0, Moves.Nothing, Moves.Nothing, false, []);

    /// <summary>Where the task has taken the plane.</summary>
    public Matrix2D Happened => Tasks[Task].Aggregate(Matrix2D.Resting, (before, move) => move.Matrix * before);

    /// <summary>Where it is after the moves of the visitor.</summary>
    public Matrix2D End => Then.Matrix * First.Matrix * Happened;

    public bool IsHome => End == Matrix2D.Resting; // all numbers are halves, so this is exact

    /// <summary>"Nothing" twice. Then there is nothing to do.</summary>
    public bool IsEmpty => First == Moves.Nothing && Then == Moves.Nothing;

    /// <summary>The same two moves would bring the F home in the other order.</summary>
    public bool IsOnlyTheOrderWrong => !IsHome && (this with { First = Then, Then = First }).IsHome;

    /// <summary>How long the moves of the visitor take. Nobody waits for "nothing".</summary>
    public double Seconds => First == Moves.Nothing || Then == Moves.Nothing ? Moves.SecondsForOne : Moves.SecondsForTwo;

    /// <summary>The plane on its way.</summary>
    /// <param name="time">The share of the time that has passed, evenly from 0 to 1. At 1, the plane is exactly at <see cref="End"/>.</param>
    public Matrix2D Way(double time)
    {
        Matrix2D way = First == Moves.Nothing ? Then.Way(Motion.Course(time))
            : Then == Moves.Nothing ? First.Way(Motion.Course(time))
            : Moves.Way(First, Then, time);
        return way * Happened;
    }

    /// <summary>Another task, with nothing chosen yet.</summary>
    public Undo Choose(int task) => Beginning with { Task = task, Solved = Solved };

    /// <summary>Other moves. The F goes back to where the task has left it.</summary>
    public Undo Choose(Move first, Move then) => this with { First = first, Then = then, IsDone = false };

    /// <summary>Lets the plane make the moves, as often as the visitor likes. Without any, it stays where it is.</summary>
    public Undo Go()
    {
        if (IsEmpty)
        {
            return this;
        }

        Undo done = this with { IsDone = true };
        return done.IsHome && !Solved.Contains(Task) ? done with { Solved = [.. Solved, Task] } : done;
    }

    /// <summary>What has taken the F away.</summary>
    public string Story(Lang lang) => $"{lang.Pick("This is what happened:", "Das ist passiert:")} {InARow(lang, [.. Tasks[Task]])}.";

    /// <summary>What to do, or what has come out of it.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        if (IsEmpty)
        {
            return [lang.Pick("The dashed F is at home. Which moves bring the other one there?", "Das gestrichelte F ist zu Hause. Welche Bewegungen bringen das andere dorthin?")];
        }

        string moves = InARow(lang, [.. new[] { First, Then }.Where(move => move != Moves.Nothing)]);
        moves = char.ToUpper(moves[0], lang.Culture()) + moves[1..];
        if (!IsDone)
        {
            return [$"{moves}.", lang.Pick("Press “Go”, and watch the F.", "Drück auf „Los“ und achte auf das F.")];
        }

        return
        [
            $"{moves}:",
            IsHome ? lang.Pick("the F is home.", "Das F ist zu Hause.")
                : IsOnlyTheOrderWrong ? lang.Pick("both moves are right, but their order is not.", "Beide Bewegungen stimmen, aber ihre Reihenfolge nicht.")
                : End.First == Matrix2D.Resting.Second && End.Second == Matrix2D.Resting.First ? lang.Pick("the square lies right, but the F does not.", "Das Quadrat liegt richtig, das F aber nicht.")
                : lang.Pick("the F is not home yet.", "Das F ist noch nicht zu Hause."),
            .. IsHome && Solved.Count == Tasks.Count ? new[] { lang.Pick("All four tasks are solved.", "Alle vier Aufgaben sind gelöst.") } : [],
        ];
    }

    /// <summary>What is missing if somebody presses "Go" without a move.</summary>
    public static string Missing(Lang lang) => lang.Pick("Choose a move first.", "Wähl zuerst eine Bewegung.");

    // One move, or two of them. Twice the same is "first turn back, then turn back again".
    private static string InARow(Lang lang, IReadOnlyList<Move> moves)
    {
        string first = moves[0].Name(lang);
        if (moves.Count == 1)
        {
            return first;
        }

        string then = moves[0] == moves[1] ? lang.Pick($"{first} again", "noch einmal") : moves[1].Name(lang);
        return lang.Pick($"first {first}, then {then}", $"erst {first}, dann {then}");
    }
}
