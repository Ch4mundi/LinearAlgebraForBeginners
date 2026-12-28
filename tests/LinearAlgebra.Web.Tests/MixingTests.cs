using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 2: which mixes lead to a place, what its experiments allow and say, and what its text claims about them, tried with every
/// place that the rings and sliders can reach. Whether these are connected to the right numbers is tried by tools/try/mixing.mjs.
/// </summary>
public class MixingTests
{
    private static readonly Vector2D A = new(2, 1), B = new(-1, 1);

    // ---- One mix, none, or endlessly many ----

    [TestCase(1, 2, 1, 1)] // the first question of "Check yourself"
    [TestCase(4, -1, 1, -2)]
    [TestCase(-3, 0, -1, 1)]
    [TestCase(0.5, 2.5, 1, 1.5)]
    [TestCase(0, 0, 0, 0)]
    public void ExactlyOneMixLeadsToAPlaceIfTheArrowsDoNotLieOnOneLine(double x, double y, double ofA, double ofB)
    {
        var mix = Mix.To(new Vector2D(x, y), A, B);

        Assert.That(mix.Kind, Is.EqualTo(SolutionKind.One));
        AssertAmounts(mix.Examples.Single(), ofA, ofB);
    }

    [TestCase(2, -4, -1, 2)] // the second question of "Check yourself"
    [TestCase(2, 1, 2, 1)]
    [TestCase(2, 1, 0, 0)]
    [TestCase(0, 0, -1, 1)]
    [TestCase(-0.2, -0.16, -0.15, -0.12)] // the determinant is not exactly 0 in doubles
    [TestCase(1e-6, 2e-6, 3e5, 6e5)]
    public void OnOneLineThereAreNoneOrEndlesslyMany(double aX, double aY, double bX, double bY)
    {
        Vector2D a = new(aX, aY), b = new(bX, bY);
        Vector2D line = a == Vector2D.Zero ? b : a;

        var beside = Mix.To(new Vector2D(-line.Y, line.X), a, b);
        Assert.That((beside.Kind, beside.Examples.Count), Is.EqualTo((SolutionKind.None, 0)));
        foreach (Vector2D place in new[] { Vector2D.Zero, line, -1.5 * line, 0.3 * line })
        {
            AssertEndless(Mix.To(place, a, b), place, a, b);
        }
    }

    [Test]
    public void WithTwoArrowsWithoutALengthYouStayAt0()
    {
        AssertEndless(Mix.To(Vector2D.Zero, Vector2D.Zero, Vector2D.Zero), Vector2D.Zero, Vector2D.Zero, Vector2D.Zero);
        Assert.That(Mix.To(new Vector2D(0, 0.5), Vector2D.Zero, Vector2D.Zero).Kind, Is.EqualTo(SolutionKind.None));
    }

    // Typed numbers can bring the arrows as close to one line as this. They still reach everything, only with large amounts.
    [TestCase(2, 1.01)]
    [TestCase(2, 0.99)]
    [TestCase(-1.27, -0.63)]
    [TestCase(0.01, 0)]
    [TestCase(0.01, 0.01)]
    public void NearlyOnOneLineIsNotOnOneLine(double x, double y)
    {
        var b = new Vector2D(x, y);
        foreach (Vector2D place in new[] { Fail.P, Fail.Q })
        {
            var mix = Mix.To(place, Fail.A, b);
            Assert.That(mix.Kind, Is.EqualTo(SolutionKind.One));
            Assert.That((mix.Examples[0].OfA * Fail.A + mix.Examples[0].OfB * b - place).Length, Is.LessThan(1e-9));
        }

        Assert.That(Math.Abs(Mix.To(Fail.P, Fail.A, b).Examples[0].OfB), Is.GreaterThan(100));
        AssertAmounts(Mix.To(Fail.Q, Fail.A, b).Examples[0], 1.5, 0);
    }

    // ---- Two knobs ----

    private static IEnumerable<double> Positions => Enumerable.Range(-4, 9).Select(i => i * Knobs.Step);

    [Test]
    public void EveryGoalHasExactlyOnePositionOfTheKnobs()
    {
        (double, double)[][] solutions =
        [
            .. Knobs.Goals.Select(goal => (from ofA in Positions from ofB in Positions where new Knobs(ofA, ofB).End == goal select (ofA, ofB)).ToArray()),
        ];

        Assert.That((Positions.Last(), Knobs.A, Knobs.B), Is.EqualTo((Knobs.Largest, A, B)));
        Assert.That(Knobs.Goals, Is.EqualTo(new Vector2D[] { new(4, -1), new(-3, 0), new(0.5, 2.5) }));
        Assert.That(solutions, Is.EqualTo(new (double, double)[][] { [(1, -2)], [(-1, 1)], [(1, 1.5)] }));
        Assert.That(Knobs.Goals, Has.No.Member(Knobs.Beginning.End), "there has to be something left to do");
        Assert.That(Knobs.Beginning.End, Is.Not.EqualTo(new Vector2D(1, 2)), "that would answer the first question of \"Check yourself\"");
    }

