using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 4: what its experiments allow and say, and what its text claims about them, tried with every pair of arrows and with every
/// place that the rings can reach. Whether these are connected to the right numbers is tried by tools/try/moving.mjs.
/// </summary>
public class MovingTests
{
    /// <summary>Every place for the tip of an arrow in the first two experiments.</summary>
    private static readonly Vector2D[] Tips =
    [
        .. from x in Enumerable.Range(-6, 13)
           from y in Enumerable.Range(-5, 11)
           select new Vector2D(x * TakeAlong.Snap, y * TakeAlong.Snap),
    ];

    private static IEnumerable<Matrix2D> Pairs => from a in Tips from b in Tips select new Matrix2D(a, b);

    // ---- Take the plane along ----

    [Test]
    public void TheRingsReachAllTheseTips()
    {
        Area reach = TakeAlong.Reach;
        Assert.That((Tips.Min(tip => tip.X), Tips.Min(tip => tip.Y), Tips.Max(tip => tip.X), Tips.Max(tip => tip.Y)),
            Is.EqualTo((reach.XMin, reach.YMin, reach.XMax, reach.YMax)));
        Assert.That(Tips, Has.Length.EqualTo(143).And.Unique);
        Assert.That(Copy.Goals.All(goal => Tips.Contains(goal.First) && Tips.Contains(goal.Second)), "Every goal can be reached.");
    }

    [Test]
    public void TheSentenceSaysWhetherThePlaneIsFlatOrAtRest()
    {
        foreach (Matrix2D matrix in Pairs)
        {
            // Without a calculation with tolerances: all numbers are halves, so these products are exact.
            bool isFlat = matrix.First.X * matrix.Second.Y == matrix.Second.X * matrix.First.Y;
            (string english, string german) = (Text(new TakeAlong(matrix).Sentences(Lang.En)), Text(new TakeAlong(matrix).Sentences(Lang.De)));

            Assert.That(english.Contains("flat"), Is.EqualTo(isFlat), english);
            Assert.That(german.Contains("flach"), Is.EqualTo(isFlat), german);
            Assert.That(english.Contains("on one line"), Is.EqualTo(isFlat && matrix != default), english);
            Assert.That(english.Contains("at rest"), Is.EqualTo(matrix == Matrix2D.Resting), english);
            Assert.That(german.Contains("in Ruhe"), Is.EqualTo(matrix == Matrix2D.Resting), german);
        }
    }

    [TestCase(1, 0, 0, 1,
        "The arrow a ends at (1, 0), and the arrow b at (0, 1). The plane is at rest.",
        "Der Pfeil a endet bei (1 | 0), der Pfeil b bei (0 | 1). Die Ebene ist in Ruhe.")]
    [TestCase(1.5, 0.5, -0.5, 1,
        "The arrow a ends at (1.5, 0.5), and the arrow b at (−0.5, 1).",
        "Der Pfeil a endet bei (1,5 | 0,5), der Pfeil b bei (−0,5 | 1).")]
    [TestCase(1, 0.5, 2, 1,
        "The arrow a ends at (1, 0.5), and the arrow b at (2, 1). The plane is flat: everything lies on one line.",
        "Der Pfeil a endet bei (1 | 0,5), der Pfeil b bei (2 | 1). Die Ebene ist flach: Alles liegt auf einer Geraden.")]
    [TestCase(0, 0, 1, 1.5,
        "The arrow a ends at 0, and the arrow b at (1, 1.5). The plane is flat: everything lies on one line.",
        "Der Pfeil a endet bei 0, der Pfeil b bei (1 | 1,5). Die Ebene ist flach: Alles liegt auf einer Geraden.")]
    [TestCase(0, 0, 0, 0,
        "The arrow a ends at 0, and the arrow b at 0. The plane is flat: everything has ended up at 0.",
        "Der Pfeil a endet bei 0, der Pfeil b bei 0. Die Ebene ist flach: Alles ist bei 0 gelandet.")]
    public void TheSentencesOfTheFirstExperiment(double aX, double aY, double bX, double bY, string english, string german)
    {
        var state = new TakeAlong(new Matrix2D(new Vector2D(aX, aY), new Vector2D(bX, bY)));
        AssertSentences(state.Sentences, english, german);
    }

