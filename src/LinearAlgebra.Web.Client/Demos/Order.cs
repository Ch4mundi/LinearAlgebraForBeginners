using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Which one first?": the visitor chooses two moves, lets the plane do them one after the other, and compares
/// the end with that of the other order.
/// </summary>
/// <param name="First">What happens first.</param>
/// <param name="Then">What happens second.</param>
/// <param name="IsDone">Whether the plane has made both moves. Otherwise it is at rest.</param>
/// <param name="IsOtherShown">Whether a dashed outline shows where the other order ends.</param>
public sealed record Order(Move First, Move Then, bool IsDone = false, bool IsOtherShown = false)
{
    /// <summary>All ends lie between −2 and 4, and between −1 and 2. Nothing around them is shown, so that the F stays large on a phone.</summary>
    public static readonly Area Area = new(-3, -2.5, 5, 3.5);

    /// <summary>What the visitor has just done with a sheet of paper.</summary>
    public static readonly Order Beginning = new(Moves.Turn, Moves.Mirror);

    /// <summary>Both moves as one.</summary>
    public Matrix2D End => Then.Matrix * First.Matrix;

    /// <summary>Both moves as one, in the other order.</summary>
    public Matrix2D OtherEnd => First.Matrix * Then.Matrix;

    /// <summary>Two different moves that lead to the same end in both orders. Twice the same move is no answer: there is only one order then.</summary>
    public bool IsFound => First != Then && End == OtherEnd;

    /// <summary>Other moves. They always begin at rest.</summary>
    public Order Choose(Move first, Move then) => this with { First = first, Then = then, IsDone = false };

    /// <summary>Which two moves, where they lead, and what the other order does.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        (string first, string then) = (First.Name(lang), First == Then ? lang.Pick($"{Then.Name(lang)} again", "noch einmal") : Then.Name(lang));
        string both = lang.Pick($"First {first}, then {then}", $"Erst {first}, dann {then}");
        (string a, string b) = (Write.PlaceOrZero(lang, End.First), Write.PlaceOrZero(lang, End.Second));
        return
        [
            .. IsDone
                ? new[] { lang.Pick($"{both}: the arrow a ends at {a}, and the arrow b at {b}.", $"{both}: Der Pfeil a endet bei {a}, der Pfeil b bei {b}.") }
                : [$"{both}.", lang.Pick("Press “Go”, and watch the F.", "Drück auf „Los“ und achte auf das F.")],
            .. IsOtherShown || (IsDone && First == Then) ? new[] { AboutTheOther(lang) } : [],
        ];
    }

    private string AboutTheOther(Lang lang) =>
        First == Then ? lang.Pick("Both moves are the same, so there is only one order.", "Beide Bewegungen sind gleich, also gibt es nur eine Reihenfolge.")
        : !IsDone ? lang.Pick("The dashed F shows where the other order ends.", "Das gestrichelte F zeigt, wo die andere Reihenfolge endet.")
        : IsFound ? lang.Pick("The other order ends there, too. For these two, the order does not matter.",
            "Andersherum enden sie genau dort. Bei diesen beiden ist die Reihenfolge egal.")
        : lang.Pick("The other order ends elsewhere, where the dashed F is.", "Die andere Reihenfolge endet woanders, beim gestrichelten F.");
}