    [Test]
    public void EveryEndCanBeSeen()
    {
        Vector2D[] ends = [.. from ofA in Positions from ofB in Positions select new Knobs(ofA, ofB).End];

        Assert.That((ends.Min(end => end.X), ends.Min(end => end.Y), ends.Max(end => end.X), ends.Max(end => end.Y)),
            Is.EqualTo((Knobs.Area.XMin, Knobs.Area.YMin, Knobs.Area.XMax, Knobs.Area.YMax)));
        Assert.That(ends, Is.Unique, "every place has only one mix");
    }

    [Test]
    public void TheNextGoalAppearsWhenOneHasBeenReached()
    {
        Knobs knobs = Knobs.Beginning;
        Assert.That(knobs.VisibleGoals, Is.EqualTo(new[] { (Knobs.Goals[0], false) }));

        Assert.That(knobs.Turn(-1, 1).Reached, Is.Zero, "nobody can see the second goal yet");
        Assert.That(knobs.Turn(1, -2).VisibleGoals, Is.EqualTo(new[] { (Knobs.Goals[0], true), (Knobs.Goals[1], false) }));

        knobs = knobs.Turn(1, -2).Turn(0, 0).Turn(1, -2);
        Assert.That(knobs.Reached, Is.EqualTo(1), "the same goal counts once");

        knobs = knobs.Turn(-1, 1).Turn(1, 1.5);
        Assert.That(knobs.VisibleGoals, Is.EqualTo(Knobs.Goals.Select(goal => (goal, true))));
        Assert.That(knobs.Turn(1, -2).Reached, Is.EqualTo(3));
    }

    [TestCase(1.5, 1, LabelAt.Right)] // turns to the left, so its outside is on the right
    [TestCase(-1, -1, LabelAt.Right)]
    [TestCase(1, -2, LabelAt.Left)]
    [TestCase(-1, 1, LabelAt.Left)]
    public void TheNamesOfBothPartsStandOutsideOfTheBend(double ofA, double ofB, LabelAt expected)
    {
        var knobs = new Knobs(ofA, ofB);
        Vector2D first = knobs.Corner, second = knobs.End - knobs.Corner;

        Assert.That(knobs.NameAt, Is.EqualTo(expected));
        Assert.That(first.X * second.Y - first.Y * second.X > 0, Is.EqualTo(expected == LabelAt.Right));
    }

    // On a phone, "−0.5 · b" covered "1.5 · a", and that on the way to the first goal.
    [Test]
    public void TheNamesOfTheWholeArrowsLeaveRoomForThoseOfTheParts()
    {
        foreach (Knobs knobs in from ofA in Positions from ofB in Positions select new Knobs(ofA, ofB))
        {
            Assert.That(knobs.NameOfAAt == LabelAt.Beyond, Is.EqualTo(knobs.OfA < 1), $"{knobs}: beyond the point of a only if the part of a does not go on there");
            Assert.That(knobs.NameOfAAt, Is.Not.EqualTo(knobs.NameAt), $"{knobs}");
            Assert.That(knobs.NameOfBAt == LabelAt.Beyond, Is.EqualTo(knobs.OfA != 0 || knobs.OfB < 1), $"{knobs}");
        }
    }

