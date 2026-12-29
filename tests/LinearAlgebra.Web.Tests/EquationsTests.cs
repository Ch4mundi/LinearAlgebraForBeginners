using System.Text.RegularExpressions;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;
using LinearAlgebra.Web.Components;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 8: what its experiments allow and say, and what its text claims about them, tried with every place, every position of a slider and every step. Whether
/// everything is connected to the right buttons is tried by tools/try/equations.mjs.
/// </summary>
public class EquationsTests
{
    // ---- An equation ----

    [Test]
    public void AnEquationIsWrittenAsAtSchool()
    {
        (Equation Equation, string Text)[] all =
        [
            (new(2, 1, 5), "2x + y = 5"),
            (new(1, 0, 2), "x = 2"),
            (new(0, -1, -1), "−y = −1"),
            (new(4, -2.5, 10), "4x − 2.5y = 10"),
            (new(-2, -1, -3, -13), "−2x − y − 3z = −13"),
            (new(0, 1, 2, 8), "y + 2z = 8"),
            (new(0, 0, 3, 9), "3z = 9"),
            (new(0, 0, 0, 1), "0 = 1"),
        ];
        foreach ((Equation equation, string text) in all)
        {
            Assert.That((Text([equation.Text(Lang.En)]), Text([equation.Text(Lang.De)])), Is.EqualTo((text, text.Replace('.', ','))));
            Assert.That(equation.Parts(Lang.En), Has.Count.EqualTo(3), "each unknown has its column");
        }

        Assert.That(new Equation(0, 1, -2, 8).Parts(Lang.En), Is.EqualTo(new[] { "", "y", "−\u00A02z" }));
        Assert.That(Text([Lines.First.With(Lang.De, -1.5, 4.5)]), Is.EqualTo("2 · (−1,5) + 4,5 = 1,5"));
        Assert.That(Text([new Equation(1, 2, 7).With(Lang.En, -1, -0.5)]), Is.EqualTo("−1 + 2 · (−0.5) = −2"));
    }

    [Test]
    public void TheLineOfAnEquationGoesThroughPlacesThatFit()
    {
        foreach (Equation equation in (Equation[])[Lines.First, .. Lines.Seconds, .. TwoViews.Pairs.SelectMany(pair => new[] { pair.One, pair.Other }), new(1, 0, 2), new(0, -1, -1), new(1, -1, 1)])
        {
            Vector2D through = equation.OfX != 0 ? equation.AtHeight(1.25) : equation.AtWidth(1.25);
            Assert.That(equation.Fits(through) && equation.Fits(through + equation.Direction) && equation.Fits(through - 3 * equation.Direction), $"{equation}");
            Assert.That(equation.Direction.Dot(new(equation.OfX, equation.OfY)), Is.EqualTo(0), "at a right angle, as the text says");
            Assert.That(equation.Direction.Y, Is.GreaterThanOrEqualTo(0), "so that the right side of the line is on the right of the plane");
            if (equation.OfX != 0 && equation.OfY != 0)
            {
                Assert.That(equation.Fits(equation.AtWidth(1.25)));
            }
        }
    }

    // ---- Which places fit? ----

    // The equations once more, without the code of the app.
    private static readonly Func<double, double, bool>[] s_seconds = [(x, y) => x + y == 3, (x, y) => 4 * x + 2 * y == 10, (x, y) => 4 * x + 2 * y == 6];

    private static readonly Vector2D[] s_places = [.. from x in Enumerable.Range(-4, 17) from y in Enumerable.Range(-2, 13) select new Vector2D(x / 2.0, y / 2.0)];

    private static readonly Vector2D[] s_seven = [new(0, 5), new(0.5, 4), new(1, 3), new(1.5, 2), new(2, 1), new(2.5, 0), new(3, -1)];

