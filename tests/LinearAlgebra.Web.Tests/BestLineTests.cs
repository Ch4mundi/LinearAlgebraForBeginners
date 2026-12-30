using System.Globalization;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 11: what its two experiments allow, count and say, tried with every position of their rings and sliders. Whether everything is connected to the right
/// rings and buttons, and whether both pictures show the same, is tried by tools/try/best-line.mjs.
/// </summary>
public class BestLineTests
{
    // ---- Lay the line as well as you can ----

    // The five points in eighths, so that every calculation below is one with whole numbers.
    private static readonly int[] s_points = [12, 4, 16, 28, 20];

    private static readonly LineFit s_withSquares = LineFit.Beginning.Choose(LineFitMode.LineWithSquares);

    /// <summary>Every position of the two rings of the line, in halves.</summary>
    private static IEnumerable<(int Left, int Right)> Rings => from left in Enumerable.Range(0, 9) from right in Enumerable.Range(0, 9) select (left, right);

    private static LineFit Lay(int left, int right) => s_withSquares.DragLeft(left / 2.0).DragRight(right / 2.0);

    [Test]
    public void ExactlyOneOf81LinesIsTheBest()
    {
        Assert.That((LineFit.Snap, LineFit.Highest, LineFit.Last), Is.EqualTo((0.5, 4.0, 4.0)), "these are all positions of the rings");
        Assert.That(LineFit.Measured.Select(height => 8 * height), Is.EqualTo(s_points));

        var sums = new List<int>();
        foreach ((int left, int right) in Rings)
        {
            int sum = s_points.Select((point, x) => point - (left * (4 - x) + right * x)).Sum(mistake => mistake * mistake); // in parts of 64
            LineFit fit = Lay(left, right);
            Assert.That(fit.Picture.Sum, Is.EqualTo(sum / 64.0), $"the sum is exact with the rings at {left / 2.0} and {right / 2.0}");
            Assert.That(fit.IsBest, Is.EqualTo((left, right) == (2, 6)), $"with the rings at {left / 2.0} and {right / 2.0}");
            sums.Add(sum);
        }

        sums.Sort();
        Assert.That((sums[0] / 64.0, sums[1] / 64.0), Is.EqualTo((2.5, 2.96875)), "nobody can take another line for the best one");
        Assert.That(Lay(2, 6).Picture.Mistakes.Select(mistake => mistake.Size), Is.EqualTo(new[] { 0.5, -1, 0, 1, -0.5 }), "the numbers of the text");
    }

    // The visitor adds up areas that they can see.
    [Test]
    public void EveryMistakeIsASquareBetweenItsPointAndTheLine()
    {
        foreach ((int left, int right) in Rings)
        {
            LineFitPicture picture = Lay(left, right).Picture;
            foreach ((int x, Mistake mistake) in picture.Mistakes.Index())
            {
                (Vector2D point, Vector2D onLine) = (new(x, LineFit.Measured[x]), new(x, (left * (4 - x) + right * x) / 8.0));
                Assert.That(mistake.Corners[..2], Is.EqualTo(new[] { point, onLine }), "one side is the way straight up or down");
                Vector2D[] sides = [.. mistake.Corners.Zip([.. mistake.Corners[1..], mistake.Corners[0]], (from, to) => to - from)];
                Assert.That(sides.Select(side => side.Length), Has.All.EqualTo(Math.Abs(mistake.Size)), "all sides are equally long");
                Assert.That(sides.Zip(sides.Skip(1), (one, next) => one.Dot(next)), Has.All.Zero, "at right angles");
                Assert.That(mistake.Square, Is.EqualTo(sides[0].Length * sides[0].Length));
                Assert.That(mistake.Corners, Has.All.Matches<Vector2D>(corner => corner.X >= LineFit.Area.XMin && corner.X <= LineFit.Area.XMax), "nothing is cut off");
            }
        }
    }