    [TestCase(1.5, 1, 0, "1.5 · 2 + 1 · (−1) = 2, so 2 to the right. 1.5 · 1 + 1 · 1 = 2.5, so 2.5 up. You arrive at (2, 2.5).", "1,5 · 2 + 1 · (−1) = 2, also 2 nach rechts. 1,5 · 1 + 1 · 1 = 2,5, also 2,5 nach oben. Du kommst bei (2 | 2,5) an.")]
    [TestCase(1, -2, 1, "1 · 2 + (−2) · (−1) = 4, so 4 to the right. 1 · 1 + (−2) · 1 = −1, so 1 down. You have reached goal 1. Now you can see goal 2.", "1 · 2 + (−2) · (−1) = 4, also 4 nach rechts. 1 · 1 + (−2) · 1 = −1, also 1 nach unten. Du bist bei Ziel 1. Jetzt siehst du Ziel 2.")]
    [TestCase(1, -2, 3, "1 · 2 + (−2) · (−1) = 4, so 4 to the right. 1 · 1 + (−2) · 1 = −1, so 1 down. This is goal 1.", "1 · 2 + (−2) · (−1) = 4, also 4 nach rechts. 1 · 1 + (−2) · 1 = −1, also 1 nach unten. Das ist Ziel 1.")]
    [TestCase(-1, 1, 2, "−1 · 2 + 1 · (−1) = −3, so 3 to the left. −1 · 1 + 1 · 1 = 0, so neither up nor down. You have reached goal 2. Now you can see goal 3.", "−1 · 2 + 1 · (−1) = −3, also 3 nach links. −1 · 1 + 1 · 1 = 0, also weder nach oben noch nach unten. Du bist bei Ziel 2. Jetzt siehst du Ziel 3.")]
    [TestCase(-1, 1, 1, "−1 · 2 + 1 · (−1) = −3, so 3 to the left. −1 · 1 + 1 · 1 = 0, so neither up nor down. You arrive at (−3, 0).", "−1 · 2 + 1 · (−1) = −3, also 3 nach links. −1 · 1 + 1 · 1 = 0, also weder nach oben noch nach unten. Du kommst bei (−3 | 0) an.")] // not to be seen yet
    [TestCase(1, 1.5, 3, "1 · 2 + 1.5 · (−1) = 0.5, so 0.5 to the right. 1 · 1 + 1.5 · 1 = 2.5, so 2.5 up. You have reached all three goals.", "1 · 2 + 1,5 · (−1) = 0,5, also 0,5 nach rechts. 1 · 1 + 1,5 · 1 = 2,5, also 2,5 nach oben. Du hast alle drei Ziele erreicht.")]
    [TestCase(0, 0, 0, "0 · 2 + 0 · (−1) = 0, so neither to the right nor to the left. 0 · 1 + 0 · 1 = 0, so neither up nor down. You arrive at 0.", "0 · 2 + 0 · (−1) = 0, also weder nach rechts noch nach links. 0 · 1 + 0 · 1 = 0, also weder nach oben noch nach unten. Du kommst bei 0 an.")]
    public void BothCalculationsAreWrittenDown(double ofA, double ofB, int reached, string english, string german)
    {
        var knobs = new Knobs(ofA, ofB, reached);

        Assert.That(Plain(knobs.Sentences(Lang.En)), Is.EqualTo(english));
        Assert.That(Plain(knobs.Sentences(Lang.De)), Is.EqualTo(german));
    }

    // ---- When it fails ----

    // The text says: all of them lie on the line of a, no mix leads to P, endlessly many lead to Q. And otherwise Q always needs the same.
    [Test]
    public void OfAllPlacesForTheRingSevenFail()
    {
        Vector2D[] all = [.. Places(Fail.Limits)];
        Vector2D[] failing = [.. all.Where(b => Fail.Beginning.Try(b).IsFailing)];

        Assert.That((Fail.A, Fail.P, Fail.Q), Is.EqualTo((A, new Vector2D(1, 2), new Vector2D(3, 1.5))));
        Assert.That(all, Has.Length.EqualTo(117));
        Assert.That(failing, Is.EqualTo(new Vector2D[] { new(-3, -1.5), new(-2, -1), new(-1, -0.5), new(0, 0), new(1, 0.5), new(2, 1), new(3, 1.5) }));
        Assert.That(Fail.Beginning.IsFailing, Is.False, "there has to be something left to do");

        foreach (Vector2D b in all)
        {
            (Mix p, Mix q) = (Mix.To(Fail.P, Fail.A, b), Mix.To(Fail.Q, Fail.A, b));
            if (failing.Contains(b))
            {
                Assert.That(p.Kind, Is.EqualTo(SolutionKind.None), $"{b}");
                AssertEndless(q, Fail.Q, Fail.A, b);
            }
            else
            {
                Assert.That((p.Kind, q.Kind), Is.EqualTo((SolutionKind.One, SolutionKind.One)), $"{b}");
                Assert.That((p.Examples[0].OfA * Fail.A + p.Examples[0].OfB * b - Fail.P).Length, Is.LessThan(1e-9), $"{b}");
                AssertAmounts(q.Examples[0], 1.5, 0);
            }
        }
    }