    [Test]
    public void EveryPlaceOfTheRingAgainstEveryEquation()
    {
        Assert.That((Lines.Limits, Lines.Snap, s_places.Length), Is.EqualTo((new Area(-2, -1, 6, 5), 0.5, 17 * 13)), "these are all places that the ring can reach");
        foreach (Vector2D place in s_places)
        {
            Assert.That(Lines.First.Fits(place), Is.EqualTo(2 * place.X + place.Y == 5), $"{place}");
            for (int i = 0; i < 3; i++)
            {
                Assert.That(Lines.Seconds[i].Fits(place), Is.EqualTo(s_seconds[i](place.X, place.Y)), $"{place}, {Lines.Seconds[i]}");
            }
        }

        Assert.That(s_places.Where(Lines.First.Fits), Is.EqualTo(s_seven));
        Assert.That(s_seven.Where(Lines.Seconds[0].Fits), Is.EqualTo(new Vector2D[] { new(2, 1) }), "the prices from the beginning");
        Assert.That(s_places.Where(Lines.Seconds[1].Fits), Is.EqualTo(s_seven), "says nothing new");
        Assert.That(s_seven.Where(Lines.Seconds[2].Fits), Is.Empty, "contradicts");
        Assert.That(s_places.Count(Lines.Seconds[2].Fits), Is.EqualTo(7), "but it has places of its own");
        Assert.That(s_seven.Where(place => place.X <= 0 || place.Y <= 0), Is.EqualTo(new Vector2D[] { new(0, 5), new(2.5, 0), new(3, -1) }), "a price of 0 or −1, as the text says");
        Assert.That(s_seven.SelectMany(place => new[] { place.X, place.Y }).Where(price => price <= 0).Distinct(), Is.EquivalentTo(new[] { 0.0, -1.0 }));
    }

    [Test]
    public void TheLineAppearsAfterThreeDifferentPlaces()
    {
        Lines lines = Lines.Beginning;
        Assert.That((lines.HasFirstLine, lines.Found.Count, Lines.First.Fits(lines.Place)), Is.EqualTo((false, 0, false)));
        foreach (Vector2D place in new Vector2D[] { new(0, 5), new(0, 4.5), new(0, 5), new(1, 3), new(0, 5), new(1, 3), new(4, 4) })
        {
            lines = lines.Try(place);
            Assert.That((lines.Place, lines.HasFirstLine), Is.EqualTo((place, false)));
        }

        Assert.That(lines.Found, Is.EqualTo(new Vector2D[] { new(0, 5), new(1, 3) }), "each one once, and only those that fit");
        lines = lines.Try(new(3, -1));
        Assert.That((lines.HasFirstLine, lines.HasSecondLine), Is.EqualTo((true, false)));
        Assert.That(lines.Try(new(0, 0)).HasFirstLine, "it stays");
        Assert.That((Lines.Beginning.HasFirstLine, Lines.Beginning.Found.Count), Is.EqualTo((false, 0)), "until it begins again");
    }

    [Test]
    public void TheSecondEquationNeedsThreePlacesOfItsOwn()
    {
        Lines one = Lines.Beginning.Try(new(2, 1));
        Lines both = one.Choose(Lines.Seconds[0]);
        Assert.That((both.FoundForFirst.Count, both.FoundForSecond.Count), Is.EqualTo((1, 1)), "where the ring is counts for both");
        Assert.That(Lines.Beginning.Try(new(1, 2)).Choose(Lines.Seconds[0]).FoundForSecond, Is.EqualTo(new Vector2D[] { new(1, 2) }), "also if the ring was there before the equation");
        both = both.Try(new(3, 0)).Try(new(3, 0));
        Assert.That((both.FoundForFirst.Count, both.FoundForSecond.Count, both.HasSecondLine), Is.EqualTo((1, 2, false)));
        both = both.Try(new(0, 3));
        Assert.That((both.HasFirstLine, both.HasSecondLine), Is.EqualTo((false, true)));
        Assert.That(both.Choose(null).HasSecondLine, Is.False);
        Assert.That(both.Choose(Lines.Seconds[2]).HasSecondLine, Is.False);

        Lines first = Lines.Beginning.Try(s_seven[0]).Try(s_seven[1]).Try(s_seven[2]);
        Assert.That(first.Choose(Lines.Seconds[1]).HasSecondLine, "the same places fit, so the same line is there at once");
        Assert.That(first.Choose(Lines.Seconds[0]).HasSecondLine, Is.False);
        Assert.That(first.Choose(Lines.Seconds[0]).HasFirstLine);
    }

    [Test]
    public void TheLinesCanBeShownWithoutLooking()
    {
        Lines shown = Lines.Beginning.Show();
        Assert.That((shown.HasFirstLine, shown.HasSecondLine), Is.EqualTo((true, false)));
        shown = shown.Choose(Lines.Seconds[2]);
        Assert.That((shown.HasFirstLine, shown.HasSecondLine), Is.EqualTo((true, false)), "the second line only appears if it is asked for");
        shown = shown.Show();
        Assert.That((shown.HasFirstLine, shown.HasSecondLine, shown.FoundForFirst.Count), Is.EqualTo((true, true, 0)));
        Assert.That(shown.Choose(Lines.Seconds[0]).HasSecondLine, Is.False);
    }

