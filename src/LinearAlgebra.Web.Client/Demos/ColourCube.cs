using System.Globalization;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>What happens to all colours at once.</summary>
public enum ColourMove
{
    Nothing,
    RedAndBlueExchanged,
    Halved,
    Grey,
}

/// <summary>
/// The rules of the experiment "Every colour has its place": a colour is three numbers from 0 to 1, so much red to the right, so much green up and so much blue
/// forward. Then all colours together are a cube, and a matrix takes each of them to another place, which is another colour.
/// </summary>
/// <param name="Mixed">The colour of the visitor: red, green and blue.</param>
/// <param name="Move">What happens to all colours.</param>
/// <remarks>All of it is about the numbers of a screen, and not about amounts of light: half the number is only about a fifth of the light.</remarks>
public sealed record ColourCube(Vector3D Mixed, ColourMove Move)
{
    /// <summary>The sliders go from 0 to 1 in these steps.</summary>
    public const double Step = 0.05;

    /// <summary>So many dots lie along each edge.</summary>
    public const int DotsPerEdge = 5;

    // So far each number may be away from that of a corner, if a colour is called "almost yellow".
    private const double AlmostThere = 0.151;

    /// <summary>The picture of <see cref="Pixels"/>, with the same colours as in PixelsDemo.razor.css.</summary>
    public static readonly IReadOnlyDictionary<char, Vector3D> Picture = new Dictionary<char, Vector3D>
    {
        ['s'] = FromHex(0xb9a9e4), ['m'] = FromHex(0xfdf9ee), ['r'] = FromHex(0x94613f), ['w'] = FromHex(0xecdccb), ['d'] = FromHex(0x7a55a8), ['t'] = FromHex(0x3f9464), ['g'] = FromHex(0x86bf74),
    };

    /// <summary>All dots at rest: every place is a colour.</summary>
    public static IReadOnlyList<Vector3D> Dots { get; } =
    [
        .. from red in Enumerable.Range(0, DotsPerEdge)
           from green in Enumerable.Range(0, DotsPerEdge)
           from blue in Enumerable.Range(0, DotsPerEdge)
           select 1.0 / (DotsPerEdge - 1) * new Vector3D(red, green, blue),
    ];

    /// <summary>The names of the corners.</summary>
    public static readonly IReadOnlyList<(Vector3D Place, string En, string De)> Corners =
    [
        (new(0, 0, 0), "black", "Schwarz"), (new(1, 1, 1), "white", "Weiß"),
        (new(1, 0, 0), "red", "Rot"), (new(0, 1, 0), "green", "Grün"), (new(0, 0, 1), "blue", "Blau"),
        (new(1, 1, 0), "yellow", "Gelb"), (new(0, 1, 1), "turquoise", "Türkis"), (new(1, 0, 1), "pink", "Pink"),
    ];

    /// <summary>An orange: much red, half as much green, and no blue.</summary>
    public static readonly ColourCube Beginning = new(new Vector3D(1, 0.5, 0), ColourMove.Nothing);

    /// <summary>Its three columns say what becomes of pure red, pure green and pure blue.</summary>
    public Matrix3D Matrix => MatrixOf(Move);

    /// <summary>What becomes of the colour of the visitor.</summary>
    public Vector3D Result => Matrix * Mixed;

    public static Matrix3D MatrixOf(ColourMove move) => move switch
    {
        ColourMove.Nothing => Matrix3D.Resting,
        ColourMove.RedAndBlueExchanged => new(new(0, 0, 1), new(0, 1, 0), new(1, 0, 0)),
        ColourMove.Halved => new(new(0.5, 0, 0), new(0, 0.5, 0), new(0, 0, 0.5)),
        ColourMove.Grey => new(Third, Third, Third),
        _ => throw new ArgumentOutOfRangeException(nameof(move)),
    };

    // Pure red becomes a grey with a third of each. So red, green and blue together become white again.
    private static Vector3D Third => new(1.0 / 3, 1.0 / 3, 1.0 / 3);

    /// <summary>On the straight way from one matrix to another: then every dot goes straight as well, and no colour leaves the cube.</summary>
    public static Matrix3D Between(Matrix3D from, Matrix3D to, double share) => new(
        from.First + share * (to.First - from.First),
        from.Second + share * (to.Second - from.Second),
        from.Third + share * (to.Third - from.Third));

    /// <summary>The same with other sliders. A slider sends 0.15000000000000002 and the like.</summary>
    public ColourCube Mix(double? red = null, double? green = null, double? blue = null) =>
        this with { Mixed = new Vector3D(Tidy(red ?? Mixed.X), Tidy(green ?? Mixed.Y), Tidy(blue ?? Mixed.Z)) };

