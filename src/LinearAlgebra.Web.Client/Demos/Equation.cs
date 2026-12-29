using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>An equation with three unknowns, for example 2x + 3y + z = 11, or with two of them: 2x + y = 5.</summary>
/// <param name="OfX">How many x there are on the left side.</param>
/// <param name="OfY">How many y.</param>
/// <param name="OfZ">How many z.</param>
/// <param name="Right">What stands on the right side.</param>
public sealed record Equation(double OfX, double OfY, double OfZ, double Right)
{
    // What belongs together stays on one line.
    private const char Space = '\u00A0';

    /// <summary>An equation with two unknowns.</summary>
    public Equation(double ofX, double ofY, double right) : this(ofX, ofY, 0, right)
    {
    }

    // ---- With two unknowns, it is a line on the plane ----

    /// <summary>Whether the two numbers of a place make the equation true. All numbers in the experiments are halves, so this is exact.</summary>
    public bool Fits(Vector2D place) => OfX * place.X + OfY * place.Y == Right;

    /// <summary>In this direction lie all places that fit: at a right angle to the arrow (OfX, OfY). It never leads down.</summary>
    public Vector2D Direction => OfX > 0 || (OfX == 0 && OfY < 0) ? new(0 - OfY, OfX) : new(OfY, 0 - OfX);

    /// <summary>The place on the line that is so high up. Only for lines that are not level.</summary>
    public Vector2D AtHeight(double y) => new((Right - OfY * y) / OfX, y);

    /// <summary>The place on the line that is so far to the right. Only for lines that are not upright.</summary>
    public Vector2D AtWidth(double x) => new(x, (Right - OfX * x) / OfY);

    // ---- Calculating with it ----

    /// <summary>What is left if another equation is taken away from this one several times, on both sides.</summary>
    public Equation Minus(double times, Equation other) =>
        new(OfX - times * other.OfX, OfY - times * other.OfY, OfZ - times * other.OfZ, Right - times * other.Right);

    /// <summary>A share of it: divided by a number on both sides.</summary>
    public Equation DividedBy(double number) => new(OfX / number, OfY / number, OfZ / number, Right / number);

    // ---- How it is written ----

    /// <summary>
    /// The parts of the left side for x, y and z, with the signs between them: "2x", "+ 3y", "− z". Empty for an unknown that does not occur. If none
    /// occurs, the last one is "0".
    /// </summary>
    public IReadOnlyList<string> Parts(Lang lang)
    {
        (double Count, string Name)[] all = [(OfX, "x"), (OfY, "y"), (OfZ, "z")];
        if (all.All(part => part.Count == 0))
        {
            return ["", "", "0"];
        }

        int first = Array.FindIndex(all, part => part.Count != 0);
        return [.. all.Select((part, i) => part.Count == 0 ? "" : $"{Sign(part.Count, i == first)}{(Math.Abs(part.Count) == 1 ? "" : Write.Number(lang, Math.Abs(part.Count)))}{part.Name}")];

        static string Sign(double count, bool isFirst) => (count < 0, isFirst) switch
        {
            (true, true) => "\u2212",
            (true, false) => $"\u2212{Space}",
            (false, true) => "",
            (false, false) => $"+{Space}",
        };
    }

    /// <summary>The whole equation: 2x + y = 5.</summary>
    public string Text(Lang lang) => $"{string.Join(Space, Parts(lang).Where(part => part != ""))}{Space}={Space}{Write.Number(lang, Right)}";

    /// <summary>The left side with numbers instead of the unknowns, and its result: 2 · 1 + 3 = 5. For equations whose parts are all added.</summary>
    public string With(Lang lang, params ReadOnlySpan<double> unknowns)
    {
        double[] counts = [OfX, OfY, OfZ];
        List<string> parts = [];
        double result = 0;
        for (int i = 0; i < unknowns.Length; i++)
        {
            result += counts[i] * unknowns[i];
            parts.Add(counts[i] == 1 ? Write.Part(lang, unknowns[i], isFirst: i == 0) : $"{Write.Number(lang, counts[i])}{Space}·{Space}{Write.Part(lang, unknowns[i])}");
        }

        return $"{string.Join($"{Space}+ ", parts)}{Space}={Space}{Write.Number(lang, result)}";
    }

    /// <summary>Whether a place fits, with the calculation: "2 · 1 + 3 = 5. That fits." or "2 · 1 + 1 = 3, not 5."</summary>
    public string Try(Lang lang, Vector2D place)
    {
        string calculation = With(lang, place.X, place.Y);
        return Fits(place) ? lang.Pick($"{calculation}. That fits.", $"{calculation}. Das passt.")
            : lang.Pick($"{calculation}, not {Write.Number(lang, Right)}.", $"{calculation} und nicht {Write.Number(lang, Right)}.");
    }
}