    // Lines that cross, are the same or never meet are the three cases of chapter 2.
    [Test]
    public void TheThreeCases()
    {
        SolutionKind[] expected = [SolutionKind.One, SolutionKind.Endless, SolutionKind.None];
        for (int i = 0; i < 3; i++)
        {
            Equation second = Lines.Seconds[i];
            Assert.That(Lines.Beginning.Choose(second).Common, Is.EqualTo(expected[i]), $"{second}");
            Assert.That(Elimination.Solve(new Matrix(new[,] { { 2.0, 1 }, { second.OfX, second.OfY } }), [5, second.Right]).Kind, Is.EqualTo(expected[i]), $"{second}");
        }

        Assert.That(Lines.Beginning.Common, Is.Null);
    }

    [Test]
    public void TheSentencesOfTheFirstExperiment()
    {
        AssertSentences(Lines.Beginning.Sentences, "2 · 1 + 1 = 3, not 5.", "2 · 1 + 1 = 3 und nicht 5.");
        AssertSentences(Lines.Beginning.Try(new(3, -1)).Sentences, "2 · 3 + (−1) = 5. That fits.", "2 · 3 + (−1) = 5. Das passt.");
        AssertSentences(Lines.Beginning.Choose(Lines.Seconds[1]).Try(new(-0.5, 1.5)).Sentences,
            "Equation 1: 2 · (−0.5) + 1.5 = 0.5, not 5. Equation 2: 4 · (−0.5) + 2 · 1.5 = 1, not 10.",
            "Gleichung 1: 2 · (−0,5) + 1,5 = 0,5 und nicht 5. Gleichung 2: 4 · (−0,5) + 2 · 1,5 = 1 und nicht 10.");
        Lines crossing = Lines.Beginning.Choose(Lines.Seconds[0]).Try(new(2, 1));
        AssertSentences(crossing.Sentences,
            "Equation 1: 2 · 2 + 1 = 5. That fits. Equation 2: 2 + 1 = 3. That fits. So (2, 1) fits both.",
            "Gleichung 1: 2 · 2 + 1 = 5. Das passt. Gleichung 2: 2 + 1 = 3. Das passt. (2 | 1) passt also zu beiden.");
        AssertSentences(crossing.Show().Sentences,
            "Equation 1: 2 · 2 + 1 = 5. That fits. Equation 2: 2 + 1 = 3. That fits. So (2, 1) fits both: here the lines cross.",
            "Gleichung 1: 2 · 2 + 1 = 5. Das passt. Gleichung 2: 2 + 1 = 3. Das passt. (2 | 1) passt also zu beiden: Hier kreuzen sich die Geraden.");
        AssertSentences(crossing.Choose(Lines.Seconds[1]).Show().Sentences,
            "Equation 1: 2 · 2 + 1 = 5. That fits. Equation 2: 4 · 2 + 2 · 1 = 10. That fits. So (2, 1) fits both, like every place on this line.",
            "Gleichung 1: 2 · 2 + 1 = 5. Das passt. Gleichung 2: 4 · 2 + 2 · 1 = 10. Das passt. (2 | 1) passt also zu beiden, wie jeder Ort auf dieser Geraden.");
        AssertSentences(crossing.Choose(Lines.Seconds[2]).Show().Sentences,
            "Equation 1: 2 · 2 + 1 = 5. That fits. Equation 2: 4 · 2 + 2 · 1 = 10, not 6. The lines never meet, so no place fits both.",
            "Gleichung 1: 2 · 2 + 1 = 5. Das passt. Gleichung 2: 4 · 2 + 2 · 1 = 10 und nicht 6. Die Geraden treffen sich nie, also passt kein Ort zu beiden.");
    }

    // At every place and with every second equation, the sentence says the truth, and nothing about a line that cannot be seen yet.
    [Test]
    public void EverySentenceIsTrue([Values(0, 1, 2)] int second, [Values] bool isShown)
    {
        foreach (Vector2D place in s_places)
        {
            Lines lines = Lines.Beginning.Choose(Lines.Seconds[second]).Try(place);
            string text = Text((isShown ? lines.Show() : lines).Sentences(Lang.En));
            (bool one, bool other) = (2 * place.X + place.Y == 5, s_seconds[second](place.X, place.Y));
            Assert.That(text.Split("That fits.").Length - 1, Is.EqualTo((one ? 1 : 0) + (other ? 1 : 0)), $"{place}");
            Assert.That(text.Contains("fits both") && !text.Contains("no place fits both"), Is.EqualTo(one && other), $"{place}");
            Assert.That(text.Contains("the lines cross"), Is.EqualTo(isShown && second == 0 && one && other), $"{place}");
            Assert.That(text.Contains("like every place"), Is.EqualTo(isShown && second == 1 && one), $"{place}");
            Assert.That(text.Contains("The lines never meet"), Is.EqualTo(isShown && second == 2), $"{place}");
        }
    }

