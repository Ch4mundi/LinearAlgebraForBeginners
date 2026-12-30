using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Controls;

/// <summary>The only place that writes numbers, places and calculations, so that they look the same everywhere.</summary>
public static class Write
{
    // What belongs together stays on one line.
    private const char Space = '\u00A0';

    // Browsers may begin a new line after "|", even before such a space. This invisible character does not let them.
    private const char Joiner = '\u2060';

    /// <summary>Writes a number with a real minus sign and never "-0": −1.5, in German −1,5.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="value">The number.</param>
    /// <param name="decimals">How many decimals at most. Zeros at the end are left out.</param>
    public static string Number(Lang lang, double value, int decimals = 2)
    {
        double rounded = Round(value, decimals);

        // As in Lang.Count: a separator only for numbers with at least five digits.
        return lang.Format(rounded, Math.Abs(rounded) < 10_000 ? "0.###############" : "#,0.###############");
    }

    /// <summary>Writes a number that may not be exact, for example a length: 2, but ≈ 2.83.</summary>
    public static string Rounded(Lang lang, double value) => $"{(IsExact(value) ? "" : $"≈{Space}")}{Number(lang, value)}";

    /// <summary>The same in words, for the middle of a sentence: 2, but "about 2.83". An exact number is never called "about".</summary>
    public static string About(Lang lang, double value) => $"{(IsExact(value) ? "" : lang.Pick($"about{Space}", $"etwa{Space}"))}{Number(lang, value)}";

    /// <summary>Writes a number that always has the same decimals, for example beside a slider: 1.50. Never "-0.00".</summary>
    public static string Fixed(Lang lang, double value, string format)
    {
        string text = lang.Format(value, format);
        return text.Any(digit => digit is >= '1' and <= '9') ? text : lang.Format(0.0, format);
    }

    /// <summary>Writes a place for a sentence: (2, 3), in German (2 | 3), because 2,5 has a comma there.</summary>
    public static string Place(Lang lang, Vector2D place, int decimals = 2)
    {
        string between = lang.Pick($",{Space}", $"{Space}|{Joiner}{Space}");
        return $"({Number(lang, place.X, decimals)}{between}{Number(lang, place.Y, decimals)})";
    }

    /// <summary>A place in space with its three numbers: (2, 3, 1), in German (2 | 3 | 1). A second "Place" would make "new(2, 3)" ambiguous everywhere.</summary>
    public static string PlaceInSpace(Lang lang, Vector3D place, int decimals = 2)
    {
        string between = lang.Pick($",{Space}", $"{Space}|{Joiner}{Space}");
        return $"({Number(lang, place.X, decimals)}{between}{Number(lang, place.Y, decimals)}{between}{Number(lang, place.Z, decimals)})";
    }

    /// <summary>The same, but the place where the two axes cross is called 0, as in the text of the chapters.</summary>
    public static string PlaceOrZero(Lang lang, Vector2D place) => Round(place.X, 2) == 0 && Round(place.Y, 2) == 0 ? "0" : Place(lang, place);

    /// <summary>Says how to get to a place, also for people who cannot see it: 2 to the right, 1 up.</summary>
    public static string Way(Lang lang, Vector2D place, int decimals = 2) => $"{ToTheSide(lang, place.X, decimals)}, {Up(lang, place.Y, decimals)}";

    /// <summary>
    /// The same in space: 2 to the right, 1 up, 4 away from you. The course calls the third direction "forward", but beside a cube that is tipped
    /// "backwards", this says it without a doubt.
    /// </summary>
    public static string Way(Lang lang, Vector3D place, int decimals = 2) =>
        $"{Way(lang, new Vector2D(place.X, place.Y), decimals)}, {Size(lang, place.Z, decimals)} {(place.Z < 0 ? lang.Pick("towards you", "zu dir hin") : lang.Pick("away from you", "von dir weg"))}";

    /// <summary>Says for a sentence which way an arrow goes: 3 to the right and 2 down. What is 0 is left out, and without a length nothing is left.</summary>
    public static string Steps(Lang lang, Vector2D way) => string.Join(lang.Pick(" and ", " und "), new[]
    {
        Round(way.X, 2) == 0 ? "" : ToTheSide(lang, way.X, 2),
        Round(way.Y, 2) == 0 ? "" : Up(lang, way.Y, 2),
    }.Where(part => part != ""));

    private static string ToTheSide(Lang lang, double value, int decimals) => lang.Pick(
        $"{Size(lang, value, decimals)} to the {(value < 0 ? "left" : "right")}",
        $"{Size(lang, value, decimals)} nach {(value < 0 ? "links" : "rechts")}");

