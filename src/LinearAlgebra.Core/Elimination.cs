namespace LinearAlgebra.Core;

/// <summary>How many solutions a system of equations has. There is nothing else: never exactly two, for example.</summary>
public enum SolutionKind
{
    /// <summary>Exactly one.</summary>
    One,

    /// <summary>None. The equations contradict each other.</summary>
    None,

    /// <summary>Endlessly many. At least one equation says nothing new, or there are too few.</summary>
    Endless,
}

/// <summary>One step of the elimination. It changes how the equations look, but not their solutions.</summary>
/// <param name="After">All equations after this step, one per row, with the right side as the last column.</param>
public abstract record EliminationStep(Matrix After);

/// <summary>Two equations change places.</summary>
/// <param name="Row">One of them, counted from 0.</param>
/// <param name="Other">The other one.</param>
/// <param name="After">All equations afterwards.</param>
public sealed record SwapStep(int Row, int Other, Matrix After) : EliminationStep(After);

/// <summary>A multiple of one equation is taken away from another one, so that an unknown disappears there.</summary>
/// <param name="Row">The equation that changes, counted from 0.</param>
/// <param name="Times">How many times the other one is taken away. Negative if it is added.</param>
/// <param name="Other">The equation that is taken away. It stays as it is.</param>
/// <param name="After">All equations afterwards.</param>
public sealed record SubtractStep(int Row, double Times, int Other, Matrix After) : EliminationStep(After);

/// <summary>An equation is divided by a number, so that its unknown stands there alone.</summary>
/// <param name="Row">The equation, counted from 0.</param>
/// <param name="By">The number.</param>
/// <param name="After">All equations afterwards.</param>
public sealed record DivideStep(int Row, double By, Matrix After) : EliminationStep(After);

/// <summary>What is known about the solutions of a system of equations.</summary>
/// <param name="Kind">How many there are.</param>
/// <param name="Values">The solution if there is exactly one, otherwise nothing.</param>
/// <param name="FreeUnknowns">How many unknowns can be chosen freely if there are endlessly many solutions, otherwise 0.</param>
/// <param name="Steps">The way there.</param>
public sealed record Solution(SolutionKind Kind, IReadOnlyList<double> Values, int FreeUnknowns, IReadOnlyList<EliminationStep> Steps);

/// <summary>
/// Solves systems of equations by elimination: unknown after unknown disappears from the equations below, and then, from the bottom
/// up, from those above.
/// </summary>
public static class Elimination
{
    // What is smaller than this share of the largest number at the beginning counts as 0: it is only what rounding has left. The only
    // place that decides this. Numbers are 1E-16 exact, and a few steps make the errors a little larger.
    private const double Nothing = 1e-12;

    /// <summary>Solves the equations "matrix times unknowns = right side".</summary>
    /// <param name="matrix">One row per equation, one column per unknown. There may be more or fewer equations than unknowns.</param>
    /// <param name="rightSide">What each equation should give.</param>
    /// <exception cref="ArgumentException">The sizes do not fit, or a number is infinite or not a number.</exception>
    public static Solution Solve(Matrix matrix, IReadOnlyList<double> rightSide)
    {
        if (rightSide.Count != matrix.Rows)
        {
            throw new ArgumentException($"{matrix.Rows} equations do not fit to a right side with {rightSide.Count} numbers.", nameof(rightSide));
        }

        var work = new Work(matrix, rightSide);
        IReadOnlyList<(int Row, int Column)> pivots = work.GoDown();

        // A row in which all unknowns have disappeared says "0 = something".
        if (work.HasContradiction(pivots.Count))
        {
            return new Solution(SolutionKind.None, [], 0, work.Steps);
        }

        work.GoUp(pivots);
        int free = matrix.Columns - pivots.Count;
        return free > 0
            ? new Solution(SolutionKind.Endless, [], free, work.Steps)
            : new Solution(SolutionKind.One, work.RightSide(matrix.Columns), 0, work.Steps);
    }

    private sealed class Work
    {
        private readonly double[,] _rows; // the right side is the last column
        private readonly int _unknowns;
        private readonly double _nothing;      // for the numbers in front of the unknowns
        private readonly double _nothingRight; // for the right side, which may be much larger or smaller than those
        private readonly List<EliminationStep> _steps = [];