    // ---- Lines or arrows ----

    private static IEnumerable<(double X, double Y)> Sliders => from x in Enumerable.Range(0, 7) from y in Enumerable.Range(0, 7) select (x / 2.0, y / 2.0);

    // Rows and columns, written down once more: what the arrows are, where they should lead, and the solution.
    [TestCase(0, 2, 1, 1, 1, 5, 3, 2, 1)]
    [TestCase(1, 1, 1, 2, 1, 7, 4, 1, 3)]
    public void BothViewsAgreeAtEveryPositionOfTheSliders(int pair, double a1, double a2, double b1, double b2, double c1, double c2, double solutionX, double solutionY)
    {
        Assert.That((TwoViews.Step, TwoViews.Largest, TwoViews.Pairs.Count), Is.EqualTo((0.5, 3.0, 2)));
        List<(double, double)> solved = [];
        foreach ((double x, double y) in Sliders)
        {
            TwoViews lines = TwoViews.Beginning with { Pair = TwoViews.Pairs[pair], X = x, Y = y }, arrows = lines with { AsArrows = true };
            Assert.That((arrows.Pair.A, arrows.Pair.B, arrows.Pair.Goal), Is.EqualTo((new Vector2D(a1, a2), new Vector2D(b1, b2), new Vector2D(c1, c2))));
            Assert.That((arrows.Corner, arrows.End), Is.EqualTo((new Vector2D(x * a1, x * a2), new Vector2D(x * a1 + y * b1, x * a2 + y * b2))));
            Assert.That(lines.Place, Is.EqualTo(new Vector2D(x, y)));

            bool isOnBothLines = a1 * x + b1 * y == c1 && a2 * x + b2 * y == c2;
            Assert.That((lines.IsSolved, arrows.IsSolved, arrows.End == arrows.Pair.Goal), Is.EqualTo((isOnBothLines, isOnBothLines, isOnBothLines)), $"{x}, {y}");
            Assert.That(lines.Sentences(Lang.De), Is.EqualTo(arrows.Sentences(Lang.De)), "the same sentence in both views");
            Assert.That(Text(lines.Sentences(Lang.En)).Contains("solution"), Is.EqualTo(isOnBothLines));
            if (isOnBothLines)
            {
                solved.Add((x, y));
            }

            foreach (Vector2D place in new[] { arrows.Corner, arrows.End, arrows.Pair.Goal, lines.Place })
            {
                Assert.That(place.X >= TwoViews.Area.XMin + 0.3 && place.X <= TwoViews.Area.XMax - 0.3 && place.Y >= TwoViews.Area.YMin + 0.3 && place.Y <= TwoViews.Area.YMax - 0.3, $"{place} can be seen");
            }
        }

        Assert.That(solved, Is.EqualTo(new[] { (solutionX, solutionY) }), "exactly one position");
        Assert.That(Elimination.Solve(new Matrix(new[,] { { a1, b1 }, { a2, b2 } }), [c1, c2]).Values, Is.EqualTo(new[] { solutionX, solutionY }).Within(1e-12));
    }

    // On a phone, a name is up to 0.7 squares wide to each side, and it stands between 0.65 and 1.4 squares above or below its goal.
    [Test]
    public void TheNameOfTheGoalHidesNoArrow([Values(0, 1)] int pair)
    {
        foreach ((double x, double y) in Sliders)
        {
            TwoViews state = TwoViews.Beginning with { Pair = TwoViews.Pairs[pair], X = x, Y = y, AsArrows = true };
            Vector2D goal = state.Pair.Goal;
            (double from, double to) = state.IsGoalNameBelow ? (-1.4, -0.65) : (0.65, 1.4);
            bool IsHidden(Vector2D place) => Math.Abs(place.X - goal.X) < 0.7 && place.Y - goal.Y > from && place.Y - goal.Y < to;
            // In 1200 steps, because an arrow can go through the goal after a third of its way
            Vector2D[] path = [.. Enumerable.Range(0, 1201).SelectMany(i => new[] { i / 1200.0 * state.Corner, state.Corner + i / 1200.0 * (state.End - state.Corner) })];
            Assert.That(IsHidden(state.End), Is.False, $"the end for {x}, {y}");
            // An arrow that goes on through the goal passes on both sides of it. Then the name hides a part of its way, wherever it stands.
            bool goesOn = state.End != goal && path.Any(place => (place - goal).Length < 1e-9);
            Assert.That(!goesOn && path.Any(IsHidden), Is.False, $"the way for {x}, {y}");
        }
    }

