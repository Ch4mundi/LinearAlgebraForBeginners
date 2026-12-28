using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>The rules of the experiment "Two knobs": some of one arrow, then some of another, and three goals one after the other.</summary>
/// <param name="OfA">How much of <see cref="A"/>, in steps of <see cref="Step"/>.</param>
/// <param name="OfB">How much of <see cref="B"/>.</param>
/// <param name="Reached">How many goals the visitor has reached so far.</param>
public sealed record Knobs(double OfA, double OfB, int Reached = 0)
{
    public const double Step = 0.5;
    public const double Largest = 2;

    public static readonly Vector2D A = new(2, 1);

    public static readonly Vector2D B = new(-1, 1);

    /// <summary>What can always be seen: all places that the two knobs can reach.</summary>
    public static readonly Area Area = new(-6, -4, 6, 4);

    /// <summary>For each of them there is exactly one position of the knobs.</summary>
    public static readonly IReadOnlyList<Vector2D> Goals = [new(4, -1), new(-3, 0), new(0.5, 2.5)];

    public static readonly Knobs Beginning = new(1.5, 1);

    /// <summary>Where the way along a ends and the way along b begins.</summary>
    public Vector2D Corner => OfA * A;

    public Vector2D End => OfA * A + OfB * B;

    /// <summary>The goals that can be seen: those that have been reached, and the next one.</summary>
    public IEnumerable<(Vector2D Place, bool IsReached)> VisibleGoals => Goals.Take(Reached + 1).Select((goal, i) => (goal, i < Reached));

    /// <summary>The names of both parts stand outside of the bend.</summary>
    public LabelAt NameAt => OfA * OfB < 0 ? LabelAt.Left : LabelAt.Right;

    /// <summary>
    /// The name of the whole arrow a stands beyond its point, as long as the part of a does not go on there. Then it stands on the other
    /// side than the names of the parts: on a phone, there is no room for two names on one side.
    /// </summary>
    public LabelAt NameOfAAt => OfA < 1 ? LabelAt.Beyond : NameAt == LabelAt.Left ? LabelAt.Right : LabelAt.Beside;

    /// <summary>The same for the whole arrow b. The part of b only lies on it if nothing of a is taken.</summary>
    public LabelAt NameOfBAt => OfA == 0 && OfB >= 1 ? LabelAt.Beside : LabelAt.Beyond;

    /// <summary>Turns the knobs. Only the goal that is next can be reached: nobody has seen the later ones yet.</summary>
    public Knobs Turn(double ofA, double ofB)
    {
        Knobs turned = this with { OfA = ofA, OfB = ofB };
        return Reached < Goals.Count && turned.End == Goals[Reached] ? turned with { Reached = Reached + 1 } : turned; // all numbers are halves, so this is exact
    }

    /// <summary>Both calculations, and where they lead: three sentences.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        string right = Write.Steps(lang, new Vector2D(End.X, 0)), up = Write.Steps(lang, new Vector2D(0, End.Y));
        return
        [
            Calculation(A.X, B.X, right != "" ? right : lang.Pick("neither to the right nor to the left", "weder nach rechts noch nach links")),
            Calculation(A.Y, B.Y, up != "" ? up : lang.Pick("neither up nor down", "weder nach oben noch nach unten")),
            Result(lang),
        ];

        string Calculation(double ofOneA, double ofOneB, string way) =>
            $"{Write.Products(lang, (OfA, ofOneA), (OfB, ofOneB))}, {lang.Pick("so", "also")} {way}.";
    }

    private string Result(Lang lang)
    {
        int goal = Enumerable.Range(1, Goals.Count).FirstOrDefault(number => number <= Reached && End == Goals[number - 1]);
        return goal == 0 ? lang.Pick($"You arrive at {Write.PlaceOrZero(lang, End)}.", $"Du kommst bei {Write.PlaceOrZero(lang, End)} an.")
            : goal < Reached ? lang.Pick($"This is goal {goal}.", $"Das ist Ziel {goal}.")
            : goal < Goals.Count ? lang.Pick($"You have reached goal {goal}. Now you can see goal {goal + 1}.", $"Du bist bei Ziel {goal}. Jetzt siehst du Ziel {goal + 1}.")
            : lang.Pick("You have reached all three goals.", "Du hast alle drei Ziele erreicht.");
    }
}
