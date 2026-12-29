using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Which arrows stay on their line?": the visitor drags the arrow v, and a second arrow w shows what a matrix makes of
/// it. If both lie on one line, this line has been found, and it stays on the plane.
/// </summary>
/// <param name="Chosen">The number of the chosen move, from 0.</param>
/// <param name="V">The arrow in the hand of the visitor.</param>
/// <param name="Found">One arrow of each line that has been found for this move, the newest last.</param>
/// <param name="IsNew">Whether <paramref name="V"/> has just led to a new line. Otherwise its line was there before, or it has none.</param>
/// <param name="Answer">What the visitor says to the question how many there are. Null as long as there is no answer.</param>
/// <param name="IsMoved">Whether the plane has made the move. For the hunt it is at rest.</param>
/// <param name="Solved">The moves for which the visitor has found everything and knows how many lines there are.</param>
public sealed record Hunt(int Chosen, Vector2D V, IReadOnlyList<Vector2D> Found, bool IsNew, OwnKind? Answer, bool IsMoved, IReadOnlyList<int> Solved)
{
    /// <summary>With halves, the ring can reach an arrow on each of the lines.</summary>
    public const double Snap = 0.5;

    /// <summary>
    /// Two lines that are not at a right angle; two again, but on one of them the arrows turn around; only one; none; every one. As long as lines
    /// stay where they are, the plane goes straight on its way. If it turned back and forth, they would leave their place for a moment.
    /// </summary>
    public static readonly IReadOnlyList<Move> Moves =
    [
        new(new Matrix2D(new Vector2D(1.5, 0.5), new Vector2D(1, 1)), "pulled", "gedehnt"),
        new(Matrix2D.Mirror(90), "mirrored", "gespiegelt"),
        new(Matrix2D.Slant(1), "slanted", "schräg"),
        new(Matrix2D.Turn(90), "quarter turn", "Vierteldrehung", IsTurn: true),
        new(Matrix2D.Stretch(2, 2), "twice as large", "doppelt so groß"),
    ];

    public static readonly IReadOnlyList<OwnKind> Answers = [OwnKind.None, OwnKind.One, OwnKind.Two, OwnKind.Every];

    /// <summary>No w leads farther than 4.5 to the side and 3 up or down, so there is room for its name.</summary>
    public static readonly Area Area = new(-5, -3.9, 5, 3.9);

    public static readonly Area Limits = new(-2, -1.5, 2, 1.5);

    // Only for the last move, this arrow is on a line that stays. There, every arrow is, and nobody has to look for one.
    private static readonly Vector2D s_start = new(1, 1);

    public static readonly Hunt Beginning = Begin(0, []);

    public Move Move => Moves[Chosen];

    /// <summary>How many lines there really are.</summary>
    public OwnKind Kind => Move.Matrix.OwnDirections().Kind;

    /// <summary>What the matrix makes of <see cref="V"/>.</summary>
    public Vector2D W => Move.Matrix * V;

    /// <summary>By what v is multiplied, if it stays on its line.</summary>
    public double? Factor => Move.Matrix.FactorOf(V);

    /// <summary>By how many degrees v swings round, more than 0 to the left.</summary>
    public double Swing => double.RadiansToDegrees(Math.Atan2(V.X * W.Y - V.Y * W.X, V.Dot(W)));

    /// <summary>Null as long as nobody has said anything.</summary>
    public bool? IsRight => Answer is null ? null : Answer == Kind;

    /// <summary>Another move. The lines, the answer and the hint of the last one are gone.</summary>
    public Hunt Choose(int move) => Begin(move, Solved);

    /// <summary>Another arrow. The plane goes back to rest. A line counts once, whichever of its arrows has found it.</summary>
    public Hunt Take(Vector2D v)
    {
        Hunt next = this with { V = v, IsMoved = false, IsNew = false };
        return next.Factor is null || Found.Any(found => new Matrix2D(found, v).IsFlat)
            ? next
            : (next with { Found = [.. Found, v], IsNew = true }).Tick();
    }

    /// <summary>An answer to the question how many lines there are. It can be changed at any time.</summary>
    public Hunt Say(OwnKind answer) => (this with { Answer = answer, IsMoved = false }).Tick();

    /// <summary>Moves the plane, or brings it back to rest.</summary>
    public Hunt Toggle() => this with { IsMoved = !IsMoved };