    [Test]
    public void AnArrowThatFailsTwiceCountsOnce()
    {
        Fail fail = Fail.Beginning;
        foreach ((Vector2D b, int found) in new[] { (new Vector2D(1, 0.5), 1), (new Vector2D(1, 1), 1), (new Vector2D(1, 0.5), 1), (new Vector2D(0, 0), 2), (new Vector2D(-0.0, 0), 2), (new Vector2D(0.5, 0.25), 3) })
        {
            fail = fail.Try(b);
            Assert.That((fail.B, fail.Found.Count), Is.EqualTo((b, found)));
        }

        Assert.That(fail.Found, Is.EqualTo(new Vector2D[] { new(1, 0.5), new(0, 0), new(0.5, 0.25) }));
    }

    [TestCase(-1, 2, "Exactly one mix leads to P: 0.8 · a + 0.6 · b. Exactly one mix leads to Q: 1.5 · a + 0 · b. With this pair, you can get everywhere.", "Zu P führt genau eine Mischung: 0,8 · a + 0,6 · b. Zu Q führt genau eine Mischung: 1,5 · a + 0 · b. Mit diesem Paar kommst du überallhin.")]
    [TestCase(0.5, -1.5, "Exactly one mix leads to P: ≈ 0.71 · a + (−0.86) · b. Exactly one mix leads to Q: 1.5 · a + 0 · b. With this pair, you can get everywhere.", "Zu P führt genau eine Mischung: ≈ 0,71 · a + (−0,86) · b. Zu Q führt genau eine Mischung: 1,5 · a + 0 · b. Mit diesem Paar kommst du überallhin.")]
    [TestCase(-2, -1, "No mix leads to P. Endlessly many mixes lead to Q, such as 1.5 · a + 0 · b or 2.5 · a + 1 · b. With this pair, you cannot get everywhere.", "Zu P führt keine Mischung. Zu Q führen unendlich viele Mischungen, zum Beispiel 1,5 · a + 0 · b oder 2,5 · a + 1 · b. Mit diesem Paar kommst du nicht überallhin.")]
    [TestCase(0, 0, "No mix leads to P. Endlessly many mixes lead to Q, such as 1.5 · a + 0 · b or 1.5 · a + 1 · b. With this pair, you cannot get everywhere.", "Zu P führt keine Mischung. Zu Q führen unendlich viele Mischungen, zum Beispiel 1,5 · a + 0 · b oder 1,5 · a + 1 · b. Mit diesem Paar kommst du nicht überallhin.")]
    public void NoneOneAndEndlesslyManyAreSaidInWords(double x, double y, string english, string german)
    {
        Fail fail = Fail.Beginning.Try(new Vector2D(x, y));

        Assert.That(Plain(fail.Sentences(Lang.En)), Is.EqualTo(english));
        Assert.That(Plain(fail.Sentences(Lang.De)), Is.EqualTo(german));
    }

    [Test]
    public void TheSearchIsOverAfterThreeDifferentOnes()
    {
        Fail none = Fail.Beginning, one = none.Try(new Vector2D(1, 0.5)), two = one.Try(new Vector2D(2, 1)), three = two.Try(new Vector2D(3, 1.5)), four = three.Try(new Vector2D(0, 0));

        Assert.That(new[] { none, one, two, three, four }.Select(fail => fail.Progress(Lang.En)), Is.EqualTo(new[]
        {
            "You have not found an arrow b that fails yet.",
            "You have found one arrow b that fails. Look for two others.",
            "You have found two different ones. One is still missing.",
            "You have found 3 different ones. The red dots show where they end.",
            "You have found 4 different ones. The red dots show where they end.",
        }));
        Assert.That(new[] { none, one, two, three, four }.Select(fail => fail.Progress(Lang.De)), Is.EqualTo(new[]
        {
            "Du hast noch keinen Pfeil b gefunden, mit dem es nicht klappt.",
            "Du hast einen Pfeil b gefunden, mit dem es nicht klappt. Such noch zwei andere.",
            "Du hast zwei verschiedene gefunden. Einer fehlt noch.",
            "Du hast 3 verschiedene gefunden. Die roten Punkte zeigen, wo sie enden.",
            "Du hast 4 verschiedene gefunden. Die roten Punkte zeigen, wo sie enden.",
        }));
    }

    // ---- One place, three addresses ----

    [Test]
    public void EveryPlaceHasOneAddressInEveryGridAndOnly0HasTheSameEverywhere()
    {
        var same = new List<Vector2D>();
        foreach (Vector2D place in Places(Address.Area))
        {
            Address[] all = [.. Enum.GetValues<Streets>().Select(streets => new Address(place, streets))];
            foreach (Address address in all)
            {
                (Amounts amounts, Matrix2D arrows) = (address.Amounts, address.Arrows);
                Assert.That((amounts.OfA * arrows.First + amounts.OfB * arrows.Second - place).Length, Is.LessThan(1e-9), $"{address}");
            }

            Assert.That(all[0].Amounts, Is.EqualTo(new Amounts(place.X, place.Y)), "in the usual grid, the address is the place itself");
            if (all.Select(address => address.Amounts).Distinct().Count() == 1)
            {
                same.Add(place);
            }
        }

        Assert.That(same, Is.EqualTo(new[] { Vector2D.Zero }));
    }

