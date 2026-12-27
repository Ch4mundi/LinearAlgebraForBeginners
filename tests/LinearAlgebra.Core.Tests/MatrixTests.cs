namespace LinearAlgebra.Core.Tests;

public class MatrixTests
{
    [Test]
    public void RowsMeetColumns()
    {
        var then = new Matrix(new double[,] { { 1, 2, 3 }, { 4, 5, 6 } });
        var first = new Matrix(new double[,] { { 7, 8 }, { 9, 10 }, { 11, 12 } });

        Assert.That((then * first).ToArray(), Is.EqualTo(new double[,] { { 58, 64 }, { 139, 154 } }));
        Assert.That((first * then).Rows, Is.EqualTo(3));
    }

    [Test]
    public void TheSmallAndTheLargeMatrixAgree()
    {
        Matrix2D a = Matrix2D.FromRows(3, 1, -2, 4);
        Matrix2D b = Matrix2D.FromRows(0.5, -1, 2, 7);
        Matrix2D product = a * b;

        Assert.That((Large(a) * Large(b)).ToArray(), Is.EqualTo(Large(product).ToArray()));

        static Matrix Large(Matrix2D m) => new(new[,] { { m.First.X, m.Second.X }, { m.First.Y, m.Second.Y } });
    }

    [Test]
    public void OnlyTheOrderOfTheMatricesMatters()
    {
        var random = new Random(1);
        for (int i = 0; i < 500; i++)
        {
            int[] sizes = [.. Enumerable.Range(0, 4).Select(_ => random.Next(1, 9))];
            Matrix a = WholeNumbers(random, sizes[0], sizes[1]);
            Matrix b = WholeNumbers(random, sizes[1], sizes[2]);
            Matrix c = WholeNumbers(random, sizes[2], sizes[3]);

            Assert.That((a * b * c).ToArray(), Is.EqualTo((a * (b * c)).ToArray()));
            Assert.That((a * b).Transpose().ToArray(), Is.EqualTo((b.Transpose() * a.Transpose()).ToArray()));

            double[] numbers = [.. Enumerable.Range(0, sizes[2]).Select(_ => (double)random.Next(-9, 10))];
            Assert.That((a * b).Apply(numbers), Is.EqualTo(a.Apply(b.Apply(numbers))));
        }
    }

    [Test]
    public void TheRestingMatrixChangesNothing()
    {
        Matrix matrix = WholeNumbers(new Random(2), 3, 5);

        Assert.That((Matrix.Resting(3) * matrix).ToArray(), Is.EqualTo(matrix.ToArray()));
        Assert.That((matrix * Matrix.Resting(5)).ToArray(), Is.EqualTo(matrix.ToArray()));
    }

    [Test]
    public void AMatrixDoesNotChange()
    {
        var values = new double[,] { { 1, 2 }, { 3, 4 } };
        var matrix = new Matrix(values);
        values[0, 0] = 9;
        matrix.ToArray()[1, 1] = 9;

        Assert.That(matrix.ToArray(), Is.EqualTo(new double[,] { { 1, 2 }, { 3, 4 } }));
    }

    [Test]
    public void SizesThatDoNotFitAreNamed()
    {
        var matrix = new Matrix(new double[2, 3]);

        Assert.That(() => matrix * matrix, Throws.ArgumentException.With.Message.Contains("2 x 3 cannot follow one of 2 x 3"));
        Assert.That(() => matrix.Apply([1, 2]), Throws.ArgumentException.With.Message.Contains("3 columns").And.Message.Contains("2 numbers"));
        Assert.That(() => new Matrix(new double[0, 3]), Throws.ArgumentException);
        Assert.That(() => matrix[0, 3], Throws.InstanceOf<IndexOutOfRangeException>(), "not the first number of the next row");
    }

    internal static Matrix WholeNumbers(Random random, int rows, int columns)
    {
        var values = new double[rows, columns];
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                values[row, column] = random.Next(-9, 10);
            }
        }

        return new Matrix(values);
    }
}
