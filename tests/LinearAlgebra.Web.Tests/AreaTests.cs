using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 6: what its experiments allow and say, and what its text claims about them, tried with every pair of arrows that the rings can reach. The
/// areas are measured at the corners, and never with the determinant itself. Whether everything is connected to the right numbers is tried by
/// tools/try/area.mjs.
/// </summary>
public class AreaTests
{
    // ---- Larger, turned over, gone ----

    /// <summary>Every place for the tip of an arrow.</summary>
    private static readonly Vector2D[] Tips = [.. from x in Enumerable.Range(-4, 9) from y in Enumerable.Range(-3, 7) select new Vector2D(x / 2.0, y / 2.0)];

    private static readonly Matrix2D[] Pairs = [.. from a in Tips from b in Tips select new Matrix2D(a, b)];

    [Test]
    public void TheSentenceSaysWhatTheCornersSay()
    {
        var sizes = new Dictionary<double, int>();
        foreach (Matrix2D pair in Pairs)
        {
            double area = AreaOf(Moved.Square(pair));
            sizes[area] = sizes.GetValueOrDefault(area) + 1;
            (string english, string german) = (Growth.Describe(Lang.En, pair), Growth.Describe(Lang.De, pair));

            if (pair == Matrix2D.Resting)
            {
                Assert.That((english, german), Is.EqualTo((
                    "The plane is at rest, and every area is as large as at the beginning.",
                    "Die Ebene ist in Ruhe, und jede Fläche ist so groß wie am Anfang.")));
                continue;
            }

            string size = Math.Abs(area).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            (string English, string German) expected = area == 0
                ? ("Nothing is left of any area: the plane is flat.", "Von keiner Fläche ist etwas übrig: Die Ebene ist flach.")
                : (Math.Abs(area) == 1 ? "Every area is as large as before" : $"Every area is now {size} times as large as before",
                   Math.Abs(area) == 1 ? "Jede Fläche ist so groß wie vorher" : $"Jede Fläche ist jetzt {size.Replace('.', ',')}-mal so groß wie vorher");
            if (area != 0)
            {
                expected = area < 0
                    ? (expected.English + ", and the plane has been turned over.", expected.German + ", und die Ebene ist umgeklappt.")
                    : (expected.English + ".", expected.German + ".");
            }

            Assert.That((english, german), Is.EqualTo(expected), $"{pair}");
        }

        Assert.That(Pairs, Has.Length.EqualTo(3969));
        Assert.That((sizes[3], sizes[-3], sizes[1], sizes[-1], sizes[0]), Is.EqualTo((108, 108, 208, 208, 385)));
        Assert.That((sizes.Keys.Min(), sizes.Keys.Max()), Is.EqualTo((-6, 6)));
        Assert.That(sizes.Keys, Has.All.Matches<double>(size => size * 4 == Math.Round(size * 4)), "at most two decimals");
    }

    // The reason that the text gives: every square of the grid becomes the same shape, and the F changes like the square.
    [Test]
    public void EveryAreaChangesByTheSameFactor()
    {
        double figure = AreaOf(Figure.F);
        foreach (Matrix2D pair in Pairs)
        {
            double square = AreaOf(Moved.Square(pair));
            Assert.That(AreaOf(Figure.Moved(pair, Figure.F)), Is.EqualTo(square * figure).Within(1e-12), $"{pair}");
            Assert.That(AreaOf(Figure.Moved(pair, [new(3, -2), new(4, -2), new(4, -1), new(3, -1)])), Is.EqualTo(square).Within(1e-12), "another square of the grid");
        }
    }

    [Test]
    public void EverythingCanAlwaysBeSeen()
    {
        (Area reach, Area area) = (Growth.Reach, Growth.Area);
        Assert.That((Tips.Min(tip => tip.X), Tips.Min(tip => tip.Y), Tips.Max(tip => tip.X), Tips.Max(tip => tip.Y)), Is.EqualTo((reach.XMin, reach.YMin, reach.XMax, reach.YMax)));
        foreach (Vector2D corner in Pairs.SelectMany(Moved.Square))
        {
            Assert.That(corner.X, Is.InRange(area.XMin + 0.2, area.XMax - 0.2));
            Assert.That(corner.Y, Is.InRange(area.YMin + 0.2, area.YMax - 0.2));
        }
    }