    /// <summary>Where both arrows end, and whether they lie on one line. After the move, what has become of the lines.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        if (IsMoved)
        {
            return
            [
                lang.Pick("The whole plane has moved.", "Die ganze Ebene hat sich bewegt."),
                Found.Count switch
                {
                    0 => lang.Pick("You have not found a line through 0 that kept its place.", "Du hast keine Gerade durch 0 gefunden, die ihren Platz behalten hat."),
                    1 => lang.Pick("The line that you have found is still where it was.", "Die Gerade, die du gefunden hast, ist noch da, wo sie war."),
                    _ => lang.Pick("The lines that you have found are still where they were.", "Die Geraden, die du gefunden hast, sind noch da, wo sie waren."),
                },
            ];
        }

        if (V == Vector2D.Zero)
        {
            return
            [
                lang.Pick("Now v has no length, and neither has w.", "Jetzt hat v keine Länge, und w auch nicht."),
                lang.Pick("Such an arrow lies on every line through 0, so it does not count.", "So ein Pfeil liegt auf jeder Geraden durch 0, also zählt er nicht."),
            ];
        }

        string ends = lang.Pick($"v leads to {Write.Place(lang, V)}, and w to {Write.Place(lang, W)}.", $"v führt zu {Write.Place(lang, V)} und w zu {Write.Place(lang, W)}.");
        if (Factor is not { } factor)
        {
            string degrees = $"{(Math.Abs(Swing - Math.Round(Swing)) < 1e-9 ? "" : lang.Pick("about ", "etwa "))}{lang.Format(Math.Abs(Swing), "0")}°";
            return
            [
                ends,
                Swing > 0
                    ? lang.Pick($"So v swings round by {degrees} to the left.", $"Also schwenkt v um {degrees} nach links herum.")
                    : lang.Pick($"So v swings round by {degrees} to the right.", $"Also schwenkt v um {degrees} nach rechts herum."),
            ];
        }

