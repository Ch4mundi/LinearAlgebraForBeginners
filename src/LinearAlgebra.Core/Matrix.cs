namespace LinearAlgebra.Core;

/// <summary>
/// A matrix of any size. It never changes after it has been made. For movements of the plane there is <see cref="Matrix2D"/>, which
/// knows more about them.
/// </summary>
public sealed class Matrix
{
    private readonly double[] _values; // row by row

    private Matrix(int rows, int columns, double[] values) => (Rows, Columns, _values) = (rows, columns, values);

    /// <summary>Makes a matrix from its numbers, written as they stand on paper: { { 1, 2 }, { 3, 4 } }.</summary>
    public Matrix(double[,] values)
        : this(values.GetLength(0), values.GetLength(1), [.. values.Cast<double>()])
    {
        if (_values.Length == 0)
        {
            throw new ArgumentException("A matrix needs at least one row and one column.", nameof(values));
        }
    }

    /// <summary>How many rows it has: how many numbers come out.</summary>
    public int Rows { get; }

    /// <summary>How many columns it has: how many numbers go in.</summary>
    public int Columns { get; }

    /// <summary>One number.</summary>
    /// <param name="row">Counted from 0.</param>
    /// <param name="column">Counted from 0.</param>
    public double this[int row, int column] => Row(row)[column]; // checks both, unlike row * Columns + column

    /// <summary>One row, without copying it.</summary>
    /// <param name="row">Counted from 0.</param>
    public ReadOnlySpan<double> Row(int row) => _values.AsSpan(row * Columns, Columns);

    /// <summary>The matrix that changes nothing.</summary>
    public static Matrix Resting(int size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        var values = new double[size * size];
        for (int i = 0; i < size; i++)
        {
            values[i * size + i] = 1;
        }

        return new Matrix(size, size, values);
    }

    /// <summary>The matrix with rows and columns exchanged.</summary>
    public Matrix Transpose()
    {
        var values = new double[_values.Length];
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                values[column * Rows + row] = _values[row * Columns + column];
            }
        }

        return new Matrix(Columns, Rows, values);
    }

    /// <summary>What the matrix makes of a list of numbers.</summary>
    /// <param name="numbers">As many as there are columns.</param>
    /// <returns>As many as there are rows.</returns>
    public double[] Apply(IReadOnlyList<double> numbers)
    {
        if (numbers.Count != Columns)
        {
            throw new ArgumentException($"A matrix with {Columns} columns does not fit to {numbers.Count} numbers.", nameof(numbers));
        }

        var result = new double[Rows];
        for (int row = 0; row < Rows; row++)
        {
            ReadOnlySpan<double> factors = Row(row);
            for (int column = 0; column < factors.Length; column++)
            {
                result[row] += factors[column] * numbers[column];
            }
        }

        return result;
    }

    /// <summary>One matrix after the other. The one on the right comes first.</summary>
    public static Matrix operator *(Matrix then, Matrix first)
    {
        if (then.Columns != first.Rows)
        {
            throw new ArgumentException(
                $"A matrix of {then.Rows} x {then.Columns} cannot follow one of {first.Rows} x {first.Columns}: "
                + $"{first.Rows} numbers come out of the first, and the second needs {then.Columns}.");
        }

        // The middle loop goes along the rows of the first matrix, so that memory is read in order. For large matrices, this is much
        // faster than "row times column", and the sums are the same.
        var values = new double[then.Rows * first.Columns];
        for (int row = 0; row < then.Rows; row++)
        {
            Span<double> sums = values.AsSpan(row * first.Columns, first.Columns);
            ReadOnlySpan<double> factors = then.Row(row);
            for (int middle = 0; middle < factors.Length; middle++)
            {
                double factor = factors[middle];
                ReadOnlySpan<double> numbers = first.Row(middle);
                for (int column = 0; column < sums.Length; column++)
                {
                    sums[column] += factor * numbers[column];
                }
            }
        }

        return new Matrix(then.Rows, first.Columns, values);
    }

    /// <summary>All numbers in a new array, which may be changed.</summary>
    public double[,] ToArray()
    {
        var values = new double[Rows, Columns];
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                values[row, column] = this[row, column];
            }
        }

        return values;
    }
}
