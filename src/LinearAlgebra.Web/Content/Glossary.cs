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
        new("shadows", "projection",
            WordEn: "Projection",
            WordDe: "Projektion",
            TextEn: "The shadow of an arrow on the line of another one. The light falls on this line at a right angle, and all its rays run in the same direction.",
            TextDe: "Der Schatten eines Pfeils auf der Geraden eines anderen. Das Licht trifft im rechten Winkel auf diese Gerade, und alle Strahlen laufen in dieselbe Richtung."),
        new("shadows", "dot-product",
            WordEn: "Dot product",
            WordDe: "Skalarprodukt",
            TextEn: "One number made of two vectors: multiply the numbers that stand at the same height, and add the results. If it is 0, the arrows stand at a right angle, or one has no length.",
            TextDe: "Eine Zahl aus zwei Vektoren: Nimm mal, was auf gleicher Höhe steht, und addiere die Ergebnisse. Bei 0 stehen die Pfeile im rechten Winkel, oder einer hat keine Länge."),
        new("shadows", "orthogonal",
            WordEn: "Orthogonal",
            WordDe: "Orthogonal",
            TextEn: "Two vectors at a right angle to each other. One of them casts only a dot on the line of the other, and their dot product is 0.",
            TextDe: "So heißen zwei Vektoren, die im rechten Winkel zueinander stehen. Einer wirft auf die Gerade des anderen nur einen Punkt, und ihr Skalarprodukt ist 0."),
        new("shadows", "norm",
            WordEn: "Norm",
            WordDe: "Norm",
            TextEn: "The length of a vector. Multiplied by itself, it gives the dot product of the vector with itself.",
            TextDe: "Die Länge eines Vektors. Mit sich selbst malgenommen ergibt sie das Skalarprodukt des Vektors mit sich selbst."),
        new("moving", "matrix",
            WordEn: "Matrix",
            WordDe: "Matrix",
            TextEn: "A table of numbers that writes down a move. Its first column says what becomes of “one step to the right”, and its second column what becomes of “one step up”.",
            TextDe: "Eine Tabelle aus Zahlen, die eine Bewegung aufschreibt. Ihre erste Spalte sagt, was aus „einem Schritt nach rechts“ wird, ihre zweite, was aus „einem Schritt nach oben“ wird."),
        new("moving", "identity-matrix",
            WordEn: "Identity matrix",
            WordDe: "Einheitsmatrix",
            TextEn: "The matrix that leaves everything where it is. It has ones from the upper left to the lower right, and zeros everywhere else.",
            TextDe: "Die Matrix, die alles lässt, wo es ist. Von links oben nach rechts unten stehen Einsen, überall sonst Nullen."),
        new("moving", "linear-map",
            WordEn: "Linear map",
            WordDe: "Lineare Abbildung",
            TextEn: "A move of the whole plane in which 0 stays where it is and the grid stays a grid of straight lines, or becomes flat. Four numbers describe it: the matrix.",
            TextDe: "Eine Bewegung der ganzen Ebene, bei der 0 an seinem Platz bleibt und das Gitter ein Gitter aus geraden Linien. Sie darf dabei auch flach werden. Aufgeschrieben wird sie mit vier Zahlen, der Matrix."),
        new("in-a-row", "matrix-product",
            WordEn: "Matrix product",
            WordDe: "Matrixprodukt",
            TextEn: "The matrix of two moves, one after the other. In B · A, the move A comes first. Each column of the product says where B takes the same column of A.",
            TextDe: "Die Matrix zweier Bewegungen, die aufeinander folgen. In B · A kommt die Bewegung A zuerst. Jede Spalte des Produkts sagt, wohin B dieselbe Spalte von A bringt."),
        new("area", "parallelogram",
            WordEn: "Parallelogram",
            WordDe: "Parallelogramm",
            TextEn: "A shape with four straight sides, of which the opposite ones are parallel, like a square that has been pushed over. Its area is base times height.",
            TextDe: "Ein Viereck, in dem gegenüberliegende Seiten parallel sind, wie ein schräg gezogenes Quadrat. Seine Fläche ist Grundseite mal Höhe."),
        new("area", "determinant",
            WordEn: "Determinant",
            WordDe: "Determinante",
            TextEn: "One number calculated from the four numbers of a matrix. It says how many times as large every area becomes. Less than 0 means turned over, and 0 means flat.",
            TextDe: "Eine Zahl, die man aus den vier Zahlen einer Matrix ausrechnet. Sie sagt, wievielmal so groß jede Fläche wird. Unter 0 heißt umgeklappt, und 0 heißt flach."),
        new("way-back", "inverse-matrix",
            WordEn: "Inverse matrix",
            WordDe: "Inverse Matrix",
            TextEn: "The matrix of the way back. Its two columns say where the places (1, 0) and (0, 1) came from. After the move and the way back, in either order, everything is where it was.",
            TextDe: "Die Matrix des Wegs zurück. Ihre beiden Spalten sagen, woher die Orte (1 | 0) und (0 | 1) kommen. Erst hin und dann zurück oder umgekehrt: Danach ist alles in Ruhe."),
        new("way-back", "invertible",
            WordEn: "Invertible",
            WordDe: "Invertierbar",
            TextEn: "A matrix is invertible if its move can be undone. Then every place has come from exactly one other, the plane is not flat, and the determinant is not 0.",
            TextDe: "So heißt eine Matrix, deren Bewegung sich rückgängig machen lässt. Dann kommt jeder Ort von genau einem anderen, die Ebene ist nicht flach und die Determinante nicht 0."),
        new("equations", "system-of-equations",
            WordEn: "System of linear equations",
            WordDe: "Lineares Gleichungssystem",
            TextEn: "Several equations that should all be true at once, with the same unknown numbers. It has no solution, exactly one, or endlessly many.",
            TextDe: "Mehrere Gleichungen, die alle zugleich stimmen sollen, mit denselben unbekannten Zahlen. Es hat keine Lösung, genau eine oder unendlich viele."),
        new("equations", "gaussian-elimination",
            WordEn: "Gaussian elimination",
            WordDe: "Gauß-Verfahren",
            TextEn: "A way to solve equations. Take one away from another, so that one unknown after the other disappears. When only one is left at the bottom, the others follow from there upwards.",
            TextDe: "Ein Weg, Gleichungen zu lösen. Man zieht eine von einer anderen ab, sodass eine Unbekannte nach der anderen verschwindet. Ist ganz unten nur noch eine übrig, folgen die anderen von dort nach oben."),
        new("own-directions", "eigenvector",
            WordEn: "Eigenvector",
            WordDe: "Eigenvektor",
            TextEn: "An arrow with a length that stays on its line when a matrix moves the plane. It only becomes longer or shorter, or turns around.",
            TextDe: "Ein Pfeil mit einer Länge, der auf seiner Geraden bleibt, wenn eine Matrix die Ebene bewegt. Er wird nur länger oder kürzer oder dreht sich um."),
        new("own-directions", "eigenvalue",
            WordEn: "Eigenvalue",
            WordDe: "Eigenwert",
            TextEn: "The factor by which a matrix multiplies one of its eigenvectors. Less than 0 turns the arrow around, and 0 leaves nothing of it.",
            TextDe: "Der Faktor, mit dem eine Matrix einen ihrer Eigenvektoren malnimmt. Unter 0 dreht sich der Pfeil um, und bei 0 bleibt nichts von ihm übrig."),
        new("own-directions", "golden-ratio",
            WordEn: "Golden ratio",
            WordDe: "Goldener Schnitt",
            TextEn: "The number 1.618… In a line cut by it, the whole is 1.618… times as long as the longer part, and the longer part is 1.618… times as long as the shorter one.",
            TextDe: "Die Zahl 1,618… Ist eine Strecke so geteilt, dann ist die ganze 1,618…-mal so lang wie der längere Teil und dieser 1,618…-mal so lang wie der kürzere."),
        new("space", "perspective",
            WordEn: "Perspective",
            WordDe: "Perspektive",
            TextEn: "A way of drawing things as an eye sees them, as if you traced them on a window pane: what is twice as far away becomes half as large.",
            TextDe: "Eine Art, Dinge so zu zeichnen, wie ein Auge sie sieht, als würde man sie auf einer Fensterscheibe nachzeichnen: Was doppelt so weit weg ist, wird halb so groß."),
        new("space", "rgb",
            WordEn: "RGB",
            WordDe: "RGB",
            TextEn: "Short for red, green and blue. Three numbers say how brightly the three tiny lights of a pixel shine, and together they make one colour.",
            TextDe: "Kurz für Rot, Grün und Blau. Drei Zahlen sagen, wie hell die drei winzigen Lichter eines Pixels leuchten, und zusammen ergeben sie eine Farbe."),
        new("space", "dimension",
            WordEn: "Dimension",
            WordDe: "Dimension",
            TextEn: "How many numbers it takes to say where something is: 1 on a line, 2 in the plane and 3 in space. For calculating, there may be any number of them.",
            TextDe: "Wie viele Zahlen man braucht, um zu sagen, wo etwas ist: 1 auf einer Geraden, 2 in der Ebene und 3 im Raum. Zum Rechnen dürfen es beliebig viele sein."),
        new("best-line", "least-squares",
            WordEn: "Least squares",
            WordDe: "Methode der kleinsten Quadrate",
            TextEn: "A way to choose the line that fits some points best. Every mistake is multiplied by itself, and the sum of all these squares has to be as small as possible.",
            TextDe: "Eine Art, die Gerade zu wählen, die am besten zu Punkten passt. Jeder Fehler wird mit sich selbst malgenommen, und die Summe dieser Quadrate soll so klein wie möglich sein."),
        new("best-line", "transpose",
            WordEn: "Transpose",
            WordDe: "Transponierte Matrix",
            TextEn: "A matrix whose columns have been written as rows: the first column becomes the first row, the second column the second row, and so on.",
            TextDe: "Eine Matrix, deren Spalten als Zeilen geschrieben sind: Aus der ersten Spalte wird die erste Zeile, aus der zweiten die zweite und so weiter."),
    ];

    /// <summary>All entries in the alphabetical order of the language.</summary>
    public static IEnumerable<GlossaryEntry> Sorted(Lang lang) => All.OrderBy(entry => entry.Word(lang), Order(lang));

    /// <summary>The alphabet of the language: small and capital letters are the same, and in German "Ü" stands beside "U" and not after "Z".</summary>
    public static StringComparer Order(Lang lang) => StringComparer.Create(lang.Culture(), CompareOptions.IgnoreCase);
}