    /// <summary>What a single pair of arrows counts as.</summary>
    [Test]
    public void WhatCountsAsFound()
    {
        var other = 0;
        foreach (Matrix2D pair in Pairs)
        {
            double area = AreaOf(Moved.Square(pair));
            GrowthFinds found = default(GrowthFinds).Look(pair);
            Vector2D[] corners = Moved.Square(pair);
            double[] sides = [.. corners.Select((corner, i) => (corners[(i + 1) % 4] - corner).Length)];
            bool isSquare = Math.Abs((corners[2] - corners[0]).Length - (corners[3] - corners[1]).Length) < 1e-9 && sides.Max() - sides.Min() < 1e-9; // equal sides, equal diagonals

            Assert.That(found.Threefold, Is.EqualTo(area is 3 or -3 ? pair : (Matrix2D?)null), $"{pair}: turned over counts, too");
            Assert.That(found.IsThreefoldTwice, Is.False, "One way is not two.");
            Assert.That(found.IsOtherShape, Is.EqualTo(area is 1 or -1 && !isSquare), $"{pair}");
            Assert.That((found.IsTurnedOver, found.IsGone), Is.EqualTo((area < 0, area == 0)), $"{pair}");
            other += found.IsOtherShape ? 1 : 0;
        }

        Assert.That(other, Is.EqualTo(2 * 208 - 8), "Only the four quarter turns, mirrored or not, are still squares.");
    }

    [Test]
    public void TheSecondWayHasToBeAnotherOne()
    {
        Matrix2D first = new(new Vector2D(2, 0), new Vector2D(0, 1.5)), second = first with { Second = new Vector2D(1, 1.5) }, over = first with { First = new Vector2D(-2, 0) };
        GrowthFinds once = default(GrowthFinds).Look(first);
        Assert.That(once.Look(first).IsThreefoldTwice, Is.False, "the same again");
        Assert.That(once.Look(Matrix2D.Resting).Look(first).IsThreefoldTwice, Is.False, "the same again, with something else between");
        Assert.That(once.Look(second).IsThreefoldTwice);
        Assert.That(once.Look(over).IsThreefoldTwice);
        Assert.That(once.Look(over).Look(first).IsThreefoldTwice, "Found is found.");
    }

    [Test]
    public void WhatIsStillToFind()
    {
        Growth state = Growth.Beginning;
        Step(state, "Still to find: 3 times as large in two ways, another shape of the same size, turned over and flat.",
            "Noch zu finden: 3-mal so groß auf zwei Arten, eine andere Form mit gleicher Fläche, umgeklappt und flach.");
        state = state.Drag(1, new Vector2D(1, 1));
        Step(state, "Still to find: 3 times as large in two ways, turned over and flat.", "Noch zu finden: 3-mal so groß auf zwei Arten, umgeklappt und flach.");
        state = state.Drag(1, new Vector2D(1, 0));
        Step(state, "Still to find: 3 times as large in two ways and turned over.", "Noch zu finden: 3-mal so groß auf zwei Arten und umgeklappt.");
        state = state.Drag(0, new Vector2D(2, 0)).Drag(1, new Vector2D(0, 1.5));
        Step(state, "Still to find: 3 times as large in a second way and turned over.", "Noch zu finden: 3-mal so groß auf eine zweite Art und umgeklappt.");
        state = state.Drag(1, new Vector2D(-0.5, 1.5));
        Step(state, "Still to find: turned over.", "Noch zu finden: umgeklappt.");
        state = state.Drag(1, new Vector2D(0, -1));
        Step(state, "You have found everything.", "Du hast alles gefunden.");
        Assert.That(state.Matrix, Is.EqualTo(new Matrix2D(new Vector2D(2, 0), new Vector2D(0, -1))));

        static void Step(Growth state, string english, string german) =>
            Assert.That((state.Found.Progress(Lang.En), state.Found.Progress(Lang.De)), Is.EqualTo((english, german)));
    }

    // Chapter 5 ends with the question by how much some of its moves have made the F larger.
    [Test]
    public void TheMovesOfChapter5()
    {
        Assert.That(Moves.All.Select(move => (move.NameEn, Math.Round(AreaOf(Moved.Square(move.Matrix)), 12))), Is.EqualTo(new[]
        {
            ("turn", 1.0), ("slant", 1.0), ("mirror", -1.0), ("widen", 2.0), ("turn and enlarge", 2.0),
        }));
    }