    [TestCase(Streets.Usual, 1, 0, 0, 1, 2.5, 2)]
    [TestCase(Streets.Slanted, 2, 1, -1, 1, 1.5, 0.5)]
    [TestCase(Streets.Stretched, 2, 0, 0, 0.5, 1.25, 4)]
    public void AtTheBeginningAllThreeAddressesAreExact(Streets streets, double aX, double aY, double bX, double bY, double ofA, double ofB)
    {
        Address address = Address.Beginning with { Streets = streets };

        Assert.That(address.Arrows, Is.EqualTo(new Matrix2D(new Vector2D(aX, aY), new Vector2D(bX, bY))));
        AssertAmounts(address.Amounts, ofA, ofB);
    }

    // The grid slides from one to another, evenly. If it became flat on the way, no address could be calculated there.
    [Test]
    public void NoGridBecomesFlatOnItsWayToAnother()
    {
        foreach (Matrix2D from in Enum.GetValues<Streets>().Select(streets => new Address(Vector2D.Zero, streets).Arrows))
        {
            foreach (Matrix2D to in Enum.GetValues<Streets>().Select(streets => new Address(Vector2D.Zero, streets).Arrows))
            {
                Assert.That(Enumerable.Range(0, 101).Select(i => i / 100.0)
                    .Select(share => new Matrix2D((1 - share) * from.First + share * to.First, (1 - share) * from.Second + share * to.Second).Determinant), Has.All.GreaterThan(0.4));
            }
        }
    }

    [TestCase(Streets.Usual, 3, 2, "The ring is at the place (3, 2). Its address in this grid: 3 · a + 2 · b. These are the two numbers of the place itself.", "Der Ring ist am Ort (3 | 2). Seine Adresse in diesem Gitter: 3 · a + 2 · b. Das sind die beiden Zahlen des Ortes selbst.")]
    [TestCase(Streets.Slanted, 3, 2, "The ring is at the place (3, 2). Its address in this grid: ≈ 1.67 · a + 0.33 · b.", "Der Ring ist am Ort (3 | 2). Seine Adresse in diesem Gitter: ≈ 1,67 · a + 0,33 · b.")]
    [TestCase(Streets.Stretched, -2.5, 1, "The ring is at the place (−2.5, 1). Its address in this grid: −1.25 · a + 2 · b.", "Der Ring ist am Ort (−2,5 | 1). Seine Adresse in diesem Gitter: −1,25 · a + 2 · b.")]
    public void ThePlaceAndItsAddressAreSaid(Streets streets, double x, double y, string english, string german)
    {
        var address = new Address(new Vector2D(x, y), streets);

        Assert.That(Plain(address.Sentences(Lang.En)), Is.EqualTo(english));
        Assert.That(Plain(address.Sentences(Lang.De)), Is.EqualTo(german));
    }

    private static void AssertAmounts(Amounts amounts, double ofA, double ofB)
    {
        Assert.That(amounts.OfA, Is.EqualTo(ofA).Within(1e-9));
        Assert.That(amounts.OfB, Is.EqualTo(ofB).Within(1e-9));
    }

    // Two different examples, and both really lead there.
    private static void AssertEndless(Mix mix, Vector2D place, Vector2D a, Vector2D b)
    {
        Assert.That(mix.Kind, Is.EqualTo(SolutionKind.Endless), $"{place} with {a} and {b}");
        Assert.That(mix.Examples, Has.Count.EqualTo(2).And.Unique);
        foreach (Amounts example in mix.Examples)
        {
            Assert.That((example.OfA * a + example.OfB * b - place).Length, Is.LessThan(1e-9 * (1 + b.Length)), $"{example} to {place} with {a} and {b}");
        }
    }

    private static IEnumerable<Vector2D> Places(Area area) =>
        from x in Enumerable.Range(0, (int)((area.XMax - area.XMin) / 0.5) + 1)
        from y in Enumerable.Range(0, (int)((area.YMax - area.YMin) / 0.5) + 1)
        select new Vector2D(area.XMin + x * 0.5, area.YMin + y * 0.5);

    /// <summary>All sentences in a row, without the characters that only keep a line together.</summary>
    private static string Plain(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");
}
