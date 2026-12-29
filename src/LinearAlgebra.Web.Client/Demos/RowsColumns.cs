using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>One of the four numbers of a matrix. Both count from 0, from the top and from the left.</summary>
public readonly record struct Spot(int Row, int Column);

/// <summary>Two matrices to multiply: first A, then B.</summary>
public readonly record struct Exercise(Matrix2D Then, Matrix2D First)
{
    public Matrix2D Product => Then * First;
}

/// <summary>
/// The rules of the experiment "Fill in the four numbers": the visitor writes down the product B · A, number by number. Each of them belongs
/// to one row of B and one column of A.
/// </summary>
/// <param name="Task">The number of the chosen task, from 0.</param>
/// <param name="Numbers">What the visitor has written, in the order of <see cref="Fields"/>. Null is an empty field.</param>
/// <param name="Field">The field that the visitor has been in last. Its row and its column are marked.</param>
/// <param name="IsShown">Whether the calculation for this field is shown.</param>
/// <param name="Solved">The tasks that have been solved so far, each of them once.</param>
public sealed record RowsColumns(int Task, IReadOnlyList<double?> Numbers, Spot Field, bool IsShown, IReadOnlyList<int> Solved)
{
    /// <summary>The first one is a slant, and then the turn that enlarges. The third one ends at rest, whichever of the two comes first.</summary>
    public static readonly IReadOnlyList<Exercise> Tasks =
    [
        new(Matrix2D.FromRows(1, -1, 1, 1), Matrix2D.FromRows(1, 1, 0, 1)),
        new(Matrix2D.FromRows(1, 2, -1, 1), Matrix2D.FromRows(2, 1, 0, 1)),
        new(Matrix2D.FromRows(1, -2, -1, 3), Matrix2D.FromRows(3, 2, 1, 1)),
    ];

    /// <summary>All fields column by column, as the numbers of every matrix in this course: first where a ends, and then where b ends.</summary>
    public static readonly IReadOnlyList<Spot> Fields = [new(0, 0), new(1, 0), new(0, 1), new(1, 1)];

    private static readonly double?[] s_empty = [null, null, null, null];

    public static readonly RowsColumns Beginning = new(0, s_empty, Fields[0], false, []);

    public Exercise Exercise => Tasks[Task];

    public double? NumberIn(Spot field) => Numbers[IndexOf(field)];

    /// <summary>Null as long as the field is empty.</summary>
    public bool? IsRight(Spot field) => NumberIn(field) is { } number ? number == Wanted(Exercise.Product, field) : null;

    public bool IsSolved => IsAll(Exercise.Product);

    /// <summary>The visitor has let the moves happen in the wrong order, and has made no other mistake.</summary>
    public bool IsExchanged => !IsSolved && IsAll(Exercise.First * Exercise.Then);

    /// <summary>The visitor goes into a field.</summary>
    public RowsColumns Enter(Spot field) => field == Field ? this : this with { Field = field, IsShown = false };

    /// <summary>The visitor writes a number, or empties the field.</summary>
    public RowsColumns Fill(Spot field, double? number)
    {
        int index = IndexOf(field);
        RowsColumns next = Enter(field) with { Numbers = [.. Numbers.Select((old, i) => i == index ? number : old)] };
        return next.IsSolved && !Solved.Contains(Task) ? next with { Solved = [.. Solved, Task] } : next;
    }

    /// <summary>Another task, with four empty fields.</summary>
    public RowsColumns Choose(int task) => Beginning with { Task = task, Solved = Solved };

    /// <summary>What belongs to the field, whether its number is right, and what all four together mean.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        (string row, string column) = (Field.Row == 0 ? lang.Pick("upper", "obere") : lang.Pick("lower", "untere"), Field.Column == 0 ? lang.Pick("first", "erste") : lang.Pick("second", "zweite"));
        string where = lang.Pick(
            $"{NameOf(lang, Field)}: the {row} row of B meets the {column} column of A.",
            $"{NameOf(lang, Field)}: Die {row} Zeile von B trifft auf die {column} Spalte von A.");
        return
        [
            where,
            .. IsShown ? new[] { $"{Calculation(lang)}." } : [],
            .. IsRight(Field) is { } isRight ? new[] { AboutTheNumber(lang, NumberIn(Field)!.Value, isRight) } : [],
            .. AboutAll(lang) is { } all ? new[] { all } : [],
        ];
    }

    /// <summary>"Upper left", also as the name of a field.</summary>
    public static string NameOf(Lang lang, Spot field) => field switch
    {
        (0, 0) => lang.Pick("Upper left", "Links oben"),
        (1, 0) => lang.Pick("Lower left", "Links unten"),
        (0, 1) => lang.Pick("Upper right", "Rechts oben"),
        _ => lang.Pick("Lower right", "Rechts unten"),
    };

    // The dot product of the row with the column.
    private string Calculation(Lang lang)
    {
        (Matrix2D then, Vector2D column) = (Exercise.Then, Field.Column == 0 ? Exercise.First.First : Exercise.First.Second);
        return Field.Row == 0
            ? Write.Products(lang, (then.First.X, column.X), (then.Second.X, column.Y))
            : Write.Products(lang, (then.First.Y, column.X), (then.Second.Y, column.Y));
    }

    private static string AboutTheNumber(Lang lang, double number, bool isRight)
    {
        string written = Write.Number(lang, number);
        return isRight ? lang.Pick($"Your {written} is right.", $"Deine {written} stimmt.") : lang.Pick($"Your {written} is not right.", $"Deine {written} stimmt nicht.");
    }

    private string? AboutAll(Lang lang) =>
        IsSolved && Exercise.Product == Matrix2D.Resting ? lang.Pick("All four are right: B brings everything back to rest.", "Alle vier stimmen: B bringt alles wieder in Ruhe.")
        : IsSolved ? lang.Pick("All four are right.", "Alle vier stimmen.")
        : IsExchanged ? lang.Pick("This is A · B: first B, then A.", "Das ist A · B: erst B, dann A.")
        : null;

    private bool IsAll(Matrix2D matrix) => Fields.All(field => NumberIn(field) == Wanted(matrix, field));

    private static double Wanted(Matrix2D matrix, Spot field)
    {
        Vector2D column = field.Column == 0 ? matrix.First : matrix.Second;
        return field.Row == 0 ? column.X : column.Y;
    }

    private static int IndexOf(Spot field) => 2 * field.Column + field.Row;
}
