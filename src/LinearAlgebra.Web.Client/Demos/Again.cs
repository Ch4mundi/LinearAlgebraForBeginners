using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "The same move again and again": a matrix changes the arrow v, then what has become of it, and so on. Nearly every
/// arrow ends up beside the line with the larger factor, because its part along this line grows while the other part shrinks.
/// </summary>
/// <param name="Start">The arrow v in the hand of the visitor.</param>
/// <param name="Times">How often the matrix has changed it.</param>
/// <param name="AreParts">Whether the two parts along the lines are shown.</param>
public sealed record Again(Vector2D Start, int Times, bool AreParts)
{
    /// <summary>Along the first of these lines, arrows become 1.5 times as long, and along the second one half as long.</summary>
    public static readonly Matrix2D Matrix = new(new Vector2D(1, 0.5), new Vector2D(0.5, 1));

    /// <summary>An arrow on the line with the factor 1.5.</summary>
    public static readonly Vector2D Growing = new(1, 1);

    /// <summary>An arrow on the line with the factor ½.</summary>
    public static readonly Vector2D Shrinking = new(1, -1);

    public const double Snap = 0.5;

    /// <summary>After that, there is nothing new to see.</summary>
    public const int Most = 6;

    public static readonly Area Area = new(-4.6, -3.9, 4.6, 3.9);

    public static readonly Area Limits = new(-1, -1, 1, 1);

    public static readonly Again Beginning = new(new Vector2D(1, -0.5), 0, false);

    /// <summary>What has become of v. Halves and quarters are exact in doubles, so nothing has to be rounded here.</summary>
    public Vector2D End => EndAfter(Times);

    /// <summary>False if the next arrow would not fit into the picture, or if there is nothing new to see.</summary>
    public bool CanGoOn => Start != Vector2D.Zero && Times < Most && Fits(EndAfter(Times + 1));

    /// <summary>The part of <see cref="End"/> along the line with the factor 1.5. The rest is the part along the other line.</summary>
    public Vector2D GrowingPart => PartAlongGrowing(End);

    public Vector2D ShrinkingPart => End - GrowingPart;

    /// <summary>The angle between the arrow and the line with the factor 1.5, in degrees: from 0 to 90.</summary>
    public double Beside => double.RadiansToDegrees(Math.Atan2(ShrinkingPart.Length, GrowingPart.Length));

    /// <summary>The part along the line with the factor 1.5 for any arrow, also for one that is on its way.</summary>
    public static Vector2D PartAlongGrowing(Vector2D arrow) => (arrow.X + arrow.Y) / 2 * Growing;

    /// <summary>What becomes of v after so many moves.</summary>
    public Vector2D EndAfter(int times)
    {
        Vector2D end = Start;
        for (int i = 0; i < times; i++)
        {
            end = Matrix * end;
        }

        return end;
    }

    /// <summary>Another arrow. That begins again.</summary>
    public Again Take(Vector2D start) => this with { Start = start, Times = 0 };

    /// <summary>The same move once more, if it can go on.</summary>
    public Again Once() => CanGoOn ? this with { Times = Times + 1 } : this;

    /// <summary>With the same arrow v, and the parts are shown or not as before.</summary>
    public Again BeginAgain() => this with { Times = 0 };

    public Again ToggleParts() => this with { AreParts = !AreParts };

    /// <summary>Where the arrow ends, how close it is to the line with the factor 1.5, and why.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        if (Start == Vector2D.Zero)
        {
            return
            [
                lang.Pick("Now v has no length.", "Jetzt hat v keine Länge."),
                lang.Pick("0 keeps its place in every move, so nothing happens here.", "0 behält bei jeder Bewegung seinen Platz, also passiert hier nichts."),
            ];
        }

