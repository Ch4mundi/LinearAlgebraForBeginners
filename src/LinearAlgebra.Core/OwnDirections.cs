namespace LinearAlgebra.Core;

/// <summary>How many lines through 0 keep their place when a matrix moves the plane. There are never exactly three.</summary>
public enum OwnKind
{
    /// <summary>Every arrow swings round, as in a quarter turn.</summary>
    None,

    /// <summary>A single line, as when the plane is slanted.</summary>
    One,

    /// <summary>Two lines, each with a factor of its own. They do not have to be at a right angle.</summary>
    Two,

    /// <summary>
    /// All lines, with the same factor. Whoever keeps three of them keeps every one: an arrow on the third is a mix of two arrows on the others, and
    /// it only stays on its line if both parts get the same factor.
    /// </summary>
    Every,
}

/// <summary>A line through 0 that a matrix leaves where it is.</summary>
/// <param name="Direction">Along the line, with the length 1. It leads to the right, or straight up.</param>
/// <param name="Factor">What the matrix multiplies every arrow on the line by. Less than 0 turns it around, and 0 leaves nothing of it.</param>
public readonly record struct OwnLine(Vector2D Direction, double Factor);

/// <summary>The lines through 0 that a matrix leaves where they are, see <see cref="Matrix2D.OwnDirections"/>. Mathematicians call them eigenspaces.</summary>
/// <param name="Kind">How many there are.</param>
/// <param name="Lines">
/// Each of them. The one whose arrows become longest comes first, whether they turn around or not. If it is every one, these are two of them: to the
/// right and up.
/// </param>
public sealed record OwnDirections(OwnKind Kind, IReadOnlyList<OwnLine> Lines);
