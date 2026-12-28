using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>The rules of the experiment "Longer, shorter, turned around": an arrow, and a number that stretches it.</summary>
/// <param name="A">The arrow. Its numbers are halves.</param>
/// <param name="Factor">The number, in steps of <see cref="Step"/>.</param>
public sealed record Stretch(Vector2D A, double Factor)
{
    public const double Snap = 0.5;
    public const double Step = 0.25;
    public const double Largest = 2;

    /// <summary>Halves times quarters are eighths, such as 0.125. With so many decimals, nothing has to be rounded.</summary>
    public const int Decimals = 3;

    /// <summary>What can always be seen. Twice the longest arrow fits into it.</summary>
    public static readonly Area Area = new(-4, -3, 4, 3);

    public static readonly Area Limits = new(-2, -1.5, 2, 1.5);

    public static readonly Stretch Beginning = new(new Vector2D(2, 1), 1.5);

    /// <summary>With the arrow of the beginning, one factor leads to the first goal, and none to the second.</summary>
    public static readonly IReadOnlyList<Vector2D> Goals = [new(-3, -1.5), new(1, 2)];

    /// <summary>What comes out.</summary>
    public Vector2D Result => Factor * A;

    /// <summary>Whether this goal is reached. All numbers are eighths, so the comparison is exact.</summary>
    public bool IsAt(Vector2D goal) => Result == goal;

    /// <summary>Both products, and what has become of the arrow.</summary>
    public string Sentence(Lang lang)
    {
        if (A == Vector2D.Zero)
        {
            return lang.Pick(
                "This arrow has no length. No number makes it longer, and you stay at 0.",
                "Dieser Pfeil hat keine Länge. Keine Zahl macht ihn länger, und du bleibst bei 0.");
        }

        string products = lang.Pick($"{Product("times", "is", A.X)}, and {Product("times", "is", A.Y)}.", $"{Product("mal", "ist", A.X)}, und {Product("mal", "ist", A.Y)}.");
        return $"{products} {Change(lang)}";

        string Product(string times, string equals, double number) =>
            $"{Write.Number(lang, Factor)}\u00A0{times}\u00A0{Write.Number(lang, number)} {equals} {Write.Number(lang, Factor * number, Decimals)}";
    }

    private string Change(Lang lang) => Factor switch
    {
        0 => lang.Pick("Nothing is left of the arrow but a dot.", "Vom Pfeil bleibt nur ein Punkt."),
        1 => lang.Pick("The arrow stays as it is.", "Der Pfeil bleibt, wie er ist."),
        -1 => lang.Pick("The arrow is just as long, but points the other way.", "Der Pfeil ist genauso lang, zeigt aber in die andere Richtung."),
        _ => lang.Pick(
            $"The arrow is {Length(lang)} and points {(Factor < 0 ? "the other way" : "the same way")}.",
            $"Der Pfeil ist {Length(lang)} und zeigt in {(Factor < 0 ? "die andere" : "dieselbe")} Richtung."),
    };

    private string Length(Lang lang) => Math.Abs(Factor) switch
    {
        0.25 => lang.Pick("a quarter as long", "ein Viertel so lang"),
        0.5 => lang.Pick("half as long", "halb so lang"),
        0.75 => lang.Pick("three quarters as long", "drei Viertel so lang"),
        1.25 => lang.Pick("one and a quarter times as long", "eineinviertelmal so lang"),
        1.5 => lang.Pick("one and a half times as long", "eineinhalbmal so lang"),
        1.75 => lang.Pick("one and three quarter times as long", "eindreiviertelmal so lang"),
        2 => lang.Pick("twice as long", "doppelt so lang"),
        double size => lang.Pick($"{Write.Number(lang, size)} times as long", $"{Write.Number(lang, size)}-mal so lang"),
    };
}