    [Test]
    public void ARisingLineCrossesNoSquare()
    {
        foreach (LineFitPicture picture in Rings.Where(rings => rings.Right >= rings.Left).Select(rings => Lay(rings.Left, rings.Right).Picture))
        {
            foreach (Mistake mistake in picture.Mistakes)
            {
                double[] above = [.. mistake.Corners.Select(corner => corner.Y - (picture.Left + corner.X * picture.Slope))];
                Assert.That(above.All(height => height > -1e-12) || above.All(height => height < 1e-12), Is.True, $"{picture.Left}, {picture.Right}, {mistake}");
            }
        }
    }

    // All 59,049 positions of the five points. With sums of whole numbers, the best line needs no equations.
    [Test]
    public void TheBestLineFollowsThePoints()
    {
        LineFit points = s_withSquares.Choose(LineFitMode.Points);
        int wrong = 0;
        for (int all = 0; all < 9 * 9 * 9 * 9 * 9; all++)
        {
            int[] halves = [all % 9, all / 9 % 9, all / 81 % 9, all / 729 % 9, all / 6561];
            LineFitPicture picture = (points with { Heights = [.. halves.Select(half => half / 2.0)] }).Picture;

            // Counted from the middle point, the slope is a sum over 10 and the height in the middle a sum over 5. In twentieths:
            int slope = halves.Select((half, x) => half * (x - 2)).Sum();
            int middle = 2 * halves.Sum();
            int squares = halves.Select((half, x) => 10 * half - middle - slope * (x - 2)).Sum(mistake => mistake * mistake);
            wrong += Math.Abs(picture.Left - (middle - 2 * slope) / 20.0) < 1e-9 && Math.Abs(picture.Right - (middle + 2 * slope) / 20.0) < 1e-9
                && Math.Abs(picture.Sum - squares / 400.0) < 1e-9 ? 0 : 1;

            // Many of the sums lie exactly in the middle between two hundredths, for example 0.575. Those are rounded up.
            Assert.That(Write.About(Lang.En, picture.Sum), Is.EqualTo((squares % 4 == 0 ? "" : "about\u00A0") + ((squares + 2) / 4 / 100m).ToString("0.##", CultureInfo.InvariantCulture)));
        }

        Assert.That(wrong, Is.Zero);
    }

    [Test]
    public void DraggingAPointMovesOnlyThisOne()
    {
        LineFit points = s_withSquares.Choose(LineFitMode.Points).DragPoint(4, 0);
        Assert.That(points.Heights, Is.EqualTo(new[] { 1.5, 0.5, 2, 3.5, 0 }));
        Assert.That((points.Picture.Left, points.Picture.Right, points.Picture.Sum), Is.EqualTo((1.5, 1.5, 7.5)).Within(1e-12), "the example of the text: the whole line is level now");
        Assert.That(points.DragPoint(0, 4).Heights, Is.EqualTo(new[] { 4, 0.5, 2, 3.5, 0 }));
    }

    [Test]
    public void TheSmallestSumSoFarBeginsWithTheSquares()
    {
        LineFit eye = LineFit.Beginning.DragLeft(1.5).DragRight(2.5);
        Assert.That((LineFit.Beginning.Smallest, eye.Smallest), Is.EqualTo(((double?)null, (double?)null)), "by eye, nobody counts");

        LineFit first = eye.Choose(LineFitMode.LineWithSquares);
        Assert.That(first.Smallest, Is.EqualTo(first.Picture.Sum), "the line that was laid by eye counts first");
        LineFit worse = first.DragLeft(4);
        Assert.That(worse.Smallest, Is.EqualTo(first.Smallest));
        Assert.That(worse.Choose(LineFitMode.LineByEye).DragLeft(1).DragRight(3).Smallest, Is.EqualTo(first.Smallest), "by eye, nothing is counted later either");
        Assert.That(worse.ShowBest().Smallest, Is.EqualTo(2.5));
    }