    // Whoever exchanges rows and columns gets the same arrows in the first pair. So there has to be another one.
    [Test]
    public void OnlyTheSecondPairTellsRowsFromColumns()
    {
        Assert.That(TwoViews.Pairs.Select(pair => pair.A.Y == pair.B.X), Is.EqualTo(new[] { true, false }));
        Assert.That((TwoViews.Beginning.IsSolved, (TwoViews.Beginning with { Pair = TwoViews.Pairs[1] }).IsSolved), Is.EqualTo((false, false)), "there is something to do");
    }

    [Test]
    public void TheSentencesOfTheSecondExperiment()
    {
        AssertSentences(TwoViews.Beginning.Sentences, "Equation 1: 2 · 1 + 1 = 3, not 5. Equation 2: 1 + 1 = 2, not 3.", "Gleichung 1: 2 · 1 + 1 = 3 und nicht 5. Gleichung 2: 1 + 1 = 2 und nicht 3.");
        AssertSentences((TwoViews.Beginning with { Pair = TwoViews.Pairs[1], Y = 3 }).Sentences,
            "Equation 1: 1 + 2 · 3 = 7. That fits. Equation 2: 1 + 3 = 4. That fits. So this is the solution: x is 1 and y is 3.",
            "Gleichung 1: 1 + 2 · 3 = 7. Das passt. Gleichung 2: 1 + 3 = 4. Das passt. Das ist also die Lösung: x ist 1 und y ist 3.");
        Assert.That((Text([TwoViews.Pairs[1].Text(Lang.En)]), Text([TwoViews.Pairs[1].Text(Lang.De)])), Is.EqualTo(("x + 2y = 7 and x + y = 4", "x + 2y = 7 und x + y = 4")));
    }

    // ---- The line that turns ----

    [Test]
    public void TakingAwayTurnsTheLineAroundTheCrossing()
    {
        Assert.That(TurningLines.Turned.Select(equation => Text([equation.Text(Lang.En)])), Is.EqualTo(new[] { "2x + y = 5", "x = 2", "−y = −1" }));
        Assert.That(TurningLines.Crossing, Is.EqualTo(new Vector2D(2, 1)));
        Assert.That(TurningLines.Turned.All(equation => equation.Fits(TurningLines.Crossing)) && Lines.Seconds[0].Fits(TurningLines.Crossing));
        Assert.That(TurningLines.Turned.Select(equation => equation.Direction.Direction), Is.Unique);
    }

    // The step can be undone, and it neither loses a solution nor adds one: at no place is there a difference.
    [Test]
    public void TakingAwayChangesNoSolution()
    {
        foreach ((Equation second, double times) in from second in Lines.Seconds from times in new[] { 1, 2, -1, 0.5 } select (second, times))
        {
            Equation left = Lines.First.Minus(times, second);
            Assert.That(left.Minus(-times, second), Is.EqualTo(Lines.First));
            Assert.That(s_places.Where(place => second.Fits(place) && left.Fits(place)), Is.EqualTo(s_places.Where(place => second.Fits(place) && Lines.First.Fits(place))));
        }
    }

    // ---- One unknown after the other ----

    // Worked out by hand: how often, and what the equations are after each step, as numbers of x, y, z and the right side.
    private static readonly (int[] Times, double[][][] After)[] s_lists =
    [
        ([2, 1, 1],
        [
            [[1, 1, 1, 6], [2, 3, 1, 11], [1, 2, 3, 14]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [1, 2, 3, 14]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [0, 1, 2, 8]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [0, 0, 3, 9]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [0, 0, 1, 3]],
            [[1, 1, 1, 6], [0, 1, 0, 2], [0, 0, 1, 3]],
            [[1, 0, 0, 1], [0, 1, 0, 2], [0, 0, 1, 3]],
        ]),
        ([2, 3, 1],
        [
            [[1, 1, 1, 6], [2, 3, 1, 11], [3, 4, 2, 17]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [3, 4, 2, 17]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [0, 1, -1, -1]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [0, 0, 0, 0]],
        ]),
        ([2, 3, 1],
        [
            [[1, 1, 1, 6], [2, 3, 1, 11], [3, 4, 2, 18]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [3, 4, 2, 18]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [0, 1, -1, 0]],
            [[1, 1, 1, 6], [0, 1, -1, -1], [0, 0, 0, 1]],
        ]),
    ];