    /// <summary>A colour for the page: "#ff8000".</summary>
    public static string Css(Vector3D colour) => string.Create(CultureInfo.InvariantCulture, $"#{Channel(colour.X):x2}{Channel(colour.Y):x2}{Channel(colour.Z):x2}");

    public static string Name(Lang lang, ColourMove move) => move switch
    {
        ColourMove.Nothing => lang.Pick("nothing", "nichts"),
        ColourMove.RedAndBlueExchanged => lang.Pick("red and blue change places", "Rot und Blau tauschen"),
        ColourMove.Halved => lang.Pick("every number is halved", "jede Zahl wird halbiert"),
        ColourMove.Grey => lang.Pick("everything becomes grey", "alles wird grau"),
        _ => throw new ArgumentOutOfRangeException(nameof(move)),
    };

    /// <summary>The numbers of the colour, and what becomes of them and of all others.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        string before = Write.PlaceInSpace(lang, Mixed);
        if (Move == ColourMove.Nothing)
        {
            string place = lang.Pick($"Your colour is at {before}.", $"Deine Farbe liegt bei {before}.");
            return Word(lang) is { } word ? [place, word] : [place];
        }

        // The third part of a number may go on forever.
        bool isExact = Move != ColourMove.Grey || Math.Abs(100 * Result.X - Math.Round(100 * Result.X)) < 1e-9;
        return
        [
            lang.Pick($"{before} becomes {(isExact ? "" : "about ")}{WriteResult(lang)}.", $"Aus {before} wird {(isExact ? "" : "ungefähr ")}{WriteResult(lang)}."),
            Move switch
            {
                ColourMove.RedAndBlueExchanged => lang.Pick(
                    "The cube looks as before, but only colours with as much red as blue are still in their place.",
                    "Der Würfel sieht aus wie vorher, aber nur Farben mit gleich viel Rot und Blau sind noch an ihrem Platz."),
                ColourMove.Halved => lang.Pick(
                    "All colours now fit into the dark corner of the cube.",
                    "Alle Farben passen jetzt in die dunkle Ecke des Würfels."),
                _ => lang.Pick(
                    "All colours now lie on one line, from black to white. You cannot tell from a grey which colour it was.",
                    "Alle Farben liegen jetzt auf einer Linie von Schwarz nach Weiß. Einem Grau siehst du nicht an, welche Farbe es war."),
            },
        ];
    }

    /// <summary>What there is to see, for people who cannot see it.</summary>
    public string Description(Lang lang) => lang.Pick(
        $"{Dots.Count} coloured dots in a cube: red counts to the right, green up and blue forward. {Seen(lang)} A ring marks your colour at {WriteResult(lang)}.",
        $"{Dots.Count} farbige Punkte in einem Würfel: Rot zählt nach rechts, Grün nach oben und Blau nach vorn. {Seen(lang)} Ein Ring markiert deine Farbe bei {WriteResult(lang)}.");

    // Half of 0.05 is 0.025.
    private string WriteResult(Lang lang) => Write.PlaceInSpace(lang, Result, Move == ColourMove.Halved ? 3 : 2);

    private string Seen(Lang lang) => Move switch
    {
        ColourMove.Halved => lang.Pick("They fill only the corner at black.", "Sie füllen nur die Ecke bei Schwarz."),
        ColourMove.Grey => lang.Pick("They all lie on the line from black to white.", "Sie liegen alle auf der Linie von Schwarz nach Weiß."),
        _ => lang.Pick("They fill all of it.", "Sie füllen ihn ganz."),
    };

    // A word for whoever cannot tell the colours apart, and only where it is certainly right.
    private string? Word(Lang lang)
    {
        (Vector3D place, string en, string de) = Corners.MinBy(corner => Farthest(corner.Place - Mixed));
        double farthest = Farthest(place - Mixed);
        return farthest == 0 ? lang.Pick($"That is {en}.", $"Das ist {de}.")
            : Mixed.X == Mixed.Y && Mixed.Y == Mixed.Z ? lang.Pick("Three equal numbers are a grey.", "Drei gleiche Zahlen sind ein Grau.")
            : farthest < AlmostThere ? lang.Pick($"That is almost {en}.", $"Das ist fast {de}.")
            : null;
    }

    private static double Farthest(Vector3D way) => Math.Max(Math.Abs(way.X), Math.Max(Math.Abs(way.Y), Math.Abs(way.Z)));

    private static double Tidy(double value) => Math.Round(Math.Clamp(value, 0, 1) / Step) / Math.Round(1 / Step);

    private static int Channel(double value) => (int)Math.Round(255 * value);

    private static Vector3D FromHex(int colour) => new((colour >> 16) / 255.0, (colour >> 8 & 0xff) / 255.0, (colour & 0xff) / 255.0);
}