    // ---- Which move was that? ----

    [Test]
    public void EveryGoalIsReachedWithExactlyOnePairOfArrows()
    {
        for (int goal = 0; goal < Copy.Goals.Count; goal++)
        {
            Copy start = Copy.Beginning.Choose(goal);
            (HashSet<Vector2D> square, HashSet<Vector2D> figure) = Corners(start.Wanted);
            int reached = 0, onlyTheSquare = 0;

            foreach (Matrix2D matrix in Pairs)
            {
                // What can be seen decides: do the corners lie on those of the dashed outline?
                (HashSet<Vector2D> ownSquare, HashSet<Vector2D> ownFigure) = Corners(matrix);
                Fit seen = !ownSquare.SetEquals(square) ? Fit.None : ownFigure.SetEquals(figure) ? Fit.Everything : Fit.OnlyTheSquare;
                Copy state = start.Move(matrix);

                Assert.That(state.Fit, Is.EqualTo(seen), $"Goal {goal + 1} with {matrix}");
                Assert.That(state.Reached, Is.EqualTo(seen == Fit.Everything ? new[] { goal } : []), $"Goal {goal + 1} with {matrix}");
                reached += seen == Fit.Everything ? 1 : 0;
                onlyTheSquare += seen == Fit.OnlyTheSquare ? 1 : 0;
            }

            Assert.That((reached, onlyTheSquare), Is.EqualTo((1, 1)), $"Goal {goal + 1}");
        }

        // Rounded, because the corners of the F are tenths.
        static (HashSet<Vector2D> Square, HashSet<Vector2D> Figure) Corners(Matrix2D matrix) =>
            ([.. Moved.Square(matrix)], [.. Figure.Moved(matrix, Figure.F).Select(corner => new Vector2D(Math.Round(corner.X, 6) + 0.0, Math.Round(corner.Y, 6) + 0.0))]);
    }

    [Test]
    public void AfterTheQuarterTurnTheSquareLiesWhereTheMirrorTakesIt()
    {
        Assert.That(Moved.Square(Copy.Goals[1]), Is.EquivalentTo(Moved.Square(Copy.Goals[2])));
        Assert.That(Copy.Goals[1], Is.Not.EqualTo(Copy.Goals[2]));
    }

    [Test]
    public void ReachedGoalsStayReachedAndCountOnce()
    {
        Copy state = Copy.Beginning;
        foreach (int goal in (int[])[2, 0, 2, 4, 3, 0, 1])
        {
            state = state.Choose(goal);
            Assert.That(state.Matrix, Is.EqualTo(Matrix2D.Resting));
            state = state.Move(state.Wanted).Move(new Matrix2D(new Vector2D(3, 1), new Vector2D(1, 1)));
            Assert.That(state.Fit, Is.EqualTo(Fit.None));
        }

        Assert.That(state.Reached, Is.EqualTo(new[] { 2, 0, 4, 3, 1 }));
    }

    [TestCase(0, 1, 0, 0, 1,
        "Drag both arrows until your square and your F lie exactly on the dashed ones.",
        "Zieh an beiden Pfeilen, bis dein Quadrat und dein F genau auf den gestrichelten liegen.")]
    [TestCase(0, 2, 0, 0, 1,
        "The square does not lie right yet.",
        "Das Quadrat liegt noch nicht richtig.")]
    [TestCase(0, 0, 2, 2, 0,
        "The square lies right, but the F does not.",
        "Das Quadrat liegt richtig, das F aber nicht.")]
    [TestCase(0, 2, 0, 0, 2,
        "Everything fits. You have stretched the plane: everything is twice as wide and twice as high.",
        "Alles passt. Du hast die Ebene gestreckt: Alles ist doppelt so breit und doppelt so hoch.")]
    [TestCase(1, 0, 1, -1, 0,
        "Everything fits. You have turned the plane: it was a quarter turn to the left.",
        "Alles passt. Du hast die Ebene gedreht: Das war eine Vierteldrehung nach links.")]
    [TestCase(1, -1, 0, 0, 1,
        "The square lies right, but the F does not.",
        "Das Quadrat liegt richtig, das F aber nicht.")]
    [TestCase(2, -1, 0, 0, 1,
        "Everything fits. You have mirrored the plane: left and right have changed places.",
        "Alles passt. Du hast die Ebene gespiegelt: Links und rechts haben die Plätze getauscht.")]
    [TestCase(2, 0, 1, -1, 0,
        "The square lies right, but the F does not.",
        "Das Quadrat liegt richtig, das F aber nicht.")]
    [TestCase(3, 1, 0, 1, 1,
        "Everything fits. You have slanted the plane: the lower side of the square has stayed, the upper one has slid to the right.",
        "Alles passt. Du hast die Ebene schräg gezogen: Die untere Seite des Quadrats ist geblieben, die obere nach rechts gerutscht.")]
    [TestCase(4, 1.5, 0.5, -0.5, 1,
        "Everything fits. This move has no name of its own, but its four numbers say all about it.",
        "Alles passt. Diese Bewegung hat keinen eigenen Namen, aber ihre vier Zahlen sagen alles über sie.")]
    public void TheSentencesOfTheSecondExperiment(int goal, double aX, double aY, double bX, double bY, string english, string german)
    {
        Copy state = Copy.Beginning.Choose(goal).Move(new Matrix2D(new Vector2D(aX, aY), new Vector2D(bX, bY)));
        AssertSentences(state.Sentences, english, german);
    }