        string number = WriteFactor(lang, factor);
        return
        [
            ends,
            factor switch
            {
                1 => lang.Pick("w is the same arrow: factor 1.", "w ist derselbe Pfeil: Faktor 1."),
                -1 => lang.Pick($"w lies on the same line, but turned around: factor {number}.", $"w liegt auf derselben Geraden, aber umgedreht: Faktor {number}."),
                2 => lang.Pick("w lies on the same line and is twice as long: factor 2.", "w liegt auf derselben Geraden und ist doppelt so lang: Faktor 2."),
                _ => lang.Pick($"w lies on the same line and is half as long: factor {number}.", $"w liegt auf derselben Geraden und ist halb so lang: Faktor {number}."),
            },
            IsNew
                ? lang.Pick("Found: this line keeps its place!", "Gefunden: Diese Gerade behält ihren Platz!")
                : lang.Pick("You already have this line, with every arrow on it.", "Diese Gerade hast du schon, mit jedem Pfeil darauf."),
        ];
    }

    /// <summary>
    /// What there is to say about the answer. If it is wrong, how to look further. It follows from the answer, the move and the lines that have been
    /// found, so it never stays longer than it is true.
    /// </summary>
    public string Hint(Lang lang)
    {
        if (Answer is not { } answer)
        {
            return "";
        }

        if (answer == Kind)
        {
            return (Kind, Missing) switch
            {
                (OwnKind.None, _) => lang.Pick("Right: every arrow swings round by the same angle, so none can stay on its line.", "Stimmt: Jeder Pfeil schwenkt um denselben Winkel herum, also kann keiner auf seiner Geraden bleiben."),
                (OwnKind.Every, _) => lang.Pick("Right: wherever v points, w points in the same direction.", "Stimmt: Wohin v auch zeigt, w zeigt in dieselbe Richtung."),
                (OwnKind.One, 0) => lang.Pick("Right, there is only this one.", "Stimmt, es gibt nur diese eine."),
                (OwnKind.One, _) => lang.Pick("Right, there is one. Can you find it?", "Stimmt, es gibt eine. Findest du sie?"),
                (_, 0) => lang.Pick("Right, there are these two and no others.", "Stimmt, es gibt diese beiden und keine andere."),
                (_, 1) => lang.Pick("Right, there are two. Can you find the other one as well?", "Stimmt, es gibt zwei. Findest du die andere auch noch?"),
                _ => lang.Pick("Right, there are two. Can you find them?", "Stimmt, es gibt zwei. Findest du sie?"),
            };
        }

        if (answer == OwnKind.Every)
        {
            return Factor is null && V != Vector2D.Zero
                ? lang.Pick("Then v would never swing round. But look: right now it does.", "Dann würde v nie herumschwenken. Aber sieh hin: Gerade tut es das.")
                : lang.Pick("Then v would never swing round. Try some other directions.", "Dann würde v nie herumschwenken. Probier ein paar andere Richtungen aus.");
        }

        if (Found.Count > (int)answer)
        {
            return Found.Count == 1
                ? lang.Pick("But you have already found one.", "Aber eine hast du schon gefunden.")
                : lang.Pick($"But you have already found {Count(lang, Found.Count)}.", $"Aber du hast schon {Count(lang, Found.Count)} gefunden.");
        }

        return Kind switch
        {
            OwnKind.None => lang.Pick("Watch the angle: by how much does v swing round, wherever you drag it?", "Achte auf den Winkel: Um wie viel schwenkt v herum, egal, wohin du es ziehst?"),
            OwnKind.Every => lang.Pick("There are more. Is there any direction in which v swings round?", "Es gibt mehr. Gibt es überhaupt eine Richtung, in der v herumschwenkt?"),
            OwnKind.One when answer == OwnKind.Two => lang.Pick(
                "There are not so many. If v points up, its tip slides to the right, and if down, to the left. And in between?",
                "So viele nicht. Zeigt v nach oben, rutscht es nach rechts, zeigt es nach unten, nach links. Und dazwischen?"),
            _ when answer == OwnKind.None => lang.Pick(
                "There is at least one. Drag v halfway around 0: on the way, it passes every line once.",
                "Mindestens eine gibt es. Zieh v halb um 0 herum: Dabei kommt es an jeder Geraden einmal vorbei."),
            _ => lang.Pick(
                "There are more. Drag v halfway around 0: on the way, it passes every line once.",
                "Es gibt mehr. Zieh v halb um 0 herum: Dabei kommt es an jeder Geraden einmal vorbei."),
        };
    }

    /// <summary>Where the name of a line stands: near the edge, and at the end where neither v nor w is in the way.</summary>
    /// <param name="line">An arrow on the line.</param>
    public Vector2D NamePlace(Vector2D line)
    {
        // Upwards or to the right, as far as there is room for the name.
        Vector2D up = line is { Y: < 0 } or { X: < 0, Y: 0 } ? -line : line;
        Vector2D end = Math.Min(4.1 / Math.Abs(up.X), 2.1 / Math.Abs(up.Y)) * up;
        return Room(end) < 2.6 && Room(-end) > Room(end) ? -end : end;

        // Around v, there is a ring as well.
        double Room(Vector2D place) => Math.Min((W - place).Length, (V - place).Length - 0.5);
    }

    /// <summary>On which side of a line its name stands, seen along <paramref name="line"/>: above it, and on the right of an upright one.</summary>
    public static LabelAt SideOf(Vector2D line) => line.X > 0 || line is { X: 0, Y: < 0 } ? LabelAt.Left : LabelAt.Right;

    /// <summary>What stands beside a line: "times 2". Lines with the same factor share one name at the newest of them, or there would be too many.</summary>
    public string NameOf(Lang lang, int found)
    {
        double? factor = Move.Matrix.FactorOf(Found[found]);
        return factor is { } number && !Found.Skip(found + 1).Any(newer => Move.Matrix.FactorOf(newer) == factor)
            ? lang.Pick($"times {WriteFactor(lang, number)}", $"mal {WriteFactor(lang, number)}")
            : "";
    }

    private static string WriteFactor(Lang lang, double factor) => factor == 0.5 ? "½" : Write.Number(lang, factor);

    private static string Count(Lang lang, int count) => count == 2 ? lang.Pick("two", "zwei") : lang.Count(count);

    private static Hunt Begin(int move, IReadOnlyList<int> solved) => new Hunt(move, s_start, [], false, null, false, solved).Take(s_start);

    // How many lines the visitor still has to find. If it is every one, nobody has to find them all.
    private int Missing => Kind == OwnKind.Every ? 0 : (int)Kind - Found.Count;

    private Hunt Tick() => IsRight == true && Missing == 0 && !Solved.Contains(Chosen) ? this with { Solved = [.. Solved, Chosen] } : this;
}