    [Test]
    public void TheButtonShowsTheBestLineFromAnywhere()
    {
        foreach ((int left, int right) in Rings)
        {
            LineFit best = Lay(left, right).ShowBest();
            Assert.That((best.Left, best.Right, best.IsBest), Is.EqualTo((1.0, 3.0, true)));
        }

        Assert.That(LineFit.Beginning.ShowBest(), Is.EqualTo(LineFit.Beginning), "but not before anybody has said what that is");
    }

    [Test]
    public void AnotherChoiceBringsThePointsBack()
    {
        LineFit moved = Lay(1, 2).Choose(LineFitMode.Points).DragPoint(2, 4);
        LineFit back = moved.Choose(LineFitMode.LineWithSquares);
        Assert.That((back.Left, back.Right), Is.EqualTo((0.5, 1.0)), "the line is where the visitor has left it");
        Assert.That(back.Heights, Is.EqualTo(LineFit.Measured));
        Assert.That(back.Smallest, Is.EqualTo(Lay(1, 2).Smallest), "sums with other points do not count");
    }

    // On the way from any line to any other, every square changes little by little, also where a point changes from one side of the line to the other.
    [Test]
    public void NothingJumpsOnTheWay()
    {
        const int Pictures = 200;
        LineFitPicture end = Lay(2, 6).Picture;
        foreach (LineFitPicture begin in Rings.Select(rings => Lay(rings.Left, rings.Right).Picture))
        {
            Assert.That(LineFitPicture.Between(begin, end, 1), Is.SameAs(end), "the end is exact");
            Assert.That(LineFitPicture.Between(begin, end, 0).Sum, Is.EqualTo(begin.Sum));
            LineFitPicture[] way = [.. Enumerable.Range(0, Pictures + 1).Select(i => LineFitPicture.Between(begin, end, i / (double)Pictures))];
            double farthest = way.Zip(way.Skip(1)).Max(step => step.First.Mistakes.Zip(step.Second.Mistakes).Max(
                both => both.First.Corners.Zip(both.Second.Corners).Max(corners => (corners.Second - corners.First).Length)));
            Assert.That(farthest, Is.LessThan(5.0 / Pictures)); // a corner goes at most 3 to the side and 3 up or down
        }
    }

    [Test]
    public void TheFirstExperimentSaysWhatThereIsToSee()
    {
        Assert.That(LineFit.Beginning.Sentences(Lang.En), Is.EqualTo(new[]
        {
            "Your line is at height 3 on the left and at height 1 on the right.",
            "When you are happy with it, choose “the line, with squares”.",
        }));
        Assert.That(LineFit.Beginning.DragLeft(2.5).Sentences(Lang.De), Is.EqualTo(new[]
        {
            "Deine Gerade liegt links auf Höhe 2,5 und rechts auf Höhe 1.",
            "Wenn du zufrieden bist, wähle „die Gerade, mit Quadraten“.",
        }));
        Assert.That(s_withSquares.Sentences(Lang.En), Is.EqualTo(new[] { "The squares add up to 12.5.", "That is your smallest sum so far." }));
        Assert.That(s_withSquares.DragLeft(3.5).Sentences(Lang.De), Is.EqualTo(new[] { "Die Quadrate ergeben zusammen etwa\u00A015,47.", "Deine kleinste Summe bisher ist 12,5." }));
        Assert.That(Lay(2, 5).DragRight(4).Sentences(Lang.En), Is.EqualTo(new[] { "The squares add up to about\u00A04.38.", "Your smallest sum so far is about\u00A02.97." }));
        Assert.That(Lay(0, 0).ShowBest().Sentences(Lang.En), Is.EqualTo(new[] { "The squares add up to 2.5.", "There is no smaller sum: this is the best line." }));
        Assert.That(Lay(0, 0).ShowBest().Sentences(Lang.De), Is.EqualTo(new[] { "Die Quadrate ergeben zusammen 2,5.", "Eine kleinere Summe gibt es nicht: Das ist die beste Gerade." }));

        LineFit points = s_withSquares.Choose(LineFitMode.Points);
        Assert.That(points.Sentences(Lang.En), Is.EqualTo(new[] { "The best line is at height 1 on the left and at height 3 on the right.", "The squares add up to 2.5." }));
        Assert.That(points.DragPoint(4, 2).Sentences(Lang.De), Is.EqualTo(new[] { "Die beste Gerade liegt links auf Höhe 1,1 und rechts auf Höhe 2,7.", "Die Quadrate ergeben zusammen 3,1." }));
        LineFit level = Enumerable.Range(0, 5).Aggregate(points, (fit, point) => fit.DragPoint(point, 0));
        Assert.That(level.Sentences(Lang.En), Is.EqualTo(new[] { "The best line is at height 0 on the left and at height 0 on the right.", "It goes through all five points, so no square is left." }));
        Assert.That(level.Sentences(Lang.De), Is.EqualTo(new[] { "Die beste Gerade liegt links auf Höhe 0 und rechts auf Höhe 0.", "Sie geht durch alle fünf Punkte, also bleibt kein Quadrat übrig." }));
    }

