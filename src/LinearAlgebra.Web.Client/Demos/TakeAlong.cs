using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>The rules of the experiment "Take the plane along": two unit arrows that the visitor takes by their tips, and the whole plane follows.</summary>
/// <param name="Matrix">Where the two arrows end.</param>
public sealed record TakeAlong(Matrix2D Matrix)
{
    /// <summary>With halves, every number is exact, and it is easy to hit a flat plane by hand.</summary>
    public const double Snap = 0.5;

    public static readonly Area Area = new(-4, -3, 4, 3);

    /// <summary>The same limits for the rings and the fields.</summary>
    public static readonly Area Reach = new(-3, -2.5, 3, 2.5);

    public static readonly TakeAlong Beginning = new(Matrix2D.Resting);

    /// <summary>Where both arrows end, and one sentence more if the plane is at rest or flat.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        (string a, string b) = (Write.PlaceOrZero(lang, Matrix.First), Write.PlaceOrZero(lang, Matrix.Second));
        string ends = lang.Pick($"The arrow a ends at {a}, and the arrow b at {b}.", $"Der Pfeil a endet bei {a}, der Pfeil b bei {b}.");
        return Matrix == Matrix2D.Resting ? [ends, lang.Pick("The plane is at rest.", "Die Ebene ist in Ruhe.")]
            : Matrix == default ? [ends, lang.Pick("The plane is flat: everything has ended up at 0.", "Die Ebene ist flach: Alles ist bei 0 gelandet.")]
            : Matrix.IsFlat ? [ends, lang.Pick("The plane is flat: everything lies on one line.", "Die Ebene ist flach: Alles liegt auf einer Geraden.")]
            : [ends];
    }
}
