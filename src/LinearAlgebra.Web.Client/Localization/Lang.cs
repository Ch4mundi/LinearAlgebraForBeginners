using System.Globalization;

namespace LinearAlgebra.Web.Client.Localization;

/// <summary>The two languages of the site.</summary>
public enum Lang
{
    En,
    De,
}

/// <summary>Everything that depends on the language, except long texts: those are written with <see cref="L"/>.</summary>
public static class LangExtensions
{
    private static readonly CultureInfo English = WithMinusSign("en-US");
    private static readonly CultureInfo German = WithMinusSign("de-DE");

    /// <summary>
    /// Chooses between two values. For short texts that cannot be elements, such as page titles and
    /// attributes: <c>Lang.Pick("Chapters", "Kapitel")</c>. Both are required, so none can be forgotten.
    /// </summary>
    public static T Pick<T>(this Lang lang, T en, T de) => lang == Lang.De ? de : en;

    /// <summary>The code used in addresses and in the HTML: "en" or "de".</summary>
    public static string Code(this Lang lang) => lang.Pick("en", "de");

    /// <summary>The language that is not this one.</summary>
    public static Lang Other(this Lang lang) => lang.Pick(Lang.De, Lang.En);

    /// <summary>The culture for numbers and dates.</summary>
    public static CultureInfo Culture(this Lang lang) => lang.Pick(English, German);

    /// <summary>
    /// Writes a number the way readers of this language expect it: 0.5 in English, 0,5 in German.
    /// </summary>
    /// <remarks>
    /// Always use this instead of putting a number straight into the page. Otherwise the number follows
    /// the settings of the browser or the server, which need not match the language of the page.
    /// </remarks>
    /// <param name="lang">The language of the page.</param>
    /// <param name="value">The number.</param>
    /// <param name="format">A .NET number format, for example "0.0" for exactly one decimal.</param>
    public static string Format<T>(this Lang lang, T value, string? format = null) where T : IFormattable =>
        value.ToString(format, lang.Culture());

    /// <summary>
    /// Writes a whole number as the chapters do: 4096 without a separator, but 16,384 with one, in German 16.384.
    /// </summary>
    public static string Count(this Lang lang, long value) => lang.Format(value, Math.Abs(value) < 10_000 ? "0" : "N0");

    /// <summary>
    /// Writes a measured or estimated number with two digits: 0.071, 1.7, 15, 640. More would only look precise.
    /// </summary>
    public static string Rough(this Lang lang, double value)
    {
        if (value == 0 || !double.IsFinite(value))
        {
            return lang.Format(value);
        }

        // 9.96 becomes 10 and then needs no decimal, so round before counting the digits.
        double unit = Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(value))) - 1);
        double rounded = Math.Round(value / unit) * unit;
        int decimals = Math.Max(0, 1 - (int)Math.Floor(Math.Log10(Math.Abs(rounded)) + 1e-9));
        return decimals == 0 ? lang.Count((long)Math.Round(rounded)) : lang.Format(rounded, "F" + decimals);
    }

    /// <summary>Writes a time with two digits, in the unit that suits it: 0.071 ms, 250 ms, 4.1 seconds, 3.0 minutes.</summary>
    public static string Duration(this Lang lang, double milliseconds)
    {
        double seconds = milliseconds / 1000;
        (double value, string unit) = seconds switch
        {
            < 0.995 => (milliseconds, "ms"),
            < 2 * 60 => (seconds, lang.Pick("seconds", "Sekunden")),
            _ => (seconds / 60, lang.Pick("minutes", "Minuten")),
        };
        return $"{lang.Rough(value)}\u00A0{unit}";
    }

    /// <summary>
    /// Reads "en" or "de" from an address. Everything else is rejected. Capital letters are accepted,
    /// because the addresses of ASP.NET Core ignore them as well: "/EN" is a valid address.
    /// </summary>
    public static bool TryParse(string? code, out Lang lang)
    {
        bool isGerman = string.Equals(code, "de", StringComparison.OrdinalIgnoreCase);
        lang = isGerman ? Lang.De : Lang.En;
        return isGerman || string.Equals(code, "en", StringComparison.OrdinalIgnoreCase);
    }

    // .NET writes a hyphen, which is shorter than a plus, and which many screen readers leave out: -2 would become 2.
    private static CultureInfo WithMinusSign(string name)
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo(name).Clone();
        culture.NumberFormat.NegativeSign = "\u2212";
        return CultureInfo.ReadOnly(culture);
    }
}
