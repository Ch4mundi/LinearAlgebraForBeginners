using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Where did it come from?": the plane has been moved, and the visitor asks a place where it was before. The answer is
/// its address in the moved grid. The answers for (1, 0) and (0, 1) are the two columns of the way back.
/// </summary>
/// <param name="Place">The place that the visitor asks, where it is after the move.</param>
/// <param name="IsFlat">Whether the plane has been made flat. Then no place has exactly one answer.</param>
/// <param name="IsBack">Whether the plane has gone back to rest.</param>
/// <param name="HasFirst">Whether the visitor has already asked (1, 0) on the plane that is not flat.</param>
/// <param name="HasSecond">The same for (0, 1).</param>
public sealed record CameFrom(Vector2D Place, bool IsFlat = false, bool IsBack = false, bool HasFirst = false, bool HasSecond = false)
{
    /// <summary>With halves, some origins would need three decimals.</summary>
    public const double Snap = 1;

    public static readonly Area Area = new(-4, -3, 4, 3);

    /// <summary>Whatever lies in here has come from somewhere between −2.5 and 2.5, and between −2.25 and 2.25.</summary>
    public static readonly Area Limits = new(-3, -2, 3, 2);

    /// <summary>The example of the text. Its determinant is 2: with 1, nobody would notice a way back that forgets to divide.</summary>
    public static readonly Matrix2D Slanted = new(new Vector2D(1.5, 0.5), new Vector2D(-1, 1));

    /// <summary>Both arrows on one line.</summary>
    public static readonly Matrix2D Flat = new(new Vector2D(1, 0.5), new Vector2D(2, 1));

    public static readonly CameFrom Beginning = new(new Vector2D(2, 2));

    /// <summary>What has happened to the plane.</summary>
    public Matrix2D Matrix => IsFlat ? Flat : Slanted;

    /// <summary>All places from which this one can have come: one, none, or endlessly many.</summary>
    public Mix Origins => Mix.To(Place, Matrix.First, Matrix.Second);

    /// <summary>The place from which it has come, if there is only one.</summary>
    public Vector2D? Origin => Origins is { Kind: SolutionKind.One, Examples: [var (ofA, ofB)] } ? new Vector2D(ofA, ofB) : null;

    /// <summary>
    /// Two of endlessly many origins that lie in the picture: one with nothing of b, and one with nothing of a. For 0 that would be the same one, so there
    /// it is another one. Empty if there is no origin or only one.
    /// </summary>
    public IReadOnlyList<Vector2D> Examples
    {
        get
        {
            if (Origins.Kind != SolutionKind.Endless)
            {
                return [];
            }

            double share = Place.X / Flat.First.X; // of a. The arrow b is twice as long
            return share == 0 ? [Vector2D.Zero, AlongOrigins] : [new Vector2D(share, 0), new Vector2D(0, share / 2)];
        }
    }

    /// <summary>
    /// Whether the ring or the white dot needs the room beyond the point of an arrow, on the moved plane or at rest. Then its name has to stand elsewhere, during
    /// the whole movement, so that it does not jump on the way.
    /// </summary>
    /// <param name="atRest">The arrow at rest.</param>
    public bool IsPointCrowded(Vector2D atRest)
    {
        if (Origin is not { } origin)
        {
            return false;
        }

        // Even on a phone, a name is no farther away from the point than this, in squares, and no larger.
        const double Distance = 0.6;
        return IsNear(Matrix * atRest, Place) || IsNear(Matrix * atRest, origin) || IsNear(atRest, origin);

        static bool IsNear(Vector2D point, Vector2D place) => (point + Distance / point.Length * point - place).Length < Distance;
    }

    /// <summary>In this direction lie all origins of a place on the flat plane: 2 less of a, and 1 more of b, lead to the same place.</summary>
    public static readonly Vector2D AlongOrigins = new(-2, 1);

