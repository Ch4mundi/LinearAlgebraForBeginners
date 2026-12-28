using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "The same arrow somewhere else": one arrow that may stand anywhere, as long as both of its ends stay in
/// the part of the plane that can always be seen.
/// </summary>
/// <param name="From">Where it begins, always at a multiple of <see cref="Snap"/>.</param>
/// <param name="Way">The arrow itself: its two numbers.</param>
public sealed record OneArrow(Vector2D From, Vector2D Way)
{
    /// <summary>The rings stop at halves, so every number on the page is exact.</summary>
    public const double Snap = 0.5;

    /// <summary>What can always be seen.</summary>
    public static readonly Area Area = new(-4, -3, 4, 3);

    /// <summary>What the visitor finds at first. It begins somewhere else than at 0 on purpose.</summary>
    public static readonly OneArrow Beginning = new(new Vector2D(-2, 1), new Vector2D(3, -2));

    /// <summary>The places to which the buttons bring its beginning. The arrows that the text asks for fit everywhere there.</summary>
    public static readonly IReadOnlyList<Vector2D> Places = [Vector2D.Zero, new(-1, 2), new(1, -1)];

    /// <summary>Where it ends.</summary>
    public Vector2D To => From + Way;

    /// <summary>The numbers that can be typed: with others, the end would leave the picture.</summary>
    public Area WaysFromHere => new(Area.XMin - From.X, Area.YMin - From.Y, Area.XMax - From.X, Area.YMax - From.Y);

    /// <summary>Whether the arrow fits into the picture if it begins there.</summary>
    public bool FitsFrom(Vector2D place) => IsInside(place) && IsInside(place + Way);

    /// <summary>The same arrow somewhere else. If one of its ends would leave the picture, it goes as near to that place as it can.</summary>
    public OneArrow BeginAt(Vector2D place)
    {
        var room = new Area(
            Area.XMin - Math.Min(0, Way.X), Area.YMin - Math.Min(0, Way.Y),
            Area.XMax - Math.Max(0, Way.X), Area.YMax - Math.Max(0, Way.Y));
        return this with { From = Track.Free(Snap, room).Nearest(place, Area) };
    }

    /// <summary>Another arrow that begins at the same place.</summary>
    public OneArrow EndAt(Vector2D place) => this with { Way = Track.Free(Snap, Area).Nearest(place, Area) - From };

    /// <summary>What happens, in one sentence.</summary>
    public string Sentence(Lang lang)
    {
        if (Way == Vector2D.Zero)
        {
            return lang.Pick("The arrow has no length: you stay where you are.", "Der Pfeil hat keine Länge: Du bleibst, wo du bist.");
        }

        (string from, string steps, string to) = (Write.PlaceOrZero(lang, From), Write.Steps(lang, Way), Write.PlaceOrZero(lang, To));
        return lang.Pick(
            $"From {from}, you go {steps}, and you arrive at {to}.",
            $"Von {from} aus gehst du {steps} und kommst bei {to} an.");
    }

    private static bool IsInside(Vector2D place) =>
        place.X >= Area.XMin && place.X <= Area.XMax && place.Y >= Area.YMin && place.Y <= Area.YMax;
}