        public Work(Matrix matrix, IReadOnlyList<double> rightSide)
        {
            _unknowns = matrix.Columns;
            _rows = new double[matrix.Rows, matrix.Columns + 1];
            for (int row = 0; row < matrix.Rows; row++)
            {
                for (int column = 0; column < _unknowns; column++)
                {
                    _rows[row, column] = Check(matrix[row, column]);
                    _nothing = Math.Max(_nothing, Nothing * Math.Abs(_rows[row, column]));
                }

                _rows[row, _unknowns] = Check(rightSide[row]);
                _nothingRight = Math.Max(_nothingRight, Nothing * Math.Abs(_rows[row, _unknowns]));
            }

            // Every comparison with "not a number" is false, so it would count as 0 without anybody noticing.
            static double Check(double value) => double.IsFinite(value) ? value : throw new ArgumentException($"{value} is not allowed in equations.");
        }

        public IReadOnlyList<EliminationStep> Steps => _steps;

        /// <summary>Makes stairs: each row begins further to the right than the one above. Returns where the stairs are.</summary>
        public IReadOnlyList<(int Row, int Column)> GoDown()
        {
            var pivots = new List<(int Row, int Column)>();
            for (int column = 0; column < _unknowns && pivots.Count < _rows.GetLength(0); column++)
            {
                // The largest number, because dividing by a small one makes rounding errors large. The first one if several are equal,
                // so that no rows are swapped without a reason.
                int row = pivots.Count;
                int largest = row;
                for (int i = row + 1; i < _rows.GetLength(0); i++)
                {
                    largest = Math.Abs(_rows[i, column]) > Math.Abs(_rows[largest, column]) ? i : largest;
                }

                if (_rows[largest, column] == 0)
                {
                    continue; // this unknown is free
                }

                if (largest != row)
                {
                    Swap(row, largest);
                }

                for (int below = row + 1; below < _rows.GetLength(0); below++)
                {
                    Subtract(below, row, column);
                }

                pivots.Add((row, column));
            }

            return pivots;
        }

        /// <summary>Whether a row below the stairs says "0 = something".</summary>
        public bool HasContradiction(int stairs) =>
            Enumerable.Range(stairs, _rows.GetLength(0) - stairs).Any(row => _rows[row, _unknowns] != 0);

        /// <summary>From the last stair to the first: brings the unknown to 1 and takes it out of all rows above.</summary>
        public void GoUp(IReadOnlyList<(int Row, int Column)> pivots)
        {
            foreach ((int row, int column) in pivots.Reverse())
            {
                Divide(row, column);
                for (int above = row - 1; above >= 0; above--)
                {
                    Subtract(above, row, column);
                }
            }
        }

        public double[] RightSide(int count) => [.. Enumerable.Range(0, count).Select(row => _rows[row, _unknowns])];

        private void Swap(int row, int other)
        {
            for (int column = 0; column <= _unknowns; column++)
            {
                (_rows[row, column], _rows[other, column]) = (_rows[other, column], _rows[row, column]);
            }

            _steps.Add(new SwapStep(row, other, new Matrix(_rows)));
        }

        private void Divide(int row, int pivot)
        {
            double by = _rows[row, pivot];
            if (by == 1)
            {
                return;
            }

            for (int column = 0; column <= _unknowns; column++)
            {
                _rows[row, column] = _rows[row, column] / by + 0.0; // never -0
            }

            _steps.Add(new DivideStep(row, by, new Matrix(_rows)));
        }

        private void Subtract(int row, int other, int pivot)
        {
            if (_rows[row, pivot] == 0)
            {
                return;
            }

            double times = _rows[row, pivot] / _rows[other, pivot];
            for (int column = 0; column <= _unknowns; column++)
            {
                double value = _rows[row, column] - times * _rows[other, column];
                bool isNothing = Math.Abs(value) <= (column < _unknowns ? _nothing : _nothingRight);

                // The unknown disappears exactly. That is the point of this step.
                _rows[row, column] = column == pivot || isNothing ? 0 : value;
            }

            _steps.Add(new SubtractStep(row, times, other, new Matrix(_rows)));
        }
    }
}