    // In tenths, nobody can drag there. But chapter 7 may let visitors type them, and the determinant is not exactly 0 in doubles.
    [Test]
    public void FlatIsFlatAlsoWhenTheDeterminantMissesZeroByAHair()
    {
        var pair = new Matrix2D(new Vector2D(-2, -1.5), new Vector2D(-1.6, -1.2));
        Assert.That(pair.Determinant, Is.Not.EqualTo(0));
        Assert.That(Growth.Describe(Lang.En, pair), Is.EqualTo("Nothing is left of any area: the plane is flat."));
        Assert.That(default(GrowthFinds).Look(pair), Is.EqualTo(new GrowthFinds(null, false, false, IsTurnedOver: false, IsGone: true)));
    }

    // ---- Slide the cards ----

    private static readonly Cards[] Piles = [.. Enumerable.Range(Cards.Least, Cards.Most - Cards.Least + 1).Select(tenths => new Cards(tenths))];

    [Test]
    public void ThePileStaysAsHighAndAsLargeWhereverItIsPushed()
    {
        Assert.That(Piles, Has.Length.EqualTo(16));
        Assert.That(Cards.Upright, Is.EqualTo(new Vector2D(-1.5, 2)));
        Assert.That((Cards.Upright.Dot(Cards.A), Cards.Upright.Length, Cards.Base), Is.EqualTo((0, 2.5, 2.5)));
        foreach (Cards cards in Piles)
        {
            string where = $"pushed by {cards.Push}";
            Assert.That((cards.B - (new Vector2D(1, 2) + cards.Push * Cards.A)).Length, Is.LessThan(1e-12), where);
            Assert.That((cards.Shadow - new Vector2D(-0.6, 0.8)).Length, Is.LessThan(1e-12), where);
            Assert.That(cards.Height, Is.EqualTo(1).Within(1e-12), where);
            Assert.That(AreaOf([Vector2D.Zero, Cards.A, Cards.A + cards.B, cards.B]), Is.EqualTo(2.5).Within(1e-12), where);
            Assert.That(cards.IsRectangle, Is.EqualTo(cards.Tenths == -8), where);
        }
    }

    // The text says that no card changes, and that what sticks out on one side is missing on the other.
    [Test]
    public void EveryCardIsTheSameRectangleAndAllOfThemAreAsLargeAsTheParallelogram()
    {
        foreach (Cards cards in Piles)
        {
            for (int i = 0; i < Cards.Count; i++)
            {
                (Vector2D from, Vector2D to) = cards.Edge(i);
                Assert.That((to - from - 1.0 / Cards.Count * new Vector2D(-0.6, 0.8)).Length, Is.LessThan(1e-12), "at a right angle to a, and always as thick");
                Vector2D middle = 0.5 * (from + to);
                Assert.That((middle - (i + 0.5) / Cards.Count * cards.B).Length, Is.LessThan(1e-12), "b goes through the middle of its edge");
            }

            Assert.That(-AreaOf(cards.Pile), Is.EqualTo(2.5).Within(1e-12), "All cards together. Their corners go round the other way.");
            Assert.That(cards.Pile, Has.Length.EqualTo(4 * Cards.Count));
            Area area = Cards.Area;
            foreach (Vector2D corner in cards.Pile.Append(Cards.Upright).Append(Cards.A + cards.B))
            {
                Assert.That((corner.X, corner.Y), Is.EqualTo((Math.Clamp(corner.X, area.XMin + 0.1, area.XMax - 0.1), Math.Clamp(corner.Y, area.YMin + 0.1, area.YMax - 0.1))), "It can be seen.");
            }
        }
    }

