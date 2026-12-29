using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Say it before it moves": the visitor works out the determinant of a matrix while the plane is still at rest. Then the
/// plane moves and shows whether it is right.
/// </summary>
/// <param name="Round">The number of the chosen round, from 0.</param>
/// <param name="Answer">What the visitor says. Null as long as there is no number in the field.</param>
/// <param name="IsMoved">Whether the plane has made its move. Only then does the visitor learn whether the number is right.</param>
/// <param name="Solved">The rounds that have been solved so far, each of them once.</param>
public sealed record Predict(int Round, double? Answer, bool IsMoved, IReadOnlyList<int> Solved)
{
    /// <summary>
    /// Larger; slanted, with a minus sign in the box; turned over; flat. In the first one, two numbers are 0, so that it also comes out right for somebody
    /// who adds the two products. In the others it does not.
    /// </summary>
    public static readonly IReadOnlyList<Matrix2D> Rounds =
    [
        new(new Vector2D(3, 0), new Vector2D(0, 2)),
        new(new Vector2D(2, 1), new Vector2D(-1, 1)),
        new(new Vector2D(1, 2), new Vector2D(2, 1)),
        new(new Vector2D(2, 1), new Vector2D(-2, -1)),
    ];

    /// <summary>All of them end between −2 and 3, and between −1 and 3, and so does the way there. Around them is room for the names.</summary>
    public static readonly Area Area = new(-3, -1.6, 4, 3.5);

    public static readonly Predict Beginning = new(0, null, false, []);

    public Matrix2D Matrix => Rounds[Round];

    /// <summary>Null before the plane has moved: until then, nobody is told.</summary>
    public bool? IsRight => IsMoved ? Answer == Matrix.Determinant : null; // whole numbers, so this is exact

    /// <summary>Another round, with an empty field and the plane at rest.</summary>
    public Predict Choose(int round) => Beginning with { Round = round, Solved = Solved };

    /// <summary>Another number, or none. The plane goes back to rest: the number has to be there before it moves.</summary>
    public Predict Say(double? answer) => this with { Answer = answer, IsMoved = false };

    /// <summary>Lets the plane move, as often as the visitor likes. Without a number it stays at rest.</summary>
    public Predict Move()
    {
        if (Answer is null)
        {
            return this;
        }

        Predict moved = this with { IsMoved = true };
        return moved.IsRight == true && !Solved.Contains(Round) ? moved with { Solved = [.. Solved, Round] } : moved;
    }

    /// <summary>What to do, or what has happened to every area and what that means for the number.</summary>
    public IReadOnlyList<string> Sentences(Lang lang) => (Answer, IsMoved) switch
    {
        (null, _) => [lang.Pick("Work out the determinant, and write it into the field.", "Rechne die Determinante aus und schreib sie in das Feld.")],
        ({ } answer, false) => [lang.Pick($"You say {Write.Number(lang, answer)}. Press “Move”, and watch the F.", $"Du sagst {Write.Number(lang, answer)}. Drück auf „Bewegen“ und achte auf das F.")],
        ({ } answer, true) => [Growth.Describe(lang, Matrix), Compare(lang, answer)],
    };

    /// <summary>What is missing if somebody wants to move the plane without a number.</summary>
    public static string Missing(Lang lang) => lang.Pick("Write a number into the field first.", "Schreib zuerst eine Zahl in das Feld.");

    // Whoever is right is told no more than that. In the first round, this can also happen with the wrong rule.
    private string Compare(Lang lang, double answer)
    {
        (string written, double right) = (Write.Number(lang, answer), Matrix.Determinant);
        if (answer == right)
        {
            return lang.Pick($"Your {written} is right.", $"Deine {written} stimmt.");
        }

        if (answer == -right)
        {
            return right < 0
                ? lang.Pick($"The size of your {written} is right, but look at the F: it has been turned over, so the minus sign is missing.", $"Bei deiner {written} stimmt die Größe, aber sieh dir das F an: Es ist umgeklappt, also fehlt das Minuszeichen.")
                : lang.Pick($"The size of your {written} is right, but look at the F: it has not been turned over, so there is no minus sign.", $"Bei deiner {written} stimmt die Größe, aber sieh dir das F an: Es ist nicht umgeklappt, also gehört kein Minuszeichen davor.");
        }

        string calculation = Write.Determinant(lang, Matrix);
        return answer == Matrix.First.X * Matrix.Second.Y + Matrix.First.Y * Matrix.Second.X
            ? lang.Pick($"Your {written} is the sum of the two products. But the second one is subtracted: {calculation}.", $"Deine {written} ist die Summe der beiden Produkte. Das zweite wird aber abgezogen: {calculation}.")
            : lang.Pick($"Your {written} is not right: {calculation}.", $"Deine {written} stimmt nicht: {calculation}.");
    }
}
