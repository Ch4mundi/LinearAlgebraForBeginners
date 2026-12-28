using System.Diagnostics;
using LinearAlgebra.Web.Client.Interop;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// Divides a long calculation into portions. While C# calculates, the browser can neither draw nor react, so after every
/// portion it gets a turn.
/// </summary>
public static class Portions
{
    // Drawing the portion comes on top of that. On a slow phone, both together should stay below 50 ms.
    private static readonly TimeSpan Longest = TimeSpan.FromMilliseconds(12);

    /// <summary>Does the steps <paramref name="from"/> to <paramref name="count"/> - 1, one after the other.</summary>
    /// <param name="from">The number of the first step.</param>
    /// <param name="count">The number after that of the last step.</param>
    /// <param name="step">Does one step. That should not take longer than a few milliseconds.</param>
    /// <param name="finished">Called after each portion, with the number of its first step and the number after its last one.</param>
    /// <param name="stop">Ends the calculation after the current portion.</param>
    /// <exception cref="OperationCanceledException">It has been stopped.</exception>
    public static async Task CalculateAsync(int from, int count, Action<int> step, Action<int, int> finished, CancellationToken stop)
    {
        while (from < count)
        {
            long start = Stopwatch.GetTimestamp();
            int next = from;
            do
            {
                step(next++);
            }
            while (next < count && Stopwatch.GetElapsedTime(start) < Longest);

            finished(from, next);
            from = next;
            await Turn.GiveAsync(stop);
        }
    }

    /// <summary>Does a calculation that says after each small step how much is done, for example a picture that is counted row by row.</summary>
    /// <param name="work">Numbers from 0 to 1. The work goes on when the next one is asked for.</param>
    /// <param name="stop">Ends the calculation after the current portion.</param>
    /// <param name="progress">Called after each portion with the latest number, and with 1 at the end.</param>
    /// <exception cref="OperationCanceledException">It has been stopped.</exception>
    public static async Task CalculateAsync(IEnumerable<double> work, CancellationToken stop, Action<double>? progress = null)
    {
        using IEnumerator<double> steps = work.GetEnumerator();
        bool goesOn = true;
        while (goesOn)
        {
            long start = Stopwatch.GetTimestamp();
            do
            {
                goesOn = steps.MoveNext();
            }
            while (goesOn && Stopwatch.GetElapsedTime(start) < Longest);

            progress?.Invoke(goesOn ? steps.Current : 1);
            await Turn.GiveAsync(stop);
        }
    }
}