    [Test]
    public void TheSentencesOfTheCards()
    {
        AssertSentences(Cards.Beginning.Sentences,
            "The base is 2.5 long and the height 1. Area: 2.5 · 1 = 2.5. Dot product of the dashed arrow and b: −1.5 · 1 + 2 · 2 = 2.5.",
            "Die Grundseite ist 2,5 lang und die Höhe 1. Fläche: 2,5 · 1 = 2,5. Skalarprodukt aus dem gestrichelten Pfeil und b: −1,5 · 1 + 2 · 2 = 2,5.");
        AssertSentences(new Cards(-8).Sentences,
            "The base is 2.5 long and the height 1. Area: 2.5 · 1 = 2.5. Now it is a rectangle. Dot product of the dashed arrow and b: −1.5 · (−0.6) + 2 · 0.8 = 2.5.",
            "Die Grundseite ist 2,5 lang und die Höhe 1. Fläche: 2,5 · 1 = 2,5. Jetzt ist es ein Rechteck. Skalarprodukt aus dem gestrichelten Pfeil und b: −1,5 · (−0,6) + 2 · 0,8 = 2,5.");
        foreach (Cards cards in Piles)
        {
            Assert.That(Text(cards.Sentences(Lang.En)), Does.EndWith(" = 2.5.").And.Not.Contains("≈").And.Contains("2.5 · 1 = 2.5."), $"{cards.Tenths}");
            Assert.That(cards.Sentences(Lang.De), Has.Count.EqualTo(cards.Tenths == -8 ? 3 : 2));
        }
    }

    // ---- Say it before it moves ----

    private static readonly double[] Right = [6, 3, -3, 0];

    [Test]
    public void TheFourRounds()
    {
        Assert.That(Predict.Rounds.Select(round => AreaOf(Moved.Square(round))), Is.EqualTo(Right));
        Assert.That(Predict.Rounds.Select(round => (round.First, round.Second)), Is.EqualTo(new[]
        {
            (new Vector2D(3, 0), new Vector2D(0, 2)), (new Vector2D(2, 1), new Vector2D(-1, 1)), (new Vector2D(1, 2), new Vector2D(2, 1)), (new Vector2D(2, 1), new Vector2D(-2, -1)),
        }));
        foreach (Matrix2D round in Predict.Rounds)
        {
            Area area = Predict.Area;
            Move move = Moves.Of(round);
            Assert.That((move.Way(0), move.Way(1)), Is.EqualTo((Matrix2D.Resting, round)));
            foreach (Vector2D corner in Enumerable.Range(0, 101).SelectMany(i => Moved.Square(move.Way(i / 100.0))))
            {
                Assert.That(corner.X, Is.InRange(area.XMin + 0.4, area.XMax - 0.4), "All of it can be seen on the way as well.");
                Assert.That(corner.Y, Is.InRange(area.YMin + 0.4, area.YMax - 0.4));
            }
        }
    }

    [Test]
    public void OnlyTheRightNumberIsRight()
    {
        for (int round = 0; round < 4; round++)
        {
            foreach (double answer in Enumerable.Range(-396, 793).Select(i => i / 4.0))
            {
                Predict state = Predict.Beginning.Choose(round).Say(answer);
                Assert.That((state.IsRight, state.Solved.Count), Is.EqualTo(((bool?)null, 0)), "Before the plane moves, nobody is told.");
                state = state.Move();
                Assert.That(state.IsRight, Is.EqualTo(answer == Right[round]), $"{answer} in round {round + 1}");
                Assert.That(state.Solved, Is.EqualTo(answer == Right[round] ? new[] { round } : []));
                Assert.That(Text(state.Sentences(Lang.En)).EndsWith(" is right.", StringComparison.Ordinal), Is.EqualTo(state.IsRight));
                Assert.That(Text(state.Sentences(Lang.De)).EndsWith(" stimmt.", StringComparison.Ordinal), Is.EqualTo(state.IsRight));
            }
        }
    }

