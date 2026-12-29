using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Rabbits": every month, each adult pair has one young pair, and each young pair grows up. Nobody dies. The adults are
/// always the first number and the young ones the second.
/// </summary>
/// <param name="Adults">How many adult pairs there are at the beginning.</param>
/// <param name="Young">How many young pairs there are at the beginning.</param>
/// <param name="Month">How many months have passed.</param>
public sealed record Rabbits(int Adults, int Young, int Month)
{
    /// <summary>
    /// One adult pair is still there a month later, and has a young one: (1, 1). One young pair is an adult one then, and has none yet: (1, 0).
    /// </summary>
    public static readonly Matrix2D Matrix = new(new Vector2D(1, 1), new Vector2D(1, 0));

    /// <summary>The most pairs of each kind at the beginning.</summary>
    public const int Most = 3;

    /// <summary>After a year, the first three decimals of the quotient do not change any more, whatever there was at the beginning.</summary>
    public const int LastMonth = 12;

    public static readonly Rabbits Beginning = new(0, 1, 0);

    /// <summary>The pairs in each month until now, the adult ones to the right and the young ones up. The first of them are those of the beginning.</summary>
    public IReadOnlyList<Vector2D> Pairs
    {
        get
        {
            List<Vector2D> pairs = [new(Adults, Young)];
            while (pairs.Count <= Month)
            {
                pairs.Add(Matrix * pairs[^1]);
            }

            return pairs;
        }
    }

    public Vector2D Now => Pairs[^1];

    /// <summary>False after a year. Without rabbits, there is nothing to wait for.</summary>
    public bool CanGoOn => Month < LastMonth && !AreNone;

    /// <summary>
    /// Whether the direction hardly changes any more: the quotient, as it stands in the table, is the same as a month before. From then on it stays so.
    /// </summary>
    public bool IsSettled => Month > 0 && Quotient(Pairs[^1]) is { } now && Quotient(Pairs[^2]) is { } before && Math.Round(now, 3) == Math.Round(before, 3);

    private bool AreNone => Adults == 0 && Young == 0;

    /// <summary>How many adult pairs there are for each young one. Null if there is no young one: nothing can be divided by 0.</summary>
    public static double? Quotient(Vector2D pairs) => pairs.Y == 0 ? null : pairs.X / pairs.Y;

    /// <summary>Other rabbits at the beginning. That begins again.</summary>
    public Rabbits Begin(int adults, int young) => new(adults, young, 0);

    public Rabbits BeginAgain() => this with { Month = 0 };

    /// <summary>One month later, if it can go on.</summary>
    public Rabbits Wait() => CanGoOn ? this with { Month = Month + 1 } : this;

    /// <summary>The quotient as it stands in the table: always with three decimals, and a dash if there is none.</summary>
    public static string WriteQuotient(Lang lang, Vector2D pairs) => Quotient(pairs) is { } quotient ? Write.Fixed(lang, quotient, "0.000") : "\u2013";

    /// <summary>How many pairs there are, and where their arrow points.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        if (AreNone)
        {
            return [lang.Pick("No rabbits at all: then there are none next month either.", "Gar keine Kaninchen: Dann gibt es auch nächsten Monat keine.")];
        }

        string when = Month switch
        {
            0 => lang.Pick("At the beginning", "Am Anfang"),
            1 => lang.Pick("After 1\u00A0month", "Nach 1\u00A0Monat"),
            _ => lang.Pick($"After {Month}\u00A0months", $"Nach {Month}\u00A0Monaten"),
        };
        (string adults, string young) = (Write.Number(lang, Now.X), Write.Number(lang, Now.Y));
        List<string> sentences =
        [
            lang.Pick(
                $"{when}: {adults}\u00A0adult {(Now.X == 1 ? "pair" : "pairs")} and {young}\u00A0young {(Now.Y == 1 ? "pair" : "pairs")}.",
                $"{when}: {adults}\u00A0{(Now.X == 1 ? "erwachsenes Paar" : "erwachsene Paare")} und {young}\u00A0{(Now.Y == 1 ? "junges Paar" : "junge Paare")}."),
            lang.Pick($"Direction of the arrow: {Degrees(lang, Now)}.", $"Richtung des Pfeils: {Degrees(lang, Now)}."),
        ];
        if (IsSettled)
        {
            sentences.Add(lang.Pick(
                "It hardly changes any more. Each month, there are about 1.618\u00A0times as many.",
                "Sie ändert sich kaum noch. Jeden Monat sind es etwa 1,618\u2011mal so viele."));
        }
        else if (Month > 0)
        {
            sentences.Add(lang.Pick($"A month before, it was {Degrees(lang, Pairs[^2])}.", $"Einen Monat vorher war sie {Degrees(lang, Pairs[^2])}."));
        }

        return sentences;
    }

    // With one decimal, so that the changes can be seen for a while.
    private static string Degrees(Lang lang, Vector2D pairs)
    {
        double degrees = pairs.Direction!.Value;
        return Math.Abs(degrees - Math.Round(degrees)) < 1e-9 ? $"{lang.Format(degrees, "0")}°" : lang.Pick($"about\u00A0{lang.Format(degrees, "0.0")}°", $"etwa\u00A0{lang.Format(degrees, "0.0")}°");
    }
}