    [Test]
    public void OnlyRoundedNumbersAreCalledSo([Values] Lang lang)
    {
        foreach ((int left, int right) in Rings)
        {
            LineFit fit = Lay(left, right);
            decimal sum = (decimal)fit.Picture.Sum; // of 64ths, so this is exact
            Assert.That(fit.Sentences(lang)[0].Contains(lang.Pick("about", "etwa")), Is.EqualTo(sum != Math.Round(sum, 2)), $"{sum}");
        }
    }

    // ---- The same search in space ----

    /// <summary>Every position of the two sliders, in halves.</summary>
    private static IEnumerable<(int M, int N)> Sliders => from m in Enumerable.Range(0, 7) from n in Enumerable.Range(0, 5) select (m, n);

    [Test]
    public void ExactlyOneOf35MixesIsTheFoot()
    {
        Assert.That((Foot.Step, Foot.LargestM, Foot.LargestN), Is.EqualTo((0.5, 3.0, 2.0)), "these are all positions of the sliders");
        var sums = new List<int>();
        foreach ((int m, int n) in Sliders)
        {
            // The three equations, everything in halves: after 0, 1 and 2 weeks.
            int[] mistakes = [3 - n, 4 - (m + n), 11 - (2 * m + n)];
            int sum = mistakes.Sum(mistake => mistake * mistake);
            var foot = new Foot(m / 2.0, n / 2.0);

            Assert.That(foot.Mistakes.Select(mistake => 2 * mistake.Size), Is.EqualTo(mistakes), $"the line, {foot}");
            Assert.That(foot.Mistakes.Select(mistake => (mistake.X, mistake.Height)), Is.EqualTo(new[] { (0.0, 1.5), (1.0, 2.0), (2.0, 5.5) }), "the points stay");
            Assert.That(foot.Mistakes.Select(mistake => mistake.OnLine), Is.EqualTo(new[] { foot.N, foot.M + foot.N, 2 * foot.M + foot.N }), "as high as the line that is drawn");
            Assert.That(2 * foot.Way, Is.EqualTo(new Vector3D(mistakes[0], mistakes[1], mistakes[2])), "the way in space has the same numbers");
            Assert.That(foot.Sum, Is.EqualTo(sum / 4.0));
            Assert.That(foot.Distance * foot.Distance, Is.EqualTo(foot.Sum).Within(1e-12), "the same number as an area and as the square of a distance");
            Assert.That(foot.IsFoot, Is.EqualTo((m, n) == (4, 2)), $"{foot}");
            sums.Add(sum);
        }

        sums.Sort();
        Assert.That((sums[0] / 4.0, sums[1] / 4.0), Is.EqualTo((1.5, 2.0)));
        Assert.That(new Foot(2, 1).End, Is.EqualTo(new Vector3D(1, 3, 5)));
        Assert.That(Foot.Farthest, Is.EqualTo(new Vector3D(2, 5, 8)));
    }