    [TestCase(0, 6, "Every area is now 6 times as large as before. Your 6 is right.", "Jede Fläche ist jetzt 6-mal so groß wie vorher. Deine 6 stimmt.")]
    [TestCase(1, 3, "Every area is now 3 times as large as before. Your 3 is right.", "Jede Fläche ist jetzt 3-mal so groß wie vorher. Deine 3 stimmt.")]
    [TestCase(2, -3, "Every area is now 3 times as large as before, and the plane has been turned over. Your −3 is right.", "Jede Fläche ist jetzt 3-mal so groß wie vorher, und die Ebene ist umgeklappt. Deine −3 stimmt.")]
    [TestCase(3, 0, "Nothing is left of any area: the plane is flat. Your 0 is right.", "Von keiner Fläche ist etwas übrig: Die Ebene ist flach. Deine 0 stimmt.")]
    // The two products added instead of subtracted
    [TestCase(1, 1, "Every area is now 3 times as large as before. Your 1 is the sum of the two products. But the second one is subtracted: 2 · 1 − 1 · (−1) = 3.", "Jede Fläche ist jetzt 3-mal so groß wie vorher. Deine 1 ist die Summe der beiden Produkte. Das zweite wird aber abgezogen: 2 · 1 − 1 · (−1) = 3.")]
    [TestCase(2, 5, "Every area is now 3 times as large as before, and the plane has been turned over. Your 5 is the sum of the two products. But the second one is subtracted: 1 · 1 − 2 · 2 = −3.", "Jede Fläche ist jetzt 3-mal so groß wie vorher, und die Ebene ist umgeklappt. Deine 5 ist die Summe der beiden Produkte. Das zweite wird aber abgezogen: 1 · 1 − 2 · 2 = −3.")]
    [TestCase(3, -4, "Nothing is left of any area: the plane is flat. Your −4 is the sum of the two products. But the second one is subtracted: 2 · (−1) − 1 · (−2) = 0.", "Von keiner Fläche ist etwas übrig: Die Ebene ist flach. Deine −4 ist die Summe der beiden Produkte. Das zweite wird aber abgezogen: 2 · (−1) − 1 · (−2) = 0.")]
    // The sign
    [TestCase(0, -6, "Every area is now 6 times as large as before. The size of your −6 is right, but look at the F: it has not been turned over, so there is no minus sign.", "Jede Fläche ist jetzt 6-mal so groß wie vorher. Bei deiner −6 stimmt die Größe, aber sieh dir das F an: Es ist nicht umgeklappt, also gehört kein Minuszeichen davor.")]
    [TestCase(1, -3, "Every area is now 3 times as large as before. The size of your −3 is right, but look at the F: it has not been turned over, so there is no minus sign.", "Jede Fläche ist jetzt 3-mal so groß wie vorher. Bei deiner −3 stimmt die Größe, aber sieh dir das F an: Es ist nicht umgeklappt, also gehört kein Minuszeichen davor.")]
    [TestCase(2, 3, "Every area is now 3 times as large as before, and the plane has been turned over. The size of your 3 is right, but look at the F: it has been turned over, so the minus sign is missing.", "Jede Fläche ist jetzt 3-mal so groß wie vorher, und die Ebene ist umgeklappt. Bei deiner 3 stimmt die Größe, aber sieh dir das F an: Es ist umgeklappt, also fehlt das Minuszeichen.")]
    // Anything else
    [TestCase(0, 5, "Every area is now 6 times as large as before. Your 5 is not right: 3 · 2 − 0 · 0 = 6.", "Jede Fläche ist jetzt 6-mal so groß wie vorher. Deine 5 stimmt nicht: 3 · 2 − 0 · 0 = 6.")]
    [TestCase(1, 1.5, "Every area is now 3 times as large as before. Your 1.5 is not right: 2 · 1 − 1 · (−1) = 3.", "Jede Fläche ist jetzt 3-mal so groß wie vorher. Deine 1,5 stimmt nicht: 2 · 1 − 1 · (−1) = 3.")]
    [TestCase(3, 4, "Nothing is left of any area: the plane is flat. Your 4 is not right: 2 · (−1) − 1 · (−2) = 0.", "Von keiner Fläche ist etwas übrig: Die Ebene ist flach. Deine 4 stimmt nicht: 2 · (−1) − 1 · (−2) = 0.")]
    public void EveryTypicalMistakeHasItsAnswer(int round, double answer, string english, string german) =>
        AssertSentences(Predict.Beginning.Choose(round).Say(answer).Move().Sentences, english, german);

    // Round 1 also comes out right with the wrong rule. So nobody is told there that the calculation is right.
    [Test]
    public void WhoeverIsRightHearsNothingAboutTheCalculation()
    {
        Assert.That(Predict.Rounds.Select(round => round.First.X * round.Second.Y + round.First.Y * round.Second.X), Is.EqualTo(new double[] { 6, 1, 5, -4 }));
        for (int round = 0; round < 4; round++)
        {
            Assert.That(Text(Predict.Beginning.Choose(round).Say(Right[round]).Move().Sentences(Lang.En)), Does.Not.Contain("·").And.Not.Contain("product"));
        }
    }

