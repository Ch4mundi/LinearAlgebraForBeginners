using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "When it fails": the arrow a stays, and the visitor looks for arrows b with which it is not possible to
/// get everywhere. Two places show what that means.
/// </summary>
/// <param name="B">The second arrow.</param>
/// <param name="Found">The arrows b that have failed so far, each of them once.</param>
public sealed record Fail(Vector2D B, IReadOnlyList<Vector2D> Found)
{
    public const double Snap = 0.5;

    /// <summary>So many different ones are enough to see what they have in common.</summary>
    public const int Enough = 3;

    public static readonly Vector2D A = new(2, 1);

    /// <summary>A place beside the line of <see cref="A"/>.</summary>
    public static readonly Vector2D P = new(1, 2);

    /// <summary>A place on the line of <see cref="A"/>. So one and a half of it always lead there, whatever b is.</summary>
    public static readonly Vector2D Q = new(3, 1.5);

    public static readonly Area Area = new(-4, -3, 4, 3);

    public static readonly Area Limits = new(-3, -2, 3, 2);

    public static readonly Fail Beginning = new(new Vector2D(-1, 2), []);

    /// <summary>Whether both arrows lie on one line. Then all their mixes do so as well.</summary>
    public bool IsFailing => new Matrix2D(A, B).IsFlat;

    /// <summary>Another arrow b. If it fails and has not done so before, it counts.</summary>
    public Fail Try(Vector2D b)
    {
        Fail next = this with { B = b };
        return next.IsFailing && !Found.Contains(b) ? next with { Found = [.. Found, b] } : next;
    }

    /// <summary>Which mixes lead to the two places, and what that means for all others: three sentences.</summary>
    public IReadOnlyList<string> Sentences(Lang lang) =>
    [
        Way(lang, "P", Mix.To(P, A, B)),
        Way(lang, "Q", Mix.To(Q, A, B)),
        IsFailing
            ? lang.Pick("With this pair, you cannot get everywhere.", "Mit diesem Paar kommst du nicht überallhin.")
            : lang.Pick("With this pair, you can get everywhere.", "Mit diesem Paar kommst du überallhin."),
    ];

    /// <summary>How far the search has got.</summary>
    public string Progress(Lang lang) => Found.Count switch
    {
        0 => lang.Pick("You have not found an arrow b that fails yet.", "Du hast noch keinen Pfeil b gefunden, mit dem es nicht klappt."),
        1 => lang.Pick("You have found one arrow b that fails. Look for two others.", "Du hast einen Pfeil b gefunden, mit dem es nicht klappt. Such noch zwei andere."),
        < Enough => lang.Pick("You have found two different ones. One is still missing.", "Du hast zwei verschiedene gefunden. Einer fehlt noch."),
        _ => lang.Pick(
            $"You have found {Found.Count} different ones. The red dots show where they end.",
            $"Du hast {Found.Count} verschiedene gefunden. Die roten Punkte zeigen, wo sie enden."),
    };

    private static string Way(Lang lang, string place, Mix mix)
    {
        string[] examples = [.. mix.Examples.Select(amounts => Write.Mix(lang, amounts.OfA, amounts.OfB))];
        return mix.Kind switch
        {
            SolutionKind.One => lang.Pick($"Exactly one mix leads to {place}: {examples[0]}.", $"Zu {place} führt genau eine Mischung: {examples[0]}."),
            SolutionKind.None => lang.Pick($"No mix leads to {place}.", $"Zu {place} führt keine Mischung."),
            _ => lang.Pick(
                $"Endlessly many mixes lead to {place}, such as {examples[0]} or {examples[1]}.",
                $"Zu {place} führen unendlich viele Mischungen, zum Beispiel {examples[0]} oder {examples[1]}."),
        };
    }
}
