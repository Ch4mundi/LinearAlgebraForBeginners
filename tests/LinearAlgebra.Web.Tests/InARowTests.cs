using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 5: what its experiments allow and say, and what its text claims about them, tried with every pair of moves and with every pair
/// of arrows that the rings can reach. Whether these are connected to the right numbers is tried by tools/try/in-a-row.mjs.
/// </summary>
public class InARowTests
{
    // ---- The moves ----

    [Test]
    public void TheMovesDoWhatTheirNamesSay()
    {
        // The place (2, 3) says it all: a move that takes it to the right place takes both arrows there.
        var place = new Vector2D(2, 3);
        Assert.That(Moves.All.Select(move => (move.NameEn, move.Matrix * place)), Is.EqualTo(new[]
        {
            ("turn", new Vector2D(-3, 2)),
            ("slant", new Vector2D(5, 3)),
            ("mirror", new Vector2D(-2, 3)),
            ("widen", new Vector2D(4, 3)),
            ("turn and enlarge", new Vector2D(-1, 5)),
        }));
        Assert.That(Moves.Simple, Is.EqualTo(Moves.All.Take(4)));
    }

    [Test]
    public void TwoMovesBeginAtRestStopAfterTheFirstAndEndAtTheProduct()
    {
        foreach ((Move first, Move then) in from first in Moves.All from then in Moves.All select (first, then))
        {
            string pair = $"{first.NameEn}, {then.NameEn}";
            Assert.That(Moves.Way(first, then, 0), Is.EqualTo(Matrix2D.Resting), pair);
            Assert.That(new[] { 0.42, 0.5, 0.58 }.Select(time => Moves.Way(first, then, time)), Is.All.EqualTo(first.Matrix), $"{pair}: the stop between them");
            Assert.That(Moves.Way(first, then, 1), Is.EqualTo(then.Matrix * first.Matrix), $"{pair}: exactly, because the sentence compares numbers");
            Assert.That(Moves.Way(first, then, 0.2), Is.Not.EqualTo(Matrix2D.Resting).And.Not.EqualTo(first.Matrix), $"{pair}: on the first way");
            Assert.That(Moves.Way(first, then, 0.8), Is.Not.EqualTo(first.Matrix).And.Not.EqualTo(then.Matrix * first.Matrix), $"{pair}: on the second way");
        }
    }

    [Test]
    public void OnlyMirroringMakesThePlaneFlatOnItsWay()
    {
        double[] shares = [.. Enumerable.Range(0, 101).Select(i => i / 100.0)];
        foreach (Move move in Moves.All)
        {
            Assert.That(shares.Count(share => Math.Abs(move.Way(share).Determinant) < 1e-9), Is.EqualTo(move == Moves.Mirror ? 1 : 0), move.NameEn);
        }
    }

    // Straight from (1, 0) to (0, 1), the plane would shrink on its way and grow again. Nothing that turns does that.
    [Test]
    public void ATurnSwingsRoundAndSquashesNothing()
    {
        foreach (double share in Enumerable.Range(0, 101).Select(i => i / 100.0))
        {
            Matrix2D turned = Moves.Turn.Way(share), enlarged = Moves.TurnAndEnlarge.Way(share);
            foreach (Matrix2D way in new[] { turned, enlarged })
            {
                Assert.That(way.First.Dot(way.Second), Is.EqualTo(0).Within(1e-12), "The arrows stay at right angles,");
                Assert.That(way.First.Length, Is.EqualTo(way.Second.Length).Within(1e-12), "and equally long.");
            }

            Assert.That(turned.First.Length, Is.EqualTo(1).Within(1e-12));
            Assert.That(enlarged.First.Length, Is.InRange(1 - 1e-12, Math.Sqrt(2) + 1e-12), "It only becomes larger.");
        }
    }

    [Test]
    public void AMoveWithoutANameIsDrawnLikeTheOneWithThisMatrix()
    {
        foreach (Move move in Moves.All)
        {
            Assert.That(Moves.Of(move.Matrix).IsTurn, Is.EqualTo(move.IsTurn), move.NameEn);
        }

        Assert.That(Moves.Of(Matrix2D.Resting).IsTurn, Is.False);
        Assert.That(Moves.Of(Matrix2D.Turn(-90)).IsTurn);
        Assert.That(Moves.Of(Matrix2D.Turn(180)).IsTurn, "or everything would be squashed into 0 halfway");
    }

