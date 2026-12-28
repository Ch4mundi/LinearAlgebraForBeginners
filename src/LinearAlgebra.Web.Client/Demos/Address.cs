using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>The grids of the experiment "One place, three addresses".</summary>
public enum Streets
{
    /// <summary>One step to the right and one step up, as on squared paper.</summary>
    Usual,

    /// <summary>The two arrows of the first experiment.</summary>
    Slanted,

    /// <summary>Twice as far to the right, and half as far up.</summary>
    Stretched,
}

/// <summary>
/// The rules of the experiment "One place, three addresses": a place, and how much of the two arrows of a grid leads there. Another grid
/// gives it another address, but does not move it.
/// </summary>
/// <param name="Place">The place.</param>
/// <param name="Streets">The grid.</param>
public sealed record Address(Vector2D Place, Streets Streets)
{
    public const double Snap = 0.5;

    public static readonly Area Area = new(-4, -3, 4, 3);

    /// <summary>Here, all three addresses are exact and different from each other.</summary>
    public static readonly Address Beginning = new(new Vector2D(2.5, 2), Streets.Usual);

    /// <summary>The two arrows of the grid, as the columns of a matrix.</summary>
    public Matrix2D Arrows => Streets switch
    {
        Streets.Slanted => new Matrix2D(new Vector2D(2, 1), new Vector2D(-1, 1)),
        Streets.Stretched => Matrix2D.Stretch(2, 0.5),
        _ => Matrix2D.Resting,
    };

    /// <summary>How much of both arrows leads to the place.</summary>
    public Amounts Amounts => AmountsIn(Arrows);

    /// <summary>The same for a grid that is on its way from one to another. None of them is flat, so there is always exactly one mix.</summary>
    public Amounts AmountsIn(Matrix2D arrows) => Mix.To(Place, arrows.First, arrows.Second).Examples[0];

    /// <summary>The place and its address: two sentences, and a third one for the usual grid.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        string address = Write.Mix(lang, Amounts.OfA, Amounts.OfB);
        string[] sentences =
        [
            lang.Pick($"The ring is at the place {Write.Place(lang, Place)}.", $"Der Ring ist am Ort {Write.Place(lang, Place)}."),
            lang.Pick($"Its address in this grid: {address}.", $"Seine Adresse in diesem Gitter: {address}."),
        ];
        return Streets != Streets.Usual ? sentences
            : [.. sentences, lang.Pick("These are the two numbers of the place itself.", "Das sind die beiden Zahlen des Ortes selbst.")];
    }
}