    /// <summary>Asks another place. That is only possible as long as the plane is not back at rest.</summary>
    public CameFrom Ask(Vector2D place) => this with
    {
        Place = place,
        HasFirst = HasFirst || (!IsFlat && place == Matrix2D.Resting.First),
        HasSecond = HasSecond || (!IsFlat && place == Matrix2D.Resting.Second),
    };

    /// <summary>The other plane, which has just been moved. What has been found stays.</summary>
    public CameFrom Choose(bool isFlat) => (this with { IsFlat = isFlat, IsBack = false }).Ask(Place);

    /// <summary>Takes the plane back to rest, or moves it again. A flat plane stays as it is.</summary>
    public CameFrom Toggle() => IsFlat ? this : this with { IsBack = !IsBack };

    /// <summary>The first column of the way back, if the visitor has found it. On the flat plane there is nothing to find.</summary>
    public Vector2D? First => HasFirst && !IsFlat ? (this with { Place = Matrix2D.Resting.First }).Origin : null;

    /// <summary>The second column.</summary>
    public Vector2D? Second => HasSecond && !IsFlat ? (this with { Place = Matrix2D.Resting.Second }).Origin : null;

    /// <summary>Where the place has come from, and how one can tell.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        string place = Write.PlaceOrZero(lang, Place);
        if (Origin is { } origin)
        {
            string from = Write.PlaceOrZero(lang, origin);
            if (IsBack)
            {
                return
                [
                    lang.Pick("The plane is back at rest.", "Die Ebene ist wieder in Ruhe."),
                    lang.Pick($"The place that was at {place} has gone back to {from}.", $"Der Ort, der bei {place} war, ist wieder bei {from}."),
                ];
            }

            return
            [
                lang.Pick($"The address of {place} in the moved grid is {Write.Mix(lang, origin.X, origin.Y)}.", $"Die Adresse von {place} im bewegten Gitter ist {Write.Mix(lang, origin.X, origin.Y)}."),
                Place == Vector2D.Zero ? lang.Pick("So 0 has stayed where it was.", "0 ist also geblieben, wo es war.")
                    : lang.Pick($"So this place came from {from}.", $"Dieser Ort kommt also von {from}."),
                .. Place == Matrix2D.Resting.First ? new[] { lang.Pick("That is the first column of the way back.", "Das ist die erste Spalte des Wegs zurück.") }
                    : Place == Matrix2D.Resting.Second ? [lang.Pick("That is the second column of the way back.", "Das ist die zweite Spalte des Wegs zurück.")]
                    : [],
            ];
        }

        return Examples is [var one, var other]
            ?
            [
                lang.Pick($"Endlessly many places have ended at {place}: all those on the white line.", $"Bei {place} sind unendlich viele Orte gelandet: alle auf der weißen Linie."),
                lang.Pick($"Two of them are {Write.PlaceOrZero(lang, one)} and {Write.PlaceOrZero(lang, other)}.", $"Zwei davon sind {Write.PlaceOrZero(lang, one)} und {Write.PlaceOrZero(lang, other)}."),
            ]
            :
            [
                lang.Pick($"No place has ended at {place}.", $"Bei {place} ist kein Ort gelandet."),
                lang.Pick("The whole plane lies on one line now.", "Die ganze Ebene liegt jetzt auf einer Geraden."),
            ];
    }

    /// <summary>Why the ring does not move, as long as the plane is back at rest.</summary>
    public string Hint(Lang lang) => IsBack
        ? lang.Pick("Press “Move”, and you can drag the ring again.", "Drück auf „Bewegen“, dann kannst du den Ring wieder ziehen.")
        : "";

    /// <summary>What is said to somebody who wants to take the flat plane back.</summary>
    public static string NoWayBack(Lang lang) => lang.Pick(
        "There is no way back: endlessly many places lie on each other, and nobody can tell them apart.",
        "Es gibt keinen Weg zurück: Unendlich viele Orte liegen aufeinander, und niemand kann sie unterscheiden.");
}