    // ---- Which one first? ----

    // Worked out on paper, by following both arrows. Each line has the same first move; what comes then is turn, slant, mirror, widen.
    private static readonly Dictionary<Move, (int, int, int, int)[]> s_ends = new()
    {
        [Moves.Turn] = [(-1, 0, 0, -1), (1, 1, -1, 0), (0, 1, 1, 0), (0, 1, -2, 0)],
        [Moves.Slant] = [(0, 1, -1, 1), (1, 0, 2, 1), (-1, 0, -1, 1), (2, 0, 2, 1)],
        [Moves.Mirror] = [(0, -1, -1, 0), (-1, 0, 1, 1), (1, 0, 0, 1), (-2, 0, 0, 1)],
        [Moves.Widen] = [(0, 2, -1, 0), (2, 0, 1, 1), (-2, 0, 0, 1), (4, 0, 0, 1)],
    };

    private static IEnumerable<Order> Orders => from first in Moves.Simple from then in Moves.Simple select Order.Beginning.Choose(first, then);

    [Test]
    public void AllSixteenEnds()
    {
        foreach (Order order in Orders)
        {
            (int aX, int aY, int bX, int bY) = s_ends[order.First][Moves.Simple.ToList().IndexOf(order.Then)];
            Assert.That(order.End, Is.EqualTo(new Matrix2D(new Vector2D(aX, aY), new Vector2D(bX, bY))), $"First {order.First.NameEn}, then {order.Then.NameEn}");
            Assert.That(order.OtherEnd, Is.EqualTo(order.Choose(order.Then, order.First).End));

            Area area = Order.Area;
            foreach (Vector2D corner in Moved.Square(order.End))
            {
                Assert.That(corner.X, Is.InRange(area.XMin + 1, area.XMax - 1), "There is room for the names.");
                Assert.That(corner.Y, Is.InRange(area.YMin + 1, area.YMax - 1));
            }
        }
    }

    [Test]
    public void OnlyForMirrorAndWidenTheOrderDoesNotMatter()
    {
        Assert.That(Orders.Where(order => order.IsFound).Select(order => (order.First, order.Then)),
            Is.EquivalentTo(new[] { (Moves.Mirror, Moves.Widen), (Moves.Widen, Moves.Mirror) }));

        foreach (Order order in Orders.Select(order => order with { IsDone = true, IsOtherShown = true }))
        {
            string english = Text(order.Sentences(Lang.En)), german = Text(order.Sentences(Lang.De));
            Assert.That((english.Contains("the order does not matter"), german.Contains("die Reihenfolge egal")), Is.EqualTo((order.IsFound, order.IsFound)), english);
            Assert.That((english.Contains("elsewhere"), german.Contains("woanders")), Is.EqualTo((order.End != order.OtherEnd, order.End != order.OtherEnd)), english);
            Assert.That((english.Contains("only one order"), german.Contains("nur eine Reihenfolge")), Is.EqualTo((order.First == order.Then, order.First == order.Then)), english);
        }
    }

    [Test]
    public void OtherMovesBeginAtRest()
    {
        Order done = Order.Beginning with { IsDone = true, IsOtherShown = true };
        Assert.That(done.Choose(Moves.Slant, Moves.Widen), Is.EqualTo(new Order(Moves.Slant, Moves.Widen, IsDone: false, IsOtherShown: true)));
    }

    // The sheet of paper: turned to the left, the right end of the F's lower edge points up, and turned over it stays up.
    [Test]
    public void TheSheetOfPaperStandsUpsideDownTheOtherTime()
    {
        Assert.That(Order.Beginning.End, Is.EqualTo(new Matrix2D(new Vector2D(0, 1), new Vector2D(1, 0))));
        Assert.That(Order.Beginning.OtherEnd, Is.EqualTo(Matrix2D.Turn(180) * Order.Beginning.End));
    }

