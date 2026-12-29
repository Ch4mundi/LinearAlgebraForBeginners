using System.Globalization;
using System.Text;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "Who asks whom?": a small picture is drawn anew, twice as large or turned. Either every old pixel is sent forwards to its new
/// place, or every new one asks where it came from.
/// </summary>
/// <param name="IsTurn">Turned by 30°, and not twice as wide and high.</param>
/// <param name="IsAsking">Every new pixel asks, instead of every old one being sent.</param>
/// <param name="Rows">So many rows have been worked through, from the top: old ones if they are sent, new ones if they ask.</param>
/// <remarks>
/// Both pictures have 0 in their middle, and a pixel is as large as a square of the grid. What counts is its middle: it lands in the square that contains its new
/// place. "Twice as large" takes every middle exactly to a corner between four squares. Then it is always the one above it on the right, because
/// <see cref="Math.Floor(double)"/> decides. In the turn, no place comes closer than 0.013 to the edge of a square, so rounding cannot change anything.
/// </remarks>
public sealed record Pixels(bool IsTurn, bool IsAsking, int Rows)
{
    /// <summary>So many pixels to the side has the old picture.</summary>
    public const int OldSize = 12;

    /// <summary>The new one is twice as wide and high, so that both moves fit into it.</summary>
    public const int NewSize = 24;

    /// <summary>
    /// A house and a tree in the evening: sky, moon, roof (and trunk), wall, door (and window), tree, grass. Left and right are different, and so are top and
    /// bottom. None of the colours is yellow, red or turquoise, because these belong to the arrows.
    /// </summary>
    public static readonly IReadOnlyList<string> Old =
    [
        "ssssssssssss",
        "sssssssssmms",
        "ssssrssssmms",
        "sssrrrssssss",
        "ssrrrrrsssts",
        "srrrrrrrsttt",
        "swwwwwwwsttt",
        "swddwddwsttt",
        "swddwddwssrs",
        "swwwwddwssrs",
        "gggggggggggg",
        "gggggggggggg",
    ];

    /// <summary>The names of the colours in PixelsDemo.razor.css.</summary>
    public static readonly IReadOnlyDictionary<char, string> Colours = new Dictionary<char, string>
    {
        ['s'] = "sky", ['m'] = "moon", ['r'] = "roof", ['w'] = "wall", ['d'] = "door", ['t'] = "tree", ['g'] = "grass",
    };

    public static readonly Pixels Beginning = new(IsTurn: false, IsAsking: false, Rows: 0);

    /// <summary>What happens to the picture.</summary>
    public Matrix2D Matrix => IsTurn ? Matrix2D.Turn(30) : Matrix2D.Stretch(2, 2);

    /// <summary>So many rows have to be worked through.</summary>
    public int AllRows => IsAsking ? NewSize : OldSize;

    public bool IsDone => Rows == AllRows;

    /// <summary>The new picture as far as it has been drawn, row by row from the top. A square without a colour is <c>default</c>.</summary>
    public char[,] New
    {
        get
        {
            var picture = new char[NewSize, NewSize];
            if (IsAsking)
            {
                foreach (Square square in Squares(NewSize, Rows))
                {
                    picture[square.Row, square.Column] = AskedBy(square) is { } old ? Old[old.Row][old.Column] : default;
                }
            }
            else
            {
                foreach (Square old in Squares(OldSize, Rows))
                {
                    Square square = SentTo(old);
                    picture[square.Row, square.Column] = Old[old.Row][old.Column];
                }
            }

            return picture;
        }
    }

    /// <summary>
    /// The squares that have stayed empty although they would get an answer if they asked. Those around the turned picture are none. As long as not
    /// everything has been sent, nobody can tell.
    /// </summary>
    public IReadOnlyList<Square> Holes
    {
        get
        {
            char[,] picture = New;
            return !IsDone ? [] : [.. Squares(NewSize, NewSize).Where(square => picture[square.Row, square.Column] == default && AskedBy(square) is not null)];
        }
    }

    /// <summary>Another move or another way. The new picture is empty again.</summary>
    public Pixels Choose(bool isTurn, bool isAsking) => new(isTurn, isAsking, Rows: 0);

    /// <summary>Where an old pixel is sent.</summary>
    public Square SentTo(Square old) => At(Matrix * Middle(old, OldSize), NewSize);

