using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Content;

/// <summary>The four parts of the course.</summary>
public enum Part
{
    Arrows,
    Matrices,
    Further,
    OwnPictures,
}

/// <summary>One chapter, as shown in the menu and on the start page.</summary>
/// <param name="Slug">Its place in the address, the same in both languages: "/en/arrows", "/de/arrows".</param>
/// <param name="Part">The part of the course it belongs to.</param>
/// <param name="TitleEn">English title.</param>
/// <param name="TitleDe">German title.</param>
/// <param name="SummaryEn">What the visitor does there, in one or two English sentences, without a word that only the chapter explains.</param>
/// <param name="SummaryDe">The same in German.</param>
/// <param name="IsPublished">False: announced as "coming soon" and not linked.</param>
public sealed record Chapter(
    string Slug,
    Part Part,
    string TitleEn,
    string TitleDe,
    string SummaryEn,
    string SummaryDe,
    bool IsPublished = false)
{
    public string Title(Lang lang) => lang.Pick(TitleEn, TitleDe);

    public string Summary(Lang lang) => lang.Pick(SummaryEn, SummaryDe);

    /// <summary>The address relative to the base address, for example "en/arrows".</summary>
    public string Href(Lang lang) => $"{lang.Code()}/{Slug}";
}

/// <summary>
/// The only list of chapters. The menu, the start page and the links to the previous and next chapter
/// all read it, so a chapter goes online by adding <c>IsPublished: true</c> here.
/// </summary>
public static class Chapters
{
    /// <summary>All chapters in reading order.</summary>
    public static IReadOnlyList<Chapter> All { get; } =
    [
        new("arrows", Part.Arrows,
            TitleEn: "Arrows",
            TitleDe: "Pfeile",
            SummaryEn: "Walk along arrows, one after the other, make them longer or shorter, and describe each of them with two numbers.",
            SummaryDe: "Lauf an Pfeilen entlang, an einem nach dem anderen, mach sie länger oder kürzer und beschreibe jeden mit zwei Zahlen.",
            IsPublished: true),
        new("mixing", Part.Arrows,
            TitleEn: "Mixing two arrows",
            TitleDe: "Zwei Pfeile mischen",
            SummaryEn: "Take some of one arrow and some of another, and reach every place there is. Then find the pairs of arrows that cannot do it.",
            SummaryDe: "Nimm etwas vom einen Pfeil und etwas vom anderen, und du kommst an jeden Ort. Dann suchst du die Paare, mit denen das nicht klappt.",
            IsPublished: true),
        new("shadows", Part.Arrows,
            TitleEn: "Shadows",
            TitleDe: "Schatten",
            SummaryEn: "Let one arrow cast its shadow on another, and use it to find lengths and right angles.",
            SummaryDe: "Lass einen Pfeil seinen Schatten auf einen anderen werfen. Daran liest du Längen ab und erkennst rechte Winkel.",
            IsPublished: true),
        new("moving", Part.Matrices,
            TitleEn: "Moving the whole plane",
            TitleDe: "Die ganze Ebene bewegen",
            SummaryEn: "Drag two arrows, and the whole grid follows, with everything that is drawn on it. Four numbers are enough to write the move down.",
            SummaryDe: "Zieh an zwei Pfeilen, und das ganze Gitter geht mit, samt allem, was darauf gezeichnet ist. Vier Zahlen reichen, um die Bewegung aufzuschreiben.",
            IsPublished: true),
        new("in-a-row", Part.Matrices,
            TitleEn: "One move after the other",
            TitleDe: "Eine Bewegung nach der anderen",
            SummaryEn: "First turn, then slant, or the other way round? Try both, compare where you end up, and make a single move out of the two.",
            SummaryDe: "Erst drehen und dann schräg ziehen, oder umgekehrt? Probier beides aus, vergleiche, wo du landest, und mach aus zwei Bewegungen eine.",
            IsPublished: true),
        new("area", Part.Matrices,
            TitleEn: "How much area?",
            TitleDe: "Wie viel Fläche?",
            SummaryEn: "Watch a square grow, flip over and vanish, and work out beforehand how much area it will have.",
            SummaryDe: "Sieh zu, wie ein Quadrat wächst, umklappt und verschwindet, und rechne vorher aus, wie groß seine Fläche wird.",
            IsPublished: true),
        new("way-back", Part.Matrices,
            TitleEn: "The way back",
            TitleDe: "Der Weg zurück",
            SummaryEn: "Undo a move, so that every point is back in its old place, and find out which moves can never be undone.",
            SummaryDe: "Mach eine Bewegung rückgängig, bis jeder Punkt wieder an seinem alten Platz ist, und finde heraus, welche Bewegungen sich nie mehr zurücknehmen lassen.",
            IsPublished: true),
        new("equations", Part.Matrices,
            TitleEn: "Two equations, one place",
            TitleDe: "Zwei Gleichungen, ein Ort",
            SummaryEn: "Look for two unknown numbers where two lines cross, then find the same two by mixing arrows. With more unknowns, you get there step by step.",
            SummaryDe: "Such zwei unbekannte Zahlen dort, wo sich zwei Geraden kreuzen, und finde dieselben beiden, indem du Pfeile mischst. Sind es mehr Unbekannte, kommst du Schritt für Schritt ans Ziel.",
            IsPublished: true),
        new("own-directions", Part.Further,
            TitleEn: "Arrows that keep their direction",
            TitleDe: "Pfeile, die ihre Richtung behalten",
            SummaryEn: "Move the plane and hunt for the arrows that do not swing round with it, but only become longer or shorter.",
            SummaryDe: "Beweg die Ebene und such die Pfeile, die dabei nicht herumschwenken, sondern nur länger oder kürzer werden.",
            IsPublished: true),
        new("space", Part.Further,
            TitleEn: "Into space",
            TitleDe: "In den Raum",
            SummaryEn: "Turn a cube with three arrows, and draw it on your flat screen so that what is far away looks small.",
            SummaryDe: "Dreh einen Würfel mit drei Pfeilen und zeichne ihn so auf deinen flachen Bildschirm, dass Entferntes klein aussieht.",
            IsPublished: true),
        new("best-line", Part.Further,
            TitleEn: "The best line",
            TitleDe: "Die beste Gerade",
            SummaryEn: "Lay a straight line through points that do not lie on one, and find the line that fits them best.",
            SummaryDe: "Leg eine Gerade durch Punkte, die gar nicht auf einer Geraden liegen, und finde diejenige, die am besten zu ihnen passt.",
            IsPublished: true),
        new("layers", Part.Further,
            TitleEn: "Pictures made of layers",
            TitleDe: "Bilder aus Schichten",
            SummaryEn: "Take a move apart into a turn, a stretch and another turn. Then build a photo out of layers, and count how many you need until you recognise it.",
            SummaryDe: "Zerleg eine Bewegung in eine Drehung, eine Streckung und noch eine Drehung. Dann baust du ein Foto aus Schichten auf und zählst, ab wie vielen du es erkennst."),
        new("lab", Part.OwnPictures,
            TitleEn: "Picture Lab",
            TitleDe: "Bildlabor",
            SummaryEn: "Load a photo of your own, straighten a sheet that you photographed at an angle, change the colours, take the picture apart into layers, and save it.",
            SummaryDe: "Lade ein eigenes Foto, zieh ein schräg fotografiertes Blatt gerade, ändere die Farben, zerleg das Bild in Schichten und speichere es."),
    ];

    /// <summary>The closest published chapter before the given one, or null.</summary>
    public static Chapter? Previous(string slug) => Neighbour(All, slug, -1);

    /// <summary>The closest published chapter after the given one, or null.</summary>
    public static Chapter? Next(string slug) => Neighbour(All, slug, +1);

    /// <summary>Walks through the list in steps of -1 or +1 until it meets a published chapter.</summary>
    public static Chapter? Neighbour(IReadOnlyList<Chapter> chapters, string slug, int step)
    {
        for (int i = IndexOf(chapters, slug) + step; i >= 0 && i < chapters.Count; i += step)
        {
            if (chapters[i].IsPublished)
            {
                return chapters[i];
            }
        }

        return null;
    }

    /// <summary>The number that the text uses for the chapter, from 1 to 13.</summary>
    public static int Number(string slug) => IndexOf(All, slug) + 1;

    private static int IndexOf(IReadOnlyList<Chapter> chapters, string slug) => chapters.Index().Single(chapter => chapter.Item.Slug == slug).Index;
}