    [Test]
    public void TheSentencesOfTheFirstExperiment()
    {
        Order order = Order.Beginning;
        AssertSentences(order.Sentences,
            "First turn, then mirror. Press “Go”, and watch the F.",
            "Erst drehen, dann spiegeln. Drück auf „Los“ und achte auf das F.");
        AssertSentences((order with { IsOtherShown = true }).Sentences,
            "First turn, then mirror. Press “Go”, and watch the F. The dashed F shows where the other order ends.",
            "Erst drehen, dann spiegeln. Drück auf „Los“ und achte auf das F. Das gestrichelte F zeigt, wo die andere Reihenfolge endet.");
        AssertSentences((order with { IsDone = true }).Sentences,
            "First turn, then mirror: the arrow a ends at (0, 1), and the arrow b at (1, 0).",
            "Erst drehen, dann spiegeln: Der Pfeil a endet bei (0 | 1), der Pfeil b bei (1 | 0).");
        AssertSentences((order with { IsDone = true, IsOtherShown = true }).Sentences,
            "First turn, then mirror: the arrow a ends at (0, 1), and the arrow b at (1, 0). The other order ends elsewhere, where the dashed F is.",
            "Erst drehen, dann spiegeln: Der Pfeil a endet bei (0 | 1), der Pfeil b bei (1 | 0). Die andere Reihenfolge endet woanders, beim gestrichelten F.");
        AssertSentences(new Order(Moves.Widen, Moves.Mirror, IsDone: true, IsOtherShown: true).Sentences,
            "First widen, then mirror: the arrow a ends at (−2, 0), and the arrow b at (0, 1). The other order ends there, too. For these two, the order does not matter.",
            "Erst breiter machen, dann spiegeln: Der Pfeil a endet bei (−2 | 0), der Pfeil b bei (0 | 1). Andersherum enden sie genau dort. Bei diesen beiden ist die Reihenfolge egal.");
        AssertSentences(new Order(Moves.Slant, Moves.Slant, IsDone: true).Sentences,
            "First slant, then slant again: the arrow a ends at (1, 0), and the arrow b at (2, 1). Both moves are the same, so there is only one order.",
            "Erst schräg ziehen, dann noch einmal: Der Pfeil a endet bei (1 | 0), der Pfeil b bei (2 | 1). Beide Bewegungen sind gleich, also gibt es nur eine Reihenfolge.");
    }

    // ---- Two moves become one ----

    /// <summary>Every place for the tip of an arrow of the first move.</summary>
    private static readonly Vector2D[] Tips = [.. from x in Enumerable.Range(-4, 9) from y in Enumerable.Range(-3, 7) select new Vector2D(x / 2.0, y / 2.0)];

    [Test]
    public void EveryArrowEndsOnTheBoard()
    {
        Area reach = BothInOne.Reach, area = BothInOne.Area;
        Assert.That((Tips.Min(tip => tip.X), Tips.Min(tip => tip.Y), Tips.Max(tip => tip.X), Tips.Max(tip => tip.Y)), Is.EqualTo((reach.XMin, reach.YMin, reach.XMax, reach.YMax)));
        foreach (Vector2D end in from move in Moves.All from tip in Tips select move.Matrix * tip)
        {
            Assert.That(end.X, Is.InRange(-4, 4).And.InRange(area.XMin + 0.25, area.XMax - 0.25));
            Assert.That(end.Y, Is.InRange(-3.5, 3.5).And.InRange(area.YMin + 0.25, area.YMax - 0.25));
        }
    }

    [Test]
    public void EachSecondMoveUndoesExactlyOneFirstMove()
    {
        Dictionary<Move, Matrix2D> undone = new()
        {
            [Moves.Turn] = new(new Vector2D(0, -1), new Vector2D(1, 0)),
            [Moves.Slant] = new(new Vector2D(1, 0), new Vector2D(-1, 1)),
            [Moves.Mirror] = Moves.Mirror.Matrix,
            [Moves.Widen] = new(new Vector2D(0.5, 0), new Vector2D(0, 1)),
            [Moves.TurnAndEnlarge] = new(new Vector2D(0.5, -0.5), new Vector2D(0.5, 0.5)),
        };
        foreach (Move then in Moves.All)
        {
            var found = new List<Matrix2D>();
            foreach (Matrix2D first in from a in Tips from b in Tips select new Matrix2D(a, b))
            {
                BothInOne state = BothInOne.Beginning with { First = first, Then = then };
                if (state.IsBackAtRest)
                {
                    found.Add(first);
                }
            }

            Assert.That(found, Is.EqualTo(new[] { undone[then] }), then.NameEn);
            BothInOne back = BothInOne.Beginning with { First = undone[then], Then = then };
            BothInOne almost = back with { First = back.First with { Second = back.First.Second + new Vector2D(0, 0.5) } };
            foreach ((Lang lang, string words) in new[] { (Lang.En, "B has undone A"), (Lang.De, "B hat A rückgängig gemacht") })
            {
                Assert.That(Text(back.Sentences(lang)), Does.Contain(words));
                Assert.That(Text(almost.Sentences(lang)), Does.Not.Contain(words));
            }
        }
    }

