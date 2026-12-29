using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Which places fit?": the visitor looks for places whose two numbers make an equation true. Each of them leaves a dot, and
/// after three of them the line appears on which all of them lie. Then a second equation can be added.
/// </summary>
/// <param name="Place">Where the ring is: x to the right and y up.</param>
/// <param name="Second">The second equation, if the visitor has chosen one.</param>
/// <param name="Found">The places that have been found so far, each one once.</param>
/// <param name="IsFirstShown">Whether the visitor has asked for the first line without finding three places.</param>
/// <param name="IsSecondShown">The same for the second line.</param>
public sealed record Lines(Vector2D Place, Equation? Second, IReadOnlyList<Vector2D> Found, bool IsFirstShown = false, bool IsSecondShown = false)
{
    public const double Snap = 0.5;

    /// <summary>Two places lie on a line anyway. That a third one does as well is what has to be seen.</summary>
    public const int Enough = 3;

    /// <summary>What can always be seen. Around the ring and beside the lines, there has to be room for the names.</summary>
    public static readonly Area Area = new(-2.5, -2, 6.5, 5.7);

    public static readonly Area Limits = new(-2, -1, 6, 5);

    public static readonly Equation First = new(2, 1, 5);

    /// <summary>Its line crosses the first one, is the same one, or never meets it.</summary>
    public static readonly IReadOnlyList<Equation> Seconds = [new(1, 1, 3), new(4, 2, 10), new(4, 2, 6)];

    public static readonly Lines Beginning = new(new Vector2D(1, 1), null, []);

    public IReadOnlyList<Vector2D> FoundForFirst => [.. Found.Where(First.Fits)];

    public IReadOnlyList<Vector2D> FoundForSecond => Second is null ? [] : [.. Found.Where(Second.Fits)];

    public bool HasFirstLine => IsFirstShown || FoundForFirst.Count >= Enough;

    public bool HasSecondLine => Second is not null && (IsSecondShown || FoundForSecond.Count >= Enough);

    /// <summary>What both equations have in common: one place, none, or endlessly many.</summary>
    public SolutionKind? Common => Second is null ? null : CommonOf(First, Second);

    /// <summary>Tries a place. If it fits, it leaves a dot.</summary>
    public Lines Try(Vector2D place)
    {
        bool isNew = !Found.Contains(place) && (First.Fits(place) || Second?.Fits(place) == true);
        return this with { Place = place, Found = isNew ? [.. Found, place] : Found };
    }

    /// <summary>Another second equation, or none. The first line and the places that have been found stay.</summary>
    public Lines Choose(Equation? second) => (this with { Second = second, IsSecondShown = false }).Try(Place);

    /// <summary>For those who do not want to look for three places.</summary>
    public Lines Show() => this with { IsFirstShown = true, IsSecondShown = Second is not null };

    /// <summary>For each equation whether the place fits, and what that says about the two lines.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        if (Second is null)
        {
            return [First.Try(lang, Place)];
        }

        return [$"{NameOf(lang, 1)}: {First.Try(lang, Place)}", $"{NameOf(lang, 2)}: {Second.Try(lang, Place)}", .. Both(lang) is { } both ? new[] { both } : []];
    }

    /// <summary>"equation 1" and "equation 2". One name if both lines are the same.</summary>
    public static string NameOf(Lang lang, int number) => lang.Pick($"Equation {number}", $"Gleichung {number}");

    // Nothing about the lines as long as they cannot be seen: the visitor should find it out.
    private string? Both(Lang lang)
    {
        bool hasBothLines = HasFirstLine && HasSecondLine;
        if (First.Fits(Place) && Second!.Fits(Place))
        {
            string place = Write.Place(lang, Place);
            return !hasBothLines ? lang.Pick($"So {place} fits both.", $"{place} passt also zu beiden.")
                : Common == SolutionKind.One ? lang.Pick($"So {place} fits both: here the lines cross.", $"{place} passt also zu beiden: Hier kreuzen sich die Geraden.")
                : lang.Pick($"So {place} fits both, like every place on this line.", $"{place} passt also zu beiden, wie jeder Ort auf dieser Geraden.");
        }

        return hasBothLines && Common == SolutionKind.None ? lang.Pick("The lines never meet, so no place fits both.", "Die Geraden treffen sich nie, also passt kein Ort zu beiden.") : null;
    }

    /// <summary>What two equations with two unknowns have in common, read off their columns as in chapter 2.</summary>
    public static SolutionKind CommonOf(Equation one, Equation other) =>
        Mix.To(new Vector2D(one.Right, other.Right), new Vector2D(one.OfX, other.OfX), new Vector2D(one.OfY, other.OfY)).Kind;
}
