using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "One after the other": from 0 along one arrow, and from there along the other one. Their limits are so
/// narrow that every end can be seen, in both orders.
/// </summary>
/// <param name="A">The first arrow.</param>
/// <param name="B">The second arrow.</param>
/// <param name="IsBFirst">In which order they are walked. That changes the way, but not its end.</param>
public sealed record Walk(Vector2D A, Vector2D B, bool IsBFirst = false)
{
    public const double Snap = 0.5;

    /// <summary>What can always be seen: as far as both arrows lead together.</summary>
    public static readonly Area Area = new(-5, -4, 5, 4);

    public static readonly Area LimitsOfA = new(-2, -2, 2, 2);

    public static readonly Area LimitsOfB = new(-3, -2, 3, 2);

    /// <summary>Where the visitor should get to. With <see cref="A"/> as it is at the beginning, exactly one B leads there.</summary>
    public static readonly Vector2D Goal = new(-1, 3);

    public static readonly Walk Beginning = new(new Vector2D(2, 1), new Vector2D(1, -2));

    /// <summary>An arrow on the plane. The other way round is drawn faint and has no names.</summary>
    public readonly record struct Piece(string Name, Vector2D From, Vector2D To, Colour Colour, string Label = "", LabelAt LabelAt = LabelAt.Beyond, bool IsFaint = false);

    /// <summary>Where the way ends.</summary>
    public Vector2D End => A + B;

    /// <summary>Where the first of the two arrows ends and the other one begins.</summary>
    public Vector2D Corner => IsBFirst ? B : A;

    /// <summary>Where A begins.</summary>
    public Vector2D StartOfA => IsBFirst ? B : Vector2D.Zero;

    /// <summary>Where B begins.</summary>
    public Vector2D StartOfB => IsBFirst ? Vector2D.Zero : A;

    // Typed numbers can have two decimals, and the sum of such numbers may be off by a tiny bit.
    public bool IsAtGoal => IsSame(End, Goal);

    /// <summary>B is A turned around, so the way leads back to its beginning.</summary>
    public bool IsBack => IsSame(End, Vector2D.Zero);

    /// <summary>The end of A has been dragged to a place. A goes along with it as far as it may.</summary>
    public Walk EndAAt(Vector2D place) => this with { A = Track.Free(Snap, LimitsOfA).Nearest(place - StartOfA, LimitsOfA) };

    /// <summary>The end of B has been dragged to a place. B goes along with it as far as it may.</summary>
    public Walk EndBAt(Vector2D place) => this with { B = Track.Free(Snap, LimitsOfB).Nearest(place - StartOfB, LimitsOfB) };

    /// <summary>Where somebody is who has walked this share of the way.</summary>
    public Vector2D After(double share)
    {
        Vector2D first = Corner, second = End - Corner;
        double gone = share * (first.Length + second.Length);
        return share >= 1 || second == Vector2D.Zero && gone >= first.Length ? End // exactly there, whatever has been rounded on the way
            : gone < first.Length ? gone / first.Length * first
            : first + (gone - first.Length) / second.Length * second;
    }

    /// <summary>
    /// All arrows, from the bottom to the top. Longer ones come first, because a shorter one on the same line would not be seen below
    /// them. If B comes first, the way with A first stays there faintly, and together they are a parallelogram.
    /// </summary>
    public IReadOnlyList<Piece> Pieces()
    {
        (LabelAt first, LabelAt second, LabelAt sum) = NamesAt();
        return
        [
            .. new Piece[]
            {
                new("a before", Vector2D.Zero, A, Colour.First, IsFaint: true),
                new("b before", A, End, Colour.Second, IsFaint: true),
            }.Where(_ => IsBFirst),
            .. new Piece[]
            {
                new("sum", Vector2D.Zero, End, Colour.Result, "a + b", sum),
                new("a", StartOfA, StartOfA + A, Colour.First, "a", IsBFirst ? second : first),
                new("b", StartOfB, StartOfB + B, Colour.Second, "b", IsBFirst ? first : second),
            }.OrderByDescending(piece => Math.Round((piece.To - piece.From).Length, 9)),
        ];
    }

    // The three arrows are a triangle, and their names stand outside of it. If all of them lie on one line, the names of the two parts
    // stand on both sides of it, and the third one beside the end.
    private (LabelAt First, LabelAt Second, LabelAt Sum) NamesAt()
    {
        (Vector2D first, Vector2D second) = (Corner, End - Corner);
        double turn = first.X * second.Y - first.Y * second.X; // to the left if positive
        return Math.Abs(turn) > 1e-9
            ? turn > 0 ? (LabelAt.Right, LabelAt.Right, LabelAt.Left) : (LabelAt.Left, LabelAt.Left, LabelAt.Right)
            : (LabelAt.Left, first.Dot(second) < 0 ? LabelAt.Left : LabelAt.Right, LabelAt.Beside);
    }

    /// <summary>Both sums, and where they lead: three sentences.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        (Vector2D first, Vector2D second) = IsBFirst ? (B, A) : (A, B);
        (string right, string up) = (Write.Sum(lang, first.X, second.X), Write.Sum(lang, first.Y, second.Y));
        return [lang.Pick($"To the right: {right}.", $"Nach rechts: {right}."), lang.Pick($"Up: {up}.", $"Nach oben: {up}."), Result(lang)];
    }

    private string Result(Lang lang) =>
        IsAtGoal ? lang.Pick("You have reached the goal.", "Du bist am Ziel.")
        : A == Vector2D.Zero && B == Vector2D.Zero ? lang.Pick("Neither arrow has a length, so you stay at 0.", "Beide Pfeile haben keine Länge, also bleibst du bei 0.")
        : IsBack ? lang.Pick("Arrow b is arrow a turned around, so you are back at 0.", "Pfeil b ist Pfeil a, nur umgedreht: Du bist wieder bei 0.")
        : lang.Pick($"You arrive at {Write.Place(lang, End)}.", $"Du kommst bei {Write.Place(lang, End)} an.");

    private static bool IsSame(Vector2D one, Vector2D other) => (one - other).Length < 1e-9;
}