    [Test]
    public void ItBeginsWithTheExampleOfTheText()
    {
        Assert.That(BothInOne.Beginning.Both, Is.EqualTo(new Matrix2D(new Vector2D(0, 1), new Vector2D(-1, 1))));
        Assert.That(new Order(Moves.Slant, Moves.Turn).End, Is.EqualTo(BothInOne.Beginning.Both), "The first experiment shows the same.");
    }

    [Test]
    public void DraggingAnArrowShowsItsCalculation()
    {
        BothInOne state = BothInOne.Beginning.Drag(0, new Vector2D(1.5, -0.5));
        Assert.That(state, Is.EqualTo(new BothInOne(new Matrix2D(new Vector2D(1.5, -0.5), new Vector2D(1, 1)), Moves.Turn, 0)));
        Assert.That(state.Drag(1, new Vector2D(0, 1)), Is.EqualTo(new BothInOne(new Matrix2D(new Vector2D(1.5, -0.5), new Vector2D(0, 1)), Moves.Turn, 1)));
    }

    // Dashed on solid, and not the other way round: otherwise it would be hidden. One name for both.
    [Test]
    public void ArrowsWithTheSameEndShareAName()
    {
        BothInOne state = BothInOne.Beginning with { Then = Moves.Slant }; // a stays, b goes to (2, 1)
        Assert.That(NamedArrow.Arrange(state.Arrows(state.Both)).Select(entry => (entry.Label, entry.Arrow.Place, entry.Arrow.IsFaint)), Is.EqualTo(new[]
        {
            ("B·b", new Vector2D(2, 1), false),
            ("b", new Vector2D(1, 1), true),
            ("", new Vector2D(1, 0), false),
            ("B·a = a", new Vector2D(1, 0), true),
        }));
    }

    [Test]
    public void TheSentencesOfTheSecondExperiment()
    {
        AssertSentences(BothInOne.Beginning.Sentences,
            "B takes b to 1 · first column + 1 · second column. To the right: 1 · 0 + 1 · (−1) = −1. Up: 1 · 1 + 1 · 0 = 1.",
            "B bringt b zu 1 · erste Spalte + 1 · zweite Spalte. Nach rechts: 1 · 0 + 1 · (−1) = −1. Nach oben: 1 · 1 + 1 · 0 = 1.");
        AssertSentences(new BothInOne(new Matrix2D(new Vector2D(0.5, -0.5), new Vector2D(0.5, 0.5)), Moves.TurnAndEnlarge, 0).Sentences,
            "B takes a to 0.5 · first column + (−0.5) · second column. To the right: 0.5 · 1 + (−0.5) · (−1) = 1. Up: 0.5 · 1 + (−0.5) · 1 = 0. Everything is back at rest: B has undone A.",
            "B bringt a zu 0,5 · erste Spalte + (−0,5) · zweite Spalte. Nach rechts: 0,5 · 1 + (−0,5) · (−1) = 1. Nach oben: 0,5 · 1 + (−0,5) · 1 = 0. Alles ist wieder in Ruhe: B hat A rückgängig gemacht.");
    }

    // ---- Fill in the four numbers ----

    // Upper left, lower left, upper right, lower right. Worked out on paper.
    private static readonly double[][] s_right = [[1, 1, 0, 2], [2, -2, 3, 0], [1, 0, 0, 1]];
    private static readonly double[][] s_exchanged = [[2, 1, 0, 1], [1, -1, 5, 1], [1, 0, 0, 1]];

