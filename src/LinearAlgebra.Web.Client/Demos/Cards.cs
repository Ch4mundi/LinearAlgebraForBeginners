using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Slide the cards": a pile of cards lies on the arrow a, and the arrow b leads to its top. Whoever pushes b along a
/// slides the cards over each other. The height of the pile stays the same, and with it the area.
/// </summary>
/// <param name="Tenths">How far b has been pushed: so many tenths of a. A whole number, so that no error adds up.</param>
public sealed record Cards(int Tenths)
{
    public const int Least = -10;
    public const int Most = 5;

    /// <summary>So thick that each of them can be seen on a phone.</summary>
    public const int Count = 8;

    public static readonly Area Area = new(-2, -0.45, 4.4, 4.35);

    /// <summary>The lowest edge of the pile. Its length is exactly 2.5.</summary>
    public static readonly Vector2D A = new(2, 1.5);

    /// <summary>At a right angle to a, and as long as a: its two numbers exchanged, and one sign changed. A quarter turn to the left.</summary>
    public static readonly Vector2D Upright = new(-A.Y, A.X);

    public static readonly Cards Beginning = new(0);

    /// <summary>How far b has been pushed, as a multiple of a.</summary>
    public double Push => Tenths / 10.0;

    /// <summary>The arrow to the top of the pile: (1, 2) and as much of a as it has been pushed. One division only, so that −0.6 is −0.6.</summary>
    public Vector2D B => new((10 + 2 * Tenths) / 10.0, (40 + 3 * Tenths) / 20.0);

    /// <summary>The shadow of b on the dashed arrow. It always begins at 0.</summary>
    public Vector2D Shadow => B.ShadowOn(Upright)!.Value;

    public static double Base => A.Length;

    public double Height => Shadow.Length;

    /// <summary>b stands at a right angle to a.</summary>
    public bool IsRectangle => Math.Abs(A.Dot(B)) < 1e-9;

    /// <summary>The name of the height stands on the side where the pile is not. If the pile leans to the left, there is only room above.</summary>
    public LabelAt HeightAt => A.Dot(B) < -1e-9 ? LabelAt.Beyond : LabelAt.Left;

    /// <summary>
    /// The outline of all cards together. Every card is a rectangle and stays one, so the sides have steps. What sticks out on one side is missing on
    /// the other: all cards together are exactly as large as the shape between the two arrows, however many there are.
    /// </summary>
    public Vector2D[] Pile
    {
        get
        {
            var left = new List<Vector2D>();
            for (int i = 0; i < Count; i++)
            {
                (Vector2D from, Vector2D to) = Edge(i);
                left.AddRange([from, to]);
            }

            return [.. left, .. Enumerable.Reverse(left).Select(corner => corner + A)];
        }
    }

    /// <summary>The left edge of a card, from the bottom to the top. The right one is a further on.</summary>
    /// <param name="card">Its number from the bottom, from 0.</param>
    public (Vector2D From, Vector2D To) Edge(int card)
    {
        Vector2D aside = B - Shadow; // how far the top card has slid along a
        Vector2D from = (card + 0.5) / Count * aside + (double)card / Count * Shadow;
        return (from, from + 1.0 / Count * Shadow);
    }

    /// <summary>Base times height, and the dot product that gives the same.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        string area = Write.Products(lang, (Base, Height));
        return
        [
            lang.Pick(
                $"The base is {Write.Number(lang, Base)} long and the height {Write.Number(lang, Height)}. Area: {area}.",
                $"Die Grundseite ist {Write.Number(lang, Base)} lang und die Höhe {Write.Number(lang, Height)}. Fläche: {area}."),
            .. IsRectangle ? new[] { lang.Pick("Now it is a rectangle.", "Jetzt ist es ein Rechteck.") } : [],
            $"{lang.Pick("Dot product of the dashed arrow and b:", "Skalarprodukt aus dem gestrichelten Pfeil und b:")} {Write.Products(lang, (Upright.X, B.X), (Upright.Y, B.Y))}.",
        ];
    }
}
