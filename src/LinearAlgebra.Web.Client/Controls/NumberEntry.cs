using System.Globalization;
using System.Text.RegularExpressions;

namespace LinearAlgebra.Web.Client.Controls;

/// <summary>What a typed text is.</summary>
public enum Reading
{
    Number,

    /// <summary>Nothing yet, or only a sign: whoever types −1 begins like this. Nobody has to be told.</summary>
    Unfinished,

    NotANumber,
    OutOfRange,
}

/// <summary>
/// A text field for a number. While somebody is typing, the text belongs to them: nothing is rewritten, whatever happens to the number
/// meanwhile. As soon as they leave, the field shows the number that counts.
/// </summary>
public sealed partial class NumberEntry
{
    private const int LongestQuote = 12;

    private bool _isInUse;

    /// <summary>What stands in the field.</summary>
    public string Text { get; private set; } = "";

    /// <summary>What the last typed text was.</summary>
    public Reading Reading { get; private set; }

    /// <summary>The last text that was refused, for a message about it.</summary>
    public string Refused { get; private set; } = "";

    /// <summary>The same, short enough for a sentence.</summary>
    public string Quote => Refused.Length > LongestQuote ? Refused[..LongestQuote] + "…" : Refused;

    /// <summary>True while the field holds a text that does not count.</summary>
    public bool IsWrong => _isInUse && Reading is Reading.NotANumber or Reading.OutOfRange;

    /// <summary>The number has got this text, for example because its arrow was dragged.</summary>
    public void Show(string text)
    {
        if (!_isInUse && text != Text)
        {
            (Text, Reading) = (text, Reading.Number);
        }
    }

    /// <summary>Somebody has gone into the field.</summary>
    public void Enter() => _isInUse = true;

    /// <summary>Somebody has typed. Returns the number, or null if the last one goes on counting.</summary>
    public double? Type(string text, double min, double max)
    {
        (_isInUse, Text) = (true, text);
        Reading = Read(text, min, max, out double number);
        if (Reading is Reading.NotANumber or Reading.OutOfRange)
        {
            Refused = text.Trim();
        }

        return Reading == Reading.Number ? number : null;
    }

    /// <summary>Somebody has left the field. From now on it shows the number that counts.</summary>
    public void Leave(string text) => (_isInUse, Text) = (false, text);

    /// <summary>
    /// Reads a number as people type it in both languages, on every keyboard: 1.5 and 1,5, -1 and −1, .5 and "1," on the way to 1,5.
    /// It has at most two decimals, as everything that is shown. Otherwise field and plane would not say the same.
    /// </summary>
    public static Reading Read(string text, double min, double max, out double number)
    {
        text = text.Trim().Replace(',', '.').Replace('\u2212', '-').Replace('\u2013', '-');
        number = 0;
        if (Unfinished().IsMatch(text))
        {
            return Reading.Unfinished;
        }

        if (!Finished().IsMatch(text))
        {
            return Reading.NotANumber;
        }

        double value = double.Parse(text.Replace(" ", ""), NumberStyles.Float, CultureInfo.InvariantCulture);
        if (!double.IsFinite(value))
        {
            return Reading.NotANumber; // hundreds of digits
        }

        value = Math.Round(value, 2, MidpointRounding.AwayFromZero) + 0.0; // never -0
        if (value < min || value > max)
        {
            return Reading.OutOfRange;
        }

        number = value;
        return Reading.Number;
    }

    [GeneratedRegex(@"^[+-]?\.?$")]
    private static partial Regex Unfinished();

    [GeneratedRegex(@"^[+-]? ?([0-9]+\.?[0-9]*|\.[0-9]+)$")]
    private static partial Regex Finished();
}
