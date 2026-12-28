using System.Globalization;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Content;

/// <summary>One word of the glossary.</summary>
/// <param name="Slug">The chapter that explains the word, see <see cref="Chapter.Slug"/>.</param>
/// <param name="Id">The id of its <c>&lt;dfn&gt;</c> there, the same in both languages.</param>
/// <param name="WordEn">The word in English.</param>
/// <param name="WordDe">The word in German.</param>
/// <param name="TextEn">One or two English sentences that can be understood without the chapter, at most 35 words.</param>
/// <param name="TextDe">The same in German.</param>
public sealed record GlossaryEntry(
    string Slug,
    string Id,
    string WordEn,
    string WordDe,
    string TextEn,
    string TextDe)
{
    public string Word(Lang lang) => lang.Pick(WordEn, WordDe);

    public string Text(Lang lang) => lang.Pick(TextEn, TextDe);

    /// <summary>The address of the place in the chapter, for example "en/arrows#vector".</summary>
    public string Href(Lang lang) => $"{lang.Code()}/{Slug}#{Id}";
}

/// <summary>
/// The words that the chapters explain, each written anew for somebody who only wants to look it up. Every <c>&lt;dfn&gt;</c>
/// of a chapter gets its entry here together with the chapter.
/// </summary>
public static class Glossary
{
    /// <summary>The address of the glossary after the language: "en/glossary".</summary>
    public const string Slug = "glossary";

    /// <summary>All entries, in the order in which the chapters explain them. As long as there is none, no page links to the glossary.</summary>
    public static IReadOnlyList<GlossaryEntry> All { get; } =
    [
        new("arrows", "vector",
            WordEn: "Vector",
            WordDe: "Vektor",
            TextEn: "An arrow that says how far to go and in which direction, but not where to begin. It is written as two or more numbers, one above the other.",
            TextDe: "Ein Pfeil, der sagt, wie weit es geht und in welche Richtung, aber nicht, wo er anfängt. Man schreibt ihn als zwei oder mehr Zahlen übereinander."),
        new("arrows", "scalar",
            WordEn: "Scalar",
            WordDe: "Skalar",
            TextEn: "A number that a vector is multiplied by. It can make the arrow longer or shorter, and if it is negative, it also turns the arrow around.",
            TextDe: "Eine Zahl, mit der ein Vektor malgenommen wird. Sie kann den Pfeil länger oder kürzer machen, und wenn sie negativ ist, dreht sie ihn außerdem um."),
        new("mixing", "linear-combination",
            WordEn: "Linear combination",
            WordDe: "Linearkombination",
            TextEn: "A mix of vectors: a number times the first one, plus a number times the second one, and so on. 3 times a plus 2 times b is one.",
            TextDe: "Eine Mischung aus Vektoren: eine Zahl mal der erste plus eine Zahl mal der zweite und so weiter. 3 mal a plus 2 mal b ist eine."),
        new("mixing", "linearly-dependent",
            WordEn: "Linearly dependent",
            WordDe: "Linear abhängig",
            TextEn: "Two vectors on one line through 0 are linearly dependent. Whatever you mix out of them stays on this line, as if you had only one of them.",
            TextDe: "Zwei Vektoren auf einer Geraden durch 0 sind linear abhängig. Was du auch aus ihnen mischst, bleibt auf dieser Geraden, als hättest du nur einen von beiden."),
        new("mixing", "unit-vector",
            WordEn: "Unit vector",
            WordDe: "Einheitsvektor",
            TextEn: "A vector with the length 1. The best known ones are “one step to the right” and “one step up”.",
            TextDe: "Ein Vektor mit der Länge 1. Die bekanntesten sind „ein Schritt nach rechts“ und „ein Schritt nach oben“."),
        new("mixing", "basis",
            WordEn: "Basis",
            WordDe: "Basis",
            TextEn: "In the plane, two vectors that lead to every place, and to each of them with exactly one mix. The two numbers of this mix are the address of the place.",
            TextDe: "In der Ebene zwei Vektoren, die an jeden Ort führen, und zwar an jeden mit genau einer Mischung. Die beiden Zahlen dieser Mischung sind die Adresse des Ortes."),
    ];

    /// <summary>All entries in the alphabetical order of the language.</summary>
    public static IEnumerable<GlossaryEntry> Sorted(Lang lang) => All.OrderBy(entry => entry.Word(lang), Order(lang));

    /// <summary>The alphabet of the language: small and capital letters are the same, and in German "Ü" stands beside "U" and not after "Z".</summary>
    public static StringComparer Order(Lang lang) => StringComparer.Create(lang.Culture(), CompareOptions.IgnoreCase);
}