    [Test]
    public void ThePlaneOnlyMovesWithANumberAndAnotherNumberPutsItBackToRest()
    {
        Predict state = Predict.Beginning;
        AssertSentences(state.Sentences, "Work out the determinant, and write it into the field.", "Rechne die Determinante aus und schreib sie in das Feld.");
        Assert.That(state.Move(), Is.EqualTo(state), "without a number");
        state = state.Say(-1.5);
        AssertSentences(state.Sentences, "You say −1.5. Press “Move”, and watch the F.", "Du sagst −1,5. Drück auf „Bewegen“ und achte auf das F.");
        state = state.Move();
        Assert.That(state.IsMoved);
        Assert.That(state.Move(), Is.EqualTo(state), "the same again");
        state = state.Say(6);
        Assert.That((state.IsMoved, state.IsRight), Is.EqualTo((false, (bool?)null)));
        state = state.Move();
        Assert.That((state.IsRight, state.Solved.Count), Is.EqualTo(((bool?)true, 1)));
        state = state.Say(null);
        Assert.That((state.IsMoved, state.Solved.Count), Is.EqualTo((false, 1)), "Solved stays solved.");
        state = state.Say(6).Move().Choose(2).Say(-3).Move().Choose(0);
        Assert.That(state.Solved, Is.EqualTo(new[] { 0, 2 }), "each of them once");
        Assert.That((state.Round, state.Answer, state.IsMoved), Is.EqualTo((0, (double?)null, false)));
    }

    // ---- What the text says besides ----

    // Forwards on the arrow at a right angle to a, or backwards: this is the same as turned over or not.
    [Test]
    public void TheDotProductWithTheUprightArrowIsTheAreaWithItsSign()
    {
        foreach (Matrix2D pair in Pairs)
        {
            (Vector2D a, Vector2D b) = pair;
            var upright = new Vector2D(-a.Y, a.X);
            double area = AreaOf(Moved.Square(pair));
            Assert.That(upright.Dot(b), Is.EqualTo(area), $"{pair}");
            if (b.ShadowOn(upright) is { } shadow)
            {
                Assert.That(shadow.Length * a.Length, Is.EqualTo(Math.Abs(area)).Within(1e-12), "height times base");
                Assert.That(Math.Sign(Math.Round(shadow.Dot(upright), 9)), Is.EqualTo(Math.Sign(area)), "backwards means turned over");
            }
        }
    }

    [Test]
    public void DeterminantsAreMultiplied()
    {
        Matrix2D[] some = [.. Pairs.Where((_, i) => i % 97 == 0)];
        foreach ((Matrix2D first, Matrix2D then) in from first in some from then in some select (first, then))
        {
            double product = AreaOf(Moved.Square(first)) * AreaOf(Moved.Square(then));
            Assert.That(AreaOf(Moved.Square(then * first)), Is.EqualTo(product).Within(1e-9));
            Assert.That(AreaOf(Moved.Square(first * then)), Is.EqualTo(product).Within(1e-9), "in the other order as well");
        }
    }

    [Test]
    public void TheNumbersOfTheText()
    {
        Assert.That((45 * 45, 2 * 30 * 30), Is.EqualTo((2025, 1800)), "the pizzas");
        Assert.That(AreaOf(Moved.Square(new Matrix2D(new Vector2D(2, 1.5), new Vector2D(1, 2)))), Is.EqualTo(2.5));
        Assert.That(AreaOf(Moved.Square(new Matrix2D(new Vector2D(3, 1), new Vector2D(1, 2)))), Is.EqualTo(5), "the first question");
    }

    /// <summary>The area inside of these corners, less than 0 if they go round to the right: a sum over the sides, as surveyors do it.</summary>
    private static double AreaOf(IReadOnlyList<Vector2D> corners) =>
        corners.Select((corner, i) => (corner.X * corners[(i + 1) % corners.Count].Y - corners[(i + 1) % corners.Count].X * corner.Y) / 2).Sum();

    private static void AssertSentences(Func<Lang, IReadOnlyList<string>> sentences, string english, string german) =>
        Assert.That((Text(sentences(Lang.En)), Text(sentences(Lang.De))), Is.EqualTo((english, german)));

    /// <summary>Without the characters that keep a calculation or a place on one line.</summary>
    private static string Text(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");
}