    // Both experiments and the library agree about the best line.
    [Test]
    public void TheFootIsTheBestLine()
    {
        BestLine best = BestLine.Through([new(0, Foot.Goal.X), new(1, Foot.Goal.Y), new(2, Foot.Goal.Z)])!;
        Assert.That(new[] { best.Slope, best.AtZero, best.SumOfSquares }, Is.EqualTo(new[] { 2, 1, 1.5 }).Within(1e-12));
    }

    [Test]
    public void TheTwoDirectionsShowWhatTheySay()
    {
        var normal = new Vector3D(-1, 2, -1);
        Assert.That((normal.Dot(Foot.A), normal.Dot(Foot.B)), Is.EqualTo((0.0, 0.0)), "it stands at a right angle to the sheet");

        Assert.That(Foot.AlongSheet.Dot(normal), Is.Zero, "along the sheet, the sheet is a line");
        Assert.That(Foot.AlongSheet.Dot(Foot.B), Is.Zero, "and the sign for the right angle, between b and the way, is seen as it is");
        Assert.That(Foot.AlongSheet.Dot(new Foot(2, 1).Way), Is.Zero);

        double degrees = double.RadiansToDegrees(Math.Asin(Foot.Slanted.Dot(normal) / Foot.Slanted.Length / normal.Length));
        Assert.That(degrees, Is.InRange(25, 45), "slanted, one looks neither at the edge of the sheet nor straight down on it");

        // Where the goal seems to be on the sheet: goal + t · direction = m · a + n · b.
        double t = -Foot.Goal.Dot(normal) / Foot.Slanted.Dot(normal);
        Vector3D seen = Foot.Goal + t * Foot.Slanted;
        (double n, double m) = (seen.X, seen.Y - seen.X);
        Assert.That(m is < 0 or > Foot.LargestM || n is < 0 or > Foot.LargestN, Is.True, $"slanted, the goal lies beside the sheet, and not behind it at m = {m}, n = {n}");
    }

    [Test]
    public void TheSecondExperimentSaysWhatThereIsToSee()
    {
        Assert.That(new Foot(2, 1).Sentences(Lang.En), Is.EqualTo(new[]
        {
            "The squares add up to 1.5.",
            "In space, the mix is about\u00A01.22 away from the goal. The square of that is 1.5 too.",
            "There is no shorter way: this one is at a right angle to both arrows.",
        }));
        Assert.That(new Foot(2, 1).Sentences(Lang.De), Is.EqualTo(new[]
        {
            "Die Quadrate ergeben zusammen 1,5.",
            "Im Raum ist die Mischung etwa\u00A01,22 vom Ziel entfernt. Das Quadrat davon ist auch 1,5.",
            "Kürzer geht es nicht: Der Weg steht im rechten Winkel zu beiden Pfeilen.",
        }));
        Assert.That(new Foot(2.5, 0.5).Sentences(Lang.En).Skip(1), Is.EqualTo(new[]
        {
            "In space, the mix is about\u00A01.41 away from the goal. The square of that is 2 too.",
            "There is a shorter way: this one is not at a right angle to both arrows.",
        }));
        Assert.That(new Foot(1, 1.5).Sentences(Lang.De)[1], Does.StartWith("Im Raum ist die Mischung etwa\u00A02,06 vom Ziel entfernt"));

        foreach (Lang lang in Enum.GetValues<Lang>())
        {
            string right = lang.Pick("at a right angle to the sheet", "im rechten Winkel zur Ebene");
            foreach (Foot foot in Sliders.Select(sliders => new Foot(sliders.M / 2.0, sliders.N / 2.0)))
            {
                Assert.That(foot.Description(lang).Contains(right), Is.EqualTo(foot.IsFoot), "whoever cannot see the sign is told about it, and only then");
                Assert.That(foot.Sentences(lang)[2].Contains(lang.Pick("is not", "steht nicht")), Is.Not.EqualTo(foot.IsFoot));
            }
        }
    }
}