    private static string Up(Lang lang, double value, int decimals) => lang.Pick(
        $"{Size(lang, value, decimals)} {(value < 0 ? "down" : "up")}",
        $"{Size(lang, value, decimals)} nach {(value < 0 ? "unten" : "oben")}");

    /// <summary>Writes a number as a part of a calculation, with brackets if it needs some: 2 + (−1), but −1 + 2.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="value">The number.</param>
    /// <param name="isFirst">At the beginning, a minus sign needs no brackets.</param>
    /// <param name="decimals">How many decimals at most.</param>
    public static string Part(Lang lang, double value, bool isFirst = false, int decimals = 2)
    {
        string text = Number(lang, value, decimals);
        return !isFirst && Round(value, decimals) < 0 ? $"({text})" : text;
    }

    /// <summary>Writes a sum with its result: 2 + (−1) = 1.</summary>
    public static string Sum(Lang lang, params ReadOnlySpan<double> parts)
    {
        var texts = new string[parts.Length];
        (double exact, double shown) = (0, 0);
        for (int i = 0; i < parts.Length; i++)
        {
            texts[i] = Part(lang, parts[i], isFirst: i == 0);
            exact += parts[i];
            shown += Round(parts[i], 2);
        }

        return $"{string.Join($"{Space}+ ", texts)} {Result(lang, exact, shown)}";
    }

    /// <summary>Writes products that are added, as when a matrix meets an arrow: 2 · 3 + 1 · 4 = 10.</summary>
    public static string Products(Lang lang, params ReadOnlySpan<(double Left, double Right)> products)
    {
        var texts = new string[products.Length];
        (double exact, double shown) = (0, 0);
        for (int i = 0; i < products.Length; i++)
        {
            (double left, double right) = products[i];
            texts[i] = $"{Part(lang, left, isFirst: i == 0)}{Space}·{Space}{Part(lang, right)}";
            exact += left * right;
            shown += Round(left, 2) * Round(right, 2);
        }

        return $"{string.Join($"{Space}+ ", texts)} {Result(lang, exact, shown)}";
    }

    /// <summary>Writes how to work out the determinant of a matrix, with its result: 2 · 1 − 1 · (−1) = 3.</summary>
    public static string Determinant(Lang lang, Matrix2D matrix)
    {
        ((double a1, double a2), (double b1, double b2)) = matrix;
        double shown = Round(a1, 2) * Round(b2, 2) - Round(a2, 2) * Round(b1, 2);
        return $"{Part(lang, a1, isFirst: true)}{Space}·{Space}{Part(lang, b2)}{Space}\u2212 {Part(lang, a2)}{Space}·{Space}{Part(lang, b1)} {Result(lang, matrix.Determinant, shown)}";
    }

    /// <summary>Writes how much of the arrow a and how much of b: 1 · a + (−2) · b. If something has been rounded, "≈" comes first.</summary>
    public static string Mix(Lang lang, double ofA, double ofB) =>
        $"{(IsExact(ofA) && IsExact(ofB) ? "" : $"≈{Space}")}{Part(lang, ofA, isFirst: true)}{Space}·{Space}a{Space}+ {Part(lang, ofB)}{Space}·{Space}b";

    // Whether two decimals say all of it, apart from what doubles cannot do better.
    private static bool IsExact(double value) => Math.Abs(value - Round(value, 2)) < 1e-9;

    // "=" only if a visitor who checks it with the numbers on the page gets exactly this. Otherwise something has been rounded.
    private static string Result(Lang lang, double exact, double shown) =>
        $"{(Math.Abs(shown - Round(exact, 2)) < 1e-9 ? "=" : "≈")}{Space}{Number(lang, exact)}";

    private static string Size(Lang lang, double value, int decimals) => Number(lang, Math.Abs(value), decimals);

    /// <summary>
    /// Rounds as people learn it at school: halves away from 0, and never to -0. A double is only close to 0.575, and a sum may be a little further away from it.
    /// So it is first turned into the decimal number that a visitor would calculate with. Otherwise 0.575 would become 0.57.
    /// </summary>
    public static double Round(double value, int decimals) => 0.0 + (Math.Abs(value) < 1e9
        ? (double)Math.Round(Math.Round((decimal)value, 9), decimals, MidpointRounding.AwayFromZero)
        : Math.Round(value, decimals, MidpointRounding.AwayFromZero)); // also what is infinite or not a number
}