    private static double[] Numbers(Equation equation) => [equation.OfX, equation.OfY, equation.OfZ, equation.Right];

    [Test]
    public async Task TheFrameIsAroundTheEquationThatChanges()
    {
        await using LiveRenderer page = await LiveRenderer.ShowAsync<StepsDemo>(new() { [nameof(StepsDemo.Lang)] = Lang.En });
        string html = await page.HtmlAsync();
        Assert.That(html, Does.Contain("Take equation 1 away from equation 2"));
        Assert.That(Regex.Matches(html, """<div class="row changes"[^>]*aria-label="([^":]*):""").Select(row => row.Groups[1].Value), Is.EqualTo(new[] { "Equation 2" }));
    }

    [Test]
    public void EveryStepOfEveryList([Values(0, 1, 2)] int list)
    {
        (int[] times, double[][][] after) = s_lists[list];
        var state = new ThreeUnknowns(list);
        for (int step = 0; step < after.Length; step++)
        {
            Assert.That(state.Equations.Select(Numbers), Is.EqualTo(after[step]), $"after {step} steps");
            Assert.That((state.Done, state.Times, state.IsGoingDown, state.IsFinished), Is.EqualTo((step, 0, step < 3, step == after.Length - 1)));
            if (step == after.Length - 1)
            {
                break;
            }

            if (step < 3)
            {
                Assert.That(Enumerable.Range(0, ThreeUnknowns.Largest + 1).Where(count => state.Take(count).CanWrite), Is.EqualTo(new[] { times[step] }), "exactly one position of the slider");
                foreach (int wrong in Enumerable.Range(0, ThreeUnknowns.Largest + 1).Where(count => count != times[step]))
                {
                    Assert.That(state.Take(wrong).Write(), Is.EqualTo(state.Take(wrong)), "nothing can go wrong");
                }

                state = state.Take(times[step]);
                Assert.That(Numbers(state.New!), Is.EqualTo(after[step + 1][step == 0 ? 1 : 2]), "it can be seen before it is written down");
            }

            Assert.That(state.CanWrite);
            ThreeUnknowns next = state.Write();
            Assert.That(next.Back(), Is.EqualTo(state), "back to exactly where it was, the slider as well");
            state = next;
        }

        Assert.That((state.CanWrite, state.Write(), state.New), Is.EqualTo((false, state, (Equation?)null)));
        Assert.That(after.SelectMany(equations => equations).SelectMany(equation => equation).Max(Math.Abs), Is.LessThanOrEqualTo(18));
        for (int step = after.Length - 1; step > 0; step--)
        {
            state = state.Back();
            Assert.That(state.Equations.Select(Numbers), Is.EqualTo(after[step - 1]), "every step can be undone");
        }

        Assert.That((state.Back(), state.Times), Is.EqualTo((state, times[0])), "at the beginning there is nothing to undo");
    }

    [Test]
    public void TheResultsAreRight()
    {
        SolutionKind[] kinds = [SolutionKind.One, SolutionKind.Endless, SolutionKind.None];
        double[][] solutions = [[1, 2, 3], [3, 1, 2]];
        for (int list = 0; list < 3; list++)
        {
            double[][] original = s_lists[list].After[0];
            double[,] matrix = new double[3, 3];
            foreach ((int row, int column) in from row in Enumerable.Range(0, 3) from column in Enumerable.Range(0, 3) select (row, column))
            {
                matrix[row, column] = original[row][column];
            }

            Solution solution = Elimination.Solve(new Matrix(matrix), [.. original.Select(equation => equation[3])]);
            Assert.That(solution.Kind, Is.EqualTo(kinds[list]));
            Assert.That(new ThreeUnknowns(list, 3).Kind, Is.EqualTo(kinds[list]));
            Assert.That(new ThreeUnknowns(list, 2, 1).Kind, Is.Null, "not before it has been written down");
            bool[] fits = [.. solutions.Select(numbers => original.All(equation => equation[0] * numbers[0] + equation[1] * numbers[1] + equation[2] * numbers[2] == equation[3]))];
            Assert.That(fits, Is.EqualTo(new[] { list != 2, list == 1 }), "in all three equations of the beginning");
            if (list == 0)
            {
                Assert.That(solution.Values, Is.EqualTo(solutions[0]).Within(1e-12));
            }
        }

        Assert.That(Numbers(ThreeUnknowns.Thirds[1]), Is.EqualTo(Numbers(ThreeUnknowns.First).Zip(Numbers(ThreeUnknowns.Second), (one, other) => one + other)), "the sum of the other two, as the text says");
    }

