using System.Diagnostics;
using LinearAlgebra.Core;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>How fast C# calculates on this device, measured with what the course is about: one matrix after another.</summary>
public static class Speed
{
    /// <summary>Rows and columns of both matrices. One multiplication has eight million steps.</summary>
    public const int Size = 200;

    /// <summary>The shortest of a few multiplications, in milliseconds. The first ones are slower, because the browser still prepares the code.</summary>
    public static async Task<double> MeasureAsync(CancellationToken stop)
    {
        Matrix first = Fill(7), then = Fill(11);
        double shortest = double.PositiveInfinity;
        for (int i = 0; i < 4; i++)
        {
            long start = Stopwatch.GetTimestamp();
            Matrix both = then * first;
            shortest = Math.Min(shortest, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            GC.KeepAlive(both);
            await Task.Delay(1, stop); // the browser gets its turn
        }

        return shortest;
    }

    private static Matrix Fill(int seed)
    {
        var values = new double[Size, Size];
        for (int row = 0; row < Size; row++)
        {
            for (int column = 0; column < Size; column++)
            {
                values[row, column] = (row * seed + column) % 13 / 13.0;
            }
        }

        return new Matrix(values);
    }
}