    [Test]
    public void AfterAllFiveItSaysSo()
    {
        Copy state = Copy.Beginning;
        for (int goal = 0; goal < Copy.Goals.Count; goal++)
        {
            Assert.That(state.Sentences(Lang.En), Has.None.Contains("all five"));
            state = state.Choose(goal).Move(Copy.Goals[goal]);
        }

        Assert.That(state.Sentences(Lang.En)[0], Is.EqualTo("Everything fits, and that makes all five."));
        Assert.That(state.Sentences(Lang.De)[0], Is.EqualTo("Alles passt, und alle fünf sind geschafft."));
    }

    // ---- Where does this place go? ----

    private static IEnumerable<Vector2D> Places => from x in Enumerable.Range(-2, 5) from y in Enumerable.Range(-2, 5) select new Vector2D(x, y);

    [Test]
    public void EveryPlaceKeepsItsAddressAndEndsOnTheBoard()
    {
        foreach (Vector2D place in Places)
        {
            Vector2D end = (WhereTo.Beginning with { Place = place }).End;

            Assert.That(end, Is.EqualTo(place.X * new Vector2D(1.5, 0.5) + place.Y * new Vector2D(-0.5, 1)));
            Assert.That(end.X, Is.InRange(-4, 4));
            Assert.That(end.Y, Is.InRange(-3, 3));
            Assert.That((10 * end.X % 1, 10 * end.Y % 1), Is.EqualTo((0, 0)), "One decimal is enough.");
            Assert.That(end == place, Is.EqualTo(place == Vector2D.Zero), "Only 0 stays.");
        }

        Area area = WhereTo.Area;
        Assert.That(area.XMin < -4 && area.YMin < -3 && area.XMax > 4 && area.YMax > 3);
    }

    [Test]
    public void ExactlyOnePlaceEndsAtTheGoal()
    {
        Assert.That(Places.Where(place => (WhereTo.Beginning with { Place = place }).Toggle().IsGoalReached), Is.EqualTo(new[] { new Vector2D(2, 2) }));
    }

    [Test]
    public void TheGoalIsReachedOnlyByMovingAndStaysReached()
    {
        WhereTo atRest = WhereTo.Beginning with { Place = new Vector2D(2, 2) };
        Assert.That(atRest.IsGoalReached, Is.False);

        WhereTo later = atRest.Toggle().Toggle() with { Place = new Vector2D(1, 0) };
        Assert.That(later.Toggle(), Is.EqualTo(new WhereTo(new Vector2D(1, 0), IsMoved: true, IsGoalReached: true)));
    }