    [Test]
    public void TheSentencesOnTheWayDown()
    {
        ThreeUnknowns state = ThreeUnknowns.Beginning;
        AssertSentences(state.Sentences, "Nothing has been taken away yet.", "Noch ist nichts abgezogen.");
        AssertSentences(state.Take(1).Sentences, "Not often enough: x is left.", "Noch nicht oft genug: x bleibt übrig.");
        AssertSentences(state.Take(2).Sentences, "x has disappeared. Write the new equation down: it takes the place of equation 2.", "x ist verschwunden. Schreib die neue Gleichung auf: Sie ersetzt Gleichung 2.");
        AssertSentences(state.Take(3).Sentences, "Too often: −x is left.", "Zu oft: −x bleibt übrig.");
        AssertSentences(state.Take(4).Sentences, "Too often: −2x is left.", "Zu oft: −2x bleibt übrig.");
        AssertSentences(new ThreeUnknowns(1, 1, 1).Sentences, "Not often enough: 2x is left.", "Noch nicht oft genug: 2x bleibt übrig.");
        AssertSentences(new ThreeUnknowns(1, 2, 1).Sentences,
            "y has disappeared, and z with it. 0 = 0 is always true: it says nothing new. Write the new equation down: it takes the place of equation 3.",
            "y ist verschwunden und z gleich mit. 0 = 0 stimmt immer: Das sagt nichts Neues. Schreib die neue Gleichung auf: Sie ersetzt Gleichung 3.");
        AssertSentences(new ThreeUnknowns(2, 2, 1).Sentences,
            "y has disappeared, and z with it. 0 = 1 can never be true. Write the new equation down: it takes the place of equation 3.",
            "y ist verschwunden und z gleich mit. 0 = 1 kann nie stimmen. Schreib die neue Gleichung auf: Sie ersetzt Gleichung 3.");

        Assert.That(new[] { 0, 1, 2 }.Select(done => new ThreeUnknowns(0, done).Task(Lang.En)), Is.EqualTo(new[]
        {
            "Take equation 1 away from equation 2 so often that x disappears.", "Take equation 1 away from equation 3 so often that x disappears.", "Take equation 2 away from equation 3 so often that y disappears.",
        }));
        Assert.That(new[] { 0, 1, 2 }.Select(done => new ThreeUnknowns(0, done).Task(Lang.De)), Is.EqualTo(new[]
        {
            "Zieh Gleichung 1 so oft von Gleichung 2 ab, dass x verschwindet.", "Zieh Gleichung 1 so oft von Gleichung 3 ab, dass x verschwindet.", "Zieh Gleichung 2 so oft von Gleichung 3 ab, dass y verschwindet.",
        }));
    }