    [Test]
    public void TheThreeExercises()
    {
        for (int task = 0; task < RowsColumns.Tasks.Count; task++)
        {
            RowsColumns start = RowsColumns.Beginning.Choose(task);
            Assert.That(start.IsSolved, Is.False);
            Assert.That(Filled(start, s_right[task]).IsSolved);
            Assert.That(Filled(start, s_exchanged[task]).IsExchanged, Is.EqualTo(task < 2), "In the third one, both orders are right.");
            foreach (double[] mistake in TypicalMistakes(RowsColumns.Tasks[task]))
            {
                Assert.That(Filled(start, mistake).IsSolved, Is.False);
                Assert.That(Filled(start, mistake).IsExchanged, Is.False, "It is another mistake.");
            }
        }

        Assert.That(RowsColumns.Tasks[0], Is.EqualTo(new Exercise(Moves.TurnAndEnlarge.Matrix, Moves.Slant.Matrix)), "the example of the text");

        // Number by number, and row with row: what people try before they know better
        static IEnumerable<double[]> TypicalMistakes(Exercise exercise)
        {
            ((Vector2D c, Vector2D d), (Vector2D a, Vector2D b)) = (exercise.Then, exercise.First);
            yield return [c.X * a.X, c.Y * a.Y, d.X * b.X, d.Y * b.Y];
            yield return [c.X * a.X + d.X * b.X, c.Y * a.X + d.Y * b.X, c.X * a.Y + d.X * b.Y, c.Y * a.Y + d.Y * b.Y];
        }
    }

    [Test]
    public void OneWrongNumberIsWrongAndNothingElseIs()
    {
        for (int task = 0; task < 3; task++)
        {
            for (int wrong = 0; wrong < 4; wrong++)
            {
                foreach (double number in Enumerable.Range(-20, 41).Select(i => i / 2.0).Where(number => number != s_right[task][wrong]))
                {
                    double[] numbers = [.. s_right[task]];
                    numbers[wrong] = number;
                    RowsColumns state = Filled(RowsColumns.Beginning.Choose(task), numbers);

                    Assert.That((state.IsSolved, state.IsExchanged, state.Solved.Count), Is.EqualTo((false, false, 0)));
                    Assert.That(RowsColumns.Fields.Select(state.IsRight), Is.EqualTo(Enumerable.Range(0, 4).Select(i => (bool?)(i != wrong))));
                }
            }
        }
    }

    [Test]
    public void AnEmptyFieldIsNeitherRightNorWrong()
    {
        RowsColumns state = Filled(RowsColumns.Beginning, [1, 1, 0, 1]).Fill(new Spot(0, 1), null);
        Assert.That(RowsColumns.Fields.Select(state.IsRight), Is.EqualTo(new bool?[] { true, true, null, false }));
        Assert.That((state.IsSolved, state.IsExchanged), Is.EqualTo((false, false)), "0 has to be written down as well.");
        Assert.That(state.Sentences(Lang.En), Has.Count.EqualTo(1));
    }

    [Test]
    public void SolvedExercisesStaySolvedAndCountOnce()
    {
        RowsColumns state = RowsColumns.Beginning;
        foreach (int task in (int[])[1, 0, 1, 2])
        {
            state = Filled(state.Choose(task), s_right[task]).Fill(new Spot(0, 0), 7);
            Assert.That(state.IsSolved, Is.False);
        }

        Assert.That(state.Solved, Is.EqualTo(new[] { 1, 0, 2 }));
        Assert.That(state.Choose(1).Numbers, Is.All.Null);
    }

    [Test]
    public void TheCalculationBelongsToTheField()
    {
        RowsColumns shown = RowsColumns.Beginning with { IsShown = true };
        Assert.That(shown.Fill(new Spot(0, 0), 5).IsShown, "typing does not hide it");
        Assert.That(shown.Enter(new Spot(0, 0)).IsShown, "nor does coming back to the same field");
        Assert.That(shown.Enter(new Spot(1, 0)).IsShown, Is.False);
        Assert.That(shown.Choose(0).IsShown, Is.False);
    }