        (string growing, string shrinking) = (Line(lang, lang.Pick("times 1.5", "mal 1,5")), Line(lang, lang.Pick("times ½", "mal ½")));
        bool isGrowing = ShrinkingPart == Vector2D.Zero;
        bool isShrinking = GrowingPart == Vector2D.Zero;
        string angle = lang.Pick($"Angle to {growing}: {Angle(lang)}.", $"Winkel zur{growing[3..]}: {Angle(lang)}.");
        if (Times == 0)
        {
            string start = lang.Pick($"v leads to {Write.Place(lang, Start)}", $"v führt zu {Write.Place(lang, Start)}");
            return (isGrowing || isShrinking, AreParts) switch
            {
                (false, false) => [$"{start}.", angle],
                (false, true) => [$"{start}.", angle, lang.Pick("v is made of two parts, one along each line.", "v besteht aus zwei Teilen, einem entlang jeder Geraden.")],
                (true, false) => [lang.Pick($"{start} and lies on {(isGrowing ? growing : shrinking)}.", $"{start} und liegt auf {(isGrowing ? growing : shrinking)}.")],
                _ =>
                [
                    lang.Pick($"{start} and lies on {(isGrowing ? growing : shrinking)}.", $"{start} und liegt auf {(isGrowing ? growing : shrinking)}."),
                    lang.Pick("So it has no part along the other line.", "Also hat v keinen Teil entlang der anderen Geraden."),
                ],
            };
        }

        string end = lang.Pick(
            $"After {Times}\u00A0{(Times == 1 ? "move" : "moves")}, w leads to {About(lang)}{Write.Place(lang, End)}.",
            $"Nach {Times}\u00A0{(Times == 1 ? "Bewegung" : "Bewegungen")} führt w zu {About(lang)}{Write.Place(lang, End)}.");
        if (isGrowing)
        {
            return [end, lang.Pick($"It stays on {growing} and gets longer each time.", $"Es bleibt auf {growing} und wird jedes Mal länger.")];
        }

        if (isShrinking)
        {
            return
            [
                end,
                lang.Pick($"It stays on {shrinking} and only gets shorter.", $"Es bleibt auf {shrinking} und wird nur kürzer."),
                lang.Pick("v had no part along the other line, so nothing grows.", "v hatte keinen Teil entlang der anderen Geraden, also wächst nichts."),
            ];
        }

        return !CanGoOn ? [end, angle, lang.Pick("Hardly anything is left of the part along the other line.", "Vom Teil entlang der anderen Geraden ist kaum noch etwas da.")]
            : AreParts ? [end, angle, lang.Pick("Each move makes one part 1.5 times as long and the other half as long.", "Jede Bewegung macht einen Teil 1,5\u2011mal so lang und den anderen halb so lang.")]
            : [end, angle];
    }

    /// <summary>Why the button cannot be pressed any more. Empty as long as it can, and without a length the sentence says it.</summary>
    public string Hint(Lang lang) =>
        CanGoOn || Start == Vector2D.Zero ? ""
        : Times == Most ? lang.Pick("Six moves are enough to see it.", "Sechs Bewegungen genügen, um es zu sehen.")
        : lang.Pick("The next arrow does not fit into the picture.", "Der nächste Pfeil passt nicht mehr ins Bild.");

    /// <summary>Where the name of a line stands: with room for it on the narrowest phone, and for the line with the factor 1.5 at the end that the arrow does not go to.</summary>
    public Vector2D NamePlace(Vector2D line) => line == Growing ? (GrowingPart.X > 0 ? -1.7 : 1.7) * Growing : 1.7 * Shrinking;

    /// <summary>On which side of a line its name stands: always on the one that is farther away from the upright axis, where there is room.</summary>
    public LabelAt SideOf(Vector2D line) => line == Growing && GrowingPart.X <= 0 ? LabelAt.Right : LabelAt.Left;

    // By the name that stands beside it on the plane.
    private static string Line(Lang lang, string name) => lang.Pick($"the line “{name.Replace(' ', '\u00A0')}”", $"der Geraden „{name.Replace(' ', '\u00A0')}“");

    // Whole degrees are enough. Those that are left at the end are less than one.
    private string Angle(Lang lang) =>
        Beside < 1 ? lang.Pick("less than 1°", "weniger als 1°")
        : $"{(Math.Abs(Beside - Math.Round(Beside)) < 1e-9 ? "" : lang.Pick("about ", "etwa "))}{lang.Format(Beside, "0")}°";

    private string About(Lang lang) => End == new Vector2D(Math.Round(End.X, 2), Math.Round(End.Y, 2)) ? "" : lang.Pick("about ", "etwa ");

    private static bool Fits(Vector2D end) => Math.Abs(end.X) <= 4 && Math.Abs(end.Y) <= 3.5;
}