    [Test]
    public void TheSentencesFromTheBottomUp()
    {
        AssertSentences(new ThreeUnknowns(0, 3).Sentences, "The equations look like stairs now. The last one only has z left: 3z = 9.", "Die Gleichungen sehen jetzt aus wie eine Treppe. In der letzten gibt es nur noch z: 3z = 9.");
        AssertSentences(new ThreeUnknowns(0, 4).Sentences, "Both sides divided by 3: z = 3.", "Beide Seiten durch 3 geteilt: z = 3.");
        AssertSentences(new ThreeUnknowns(0, 5).Sentences, "Equation 2: y − 3 = −1, so y = 2.", "Gleichung 2: y − 3 = −1, also y = 2.");
        AssertSentences(new ThreeUnknowns(0, 6).Sentences, "Equation 1: x + 2 + 3 = 6, so x = 1. There is exactly one solution: x = 1, y = 2 and z = 3.", "Gleichung 1: x + 2 + 3 = 6, also x = 1. Es gibt genau eine Lösung: x = 1, y = 2 und z = 3.");
        AssertSentences(new ThreeUnknowns(1, 3).Sentences,
            "0 = 0 is always true: it says nothing new. So there are endlessly many solutions. Two of them for x, y and z: 1, 2, 3 and 3, 1, 2.",
            "0 = 0 stimmt immer: Das sagt nichts Neues. Also gibt es unendlich viele Lösungen. Zwei davon für x, y und z: 1, 2, 3 und 3, 1, 2.");
        AssertSentences(new ThreeUnknowns(2, 3).Sentences,
            "0 = 1 can never be true. So no three numbers fit all three equations: there is no solution.",
            "0 = 1 kann nie stimmen. Also passen keine drei Zahlen zu allen drei Gleichungen: Es gibt keine Lösung.");

        Assert.That(Enumerable.Range(0, 7).Select(done => Text([new ThreeUnknowns(0, done).Action(Lang.En)])), Is.EqualTo(new[] { "Write it down", "Write it down", "Write it down", "Divide by 3", "Put in z = 3", "Put in both", "Put in both" }));
        Assert.That(Enumerable.Range(0, 7).Select(done => Text([new ThreeUnknowns(0, done).Action(Lang.De)])), Is.EqualTo(new[] { "Aufschreiben", "Aufschreiben", "Aufschreiben", "Durch 3 teilen", "z = 3 einsetzen", "Beide einsetzen", "Beide einsetzen" }));
        Assert.That(new ThreeUnknowns(2, 3).Action(Lang.De), Is.EqualTo("Aufschreiben"));
        Assert.That((new ThreeUnknowns(0, 4).Task(Lang.De), new ThreeUnknowns(1, 3).Task(Lang.De)), Is.EqualTo(("Jetzt von unten nach oben: Die letzte Gleichung kommt zuerst.", "Fertig. „Zurück“ macht den letzten Schritt rückgängig.")));
        Assert.That((new ThreeUnknowns(0, 4).Task(Lang.En), new ThreeUnknowns(1, 3).Task(Lang.En)), Is.EqualTo(("Now from the bottom up: the last equation comes first.", "Finished. “Back” undoes the last step.")));
    }

    // ---- What the text says besides ----

    [Test]
    public void TheAnswersToTheQuestions()
    {
        Solution first = Elimination.Solve(new Matrix(new double[,] { { 1, 1 }, { 1, -1 } }), [5, 1]);
        Assert.That(first.Values, Is.EqualTo(new double[] { 3, 2 }).Within(1e-12));
        Assert.That(Text([new Equation(1, 1, 5).Minus(1, new Equation(1, -1, 1)).Text(Lang.En)]), Is.EqualTo("2y = 4"));

        Equation one = new(1, 2, 4), nine = new(2, 4, 9), eight = new(2, 4, 8);
        Assert.That(Text([nine.Minus(2, one).Text(Lang.En)]), Is.EqualTo("0 = 1"));
        Assert.That((Lines.CommonOf(one, nine), Lines.CommonOf(one, eight)), Is.EqualTo((SolutionKind.None, SolutionKind.Endless)));

        Assert.That(Elimination.Solve(new Matrix(new double[,] { { 1, 1, 1 }, { 0, 1, 1 }, { 0, 0, 1 } }), [6, 5, 3]).Values, Is.EqualTo(new double[] { 1, 2, 3 }).Within(1e-12));
    }

    // The formula: the way back of chapter 7 leads from the right side to the two prices.
    [Test]
    public void TheInverseMatrixLeadsToTheSolution()
    {
        EquationPair pair = TwoViews.Pairs[0];
        Matrix2D matrix = new(pair.A, pair.B), back = new(new(1, -1), new(-1, 2));
        Assert.That((matrix.Determinant, matrix.TryInvert(out Matrix2D inverse), inverse), Is.EqualTo((1.0, true, back)));
        Assert.That(back * pair.Goal, Is.EqualTo(new Vector2D(2, 1)));
    }

    // "If the goal lies beside this line, there is none, and if it lies on it, there are endlessly many": with the columns of the other two receipts.
    [Test]
    public void AFlatMatrixHasNoneOrEndlesslyMany()
    {
        for (int i = 1; i < 3; i++)
        {
            EquationPair pair = new(Lines.First, Lines.Seconds[i]);
            Assert.That(new Matrix2D(pair.A, pair.B).IsFlat);
            bool isOnTheLine = pair.A.X * pair.Goal.Y == pair.A.Y * pair.Goal.X;
            Assert.That(Lines.CommonOf(pair.One, pair.Other), Is.EqualTo(isOnTheLine ? SolutionKind.Endless : SolutionKind.None));
            Assert.That(isOnTheLine, Is.EqualTo(i == 1));
        }
    }

    private static void AssertSentences(Func<Lang, IReadOnlyList<string>> sentences, string english, string german) =>
        Assert.That((Text(sentences(Lang.En)), Text(sentences(Lang.De))), Is.EqualTo((english, german)));

    /// <summary>Without the characters that keep a calculation or a place on one line.</summary>
    private static string Text(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");
}
