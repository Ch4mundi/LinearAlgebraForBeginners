using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Two moves become one": the visitor drags the two arrows of the first move, A, and chooses the second one, B.
/// Letting B act on both columns of A gives the matrix of both together.
/// </summary>
/// <param name="First">The first move, A.</param>
/// <param name="Then">The second move, B.</param>
/// <param name="Column">The arrow whose calculation is shown: 0 for a, 1 for b.</param>
public sealed record BothInOne(Matrix2D First, Move Then, int Column)
{
    /// <summary>With halves, every number is exact, and for every second move there is a first one that it undoes.</summary>
    public const double Snap = 0.5;

    /// <summary>Whatever the second move is, both arrows still end between −4 and 4, and between −3.5 and 3.5.</summary>
    public static readonly Area Reach = new(-2, -1.5, 2, 1.5);

    /// <summary>Not larger than it has to be, because four names need room on a phone.</summary>
    public static readonly Area Area = new(-4.5, -3.75, 4.5, 3.75);

    /// <summary>The example of the text: first slant, then turn. The arrow b is moved by both.</summary>
    public static readonly BothInOne Beginning = new(Moves.Slant.Matrix, Moves.Turn, Column: 1);

    /// <summary>B · A, both moves as one.</summary>
    public Matrix2D Both => Then.Matrix * First;

    /// <summary>The second move has undone the first one.</summary>
    public bool IsBackAtRest => Both == Matrix2D.Resting; // all numbers are halves, so this is exact

    /// <summary>Another end for one arrow of the first move. Its calculation is the one to look at now.</summary>
    public BothInOne Drag(int column, Vector2D tip) => this with { First = column == 0 ? First with { First = tip } : First with { Second = tip }, Column = column };

    /// <summary>
    /// The arrows from 0, with their names: a and b after the first move, and B·a and B·b after both. They have to be drawn in this order,
    /// see <see cref="NamedArrow"/>.
    /// </summary>
    /// <param name="both">Where the drawing is at the moment. At the end, this is <see cref="Both"/>.</param>
    public NamedArrow[] Arrows(Matrix2D both) =>
    [
        // Without spaces around the dot: on a phone, four names have to find a place beside their arrows.
        new("B·a", both.First, Colour.First), new("B·b", both.Second, Colour.Second),
        new("a", First.First, Colour.First, IsFaint: true), new("b", First.Second, Colour.Second, IsFaint: true),
    ];

    /// <summary>How to calculate where the chosen arrow ends, and one sentence more if everything is back at rest.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        (string name, Vector2D arrow, Matrix2D then) = (Column == 0 ? "a" : "b", Column == 0 ? First.First : First.Second, Then.Matrix);
        (string x, string y) = (Write.Part(lang, arrow.X, isFirst: true), Write.Part(lang, arrow.Y));
        return
        [
            lang.Pick($"B takes {name} to {x}\u00A0·\u00A0first\u00A0column + {y}\u00A0·\u00A0second\u00A0column.", $"B bringt {name} zu {x}\u00A0·\u00A0erste\u00A0Spalte + {y}\u00A0·\u00A0zweite\u00A0Spalte."),
            $"{lang.Pick("To the right:", "Nach rechts:")} {Write.Products(lang, (arrow.X, then.First.X), (arrow.Y, then.Second.X))}.",
            $"{lang.Pick("Up:", "Nach oben:")} {Write.Products(lang, (arrow.X, then.First.Y), (arrow.Y, then.Second.Y))}.",
            .. IsBackAtRest
                ? new[] { lang.Pick("Everything is back at rest: B has undone A.", "Alles ist wieder in Ruhe: B hat A rückgängig gemacht.") }
                : [],
        ];
    }
}