    [TestCase(0, 0,
        "Upper left: the upper row of B meets the first column of A. 1 · 2 + 2 · 0 = 2.",
        "Links oben: Die obere Zeile von B trifft auf die erste Spalte von A. 1 · 2 + 2 · 0 = 2.")]
    [TestCase(1, 0,
        "Lower left: the lower row of B meets the first column of A. −1 · 2 + 1 · 0 = −2.",
        "Links unten: Die untere Zeile von B trifft auf die erste Spalte von A. −1 · 2 + 1 · 0 = −2.")]
    [TestCase(0, 1,
        "Upper right: the upper row of B meets the second column of A. 1 · 1 + 2 · 1 = 3.",
        "Rechts oben: Die obere Zeile von B trifft auf die zweite Spalte von A. 1 · 1 + 2 · 1 = 3.")]
    [TestCase(1, 1,
        "Lower right: the lower row of B meets the second column of A. −1 · 1 + 1 · 1 = 0.",
        "Rechts unten: Die untere Zeile von B trifft auf die zweite Spalte von A. −1 · 1 + 1 · 1 = 0.")]
    public void ShownHowForEveryField(int row, int column, string english, string german) =>
        AssertSentences((RowsColumns.Beginning.Choose(1).Enter(new Spot(row, column)) with { IsShown = true }).Sentences, english, german);

    [Test]
    public void TheSentencesOfTheThirdExperiment()
    {
        AssertSentences(RowsColumns.Beginning.Choose(1).Fill(new Spot(1, 0), -2).Sentences,
            "Lower left: the lower row of B meets the first column of A. Your −2 is right.",
            "Links unten: Die untere Zeile von B trifft auf die erste Spalte von A. Deine −2 stimmt.");
        AssertSentences(RowsColumns.Beginning.Fill(new Spot(0, 1), 0.5).Sentences,
            "Upper right: the upper row of B meets the second column of A. Your 0.5 is not right.",
            "Rechts oben: Die obere Zeile von B trifft auf die zweite Spalte von A. Deine 0,5 stimmt nicht.");
        AssertSentences(Filled(RowsColumns.Beginning, s_right[0]).Sentences,
            "Lower right: the lower row of B meets the second column of A. Your 2 is right. All four are right.",
            "Rechts unten: Die untere Zeile von B trifft auf die zweite Spalte von A. Deine 2 stimmt. Alle vier stimmen.");
        AssertSentences(Filled(RowsColumns.Beginning, s_exchanged[0]).Sentences,
            "Lower right: the lower row of B meets the second column of A. Your 1 is not right. This is A · B: first B, then A.",
            "Rechts unten: Die untere Zeile von B trifft auf die zweite Spalte von A. Deine 1 stimmt nicht. Das ist A · B: erst B, dann A.");
        AssertSentences(Filled(RowsColumns.Beginning.Choose(2), s_right[2]).Sentences,
            "Lower right: the lower row of B meets the second column of A. Your 1 is right. All four are right: B brings everything back to rest.",
            "Rechts unten: Die untere Zeile von B trifft auf die zweite Spalte von A. Deine 1 stimmt. Alle vier stimmen: B bringt alles wieder in Ruhe.");
    }

    // ---- What the text says besides ----

    [Test]
    public void TheAnswersOfCheckYourself()
    {
        Assert.That(new Order(Moves.Mirror, Moves.Slant).End, Is.EqualTo(new Matrix2D(new Vector2D(-1, 0), new Vector2D(1, 1))));

        Matrix2D one = Matrix2D.Turn(60) * Matrix2D.Turn(30), other = Matrix2D.Turn(30) * Matrix2D.Turn(60);
        foreach (Matrix2D both in new[] { one, other })
        {
            Assert.That((both.First - new Vector2D(0, 1)).Length + (both.Second - new Vector2D(-1, 0)).Length, Is.LessThan(1e-12));
        }

        // Whatever the other four numbers are, 10 stands on the upper right.
        Assert.That(new[] { -7.0, 0, 2.5 }.Select(any => (Matrix2D.FromRows(3, 1, any, 2 * any) * Matrix2D.FromRows(any, 2, 3 - any, 4)).Second.X), Is.All.EqualTo(10));
    }

    private static RowsColumns Filled(RowsColumns state, double[] numbers) =>
        RowsColumns.Fields.Zip(numbers).Aggregate(state, (before, field) => before.Fill(field.First, field.Second));

    private static void AssertSentences(Func<Lang, IReadOnlyList<string>> sentences, string english, string german) =>
        Assert.That((Text(sentences(Lang.En)), Text(sentences(Lang.De))), Is.EqualTo((english, german)));

    /// <summary>Without the characters that keep a calculation or a place on one line.</summary>
    private static string Text(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");
}
