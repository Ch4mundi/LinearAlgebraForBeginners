using System.Diagnostics;
using LinearAlgebra.Web.Client.Demos;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Long work in portions, here without a browser. That the page keeps drawing, and how long a
/// portion takes there, can only be measured in a browser.
/// </summary>
public class PortionsTests
{
    [Test]
    public async Task AllStepsAreDoneAndTheProgressEndsWith1()
    {
        int steps = 0;
        var progress = new List<double>();

        await Portions.CalculateAsync(Work(20, () => steps++), CancellationToken.None, progress.Add);

        Assert.That(steps, Is.EqualTo(20));
        Assert.That(progress, Is.Ordered);
        Assert.That(progress[^1], Is.EqualTo(1));
        Assert.That(progress, Has.Count.InRange(4, 21), "a portion of 12 ms has about 6 steps, on a busy computer fewer");
    }

    [Test]
    public async Task WorkWithoutAnyStepIsFinishedAtOnce()
    {
        var progress = new List<double>();

        await Portions.CalculateAsync([], CancellationToken.None, progress.Add);

        Assert.That(progress, Is.EqualTo(new[] { 1.0 }));
    }

    [Test]
    public void ItStopsAfterTheCurrentPortion()
    {
        int steps = 0;
        using var stop = new CancellationTokenSource();

        Assert.That(() => Portions.CalculateAsync(Work(1000, () => steps++), stop.Token, _ => stop.Cancel()),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(steps, Is.InRange(1, 10));
    }

    // Steps of 2 ms.
    private static IEnumerable<double> Work(int count, Action step)
    {
        for (int i = 1; i <= count; i++)
        {
            long start = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(start) < TimeSpan.FromMilliseconds(2))
            {
            }

            step();
            yield return (double)i / count;
        }
    }
}