    [TestCase(2, 1, false,
        "The ring is at the place (2, 1). Its address is 2 · a + 1 · b. Where will it go?",
        "Der Ring ist am Ort (2 | 1). Seine Adresse ist 2 · a + 1 · b. Wo wird er landen?")]
    [TestCase(2, 1, true,
        "To the right: 2 · 1.5 + 1 · (−0.5) = 2.5. Up: 2 · 0.5 + 1 · 1 = 2. So (2, 1) goes to (2.5, 2).",
        "Nach rechts: 2 · 1,5 + 1 · (−0,5) = 2,5. Nach oben: 2 · 0,5 + 1 · 1 = 2. Also landet (2 | 1) bei (2,5 | 2).")]
    [TestCase(2, 2, true,
        "To the right: 2 · 1.5 + 2 · (−0.5) = 2. Up: 2 · 0.5 + 2 · 1 = 3. So (2, 2) goes to (2, 3), and that is the goal.",
        "Nach rechts: 2 · 1,5 + 2 · (−0,5) = 2. Nach oben: 2 · 0,5 + 2 · 1 = 3. Also landet (2 | 2) bei (2 | 3), und das ist das Ziel.")]
    [TestCase(-2, 1, true,
        "To the right: −2 · 1.5 + 1 · (−0.5) = −3.5. Up: −2 · 0.5 + 1 · 1 = 0. So (−2, 1) goes to (−3.5, 0).",
        "Nach rechts: −2 · 1,5 + 1 · (−0,5) = −3,5. Nach oben: −2 · 0,5 + 1 · 1 = 0. Also landet (−2 | 1) bei (−3,5 | 0).")]
    [TestCase(0, 0, true,
        "To the right: 0 · 1.5 + 0 · (−0.5) = 0. Up: 0 · 0.5 + 0 · 1 = 0. So 0 stays where it is.",
        "Nach rechts: 0 · 1,5 + 0 · (−0,5) = 0. Nach oben: 0 · 0,5 + 0 · 1 = 0. Also bleibt 0, wo es ist.")]
    public void TheSentencesOfTheThirdExperiment(double x, double y, bool isMoved, string english, string german)
    {
        var state = new WhereTo(new Vector2D(x, y), isMoved);
        AssertSentences(state.Sentences, english, german);
        Assert.That(state.Hint(Lang.En) != "", Is.EqualTo(isMoved));
        Assert.That(state.Hint(Lang.De) != "", Is.EqualTo(isMoved));
    }

    [Test]
    public void TheThirdExperimentTakesTheMatrixOfTheFifthGoal() => Assert.That(WhereTo.Matrix, Is.EqualTo(Copy.Goals[4]));

    // ---- What the text says besides ----

    [Test]
    public void TheAnswersOfCheckYourself()
    {
        Assert.That(new Matrix2D(new Vector2D(1, 1), new Vector2D(0, 2)) * new Vector2D(3, 2), Is.EqualTo(new Vector2D(3, 7)));

        Matrix2D toTheRight = new(new Vector2D(0, -1), new Vector2D(1, 0));
        Assert.That((toTheRight.First - Matrix2D.Turn(-90).First).Length + (toTheRight.Second - Matrix2D.Turn(-90).Second).Length, Is.LessThan(1e-12));

        Matrix2D flat = new(new Vector2D(2, 1), new Vector2D(4, 2));
        Assert.That(flat.IsFlat);
        Assert.That(flat.Second, Is.EqualTo(2 * flat.First));
    }

    // "You can turn the plane without ever squashing it. To mirror it, the plane is flat for a moment."
    [Test]
    public void AMirrorGoesThroughAFlatPlaneAndATurnDoesNot()
    {
        double[] shares = [.. Enumerable.Range(0, 101).Select(i => i / 100.0)];
        Assert.That(shares.Any(share => Matrix2D.Turn(90 * share).IsFlat), Is.False);
        Assert.That(new Matrix2D(new Vector2D(0, 0), new Vector2D(0, 1)).IsFlat, "Straight on from (1, 0) to (−1, 0), the arrow a passes 0.");
        Assert.That((Math.Sign(Matrix2D.Resting.Determinant), Math.Sign(Copy.Goals[1].Determinant), Math.Sign(Copy.Goals[2].Determinant)), Is.EqualTo((1, 1, -1)),
            "Whatever the way, the sign has to change, and between the two signs lies 0.");
    }

    private static void AssertSentences(Func<Lang, IReadOnlyList<string>> sentences, string english, string german) =>
        Assert.That((Text(sentences(Lang.En)), Text(sentences(Lang.De))), Is.EqualTo((english, german)));

    /// <summary>Without the characters that keep a calculation or a place on one line.</summary>
    private static string Text(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");
}
