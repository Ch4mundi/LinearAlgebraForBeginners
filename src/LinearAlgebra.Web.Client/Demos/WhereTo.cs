using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Where does this place go?": the visitor chooses a place while the plane is at rest, and one matrix takes it
/// away. Its address stays the same: as many times a and as many times b as it was steps to the right and up.
/// </summary>
/// <param name="Place">The place at rest. Its two numbers are its address.</param>
/// <param name="IsMoved">Whether the plane has made its move.</param>
/// <param name="IsGoalReached">Whether some place has already ended at the goal.</param>
public sealed record WhereTo(Vector2D Place, bool IsMoved = false, bool IsGoalReached = false)
{
    public const double Snap = 1;

    /// <summary>A little more than the places need, so that a ring at the edge is not cut off, and above it is room for the word "goal".</summary>
    public static readonly Area Area = new(-4.5, -3.5, 4.5, 4.2);

    public static readonly Area Limits = new(-2, -2, 2, 2);

    /// <summary>The matrix of the start page.</summary>
    public static readonly Matrix2D Matrix = new(new Vector2D(1.5, 0.5), new Vector2D(-0.5, 1));

    /// <summary>Only one of the places ends here.</summary>
    public static readonly Vector2D Goal = new(2, 3);

    public static readonly WhereTo Beginning = new(new Vector2D(2, 1));

    /// <summary>Where the matrix takes the place.</summary>
    public Vector2D End => Matrix * Place;

    /// <summary>Moves the plane, or brings it back to rest.</summary>
    public WhereTo Toggle() => IsMoved ? this with { IsMoved = false } : this with { IsMoved = true, IsGoalReached = IsGoalReached || End == Goal };

    /// <summary>The place and its address, or how to calculate where it has gone.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        (string place, string end, string address) = (Write.PlaceOrZero(lang, Place), Write.Place(lang, End), Write.Mix(lang, Place.X, Place.Y));
        if (!IsMoved)
        {
            return
            [
                lang.Pick($"The ring is at the place {Write.Place(lang, Place)}.", $"Der Ring ist am Ort {Write.Place(lang, Place)}."),
                lang.Pick($"Its address is {address}.", $"Seine Adresse ist {address}."),
                lang.Pick("Where will it go?", "Wo wird er landen?"),
            ];
        }

        return
        [
            $"{lang.Pick("To the right:", "Nach rechts:")} {Write.Products(lang, (Place.X, Matrix.First.X), (Place.Y, Matrix.Second.X))}.",
            $"{lang.Pick("Up:", "Nach oben:")} {Write.Products(lang, (Place.X, Matrix.First.Y), (Place.Y, Matrix.Second.Y))}.",
            End == Place ? lang.Pick("So 0 stays where it is.", "Also bleibt 0, wo es ist.")
                : End == Goal ? lang.Pick($"So {place} goes to {end}, and that is the goal.", $"Also landet {place} bei {end}, und das ist das Ziel.")
                : lang.Pick($"So {place} goes to {end}.", $"Also landet {place} bei {end}."),
        ];
    }

    /// <summary>Why the ring does not move, as long as the plane has moved.</summary>
    public string Hint(Lang lang) => IsMoved
        ? lang.Pick("Press “Back”, and you can drag the ring again.", "Drück auf „Zurück“, dann kannst du den Ring wieder ziehen.")
        : "";
}