    /// <summary>The old pixel that lies where a new one came from, or null if there is only the empty table around the old picture.</summary>
    public Square? AskedBy(Square square)
    {
        Matrix.TryInvert(out Matrix2D wayBack); // neither move makes the plane flat
        Square old = At(wayBack * Middle(square, NewSize), OldSize);
        return old is { Row: >= 0 and < OldSize, Column: >= 0 and < OldSize } ? old : null;
    }

    /// <summary>What to do, or what has come out of it, counted and not claimed.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        if (Rows == 0)
        {
            return [lang.Pick("The new picture is still empty. Press “Draw”.", "Das neue Bild ist noch leer. Drück auf „Zeichnen“.")];
        }

        Pixels end = this with { Rows = AllRows }; // the sentence is that of the end all the time
        const int All = NewSize * NewSize;
        if (IsAsking)
        {
            int answers = Squares(NewSize, NewSize).Count(square => AskedBy(square) is not null);
            return
            [
                lang.Pick($"All {All} new pixels have asked.", $"Alle {All} neuen Pixel haben gefragt."),
                answers == All
                    ? lang.Pick("Each of them has got a colour, and there are no holes.", "Jedes hat eine Farbe bekommen, und es gibt keine Löcher.")
                    : lang.Pick($"{answers} have got a colour, and the others come from outside the old picture. There are no holes.", $"{answers} haben eine Farbe bekommen, die anderen kommen von außerhalb des alten Bildes. Es gibt keine Löcher."),
            ];
        }

        int[] hits = [.. Squares(OldSize, OldSize).CountBy(SentTo).Select(square => square.Value)];
        int twice = hits.Count(count => count == 2), holes = end.Holes.Count;
        return
        [
            twice == 0
                ? lang.Pick($"{OldSize * OldSize} pixels have been sent, and each has landed in a square of its own.", $"{OldSize * OldSize} Pixel wurden losgeschickt, und jedes ist in einem eigenen Kästchen gelandet.")
                : lang.Pick($"{OldSize * OldSize} pixels have been sent, but only {hits.Length} squares have been hit, {twice}\u00A0of them twice.", $"{OldSize * OldSize} Pixel wurden losgeschickt, aber nur {hits.Length} Kästchen getroffen, {twice}\u00A0davon doppelt."),
            twice == 0
                ? lang.Pick($"The other {holes} of the {All} squares are holes.", $"Die anderen {holes} der {All} Kästchen sind Löcher.")
                : lang.Pick($"{holes} holes are left inside the picture.", $"Im Bild bleiben {holes} Löcher."),
        ];
    }

    /// <summary>All squares of a picture in the first rows.</summary>
    public static IEnumerable<Square> Squares(int size, int rows) =>
        from row in Enumerable.Range(0, rows) from column in Enumerable.Range(0, size) select new Square(row, column);

    /// <summary>Squares as the path of an SVG, in which each of them has the side 1.</summary>
    public static string Path(IEnumerable<Square> squares) => Join(squares, square => $"M{square.Column} {square.Row}h1v1h-1z");

    /// <summary>Three slanted lines across every square. They can be told apart from any filled square without looking at the colour.</summary>
    public static string Hatching(IEnumerable<Square> squares) => Join(squares, square =>
        string.Create(CultureInfo.InvariantCulture, $"M{square.Column} {square.Row + 0.5}l0.5 -0.5M{square.Column} {square.Row + 1}l1 -1M{square.Column + 0.5} {square.Row + 1}l0.5 -0.5"));

    private static string Join(IEnumerable<Square> squares, Func<Square, string> draw) =>
        squares.Aggregate(new StringBuilder(), (path, square) => path.Append(draw(square))).ToString();

    // The rows count from the top, but in the plane, up is up.
    private static Vector2D Middle(Square square, int size) => new(square.Column + 0.5 - size / 2, size / 2 - square.Row - 0.5);

    private static Square At(Vector2D place, int size) => new(size / 2 - 1 - (int)Math.Floor(place.Y), (int)Math.Floor(place.X) + size / 2);
}

/// <summary>A pixel of a picture: its row from the top and its column from the left, both from 0.</summary>
public readonly record struct Square(int Row, int Column);
